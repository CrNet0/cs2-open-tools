using System.Collections.Generic;

namespace PlotDresser.Core
{
    public static class CellOutline
    {
        /// <summary>
        /// Outer border of the free cells connected to (x, y), as grid corners in order; empty when that cell is not free.
        /// Corner (i, j) is the low corner of cell (i, j).
        /// </summary>
        public static List<(int X, int Y)> Trace(bool[,] free, int x, int y)
        {
            int w = free.GetLength(0), h = free.GetLength(1);
            var corners = new List<(int X, int Y)>();
            if (x < 0 || y < 0 || x >= w || y >= h || !free[x, y]) return corners;

            var mine = new bool[w, h];
            var open = new Stack<(int X, int Y)>();
            mine[x, y] = true;
            open.Push((x, y));
            while (open.Count > 0)
            {
                var c = open.Pop();
                foreach (var n in new[] { (X: c.X + 1, Y: c.Y), (X: c.X - 1, Y: c.Y), (X: c.X, Y: c.Y + 1), (X: c.X, Y: c.Y - 1) })
                {
                    if (n.X < 0 || n.Y < 0 || n.X >= w || n.Y >= h || mine[n.X, n.Y] || !free[n.X, n.Y]) continue;
                    mine[n.X, n.Y] = true;
                    open.Push(n);
                }
            }
            bool At(int i, int j) => i >= 0 && j >= 0 && i < w && j < h && mine[i, j];

            // Lowest cell of the lowest row: its low corner is on the outer border. Walk with the cells on the left.
            int sx = 0, sy = 0;
            while (!At(sx, sy)) if (++sx == w) { sx = 0; sy++; }
            int px = sx, py = sy, dx = 1, dy = 0;
            do
            {
                corners.Add((px, py));
                do { px += dx; py += dy; } while (Straight(px, py, dx, dy));
                // Turn left when the cell ahead on the left is not ours, right when the one on the right is.
                bool left = At(px + (dx - dy - 1) / 2, py + (dx + dy - 1) / 2);
                if (left) { int t = dx; dx = dy; dy = -t; }
                else { int t = dx; dx = -dy; dy = t; }
            } while (px != sx || py != sy);
            return corners;

            // Cells ahead of the corner: ours on the left and not ours on the right.
            bool Straight(int cx, int cy, int ux, int uy)
                => At(cx + (ux - uy - 1) / 2, cy + (ux + uy - 1) / 2) && !At(cx + (ux + uy - 1) / 2, cy + (uy - ux - 1) / 2);
        }
    }
}
