using Colossal.IO.AssetDatabase;
using Game.Input;
using Game.Modding;
using Game.Settings;
using OpenTools.Kit;

namespace PlotDresser
{
    [FileLocation(nameof(PlotDresser))]
    [SettingsUIKeyboardAction(Mod.MainAction, ActionType.Button, usages: new[] { "InGame" })]
    public sealed class Setting : ModSetting
    {
        public Setting(IMod mod) : base(mod) => SetDefaults();

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUIKeyboardBinding(BindingKeyboard.F, Mod.MainAction, shift: true)]
        [Text("Open the tool")]
        public ProxyBinding Hotkey { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [Text("Zone cells", "On: one click takes the free zone cells under the cursor. Off: click the corners or drag a frame.")]
        public bool UseCells { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 25, max = 300, step = 25, unit = "percentage")]
        [Text("Density", "How many objects are placed.")]
        public int Density { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 0, max = 100, step = 10, unit = "percentage")]
        [Text("Upkeep", "High: neat rows. Low: crooked and overgrown.")]
        public int Upkeep { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 50, max = 1000, step = 50)]
        [Text("Maximum objects", "Limit for one area.")]
        public int MaxObjects { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [Text("Ground surface", "Cover the area with the ground of the theme.")]
        public bool Surface { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [Text("Fence", "Put a fence with one gate around themes that have one.")]
        public bool Fence { get; set; }

        public override void SetDefaults()
        {
            Density = 100;
            Upkeep = 70;
            MaxObjects = 300;
            Surface = true;
            Fence = true;
        }
    }
}
