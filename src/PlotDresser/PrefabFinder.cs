using System;
using System.Collections.Generic;
using System.Linq;
using Game.Areas;
using Game.Prefabs;
using PlotDresser.Core;
using Unity.Collections;
using Unity.Entities;

namespace PlotDresser
{
    /// <summary>Finds base-game prefabs for the words of a theme. Everything is looked up once for each loaded game.</summary>
    internal sealed class PrefabFinder
    {
        private struct Item { public Entity Entity; public string Name; public float Size; }

        private readonly EntityManager entities;
        private readonly PrefabSystem prefabs;
        private readonly EntityQuery all;
        private readonly Dictionary<object, List<Entity>> found = new Dictionary<object, List<Entity>>();
        private readonly List<Item> props = new List<Item>(), trees = new List<Item>(), bushes = new List<Item>(),
            surfaces = new List<Item>(), fences = new List<Item>();

        public PrefabFinder(EntityManager entities, PrefabSystem prefabs, EntityQuery all)
        {
            this.entities = entities;
            this.prefabs = prefabs;
            this.all = all;
        }

        public void Clear()
        {
            found.Clear();
            foreach (var list in new[] { props, trees, bushes, surfaces, fences }) list.Clear();
        }

        public List<Entity> For(Slot slot)
        {
            Scan();
            if (found.TryGetValue(slot, out var result)) return result;
            var pool = slot.Role == Role.Tree ? trees : slot.Role == Role.Bush ? bushes : props;
            // A piece much larger than its slot would reach into its neighbours. Crowns of trees may.
            var fitting = pool.Where(i => slot.Role != Role.Prop || i.Size <= slot.Size * 1.5f).ToList();
            return found[slot] = Match(fitting, slot.Words, slot.Words.Length == 0, slot.Role.ToString());
        }

        /// <summary>First match of the surface or fence words, or Null.</summary>
        public Entity Surface(Theme theme) => First(theme, theme.Surface, surfaces, "surface");
        public Entity Fence(Theme theme) => First(theme, theme.Fence, fences, "fence");

        private Entity First(Theme theme, string[] words, List<Item> pool, string what)
        {
            Scan();
            if (words.Length == 0) return Entity.Null;
            var key = (theme, what);
            if (!found.TryGetValue(key, out var list))
            {
                list = new List<Entity>();
                foreach (var word in words) list.AddRange(Match(pool, new[] { word }, false, null));
                if (list.Count == 0) Mod.Log.Info("No " + what + " in this game for " + string.Join(", ", words));
                found[key] = list;
            }
            return list.Count > 0 ? list[0] : Entity.Null;
        }

        private static List<Entity> Match(List<Item> pool, string[] words, bool any, string role)
        {
            var list = pool.Where(i => any || words.Any(w => i.Name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)).Select(i => i.Entity).ToList();
            if (list.Count == 0 && role != null) Mod.Log.Info("No " + role + " in this game for " + string.Join(", ", words) + ": left out");
            return list;
        }

        private static readonly string[] Unwanted = { "placeholder", "random", "source", "effect", "stump", "dead", "invisible" };

        private void Scan()
        {
            if (trees.Count > 0) return;
            using (var list = all.ToEntityArray(Allocator.Temp))
                foreach (var e in list)
                {
                    if (!prefabs.TryGetPrefab(e, out PrefabBase prefab) || prefab == null || !prefab.isBuiltin) continue;
                    var item = new Item { Entity = e, Name = prefab.name };
                    if (Unwanted.Any(w => item.Name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                    if (entities.HasComponent<AreaGeometryData>(e))
                    {
                        if (entities.GetComponentData<AreaGeometryData>(e).m_Type == AreaType.Surface) surfaces.Add(item);
                    }
                    else if (entities.HasComponent<NetData>(e))
                    {
                        if (entities.HasComponent<FenceData>(e) || entities.HasComponent<NetFenceData>(e)) fences.Add(item);
                    }
                    else if (prefab is StaticObjectPrefab && !(prefab is BuildingPrefab) && entities.HasComponent<ObjectGeometryData>(e)
                        && !entities.HasBuffer<PlaceholderObjectElement>(e))
                    {
                        var size = entities.GetComponentData<ObjectGeometryData>(e).m_Size;
                        item.Size = Math.Max(size.x, size.z);
                        (entities.HasComponent<TreeData>(e) ? trees : entities.HasComponent<PlantData>(e) ? bushes : props).Add(item);
                    }
                }
            foreach (var list in new[] { props, trees, bushes, surfaces, fences })
                list.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name)); // same seed, same choice in every session
            Mod.Log.Info($"Found {props.Count} props, {trees.Count} trees, {bushes.Count} bushes, {surfaces.Count} surfaces, {fences.Count} fences");
        }
    }
}
