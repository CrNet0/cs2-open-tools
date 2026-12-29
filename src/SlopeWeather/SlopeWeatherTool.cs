using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Colossal.Serialization.Entities;
using Game;
using Game.Rendering;
using Game.Tools;
using OpenTools.Kit;
using SlopeWeather.Core;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine.InputSystem;

namespace SlopeWeather
{
    public sealed partial class SlopeWeatherTool : PointerTool
    {
        private struct Dab { public float3 Position; public float Radius; public bool Erase; }

        /// <summary>Part of the heightmap that changes.</summary>
        private sealed class Patch
        {
            public int X, Y, Width, Height;
            public float[] Heights;
        }

        private const int MaxCells = 1500000, MaxDabs = 3000, Border = 16;

        private readonly List<Dab> dabs = new List<Dab>();
        private HeightmapStore store;
        private Task<Patch> work;
        private bool previewing;
        private float radius = 100;
        private uint seed = 1;
        private string notice;

        public override string toolID => "SlopeWeather";

        protected override void OnCreate()
        {
            base.OnCreate();
            store = new HeightmapStore(Terrain);
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            // Heights of the previous map must never be written into this one.
            store.Forget();
            work = null;
            previewing = false;
            dabs.Clear();
        }

        protected override void OnStopRunning()
        {
            Restore();
            dabs.Clear();
            base.OnStopRunning();
        }

        /// <summary>Drops a running calculation and puts the exact original heights back.</summary>
        private void Restore()
        {
            work = null;
            if (previewing && store.Original != null) store.Write(store.Original);
            previewing = false;
            store.Forget();
        }

        /// <summary>A save, or an autosave, must hold the player's own terrain and not a preview.</summary>
        public void BeforeSave()
        {
            if (!previewing) return;
            Restore();
            notice = "Original terrain restored, because the game was saved";
        }

        protected override bool Cancel()
        {
            if (work != null || previewing)
            {
                Restore();
                notice = "Original terrain restored";
                return true;
            }
            if (dabs.Count == 0) return false;
            dabs.Clear();
            return true;
        }

        protected override JobHandle Step(JobHandle deps)
        {
            if (work != null) Finish();
            else if (KeyPressed(Key.Enter) || KeyPressed(Key.NumpadEnter))
            {
                if (previewing) Keep();
                else if (dabs.Count > 0) Start();
            }
            else if (KeyPressed(Key.R, shift: true) && (previewing || dabs.Count > 0))
            {
                seed++;
                Restore();
                Start();
            }
            else if (!previewing) Paint();
            return deps;
        }

        private void Paint()
        {
            if (KeyPressed(Key.LeftBracket)) radius = math.max(10, radius / 1.25f);
            if (KeyPressed(Key.RightBracket)) radius = math.min(1000, radius * 1.25f);
            if (!LeftHeld && !RightHeld) return;
            notice = null;
            var dab = new Dab { Position = Cursor, Radius = radius, Erase = !LeftHeld };
            if (dabs.Count > 0)
            {
                var last = dabs[dabs.Count - 1];
                if (last.Erase == dab.Erase && last.Radius == radius && math.distance(last.Position.xz, Cursor.xz) < radius * 0.25f) return;
            }
            if (dabs.Count >= MaxDabs) notice = "The selection is full: press Enter, or Esc to start again";
            else dabs.Add(dab);
        }

        private void Start()
        {
            if (!store.Load()) { notice = "The terrain could not be read"; return; }
            float cell = store.Cell;
            float2 origin = store.Origin;
            int2 low = int.MaxValue, high = int.MinValue;
            foreach (var d in dabs)
            {
                if (d.Erase) continue;
                low = math.min(low, (int2)math.floor((d.Position.xz - d.Radius - origin) / cell) - Border);
                high = math.max(high, (int2)math.ceil((d.Position.xz + d.Radius - origin) / cell) + Border);
            }
            low = math.max(low, 0);
            high = math.min(high, new int2(store.Width, store.Height) - 1);
            var size = high - low + 1;
            if (math.any(size < 3)) { notice = "The selection is outside the map"; store.Forget(); return; }
            if ((long)size.x * size.y > MaxCells) { notice = "The selection is too large: paint a smaller part"; store.Forget(); return; }

            var options = Mod.Settings;
            var settings = new ErosionSettings
            {
                Depth = options.Depth / 100f, GullySize = options.GullySize, Detail = options.Detail / 100f, Noise = options.Noise,
                NoiseSize = ErosionPresets.All[(int)options.Style].Value.NoiseSize,
            };
            int feather = (int)math.round(options.Feather / cell);
            var strokes = dabs.ToArray();
            var original = store.Original;
            int mapWidth = store.Width;
            float scale = store.Scale;
            uint chosen = seed;
            work = Task.Run(() =>
            {
                var heights = new float[size.x * size.y];
                var mask = new float[heights.Length];
                for (int y = 0; y < size.y; y++)
                    for (int x = 0; x < size.x; x++)
                        heights[y * size.x + x] = HeightCodec.Decode(original[(low.y + y) * mapWidth + low.x + x], scale, 0f);
                foreach (var d in strokes)
                {
                    float2 centre = (d.Position.xz - origin) / cell - 0.5f - low;
                    float r = d.Radius / cell;
                    for (int y = math.max(0, (int)(centre.y - r)); y <= math.min(size.y - 1, (int)(centre.y + r) + 1); y++)
                        for (int x = math.max(0, (int)(centre.x - r)); x <= math.min(size.x - 1, (int)(centre.x + r) + 1); x++)
                            if (math.distance(new float2(x, y), centre) <= r) mask[y * size.x + x] = d.Erase ? 0f : 1f;
                }
                mask = Erosion.Feather(mask, size.x, size.y, feather);
                return new Patch
                {
                    X = low.x, Y = low.y, Width = size.x, Height = size.y,
                    Heights = Erosion.Run(heights, mask, size.x, size.y, cell, settings, chosen),
                };
            });
        }

        private void Finish()
        {
            if (!work.IsCompleted) return;
            var done = work;
            work = null;
            if (done.IsFaulted)
            {
                Mod.Log.Error(done.Exception, "Erosion failed, the terrain was not changed");
                notice = "The calculation failed, the terrain was not changed";
                store.Forget();
                return;
            }
            var patch = done.Result;
            var heights = (ushort[])store.Original.Clone();
            for (int y = 0; y < patch.Height; y++)
                for (int x = 0; x < patch.Width; x++)
                    heights[(patch.Y + y) * store.Width + patch.X + x] = HeightCodec.Encode(patch.Heights[y * patch.Width + x], store.Scale, 0f);
            store.Write(heights);
            previewing = true;
            notice = null;
        }

        private void Keep()
        {
            previewing = false;
            store.Forget();
            dabs.Clear();
            notice = "Terrain changed";
        }

        protected override string TipText()
        {
            if (work != null) return "Water is running...";
            if (previewing) return "Preview. Enter keeps it, Esc restores the terrain, Shift+R tries again with the current options";
            string size = $"Brush {radius * 2:0} m ([ and ])";
            if (notice != null) return notice + "\n" + size;
            return (dabs.Count == 0 ? "Hold the left button to paint, the right one to erase" : "Enter shows a preview") + "\n" + size;
        }

        protected override void Draw(OverlayRenderSystem.Buffer buffer)
        {
            if (previewing || work != null) return;
            foreach (var d in dabs) Circle(buffer, d.Erase ? Bad : Good, d.Position, d.Radius * 2);
            if (HasCursor) Circle(buffer, RightHeld ? Bad : Good, Cursor, radius * 2);
        }
    }
}
