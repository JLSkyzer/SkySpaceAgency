using System;

namespace SkySpaceAgency.Landing
{
    /// <summary>The sideways steering of the landing burn: arrive over the target and have no sideways speed left, both at the end
    /// of the braking. The former rule asked for a speed toward the target on top of killing the speed it had: with much speed
    /// left, the braking took the whole tilt and the cross error stayed until the last seconds (landed about 200 m off).</summary>
    public static class LandingSteeringLaw
    {
        /// <summary>Below this height, or with less than this left of the braking, the sideways speed is only stopped.</summary>
        public const double settle_height_m = 120, settle_time_s = 4;
        const double settle_response_s = 2;
        // Settling still leans toward a target that is close, gently.
        const double settle_pull_per_s2 = 0.08, settle_pull_max = 1.5;

        /// <summary>The tilt the burn may use: more while high, little near the ground.</summary>
        public const double high_tilt_deg = 30, low_tilt_deg = 10, high_tilt_above_m = 600, low_tilt_below_m = 100;
        /// <summary>A vessel that does not follow its aim gets no more than this.</summary>
        public const double unheld_tilt_deg = 15, unheld_error_deg = 10;

        public static double MaxTiltDeg(double height_m, double pointing_error_deg)
        {
            double f = Math.Max(0, Math.Min(1, (height_m - low_tilt_below_m) / (high_tilt_above_m - low_tilt_below_m)));
            double tilt = low_tilt_deg + (high_tilt_deg - low_tilt_deg) * f;
            return pointing_error_deg > unheld_error_deg ? Math.Min(tilt, unheld_tilt_deg) : tilt;
        }

        /// <summary>One horizontal axis of the sideways acceleration wanted: `distance` to the target along it, `speed` along it,
        /// time left of the braking.</summary>
        public static double Accel(double distance, double speed, double time_left_s, double height_m)
        {
            if (height_m <= settle_height_m || time_left_s <= settle_time_s)
                return -speed / settle_response_s
                    + Math.Max(-settle_pull_max, Math.Min(settle_pull_max, distance * settle_pull_per_s2));
            return 6 * distance / (time_left_s * time_left_s) - 4 * speed / time_left_s;
        }
    }
}
