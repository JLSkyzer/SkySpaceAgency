using System;
using System.Collections.Generic;
using System.Globalization;
using KSP.Sim;
using KSP.Sim.impl;
using KTools;
using UnityEngine;

namespace SkySpaceAgency.Return
{
    // The flight-view click (NEW, NOT VERIFIED IN GAME). While waiting, a left click casts a ray from the
    // camera through the cursor and the first collider that is not a part of the active vessel gives the
    // place. Escape cancels. Only latitude and longitude come out, never an altitude.
    //
    // Conversion of the hit point (read in the Redux XML docs of the installed game, 26w47a):
    //   IPhysicsSpaceProvider.PhysicsToPosition(Vector3d) turns a Unity physics-space point into a game-world
    //   Position, and CelestialBodyComponent.GetLatLonAltFromRadius(Position, ...) turns a Position into
    //   degrees (the other pickers hand it Positions in other frames, so it reframes). The same point is also
    //   sent through the body's SurfaceProvider.GetLatLonAltFromRadius(Vector3d physicsPoint, ...) as a
    //   cross-check, logged but never used.
    //
    // Unknown until the first run, all written to the "[Return] place: view pick" lines: the layer of the
    // terrain and scenery colliders (every layer is accepted for now), which camera is the flight camera
    // (Camera.main, else the highest-depth enabled camera under the cursor), and whether the two
    // conversions agree.
    public sealed class ViewPlacePicker : IPlacePicker
    {
        const float MaxDistance = 1.0e6f;

        // Set by the tab if it can tell that a screen point (Input.mousePosition, origin bottom-left) is over
        // the mod's own window: a click there is then ignored. Null = every click counts (the tab's button
        // press itself is skipped by the frame guard below).
        public static Func<Vector2, bool> IsOverModUi;

        Action<string, double, double> _onPicked;
        Action<string> _onFailed;
        bool _waiting;
        int _beginFrame = -1;
        string _lastFailure;

        public bool Waiting => _waiting;

        public void Begin(Action<string, double, double> onPicked, Action<string> onFailed)
        {
            _onPicked = onPicked;
            _onFailed = onFailed;
            _beginFrame = Time.frameCount;
            _waiting = true;
            SkySpaceAgencyPlugin.logger.LogInfo("[Return] place: view pick started, waiting for a click on the ground (Escape cancels).");
        }

        public void Cancel()
        {
            if (!_waiting)
                return;
            Clear();
            SkySpaceAgencyPlugin.logger.LogInfo("[Return] place: view pick cancelled by the caller.");
        }

        public void Tick()
        {
            if (!_waiting)
                return;
            try
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    var failed = _onFailed;
                    Clear();
                    SkySpaceAgencyPlugin.logger.LogInfo("[Return] place: view pick cancelled (Escape).");
                    failed?.Invoke("cancelled");
                    return;
                }
                // The click that pressed the tab's button is still "down" in this frame.
                if (Time.frameCount == _beginFrame || !Input.GetMouseButtonDown(0))
                    return;
                Vector2 mouse = Input.mousePosition;
                if (IsOverModUi != null && IsOverModUi(mouse))
                    return;
                Pick(mouse);
            }
            catch (Exception e)
            {
                Fail($"View picking failed: {e.Message}", $"[Return] place: view pick exception: {e.GetType().Name}: {e.Message}");
            }
        }

        void Pick(Vector2 mouse)
        {
            Camera camera = FlightCamera(mouse);
            if (camera == null)
            {
                Fail("View picking failed: no camera found.", "[Return] place: view pick: no camera under the cursor.");
                return;
            }

            var vessel = SkySpaceAgencyPlugin.Instance?.current_vessel?.VesselComponent;
            var body = vessel?.mainBody;
            if (body == null)
            {
                Fail("View picking needs an active vessel.", "[Return] place: view pick: no active vessel or body.");
                return;
            }
            IPhysicsSpaceProvider space = GeneralTools.Game?.UniverseView?.PhysicsSpace;
            if (space == null)
            {
                Fail("View picking failed: no physics space.", "[Return] place: view pick: UniverseView.PhysicsSpace is null.");
                return;
            }

            Ray ray = camera.ScreenPointToRay(mouse);
            RaycastHit[] hits = Physics.RaycastAll(ray, MaxDistance, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            HashSet<PartBehavior> own = OwnParts(vessel);

            SkySpaceAgencyPlugin.logger.LogInfo(string.Format(CultureInfo.InvariantCulture,
                "[Return] place: view pick click at ({0:0},{1:0}) camera '{2}' depth {3:0.##}, {4} hit(s)",
                mouse.x, mouse.y, camera.name, camera.depth, hits.Length));

            RaycastHit? chosen = null;
            int skipped = 0;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null)
                    continue;
                PartBehavior part = hit.collider.GetComponentInParent<PartBehavior>();
                if (part != null && own.Contains(part))
                {
                    skipped++;
                    continue;
                }
                chosen = hit;
                break;
            }

            if (chosen == null)
            {
                Fail("No ground under the cursor.",
                    $"[Return] place: view pick: no ground under the cursor ({hits.Length} hit(s), {skipped} on the active vessel).");
                return;
            }

            RaycastHit h = chosen.Value;
            var physics_point = new Vector3d(h.point.x, h.point.y, h.point.z);
            Position position = space.PhysicsToPosition(physics_point);
            body.GetLatLonAltFromRadius(position, out double lat, out double lon, out double alt);
            LogCrossCheck(body, physics_point, lat, lon);

            string collider_name = h.collider.name;
            string root_name = h.collider.transform.root != null ? h.collider.transform.root.name : "?";
            SkySpaceAgencyPlugin.logger.LogInfo(string.Format(CultureInfo.InvariantCulture,
                "[Return] place: view pick hit collider '{0}' (root '{1}') layer {2} ({3}) point ({4:0.##}, {5:0.##}, {6:0.##}) " +
                "distance {7:0.#} m, skipped {8} own hit(s) -> {9} lat {10:0.00000} lon {11:0.00000} (alt above radius {12:0.#} m, not kept)",
                collider_name, root_name, h.collider.gameObject.layer, LayerMask.LayerToName(h.collider.gameObject.layer),
                h.point.x, h.point.y, h.point.z, h.distance, skipped, body.Name, lat, lon, alt));

            if (double.IsNaN(lat) || double.IsInfinity(lat) || double.IsNaN(lon) || double.IsInfinity(lon) || lat < -90 || lat > 90)
            {
                Fail("View picking gave unusable coordinates.", $"[Return] place: view pick: unusable coordinates ({lat}, {lon}).");
                return;
            }

            var picked = _onPicked;
            Clear();
            picked?.Invoke(body.Name, lat, lon);
        }

        // The body's own surface provider takes the physics-space point directly: a second opinion on the frame.
        static void LogCrossCheck(CelestialBodyComponent body, Vector3d physics_point, double lat, double lon)
        {
            try
            {
                var provider = body.SurfaceProvider;
                if (provider == null)
                {
                    SkySpaceAgencyPlugin.logger.LogInfo("[Return] place: view pick cross-check skipped: the body has no surface provider.");
                    return;
                }
                provider.GetLatLonAltFromRadius(physics_point, out double lat2, out double lon2, out double _);
                double dlon = Math.Abs(lon2 - lon);
                if (dlon > 180) dlon = 360 - dlon;
                SkySpaceAgencyPlugin.logger.LogInfo(string.Format(CultureInfo.InvariantCulture,
                    "[Return] place: view pick cross-check SurfaceProvider lat {0:0.00000} lon {1:0.00000}, difference {2:0.00000} deg lat, {3:0.00000} deg lon",
                    lat2, lon2, Math.Abs(lat2 - lat), dlon));
            }
            catch (Exception e)
            {
                SkySpaceAgencyPlugin.logger.LogInfo($"[Return] place: view pick cross-check unavailable: {e.GetType().Name}: {e.Message}");
            }
        }

        static HashSet<PartBehavior> OwnParts(VesselComponent vessel)
        {
            var set = new HashSet<PartBehavior>();
            var behavior = vessel?.SimulationObject?.objVesselBehavior;
            if (behavior == null)
                return set;
            foreach (PartBehavior part in behavior.parts)
                if (part != null)
                    set.Add(part);
            return set;
        }

        // Camera.main when there is one, else the enabled camera with the highest depth that contains the cursor.
        static Camera FlightCamera(Vector2 mouse)
        {
            Camera main = Camera.main;
            if (main != null && main.enabled && main.gameObject.activeInHierarchy)
                return main;
            Camera best = null;
            foreach (Camera c in Camera.allCameras)
            {
                if (c == null || !c.enabled || c.targetTexture != null || !c.pixelRect.Contains(mouse))
                    continue;
                if (best == null || c.depth > best.depth)
                    best = c;
            }
            return best;
        }

        void Fail(string reason, string logLine)
        {
            // One log line per distinct failure; the pick ends either way.
            if (logLine != _lastFailure)
            {
                _lastFailure = logLine;
                SkySpaceAgencyPlugin.logger.LogWarning(logLine);
            }
            var failed = _onFailed;
            Clear();
            try { failed?.Invoke(reason); }
            catch (Exception e) { SkySpaceAgencyPlugin.logger.LogWarning($"[Return] place: view pick callback threw: {e.GetType().Name}: {e.Message}"); }
        }

        void Clear()
        {
            _waiting = false;
            _onPicked = null;
            _onFailed = null;
            _beginFrame = -1;
        }
    }
}
