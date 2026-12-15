using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using PolyAndOlly.VFX;

namespace Chapter1.CliffClimbing
{
    /// <summary>
    /// Slot cetakan untuk menyusun balok tanjakan segitiga di depan tebing.
    /// Mendukung deteksi proximity akurat (tidak bergantung pada physics trigger)
    /// dan konfirmasi tombol [RB] sebelum snapping.
    /// Balok yang sudah terpasang dapat diambil kembali jika pemain ingin mengubah susunan.
    /// </summary>
    public class RampSocket : MonoBehaviour
    {
        [Header("Socket Configuration")]
        [Tooltip("Jenis balok yang cocok untuk slot ini.")]
        [SerializeField] private BuildableBlockType expectedBlockType;

        [Tooltip("Titik penempatan tepat (defaults ke transform ini).")]
        [SerializeField] private Transform snapPoint;

        [Header("Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapSound;
        [SerializeField] private GameObject outlineHighlight;

        [Header("Floating Prompt UI")]
        [Tooltip("Offset ketinggian UI prompt di atas socket.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.4f, 0f);

        [Header("Detection Range")]
        [Tooltip("Jarak deteksi horizontal maksimum saat membawa balok (meter).")]
        [SerializeField] private float horizontalDetectionRadius = 1.3f;

        [Tooltip("Jarak deteksi vertikal maksimum saat membawa balok (meter).")]
        [SerializeField] private float verticalDetectionRange = 2.0f;

        [Header("Events")]
        public UnityEvent<RampSocket> OnSocketFilled;
        public UnityEvent<RampSocket> OnSocketUnfilled;

        public BuildableBlockType ExpectedBlockType => expectedBlockType;
        public Transform SnapPoint => snapPoint != null ? snapPoint : transform;
        public bool IsFilled { get; private set; }
        public bool IsReadyToSnap { get; private set; }
        public BuildableBlock CurrentBlock { get; private set; }
        public bool IsCorrectlyFilled => IsFilled && CurrentBlock != null && CurrentBlock.BlockType == expectedBlockType;

        private BuildableBlock _candidateBlock;
        private GameObject _worldPromptObj;
        private bool _hasExitedSinceDetach = true;

        // Custom GUI styles cached (static shared)
        private static GUIStyle _promptBoxStyle;
        private static GUIStyle _promptTextStyle;
        private Camera[] _camBuffer;

        private void Awake()
        {
            useGUILayout = false;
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
            tmp.color = new Color(0.2f, 1f, 0.7f);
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

            // Proximity check dengan objek yang sedang dipegang Olly
            var telekinesis = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            BuildableBlock candidateBlock = null;

            if (telekinesis != null && telekinesis.IsHoldingObject && telekinesis.HeldRigidbody != null)
            {
                var block = telekinesis.HeldRigidbody.GetComponent<BuildableBlock>() ?? telekinesis.HeldRigidbody.GetComponentInParent<BuildableBlock>();
                if (block != null && !block.IsSnapped)
                {
                    Vector3 targetSnapPos = SnapPoint.position;
                    Vector3 blockPos = block.transform.position;

                    float horizDist = Vector2.Distance(new Vector2(targetSnapPos.x, targetSnapPos.z), new Vector2(blockPos.x, blockPos.z));
                    float vertDist = Mathf.Abs(targetSnapPos.y - blockPos.y);

                    bool isInsideSnapBox = (horizDist <= horizontalDetectionRadius && vertDist <= verticalDetectionRange);

                    if (!isInsideSnapBox)
                    {
                        // Pemain telah menggerakkan balok menjauh / keluar dari kotak snap
                        _hasExitedSinceDetach = true;
                    }

                    // Opsi snap hanya muncul jika balok sudah pernah dikeluarkan dari kotak snap setelah dilepas
                    if (_hasExitedSinceDetach && isInsideSnapBox)
                    {
                        candidateBlock = block;
                    }
                }
            }
            else
            {
                // Jika sedang tidak memegang balok, socket siap jika balok lain didekatkan
                _hasExitedSinceDetach = true;
            }

            if (candidateBlock != null)
            {
                SetReadyState(true, candidateBlock);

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

        private void SetReadyState(bool ready, BuildableBlock candidate)
        {
            IsReadyToSnap = ready;
            _candidateBlock = candidate;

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
            if (PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI()) return false;

            var olly = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
            if (olly != null)
            {
                InputSourceType src = olly.GetEffectiveInputSource();
                Gamepad pad = olly.GetEffectiveGamepad();
                if (PlayerActionMapping.IsTelekinesisTogglePressed(src, pad) || PlayerActionMapping.IsInteractPressed(src, pad))
                {
                    return true;
                }
            }

            Gamepad rawPad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            if (rawPad != null && (rawPad.buttonNorth.wasPressedThisFrame || rawPad.buttonWest.wasPressedThisFrame))
            {
                return true;
            }

            if (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame))
            {
                return true;
            }

            return false;
        }

        public void ConfirmSnap()
        {
            if (IsFilled || _candidateBlock == null) return;

            BuildableBlock blockToSnap = _candidateBlock;
            SetReadyState(false, null);
            IsFilled = true;
            _hasExitedSinceDetach = true;
            CurrentBlock = blockToSnap;

            if (outlineHighlight != null)
            {
                outlineHighlight.SetActive(false);
            }

            var telekinesis = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            if (telekinesis != null)
            {
                telekinesis.NotifyObjectSnapped(blockToSnap.GetComponent<Rigidbody>());
            }

            blockToSnap.SnapToSocket(SnapPoint, () =>
            {
                if (audioSource != null && snapSound != null)
                {
                    audioSource.PlayOneShot(snapSound);
                }
                Vector3 fxPos = SnapPoint != null ? SnapPoint.position : transform.position;
                VFXManager.Play(VFXId.SocketSnap, fxPos, Vector3.up, 1.05f);
                AudioManager.Library?.vfxComboChime?.PlayAt(fxPos, 0.80f);
                GameFeelManager.TriggerRumble(PlayerType.Olly, 0.24f, 0.42f, 0.12f);
                OnSocketFilled?.Invoke(this);
            });
        }

        public void Unfill()
        {
            if (!IsFilled) return;

            IsFilled = false;
            CurrentBlock = null;
            _hasExitedSinceDetach = false; // Kunci agar opsi snap tidak langsung muncul sebelum balok digerakkan menjauh
            SetReadyState(false, null);

            if (outlineHighlight != null)
            {
                outlineHighlight.SetActive(true);
            }

            OnSocketUnfilled?.Invoke(this);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsFilled ? Color.green : (IsReadyToSnap ? Color.magenta : Color.yellow);
            Vector3 pos = SnapPoint != null ? SnapPoint.position : transform.position;
            Gizmos.DrawWireCube(pos, Vector3.one * 0.8f);
        }

        #region Multi-Camera Aware OnGUI Badge

        private void OnGUI()
        {
            if (!IsReadyToSnap) return;

            Vector3 worldPos = SnapPoint.position + promptOffset;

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

                float badgeWidth = 130f;
                float badgeHeight = 36f;
                Rect badgeRect = new Rect(guiX - badgeWidth * 0.5f, guiY - badgeHeight * 0.5f, badgeWidth, badgeHeight);

                GUI.Box(badgeRect, GUIContent.none, _promptBoxStyle);
                GUI.Label(badgeRect, $"🎮 <b>[{GetPromptKeyName()}]</b> SNAP", _promptTextStyle);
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
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
                _promptTextStyle.normal.textColor = new Color(0.2f, 1f, 0.7f);
            }
        }

        #endregion
    }
}
