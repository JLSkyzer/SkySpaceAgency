using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SkySpaceAgency.Lift;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;

namespace SkySpaceAgency.AppUI
{
    /// <summary>One "label: value" row of the return plan's block; the kind colours the value (Ok green, Alert coral, Info gold).</summary>
    public readonly struct ReturnRow
    {
        public readonly string Label, Value;
        public readonly StatusKind Kind;
        public ReturnRow(string label, string value, StatusKind kind = StatusKind.Neutral) { Label = label; Value = value; Kind = kind; }
        public override string ToString() => Label + ": " + Value;
    }

    /// <summary>One sentence under the rows: a warning of the start check (Block red, Warn gold, Info muted) or a line about the conflict.</summary>
    public readonly struct ReturnLine
    {
        public readonly WarningKind Kind;
        public readonly string Text;
        public ReturnLine(WarningKind kind, string text) { Kind = kind; Text = text ?? ""; }
        public override string ToString() => Kind + ": " + Text;
    }

    /// <summary>What the Lift tab shows of the plan before the launch (R3.4): every word and number, from the plan's result and the player's choices.</summary>
    public sealed class LiftReturnPreflight
    {
        /// <summary>A plan result was given (false: nothing was checked yet, or it could not be).</summary>
        public bool HasPlan;
        public StatusKind PillKind = StatusKind.Neutral;
        public string PillText = "";
        /// <summary>The verdict's own sentence(s), or "" when there is none.</summary>
        public string Summary = "";
        public readonly List<ReturnRow> Rows = new List<ReturnRow>();
        public readonly List<ReturnLine> Lines = new List<ReturnLine>();
        /// <summary>What the starred numbers are, or "" when no row is starred.</summary>
        public string Footer = "";

        /// <summary>Changes whenever anything shown changes: the view rebuilds its rows only then.</summary>
        public string Key
        {
            get
            {
                var sb = new StringBuilder();
                sb.Append(HasPlan).Append('|').Append(PillKind).Append('|').Append(PillText).Append('|').Append(Summary).Append('|').Append(Footer);
                foreach (ReturnRow r in Rows) sb.Append('|').Append(r.Label).Append('=').Append(r.Value).Append(r.Kind);
                foreach (ReturnLine l in Lines) sb.Append('|').Append(l.Kind).Append(':').Append(l.Text);
                return sb.ToString();
            }
        }
    }

    /// <summary>What the tab shows during the flight: the live margin and the cut's state.</summary>
    public sealed class LiftReturnLiveView
    {
        public bool Shown;
        public StatusKind PillKind = StatusKind.Neutral;
        public string PillText = "";
        public readonly List<ReturnRow> Rows = new List<ReturnRow>();
        public readonly List<ReturnLine> Lines = new List<ReturnLine>();

        public string Key
        {
            get
            {
                var sb = new StringBuilder();
                sb.Append(Shown).Append('|').Append(PillKind).Append('|').Append(PillText);
                foreach (ReturnRow r in Rows) sb.Append('|').Append(r.Label).Append('=').Append(r.Value).Append(r.Kind);
                foreach (ReturnLine l in Lines) sb.Append('|').Append(l.Kind).Append(':').Append(l.Text);
                return sb.ToString();
            }
        }
    }

    /// <summary>The drop-down of the booster to recover: Auto first, then the boosters, parallel lists of labels and the stage settings they stand for.</summary>
    public sealed class StageChoices
    {
        public readonly List<string> Labels = new List<string>();
        /// <summary>The value of lift.plan_return_stage for each label (LiftReturnChoices.AutoStage for Auto).</summary>
        public readonly List<int> Values = new List<int>();
        public int SelectedIndex;
        /// <summary>What to tell the player when the stored choice is no booster, or there is none; "" otherwise.</summary>
        public string Problem = "";
        public string Key => string.Join("|", Labels) + "#" + SelectedIndex + "#" + Problem;
    }

    /// <summary>The numbers the Return tab borrows from the Lift plan.</summary>
    public sealed class LiftPlanNumbers
    {
        /// <summary>A computed plan at the expected cut exists.</summary>
        public bool Any;
        public string Separation = ReturnLiveModel.Dash, Keep = ReturnLiveModel.Dash, Boostback = ReturnLiveModel.Dash, Landing = ReturnLiveModel.Dash;
        /// <summary>The sentence under the tiles saying where the numbers come from, or "".</summary>
        public string Note = "";
    }

    /// <summary>
    /// The words and numbers of the Lift tab's "return" group and of the Return tab's borrowed tiles (R3.4), as pure rules: no UI element and no game type, so
    /// they are tested. Nothing is invented: a number the plan did not compute is a dash, a placeholder is called one, and what is not armed says why.
    /// </summary>
    public static class LiftReturnUiModel
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        const string Dash = ReturnLiveModel.Dash;

        public static readonly ConflictChoice[] ChoiceValues = { ConflictChoice.RecoverOriginalGoal, ConflictChoice.RecoverLowerGoal, ConflictChoice.ExpendBooster };
        public static readonly string[] ChoiceLabels = { "Recover", "Lower goal", "Expend" };

        /// <summary>What the starred numbers are, naming the ascent profile the forecast flew.</summary>
        public static string PlaceholderNote(AscentProfile profile) =>
            "* Placeholders shared with the Return pilot, not computed: no entry burn (Land's heat guard decides) and Land's boost-back reserve for the landing. The ascent is predicted without air drag, with the "
            + (profile == AscentProfile.Guided ? "Guided" : "Gravity Turn") + " profile: the times are estimates, the real cut is decided in flight from the fuel left.";

        public const string NoBoosterText = "No booster to recover: no separation of this rocket drops an engine and keeps your control part and docking ports.";

        public const string NothingCheckedText = "Not checked yet. Check the plan before the launch, or Start does it.";
        public const string StaleText = "The settings changed since this check: check the plan again.";

        // ---- the choices ----

        /// <summary>One sentence under the conflict selector.</summary>
        public static string ChoiceHelp(ConflictChoice choice)
        {
            switch (choice)
            {
                case ConflictChoice.RecoverLowerGoal:
                    return "If they clash: separate early for the booster and fly the upper stage to the lower orbit the plan recommends.";
                case ConflictChoice.ExpendBooster:
                    return "If they clash: fly as usual and give the booster up (no early separation).";
                default:
                    return "If they clash: separate early for the booster even if the upper stage then falls short of the goal. The plan warns before the launch.";
            }
        }

        /// <summary>The "Booster to recover" drop-down: Auto, then the separations that can be a booster, named as the tab's stage list names
        /// them. <paramref name="options"/> is null when the vessel could not be read. <paramref name="planProposal"/> is what the plan
        /// proposes for Auto (-1: nothing), null when there is no current plan: the first booster to fire then. The values stay the stage
        /// whose firing separates the booster.</summary>
        public static StageChoices BoosterChoices(IReadOnlyList<BoosterOption> options, int? planProposal, int stored)
        {
            var usable = new List<BoosterOption>();
            if (options != null)
                foreach (BoosterOption o in options)
                    if (o.Possible) usable.Add(o);

            var c = new StageChoices();
            int proposed = planProposal ?? (usable.Count > 0 ? usable[0].Activation : -1);
            string auto = "Auto";
            foreach (BoosterOption o in usable)
                if (o.Activation == proposed) auto = "Auto (" + ShortName(o) + ")";
            c.Labels.Add(auto);
            c.Values.Add(LiftReturnChoices.AutoStage);

            foreach (BoosterOption o in usable)
            {
                string name = BoosterName(o.SNumber, o.NameStage) ?? "separated by stage " + o.Activation.ToString(Inv);
                string label = name + " · drops " + o.Parts.ToString(Inv) + (o.Parts == 1 ? " part" : " parts");
                // Two pieces that burn in the same stage: say which firing takes which.
                if (usable.FindAll(x => x.NameStage == o.NameStage).Count > 1) label += " · by stage " + o.Activation.ToString(Inv);
                c.Labels.Add(label);
                c.Values.Add(o.Activation);
            }

            if (stored >= 0 && !c.Values.Contains(stored))
            {
                string firing = "firing stage " + stored.ToString(Inv);
                c.Labels.Add(options == null ? "Separated by " + firing + " (not checked)" : "Saved: " + firing + " (no booster)");
                c.Values.Add(stored);
                if (options != null)
                    c.Problem = "The saved choice (" + firing + ") is no booster on this rocket: choose Auto.";
            }
            if (options != null && usable.Count == 0)
                c.Problem = c.Problem.Length == 0 ? NoBoosterText : NoBoosterText + " Choose Auto once there is one.";
            int index = c.Values.IndexOf(stored >= 0 ? stored : LiftReturnChoices.AutoStage);
            c.SelectedIndex = index >= 0 ? index : 0;
            return c;
        }

        /// <summary>"S1 · stage 3", or null when the booster's stage is not known.</summary>
        static string BoosterName(int sNumber, int nameStage) => nameStage == int.MinValue ? null : LiftStageNames.Name(sNumber, nameStage);

        static string ShortName(BoosterOption o) =>
            o.SNumber > 0 ? "S" + o.SNumber.ToString(Inv) : o.NameStage != int.MinValue ? "stage " + o.NameStage.ToString(Inv) : "stage " + o.Activation.ToString(Inv);

        // ---- before the launch ----

        /// <summary>The block when there is no plan: nothing checked yet, or <paramref name="problem"/> (why the check could not run, null for none).</summary>
        public static LiftReturnPreflight NoPlan(string problem)
        {
            var p = new LiftReturnPreflight();
            p.PillKind = StatusKind.Neutral;
            p.PillText = "Not checked";
            p.Summary = string.IsNullOrEmpty(problem) ? NothingCheckedText : Sentence(problem);
            return p;
        }

        /// <summary>The block for a plan result. <paramref name="stale"/>: the settings changed since the plan was made. <paramref name="targetKm"/> and
        /// <paramref name="orbitGoal"/> say where an Orbit launch aims (for the lower goal's sentence). Never throws.</summary>
        public static LiftReturnPreflight Preflight(LiftReturnPlanResult r, ConflictChoice choice, bool stale, double targetKm, bool orbitGoal)
        {
            if (r == null) return NoPlan(null);
            var p = new LiftReturnPreflight { HasPlan = true };
            try
            {
                Fill(p, r, choice, targetKm, orbitGoal);
            }
            catch (Exception e)
            {
                p.Rows.Clear();
                p.Lines.Clear();
                p.PillKind = StatusKind.Neutral;
                p.PillText = "Not checked";
                p.Summary = "The plan could not be shown (" + e.GetType().Name + ").";
            }
            if (stale) p.Lines.Insert(0, new ReturnLine(WarningKind.Warn, StaleText));
            return p;
        }

        static void Fill(LiftReturnPreflight p, LiftReturnPlanResult r, ConflictChoice choice, double targetKm, bool orbitGoal)
        {
            ReturnPlanVerdict v = r.Verdict ?? ReturnPlanVerdict.NotChecked("no verdict");
            SeparationPrediction pred = r.Prediction;
            ReturnPlanResult at = pred != null ? pred.AtCut : null;
            bool computed = at != null && at.IsComputed;

            string cut = pred != null && pred.Found ? "T+" + ReturnLiveModel.Met(pred.CutTimeS)
                : pred != null && pred.Outcome == PredictionOutcome.KeepsSpare ? "no early cut needed" : null;
            switch (v.Kind)
            {
                case ReturnPlanVerdictKind.Recoverable:
                    p.PillKind = StatusKind.Ok; p.PillText = "Recoverable" + (cut != null ? " · cut at " + cut : ""); break;
                case ReturnPlanVerdictKind.RecoverableTight:
                    p.PillKind = StatusKind.Info; p.PillText = "Recoverable, tight" + (cut != null ? " · cut at " + cut : ""); break;
                case ReturnPlanVerdictKind.Conflict:
                    p.PillKind = StatusKind.Alert; p.PillText = "Conflict: the booster and the goal clash"; break;
                case ReturnPlanVerdictKind.NotRecoverable:
                    p.PillKind = StatusKind.Alert; p.PillText = "Not recoverable"; break;
                default:
                    p.PillKind = StatusKind.Neutral; p.PillText = "Not checked"; break;
            }
            p.Summary = v.Text ?? "";

            // The booster, the expected separation, the budget at that moment, the upper stack.
            if (r.Pick != null)
            {
                if (!r.Pick.HasStage)
                    p.Rows.Add(new ReturnRow("Booster", "none"));
                else
                {
                    // The booster by the name of the stage list; then the activation that separates it (it often lights the upper
                    // stage too, and is not the stage the booster burns in).
                    int dropped = r.Booster != null ? r.Booster.ShownPartCount : 0;
                    string name = r.Booster != null ? BoosterName(r.Booster.SNumber, r.Booster.NameStage) : null;
                    string leave = dropped <= 0 ? null : dropped.ToString(Inv) + (dropped == 1 ? " part leaves" : " parts leave");
                    p.Rows.Add(new ReturnRow("Booster", name == null ? leave ?? "unknown" : leave == null ? name : name + " (" + leave + ")"));
                    p.Rows.Add(new ReturnRow("Separated by", "firing stage " + r.Pick.Stage.ToString(Inv)));
                }
            }
            if (pred != null && pred.Outcome != PredictionOutcome.NoData)
                p.Rows.Add(new ReturnRow("Expected separation", cut == null ? Dash : pred.Found && pred.AtAscentEnd ? cut + ", ascent burn ends" : cut));
            if (computed)
            {
                p.Rows.Add(new ReturnRow("Boostback", Dv(at.BoostbackDv) + " m/s"));
                p.Rows.Add(new ReturnRow("Entry burn", Dv(at.EntryDv) + " m/s*"));
                p.Rows.Add(new ReturnRow("Landing", Dv(at.LandingDv) + " m/s*"));
                if (at.Budget != null) p.Rows.Add(new ReturnRow("Margin", Dv(at.Budget.MarginDv) + " m/s"));
                p.Rows.Add(new ReturnRow("Needed", Dv(at.NeededDv) + " m/s"));
                p.Rows.Add(new ReturnRow("Booster holds", Dv(at.AvailableDv) + " m/s"));
                double slack = at.SlackDv;
                p.Rows.Add(new ReturnRow("Slack at the cut", Signed(slack) + " m/s", double.IsNaN(slack) ? StatusKind.Neutral : slack >= 0 ? StatusKind.Ok : StatusKind.Alert));
                p.Footer = PlaceholderNote(r.Profile);
            }
            UpperStageResult u = r.Upper;
            if (u != null && u.Computed)
                p.Rows.Add(u.Ok
                    ? new ReturnRow("Upper stage", "OK, " + Dv(u.SpareMps) + " m/s spare", StatusKind.Ok)
                    : new ReturnRow("Upper stage", "short by " + Dv(u.ShortfallMps) + " m/s", StatusKind.Alert));
            else if (r.Pick != null && r.Pick.HasStage)
                p.Rows.Add(new ReturnRow("Upper stage", "not checked"));

            // The warnings of the start check, in the plan's order (Block, Warn, Info).
            if (r.Warnings != null)
                foreach (StartWarning w in r.Warnings)
                    p.Lines.Add(new ReturnLine(w.Kind, w.Kind != WarningKind.Info && !string.IsNullOrEmpty(w.Detail) ? Sentence(w.Text) + " " + w.Detail : Sentence(w.Text)));

            if (v.Kind == ReturnPlanVerdictKind.Conflict) AddConflict(p, r, v, choice, targetKm, orbitGoal);
        }

        static void AddConflict(LiftReturnPreflight p, LiftReturnPlanResult r, ReturnPlanVerdict v, ConflictChoice choice, double targetKm, bool orbitGoal)
        {
            GoalFallbackResult f = r.Fallback;
            if (f == null)
                p.Lines.Add(new ReturnLine(WarningKind.Info, "No lower goal was worked out."));
            else if (f.Kind == FallbackKind.Recommended && f.Recommended != null)
                p.Lines.Add(new ReturnLine(WarningKind.Info, "Recommended lower goal: " + GoalName(f.Recommended) + " (needs " + Dv(f.Recommended.NeededDvMps)
                    + " m/s, the upper stage has " + Dv(r.Upper != null ? r.Upper.AvailableMps : double.NaN) + " m/s)."));
            else if (f.Kind == FallbackKind.NothingReachable)
                p.Lines.Add(new ReturnLine(WarningKind.Warn, "No lower goal fits: only expending the booster reaches a goal."));
            else
                p.Lines.Add(new ReturnLine(WarningKind.Info, Sentence(f.Text)));

            string short_ = Dv(v.ShortfallMps);
            switch (choice)
            {
                case ConflictChoice.ExpendBooster:
                    p.Lines.Add(new ReturnLine(WarningKind.Info, "Your choice: expend the booster. Lift flies as usual, with no early separation."));
                    break;
                case ConflictChoice.RecoverLowerGoal:
                {
                    int? km = LiftReturnChoices.LowerGoalKm(choice, r, targetKm, out string why);
                    if (!orbitGoal)
                        p.Lines.Add(new ReturnLine(WarningKind.Warn, "Your choice: recover and fly the lower goal. It applies to an Orbit launch only: Lift flies to the original goal and the upper stage falls " + short_ + " m/s short."));
                    else if (km.HasValue)
                        p.Lines.Add(new ReturnLine(WarningKind.Info, "Your choice: recover the booster and fly the upper stage to " + km.Value.ToString(Inv) + " km instead of " + Num(targetKm) + " km."));
                    else
                        p.Lines.Add(new ReturnLine(WarningKind.Warn, "Your choice: recover and fly the lower goal, but " + why + ". Lift flies to the original goal and the upper stage falls " + short_ + " m/s short."));
                    break;
                }
                default:
                    p.Lines.Add(new ReturnLine(WarningKind.Warn, "Your choice: recover the booster. The upper stage falls " + short_ + " m/s short of the original goal."));
                    break;
            }
        }

        // ---- in flight ----

        /// <summary>The live block from the separation's state (null: nothing to show). <paramref name="live"/> is read-only data.</summary>
        public static LiftReturnLiveView Live(LiftReturnLive live)
        {
            var view = new LiftReturnLiveView();
            if (live == null) return view;
            view.Shown = true;
            string reason = Sentence(live.Reason);
            switch (live.State)
            {
                case LiftReturnLiveState.NotArmed:
                    view.PillText = "Return: not armed";
                    view.Lines.Add(new ReturnLine(WarningKind.Info, string.IsNullOrEmpty(live.Reason) ? "Nothing was armed: Lift flies as usual." : Sentence(StripArming(live.Reason))));
                    break;
                case LiftReturnLiveState.Armed:
                    view.PillKind = StatusKind.Info;
                    view.PillText = double.IsNaN(live.SlackMps) ? "Return armed · measuring" : "Return armed · margin " + Signed(live.SlackMps) + " m/s";
                    view.Rows.Add(new ReturnRow("Margin if cut now", double.IsNaN(live.SlackMps) ? Dash : Signed(live.SlackMps) + " m/s",
                        double.IsNaN(live.SlackMps) ? StatusKind.Neutral : live.SlackMps > 0 ? StatusKind.Ok : StatusKind.Alert));
                    view.Rows.Add(new ReturnRow("Booster needs", Dv(live.NeededMps) + " m/s"));
                    view.Rows.Add(new ReturnRow("Booster has if cut now", Dv(live.AvailableMps) + " m/s"));
                    view.Rows.Add(new ReturnRow("Expected cut", double.IsNaN(live.ExpectedCutS) ? Dash : "T+" + ReturnLiveModel.Met(live.ExpectedCutS)));
                    if (!double.IsNaN(live.ExpectedCutS) && !double.IsNaN(live.SinceLiftoffS) && live.ExpectedCutS > live.SinceLiftoffS)
                        view.Rows.Add(new ReturnRow("Cut in about", Dv(live.ExpectedCutS - live.SinceLiftoffS) + " s"));
                    view.Lines.Add(new ReturnLine(WarningKind.Info, "These are the booster alone, as if it were separated now: they fall while it burns, and it is cut when the margin is used up."));
                    break;
                case LiftReturnLiveState.Cutting:
                    view.PillKind = StatusKind.Info; view.PillText = "Cutting the booster: throttle held at 0";
                    AddCutRows(view, live);
                    break;
                case LiftReturnLiveState.Verifying:
                    view.PillKind = StatusKind.Info; view.PillText = "Separating: checking the split";
                    AddCutRows(view, live);
                    break;
                case LiftReturnLiveState.Settling:
                    view.PillKind = StatusKind.Info; view.PillText = "Separated: settling the upper stage";
                    AddCutRows(view, live);
                    break;
                case LiftReturnLiveState.Separated:
                    view.PillKind = StatusKind.Ok;
                    view.PillText = double.IsNaN(live.CutAtS) ? "Booster separated" : "Booster separated at T+" + ReturnLiveModel.Met(live.CutAtS);
                    AddCutRows(view, live);
                    view.Lines.Add(new ReturnLine(WarningKind.Info, "Switch to the booster and press Return on the Return tab."));
                    if (!string.IsNullOrEmpty(reason)) view.Lines.Add(new ReturnLine(WarningKind.Info, reason));
                    break;
                case LiftReturnLiveState.GaveUp:
                    view.PillKind = StatusKind.Neutral; view.PillText = "Gave up: the booster is not recoverable in this flight";
                    view.Lines.Add(new ReturnLine(WarningKind.Info, "Nothing was touched; Lift flies as usual."));
                    if (!string.IsNullOrEmpty(reason)) view.Lines.Add(new ReturnLine(WarningKind.Info, reason));
                    break;
                case LiftReturnLiveState.Refused:
                    view.PillKind = StatusKind.Alert; view.PillText = "The cut was refused";
                    view.Lines.Add(new ReturnLine(WarningKind.Warn, string.IsNullOrEmpty(reason) ? "A guard said no; nothing was fired." : reason));
                    break;
                case LiftReturnLiveState.Failed:
                    view.PillKind = StatusKind.Alert; view.PillText = "The separation failed";
                    view.Lines.Add(new ReturnLine(WarningKind.Block, string.IsNullOrEmpty(reason) ? "Something went wrong during the cut." : reason));
                    AddCutRows(view, live);
                    break;
                default:
                    view.PillKind = StatusKind.Neutral; view.PillText = "The return plan was stopped";
                    if (!string.IsNullOrEmpty(reason)) view.Lines.Add(new ReturnLine(WarningKind.Info, reason));
                    break;
            }
            return view;
        }

        static void AddCutRows(LiftReturnLiveView view, LiftReturnLive live)
        {
            if (!double.IsNaN(live.CutAtS)) view.Rows.Add(new ReturnRow("Cut at", "T+" + ReturnLiveModel.Met(live.CutAtS)));
            if (!double.IsNaN(live.ExpectedCutS)) view.Rows.Add(new ReturnRow("Expected", "T+" + ReturnLiveModel.Met(live.ExpectedCutS)));
            if (!double.IsNaN(live.SlackMps)) view.Rows.Add(new ReturnRow("Margin at the last read", Signed(live.SlackMps) + " m/s"));
        }

        // ---- the Return tab ----

        /// <summary>The numbers the Return tab shows (labelled as the Lift plan's) while it has no budget of its own. Any = false for a plan with no computed cut.</summary>
        public static LiftPlanNumbers ForReturnTab(LiftReturnPlanResult r, string placeName)
        {
            var n = new LiftPlanNumbers();
            ReturnPlanResult at = r?.Prediction?.AtCut;
            if (at == null || !at.IsComputed) return n;
            n.Any = true;
            bool found = r.Prediction.Found;
            if (found) n.Separation = ReturnLiveModel.Met(r.Prediction.CutTimeS);
            n.Keep = Dv(at.NeededDv);
            n.Boostback = Dv(at.BoostbackDv);
            n.Landing = Dv(at.LandingDv);
            n.Note = "From the Lift plan" + (string.IsNullOrEmpty(placeName) ? "" : " for " + placeName) + ", predicted from the pad (nothing has flown yet): "
                + (found ? "Lift would cut and separate about T+" + n.Separation + ", " : "")
                + "the booster must hold " + n.Keep + " m/s with the margin and would hold " + Dv(at.AvailableDv)
                + " m/s. After the cut you switch to the booster yourself and press Return; the landing figure is a placeholder.";
            return n;
        }

        // ---- text helpers ----

        public static string Dv(double v) => ReturnLiveModel.Dv(v);

        /// <summary>A delta-v with its sign (+85, -12, 0); a dash for a number that is not there.</summary>
        public static string Signed(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return Dash;
            double rounded = Math.Round(v);
            if (rounded == 0) return "0";
            return (rounded > 0 ? "+" : "-") + Math.Abs(rounded).ToString("0", Inv);
        }

        static string Num(double v) => double.IsNaN(v) || double.IsInfinity(v) ? Dash : v.ToString("0.#", Inv);

        static string GoalName(GoalSpec g) => string.IsNullOrEmpty(g.Label) ? g.Id : g.Label;

        // The first letter capital and a full stop at the end, for a log-style fragment shown as a sentence.
        static string Sentence(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string t = text.Trim();
            t = char.ToUpperInvariant(t[0]) + t.Substring(1);
            char last = t[t.Length - 1];
            return last == '.' || last == '!' || last == '?' ? t : t + ".";
        }

        // "not armed: …" / "armed: …" (the arming line of the log) without its lead word.
        static string StripArming(string note)
        {
            const string lead = "not armed:";
            string n = note.Trim();
            return n.StartsWith(lead, StringComparison.Ordinal) ? n.Substring(lead.Length).Trim() : n;
        }
    }
}
