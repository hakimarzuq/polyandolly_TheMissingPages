using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.Scanner
{
    /// <summary>
    /// Tombol injak pemindai yang ditempatkan di luar Tabung Scanner.
    /// Ketika diinjak oleh Player 2, akan memicu pemindaian pada pemain yang ada di dalam tabung.
    /// </summary>
    public class UfoScannerPressureButton : MonoBehaviour
    {
        [Header("Target Capsule")]
        [SerializeField] private UfoScannerCapsule targetCapsule;

        [Header("Button Visual")]
        [SerializeField] private Transform buttonCap;
        [SerializeField] private float pressDepth = 0.15f;
        [SerializeField] private Renderer buttonRenderer;
        [SerializeField] private Color normalColor = Color.cyan;
        [SerializeField] private Color pressedColor = Color.green;

        private Vector3 _initialLocalPos;
        private readonly HashSet<Collider> _occupants = new HashSet<Collider>();

        private void Awake()
        {
            if (buttonCap != null) _initialLocalPos = buttonCap.localPosition;
            if (buttonRenderer != null) buttonRenderer.material.color = normalColor;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player") || other.GetComponent<Rigidbody>() != null)
            {
                _occupants.Add(other);
                if (_occupants.Count == 1)
                {
                    OnButtonPressed();
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            _occupants.Remove(other);
            if (_occupants.Count == 0)
            {
                OnButtonReleased();
            }
        }

        private void OnButtonPressed()
        {
            if (buttonCap != null) buttonCap.localPosition = _initialLocalPos - Vector3.up * pressDepth;
            if (buttonRenderer != null) buttonRenderer.material.color = pressedColor;

            if (targetCapsule != null)
            {
                targetCapsule.TriggerScan();
            }
        }

        private void OnButtonReleased()
        {
            if (buttonCap != null) buttonCap.localPosition = _initialLocalPos;
            if (buttonRenderer != null) buttonRenderer.material.color = normalColor;
        }
    }
}
