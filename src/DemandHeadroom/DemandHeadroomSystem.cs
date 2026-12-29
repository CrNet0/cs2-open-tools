using Colossal.UI.Binding;
using DemandHeadroom.Core;
using Game;
using Game.Simulation;
using Game.UI;
using Unity.Collections;
using Unity.Jobs;

namespace DemandHeadroom
{
    /// <summary>Publishes the six demand levels on the wider scale for the UI module.</summary>
    public partial class DemandHeadroomSystem : UISystemBase
    {
        private const int Interval = 16; // frames; the demand systems themselves run less often

        private ResidentialDemandSystem residential;
        private CommercialDemandSystem commercial;
        private IndustrialDemandSystem industrial;
        private ValueBinding<float[]> levels;
        private int frame;

        public override GameMode gameMode => GameMode.Game;

        protected override void OnCreate()
        {
            base.OnCreate();
            residential = World.GetOrCreateSystemManaged<ResidentialDemandSystem>();
            commercial = World.GetOrCreateSystemManaged<CommercialDemandSystem>();
            industrial = World.GetOrCreateSystemManaged<IndustrialDemandSystem>();
            AddBinding(levels = new ValueBinding<float[]>("demandHeadroom", "levels", new float[0], new ArrayWriter<float>()));
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();
            if (frame++ % Interval != 0) return;
            var homes = residential.buildingDemand;
            // Always a new array: the binding compares by reference.
            levels.Update(new[]
            {
                Bar(homes.x, residential.GetLowDensityDemandFactors(out var d0), d0),
                Bar(homes.y, residential.GetMediumDensityDemandFactors(out var d1), d1),
                Bar(homes.z, residential.GetHighDensityDemandFactors(out var d2), d2),
                Bar(commercial.buildingDemand, commercial.GetDemandFactors(out var d3), d3),
                Bar(industrial.industrialBuildingDemand, industrial.GetIndustrialDemandFactors(out var d4), d4),
                Bar(industrial.officeBuildingDemand, industrial.GetOfficeDemandFactors(out var d5), d5),
            });
        }

        private static float Bar(int demand, NativeArray<int> factors, JobHandle deps)
        {
            deps.Complete();
            int sum = 0;
            for (int i = 0; i < factors.Length; i++) sum += factors[i];
            return DemandScale.Bar(DemandScale.Level(demand, sum), Mod.Settings.FullScale);
        }
    }
}
