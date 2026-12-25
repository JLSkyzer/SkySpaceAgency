using KTools;

namespace SkySpaceAgency.Return.Session
{
    public static class ReturnSessionSettings
    {
        static Setting<bool> _startOnControl;

        /// <summary>When the player takes the booster after a separation (Redux's recovery flight), start the Return at once instead of
        /// waiting for the Return button. Off by default.</summary>
        public static Setting<bool> StartOnControl => _startOnControl ??= new Setting<bool>("return.start_on_control", false);
    }
}
