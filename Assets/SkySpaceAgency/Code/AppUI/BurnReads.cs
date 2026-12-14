using System;
using SkySpaceAgency.Node;
using KSP.Sim.impl;

namespace SkySpaceAgency.AppUI
{
    /// <summary>What the timelines read about a burn in progress. Read-only.</summary>
    static class BurnReads
    {
        /// <summary>The Δv a closed-loop burn still has to give (m/s); NaN unless it is burning and readable.</summary>
        public static double ClosedLoopDeltaV(TargetOrbitBurn burn, VesselComponent vessel, double now)
        {
            if (burn == null || burn.mode != TargetOrbitBurn.Mode.Burn || burn.Guidance == null)
                return double.NaN;
            try
            {
                var orbit = vessel.Orbit;
                return burn.Guidance.DeltaVToGo(orbit.GetRelativePositionAtUTZup(now), orbit.GetOrbitalVelocityAtUTZup(now),
                    now, orbit.referenceBody.gravParameter).magnitude;
            }
            catch (Exception)
            {
                // A vessel between two states (staging, scene change): the next frame reads it again.
                return double.NaN;
            }
        }
    }
}
