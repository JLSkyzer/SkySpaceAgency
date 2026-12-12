namespace SkySpaceAgency.Lift
{
    /// <summary>Where the in-flight separation stands, in the words the tab shows (R3.4).</summary>
    public enum LiftReturnLiveState
    {
        /// <summary>The plan exists but nothing was armed (the gate or a guard said no, see <see cref="LiftReturnLive.Reason"/>).</summary>
        NotArmed = 0,
        /// <summary>Armed: the margin is watched, nothing was touched.</summary>
        Armed,
        /// <summary>The cut was decided: the throttle is held at 0 until the booster's engines are quiet.</summary>
        Cutting,
        /// <summary>The booster's stage was fired; the split is being checked.</summary>
        Verifying,
        /// <summary>The split was seen; the upper stack is settling (its ignition is checked).</summary>
        Settling,
        /// <summary>Over: the booster was separated.</summary>
        Separated,
        /// <summary>Over: the trigger gave up (the booster stopped being recoverable); nothing was touched.</summary>
        GaveUp,
        /// <summary>Over: a guard refused the cut before anything was fired.</summary>
        Refused,
        /// <summary>Over: something went wrong after the throttle was held or the stage fired.</summary>
        Failed,
        /// <summary>Over: stopped from outside (Lift stopped, the vessel changed, someone else staged).</summary>
        Cancelled,
    }

    /// <summary>A read-only copy of the separation's state for the tab (R3.4). Plain data: no game type, nothing here can act. NaN = not known.</summary>
    public sealed class LiftReturnLive
    {
        public LiftReturnLiveState State;
        /// <summary>The end reason, or the reason it was not armed; "" when there is none.</summary>
        public string Reason = "";
        /// <summary>The booster's margin now (what it holds minus what the return needs, m/s), at the plan's own 4 Hz.</summary>
        public double SlackMps = double.NaN, NeededMps = double.NaN, AvailableMps = double.NaN;
        /// <summary>Seconds since liftoff (while the sequence is not over), the actual cut and the plan's expected one.</summary>
        public double SinceLiftoffS = double.NaN, CutAtS = double.NaN, ExpectedCutS = double.NaN;
        /// <summary>The game's stage number the booster is separated at.</summary>
        public int Stage = -1;

        public bool IsOver => State >= LiftReturnLiveState.Separated;

        public static LiftReturnLive NotArmed(string reason) => new LiftReturnLive { State = LiftReturnLiveState.NotArmed, Reason = reason ?? "" };

        /// <summary>The state the machine's phase and end kind come to.</summary>
        public static LiftReturnLiveState StateOf(SeparationPhase phase, SeparationEnd end)
        {
            switch (phase)
            {
                case SeparationPhase.Armed: return LiftReturnLiveState.Armed;
                case SeparationPhase.Cutting: return LiftReturnLiveState.Cutting;
                case SeparationPhase.Verifying: return LiftReturnLiveState.Verifying;
                case SeparationPhase.WaitingUpper:
                case SeparationPhase.LightingUpper: return LiftReturnLiveState.Settling;
                default:
                    switch (end)
                    {
                        case SeparationEnd.Separated: return LiftReturnLiveState.Separated;
                        case SeparationEnd.GaveUp: return LiftReturnLiveState.GaveUp;
                        case SeparationEnd.Refused: return LiftReturnLiveState.Refused;
                        case SeparationEnd.Failed: return LiftReturnLiveState.Failed;
                        default: return LiftReturnLiveState.Cancelled;
                    }
            }
        }
    }
}
