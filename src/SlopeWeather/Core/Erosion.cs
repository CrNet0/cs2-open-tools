using System;
using System.Collections.Generic;
using OpenTools.Core;

namespace SlopeWeather.Core
{
    public sealed class ErosionSettings
    {
        /// <summary>Strength of the result: 0 nothing, 1 as simulated, 2 twice as deep.</summary>
        public float Depth = 1f;
        /// <summary>Width of the gullies in metres.</summary>
        public float GullySize = 16f;
        /// <summary>Water drops for each terrain cell.</summary>
        public float Detail = 0.5f;
        /// <summary>Height of the bumps added first, in metres.</summary>
        public float Noise;
        /// <summary>Size of those bumps in metres.</summary>
        public float NoiseSize = 200f;
    }

    public static class ErosionPresets
    {
        public static readonly IReadOnlyList<KeyValuePair<string, ErosionSettings>> All = new[]
        {
            Preset("Soft", 0.7f, 20f, 0.4f, 0f, 200f),
            Preset("Alpine", 1.6f, 12f, 1f, 12f, 160f),
            Preset("Dry mesa", 1.3f, 30f, 0.5f, 5f, 300f),
            Preset("Rolling", 0.5f, 40f, 0.3f, 8f, 400f),
        };

        private static KeyValuePair<string, ErosionSettings> Preset(string name, float depth, float gully, float detail, float noise, float size)
            => new KeyValuePair<string, ErosionSettings>(name, new ErosionSettings
            { Depth = depth, GullySize = gully, Detail = detail, Noise = noise, NoiseSize = size });
    }

    /// <summary>
    /// Water erosion by simulated drops: each drop runs downhill, picks up ground while it speeds up
    /// and leaves it where it slows down. The result is blended in through the mask.
    /// </summary>
    public static class Erosion
    {
        private const int Lifetime = 48;
        private const float Inertia = 0.1f, Capacity = 4f, MinSlope = 0.01f, Erode = 0.3f, Deposit = 0.3f, Evaporate = 0.02f, Gravity = 4f;

        public static float[] Run(float[] heights, float[] mask, int width, int height, float cell, ErosionSettings settings, uint seed)
        {
            // Heights in cells, so that slopes mean the same at every map resolution.
            var work = new float[heights.Length];
            float min = float.MaxValue, max = float.MinValue;
            var wet = new List<int>();
            for (int i = 0; i < heights.Length; i++)
            {
                min = Math.Min(min, heights[i]);
                max = Math.Max(max, heights[i]);
                work[i] = heights[i] / cell;
                if (mask[i] <= 0) continue;
                wet.Add(i);
                if (settings.Noise > 0)
                    work[i] += settings.Noise / cell * mask[i]
                        * Bumps(i % width * cell / settings.NoiseSize, i / width * cell / settings.NoiseSize, seed);
            }

            var rng = new Rng(seed);
            int radius = Math.Max(1, Math.Min(12, (int)Math.Round(settings.GullySize / cell / 2)));
            var brush = Brush(radius);
            long drops = wet.Count == 0 ? 0 : (long)(wet.Count * (double)settings.Detail);
            for (long n = 0; n < drops; n++) Drop(work, width, height, wet[rng.Index(wet.Count)], brush, rng);

            var result = (float[])heights.Clone();
            foreach (int i in wet)
            {
                float change = (work[i] * cell - heights[i]) * settings.Depth * Math.Min(1f, mask[i]);
                result[i] = Math.Max(min - settings.Noise, Math.Min(max + settings.Noise, heights[i] + change));
            }
            return result;
        }

        /// <summary>Softens the edge of a 0/1 mask over the given number of cells, inwards only.</summary>
        public static float[] Feather(float[] mask, int width, int height, int cells)
        {
            var result = (float[])mask.Clone();
            if (cells < 1) return result;
            // Two-pass city-block/diagonal distance to the nearest empty cell.
            var d = new float[mask.Length];
            for (int i = 0; i < d.Length; i++) d[i] = mask[i] > 0 ? 1e9f : 0f;
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < d.Length; k++)
                {
                    int i = pass == 0 ? k : d.Length - 1 - k, s = pass == 0 ? -1 : 1, x = i % width, y = i / width;
                    bool sideX = x + s >= 0 && x + s < width, sideY = y + s >= 0 && y + s < height, otherX = x - s >= 0 && x - s < width;
                    // The border of the grid counts as empty, so an edit never ends in a step there.
                    d[i] = Math.Min(d[i], sideX ? d[i + s] + 1f : 1f);
                    d[i] = Math.Min(d[i], sideY ? d[i + s * width] + 1f : 1f);
                    if (sideY && sideX) d[i] = Math.Min(d[i], d[i + s * width + s] + 1.414f);
                    if (sideY && otherX) d[i] = Math.Min(d[i], d[i + s * width - s] + 1.414f);
                }
            for (int i = 0; i < d.Length; i++)
            {
                float t = Math.Min(1f, d[i] / (cells + 1));
                result[i] = mask[i] * t * t * (3 - 2 * t);
            }
            return result;
        }

        private struct Dab { public int X, Y; public float Weight; }

        private static Dab[] Brush(int radius)
        {
            var dabs = new List<Dab>();
            float total = 0;
            for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                {
                    float w = 1 - (float)Math.Sqrt(x * x + y * y) / (radius + 1);
                    if (w <= 0) continue;
                    dabs.Add(new Dab { X = x, Y = y, Weight = w });
                    total += w;
                }
            var result = dabs.ToArray();
            for (int i = 0; i < result.Length; i++) result[i].Weight /= total;
            return result;
        }

        private static void Drop(float[] h, int width, int height, int start, Dab[] brush, Rng rng)
        {
            float x = start % width + (float)rng.Next(), y = start / width + (float)rng.Next();
            float dx = 0, dy = 0, speed = 1, water = 1, load = 0;
            for (int step = 0; step < Lifetime; step++)
            {
                if (!(x >= 0 && y >= 0 && x < width - 1 && y < height - 1)) return;
                int cx = (int)x, cy = (int)y, i = cy * width + cx;
                float fx = x - cx, fy = y - cy;
                float h00 = h[i], h10 = h[i + 1], h01 = h[i + width], h11 = h[i + width + 1];
                float here = (h00 * (1 - fx) + h10 * fx) * (1 - fy) + (h01 * (1 - fx) + h11 * fx) * fy;
                float gx = (h10 - h00) * (1 - fy) + (h11 - h01) * fy, gy = (h01 - h00) * (1 - fx) + (h11 - h10) * fx;
                dx = dx * Inertia - gx * (1 - Inertia);
                dy = dy * Inertia - gy * (1 - Inertia);
                float length = (float)Math.Sqrt(dx * dx + dy * dy);
                if (length < 1e-6f) return;
                dx /= length; dy /= length;
                x += dx; y += dy;
                if (!(x >= 0 && y >= 0 && x < width - 1 && y < height - 1)) return;

                int nx = (int)x, ny = (int)y, j = ny * width + nx;
                float ux = x - nx, uy = y - ny;
                float next = (h[j] * (1 - ux) + h[j + 1] * ux) * (1 - uy) + (h[j + width] * (1 - ux) + h[j + width + 1] * ux) * uy;
                float fall = here - next;
                float capacity = Math.Max(fall, MinSlope) * speed * water * Capacity;
                if (fall <= 0 || load > capacity)
                {
                    // Uphill: fill the hole at most to the level ahead.
                    float drop = fall <= 0 ? Math.Min(load, -fall) : (load - capacity) * Deposit;
                    load -= drop;
                    h[i] += drop * (1 - fx) * (1 - fy);
                    h[i + 1] += drop * fx * (1 - fy);
                    h[i + width] += drop * (1 - fx) * fy;
                    h[i + width + 1] += drop * fx * fy;
                }
                else
                {
                    float dig = Math.Min((capacity - load) * Erode, fall); // never below the next point
                    foreach (var dab in brush)
                    {
                        int bx = cx + dab.X, by = cy + dab.Y;
                        if (bx >= 0 && by >= 0 && bx < width && by < height) h[by * width + bx] -= dig * dab.Weight;
                    }
                    load += dig;
                }
                speed = (float)Math.Sqrt(Math.Max(0, speed * speed + fall * Gravity));
                water *= 1 - Evaporate;
            }
        }

        /// <summary>Smooth value noise in three octaves, -1 to 1.</summary>
        private static float Bumps(float x, float y, uint seed)
        {
            float sum = 0, size = 0.57f;
            for (uint o = 0; o < 3; o++, x *= 2, y *= 2, size /= 2)
            {
                int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
                float fx = x - ix, fy = y - iy;
                fx = fx * fx * (3 - 2 * fx);
                fy = fy * fy * (3 - 2 * fy);
                float a = Hash(ix, iy, seed + o), b = Hash(ix + 1, iy, seed + o), c = Hash(ix, iy + 1, seed + o), d = Hash(ix + 1, iy + 1, seed + o);
                sum += size * ((a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy);
            }
            return sum;
        }

        private static float Hash(int x, int y, uint seed)
        {
            unchecked
            {
                uint n = (uint)x * 374761393u + (uint)y * 668265263u + seed * 1274126177u;
                n = (n ^ (n >> 13)) * 1103515245u;
                return ((n ^ (n >> 16)) & 0xffff) / 32767.5f - 1f;
            }
        }
    }
}
