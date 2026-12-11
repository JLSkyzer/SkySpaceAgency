using System;

namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>A plain 3-vector (metres, m/s, or a unit direction) for the pure Return logic: no Unity or game type.</summary>
    public readonly struct Vec3
    {
        public readonly double X, Y, Z;

        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }

        public static readonly Vec3 Zero = new Vec3(0, 0, 0);

        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
        public double LengthSquared => X * X + Y * Y + Z * Z;

        /// <summary>False when any component is NaN or infinite.</summary>
        public bool IsFinite => IsOk(X) && IsOk(Y) && IsOk(Z);

        /// <summary>The unit vector, or Zero for a zero or non-finite vector.</summary>
        public Vec3 Normalized
        {
            get
            {
                double l = Length;
                return IsFinite && l > 0 ? new Vec3(X / l, Y / l, Z / l) : Zero;
            }
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator -(Vec3 a) => new Vec3(-a.X, -a.Y, -a.Z);
        public static Vec3 operator *(Vec3 a, double s) => new Vec3(a.X * s, a.Y * s, a.Z * s);
        public static Vec3 operator *(double s, Vec3 a) => a * s;
        public static Vec3 operator /(Vec3 a, double s) => new Vec3(a.X / s, a.Y / s, a.Z / s);

        public static double Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vec3 Cross(Vec3 a, Vec3 b) =>
            new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        /// <summary>Angle between two vectors in degrees (0..180); NaN when either has no direction.</summary>
        public static double AngleDegrees(Vec3 a, Vec3 b)
        {
            double la = a.Length, lb = b.Length;
            if (!a.IsFinite || !b.IsFinite || la <= 0 || lb <= 0) return double.NaN;
            double c = Dot(a, b) / (la * lb);
            c = Math.Max(-1, Math.Min(1, c));
            return Math.Acos(c) * 180.0 / Math.PI;
        }

        static bool IsOk(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        public override string ToString() =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###}, {2:0.###})", X, Y, Z);
    }
}
