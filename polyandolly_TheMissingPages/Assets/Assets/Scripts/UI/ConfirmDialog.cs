using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Modal confirmation dialog for critical actions (e.g. overwriting save file on New Game).
    /// </summary>
    public class ConfirmDialog : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private TMP_Text confirmButtonText;
        [SerializeField] private TMP_Text cancelButtonText;

        [Header("Navigator")]
        [SerializeField] private MenuNavigator navigator;

        public event Action OnConfirmed;
        public event Action OnCancelled;

        private void Awake()
        {
            if (confirmButton != null)
            {
                confirmButton.onClick.AddListener(() =>
                {
                    gameObject.SetActive(false);
                    OnConfirmed?.Invoke();
                });
            }

            if (cancelButton != null)
            {
                cancelButton.onClick.AddListener(() =>
                {
                    gameObject.SetActive(false);
                    OnCancelled?.Invoke();
                });
            }

            if (navigator != null)
            {
                navigator.OnBackTriggered += () =>
                {
                    gameObject.SetActive(false);
                    OnCancelled?.Invoke();
                };
            }
        }

        public void Show(string title, string message, Action onConfirm, Action onCancel = null,
            string confirmLabel = "YA, MULAI BARU", string cancelLabel = "BATAL")
        {
            if (titleText != null) titleText.text = title;
            if (messageText != null) messageText.text = message;
            if (confirmButtonText != null) confirmButtonText.text = confirmLabel;
            if (cancelButtonText != null) cancelButtonText.text = cancelLabel;

            OnConfirmed = onConfirm;
            OnCancelled = onCancel;

            gameObject.SetActive(true);

            // Default focus to Cancel button (index 0) for safety against accidental confirmation
            if (navigator != null)
            {
                navigator.SelectFirstValidButton(0);
            }
        }
    }
}
