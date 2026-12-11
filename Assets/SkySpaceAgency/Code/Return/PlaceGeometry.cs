using System;

namespace SkySpaceAgency.Return
{
    // Great-circle maths for return places (spec, "Data"). Pure: degrees in, meters or degrees out.
    // Nothing throws: bad input (not a number, radius <= 0) gives NaN.
    public static class PlaceGeometry
    {
        const double Deg2Rad = Math.PI / 180.0;
        const double Rad2Deg = 180.0 / Math.PI;

        // Distance in meters along the surface of a sphere of the given radius (haversine).
        public static double DistanceMeters(double lat1, double lon1, double lat2, double lon2, double radius)
        {
            if (!Finite(lat1) || !Finite(lon1) || !Finite(lat2) || !Finite(lon2) || !Finite(radius) || radius <= 0)
                return double.NaN;
            double p1 = lat1 * Deg2Rad, p2 = lat2 * Deg2Rad;
            double dp = p2 - p1;
            double dl = (lon2 - lon1) * Deg2Rad;
            double s1 = Math.Sin(dp / 2), s2 = Math.Sin(dl / 2);
            double a = s1 * s1 + Math.Cos(p1) * Math.Cos(p2) * s2 * s2;
            a = Math.Min(1.0, Math.Max(0.0, a));
            return 2 * radius * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
        }

        // Initial bearing from point 1 to point 2, degrees clockwise from north, in 0..360 (360 is never
        // returned). The same point, or a pole as the start where every direction is south or north, gives
        // a number anyway (0 for identical points).
        public static double BearingDegrees(double lat1, double lon1, double lat2, double lon2)
        {
            if (!Finite(lat1) || !Finite(lon1) || !Finite(lat2) || !Finite(lon2))
                return double.NaN;
            double p1 = lat1 * Deg2Rad, p2 = lat2 * Deg2Rad;
            double dl = (lon2 - lon1) * Deg2Rad;
            double y = Math.Sin(dl) * Math.Cos(p2);
            double x = Math.Cos(p1) * Math.Sin(p2) - Math.Sin(p1) * Math.Cos(p2) * Math.Cos(dl);
            if (Math.Abs(x) < 1e-15 && Math.Abs(y) < 1e-15)
                return 0.0;
            double b = Math.Atan2(y, x) * Rad2Deg;
            b = (b % 360.0 + 360.0) % 360.0;
            // A tiny negative value can round up to exactly 360 above.
            return b >= 360.0 ? 0.0 : b;
        }

        // Longitude brought into -180..180. A value already in that range is returned unchanged (so -180 and
        // 180 stay as they are); others are wrapped. NaN stays NaN.
        public static double NormalizeLongitude(double lon)
        {
            if (double.IsNaN(lon) || double.IsInfinity(lon))
                return double.NaN;
            if (lon >= -180.0 && lon <= 180.0)
                return lon;
            double r = lon % 360.0;
            if (r > 180.0) r -= 360.0;
            else if (r < -180.0) r += 360.0;
            return r;
        }

        static bool Finite(double v)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v);
        }
    }
}
