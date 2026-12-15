namespace SlotGame.Core
{
    /// <summary>
    /// The three symbols one reel shows when it comes to rest (top, middle, bottom).
    /// Only the Middle symbol sits on the payline and counts for winning.
    /// </summary>
    public readonly struct ReelStop
    {
        public readonly SymbolData Top;
        public readonly SymbolData Middle;
        public readonly SymbolData Bottom;

        public ReelStop(SymbolData top, SymbolData middle, SymbolData bottom)
        {
            Top = top;
            Middle = middle;
            Bottom = bottom;
        }
    }
}
