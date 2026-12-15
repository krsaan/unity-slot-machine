using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>A glowing bar over the payline (middle row) that pulses when the player wins.</summary>
    public class WinHighlight : MonoBehaviour
    {
        [SerializeField] private Image highlight;
        [SerializeField] private float pulsesPerSecond = 3f;
        [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.45f;

        private Coroutine running;

        private void Awake() => SetAlpha(0f);

        public void Flash(float seconds)
        {
            if (running != null)
                StopCoroutine(running);

            running = StartCoroutine(FlashRoutine(seconds));
        }

        private IEnumerator FlashRoutine(float seconds)
        {
            float elapsed = 0f;

            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * pulsesPerSecond * Mathf.PI * 2f);
                SetAlpha(pulse * maxAlpha);
                yield return null;
            }

            SetAlpha(0f);
            running = null;
        }

        private void SetAlpha(float alpha)
        {
            Color color = highlight.color;
            color.a = alpha;
            highlight.color = color;
        }
    }
}
