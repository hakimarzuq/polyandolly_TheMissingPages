using UnityEngine;
using Chapter1.Common;

namespace Chapter3.CapsuleRide
{
    /// <summary>
    /// Tombol injak bentuk geometri 3D (8 Tombol: 4 di Start Station & 4 di End Station).
    /// Mengontrol pembukaan gerbang rintangan palang berputar yang bersesuaian.
    /// </summary>
    public class ShapePressureButton : MonoBehaviour
    {
        [Header("Shape Config")]
        [SerializeField] private GeometryShapeType shapeType = GeometryShapeType.Square;
        [SerializeField] private RotatingBarrierGate linkedGate;

        [Header("Visual & Press Feedback")]
        [SerializeField] private Transform buttonCap;
        [SerializeField] private float pressDepth = 0.12f;
        [SerializeField] private TextMesh shapeLabelText;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip buttonClickSound;

        public GeometryShapeType ShapeType => shapeType;

        private Vector3 _initialCapPos;
        private int _playerCount = 0;
        private bool _isPressed = false;

        private void Awake()
        {
            if (buttonCap != null) _initialCapPos = buttonCap.localPosition;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            if (shapeLabelText != null)
            {
                shapeLabelText.text = shapeType.ToString();
            }
        }

        public void SetLinkedGate(RotatingBarrierGate gate)
        {
            linkedGate = gate;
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
            bool pressed = _playerCount > 0;
            if (_isPressed == pressed) return;
            _isPressed = pressed;

            if (buttonCap != null)
            {
                buttonCap.localPosition = _isPressed ? _initialCapPos - Vector3.up * pressDepth : _initialCapPos;
            }

            if (buttonClickSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(buttonClickSound);
            }

            if (linkedGate != null)
            {
                linkedGate.SetOpen(_isPressed);
            }

            Debug.Log($"[ShapeButton] Tombol '{shapeType}' status: {(_isPressed ? "DIINJAK -> GERBANG DIBUKA" : "DILEPAS -> GERBANG DITUTUP")}");
        }
    }
}
