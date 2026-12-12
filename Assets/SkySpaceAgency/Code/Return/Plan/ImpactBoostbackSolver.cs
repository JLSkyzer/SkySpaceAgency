using System;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Return.Pilot;
using KSP.Sim;

namespace SkySpaceAgency.Return.Plan
{
    /// <summary>The airless impact model behind <see cref="IBoostbackSolver"/> (R3.1): the case and the boostback from a state, by the same
    /// steps the Return pilot's <c>ComputeCase</c> now delegates to (the no-burn impact point, the place's offset along and across the ground track,
    /// <see cref="ReturnCase.Decide"/>, then <see cref="BoostBackBurn.SolveByDirection"/> when the case burns).
    ///
    /// This is the one file of Plan/ that touches a game struct (<c>Vector3d</c>, through the Landing classes); it holds no live game
    /// object: the body comes through <see cref="IImpactBody"/>, so tests use a fake body. It is the single copy of that
    /// computation: since R3.2 <c>ReturnPilot.ComputeCase</c> calls it. Never throws.</summary>
    public sealed class ImpactBoostbackSolver : IBoostbackSolver
    {
        readonly IImpactBody body;

        public ImpactBoostbackSolver(IImpactBody body) { this.body = body; }

        public BoostbackEstimate Estimate(SeparationState state, ReturnPlace place, ReturnCaseResult previous, ReturnCaseSettings settings) =>
            Estimate(state, place, previous, settings, true);

        /// <summary>The same estimate; with <paramref name="wantBoostbackDv"/> false the case is decided but the boostback is not solved
        /// (the Return pilot's every-cycle update only follows the case): <see cref="BoostbackEstimate.BoostbackDvMps"/> is then NaN.</summary>
        public BoostbackEstimate Estimate(SeparationState state, ReturnPlace place, ReturnCaseResult previous, ReturnCaseSettings settings,
            bool wantBoostbackDv)
        {
            if (body == null) return BoostbackEstimate.Failed(BoostbackEstimateStatus.NotReady, "no body to compute the impact on");
            if (place == null || !state.IsFinite) return BoostbackEstimate.Failed(BoostbackEstimateStatus.NotReady, "no place or no finite state");
            try
            {
                double now = state.UT;
                var model = new ImpactModel(body, now);
                var r = new Vector3d(state.Position.X, state.Position.Y, state.Position.Z);
                var v = new Vector3d(state.Velocity.X, state.Velocity.Y, state.Velocity.Z);
                if (r.magnitude <= 0)
                    return BoostbackEstimate.Failed(BoostbackEstimateStatus.NotReady, "the position has no length");

                double terrainRadius = model.TerrainRadius(place.Latitude, place.Longitude);
                if (!model.Impact(r, v, now, terrainRadius, out double impactUT, out Vector3d p))
                    return BoostbackEstimate.Failed(BoostbackEstimateStatus.NoImpact,
                        "the coast does not come down to the surface (no impact point): a Return needs a suborbital trajectory.");
                Vector3d impactFixed = model.BodyFixed(p, impactUT);
                Vector3d vesselFixed = model.BodyFixed(r, now);
                Vector3d placeFixed = model.SurfaceUp(place.Latitude, place.Longitude) * terrainRadius;
                model.LatLon(impactFixed, out double impactLat, out double impactLon);

                if (!ReturnGeometry.AlongCross(ToVec(impactFixed), ToVec(placeFixed), ToVec(vesselFixed), body.Radius, out double along, out double cross))
                    return BoostbackEstimate.Failed(BoostbackEstimateStatus.NotReady,
                        "the flight has no ground track to measure the place against (the vessel hardly moves over the ground).");
                ReturnCaseResult result = ReturnCase.Decide(along, cross, previous, settings);
                if (!result.IsValid)
                    return new BoostbackEstimate(BoostbackEstimateStatus.NotReady, result.Reason, result, double.NaN, impactLat, impactLon);

                double dvMps = wantBoostbackDv ? 0 : double.NaN;
                if (wantBoostbackDv && result.HasBoostPhase)
                {
                    var site = new LandingTargeting.TargetSite(model, place.Latitude, place.Longitude, 0);
                    if (!BoostBackBurn.GroundTrackBack(r, v, out Vector3d back))
                        return new BoostbackEstimate(BoostbackEstimateStatus.NotReady, "the boostback needs the vessel to be moving over the ground.",
                            result, double.NaN, impactLat, impactLon);
                    double startSize = (v - r.normalized * Vector3d.Dot(v, r.normalized)).magnitude;
                    if (!BoostBackBurn.SolveByDirection(model, site, r, v, now, back, double.NaN, startSize, out Vector3d dv, out _))
                        return new BoostbackEstimate(BoostbackEstimateStatus.NoSolution, "no boostback burn reaches the place from here.",
                            result, double.NaN, impactLat, impactLon);
                    dvMps = dv.magnitude;
                }
                return new BoostbackEstimate(BoostbackEstimateStatus.Ok, null, result, dvMps, impactLat, impactLon);
            }
            catch (Exception e)
            {
                return BoostbackEstimate.Failed(BoostbackEstimateStatus.NotReady, "the impact model failed: " + e.GetType().Name);
            }
        }

        static Vec3 ToVec(Vector3d v) => new Vec3(v.x, v.y, v.z);
    }
}
