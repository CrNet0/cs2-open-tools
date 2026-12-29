using Game;
using OpenTools.Kit;
using Unity.Entities;

namespace PlotDresser
{
    public sealed class Mod : OpenToolMod<Setting>
    {
        protected override Setting NewSettings() => new Setting(this);

        protected override void AddSystems(UpdateSystem updateSystem)
        {
            updateSystem.UpdateAt<PlotDresserTool>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<CursorTip>(SystemUpdatePhase.UITooltip);
            updateSystem.UpdateAt<UndoLog>(SystemUpdatePhase.ModificationEnd);
        }

        protected override void OnHotkey() => World.DefaultGameObjectInjectionWorld?.GetExistingSystemManaged<PlotDresserTool>()?.Toggle();
    }
}
