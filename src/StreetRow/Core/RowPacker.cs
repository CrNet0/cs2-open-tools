using System;
using System.Collections.Generic;
using System.Linq;
using OpenTools.Core;

namespace StreetRow.Core
{
    /// <summary>Which end of the row a building needs a side street on.</summary>
    public enum CornerSide { None, Start, End }

    public sealed class BuildingType
    {
        public int Id, Width, Depth, Style;
        public double Height;
        public CornerSide Corner;
    }

    /// <summary>A run of zone cells along a street. Depths holds the free cells behind each front cell.</summary>
    public sealed class Row
    {
        public int[] Depths;
        public bool CornerStart, CornerEnd;
    }

    public struct Lot
    {
        public int Id, Start, Width, Depth;
    }

    public static class RowPacker
    {
        /// <summary>Fills the row with the fewest empty cells, then with as much variety as that allows.</summary>
        public static List<Lot> Fill(Row row, IReadOnlyList<BuildingType> types, bool singleStyle, uint seed)
        {
            var rng = new Rng(seed);
            if (singleStyle && types.Count > 0)
            {
                var styles = types.Select(t => t.Style).Distinct().OrderBy(s => s).ToList();
                int fewest = styles.Min(s => Gaps(row, OfStyle(types, s))[0]);
                var best = styles.Where(s => Gaps(row, OfStyle(types, s))[0] == fewest).ToList();
                types = OfStyle(types, best[rng.Index(best.Count)]);
            }

            var gaps = Gaps(row, types);
            var lots = new List<Lot>();
            int previous = -1;
            for (int at = 0; at < row.Depths.Length;)
            {
                var fits = types.Where(t => Fits(row, t, at) && gaps[at + t.Width] == gaps[at]).ToList();
                if (fits.Count == 0) { at++; previous = -1; continue; }
                var type = Choose(row, fits, at, previous, rng);
                lots.Add(new Lot { Id = type.Id, Start = at, Width = type.Width, Depth = type.Depth });
                previous = type.Id;
                at += type.Width;
            }
            return lots;
        }

        private static List<BuildingType> OfStyle(IReadOnlyList<BuildingType> types, int style)
            => types.Where(t => t.Style == style).ToList();

        /// <summary>gaps[i] is the fewest cells that must stay empty from cell i to the end.</summary>
        private static int[] Gaps(Row row, IReadOnlyList<BuildingType> types)
        {
            int n = row.Depths.Length;
            var gaps = new int[n + 1];
            for (int i = n - 1; i >= 0; i--)
            {
                gaps[i] = gaps[i + 1] + 1;
                foreach (var t in types)
                    if (Fits(row, t, i)) gaps[i] = Math.Min(gaps[i], gaps[i + t.Width]);
            }
            return gaps;
        }

        private static bool Fits(Row row, BuildingType t, int at)
        {
            if (t.Width < 1 || t.Depth < 1 || at + t.Width > row.Depths.Length) return false;
            if (t.Corner == CornerSide.Start && !(at == 0 && row.CornerStart)) return false;
            if (t.Corner == CornerSide.End && !(at + t.Width == row.Depths.Length && row.CornerEnd)) return false;
            for (int i = at; i < at + t.Width; i++)
                if (row.Depths[i] < t.Depth) return false;
            return true;
        }

        private static BuildingType Choose(Row row, List<BuildingType> fits, int at, int previous, Rng rng)
        {
            bool atCorner(BuildingType t) => (at == 0 && row.CornerStart)
                || (at + t.Width == row.Depths.Length && row.CornerEnd);
            var corner = fits.Where(atCorner).ToList();
            if (corner.Count > 0)
            {
                double top = corner.Max(t => t.Height);
                fits = corner.Where(t => t.Height >= top).ToList();
            }
            var others = fits.Where(t => t.Id != previous).ToList();
            if (others.Count > 0) fits = others;

            // Deep buildings use the block better, so they come up more often.
            double total = fits.Sum(t => (double)t.Depth * t.Depth), pick = rng.Next() * total;
            foreach (var t in fits)
                if ((pick -= (double)t.Depth * t.Depth) < 0) return t;
            return fits[fits.Count - 1];
        }
    }
}
