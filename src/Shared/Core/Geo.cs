using System;
using System.Collections.Generic;

namespace OpenTools.Core
{
    /// <summary>An oriented rectangle that must stay free (building, prop, piece of road).</summary>
    public readonly struct Box
    {
        public readonly Vec2 Centre;
        public readonly double HalfX, HalfZ, Angle;

        public Box(Vec2 centre, double halfX, double halfZ, double angle)
        {
            Centre = centre; HalfX = halfX; HalfZ = halfZ; Angle = angle;
        }

        /// <summary>Distance from a point to the box; 0 inside.</summary>
        public double Distance(Vec2 p)
        {
            var q = (p - Centre).Rotate(-Angle);
            double dx = Math.Max(0, Math.Abs(q.X) - HalfX), dz = Math.Max(0, Math.Abs(q.Z) - HalfZ);
            return Math.Sqrt(dx * dx + dz * dz);
        }
    }

    /// <summary>Geometry of closed outlines (the last point joins the first).</summary>
    public static class Geo
    {
        public static double Area(IReadOnlyList<Vec2> p)
        {
            double sum = 0;
            for (int i = 0; i < p.Count; i++) sum += Vec2.Cross(p[i], p[(i + 1) % p.Count]);
            return Math.Abs(sum) / 2;
        }

        public static bool Contains(IReadOnlyList<Vec2> p, Vec2 q)
        {
            bool inside = false;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
                if (p[i].Z > q.Z != p[j].Z > q.Z
                    && q.X < (p[j].X - p[i].X) * (q.Z - p[i].Z) / (p[j].Z - p[i].Z) + p[i].X)
                    inside = !inside;
            return inside;
        }

        public static double SegmentDistance(Vec2 a, Vec2 b, Vec2 q)
        {
            var ab = b - a;
            double l = Vec2.Dot(ab, ab);
            double t = l < 1e-12 ? 0 : Math.Max(0, Math.Min(1, Vec2.Dot(q - a, ab) / l));
            return (q - (a + ab * t)).Length;
        }

        public static double BoundaryDistance(IReadOnlyList<Vec2> p, Vec2 q)
        {
            double best = double.MaxValue;
            for (int i = 0; i < p.Count; i++) best = Math.Min(best, SegmentDistance(p[i], p[(i + 1) % p.Count], q));
            return best;
        }

        /// <summary>True for at least three corners and no two sides that cross.</summary>
        public static bool IsSimple(IReadOnlyList<Vec2> p)
        {
            int n = p.Count;
            if (n < 3 || Area(p) < 1e-6) return false;
            for (int i = 0; i < n; i++)
                for (int j = i + 2; j < n; j++)
                {
                    if (i == 0 && j == n - 1) continue;
                    if (Crosses(p[i], p[i + 1], p[j], p[(j + 1) % n])) return false;
                }
            return true;
        }

        private static bool Crosses(Vec2 a, Vec2 b, Vec2 c, Vec2 d)
        {
            double s1 = Vec2.Cross(b - a, c - a), s2 = Vec2.Cross(b - a, d - a);
            double s3 = Vec2.Cross(d - c, a - c), s4 = Vec2.Cross(d - c, b - c);
            return s1 * s2 <= 0 && s3 * s4 <= 0 && !(s1 == 0 && s2 == 0);
        }

        /// <summary>Direction of the longest side, in [0, pi).</summary>
        public static double MainAngle(IReadOnlyList<Vec2> p)
        {
            double longest = -1, angle = 0;
            for (int i = 0; i < p.Count; i++)
            {
                var side = p[(i + 1) % p.Count] - p[i];
                if (side.Length <= longest + 1e-9) continue;
                longest = side.Length;
                angle = Math.Atan2(side.Z, side.X);
            }
            angle %= Math.PI;
            if (angle < 0) angle += Math.PI;
            return Math.PI - angle < 1e-9 ? 0 : angle;
        }

        public static void Bounds(IReadOnlyList<Vec2> p, out Vec2 min, out Vec2 max)
        {
            double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue;
            foreach (var q in p)
            {
                x0 = Math.Min(x0, q.X); z0 = Math.Min(z0, q.Z);
                x1 = Math.Max(x1, q.X); z1 = Math.Max(z1, q.Z);
            }
            min = new Vec2(x0, z0); max = new Vec2(x1, z1);
        }

        /// <summary>The inside point farthest from the sides, to within about 1/40 of the outline's size.</summary>
        public static Vec2 Middle(IReadOnlyList<Vec2> p)
        {
            Bounds(p, out var min, out var max);
            var best = p[0];
            double distance = -1;
            for (int i = 0; i <= 40; i++)
                for (int j = 0; j <= 40; j++)
                {
                    var q = new Vec2(min.X + (max.X - min.X) * i / 40, min.Z + (max.Z - min.Z) * j / 40);
                    if (!Contains(p, q)) continue;
                    double d = BoundaryDistance(p, q);
                    if (d > distance + 1e-9) { distance = d; best = q; }
                }
            return best;
        }
    }
}
