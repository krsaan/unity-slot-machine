using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>One line of the paytable: up to three symbol icons followed by a payout label.</summary>
    public class PaytableRow : MonoBehaviour
    {
        [SerializeField] private Image[] icons;
        [SerializeField] private Text label;

        /// <summary>Shows the given sprites on the icons. Missing ones stay as empty spacers.</summary>
        public void Bind(IReadOnlyList<Sprite> sprites, string text)
        {
            for (int i = 0; i < icons.Length; i++)
            {
                bool hasSprite = i < sprites.Count && sprites[i] != null;
                icons[i].enabled = hasSprite;
                icons[i].sprite = hasSprite ? sprites[i] : null;
            }

            label.text = text;
        }
    }
}
