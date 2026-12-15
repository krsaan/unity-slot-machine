using System.Collections;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// The score displays: balance, bet, last win and jackpot pool.
    /// Only shows numbers it is given; it contains no game rules.
    /// </summary>
    public class HudView : MonoBehaviour
    {
        [SerializeField] private Text balanceText;
        [SerializeField] private Text betText;
        [SerializeField] private Text jackpotText;
        [SerializeField] private Text winTitleText;
        [SerializeField] private Text winText;
        [Tooltip("Optional legacy Animation that pulses the win number.")]
        [SerializeField] private Animation winPulse;
        [SerializeField] private AnimationClip winPulseClip;

        [Header("Bonus Displays")]
        [SerializeField] private Text bestWinText;
        [SerializeField] private Text autoSpinLabel;
        [SerializeField] private Text musicLabel;

        private const string DefaultWinTitle = "WIN";

        private void Awake()
        {
            // Register the clip with the Animation component so Play() can always find it.
            if (winPulse != null && winPulseClip != null && winPulse.GetClip(winPulseClip.name) == null)
                winPulse.AddClip(winPulseClip, winPulseClip.name);
        }

        public void SetBalance(int value) => balanceText.text = Format(value);

        public void SetBet(int value) => betText.text = Format(value);

        public void SetJackpot(int value) => jackpotText.text = Format(value);

        public void SetBestWin(int value) => bestWinText.text = Format(value);

        public void SetAutoSpin(bool isOn) => autoSpinLabel.text = isOn ? "AUTO: ON" : "AUTO: OFF";

        public void SetMusic(bool isOn) => musicLabel.text = isOn ? "MUSIC: ON" : "MUSIC: OFF";

        public void SetWin(int value)
        {
            winTitleText.text = DefaultWinTitle;
            winText.text = Format(value);
        }

        /// <summary>Counts the win number up from 0 while the pulse animation plays.</summary>
        public IEnumerator PlayWin(int amount, WinType type)
        {
            winTitleText.text = type == WinType.Jackpot ? "JACKPOT!" : DefaultWinTitle;

            bool canPulse = winPulse != null && winPulseClip != null;

            if (canPulse)
                winPulse.Play(winPulseClip.name);

            // Bigger wins count up for longer, but never for too long.
            float duration = Mathf.Clamp(amount / 150f, 0.6f, 1.8f);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                winText.text = Format(Mathf.RoundToInt(Mathf.Lerp(0f, amount, t)));
                yield return null;
            }

            winText.text = Format(amount);

            if (canPulse)
            {
                winPulse.Stop();
                winText.transform.localScale = Vector3.one;
            }
        }

        private static string Format(int value) => value.ToString("N0");
    }
}
