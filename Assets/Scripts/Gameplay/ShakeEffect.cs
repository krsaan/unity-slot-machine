using System.Collections;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>Shakes a UI element for a moment (used on a jackpot), then puts it back exactly where it was.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class ShakeEffect : MonoBehaviour
    {
        private RectTransform target;
        private Vector2 homePosition;
        private Coroutine running;

        private void Awake()
        {
            target = (RectTransform)transform;
            homePosition = target.anchoredPosition;
        }

        public void Play(float seconds, float magnitude)
        {
            if (running != null)
                StopCoroutine(running);

            running = StartCoroutine(ShakeRoutine(seconds, magnitude));
        }

        private IEnumerator ShakeRoutine(float seconds, float magnitude)
        {
            float elapsed = 0f;

            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                float fade = 1f - elapsed / seconds; // the shake calms down over time
                target.anchoredPosition = homePosition + Random.insideUnitCircle * (magnitude * fade);
                yield return null;
            }

            target.anchoredPosition = homePosition;
            running = null;
        }
    }
}
