using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Default RNG. Uses System.Random seeded from a fresh GUID plus the tick count, so two
    /// sessions never start from the same sequence (unlike the default fixed seed).
    /// Outcomes are decided ONCE, before the reels move; the animation only reveals them.
    /// </summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random random;

        public SystemRandomSource()
        {
            int seed = Guid.NewGuid().GetHashCode() ^ Environment.TickCount;
            random = new Random(seed);
        }

        public int Next(int maxExclusive) => random.Next(maxExclusive);
    }
}
