using System;
using System.Collections.Generic;
using System.Globalization;
using KSP.Game;
using KSP.Sim.impl;
using KTools;
using SkySpaceAgency.Landing;

namespace SkySpaceAgency.Return
{
    // Game glue for return places (R1, task 3): the reads, all thin and all in a try. A failing read returns
    // false with a reason and writes ONE "[Return] place:" line per distinct failure; the controls stay usable.
    // Only members the rest of the mod already reads are used: VesselComponent.mainBody / Latitude / Longitude /
    // SimulationObject.GlobalId (KSPVessel, LandTarget), CelestialBodyComponent.Name / radius /
    // SurfaceProvider.GetTerrainAltitudeFromCenter (ImpactModel, AtmoEntryGuidance), KscLocation.TryGet.
    public static class PlaceReads
    {
        // The stock Kerbin landing barge: from KerbinLandingBargeSpawner (notes/2026-11-20-roadmap-phase0-scan.md),
        // read from data, NOT verified against the barge in game.
        public const string BargeBody = "Kerbin";
        public const double BargeLatitude = -0.8;
        public const double BargeLongitude = -64.0;
        public const string BargeName = "Kerbin · Landing barge";
        public const string PadName = "KSC · Landing pad 1";

        static readonly HashSet<string> Logged = new HashSet<string>();

        // The active vessel: body name, latitude and longitude in degrees (longitude brought into -180..180),
        // and its GUID (the key of its choice in the places file).
        public static bool Vessel(out string body, out double latitude, out double longitude, out string guid, out string reason)
        {
            body = null;
            latitude = longitude = 0;
            guid = null;
            reason = null;
            try
            {
                VesselComponent vessel = SkySpaceAgencyPlugin.Instance?.current_vessel?.VesselComponent;
                if (vessel == null)
                {
                    reason = "no active vessel";   // a normal state, not logged
                    return false;
                }
                string name = vessel.mainBody?.Name;
                if (string.IsNullOrWhiteSpace(name))
                    return Fail("the active vessel has no body", out reason);
                double lat = vessel.Latitude;
                double lon = PlaceGeometry.NormalizeLongitude(vessel.Longitude);
                if (double.IsNaN(lat) || double.IsInfinity(lat) || lat < -90 || lat > 90 || double.IsNaN(lon))
                    return Fail(string.Format(CultureInfo.InvariantCulture,
                        "the vessel's position is unusable ({0}, {1})", vessel.Latitude, vessel.Longitude), out reason);
                string id = vessel.SimulationObject?.GlobalId.Guid.ToString("D");
                if (string.IsNullOrEmpty(id))
                    return Fail("the active vessel has no id", out reason);
                body = name;
                latitude = lat;
                longitude = lon;
                guid = id;
                return true;
            }
            catch (Exception e)
            {
                return Fail("vessel read: " + e.GetType().Name + ": " + e.Message, out reason);
            }
        }

        public static bool BodyRadius(string bodyName, out double radius, out string reason)
        {
            radius = double.NaN;
            reason = null;
            try
            {
                CelestialBodyComponent body = FindBody(bodyName);
                if (body == null)
                    return Fail("no body named '" + bodyName + "'", out reason);
                double r = body.radius;
                if (double.IsNaN(r) || double.IsInfinity(r) || r <= 0)
                    return Fail("unusable radius for " + bodyName, out reason);
                radius = r;
                return true;
            }
            catch (Exception e)
            {
                return Fail("body radius read: " + e.GetType().Name + ": " + e.Message, out reason);
            }
        }

        // Terrain height above the body's radius at a place (negative under the sea). Only for the sea warning:
        // a failure means "unknown", never a refusal.
        public static bool TerrainHeight(string bodyName, double latitude, double longitude, out double height, out string reason)
        {
            height = double.NaN;
            reason = null;
            try
            {
                CelestialBodyComponent body = FindBody(bodyName);
                if (body == null)
                    return Fail("no body named '" + bodyName + "'", out reason);
                var provider = body.SurfaceProvider;
                if (provider == null)
                    return Fail(bodyName + " has no surface provider", out reason);
                double h = provider.GetTerrainAltitudeFromCenter(latitude, longitude) - body.radius;
                if (double.IsNaN(h) || double.IsInfinity(h))
                    return Fail("unusable terrain height on " + bodyName, out reason);
                height = h;
                return true;
            }
            catch (Exception e)
            {
                return Fail("terrain read: " + e.GetType().Name + ": " + e.Message, out reason);
            }
        }

        // The places the game provides: the stock Kerbin barge (always) and the KSC pad, only while KscLocation
        // answers (KscLocation logs its own failure once).
        public static List<ReturnPlace> BuiltIns()
        {
            var list = new List<ReturnPlace>
            {
                new ReturnPlace(ReturnPlace.BargeId, BargeName, PlaceKind.Barge, BargeBody, BargeLatitude, BargeLongitude, true),
            };
            try
            {
                if (KscLocation.TryGet(out string body, out double lat, out double rawLon))
                {
                    double lon = PlaceGeometry.NormalizeLongitude(rawLon);
                    if (!string.IsNullOrWhiteSpace(body) && !double.IsNaN(lat) && !double.IsNaN(lon) && lat >= -90 && lat <= 90)
                        list.Insert(0, new ReturnPlace(ReturnPlace.PadId, PadName, PlaceKind.Pad, body, lat, lon, true));
                    else
                        Fail(string.Format(CultureInfo.InvariantCulture, "the KSC pad answered with unusable values ({0}, {1}, {2}): omitted", body, lat, rawLon), out _);
                }
            }
            catch (Exception e)
            {
                Fail("KSC pad read: " + e.GetType().Name + ": " + e.Message, out _);
            }
            return list;
        }

        // ---- the game's state, for the pickers ----

        public static GameState? State()
        {
            try { return GeneralTools.Game?.GlobalGameState?.GetGameState()?.GameState; }
            catch (Exception) { return null; }
        }

        // The Land tab's way to bring up the map for a map pick (ViewDataProvider.SetMapEnabled).
        public static bool OpenMap(out string reason)
        {
            reason = null;
            try
            {
                var provider = GeneralTools.Game?.ViewController?.DataProvider;
                if (provider == null)
                    return Fail("cannot open the map: ViewController.DataProvider is null", out reason);
                provider.SetMapEnabled(true);
                ReturnPlaces.Log("map view requested (ViewDataProvider.SetMapEnabled(true)) for a map pick.");
                return true;
            }
            catch (Exception e)
            {
                return Fail("cannot open the map: " + e.GetType().Name + ": " + e.Message, out reason);
            }
        }

        static CelestialBodyComponent FindBody(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;
            List<CelestialBodyComponent> bodies = GeneralTools.Game?.UniverseModel?.GetAllCelestialBodies();
            if (bodies == null)
                return null;
            foreach (CelestialBodyComponent b in bodies)
                if (b != null && PlaceRules.SameBody(b.Name, name))
                    return b;
            return null;
        }

        static bool Fail(string reason, out string reasonOut)
        {
            reasonOut = reason;
            if (Logged.Add(reason))
                SkySpaceAgencyPlugin.logger?.LogWarning("[Return] place: " + reason);
            return false;
        }
    }
}
