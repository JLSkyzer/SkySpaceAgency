using UnityEngine;

namespace SkySpaceAgency.Lift
{
    /// <summary>
    /// The Guided ascent's rules as pure functions, shared by the pilot (Ascent, LiftAscentPath,
    /// LiftSettings, AscentControllerBase) and by the ascent predictor (GuidedProfile), so a forecast
    /// flies what the player flies. Altitudes and apoapsides in km, above sea level.
    /// </summary>
    public static class GuidedAscentRules
    {
        /// <summary>The blend of the pilot's apoapsis rate estimate, per frame.</summary>
        public const float PilotRateBlend = 0.1f;
        /// <summary>Below this throttle the pilot does not measure the rate (and resets it).</summary>
        public const float MinRateThrottle = 0.1f;

        /// <summary>The altitude of a pitch point: <paramref name="ratio"/> of the way from the start altitude to the target.</summary>
        public static float RotateAltitudeKm(float startKm, float targetKm, float ratio) => Mathf.Lerp(startKm, targetKm, ratio);

        /// <summary>The pitch (degrees above the horizon): 90 up to the start altitude, then down to 45 at the mid altitude and to 1
        /// at the end altitude.</summary>
        public static float Elevation(float altitudeKm, float startKm, float midKm, float endKm)
        {
            if (altitudeKm < startKm)
                return 90;
            if (altitudeKm < midKm)
                return Mathf.Lerp(90, 45, Mathf.InverseLerp(startKm, midKm, altitudeKm));
            return Mathf.Lerp(45, 1, Mathf.InverseLerp(midKm, endKm, altitudeKm));
        }

        /// <summary>The ascent burn is over: the apoapsis is within the end error of the target.</summary>
        public static bool AscentDone(float remainingApKm, float endErrorKm) => remainingApKm <= endErrorKm;

        /// <summary>Full (max) throttle until the apoapsis would reach the target in under a second, then proportionally less.
        /// <paramref name="apRate"/> is the apoapsis rise per second of full throttle (km/s).</summary>
        public static float Throttle(float remainingApKm, float apRate, float maxThrottle)
        {
            if (apRate <= 0)
                return maxThrottle;
            float throttle = remainingApKm / apRate;
            return throttle > maxThrottle ? maxThrottle : throttle;
        }

        /// <summary>The new apoapsis rate estimate from the rise over <paramref name="seconds"/> at <paramref name="throttle"/>,
        /// blended into the previous one; 0 when the throttle is too low to measure.</summary>
        public static float ApRate(float previous, float deltaApKm, float seconds, float throttle, float blend)
        {
            if (throttle > MinRateThrottle && seconds != 0)
            {
                float measured = deltaApKm / (seconds * throttle);
                return Mathf.Lerp(previous, measured, blend);
            }
            return 0;
        }
    }

    /// <summary>The player's Guided ascent as numbers, for the ascent predictor.</summary>
    public sealed class GuidedProfile
    {
        public float start_km, mid_km, end_km;
        public float max_throttle = 1;

        /// <summary>The profile for a target apoapsis, the pitch points placed as LiftSettings places them.</summary>
        public static GuidedProfile For(float startKm, float midRatio, float endRatio, float targetKm, float maxThrottle) => new GuidedProfile
        {
            start_km = startKm,
            mid_km = GuidedAscentRules.RotateAltitudeKm(startKm, targetKm, midRatio),
            end_km = GuidedAscentRules.RotateAltitudeKm(startKm, targetKm, endRatio),
            max_throttle = maxThrottle,
        };

        public float Elevation(float altitudeKm) => GuidedAscentRules.Elevation(altitudeKm, start_km, mid_km, end_km);
    }
}
