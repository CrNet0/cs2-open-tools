using Colossal.IO.AssetDatabase;
using Game.Input;
using Game.Modding;
using Game.Settings;
using OpenTools.Kit;

namespace RampWorks
{
    [FileLocation(nameof(RampWorks))]
    [SettingsUIKeyboardAction(Mod.MainAction, ActionType.Button, usages: new[] { "InGame" })]
    public sealed class Setting : ModSetting
    {
        public Setting(IMod mod) : base(mod) => SetDefaults();

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUIKeyboardBinding(BindingKeyboard.I, Mod.MainAction, ctrl: true)]
        [Text("Open the tool", "Uses the road, path or track you had selected last.")]
        public ProxyBinding Hotkey { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 1, max = 100, step = 1, unit = "percentage")]
        [Text("Steepest grade", "The tool warns above this. It still builds.")]
        public int MaxGrade { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 1, max = 10, step = 1)]
        [Text("Height step (m)", "For Page Up and Page Down.")]
        public int HeightStep { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 90, max = 360, step = 15)]
        [Text("Loop angle", "How far a loop ramp turns, in degrees.")]
        public int LoopAngle { get; set; }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [Text("Snap to roads", "Start and end on existing roads and leave along their direction.")]
        public bool Snap { get; set; }

        public override void SetDefaults()
        {
            MaxGrade = 10;
            HeightStep = 5;
            LoopAngle = 270;
            Snap = true;
        }
    }
}
