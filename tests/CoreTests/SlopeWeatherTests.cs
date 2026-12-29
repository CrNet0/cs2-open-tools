using System;
using System.Linq;
using SlopeWeather.Core;

static class SlopeWeatherTests
{
    const int N = 96;
    static float[] Full => Enumerable.Repeat(1f, N * N).ToArray();
    static float[] Cone() => Enumerable.Range(0, N * N)
        .Select(i => Math.Max(0f, 120f - 4f * (float)Math.Sqrt(Math.Pow(i % N - N / 2, 2) + Math.Pow(i / N - N / 2, 2)))).ToArray();
    static double Change(float[] a, float[] b) => a.Zip(b, (x, y) => (double)Math.Abs(x - y)).Sum();

    public static void OnlyTheMaskChanges()
    {
        var cone = Cone();
        var before = (float[])cone.Clone();
        var mask = Full;
        for (int i = 0; i < mask.Length; i++) if (i % N < N / 2) mask[i] = 0;
        var after = Erosion.Run(cone, mask, N, N, 4, new ErosionSettings { Noise = 3 }, 1);
        Check.That(cone.SequenceEqual(before), "input was changed");
        for (int i = 0; i < mask.Length; i++) if (mask[i] == 0) Check.Equal(cone[i], after[i], "outside the mask");
        Check.That(Change(cone, after) > 1, "nothing happened");
    }

    public static void EveryPresetStaysInRange()
    {
        var cone = Cone();
        foreach (var preset in ErosionPresets.All)
        {
            var after = Erosion.Run(cone, Full, N, N, 4, preset.Value, 3);
            float noise = preset.Value.Noise;
            Check.That(after.All(h => !float.IsNaN(h) && h >= -noise - 1e-3 && h <= 120 + noise + 1e-3), preset.Key + " out of range");
        }
        Check.Equal(4, ErosionPresets.All.Count);
    }

    public static void WearsTheTopAndKeepsTheFlat()
    {
        var cone = Cone();
        int top = N / 2 * N + N / 2;
        Check.That(Erosion.Run(cone, Full, N, N, 4, new ErosionSettings(), 1)[top] < cone[top], "top");
        var flat = Enumerable.Repeat(50f, N * N).ToArray();
        Check.That(Erosion.Run(flat, Full, N, N, 4, new ErosionSettings(), 1).SequenceEqual(flat), "flat");
    }

    public static void RepeatableAndScaledByDepth()
    {
        var cone = Cone();
        float[] Run(float depth, uint seed) => Erosion.Run(cone, Full, N, N, 4, new ErosionSettings { Depth = depth }, seed);
        Check.That(Run(1, 4).SequenceEqual(Run(1, 4)), "same seed");
        Check.That(!Run(1, 4).SequenceEqual(Run(1, 5)), "other seed");
        Check.That(Change(cone, Run(2, 4)) > 1.5 * Change(cone, Run(1, 4)), "depth");
        Check.That(Run(0, 4).SequenceEqual(cone), "depth 0");
    }

    public static void Codec()
    {
        const float scale = 4096, offset = -100;
        for (float h = -100; h <= 3996; h += 37.3f)
            Check.Near(h, HeightCodec.Decode(HeightCodec.Encode(h, scale, offset), scale, offset), scale / 65535 / 2 + 1e-3);
        for (int raw = 0; raw <= 65535; raw++)
            Check.Equal((ushort)raw, HeightCodec.Encode(HeightCodec.Decode((ushort)raw, scale, offset), scale, offset));
        Check.Equal((ushort)0, HeightCodec.Encode(-500, scale, offset));
        Check.Equal((ushort)65535, HeightCodec.Encode(9999, scale, offset));
    }

    public static void FeatherRisesFromTheEdge()
    {
        var mask = new float[N * N];
        for (int y = 20; y < 60; y++) for (int x = 20; x < 60; x++) mask[y * N + x] = 1;
        var soft = Erosion.Feather(mask, N, N, 8);
        Check.Equal(0f, soft[40 * N + 19]);
        for (int x = 20; x < 28; x++) Check.That(soft[40 * N + x] > 0 && soft[40 * N + x] <= soft[40 * N + x + 1], "rises");
        Check.Equal(1f, soft[40 * N + 40]);
        Check.That(Erosion.Feather(Full, N, N, 8)[0] < 0.1f, "grid border is an edge too");
    }

    public static void FastEnough()
    {
        const int size = 512;
        var hills = Enumerable.Range(0, size * size).Select(i => 60f * (float)(Math.Sin(i % size / 30.0) + Math.Cos(i / size / 40.0))).ToArray();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Erosion.Run(hills, Enumerable.Repeat(1f, size * size).ToArray(), size, size, 3.5f, new ErosionSettings(), 1);
        Check.That(watch.ElapsedMilliseconds < 5000, "took " + watch.ElapsedMilliseconds + " ms");
    }
}
