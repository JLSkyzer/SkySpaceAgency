using KTools;

namespace SkySpaceAgency.Return.Replay
{
    /// <summary>The settings of the booster replay (spec 5.3). Their controls are in the Return tab, advanced block.</summary>
    public static class ReplaySettings
    {
        static Setting<bool> _record;
        static Setting<bool> _replay;
        static ClampSetting<float> _range;

        /// <summary>Writes the booster's flight to <c>&lt;mod&gt;/flights</c> while it flies its return (changes nothing visible).</summary>
        public static Setting<bool> RecordFlights => _record ??= new Setting<bool>("return.record_flights", true);

        /// <summary>After a return: keep the booster's in-flight copy and replay the recorded flight while in view, then let the
        /// landed booster appear at its touchdown time. Off by default until checked in game.</summary>
        public static Setting<bool> ReplayBooster => _replay ??= new Setting<bool>("return.replay_booster", false);

        /// <summary>The replay ends when the copy is farther than this from the active vessel (km).</summary>
        public static ClampSetting<float> RangeKm => _range ??= new ClampSetting<float>("return.replay_range_km",
            (float)ReplayRange.DefaultKm, (float)ReplayRange.MinKm, (float)ReplayRange.MaxKm);
    }
}
