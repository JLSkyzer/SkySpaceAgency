using System;
using System.Collections.Generic;
using System.Globalization;
using SkySpaceAgency.KSPService;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Transfer;
using KSP.Sim;
using KSP.Sim.impl;
using KTools;

namespace SkySpaceAgency.Return.Pilot.Game
{
    // R2.3: what the Return pilot reads from the game (start inputs, the case, the clearance) and how it turns it into the
    // numbers of the pure rules. Update-time only. Nothing here lights an engine.
    public sealed partial class ReturnPilot
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static Vec3 ToVec(Vector3d v) => new Vec3(v.x, v.y, v.z);

        static double Gravity(VesselComponent vessel)
        {
            var body = vessel?.mainBody;
            if (body == null || !(body.radius > 0)) return double.NaN;
            return body.gravParameter / (body.radius * body.radius);
        }

        // ---------------------------------------------------------------- start

        // Everything the start needs, refusing with reasons (nothing moved yet). On success the place, the case, the budget
        // and the burn are set up.
        bool Prepare(out VesselComponent vessel, out string refusal, out List<string> all)
        {
            refusal = null;
            all = null;
            VesselComponent v = PilotVessel.Active();
            vessel = v;
            double now = GeneralTools.Current_UT;
            var input = new ReturnStartInput { HasVessel = v != null };
            string placeBody = null;
            ReturnPlace chosen = null;
            string guid = null;
            if (v != null)
            {
                burn_dV.Compute_Thrust();
                var body = v.mainBody;
                input.IsActiveVessel = true;
                input.Landed = Safe(() => v.LandedOrSplashed, false);
                input.OnRails = TimeWarpTools.CurrentRateIndex > 0;
                input.Paused = GamePaused();
                input.HasControlSource = Safe(() => v.IsControllable, false);
                input.HasBody = body != null;
                input.BodyName = body?.Name;
                input.BodyHasAtmosphere = body != null && body.hasAtmosphere;
                input.AtmosphereDepthM = body != null && body.hasAtmosphere ? body.atmosphereDepth : 0;
                input.AltitudeAboveGroundM = Safe(() => v.AltitudeFromTerrain, double.NaN);
                input.SurfaceSpeedMps = Safe(() => current_vessel.VesselVehicle.SurfaceSpeed, double.NaN);
                input.PeriapsisAltitudeM = PeriapsisAltitude(v, now);
                input.EngineCount = engines.ReadEngines(v).Count;
                Booster = ReadBoosterFacts(v, input.EngineCount);   // R2.5: for the tab, also when the start is refused below
                // R2.4: the hand-over to Land needs Redux's impact prediction on a body with air: say it now, not at the end of the coast.
                input.RelayProblem = ReturnRelay.StartProblem(input.BodyHasAtmosphere,
                    input.BodyHasAtmosphere ? Safe(() => ReduxImpactPrediction.AtmoSettingsProblem(), null) : null);
                double dv = Safe(() => v.VesselDeltaV != null ? v.VesselDeltaV.TotalDeltaVVac : double.NaN, double.NaN);
                input.DeltaVMps = dv;
                if (PlaceReads.Vessel(out string vBody, out _, out _, out guid, out string why))
                {
                    chosen = ReturnPlaces.Store.ChoiceFor(guid);
                    placeBody = vBody;
                }
                else
                {
                    logger.LogInfo($"[Return] start: no place read for the v ({why})");
                }
                input.PlaceChosen = chosen != null;
            }

            ReturnStartVerdict verdict = ReturnStartRules.Check(input, new ReturnStartParams());
            logger.LogInfo("[Return] start: " + verdict.Describe());
            if (!verdict.CanStart)
            {
                refusal = verdict.Reason;
                all = new List<string>(verdict.Problems);
                return false;
            }

            if (!string.Equals(chosen.Body, placeBody, StringComparison.OrdinalIgnoreCase))
            {
                refusal = $"Return: the chosen place ({chosen.Name}) is on {chosen.Body}, the vessel is at {placeBody}.";
                return false;
            }
            if (double.IsNaN(input.DeltaVMps) || double.IsInfinity(input.DeltaVMps))
            {
                refusal = "Return: the game has no delta-v figure for the vessel yet. Wait a moment and try again.";
                return false;
            }

            place = chosen;
            vessel_id = PilotVessel.IdOf(vessel);
            body_name = placeBody;
            parent_hint = null;
            next_hint_UT = 0;

            // The case, and for a burn the delta-v it needs (the same first solve BoostBackBurn makes).
            if (!ComputeCase(vessel, now, default, true, out ReturnCaseResult result, out double impactLat, out double impactLon, out double boostbackDv, out string caseProblem))
            {
                refusal = "Return: " + caseProblem;
                return false;
            }
            case_result = result;
            BoostbackDv = result.HasBoostPhase ? boostbackDv : 0;
            logger.LogInfo($"[Return] case: {result.Reason} (along {result.AlongTrackMetres:0} m, cross {result.CrossTrackMetres:0} m; " +
                $"no-burn impact lat {impactLat:0.000} lon {impactLon:0.000}, airless model: drag is ignored)");

            // The budget. R2.4 hands the entry and the landing to Land, which sizes its own burns: the entry burn counts 0 (the heat
            // guard of Land spends what it needs) and the landing keeps Land's 600 m/s boost-back reserve as a placeholder.
            double g = Gravity(vessel);
            double twr = g > 0 ? burn_dV.full_dv / g : 0;
            LandingDvPlaceholder = BoostBackBurn.landing_reserve_mps;
            var budgetInput = new ReturnBudgetInput
            {
                BoostbackDv = BoostbackDv,
                EntryBurnDv = 0,
                LandingDv = LandingDvPlaceholder,
                AvailableDv = input.DeltaVMps,
                ThrustToWeightAtLanding = twr,
                HasControlSource = input.HasControlSource,
                Heat = ReturnHeatVerdict.NotJudged,
                HeatNote = "heat is not judged by the Return: Land's heat guard handles the entry",
            };
            Budget = ReturnBudget.Evaluate(budgetInput);
            logger.LogInfo(string.Format(Inv,
                "[Return] budget: boostback {0:0} m/s, entry 0 m/s (placeholder: Land's heat guard decides), landing {1:0} m/s (placeholder, Land's boost-back reserve), " +
                "needed {2:0} m/s with the margin, available {3:0} m/s, thrust-to-weight now {4:0.00} -> {5}",
                BoostbackDv, LandingDvPlaceholder, Budget.NeededDv, Budget.AvailableDv, twr,
                Budget.Feasible ? "feasible" : string.Join("; ", Budget.Reasons())));
            if (!Budget.Feasible)
            {
                all = Budget.Reasons();
                refusal = all.Count > 0 ? "Return: " + all[0] : "Return: the budget is not feasible.";
                return false;
            }

            // The engines: a burn needs a set that gives its thrust (already-lit engines are free).
            if (result.HasBoostPhase)
            {
                double weightKn = burn_dV.mass * g;
                BurnPlan plan = EngineRules.PlanBurn(engines.ReadEngines(vessel), new BurnNeed("boostback", Math.Max(1e-6, 0.5 * weightKn)));
                logger.LogInfo($"[Return] engines: boostback plan: {plan.Reason}");
                if (!plan.Feasible)
                {
                    refusal = "Return: the engines cannot fly the burn: " + plan.Reason;
                    return false;
                }
            }

            // Set up the burn and the prediction log; the machine starts in TryStart.
            boost = null;
            if (result.HasBoostPhase)
                boost = CreateBoost();
            predictions = new PredictionLog(vessel.mainBody.radius);
            if (predictions.Predict(ReturnPhase.Separation, now, impactLat, impactLon))
                logger.LogInfo(PredictionLog.FormatPrediction(predictions.Records[predictions.Records.Count - 1]));
            return true;
        }

        // R2.5: the booster's name, its engine and stage counts, and Redux's recovery point for it (one read of the Stage Recovery
        // records), once per Start. Every read is optional: what the game does not give stays unknown.
        BoosterFacts ReadBoosterFacts(VesselComponent v, int engineCount)
        {
            string name = Safe(() => v.Name, null);
            int stages = Safe(() => v.SimulationObject?.Staging?.StageCount ?? -1, -1);
            ClearanceReads.BoosterLookup look = ClearanceReads.LookupBooster(PilotVessel.IdOf(v));
            return new BoosterFacts(name, engineCount, stages, look.Recovery, look.Met, look.Status);
        }

        BoostBackBurn CreateBoost()
        {
            var burn = new BoostBackBurn(MakeContext());
            burn.Start();
            return burn;
        }

        static T Safe<T>(Func<T> read, T fallback)
        {
            try { return read(); }
            catch (Exception) { return fallback; }
        }

        // Altitude of the periapsis over the surface (m), below 0 for a coast that comes down; NaN when unreadable.
        static double PeriapsisAltitude(VesselComponent vessel, double now)
        {
            try
            {
                var model = new ImpactModel(vessel.mainBody, now);
                model.StateAt(vessel.Orbit, now, out Vector3d r, out Vector3d v);
                return ImpactModel.PeriapsisRadius(r, v, vessel.mainBody.gravParameter) - vessel.mainBody.radius;
            }
            catch (Exception)
            {
                return double.NaN;
            }
        }

        // ---------------------------------------------------------------- the case

        // Where the chosen place lies against the airless no-burn impact point (along and across the ground track), as a case.
        // wantDv: also size the boostback by the same solve BoostBackBurn makes first.
        bool ComputeCase(VesselComponent vessel, double now, ReturnCaseResult previous, bool wantDv,
            out ReturnCaseResult result, out double impactLat, out double impactLon, out double dvMps, out string problem)
        {
            result = default;
            impactLat = impactLon = dvMps = double.NaN;
            problem = null;
            var body = vessel.mainBody;
            var model = new ImpactModel(body, now);
            model.StateAt(vessel.Orbit, now, out Vector3d r, out Vector3d v);
            double terrainRadius = model.TerrainRadius(place.Latitude, place.Longitude);
            if (!model.Impact(r, v, now, terrainRadius, out double impactUT, out Vector3d p))
            {
                problem = "the coast does not come down to the surface (no impact point): a Return needs a suborbital trajectory.";
                return false;
            }
            Vector3d impactFixed = model.BodyFixed(p, impactUT);
            Vector3d vesselFixed = model.BodyFixed(r, now);
            Vector3d placeFixed = model.SurfaceUp(place.Latitude, place.Longitude) * terrainRadius;
            model.LatLon(impactFixed, out impactLat, out impactLon);

            if (!ReturnGeometry.AlongCross(ToVec(impactFixed), ToVec(placeFixed), ToVec(vesselFixed), body.radius, out double along, out double cross))
            {
                problem = "the flight has no ground track to measure the place against (the vessel hardly moves over the ground).";
                return false;
            }
            // The sign of cross depends on the handedness of the body frame (Split assumes right-handed): only |cross| decides, the
            // sign is log information (to check in game against the map).
            result = ReturnCase.Decide(along, cross, previous, case_settings);
            if (!result.IsValid)
            {
                problem = result.Reason;
                return false;
            }

            if (wantDv)
            {
                dvMps = 0;
                if (result.HasBoostPhase)
                {
                    var site = new LandingTargeting.TargetSite(model, place.Latitude, place.Longitude, 0);
                    if (!BoostBackBurn.GroundTrackBack(r, v, out Vector3d back))
                    {
                        problem = "the boostback needs the vessel to be moving over the ground.";
                        return false;
                    }
                    double startSize = (v - r.normalized * Vector3d.Dot(v, r.normalized)).magnitude;
                    if (!BoostBackBurn.SolveByDirection(model, site, r, v, now, back, double.NaN, startSize, out Vector3d dv, out _))
                    {
                        problem = "no boostback burn reaches the place from here.";
                        return false;
                    }
                    dvMps = dv.magnitude;
                }
            }
            return true;
        }

        // Each cycle until the flip ends: the case follows the (moving) no-burn impact, with the hysteresis of the rules.
        void UpdateCase(VesselComponent vessel, double now)
        {
            if (!ComputeCase(vessel, now, case_result, false, out ReturnCaseResult result, out _, out _, out _, out string problem))
            {
                // A bad cycle keeps the last case; it is logged when it changes.
                LogOnce("case-problem:" + problem, "[Return] case: not updated this cycle: " + problem);
                return;
            }
            if (result.Kind != case_result.Kind)
                logger.LogInfo($"[Return] case changed {case_result.Kind} -> {result.Kind}: {result.Reason}");
            case_result = result;

            if (case_result.HasBoostPhase && boost == null)
            {
                // One attitude controller at a time: the burn takes over from the plain retrograde hold.
                if (flip_held) { try { flip_hold.Release(); } catch (Exception) { } flip_held = false; }
                boost = CreateBoost();
            }
            else if (!case_result.HasBoostPhase && boost != null && state.Phase != ReturnPhase.Boostback)
            {
                logger.LogInfo("[Return] case: no burn needed any more, the burn is dropped");
                boost.Release();
                boost = null;
            }
        }

        readonly HashSet<string> logged_once = new HashSet<string>();

        void LogOnce(string key, string line)
        {
            if (logged_once.Add(key))
                logger.LogInfo(line);
        }

        // ---------------------------------------------------------------- the clearance

        void UpdateClearance(VesselComponent vessel, double now)
        {
            // Every frame while an engine may run, five times a second otherwise (the read walks every vessel).
            bool burning = state.Phase == ReturnPhase.Boostback;
            if (!burning && now < next_read_UT)
                return;
            next_read_UT = now + 0.2;

            Vec3? burnDirection = null;
            bool burnAhead = case_result.HasBoostPhase;
            if (burnAhead && boost != null && boost.HasBurn)
            {
                try
                {
                    Vec3 z = ClearanceReads.ZupFromBodyFrame(boost.BurnVector, vessel.mainBody);
                    if (z.IsFinite && z.Length > 0) burnDirection = z.Normalized;
                }
                catch (Exception e)
                {
                    LogOnce("zup:" + e.GetType().Name, "[Return] clearance: the burn direction could not be put in the celestial frame: " + e.Message);
                }
            }

            if (parent_hint == null && now >= next_hint_UT)
            {
                // One read of the Stage Recovery records gives the upper stage's GUID and the recovery point's facts (R2.5).
                ClearanceReads.BoosterLookup look = ClearanceReads.LookupBooster(vessel_id);
                parent_hint = look.ParentHint;
                next_hint_UT = now + 2;
                if (look.Recovery != RecoveryLookup.NotRead)
                    Booster = Booster.WithRecovery(look.Recovery, look.Met, look.Status);
            }

            ClearanceRead read = ClearanceReads.Read(vessel, ClearanceReads.DefaultSearchRadiusM, burnDirection, parent_hint);
            read_UT = now;
            read_direction = burnDirection;
            read_plume_error_deg = double.NaN;
            if (read.Found && burnDirection.HasValue && read.PlumeNow.IsFinite && read.PlumeNow.Length > 0 && read.PlumeUsed.Length > 0)
            {
                read_plume_error_deg = Vec3.AngleDegrees(read.PlumeNow, read.PlumeUsed);
                if (state.Phase == ReturnPhase.Boostback)
                    LogOnce("plume-angle", $"[Return] clearance: the engines' plume is {read_plume_error_deg:0.0} deg from the planned plume at the first read of the boostback");
            }
            ClearanceParams p = burnAhead ? fire_clearance : rotate_clearance;
            // The booster's own acceleration matters: the stage may sit ahead of the nose. In the stage's frame relative to the
            // booster the acceleration is the opposite of the booster's (full thrust, the worst case).
            Vec3? relAcceleration = null;
            if (burnAhead && burnDirection.HasValue)
            {
                double a = 0;
                try { a = context_max_accel(); } catch (Exception) { }
                if (a > 0 && !double.IsNaN(a) && !double.IsInfinity(a))
                    relAcceleration = burnDirection.Value * -a;
            }
            string line = ClearanceReads.LogLine(read, out ClearanceResult result, p, relAcceleration);
            gate_result = result;
            gate_read = read.Status == ClearanceReadStatus.Found ? GateRead.Found
                : read.Status == ClearanceReadStatus.NothingNearby ? GateRead.NothingNearby : GateRead.Failed;

            Clearance = ViewOf(read, result);

            // One log line per change of verdict, and one every 5 s while it stays (not one per frame).
            string key = gate_read + "/" + (result == null ? "-" : result.DistanceOk + "," + result.ConeOk + "," + result.PathOk) + "/" + (burnDirection.HasValue ? "dir" : "nodir");
            if (key != last_clearance_key || now - last_clearance_log_UT >= 5)
            {
                if (key != last_clearance_key || state.Phase != ReturnPhase.Coast)
                    logger.LogInfo(line + (burnAhead ? " | for the planned burn (cone widened by the attitude margin)" : " | no burn ahead"));
                last_clearance_key = key;
                last_clearance_log_UT = now;
            }
        }

        static ReturnClearanceView ViewOf(ClearanceRead read, ClearanceResult result)
        {
            if (read == null || read.Status == ClearanceReadStatus.Failed)
                return ReturnClearanceView.Unknown("clearance read failed: " + (read?.Reason ?? "no read"));
            if (read.Status == ClearanceReadStatus.NothingNearby)
                return new ReturnClearanceView(CheckState.Pass, CheckState.Pass, CheckState.Pass, "no other vessel nearby");
            if (result == null || result.BadInput)
                return ReturnClearanceView.Unknown("the clearance could not be evaluated");
            return new ReturnClearanceView(
                result.DistanceOk ? CheckState.Pass : CheckState.Fail,
                result.ConeOk ? CheckState.Pass : CheckState.Fail,
                result.PathOk ? CheckState.Pass : CheckState.Fail,
                result.AllPass ? "every check passes" : result.Reason);
        }

        // ---------------------------------------------------------------- the machine's input

        ReturnInput BuildInput(VesselComponent vessel, double now)
        {
            bool burnAhead = case_result.HasBoostPhase;
            double age = double.IsNaN(read_UT) ? double.NaN : now - read_UT;
            GateDecision rotate;
            if (burnAhead && (boost == null || !boost.HasBurn))
                rotate = new GateDecision(false, "waiting for the burn solution (its direction is what the clearance needs)");
            else
                rotate = ReturnGate.Rotate(burnAhead, gate_read, gate_result, age, burnAhead ? DirectionDriftFor(read_direction) : 0, gate_params);

            double attitude = 180;
            if (burnAhead)
            {
                if (boost != null && boost.HasHeld) attitude = boost.AttitudeErrorDeg;
            }
            else if (flip_held)
            {
                attitude = flip_hold.attitude_error_deg;
            }

            var body = vessel.mainBody;
            double miss = boost != null && !double.IsNaN(boost.FinalMissMetres) ? boost.FinalMissMetres : 0;
            return new ReturnInput
            {
                Time = now,
                Case = case_result.Kind,
                ClearancePassed = rotate.Open,
                AttitudeErrorDeg = attitude,
                BoostbackMiss = miss,
                BoostbackDone = boost != null && boost.finished && boost.failure_reason == null,
                Altitude = Safe(() => vessel.AltitudeFromTerrain, double.NaN),
                Speed = Safe(() => current_vessel.VesselVehicle.SurfaceSpeed, double.NaN),
                VerticalSpeed = Safe(() => current_vessel.VesselVehicle.VerticalSpeed, double.NaN),
                HeatRatio = double.NaN,
                HeatLimit = double.NaN,
                EntryBurnWanted = false,      // the entry is Land's (R2.4)
                EntryBurnAltitude = double.NaN,
                InterfaceAltitude = body != null && body.hasAtmosphere ? body.atmosphereDepth : 5000.0,
                EngineLightPossible = false,  // the entry and landing burns are Land's (R2.4): the machine never lights them itself
                Landed = false,
                AbortRequested = abort_requested,
            };
        }

        double DirectionDriftFor(Vec3? readDirection)
        {
            if (!readDirection.HasValue || boost == null || !boost.HasBurn)
                return double.NaN;
            return DirectionDrift();
        }

        static string DescribeInput(ReturnInput i) =>
            string.Format(Inv, "altitude {0}, speed {1}, vertical speed {2}, attitude error {3}", i.Altitude, i.Speed, i.VerticalSpeed, i.AttitudeErrorDeg);

        // ---------------------------------------------------------------- predictions

        // The airless landing point now (what the coast would do with no more burn), logged as the prediction of this moment.
        void LogPrediction(VesselComponent vessel, double now, string when)
        {
            try
            {
                var model = new ImpactModel(vessel.mainBody, now);
                model.StateAt(vessel.Orbit, now, out Vector3d r, out Vector3d v);
                double terrainRadius = model.TerrainRadius(place.Latitude, place.Longitude);
                if (!model.Impact(r, v, now, terrainRadius, out double impactUT, out Vector3d p))
                {
                    logger.LogInfo($"[Return] predicted ({when}): the coast does not come down");
                    return;
                }
                model.LatLon(model.BodyFixed(p, impactUT), out double lat, out double lon);
                double miss = LandingPilot.HaversineDistanceMeters(lat, lon, place.Latitude, place.Longitude, vessel.mainBody.radius);
                if (predictions != null && predictions.Predict(state.Phase, now, lat, lon))
                    logger.LogInfo(PredictionLog.FormatPrediction(predictions.Records[predictions.Records.Count - 1]) + $" ({when}, airless model, {miss:0} m from the place)");
                var redux = ReduxImpactPrediction.GetFlown(vessel);
                if (redux.usable)
                {
                    double reduxMiss = LandingPilot.HaversineDistanceMeters(redux.latitude, redux.longitude, place.Latitude, place.Longitude, vessel.mainBody.radius);
                    logger.LogInfo($"[Return] predicted ({when}) by Redux, with the air: lat {redux.latitude:0.000} lon {redux.longitude:0.000}, {reduxMiss:0} m from the place");
                }
                else
                {
                    logger.LogInfo($"[Return] predicted ({when}) by Redux: {redux.state}");
                }
            }
            catch (Exception e)
            {
                logger.LogWarning($"[Return] prediction ({when}) failed: {e.GetType().Name}: {e.Message}");
            }
        }
    }
}
