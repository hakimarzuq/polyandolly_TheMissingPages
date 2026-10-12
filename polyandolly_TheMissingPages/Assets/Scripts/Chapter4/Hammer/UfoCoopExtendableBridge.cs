using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.Hammer
{
    /// <summary>
    /// Jembatan balok modular yang memanjang keluar saat Player 2 yang berhasil
    /// melakukan double jump melewati rintangan palu menginjak tombol di tebing seberang.
    /// Memungkinkan Player 1 (single jump) untuk menyeberang dengan aman.
    /// </summary>
    public class UfoCoopExtendableBridge : MonoBehaviour
    {
        [Header("Bridge Slabs")]
        [SerializeField] private List<Transform> bridgeSlabs = new List<Transform>();
        [SerializeField] private Vector3 retractedOffset = new Vector3(0f, -6f, 0f);
        [SerializeField] private float extendSpeed = 3f;

        [Header("Pressure Button Visual")]
        [SerializeField] private Transform buttonCap;
        [SerializeField] private Renderer buttonRenderer;
        [SerializeField] private Color normalColor = Color.cyan;
        [SerializeField] private Color activatedColor = Color.green;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip bridgeExtendSound;

        private readonly List<Vector3> _extendedPositions = new List<Vector3>();
        private readonly List<Vector3> _retractedPositions = new List<Vector3>();
        private bool _isExtended = false;

        public bool IsExtended => _isExtended;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            _extendedPositions.Clear();
            _retractedPositions.Clear();

            foreach (var slab in bridgeSlabs)
            {
                if (slab != null)
                {
                    Vector3 extPos = slab.localPosition;
                    Vector3 retPos = extPos + retractedOffset;
                    _extendedPositions.Add(extPos);
                    _retractedPositions.Add(retPos);

                    // Awalnya tersembunyi/ditarik ke bawah
                    slab.localPosition = retPos;
                }
            }

            if (buttonRenderer != null) buttonRenderer.material.color = normalColor;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isExtended) return;

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                ExtendBridge();
            }
        }

        public void ExtendBridge()
        {
            if (_isExtended) return;
            _isExtended = true;

            if (buttonCap != null) buttonCap.localPosition -= Vector3.up * 0.12f;
            if (buttonRenderer != null) buttonRenderer.material.color = activatedColor;

            if (audioSource != null && bridgeExtendSound != null)
            {
                audioSource.PlayOneShot(bridgeExtendSound);
            }

            StartCoroutine(ExtendBridgeRoutine());
        }

        private IEnumerator ExtendBridgeRoutine()
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0.5f, 6f / extendSpeed);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                t = t * t * (3f - 2f * t); // Smoothstep

                for (int i = 0; i < bridgeSlabs.Count; i++)
                {
                    if (bridgeSlabs[i] != null && i < _extendedPositions.Count)
                    {
                        bridgeSlabs[i].localPosition = Vector3.Lerp(_retractedPositions[i], _extendedPositions[i], t);
                    }
                }

                yield return null;
            }

            for (int i = 0; i < bridgeSlabs.Count; i++)
            {
                if (bridgeSlabs[i] != null && i < _extendedPositions.Count)
                {
                    bridgeSlabs[i].localPosition = _extendedPositions[i];
                }
            }

            Debug.Log("[UfoBridge] Jembatan balok co-op SELESAI DIBENTANGKAN! Player 1 dapat menyeberang.");
        }
    }
}
