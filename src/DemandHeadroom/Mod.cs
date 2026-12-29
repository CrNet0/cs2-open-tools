using Game;

namespace DemandHeadroom
{
    public sealed class Mod : OpenTools.Kit.OpenToolMod<Setting>
    {
        protected override Setting NewSettings() => new Setting(this);
        protected override void AddSystems(UpdateSystem updateSystem) => updateSystem.UpdateAt<DemandHeadroomSystem>(SystemUpdatePhase.UIUpdate);
    }
}
