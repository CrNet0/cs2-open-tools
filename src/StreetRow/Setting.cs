using Colossal.IO.AssetDatabase;
using Game.Input;
using Game.Modding;
using Game.Settings;
using OpenTools.Kit;

namespace StreetRow
{
    public enum BuildingUse { Residential, Mixed, Commercial, Office, Industrial }

    public enum HomeDensity
    {
        [Text("Any")] Any,
        [Text("Low (houses)")] Low,
        [Text("Medium and high")] High,
    }

    [FileLocation(nameof(StreetRow))]
    [SettingsUIKeyboardAction(Mod.MainAction, ActionType.Button, usages: new[] { "InGame" })]
    public sealed class Setting : ModSetting
    {
        public Setting(IMod mod) : base(mod) => SetDefaults();

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUIKeyboardBinding(BindingKeyboard.B, Mod.MainAction, shift: true)]
        [Text("Open the tool")]
        public ProxyBinding Hotkey { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [Text("Buildings", "What to build. Types are never mixed in one build. Shift+T in the tool changes it too.")]
        public BuildingUse Use { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [Text("Residential density", "Only for residential buildings.")]
        public HomeDensity Density { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 1, max = 5, step = 1)]
        [Text("Building level")]
        public int Level { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [Text("One zone type per street side", "On: each row uses buildings of one zone type. Off: types with the same use are mixed.")]
        public bool SingleStyle { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 1, max = 20, step = 1)]
        [Text("Largest height difference (m)", "Lots that rise or fall more than this from front to back stay empty.")]
        public int MaxSlope { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 25, max = 500, step = 25)]
        [Text("Maximum buildings", "Limit for one build.")]
        public int MaxBuildings { get; set; }

        public override void SetDefaults()
        {
            Use = BuildingUse.Residential;
            Density = HomeDensity.Any;
            Level = 1;
            SingleStyle = true;
            MaxSlope = 6;
            MaxBuildings = 200;
        }
    }
}
