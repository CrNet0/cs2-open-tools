using System;
using OpenTools.Core;

namespace RampWorks.Core
{
    /// <summary>A cubic Bezier curve on the ground plane.</summary>
    public readonly struct Curve2
    {
        public readonly Vec2 A, B, C, D;

        public Curve2(Vec2 a, Vec2 b, Vec2 c, Vec2 d) { A = a; B = b; C = c; D = d; }

        public Vec2 Point(double t)
        {
            double u = 1 - t;
            return A * (u * u * u) + B * (3 * u * u * t) + C * (3 * u * t * t) + D * (t * t * t);
        }

        private Vec2 Derivative(double t)
        {
            double u = 1 - t;
            return (B - A) * (3 * u * u) + (C - B) * (6 * u * t) + (D - C) * (3 * t * t);
        }

        public Vec2 Tangent(double t) => Derivative(t).Normalized;

        public double LengthTo(double end)
        {
            const int Steps = 32; // Simpson's rule: exact to well under a millimetre for quarter arcs
            double sum = 0, h = end / Steps;
            for (int i = 0; i <= Steps; i++)
                sum += Derivative(i * h).Length * (i == 0 || i == Steps ? 1 : i % 2 == 1 ? 4 : 2);
            return sum * h / 3;
        }

        public double Length => LengthTo(1);

        /// <summary>Radius of curvature; infinite on a straight.</summary>
        public double Radius(double t)
        {
            double u = 1 - t;
            var d1 = Derivative(t);
            var d2 = (C - B * 2 + A) * (6 * u) + (D - C * 2 + B) * (6 * t);
            double cross = Math.Abs(Vec2.Cross(d1, d2)), speed = d1.Length;
            return cross < 1e-9 * speed * speed * speed ? double.PositiveInfinity : speed * speed * speed / cross;
        }
    }
}
