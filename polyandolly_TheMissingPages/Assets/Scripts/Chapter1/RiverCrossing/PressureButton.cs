using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter1.RiverCrossing
{
    /// <summary>
    /// Logika tombol injak pegas (Pressure Button).
    /// Mendeteksi kehadiran pemain (co-op), bergerak turun sedikit saat ditekan,
    /// membunyikan suara klik, dan memancarkan event state.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PressureButton : MonoBehaviour
    {
        [Header("Visual Feedback")]
        [Tooltip("Transform bagian tombol yang bergerak turun.")]
        [SerializeField] private Transform buttonCap;

        [Tooltip("Seberapa dalam tombol tertekan ke bawah.")]
        [SerializeField] private float pressDepth = 0.12f;

        [Tooltip("Kecepatan transisi naik/turun tombol.")]
        [SerializeField] private float moveSpeed = 8f;

        [Header("Detection Settings")]
        [Tooltip("Tag objek yang dapat memicu tombol (misal 'Player').")]
        [SerializeField] private string targetTag = "Player";

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pressSound;
        [SerializeField] private AudioClip releaseSound;

        [Header("Events")]
        [Tooltip("Dipanggil saat status tombol berubah (true = tertekan, false = terlepas).")]
        public UnityEvent<bool> OnPressedStateChanged;

        public bool IsPressed { get; private set; }

        private Vector3 _unpressedLocalPos;
        private Vector3 _pressedLocalPos;
        private readonly HashSet<Collider> _occupants = new HashSet<Collider>();

        private void Awake()
        {
            if (buttonCap == null)
            {
                buttonCap = transform;
            }

            _unpressedLocalPos = buttonCap.localPosition;
            _pressedLocalPos = _unpressedLocalPos - new Vector3(0f, pressDepth, 0f);

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
        }

        private void Update()
        {
            Vector3 targetPos = IsPressed ? _pressedLocalPos : _unpressedLocalPos;
            buttonCap.localPosition = Vector3.MoveTowards(buttonCap.localPosition, targetPos, moveSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsValidTarget(other)) return;

            _occupants.Add(other);
            UpdateState();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsValidTarget(other)) return;

            _occupants.Remove(other);
            UpdateState();
        }

        private bool IsValidTarget(Collider col)
        {
            return string.IsNullOrEmpty(targetTag) || col.CompareTag(targetTag);
        }

        private void UpdateState()
        {
            bool shouldBePressed = _occupants.Count > 0;

            if (shouldBePressed != IsPressed)
            {
                IsPressed = shouldBePressed;
                PlaySound(IsPressed ? pressSound : releaseSound);
                OnPressedStateChanged?.Invoke(IsPressed);
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        private void OnValidate()
        {
            if (pressDepth < 0f) pressDepth = 0f;
            if (moveSpeed < 0.1f) moveSpeed = 0.1f;
        }
    }
}
