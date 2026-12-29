using Colossal.IO.AssetDatabase;
using Game.Input;
using Game.Modding;
using Game.Settings;
using OpenTools.Kit;

namespace SlopeWeather
{
    public enum Preset
    {
        Soft, Alpine,
        [Text("Dry mesa")] DryMesa,
        Rolling,
    }

    [FileLocation(nameof(SlopeWeather))]
    [SettingsUIKeyboardAction(Mod.MainAction, ActionType.Button, usages: new[] { "InGame" })]
    public sealed class Setting : ModSetting
    {
        private Preset style;

        public Setting(IMod mod) : base(mod) => SetDefaults();

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUIKeyboardBinding(BindingKeyboard.E, Mod.MainAction, shift: true)]
        [Text("Open the tool")]
        public ProxyBinding Hotkey { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [Text("Style", "Sets the sliders below. You can change them afterwards.")]
        public Preset Style
        {
            get => style;
            set
            {
                if (style == value) return;
                style = value;
                Load(value);
            }
        }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 0, max = 200, step = 5, unit = "percentage")]
        [Text("Erosion depth")]
        public int Depth { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 4, max = 80, step = 2)]
        [Text("Gully width (m)")]
        public int GullySize { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 10, max = 200, step = 10, unit = "percentage")]
        [Text("Detail", "More detail takes longer.")]
        public int Detail { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 0, max = 60, step = 1)]
        [Text("Bumps (m)", "Hills added before the erosion, so that flat land gets a shape too.")]
        public int Noise { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 0, max = 300, step = 10)]
        [Text("Soft edge (m)", "Width of the transition to the untouched terrain.")]
        public int Feather { get; set; }

        public override void SetDefaults()
        {
            style = Preset.Soft;
            Load(style);
            Feather = 60;
        }

        private void Load(Preset preset)
        {
            var values = Core.ErosionPresets.All[(int)preset].Value;
            Depth = (int)(values.Depth * 100 + 0.5f);
            GullySize = (int)values.GullySize;
            Detail = (int)(values.Detail * 100 + 0.5f);
            Noise = (int)values.Noise;
        }
    }
}
