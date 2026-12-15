using System;

namespace SlotGame.Core
{
    /// <summary>Holds the player's credits and the currently selected bet.</summary>
    public sealed class Wallet
    {
        private readonly int[] betOptions;
        private int betIndex;

        public event Action<int> BalanceChanged;
        public event Action<int> BetChanged;

        public int Balance { get; private set; }
        public int Bet => betOptions[betIndex];
        public bool CanIncreaseBet => betIndex < betOptions.Length - 1 && betOptions[betIndex + 1] <= Balance;
        public bool CanDecreaseBet => betIndex > 0;

        /// <summary>True when the player cannot afford even the smallest bet.</summary>
        public bool IsBroke => Balance < betOptions[0];

        public Wallet(int startingBalance, int[] betOptions)
        {
            this.betOptions = betOptions;
            Reset(startingBalance);
        }

        public void Reset(int startingBalance)
        {
            Balance = startingBalance;
            betIndex = 0;
            BalanceChanged?.Invoke(Balance);
            BetChanged?.Invoke(Bet);
        }

        /// <summary>Removes the current bet from the balance. Returns false if too poor.</summary>
        public bool TryPlaceBet()
        {
            if (Balance < Bet)
                return false;

            Balance -= Bet;
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public void Credit(int amount)
        {
            if (amount <= 0)
                return;

            Balance += amount;
            BalanceChanged?.Invoke(Balance);
        }

        public void IncreaseBet() => ChangeBet(1);

        public void DecreaseBet() => ChangeBet(-1);

        /// <summary>If the balance dropped below the selected bet, lower the bet to something affordable.</summary>
        public void ClampBetToBalance()
        {
            int previous = betIndex;

            while (betIndex > 0 && betOptions[betIndex] > Balance)
                betIndex--;

            if (previous != betIndex)
                BetChanged?.Invoke(Bet);
        }

        private void ChangeBet(int direction)
        {
            int next = betIndex + direction;
            bool inRange = next >= 0 && next < betOptions.Length;

            if (!inRange || betOptions[next] > Balance)
                return;

            betIndex = next;
            BetChanged?.Invoke(Bet);
        }
    }
}
