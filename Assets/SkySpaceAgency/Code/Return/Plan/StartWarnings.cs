using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Return.Plan
{
    /// <summary>A fact the game may or may not give.</summary>
    public enum FactState { Unknown = 0, No, Yes }

    public enum WarningKind
    {
        /// <summary>Something to know; the plan goes on.</summary>
        Info = 0,
        /// <summary>Something that may spoil the return; shown before launch, the plan goes on (R3 warns only).</summary>
        Warn,
        /// <summary>The plan cannot be built or measured; the run is refused before launch.</summary>
        Block,
    }

    public enum WarningCode
    {
        NoBoosterStage, BoosterInvalid, StageNotConfirmed,
        NoCommandPart, CommandNoPower, NeedsCrew, NoEcSource, NoControlTorque, NoCrossfeedInfo,
        RecoveryPointsOff, RecoveryPointsUnknown, SaveDelayLarge, SaveDelayUnknown, QuickLoadOff, QuickLoadUnknown,
    }

    public readonly struct StartWarning
    {
        public readonly WarningKind Kind;
        public readonly WarningCode Code;
        /// <summary>One line for the tab.</summary>
        public readonly string Text;
        /// <summary>The explanation, or empty.</summary>
        public readonly string Detail;

        public StartWarning(WarningKind kind, WarningCode code, string text, string detail = "")
        {
            Kind = kind; Code = code; Text = text ?? ""; Detail = detail ?? "";
        }

        public override string ToString() => Kind + ": " + Text;
    }

    /// <summary>Facts the start check lists warnings from. Everything defaults to "unknown".</summary>
    public sealed class StartFacts
    {
        /// <summary>A booster stage was proposed or chosen.</summary>
        public bool BoosterStageKnown;
        /// <summary>The stage was proposed by the plan and the player did not choose it.</summary>
        public bool StageOnlyProposed;
        /// <summary>The booster as measured; null or invalid blocks the plan.</summary>
        public BoosterModel Booster;
        /// <summary>Redux's "Create Recovery Points" setting.</summary>
        public FactState RecoveryPoints;
        /// <summary>Redux's stage-recovery save delay (s); NaN when unknown.</summary>
        public double SaveDelaySeconds = double.NaN;
        /// <summary>The game's AllowQuickLoad setting.</summary>
        public FactState AllowQuickLoad;
        /// <summary>The glue could read whether fuel crossfeed links the booster to the upper stack.</summary>
        public bool CrossfeedInfoKnown;
    }

    public sealed class StartWarningParams
    {
        /// <summary>A save delay above this (s) is warned about (Redux's default is 2 s).</summary>
        public double SaveDelayLimitSeconds = 5.0;
    }

    /// <summary>The warnings of the start check, in order: Block, then Warn, then Info (R3.1). Immutable, indexable.</summary>
    public sealed class StartWarningList : IReadOnlyList<StartWarning>
    {
        readonly List<StartWarning> items;
        internal StartWarningList(List<StartWarning> items) { this.items = items; }

        public int Count => items.Count;
        public StartWarning this[int index] => items[index];
        public IEnumerator<StartWarning> GetEnumerator() => items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();

        public bool HasBlock => Has(WarningKind.Block);
        public bool HasWarn => Has(WarningKind.Warn);
        public bool Has(WarningKind kind) { foreach (var w in items) if (w.Kind == kind) return true; return false; }
        public bool Has(WarningCode code) { foreach (var w in items) if (w.Code == code) return true; return false; }

        /// <summary>The text of the first Block, or null.</summary>
        public string FirstBlockText { get { foreach (var w in items) if (w.Kind == WarningKind.Block) return w.Text; return null; } }
    }

    /// <summary>The warnings the Lift start check shows before launch (R3.1). Pure; never throws.</summary>
    public static class StartWarnings
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public const string QuickLoadDetail =
            "With quick load off, a failed return attempt is final: the game cannot be reloaded to try the booster again, so a booster lost in the attempt stays lost.";

        public static StartWarningList Evaluate(StartFacts facts, StartWarningParams parameters = null)
        {
            parameters = parameters ?? new StartWarningParams();
            var list = new List<StartWarning>();
            if (facts == null)
            {
                list.Add(new StartWarning(WarningKind.Block, WarningCode.BoosterInvalid, "The return plan has nothing to check (no facts were read)."));
                return new StartWarningList(list);
            }

            if (!facts.BoosterStageKnown)
                list.Add(new StartWarning(WarningKind.Block, WarningCode.NoBoosterStage,
                    "No booster stage: no stage can be separated as a recoverable booster.",
                    "Choose the stage in the Lift tab, or fix what keeps the plan from proposing one."));
            else if (facts.StageOnlyProposed)
                list.Add(new StartWarning(WarningKind.Info, WarningCode.StageNotConfirmed,
                    "The booster stage was proposed by the plan, not chosen by you.",
                    "Check it in the Lift tab; choosing it yourself changes nothing else."));

            BoosterModel b = facts.Booster;
            if (b == null || !b.IsValid)
                list.Add(new StartWarning(WarningKind.Block, WarningCode.BoosterInvalid,
                    "The booster could not be measured: " + (b == null ? "no booster model" : b.Problem) + ".",
                    "Its dry mass, propellant, thrust and Isp come from the parts the separation stage drops."));
            else
            {
                BoosterFlags f = b.Flags;
                if (!f.HasCommand)
                    list.Add(new StartWarning(WarningKind.Warn, WarningCode.NoCommandPart,
                        "The booster has no command part: nothing can fly it back.",
                        "A probe core in the stage the booster drops gives it control."));
                else if (f.NeedsCrew)
                    list.Add(new StartWarning(WarningKind.Warn, WarningCode.NeedsCrew,
                        "The booster's command part needs a crew: it cannot fly itself.",
                        "Use a probe core on the booster, or expect to expend it."));
                else if (!f.CommandPowered)
                    list.Add(new StartWarning(WarningKind.Warn, WarningCode.CommandNoPower,
                        "The booster's command part has no electric charge of its own.",
                        "Add a battery to the stage the booster drops."));
                if (f.HasCommand && !f.HasEcSource)
                    list.Add(new StartWarning(WarningKind.Info, WarningCode.NoEcSource,
                        "The booster has no source of electric charge of its own (battery, panel, cell).",
                        "Its command part runs on what it holds when it separates."));
                if (!f.HasControlTorque)
                    list.Add(new StartWarning(WarningKind.Warn, WarningCode.NoControlTorque,
                        "The booster has nothing to steer with (reaction wheels, RCS or gimbal).",
                        "The flip and the landing need attitude control."));
            }
            if (!facts.CrossfeedInfoKnown)
                list.Add(new StartWarning(WarningKind.Info, WarningCode.NoCrossfeedInfo,
                    "Whether fuel crossfeed links the booster to the upper stack could not be read.",
                    "The plan measures the propellant in the booster's tanks, which covers crossfeed, but cannot warn about a draining link."));

            switch (facts.RecoveryPoints)
            {
                case FactState.No:
                    list.Add(new StartWarning(WarningKind.Warn, WarningCode.RecoveryPointsOff,
                        "Redux \"Create Recovery Points\" is off: no recovery point is saved for the booster.",
                        "The return can still be flown by hand after the separation; the automatic replay will not exist."));
                    break;
                case FactState.Unknown:
                    list.Add(new StartWarning(WarningKind.Info, WarningCode.RecoveryPointsUnknown,
                        "Whether Redux creates recovery points could not be read."));
                    break;
            }

            double delay = facts.SaveDelaySeconds;
            double limit = parameters.SaveDelayLimitSeconds;
            if (double.IsNaN(delay) || double.IsInfinity(delay) || delay < 0)
                list.Add(new StartWarning(WarningKind.Info, WarningCode.SaveDelayUnknown,
                    "Redux's recovery point save delay could not be read."));
            else if (!double.IsNaN(limit) && delay > limit)
                list.Add(new StartWarning(WarningKind.Warn, WarningCode.SaveDelayLarge,
                    string.Format(Inv, "Redux saves the recovery point {0:0.#} s after the separation (more than {1:0.#} s).", delay, limit),
                    "Pausing or switching vessel before the point exists blocks the save."));

            switch (facts.AllowQuickLoad)
            {
                case FactState.No:
                    list.Add(new StartWarning(WarningKind.Warn, WarningCode.QuickLoadOff,
                        "Quick load is off: a failed attempt is final.", QuickLoadDetail));
                    break;
                case FactState.Unknown:
                    list.Add(new StartWarning(WarningKind.Info, WarningCode.QuickLoadUnknown,
                        "Whether quick load is allowed could not be read; if it is off, a failed attempt is final.", QuickLoadDetail));
                    break;
            }

            // Block first, then Warn, then Info; the order inside a kind is the order of the checks above.
            var ordered = new List<StartWarning>(list.Count);
            foreach (WarningKind kind in new[] { WarningKind.Block, WarningKind.Warn, WarningKind.Info })
                foreach (var w in list)
                    if (w.Kind == kind) ordered.Add(w);
            return new StartWarningList(ordered);
        }
    }
}
