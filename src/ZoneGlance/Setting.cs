using Colossal.IO.AssetDatabase;
using Game.Input;
using Game.Modding;
using Game.Settings;
using OpenTools.Kit;

namespace ZoneGlance
{
    [FileLocation(nameof(ZoneGlance))]
    [SettingsUIKeyboardAction(Mod.MainAction, ActionType.Button, usages: new[] { "InGame" })]
    public sealed class Setting : ModSetting
    {
        public Setting(IMod mod) : base(mod) { }

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUIKeyboardBinding(BindingKeyboard.Z, Mod.MainAction, shift: true)]
        [Text("Show or hide zoning", "Flips the zoning grid at any time. Your choice stays when you change tools.")]
        public ProxyBinding Hotkey { get; set; }

        [SettingsUIButton]
        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [Text("Let the game decide again", "Stops forcing the zoning grid on or off.")]
        public bool FollowGame { set => Mod.Find()?.FollowGame(); }

        public override void SetDefaults() { }
    }
}
