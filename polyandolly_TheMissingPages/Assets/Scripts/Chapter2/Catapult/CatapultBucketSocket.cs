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
        private Camera[] _camBuffer;

        private void Awake()
        {
            useGUILayout = false;
            if (catapult == null)
            {
                catapult = GetComponentInParent<CatapultController>() ?? FindAnyObjectByType<CatapultController>();
            }

            if (snapPoint == null)
            {
                snapPoint = transform;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            }

            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            CreateWorldPromptBadge();
        }

        private void OnEnable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Register(this);
        }

        private void OnDisable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Unregister(this);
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

            var tmp = _worldPromptObj.AddComponent<TMPro.TextMeshPro>();
            var fontAsset = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/Fredoka SDF")
                ?? Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null) tmp.font = fontAsset;

            tmp.text = "OLLY: [F] / [RB]\nPASANG PELURU";
            tmp.fontSize = 3.6f;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = new Color(0.2f, 1f, 0.7f); // Neon Cyan
            tmp.rectTransform.sizeDelta = new Vector2(4.5f, 1.5f);

            _worldPromptObj.SetActive(false);
        }

        private void Update()
        {
            if (catapult == null)
            {
                catapult = GetComponentInParent<CatapultController>() ?? FindAnyObjectByType<CatapultController>();
            }

            if (catapult != null && (catapult.IsLoaded || catapult.IsFiring))
            {
                SetReadyState(false, null);
                return;
            }

            // 1. Deteksi apakah Olly sedang membawa CatapultBoulder di dekat mangkuk
            var tk = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            CatapultBoulder candidate = null;

            if (tk != null && tk.IsHoldingObject && tk.HeldRigidbody != null)
            {
                // Pastikan OLLY yang sedang membawa batu ini berada di dekat mangkuk ketapel
                float ollyDistToSocket = Vector3.Distance(transform.position, tk.transform.position);
                if (ollyDistToSocket <= 4.5f)
                {
                    var boulder = tk.HeldRigidbody.GetComponent<CatapultBoulder>() ?? tk.HeldRigidbody.GetComponentInParent<CatapultBoulder>();
                    if (boulder != null && boulder.State == BoulderState.Loose)
                    {
                        Vector3 targetPos = snapPoint != null ? snapPoint.position : transform.position;
                        float dist = Vector3.Distance(targetPos, boulder.transform.position);
                        if (dist <= detectionRadius)
                        {
                            candidate = boulder;
                        }
                    }
                }
            }

            if (candidate != null)
            {
                SetReadyState(true, candidate);

                // Cek input konfirmasi snapping [RB] atau Keyboard Olly [F]
                if (CheckSnapInputPressed())
                {
                    ConfirmSnap();
                }
            }
            else
            {
                SetReadyState(false, null);
            }

            // Billboard prompt ke kamera Olly (split-screen aware)
            if (IsReadyToSnap && _worldPromptObj != null && _worldPromptObj.activeSelf)
            {
                Camera cam = GetActiveCameraForPrompt();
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
            // Gamepad Olly (HANYA Gamepad 2 / Player 2, atau Gamepad 1 HANYA jika bermain solo sebagai Olly)
            if (Gamepad.all.Count > 1)
            {
                var pad2 = Gamepad.all[1];
                if (pad2 != null && (pad2.buttonNorth.wasPressedThisFrame || pad2.buttonWest.wasPressedThisFrame || pad2.buttonSouth.wasPressedThisFrame)) return true;
            }
            else if (Gamepad.all.Count == 1)
            {
                if (PolyAndOlly.Core.GameData.SelectedPlayerType == PlayerType.Olly)
                {
                    if (Gamepad.all[0].buttonNorth.wasPressedThisFrame || Gamepad.all[0].buttonWest.wasPressedThisFrame || Gamepad.all[0].buttonSouth.wasPressedThisFrame) return true;
                }
            }

            // Keyboard Olly HANYA: [F] (Telekinesis Action).
            // Enter dipatenkan untuk Lompat Olly, sehingga F dipatenkan untuk aksi Telekinesis & Pasang Peluru!
            if (Keyboard.current != null)
            {
                if (Keyboard.current.fKey.wasPressedThisFrame)
                {
                    return true;
                }
            }



            return false;
        }

        /// <summary>
        /// Mengeksekusi penempelan peluru batu ke mangkuk ketapel.
        /// </summary>
        public void ConfirmSnap()
        {
            if (catapult == null)
            {
                catapult = GetComponentInParent<CatapultController>() ?? FindAnyObjectByType<CatapultController>();
            }

            if (_candidateBoulder == null || catapult == null || catapult.IsLoaded || catapult.IsFiring) return;

            CatapultBoulder boulderToLoad = _candidateBoulder;
            SetReadyState(false, null);

            // Lepaskan dari telekinesis Olly secara bersih (dengan cooldown snap)
            var tk = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            var rb = boulderToLoad.GetComponent<Rigidbody>();
            if (tk != null && rb != null)
            {
                tk.NotifyObjectSnapped(rb);
            }

            // Masukkan ke ketapel dengan animasi snap halus
            catapult.LoadBoulder(boulderToLoad);

            if (audioSource != null && snapSound != null)
            {
                audioSource.PlayOneShot(snapSound);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Auto-load dinonaktifkan: Amunisi hanya dapat dipasang saat Olly menekan [F] di dekat mangkuk ketapel.
        }

        #region Split-Screen Multi-Camera Aware Prompt Badge (Chapter 1 Style)

        private static GUIStyle _promptBoxStyle;
        private static GUIStyle _promptTextStyle;

        private void OnGUI()
        {
            if (!IsReadyToSnap) return;

            Vector3 worldPos = (snapPoint != null ? snapPoint.position : transform.position) + promptOffset;

            int camCount = PolyAndOlly.Core.RuntimeEntityRegistry.GetActiveCameras(ref _camBuffer);
            for (int i = 0; i < camCount; i++)
            {
                Camera cam = _camBuffer[i];
                if (cam == null || !cam.isActiveAndEnabled) continue;

                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                if (screenPos.z <= 0.1f) continue;

                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;

                InitStylesIfNeeded();

                float guiX = screenPos.x;
                float guiY = Screen.height - screenPos.y;

                float badgeWidth = 230f;
                float badgeHeight = 36f;
                Rect badgeRect = new Rect(guiX - badgeWidth * 0.5f, guiY - badgeHeight * 0.5f, badgeWidth, badgeHeight);

                GUI.Box(badgeRect, GUIContent.none, _promptBoxStyle);
                GUI.Label(badgeRect, "🎮 OLLY: <b>[RB]</b> / <b>[F]</b> PASANG PELURU", _promptTextStyle);
            }
        }

        private Camera GetActiveCameraForPrompt()
        {
            return PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayerCamera(true);
        }

        private void InitStylesIfNeeded()
        {
            if (_promptBoxStyle == null)
            {
                _promptBoxStyle = new GUIStyle(GUI.skin.box);
                Texture2D bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.06f, 0.10f, 0.20f, 0.92f));
                bgTex.Apply();
                _promptBoxStyle.normal.background = bgTex;
            }

            if (_promptTextStyle == null)
            {
                _promptTextStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    richText = true
                };
                _promptTextStyle.normal.textColor = new Color(0.2f, 1f, 0.7f);
            }
        }

        #endregion
    }
}
