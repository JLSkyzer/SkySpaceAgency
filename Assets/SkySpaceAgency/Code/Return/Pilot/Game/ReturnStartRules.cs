using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot.Game
{
    // R2.3 groundwork: when may a Return start? The replacement of BoostBackStart for a booster that can still be ABOVE
    // the atmosphere (BoostBackStart refuses above it, in orbit and on the pad and needs Redux's impact-prediction
    // settings; none of that applies here). Pure code: plain numbers in, a verdict with English reasons out, no game
    // type, no exception on bad input (a number that is NaN where one is needed refuses with a reason).
    //
    // The caller (ReturnPilot, Update-time) reads the game and fills a ReturnStartInput; the rule itself is what the
    // tests pin. Units: metres, m/s. Unknown values are NaN (or false for flags) and are said so in the reason.

    /// <summary>What the start rule looks at. Plain fields; defaults describe "nothing known" (refuses).</summary>
    public sealed class ReturnStartInput
    {
        /// <summary>The pilot has a vessel at all (the active one).</summary>
        public bool HasVessel;
        /// <summary>The game's active vessel is the one the Return would fly.</summary>
        public bool IsActiveVessel = true;
        /// <summary>LandedOrSplashed: on the pad, on the ground or on the water.</summary>
        public bool Landed;
        /// <summary>The time warp is on rails, or the vessel is not physics-loaded (it cannot be flown).</summary>
        public bool OnRails;
        /// <summary>The game is paused (the pilot cannot act).</summary>
        public bool Paused;
        /// <summary>A powered command source: a command module with power (and crew when it needs them).</summary>
        public bool HasControlSource;
        /// <summary>The vessel's reference body is known.</summary>
        public bool HasBody;
        /// <summary>Body name, for the messages only (may be null).</summary>
        public string BodyName;
        public bool BodyHasAtmosphere;
        /// <summary>Top of the atmosphere above sea level (m); 0 when there is none. For the messages and the warnings.</summary>
        public double AtmosphereDepthM;
        /// <summary>Altitude above the ground under the vessel (m).</summary>
        public double AltitudeAboveGroundM = double.NaN;
        /// <summary>Speed through the air or over the ground (m/s): the surface speed.</summary>
        public double SurfaceSpeedMps = double.NaN;
        /// <summary>Altitude of the periapsis above the surface (m); below 0 means the coast comes down. NaN: unknown.</summary>
        public double PeriapsisAltitudeM = double.NaN;
        /// <summary>The player chose a return place in R1 (ReturnPlaces.Store.ChoiceFor(vessel guid) is not null).</summary>
        public bool PlaceChosen;
        /// <summary>Engines on the vessel (any state: lit or not, the ones a boostback or a landing burn can use).</summary>
        public int EngineCount;
        /// <summary>Δv left in vacuum terms (m/s) as the game reports it; NaN when the game has no figure yet (not a refusal).</summary>
        public double DeltaVMps = double.NaN;
        /// <summary>R2.4: a problem that would stop the hand-over to Land at the end of the coast and that can be seen now (Redux's
        /// impact-prediction settings; see <see cref="ReturnRelay.StartProblem"/>). Null: none.</summary>
        public string RelayProblem;
    }

    /// <summary>Thresholds of the start rule, with defaults. A plain settable bag of numbers.</summary>
    public sealed class ReturnStartParams
    {
        /// <summary>Below this height above the ground there is no time to do anything: use the landing burn alone (Land tab) (m).</summary>
        public double MinAltitudeM = 1000.0;
        /// <summary>Above this height above the ground the Return does not start (m): a booster is never this high; an escape is not a booster.</summary>
        public double MaxAltitudeM = 400000.0;
        /// <summary>Above this surface speed the Return does not start (m/s).</summary>
        public double MaxSurfaceSpeedMps = 4500.0;
        /// <summary>Δv below this is "no propellant" (m/s), when the game has a figure.</summary>
        public double MinDeltaVMps = 1.0;

        public string Problem()
        {
            if (!Ok(MinAltitudeM) || MinAltitudeM < 0) return "MinAltitudeM must be a finite number >= 0";
            if (!Ok(MaxAltitudeM) || MaxAltitudeM <= MinAltitudeM) return "MaxAltitudeM must be a finite number above MinAltitudeM";
            if (!Ok(MaxSurfaceSpeedMps) || MaxSurfaceSpeedMps <= 0) return "MaxSurfaceSpeedMps must be a finite number > 0";
            if (!Ok(MinDeltaVMps) || MinDeltaVMps < 0) return "MinDeltaVMps must be a finite number >= 0";
            return null;
        }

        static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }

    /// <summary>The answer: may the Return start, and if not, why (the first problem first, every problem listed).</summary>
    public sealed class ReturnStartVerdict
    {
        public bool CanStart;
        /// <summary>The first failing check as one English sentence; null when it can start.</summary>
        public string Reason;
        /// <summary>Every failing check in the rule's order (empty when it can start).</summary>
        public readonly List<string> Problems = new List<string>();
        /// <summary>Things that do not stop the start but the player should know (above the atmosphere, no Δv figure...).</summary>
        public readonly List<string> Warnings = new List<string>();

        /// <summary>One line for the log: "[Return] start: ...".</summary>
        public string Describe()
        {
            string head = CanStart ? "can start" : "refused: " + Reason + (Problems.Count > 1 ? " (+" + (Problems.Count - 1) + " more: " + string.Join("; ", Problems.GetRange(1, Problems.Count - 1)) + ")" : "");
            return Warnings.Count == 0 ? head : head + " | note: " + string.Join("; ", Warnings);
        }
    }

    public static class ReturnStartRules
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // The fixed messages (the tests compare against them).
        public const string NoVesselMessage = "Return: there is no vessel to fly.";
        public const string NotActiveMessage = "Return: the vessel is not the active one. Switch to the booster first.";
        public const string LandedMessage = "Return: the vessel is on the ground or on the water. A Return flies a booster that is in the air.";
        public const string OnRailsMessage = "Return: the time warp is on rails (or the vessel is not loaded). Stop the warp and let the vessel load first.";
        public const string PausedMessage = "Return: the game is paused.";
        public const string NoControlMessage = "Return: the vessel has no powered command source (a command module with electric charge and crew if it needs them). Nothing can steer or throttle it.";
        public const string NoBodyMessage = "Return: the vessel's body is not known yet.";
        public const string NoPlaceMessage = "Return: no return place is chosen for this vessel. Choose one in the Return tab (return points) first.";
        public const string NoEngineMessage = "Return: the vessel has no engine.";

        public static string BadParametersMessage(string problem) => "Return: bad start parameters: " + problem;
        public static string BadNumberMessage(string what) => "Return: " + what + " is not known (not a number). Wait a moment and try again.";

        public static string TooLowMessage(double altitude, double min) =>
            string.Format(Inv, "Return: the vessel is only {0:0} m above the ground (minimum {1:0} m). Too low for a return: use the Land tab.", altitude, min);

        public static string TooHighMessage(double altitude, double max) =>
            string.Format(Inv, "Return: the vessel is {0:0.#} km above the ground (maximum {1:0.#} km). It is not on a booster's trajectory.", altitude / 1000, max / 1000);

        public static string TooFastMessage(double speed, double max) =>
            string.Format(Inv, "Return: the vessel moves at {0:0} m/s over the ground (maximum {1:0} m/s).", speed, max);

        public static string InOrbitMessage(double periapsis, string body) =>
            string.Format(Inv, "Return: the vessel is not on a coast that comes down: its periapsis is {0:0.#} km above the surface of {1}. A Return flies a booster on a suborbital trajectory.",
                periapsis / 1000, string.IsNullOrEmpty(body) ? "the body" : body);

        public static string NoPropellantMessage(double dv, double min) =>
            string.Format(Inv, "Return: no propellant left ({0:0.#} m/s of Δv, minimum {1:0.#} m/s).", dv, min);

        /// <summary>
        /// Runs the start checks in a fixed order (vessel, control of the game state, ground, body, place, control source,
        /// engines, trajectory, altitude, speed, propellant). Never throws; null parameters use the defaults.
        /// </summary>
        public static ReturnStartVerdict Check(ReturnStartInput s, ReturnStartParams parameters = null)
        {
            var v = new ReturnStartVerdict();
            var p = parameters ?? new ReturnStartParams();
            string bad = p.Problem();
            if (bad != null) return Refuse(v, BadParametersMessage(bad));
            if (s == null || !s.HasVessel) return Refuse(v, NoVesselMessage);

            if (!s.IsActiveVessel) v.Problems.Add(NotActiveMessage);
            if (s.Landed) v.Problems.Add(LandedMessage);
            if (s.OnRails) v.Problems.Add(OnRailsMessage);
            if (s.Paused) v.Problems.Add(PausedMessage);
            if (!s.HasBody) v.Problems.Add(NoBodyMessage);
            if (!s.PlaceChosen) v.Problems.Add(NoPlaceMessage);
            if (!s.HasControlSource) v.Problems.Add(NoControlMessage);
            if (s.EngineCount <= 0) v.Problems.Add(NoEngineMessage);
            if (!string.IsNullOrEmpty(s.RelayProblem)) v.Problems.Add(s.RelayProblem);

            // On the ground the trajectory, altitude and speed checks add only noise: the landed refusal says it.
            if (!s.Landed)
            {
                // The trajectory must come down. A closed orbit above the ground is not a booster (and not the Return's job).
                if (IsBad(s.PeriapsisAltitudeM)) v.Problems.Add(BadNumberMessage("the periapsis"));
                else if (s.PeriapsisAltitudeM >= 0) v.Problems.Add(InOrbitMessage(s.PeriapsisAltitudeM, s.BodyName));

                // Altitude window: low is refused, high is allowed up to the limit (the booster may still be above the atmosphere).
                if (IsBad(s.AltitudeAboveGroundM)) v.Problems.Add(BadNumberMessage("the altitude"));
                else if (s.AltitudeAboveGroundM < p.MinAltitudeM) v.Problems.Add(TooLowMessage(s.AltitudeAboveGroundM, p.MinAltitudeM));
                else if (s.AltitudeAboveGroundM > p.MaxAltitudeM) v.Problems.Add(TooHighMessage(s.AltitudeAboveGroundM, p.MaxAltitudeM));
                else if (s.BodyHasAtmosphere && s.AtmosphereDepthM > 0 && s.AltitudeAboveGroundM > s.AtmosphereDepthM)
                    v.Warnings.Add(string.Format(Inv, "above the atmosphere ({0:0.#} km, it ends at {1:0.#} km): the Return coasts first", s.AltitudeAboveGroundM / 1000, s.AtmosphereDepthM / 1000));

                if (IsBad(s.SurfaceSpeedMps)) v.Problems.Add(BadNumberMessage("the surface speed"));
                else if (s.SurfaceSpeedMps > p.MaxSurfaceSpeedMps) v.Problems.Add(TooFastMessage(s.SurfaceSpeedMps, p.MaxSurfaceSpeedMps));
            }

            // Δv: a missing figure is not a refusal (the game reports none for a second or two after a load), a known one near 0 is.
            if (double.IsNaN(s.DeltaVMps))
                v.Warnings.Add("the game has no Δv figure yet; the budget check will decide");
            else if (!double.IsInfinity(s.DeltaVMps) && s.DeltaVMps < p.MinDeltaVMps && s.EngineCount > 0)
                v.Problems.Add(NoPropellantMessage(s.DeltaVMps, p.MinDeltaVMps));

            v.CanStart = v.Problems.Count == 0;
            v.Reason = v.CanStart ? null : v.Problems[0];
            return v;
        }

        static ReturnStartVerdict Refuse(ReturnStartVerdict v, string reason)
        {
            v.CanStart = false;
            v.Reason = reason;
            v.Problems.Add(reason);
            return v;
        }

        static bool IsBad(double d) => double.IsNaN(d) || double.IsInfinity(d);
    }
}
