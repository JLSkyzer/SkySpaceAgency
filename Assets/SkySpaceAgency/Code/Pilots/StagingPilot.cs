using System;
using System.Collections.Generic;
using SkySpaceAgency.KSPService;
using KTools;

using KSP.Sim.impl;
using KSP.Sim.ResourceSystem;
using SpaceWarp2.API.Logging;

namespace SkySpaceAgency.Controller
{
    public class StagingSettings
    {
        public static Setting<bool> auto_staging = new("staging.auto_staging", false);
   
        public static Setting<float> freeze_duration = new ("staging.freeze_duration", 1f);
    
        // public static void settings_UI()
        // {
        //     UI_Tools.Console("Next Stage if at least one tank is empty");
        //     auto_staging = UI_Tools.Toggle(auto_staging, "Auto Staging");

        //     UI_Tools.Console("Freeze K2D2 Pilots during staging");
        //     GUILayout.BeginHorizontal();
       
        //     UI_Tools.Label("Freeze Duration (s): ");
        
        //     freeze_duration = UI_Fields.FloatField("freeze_duration", freeze_duration, 1);
        //     GUILayout.EndHorizontal();
        // }
    }

    /// <summary>
    /// do autoStage
    /// </summary>
    public class StagingPilot : Pilot
    {
        public static StagingPilot Instance { get; private set; }

        public StagingPilot()  
        {
            Instance = this;
            debug_mode_only = false;
            SkySpaceAgencyPilotsMgr.Instance.RegisterPilot("Staging", this);
        } 
    
        public ILogger logger = ModIdentity.Logger("StagingController");

        public bool is_staging = false;
        bool suspended_logged = false;

        double end_time = -1;
        double current_time = -1;
        double Full_Stage_Percentage = -1;
        double Min_Stage_Percentage = -1;

        void reset()
        {
            is_staging = false;
            end_time = -1;
            current_time = -1;
        }

        void start()
        {
            is_staging = true;
            // record time
            end_time = GeneralTools.Game.UniverseModel.UniverseTime + StagingSettings.freeze_duration.V;
            current_time = GeneralTools.Game.UniverseModel.UniverseTime;
        }

        public override void Update()
        {
            CheckStaging();
        }

        Dictionary<ResourceDefinitionID, ContainedResourceData> fuelCapacity = null;
        VesselComponent vessel_component = null;

        // Engines already empty when a stage was fired, and the propellants read this check
        // (StagingRules, K2-D2 1.4.0): one that stays on the vessel after staging is left out of
        // later checks, otherwise it fires every following stage, parachutes included.
        readonly StagingRules<PartComponent> rules = new StagingRules<PartComponent>();
        readonly List<EngineFuel<PartComponent>> fuels = new List<EngineFuel<PartComponent>>();

        public void CalculateVesselStageFuel()
        {
            var current_vessel = KSPVessel.current;

            // logger.LogMessage("CalculateVesselStageFuel");

            Full_Stage_Percentage = -1.0;
            Min_Stage_Percentage = 1.0;

            // not staging, check fuel
            vessel_component = current_vessel.VesselComponent;
            fuels.Clear();
            if (vessel_component == null)
                return;
            rules.SetVessel(vessel_component);

            if (fuelCapacity == null)
                fuelCapacity = new Dictionary<ResourceDefinitionID, ContainedResourceData>();
            else
                fuelCapacity.Clear();

            if (vessel_component.SimulationObject.objVesselBehavior == null || vessel_component.SimulationObject.objVesselBehavior.parts == null)
            {
                return;
            }

            // var all_connection = vessel_component.SimulationObject.PartOwner.VirtualConnections;
            // List<VirtualConnection> fuel_lines = new List<VirtualConnection>();
            // foreach(var connection in all_connection)
            // {
            //     if (connection.relationshipType == PartRelationshipType.FuelLine)
            //         fuel_lines.Add(connection);
            // }

            // var flow_graph = vessel_component.SimulationObject.PartOwner.FlowGraph;


            // List all parts
            foreach (PartComponent part in vessel_component.SimulationObject.PartOwner.Parts)
            {

                // stop on any ignited engine, unless it was already empty at a previous staging
                if (part == null || !part.TryGetModule<PartComponentModule_Engine>(out var module) || !module.EngineIgnited
                    || rules.IsSpent(part))
                {
                    continue;
                }

                // list all containers
                List<ContainedResourceData> containedResourceData = module.GetContainedResourceData();
                if (containedResourceData == null)
                {
                    continue;
                }
                for (int i = 0; i < containedResourceData.Count; i++)
                {
                    double StoredUnits = module.IsPropellantStarved ? 0.0 : Math.Abs(containedResourceData[i].StoredUnits);
                    double CapacityUnits = containedResourceData[i].CapacityUnits;
                    // A propellant with no tank capacity says nothing (0/0 made the level NaN, and
                    // the vessel never staged again).
                    if (CapacityUnits <= 0)
                        continue;
                    fuels.Add(new EngineFuel<PartComponent>
                    {
                        Engine = part,
                        Starved = module.IsPropellantStarved,
                        Stored = containedResourceData[i].StoredUnits,
                        Capacity = CapacityUnits,
                    });

                    if (!fuelCapacity.ContainsKey(containedResourceData[i].ResourceID))
                    {
                        ContainedResourceData value = default(ContainedResourceData);
                        value.CapacityUnits = CapacityUnits;
                        value.StoredUnits = StoredUnits;
                        fuelCapacity.Add(containedResourceData[i].ResourceID, value);
                    }
                    else
                    {
                        ContainedResourceData value2 = fuelCapacity[containedResourceData[i].ResourceID];
                        value2.CapacityUnits += CapacityUnits;
                        value2.StoredUnits += StoredUnits;
                        fuelCapacity[containedResourceData[i].ResourceID] = value2;
                    }
                }
            }
            Min_Stage_Percentage = rules.Lowest(fuels);
            if (fuelCapacity.Count > 0)
            {
                Full_Stage_Percentage = 0.0;
                double num = 0.0;
                double num2 = 0.0;

                foreach (KeyValuePair<ResourceDefinitionID, ContainedResourceData> item in fuelCapacity)
                {
                    if (item.Value.CapacityUnits != 0)
                    {
                        double container_ratio =  item.Value.StoredUnits / item.Value.CapacityUnits;
                        if (container_ratio < Min_Stage_Percentage)
                            Min_Stage_Percentage = container_ratio;
                    }

                    num += item.Value.CapacityUnits;
                    num2 += item.Value.StoredUnits;
                }
                if (num > 0.0)
                {
                    Full_Stage_Percentage = num2 / num;
                }
                Full_Stage_Percentage *= 100.0;
                Min_Stage_Percentage *= 100.0;
           
            }
        }

        public bool CheckStaging()
        {
            // return true if staging in progress
            if (!StagingSettings.auto_staging.V)
            {
                is_staging = false;
                return false;
            }
           
            // A landing with a chosen stage drops its stages itself (LandingStageDrop): a second
            // staging here could drop the landing stage.
            bool suspended = Landing.LandingPilot.Instance != null && Landing.LandingPilot.Instance.SuspendsAutoStaging;
            // R3.3: the Lift's cut-and-separate sequence fires its own stages (guarded); a second staging here could drop the wrong one.
            bool lift_cut = Lift.LiftPilot.Instance != null && Lift.LiftPilot.Instance.SuspendsAutoStaging;
            suspended = suspended || lift_cut;
            if (suspended != suspended_logged)
            {
                suspended_logged = suspended;
                logger.LogInfo(suspended ? (lift_cut ? "[Staging] auto-staging suspended: the Lift is separating the booster"
                                                      : "[Staging] auto-staging suspended: a landing with a chosen stage is running")
                                         : "[Staging] auto-staging resumed");
            }
            if (suspended)
            {
                is_staging = false;
                return false;
            }

            if (is_staging)
            {
                // check time
                current_time = GeneralTools.Game.UniverseModel.UniverseTime;
                if (current_time >= end_time)
                {
                    // if over reset flag
                    reset();
                }

                return is_staging;
            }

            // Fuel is read only when auto-staging may fire (K2-D2 1.4.0: it was read every frame).
            CalculateVesselStageFuel();
            if (vessel_component == null)
                return false;

            if (Min_Stage_Percentage <= 0)
            {
                // start timer
                start();
                rules.Staged();
                logger.LogInfo($"[Staging] a lit engine is out of propellant: next stage ({rules.SpentCount} spent engine(s) left out from now on)");
                // Activate next stage
                vessel_component.ActivateNextStage();
            }

            return is_staging;
        }

        // public override void onGUI()
        // {  
        //     if (SkySpaceAgencyPlugin.Instance.settings_visible)
        //     {
        //         SkySpaceAgencySettings.onGUI();
        //         StagingSettings.settings_UI();
        //         return;
        //     }

        //     UI_Tools.Title("Staging");

        //     if (StagingSettings.auto_staging)
        //         UI_Tools.Label($"Auto Staging is On. (timer: {StagingSettings.freeze_duration}s) ");

        //     if (Full_Stage_Percentage < 0)
        //     {
        //         UI_Tools.Console($"No Active Stage.");
        //     }
        //     else
        //     {
        //         // var StageFuelPercentage
        //         UI_Tools.Console($"Total Fuel remaning : {Full_Stage_Percentage:n2}%");
        //         UI_Tools.Console($"Next Empty Tank : {Min_Stage_Percentage:n2}%");
        //         if (Min_Stage_Percentage == 0)
        //         {
        //             UI_Tools.Warning($"Stage NOW !");
        //         }
        //     }
        // }

        // public void stagingUI()
        // {
        //     if (!is_staging)
        //         return;

        //     UI_Tools.Title("Staging in progress");

        //     if (end_time > 0 )
        //     {   
        //         var remaining = end_time - current_time; 
        //         UI_Tools.Console($"Timer : {remaining:n2} s");
        //     }

        //     return;
        // }

        public override void onReset()
        {
            is_staging = false;
        }

    }
}