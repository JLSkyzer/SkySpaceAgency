using System;
using System.Collections.Generic;
using System.Linq;
using SkySpaceAgency.Bridge;
using SkySpaceAgency.KSPService;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Return;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using SkySpaceAgency.Transfer;
using KSP.Game;
using KSP.Modules;
using KSP.Sim;
using KSP.Sim.DeltaV;
using KSP.Sim.impl;
using KSP.Sim.ResourceSystem;
using KTools;

namespace SkySpaceAgency.Lift
{
    // R3.2: what the Lift's return plan reads from the live vessel BEFORE the launch, as plain records (LiftReturnMapping turns them into the
    // R3.1 inputs). Read-only: nothing here fires an engine, stages, sets the throttle or writes to the vessel. Every read is in a try or
    // checks for null; a read that fails leaves the thing unknown (an invalid booster model, a missing fact), never a guess.
    //
    // What the game gives, and how (all names are the ones the mod already uses elsewhere):
    //   parts and tree      : PartOwnerComponent.Parts through ReentryContext.ReadParts, then StageDrop.Decide per stage (the kept side is the one
    //                         with the control owner), so the booster of a stage = the pieces that leave with it.
    //   masses              : PartComponent.TotalMass (dry + resources + green); the propellant is the stored mass of the resources the dropped
    //                         engines burn (Data_Engine.PropellantStates, recipe ingredients too), minus nothing else: every other resource is
    //                         counted as dry. ElectricCharge is read as stored units.
    //   engines             : VesselDeltaV.StageInfo[*].EnginesActiveInStage (ThrustASL, ThrustVac, IspVac), once per Data_Engine.
    //   flags               : Data_Command (minimumCrew), Data_SolarPanel, PartComponentModule_Generator / _ResourceConverter, Data_ReactionWheel,
    //                         Data_RCS, Data_Gimbal.
    //   the ascent          : AscentPredictor.ReadBody / ReadStages and a pad Start.
    //   Redux's recovery    : StageRecoveryAccess (points on, save delay) and the AllowQuickLoad difficulty option.
    internal static partial class LiftReturnReads
    {
        // ---------------------------------------------------------------- the place

        /// <summary>The return place the player chose for the active vessel (Return tab), or null; the vessel's body name in <paramref name="bodyName"/>.</summary>
        internal static ReturnPlace ReadPlace(out string bodyName)
        {
            bodyName = null;
            if (!PlaceReads.Vessel(out string body, out _, out _, out string guid, out _)) return null;
            bodyName = body;
            return ReturnPlaces.Store.ChoiceFor(guid);
        }

        // ---------------------------------------------------------------- the whole input

        /// <summary>Builds the plan's input from the active vessel on the pad; null with <paramref name="problem"/> when something needed for any plan
        /// at all is missing (no vessel, no parts, no body).</summary>
        internal static LiftReturnInput Read(VesselComponent vessel, LiftSettings settings, ReturnPlace place, out string problem)
        {
            problem = null;
            var body = vessel?.mainBody;
            var staging = vessel?.SimulationObject?.Staging;
            var owner = vessel?.SimulationObject?.PartOwner;
            if (vessel == null || body == null || staging == null || owner == null)
            {
                problem = "the vessel, its body, its parts or its stages cannot be read";
                return null;
            }
            double now = GeneralTools.Current_UT;
            var input = new LiftReturnInput
            {
                Place = place,
                BodyName = body.Name,
                Mu = body.gravParameter,
                BodyRadiusM = body.radius,
                AtmosphereDepthM = body.hasAtmosphere ? body.atmosphereDepth : 0,
                UT0 = now,
                TargetKm = settings.target_Ap_km,
                KickDeg = settings.gravity_turn_pitch_kick_deg.V,
                HoldS = settings.gravity_turn_hold_time_s.V,
                // R3.4: the player's margin, conflict choice and booster stage (defaults 15 %, recover anyway, Auto: what the plan always used).
                Params = LiftReturnChoices.Params(settings.plan_return_margin.V, settings.plan_return_conflict.V),
                PlayerStage = LiftReturnChoices.PlayerStage(settings.plan_return_stage.V),
            };

            List<string> notes = input.Notes;

            // The impact model and its solver: the same airless model as the Return pilot (one implementation).
            var impactBody = new GameImpactBody(body);
            input.Solver = new ImpactBoostbackSolver(impactBody);

            // The pad frame, in the model's axes: up, the heading direction, the spin.
            var model = new ImpactModel(impactBody, now);
            model.StateAt(vessel.Orbit, now, out Vector3d r, out Vector3d v);
            Vec3 up = ToVec(r).Normalized;
            Vector3d spinVector = impactBody.Spin;
            input.SpinRate = spinVector.magnitude;
            input.SpinAxis = input.SpinRate > 0 ? ToVec(spinVector) / input.SpinRate : Vec3.Zero;
            Vec3? downrange = LiftReturnMapping.Downrange(up, input.SpinAxis, settings.heading.V);
            if (downrange == null)
            {
                notes?.Add("the body does not turn here (or the pad is at a pole): the heading cannot be placed, the ascent is flown without the surface's own speed");
                downrange = AnyHorizontal(up);
            }
            input.Up0 = up;
            input.Downrange = downrange.Value;

            // The ascent: the stages of the game's Δv readout and a pad start. Drag is not known on the pad: drag area 0, so the prediction
            // is airless and the drag losses are not in it (the plan says so in its notes).
            List<AscentPredictor.StageReading> readings = AscentPredictor.ReadStages(vessel);
            input.Readings = readings;
            AscentPredictor.Body predictorBody = AscentPredictor.ReadBody(body);
            Vector3d air = model.AirVelocity(r, v);
            double vertical = Vector3d.Dot(air, r.normalized);
            var start = new AscentPredictor.Start
            {
                radius = r.magnitude,
                vertical_speed = vertical,
                horizontal_speed = (air - r.normalized * vertical).magnitude,
                rotation_speed = Vec3.Dot(Vec3.Cross(ToVec(spinVector), ToVec(r)), input.Downrange),
                mass = vessel.totalMass,
                full_thrust = FirstBurnThrustAsl(readings),
                drag_area = 0,
            };
            // The profile the pilot will fly (the goal can force Guided).
            AscentProfile profile = LiftGoalRules.ProfileFor(settings.goal.V, settings.ascent_profile.V);
            var template = new GravityTurnControl
            {
                kick_speed_mps = settings.gravity_turn_kick_speed_mps.V,
                kick_deg = settings.gravity_turn_pitch_kick_deg.V,
                hold_time_s = settings.gravity_turn_hold_time_s.V,
                max_throttle = settings.max_throttle.V,
                min_throttle = settings.gravity_turn_min_throttle.V,
                max_twr = settings.gravity_turn_max_twr.V,
                max_q_kpa = settings.gravity_turn_max_q_kpa.V,
            };
            float targetKm = settings.target_Ap_km, endError = settings.end_ascent_error;
            float startKm = settings.start_altitude_km.V, midRatio = settings.mid_rotate_ratio.V, endRatio = settings.end_rotate_ratio.V,
                maxThrottle = settings.max_throttle.V;
            GuidedProfile Guided(float km) => profile == AscentProfile.Guided ? GuidedProfile.For(startKm, midRatio, endRatio, km, maxThrottle) : null;
            input.Predictor = new AscentPredictor(predictorBody, readings, start, template, targetKm, endError, Guided(targetKm));
            input.PredictorForTarget = km => new AscentPredictor(predictorBody, readings, start, template, (float)km, endError, Guided((float)km));
            string model_of = profile == AscentProfile.Guided
                ? FormattableString.Invariant($"Guided profile (vertical to {startKm:0.#} km, 45° at {Guided(targetKm).mid_km:0.#} km, 1° at {Guided(targetKm).end_km:0.#} km, max throttle {maxThrottle * 100:0}%)")
                : "Gravity Turn model at the Kick and Hold sliders";
            notes?.Add("the ascent is predicted with the " + model_of + ", airless (drag is unknown on the pad), so the Δv it asks of the upper stack is a lower bound");
            if (!vessel.LandedOrSplashed) notes?.Add("the vessel is not on the ground: the plan assumes the launch starts from where it is");

            // The part tree and the stage readout.
            List<StageCase> cases = ReadStages(vessel, owner, staging, notes, out input.AllStages);
            input.Stages = cases;

            // Redux's recovery facts.
            BridgeState bridge = StageRecoveryAccess.Read();
            input.RecoveryPoints = bridge.Available ? (bridge.CreatePoints ? FactState.Yes : FactState.No) : FactState.Unknown;
            input.SaveDelaySeconds = bridge.Available ? bridge.SaveDelaySeconds : double.NaN;
            bool? quickLoad = StageRecoveryAccess.ReadAllowQuickLoad();
            input.AllowQuickLoad = quickLoad.HasValue ? (quickLoad.Value ? FactState.Yes : FactState.No) : FactState.Unknown;
            return input;
        }

        // ---------------------------------------------------------------- the stages

        static List<StageCase> ReadStages(VesselComponent vessel, PartOwnerComponent owner, StagingComponent staging, List<string> notes, out IList<StageDv> allStages)
        {
            var cases = new List<StageCase>();
            allStages = null;
            string error;
            try
            {
                var all = VesselSnapshot.ReadStages(vessel, out error);
                if (all != null) allStages = all;
                else notes?.Add("the stages' Δv could not be read (" + error + "): the upper stack is not checked");
            }
            catch (Exception e)
            {
                notes?.Add("the stages' Δv could not be read (" + e.GetType().Name + "): the upper stack is not checked");
            }

            if (!LandingStageDrop.ReadTree(vessel, out List<DropPart> tree, out _, out _, out string why))
            {
                notes?.Add("the part tree could not be read (" + why + ")");
                return cases;
            }
            var components = new Dictionary<string, PartComponent>();
            foreach (PartComponent part in owner.Parts)
                if (part != null) components[part.Guid] = part;

            ResourceDefinitionDatabase db = GeneralTools.Game?.ResourceDefinitionDatabase;
            List<DeltaVStageInfo> readout = vessel.VesselDeltaV?.StageInfo;
            int count = staging.StageCount;

            var rows = StageRows(readout);
            var gone = new HashSet<string>();

            // Candidate separation stages: those below the ignition stage that fire a decoupler (firing order: the number falling).
            for (int stage = count - 2; stage >= 0; stage--)
            {
                StageDropResult drop = StageDrop.Decide(tree, stage);
                if (drop.Decouplers == null || drop.Decouplers.Count == 0) continue;
                var dropped = new HashSet<string>(drop.DroppedIds ?? new List<string>());
                var c = new StageCase();
                try
                {
                    var engineParts = ReadBoosterParts(dropped, components, readout, db, out List<RawPart> raw, out List<RawEngine> engines, out Dictionary<string, int> burnStages);
                    c.Model = LiftReturnMapping.BuildBooster(raw, engines, out string note);
                    c.Note = note;
                    bool dropsControl = tree.Any(p => p.IsControl && dropped.Contains(p.Part.Id));
                    c.Candidate = LiftReturnMapping.Candidate(stage, drop, dropsControl, engineParts);
                    c.MayStage = LiftReturnMapping.MayStageBooster(drop, out string reason);
                    c.MayStageReason = reason ?? "";
                    ReadBurn(readout, dropped, components, c);
                    NameBooster(c, dropped, gone, readout, rows);
                }
                catch (Exception e)
                {
                    c.Candidate = LiftReturnMapping.Candidate(stage, drop, false, 0);
                    c.Note = "the stage could not be read: " + e.GetType().Name + ": " + e.Message;
                }
                gone.UnionWith(dropped);
                cases.Add(c);
            }
            return cases;
        }

        // ---------------------------------------------------------------- the booster list of the tab

        /// <summary>The separations of the vessel as the tab's "Booster to recover" lists them: the same candidates and guards as the plan,
        /// from the part tree and the engines alone (no mass read, no ascent prediction). Null when the vessel cannot be read. Never
        /// throws.</summary>
        internal static List<BoosterOption> ReadBoosterOptions(VesselComponent vessel)
        {
            try
            {
                var staging = vessel?.SimulationObject?.Staging;
                if (staging == null || !LandingStageDrop.ReadTree(vessel, out List<DropPart> tree, out _, out _, out _)) return null;
                List<DeltaVStageInfo> readout = vessel.VesselDeltaV?.StageInfo;
                if (readout == null) return null;
                var rows = StageRows(readout);
                var withEngine = new HashSet<string>();
                foreach (DeltaVStageInfo s in readout)
                    if (s?.EnginesActiveInStage != null)
                        foreach (DeltaVEngineInfo e in s.EnginesActiveInStage)
                            if (e?.Engine != null && e.Part != null) withEngine.Add(e.Part.GlobalId.Guid.ToString("D"));

                var options = new List<BoosterOption>();
                var gone = new HashSet<string>();
                for (int stage = staging.StageCount - 2; stage >= 0; stage--)
                {
                    StageDropResult drop = StageDrop.Decide(tree, stage);
                    if (drop.Decouplers == null || drop.Decouplers.Count == 0) continue;
                    var dropped = new HashSet<string>(drop.DroppedIds ?? new List<string>());
                    bool dropsControl = tree.Any(p => p.IsControl && dropped.Contains(p.Part.Id));
                    var c = new StageCase { Candidate = LiftReturnMapping.Candidate(stage, drop, dropsControl, dropped.Count(withEngine.Contains)) };
                    NameBooster(c, dropped, gone, readout, rows);
                    gone.UnionWith(dropped);
                    options.Add(new BoosterOption(c.Candidate, c.SNumber, c.NameStage, c.ShownPartCount));
                }
                return options;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // The stages of the game's readout as the tab's right panel lists them.
        static List<(int stage, double dv)> StageRows(List<DeltaVStageInfo> readout)
        {
            var rows = new List<(int stage, double dv)>();
            if (readout != null)
                foreach (DeltaVStageInfo s in readout)
                    if (s != null) LiftStageNames.Add(rows, s.Stage, s.DeltaVActual, s.DeltaVinVac);
            LiftStageNames.Sort(rows);
            return rows;
        }

        // The booster's name on the panel's stage list, from the parts that leave here and did not leave at an earlier separation.
        static void NameBooster(StageCase c, HashSet<string> dropped, HashSet<string> gone, List<DeltaVStageInfo> readout, List<(int stage, double dv)> rows)
        {
            var own = new HashSet<string>(dropped);
            own.ExceptWith(gone);
            c.OwnPartCount = own.Count;
            if (readout == null) return;
            var burnsIn = readout.Where(s => s?.EnginesActiveInStage != null
                    && s.EnginesActiveInStage.Any(e => e?.Part != null && own.Contains(e.Part.GlobalId.Guid.ToString("D"))))
                .Select(s => s.Stage);
            c.NameStage = LiftStageNames.BoosterStage(burnsIn, c.Candidate.Stage);
            c.SNumber = LiftStageNames.SNumber(rows, c.NameStage);
        }

        // The dropped parts as raw records, and their engines from the readout; returns the number of dropped parts that hold an engine.
        static int ReadBoosterParts(HashSet<string> dropped, Dictionary<string, PartComponent> components, List<DeltaVStageInfo> readout,
            ResourceDefinitionDatabase db, out List<RawPart> raw, out List<RawEngine> engines, out Dictionary<string, int> burnStages)
        {
            raw = new List<RawPart>();
            engines = new List<RawEngine>();
            burnStages = new Dictionary<string, int>();
            var dataEngines = new Dictionary<Data_Engine, string>();

            // The resources the dropped engines burn.
            var propellant = new HashSet<ResourceDefinitionID>();
            foreach (string id in dropped)
            {
                if (!components.TryGetValue(id, out PartComponent part)) continue;
                if (part.TryGetModuleData<PartComponentModule_Engine, Data_Engine>(out Data_Engine engine) && engine != null)
                {
                    dataEngines[engine] = id;
                    AddPropellants(engine, propellant, db);
                }
            }

            foreach (string id in dropped)
            {
                if (!components.TryGetValue(id, out PartComponent part)) continue;
                var rp = new RawPart { Id = id, Name = part.PartName, TotalMassT = part.TotalMass };
                try
                {
                    foreach (ContainedResourceData stored in part.PartResourceContainer.GetAllResourcesContainedData())
                    {
                        if (db == null) break;
                        string name = db.GetResourceNameFromID(stored.ResourceID);
                        if (name == ResourceDefinitionDatabase.ELECTRICITY_RESOURCE_NAME) rp.ElectricUnits += stored.StoredUnits;
                        else if (propellant.Contains(stored.ResourceID)) rp.PropellantT += db.GetResourceMass(stored.ResourceID, stored.StoredUnits);
                    }
                }
                catch (Exception) { /* the stored resources stay unknown: the part counts as dry, which only lowers the Δv */ }
                if (part.TryGetModuleData<PartComponentModule_Command, Data_Command>(out Data_Command command) && command != null)
                {
                    rp.IsCommand = true;
                    rp.NeedsCrew = command.minimumCrew > 0;
                }
                rp.MakesElectricity = (part.TryGetModuleData<PartComponentModule_SolarPanel, Data_SolarPanel>(out Data_SolarPanel panel) && panel != null)
                                      || part.TryGetModule<PartComponentModule_Generator>(out _)
                                      || part.TryGetModule<PartComponentModule_ResourceConverter>(out _);
                rp.HasTorque = (part.TryGetModuleData<PartComponentModule_ReactionWheel, Data_ReactionWheel>(out Data_ReactionWheel wheel) && wheel != null)
                               || (part.TryGetModuleData<PartComponentModule_RCS, Data_RCS>(out Data_RCS rcs) && rcs != null);
                raw.Add(rp);
            }

            // Their thrust and Isp, from the game's readout (one entry per Data_Engine, whatever stages list it).
            var seen = new HashSet<Data_Engine>();
            var partsWithEngine = new HashSet<string>();
            if (readout != null)
                foreach (DeltaVStageInfo s in readout)
                {
                    if (s?.EnginesActiveInStage == null) continue;
                    foreach (DeltaVEngineInfo e in s.EnginesActiveInStage)
                    {
                        if (e?.Engine == null || e.Part == null || !seen.Add(e.Engine)) continue;
                        string partId = e.Part.GlobalId.Guid.ToString("D");
                        if (!dropped.Contains(partId)) continue;
                        partsWithEngine.Add(partId);
                        bool gimbal = components.TryGetValue(partId, out PartComponent owner)
                                      && owner.TryGetModuleData<PartComponentModule_Gimbal, Data_Gimbal>(out Data_Gimbal g) && g != null;
                        engines.Add(new RawEngine { PartId = partId, ThrustAslKn = e.ThrustASL, ThrustVacKn = e.ThrustVac, IspVacS = e.IspVac, Gimbals = gimbal });
                    }
                }
            return partsWithEngine.Count;
        }

        internal static void AddPropellants(Data_Engine engine, HashSet<ResourceDefinitionID> ids, ResourceDefinitionDatabase db)
        {
            if (engine.PropellantStates == null) return;
            foreach (PropellantState state in engine.PropellantStates)
            {
                if (state == null) continue;
                ResourceDefinitionData def = state.resourceDef;
                if (def != null && def.IsRecipe && def.recipeProperties != null)
                {
                    foreach (ResourceUnitsPair ingredient in def.recipeProperties.ingredients)
                        AddIfBurnable(ingredient.resourceID, ids, db);
                }
                else
                    AddIfBurnable(state.resourceID, ids, db);
            }
        }

        static void AddIfBurnable(ResourceDefinitionID id, HashSet<ResourceDefinitionID> ids, ResourceDefinitionDatabase db)
        {
            string name = db?.GetResourceNameFromID(id);
            if (name == null || name == ResourceDefinitionDatabase.ELECTRICITY_RESOURCE_NAME || name == ResourceDefinitionDatabase.AIR_RESOURCE_NAME) return;
            ids.Add(id);
        }

        // In which readout stage the booster's engines fire first, whether engines of the part that stays fire in that same stage (parallel
        // burn), and that stage's start mass and vacuum Δv for the cross-check.
        static void ReadBurn(List<DeltaVStageInfo> readout, HashSet<string> dropped, Dictionary<string, PartComponent> components, StageCase c)
        {
            if (readout == null) return;
            DeltaVStageInfo burn = null;
            foreach (DeltaVStageInfo s in readout)
            {
                if (s?.EnginesActiveInStage == null) continue;
                bool hasBooster = s.EnginesActiveInStage.Any(e => e?.Part != null && dropped.Contains(e.Part.GlobalId.Guid.ToString("D")));
                if (hasBooster && (burn == null || s.Stage > burn.Stage)) burn = s;
            }
            if (burn == null) return;
            c.BurnReadoutStage = burn.Stage;
            c.BurnStartMassT = burn.StartMass;
            c.BurnDvVac = burn.DeltaVinVac;
            c.ParallelBurn = burn.EnginesActiveInStage.Any(e => e?.Part != null && !dropped.Contains(e.Part.GlobalId.Guid.ToString("D")));
        }

        // ---------------------------------------------------------------- small helpers

        static double FirstBurnThrustAsl(List<AscentPredictor.StageReading> readings)
        {
            List<AscentPredictor.StageReading> burning = AscentPredictor.BurningStages(readings);
            if (burning.Count == 0) return 0;
            AscentPredictor.StageReading first = burning[0];
            double sum = 0, vac = 0;
            foreach (AscentPredictor.EngineReading e in first.engines) { sum += e.thrust_asl; vac += e.thrust_vac; }
            return vac > 0 ? sum : first.thrust_asl;
        }

        static Vec3 AnyHorizontal(Vec3 up)
        {
            Vec3 axis = Math.Abs(up.Z) < 0.9 ? new Vec3(0, 0, 1) : new Vec3(1, 0, 0);
            return Vec3.Cross(axis, up).Normalized;
        }

        static Vec3 ToVec(Vector3d v) => new Vec3(v.x, v.y, v.z);
    }
}
