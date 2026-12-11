using System;

namespace SkySpaceAgency.Return
{
    // A way to pick a place on a body (return points, R1). The result is only a body name and
    // geographic coordinates in degrees, never an altitude. Callbacks run on the main thread, from
    // the picker's own Tick (or, for the map picker, from Redux's Update); an abandoned pick through
    // Cancel() calls nothing. Tick() is called every frame by the plugin while Waiting.
    public interface IPlacePicker
    {
        // True from Begin until the pick succeeded, failed or was cancelled.
        bool Waiting { get; }

        // onPicked(body name, latitude deg, longitude deg); onFailed(reason): "cancelled" when the
        // player cancelled, otherwise a short sentence fit for the tab's note line.
        void Begin(Action<string, double, double> onPicked, Action<string> onFailed);

        // Abandons a pending pick silently. Safe when nothing is pending.
        void Cancel();

        void Tick();
    }
}
