using System;
using System.Collections.Generic;
using System.Linq;
using Game.Common;
using Game.Prefabs;
using Game.Tools;
using Game.Zones;
using OpenTools.Core;
using OpenTools.Kit;
using StreetRow.Core;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.InputSystem;

namespace StreetRow
{
    public sealed partial class StreetRowTool : OutlineTool
    {
        private struct CellZone { public Entity Block; public int2 Size; public int Index; public ZoneType Zone, Painted; }

        private readonly BuildingCatalogue catalogue = new BuildingCatalogue();
        private readonly List<CellZone> cells = new List<CellZone>();
        private readonly HashSet<Entity> used = new HashSet<Entity>();
        private EntityQuery buildings, blocks;
        private uint seed = 1;
        private int count;
        private bool limited;

        public override string toolID => "StreetRow";
        protected override global::Game.Settings.Setting Options => Mod.Settings;

        protected override void OnCreate()
        {
            base.OnCreate();
            buildings = GetEntityQuery(ComponentType.ReadOnly<BuildingData>(), ComponentType.ReadOnly<SpawnableBuildingData>(),
                ComponentType.ReadOnly<ObjectGeometryData>(), ComponentType.ReadOnly<PrefabData>(), ComponentType.Exclude<SignatureBuildingData>());
            blocks = GetEntityQuery(ComponentType.ReadOnly<Block>(), ComponentType.ReadOnly<Cell>(),
                ComponentType.Exclude<Temp>(), ComponentType.Exclude<Deleted>());
        }

        protected override void ReadInput()
        {
            if (KeyPressed(Key.N)) { seed++; Changed(); }
            if (KeyPressed(Key.T, shift: true))
            {
                Mod.Settings.Use = (BuildingUse)(((int)Mod.Settings.Use + 1) % 5);
                Changed();
            }
            ReadOutline();
        }

        protected override string TipText() => Mod.Settings.Use + " buildings\n" + (Notice ?? OutlineHint() ?? (
            catalogue.Types.Count == 0 ? "No unlocked building of this type and level"
            : HasPreview ? count + " buildings" + (limited ? " (limit reached)" : "") + ". Enter builds, N gives a new combination"
            : "No free zone cells that fit"));

        protected override bool WritePreview(Definitions output)
        {
            cells.Clear();
            used.Clear();
            count = 0;
            limited = false;
            var heights = Terrain.GetHeightData(true);
            if (!Closed || !Geo.IsSimple(Outline) || !heights.isCreated) return false;
            var options = Mod.Settings;
            catalogue.Load(EntityManager, buildings, options.Use, options.Density, options.Level);
            if (catalogue.Types.Count == 0) return false;

            using (var list = blocks.ToEntityArray(Allocator.Temp))
                foreach (var e in list)
                {
                    var block = EntityManager.GetComponentData<Block>(e);
                    if (!Geo.Contains(Outline, Flat(block.m_Position))) continue;
                    FillBlock(e, block, options, ref heights, output);
                    if (limited) break;
                }
            return count > 0;
        }

        private void FillBlock(Entity entity, Block block, Setting options, ref global::Game.Simulation.TerrainHeightData heights, Definitions output)
        {
            var grid = EntityManager.GetBuffer<Cell>(entity, true);
            int width = block.m_Size.x;
            var depths = new int[width];
            for (int x = 0; x < width; x++)
            {
                if ((grid[x].m_State & CellFlags.Roadside) == 0) continue; // the row must touch the road
                while (depths[x] < block.m_Size.y && IsFree(grid[depths[x] * width + x].m_State)) depths[x]++;
            }
            if (depths.All(d => d == 0)) return;

            const CellFlags side = CellFlags.RoadLeft | CellFlags.RoadRight;
            var row = new Row
            {
                Depths = depths,
                CornerStart = (grid[0].m_State & side) != 0,
                CornerEnd = (grid[width - 1].m_State & side) != 0,
            };
            // Column 0 may be on the left or on the right as seen from the street: the road flag tells.
            bool startIsRight = (grid[0].m_State & CellFlags.RoadRight) != 0 || (grid[width - 1].m_State & CellFlags.RoadLeft) != 0;
            var types = startIsRight ? Mirrored() : catalogue.Types;

            foreach (var lot in RowPacker.Fill(row, types, options.SingleStyle, seed * 31u + (uint)entity.Index))
            {
                if (count >= options.MaxBuildings) { limited = true; return; }
                float2 At(int x, int y) => ZoneUtils.GetCellPosition(block, new int2(x, y)).xz;
                int lastX = lot.Start + lot.Width - 1, lastY = lot.Depth - 1;
                float2 front = (At(lot.Start, 0) + At(lastX, 0)) * 0.5f, back = (At(lot.Start, lastY) + At(lastX, lastY)) * 0.5f;
                // Row 0 lies along the road, so the way from row 1 to row 0 is the way the building faces.
                var forward = math.normalize(block.m_Size.y > 1 ? At(0, 0) - At(0, 1) : block.m_Direction);
                float2 kerb = front + forward * 4f, rear = back - forward * 4f;
                float low = GroundHeight(ref heights, new Vec2(kerb.x, kerb.y)), high = GroundHeight(ref heights, new Vec2(rear.x, rear.y));
                if (math.abs(high - low) > options.MaxSlope) continue;

                var centre = (front + back) * 0.5f;
                var prefab = catalogue.Prefabs[lot.Id];
                output.Building(prefab, new float3(centre.x, low, centre.y),
                    quaternion.LookRotationSafe(new float3(forward.x, 0f, forward.y), math.up()), unchecked((int)(seed * 7919u) + entity.Index * 64 + lot.Start));
                used.Add(prefab);
                count++;

                var zone = EntityManager.GetComponentData<ZoneData>(EntityManager.GetComponentData<SpawnableBuildingData>(prefab).m_ZonePrefab).m_ZoneType;
                for (int x = lot.Start; x <= lastX; x++)
                    for (int y = 0; y <= lastY; y++)
                        cells.Add(new CellZone { Block = entity, Size = block.m_Size, Index = y * width + x, Zone = zone });
            }
        }

        private static bool IsFree(CellFlags state)
            => (state & CellFlags.Visible) != 0 && (state & (CellFlags.Blocked | CellFlags.Occupied)) == 0;

        private List<BuildingType> Mirrored() => catalogue.Types.Select(t => new BuildingType
        {
            Id = t.Id, Width = t.Width, Depth = t.Depth, Height = t.Height, Style = t.Style,
            Corner = t.Corner == CornerSide.Start ? CornerSide.End : t.Corner == CornerSide.End ? CornerSide.Start : CornerSide.None,
        }).ToList();

        protected override bool IsMine(Entity e)
            => EntityManager.HasComponent<PrefabRef>(e) && used.Contains(EntityManager.GetComponentData<PrefabRef>(e).m_Prefab);

        /// <summary>Sets the zone under the new buildings, or the game would condemn them. Undo puts the old zones back.</summary>
        protected override Action Built()
        {
            var before = Paint(cells, false);
            int built = count;
            ClearOutline();
            Notice = built + " buildings built. Ctrl+Z removes them";
            return () => Paint(before, true);
        }

        /// <summary>undo: leaves cells alone that the player has rezoned since.</summary>
        private List<CellZone> Paint(List<CellZone> zones, bool undo)
        {
            var before = new List<CellZone>();
            foreach (var group in zones.GroupBy(c => c.Block))
            {
                if (!EntityManager.Exists(group.Key) || !EntityManager.HasBuffer<Cell>(group.Key)) continue;
                var size = EntityManager.GetComponentData<Block>(group.Key).m_Size;
                if (!size.Equals(group.First().Size)) continue; // the road was changed since: the cells are others now
                var grid = EntityManager.GetBuffer<Cell>(group.Key);
                foreach (var c in group)
                {
                    var cell = grid[c.Index];
                    if (undo && !cell.m_Zone.Equals(c.Painted)) continue;
                    before.Add(new CellZone { Block = c.Block, Size = c.Size, Index = c.Index, Zone = cell.m_Zone, Painted = c.Zone });
                    cell.m_Zone = c.Zone;
                    grid[c.Index] = cell;
                }
                EntityManager.AddComponent<Updated>(group.Key);
            }
            return before;
        }
    }
}
