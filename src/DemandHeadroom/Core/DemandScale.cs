using System;

namespace DemandHeadroom.Core
{
    public static class DemandScale
    {
        /// <summary>
        /// The game cuts demand at 100. Below the cut its own number is right;
        /// at the cut the sum of the demand factors tells how far above it the city is.
        /// </summary>
        public static int Level(int gameDemand, int factorSum)
            => gameDemand >= 100 ? Math.Max(100, factorSum) : Math.Max(0, gameDemand);

        /// <summary>Length of the bar, 0 to 1, when the full bar stands for fullScale.</summary>
        public static float Bar(int level, int fullScale)
            => Math.Max(0f, Math.Min(1f, level / (float)Math.Max(100, fullScale)));
    }
}
