using System;

namespace SkySpaceAgency.Return.Pilot.Game
{
    /// <summary>
    /// Pure mapping from the raw flags of one game engine (Data_Engine, Redux 26w47a) to the rules'
    /// <see cref="EngineInfo"/>. No game type here, so it is tested in the editor; <see cref="EngineService"/> does the reading.
    ///
    /// What the game exposes and what is assumed (read in the decompiled Data_Engine / PartComponentModule_Engine):
    ///  - exposed: EngineIgnited, EngineShutdown (set only when the mode has allowRestart == false), allowRestart,
    ///    allowShutdown, minThrust / maxThrust of the current mode, thrust limiter, current thrust;
    ///  - NOT exposed: an ignition counter. A restartable engine is therefore unlimited (-1); an engine without
    ///    restart has exactly one run (1 before it is lit, 0 once lit or once shut down);
    ///  - NOT exposed: any ullage requirement. <see cref="EngineInfo.NeedsUllage"/> is always false.
    /// </summary>
    public static class EngineReadMapping
    {
        /// <summary>The engine thrusts when ignited and not shut down for good (BurndV.IsActive's definition).</summary>
        public static bool IsLit(bool ignited, bool shutdownForGood) => ignited && !shutdownForGood;

        /// <summary>
        /// See <see cref="EngineInfo.IgnitionsLeft"/>. For a lit engine the count is "after the current run".
        /// Restartable: -1. No restart: 1 while it has never run (not lit, not shut down), else 0.
        /// </summary>
        public static int IgnitionsLeft(bool lit, bool shutdownForGood, bool allowRestart)
        {
            if (allowRestart) return -1;
            if (lit || shutdownForGood) return 0;
            return 1;
        }

        /// <summary>Lowest throttle (0..1) from the mode's minimum and maximum thrust (the ratio the game uses: ThrottleMin).</summary>
        public static double MinThrustFraction(double modeMinThrustKn, double modeMaxThrustKn)
        {
            if (double.IsNaN(modeMinThrustKn) || double.IsNaN(modeMaxThrustKn)) return 0;
            if (!(modeMaxThrustKn > 0) || double.IsInfinity(modeMaxThrustKn)) return 0;
            if (!(modeMinThrustKn > 0)) return 0;
            double f = modeMinThrustKn / modeMaxThrustKn;
            return f > 1 ? 1 : f;
        }

        /// <summary>
        /// One engine for the rules. <paramref name="fullThrustKn"/>: the thrust at full throttle under the conditions chosen by
        /// the caller (NaN or negative = unknown: the mode's maximum is used).
        /// </summary>
        public static EngineInfo ToInfo(string id, bool ignited, bool shutdownForGood, bool allowRestart,
            double modeMinThrustKn, double modeMaxThrustKn, double fullThrustKn)
        {
            bool lit = IsLit(ignited, shutdownForGood);
            double max = fullThrustKn;
            if (double.IsNaN(max) || double.IsInfinity(max) || max < 0)
                max = (!double.IsNaN(modeMaxThrustKn) && !double.IsInfinity(modeMaxThrustKn) && modeMaxThrustKn > 0) ? modeMaxThrustKn : 0;
            return new EngineInfo(id, lit, allowRestart, IgnitionsLeft(lit, shutdownForGood, allowRestart),
                MinThrustFraction(modeMinThrustKn, modeMaxThrustKn), max, needsUllage: false);
        }
    }

    /// <summary>
    /// Time the total thrust has been steady, for the ullage rule ("how long since the engines were pushing the propellant
    /// down"). Thrust is steady while it stays within <see cref="BandFraction"/> of the value that started the window and
    /// above <see cref="MinThrustKn"/>; leaving the band (or dropping to nothing) starts a new window. Pure.
    /// </summary>
    public sealed class ThrustSettleTracker
    {
        public double BandFraction { get; }
        public double MinThrustKn { get; }

        bool has_anchor;
        double anchor_kn, anchor_ut, last_ut = double.NaN;
        bool has_thrust_start;
        double thrust_start_ut;

        public ThrustSettleTracker(double bandFraction = 0.10, double minThrustKn = 0.5)
        {
            BandFraction = bandFraction > 0 ? bandFraction : 0.10;
            MinThrustKn = minThrustKn > 0 ? minThrustKn : 0.5;
        }

        /// <summary>Seconds the thrust has been steady (0 when there is none).</summary>
        public double SettledSeconds { get; private set; }

        /// <summary>Seconds the thrust has been above the minimum without a break (it may have changed level meanwhile).</summary>
        public double ThrustingSeconds { get; private set; }

        public void Reset()
        {
            has_anchor = false;
            has_thrust_start = false;
            last_ut = double.NaN;
            SettledSeconds = 0;
            ThrustingSeconds = 0;
        }

        public void Update(double ut, double thrustKn)
        {
            if (double.IsNaN(ut) || double.IsInfinity(ut)) return;
            if (!double.IsNaN(last_ut) && ut < last_ut)
                Reset(); // time went backwards (quickload, revert)
            last_ut = ut;
            if (double.IsNaN(thrustKn) || double.IsInfinity(thrustKn) || thrustKn < MinThrustKn)
            {
                has_anchor = false;
                has_thrust_start = false;
                SettledSeconds = 0;
                ThrustingSeconds = 0;
                return;
            }
            if (!has_thrust_start)
            {
                has_thrust_start = true;
                thrust_start_ut = ut;
            }
            if (!has_anchor || Math.Abs(thrustKn - anchor_kn) > BandFraction * anchor_kn)
            {
                has_anchor = true;
                anchor_kn = thrustKn;
                anchor_ut = ut;
            }
            SettledSeconds = ut - anchor_ut;
            ThrustingSeconds = ut - thrust_start_ut;
        }
    }
}
