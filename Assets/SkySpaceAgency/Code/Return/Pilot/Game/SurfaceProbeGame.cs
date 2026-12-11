using System;
using System.Collections.Generic;
using KSP.Sim;
using KSP.Sim.impl;
using SkySpaceAgency.KSPService;
using UnityEngine;

namespace SkySpaceAgency.Return.Pilot.Game
{
    /// <summary>
    /// The game side of the surface probe (R2.2, NEW, NOT VERIFIED IN GAME): casts a fan of downward rays from the
    /// active vessel, reads the game's own height readings, hands both to the pure rule
    /// (<see cref="SurfaceProbe.Evaluate(IReadOnlyList{RaySample}, SurfaceReadings, SurfaceProbeParams)"/>) and logs
    /// them side by side in a "[Return] surface:" line.
    ///
    /// <para><b>Call it from Update-time code only</b> (a pilot's per-frame update, like the other pilots): it uses
    /// <c>Physics.RaycastNonAlloc</c> and the telemetry, never from a background thread or a coroutine's
    /// wait-for-fixed-update.</para>
    ///
    /// <para><b>Convention of every height, ray or game reading: metres below the VESSEL REFERENCE, positive down.</b>
    /// The reference is <c>VesselComponent.transform.Position</c>, the very point the game's own readings use
    /// (<c>TelemetryComponent</c> and <c>CelestialBodyBehavior.GetAltitudeFromTerrain</c> take
    /// <c>base.transform.Position</c>). It is NOT the lowest point of the vessel: the caller still subtracts how far the
    /// legs hang below the reference. The rays leave that point (shifted sideways in the plane perpendicular to "down"),
    /// parallel to the line from the vessel to the centre of its main body, so a hit distance is already the height.</para>
    ///
    /// <para>Readings, as read in the decompiled Redux 26w47a code (not yet seen in game):</para>
    /// <list type="bullet">
    /// <item><c>AltitudeFromScenery</c>: if the PQS terrain is below 3000 m, the game casts ONE ray from the reference
    /// towards the body centre (<c>Physics.RaycastNonAlloc</c>, 4000 m, QueryTriggerInteraction.Ignore) against the layer
    /// mask 32768 | 268435456 (layers 15 and 28 only) and keeps the nearest hit; with no hit, or above 3000 m, it is the
    /// terrain height from the PQS. Convention: metres below the reference. A barge or a vessel counts only if its
    /// colliders sit on layer 15 or 28: UNKNOWN, and exactly what the side-by-side log answers (our own rays use every
    /// layer and print the layer of each hit as <c>name@L&lt;layer&gt;</c>).</item>
    /// <item><c>AltitudeFromSurface</c>: the scenery reading, or <c>min(sea level altitude, scenery)</c> over an ocean
    /// body above sea level (the sea surface counts). Same convention. It is also what the altimeter's GROUND LEVEL mode
    /// shows.</item>
    /// <item>The existing ground reading, <c>KSPVessel.GetGlobalGroundAltitude()</c> = <c>min(AltitudeFromSeaLevel,
    /// ground-level display value)</c>, so in practice <c>min(sea, AltitudeFromSurface)</c>. Same convention, from the
    /// reference. <c>GetApproxAltitude</c> (which subtracts the bounding-sphere radius) is NOT used here.</item>
    /// <item><c>AltitudeFromTerrain</c> (relief only) and <c>AltitudeFromSeaLevel</c> are logged for context, never fed
    /// to the rule.</item>
    /// </list>
    /// </summary>
    public sealed class SurfaceProbeGame
    {
        const int HitBufferSize = 64;

        /// <summary>Rays in the fan: the centre plus a ring (default 9). Changing it between calls is fine.</summary>
        public int RayCount = SurfaceProbeGeometry.DefaultRayCount;

        /// <summary>Longest ray in metres; a hit further away is not seen.</summary>
        public float MaxDistance = 6000f;

        /// <summary>Thresholds for the pure rule, and the ring radius (<see cref="SurfaceProbeParams.FootprintRadius"/>).</summary>
        public SurfaceProbeParams Params = SurfaceProbeParams.Default;

        /// <summary>Minimum seconds (real time) between two log lines; the probe itself runs at every call.</summary>
        public double LogIntervalSeconds
        {
            get => _logInterval;
            set { _logInterval = value; _throttle = new LogThrottle(value); }
        }

        /// <summary>The result of the last <c>Probe</c>, null before the first.</summary>
        public SurfaceResult Last { get; private set; }

        /// <summary>The rays of the last <c>Probe</c> (reused: copy it if you keep it).</summary>
        public IReadOnlyList<RaySample> LastRays => _rays;

        double _logInterval = 2.0;
        LogThrottle _throttle = new LogThrottle(2.0);
        readonly List<RaySample> _rays = new List<RaySample>(16);
        readonly RaycastHit[] _hits = new RaycastHit[HitBufferSize];
        readonly HashSet<PartBehavior> _own = new HashSet<PartBehavior>();
        bool _warnedFull;
        string _lastFailure;

        /// <summary>
        /// The one entry point. Casts the fan, reads the game, evaluates, logs (at most every
        /// <see cref="LogIntervalSeconds"/>, tagged with <paramref name="tag"/>) and returns the decision. Never
        /// throws: a failure is logged once per distinct message and gives a result without a surface.
        /// </summary>
        public SurfaceResult Probe(KSPVessel vessel, string tag = null)
        {
            _rays.Clear();
            SurfaceReadings game = SurfaceReadings.None;
            double terrain = double.NaN, sea = double.NaN;
            try
            {
                VesselComponent component = vessel?.VesselComponent;
                if (component == null)
                    return Finish(SurfaceProbe.Evaluate(_rays, game, Params), tag, game, terrain, sea, false);

                game = ReadGame(vessel, out terrain, out sea);
                bool logDue = _throttle.Due(Time.unscaledTimeAsDouble);
                CastFan(component, logDue);
                return Finish(SurfaceProbe.Evaluate(_rays, game, Params), tag, game, terrain, sea, logDue);
            }
            catch (Exception e)
            {
                string line = $"[Return] surface: probe failed: {e.GetType().Name}: {e.Message}";
                if (line != _lastFailure)
                {
                    _lastFailure = line;
                    SkySpaceAgencyPlugin.logger.LogWarning(line);
                }
                Last = SurfaceProbe.Evaluate(new List<RaySample>(), SurfaceReadings.None, Params);
                return Last;
            }
        }

        /// <summary>Makes the next <c>Probe</c> log immediately (new phase, new target).</summary>
        public void ResetLog() => _throttle.Reset();

        /// <summary>
        /// The game's three readings, same convention as the rays (see the class comment). Each is NaN when it cannot be
        /// read; terrain and sea are the context values logged next to them.
        /// </summary>
        public static SurfaceReadings ReadGame(KSPVessel vessel, out double terrain, out double sea)
        {
            VesselComponent c = vessel.VesselComponent;
            terrain = Safe(() => c.AltitudeFromTerrain);
            sea = Safe(() => c.AltitudeFromSeaLevel);
            return new SurfaceReadings(
                scenery: Safe(() => c.AltitudeFromScenery),
                surface: Safe(() => c.AltitudeFromSurface),
                ground: Safe(() => vessel.GetGlobalGroundAltitude()));
        }

        static double Safe(Func<double> read)
        {
            try { return read(); }
            catch { return double.NaN; }
        }

        SurfaceResult Finish(SurfaceResult result, string tag, SurfaceReadings game, double terrain, double sea, bool logDue)
        {
            Last = result;
            if (logDue)
                SkySpaceAgencyPlugin.logger.LogInfo(SurfaceProbeLine.Format(tag, _rays, game, terrain, sea, result));
            return result;
        }

        void CastFan(VesselComponent vessel, bool wantLabels)
        {
            CelestialBodyComponent body = vessel.mainBody;
            IPhysicsSpaceProvider space = KTools.GeneralTools.Game?.UniverseView?.PhysicsSpace;
            if (body == null || space == null)
                throw new InvalidOperationException("no main body or no physics space");

            Position reference = vessel.transform.Position;
            Vector3d origin = space.PositionToPhysics(reference);
            Vector3d toBody = space.VectorToPhysics(MathDP.Delta(body.transform.Position, reference));
            var down = new Vec3(toBody.x, toBody.y, toBody.z).Normalized;
            if (!SurfaceProbeGeometry.LateralBasis(down, out Vec3 right, out Vec3 forward))
                throw new InvalidOperationException("no direction towards the main body");

            CollectOwnParts(vessel);
            var dir = new Vector3((float)down.X, (float)down.Y, (float)down.Z);
            var centre = new Vec3(origin.x, origin.y, origin.z);
            double radius = Params.Radius;

            foreach (RayOffset offset in SurfaceProbeGeometry.RingOffsets(RayCount, radius))
            {
                Vec3 o = SurfaceProbeGeometry.Origin(centre, right, forward, offset);
                _rays.Add(CastOne(new Vector3((float)o.X, (float)o.Y, (float)o.Z), dir, offset, wantLabels));
            }
        }

        // The nearest hit that is not one of our own parts is the surface; if the only things hit are our own parts the
        // ray is Own (counted, never used); no hit at all is a miss.
        RaySample CastOne(Vector3 origin, Vector3 dir, RayOffset offset, bool wantLabels)
        {
            int n = Physics.RaycastNonAlloc(origin, dir, _hits, MaxDistance, ~0, QueryTriggerInteraction.Ignore);
            if (n >= _hits.Length && !_warnedFull)
            {
                _warnedFull = true;
                SkySpaceAgencyPlugin.logger.LogWarning(
                    $"[Return] surface: more than {_hits.Length} hits on one ray, the nearest ones may be missing (logged once).");
            }

            int best = -1, bestOwn = -1;
            for (int i = 0; i < n; i++)
            {
                Collider collider = _hits[i].collider;
                if (collider == null)
                    continue;
                PartBehavior part = collider.GetComponentInParent<PartBehavior>();
                bool own = part != null && _own.Contains(part);
                if (own)
                {
                    if (bestOwn < 0 || _hits[i].distance < _hits[bestOwn].distance) bestOwn = i;
                }
                else if (best < 0 || _hits[i].distance < _hits[best].distance)
                    best = i;
            }

            if (best >= 0)
            {
                double height = SurfaceProbeGeometry.HitHeight(_hits[best].distance);
                return RaySample.Hit(offset.X, offset.Z, height, wantLabels ? Label(_hits[best].collider) : null);
            }
            if (bestOwn >= 0)
                return RaySample.Own(offset.X, offset.Z, SurfaceProbeGeometry.HitHeight(_hits[bestOwn].distance),
                    wantLabels ? Label(_hits[bestOwn].collider) : null);
            return RaySample.Miss(offset.X, offset.Z);
        }

        static string Label(Collider collider) => collider.name + "@L" + collider.gameObject.layer;

        // Same test as ViewPlacePicker: a collider belongs to the active vessel when its PartBehavior is one of the
        // vessel's own parts.
        void CollectOwnParts(VesselComponent vessel)
        {
            _own.Clear();
            var behavior = vessel.SimulationObject?.objVesselBehavior;
            if (behavior == null)
                return;
            foreach (PartBehavior part in behavior.parts)
                if (part != null)
                    _own.Add(part);
        }
    }
}
