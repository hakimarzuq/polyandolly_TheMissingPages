using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.Painting
{
    /// <summary>
    /// Pintu garasi besi pabrik yang menggulung ke atas (Rolling Shutter Door).
    /// Terbuka saat proses pengecatan rumah selesai, membuka jalan keluar pabrik.
    /// </summary>
    public class RollingGarageDoor : MonoBehaviour
    {
        [Header("Door Mechanical Parts")]
        [SerializeField] private Transform doorSlats;     // Panel-panel pintu besi
        [SerializeField] private Transform topDrumRoller; // Silinder penggulung atas
        [SerializeField] private bool rotateDrumRoller = false; // Jika false, pintu hanya meluncur lurus ke atas tanpa memutar drum
        [SerializeField] private float rollUpHeight = 6.0f;
        [SerializeField] private float rollSpeed = 2.5f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip garageMotorSound;
        [SerializeField] private AudioClip doorOpenCompleteSound;

        [Header("Events")]
        [SerializeField] private bool autoOpenOnPaintingCompleted = true;
        public UnityEvent OnDoorFullyOpened;

        public bool IsOpen => _isOpen;

        private bool _isOpen = false;
        private Vector3 _initialSlatsPos;

        private void OnEnable()
        {
            if (autoOpenOnPaintingCompleted)
            {
                var dippingCrane = FindAnyObjectByType<PaintingCraneDipping>();
                if (dippingCrane != null) dippingCrane.OnPaintingCompleted.AddListener(OpenDoor);
            }
        }

        private void OnDisable()
        {
            if (autoOpenOnPaintingCompleted)
            {
                var dippingCrane = FindAnyObjectByType<PaintingCraneDipping>();
                if (dippingCrane != null) dippingCrane.OnPaintingCompleted.RemoveListener(OpenDoor);
            }
        }

        private void Awake()
        {
            if (doorSlats != null) _initialSlatsPos = doorSlats.localPosition;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        public void OpenDoor()
        {
            if (_isOpen) return;
            StartCoroutine(RollUpRoutine());
        }

        private IEnumerator RollUpRoutine()
        {
            _isOpen = true;

            if (audioSource != null && garageMotorSound != null)
            {
                audioSource.clip = garageMotorSound;
                audioSource.loop = true;
                audioSource.Play();
            }

            if (doorSlats != null)
            {
                Vector3 startPos = _initialSlatsPos;
                Vector3 endPos = _initialSlatsPos + Vector3.up * rollUpHeight;
                float duration = rollUpHeight / rollSpeed;
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);

                    doorSlats.localPosition = Vector3.Lerp(startPos, endPos, t);

                    // Putar silinder drum penggulung atas hanya jika diizinkan
                    if (rotateDrumRoller && topDrumRoller != null)
                    {
                        topDrumRoller.Rotate(360f * Time.deltaTime, 0f, 0f);
                    }

                    yield return null;
                }

                doorSlats.localPosition = endPos;
            }

            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
                if (doorOpenCompleteSound != null)
                {
                    audioSource.PlayOneShot(doorOpenCompleteSound);
                }
            }

            Debug.Log("[RollingGarageDoor] PINTU GARASI ROLL PABRIK TELAH TERBUKA PENUH! JALUR KELUAR MENUJU LADANG TERBUKA.");
            OnDoorFullyOpened?.Invoke();
        }
    }
}
