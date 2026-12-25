using System;
using SkySpaceAgency.Bridge;
using SkySpaceAgency.KSPService;
using SkySpaceAgency.Lift;
using SkySpaceAgency.Transfer;
using KSP.Game;
using KSP.Sim.impl;
using KTools;
using ILogger = SpaceWarp2.API.Logging.ILogger;

namespace SkySpaceAgency.Return.Session
{
    /// <summary>The game side of <see cref="BoosterSession"/>: feeds it each frame and applies what it asks (pause, Lift's
    /// resume). The session is kept in memory: the plugin lives through Redux's universe reloads.</summary>
    public static class BoosterSessionGlue
    {
        static readonly ILogger logger = ModIdentity.Logger("Return");
        static readonly BoosterSession session = new BoosterSession();
        static string last_error;

        /// <summary>Lift's booster separation was seen; the active vessel is the one that goes on.</summary>
        public static void Separated(string upperGuid)
        {
            session.Separated(upperGuid, GeneralTools.Current_UT);
            logger.LogInfo("[Return] session: separation seen, waiting for Redux's recovery point (upper stage " + upperGuid + ")");
        }

        /// <summary>Back to the main menu: nothing to go back to.</summary>
        public static void Reset() => session.Reset();

        public static void Tick()
        {
            if (!session.Active) return;
            try
            {
                GameInstance game = GeneralTools.Game;
                if (game?.UniverseModel?.Time == null) return; // a load in progress
                VesselComponent vessel = PilotVessel.Active();
                var read = new BoosterRead
                {
                    Bridge = StageBridge.Last,
                    ActiveGuid = VesselId(vessel),
                    UT = GeneralTools.Current_UT,
                    RealTime = UnityEngine.Time.realtimeSinceStartup,
                };
                switch (session.Step(read))
                {
                    case BoosterAction.PauseAtSave:
                        Pause("Redux saved the booster: game paused. Take the booster with Redux's Fly, then start the Return.");
                        break;
                    case BoosterAction.PauseOnBooster:
                        if (ReturnSessionSettings.StartOnControl.V)
                        {
                            Pause("on the booster: game paused, starting the Return (\"Start Return on taking control\" is on).");
                            bool started = Pilot.Game.ReturnPilot.Instance?.TryStart() ?? false;
                            logger.LogInfo("[Return] session: start on taking control -> " + (started ? "starting" : "refused, the reasons are on the Return tab"));
                        }
                        else
                            Pause("on the booster: game paused. Start the Return on the Return tab, it unpauses.");
                        break;
                    case BoosterAction.BackOnUpper:
                        Pause("back on the upper stage: game paused. Lift goes on when you unpause.");
                        LiftPilot.Instance?.ResumeAfterReturn();
                        break;
                    case BoosterAction.NoSave:
                        logger.LogWarning("[Return] session: Redux made no recovery point for this separation (are its stage recovery points on?); no pause");
                        break;
                }
                last_error = null;
            }
            catch (Exception e)
            {
                string text = e.GetType().Name + ": " + e.Message;
                if (text != last_error) logger.LogWarning("[Return] session: " + text);
                last_error = text;
            }
        }

        public static string VesselId(VesselComponent vessel) => vessel?.SimulationObject?.GlobalId.Guid.ToString("D");

        static void Pause(string why)
        {
            TimeWarpTools.SetRateIndex(0, false);
            TimeWarpTools.SetIsPaused(true);
            logger.LogInfo("[Return] session: " + why);
        }
    }
}
