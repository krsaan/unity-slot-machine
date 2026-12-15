using System;
using System.Linq;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>Popup listing every winning combination. Built from the config so it never goes out of date.</summary>
    public class PaytablePopup : MonoBehaviour
    {
        [SerializeField] private Transform rowContainer;
        [SerializeField] private GameObject rowPrefab;
        [SerializeField] private Button closeButton;

        private Action onClosed;

        private void Awake()
        {
            closeButton.onClick.AddListener(Hide);
        }

        public void Initialise(SlotMachineConfig config)
        {
            // Best payout first.
            SymbolData[] ordered = config.Symbols
                .OrderByDescending(symbol => symbol.PayoutMultiplier)
                .ToArray();

            foreach (SymbolData symbol in ordered)
            {
                string text = "x" + symbol.PayoutMultiplier;

                if (symbol == config.JackpotSymbol)
                    text += " + JACKPOT";

                AddRow(new[] { symbol.Sprite, symbol.Sprite, symbol.Sprite }, text);
            }

            // Bonus rule shown last.
            Sprite consolation = config.ConsolationSymbol.Sprite;
            AddRow(new[] { consolation, consolation, null }, "x" + config.ConsolationMultiplier + " BONUS");
        }

        public void Show(Action closedCallback)
        {
            onClosed = closedCallback;
            gameObject.SetActive(true);
        }

        private void Hide()
        {
            gameObject.SetActive(false);
            onClosed?.Invoke();
        }

        private void AddRow(Sprite[] sprites, string text)
        {
            if (rowPrefab == null)
            {
                Debug.LogError("PaytablePopup: 'Row Prefab' is not assigned, so the paytable rows cannot be shown.", this);
                return;
            }

            PaytableRow row = Instantiate(rowPrefab, rowContainer).GetComponent<PaytableRow>();
            row.Bind(sprites, text);
        }
    }
}