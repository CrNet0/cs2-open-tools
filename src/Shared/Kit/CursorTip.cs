using Game.UI.Localization;
using Game.UI.Tooltip;

namespace OpenTools.Kit
{
    /// <summary>One text next to the cursor while a tool of this mod is active.</summary>
    public partial class CursorTip : TooltipSystemBase
    {
        private StringTooltip tooltip;

        public string Text { get; set; }

        protected override void OnCreate()
        {
            base.OnCreate();
            tooltip = new StringTooltip { path = typeof(CursorTip).Assembly.GetName().Name + ".tip" };
        }

        protected override void OnUpdate()
        {
            if (string.IsNullOrEmpty(Text)) return;
            tooltip.value = LocalizedString.Value(Text);
            AddMouseTooltip(tooltip);
        }
    }
}
