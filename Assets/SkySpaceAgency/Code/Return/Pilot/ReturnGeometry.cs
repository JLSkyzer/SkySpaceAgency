using System;

namespace SkySpaceAgency.Return.Pilot
{
    // R2.3: the ground geometry the case decision needs, with plain vectors (no game type, nothing throws).
    //
    // The case (Boostback / None / Forward) depends on where the place is relative to where the booster would come down
    // with no burn, measured along the ground track of the flight and across it. ReturnCase.Split does the dot products
    // on a flat offset; this turns three positions on a sphere into that offset (an arc length and a direction in the
    // tangent plane, so a place a few hundred kilometres away is not shortened by the chord).
    public static class ReturnGeometry
    {
        /// <summary>
        /// Along-track and cross-track distance (m) from the impact point to the place, along the sphere of radius
        /// <paramref name="radius"/>. All three positions are measured from the centre of the body, in one common frame
        /// (the lengths do not matter, only the directions). <paramref name="travelFrom"/> is where the booster was earlier on its
        /// ground track (its position now): the direction of flight at the impact point is the great circle from there to the
        /// impact point. Along is positive when the place is beyond the impact point; the sign of cross follows
        /// <see cref="ReturnCase.Split"/> (right of the flight direction for a right-handed frame).
        /// False when a position is not finite or has no length, or when the track has no direction (travelFrom and the impact
        /// point on the same line from the centre).
        /// </summary>
        public static bool AlongCross(Vec3 impact, Vec3 place, Vec3 travelFrom, double radius, out double along, out double cross)
        {
            along = double.NaN; cross = double.NaN;
            if (!impact.IsFinite || !place.IsFinite || !travelFrom.IsFinite) return false;
            if (double.IsNaN(radius) || double.IsInfinity(radius) || radius <= 0) return false;
            if (impact.Length <= 0 || place.Length <= 0 || travelFrom.Length <= 0) return false;

            Vec3 b = impact.Normalized;   // the impact point
            Vec3 c = place.Normalized;    // the place
            Vec3 a = travelFrom.Normalized;

            // Tangent at b of the great circle from a, pointing on past b: (a.b) b - a.
            Vec3 forward = b * Vec3.Dot(a, b) - a;
            if (forward.LengthSquared <= 1e-24) return false;
            forward = forward.Normalized;

            double cosTheta = Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(b, c)));
            Vec3 toward = c - b * cosTheta;   // tangent direction at b towards the place
            double sinTheta = toward.Length;
            if (sinTheta <= 1e-12 && cosTheta > 0)
            {
                along = 0; cross = 0;   // the place is the impact point
                return true;
            }
            if (sinTheta <= 1e-12)
            {
                // The place is on the opposite side of the body: any direction is as long as another. Along the track.
                along = Math.PI * radius; cross = 0;
                return true;
            }
            double arc = radius * Math.Atan2(sinTheta, cosTheta);
            Vec3 offset = toward.Normalized * arc;
            return ReturnCase.Split(offset, forward, b, out along, out cross);
        }
    }
}
