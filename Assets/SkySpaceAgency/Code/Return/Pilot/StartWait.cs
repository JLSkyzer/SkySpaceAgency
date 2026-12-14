namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>A start asked while the game is paused or just loaded: the game works out the vessel's Δv only while time
    /// runs, so the start waits for it instead of refusing with "no propellant".</summary>
    public sealed class StartWait
    {
        /// <summary>Real seconds before the figures are believed, and before giving up waiting for them.</summary>
        public const double MinWaitS = 0.2, MaxWaitS = 5;

        double since = double.NaN;

        public bool Pending => !double.IsNaN(since);

        public void Begin(double realS) => since = realS;

        public void Cancel() => since = double.NaN;

        /// <summary>True once, when it is time to start: the figures are there, or the wait is over (the start then says
        /// what is wrong). A paused game does not count.</summary>
        public bool Due(double realS, bool paused, bool figuresReady)
        {
            if (!Pending) return false;
            if (paused)
            {
                since = realS;
                return false;
            }
            double waited = realS - since;
            if (waited < MinWaitS || (!figuresReady && waited < MaxWaitS)) return false;
            Cancel();
            return true;
        }
    }
}
