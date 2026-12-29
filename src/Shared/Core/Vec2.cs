using System;

namespace OpenTools.Core
{
    /// <summary>A point or direction on the ground plane, in metres.</summary>
    public readonly struct Vec2
    {
        public readonly double X, Z;

        public Vec2(double x, double z) { X = x; Z = z; }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Z + b.Z);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Z - b.Z);
        public static Vec2 operator *(Vec2 a, double k) => new Vec2(a.X * k, a.Z * k);

        public double Length => Math.Sqrt(X * X + Z * Z);
        /// <summary>The same direction turned a quarter counter-clockwise (x right, z up).</summary>
        public Vec2 Left => new Vec2(-Z, X);
        public Vec2 Normalized { get { var l = Length; return l < 1e-9 ? new Vec2(0, 0) : this * (1 / l); } }

        public static double Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Z * b.Z;
        public static double Cross(Vec2 a, Vec2 b) => a.X * b.Z - a.Z * b.X;
        public static Vec2 Lerp(Vec2 a, Vec2 b, double t) => a + (b - a) * t;
        /// <summary>Signed angle from a to b, counter-clockwise positive, in (-pi, pi].</summary>
        public static double Angle(Vec2 a, Vec2 b) => Math.Atan2(Cross(a, b), Dot(a, b));

        public Vec2 Rotate(double angle)
        {
            double c = Math.Cos(angle), s = Math.Sin(angle);
            return new Vec2(X * c - Z * s, X * s + Z * c);
        }

        public override string ToString() => $"({X:0.###}, {Z:0.###})";
    }
}
