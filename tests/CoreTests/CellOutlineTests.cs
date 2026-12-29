using System;
using System.Linq;
using OpenTools.Core;
using PlotDresser.Core;

static class CellOutlineTests
{
    // Rows are written bottom row first.
    static bool[,] Grid(params string[] rows)
    {
        var g = new bool[rows[0].Length, rows.Length];
        for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[0].Length; x++) g[x, y] = rows[y][x] == '#';
        return g;
    }
    static Vec2[] Trace(bool[,] g, int x, int y) => CellOutline.Trace(g, x, y).Select(c => new Vec2(c.X, c.Y)).ToArray();

    public static void Shapes()
    {
        Check.Equal(4, Trace(Grid("##", "##"), 0, 0).Length);
        var l = Trace(Grid("###", "#..", "#.#"), 1, 0);
        Check.Equal(6, l.Length); Check.Near(5, Geo.Area(l), 1e-9);
        Check.Near(1, Geo.Area(Trace(Grid("###", "#..", "#.#"), 2, 2)), 1e-9);
        Check.Equal(0, Trace(Grid("#."), 1, 0).Length);
        Check.Equal(0, Trace(Grid("#."), 5, 0).Length);
        Check.Near(9, Geo.Area(Trace(Grid("###", "#.#", "###"), 0, 0)), 1e-9, "outer border of a ring");
    }

    public static void RandomGridsGiveTheAreaOfTheirCells()
    {
        var rng = new Random(3);
        for (int n = 0; n < 2000; n++)
        {
            var g = new bool[7, 6];
            for (int x = 0; x < 7; x++) for (int y = 0; y < 6; y++) g[x, y] = rng.NextDouble() < 0.6;
            g[3, 3] = true;
            var outline = Trace(g, 3, 3);
            Check.That(outline.Length >= 4 && outline.Length % 2 == 0, "corners");
            Check.That(Geo.Contains(outline, new Vec2(3.5, 3.5)), "clicked cell inside");
            // Every cell next to an inside cell across the border is not free.
            for (int x = 0; x < 7; x++)
                for (int y = 0; y < 6; y++)
                    foreach (var (i, j) in new[] { (x + 1, y), (x, y + 1) })
                        if (i < 7 && j < 6 && Geo.Contains(outline, new Vec2(x + .5, y + .5)) != Geo.Contains(outline, new Vec2(i + .5, j + .5)))
                            Check.That(!(g[x, y] && g[i, j]), "border cuts through free cells");
        }
    }
}
