using System;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>Which return the booster flies, from where the chosen place lies against its no-burn impact point.</summary>
    public enum ReturnCaseKind
    {
        /// <summary>No verdict: bad input, or "no previous case" when used as the previous result.</summary>
        Invalid = 0,
        /// <summary>The place is behind the impact point: flip and burn backwards.</summary>
        Boostback,
        /// <summary>The place is within the near band of the impact point (a barge downrange): entry burn, steering and landing burn only.</summary>
        None,
        /// <summary>The place is beyond the near band: a short forward burn, no reversal.</summary>
        Forward,
    }

    /// <summary>Thresholds of the case choice. All metres.</summary>
    public class ReturnCaseSettings
    {
        /// <summary>Along-track half band around the impact point inside which no boostback is flown.</summary>
        public double NearBandMetres = 5000;
        /// <summary>Cross-track distance above which the case also needs a lateral correction.</summary>
        public double CrossTrackLimitMetres = 10000;
        /// <summary>Dead zone on every border: a value that has to cross the border by this much to change the answer.</summary>
        public double HysteresisMetres = 500;

        public bool IsValid =>
            IsFiniteNonNegative(NearBandMetres) && IsFiniteNonNegative(CrossTrackLimitMetres) && IsFiniteNonNegative(HysteresisMetres);

        static bool IsFiniteNonNegative(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0;
    }

    /// <summary>The answer of <see cref="ReturnCase.Decide(double, double, ReturnCaseResult, ReturnCaseSettings)"/>.
    /// Feed it back as the previous result of the next call to get the hysteresis.</summary>
    public readonly struct ReturnCaseResult
    {
        public readonly ReturnCaseKind Kind;
        /// <summary>Metres; positive = the place is beyond the impact point, in the direction of flight.</summary>
        public readonly double AlongTrackMetres;
        /// <summary>Metres, signed; positive = to the right of the direction of flight (see <see cref="ReturnCase.Split"/>).</summary>
        public readonly double CrossTrackMetres;
        /// <summary>True when the cross-track distance is above the limit: a lateral correction is needed whatever the case.</summary>
        public readonly bool NeedsLateralCorrection;
        public readonly string Reason;

        public ReturnCaseResult(ReturnCaseKind kind, double along, double cross, bool lateral, string reason)
        {
            Kind = kind; AlongTrackMetres = along; CrossTrackMetres = cross; NeedsLateralCorrection = lateral; Reason = reason ?? "";
        }

        public bool IsValid => Kind != ReturnCaseKind.Invalid;
        /// <summary>True when the case lights an engine before the entry (boostback or forward burn).</summary>
        public bool HasBoostPhase => Kind == ReturnCaseKind.Boostback || Kind == ReturnCaseKind.Forward;

        public override string ToString() => Kind + ": " + Reason;
    }

    /// <summary>Picks boostback / none / forward. Pure; nothing here throws, bad input gives <see cref="ReturnCaseKind.Invalid"/>.</summary>
    public static class ReturnCase
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Splits the offset from the impact point to the place into along-track and cross-track metres.
        /// Along-track is measured on the horizontal direction of flight (the flight direction with its component along
        /// <paramref name="up"/> removed). Cross-track is positive to the right of the flight direction, which is
        /// <c>forward x up</c> in a right-handed frame; a caller in a left-handed frame flips the sign.
        /// False when an input is not finite or the flight direction has no horizontal part.</summary>
        public static bool Split(Vec3 impactToPlace, Vec3 flightDirection, Vec3 up, out double along, out double cross)
        {
            along = double.NaN; cross = double.NaN;
            if (!impactToPlace.IsFinite || !flightDirection.IsFinite || !up.IsFinite) return false;
            Vec3 u = up.Normalized;
            if (u.LengthSquared <= 0) return false;
            Vec3 forward = flightDirection - u * Vec3.Dot(flightDirection, u);
            forward = forward.Normalized;
            if (forward.LengthSquared <= 0) return false;
            Vec3 right = Vec3.Cross(forward, u).Normalized;
            along = Vec3.Dot(impactToPlace, forward);
            cross = Vec3.Dot(impactToPlace, right);
            return true;
        }

        /// <summary>First call: no previous result.</summary>
        public static ReturnCaseResult Decide(double alongTrackMetres, double crossTrackMetres) =>
            Decide(alongTrackMetres, crossTrackMetres, default(ReturnCaseResult), null);

        /// <summary>The case for an offset of (<paramref name="alongTrackMetres"/>, <paramref name="crossTrackMetres"/>) between the
        /// no-burn impact point and the place. <paramref name="previous"/> is the last result (default = none yet): on a border the
        /// previous answer is kept until the value is past the border by the hysteresis.</summary>
        public static ReturnCaseResult Decide(double alongTrackMetres, double crossTrackMetres, ReturnCaseResult previous, ReturnCaseSettings settings)
        {
            if (settings == null) settings = new ReturnCaseSettings();
            if (!settings.IsValid)
                return Bad(alongTrackMetres, crossTrackMetres, "Return case settings are not valid numbers.");
            if (IsBad(alongTrackMetres) || IsBad(crossTrackMetres))
                return Bad(alongTrackMetres, crossTrackMetres, "The offset to the place is not a valid number.");

            double band = settings.NearBandMetres;
            double hyst = settings.HysteresisMetres;

            // Inside the band today? From None the band is wider by the hysteresis (harder to leave), from anything else
            // narrower (harder to enter). Never below zero.
            double halfBand = previous.Kind == ReturnCaseKind.Invalid ? band
                : previous.Kind == ReturnCaseKind.None ? band + hyst : Math.Max(0, band - hyst);

            ReturnCaseKind kind;
            if (Math.Abs(alongTrackMetres) <= halfBand) kind = ReturnCaseKind.None;
            else kind = alongTrackMetres < 0 ? ReturnCaseKind.Boostback : ReturnCaseKind.Forward;

            // Lateral correction, same idea: leaving "needs it" takes the hysteresis.
            double limit = settings.CrossTrackLimitMetres;
            double lateralLimit = !previous.IsValid ? limit
                : previous.NeedsLateralCorrection ? Math.Max(0, limit - hyst) : limit + hyst;
            bool lateral = Math.Abs(crossTrackMetres) > lateralLimit;

            return new ReturnCaseResult(kind, alongTrackMetres, crossTrackMetres, lateral, Explain(kind, alongTrackMetres, crossTrackMetres, lateral, band, limit));
        }

        static ReturnCaseResult Bad(double along, double cross, string reason) =>
            new ReturnCaseResult(ReturnCaseKind.Invalid, along, cross, false, reason);

        static bool IsBad(double v) => double.IsNaN(v) || double.IsInfinity(v);

        static string Explain(ReturnCaseKind kind, double along, double cross, bool lateral, double band, double limit)
        {
            string text;
            switch (kind)
            {
                case ReturnCaseKind.Boostback:
                    text = string.Format(Inv, "The place is {0} km behind the impact point: flip and boost back.", Km(Math.Abs(along)));
                    break;
                case ReturnCaseKind.Forward:
                    text = string.Format(Inv, "The place is {0} km beyond the impact point (more than {1} km): short forward burn, no reversal.", Km(along), Km(band));
                    break;
                default:
                    text = string.Format(Inv, "The place is {0} km {1} the impact point (within {2} km): no boostback, entry burn, steering and landing burn only.",
                        Km(Math.Abs(along)), along < 0 ? "behind" : "beyond", Km(band));
                    break;
            }
            if (lateral)
                text += string.Format(Inv, " Cross-track {0} km {1} (limit {2} km): a lateral correction is needed.",
                    Km(Math.Abs(cross)), cross < 0 ? "left" : "right", Km(limit));
            return text;
        }

        static string Km(double metres) => (metres / 1000.0).ToString("0.0", Inv);
    }
}
