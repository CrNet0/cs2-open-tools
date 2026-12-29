using Game;
using Unity.Entities;

namespace ZoneGlance
{
    public sealed class Mod : OpenTools.Kit.OpenToolMod<Setting>
    {
        protected override Setting NewSettings() => new Setting(this);

        // After the tools have set their own flags, before anything is drawn.
        protected override void AddSystems(UpdateSystem updateSystem) => updateSystem.UpdateAt<ZoneGlanceSystem>(SystemUpdatePhase.PostTool);

        protected override void OnHotkey() => Find()?.Toggle();

        internal static ZoneGlanceSystem Find() => World.DefaultGameObjectInjectionWorld?.GetExistingSystemManaged<ZoneGlanceSystem>();
    }
}
