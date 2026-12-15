using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Picks symbols at random, where each symbol's chance is proportional to its weight.
    /// Example: weights 6/3/2/1 give probabilities 50% / 25% / 16.7% / 8.3%.
    /// </summary>
    public sealed class WeightedSymbolPicker
    {
        private readonly IReadOnlyList<SymbolData> symbols;
        private readonly IRandomSource randomSource;
        private readonly int totalWeight;

        public WeightedSymbolPicker(IReadOnlyList<SymbolData> symbols, IRandomSource randomSource)
        {
            if (symbols == null || symbols.Count == 0)
                throw new ArgumentException("At least one symbol is required.", nameof(symbols));

            this.symbols = symbols;
            this.randomSource = randomSource ?? throw new ArgumentNullException(nameof(randomSource));

            foreach (SymbolData symbol in symbols)
                totalWeight += symbol.Weight;
        }

        public SymbolData Pick()
        {
            // Roll a number, then walk through the symbols "spending" the roll on each weight
            // until it runs out. The symbol where it runs out is the winner.
            int roll = randomSource.Next(totalWeight);

            foreach (SymbolData symbol in symbols)
            {
                roll -= symbol.Weight;
                if (roll < 0)
                    return symbol;
            }

            return symbols[symbols.Count - 1]; // Unreachable, keeps the compiler happy.
        }
    }
}
