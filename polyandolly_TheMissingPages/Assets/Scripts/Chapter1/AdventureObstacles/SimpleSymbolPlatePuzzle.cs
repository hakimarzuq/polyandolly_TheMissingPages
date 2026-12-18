using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Puzzle plat tekan bergaya Biped 2 dengan papan petunjuk ikon jelas (● / ▼ / ■):
    /// Mode Co-op Simultaneous (injak bersama) atau Sequential (injak urutan sesuai papan batu).
    /// </summary>
    public class SimpleSymbolPlatePuzzle : MonoBehaviour
    {
        [System.Serializable]
        public class PlateSlot
        {
            public Transform plateRoot;
            public Renderer plateGlowRenderer;
            public Transform visualCap;
            public string symbolLabel = "●";
            public bool isPlayerPressed;
            public bool isLockedCompleted;
            public float capRestLocalY;
        }

        [Header("Mode & Behavior")]
        [SerializeField] private bool requireSimultaneousCoop = true;
        [SerializeField] private float triggerRadius = 1.45f;
        [SerializeField] private Color idleColor = new Color(0.95f, 0.78f, 0.18f);
        [SerializeField] private Color activeStepColor = new Color(0.25f, 0.96f, 0.45f);
        [SerializeField] private Color hintColor = new Color(0.20f, 0.88f, 1.0f);

        [Header("Target Bridge / Staircase")]
        [SerializeField] private Transform targetBridge;
        [SerializeField] private Vector3 solvedLocalPosition;
        [SerializeField] private Vector3 solvedLocalEuler;
        [SerializeField] private bool useSolvedScale = false;
        [SerializeField] private Vector3 solvedLocalScale = Vector3.one;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private bool enableTargetColliderOnSolve = false;
        [SerializeField] private bool disableTargetColliderOnSolve = false;
        [SerializeField] private bool playHeavyDoorDropAudio = false;

        [Header("Clue Sign & Slots")]
        [SerializeField] private TextMeshPro statusText;
        [SerializeField] private List<PlateSlot> slots = new List<PlateSlot>();
        [SerializeField] private UnityEvent onSolved;

        private Vector3 _initialTargetLocalPos;
        private Quaternion _initialTargetLocalRot;
        private Vector3 _initialTargetLocalScale = Vector3.one;
        private Quaternion _solvedTargetLocalRot;
        private bool _isSolved = false;
        private int _seqIndex = 0;
        private float _solveProgress = 0f;
        private float _wrongFlashTimer = 0f;
        private bool _isHeavyDoorDrop = false;
        private bool _hasPlayedDoorFallAudio = false;
        private bool _hasPlayedDoorSlamAudio = false;

        public bool IsSolved => _isSolved;
        public int SequenceProgress => _seqIndex;
        public UnityEvent OnSolved => onSolved ?? (onSolved = new UnityEvent());

        public void Configure(
            bool simultaneousCoop,
            Transform bridgeTarget,
            Vector3 targetActiveLocalPos,
            Vector3 targetActiveLocalEuler,
            TextMeshPro feedbackLabel,
            List<PlateSlot> plateSlots,
            float radius = 1.45f,
            bool enableColOnSolve = false)
        {
            requireSimultaneousCoop = simultaneousCoop;
            targetBridge = bridgeTarget;
            solvedLocalPosition = targetActiveLocalPos;
            solvedLocalEuler = targetActiveLocalEuler;
            statusText = feedbackLabel;
            slots = plateSlots ?? new List<PlateSlot>();
            triggerRadius = radius;
            enableTargetColliderOnSolve = enableColOnSolve;

            CacheInitialState();
            RefreshPlateVisuals();
        }

        private void Awake()
        {
            CacheInitialState();
            RefreshPlateVisuals();
        }

        private void CacheInitialState()
        {
            _isHeavyDoorDrop = playHeavyDoorDropAudio;
            if (targetBridge != null)
            {
                _initialTargetLocalPos = targetBridge.localPosition;
                _initialTargetLocalRot = targetBridge.localRotation;
                _initialTargetLocalScale = targetBridge.localScale;
                _solvedTargetLocalRot = Quaternion.Euler(solvedLocalEuler);
                if (!_isHeavyDoorDrop)
                {
                    foreach (Transform child in targetBridge.GetComponentsInChildren<Transform>(true))
                    {
                        if (child != null && (child.name.Contains("DoorPanel") || child.name.Contains("Drawbridge") || child.name.Contains("ShutterDoor")))
                        {
                            _isHeavyDoorDrop = true;
                            break;
                        }
                    }
                }
                if (enableTargetColliderOnSolve)
                {
                    SetTargetColliders(false);
                }
            }

            foreach (var s in slots)
            {
                if (s.visualCap != null)
                {
                    s.capRestLocalY = s.visualCap.localPosition.y;
                }
            }
        }

        private void Update()
        {
            if (_wrongFlashTimer > 0f)
            {
                _wrongFlashTimer -= Time.deltaTime;
            }

            if (_isSolved)
            {
                if (targetBridge != null && _solveProgress < 1f)
                {
                    if (_isHeavyDoorDrop && !_hasPlayedDoorFallAudio && Application.isPlaying)
                    {
                        _hasPlayedDoorFallAudio = true;
                        PolyAndOlly.Audio.AudioManager.Library?.ch2BigDoorFall?.PlayAt(targetBridge.position, 0.90f);
                    }
                    _solveProgress = Mathf.MoveTowards(_solveProgress, 1f, Time.deltaTime * moveSpeed * 0.45f);
                    float smooth = Mathf.SmoothStep(0f, 1f, _solveProgress);
                    targetBridge.localPosition = Vector3.Lerp(_initialTargetLocalPos, solvedLocalPosition, smooth);
                    targetBridge.localRotation = Quaternion.Slerp(_initialTargetLocalRot, _solvedTargetLocalRot, smooth);
                    if (useSolvedScale)
                    {
                        targetBridge.localScale = Vector3.Lerp(_initialTargetLocalScale, solvedLocalScale, smooth);
                    }
                    if (_isHeavyDoorDrop && !_hasPlayedDoorSlamAudio && _solveProgress >= 0.96f && Application.isPlaying)
                    {
                        _hasPlayedDoorSlamAudio = true;
                        PolyAndOlly.Audio.AudioManager.Library?.ch2BigDoorSlam?.PlayAt(targetBridge.position, 1.0f);
                        PolyAndOlly.VFX.GameFeelManager.AddCameraTrauma(0.32f, targetBridge.position, 28f);
                    }
                    if (enableTargetColliderOnSolve && _solveProgress >= 0.75f)
                    {
                        SetTargetColliders(true);
                    }
                    if (disableTargetColliderOnSolve && _solveProgress >= 0.45f)
                    {
                        SetTargetColliders(false);
                    }
                }
                return;
            }

            EvaluatePlates();
            AnimateSlotCaps();
        }

        private void EvaluatePlates()
        {
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);

            if (requireSimultaneousCoop)
            {
                int pressedCount = 0;
                for (int i = 0; i < slots.Count; i++)
                {
                    var s = slots[i];
                    bool pressed = IsAnyPlayerOnPlate(s, players);
                    if (pressed && !s.isPlayerPressed)
                    {
                        PlayNote(440f + i * 110f);
                    }
                    s.isPlayerPressed = pressed;
                    if (pressed) pressedCount++;
                }

                if (slots.Count > 0 && pressedCount == slots.Count)
                {
                    CompletePuzzle();
                }
                else
                {
                    RefreshPlateVisuals();
                }
            }
            else
            {
                // Sequential pattern pad mode (e.g. ● -> ▼ -> ■)
                for (int i = 0; i < slots.Count; i++)
                {
                    var s = slots[i];
                    bool pressed = IsAnyPlayerOnPlate(s, players);
                    bool newlyStepped = pressed && !s.isPlayerPressed;
                    s.isPlayerPressed = pressed;

                    if (newlyStepped && !s.isLockedCompleted)
                    {
                        if (i == _seqIndex)
                        {
                            s.isLockedCompleted = true;
                            PlayNote(523.25f + _seqIndex * 110f);
                            _seqIndex++;
                            if (_seqIndex >= slots.Count)
                            {
                                CompletePuzzle();
                                return;
                            }
                        }
                        else if (i > _seqIndex)
                        {
                            // Salah urutan -> reset lembut dengan bunyi ringan
                            _seqIndex = 0;
                            _wrongFlashTimer = 0.45f;
                            for (int r = 0; r < slots.Count; r++) slots[r].isLockedCompleted = false;
                            PlayNote(220f);
                            break;
                        }
                    }
                }
                RefreshPlateVisuals();
            }
        }

        public void ForceSimulateStep(int slotIndex)
        {
            if (_isSolved || slotIndex < 0 || slotIndex >= slots.Count) return;
            if (requireSimultaneousCoop)
            {
                slots[slotIndex].isPlayerPressed = true;
                bool all = true;
                foreach (var s in slots) if (!s.isPlayerPressed) all = false;
                if (all) CompletePuzzle();
                else RefreshPlateVisuals();
            }
            else if (slotIndex == _seqIndex)
            {
                slots[slotIndex].isLockedCompleted = true;
                _seqIndex++;
                if (_seqIndex >= slots.Count) CompletePuzzle();
                else RefreshPlateVisuals();
            }
        }

        private bool IsAnyPlayerOnPlate(PlateSlot slot, BasePlayerController[] players)
        {
            if (slot == null || players == null) return false;
            Transform anchor = slot.visualCap != null ? slot.visualCap : slot.plateRoot;
            if (anchor == null) return false;
            Vector3 pPos = anchor.position;
            foreach (var p in players)
            {
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                Vector3 pos = p.transform.position;
                float dy = pos.y - pPos.y;
                if (dy < -0.7f || dy > 1.8f) continue;
                float dx = pos.x - pPos.x;
                float dz = pos.z - pPos.z;
                if ((dx * dx + dz * dz) <= triggerRadius * triggerRadius)
                {
                    return true;
                }
            }
            return false;
        }

        private void CompletePuzzle()
        {
            _isSolved = true;
            foreach (var s in slots) s.isLockedCompleted = true;
            if (enableTargetColliderOnSolve) SetTargetColliders(true);
            if (Application.isPlaying && PolyAndOlly.Audio.AudioManager.Library?.sharedSuccess != null)
            {
                PolyAndOlly.Audio.AudioManager.Library.sharedSuccess.PlayAt(transform.position, 0.9f);
            }
            else
            {
                PlayNote(783.99f);
            }
            RefreshPlateVisuals();
            onSolved?.Invoke();
        }

        private void AnimateSlotCaps()
        {
            foreach (var s in slots)
            {
                if (s.visualCap == null) continue;
                float targetY = (s.isPlayerPressed || s.isLockedCompleted) ? s.capRestLocalY - 0.08f : s.capRestLocalY;
                Vector3 lp = s.visualCap.localPosition;
                lp.y = Mathf.Lerp(lp.y, targetY, Time.deltaTime * 14f);
                s.visualCap.localPosition = lp;
            }
        }

        private void RefreshPlateVisuals()
        {
            Color flashErr = new Color(1.0f, 0.25f, 0.2f);
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s.plateGlowRenderer == null) continue;
                Color targetCol;
                if (_wrongFlashTimer > 0f)
                {
                    targetCol = flashErr;
                }
                else if (_isSolved || s.isLockedCompleted || s.isPlayerPressed)
                {
                    targetCol = activeStepColor;
                }
                else if (!requireSimultaneousCoop && i == _seqIndex)
                {
                    targetCol = hintColor;
                }
                else
                {
                    targetCol = idleColor;
                }

                Material mat = Application.isPlaying ? s.plateGlowRenderer.material : s.plateGlowRenderer.sharedMaterial;
                if (mat != null)
                {
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", targetCol);
                    mat.color = targetCol;
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", targetCol * 1.25f);
                    }
                }
            }

            if (statusText != null && _isSolved)
            {
                statusText.text = "<color=#7CFF6B>JALUR TERBUKA!</color>\n<size=65%>Silakan lanjut melintas bersama!</size>";
            }
        }

        private void SetTargetColliders(bool state)
        {
            if (targetBridge == null) return;
            foreach (var c in targetBridge.GetComponentsInChildren<Collider>())
            {
                c.enabled = state;
            }
        }

        private void PlayNote(float freq)
        {
            if (!Application.isPlaying) return;
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null)
            {
                if (freq < 260f && lib.sharedError != null)
                {
                    lib.sharedError.PlayAt(transform.position, 0.85f);
                    return;
                }
                if (lib.ch1SymbolPlateNote != null)
                {
                    float pitch = Mathf.Clamp(freq / 523.25f, 0.5f, 2.0f);
                    lib.ch1SymbolPlateNote.PlayAt(transform.position, 0.85f, pitch);
                    return;
                }
            }
            AudioSource src = GetComponent<AudioSource>();
            if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.volume = 0.24f;

            int sr = 44100;
            int samples = (int)(sr * 0.16f);
            AudioClip clip = AudioClip.Create("PlateNote", samples, 1, sr, false);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 14f) * 0.35f;
            }
            clip.SetData(data, 0);
            src.PlayOneShot(clip);
        }
    }
}
