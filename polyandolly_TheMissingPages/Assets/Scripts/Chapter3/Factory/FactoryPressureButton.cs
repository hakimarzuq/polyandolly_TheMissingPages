using UnityEngine;

namespace Chapter3.Factory
{
    /// <summary>
    /// Tombol injak untuk aktivasi pabrik (Player 1 & Player 2).
    /// </summary>
    public class FactoryPressureButton : MonoBehaviour
    {
        [Header("Button Config")]
        [SerializeField] private int playerNumber = 1;
        [SerializeField] private FactoryActivationManager activationManager;
        [SerializeField] private Transform buttonCap;
        [SerializeField] private float pressDepth = 0.15f;

        private Vector3 _initialCapPos;
        private int _playerCount = 0;

        private void Awake()
        {
            if (buttonCap != null) _initialCapPos = buttonCap.localPosition;
            if (activationManager == null) activationManager = FindAnyObjectByType<FactoryActivationManager>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _playerCount++;
                UpdateButtonState();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _playerCount = Mathf.Max(0, _playerCount - 1);
                UpdateButtonState();
            }
        }

        private void UpdateButtonState()
        {
            bool isPressed = _playerCount > 0;

            if (buttonCap != null)
            {
                buttonCap.localPosition = isPressed ? _initialCapPos - Vector3.up * pressDepth : _initialCapPos;
            }

            if (activationManager != null)
            {
                if (playerNumber == 1) activationManager.SetPlayer1Button(isPressed);
                else activationManager.SetPlayer2Button(isPressed);
            }
        }
    }
}
