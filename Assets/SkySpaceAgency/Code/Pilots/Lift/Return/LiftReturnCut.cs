using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using SkySpaceAgency.KSPService;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Return;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using SkySpaceAgency.Transfer;
using KSP.Game;
using KSP.Modules;
using KSP.Sim;
using KSP.Sim.impl;
using KSP.Sim.ResourceSystem;
using KTools;

namespace SkySpaceAgency.Lift
{
    // R3.3: the game side of the cut-and-separate sequence (LiftReturnSeparation is the pure part). It exists only for a run whose return plan said
    // the booster plans to return (LiftReturnSeparationGate); LiftPilot holds null otherwise and pays one null check per tick.
    //
    // What it reads (all try/catch'ed; a failed read is FactsOk = false, never a guess):
    //   facts per tick        : staging (StageCount, last stage active), the active vessel's part ids, the booster engines' FinalThrustValue, the lit
    //                           engines that are not the booster's, time warp index, pause.
    //   the plan, at 4 Hz     : the live state through ImpactModel.StateAt(vessel.Orbit), the booster's propellant now (stored mass of the resources its
    //                           engines burn), then ReturnPlanner.Needed (the same function the plan and the Return pilot use).
    // What it does (only on the machine's orders): ActivateNextStage once for the booster's stage, once more for the upper stack when decision 7 says so,
    // SetTimeWarp index 0. It never sets the throttle itself: LiftPilot forces 0 while HoldsThrottle (see its Update) and gives it back by not doing so.
    internal sealed class LiftReturnCut : ISeparationWorld
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        readonly LiftReturnPlan plan;
        readonly ReturnPlace place;
        readonly Action<string> log;
        readonly LiftReturnSeparation machine;
        readonly int stage;
        readonly BoosterModel model;
        readonly ReturnPlanParams planParams;
        readonly HashSet<string> boosterIds;
        readonly HashSet<string> keptIds;
        readonly List<PartComponent> boosterParts;
        readonly HashSet<ResourceDefinitionID> propellantIds;
        readonly ResourceDefinitionDatabase db;

        double liftoffUT = double.NaN;
        ReturnCaseResult lastCase;
        ReturnPlanResult lastPlan;
        double lastPlanUT = double.NaN;
        bool cutLogged, splitLogged, costLogged;
        int evaluations;
        double costSumMs, costMaxMs;
        double carryUntilUT = double.NaN;
        bool carried;
        double plannedSeparationS => plan.Result.ExpectedSeparationS;

        LiftReturnCut(LiftReturnPlan plan, ReturnPlace place, int stage, Action<string> log, BoosterModel model, ReturnPlanParams planParams,
            HashSet<string> boosterIds, HashSet<string> keptIds, List<PartComponent> boosterParts, HashSet<ResourceDefinitionID> propellantIds,
            ResourceDefinitionDatabase db)
        {
            this.plan = plan; this.place = place; this.stage = stage; this.log = log; this.model = model; this.planParams = planParams;
            this.boosterIds = boosterIds; this.keptIds = keptIds; this.boosterParts = boosterParts; this.propellantIds = propellantIds; this.db = db;
            machine = new LiftReturnSeparation(this, log);
        }

        internal LiftReturnSeparation Machine => machine;
        internal bool HoldsThrottle => machine.HoldsThrottle;
        internal bool StandsDownAutoStaging => machine.StandsDownAutoStaging;
        /// <summary>The sequence is over and the place carry-over has been tried: LiftPilot lets go of this object.</summary>
        internal bool Finished => machine.IsEnded && (carried || double.IsNaN(carryUntilUT) || Now() > carryUntilUT);

        static double Now() => GeneralTools.Current_UT;

        // ------------------------------------------------------------------------------------------------------------------ arming

        /// <summary>Builds the cut for this run, or null (with one log line saying why when the gate or the guard says no). Never throws.
        /// <paramref name="choice"/> is the player's answer to a conflict (lift.plan_return_conflict) and <paramref name="marginPercent"/> his margin
        /// (lift.plan_return_margin): the same two numbers the plan was made with (R3.4).</summary>
        internal static LiftReturnCut TryCreate(bool optionOn, LiftReturnPlan plan, ReturnPlace place, VesselComponent vessel, Action<string> log,
            ConflictChoice choice, double marginPercent)
        {
            try
            {
                SeparationArming arming = LiftReturnSeparationGate.Decide(optionOn, plan?.Result, choice);
                if (arming.Message != null) log?.Invoke(arming.Message);
                if (!arming.Arm || place == null || vessel == null) return null;

                LiftReturnPlanResult result = plan.Result;
                int pickedStage = result.Pick.Stage;
                if (!LandingStageDrop.ReadTree(vessel, out List<DropPart> tree, out _, out _, out string why))
                {
                    log?.Invoke("return: not armed: the part tree could not be read (" + why + ")");
                    return null;
                }
                StageDropResult drop = StageDrop.Decide(tree, pickedStage);
                if (!LiftReturnMapping.MayStageBooster(drop, out string reason))
                {
                    log?.Invoke("return: not armed: stage " + pickedStage + " may not be fired (" + (reason ?? drop.Reason) + ")");
                    return null;
                }
                var boosterIds = new HashSet<string>(drop.DroppedIds);
                var keptIds = new HashSet<string>(drop.KeptIds ?? new List<string>());
                if (boosterIds.Count == 0 || keptIds.Count == 0)
                {
                    log?.Invoke("return: not armed: the stage drops " + boosterIds.Count + " part(s) and keeps " + keptIds.Count + ", which is no separation");
                    return null;
                }

                PartOwnerComponent owner = vessel.SimulationObject?.PartOwner;
                ResourceDefinitionDatabase db = GeneralTools.Game?.ResourceDefinitionDatabase;
                var parts = new List<PartComponent>();
                var propellant = new HashSet<ResourceDefinitionID>();
                if (owner != null)
                    foreach (PartComponent part in owner.Parts)
                    {
                        if (part == null || !boosterIds.Contains(part.Guid)) continue;
                        parts.Add(part);
                        if (part.TryGetModuleData<PartComponentModule_Engine, Data_Engine>(out Data_Engine engine) && engine != null)
                            LiftReturnReads.AddPropellants(engine, propellant, db);
                    }
                if (parts.Count != boosterIds.Count || propellant.Count == 0 || db == null)
                {
                    log?.Invoke(string.Format(Inv, "return: not armed: {0} of {1} booster part(s) found, {2} propellant resource(s): the propellant cannot be measured in flight",
                        parts.Count, boosterIds.Count, propellant.Count));
                    return null;
                }
                CelestialBodyComponent body = vessel.mainBody;
                if (body == null || body.radius <= 0)
                {
                    log?.Invoke("return: not armed: no body to plan on");
                    return null;
                }
                var planParams = new ReturnPlanParams { SurfaceGravity = body.gravParameter / (body.radius * body.radius), MarginFraction = LiftReturnChoices.MarginFraction(marginPercent) };
                if (!planParams.IsValid)
                {
                    log?.Invoke("return: not armed: the plan parameters are not valid (surface gravity " + planParams.SurfaceGravity.ToString("0.###", Inv) + ")");
                    return null;
                }
                var cut = new LiftReturnCut(plan, place, pickedStage, log, result.Booster.Model, planParams, boosterIds, keptIds, parts, propellant, db);
                log?.Invoke(string.Format(Inv, "return: armed: stage {0} drops {1} part(s), keeps {2}; margin {3:0}%, conflict choice {4}, expected separation {5}",
                    pickedStage, boosterIds.Count, keptIds.Count, planParams.MarginFraction * 100, choice,
                    double.IsNaN(result.ExpectedSeparationS) ? "unknown" : "T+" + result.ExpectedSeparationS.ToString("0.0", Inv) + " s"));
                return cut;
            }
            catch (Exception e)
            {
                log?.Invoke("return: not armed: " + e.GetType().Name + ": " + e.Message);
                return null;
            }
        }

        // ------------------------------------------------------------------------------------------------------------------ per tick

        /// <summary>One tick, before the subpilot's update. Never throws; whatever goes wrong ends the sequence (the throttle hold with it).</summary>
        internal void Tick(KSPVessel kv, bool inAscent, bool ascentOver)
        {
            if (machine.IsEnded)
            {
                TryCarryOver(kv);
                return;
            }
            try
            {
                if (!inAscent && !ascentOver)
                {
                    // On the pad of a transfer goal the plan simply waits; once it has acted, leaving the flight ends it.
                    if (machine.Phase != SeparationPhase.Armed) machine.Abort("Lift left the ascent");
                    return;
                }
                VesselComponent vessel = kv?.GetActiveSimVessel();
                if (vessel == null)
                {
                    if (machine.Phase != SeparationPhase.Armed) machine.Abort("there is no active vessel");
                    return;
                }
                double ut = Now();
                if (double.IsNaN(liftoffUT) && !vessel.LandedOrSplashed) liftoffUT = ut;
                // The target apoapsis can be reached long before the margin runs out (a high thrust-to-weight rocket): the booster
                // must leave now, before the coast ends in a burn with its fuel.
                if (ascentOver && !double.IsNaN(liftoffUT))
                {
                    if (!machine.AscentEnded && machine.Phase == SeparationPhase.Armed)
                        log?.Invoke(string.Format(Inv, "return: the ascent burn is over at T+{0:0.0} s with the booster attached: deciding the separation now", ut - liftoffUT));
                    machine.NoteAscentEnded(ut);
                }
                if (!machine.NeedsFacts(ut)) return;

                var timer = Stopwatch.StartNew();
                var input = new SeparationInput { TimeS = ut };
                try
                {
                    input.Facts = ReadFacts(vessel);
                    input.FactsOk = true;
                }
                catch (Exception e)
                {
                    input.FactsOk = false;
                    if (machine.Phase != SeparationPhase.Armed) log?.Invoke("return: facts could not be read this tick (" + e.GetType().Name + ")");
                }
                if (machine.WantsPlan(ut))
                {
                    input.PlanEvaluated = true;
                    if (input.FactsOk) input.Plan = Evaluate(vessel, ut);
                    input.SecondsSinceLiftoff = double.IsNaN(liftoffUT) ? 0 : ut - liftoffUT;
                    input.AltitudeM = kv.GetSeaAltitude();
                    input.DynamicPressureKpa = vessel.DynamicPressure_kPa;
                }
                machine.Update(input);
                timer.Stop();
                NoteCost(timer.Elapsed.TotalMilliseconds, input.PlanEvaluated);
                Report(input, kv);
            }
            catch (Exception e)
            {
                machine.Abort("an exception stopped the sequence (" + e.GetType().Name + ": " + e.Message + ")");
            }
        }

        /// <summary>Lift's subpilot waits while true (see <see cref="LiftReturnSeparation.HoldsPilot"/>).</summary>
        internal bool HoldsPilot => machine.HoldsPilot;

        /// <summary>Lift stopped or was reset for another reason: the sequence ends, which releases the throttle hold at once.</summary>
        internal void Abort(string reason) => machine.Abort(reason);

        /// <summary>A read-only copy of where the sequence stands, for the tab (R3.4): the state, the margin of the last evaluation (at most 4 Hz old) and the
        /// times. Reads no game state but the clock; never throws.</summary>
        internal LiftReturnLive Snapshot()
        {
            var live = new LiftReturnLive
            {
                State = LiftReturnLive.StateOf(machine.Phase, machine.EndKind),
                Reason = machine.EndReason ?? "",
                Stage = stage,
                ExpectedCutS = plannedSeparationS,
            };
            try
            {
                if (lastPlan != null && lastPlan.IsComputed)
                {
                    live.SlackMps = lastPlan.SlackDv;
                    live.NeededMps = lastPlan.NeededDv;
                    live.AvailableMps = lastPlan.AvailableDv;
                }
                if (!double.IsNaN(liftoffUT))
                {
                    if (!machine.IsEnded) live.SinceLiftoffS = Now() - liftoffUT;
                    if (!double.IsNaN(machine.CutTimeS)) live.CutAtS = machine.CutTimeS - liftoffUT;
                }
            }
            catch (Exception)
            {
                // A copy for the tab: whatever could not be read stays NaN.
            }
            return live;
        }

        /// <summary>A vessel change right now: is it the split of our own activation (the active vessel holds every part that stays)?</summary>
        internal bool SurvivesVesselChange(KSPVessel kv)
        {
            try
            {
                if (!machine.CanSurviveVesselChange) return false;
                VesselComponent v = kv?.GetActiveSimVessel();
                var ids = PartIds(v);
                bool keep = ids != null && keptIds.All(ids.Contains);
                log?.Invoke("return: vessel change after the activation: the active vessel " + (keep
                    ? "holds every part that stays -> the sequence goes on" : "does not hold the parts that stay -> the sequence stops"));
                return keep;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ------------------------------------------------------------------------------------------------------------------ reads

        static HashSet<string> PartIds(VesselComponent v)
        {
            var parts = v?.SimulationObject?.PartOwner?.Parts;
            if (parts == null) return null;
            var ids = new HashSet<string>();
            foreach (PartComponent p in parts)
                if (p != null) ids.Add(p.Guid);
            return ids;
        }

        SeparationFacts ReadFacts(VesselComponent vessel)
        {
            PartOwnerComponent owner = vessel.SimulationObject.PartOwner;
            StagingComponent staging = vessel.SimulationObject.Staging;
            int count = staging.StageCount;
            var f = new SeparationFacts
            {
                VesselKey = vessel.SimulationObject.GlobalId.Guid.ToString("D"),
                StageCount = count,
                LastStageActive = count > 0 && staging.AvailableStages[count - 1].IsActive,
                SeparationStage = stage,
                Paused = GeneralTools.Game?.UniverseModel?.Time == null || GeneralTools.Game.UniverseModel.Time.IsPaused,
                Warping = TimeWarpTools.CurrentRateIndex != 0,
                BoosterPartsTotal = boosterIds.Count,
                BoosterFullThrustKn = model.ThrustKn,
            };
            double thrust = 0;
            bool thrustKnown = true;
            int attached = 0, upperLit = 0;
            var ids = new HashSet<string>();
            foreach (PartComponent part in owner.Parts)
            {
                if (part == null) continue;
                ids.Add(part.Guid);
                bool booster = boosterIds.Contains(part.Guid);
                if (booster) attached++;
                if (!part.TryGetModuleData<PartComponentModule_Engine, Data_Engine>(out Data_Engine engine) || engine == null) continue;
                if (booster)
                {
                    try { thrust += engine.FinalThrustValue; }
                    catch (Exception) { thrustKnown = false; }
                }
                else if (engine.EngineIgnited && !engine.EngineShutdown)
                    upperLit++;
            }
            f.BoosterPartsAttached = attached;
            f.UpperEnginesLit = upperLit;
            f.BoosterThrustKn = thrustKnown ? thrust : double.NaN;
            f.KeptPartsAllPresent = keptIds.All(ids.Contains);
            return f;
        }

        // The booster's propellant now (t): the stored mass of the resources its engines burn, summed over its parts. NaN when a part cannot be read.
        double MeasurePropellantT()
        {
            double sum = 0;
            foreach (PartComponent part in boosterParts)
            {
                if (part == null) return double.NaN;
                foreach (ContainedResourceData stored in part.PartResourceContainer.GetAllResourcesContainedData())
                    if (propellantIds.Contains(stored.ResourceID))
                        sum += db.GetResourceMass(stored.ResourceID, stored.StoredUnits);
            }
            return sum;
        }

        // The plan from the CURRENT state with the booster's measured propellant: the number the trigger watches. Null = a failed read.
        ReturnPlanResult Evaluate(VesselComponent vessel, double ut)
        {
            try
            {
                double propellant = MeasurePropellantT();
                if (double.IsNaN(propellant) || propellant < 0) return null;
                CelestialBodyComponent body = vessel.mainBody;
                var impactBody = new GameImpactBody(body);
                new ImpactModel(impactBody, ut).StateAt(vessel.Orbit, ut, out Vector3d r, out Vector3d v);
                var state = new SeparationState(ut, new Vec3(r.x, r.y, r.z), new Vec3(v.x, v.y, v.z));
                ReturnPlanResult now = ReturnPlanner.Needed(state, model.WithPropellant(propellant), place, new ImpactBoostbackSolver(impactBody), planParams, lastCase);
                if (now != null && now.IsComputed) lastCase = now.Case;
                lastPlan = now;
                lastPlanUT = ut;
                return now;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ------------------------------------------------------------------------------------------------------------------ world (the machine's orders)

        public GateResult CheckBoosterGate()
        {
            VesselComponent vessel = GeneralTools.Game?.ViewController?.GetActiveSimVessel();
            if (vessel == null) return GateResult.Refuse("no active vessel");
            if (!LandingStageDrop.ReadTree(vessel, out List<DropPart> tree, out _, out int next, out string why))
                return GateResult.Refuse("the part tree could not be read (" + why + ")");
            if (next != stage)
                return GateResult.Refuse(string.Format(Inv, "the next activation is stage {0}, not the booster's stage {1}", next, stage));
            StageDropResult drop = StageDrop.Decide(tree, next);
            if (!LiftReturnMapping.MayStageBooster(drop, out string reason))
                return GateResult.Refuse("the stage would drop " + (reason ?? drop.Reason ?? "something that must stay"));
            if (drop.DroppedIds.Count == 0 || drop.DroppedIds.Any(id => !boosterIds.Contains(id)))
                return GateResult.Refuse("the stage would drop parts that are not the booster's");
            if (drop.KeptIds == null || !keptIds.All(drop.KeptIds.Contains))
                return GateResult.Refuse("the stage would not keep every part of the upper stack");
            return GateResult.Pass;
        }

        public GateResult FireBoosterStage()
        {
            VesselComponent vessel = GeneralTools.Game?.ViewController?.GetActiveSimVessel();
            if (vessel == null) return GateResult.Refuse("no active vessel");
            vessel.ActivateNextStage();
            return GateResult.Pass;
        }

        public GateResult CheckNextStage()
        {
            VesselComponent vessel = GeneralTools.Game?.ViewController?.GetActiveSimVessel();
            if (vessel == null) return GateResult.Refuse("no active vessel");
            if (!LandingStageDrop.ReadTree(vessel, out List<DropPart> tree, out _, out int next, out string why))
                return GateResult.Refuse("the part tree could not be read (" + why + ")");
            StageDropResult r = StageDrop.Decide(tree, next);
            if (r.NoStageLeft) return GateResult.Refuse("no stage left");
            if (!r.MayStage) return GateResult.Refuse("activation " + next + " would drop " + (r.Reason ?? "something that must stay"));
            if (r.DroppedIds != null && r.DroppedIds.Count > 0) return GateResult.Refuse("activation " + next + " would drop " + r.DroppedIds.Count + " part(s)");
            bool holdsEngine = false;
            foreach (PartComponent part in vessel.SimulationObject.PartOwner.Parts)
                if (part != null && part.ActivationStage == next && part.TryGetModuleData<PartComponentModule_Engine, Data_Engine>(out Data_Engine e) && e != null)
                {
                    holdsEngine = true;
                    break;
                }
            if (!holdsEngine) return GateResult.Refuse("activation " + next + " holds no engine");
            return GateResult.Pass;
        }

        public GateResult FireNextStage() => FireBoosterStage();

        public void StopWarp() => TimeWarpTools.SetRateIndex(0, true);

        // ------------------------------------------------------------------------------------------------------------------ log lines

        void NoteCost(double ms, bool planned)
        {
            if (!planned) return;
            evaluations++;
            costSumMs += ms;
            if (ms > costMaxMs) costMaxMs = ms;
            if (!costLogged && evaluations >= 10)
            {
                costLogged = true;
                log?.Invoke(string.Format(Inv, "return: cost: {0:0.00} ms per evaluation on average, {1:0.00} ms at most over {2} evaluation(s) at about 4 Hz",
                    costSumMs / evaluations, costMaxMs, evaluations));
            }
        }

        void Report(SeparationInput input, KSPVessel kv)
        {
            if (!cutLogged && !double.IsNaN(machine.CutTimeS))
            {
                cutLogged = true;
                double since = double.IsNaN(liftoffUT) ? double.NaN : machine.CutTimeS - liftoffUT;
                TriggerDecision d = machine.CutDecision;
                log?.Invoke(string.Format(Inv, "return: cut: T+{0:0.0} s (the plan expected T+{1}), slack {2:0.0} m/s, lead {3:0.0} m/s{4}; needed {5:0} m/s, available {6:0} m/s, boostback {7:0} m/s",
                    since, double.IsNaN(plannedSeparationS) ? "?" : plannedSeparationS.ToString("0.0", Inv), d.Slack, d.LeadMps, d.Late ? ", late" : "",
                    lastPlan?.NeededDv ?? double.NaN, lastPlan?.AvailableDv ?? double.NaN, lastPlan?.BoostbackDv ?? double.NaN));
            }
            if (!splitLogged && !double.IsNaN(machine.SplitTimeS))
            {
                splitLogged = true;
                carryUntilUT = machine.SplitTimeS + 3.0;
                log?.Invoke(string.Format(Inv, "return: separation: activation to split {0:0.00} s, cut to split {1:0.00} s; predicted upper-stack Δv after the cut {2:0} m/s (compare the stage readout now)",
                    machine.SplitTimeS - machine.FireTimeS, machine.SplitTimeS - machine.CutTimeS, plan.Result.DvAfterCutMps));
            }
            if (machine.IsEnded) TryCarryOver(kv);
        }

        // Best effort: the booster's new vessel keeps the place the player chose for the old one (the Return tab reads the choice by vessel id).
        void TryCarryOver(KSPVessel kv)
        {
            if (carried || double.IsNaN(machine.SplitTimeS) || Now() > carryUntilUT) return;
            try
            {
                GameInstance game = GeneralTools.Game;
                VesselComponent active = kv?.GetActiveSimVessel();
                VesselComponent booster = null;
                int best = 0;
                foreach (VesselComponent v in game.UniverseModel.GetAllVessels())
                {
                    if (v == null || ReferenceEquals(v, active) || v.SimulationObject?.PartOwner == null) continue;
                    int n = 0;
                    foreach (PartComponent p in v.SimulationObject.PartOwner.Parts)
                        if (p != null && boosterIds.Contains(p.Guid)) n++;
                    if (n > best) { best = n; booster = v; }
                }
                if (booster == null) return;
                string guid = booster.SimulationObject.GlobalId.Guid.ToString("D");
                carried = true;
                bool ok = ReturnPlaces.Choose(guid, plan.PlaceId);
                log?.Invoke("return: the booster is now " + booster.Name + " (" + best + " part(s)); " + (ok ? "its return place is " + plan.PlaceName : "the return place could not be carried over, choose it on the Return tab"));
            }
            catch (Exception e)
            {
                carried = true;
                log?.Invoke("return: the return place could not be carried over (" + e.GetType().Name + "): choose it on the Return tab");
            }
        }
    }
}
