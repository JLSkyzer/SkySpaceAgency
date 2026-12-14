using System;

namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>The small push of the booster's engine during the flip (the gimbal helps the turn), sized for the engine and the
    /// booster: an acceleration to give rather than a fixed share of the throttle. It never grows (the turn rate is the attitude
    /// controller's: more thrust does not turn faster) and stops once it has spent its Δv.</summary>
    public sealed class FlipAssist
    {
        /// <summary>The acceleration the push gives.</summary>
        public const double PushAccel = 4;
        public const double MaxThrottle = 0.15, MinCommand = 0.01;
        /// <summary>An engine that cannot throttle below this share of its thrust gives no push (rotation only).</summary>
        public const double MaxEngineMinFraction = 0.5;
        /// <summary>The Δv the push may spend in one flip, and the longest step counted at once.</summary>
        public const double MaxDvMps = 100, MaxStepS = 0.5;

        double lastS = double.NaN, accel;

        /// <summary>The throttle command for now; 0: no push.</summary>
        public double Throttle { get; private set; }

        /// <summary>Δv spent by the push so far, m/s.</summary>
        public double SpentMps { get; private set; }

        /// <summary>The command that gives <see cref="PushAccel"/> (the game maps 0..1 between the engines' minimum and maximum
        /// thrust); 0 when no small push is possible.</summary>
        public static double BaseThrottle(double minThrustKn, double maxThrustKn, double massT)
        {
            if (!(maxThrustKn > 0) || !(massT > 0) || !(minThrustKn >= 0) || double.IsInfinity(maxThrustKn) || double.IsInfinity(massT)) return 0;
            if (minThrustKn / maxThrustKn > MaxEngineMinFraction) return 0;
            double command = (PushAccel * massT - minThrustKn) / (maxThrustKn - minThrustKn);
            return Math.Max(MinCommand, Math.Min(MaxThrottle, command));
        }

        /// <summary>The acceleration a command really gives (an engine with a high minimum pushes more than asked).</summary>
        public static double Accel(double command, double minThrustKn, double maxThrustKn, double massT) =>
            command > 0 && massT > 0 ? (minThrustKn + command * (maxThrustKn - minThrustKn)) / massT : 0;

        public void Begin(double command, double accelMps2 = PushAccel)
        {
            Throttle = command > 0 ? Math.Min(MaxThrottle, command) : 0;
            accel = accelMps2 > 0 && !double.IsInfinity(accelMps2) ? accelMps2 : PushAccel;
            lastS = double.NaN;
            SpentMps = 0;
        }

        /// <summary>Every frame of the flip. <paramref name="pushing"/>: the engine is allowed to push (a shut gate spends
        /// nothing).</summary>
        public double Step(double nowS, bool pushing)
        {
            if (Throttle <= 0) return 0;
            if (!pushing || double.IsNaN(nowS))
            {
                lastS = double.NaN;
                return Throttle;
            }
            if (!double.IsNaN(lastS) && nowS > lastS)
                SpentMps += accel * Math.Min(MaxStepS, nowS - lastS);
            lastS = nowS;
            if (SpentMps >= MaxDvMps) Throttle = 0;
            return Throttle;
        }
    }
}
