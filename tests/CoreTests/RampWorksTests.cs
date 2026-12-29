using System;
using System.Collections.Generic;
using System.Linq;
using OpenTools.Core;
using RampWorks.Core;

static class RampWorksTests
{
    static readonly Vec2 O = new(0, 0), East = new(1, 0), North = new(0, 1);
    static double Turn(List<Curve2> p) => p.Sum(c => TurnOf(c));
    static double TurnOf(Curve2 c)
    {
        double sum = 0;
        for (int i = 0; i < 16; i++) sum += Vec2.Angle(c.Tangent(i / 16.0), c.Tangent((i + 1) / 16.0));
        return sum;
    }
    static void Same(Vec2 a, Vec2 b, string what, double tolerance = 1e-6) => Check.Near(0, (a - b).Length, tolerance, what);

    static void Smooth(List<Curve2> p, string what)
    {
        Check.That(p.Count > 0, what + " is empty");
        for (int i = 0; i < p.Count; i++)
        {
            Check.That(Math.Abs(TurnOf(p[i])) < Math.PI / 2 + 1e-3, what + ": curve turns too far");
            if (i == 0) continue;
            Same(p[i - 1].D, p[i].A, what + " joint");
            Check.That(Vec2.Dot(p[i - 1].Tangent(1), p[i].Tangent(0)) > 0.9999, what + ": kink");
        }
    }

    public static void QuarterArc()
    {
        var p = Shapes.Loop(O, East, 50, Math.PI / 2);
        Check.Equal(1, p.Count);
        Check.Near(78.54, p[0].Length, 0.05);
        for (int i = 0; i <= 20; i++) Check.Near(50, (p[0].Point(i / 20.0) - new Vec2(0, 50)).Length, 0.03);
        Check.Near(50, new RampPath(p, 0, 0).MinRadius, 1);
    }

    public static void CurveReachesTheTargetFromAnySide()
    {
        for (int k = 0; k < 36; k++)
        {
            var b = new Vec2(100, 0).Rotate(k * Math.PI / 18);
            if (k == 18) { Check.Equal(0, Shapes.Curve(O, East, b).Count, "straight behind"); continue; }
            if (k is 17 or 19) continue; // right at the limit
            foreach (double radius in new[] { 0, 20, 500.0 })
            {
                var p = Shapes.Curve(O, East, b, radius);
                Smooth(p, $"curve {k} r{radius}");
                Same(O, p[0].A, "start"); Same(b, p[^1].D, "end");
                Check.That(Vec2.Dot(p[0].Tangent(0), East) > 0.9999, "start direction");
                if (radius == 20 && k is > 1 and < 35) Check.Near(20, new RampPath(p, 0, 0).MinRadius, 1, "asked radius");
            }
        }
    }

    public static void SCurveKeepsBothDirections()
    {
        for (int k = 0; k < 24; k++)
        {
            var end = East.Rotate(k * Math.PI / 12);
            var p = Shapes.SCurve(O, East, new Vec2(120, 60), end);
            Smooth(p, "s-curve " + k);
            Same(new Vec2(120, 60), p[^1].D, "end");
            Check.That(Vec2.Dot(p[0].Tangent(0), East) > 0.9999 && Vec2.Dot(p[^1].Tangent(1), end) > 0.9999, "directions " + k);
        }
        Check.Near(0, Turn(Shapes.SCurve(O, East, new Vec2(80, 0), East)), 1e-6, "in line");
    }

    public static void TurnsLoopsAndRoundabouts()
    {
        var u = Shapes.UTurn(O, East, 40);
        Smooth(u, "u-turn"); Same(new Vec2(0, 40), u[^1].D, "u end");
        Check.That(Vec2.Dot(u[^1].Tangent(1), East) < -0.9999, "u direction");
        var loop = Shapes.Loop(O, East, -30, Math.PI * 1.5);
        Smooth(loop, "loop"); Check.Near(-Math.PI * 1.5, Turn(loop), 1e-3);
        foreach (bool clockwise in new[] { false, true })
        {
            var ring = Shapes.Roundabout(new Vec2(5, 5), 25, clockwise);
            Smooth(ring, "ring"); Check.Equal(4, ring.Count); Same(ring[0].A, ring[3].D, "closed");
            Check.Near(clockwise ? -2 * Math.PI : 2 * Math.PI, Turn(ring), 1e-3, "way round");
            Check.Near(25, (ring[1].Point(0.5) - new Vec2(5, 5)).Length, 0.1, "centre");
        }
    }

    public static void ParallelKeepsItsDistance()
    {
        var path = Shapes.SCurve(O, East, new Vec2(200, 80), North);
        foreach (double offset in new[] { 12.0, -12.0 })
        {
            var moved = Shapes.Parallel(path, offset);
            Smooth(moved, "parallel");
            for (int i = 0; i < path.Count; i++)
                for (int s = 0; s <= 10; s++)
                    Check.Near(12, (moved[i].Point(s / 10.0) - path[i].Point(s / 10.0)).Length, 0.1, "offset");
        }
        Check.Equal(0, Shapes.Parallel(Shapes.Loop(O, East, 10, Math.PI), 15).Count, "inside the bend");
    }

    public static void FreeDrawPassesThroughThePoints()
    {
        var points = new[] { O, new Vec2(50, 10), new Vec2(90, 60), new Vec2(150, 60), new Vec2(200, 0) };
        var p = Shapes.FreeDraw(points);
        Smooth(p, "free");
        foreach (var q in points) Check.That(p.Any(c => (c.A - q).Length < 1e-6 || (c.D - q).Length < 1e-6), "misses " + q);
    }

    public static void NothingFromNothing()
    {
        Check.Equal(0, Shapes.Straight(O, O).Count);
        Check.Equal(0, Shapes.Curve(O, East, O).Count);
        Check.Equal(0, Shapes.SCurve(O, East, O, East).Count);
        Check.Equal(0, Shapes.Loop(O, East, 0, 1).Count);
        Check.Equal(0, Shapes.FreeDraw(new[] { O, O }).Count);
    }

    public static void Grade()
    {
        var ramp = new RampPath(Shapes.Straight(O, new Vec2(100, 0)), 5, 15);
        Check.Near(0.10, ramp.Grade, 1e-9);
        Check.Near(10, ramp.HeightAt(0, 0.5), 1e-6);
        var loop = new RampPath(Shapes.Loop(O, East, 30, Math.PI), 0, 8);
        Check.Near(4, loop.HeightAt(1, 0), 1e-3);
        Check.Near(8, loop.HeightAt(1, 1), 1e-3);
    }
}
