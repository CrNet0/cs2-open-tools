using Game;

namespace SlopeWeather
{
    /// <summary>Runs right before the game writes a save.</summary>
    public partial class SaveGuard : GameSystemBase
    {
        private SlopeWeatherTool tool;

        protected override void OnCreate()
        {
            base.OnCreate();
            tool = World.GetOrCreateSystemManaged<SlopeWeatherTool>();
        }

        protected override void OnUpdate() => tool.BeforeSave();
    }
}
