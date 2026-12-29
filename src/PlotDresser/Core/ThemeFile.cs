using System;
using Newtonsoft.Json;

namespace PlotDresser.Core
{
    public static class ThemeFile
    {
        /// <summary>Reads one custom theme; returns null and the reason when the file is not usable.</summary>
        public static Theme Parse(string json, out string problem)
        {
            Theme theme;
            try { theme = JsonConvert.DeserializeObject<Theme>(json); }
            catch (JsonException e) { problem = e.Message; return null; }
            problem = Themes.Problem(theme);
            return problem == null ? theme : null;
        }
    }
}
