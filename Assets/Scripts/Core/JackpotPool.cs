using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Progressive jackpot: a small slice of every bet is added to the pool,
    /// and the pool is paid out (then reset to its seed) when the jackpot symbol lines up.
    /// </summary>
    public sealed class JackpotPool
    {
        private readonly int seedAmount;
        private readonly int contributionPercent;

        public event Action<int> AmountChanged;

        public int Amount { get; private set; }

        public JackpotPool(int seedAmount, int contributionPercent)
        {
            this.seedAmount = seedAmount;
            this.contributionPercent = contributionPercent;
            Amount = seedAmount;
        }

        public void Contribute(int bet)
        {
            // Always add at least 1 so the pool visibly grows on every spin.
            int contribution = Math.Max(1, bet * contributionPercent / 100);
            Amount += contribution;
            AmountChanged?.Invoke(Amount);
        }

        public void Reset()
        {
            Amount = seedAmount;
            AmountChanged?.Invoke(Amount);
        }
    }
}
