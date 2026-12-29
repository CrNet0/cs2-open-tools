using Game;
using OpenTools.Kit;
using Unity.Entities;

namespace SlopeWeather
{
    public sealed class Mod : OpenToolMod<Setting>
    {
        protected override Setting NewSettings() => new Setting(this);

        protected override void AddSystems(UpdateSystem updateSystem)
        {
            updateSystem.UpdateAt<SlopeWeatherTool>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<CursorTip>(SystemUpdatePhase.UITooltip);
            updateSystem.UpdateBefore<SaveGuard, global::Game.Serialization.SerializerSystem>(SystemUpdatePhase.Serialize);
        }

        protected override void OnHotkey() => World.DefaultGameObjectInjectionWorld?.GetExistingSystemManaged<SlopeWeatherTool>()?.Toggle();
    }
}
