namespace OpenTools.Core
{
    /// <summary>Small repeatable random source (xorshift32): the same seed gives the same layout on every machine.</summary>
    public sealed class Rng
    {
        private uint state;

        public Rng(uint seed)
        {
            state = seed * 2654435769u + 1u;
            if (state == 0) state = 1;
            for (int i = 0; i < 4; i++) Next();
        }

        /// <summary>A number in [0, 1).</summary>
        public double Next()
        {
            state ^= state << 13; state ^= state >> 17; state ^= state << 5;
            return (state - 1) / 4294967295.0;
        }

        public double Range(double from, double to) => from + (to - from) * Next();
        public int Index(int count) => (int)(Next() * count);
    }
}
