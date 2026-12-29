using System;
using System.Collections.Generic;
using System.Linq;
using OpenTools.Core;
using PlotDresser.Core;

static class PlotDresserTests
{
    // An L shape, so that the inside test matters.
    static readonly Vec2[] Plot = { new(0, 0), new(60, 0), new(60, 25), new(25, 25), new(25, 50), new(0, 50) };
    static readonly Box[] House = { new(new Vec2(12, 12), 6, 4, 0.4) };

    static Plan Fill(Theme t, LayoutOptions o = null, uint seed = 5) => LayoutPlanner.Fill(Plot, House, t, o ?? new LayoutOptions(), seed);
    static string Text(Plan p) => string.Join(";", p.Placements.Select(x => x.Position + "@" + x.Angle.ToString("0.000")));

    public static void EveryThemeKeepsTheRules()
    {
        Check.Equal(16, Themes.BuiltIn.Count, "themes");
        Check.Equal(16, Themes.BuiltIn.Select(t => t.Name).Distinct().Count(), "names");
        foreach (var theme in Themes.BuiltIn)
            for (int variant = 0; variant < LayoutPlanner.Variants; variant++)
            {
                Check.Equal(null, Themes.Problem(theme), theme.Name);
                var p = Fill(theme, new LayoutOptions { Variant = variant, Upkeep = 0 }).Placements;
                Check.That(p.Count > 0, theme.Name + " is empty");
                for (int i = 0; i < p.Count; i++)
                {
                    double r = p[i].Slot.Size / 2;
                    Check.That(Geo.Contains(Plot, p[i].Position) && Geo.BoundaryDistance(Plot, p[i].Position) >= r, theme.Name + ": over the edge");
                    Check.That(House[0].Distance(p[i].Position) >= r, theme.Name + ": on the house");
                    for (int j = 0; j < i; j++)
                        Check.That((p[i].Position - p[j].Position).Length >= r + p[j].Slot.Size / 2 - 1e-9, theme.Name + ": overlap");
                }
            }
    }

    public static void SeedVariantAndDensity()
    {
        var park = Themes.BuiltIn[0];
        Check.Equal(Text(Fill(park)), Text(Fill(park)), "same seed");
        Check.That(Text(Fill(park)) != Text(Fill(park, seed: 6)), "other seed");
        Check.That(Text(Fill(park)) != Text(Fill(park, new LayoutOptions { Variant = 1 })), "other variant");
        Check.That(Fill(park, new LayoutOptions { Density = 2 }).Placements.Count > Fill(park).Placements.Count, "density");
    }

    public static void ObjectLimit()
    {
        foreach (var theme in Themes.BuiltIn)
            Check.That(Fill(theme, new LayoutOptions { MaxObjects = 7, Density = 3 }).Placements.Count <= 7, theme.Name);
    }

    public static void HugePlotStaysFast()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var plot = new Vec2[] { new(0, 0), new(3000, 0), new(3000, 3000), new(0, 3000) };
        foreach (var theme in Themes.BuiltIn)
            LayoutPlanner.Fill(plot, House, theme, new LayoutOptions { MaxObjects = 1000 }, 1);
        Check.That(watch.ElapsedMilliseconds < 5000, "took " + watch.ElapsedMilliseconds + " ms");
    }

    public static void FenceHasOneGate()
    {
        var yard = Themes.BuiltIn.First(t => t.Name == "Backyard");
        double perimeter = 220;
        Check.Near(perimeter - 4, Fill(yard).Fences.Sum(f => (f.B - f.A).Length), 1e-6);
        Check.Equal(0, Fill(yard, new LayoutOptions { Fence = false }).Fences.Count);
    }

    public static void BadInputGivesNothing()
    {
        var park = Themes.BuiltIn[0];
        var bowTie = new Vec2[] { new(0, 0), new(10, 10), new(12, 0), new(0, 11) };
        Check.Equal(0, LayoutPlanner.Fill(bowTie, House, park, new LayoutOptions(), 1).Placements.Count);
        var tiny = new Vec2[] { new(0, 0), new(5, 0), new(5, 5), new(0, 5) };
        Check.That(LayoutPlanner.Fill(tiny, new Box[0], park, new LayoutOptions(), 1).Placements.All(p => p.Slot.Size <= 5), "tiny plot");
    }

    public static void CustomThemes()
    {
        var t = ThemeFile.Parse("{\"Name\":\"Mine\",\"Surface\":[\"Grass\"],\"Slots\":[{\"Role\":\"Tree\",\"Pattern\":\"Rows\",\"Size\":4,\"Amount\":8}]}", out var problem);
        Check.That(t != null && problem == null && t.Slots[0].Role == Role.Tree && t.Slots[0].Pattern == Pattern.Rows, "good file");
        foreach (var bad in new[] { "", "{", "{\"Name\":\"x\"}", "{\"Slots\":[{}]}", "{\"Name\":\"x\",\"Slots\":[{\"Size\":0}]}", "{\"Name\":\"x\",\"Slots\":[null]}" })
            Check.That(ThemeFile.Parse(bad, out problem) == null && problem != null, "bad file: " + bad);
    }
}
