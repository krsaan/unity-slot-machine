namespace SlotGame.Core
{
    public enum WinType
    {
        None,
        CherryPair,   // Bonus: two consolation symbols on the first two reels.
        ThreeOfAKind, // Main rule: every reel shows the same symbol.
        Jackpot       // Three of the jackpot symbol: pays its multiplier PLUS the jackpot pool.
    }

    /// <summary>Outcome of evaluating one spin.</summary>
    public readonly struct WinResult
    {
        public readonly WinType Type;
        public readonly int Payout;

        public WinResult(WinType type, int payout)
        {
            Type = type;
            Payout = payout;
        }

        public bool IsWin => Type != WinType.None;

        public static WinResult NoWin => new WinResult(WinType.None, 0);
    }
}
