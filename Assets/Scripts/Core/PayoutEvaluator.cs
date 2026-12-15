using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Pure game rules: given the symbols on the payline, decides what the player wins.
    /// Has no Unity dependencies besides the data assets, which keeps it easy to test.
    /// </summary>
    public sealed class PayoutEvaluator
    {
        private readonly SlotMachineConfig config;

        public PayoutEvaluator(SlotMachineConfig config)
        {
            this.config = config;
        }

        /// <param name="payline">Middle-row symbol of each reel, left to right.</param>
        /// <param name="bet">Amount staked on this spin.</param>
        /// <param name="jackpotPool">Current jackpot pool, only paid on a jackpot win.</param>
        public WinResult Evaluate(IReadOnlyList<SymbolData> payline, int bet, int jackpotPool)
        {
            if (AllSymbolsMatch(payline))
            {
                SymbolData symbol = payline[0];
                int payout = bet * symbol.PayoutMultiplier;

                if (symbol == config.JackpotSymbol)
                    return new WinResult(WinType.Jackpot, payout + jackpotPool);

                return new WinResult(WinType.ThreeOfAKind, payout);
            }

            // Bonus rule: the first two reels show the consolation symbol (cherries)
            // but the third does not. Pays a small amount to soften near-misses.
            bool firstTwoAreConsolation =
                payline.Count >= 2 &&
                payline[0] == config.ConsolationSymbol &&
                payline[1] == config.ConsolationSymbol;

            if (firstTwoAreConsolation)
                return new WinResult(WinType.CherryPair, bet * config.ConsolationMultiplier);

            return WinResult.NoWin;
        }

        private static bool AllSymbolsMatch(IReadOnlyList<SymbolData> payline)
        {
            for (int i = 1; i < payline.Count; i++)
            {
                if (payline[i] != payline[0])
                    return false;
            }

            return payline.Count > 0;
        }
    }
}
