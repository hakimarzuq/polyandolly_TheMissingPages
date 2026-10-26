using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.Painting
{
    /// <summary>
    /// Mengatur animasi cairan cat yang mengisi kolam dari dasar hingga penuh.
    /// </summary>
    public class PaintPoolWaterRise : MonoBehaviour
    {
        [Header("Paint Liquid Visual")]
        [SerializeField] private Transform paintLiquidTransform;
        [SerializeField] private float emptyY = -2.2f;
        [SerializeField] private float fullY = 0.8f;
        [SerializeField] private float fillDuration = 2.5f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip waterFlowSound;

        [Header("Events")]
        public UnityEvent OnPaintPoolFilled;

        public bool IsFull => _isFull;

        private bool _isFull = false;

        private void OnEnable()
        {
            var slider = FindAnyObjectByType<CoopVolumeSlider>();
            if (slider != null) slider.OnTargetVolumeReached.AddListener(StartFillingPool);
        }

        private void OnDisable()
        {
            var slider = FindAnyObjectByType<CoopVolumeSlider>();
            if (slider != null) slider.OnTargetVolumeReached.RemoveListener(StartFillingPool);
        }

        private void Awake()
        {
            if (paintLiquidTransform != null)
            {
                Vector3 p = paintLiquidTransform.localPosition;
                p.y = emptyY;
                paintLiquidTransform.localPosition = p;
                paintLiquidTransform.gameObject.SetActive(false);
            }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        public void StartFillingPool()
        {
            if (_isFull) return;
            StartCoroutine(FillRoutine());
        }

        private IEnumerator FillRoutine()
        {
            if (paintLiquidTransform != null) paintLiquidTransform.gameObject.SetActive(true);

            if (audioSource != null && waterFlowSound != null)
            {
                audioSource.clip = waterFlowSound;
                audioSource.Play();
            }

            float elapsed = 0f;
            Vector3 startPos = paintLiquidTransform != null ? paintLiquidTransform.localPosition : Vector3.zero;
            Vector3 endPos = new Vector3(startPos.x, fullY, startPos.z);

            while (elapsed < fillDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / fillDuration;
                if (paintLiquidTransform != null)
                {
                    paintLiquidTransform.localPosition = Vector3.Lerp(startPos, endPos, t);
                }
                yield return null;
            }

            _isFull = true;
            Debug.Log("[PaintPool] KOLAM CAT TELAH TERISI PENUH! SIAP UNTUK PENGECETAN CELUP.");
            OnPaintPoolFilled?.Invoke();
        }
    }
}
