using Game;
using OpenTools.Kit;
using Unity.Entities;

namespace RampWorks
{
    public sealed class Mod : OpenToolMod<Setting>
    {
        protected override Setting NewSettings() => new Setting(this);

        protected override void AddSystems(UpdateSystem updateSystem)
        {
            updateSystem.UpdateAt<RampWorksTool>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<CursorTip>(SystemUpdatePhase.UITooltip);
            updateSystem.UpdateAt<UndoLog>(SystemUpdatePhase.ModificationEnd);
        }

        protected override void OnHotkey() => World.DefaultGameObjectInjectionWorld?.GetExistingSystemManaged<RampWorksTool>()?.Toggle();
    }
}
