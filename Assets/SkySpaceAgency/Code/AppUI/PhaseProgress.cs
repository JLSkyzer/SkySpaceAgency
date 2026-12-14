using System;

namespace SkySpaceAgency.AppUI
{
    /// <summary>
    /// How far through the timeline's current phase the run is, from 0 to 1, out of values read from
    /// the game. Inside one phase (one key) it never goes backwards; a new key starts again from 0
    /// and from that phase's own first value. NaN and infinities count as "not known" (0). Pure,
    /// tested in EditMode.
    /// </summary>
    public sealed class PhaseProgress
    {
        string _phase;
        double _start = double.NaN;
        float _max;

        public float Value => _max;

        /// <summary>No phase: the next call starts over.</summary>
        public void Reset()
        {
            _phase = null;
            _start = double.NaN;
            _max = 0;
        }

        /// <summary>The fraction itself, when the phase's own values give it.</summary>
        public float Set(string phase, double fraction)
        {
            Enter(phase);
            _max = Math.Max(_max, Clamp(fraction));
            return _max;
        }

        /// <summary>From the value first seen in this phase toward the value the phase ends at.</summary>
        public float Toward(string phase, double value, double end)
        {
            Start(phase, value);
            return Set(phase, Between(_start, value, end));
        }

        /// <summary>
        /// The change since the value first seen in this phase, out of the change the phase takes
        /// (negative for a value that falls, such as the Δv left in the tanks).
        /// </summary>
        public float Over(string phase, double value, double change)
        {
            Start(phase, value);
            return Set(phase, Between(_start, value, _start + change));
        }

        void Start(string phase, double value)
        {
            Enter(phase);
            if (!Finite(_start) && Finite(value)) _start = value;
        }

        void Enter(string phase)
        {
            if (phase == _phase) return;
            Reset();
            _phase = phase;
        }

        static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        public static float Clamp(double fraction) => Finite(fraction) ? (float)Math.Max(0, Math.Min(1, fraction)) : 0;

        /// <summary>Where value is from start to end (0 when either is unknown or they are the same).</summary>
        public static float Between(double start, double value, double end)
        {
            double span = end - start;
            if (!Finite(span) || !Finite(value) || Math.Abs(span) < 1e-6) return 0;
            return Clamp((value - start) / span);
        }

        /// <summary>
        /// A step that waits (warp, coast) and then burns: the wait fills the first half of its
        /// segment, the burn the second. A step without a burn is all wait.
        /// </summary>
        public static float WaitThenBurn(float waited, float burned, bool hasBurn)
        {
            if (!hasBurn) return Clamp(waited);
            return burned > 0.02f ? 0.5f + 0.5f * Clamp(burned) : 0.5f * Clamp(waited);
        }
    }

    /// <summary>
    /// A step that waits for its burn and then makes it, when the tab only knows the burn's time and
    /// size: the wait by the clock, the burn by the Δv gone from the tanks since the step began.
    /// </summary>
    public sealed class BurnStepProgress
    {
        readonly PhaseProgress _waited = new(), _spent = new(), _step = new();

        public float Value => _step.Value;

        public void Reset()
        {
            _waited.Reset();
            _spent.Reset();
            _step.Reset();
        }

        /// <summary>burnUT: when the step's burn is due; burnDv: its size (under 0.5 m/s: no burn);
        /// tanksDv: the Δv left in the vessel now. NaN: not known.</summary>
        public float Update(string key, double now, double burnUT, double tanksDv, double burnDv)
        {
            bool burns = burnDv > 0.5;
            float waited = _waited.Toward(key, now, burnUT);
            float spent = burns ? _spent.Over(key, tanksDv, -burnDv) : 0;
            return _step.Set(key, PhaseProgress.WaitThenBurn(waited, spent, burns));
        }
    }
}
