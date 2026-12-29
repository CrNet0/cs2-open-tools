using System;

namespace SlopeWeather.Core
{
    /// <summary>Metres to and from the 16-bit heightmap. Out-of-range heights stop at the ends instead of wrapping.</summary>
    public static class HeightCodec
    {
        public static float Decode(ushort raw, float scale, float offset) => raw / 65535f * scale + offset;

        public static ushort Encode(float metres, float scale, float offset)
            => (ushort)Math.Max(0, Math.Min(65535, Math.Round((metres - offset) / scale * 65535.0)));
    }
}
