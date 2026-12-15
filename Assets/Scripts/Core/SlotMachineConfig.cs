using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>
    /// All tunable numbers of the game in one asset: symbols, bets, bonus rules and reel timing.
    /// Designers can rebalance the game from the Inspector without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Slot Game/Machine Config", fileName = "SlotMachineConfig")]
    public class SlotMachineConfig : ScriptableObject
    {
        [Header("Symbols")]
        [SerializeField] private SymbolData[] symbols;
        [SerializeField] private SymbolData jackpotSymbol;
        [SerializeField] private SymbolData consolationSymbol;

        [Header("Economy")]
        [SerializeField, Min(1)] private int startingBalance = 1000;
        [SerializeField] private int[] betOptions = { 10, 25, 50, 100 };
        [SerializeField, Min(0)] private int consolationMultiplier = 1;
        [SerializeField, Min(0)] private int jackpotSeed = 500;
        [SerializeField, Range(0, 50)] private int jackpotContributionPercent = 5;

        [Header("Reel Timing")]
        [Tooltip("Symbols scrolled per second at full speed.")]
        [SerializeField, Min(1f)] private float spinSpeed = 16f;
        [SerializeField, Min(0.01f)] private float spinUpSeconds = 0.25f;
        [Tooltip("How long the first reel spins at full speed before it starts to stop.")]
        [SerializeField, Min(0f)] private float minSpinSeconds = 1.0f;
        [Tooltip("Extra spin time added for each following reel, so they stop one after another.")]
        [SerializeField, Min(0f)] private float reelStopDelay = 0.45f;
        [Tooltip("Random symbols that scroll past while a reel slows down.")]
        [SerializeField, Min(0)] private int slowDownSymbols = 3;

        public SymbolData[] Symbols => symbols;
        public SymbolData JackpotSymbol => jackpotSymbol;
        public SymbolData ConsolationSymbol => consolationSymbol;
        public int StartingBalance => startingBalance;
        public int[] BetOptions => betOptions;
        public int ConsolationMultiplier => consolationMultiplier;
        public int JackpotSeed => jackpotSeed;
        public int JackpotContributionPercent => jackpotContributionPercent;
        public float SpinSpeed => spinSpeed;
        public float SpinUpSeconds => spinUpSeconds;
        public float MinSpinSeconds => minSpinSeconds;
        public float ReelStopDelay => reelStopDelay;
        public int SlowDownSymbols => slowDownSymbols;
    }
}
