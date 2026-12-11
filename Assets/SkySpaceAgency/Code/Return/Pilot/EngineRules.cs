using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>
    /// One engine as the rules see it. <see cref="IgnitionsLeft"/>: -1 = unlimited, 0 = none, n = n more ignitions
    /// (for a lit engine: the ignitions left AFTER the current one, i.e. the relights it still has).
    /// <see cref="MinThrustFraction"/> is the lowest throttle (0..1) the engine can hold while lit.
    /// <see cref="MaxThrust"/> is in kN.
    /// </summary>
    public readonly struct EngineInfo
    {
        public readonly string Id;
        public readonly bool IsLit;
        public readonly bool AllowRestart;
        public readonly int IgnitionsLeft;
        public readonly double MinThrustFraction;
        public readonly double MaxThrust;
        public readonly bool NeedsUllage;

        public EngineInfo(string id, bool isLit, bool allowRestart, int ignitionsLeft, double minThrustFraction,
            double maxThrust, bool needsUllage = false)
        {
            Id = id ?? "";
            IsLit = isLit;
            AllowRestart = allowRestart;
            IgnitionsLeft = ignitionsLeft;
            MinThrustFraction = minThrustFraction;
            MaxThrust = maxThrust;
            NeedsUllage = needsUllage;
        }

        /// <summary>Lowest thrust (kN) the engine gives while lit.</summary>
        public double MinThrust => MinThrustFraction * MaxThrust;

        /// <summary>Null when the numbers make sense; otherwise what is wrong (such an engine is ignored by every rule).</summary>
        public string Problem
        {
            get
            {
                if (double.IsNaN(MaxThrust) || double.IsInfinity(MaxThrust) || MaxThrust < 0) return "maximum thrust is not a finite number >= 0";
                if (double.IsNaN(MinThrustFraction) || MinThrustFraction < 0 || MinThrustFraction > 1) return "minimum thrust fraction is not within 0..1";
                if (IgnitionsLeft < -1) return "ignitions left is below -1";
                return null;
            }
        }

        public bool IsValid => Problem == null;

        /// <summary>After a shutdown, can this engine be lit again?</summary>
        public bool CanRelightAfterCut => AllowRestart && IgnitionsLeft != 0;
    }

    /// <summary>
    /// What a burn needs from the engines. <see cref="RequiredThrustKn"/>: thrust at full throttle the burn must
    /// reach (> 0). <see cref="MaxMinThrustKn"/>: the most thrust the engines may produce at their lowest throttle
    /// (positive infinity = no limit); for a landing burn it is the vessel's weight at the burn's end
    /// (<see cref="EngineRules.HoverLimitKn"/>), so that the burn can hover instead of slamming back up.
    /// </summary>
    public readonly struct BurnNeed
    {
        public readonly string Name;
        public readonly double RequiredThrustKn;
        public readonly double MaxMinThrustKn;

        public BurnNeed(string name, double requiredThrustKn, double maxMinThrustKn = double.PositiveInfinity)
        {
            Name = name ?? "";
            RequiredThrustKn = requiredThrustKn;
            MaxMinThrustKn = maxMinThrustKn;
        }
    }

    public enum PlanRefusal
    {
        None = 0,
        BadInput,        // the burn itself makes no sense (thrust not > 0, NaN limit...)
        NoEngines,       // no usable engine at all
        ThrustShort,     // even with every usable engine the thrust is not reachable
        IgnitionsShort,  // the thrust would be reachable if the engines out of ignitions (or cut for good) could be lit
        CannotHover,     // the thrust is reachable, but only with a minimum thrust above the limit
    }

    /// <summary>The engines chosen for one burn.</summary>
    public sealed class BurnPlan
    {
        public string Name { get; internal set; } = "";
        public bool Feasible { get; internal set; }
        public PlanRefusal Refusal { get; internal set; }
        /// <summary>Short English line with the numbers (also filled when feasible).</summary>
        public string Reason { get; internal set; } = "";
        /// <summary>Every engine thrusting during the burn (already lit ones included).</summary>
        public IReadOnlyList<string> LitIds { get; internal set; } = new string[0];
        /// <summary>The engines that have to be ignited for it (each costs one ignition).</summary>
        public IReadOnlyList<string> IgnitedIds { get; internal set; } = new string[0];
        public int IgnitionsNeeded => IgnitedIds.Count;
        /// <summary>Lowest total thrust (kN) reachable with <see cref="LitIds"/>: sum of MinThrustFraction * MaxThrust.</summary>
        public double MinThrustKn { get; internal set; }
        /// <summary>Highest total thrust (kN) reachable with <see cref="LitIds"/> (the best reachable when it is short).</summary>
        public double MaxThrustKn { get; internal set; }
        public double RequiredThrustKn { get; internal set; }
        public double MaxMinThrustKn { get; internal set; }
        /// <summary>True when the minimum thrust is above the limit ("cannot hover: minimum thrust too high").</summary>
        public bool CannotHover => Refusal == PlanRefusal.CannotHover;

        internal List<int> LitIndexes = new List<int>();
        internal List<int> IgnitedIndexes = new List<int>();
    }

    /// <summary>The engines for a sequence of burns, and the ignitions it costs.</summary>
    public sealed class EnginePlan
    {
        public bool Feasible { get; internal set; }
        public PlanRefusal Refusal { get; internal set; }
        public string Reason { get; internal set; } = "";
        /// <summary>Index of the burn that failed, -1 when none did.</summary>
        public int FailedBurnIndex { get; internal set; } = -1;
        public IReadOnlyList<BurnPlan> Burns { get; internal set; } = new BurnPlan[0];
        /// <summary>Ignitions the planned burns need.</summary>
        public int IgnitionsNeeded { get; internal set; }
        /// <summary>Ignitions left over all the usable engines; <see cref="int.MaxValue"/> when any engine is unlimited.</summary>
        public int IgnitionsAvailable { get; internal set; }
        /// <summary>One line per engine that was ignored because its numbers make no sense.</summary>
        public IReadOnlyList<string> Issues { get; internal set; } = new string[0];
    }

    public enum CutKind
    {
        /// <summary>Can be cut now and lit again later if a burn needs it.</summary>
        CutAndRelight,
        /// <summary>Can be cut now; it cannot be lit again, but no later burn needs it.</summary>
        CutForGood,
        /// <summary>Must stay lit: cutting it would make a later burn impossible.</summary>
        MustStayLit,
    }

    public sealed class CutItem
    {
        public string Id { get; internal set; } = "";
        public CutKind Kind { get; internal set; }
        public string Reason { get; internal set; } = "";
    }

    public sealed class CutDecision
    {
        /// <summary>False when the burn list itself is unusable or the plan still fails after the cuts.</summary>
        public bool Feasible { get; internal set; }
        public string Reason { get; internal set; } = "";
        /// <summary>One item per lit engine (invalid engines are left out and named in <see cref="Issues"/>).</summary>
        public IReadOnlyList<CutItem> Items { get; internal set; } = new CutItem[0];
        public IReadOnlyList<string> CutIds { get; internal set; } = new string[0];
        public IReadOnlyList<string> StayLitIds { get; internal set; } = new string[0];
        /// <summary>The engines as they are once the decided cuts are done (cut ones unlit; a cut engine that cannot be relit has no ignition left).</summary>
        public IReadOnlyList<EngineInfo> EnginesAfter { get; internal set; } = new EngineInfo[0];
        public IReadOnlyList<string> Issues { get; internal set; } = new string[0];
    }

    /// <summary>When the engines of a burn can be lit, given the ullage state.</summary>
    public sealed class RelightWait
    {
        public bool CanIgniteNow { get; internal set; }
        /// <summary>Seconds of settling still to wait (0 when none).</summary>
        public double WaitSeconds { get; internal set; }
        /// <summary>The engines that need ullage and are waiting for it.</summary>
        public IReadOnlyList<string> WaitingIds { get; internal set; } = new string[0];
        /// <summary>Engines that cannot be lit at all (no ignition left).</summary>
        public IReadOnlyList<string> BlockedIds { get; internal set; } = new string[0];
        public string Reason { get; internal set; } = "";
    }

    /// <summary>
    /// Pure rules for cutting and relighting engines of a rocket that needs several burns (boostback, entry,
    /// landing). No function throws: bad numbers give a verdict (an engine with nonsense numbers is ignored and named
    /// in the issues).
    /// <para>
    /// Model. A lit engine that is not cut stays lit and thrusts in every later burn (its minimum thrust counts).
    /// An unlit engine can be ignited when <c>IgnitionsLeft != 0</c> (each ignition costs one, unlimited costs none).
    /// A lit engine with <c>AllowRestart</c> false (or no ignition left) is lost for good once cut. After a burn the
    /// engines that were ignited for it are cut again: a restartable one has one ignition less, a non-restartable
    /// one is gone for the burns that follow.
    /// </para>
    /// <para>
    /// Choosing the engines of a burn is a greedy search: already-lit engines are free; then unlit ones by lowest
    /// minimum-throttle ratio (fewest engines on ties), engines that would be lost for good (no restart, last
    /// ignition) last; then every engine that is not needed is dropped again, biggest minimum first. This is exact
    /// for identical engines; for a mixed set it may miss a better pairing. When the preference for keeping
    /// scarce engines makes the hover limit fail, the plain ratio order is tried too.
    /// </para>
    /// </summary>
    public static class EngineRules
    {
        public const double DefaultUllageSettleSeconds = 2.0;
        const double Eps = 1e-9;

        static string F(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        /// <summary>Weight in kN of a vessel of <paramref name="massKg"/> kg under <paramref name="gravityMs2"/> m/s^2; NaN on bad input.</summary>
        public static double HoverLimitKn(double massKg, double gravityMs2)
        {
            if (!IsFinite(massKg) || !IsFinite(gravityMs2) || massKg <= 0 || gravityMs2 <= 0) return double.NaN;
            return massKg * gravityMs2 / 1000.0;
        }

        /// <summary>Lowest total thrust (kN) of the lit engines, i.e. the floor the vessel cannot go under while they burn.</summary>
        public static double LowestThrustKn(IReadOnlyList<EngineInfo> engines)
        {
            double sum = 0;
            if (engines == null) return 0;
            for (int i = 0; i < engines.Count; i++)
                if (engines[i].IsValid && engines[i].IsLit) sum += engines[i].MinThrust;
            return sum;
        }

        // ---- internal state ----

        sealed class Slot
        {
            public int Index;
            public EngineInfo Info;
            public bool Valid;
            public bool Lit;
            public int Ign; // -1 unlimited, 0 none
            public double Max => Info.MaxThrust;
            public double Min => Info.MinThrust;
            public bool Scarce => !Info.AllowRestart || Ign == 1;
            public bool CanRelightAfterCut => Info.AllowRestart && Ign != 0;
            public Slot Clone() => (Slot)MemberwiseClone();
        }

        static List<Slot> MakeSlots(IReadOnlyList<EngineInfo> engines, List<string> issues)
        {
            var slots = new List<Slot>();
            if (engines == null) return slots;
            for (int i = 0; i < engines.Count; i++)
            {
                EngineInfo e = engines[i];
                string problem = e.Problem;
                if (problem != null && issues != null)
                    issues.Add("engine '" + e.Id + "' ignored: " + problem);
                slots.Add(new Slot { Index = i, Info = e, Valid = problem == null, Lit = e.IsLit, Ign = e.IgnitionsLeft });
            }
            return slots;
        }

        static List<Slot> CloneAll(List<Slot> slots)
        {
            var copy = new List<Slot>(slots.Count);
            foreach (Slot s in slots) copy.Add(s.Clone());
            return copy;
        }

        static string IdOf(List<Slot> slots, int index) => slots[index].Info.Id;

        static int Compare(Slot a, Slot b, bool preserveScarce)
        {
            int c;
            if (preserveScarce)
            {
                c = (a.Scarce ? 1 : 0).CompareTo(b.Scarce ? 1 : 0);
                if (c != 0) return c;
            }
            c = a.Info.MinThrustFraction.CompareTo(b.Info.MinThrustFraction);
            if (c != 0) return c;
            c = b.Max.CompareTo(a.Max);
            if (c != 0) return c;
            return a.Index.CompareTo(b.Index);
        }

        // ---- one burn ----

        static BurnPlan PlanOne(List<Slot> slots, BurnNeed need)
        {
            BurnPlan first = PlanOnePass(slots, need, true);
            if (first.Refusal == PlanRefusal.CannotHover)
            {
                BurnPlan second = PlanOnePass(slots, need, false);
                if (second.Feasible) return second;
            }
            return first;
        }

        static BurnPlan PlanOnePass(List<Slot> slots, BurnNeed need, bool preserveScarce)
        {
            var plan = new BurnPlan
            {
                Name = need.Name ?? "",
                RequiredThrustKn = need.RequiredThrustKn,
                MaxMinThrustKn = need.MaxMinThrustKn,
            };
            string label = "burn '" + plan.Name + "': ";

            if (!IsFinite(need.RequiredThrustKn) || need.RequiredThrustKn <= 0)
                return Refuse(plan, PlanRefusal.BadInput, label + "the required thrust must be a number above 0");
            if (double.IsNaN(need.MaxMinThrustKn) || need.MaxMinThrustKn < 0)
                return Refuse(plan, PlanRefusal.BadInput, label + "the minimum-thrust limit must be a number >= 0 or infinity");

            double required = need.RequiredThrustKn;
            var forced = new List<Slot>();
            var candidates = new List<Slot>();
            var blocked = new List<Slot>(); // valid unlit engines that cannot be lit (no ignition left or cut for good)
            double sumMax = 0, sumMin = 0;
            int usable = 0;
            foreach (Slot s in slots)
            {
                if (!s.Valid || s.Max <= 0) continue;
                usable++;
                if (s.Lit) { forced.Add(s); sumMax += s.Max; sumMin += s.Min; }
                else if (s.Ign != 0) candidates.Add(s);
                else blocked.Add(s);
            }

            if (usable == 0)
                return Refuse(plan, PlanRefusal.NoEngines, label + "no usable engine");

            var chosen = new List<Slot>();
            if (sumMax + Eps < required)
            {
                candidates.Sort((a, b) => Compare(a, b, preserveScarce));
                foreach (Slot c in candidates)
                {
                    if (sumMax + Eps >= required) break;
                    chosen.Add(c);
                    sumMax += c.Max;
                    sumMin += c.Min;
                }

                if (sumMax + Eps >= required)
                {
                    // Drop what is not needed, biggest minimum first.
                    var byMin = new List<Slot>(chosen);
                    byMin.Sort((a, b) =>
                    {
                        int c = b.Min.CompareTo(a.Min);
                        return c != 0 ? c : a.Index.CompareTo(b.Index);
                    });
                    foreach (Slot c in byMin)
                    {
                        if (sumMax - c.Max + Eps >= required)
                        {
                            chosen.Remove(c);
                            sumMax -= c.Max;
                            sumMin -= c.Min;
                        }
                    }
                }
            }

            plan.MaxThrustKn = sumMax;
            plan.MinThrustKn = sumMin;
            SetLists(plan, forced, chosen);

            if (sumMax + Eps < required)
            {
                double extra = 0;
                var names = new List<string>();
                foreach (Slot b in blocked) { extra += b.Max; names.Add(b.Info.Id); }
                if (blocked.Count > 0 && sumMax + extra + Eps >= required)
                    return Refuse(plan, PlanRefusal.IgnitionsShort, label + "ignitions short: needs " + F(required) + " kN, only "
                        + F(sumMax) + " kN can be lit; engine(s) " + Join(names) + " cannot be lit again (" + F(extra) + " kN more)");
                return Refuse(plan, PlanRefusal.ThrustShort, label + "thrust short: at most " + F(sumMax) + " kN reachable with "
                    + (forced.Count + chosen.Count) + " engine(s), needs " + F(required) + " kN");
            }

            if (sumMin > need.MaxMinThrustKn + Eps)
            {
                double ratio = need.MaxMinThrustKn > 0 ? sumMin / need.MaxMinThrustKn : double.PositiveInfinity;
                return Refuse(plan, PlanRefusal.CannotHover, label + "cannot hover: minimum thrust too high ("
                    + F(sumMin) + " kN with " + (forced.Count + chosen.Count) + " engine(s) at minimum throttle, limit "
                    + F(need.MaxMinThrustKn) + " kN, " + (IsFinite(ratio) ? ratio.ToString("0.00", CultureInfo.InvariantCulture) + " x" : "infinitely above")
                    + " the limit; needs " + F(required) + " kN at full throttle)");
            }

            plan.Feasible = true;
            plan.Refusal = PlanRefusal.None;
            plan.Reason = label + (forced.Count + chosen.Count) + " engine(s), " + chosen.Count + " ignition(s), thrust "
                + F(sumMin) + ".." + F(sumMax) + " kN for " + F(required) + " kN needed";
            return plan;
        }

        static BurnPlan Refuse(BurnPlan plan, PlanRefusal refusal, string reason)
        {
            plan.Feasible = false;
            plan.Refusal = refusal;
            plan.Reason = reason;
            return plan;
        }

        static void SetLists(BurnPlan plan, List<Slot> forced, List<Slot> chosen)
        {
            var lit = new List<string>();
            var ign = new List<string>();
            plan.LitIndexes = new List<int>();
            plan.IgnitedIndexes = new List<int>();
            foreach (Slot s in forced) { lit.Add(s.Info.Id); plan.LitIndexes.Add(s.Index); }
            foreach (Slot s in chosen) { lit.Add(s.Info.Id); ign.Add(s.Info.Id); plan.LitIndexes.Add(s.Index); plan.IgnitedIndexes.Add(s.Index); }
            plan.LitIds = lit;
            plan.IgnitedIds = ign;
        }

        static string Join(List<string> names)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < names.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('\'').Append(names[i]).Append('\'');
            }
            return sb.ToString();
        }

        // ---- several burns ----

        static EnginePlan PlanSlots(List<Slot> source, IReadOnlyList<BurnNeed> burns, List<string> issues)
        {
            List<Slot> slots = CloneAll(source);
            var result = new EnginePlan { Issues = issues ?? new List<string>() };

            long available = 0;
            bool unlimited = false;
            foreach (Slot s in slots)
            {
                if (!s.Valid) continue;
                if (s.Ign == -1) unlimited = true; else available += s.Ign;
            }
            result.IgnitionsAvailable = unlimited || available > int.MaxValue ? int.MaxValue : (int)available;

            var planned = new List<BurnPlan>();
            result.Burns = planned;
            int needed = 0;
            int count = burns == null ? 0 : burns.Count;
            for (int i = 0; i < count; i++)
            {
                BurnPlan bp = PlanOne(slots, burns[i]);
                planned.Add(bp);
                if (!bp.Feasible)
                {
                    result.Feasible = false;
                    result.Refusal = bp.Refusal;
                    result.FailedBurnIndex = i;
                    result.Reason = bp.Reason;
                    result.IgnitionsNeeded = needed;
                    return result;
                }

                needed += bp.IgnitedIndexes.Count;
                // The engines ignited for this burn are cut afterwards.
                foreach (int idx in bp.IgnitedIndexes)
                {
                    Slot s = slots[idx];
                    if (s.Ign > 0) s.Ign--;
                    if (!s.Info.AllowRestart) s.Ign = 0; // used its only run
                }
            }

            result.Feasible = true;
            result.Refusal = PlanRefusal.None;
            result.IgnitionsNeeded = needed;
            result.Reason = count == 0
                ? "no burn planned"
                : count + " burn(s) possible, " + needed + " ignition(s) needed, " + (result.IgnitionsAvailable == int.MaxValue ? "unlimited" : result.IgnitionsAvailable.ToString(CultureInfo.InvariantCulture)) + " left";
            return result;
        }

        /// <summary>The engines of one burn, with the thrust range reachable and the hover check.</summary>
        public static BurnPlan PlanBurn(IReadOnlyList<EngineInfo> engines, BurnNeed need)
        {
            return PlanOne(MakeSlots(engines, null), need);
        }

        /// <summary>
        /// The engines of a sequence of burns, in order. Already-lit engines stay lit and thrust in every burn; use
        /// <see cref="DecideCuts"/> first to know which of them to cut. Says how many ignitions the sequence needs
        /// against how many are left, and refuses with the reason when it falls short.
        /// </summary>
        public static EnginePlan PlanBurns(IReadOnlyList<EngineInfo> engines, IReadOnlyList<BurnNeed> burns)
        {
            var issues = new List<string>();
            return PlanSlots(MakeSlots(engines, issues), burns, issues);
        }

        // ---- cutting ----

        /// <summary>
        /// Which lit engines can be cut now and which must stay lit so that every upcoming burn stays possible.
        /// Engines are examined one by one, the ones that can be relit and are the smallest first; each cut is
        /// accepted when the whole list of burns is still feasible (engines not yet examined that can be relit are
        /// counted as cut, those that cannot as lit). An engine that cannot be relit (AllowRestart false or no
        /// ignition left) and that a later burn needs therefore stays lit.
        /// </summary>
        public static CutDecision DecideCuts(IReadOnlyList<EngineInfo> engines, IReadOnlyList<BurnNeed> upcomingBurns)
        {
            var issues = new List<string>();
            List<Slot> slots = MakeSlots(engines, issues);
            var decision = new CutDecision { Issues = issues };
            var items = new List<CutItem>();
            var cutIds = new List<string>();
            var stayIds = new List<string>();

            var lit = new List<Slot>();
            foreach (Slot s in slots) if (s.Valid && s.Lit) lit.Add(s);

            // Unusable burn list: nothing can be judged, nothing is cut.
            EnginePlan baseline = PlanSlots(OptimisticCut(slots, lit, null), upcomingBurns, null);
            if (!baseline.Feasible && baseline.Refusal == PlanRefusal.BadInput)
            {
                foreach (Slot s in lit)
                {
                    items.Add(new CutItem { Id = s.Info.Id, Kind = CutKind.MustStayLit, Reason = "the burn list is unusable: " + baseline.Reason });
                    stayIds.Add(s.Info.Id);
                }
                decision.Feasible = false;
                decision.Reason = baseline.Reason;
                decision.Items = items;
                decision.StayLitIds = stayIds;
                decision.EnginesAfter = AfterCuts(engines, slots, new HashSet<int>());
                return decision;
            }

            lit.Sort((a, b) =>
            {
                int c = (b.CanRelightAfterCut ? 1 : 0).CompareTo(a.CanRelightAfterCut ? 1 : 0);
                if (c != 0) return c;
                c = a.Max.CompareTo(b.Max);
                return c != 0 ? c : a.Index.CompareTo(b.Index);
            });

            var accepted = new HashSet<int>();
            var processed = new HashSet<int>();
            foreach (Slot e in lit)
            {
                // Test state: accepted cuts, this cut, and the engines not yet examined that can be relit counted as cut.
                List<Slot> test = CloneAll(slots);
                foreach (Slot t in test)
                {
                    if (!t.Valid || !t.Lit) continue;
                    if (accepted.Contains(t.Index) || t.Index == e.Index)
                        CutSlot(t);
                    else if (!processed.Contains(t.Index) && t.CanRelightAfterCut)
                        t.Lit = false;
                }

                EnginePlan plan = PlanSlots(test, upcomingBurns, null);
                processed.Add(e.Index);
                if (plan.Feasible)
                {
                    accepted.Add(e.Index);
                    cutIds.Add(e.Info.Id);
                    items.Add(new CutItem
                    {
                        Id = e.Info.Id,
                        Kind = e.CanRelightAfterCut ? CutKind.CutAndRelight : CutKind.CutForGood,
                        Reason = e.CanRelightAfterCut
                            ? "can be cut; relight possible (" + (e.Ign == -1 ? "unlimited" : e.Ign.ToString(CultureInfo.InvariantCulture)) + " ignition(s))"
                            : "can be cut but cannot be lit again (" + (e.Info.AllowRestart ? "no ignition left" : "no restart") + "); no later burn needs it",
                    });
                }
                else
                {
                    stayIds.Add(e.Info.Id);
                    items.Add(new CutItem
                    {
                        Id = e.Info.Id,
                        Kind = CutKind.MustStayLit,
                        Reason = "must stay lit: cutting it would make the plan fail (" + plan.Reason + ")",
                    });
                }
            }

            // The state after the decided cuts must itself be feasible.
            List<Slot> final = CloneAll(slots);
            foreach (Slot t in final) if (accepted.Contains(t.Index)) CutSlot(t);
            EnginePlan finalPlan = PlanSlots(final, upcomingBurns, null);

            decision.Feasible = finalPlan.Feasible;
            decision.Reason = finalPlan.Reason;
            decision.Items = items;
            decision.CutIds = cutIds;
            decision.StayLitIds = stayIds;
            decision.EnginesAfter = AfterCuts(engines, slots, accepted);
            return decision;
        }

        static void CutSlot(Slot s)
        {
            bool relight = s.CanRelightAfterCut;
            s.Lit = false;
            if (!relight) s.Ign = 0;
        }

        // A state where every lit engine that can be relit is cut, the others kept lit.
        static List<Slot> OptimisticCut(List<Slot> slots, List<Slot> lit, HashSet<int> unused)
        {
            List<Slot> copy = CloneAll(slots);
            foreach (Slot s in copy)
                if (s.Valid && s.Lit && s.CanRelightAfterCut) s.Lit = false;
            return copy;
        }

        static IReadOnlyList<EngineInfo> AfterCuts(IReadOnlyList<EngineInfo> engines, List<Slot> slots, HashSet<int> cuts)
        {
            var list = new List<EngineInfo>();
            if (engines == null) return list;
            for (int i = 0; i < engines.Count; i++)
            {
                EngineInfo e = engines[i];
                if (cuts.Contains(i))
                    e = new EngineInfo(e.Id, false, e.AllowRestart, e.CanRelightAfterCut ? e.IgnitionsLeft : 0, e.MinThrustFraction, e.MaxThrust, e.NeedsUllage);
                list.Add(e);
            }
            return list;
        }

        // ---- relight timing ----

        /// <summary>
        /// When the engines in <paramref name="toIgnite"/> can be lit. <paramref name="settledSeconds"/> is how long
        /// the propellant has been held to the tank bottoms by continuous acceleration so far (an RCS ullage push or
        /// any thrust); 0 while coasting. An engine that needs ullage waits until it reaches
        /// <paramref name="settleSeconds"/>; an engine already lit is skipped; one without any ignition left blocks
        /// the relight. A NaN or negative settled time counts as 0; a bad settle time as the default.
        /// </summary>
        public static RelightWait Relight(IReadOnlyList<EngineInfo> toIgnite, double settledSeconds,
            double settleSeconds = DefaultUllageSettleSeconds)
        {
            double settled = IsFinite(settledSeconds) && settledSeconds > 0 ? settledSeconds : 0;
            double need = IsFinite(settleSeconds) && settleSeconds >= 0 ? settleSeconds : DefaultUllageSettleSeconds;

            var waiting = new List<string>();
            var blocked = new List<string>();
            double wait = 0;
            if (toIgnite != null)
            {
                for (int i = 0; i < toIgnite.Count; i++)
                {
                    EngineInfo e = toIgnite[i];
                    if (!e.IsValid || e.IsLit) continue;
                    if (e.IgnitionsLeft == 0) { blocked.Add(e.Id); continue; }
                    if (e.NeedsUllage && settled + Eps < need)
                    {
                        waiting.Add(e.Id);
                        wait = Math.Max(wait, need - settled);
                    }
                }
            }

            var result = new RelightWait { WaitSeconds = wait, WaitingIds = waiting, BlockedIds = blocked };
            result.CanIgniteNow = waiting.Count == 0 && blocked.Count == 0;
            if (blocked.Count > 0)
                result.Reason = "cannot light " + Join(blocked) + ": no ignition left";
            else if (waiting.Count > 0)
                result.Reason = "wait " + F(wait) + " s for the propellant to settle (" + F(settled) + " of " + F(need) + " s) before lighting " + Join(waiting);
            else
                result.Reason = "can light now";
            return result;
        }

        /// <summary>The same for the engines a <see cref="BurnPlan"/> has to ignite, looked up by index in <paramref name="engines"/>.</summary>
        public static RelightWait Relight(BurnPlan plan, IReadOnlyList<EngineInfo> engines, double settledSeconds,
            double settleSeconds = DefaultUllageSettleSeconds)
        {
            var list = new List<EngineInfo>();
            if (plan != null && engines != null)
                foreach (int idx in plan.IgnitedIndexes)
                    if (idx >= 0 && idx < engines.Count) list.Add(engines[idx]);
            return Relight(list, settledSeconds, settleSeconds);
        }
    }
}
