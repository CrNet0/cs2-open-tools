using System.Collections.Generic;
using Game.Economy;
using Game.Prefabs;
using Game.Zones;
using StreetRow.Core;
using Unity.Collections;
using Unity.Entities;

namespace StreetRow
{
    /// <summary>The zoned buildings that match the options. BuildingType.Id is the index into Prefabs.</summary>
    internal sealed class BuildingCatalogue
    {
        public readonly List<Entity> Prefabs = new List<Entity>();
        public readonly List<BuildingType> Types = new List<BuildingType>();

        public void Load(EntityManager entities, EntityQuery buildings, BuildingUse use, HomeDensity density, int level)
        {
            Prefabs.Clear();
            Types.Clear();
            using (var list = buildings.ToEntityArray(Allocator.Temp))
                foreach (var prefab in list)
                {
                    var spawnable = entities.GetComponentData<SpawnableBuildingData>(prefab);
                    if (spawnable.m_Level != level || !Matches(entities, spawnable.m_ZonePrefab, use, density)) continue;
                    var data = entities.GetComponentData<BuildingData>(prefab);
                    bool left = (data.m_Flags & BuildingFlags.LeftAccess) != 0, right = (data.m_Flags & BuildingFlags.RightAccess) != 0;
                    Types.Add(new BuildingType
                    {
                        Id = Prefabs.Count,
                        Width = data.m_LotSize.x,
                        Depth = data.m_LotSize.y,
                        Height = entities.GetComponentData<ObjectGeometryData>(prefab).m_Size.y,
                        Style = spawnable.m_ZonePrefab.Index,
                        Corner = left == right ? CornerSide.None : left ? CornerSide.Start : CornerSide.End,
                    });
                    Prefabs.Add(prefab);
                }
        }

        private static bool Matches(EntityManager entities, Entity zone, BuildingUse use, HomeDensity density)
        {
            if (zone == Entity.Null || !entities.HasComponent<ZoneData>(zone) || !entities.HasComponent<ZonePropertiesData>(zone)) return false;
            if (entities.HasComponent<Locked>(zone) && entities.IsComponentEnabled<Locked>(zone)) return false;
            var data = entities.GetComponentData<ZoneData>(zone);
            var properties = entities.GetComponentData<ZonePropertiesData>(zone);
            bool homes = properties.m_ResidentialProperties > 0f, shops = properties.m_AllowedSold != Resource.NoResource;
            switch (use)
            {
                case BuildingUse.Residential:
                    return data.m_AreaType == AreaType.Residential && homes && !shops
                        && (density == HomeDensity.Any || density == HomeDensity.High == properties.m_ScaleResidentials);
                case BuildingUse.Mixed: return homes && shops;
                case BuildingUse.Commercial: return data.m_AreaType == AreaType.Commercial && !homes;
                case BuildingUse.Office: return data.m_AreaType == AreaType.Industrial && data.IsOffice();
                default: return data.m_AreaType == AreaType.Industrial && !data.IsOffice();
            }
        }
    }
}
