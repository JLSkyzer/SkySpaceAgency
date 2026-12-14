using System;

namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>The small push of the booster's engine during the flip (the gimbal helps the turn), sized for the engine and the booster:
    /// an acceleration to give rather than a fixed share of the throttle, raised while the nose still turns too slowly.</summary>
    public sealed class FlipAssist
    {
        /// <summary>The acceleration the push gives to start with.</summary>
        public const double BaseAccel = 9;
        public const double MaxThrottle = 0.35, MinCommand = 0.01;
        /// <summary>An engine that cannot throttle below this share of its thrust gives no push (rotation only).</summary>
        public const double MaxEngineMinFraction = 0.5;
        /// <summary>After this long, a nose still far off and turning slowly gets more push, checked every <see cref="CheckEveryS"/>.</summary>
        public const double SlowAfterS = 6, CheckEveryS = 4, SlowRateDps = 6, FarDeg = 30, Raise = 1.5;

        double startS = double.NaN, sampleS = double.NaN, sampleDeg = double.NaN;

        /// <summary>The throttle command for now; 0: no push.</summary>
        public double Throttle { get; private set; }

        /// <summary>The turn rate last measured, degrees per second (NaN before the first measure).</summary>
        public double RateDps { get; private set; } = double.NaN;

        /// <summary>The command that gives <see cref="BaseAccel"/> (the game maps 0..1 between the engines' minimum and maximum thrust);
        /// 0 when no small push is possible.</summary>
        public static double BaseThrottle(double minThrustKn, double maxThrustKn, double massT)
        {
            if (!(maxThrustKn > 0) || !(massT > 0) || !(minThrustKn >= 0) || double.IsInfinity(maxThrustKn) || double.IsInfinity(massT)) return 0;
            if (minThrustKn / maxThrustKn > MaxEngineMinFraction) return 0;
            double command = (BaseAccel * massT - minThrustKn) / (maxThrustKn - minThrustKn);
            return Math.Max(MinCommand, Math.Min(MaxThrottle, command));
        }

        public void Begin(double baseThrottle)
        {
            Throttle = baseThrottle > 0 ? Math.Min(MaxThrottle, baseThrottle) : 0;
            startS = sampleS = sampleDeg = RateDps = double.NaN;
        }

        /// <summary>Every frame of the flip. <paramref name="pushing"/>: the engine is allowed to push (a shut gate measures nothing).</summary>
        public double Step(double nowS, double errorDeg, bool pushing)
        {
            if (Throttle <= 0) return 0;
            if (!pushing || double.IsNaN(errorDeg) || double.IsNaN(nowS))
            {
                sampleS = sampleDeg = double.NaN;
                return Throttle;
            }
            if (double.IsNaN(startS)) startS = nowS;
            if (double.IsNaN(sampleS) || nowS < sampleS)
            {
                sampleS = nowS;
                sampleDeg = errorDeg;
                return Throttle;
            }
            double dt = nowS - sampleS;
            if (dt < CheckEveryS) return Throttle;
            RateDps = (sampleDeg - errorDeg) / dt;
            if (nowS - startS >= SlowAfterS && errorDeg > FarDeg && RateDps < SlowRateDps)
                Throttle = Math.Min(MaxThrottle, Throttle * Raise);
            sampleS = nowS;
            sampleDeg = errorDeg;
            return Throttle;
        }
    }
}
