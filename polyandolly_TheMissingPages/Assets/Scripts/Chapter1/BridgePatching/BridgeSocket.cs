using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Chapter1.Common;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;

namespace Chapter1.BridgePatching
{
    /// <summary>
    /// Slot / lubang pada jembatan yang menunggu batu geometri yang sesuai.
    /// Mendukung deteksi proximity yang akurat (tidak bergantung pada physics trigger)
    /// dan konfirmasi tombol [RB] sebelum snapping.
    /// Jika pemain batal, batu dapat diambil kembali dan slot akan terbuka lagi.
    /// </summary>
    public class BridgeSocket : MonoBehaviour
    {
        [Header("Socket Configuration")]
        [Tooltip("Jenis bentuk geometri yang harus dipasang ke lubang ini.")]
        [SerializeField] private GeometryShapeType expectedShape;

        [Tooltip("Titik penempatan tepat batu saat terpasang (defaults to transform ini).")]
        [SerializeField] private Transform snapPoint;

        [Header("Visual & Audio Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapSound;
        [SerializeField] private GameObject outlineHighlight;

        [Header("Floating Prompt UI")]
        [Tooltip("Offset ketinggian UI prompt di atas socket.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.1f, 0f);

        [Header("Detection Range")]
        [Tooltip("Jarak deteksi horizontal maksimum saat membawa batu geometri (meter).")]
        [SerializeField] private float horizontalDetectionRadius = 1.2f;

        [Tooltip("Jarak deteksi vertikal maksimum saat membawa batu geometri (meter).")]
        [SerializeField] private float verticalDetectionRange = 3.0f;

        [Header("Events")]
        public UnityEvent<BridgeSocket> OnSocketFilled;
        public UnityEvent<BridgeSocket> OnSocketUnfilled;

        public GeometryShapeType ExpectedShape => expectedShape;
        public Transform SnapPoint => snapPoint != null ? snapPoint : transform;
        public bool IsFilled { get; private set; }
        public bool IsReadyToSnap { get; private set; }
        public GeometricStone CurrentStone { get; private set; }
        public bool IsCorrectlyFilled => IsFilled && CurrentStone != null && CurrentStone.ShapeType == expectedShape;

        private GeometricStone _candidateStone;
        private GameObject _worldPromptObj;
        private bool _hasExitedSinceDetach = true;

        // Custom GUI styles cached
        private GUIStyle _promptBoxStyle;
        private GUIStyle _promptTextStyle;

        private void Awake()
        {
            if (snapPoint == null)
            {
                snapPoint = transform;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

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

            var tmp = _worldPromptObj.AddComponent<TMPro.TextMeshPro>();
            tmp.text = "[RB] SNAP";
            tmp.fontSize = 4.2f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = new Color(0.2f, 1f, 0.7f); // Neon Cyan
            var rt = tmp.rectTransform;
            if (rt != null) rt.sizeDelta = new Vector2(4f, 2f);

            _worldPromptObj.SetActive(false);
        }

        private void Update()
        {
            if (IsFilled)
            {
                SetReadyState(false, null);
                return;
            }

            // 1. Deteksi Proximity dengan Objek Geometri yang Sedang Dipegang Olly
            var telekinesis = OllyTelekinesis.Instance ?? FindAnyObjectByType<OllyTelekinesis>();
            GeometricStone candidateStone = null;

            if (telekinesis != null && telekinesis.IsHoldingObject && telekinesis.HeldRigidbody != null)
            {
                var stone = telekinesis.HeldRigidbody.GetComponent<GeometricStone>() ?? telekinesis.HeldRigidbody.GetComponentInParent<GeometricStone>();
                if (stone != null && !stone.IsSnapped)
                {
                    Vector3 targetSnapPos = SnapPoint.position;
                    Vector3 stonePos = stone.transform.position;

                    float horizDist = Vector2.Distance(new Vector2(targetSnapPos.x, targetSnapPos.z), new Vector2(stonePos.x, stonePos.z));
                    float vertDist = Mathf.Abs(targetSnapPos.y - stonePos.y);

                    bool isInsideSnapBox = (horizDist <= horizontalDetectionRadius && vertDist <= verticalDetectionRange);

                    if (!isInsideSnapBox)
                    {
                        // Pemain telah menggerakkan batu geometri menjauh / keluar dari kotak snap
                        _hasExitedSinceDetach = true;
                    }

                    // Opsi snap hanya muncul jika batu sudah pernah dikeluarkan dari kotak snap setelah dilepas
                    if (_hasExitedSinceDetach && isInsideSnapBox)
                    {
                        candidateStone = stone;
                    }
                }
            }
            else
            {
                // Jika sedang tidak memegang batu, socket siap jika batu lain didekatkan
                _hasExitedSinceDetach = true;
            }

            if (candidateStone != null)
            {
                SetReadyState(true, candidateStone);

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

            // Billboard world prompt ke kamera
            if (IsReadyToSnap && _worldPromptObj != null && _worldPromptObj.activeSelf)
            {
                Camera cam = GetActiveCameraForPrompt();
                if (cam != null)
                {
                    _worldPromptObj.transform.rotation = cam.transform.rotation;
                }
            }
        }

        private string GetPromptKeyName()
        {
            var olly = Object.FindAnyObjectByType<OllyController>();
            string key = PlayerActionMapping.GetActionKeyName(ActionPromptType.TelekinesisGrab, olly);
            return string.IsNullOrEmpty(key) ? "RB" : key;
        }

        private void SetReadyState(bool ready, GeometricStone candidate)
        {
            IsReadyToSnap = ready;
            _candidateStone = candidate;

            if (_worldPromptObj != null)
            {
                if (_worldPromptObj.activeSelf != ready)
                {
                    _worldPromptObj.SetActive(ready);
                }
                if (ready)
                {
                    var tmp = _worldPromptObj.GetComponent<TMPro.TextMeshPro>();
                    if (tmp != null) tmp.text = $"[{GetPromptKeyName()}] SNAP";
                }
            }
        }

        private bool CheckSnapInputPressed()
        {
            var olly = Object.FindAnyObjectByType<OllyController>();
            if (olly != null)
            {
                InputSourceType src = olly.GetEffectiveInputSource();
                Gamepad pad = olly.GetEffectiveGamepad();
                if (PlayerActionMapping.IsTelekinesisTogglePressed(src, pad) || PlayerActionMapping.IsInteractPressed(src, pad))
                {
                    return true;
                }
            }

            // 1. Gamepad Right Shoulder [RB]
            Gamepad rawPad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            if (rawPad != null && rawPad.rightShoulder.wasPressedThisFrame)
            {
                return true;
            }

            // 2. Keyboard [E] / [F]
            if (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Mengisi socket secara instan dengan batu geometri tanpa animasi (untuk pemulihan checkpoint).
        /// </summary>
        public void ForceSnapImmediate(GeometricStone stone)
        {
            if (IsFilled || stone == null) return;
            IsFilled = true;
            CurrentStone = stone;
            SetReadyState(false, null);
            if (outlineHighlight != null) outlineHighlight.SetActive(false);
            if (_worldPromptObj != null) _worldPromptObj.SetActive(false);
            stone.ForceSnapImmediate(SnapPoint);
            OnSocketFilled?.Invoke(this);
        }

        /// <summary>
        /// Mengeksekusi penempelan batu ke lubang jembatan.
        /// </summary>
        public void ConfirmSnap()
        {
            if (IsFilled || _candidateStone == null) return;

            GeometricStone stoneToSnap = _candidateStone;
            SetReadyState(false, null);
            IsFilled = true;
            _hasExitedSinceDetach = true;
            CurrentStone = stoneToSnap;

            // Sembunyikan zona merah
            if (outlineHighlight != null)
            {
                outlineHighlight.SetActive(false);
            }

            // Lepaskan dari telekinesis Olly dengan notifikasi snap khusus (cooldown agar tidak langsung terangkat lagi)
            var telekinesis = OllyTelekinesis.Instance ?? FindAnyObjectByType<OllyTelekinesis>();
            if (telekinesis != null)
            {
                telekinesis.NotifyObjectSnapped(stoneToSnap.GetComponent<Rigidbody>());
            }

            // Lakukan snap animasi
            stoneToSnap.SnapToSocket(SnapPoint, () =>
            {
                PlaySnapSound();
                OnSocketFilled?.Invoke(this);
            });
        }

        /// <summary>
        /// Membuka kembali socket jika batu diambil kembali oleh pemain.
        /// </summary>
        public void Unfill()
        {
            if (!IsFilled) return;

            IsFilled = false;
            CurrentStone = null;
            _hasExitedSinceDetach = false; // Kunci agar opsi snap tidak langsung muncul sebelum batu digerakkan menjauh
            SetReadyState(false, null);

            // Munculkan kembali zona merah (opsi snapping terbuka lagi)
            if (outlineHighlight != null)
            {
                outlineHighlight.SetActive(true);
            }

            OnSocketUnfilled?.Invoke(this);
        }

        private void PlaySnapSound()
        {
            if (audioSource != null && snapSound != null)
            {
                audioSource.PlayOneShot(snapSound);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsFilled ? Color.green : (IsReadyToSnap ? Color.magenta : Color.yellow);
            Vector3 pos = SnapPoint != null ? SnapPoint.position : transform.position;
            Gizmos.DrawWireCube(pos, Vector3.one * 0.5f);
        }

        #region Multi-Camera Aware OnGUI Badge

        private void OnGUI()
        {
            if (!IsReadyToSnap) return;

            Vector3 worldPos = SnapPoint.position + promptOffset;

            // Dukungan Split-Screen: periksa semua kamera aktif (Poly Camera dan Olly Camera)
            foreach (Camera cam in Camera.allCameras)
            {
                if (cam == null || !cam.isActiveAndEnabled) continue;

                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                if (screenPos.z <= 0.1f) continue;

                // Pastikan berada di dalam viewport kamera ini
                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;

                InitStylesIfNeeded();

                float guiX = screenPos.x;
                float guiY = Screen.height - screenPos.y;

                float badgeWidth = 130f;
                float badgeHeight = 36f;
                Rect badgeRect = new Rect(guiX - badgeWidth * 0.5f, guiY - badgeHeight * 0.5f, badgeWidth, badgeHeight);

                GUI.Box(badgeRect, GUIContent.none, _promptBoxStyle);
                GUI.Label(badgeRect, $"🎮 <b>[{GetPromptKeyName()}]</b> SNAP", _promptTextStyle);
            }
        }

        private Camera GetActiveCameraForPrompt()
        {
            GameObject ollyCam = GameObject.Find("Olly Camera");
            if (ollyCam != null)
            {
                var c = ollyCam.GetComponent<Camera>();
                if (c != null && c.isActiveAndEnabled) return c;
            }

            return Camera.main;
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
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
                _promptTextStyle.normal.textColor = new Color(0.2f, 1.0f, 0.75f);
            }
        }

        #endregion
    }
}
