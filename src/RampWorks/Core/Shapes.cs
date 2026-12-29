using System;
using System.Collections.Generic;
using OpenTools.Core;

namespace RampWorks.Core
{
    /// <summary>Interchange pieces made of tangent arcs and lines. Impossible input gives an empty list.</summary>
    public static class Shapes
    {
        private const double Tiny = 0.01;

        public static List<Curve2> Straight(Vec2 a, Vec2 b)
        {
            var path = new List<Curve2>();
            AddLine(path, a, b);
            return path;
        }

        /// <summary>Leaves a along direction and ends on b: one arc, or an arc of the given radius and a line when that is tighter.</summary>
        public static List<Curve2> Curve(Vec2 a, Vec2 direction, Vec2 b, double radius = 0)
        {
            var path = new List<Curve2>();
            direction = direction.Normalized;
            var chord = b - a;
            if (chord.Length < Tiny || direction.Length < 0.5) return path;
            double bend = Vec2.Angle(direction, chord);
            if (Math.Abs(bend) < 1e-4) { AddLine(path, a, b); return path; }
            if (Math.Abs(bend) > Math.PI * 17 / 18) return path; // the end is straight behind: no sensible arc
            double side = Math.Sign(bend), largest = chord.Length / (2 * Math.Sin(Math.Abs(bend)));

            if (radius > 0 && radius < largest)
            {
                var centre = a + direction.Left * (side * radius);
                var toEnd = b - centre;
                if (toEnd.Length > radius)
                {
                    var touch = toEnd.Normalized.Rotate(-side * Math.Acos(radius / toEnd.Length)) * radius;
                    double sweep = Vec2.Angle(a - centre, touch) * side;
                    if (sweep < -1e-9) sweep += 2 * Math.PI;
                    AddArc(path, a, direction, radius, side * sweep);
                    AddLine(path, centre + touch, b);
                    return path;
                }
            }
            AddArc(path, a, direction, largest, 2 * bend);
            return path;
        }

        /// <summary>Leaves a along startDirection and arrives at b along endDirection: two arcs that share a tangent.</summary>
        public static List<Curve2> SCurve(Vec2 a, Vec2 startDirection, Vec2 b, Vec2 endDirection)
        {
            var path = new List<Curve2>();
            var u = startDirection.Normalized;
            var w = endDirection.Normalized;
            var v = b - a;
            if (v.Length < Tiny || u.Length < 0.5 || w.Length < 0.5) return path;

            // Equal tangent lengths d on both sides: |v - d(u + w)| = 2d.
            double k = 2 * (1 - Vec2.Dot(u, w)), vt = Vec2.Dot(v, u + w), vv = Vec2.Dot(v, v), d;
            if (k < 1e-9)
            {
                if (vt <= 1e-9) return path;
                d = vv / (2 * vt);
            }
            else d = (-vt + Math.Sqrt(vt * vt + k * vv)) / k;

            var p = a + u * d;
            var q = b - w * d;
            var middle = (p + q) * 0.5;
            path.AddRange(Curve(a, u, middle));
            int first = path.Count;
            path.AddRange(Curve(middle, q - p, b));
            if (first == 0 || path.Count == first) path.Clear();
            return path;
        }

        /// <summary>Half circle; a positive width turns left.</summary>
        public static List<Curve2> UTurn(Vec2 a, Vec2 direction, double width)
            => Loop(a, direction, width / 2, Math.PI);

        /// <summary>Arc of the given sweep in radians; a positive radius turns left.</summary>
        public static List<Curve2> Loop(Vec2 a, Vec2 direction, double radius, double sweep)
        {
            var path = new List<Curve2>();
            if (Math.Abs(radius) > Tiny) AddArc(path, a, direction.Normalized, Math.Abs(radius), Math.Sign(radius) * sweep);
            return path;
        }

        public static List<Curve2> Roundabout(Vec2 centre, double radius, bool clockwise)
            => Loop(centre + new Vec2(radius, 0), new Vec2(0, clockwise ? -1 : 1), clockwise ? -radius : radius, 2 * Math.PI);

        /// <summary>A smooth road through all points.</summary>
        public static List<Curve2> FreeDraw(IReadOnlyList<Vec2> points)
        {
            var clean = new List<Vec2>();
            foreach (var p in points)
                if (clean.Count == 0 || (p - clean[clean.Count - 1]).Length > 1) clean.Add(p);
            var path = new List<Curve2>();
            if (clean.Count < 2) return path;
            if (clean.Count == 2) return Straight(clean[0], clean[1]);

            var directions = new Vec2[clean.Count];
            for (int i = 1; i < clean.Count - 1; i++)
            {
                directions[i] = ((clean[i] - clean[i - 1]).Normalized + (clean[i + 1] - clean[i]).Normalized).Normalized;
                if (directions[i].Length < 0.5) return path; // doubles back on itself
            }
            // End directions mirror the neighbour's, which makes the first and last piece a single arc.
            int last = clean.Count - 1;
            directions[0] = Mirror(directions[1], clean[1] - clean[0]);
            directions[last] = Mirror(directions[last - 1], clean[last] - clean[last - 1]);
            for (int i = 0; i < last; i++)
            {
                var piece = SCurve(clean[i], directions[i], clean[i + 1], directions[i + 1]);
                if (piece.Count == 0) { path.Clear(); return path; }
                path.AddRange(piece);
            }
            return path;
        }

        /// <summary>The same path moved sideways; a positive offset is to the left.</summary>
        public static List<Curve2> Parallel(IReadOnlyList<Curve2> path, double offset)
        {
            var moved = new List<Curve2>();
            foreach (var c in path)
            {
                Vec2 start = c.Tangent(0), end = c.Tangent(1);
                Vec2 a = c.A + start.Left * offset, d = c.D + end.Left * offset;
                double scale = (d - a).Length / Math.Max(Tiny, (c.D - c.A).Length);
                if (Vec2.Dot(d - a, c.D - c.A) <= 0) return new List<Curve2>(); // inside the centre of the bend
                moved.Add(new Curve2(a, a + start * ((c.B - c.A).Length * scale), d - end * ((c.D - c.C).Length * scale), d));
            }
            return moved;
        }

        private static Vec2 Mirror(Vec2 direction, Vec2 axis)
        {
            axis = axis.Normalized;
            return axis * (2 * Vec2.Dot(direction, axis)) - direction;
        }

        private static void AddLine(List<Curve2> path, Vec2 a, Vec2 b)
        {
            if ((b - a).Length < Tiny) return;
            path.Add(new Curve2(a, Vec2.Lerp(a, b, 1 / 3.0), Vec2.Lerp(a, b, 2 / 3.0), b));
        }

        private static void AddArc(List<Curve2> path, Vec2 a, Vec2 direction, double radius, double sweep)
        {
            if (Math.Abs(sweep) < 1e-6) return;
            int pieces = (int)Math.Ceiling(Math.Abs(sweep) / (Math.PI / 2) - 1e-9);
            double step = sweep / pieces, side = Math.Sign(sweep);
            double handle = 4.0 / 3 * Math.Tan(Math.Abs(step) / 4) * radius;
            var centre = a + direction.Left * (side * radius);
            for (int i = 0; i < pieces; i++)
            {
                var d = centre + (a - centre).Rotate(step);
                var end = direction.Rotate(step);
                path.Add(new Curve2(a, a + direction * handle, d - end * handle, d));
                a = d;
                direction = end;
            }
        }
    }
}
