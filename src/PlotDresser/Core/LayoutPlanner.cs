using System;
using System.Collections.Generic;
using OpenTools.Core;

namespace PlotDresser.Core
{
    public sealed class LayoutOptions
    {
        public double Density = 1;
        /// <summary>1 neat rows and few weeds, 0 crooked and overgrown.</summary>
        public double Upkeep = 0.7;
        public int MaxObjects = 300;
        public bool Fence = true;
        /// <summary>0 rows along the longest side, 1 across it, 2 loose rows.</summary>
        public int Variant;
    }

    public struct Placement
    {
        public Slot Slot;
        public Vec2 Position;
        /// <summary>Direction the piece faces, counter-clockwise from +x.</summary>
        public double Angle;
        /// <summary>Picks one of the matching prefabs, 0 to 1.</summary>
        public double Pick;
    }

    public struct FenceRun { public Vec2 A, B; }

    public sealed class Plan
    {
        public readonly List<Placement> Placements = new List<Placement>();
        public readonly List<FenceRun> Fences = new List<FenceRun>();
    }

    public static class LayoutPlanner
    {
        public const int Variants = 3;
        private const double Gate = 4;

        public static Plan Fill(IReadOnlyList<Vec2> outline, IReadOnlyList<Box> obstacles, Theme theme, LayoutOptions options, uint seed)
        {
            var plan = new Plan();
            if (!Geo.IsSimple(outline)) return plan;
            new Filler(outline, obstacles, options, seed, plan).Run(theme);
            if (options.Fence && theme.Fence.Length > 0) AddFence(outline, plan.Fences);
            return plan;
        }

        /// <summary>A fence on every side, with a gate in the middle of the longest one.</summary>
        private static void AddFence(IReadOnlyList<Vec2> outline, List<FenceRun> runs)
        {
            int longest = 0;
            for (int i = 1; i < outline.Count; i++)
                if (Side(outline, i).Length > Side(outline, longest).Length + 1e-9) longest = i;
            for (int i = 0; i < outline.Count; i++)
            {
                Vec2 a = outline[i], b = outline[(i + 1) % outline.Count], side = b - a;
                if (i == longest && side.Length > 2 * Gate)
                {
                    var half = side.Normalized * ((side.Length - Gate) / 2);
                    runs.Add(new FenceRun { A = a, B = a + half });
                    runs.Add(new FenceRun { A = b - half, B = b });
                }
                else if (side.Length > 0.5) runs.Add(new FenceRun { A = a, B = b });
            }
        }

        private static Vec2 Side(IReadOnlyList<Vec2> p, int i) => p[(i + 1) % p.Count] - p[i];

        private sealed class Filler
        {
            private readonly IReadOnlyList<Vec2> outline;
            private readonly IReadOnlyList<Box> obstacles;
            private readonly LayoutOptions options;
            private readonly Rng rng;
            private readonly Plan plan;
            private readonly double area, density;

            public Filler(IReadOnlyList<Vec2> outline, IReadOnlyList<Box> obstacles, LayoutOptions options, uint seed, Plan plan)
            {
                this.outline = outline;
                this.obstacles = obstacles;
                this.options = options;
                this.plan = plan;
                rng = new Rng(seed + (uint)options.Variant * 7919u);
                area = Geo.Area(outline);
                density = Math.Max(0.05, options.Density);
            }

            public void Run(Theme theme)
            {
                foreach (Pattern pattern in new[] { Pattern.Centre, Pattern.Rows, Pattern.Edge, Pattern.Scatter })
                    foreach (var slot in theme.Slots)
                    {
                        if (slot.Pattern != pattern) continue;
                        if (pattern == Pattern.Centre) TryAdd(slot, Geo.Middle(outline), MainAngle);
                        else if (pattern == Pattern.Rows) Rows(slot);
                        else if (pattern == Pattern.Edge) Edge(slot);
                        else Scatter(slot);
                    }
            }

            private double MainAngle => Geo.MainAngle(outline) + (options.Variant == 1 ? Math.PI / 2 : 0);
            private double Crooked(double most) => rng.Range(-most, most) * (1 - options.Upkeep);

            private void Rows(Slot slot)
            {
                double step = Math.Max(slot.Size, slot.Amount / Math.Sqrt(density)) * (options.Variant == 2 ? 1.3 : 1);
                double angle = MainAngle;
                var middle = Geo.Middle(outline);
                Geo.Bounds(outline, out var min, out var max);
                int reach = (int)Math.Min(500, Math.Ceiling((max - min).Length / step));
                for (int row = -reach; row <= reach; row++)
                    for (int column = -reach; column <= reach; column++)
                    {
                        if (Full) return;
                        // Half a step off the middle, so that rows go around a centre piece evenly.
                        var offset = new Vec2((column + 0.5) * step + Crooked(slot.Size / 2), (row + 0.5) * step + Crooked(slot.Size / 2));
                        TryAdd(slot, middle + offset.Rotate(angle), angle + Math.PI / 2 + Crooked(0.5));
                    }
            }

            private void Edge(Slot slot)
            {
                double step = Math.Max(slot.Size, slot.Amount / density), inset = slot.Size / 2 + 0.6;
                for (int i = 0; i < outline.Count; i++)
                {
                    Vec2 a = outline[i], side = Side(outline, i);
                    int count = (int)(side.Length / step);
                    if (count == 0 && side.Length > slot.Size + 2 * inset) count = 1;
                    var inwards = side.Normalized.Left;
                    if (!Geo.Contains(outline, a + side * 0.5 + inwards * 0.05)) inwards = inwards * -1;
                    for (int k = 0; k < count && !Full; k++)
                        TryAdd(slot, a + side * ((k + 0.5) / count) + inwards * inset, Math.Atan2(inwards.Z, inwards.X) + Crooked(0.4));
                }
            }

            private void Scatter(Slot slot)
            {
                double wanted = area / 100 * slot.Amount * density * (slot.Wild ? 1.5 - options.Upkeep : 1);
                int count = (int)Math.Min(options.MaxObjects, Math.Floor(wanted + rng.Next()));
                Geo.Bounds(outline, out var min, out var max);
                for (int tries = count * 12; tries > 0 && count > 0 && !Full; tries--)
                    if (TryAdd(slot, new Vec2(rng.Range(min.X, max.X), rng.Range(min.Z, max.Z)), rng.Range(0, 2 * Math.PI))) count--;
            }

            private bool Full => plan.Placements.Count >= options.MaxObjects;

            // shortcut: checks against all pieces placed so far, fine up to the option's limit of 1000 objects
            private bool TryAdd(Slot slot, Vec2 position, double angle)
            {
                double radius = slot.Size / 2;
                if (Full || !Geo.Contains(outline, position) || Geo.BoundaryDistance(outline, position) < radius) return false;
                foreach (var box in obstacles)
                    if (box.Distance(position) < radius) return false;
                foreach (var other in plan.Placements)
                    if ((other.Position - position).Length < radius + other.Slot.Size / 2) return false;
                plan.Placements.Add(new Placement { Slot = slot, Position = position, Angle = angle, Pick = rng.Next() });
                return true;
            }
        }
    }
}
