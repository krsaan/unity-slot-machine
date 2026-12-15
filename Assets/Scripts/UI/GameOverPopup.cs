using System;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>Shown when the player cannot afford the smallest bet. Offers a restart (YES) or quit (NO).</summary>
    public class GameOverPopup : MonoBehaviour
    {
        [SerializeField] private Text messageText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action onRestart;

        private void Awake()
        {
            yesButton.onClick.AddListener(OnYes);
            noButton.onClick.AddListener(OnNo);
        }

        public void Show(Action restartCallback)
        {
            onRestart = restartCallback;
            messageText.text = "OUT OF CREDITS\nPlay again?";
            yesButton.gameObject.SetActive(true);
            noButton.gameObject.SetActive(true);
            gameObject.SetActive(true);
        }

        private void OnYes()
        {
            gameObject.SetActive(false);
            onRestart?.Invoke();
        }

        private void OnNo()
        {
            // A browser tab cannot be closed by the game, so we just say goodbye.
            messageText.text = "THANKS FOR PLAYING!\nRefresh the page to start again.";
            yesButton.gameObject.SetActive(false);
            noButton.gameObject.SetActive(false);
        }
    }
}
