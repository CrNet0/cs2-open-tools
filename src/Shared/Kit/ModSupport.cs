using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Colossal;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Input;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;
using UnityEngine.InputSystem;

namespace OpenTools.Kit
{
    /// <summary>English label and description of an option.</summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public sealed class TextAttribute : Attribute
    {
        public readonly string Label, Description;
        public TextAttribute(string label, string description = "") { Label = label; Description = description; }
    }

    /// <summary>Start-up and shutdown shared by all mods: log, options page, texts and one main hotkey.</summary>
    public abstract class OpenToolMod<TSetting> : IMod where TSetting : ModSetting
    {
        public const string MainAction = "MainAction";
        public const string Tab = "Main";
        public static ILog Log { get; private set; }
        public static TSetting Settings { get; private set; }

        private ProxyAction hotkey;
        private readonly string name = typeof(TSetting).Namespace;

        protected abstract TSetting NewSettings();
        protected abstract void AddSystems(UpdateSystem updateSystem);
        protected virtual void OnHotkey() { }

        public void OnLoad(UpdateSystem updateSystem)
        {
            Log = LogManager.GetLogger(name).SetShowsErrorsInUI(false);
            Settings = NewSettings();
            Settings.RegisterInOptionsUI();
            var texts = new Texts(Settings, name);
            foreach (var locale in GameManager.instance.localizationManager.GetSupportedLocales())
                GameManager.instance.localizationManager.AddSource(locale, texts);
            AssetDatabase.global.LoadSettings(name, Settings, NewSettings());

            AddSystems(updateSystem);
            if (typeof(TSetting).GetCustomAttributes<SettingsUIKeyboardActionAttribute>().Any())
            {
                Settings.RegisterKeyBindings();
                hotkey = Settings.GetAction(MainAction);
                hotkey.shouldBeEnabled = true;
                hotkey.onInteraction += Pressed;
            }
            Log.Info(name + " " + typeof(TSetting).Assembly.GetName().Version.ToString(3) + " loaded");
        }

        public void OnDispose()
        {
            if (hotkey != null) hotkey.onInteraction -= Pressed;
            hotkey = null;
            Settings?.UnregisterInOptionsUI();
        }

        private void Pressed(ProxyAction action, InputActionPhase phase)
        {
            if (phase == InputActionPhase.Performed) OnHotkey();
        }

        private sealed class Texts : IDictionarySource
        {
            private readonly Dictionary<string, string> entries = new Dictionary<string, string>();

            public Texts(TSetting s, string name)
            {
                entries[s.GetSettingsLocaleID()] = name;
                entries[s.GetOptionTabLocaleID(Tab)] = name;
                entries[s.GetBindingMapLocaleID()] = name;
                entries[s.GetBindingKeyLocaleID(MainAction)] = name;
                foreach (var property in typeof(TSetting).GetProperties())
                {
                    if (property.PropertyType.IsEnum)
                        foreach (Enum value in Enum.GetValues(property.PropertyType))
                            entries[s.GetEnumValueLocaleID(value)] = property.PropertyType.GetField(value.ToString())
                                .GetCustomAttribute<TextAttribute>()?.Label ?? value.ToString();
                    var text = property.GetCustomAttribute<TextAttribute>();
                    if (text == null) continue;
                    entries[s.GetOptionLabelLocaleID(property.Name)] = text.Label;
                    entries[s.GetOptionDescLocaleID(property.Name)] = text.Description;
                }
            }

            public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts) => entries;
            public void Unload() { }
        }
    }
}
