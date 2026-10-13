using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;

namespace Chapter2.Catapult
{
    /// <summary>
    /// Trigger penerima peluru batu di mangkuk pelontar ketapel.
    /// Mengadopsi logic snapping Chapter 1:
    /// - Mendeteksi batu CatapultBoulder yang dibawa Olly (Telekinesis).
    /// - Menampilkan prompt billboard 3D [RB] SNAP.
    /// - Snapping terkonfirmasi saat Olly menekan [RB] / [E] atau menjatuhkan batu ke soket.
    /// - Memanggil NotifyObjectSnapped dengan cooldown agar tidak langsung terangkat kembali.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CatapultBucketSocket : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CatapultController catapult;
        [SerializeField] private Transform snapPoint;

        [Header("Detection Settings")]
        [Tooltip("Jarak deteksi Olly membawa batu ke mangkuk ketapel (meter).")]
        [SerializeField] private float detectionRadius = 3.0f;
        [Tooltip("Offset ketinggian UI prompt di atas mangkuk.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.8f, 0f);

        [Header("Audio Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapSound;

        public bool IsReadyToSnap { get; private set; }
        public CatapultBoulder CandidateBoulder => _candidateBoulder;

        private CatapultBoulder _candidateBoulder;
        private GameObject _worldPromptObj;

        private void Awake()
        {
            if (catapult == null)
            {
                catapult = GetComponentInParent<CatapultController>();
            }

            if (snapPoint == null)
            {
                snapPoint = transform;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            CreateWorldPromptBadge();
        }

        private void CreateWorldPromptBadge()
        {
            Transform existing = transform.Find("Prompt_Snap_RB");
            if (existing != null)
            {
                _worldPromptObj = existing.gameObject;
                _worldPromptObj.SetActive(false);
                return;
            }

            _worldPromptObj = new GameObject("Prompt_Snap_RB");
            _worldPromptObj.transform.SetParent(transform, false);
            _worldPromptObj.transform.localPosition = promptOffset;

            var tm = _worldPromptObj.AddComponent<TextMesh>();
            tm.text = "[RB] SNAP PELURU";
            tm.fontSize = 32;
            tm.characterSize = 0.08f;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.2f, 1f, 0.7f); // Neon Cyan

            _worldPromptObj.SetActive(false);
        }

        private void Update()
        {
            if (catapult != null && (catapult.IsLoaded || catapult.IsFiring))
            {
                SetReadyState(false, null);
                return;
            }

            // 1. Deteksi apakah Olly sedang membawa CatapultBoulder di dekat mangkuk
            var tk = OllyTelekinesis.Instance ?? FindAnyObjectByType<OllyTelekinesis>();
            CatapultBoulder candidate = null;

            if (tk != null && tk.IsHoldingObject && tk.HeldRigidbody != null)
            {
                var boulder = tk.HeldRigidbody.GetComponent<CatapultBoulder>() ?? tk.HeldRigidbody.GetComponentInParent<CatapultBoulder>();
                if (boulder != null && boulder.State == BoulderState.Loose)
                {
                    float dist = Vector3.Distance(transform.position, boulder.transform.position);
                    if (dist <= detectionRadius)
                    {
                        candidate = boulder;
                    }
                }
            }

            if (candidate != null)
            {
                SetReadyState(true, candidate);

                // Cek input konfirmasi snapping [RB] atau Keyboard [E]
                if (CheckSnapInputPressed())
                {
                    ConfirmSnap();
                }
            }
            else
            {
                SetReadyState(false, null);
            }

            // Billboard prompt ke kamera utama
            if (IsReadyToSnap && _worldPromptObj != null && _worldPromptObj.activeSelf)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    _worldPromptObj.transform.rotation = cam.transform.rotation;
                }
            }
        }

        private void SetReadyState(bool ready, CatapultBoulder boulder)
        {
            IsReadyToSnap = ready;
            _candidateBoulder = boulder;

            if (_worldPromptObj != null && _worldPromptObj.activeSelf != ready)
            {
                _worldPromptObj.SetActive(ready);
            }
        }

        private bool CheckSnapInputPressed()
        {
            Gamepad pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            if (pad != null && pad.rightShoulder.wasPressedThisFrame) return true;

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) return true;

            return false;
        }

        /// <summary>
        /// Mengeksekusi penempelan peluru batu ke mangkuk ketapel.
        /// </summary>
        public void ConfirmSnap()
        {
            if (_candidateBoulder == null || catapult == null || catapult.IsLoaded || catapult.IsFiring) return;

            CatapultBoulder boulderToLoad = _candidateBoulder;
            SetReadyState(false, null);

            // Lepaskan dari telekinesis Olly secara bersih
            var tk = OllyTelekinesis.Instance ?? FindAnyObjectByType<OllyTelekinesis>();
            var rb = boulderToLoad.GetComponent<Rigidbody>();
            if (tk != null && rb != null)
            {
                tk.NotifyObjectSnapped(rb);
            }

            // Masukkan ke ketapel
            catapult.LoadBoulder(boulderToLoad);

            if (audioSource != null && snapSound != null)
            {
                audioSource.PlayOneShot(snapSound);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (catapult != null && !catapult.IsLoaded && !catapult.IsFiring)
            {
                var boulder = other.GetComponent<CatapultBoulder>() ?? other.GetComponentInParent<CatapultBoulder>();
                if (boulder != null && boulder.State == BoulderState.Loose)
                {
                    var tk = OllyTelekinesis.Instance ?? FindAnyObjectByType<OllyTelekinesis>();
                    var rb = boulder.GetComponent<Rigidbody>();
                    if (tk != null && rb != null && tk.TargetedRigidbody == rb)
                    {
                        tk.NotifyObjectSnapped(rb);
                    }

                    catapult.LoadBoulder(boulder);
                }
            }
        }
    }
}
