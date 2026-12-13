using System;
using System.Collections.Generic;
using System.Globalization;
using SkySpaceAgency.Return;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using SkySpaceAgency.Transfer;

namespace SkySpaceAgency.Lift
{
    /// <summary>The numbers of the plan that are the player's to tune later (R3.4); the defaults are the spec's.</summary>
    public sealed class LiftReturnParams
    {
        /// <summary>Samples of the predicted ascent given to the separation search (each one is a solve of the airless impact model).</summary>
        public int MaxSamples = 30;
        /// <summary>The actuation lead the expected separation is brought forward by (s).</summary>
        public double LeadSeconds = 3.0;
        /// <summary>Δv kept back from the upper stack's budget (m/s). 0: the ascent prediction is airless, so what it asks of the upper stack is
        /// a lower bound; the drag losses are not in it.</summary>
        public double UpperReserveMps = 0;
        /// <summary>Steps of the ladder of lower orbits offered when the upper stack falls short.</summary>
        public int LadderSteps = 5;
        /// <summary>The drag factor the ascent is flown with (its drag area is 0 on the pad, see LiftReturnPlan).</summary>
        public double DragFactor = 1.0;
        /// <summary>The model and the game's readout may differ by this fraction before the cross-check line says so (logged only).</summary>
        public double CrossCheckTolerance = 0.05;
        public ConflictChoice Conflict = ConflictChoice.RecoverOriginalGoal;
        public ReturnPlanParams Plan = new ReturnPlanParams();
        public VerdictParams Verdict = new VerdictParams();
    }

    /// <summary>Everything the plan needs, read before the launch (LiftReturnReads) or made up by a test.</summary>
    public sealed class LiftReturnInput
    {
        public ReturnPlace Place;
        public IBoostbackSolver Solver;
        /// <summary>The candidate stages in firing order (Stage descending), each read.</summary>
        public IList<StageCase> Stages = new List<StageCase>();
        public int? PlayerStage;
        /// <summary>The ascent as the predictor is built from it (the predictor itself, and the readings it was built from).</summary>
        public AscentPredictor Predictor;
        public IList<AscentPredictor.StageReading> Readings;
        public float KickDeg, HoldS;
        /// <summary>The same flight for another target apoapsis (km), for the lower goals of the fallback; null: no fallback.</summary>
        public Func<double, AscentPredictor> PredictorForTarget;
        public double TargetKm;
        public string BodyName = "";
        public double Mu, BodyRadiusM, AtmosphereDepthM;
        public double UT0;
        public Vec3 Up0, Downrange, SpinAxis;
        public double SpinRate;
        /// <summary>All the stages of the vessel in firing order (the Δv readout); the plan keeps the ones after the separation. Null when unreadable.</summary>
        public IList<StageDv> AllStages;
        public FactState RecoveryPoints = FactState.Unknown;
        public double SaveDelaySeconds = double.NaN;
        public FactState AllowQuickLoad = FactState.Unknown;
        public LiftReturnParams Params = new LiftReturnParams();
        /// <summary>What the reads noticed (assumptions, things not read): copied into the result's notes.</summary>
        public readonly List<string> Notes = new List<string>();
    }

    /// <summary>A stage the booster could be separated at, for the tab's drop-down (R3.4): the game's stage number, and why the plan cannot use it (null when it can).</summary>
    public readonly struct ReturnStageOption
    {
        public readonly int Stage;
        public readonly string Refusal;
        public ReturnStageOption(int stage, string refusal) { Stage = stage; Refusal = refusal; }
        public bool Possible => Refusal == null;
    }

    /// <summary>A separation as the tab lists it before any check: the candidate and the booster's name.</summary>
    public readonly struct BoosterOption
    {
        public readonly BoosterStageCandidate Candidate;
        public readonly int SNumber, NameStage, Parts;
        public BoosterOption(BoosterStageCandidate candidate, int sNumber, int nameStage, int parts)
        {
            Candidate = candidate; SNumber = sNumber; NameStage = nameStage; Parts = parts;
        }
        /// <summary>The number stored in lift.plan_return_stage: the stage whose firing separates it.</summary>
        public int Activation => Candidate.Stage;
        public bool Possible => BoosterStagePick.HardRefusal(Candidate) == null;
    }

    /// <summary>What the plan found; read-only for the tab (R3.4) and the separation (R3.3). Never null fields except where stated.</summary>
    public sealed class LiftReturnPlanResult
    {
        /// <summary>The stages that fire a decoupler below the ignition stage, in firing order, each with the reason it could not be the booster's (R3.4: the tab's stage list).</summary>
        public readonly List<ReturnStageOption> StageOptions = new List<ReturnStageOption>();
        /// <summary>The stage choice (never null).</summary>
        public BoosterPick Pick = new BoosterPick();
        /// <summary>The chosen candidate, or null.</summary>
        public StageCase Booster;
        /// <summary>The booster's index in the predictor's stage list (CutOptions.booster_stage_index; NOT the game's stage number), or -1.</summary>
        public int PredictorIndex = -1;
        public StartWarningList Warnings = new StartWarningList(new List<StartWarning>());
        public ReturnPlanVerdict Verdict = ReturnPlanVerdict.NotChecked("not planned");
        public SeparationPrediction Prediction;
        public UpperStageResult Upper;
        public GoalFallbackResult Fallback;
        /// <summary>Δv of the whole ascent to the goal, with no early cut (m/s), and what remains after the expected cut; NaN when not flown.</summary>
        public double AscentDvMps = double.NaN, DvAfterCutMps = double.NaN;
        public float MaxQKpa;
        /// <summary>The ascent profile the forecast flew.</summary>
        public AscentProfile Profile = AscentProfile.GravityTurn;
        /// <summary>Seconds after liftoff of the expected separation, NaN when there is none.</summary>
        public double ExpectedSeparationS => Prediction != null && Prediction.Found ? Prediction.CutTimeS : double.NaN;
        /// <summary>The goal the plan recommends when the upper stack falls short, or null.</summary>
        public GoalSpec FallbackGoal => Fallback != null && Fallback.Kind == FallbackKind.Recommended ? Fallback.Recommended : null;
        /// <summary>The part-based model of the booster against the game's own Δv readout for its stage (logged only), or null.</summary>
        public string CrossCheck;
        /// <summary>Why the start must be refused (a Block warning, or a booster that cannot come back), or null.</summary>
        public string RefusalText;
        /// <summary>Lines for the log and the tab, in order: summary first.</summary>
        public readonly List<string> Lines = new List<string>();
        public readonly List<string> Notes = new List<string>();
        public bool PlansReturn(ConflictChoice choice) => Verdict != null && Verdict.PlansReturn(choice);
    }

    /// <summary>The plan, from inputs to a verdict (R3.2): pick the stage, check the start facts, predict where the booster must separate, check
    /// the upper stack after that cut, and offer a lower goal when it falls short. Pure given the predictor and the solver; never throws.
    /// Nothing here fires, stages or throttles: it computes.</summary>
    public static class LiftReturnPlanner
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static LiftReturnPlanResult Plan(LiftReturnInput input)
        {
            var result = new LiftReturnPlanResult();
            try
            {
                Run(input, result);
            }
            catch (Exception e)
            {
                result.Verdict = ReturnPlanVerdict.NotChecked("the plan failed: " + e.GetType().Name + ": " + e.Message);
                result.Lines.Add("return plan: " + result.Verdict.Text);
            }
            return result;
        }

        static void Run(LiftReturnInput input, LiftReturnPlanResult result)
        {
            if (input == null || input.Place == null || input.Solver == null || input.Predictor == null)
            {
                result.Verdict = ReturnPlanVerdict.NotChecked("the plan has no place, solver or ascent prediction");
                result.Lines.Add("return plan: " + result.Verdict.Text);
                return;
            }
            LiftReturnParams p = input.Params ?? new LiftReturnParams();
            result.Profile = input.Predictor.Guided != null ? AscentProfile.Guided : AscentProfile.GravityTurn;
            result.Notes.AddRange(input.Notes);

            // 1. the ascent, flown once without a cut and sampled.
            var flight = new List<AscentPredictor.FlySample>();
            AscentPredictor.Result ascent = input.Predictor.Fly(input.KickDeg, input.HoldS, p.DragFactor, null, null, s => flight.Add(s));
            bool flown = ascent.ok && flight.Count >= 2;
            if (flown)
            {
                result.AscentDvMps = ascent.delta_v;
                result.MaxQKpa = ascent.max_q_kpa;
            }

            // 2. the candidates, with the altitude their booster burns out at.
            var candidates = new List<BoosterStageCandidate>();
            foreach (StageCase c in input.Stages)
            {
                BoosterStageCandidate cand = c.Candidate;
                if (flown && c.BurnReadoutStage != int.MinValue)
                {
                    int index = LiftReturnMapping.PredictorIndex(input.Readings, c.BurnReadoutStage);
                    if (LiftReturnMapping.Burnout(flight, index, out double alt, out _)) cand.BurnoutAltitudeM = alt;
                    // Still burning when the ascent burn ends: it stops (and leaves) there.
                    else if (index == ascent.end.stage_index) cand.BurnoutAltitudeM = ascent.end.altitude;
                }
                candidates.Add(cand);
            }
            result.Pick = BoosterStagePick.Pick(candidates, input.PlayerStage, new BoosterPickParams { AtmosphereDepthM = input.AtmosphereDepthM });
            if (result.Pick.HasStage)
                foreach (StageCase c in input.Stages)
                    if (c.Candidate.Stage == result.Pick.Stage) result.Booster = c;
            foreach (string note in result.Pick.Notes) result.Notes.Add(note);
            foreach (StageCase c in input.Stages)
                result.StageOptions.Add(new ReturnStageOption(c.Candidate.Stage, BoosterStagePick.HardRefusal(c.Candidate)));

            // 3. the start facts and their warnings.
            BoosterModel model = result.Booster?.Model;
            if (result.Booster != null) result.CrossCheck = CrossCheck(result.Booster, p.CrossCheckTolerance);
            result.Warnings = StartWarnings.Evaluate(new StartFacts
            {
                BoosterStageKnown = result.Pick.HasStage,
                StageOnlyProposed = result.Pick.Kind == BoosterPickKind.Proposed,
                Booster = model,
                RecoveryPoints = input.RecoveryPoints,
                SaveDelaySeconds = input.SaveDelaySeconds,
                AllowQuickLoad = input.AllowQuickLoad,
                CrossfeedInfoKnown = false,
            });

            // 4. what stops the prediction (each is a "not checked", never a guess).
            string stop = null;
            if (!result.Pick.HasStage) stop = result.Pick.Reasons.Count > 0 ? result.Pick.Reasons[0] : "no booster stage";
            else if (model == null || !model.IsValid) stop = model == null ? "no booster model" : model.Problem;
            else if (!flown) stop = "the ascent prediction failed" + (string.IsNullOrEmpty(input.Predictor.failure) ? "" : " (" + input.Predictor.failure + ")");
            else if (result.Booster.ParallelBurn) stop = "the booster burns together with engines that stay (parallel staging), which the plan cannot predict yet";
            else
            {
                result.PredictorIndex = result.Booster.BurnReadoutStage == int.MinValue ? -1 : LiftReturnMapping.PredictorIndex(input.Readings, result.Booster.BurnReadoutStage);
                if (result.PredictorIndex < 0) stop = "the booster's burn is not one of the stages of the ascent prediction";
            }
            if (stop != null)
            {
                if (result.Pick.Kind == BoosterPickKind.Refused) stop += " (choose Auto in \"Booster to recover\")";
                result.Verdict = ReturnPlanVerdict.NotChecked(stop);
                Finish(result, input);
                return;
            }

            // 5. where the booster must separate.
            double propellant0 = model.PropellantT;
            List<AscentSample> samples = LiftReturnMapping.BuildSamples(flight, result.PredictorIndex, propellant0, input.UT0, input.Up0, input.Downrange,
                input.SpinAxis, input.SpinRate, p.MaxSamples);
            ReturnPlanParams planParams = p.Plan ?? new ReturnPlanParams();
            if (double.IsNaN(planParams.SurfaceGravity) && input.BodyRadiusM > 0)
                planParams = Copy(planParams, input.Mu / (input.BodyRadiusM * input.BodyRadiusM));
            SeparationPrediction prediction = ReturnPlanner.PredictSeparation(samples, model, input.Place, input.Solver, planParams, p.LeadSeconds);

            // The earlier of "the margin runs out" (above) and "the ascent burn ends with the booster attached": the trigger separates
            // at the end of the burn too, at the first moment its gates allow.
            List<AscentPredictor.FlySample> toCut = flight;
            if (ascent.end.stage_index <= result.PredictorIndex
                && (prediction.Outcome == PredictionOutcome.KeepsSpare || (prediction.Found && prediction.CutTimeS > ascent.ascent_end_s)))
            {
                var gates = new SeparationTriggerParams();
                if (input.Predictor.Coast(ascent.end, p.DragFactor, gates.MinCutSeconds, gates.MinCutAltitudeM, gates.CutMaxQKpa, out AscentPredictor.FlySample at))
                {
                    toCut = new List<AscentPredictor.FlySample>(flight) { ascent.end };
                    if (at.t > ascent.end.t) toCut.Add(at);
                    List<AscentSample> all = LiftReturnMapping.BuildSamples(toCut, result.PredictorIndex, propellant0, input.UT0, input.Up0,
                        input.Downrange, input.SpinAxis, input.SpinRate, toCut.Count);
                    SeparationPrediction atEnd = ReturnPlanner.AtAscentEnd(all.Count > 0 ? all[all.Count - 1] : null, model, input.Place, input.Solver, planParams);
                    atEnd.SamplesUsed = prediction.SamplesUsed;
                    atEnd.SamplesSkipped = prediction.SamplesSkipped;
                    prediction = atEnd;
                }
                else
                    result.Notes.Add("the ascent burn ends before the margin runs out, but no moment to separate was found after it");
            }
            result.Prediction = prediction;

            // 6. the upper stack after that cut.
            if (prediction.Found || prediction.Outcome == PredictionOutcome.KeepsSpare)
            {
                double cutTime = prediction.Found ? prediction.CutTimeS : double.NaN;
                if (!prediction.Found && LiftReturnMapping.Burnout(flight, result.PredictorIndex, out _, out double burnoutTime)) cutTime = burnoutTime;
                if (!double.IsNaN(cutTime))
                {
                    if (DvAfterSeparation(input.Predictor, input, p, cutTime, result.PredictorIndex, out double after))
                    {
                        result.DvAfterCutMps = after;
                        List<StageDv> upper = LiftReturnMapping.UpperStages(input.AllStages, result.Pick.Stage);
                        if (input.AllStages != null && upper.Count > 0)
                            result.Upper = UpperStageCheck.Check(upper, after, p.UpperReserveMps,
                                LiftReturnMapping.CutState(toCut, cutTime, input.Mu, input.BodyRadiusM));
                        else
                            result.Notes.Add("the upper stack's Δv could not be read, so it was not checked");
                    }
                    else
                        result.Notes.Add("the ascent flown with the early cut did not reach the goal, so the upper stack was not checked");
                }
            }

            result.Verdict = ReturnPlanVerdict.Decide(prediction, result.Upper, p.Verdict);

            // 7. a lower goal when the upper stack falls short.
            if (result.Verdict.Kind == ReturnPlanVerdictKind.Conflict && result.Upper != null && result.Upper.Computed)
                result.Fallback = Fallback(input, result, prediction.CutTimeS, p);

            Finish(result, input);
        }

        // What the stages that stay must still spend when the booster leaves at cutTime: the rest of the ascent flown with the early
        // drop, or, when the ascent burn ends first, the circularization alone. False when that flight cannot be flown.
        static bool DvAfterSeparation(AscentPredictor predictor, LiftReturnInput input, LiftReturnParams p, double cutTime, int boosterIndex,
            out double dv)
        {
            dv = double.NaN;
            AscentPredictor.Result r = predictor.Fly(input.KickDeg, input.HoldS, p.DragFactor, null,
                new AscentPredictor.CutOptions { at_time_s = cutTime, booster_stage_index = boosterIndex });
            if (!r.ok) return false;
            if (r.cut_done) dv = r.delta_v_after_cut;
            else if (r.end.stage_index <= boosterIndex) dv = r.circularize_dv;
            else return false;
            return true;
        }

        // Predicted against measured: the Δv the booster's stage gives the stack by the model made from the parts (Isp g ln(m0 / (m0 - propellant)))
        // against the Δv the game's readout shows for that stage. A gap says the propellant or the Isp was read wrong (a crossfeed tank, a recipe).
        static string CrossCheck(StageCase c, double tolerance)
        {
            double model = LiftReturnMapping.StackDv(c.Model, c.BurnStartMassT);
            double diff = LiftReturnMapping.DvDifference(model, c.BurnDvVac);
            if (double.IsNaN(diff)) return "Δv cross-check: not possible (the stage's mass or Δv readout is missing)";
            return string.Format(Inv, "Δv cross-check for stage {0}: parts model {1:0} m/s, game readout {2:0} m/s ({3:+0.0;-0.0}%){4}",
                c.Candidate.Stage, model, c.BurnDvVac, diff * 100.0, Math.Abs(diff) > tolerance ? " - MORE THAN " + (tolerance * 100).ToString("0", Inv) + "% APART" : "");
        }

        static ReturnPlanParams Copy(ReturnPlanParams a, double surfaceGravity) => new ReturnPlanParams
        {
            MarginFraction = a.MarginFraction, EntryBurnDv = a.EntryBurnDv, LandingDv = a.LandingDv, MinLandingTwr = a.MinLandingTwr,
            SurfaceGravity = surfaceGravity, CaseSettings = a.CaseSettings, HeatNote = a.HeatNote,
        };

        // The goals the upper stack could still reach: orbits lower than the target around the same body (a ladder down to the atmosphere
        // plus the clearance), each flown with the same early cut for its own Δv. Other bodies are not offered by this slice.
        static GoalFallbackResult Fallback(LiftReturnInput input, LiftReturnPlanResult result, double cutTime, LiftReturnParams p)
        {
            if (input.PredictorForTarget == null) return null;
            var gp = new GoalFallbackParams();
            var original = new GoalSpec
            {
                Id = "orbit:" + input.TargetKm.ToString("0.#", Inv), BodyName = input.BodyName, BodyRadiusM = input.BodyRadiusM,
                OrbitAltitudeM = input.TargetKm * 1000.0, NeededDvMps = result.DvAfterCutMps, IsHomeBody = true,
                Label = string.Format(Inv, "{0} orbit at {1:0.#} km", input.BodyName, input.TargetKm),
            };
            var candidates = new List<GoalSpec>();
            double floor = input.AtmosphereDepthM + gp.MinHomeClearanceM;
            foreach (double altitude in GoalFallback.LadderAltitudes(original.OrbitAltitudeM, floor, p.LadderSteps))
            {
                AscentPredictor predictor = input.PredictorForTarget(altitude / 1000.0);
                if (predictor == null) continue;
                if (!DvAfterSeparation(predictor, input, p, cutTime, result.PredictorIndex, out double needed)) continue;
                candidates.Add(new GoalSpec
                {
                    Id = "orbit:" + (altitude / 1000.0).ToString("0.#", Inv), BodyName = input.BodyName, BodyRadiusM = input.BodyRadiusM,
                    OrbitAltitudeM = altitude, NeededDvMps = needed, IsHomeBody = true,
                    Label = string.Format(Inv, "{0} orbit at {1:0.#} km", input.BodyName, altitude / 1000.0),
                });
            }
            return GoalFallback.Choose(original, result.Upper.AvailableMps, candidates, gp);
        }

        // The lines for the log and the tab.
        static void Finish(LiftReturnPlanResult r, LiftReturnInput input)
        {
            ReturnPlanVerdict v = r.Verdict;
            string stage = r.Pick.HasStage ? string.Format(Inv, "stage {0}{1}", r.Pick.Stage, r.Pick.Confirmed ? "" : " (proposed)") : "no booster stage";
            if (r.Pick.HasStage && r.Booster != null && r.Booster.NameStage != int.MinValue)
                stage += ", booster " + LiftStageNames.Name(r.Booster.SNumber, r.Booster.NameStage) + " (" + r.Booster.ShownPartCount + " part(s))";
            r.Lines.Add("return plan: " + v.Kind + " - " + stage + ", " + v.Text);
            if (r.Booster != null && r.Booster.Model != null)
                r.Lines.Add("return plan: " + (r.Booster.Model.IsValid ? r.Booster.Model.ToString() : "booster not valid: " + r.Booster.Model.Problem));
            r.Lines.Add("return plan: ascent forecast flown with the " + (r.Profile == AscentProfile.Guided ? "Guided" : "Gravity Turn") + " profile");
            if (r.Prediction != null && r.Prediction.Outcome != PredictionOutcome.NoData)
                r.Lines.Add(string.Format(Inv, "return plan: expected separation {0}, plan at the cut: {1}",
                    r.Prediction.Found ? string.Format(Inv, "{0:0.0} s after liftoff{1}", r.Prediction.CutTimeS, r.Prediction.AtAscentEnd ? " (the ascent burn ends)" : "") : r.Prediction.Outcome.ToString(),
                    r.Prediction.AtCut == null ? "n/a" : ReturnPlanner.Describe(r.Prediction.AtCut)));
            else if (r.Prediction != null)
                r.Lines.Add("return plan: no separation prediction (" + r.Prediction.Reason + ")");
            if (r.CrossCheck != null) r.Lines.Add("return plan: " + r.CrossCheck);
            if (r.Upper != null) r.Lines.Add("return plan: upper stack: " + r.Upper.Text);
            if (r.Fallback != null) r.Lines.Add("return plan: lower goal: " + r.Fallback.Text);
            foreach (StartWarning w in r.Warnings) r.Lines.Add("return plan: " + w.Kind.ToString().ToLowerInvariant() + ": " + w.Text);
            foreach (string note in r.Notes) r.Lines.Add("return plan: note: " + note);
            foreach (string reason in r.Pick.Reasons)
                if (!r.Pick.HasStage) r.Lines.Add("return plan: stage: " + reason);

            // Refuse the start: a Block warning, or a booster that cannot come back at all.
            if (r.Warnings.HasBlock) r.RefusalText = "Return plan: " + r.Warnings.FirstBlockText;
            else if (v.Kind == ReturnPlanVerdictKind.NotRecoverable) r.RefusalText = "Return plan: " + v.Text;
        }
    }
}
