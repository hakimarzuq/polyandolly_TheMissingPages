using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Chapter1.Common;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using PolyAndOlly.VFX;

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
        [SerializeField] private float horizontalDetectionRadius = 0.65f;

        [Tooltip("Jarak deteksi vertikal maksimum saat membawa batu geometri (meter).")]
        [SerializeField] private float verticalDetectionRange = 0.55f;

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
            var telekinesis = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            GeometricStone candidateStone = null;

            if (telekinesis != null && telekinesis.IsHoldingObject && telekinesis.HeldRigidbody != null)
            {
                var stone = telekinesis.HeldRigidbody.GetComponent<GeometricStone>() ?? telekinesis.HeldRigidbody.GetComponentInParent<GeometricStone>();
                if (stone != null && !stone.IsSnapped && stone.ShapeType == expectedShape)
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
            var olly = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
            string key = PlayerActionMapping.GetActionKeyName(ActionPromptType.TelekinesisGrab, olly);
            return string.IsNullOrEmpty(key) ? "X" : key;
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
            if (PolyAndOlly.Lobby.PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI()) return false;

            var olly = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
            Gamepad activePad = olly != null ? olly.GetEffectiveGamepad() : (Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current);

            // 1. Gamepad: Telekinesis Drop [ButtonNorth / Y] or Pick Up / Interact [ButtonWest / X]
            // JANGAN gunakan buttonSouth (A / Cross / Jump) atau rightShoulder (R1 / Sprint) agar melompat/lari tidak memicu snap!
            if (activePad != null)
            {
                if (activePad.buttonNorth.wasPressedThisFrame || activePad.buttonWest.wasPressedThisFrame)
                {
                    return true;
                }
            }

            // 2. Keyboard: E (Interact) or F / Numpad 0 (Release Telekinesis into hole)
            if (Keyboard.current != null)
            {
                if (Keyboard.current.eKey.wasPressedThisFrame ||
                    Keyboard.current.fKey.wasPressedThisFrame ||
                    Keyboard.current.numpad0Key.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            CheckDroppedStone(other);
        }

        private void OnTriggerStay(Collider other)
        {
            CheckDroppedStone(other);
        }

        private void CheckDroppedStone(Collider other)
        {
            if (IsFilled || other == null) return;

            var stone = other.GetComponent<GeometricStone>() ?? other.GetComponentInParent<GeometricStone>();
            if (stone != null && !stone.IsSnapped && stone.ShapeType == expectedShape)
            {
                // Jika batu dijatuhkan / dilepas tepat di dalam trigger lubang jembatan
                if (!stone.IsHeldByTelekinesis)
                {
                    _candidateStone = stone;
                    ConfirmSnap();
                }
            }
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
            var telekinesis = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            if (telekinesis != null)
            {
                telekinesis.NotifyObjectSnapped(stoneToSnap.GetComponent<Rigidbody>());
            }

            // Lakukan snap animasi
            stoneToSnap.SnapToSocket(SnapPoint, () =>
            {
                PlaySnapSound();
                Vector3 fxPos = SnapPoint != null ? SnapPoint.position : transform.position;
                VFXManager.Play(VFXId.SocketSnap, fxPos, Vector3.up, 1.05f);
                AudioManager.Library?.vfxComboChime?.PlayAt(fxPos, 0.80f);
                GameFeelManager.TriggerRumble(PlayerType.Olly, 0.24f, 0.42f, 0.12f);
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

        #region Camera Prompt Helper
        private Camera GetActiveCameraForPrompt()
        {
            return PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayerCamera(true);
        }
        #endregion
    }
}
