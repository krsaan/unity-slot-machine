using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>
    /// Describes one reel symbol: how it looks, how often it appears and what it pays.
    /// Kept as a ScriptableObject so odds and payouts can be tuned without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Slot Game/Symbol", fileName = "Symbol")]
    public class SymbolData : ScriptableObject
    {
        [SerializeField] private string displayName = "Symbol";
        [SerializeField] private Sprite sprite;

        [Tooltip("Relative chance of appearing on a reel. Higher = more common.")]
        [SerializeField, Min(1)] private int weight = 1;

        [Tooltip("Payout = bet x this number when all reels show this symbol.")]
        [SerializeField, Min(0)] private int payoutMultiplier = 1;

        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public int Weight => weight;
        public int PayoutMultiplier => payoutMultiplier;
    }
}
