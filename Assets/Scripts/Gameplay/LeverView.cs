using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// The clickable lever on the side of the machine. Swaps between the "up" and "pulled" art.
    /// </summary>
    public class LeverView : MonoBehaviour
    {
        [SerializeField] private Image leverImage;
        [SerializeField] private Button hitArea;
        [SerializeField] private Sprite leverUp;
        [SerializeField] private Sprite leverDown;
        [SerializeField] private float pulledSeconds = 0.35f;

        /// <summary>Raised when the player clicks the lever.</summary>
        public event Action Clicked;

        private void Awake()
        {
            hitArea.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void SetInteractable(bool value) => hitArea.interactable = value;

        public void Pull()
        {
            StopAllCoroutines();
            StartCoroutine(PullRoutine());
        }

        private IEnumerator PullRoutine()
        {
            leverImage.sprite = leverDown;
            yield return new WaitForSeconds(pulledSeconds);
            leverImage.sprite = leverUp;
        }
    }
}
