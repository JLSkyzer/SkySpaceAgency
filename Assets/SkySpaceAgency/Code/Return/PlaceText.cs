using System;
using System.Globalization;

namespace SkySpaceAgency.Return
{
    // The texts of the Return point box (mockup docs/design/ui/return.png). Invariant culture everywhere.
    public static class PlaceText
    {
        const string Unknown = "?";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // "0.10° S · 74.56° W". Two decimals; zero (after rounding) reads N and E.
        public static string Coordinates(double lat, double lon)
        {
            return Angle(lat, 'N', 'S') + " · " + Angle(lon, 'E', 'W');
        }

        // "840 m" under a kilometer, "2.3 km" up to 100 km, "110 km" above.
        public static string Distance(double meters)
        {
            if (double.IsNaN(meters) || double.IsInfinity(meters))
                return Unknown;
            double m = Math.Abs(meters);
            double whole = Math.Round(m, MidpointRounding.AwayFromZero);
            if (whole < 1000.0)
                return whole.ToString("0", Inv) + " m";
            double km = m / 1000.0;
            if (km >= 99.95)
                return Math.Round(km, MidpointRounding.AwayFromZero).ToString("0", Inv) + " km";
            return km.ToString("0.0", Inv) + " km";
        }

        // Second line of the box: "0.10° S · 74.56° W · 2.3 km from the pad". With no usable distance
        // (NaN, negative), only the coordinates.
        public static string Summary(ReturnPlace place, double distanceFromPadMeters)
        {
            if (place == null)
                return "";
            string coords = Coordinates(place.Latitude, place.Longitude);
            if (double.IsNaN(distanceFromPadMeters) || double.IsInfinity(distanceFromPadMeters) || distanceFromPadMeters < 0)
                return coords;
            return coords + " · " + Distance(distanceFromPadMeters) + " from the pad";
        }

        // From the vessel: "2.3 km, bearing 90°". Bearing is rounded to a whole degree, 360 reads 0.
        public static string FromVessel(double distanceMeters, double bearingDegrees)
        {
            if (double.IsNaN(distanceMeters) || double.IsInfinity(distanceMeters))
                return Unknown;
            if (double.IsNaN(bearingDegrees) || double.IsInfinity(bearingDegrees))
                return Distance(distanceMeters);
            double b = Math.Round(((bearingDegrees % 360.0) + 360.0) % 360.0, MidpointRounding.AwayFromZero) % 360.0;
            return Distance(distanceMeters) + ", bearing " + b.ToString("0", Inv) + "°";
        }

        static string Angle(double value, char positive, char negative)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return Unknown;
            double abs = Math.Round(Math.Abs(value), 2, MidpointRounding.AwayFromZero);
            char hemi = value < 0 && abs > 0 ? negative : positive;
            return abs.ToString("0.00", Inv) + "° " + hemi;
        }
    }
}
