using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SkySpaceAgency.Return.Pilot.Game
{
    /// <summary>A lateral offset of one ray from the vessel axis, in metres (same meaning as <see cref="RaySample.OffsetX"/> / <c>OffsetZ</c>).</summary>
    public readonly struct RayOffset
    {
        public readonly double X;
        public readonly double Z;
        public RayOffset(double x, double z) { X = x; Z = z; }
        public bool IsCentre => X == 0 && Z == 0;
    }

    /// <summary>
    /// The geometry of the surface probe's ray fan, with no Unity or game type (tested in EditMode). The game glue
    /// (<see cref="SurfaceProbeGame"/>) only turns these numbers into <c>Physics.Raycast</c> calls.
    /// Convention: a "height" is metres from the vessel reference, positive DOWN (the convention of
    /// <see cref="RaySample.HitHeight"/>).
    /// </summary>
    public static class SurfaceProbeGeometry
    {
        public const int DefaultRayCount = 9;

        /// <summary>
        /// Offsets of the fan: the first is always the centre (0, 0), the others sit evenly on a ring of
        /// <paramref name="radius"/> metres, the first of them along +X. A count below 2, or a radius that is zero,
        /// negative or not a number, gives the centre alone.
        /// </summary>
        public static RayOffset[] RingOffsets(int rayCount, double radius)
        {
            bool validRadius = !double.IsNaN(radius) && !double.IsInfinity(radius) && radius > 0;
            int ring = validRadius ? rayCount - 1 : 0;
            if (ring < 1)
                return new[] { new RayOffset(0, 0) };

            var result = new RayOffset[ring + 1];
            result[0] = new RayOffset(0, 0);
            for (int k = 0; k < ring; k++)
            {
                double angle = 2.0 * Math.PI * k / ring;
                result[k + 1] = new RayOffset(radius * Math.Cos(angle), radius * Math.Sin(angle));
            }
            return result;
        }

        /// <summary>
        /// Two unit vectors perpendicular to each other and to <paramref name="down"/>, the plane the offsets live in.
        /// Deterministic (built from the world axis least aligned with <paramref name="down"/>). False when
        /// <paramref name="down"/> has no direction.
        /// </summary>
        public static bool LateralBasis(Vec3 down, out Vec3 right, out Vec3 forward)
        {
            right = Vec3.Zero;
            forward = Vec3.Zero;
            Vec3 d = down.Normalized;
            if (d.LengthSquared <= 0)
                return false;

            double ax = Math.Abs(d.X), ay = Math.Abs(d.Y), az = Math.Abs(d.Z);
            Vec3 axis = ax <= ay && ax <= az ? new Vec3(1, 0, 0) : ay <= az ? new Vec3(0, 1, 0) : new Vec3(0, 0, 1);
            right = Vec3.Cross(d, axis).Normalized;
            forward = Vec3.Cross(d, right).Normalized;
            return true;
        }

        /// <summary>Where a ray starts: the reference point shifted by the offset in the lateral plane.</summary>
        public static Vec3 Origin(Vec3 reference, Vec3 right, Vec3 forward, RayOffset offset) =>
            reference + right * offset.X + forward * offset.Z;

        /// <summary>
        /// Metres below the vessel reference for a hit at <paramref name="distanceAlongRay"/> on a ray that leaves the
        /// reference plane and makes <paramref name="tiltDegrees"/> with the local vertical (0 = straight down, what the
        /// glue casts, so the hit distance is already the height). NaN for a bad distance (negative, NaN, infinite) or a
        /// tilt at or beyond 90 degrees.
        /// </summary>
        public static double HitHeight(double distanceAlongRay, double tiltDegrees = 0)
        {
            if (double.IsNaN(distanceAlongRay) || double.IsInfinity(distanceAlongRay) || distanceAlongRay < 0)
                return double.NaN;
            if (double.IsNaN(tiltDegrees) || double.IsInfinity(tiltDegrees) || Math.Abs(tiltDegrees) >= 90)
                return double.NaN;
            return tiltDegrees == 0 ? distanceAlongRay : distanceAlongRay * Math.Cos(tiltDegrees * Math.PI / 180.0);
        }
    }

    /// <summary>Lets something happen at most once per interval. The first call is always due; a clock that went backwards is due too.</summary>
    public sealed class LogThrottle
    {
        readonly double _interval;
        double _last = double.NaN;

        public LogThrottle(double intervalSeconds)
        {
            _interval = double.IsNaN(intervalSeconds) || intervalSeconds < 0 ? 0 : intervalSeconds;
        }

        /// <summary>True (and starts a new interval) when <paramref name="now"/> is at least the interval after the last true.</summary>
        public bool Due(double now)
        {
            if (double.IsNaN(now))
                return false;
            if (double.IsNaN(_last) || now < _last || now - _last >= _interval)
            {
                _last = now;
                return true;
            }
            return false;
        }

        public void Reset() { _last = double.NaN; }
    }

    /// <summary>
    /// The text of the "[Return] surface:" line: every ray and every game reading side by side, then the decision.
    /// All heights in metres below the vessel reference (positive down); "--" is no hit, "n/a" is an unreadable value.
    /// </summary>
    public static class SurfaceProbeLine
    {
        static string N(double v) =>
            double.IsNaN(v) || double.IsInfinity(v) ? "n/a" : v.ToString("0.0", CultureInfo.InvariantCulture);

        public static string Ray(RaySample r)
        {
            var s = new StringBuilder();
            s.Append(r.OffsetX == 0 && r.OffsetZ == 0
                ? "c"
                : string.Format(CultureInfo.InvariantCulture, "({0:0.#},{1:0.#})", r.OffsetX, r.OffsetZ));
            s.Append(' ');
            bool hit = !double.IsNaN(r.HitHeight) && !double.IsInfinity(r.HitHeight);
            if (r.IsOwn)
                s.Append("own ").Append(hit ? N(r.HitHeight) : "--");
            else
                s.Append(hit ? N(r.HitHeight) : "--");
            if (hit && r.Label.Length > 0)
                s.Append(" '").Append(r.Label).Append('\'');
            return s.ToString();
        }

        /// <param name="tag">Who asked ("" for nobody).</param>
        /// <param name="terrain">VesselComponent.AltitudeFromTerrain (relief only), NaN if unread.</param>
        /// <param name="sea">VesselComponent.AltitudeFromSeaLevel, NaN if unread.</param>
        public static string Format(string tag, IReadOnlyList<RaySample> rays, SurfaceReadings game, double terrain, double sea,
            SurfaceResult result)
        {
            var s = new StringBuilder("[Return] surface:");
            if (!string.IsNullOrEmpty(tag))
                s.Append(' ').Append(tag).Append(':');
            s.Append(" rays [");
            if (rays != null)
                for (int i = 0; i < rays.Count; i++)
                {
                    if (i > 0) s.Append("; ");
                    s.Append(Ray(rays[i]));
                }
            s.Append("] game [scenery ").Append(N(game?.Scenery ?? double.NaN))
                .Append(", surface ").Append(N(game?.Surface ?? double.NaN))
                .Append(", ground ").Append(N(game?.Ground ?? double.NaN))
                .Append(", terrain ").Append(N(terrain))
                .Append(", sea ").Append(N(sea)).Append(']');
            if (result != null)
            {
                s.Append(" -> ").Append(N(result.Height)).Append(" m from ").Append(result.Source.ToString().ToLowerInvariant())
                    .Append(", confidence ").Append(result.Confidence.ToString().ToLowerInvariant()).Append(": ").Append(result.Reason);
            }
            return s.ToString();
        }
    }
}
