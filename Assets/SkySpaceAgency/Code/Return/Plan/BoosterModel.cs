using System;
using System.Globalization;

namespace SkySpaceAgency.Return.Plan
{
    /// <summary>What the booster has on board that decides whether it can be flown back (R3.1). Read by the game glue
    /// from the parts the separation stage drops; every flag is a fact the glue measured, not a guess.</summary>
    public readonly struct BoosterFlags
    {
        /// <summary>The booster holds a command part (a probe core or a pod).</summary>
        public readonly bool HasCommand;
        /// <summary>The command part has electric charge to run on (a battery, a generator, or a source in the booster).</summary>
        public readonly bool CommandPowered;
        /// <summary>The command part needs a crew member to give control (a pod, not a probe core).</summary>
        public readonly bool NeedsCrew;
        /// <summary>The booster holds a source of electric charge of its own (battery, solar panel, fuel cell...).</summary>
        public readonly bool HasEcSource;
        /// <summary>The booster has a way to steer: reaction wheels, RCS or a gimbal.</summary>
        public readonly bool HasControlTorque;

        public BoosterFlags(bool hasCommand, bool commandPowered, bool needsCrew, bool hasEcSource, bool hasControlTorque)
        {
            HasCommand = hasCommand; CommandPowered = commandPowered; NeedsCrew = needsCrew;
            HasEcSource = hasEcSource; HasControlTorque = hasControlTorque;
        }

        /// <summary>The booster can be flown without a person: a powered command part that needs no crew.</summary>
        public bool HasControlSource => HasCommand && CommandPowered && !NeedsCrew;
    }

    /// <summary>The booster as plain numbers: its dry mass, the propellant it holds, its engines' thrust and Isp (R3.1).
    /// Masses are in tonnes, thrust in kN, Isp in seconds (the units the game's Δv readout and AscentPredictor use, so kN / t is m/s²).
    /// Immutable. Bad numbers do not throw: <see cref="Create"/> gives a model with <see cref="IsValid"/> false and a
    /// <see cref="Problem"/>, whose numbers are all NaN, so nothing downstream can use it by mistake.</summary>
    public sealed class BoosterModel
    {
        public const double StandardGravity = 9.80665;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public bool IsValid { get; private set; }
        /// <summary>Why the model is not valid; null when it is.</summary>
        public string Problem { get; private set; }
        public double DryMassT { get; private set; } = double.NaN;
        /// <summary>The propellant held now (t).</summary>
        public double PropellantT { get; private set; } = double.NaN;
        /// <summary>Thrust of all the booster's engines at full throttle (kN, vacuum).</summary>
        public double ThrustKn { get; private set; } = double.NaN;
        /// <summary>Thrust-weighted mean vacuum Isp of the booster's engines (s).</summary>
        public double IspS { get; private set; } = double.NaN;
        public int EngineCount { get; private set; }
        public BoosterFlags Flags { get; private set; }

        BoosterModel() { }

        public double WetMassT => IsValid ? DryMassT + PropellantT : double.NaN;
        /// <summary>Effective exhaust velocity, Isp x g0 (m/s).</summary>
        public double ExhaustVelocity => IsValid ? IspS * StandardGravity : double.NaN;
        public bool HasControlSource => IsValid && Flags.HasControlSource;

        public static BoosterModel Create(double dryMassT, double propellantT, double thrustKn, double ispS, int engineCount, BoosterFlags flags)
        {
            string problem = null;
            if (!IsPositive(dryMassT)) problem = "invalid booster dry mass (" + F(dryMassT) + " t)";
            else if (IsBad(propellantT) || propellantT < 0) problem = "invalid booster propellant (" + F(propellantT) + " t)";
            else if (engineCount < 1) problem = "the booster has no engine";
            else if (!IsPositive(thrustKn)) problem = "the booster engines give no thrust (" + F(thrustKn) + " kN)";
            else if (!IsPositive(ispS)) problem = "invalid booster Isp (" + F(ispS) + " s)";
            if (problem != null)
                return new BoosterModel { IsValid = false, Problem = problem, Flags = flags, EngineCount = engineCount < 0 ? 0 : engineCount };
            return new BoosterModel
            {
                IsValid = true, DryMassT = dryMassT, PropellantT = propellantT, ThrustKn = thrustKn, IspS = ispS,
                EngineCount = engineCount, Flags = flags,
            };
        }

        /// <summary>The same booster holding <paramref name="propellantT"/> (a measured value in flight). A bad value gives an invalid model.</summary>
        public BoosterModel WithPropellant(double propellantT)
        {
            if (!IsValid) return this;
            return Create(DryMassT, propellantT, ThrustKn, IspS, EngineCount, Flags);
        }

        /// <summary>The booster's own Δv with the propellant it holds now (m/s). NaN when invalid.</summary>
        public double AloneDv() => AloneDv(PropellantT);

        /// <summary>Isp x g0 x ln(m_wet / m_dry) for <paramref name="propellantT"/> tonnes of propellant (m/s). 0 for none. NaN for a bad value or an invalid model.</summary>
        public double AloneDv(double propellantT)
        {
            if (!IsValid || IsBad(propellantT) || propellantT < 0) return double.NaN;
            return ExhaustVelocity * Math.Log((DryMassT + propellantT) / DryMassT);
        }

        /// <summary>Propellant used per second at <paramref name="throttle"/> (0..1, clamped), in t/s. NaN for a bad throttle or an invalid model.</summary>
        public double MassFlow(double throttle = 1.0)
        {
            if (!IsValid || IsBad(throttle)) return double.NaN;
            double t = Math.Max(0, Math.Min(1, throttle));
            return t * ThrustKn / ExhaustVelocity;
        }

        /// <summary>The propellant left after burning for <paramref name="seconds"/> at <paramref name="throttle"/>, never below 0 (t).
        /// NaN for a negative or bad time or throttle, or an invalid model.</summary>
        public double PropellantAfter(double seconds, double throttle = 1.0)
        {
            if (!IsValid || IsBad(seconds) || seconds < 0) return double.NaN;
            double flow = MassFlow(throttle);
            if (IsBad(flow)) return double.NaN;
            return Math.Max(0, PropellantT - flow * seconds);
        }

        /// <summary>The propellant (t) that gives <paramref name="dvMps"/> on top of the dry mass. NaN for a negative or bad Δv or an invalid model.</summary>
        public double PropellantForDv(double dvMps)
        {
            if (!IsValid || IsBad(dvMps) || dvMps < 0) return double.NaN;
            return DryMassT * (Math.Exp(dvMps / ExhaustVelocity) - 1.0);
        }

        /// <summary>Thrust over weight at landing: all the engines at full throttle, with the dry mass plus the propellant that holds
        /// <paramref name="landingDvMps"/>, on a surface of gravity <paramref name="surfaceGravity"/> (m/s²). NaN for a bad input.</summary>
        public double LandingTwr(double landingDvMps, double surfaceGravity)
        {
            if (!IsValid || !IsPositive(surfaceGravity)) return double.NaN;
            double reserve = PropellantForDv(landingDvMps);
            if (IsBad(reserve)) return double.NaN;
            return ThrustKn / ((DryMassT + reserve) * surfaceGravity);
        }

        public override string ToString() => IsValid
            ? string.Format(Inv, "booster dry {0:0.00} t + {1:0.00} t propellant, {2:0} kN, Isp {3:0} s, {4} engine(s) -> {5:0} m/s",
                DryMassT, PropellantT, ThrustKn, IspS, EngineCount, AloneDv())
            : "booster model not valid: " + Problem;

        static bool IsBad(double v) => double.IsNaN(v) || double.IsInfinity(v);
        static bool IsPositive(double v) => !IsBad(v) && v > 0;
        static string F(double v) => v.ToString(Inv);
    }
}
