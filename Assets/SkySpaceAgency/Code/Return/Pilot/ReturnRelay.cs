using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot
{
    // R2.4: may the Return hand the vessel to the Land pilot at the end of the coast, and with what? Pure code: plain
    // numbers in, a verdict with English reasons out, no game type, nothing throws. The caller (ReturnPilot.Relay.cs, via
    // ReturnToLand) reads the game and fills a RelayInput; the rule is what the tests pin.
    //
    // What Land flies for the Return (decided from the survey of Land, see LandingPilotReturnRelay.cs): its ENTRY GUIDANCE
    // (AtmoEntryGuidance: retrograde at the entry point, lift steered onto the place with Redux's impact prediction, our heat
    // guard in charge of the engines) then the LANDING BURN steered onto the place (AtmoLandingBurn, steer_to_target) then Touch
    // Down. That is the only part of Land that steers to a target in this mod: a plain propulsive Land lands "without target".
    // It needs an atmosphere, a coast that comes down, engines, and Redux's impact prediction turned on.

    /// <summary>What the relay rule looks at. Plain fields; the defaults describe "nothing known" (refuses).</summary>
    public sealed class RelayInput
    {
        /// <summary>The Land pilot exists.</summary>
        public bool HasLand;
        /// <summary>The Land pilot is running already (another landing): it must not be disturbed.</summary>
        public bool LandRunning;
        public bool HasVessel;
        /// <summary>LandedOrSplashed.</summary>
        public bool Landed;
        public bool HasBody;
        public string BodyName;
        public bool BodyHasAtmosphere;
        /// <summary>Altitude of the periapsis above the surface (m); below 0: the coast comes down. NaN: unknown.</summary>
        public double PeriapsisAltitudeM = double.NaN;
        /// <summary>Full-thrust acceleration of the engines (m/s^2, BurndV.full_dv, every engine counted); NaN or 0: no figure.</summary>
        public double FullAccelMps2 = double.NaN;
        /// <summary>Δv left as the game reports it (m/s); NaN when unknown (a warning, not a refusal).</summary>
        public double DeltaVMps = double.NaN;
        /// <summary>The landing Δv the Return's budget counted (m/s; the placeholder reserve), for the warning. NaN: none.</summary>
        public double LandingReserveMps = double.NaN;
        /// <summary>The place to land on (degrees).</summary>
        public double Latitude = double.NaN;
        public double Longitude = double.NaN;
        /// <summary>Redux's impact-prediction settings problem (ReduxImpactPrediction.AtmoSettingsProblem), null when right.</summary>
        public string ReduxSettingsProblem;
    }

    /// <summary>The answer: may the Return hand over to Land, and if not, every reason (first problem first).</summary>
    public sealed class RelayVerdict
    {
        public bool May;
        /// <summary>The first problem as one sentence; null when the relay may happen.</summary>
        public string Reason;
        /// <summary>True when the only problem is that the body has no atmosphere: the Return then ends the R2.3 way (the player lands it).</summary>
        public bool NoAtmosphere;
        public readonly List<string> Problems = new List<string>();
        /// <summary>Things that do not stop the relay but the player should know (not enough Δv for the landing reserve...).</summary>
        public readonly List<string> Warnings = new List<string>();

        public string Describe()
        {
            string head = May ? "may hand over to Land" : "no hand-over: " + Reason +
                (Problems.Count > 1 ? " (+" + (Problems.Count - 1) + " more: " + string.Join("; ", Problems.GetRange(1, Problems.Count - 1)) + ")" : "");
            return Warnings.Count == 0 ? head : head + " | note: " + string.Join("; ", Warnings);
        }
    }

    public static class ReturnRelay
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // The fixed messages (the tests compare against them).
        public const string NoLandMessage = "the Land pilot is not available";
        public const string LandRunningMessage = "the Land pilot is already running: stop it first";
        public const string NoVesselMessage = "there is no vessel to hand over";
        public const string LandedMessage = "the vessel is already on the ground";
        public const string NoBodyMessage = "the vessel's body is not known";
        public const string NoThrustMessage = "the engines give no thrust figure (no engine, or the game has not read them yet): Land's landing burn could not size its throttle";
        public const string BadPlaceMessage = "the place is not a valid latitude and longitude";

        public static string NoAtmosphereMessage(string body) =>
            string.Format(Inv, "{0} has no atmosphere: Land's entry guidance and steered landing burn are for a body with air. Land it with the Land tab",
                string.IsNullOrEmpty(body) ? "the body" : body);

        public static string NotFallingMessage(double periapsis) =>
            double.IsNaN(periapsis) || double.IsInfinity(periapsis)
                ? "the periapsis is not known"
                : string.Format(Inv, "the coast no longer comes down (periapsis {0:0.#} km above the surface)", periapsis / 1000);

        public static string ReduxMessage(string problem) => "Redux's impact prediction settings: " + problem;

        public static string LowDvWarning(double dv, double reserve) =>
            string.Format(Inv, "only {0:0} m/s of Δv left for a landing the budget counted at {1:0} m/s", dv, reserve);

        public const string NoDvFigureWarning = "the game has no Δv figure";

        /// <summary>
        /// The one problem the START can already see that would stop the hand-over later (null: none): on a body with air, Redux's
        /// impact prediction must be on, or Land's entry guidance has nothing to steer with. An airless body has no relay (the
        /// coast ends with the R2.3 hand-off to the player), so it is no problem at the start.
        /// </summary>
        public static string StartProblem(bool bodyHasAtmosphere, string reduxSettingsProblem)
        {
            if (!bodyHasAtmosphere || string.IsNullOrEmpty(reduxSettingsProblem)) return null;
            return "Return: Land's entry guidance needs Redux's impact prediction. " + reduxSettingsProblem;
        }

        public static RelayVerdict Check(RelayInput s)
        {
            var v = new RelayVerdict();
            if (s == null)
            {
                v.Problems.Add(NoVesselMessage);
                v.Reason = NoVesselMessage;
                return v;
            }
            if (!s.HasLand) v.Problems.Add(NoLandMessage);
            else if (s.LandRunning) v.Problems.Add(LandRunningMessage);
            if (!s.HasVessel) v.Problems.Add(NoVesselMessage);
            else if (s.Landed) v.Problems.Add(LandedMessage);
            if (!s.HasBody) v.Problems.Add(NoBodyMessage);
            else if (!s.BodyHasAtmosphere)
            {
                v.NoAtmosphere = true;
                v.Problems.Add(NoAtmosphereMessage(s.BodyName));
            }
            if (!ValidPlace(s.Latitude, s.Longitude)) v.Problems.Add(BadPlaceMessage);
            if (s.HasVessel && !s.Landed && s.HasBody && (double.IsNaN(s.PeriapsisAltitudeM) || double.IsInfinity(s.PeriapsisAltitudeM) || s.PeriapsisAltitudeM >= 0))
                v.Problems.Add(NotFallingMessage(s.PeriapsisAltitudeM));
            if (!(s.FullAccelMps2 > 0) || double.IsInfinity(s.FullAccelMps2)) v.Problems.Add(NoThrustMessage);
            if (s.HasBody && s.BodyHasAtmosphere && !string.IsNullOrEmpty(s.ReduxSettingsProblem)) v.Problems.Add(ReduxMessage(s.ReduxSettingsProblem));

            // The Δv: a short tank is no refusal (the vessel is committed, Land's burn is still its best use), the player is told.
            if (double.IsNaN(s.DeltaVMps)) v.Warnings.Add(NoDvFigureWarning);
            else if (!double.IsInfinity(s.DeltaVMps) && !double.IsNaN(s.LandingReserveMps) && s.DeltaVMps < s.LandingReserveMps)
                v.Warnings.Add(LowDvWarning(s.DeltaVMps, s.LandingReserveMps));

            v.May = v.Problems.Count == 0;
            v.Reason = v.May ? null : v.Problems[0];
            // NoAtmosphere is only "the" reason when nothing else is wrong with the vessel itself.
            if (v.NoAtmosphere && v.Problems.Count > 1 && v.Problems[0] != NoAtmosphereMessage(s.BodyName)) v.NoAtmosphere = false;
            return v;
        }

        public static bool ValidPlace(double lat, double lon) =>
            !double.IsNaN(lat) && !double.IsInfinity(lat) && !double.IsNaN(lon) && !double.IsInfinity(lon) && Math.Abs(lat) <= 90;
    }
}
