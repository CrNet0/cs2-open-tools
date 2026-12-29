using System;
using System.Collections.Generic;
using System.Linq;
using StreetRow.Core;

static class StreetRowTests
{
    static Row Of(params int[] depths) => new Row { Depths = depths };
    static Row Flat(int width, int depth = 6) => Of(Enumerable.Repeat(depth, width).ToArray());
    static BuildingType B(int id, int width, int depth = 4, double height = 10, int style = 0, CornerSide corner = CornerSide.None)
        => new BuildingType { Id = id, Width = width, Depth = depth, Height = height, Style = style, Corner = corner };
    static int Used(List<Lot> lots) => lots.Sum(l => l.Width);

    public static void LeavesNoGapWhenItCan()
    {
        for (uint seed = 0; seed < 50; seed++)
            Check.Equal(7, Used(RowPacker.Fill(Flat(7), new[] { B(1, 2), B(2, 3) }, false, seed)));
        Check.Equal(4, Used(RowPacker.Fill(Flat(6), new[] { B(1, 4) }, false, 1)));
        Check.Equal(0, RowPacker.Fill(Flat(6), new BuildingType[0], true, 1).Count);
        Check.Equal(0, RowPacker.Fill(Of(), new[] { B(1, 2) }, true, 1).Count);
    }

    public static void RespectsDepthAndHoles()
    {
        var types = new[] { B(1, 2, 6), B(2, 2, 3), B(3, 1, 2) };
        var row = Of(6, 6, 3, 3, 0, 2, 6, 6);
        for (uint seed = 0; seed < 50; seed++)
        {
            var lots = RowPacker.Fill(row, types, false, seed);
            Check.Equal(7, Used(lots));
            int end = 0;
            foreach (var l in lots)
            {
                Check.That(l.Start >= end, "overlap");
                end = l.Start + l.Width;
                for (int i = l.Start; i < end; i++) Check.That(row.Depths[i] >= l.Depth, "too deep");
            }
        }
    }

    public static void TallestOnTheCorner()
    {
        var row = Flat(9);
        row.CornerStart = true;
        for (uint seed = 0; seed < 50; seed++)
            Check.Equal(3, RowPacker.Fill(row, new[] { B(1, 3), B(2, 3, 4, 20), B(3, 3, 4, 50) }, false, seed)[0].Id);
    }

    public static void CornerBuildingsOnlyOnTheirCorner()
    {
        var types = new[] { B(1, 2), B(2, 2, 4, 50, 0, CornerSide.End) };
        var row = Flat(6);
        Check.That(RowPacker.Fill(row, types, false, 1).All(l => l.Id == 1), "no corner in this row");
        row.CornerEnd = true;
        var lots = RowPacker.Fill(row, types, false, 1);
        Check.That(lots[2].Id == 2 && lots.Take(2).All(l => l.Id == 1), "only at the end");
    }

    public static void VariedAndRepeatable()
    {
        var types = new[] { B(1, 2), B(2, 2), B(3, 2) };
        var first = new HashSet<string>();
        for (uint seed = 0; seed < 20; seed++)
        {
            var ids = RowPacker.Fill(Flat(20), types, false, seed).Select(l => l.Id).ToList();
            for (int i = 1; i < ids.Count; i++) Check.That(ids[i] != ids[i - 1], "twins");
            Check.Equal(string.Join(",", ids), string.Join(",", RowPacker.Fill(Flat(20), types, false, seed).Select(l => l.Id)));
            first.Add(string.Join(",", ids));
        }
        Check.That(first.Count > 10, "seeds give different rows");
    }

    public static void SingleStyleKeepsOneStyleWithoutMoreGaps()
    {
        var types = new[] { B(1, 2, style: 1), B(2, 3, style: 1), B(3, 4, style: 2) };
        for (uint seed = 0; seed < 30; seed++)
        {
            var lots = RowPacker.Fill(Flat(7), types, true, seed);
            Check.Equal(7, Used(lots));
            Check.That(lots.All(l => l.Id != 3), "style 2 would leave a gap");
        }
    }
}
