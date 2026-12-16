using System;
using KSP.Sim;

namespace SkySpaceAgency.Landing.Braking
{
    // End of a propulsive landing, below FinalHeight: stand up, lean against the horizontal drift
    // to cancel it, and never cut the thrust only because SAS lags behind.
    public static class FinalDescent
    {
        public const double FinalHeight = 50;      // m above the ground
        public const double TiltGain = 1.0;        // k in atan(k * v_h / g)
        public const double MaxTiltDegrees = 15;
        public const double MinContactSpeed = 0.5; // m/s
        // Below this horizontal speed (m/s) there is no meaningful drift direction.
        const double MinHorizontalSpeed = 1e-6;

        // The lean fades out near the ground so the legs meet it upright. `height` is the pilot's altitude, which
        // still reads about 10 m at contact on a booster this size (the reading is of the vessel, not of its feet).
        public const double LeanFadeStartHeight = 30, LeanFadeEndHeight = 12, MinTiltDegrees = 2;

        public static bool IsFinal(double height) => height < FinalHeight;

        // The most the thrust may lean at this height: MaxTiltDegrees up to LeanFadeStartHeight, MinTiltDegrees
        // from LeanFadeEndHeight down, straight in between. NaN height: MaxTiltDegrees.
        public static double TiltCap(double height)
        {
            if (double.IsNaN(height) || height >= LeanFadeStartHeight)
                return MaxTiltDegrees;
            if (height <= LeanFadeEndHeight)
                return MinTiltDegrees;
            double along = (height - LeanFadeEndHeight) / (LeanFadeStartHeight - LeanFadeEndHeight);
            return MinTiltDegrees + (MaxTiltDegrees - MinTiltDegrees) * along;
        }

        // Tilt off the vertical, in degrees: atan(k * v_h / g), at most MaxTiltDegrees.
        // 0 (straight up) on unknown inputs; the cap when there is no gravity.
        public static double TiltDegrees(double horizontalSpeed, double gravity, double height = double.NaN)
        {
            if (double.IsNaN(horizontalSpeed) || double.IsNaN(gravity) || !(horizontalSpeed > MinHorizontalSpeed))
                return 0;
            double cap = TiltCap(height);
            if (!(gravity > 0))
                return cap;
            double degrees = Math.Atan(TiltGain * horizontalSpeed / gravity) * 180 / Math.PI;
            return Math.Min(degrees, cap);
        }

        // Unit thrust direction: up, tilted by TiltDegrees against the horizontal part of the
        // surface velocity. All vectors in the same frame; up need not be unit.
        public static Vector3d AimDirection(Vector3d up, Vector3d surfaceVelocity, double gravity, double height = double.NaN)
        {
            Vector3d upUnit = up.normalized;
            Vector3d horizontal = surfaceVelocity - upUnit * Vector3d.Dot(surfaceVelocity, upUnit);
            double speed = horizontal.magnitude;
            double tilt = TiltDegrees(speed, gravity, height) * Math.PI / 180;
            if (tilt == 0)
                return upUnit;
            Vector3d drift = horizontal * (1 / speed);
            return upUnit * Math.Cos(tilt) - drift * Math.Sin(tilt);
        }

        // The descent profile of the last metres: one steady deceleration (DescentDecel) from wherever the burn hands over down to
        // EndSpeed, reached StopMargin above the ground, then EndSpeed to the ground. `contactReading` is what the pilot's
        // altitude reads once the vessel stands on the ground (about 9.7 m on the test booster: it is a reading of the vessel,
        // not of its feet). There is no plateau: the speed only goes down.
        public const double DescentDecel = 1.0;      // m/s²
        public const double EndSpeed = 1.0;          // m/s, at most (the player's touch-down speed, when lower)
        public const double StopMargin = 2.0;        // m above the contact reading
        public const double DefaultContactReading = 9.7;

        public static double EndSpeedFor(double touchDownSpeed) =>
            Math.Min(EndSpeed, ContactSpeed(touchDownSpeed));

        public static double StopHeight(double contactReading) =>
            (double.IsNaN(contactReading) ? DefaultContactReading : contactReading) + StopMargin;

        // The speed the profile wants at this altitude reading.
        public static double ProfileSpeed(double height, double contactReading, double endSpeed)
        {
            double above = height - StopHeight(contactReading);
            return endSpeed + (above > 0 ? Math.Sqrt(2 * DescentDecel * above) : 0);
        }

        // The deceleration to add to the hover thrust: the profile's own, in full when the vessel is at or above the profile,
        // fading out over a metre per second under it (a vessel well under it holds its speed until the profile comes down).
        public static double ProfileDecel(double height, double contactReading, double speedError)
        {
            if (double.IsNaN(height) || double.IsNaN(speedError) || height <= StopHeight(contactReading))
                return 0;
            return DescentDecel * Math.Max(0, Math.Min(1, speedError + 1));
        }

        // How much slower than its speed profile the vessel may be before the throttle goes under the hover thrust, in m/s
        // of speed error: it then picks the speed back up at no more than this many m/s². Catching up fully made the
        // booster brake to a near stop, speed up, then brake again.
        public const double MaxCatchUp = 0.25;

        // The speed error (wanted from the profile, positive = too fast) the throttle acts on in the final descent.
        public static double ThrottleError(double speedError) => double.IsNaN(speedError) ? 0 : Math.Max(speedError, -MaxCatchUp);

        // Share of the computed throttle to apply when the vessel points alignmentErrorDegrees
        // away from the aim: cos(error), 0 from 90° on (or when unknown).
        public static double ThrustFactor(double alignmentErrorDegrees)
        {
            if (double.IsNaN(alignmentErrorDegrees))
                return 0;
            return Math.Max(0, Math.Cos(alignmentErrorDegrees * Math.PI / 180));
        }

        // Target speed at contact: the player's touch-down speed, never below MinContactSpeed,
        // or a touch-down speed of 0 would hover instead of landing.
        public static double ContactSpeed(double touchDownSpeed)
        {
            if (double.IsNaN(touchDownSpeed))
                return MinContactSpeed;
            return Math.Max(touchDownSpeed, MinContactSpeed);
        }
    }
}
