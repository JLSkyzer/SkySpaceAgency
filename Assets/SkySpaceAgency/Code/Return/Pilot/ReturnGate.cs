using System;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot
{
    // R2.3: the safety gate of the Return pilot. Pure code, no game type, nothing throws.
    //
    // The rule the user asked for: the throttle is never above 0 unless the clearance read of THIS cycle says the upper
    // stage is out of the way of the burn (every check passes) or that there is nothing nearby. A read that failed, or that
    // is old, or that was made for another plume direction than the burn now planned, keeps the gate shut. The gate is
    // decided here from plain numbers; ReturnPilot fills them from the game every Update and hands the verdict to
    // BoostBackBurn as its "may fire" delegate, which checks it every frame and cuts the throttle the moment it is shut.

    /// <summary>What the clearance read found, without the game types of ClearanceReads (the pilot maps its status to this).</summary>
    public enum GateRead
    {
        /// <summary>The read failed (no vessel, no frame, no plume direction...): never clear.</summary>
        Failed,
        /// <summary>No other vessel near enough to matter: clear (nothing to hit).</summary>
        NothingNearby,
        /// <summary>An upper stage was found: the checks decide.</summary>
        Found,
    }

    /// <summary>Thresholds of the gate. A plain bag of numbers with defaults.</summary>
    public sealed class GateParams
    {
        /// <summary>A read older than this (seconds of game time) no longer counts.</summary>
        public double MaxReadAgeSeconds = 0.5;
        /// <summary>The planned burn direction may move this far (degrees) from the one the read assumed before the read is stale.</summary>
        public double MaxDirectionDriftDeg = 5.0;
        /// <summary>The cone is widened by this much (degrees) because the real nose may be this far off the planned burn
        /// (BoostBackBurn throttles up to 15 degrees off: pause_beyond_deg).</summary>
        public double AttitudeMarginDeg = 15.0;
        /// <summary>The real plume (engines now) may be this far (degrees) from the plume the read assumed (the planned burn)
        /// before the gate shuts: the vessel does not point where the plan says, or the frame convention is wrong.</summary>
        public double MaxPlumeErrorDeg = 20.0;
        /// <summary>The flip's small push sweeps the plume through every direction: the upper stage must be at least this far (m).</summary>
        public double FlipStandoffMeters = 160.0;

        public bool IsValid => Ok(MaxReadAgeSeconds) && MaxReadAgeSeconds > 0
            && Ok(MaxDirectionDriftDeg) && MaxDirectionDriftDeg >= 0
            && Ok(AttitudeMarginDeg) && AttitudeMarginDeg >= 0
            && Ok(MaxPlumeErrorDeg) && MaxPlumeErrorDeg >= 0
            && Ok(FlipStandoffMeters) && FlipStandoffMeters >= 0;

        static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }

    /// <summary>Open or shut, and why in one English sentence.</summary>
    public readonly struct GateDecision
    {
        public readonly bool Open;
        public readonly string Reason;

        public GateDecision(bool open, string reason) { Open = open; Reason = reason ?? ""; }

        public override string ToString() => (Open ? "open: " : "shut: ") + Reason;
    }

    public static class ReturnGate
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>The clearance parameters the burn is judged with: the plume cone widened by the attitude margin.</summary>
        public static ClearanceParams FireParams(ClearanceParams baseline, GateParams gate)
        {
            ClearanceParams b = baseline ?? new ClearanceParams();
            GateParams g = gate != null && gate.IsValid ? gate : new GateParams();
            return new ClearanceParams
            {
                MinDistance = b.MinDistance,
                PlumeHalfAngleDeg = Math.Min(179.0, b.PlumeHalfAngleDeg + g.AttitudeMarginDeg + g.MaxDirectionDriftDeg),
                PlumeRange = b.PlumeRange,
                KeepOutRadius = b.KeepOutRadius,
                Horizon = b.Horizon,
                Step = b.Step,
                IgnitionDelay = b.IgnitionDelay,
            };
        }

        /// <summary>
        /// May an engine run now? Open only for a fresh read that either found nothing nearby or found an upper stage with
        /// every check passing for the plume direction of the burn that is planned now.
        /// </summary>
        /// <param name="read">What the read found.</param>
        /// <param name="result">The checks of a Found read (null for the other reads, or when they could not be evaluated).</param>
        /// <param name="readAgeSeconds">Game seconds since the read (NaN or negative = unknown, which is stale).</param>
        /// <param name="directionDriftDeg">Degrees between the plume direction the read used and the one of the burn planned now (NaN = unknown, which is stale).</param>
        /// <param name="plumeErrorDeg">Degrees between the plume the engines have now and the plume the read assumed; NaN = unknown (ignored: the burn controller checks the attitude itself).</param>
        public static GateDecision Fire(GateRead read, ClearanceResult result, double readAgeSeconds, double directionDriftDeg, GateParams parameters = null, double plumeErrorDeg = double.NaN)
        {
            GateParams p = parameters != null && parameters.IsValid ? parameters : new GateParams();
            if (read == GateRead.Failed)
                return new GateDecision(false, "the clearance read failed");
            if (!IsFinite(readAgeSeconds) || readAgeSeconds < 0 || readAgeSeconds > p.MaxReadAgeSeconds)
                return new GateDecision(false, "the clearance read is not fresh (" + (IsFinite(readAgeSeconds) ? readAgeSeconds.ToString("0.00", Inv) + " s old" : "age unknown") + ")");
            if (IsFinite(plumeErrorDeg) && plumeErrorDeg > p.MaxPlumeErrorDeg)
                return new GateDecision(false, "the engines point " + plumeErrorDeg.ToString("0.0", Inv) + " deg away from the planned plume (attitude or frame not as expected)");
            if (read == GateRead.NothingNearby)
                return new GateDecision(true, "nothing nearby");
            if (!IsFinite(directionDriftDeg) || directionDriftDeg > p.MaxDirectionDriftDeg)
                return new GateDecision(false, "the burn direction moved " + (IsFinite(directionDriftDeg) ? directionDriftDeg.ToString("0.0", Inv) + " deg" : "by an unknown angle") + " since the clearance was read");
            if (result == null)
                return new GateDecision(false, "the clearance was not evaluated");
            if (result.BadInput)
                return new GateDecision(false, "the clearance input is not valid: " + (result.Reason ?? "bad numbers"));
            if (result.AllPass)
                return new GateDecision(true, "every clearance check passes");
            return new GateDecision(false, result.Reason ?? "a clearance check fails");
        }

        /// <summary>
        /// May the vessel turn now (rotation only, no engine)? The machine's "clearance passed". With a burn ahead
        /// (<paramref name="burnAhead"/>), the same as <see cref="Fire"/> (the three checks, for the planned plume). Without
        /// one (the case needs no burn, nothing lights in this slice), the plume cone does not matter: the stage must only
        /// be far enough and not on a collision path.
        /// </summary>
        public static GateDecision Rotate(bool burnAhead, GateRead read, ClearanceResult result, double readAgeSeconds, double directionDriftDeg, GateParams parameters = null)
        {
            if (burnAhead)
                return Fire(read, result, readAgeSeconds, directionDriftDeg, parameters);
            GateParams p = parameters != null && parameters.IsValid ? parameters : new GateParams();
            if (read == GateRead.Failed)
                return new GateDecision(false, "the clearance read failed");
            if (!IsFinite(readAgeSeconds) || readAgeSeconds < 0 || readAgeSeconds > p.MaxReadAgeSeconds)
                return new GateDecision(false, "the clearance read is not fresh");
            if (read == GateRead.NothingNearby)
                return new GateDecision(true, "nothing nearby");
            if (result == null || result.BadInput)
                return new GateDecision(false, "the clearance was not evaluated");
            if (result.DistanceOk && result.PathOk)
                return new GateDecision(true, "the stage is far enough and not on a collision path (no burn ahead)");
            return new GateDecision(false, result.Reason ?? "the distance or path check fails");
        }

        /// <summary>
        /// May the main engine give its small push DURING the flip (the gimbal helps the booster turn)? The plume sweeps
        /// round while it turns, so no cone can be judged: the upper stage must be at least
        /// <see cref="GateParams.FlipStandoffMeters"/> away and not on a collision path, and the read fresh.
        /// </summary>
        public static GateDecision Flip(GateRead read, ClearanceResult result, double readAgeSeconds, GateParams parameters = null)
        {
            GateParams p = parameters != null && parameters.IsValid ? parameters : new GateParams();
            if (read == GateRead.Failed)
                return new GateDecision(false, "the clearance read failed");
            if (!IsFinite(readAgeSeconds) || readAgeSeconds < 0 || readAgeSeconds > p.MaxReadAgeSeconds)
                return new GateDecision(false, "the clearance read is not fresh");
            if (read == GateRead.NothingNearby)
                return new GateDecision(true, "nothing nearby");
            if (result == null || result.BadInput)
                return new GateDecision(false, "the clearance was not evaluated");
            if (!IsFinite(result.Distance) || result.Distance < p.FlipStandoffMeters)
                return new GateDecision(false, "the upper stage is closer than " + p.FlipStandoffMeters.ToString("0", Inv) + " m");
            if (!result.PathOk)
                return new GateDecision(false, "the upper stage is on a collision path");
            return new GateDecision(true, "the upper stage is far enough for the flip push");
        }

        static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }
}
