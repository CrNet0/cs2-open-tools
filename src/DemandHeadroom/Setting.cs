using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.Settings;
using OpenTools.Kit;

namespace DemandHeadroom
{
    [FileLocation(nameof(DemandHeadroom))]
    public sealed class Setting : ModSetting
    {
        public Setting(IMod mod) : base(mod) => SetDefaults();

        [SettingsUISection(Mod.Tab, Mod.Tab)]
        [SettingsUISlider(min = 100, max = 500, step = 25)]
        [Text("Demand of a full bar", "The game fills a bar at 100 and hides everything above. At 300 a bar is full at three times that demand; 100 is the game's own look. Only the bars change, never the economy.")]
        public int FullScale { get; set; }

        public override void SetDefaults() => FullScale = 300;
    }
}
