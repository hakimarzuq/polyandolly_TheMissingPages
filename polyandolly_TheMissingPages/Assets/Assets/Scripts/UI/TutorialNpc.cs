using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using Chapter1.StudyMonument;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Komponen NPC interaktif penunjuk arah / pemandu tutorial.
    /// Dilengkapi InteractableUI badge dinamis serta mekanisme Proximity Sparkle Pop-In
    /// sehingga Mr. Kalkulator muncul mendadak disertai percikan cahaya saat pemain mendekati radiusnya.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TutorialNpc : MonoBehaviour
    {
        [Header("NPC Identity & Content")]
        [Tooltip("Nama/Gelar NPC yang tampil di bagian atas UI panduan.")]
        [SerializeField] private string npcTitle = "PANDUAN CARA BERMAIN";

        [Tooltip("Daftar halaman penjelasan petunjuk cara bermain yang akan ditampilkan secara berurutan.")]
        [SerializeField] private List<TutorialPage> pages = new List<TutorialPage>();

        [Header("Interaction Settings")]
        [Tooltip("Jarak maksimal pemain dapat menekan tombol interaksi untuk berbicara dengan NPC.")]
        [SerializeField] private float interactDistance = 3.8f;

        [Tooltip("Offset vertikal badge tombol di atas puncak collider / kepala NPC.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.25f, 0f);

        [Header("Proximity Sparkle Pop-In")]
        [Tooltip("Jika aktif, Guide tersembunyi dulu lalu muncul mendadak disertai percikan saat pemain masuk radius.")]
        [SerializeField] private bool useProximityPopIn = true;

        [Tooltip("Radius pemain mendekat agar Mr. Kalkulator muncul dengan efek percikan.")]
        [SerializeField] private float appearRadius = 6.8f;

        [Tooltip("Radius pemain menjauh sebelum Mr. Kalkulator menghilang kembali (hysteresis).")]
        [SerializeField] private float disappearRadius = 11.5f;

        [Tooltip("Durasi animasi membal saat muncul.")]
        [SerializeField] private float popDuration = 0.38f;

        [Tooltip("Tampilkan kilauan partikel kecil halus di lokasi Guide sebelum pemain masuk radius.")]
        [SerializeField] private bool showIdleFloorBeacon = true;

        [Header("Visual Elements")]
        [Tooltip("Root visual NPC yang menghadap pemain dan diskalakan saat Pop-In.")]
        [SerializeField] private Transform headTransform;

        [Tooltip("Ikon tanda tanya (?) yang melayang di atas kepala NPC.")]
        [SerializeField] private Transform questionMarkIcon;

        [Tooltip("Kecepatan rotasi NPC saat menoleh ke arah pemain.")]
        [SerializeField] private float turnSpeed = 6.5f;

        [Header("Events")]
        public UnityEvent OnDialogClosed = new UnityEvent();

        [Header("Optional Study Material (Seperti Chapter 1)")]
        [SerializeField] private StudyMaterialConfig studyMaterial = new StudyMaterialConfig
        {
            idMateri = "",
            judulMateri = "MATERI GEOMETRI",
            jumlahHalaman = 0,
            tombolGeserKiriKanan = true,
            masukKeJurnal = true
        };
        [SerializeField] private int studyPhaseIndex = 0;
        [SerializeField] private bool showStudyMaterialOnly = false;

        private InteractableUI _interactUI;
        private Collider _solidCollider;
        private Vector3 _initialQuestionLocalPos;
        private Vector3 _baseVisualScale = Vector3.one;

        // Proximity Pop-In Runtime State
        private bool _isManifested = true;
        private float _popAnimTimer = 0f;
        private int _popAnimDir = 0; // 1 = pop in, -1 = pop out, 0 = steady
        private ParticleSystem _burstParticles;
        private ParticleSystem _beaconParticles;
        private AudioSource _sfxSource;
        private static Material _sharedSparkMaterial;
        private static AudioClip _sharedPopClip;
        private InputSourceType? _lastInteractingSource;
        private Gamepad _lastInteractingGamepad;
        private BasePlayerController _activeSessionPlayer;
        private System.Func<int> _dynamicInitialPageResolver;

        public void SetDynamicInitialPageResolver(System.Func<int> resolver)
        {
            _dynamicInitialPageResolver = resolver;
        }

        /// <summary>
        /// Returns true if any manifested TutorialNpc is currently within Interact range of the given player,
        /// isolating X-bound abilities (Poly Shrink, Olly Telekinesis, etc.) so X strictly interacts with Mr. Kalkulator.
        /// </summary>
        public static bool IsAnyNpcClaimingInteract(BasePlayerController player)
        {
            if (player == null || !player.gameObject.activeInHierarchy || player.IsMountedVehicle) return false;

            var npcs = PolyAndOlly.Core.RuntimeEntityRegistry.GetTutorialNpcs();
            Vector3 pPos = player.transform.position;

            for (int i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                if (npc == null || !npc.enabled || !npc.gameObject.activeInHierarchy) continue;
                if (npc.useProximityPopIn && !npc._isManifested) continue;

                Vector3 toNpc = npc.transform.position - pPos;
                toNpc.y = 0f;
                float isolationRadius = npc.interactDistance + 0.15f;
                if (toNpc.sqrMagnitude <= isolationRadius * isolationRadius && Mathf.Abs(player.transform.position.y - npc.transform.position.y) <= 3.5f)
                {
                    return true;
                }
            }
            return false;
        }

        public string NpcTitle { get => npcTitle; set => npcTitle = value; }
        public List<TutorialPage> Pages => pages;
        public float InteractDistance { get => interactDistance; set => interactDistance = value; }
        public bool UseProximityPopIn { get => useProximityPopIn; set => useProximityPopIn = value; }
        public float AppearRadius { get => appearRadius; set => appearRadius = value; }
        public bool IsManifested => _isManifested;
        public StudyMaterialConfig StudyMaterial => studyMaterial;

        private void OnValidate()
        {
            if (studyMaterial != null)
            {
                studyMaterial.SyncPageCount();
            }
        }

        private void Awake()
        {
            _solidCollider = GetComponent<Collider>();
            EnsureInteractUI();

            if (headTransform != null)
            {
                _baseVisualScale = headTransform.localScale;
                if (_baseVisualScale.sqrMagnitude < 0.001f) _baseVisualScale = Vector3.one;
            }

            if (questionMarkIcon != null)
            {
                _initialQuestionLocalPos = questionMarkIcon.localPosition;
            }

            if (useProximityPopIn)
            {
                EnsureSparkleEffects();
                SetManifestedImmediate(false);
            }
        }

        private void OnEnable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Register(this);
        }

        private void OnDisable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Unregister(this);
        }

        private void Start()
        {
            EnsureInteractUI();

            if (useProximityPopIn && !_isManifested && _interactUI != null)
            {
                _interactUI.enabled = false;
            }

            if (studyMaterial != null && studyMaterial.HasMaterial)
            {
                studyMaterial.SyncPageCount();
                StudyJournalManager.RegisterMaterial(studyMaterial);
            }
        }

        public void EnsureInteractUI()
        {
            if (_interactUI == null)
            {
                _interactUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, "Bicara", interactDistance);
            }

            if (_interactUI != null)
            {
                _interactUI.PromptAction = ActionPromptType.Interact;
                _interactUI.ActionLabel = "Bicara";
                _interactUI.TargetPlayer = PromptTargetPlayer.Anyone;
                _interactUI.MaxDistance = interactDistance;
                // Guard against stale legacy serialized promptOffset values (2.65m+) in existing scenes
                if (promptOffset.y > 1.45f) promptOffset = new Vector3(promptOffset.x, 1.25f, promptOffset.z);
                _interactUI.PromptOffset = promptOffset;
                _interactUI.enabled = !useProximityPopIn || _isManifested;
            }
        }

        private void Update()
        {
            // Update animasi skala membal Pop-In / Pop-Out
            if (useProximityPopIn)
            {
                UpdatePopAnimation();
            }

            // Jangan buka atau respon saat game sedang paused atau UI lain sedang terbuka
            bool isAnyUIOpen = TutorialGuideUI.IsOpen || (GeometryStudyGuideUI.Instance != null && GeometryStudyGuideUI.Instance.IsOpen);
            if (isAnyUIOpen || Time.timeScale == 0f)
            {
                if (_interactUI != null && _interactUI.enabled)
                {
                    _interactUI.enabled = false;
                }
                return;
            }

            if (_interactUI != null)
            {
                bool shouldEnablePrompt = !useProximityPopIn || (_isManifested && _popAnimDir >= 0);
                if (_interactUI.enabled != shouldEnablePrompt)
                {
                    _interactUI.enabled = shouldEnablePrompt;
                }
            }

            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            if (players.Count == 0) return;

            // Cari pemain terdekat (cek jarak horizontal / 3D zero-sqrt)
            BasePlayerController nearestPlayer = null;
            float nearestDistSqr = float.MaxValue;
            Vector3 myPos = transform.position;

            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;

                float dSqr = (p.transform.position - myPos).sqrMagnitude;
                if (dSqr < nearestDistSqr)
                {
                    nearestDistSqr = dSqr;
                    nearestPlayer = p;
                }
            }

            if (nearestPlayer == null) return;

            // Proximity Sparkle Pop-In Trigger
            if (useProximityPopIn)
            {
                if (!_isManifested && nearestDistSqr <= appearRadius * appearRadius)
                {
                    TriggerPopIn(nearestPlayer);
                }
                else if (_isManifested && _popAnimDir != -1 && nearestDistSqr > disappearRadius * disappearRadius)
                {
                    TriggerPopOut();
                }

                if (!_isManifested) return;
            }

            // Animasi melayang ringan tanda tanya (?)
            if (questionMarkIcon != null && questionMarkIcon.gameObject.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 2.5f) * 0.12f;
                questionMarkIcon.localPosition = _initialQuestionLocalPos + new Vector3(0f, bob, 0f);
                questionMarkIcon.Rotate(Vector3.up, 40f * Time.deltaTime, Space.World);
            }

            // 1. Menoleh menghadap pemain jika berada dalam jangkauan wajar
            float lookRadius = Mathf.Max(8.0f, appearRadius + 1.5f);
            if (nearestDistSqr <= lookRadius * lookRadius)
            {
                Vector3 lookDir = nearestPlayer.transform.position - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(lookDir);
                    Transform rotTarget = (headTransform != null) ? headTransform : transform;
                    rotTarget.rotation = Quaternion.Slerp(rotTarget.rotation, targetRot, Time.deltaTime * turnSpeed);
                }
            }

            // 2. Deteksi input interaksi saat pemain berada dekat & menghadap ke NPC
            if (PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI()) return;

            float interactDistSqr = interactDistance * interactDistance;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;

                Vector3 toNpc = transform.position - p.transform.position;
                toNpc.y = 0f;
                float dSqr = toNpc.sqrMagnitude;
                if (dSqr <= interactDistSqr && Mathf.Abs(p.transform.position.y - transform.position.y) <= 3.5f)
                {
                    if (PlayerActionMapping.TryDetectPlayerInteractPress(p, out InputSourceType actualSrc, out Gamepad actualPad))
                    {
                        OpenTutorialUI(p, actualSrc, actualPad);
                        break;
                    }
                }
            }
        }

        public void OpenTutorialUI(BasePlayerController player)
        {
            InputSourceType src = ActiveInputDeviceTracker.ResolveEffectiveSource(player);
            Gamepad pad = (src == InputSourceType.GamepadDevice)
                ? (player != null && player.HasExplicitInputProfile
                    ? player.GetEffectiveGamepad()
                    : ActiveInputDeviceTracker.LastActiveGamepad)
                : null;
            OpenTutorialUI(player, src, pad);
        }

        public void OpenTutorialUI(BasePlayerController player, InputSourceType initialSource, Gamepad initialPad)
        {
            _activeSessionPlayer = player;
            _lastInteractingSource = initialSource;
            _lastInteractingGamepad = initialPad;
            ActiveInputDeviceTracker.ReportInputSource(initialSource, initialPad);
            PlayerActionMapping.NotifyUIInteractionConsumed(0.25f);

            if (useProximityPopIn && !_isManifested)
            {
                TriggerPopIn(player);
            }

            bool hasStudy = studyMaterial != null && studyMaterial.HasMaterial;
            bool hasDialogPages = !showStudyMaterialOnly && pages != null && pages.Count > 0;
            if (!hasDialogPages && hasStudy)
            {
                OpenStudyMaterialOrFinish(allowBackToDialog: false);
                return;
            }

            TutorialGuideUI.Instance.Open(
                npcTitle,
                pages,
                player,
                HandleDialogClosed,
                initialSource,
                initialPad,
                startAtLastPage: false,
                hasNextMateri: hasStudy,
                onProceedToMateri: hasStudy ? HandleProceedFromDialogToMateri : (System.Action)null);
        }

        private void HandleProceedFromDialogToMateri()
        {
            _lastInteractingSource = ActiveInputDeviceTracker.LastActiveSource;
            _lastInteractingGamepad = ActiveInputDeviceTracker.LastActiveGamepad;
            OpenStudyMaterialOrFinish(allowBackToDialog: true);
        }

        private void ReopenDialogFromMateri()
        {
            _lastInteractingSource = ActiveInputDeviceTracker.LastActiveSource;
            _lastInteractingGamepad = ActiveInputDeviceTracker.LastActiveGamepad;

            bool hasStudy = studyMaterial != null && studyMaterial.HasMaterial;
            TutorialGuideUI.Instance.Open(
                npcTitle,
                pages,
                _activeSessionPlayer,
                HandleDialogClosed,
                _lastInteractingSource,
                _lastInteractingGamepad,
                startAtLastPage: true,
                hasNextMateri: hasStudy,
                onProceedToMateri: hasStudy ? HandleProceedFromDialogToMateri : (System.Action)null);
        }

        private void OpenStudyMaterialOrFinish(bool allowBackToDialog)
        {
            GeometryStudyGuideUI studyUI = GeometryStudyGuideUI.Instance;
            if (studyUI == null)
            {
                studyUI = FindAnyObjectByType<GeometryStudyGuideUI>(FindObjectsInactive.Include);
            }

            if (studyUI != null && studyMaterial != null && studyMaterial.HasMaterial)
            {
                int initialPage = _dynamicInitialPageResolver != null ? _dynamicInitialPageResolver.Invoke() : 0;
                studyUI.OpenWithConfig(
                    studyMaterial,
                    studyPhaseIndex,
                    HandleDialogClosed,
                    _lastInteractingSource,
                    _lastInteractingGamepad,
                    allowBackToDialog ? ReopenDialogFromMateri : (System.Action)null,
                    initialPage);
            }
            else
            {
                HandleDialogClosed();
            }
        }

        private void HandleDialogClosed()
        {
            OnDialogClosed?.Invoke();
        }

        // ---------------------------------------------------------------------------
        // Proximity Sparkle Pop-In Implementation
        // ---------------------------------------------------------------------------

        public void TriggerPopIn(BasePlayerController facingTarget = null)
        {
            _isManifested = true;
            _popAnimDir = 1;
            _popAnimTimer = 0f;

            if (facingTarget != null)
            {
                Vector3 lookDir = facingTarget.transform.position - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.01f)
                {
                    Transform rotTarget = (headTransform != null) ? headTransform : transform;
                    rotTarget.rotation = Quaternion.LookRotation(lookDir);
                }
            }

            if (headTransform != null)
            {
                headTransform.gameObject.SetActive(true);
                headTransform.localScale = Vector3.zero;
            }
            if (questionMarkIcon != null)
            {
                questionMarkIcon.gameObject.SetActive(true);
                questionMarkIcon.localScale = Vector3.zero;
            }
            if (_solidCollider != null) _solidCollider.enabled = true;
            if (_interactUI != null) _interactUI.enabled = true;

            if (_beaconParticles != null && _beaconParticles.isPlaying)
            {
                _beaconParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            EmitSparkleBurst(38);
            PlaySparklePopSound();
        }

        private void TriggerPopOut()
        {
            _popAnimDir = -1;
            _popAnimTimer = 0f;
            if (_interactUI != null) _interactUI.enabled = false;
            EmitSparkleBurst(16);
        }

        private void SetManifestedImmediate(bool visible)
        {
            _isManifested = visible;
            _popAnimDir = 0;

            if (headTransform != null)
            {
                headTransform.localScale = visible ? _baseVisualScale : Vector3.zero;
                headTransform.gameObject.SetActive(visible);
            }
            if (questionMarkIcon != null)
            {
                questionMarkIcon.localScale = visible ? Vector3.one : Vector3.zero;
                questionMarkIcon.gameObject.SetActive(visible);
            }
            if (_solidCollider != null) _solidCollider.enabled = visible;
            if (_interactUI != null) _interactUI.enabled = visible;

            if (_beaconParticles != null)
            {
                if (!visible && showIdleFloorBeacon) _beaconParticles.Play();
                else _beaconParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void UpdatePopAnimation()
        {
            if (_popAnimDir == 0) return;

            if (_popAnimDir == 1)
            {
                _popAnimTimer += Time.deltaTime;
                float u = Mathf.Clamp01(_popAnimTimer / Mathf.Max(0.12f, popDuration));
                // Ease-Out Back membal ceria (overshoot hingga ~1.14x lalu stabil ke 1.0x)
                const float c1 = 1.95f;
                const float c3 = c1 + 1f;
                float scaleFactor = 1f + c3 * Mathf.Pow(u - 1f, 3f) + c1 * Mathf.Pow(u - 1f, 2f);
                scaleFactor = Mathf.Max(0f, scaleFactor);

                if (headTransform != null) headTransform.localScale = _baseVisualScale * scaleFactor;
                if (questionMarkIcon != null) questionMarkIcon.localScale = Vector3.one * Mathf.Clamp01(u * 1.25f);

                if (u >= 1f)
                {
                    if (headTransform != null) headTransform.localScale = _baseVisualScale;
                    if (questionMarkIcon != null) questionMarkIcon.localScale = Vector3.one;
                    _popAnimDir = 0;
                }
            }
            else if (_popAnimDir == -1)
            {
                _popAnimTimer += Time.deltaTime;
                float u = Mathf.Clamp01(_popAnimTimer / 0.22f);
                float scaleFactor = 1f - (u * u);

                if (headTransform != null) headTransform.localScale = _baseVisualScale * scaleFactor;
                if (questionMarkIcon != null) questionMarkIcon.localScale = Vector3.one * scaleFactor;

                if (u >= 1f)
                {
                    SetManifestedImmediate(false);
                }
            }
        }

        private void EmitSparkleBurst(int count)
        {
            EnsureSparkleEffects();
            if (_burstParticles != null)
            {
                _burstParticles.Emit(count);
            }
        }

        private void EnsureSparkleEffects()
        {
            Material mat = GetOrCreateSparkleMaterial();

            if (_burstParticles == null)
            {
                var burstGo = new GameObject("Sparkle_PopBurst");
                burstGo.transform.SetParent(transform, false);
                burstGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);

                _burstParticles = burstGo.AddComponent<ParticleSystem>();
                _burstParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = _burstParticles.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.9f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 5.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
                main.gravityModifier = -0.18f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.0f, 0.88f, 0.22f, 1f),
                    new Color(0.25f, 0.95f, 1.0f, 1f)
                );

                var emission = _burstParticles.emission;
                emission.enabled = false;

                var shape = _burstParticles.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.35f;

                var sizeOverLife = _burstParticles.sizeOverLifetime;
                sizeOverLife.enabled = true;
                sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

                var pr = burstGo.GetComponent<ParticleSystemRenderer>();
                if (pr != null && mat != null) pr.sharedMaterial = mat;
            }

            if (_beaconParticles == null && showIdleFloorBeacon)
            {
                var beaconGo = new GameObject("Sparkle_IdleBeacon");
                beaconGo.transform.SetParent(transform, false);
                beaconGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);

                _beaconParticles = beaconGo.AddComponent<ParticleSystem>();
                _beaconParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = _beaconParticles.main;
                main.playOnAwake = false;
                main.loop = true;
                main.duration = 2.0f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.45f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
                main.gravityModifier = -0.08f;
                main.maxParticles = 18;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.0f, 0.90f, 0.35f, 0.85f),
                    new Color(0.35f, 0.95f, 1.0f, 0.85f)
                );

                var emission = _beaconParticles.emission;
                emission.enabled = true;
                emission.rateOverTime = 6.5f;

                var shape = _beaconParticles.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.55f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                var sizeOverLife = _beaconParticles.sizeOverLifetime;
                sizeOverLife.enabled = true;
                sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.35f, 1f),
                    new Keyframe(1f, 0f)));

                var pr = beaconGo.GetComponent<ParticleSystemRenderer>();
                if (pr != null && mat != null) pr.sharedMaterial = mat;
            }
        }

        private static Material GetOrCreateSparkleMaterial()
        {
            if (_sharedSparkMaterial != null) return _sharedSparkMaterial;

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");

            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            {
                name = "GuideSparkleStarTex",
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] pixels = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 31.5f;
                    float dy = (y - 31.5f) / 31.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float glow = Mathf.Clamp01(1f - dist);
                    // 4-point star sparkle flare
                    float cross = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(dx) * 4.5f, 1f) * Mathf.Min(Mathf.Abs(dy) * 4.5f, 1f));
                    float alpha = Mathf.Clamp01(Mathf.Pow(glow, 2.2f) * 0.85f + cross * glow * 0.65f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * 64 + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();

            var m = new Material(sh) { name = "GuideSparkleMat" };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f); // Additive
            m.renderQueue = 3100;

            _sharedSparkMaterial = m;
            return _sharedSparkMaterial;
        }

        private void PlaySparklePopSound()
        {
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.npcPopInSparkle != null && lib.npcPopInSparkle.CanPlayNow())
            {
                lib.npcPopInSparkle.PlayAt(transform.position, 0.72f);
                return;
            }
            if (_sfxSource == null)
            {
                _sfxSource = GetComponent<AudioSource>();
                if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.spatialBlend = 0.7f;
                _sfxSource.minDistance = 4f;
                _sfxSource.maxDistance = 18f;
                _sfxSource.volume = 0.22f;
            }

            if (_sharedPopClip == null)
            {
                int sr = 44100;
                int samples = (int)(sr * 0.28f);
                var clip = AudioClip.Create("GuideSparklePop", samples, 1, sr, false);
                float[] data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = i / (float)sr;
                    float env = Mathf.Exp(-t * 11f);
                    // C5 -> E5 -> G5 bright chime arpeggio
                    float f = (t < 0.055f) ? 659.25f : (t < 0.115f ? 880.0f : 1174.66f);
                    data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.4f;
                }
                clip.SetData(data, 0);
                _sharedPopClip = clip;
            }

            _sfxSource.PlayOneShot(_sharedPopClip);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactDistance);
            if (useProximityPopIn)
            {
                Gizmos.color = new Color(0.25f, 0.95f, 1f, 0.7f);
                Gizmos.DrawWireSphere(transform.position, appearRadius);
            }
        }
    }
}
