using System;
using System.Collections.Generic;

namespace RampWorks.Core
{
    /// <summary>A shape with a constant grade from the start height to the end height.</summary>
    public sealed class RampPath
    {
        public readonly IReadOnlyList<Curve2> Curves;
        public readonly double Length, MinRadius = double.PositiveInfinity, StartHeight, EndHeight;
        private readonly double[] before;

        public RampPath(IReadOnlyList<Curve2> curves, double startHeight, double endHeight)
        {
            Curves = curves;
            StartHeight = startHeight;
            EndHeight = endHeight;
            before = new double[curves.Count];
            for (int i = 0; i < curves.Count; i++)
            {
                before[i] = Length;
                Length += curves[i].Length;
                for (int s = 0; s <= 8; s++) MinRadius = Math.Min(MinRadius, curves[i].Radius(s / 8.0));
            }
        }

        /// <summary>Rise over run, signed.</summary>
        public double Grade => Length < 1e-6 ? 0 : (EndHeight - StartHeight) / Length;

        public double HeightAt(int curve, double t) => StartHeight + Grade * (before[curve] + Curves[curve].LengthTo(t));
    }
}
