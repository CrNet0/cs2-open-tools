using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Colossal.Collections;
using Colossal.Mathematics;
using Colossal.PSI.Environment;
using Colossal.Serialization.Entities;
using Game;
using Game.Areas;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.Tools;
using Game.Zones;
using OpenTools.Core;
using OpenTools.Kit;
using PlotDresser.Core;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.InputSystem;

namespace PlotDresser
{
    public sealed partial class PlotDresserTool : OutlineTool
    {
        private readonly List<Theme> themes = new List<Theme>();
        private readonly HashSet<Entity> used = new HashSet<Entity>();
        private PrefabFinder finder;
        private global::Game.Objects.SearchSystem objects;
        private global::Game.Net.SearchSystem nets;
        private global::Game.Zones.SearchSystem zones;
        private List<FenceRun> fences = new List<FenceRun>();
        private int theme, variant, count;
        private uint seed = 1;

        public override string toolID => "PlotDresser";
        protected override global::Game.Settings.Setting Options => Mod.Settings;

        protected override void OnCreate()
        {
            base.OnCreate();
            objects = World.GetOrCreateSystemManaged<global::Game.Objects.SearchSystem>();
            nets = World.GetOrCreateSystemManaged<global::Game.Net.SearchSystem>();
            zones = World.GetOrCreateSystemManaged<global::Game.Zones.SearchSystem>();
            finder = new PrefabFinder(EntityManager, m_PrefabSystem, GetEntityQuery(ComponentType.ReadOnly<PrefabData>()));
            themes.AddRange(Themes.BuiltIn);
            LoadCustomThemes();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            finder.Clear();
        }

        private void LoadCustomThemes()
        {
            var folder = Path.Combine(EnvPath.kUserDataPath, "ModsData", nameof(PlotDresser));
            if (!Directory.Exists(folder)) return;
            foreach (var file in Directory.GetFiles(folder, "*.json").OrderBy(f => f, StringComparer.Ordinal))
            {
                Theme custom = null;
                string problem;
                try { custom = ThemeFile.Parse(File.ReadAllText(file), out problem); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { problem = e.Message; }
                if (custom != null) themes.Add(custom);
                else Mod.Log.Warn("Custom theme " + Path.GetFileName(file) + " was skipped: " + problem);
            }
        }

        protected override void ReadInput()
        {
            if (KeyPressed(Key.T, shift: true)) { theme = (theme + 1) % themes.Count; Changed(); }
            if (KeyPressed(Key.V, shift: true)) { variant = (variant + 1) % LayoutPlanner.Variants; Changed(); }
            if (KeyPressed(Key.R, shift: true)) { seed++; Changed(); }
            if (!Mod.Settings.UseCells) ReadOutline();
            else if (LeftPressed)
            {
                SetOutline(CellsAt(Cursor));
                if (Outline.Count == 0) Notice = "No free zone cells here";
            }
            else if (RightPressed) ClearOutline();
        }

        protected override string TipText()
        {
            string hint = Mod.Settings.UseCells ? (Outline.Count == 0 ? "Click free zone cells" : null) : OutlineHint();
            return $"{themes[theme].Name}, variant {variant + 1}\n" + (Notice ?? hint ?? (HasPreview
                ? count + " objects. Enter builds, Shift+R rearranges"
                : "Nothing of this theme fits here"));
        }

        protected override bool WritePreview(Definitions output)
        {
            used.Clear();
            fences = new List<FenceRun>();
            count = 0;
            var heights = Terrain.GetHeightData(true);
            if (!Closed || !Geo.IsSimple(Outline) || !heights.isCreated) return false;
            var current = themes[theme];
            var options = Mod.Settings;
            var plan = LayoutPlanner.Fill(Outline, Obstacles(), current, new LayoutOptions
            {
                Density = options.Density / 100.0,
                Upkeep = options.Upkeep / 100.0,
                MaxObjects = options.MaxObjects,
                Fence = options.Fence,
                Variant = variant,
            }, seed);
            float3 Ground(Vec2 p) => new float3((float)p.X, GroundHeight(ref heights, p), (float)p.Z);

            foreach (var piece in plan.Placements)
            {
                var choices = finder.For(piece.Slot);
                if (choices.Count == 0) continue;
                var prefab = choices[(int)(piece.Pick * choices.Count)];
                // The plan's angle is counter-clockwise from +x; the game turns clockwise from +z.
                var rotation = quaternion.RotateY((float)(Math.PI / 2 - piece.Angle));
                output.Object(prefab, Ground(piece.Position), rotation, (int)(piece.Pick * int.MaxValue));
                used.Add(prefab);
                count++;
            }
            var surface = options.Surface ? finder.Surface(current) : Entity.Null;
            if (surface != Entity.Null)
            {
                output.Area(surface, Outline.Select(Ground).ToList(), (int)seed);
                used.Add(surface);
            }
            var fence = plan.Fences.Count > 0 ? finder.Fence(current) : Entity.Null;
            if (fence != Entity.Null)
            {
                foreach (var run in plan.Fences)
                    output.Net(fence, NetUtils.StraightCurve(Ground(run.A), Ground(run.B)), default, default, (int)seed);
                used.Add(fence);
                fences = plan.Fences;
            }
            return used.Count > 0;
        }

        protected override bool IsMine(Entity e)
        {
            if (!EntityManager.HasComponent<PrefabRef>(e) || !used.Contains(EntityManager.GetComponentData<PrefabRef>(e).m_Prefab)) return false;
            if (!EntityManager.HasComponent<Curve>(e)) return true;
            // An older fence that was split by the new one is made anew too, but does not lie on the new line.
            var middle = Flat(MathUtils.Position(EntityManager.GetComponentData<Curve>(e).m_Bezier, 0.5f));
            return fences.Any(f => Geo.SegmentDistance(f.A, f.B, middle) < 0.5);
        }

        protected override Action Built()
        {
            ClearOutline();
            Notice = count + " objects built. Ctrl+Z removes them";
            return null;
        }

        private struct Found { public NativeList<Entity> List; public Bounds2 Area; }

        private struct ObjectIterator : INativeQuadTreeIterator<Entity, QuadTreeBoundsXZ>
        {
            public Found Result;
            public bool Intersect(QuadTreeBoundsXZ bounds) => MathUtils.Intersect(bounds.m_Bounds.xz, Result.Area);
            public void Iterate(QuadTreeBoundsXZ bounds, Entity e) { if (Intersect(bounds)) Result.List.Add(e); }
        }

        private struct ZoneIterator : INativeQuadTreeIterator<Entity, Bounds2>
        {
            public Found Result;
            public bool Intersect(Bounds2 bounds) => MathUtils.Intersect(bounds, Result.Area);
            public void Iterate(Bounds2 bounds, Entity e) { if (Intersect(bounds)) Result.List.Add(e); }
        }

        /// <summary>Buildings, props and roads that touch the bounds of the outline.</summary>
        private List<Box> Obstacles()
        {
            var boxes = new List<Box>();
            Geo.Bounds(Outline, out var min, out var max);
            var area = new Bounds2(new float2((float)min.X, (float)min.Z) - 2f, new float2((float)max.X, (float)max.Z) + 2f);
            using (var list = new NativeList<Entity>(64, Allocator.Temp))
            {
                var iterator = new ObjectIterator { Result = new Found { List = list, Area = area } };
                var tree = objects.GetStaticSearchTree(true, out var deps);
                deps.Complete();
                tree.Iterate(ref iterator);
                foreach (var e in list.AsArray())
                {
                    if (Ignored(e) || !EntityManager.HasComponent<Transform>(e)) continue;
                    var prefab = EntityManager.GetComponentData<PrefabRef>(e).m_Prefab;
                    if (!EntityManager.HasComponent<ObjectGeometryData>(prefab)) continue;
                    var bounds = EntityManager.GetComponentData<ObjectGeometryData>(prefab).m_Bounds;
                    var half = (bounds.max.xz - bounds.min.xz) * 0.5f;
                    if (EntityManager.HasComponent<BuildingData>(prefab)) half = math.max(half, (float2)EntityManager.GetComponentData<BuildingData>(prefab).m_LotSize * 4f);
                    var t = EntityManager.GetComponentData<Transform>(e);
                    var right = math.mul(t.m_Rotation, new float3(1f, 0f, 0f));
                    var centre = t.m_Position + math.mul(t.m_Rotation, (bounds.min + bounds.max) * 0.5f);
                    boxes.Add(new Box(Flat(centre), half.x, half.y, Math.Atan2(right.z, right.x)));
                }
            }
            using (var list = new NativeList<Entity>(64, Allocator.Temp))
            {
                var iterator = new ObjectIterator { Result = new Found { List = list, Area = area } };
                var tree = nets.GetNetSearchTree(true, out var deps);
                deps.Complete();
                tree.Iterate(ref iterator);
                foreach (var e in list.AsArray())
                {
                    if (Ignored(e) || !EntityManager.HasComponent<Curve>(e)) continue;
                    var prefab = EntityManager.GetComponentData<PrefabRef>(e).m_Prefab;
                    if (!EntityManager.HasComponent<NetGeometryData>(prefab)) continue;
                    if (EntityManager.HasComponent<global::Game.Net.Elevation>(e) && math.any(math.abs(EntityManager.GetComponentData<global::Game.Net.Elevation>(e).m_Elevation) > 5f))
                        continue; // bridge above or tunnel below
                    double half = EntityManager.GetComponentData<NetGeometryData>(prefab).m_DefaultWidth / 2;
                    var curve = EntityManager.GetComponentData<Curve>(e).m_Bezier;
                    const int Pieces = 8;
                    for (int i = 0; i < Pieces; i++)
                    {
                        Vec2 a = Flat(MathUtils.Position(curve, i / (float)Pieces)), b = Flat(MathUtils.Position(curve, (i + 1) / (float)Pieces));
                        boxes.Add(new Box((a + b) * 0.5, (b - a).Length / 2, half, Math.Atan2(b.Z - a.Z, b.X - a.X)));
                    }
                }
            }
            return boxes;
        }

        /// <summary>The tool's own preview and things that are going away.</summary>
        private bool Ignored(Entity e)
            => EntityManager.HasComponent<Temp>(e) || EntityManager.HasComponent<Deleted>(e) || !EntityManager.HasComponent<PrefabRef>(e);

        private IEnumerable<Vec2> CellsAt(float3 position)
        {
            using (var list = new NativeList<Entity>(8, Allocator.Temp))
            {
                var iterator = new ZoneIterator { Result = new Found { List = list, Area = new Bounds2(position.xz, position.xz) } };
                var tree = zones.GetSearchTree(true, out var deps);
                deps.Complete();
                tree.Iterate(ref iterator);
                foreach (var e in list.AsArray())
                {
                    if (!EntityManager.HasComponent<Block>(e) || !EntityManager.HasBuffer<Cell>(e)) continue;
                    var block = EntityManager.GetComponentData<Block>(e);
                    var cells = EntityManager.GetBuffer<Cell>(e, true);
                    var free = new bool[block.m_Size.x, block.m_Size.y];
                    for (int x = 0; x < block.m_Size.x; x++)
                        for (int y = 0; y < block.m_Size.y; y++)
                        {
                            var state = cells[y * block.m_Size.x + x].m_State;
                            free[x, y] = (state & CellFlags.Visible) != 0 && (state & (CellFlags.Blocked | CellFlags.Occupied)) == 0;
                        }
                    var hit = ZoneUtils.GetCellIndex(block, position.xz);
                    var corners = CellOutline.Trace(free, hit.x, hit.y);
                    if (corners.Count == 0) continue;
                    // Cell (0,0) and its neighbours give the grid's origin and axes, whatever way the block faces.
                    var origin = ZoneUtils.GetCellPosition(block, new int2(0, 0)).xz;
                    var ax = ZoneUtils.GetCellPosition(block, new int2(1, 0)).xz - origin;
                    var ay = ZoneUtils.GetCellPosition(block, new int2(0, 1)).xz - origin;
                    return corners.Select(c =>
                    {
                        var p = origin + ax * (c.X - 0.5f) + ay * (c.Y - 0.5f);
                        return new Vec2(p.x, p.y);
                    }).ToList();
                }
            }
            return new Vec2[0];
        }
    }
}
