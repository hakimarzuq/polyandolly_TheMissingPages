using System.Collections.Generic;
using PolyAndOlly.Player;
using TMPro;
using UnityEngine;

namespace Chapter3.AdventureObstacles
{
    /// <summary>
    /// Mekanik eksklusif Chapter 3 (Arid Canyon): Jembatan Runtuh "Recall/Reassemble" (sebelumnya Fatamorgana).
    /// - Mode baru (Chunk Recall): 6 keping jembatan batu-kayu jatuh miring di bawah jurang secara default.
    ///   Saat Sun Altar di salah satu ujung diinjak atau di-Ground Slam (+2s), keping terbang & tersusun
    ///   kembali secara bergelombang (0->5 dari Selatan, 5->0 dari Utara). Saat 1.5s terakhir bergetar halus
    ///   lalu runtuh kembali ketika timer habis (0 softlock — selalu bisa disusun ulang).
    /// - Backward compatible dengan mode alpha-fade tunggal jika chunkTransforms kosong.
    /// </summary>
    [DisallowMultipleComponent]
    public class MirageRelayBridge : MonoBehaviour
    {
        [Header("Timing (Hold-Relay Co-op)")]
        [SerializeField] private float holdDuration = 1.0f;
        [SerializeField] private float slamBonusDuration = 0.0f;
        [SerializeField] private float flickerWarningTime = 1.0f;
        [SerializeField] private float altarRadius = 1.75f;
        [SerializeField] private float assembleDuration = 1.45f;
        [SerializeField] private float chunkStagger = 0.22f;
        [SerializeField] private float collapseDuration = 1.30f;
        [SerializeField] private bool pauseTimerWhileAssembling = false;

        [Header("Altar Physical Press")]
        [SerializeField] private Transform[] altarCaps;
        [SerializeField] private float altarPressDepth = 0.085f;
        [SerializeField] private float altarPressSpeed = 12.0f;

        [Header("Deep Chasm Collapse Pose")]
        [SerializeField] private float dropDepthMin = 18.5f;
        [SerializeField] private float dropDepthMax = 26.5f;

        [Header("Chunk Recall Mode (6 Modular Bridge Chunks)")]
        [SerializeField] private Transform[] chunkTransforms;
        [SerializeField] private Collider[] chunkColliders;

        [Header("Audio (3D SFX_World)")]
        [SerializeField] private AudioSource mainAudioSource;
        [SerializeField] private AudioSource chunkAudioSource;
        [SerializeField] private AudioClip assembleClip;
        [SerializeField] private AudioClip chunkLockClip;
        [SerializeField] private AudioClip warningCrackClip;
        [SerializeField] private AudioClip disassembleClip;
        [SerializeField] private float sfxVolume = 0.85f;

        [Header("Legacy Fallback / Shared References")]
        [SerializeField] private Collider[] bridgeColliders;
        [SerializeField] private Renderer[] bridgeRenderers;
        [SerializeField] private Transform[] sunAltars;
        [SerializeField] private Renderer[] altarRenderers;
        [SerializeField] private TextMeshPro statusLabel;

        [Header("Colors (Legacy Fallback Only — Altar Keeps Original Material)")]
        [SerializeField] private Color activeColor = new Color(0.18f, 0.80f, 0.78f, 0.96f);
        [SerializeField] private Color warningColor = new Color(0.99f, 0.76f, 0.22f, 0.85f);
        [SerializeField] private Color inactiveColor = new Color(0.18f, 0.72f, 0.70f, 0.16f);

        private float _remainingTime;
        private bool _isActive;
        private bool _anyAltarHeld;
        private bool _lastSlamBonus;
        private int _waveDir = 1; // +1 = S->N (0->5), -1 = N->S (5->0)
        private float _waveElapsed;
        private bool _warningSoundPlayed;

        private Vector3[] _assembledPos;
        private Quaternion[] _assembledRot;
        private Vector3[] _ruinedPos;
        private Quaternion[] _ruinedRot;
        private float[] _chunkProgress;
        private bool[] _chunkLocked;
        private Vector3[] _altarCapRestPos;
        private bool[] _altarPressed;

        private readonly List<Material> _bridgeMats = new List<Material>();
        private readonly Collider[] _overlapBuffer = new Collider[12];
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public bool IsActive => _isActive;
        public bool IsAnyAltarHeld => _anyAltarHeld;
        public float RemainingTime => _remainingTime;
        public float HoldDuration => holdDuration;
        public bool LastSlamBonusApplied => _lastSlamBonus;
        public bool IsChunkMode => chunkTransforms != null && chunkTransforms.Length > 0;
        public int ChunkCount => chunkTransforms != null ? chunkTransforms.Length : 0;
        public bool IsAssemblingWave => IsChunkMode && _isActive && _waveElapsed < AssembleReadyLeadIn;
        public float AssembleReadyLeadIn =>
            IsChunkMode ? (chunkStagger * Mathf.Max(0, chunkTransforms.Length - 1) + assembleDuration * 0.60f) : 0f;
        public int AssembledChunkCount
        {
            get
            {
                if (!IsChunkMode || _chunkProgress == null) return _isActive ? 1 : 0;
                int c = 0;
                for (int i = 0; i < _chunkProgress.Length; i++) if (_chunkProgress[i] >= 0.68f) c++;
                return c;
            }
        }
        public bool IsAltarPressed(int index)
            => _altarPressed != null && index >= 0 && index < _altarPressed.Length && _altarPressed[index];

        public void Configure(
            Collider[] cols,
            Renderer[] rends,
            Transform[] altars,
            Renderer[] altarRends,
            TextMeshPro label,
            float duration,
            float slamBonus = 2.0f,
            float triggerRadius = 1.75f)
        {
            bridgeColliders = cols;
            bridgeRenderers = rends;
            sunAltars = altars;
            altarRenderers = altarRends;
            statusLabel = label;
            holdDuration = duration;
            slamBonusDuration = slamBonus;
            altarRadius = triggerRadius;
        }

        public void ConfigureChunks(
            Transform[] chunks,
            Collider[] cols,
            Transform[] altars,
            Renderer[] altarRends,
            TextMeshPro label,
            float duration,
            float slamBonus = 2.0f,
            float triggerRadius = 1.75f)
        {
            chunkTransforms = chunks;
            chunkColliders = cols;
            sunAltars = altars;
            altarRenderers = altarRends;
            statusLabel = label;
            holdDuration = duration;
            slamBonusDuration = slamBonus;
            altarRadius = triggerRadius;
        }

        public void ConfigureAudio(
            AudioSource mainSrc,
            AudioSource chunkSrc,
            AudioClip assembleSfx,
            AudioClip chunkLockSfx,
            AudioClip warningCrackSfx,
            AudioClip disassembleSfx,
            float volume = 0.85f)
        {
            mainAudioSource = mainSrc;
            chunkAudioSource = chunkSrc;
            assembleClip = assembleSfx;
            chunkLockClip = chunkLockSfx;
            warningCrackClip = warningCrackSfx;
            disassembleClip = disassembleSfx;
            sfxVolume = volume;
        }

        private void Awake()
        {
            CloneRuntimeMaterials(bridgeRenderers, _bridgeMats);
            InitAltarCaps();

            if (IsChunkMode)
            {
                InitChunkPoses();
                ApplyChunksImmediate(0f);
            }
            else
            {
                SetBridgeSolid(false);
            }

            ApplyVisualState(0f);
        }

        private void InitAltarCaps()
        {
            int count = sunAltars != null ? sunAltars.Length : 0;
            _altarPressed = new bool[count];
            _altarCapRestPos = new Vector3[count];
            if (altarCaps == null || altarCaps.Length != count)
            {
                var caps = new Transform[count];
                for (int i = 0; i < count; i++)
                {
                    if (altarCaps != null && i < altarCaps.Length && altarCaps[i] != null) caps[i] = altarCaps[i];
                    else if (sunAltars[i] != null) caps[i] = sunAltars[i].Find("SunAltar_Cap");
                }
                altarCaps = caps;
            }
            for (int i = 0; i < count; i++)
            {
                if (altarCaps[i] != null) _altarCapRestPos[i] = altarCaps[i].localPosition;
            }
        }

        private void InitChunkPoses()
        {
            int n = chunkTransforms.Length;
            _assembledPos = new Vector3[n];
            _assembledRot = new Quaternion[n];
            _ruinedPos = new Vector3[n];
            _ruinedRot = new Quaternion[n];
            _chunkProgress = new float[n];
            _chunkLocked = new bool[n];

            // Normalized depth pattern mapped across [dropDepthMin .. dropDepthMax] far down in canyon fog!
            float[] depthT  = { 0.125f, 0.56f, 1.00f, 0.81f, 0.375f, 0.00f };
            float[] latX    = { -1.15f, 1.38f, -0.92f, 1.28f, -1.45f, 0.96f };
            float[] alongZ  = { -0.46f, 0.38f, -0.52f, 0.54f, -0.35f, 0.44f };
            Vector3[] tilts =
            {
                new Vector3( 46f,  22f, -38f),
                new Vector3(-62f, -28f,  54f),
                new Vector3( 72f,  34f,  42f),
                new Vector3(-58f, -24f, -56f),
                new Vector3( 48f,  30f,  64f),
                new Vector3(-44f, -18f, -39f),
            };

            for (int i = 0; i < n; i++)
            {
                Transform t = chunkTransforms[i];
                if (t == null) continue;
                _assembledPos[i] = t.localPosition;
                _assembledRot[i] = t.localRotation;
                float dropY = Mathf.Lerp(dropDepthMin, dropDepthMax, depthT[i % depthT.Length]);
                _ruinedPos[i] = _assembledPos[i] + new Vector3(latX[i % latX.Length], -dropY, alongZ[i % alongZ.Length]);
                _ruinedRot[i] = _assembledRot[i] * Quaternion.Euler(tilts[i % tilts.Length]);
                _chunkProgress[i] = 0f;
                _chunkLocked[i] = false;
            }
        }

        private void FixedUpdate()
        {
            _anyAltarHeld = PollSunAltars();
            UpdateAltarCapPositions();

            if (_isActive)
            {
                _waveElapsed += Time.fixedDeltaTime;
                if (_anyAltarHeld)
                {
                    // While any player holds either altar, keep bridge steady & topped up
                    _remainingTime = Mathf.Max(_remainingTime, holdDuration);
                    _warningSoundPlayed = false;
                }
                else
                {
                    bool stillAssembling = pauseTimerWhileAssembling && IsAssemblingWave;
                    if (!stillAssembling)
                    {
                        _remainingTime -= Time.fixedDeltaTime;
                        if (!_warningSoundPlayed && _remainingTime > 0f && _remainingTime <= flickerWarningTime)
                        {
                            _warningSoundPlayed = true;
                            PlayMainSfx(warningCrackClip, 0.85f);
                        }
                        if (_remainingTime <= 0f)
                        {
                            _remainingTime = 0f;
                            _isActive = false;
                            _waveElapsed = 0f;
                            _warningSoundPlayed = false;
                            if (_chunkLocked != null)
                            {
                                for (int i = 0; i < _chunkLocked.Length; i++) _chunkLocked[i] = false;
                            }
                            PlayMainSfx(disassembleClip, 1.0f);
                            if (!IsChunkMode) SetBridgeSolid(false);
                        }
                    }
                }
            }
            else if (IsChunkMode)
            {
                _waveElapsed += Time.fixedDeltaTime;
            }

            if (IsChunkMode) UpdateChunks();
            ApplyVisualState(_remainingTime);
        }

        private bool PollSunAltars()
        {
            if (sunAltars == null) return false;
            if (_altarPressed == null || _altarPressed.Length != sunAltars.Length)
                _altarPressed = new bool[sunAltars.Length];

            bool anyHeld = false;
            int firstHeldIdx = -1;
            bool anySlam = false;

            for (int a = 0; a < sunAltars.Length; a++)
            {
                bool pressed = false;
                Transform altar = sunAltars[a];
                if (altar != null)
                {
                    Vector3 center = altar.position + Vector3.up * 0.65f;
                    int count = Physics.OverlapSphereNonAlloc(center, altarRadius, _overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < count; i++)
                    {
                        Collider c = _overlapBuffer[i];
                        if (c == null) continue;
                        var player = c.GetComponentInParent<BasePlayerController>();
                        if (player == null) continue;
                        pressed = true;
                        var slam = player.GetComponent<PlayerSlam>();
                        if (slam != null && slam.IsSlamming) anySlam = true;
                        break;
                    }
                }

                _altarPressed[a] = pressed;
                if (pressed)
                {
                    anyHeld = true;
                    if (firstHeldIdx < 0) firstHeldIdx = a;
                }
            }

            if (anyHeld)
            {
                TriggerFromAltar(anySlam, firstHeldIdx);
            }
            return anyHeld;
        }

        private void UpdateAltarCapPositions()
        {
            if (altarCaps == null || _altarCapRestPos == null || _altarPressed == null) return;
            for (int i = 0; i < altarCaps.Length; i++)
            {
                Transform cap = altarCaps[i];
                if (cap == null || i >= _altarCapRestPos.Length || i >= _altarPressed.Length) continue;
                Vector3 target = _altarCapRestPos[i];
                if (_altarPressed[i]) target.y -= altarPressDepth;
                cap.localPosition = Vector3.MoveTowards(cap.localPosition, target, altarPressSpeed * Time.fixedDeltaTime);
            }
        }

        public void TriggerFromAltar(bool isSlam) => TriggerFromAltar(isSlam, 0);

        public void TriggerFromAltar(bool isSlam, int altarIndex)
        {
            bool wasInactive = !_isActive;
            float target = isSlam ? (holdDuration + slamBonusDuration) : holdDuration;
            _remainingTime = Mathf.Max(_remainingTime, target);
            _lastSlamBonus = isSlam;
            _isActive = true;

            if (wasInactive)
            {
                _waveDir = (altarIndex == 1) ? -1 : 1;
                _waveElapsed = 0f;
                _warningSoundPlayed = false;
                if (_chunkLocked != null)
                {
                    for (int i = 0; i < _chunkLocked.Length; i++) _chunkLocked[i] = false;
                }
                PlayMainSfx(assembleClip, 0.92f);
            }
            else if (_remainingTime > flickerWarningTime)
            {
                _warningSoundPlayed = false;
            }

            if (!IsChunkMode) SetBridgeSolid(true);
            else UpdateChunks();
            ApplyVisualState(_remainingTime);
        }

        private void UpdateChunks()
        {
            if (_chunkProgress == null) return;
            int n = chunkTransforms.Length;
            bool warning = _isActive && !_anyAltarHeld && _remainingTime <= flickerWarningTime;

            for (int i = 0; i < n; i++)
            {
                Transform t = chunkTransforms[i];
                if (t == null) continue;

                int order = _waveDir > 0 ? i : (n - 1 - i);
                float delay = order * chunkStagger;

                if (_isActive)
                {
                    if (_waveElapsed >= delay)
                        _chunkProgress[i] = Mathf.MoveTowards(_chunkProgress[i], 1f, Time.fixedDeltaTime / Mathf.Max(0.1f, assembleDuration));

                    if (_chunkLocked != null && !_chunkLocked[i] && _chunkProgress[i] >= 0.96f)
                    {
                        _chunkLocked[i] = true;
                        float pitch = Mathf.Lerp(0.88f, 1.18f, order / (float)Mathf.Max(1, n - 1));
                        PlayChunkLockSfx(pitch);
                    }
                }
                else
                {
                    // Drop from far end first with accelerating gravity down into the chasm!
                    if (_waveElapsed >= delay * 0.62f)
                        _chunkProgress[i] = Mathf.MoveTowards(_chunkProgress[i], 0f, Time.fixedDeltaTime / Mathf.Max(0.1f, collapseDuration));
                }

                float p = _chunkProgress[i];
                float eased = _isActive ? EaseOutBack(p) : EaseInCubic(p);
                Vector3 pos = Vector3.LerpUnclamped(_ruinedPos[i], _assembledPos[i], eased);
                if (warning && p >= 0.90f)
                {
                    pos.y += Mathf.Sin(Time.time * 42f + i * 1.35f) * 0.065f;
                }

                t.localPosition = pos;
                t.localRotation = Quaternion.Slerp(_ruinedRot[i], _assembledRot[i], _isActive ? Mathf.Clamp01(p * 1.12f) : Mathf.Clamp01(eased));

                if (chunkColliders != null && i < chunkColliders.Length && chunkColliders[i] != null)
                {
                    chunkColliders[i].enabled = _isActive && p >= 0.68f;
                }
            }
        }

        private void PlayMainSfx(AudioClip clip, float mul)
        {
            if (mainAudioSource != null && clip != null)
                mainAudioSource.PlayOneShot(clip, sfxVolume * mul);
        }

        private void PlayChunkLockSfx(float pitch)
        {
            if (chunkAudioSource == null || chunkLockClip == null) return;
            chunkAudioSource.pitch = pitch;
            chunkAudioSource.PlayOneShot(chunkLockClip, sfxVolume * 0.72f);
        }

        private void ApplyChunksImmediate(float progress)
        {
            if (_chunkProgress == null) return;
            for (int i = 0; i < chunkTransforms.Length; i++)
            {
                _chunkProgress[i] = progress;
                if (_chunkLocked != null) _chunkLocked[i] = progress >= 0.96f;
                if (chunkTransforms[i] != null)
                {
                    chunkTransforms[i].localPosition = Vector3.Lerp(_ruinedPos[i], _assembledPos[i], progress);
                    chunkTransforms[i].localRotation = Quaternion.Slerp(_ruinedRot[i], _assembledRot[i], progress);
                }
                if (chunkColliders != null && i < chunkColliders.Length && chunkColliders[i] != null)
                    chunkColliders[i].enabled = progress >= 0.68f;
            }
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 0.72f;
            const float c3 = c1 + 1f;
            float x = Mathf.Clamp01(t) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private static float EaseInCubic(float t)
        {
            float x = 1f - Mathf.Clamp01(t);
            return 1f - x * x * x;
        }

        private void SetBridgeSolid(bool solid)
        {
            _isActive = solid;
            if (bridgeColliders == null) return;
            for (int i = 0; i < bridgeColliders.Length; i++)
            {
                if (bridgeColliders[i] != null) bridgeColliders[i].enabled = solid;
            }
        }

        private void ApplyVisualState(float remaining)
        {
            if (!IsChunkMode)
            {
                Color targetBridge;
                if (!_isActive) targetBridge = inactiveColor;
                else if (remaining <= flickerWarningTime)
                    targetBridge = Color.Lerp(inactiveColor, warningColor, 0.35f + 0.65f * Mathf.PingPong(Time.time * 8f, 1f));
                else targetBridge = activeColor;
                SetMaterialColors(_bridgeMats, targetBridge);
            }

            // Keep altar's original stone/gold FBX materials intact (no blue active-state tint!)
            if (statusLabel != null)
            {
                if (!_isActive)
                    statusLabel.text = IsChunkMode
                        ? "<b>JEMBATAN RUNTUH</b>\n<size=70%>Tahan Altar (Bergantian!)</size>"
                        : "<b>FATAMORGANA</b>\n<size=70%>Tahan Altar (Bergantian!)</size>";
                else if (IsAssemblingWave)
                    statusLabel.text = "<b><color=#7EF2EA>MENYUSUN...</color></b>";
                else if (_anyAltarHeld)
                    statusLabel.text = "<b><color=#FFE082>DITAHAN</color></b>";
                else if (remaining <= flickerWarningTime)
                    statusLabel.text = $"<b><color=#FF7038>{remaining:0.0}s!</color></b>";
                else
                    statusLabel.text = $"<b><color=#24E0DC>{remaining:0.0}s</color></b>";
            }
        }

        private static void CloneRuntimeMaterials(Renderer[] renderers, List<Material> target)
        {
            target.Clear();
            if (!Application.isPlaying || renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r.sharedMaterial == null) continue;
                var inst = new Material(r.sharedMaterial);
                r.material = inst;
                target.Add(inst);
            }
        }

        private static void SetMaterialColors(List<Material> mats, Color c)
        {
            for (int i = 0; i < mats.Count; i++)
            {
                Material m = mats[i];
                if (m == null) continue;
                if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, c);
                else if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _bridgeMats.Count; i++) if (_bridgeMats[i] != null) Destroy(_bridgeMats[i]);
        }
    }
}
