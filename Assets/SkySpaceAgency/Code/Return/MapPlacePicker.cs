using System;
using SkySpaceAgency.Landing;

namespace SkySpaceAgency.Return
{
    // The map click, through Redux's own placement flow that the Land tab already uses
    // (ReduxPlacement, left unchanged). ReduxPlacement is static and shared with the Land tab, so this
    // wrapper only ever cancels or ticks a pick it began itself. The body comes with the click.
    public sealed class MapPlacePicker : IPlacePicker
    {
        bool _mine;

        public bool Waiting => _mine && ReduxPlacement.Waiting;

        public void Begin(Action<string, double, double> onPicked, Action<string> onFailed)
        {
            if (_mine)
                Cancel();
            _mine = true;
            bool started;
            try
            {
                started = ReduxPlacement.Begin(
                    (body, lat, lon) => { _mine = false; onPicked?.Invoke(body, lat, lon); },
                    reason => { _mine = false; onFailed?.Invoke(reason); });
            }
            catch (Exception e)
            {
                started = true;
                _mine = false;
                SkySpaceAgencyPlugin.logger.LogWarning($"[Return] place: map pick failed to start: {e.GetType().Name}: {e.Message}");
                onFailed?.Invoke("Map picking failed: " + e.Message);
            }
            if (!started)
            {
                // ReduxPlacement.Begin returns false without calling onFailed when Redux's manager is missing.
                _mine = false;
                onFailed?.Invoke("Map picking is not available.");
            }
        }

        public void Cancel()
        {
            if (!_mine)
                return;
            _mine = false;
            ReduxPlacement.Cancel();
        }

        public void Tick()
        {
            if (_mine)
                ReduxPlacement.Tick();
        }
    }
}
