using System;
using Game.Simulation;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace SlopeWeather
{
    /// <summary>The map's own heights: a copy to work on, and a way to write a changed copy back.</summary>
    internal sealed class HeightmapStore
    {
        private readonly TerrainSystem terrain;

        public HeightmapStore(TerrainSystem terrain) => this.terrain = terrain;

        /// <summary>Heights as they were before the preview, or null while nothing is loaded.</summary>
        public ushort[] Original { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public float Scale { get; private set; }
        public float2 Origin => terrain.playableOffset;
        public float Cell => terrain.playableArea.x / Width;

        /// <summary>Reads the heights from the graphics card. Waits for it, so only call this when the player asks for a preview.</summary>
        public bool Load()
        {
            var map = terrain.heightmap;
            if (map == null || map.width < 2) return false;
            var request = AsyncGPUReadback.Request(map, 0);
            request.WaitForCompletion();
            if (request.hasError) return false;
            NativeArray<ushort> data = request.GetData<ushort>();
            if (data.Length != map.width * map.height) return false; // not the 16-bit format this mod knows
            Width = map.width;
            Height = map.height;
            Scale = terrain.heightScaleOffset.x;
            Original = data.ToArray();
            return true;
        }

        public void Write(ushort[] heights)
        {
            var map = new Texture2D(Width, Height, GraphicsFormat.R16_UNorm, TextureCreationFlags.None);
            try
            {
                map.SetPixelData(heights, 0);
                map.Apply(false);
                terrain.ReplaceHeightmap(map); // the game keeps its own copy
            }
            finally { UnityEngine.Object.Destroy(map); }
        }

        public void Forget() => Original = null;
    }
}
