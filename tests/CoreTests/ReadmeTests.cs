using System.IO;
using PlotDresser.Core;

static class ReadmeTests
{
    public static void ThemeExampleIsValid()
    {
        var folder = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (!File.Exists(Path.Combine(folder.FullName, "README.md"))) folder = folder.Parent;
        var text = File.ReadAllText(Path.Combine(folder.FullName, "README.md"));
        int start = text.IndexOf("```json") + 7;
        var theme = ThemeFile.Parse(text.Substring(start, text.IndexOf("```", start) - start), out var problem);
        Check.That(theme != null && theme.Slots.Length == 2 && theme.Slots[0].Role == Role.Tree, problem ?? "parsed");
    }
}
