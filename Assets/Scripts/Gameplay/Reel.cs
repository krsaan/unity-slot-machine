using System;
using System.Collections;
using System.Collections.Generic;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// One scrolling reel.
    ///
    /// HOW IT WORKS
    /// The reel keeps a small ring of 5 symbol slots (top buffer, 3 visible rows, bottom buffer).
    /// Spinning just moves everything down by a fraction of a symbol ("scrollOffset").
    /// Each time a full symbol height has been travelled, the symbols shift down by one slot
    /// and a new symbol appears at the top. This gives an endless strip with only 5 images.
    ///
    /// HOW IT STOPS ON THE RIGHT SYMBOLS
    /// The outcome is decided before the reel moves. To stop, the reel queues the wanted
    /// symbols so they are the next ones to appear at the top, and then eases out over exactly
    /// the distance needed for them to slide into place. The player sees a natural slow-down
    /// and the result always matches the RNG roll.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class Reel : MonoBehaviour
    {
        private const int SlotCount = 5;     // 3 visible rows + 1 hidden buffer above and below
        private const int TopRow = 1;
        private const int MiddleRow = 2;     // The payline
        private const int BottomRow = 3;

        [SerializeField] private GameObject symbolSlotPrefab;
        [Tooltip("Distance in pixels between the centres of two neighbouring symbols.")]
        [SerializeField] private float symbolSpacing = 100f;
        [Tooltip("How far (pixels) the reel dips below its final position when it lands.")]
        [SerializeField] private float landingBounce = 8f;

        private readonly Queue<SymbolData> queuedSymbols = new Queue<SymbolData>();
        private readonly SymbolData[] slotSymbols = new SymbolData[SlotCount];
        private readonly Image[] slotImages = new Image[SlotCount];

        private WeightedSymbolPicker picker;
        private SlotMachineConfig config;
        private float scrollOffset;   // 0..1, fraction of a symbol the strip has moved down
        private float bounceOffset;   // Extra vertical offset in pixels, used for the landing bounce

        public bool IsSpinning { get; private set; }

        /// <summary>Raised the moment this reel has completely stopped.</summary>
        public event Action<Reel> Stopped;

        public void Initialise(WeightedSymbolPicker symbolPicker, SlotMachineConfig machineConfig)
        {
            picker = symbolPicker;
            config = machineConfig;

            // Created here (not in Awake) so the order in which Unity wakes up objects does not matter.
            for (int i = 0; i < SlotCount; i++)
            {
                slotImages[i] = CreateSlotImage(i);
                SetSlotSymbol(i, picker.Pick());
            }

            UpdateLayout();
        }

        /// <summary>Spins at full speed for <paramref name="spinSeconds"/>, then lands on <paramref name="target"/>.</summary>
        public IEnumerator SpinAndStop(float spinSeconds, ReelStop target)
        {
            IsSpinning = true;

            yield return SpinUp();
            yield return SpinAtFullSpeed(spinSeconds);
            yield return SlowDownOnto(target);
            yield return Bounce();

            IsSpinning = false;
            Stopped?.Invoke(this);
        }

        private Image CreateSlotImage(int index)
        {
            Image image;

            if (symbolSlotPrefab != null)
            {
                image = Instantiate(symbolSlotPrefab, transform).GetComponent<Image>();
            }
            else
            {
                // Fallback so the reel still works if the prefab reference was not assigned.
                Debug.LogWarning($"{name}: 'Symbol Slot Prefab' is not assigned, creating a default symbol image.", this);

                GameObject slot = new GameObject("Symbol", typeof(RectTransform), typeof(Image));
                slot.transform.SetParent(transform, false);
                image = slot.GetComponent<Image>();
                image.rectTransform.sizeDelta = new Vector2(96f, 96f);
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            image.name = "Symbol_" + index;
            return image;
        }

        // ---------- Spin phases ----------

        private IEnumerator SpinUp()
        {
            float elapsed = 0f;

            while (elapsed < config.SpinUpSeconds)
            {
                elapsed += Time.deltaTime;
                float speed = Mathf.Lerp(0f, config.SpinSpeed, elapsed / config.SpinUpSeconds);
                Scroll(speed * Time.deltaTime);
                yield return null;
            }
        }

        private IEnumerator SpinAtFullSpeed(float seconds)
        {
            float elapsed = 0f;

            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                Scroll(config.SpinSpeed * Time.deltaTime);
                yield return null;
            }
        }

        private IEnumerator SlowDownOnto(ReelStop target)
        {
            // Order matters: symbols enter at the top and travel down, so the one that must end
            // at the bottom row goes in first, and the top-row symbol goes in last (plus one filler
            // that ends up hidden in the top buffer slot).
            for (int i = 0; i < config.SlowDownSymbols; i++)
                queuedSymbols.Enqueue(picker.Pick());

            queuedSymbols.Enqueue(target.Bottom);
            queuedSymbols.Enqueue(target.Middle);
            queuedSymbols.Enqueue(target.Top);
            queuedSymbols.Enqueue(picker.Pick());

            // Each queued symbol needs one full "shift" (one symbol height of travel).
            // The first shift happens after (1 - scrollOffset), so total distance is:
            float distance = queuedSymbols.Count - scrollOffset;

            // Ease-out quad: p(t) = D * (1 - (1-t)^2) starts with speed 2D/T.
            // Choosing T = 2D/speed makes that equal to the current spin speed, so there is no jolt.
            float duration = 2f * distance / config.SpinSpeed;
            float elapsed = 0f;
            float travelled = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float progress = distance * (1f - (1f - t) * (1f - t));
                Scroll(progress - travelled);
                travelled = progress;
                yield return null;
            }

            // Floating point safety net: make sure every queued symbol was placed and we sit exactly on a row.
            while (queuedSymbols.Count > 0)
                ShiftSymbolsDown();

            scrollOffset = 0f;
            UpdateLayout();
        }

        private IEnumerator Bounce()
        {
            // A tiny damped dip after landing makes the stop feel heavy instead of abrupt.
            const float duration = 0.25f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                bounceOffset = -landingBounce * Mathf.Sin(t * Mathf.PI * 2f) * (1f - t);
                UpdateLayout();
                yield return null;
            }

            bounceOffset = 0f;
            UpdateLayout();
        }

        // ---------- Strip mechanics ----------

        private void Scroll(float symbolsToMove)
        {
            scrollOffset += symbolsToMove;

            while (scrollOffset >= 1f)
            {
                scrollOffset -= 1f;
                ShiftSymbolsDown();
            }

            UpdateLayout();
        }

        /// <summary>Moves every symbol down one slot and feeds a new symbol in at the top.</summary>
        private void ShiftSymbolsDown()
        {
            for (int i = SlotCount - 1; i > 0; i--)
                SetSlotSymbol(i, slotSymbols[i - 1]);

            SymbolData next = queuedSymbols.Count > 0 ? queuedSymbols.Dequeue() : picker.Pick();
            SetSlotSymbol(0, next);
        }

        private void SetSlotSymbol(int slot, SymbolData symbol)
        {
            slotSymbols[slot] = symbol;
            slotImages[slot].sprite = symbol.Sprite;
        }

        private void UpdateLayout()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                float rowsFromCentre = (MiddleRow - i) - scrollOffset;
                Vector2 position = new Vector2(0f, rowsFromCentre * symbolSpacing + bounceOffset);
                slotImages[i].rectTransform.anchoredPosition = position;
            }
        }
    }
}