using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using KSP.IO;
using KSP.Sim;
using KSP.Sim.impl;
using SkySpaceAgency.Bridge;
using ILogger = SpaceWarp2.API.Logging.ILogger;

namespace SkySpaceAgency.Return.Replay.Game
{
    /// <summary>What the prefix remembers for the postfix.</summary>
    public sealed class MergeState
    {
        /// <summary>The booster's in-flight copy as the mission checkpoint holds it (null when there is none).</summary>
        public SerializedAssembly Copy;
        public string Guid;
        /// <summary>The outcome's name (Landed, Splashed, Recovered, Lost), read before the original ran.</summary>
        public string Outcome;
    }

    /// <summary>
    /// R4b.2: the patch on Redux's merge of a finished booster session (spec 5.1). Redux's
    /// <c>StageRecoveryReconciler.TryReconcile(mission, terminalStage, stageGuid, outcome, out result, out error)</c> removes every
    /// vessel with the stage's GUID from the parked mission and appends the terminal stage. Prefix: remember the in-flight copy.
    /// Postfix: when the policy says so, put the copy back in place of the terminal stage and keep the terminal stage in our own
    /// pending record (it appears at its touchdown time). Everything else (resources credited, status, the checkpoint load) is
    /// Redux's, untouched. Any failure leaves Redux's merge as it was. Lines <c>[Replay] merge:</c>.
    /// </summary>
    public static class ReplayMergePatch
    {
        public const string ReduxTypeName = "Redux.StageRecovery.StageRecoveryReconciler";
        public const string MethodName = "TryReconcile";

        static readonly ILogger logger = ModIdentity.Logger("Replay");
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static bool _installed;

        /// <summary>The Redux method this patch sits on, or null when the names no longer resolve.</summary>
        public static MethodBase Target()
        {
            Type type = AccessTools.TypeByName(ReduxTypeName);
            return type == null ? null : AccessTools.Method(type, MethodName);
        }

        /// <summary>Removes the patch (tests).</summary>
        public static void Uninstall()
        {
            if (!_installed) return;
            MethodBase target = Target();
            if (target != null) new Harmony(ModIdentity.ModId + ".replay").Unpatch(target, HarmonyPatchType.All, ModIdentity.ModId + ".replay");
            _installed = false;
        }

        public static void Install()
        {
            if (_installed) return;
            try
            {
                MethodBase target = Target();
                if (target == null)
                {
                    logger.LogWarning("[Replay] merge: Redux's StageRecoveryReconciler.TryReconcile was not found: the replay stays off (Redux's merge is untouched)");
                    return;
                }
                var harmony = new Harmony(ModIdentity.ModId + ".replay");
                harmony.Patch(target,
                    prefix: new HarmonyMethod(typeof(ReplayMergePatch).GetMethod(nameof(Prefix), BindingFlags.Static | BindingFlags.NonPublic)),
                    postfix: new HarmonyMethod(typeof(ReplayMergePatch).GetMethod(nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic)));
                _installed = true;
                logger.LogInfo("[Replay] merge: patch armed on " + target.DeclaringType?.Name + "." + target.Name);
            }
            catch (Exception e)
            {
                logger.LogWarning("[Replay] merge: patch failed: " + e.GetType().Name + ": " + e.Message + " (Redux's merge is untouched)");
            }
        }

        // The prefix only looks: the original always runs.
        // __args is read here, in the prefix, and nowhere else: Harmony writes the whole array back to the parameters after a patch
        // that uses it, and in the postfix that wrote a default value over the out parameter "result" (2026-12-25: Redux's
        // CompleteReplay then hit a null RecoveredResources and the mission was never reloaded). Before the original runs the
        // out parameters are unset anyway, so the write-back is harmless here.
        static void Prefix(SerializedSavedGame mission, IGGuid stageGuid, object[] __args, out MergeState __state)
        {
            __state = null;
            try
            {
                var state = new MergeState
                {
                    Guid = stageGuid.ToString(),
                    Outcome = __args != null && __args.Length > 3 ? __args[3]?.ToString() : null,
                };
                SerializedAssembly[] vessels = mission?.Vessels;
                if (vessels != null)
                {
                    foreach (SerializedAssembly v in vessels)
                        if (v != null && v.Guid == stageGuid) { state.Copy = v; break; }
                }
                __state = state;
            }
            catch (Exception e)
            {
                logger.LogWarning("[Replay] merge: prefix failed: " + e.GetType().Name + ": " + e.Message);
            }
        }

        static void Postfix(SerializedSavedGame mission, SerializedAssembly terminalStage, IGGuid stageGuid, bool __result, MergeState __state)
        {
            try
            {
                if (!__result || __state == null || mission == null) return;
                string outcome = __state.Outcome;
                string guid = __state.Guid;

                FlightRecord flight = FlightRecordingGlue.FinishForMerge(guid, outcome);
                MergeDecision decision = MergePolicy.Decide(outcome, flight != null, ReplaySettings.ReplayBooster.V);
                if (decision == MergeDecision.ReduxDefault)
                {
                    logger.LogInfo("[Replay] merge: " + outcome + " for " + guid + ", "
                        + (flight == null ? "no usable flight record" : "replay switched off") + ": Redux's merge as it is");
                    return;
                }
                if (__state.Copy == null)
                {
                    logger.LogWarning("[Replay] merge: the mission checkpoint held no copy of " + guid + ": Redux's merge as it is");
                    return;
                }

                var pending = new PendingBooster
                {
                    RecordId = flight.RecordId,
                    VesselGuid = guid,
                    VesselName = flight.VesselName,
                    AnchorUt = mission.Metadata != null ? mission.Metadata.UniverseTime : flight.CaptureUt,
                    FlightStartUt = flight.StartUt,
                    CaptureUt = flight.CaptureUt,
                };
                if (decision == MergeDecision.KeepCopyStoreTerminal)
                {
                    if (terminalStage == null || !flight.HasTouchdown)
                    {
                        logger.LogWarning("[Replay] merge: " + outcome + " without a terminal stage or a touchdown time: Redux's merge as it is");
                        return;
                    }
                    pending.AssemblyJson = IOProvider.ToJson(terminalStage);
                    pending.TouchdownUt = flight.TouchdownUt;
                }

                // The copy takes the terminal stage's place in the mission.
                var list = new List<SerializedAssembly>();
                foreach (SerializedAssembly v in mission.Vessels)
                    if (v != null && v.Guid != stageGuid) list.Add(v);
                list.Add(__state.Copy);
                mission.Vessels = list.ToArray();

                if (!ReplayFiles.SavePending(pending))
                    logger.LogWarning("[Replay] merge: the pending file could not be written; the booster will not appear at its touchdown time after a restart");
                BoosterReplayGlue.Add(pending);
                logger.LogInfo("[Replay] merge: " + outcome + " for " + guid + ": copy kept in the mission, replay from UT "
                    + pending.AnchorUt.ToString("0.0", Inv) + (pending.WillLand
                        ? ", the landed booster appears at UT " + pending.TouchdownUt.ToString("0.0", Inv)
                        : ", nothing appears afterwards"));
            }
            catch (Exception e)
            {
                logger.LogWarning("[Replay] merge: postfix failed: " + e.GetType().Name + ": " + e.Message
                    + (e.StackTrace != null ? " @ " + e.StackTrace.Split('\n')[0].Trim() : ""));
            }
        }
    }
}
