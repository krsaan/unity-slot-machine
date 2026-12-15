namespace SlotGame.Core
{
    /// <summary>
    /// Abstraction over a random number generator so the game logic does not
    /// depend on one specific implementation (and can be unit-tested with a fixed sequence).
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Returns a number in the range [0, maxExclusive).</summary>
        int Next(int maxExclusive);
    }
}
