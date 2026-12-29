using System;
using System.Collections;
using System.Collections.Generic;
using PolyAndOlly.Audio;
using PolyAndOlly.Core;
using PolyAndOlly.Lobby;
using PolyAndOlly.Player;
using PolyAndOlly.UI;
using PolyAndOlly.VFX;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace PolyAndOlly.ChapterFlow
{
    /// <summary>
    /// Potongan kertas / halaman buku yang hilang di akhir setiap chapter (Ch. 1–4).
    /// - Awalnya terkunci/tersembunyi hingga tantangan akhir chapter selesai.
    /// - Saat terungkap, turun melayang lembut ke atas altar.
    /// - Diambil dengan tombol Interact standar ([X] / [E]) via InteractableUI.
    /// - Setelah diambil: simpan fragmentId ke SaveService dan aktifkan ChapterPortalGate.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ChapterPaperFragmentPickup : MonoBehaviour
    {
        [Header("Identity & Portal Link")]
        [SerializeField] private string fragmentId = "page_ch3";
        [SerializeField] private ChapterPortalBiome biome = ChapterPortalBiome.AridCanyon_Ch3;
        [SerializeField] private ChapterPortalGate linkedPortal;

        [Header("State & Interaction")]
        [SerializeField] private bool startLocked = true;
        [SerializeField] private bool requireExplicitInteract = true;
        [SerializeField] private float interactRadius = 4.6f;
        [SerializeField] private string interactLabel = "Ambil Potongan Kertas";

        [Header("Visuals & Motion")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Light glowLight;
        [SerializeField] private ParticleSystem sparkleParticles;
        [SerializeField] private float bobAmplitude = 0.22f;
        [SerializeField] private float bobFrequency = 2.2f;
        [SerializeField] private float rotateSpeed = 58f;
        [SerializeField] private float revealDropHeight = 2.6f;
        [SerializeField] private float revealDuration = 1.6f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip collectChime;

        [Header("Events")]
        public UnityEvent OnFragmentRevealed;
        public UnityEvent OnFragmentCollected;

        private Collider _cachedCollider;
        private InteractableUI _interactUI;
        private Vector3 _restingLocalPos;
        private float _baseLightIntensity = 3.2f;
        private bool _isRevealed = false;
        private bool _isDrifting = false;
        private bool _isCollected = false;
        private float _readyAtTime = -1f;
        private BasePlayerController[] _cachedPlayers;

        private static readonly List<ChapterPaperFragmentPickup> _activeFragments = new List<ChapterPaperFragmentPickup>();
        private static readonly Dictionary<BasePlayerController, float> _recentInteractBlockUntil = new Dictionary<BasePlayerController, float>();

        public static bool IsAnyFragmentClaimingInteract(BasePlayerController player)
        {
            if (player == null || !player.gameObject.activeInHierarchy || player.IsMountedVehicle) return false;
            if (_recentInteractBlockUntil.TryGetValue(player, out float until) && Time.unscaledTime <= until)
                return true;
            for (int i = 0; i < _activeFragments.Count; i++)
            {
                var frag = _activeFragments[i];
                if (frag == null || !frag.isActiveAndEnabled || frag._isCollected || !frag._isRevealed || frag._isDrifting) continue;
                if (!frag.requireExplicitInteract || Time.time < frag._readyAtTime) continue;
                Vector3 delta = player.transform.position - frag.transform.position;
                float flatDist = new Vector2(delta.x, delta.z).magnitude;
                if (flatDist <= frag.interactRadius + 0.55f && Mathf.Abs(delta.y) <= 3.5f)
                    return true;
            }
            return false;
        }

        private void OnEnable()
        {
            if (!_activeFragments.Contains(this)) _activeFragments.Add(this);
        }

        private void OnDisable()
        {
            _activeFragments.Remove(this);
        }

        public string FragmentId => fragmentId;
        public ChapterPortalBiome Biome => biome;
        public ChapterPortalGate LinkedPortal => linkedPortal;
        public bool IsRevealed => _isRevealed;
        public bool IsCollected => _isCollected;
        public bool RequireExplicitInteract => requireExplicitInteract;
        public bool StartLocked => startLocked;

        public void Configure(
            string id,
            ChapterPortalBiome portalBiome,
            ChapterPortalGate portal,
            bool lockAtStart = true,
            bool explicitInteract = true,
            float radius = 4.6f,
            string label = "Ambil Potongan Kertas")
        {
            fragmentId = id;
            biome = portalBiome;
            linkedPortal = portal;
            startLocked = lockAtStart;
            requireExplicitInteract = explicitInteract;
            interactRadius = Mathf.Max(2.0f, radius);
            interactLabel = string.IsNullOrEmpty(label) ? "Ambil Potongan Kertas" : label;
        }

        public void BindVisualReferences(Transform meshRoot, Light pointLight, ParticleSystem particles)
        {
            visualRoot = meshRoot;
            glowLight = pointLight;
            sparkleParticles = particles;
            if (glowLight != null) _baseLightIntensity = Mathf.Max(1.5f, glowLight.intensity);
        }

        private void Awake()
        {
            _cachedCollider = GetComponent<Collider>();
            if (_cachedCollider != null) _cachedCollider.isTrigger = true;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (visualRoot != null) _restingLocalPos = visualRoot.localPosition;
            if (glowLight != null) _baseLightIntensity = Mathf.Max(1.5f, glowLight.intensity);

            var palette = ChapterPortalBiomePalette.GetDefault(biome);
            ChapterPortalVisualUtility.ApplyLight(glowLight, palette);

            _cachedPlayers = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        }

        private void Start()
        {
            // Anti-softlock: bila potongan kertas chapter ini sudah diambil di SaveService, portal langsung terbuka.
            if (!string.IsNullOrWhiteSpace(fragmentId) && SaveService.HasCollectedPaperFragment(fragmentId))
            {
                _isCollected = true;
                _isRevealed = true;
                SetVisualAndInteractionState(showVisual: false, enableInteract: false);
                if (linkedPortal != null) linkedPortal.ActivatePortalImmediate();
                return;
            }

            if (startLocked)
            {
                _isRevealed = false;
                SetVisualAndInteractionState(showVisual: false, enableInteract: false);
                if (linkedPortal != null) linkedPortal.SetDormantImmediate();
            }
            else
            {
                _isRevealed = true;
                _readyAtTime = Time.time + 0.15f;
                SetVisualAndInteractionState(showVisual: true, enableInteract: true);
                if (linkedPortal != null) linkedPortal.SetDormantImmediate();
            }
        }

        private void Update()
        {
            if (_isCollected || !_isRevealed) return;

            if (!_isDrifting && visualRoot != null)
            {
                visualRoot.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);
                float bobY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
                visualRoot.localPosition = _restingLocalPos + Vector3.up * bobY;
            }

            if (glowLight != null)
            {
                glowLight.intensity = _baseLightIntensity * (0.85f + 0.25f * Mathf.Sin(Time.time * 3.8f));
            }

            if (requireExplicitInteract && !_isDrifting && Time.time >= _readyAtTime)
            {
                CheckPlayerInteractInput();
            }
        }

        public void RevealFragment()
        {
            if (_isCollected || _isRevealed) return;
            _isRevealed = true;

            SetVisualAndInteractionState(showVisual: true, enableInteract: false);
            OnFragmentRevealed?.Invoke();

            if (Application.isPlaying && revealDropHeight > 0.05f && revealDuration > 0.05f)
            {
                StartCoroutine(RevealDropRoutine());
            }
            else
            {
                if (visualRoot != null) visualRoot.localPosition = _restingLocalPos;
                _readyAtTime = Time.time + 0.1f;
                SetVisualAndInteractionState(showVisual: true, enableInteract: true);
            }
        }

        private IEnumerator RevealDropRoutine()
        {
            _isDrifting = true;
            if (sparkleParticles != null) sparkleParticles.Play();

            if (Application.isPlaying)
            {
                AudioManager.Library?.ch5PageDriftSparkle?.PlayAt(transform.position, 0.88f);
            }

            Vector3 startPos = _restingLocalPos + Vector3.up * revealDropHeight;
            if (visualRoot != null) visualRoot.localPosition = startPos;

            float elapsed = 0f;
            while (elapsed < revealDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / revealDuration);
                float smooth = t * t * (3f - 2f * t);
                float swayX = Mathf.Sin(elapsed * 4.5f) * (1f - smooth) * 0.65f;

                if (visualRoot != null)
                {
                    visualRoot.localPosition = Vector3.Lerp(startPos, _restingLocalPos, smooth) + Vector3.right * swayX;
                    visualRoot.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
                }
                yield return null;
            }

            if (visualRoot != null) visualRoot.localPosition = _restingLocalPos;
            _isDrifting = false;
            _readyAtTime = Time.time + 0.15f;
            SetVisualAndInteractionState(showVisual: true, enableInteract: true);
        }

        private void SetVisualAndInteractionState(bool showVisual, bool enableInteract)
        {
            if (visualRoot != null) visualRoot.gameObject.SetActive(showVisual);
            if (glowLight != null) glowLight.enabled = showVisual;
            if (sparkleParticles != null)
            {
                if (showVisual && !sparkleParticles.isPlaying) sparkleParticles.Play();
                else if (!showVisual && sparkleParticles.isPlaying) sparkleParticles.Stop();
            }

            if (_cachedCollider == null) _cachedCollider = GetComponent<Collider>();
            if (_cachedCollider != null) _cachedCollider.enabled = enableInteract;

            if (enableInteract && requireExplicitInteract)
            {
                _interactUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, interactLabel, interactRadius);
                if (_interactUI != null)
                {
                    _interactUI.TargetPlayer = PromptTargetPlayer.Anyone;
                    _interactUI.ActionLabel = interactLabel;
                    _interactUI.MaxDistance = interactRadius;
                    _interactUI.PromptOffset = new Vector3(0f, 1.15f, 0f);
                    _interactUI.enabled = true;
                }
            }
            else if (_interactUI != null)
            {
                _interactUI.enabled = false;
            }
        }

        private void CheckPlayerInteractInput()
        {
            if (_cachedPlayers == null || _cachedPlayers.Length == 0)
            {
                _cachedPlayers = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            }

            for (int i = 0; i < _cachedPlayers.Length; i++)
            {
                BasePlayerController p = _cachedPlayers[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;

                Vector3 delta = p.transform.position - transform.position;
                float flatDist = new Vector2(delta.x, delta.z).magnitude;
                if (flatDist > interactRadius || Mathf.Abs(delta.y) > 3.5f) continue;

                InputSourceType src = p.GetEffectiveInputSource();
                Gamepad pad = p.GetEffectiveGamepad();
                bool pressed = PlayerActionMapping.IsInteractPressed(src, pad);

                if (!pressed && !PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI())
                {
                    Keyboard kb = Keyboard.current;
                    if (kb != null && (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame))
                        pressed = true;
                }

                if (!pressed && !PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI())
                {
                    for (int g = 0; g < Gamepad.all.Count; g++)
                    {
                        Gamepad gp = Gamepad.all[g];
                        if (gp != null && (gp.buttonWest.wasPressedThisFrame || gp.buttonSouth.wasPressedThisFrame))
                        {
                            pressed = true;
                            break;
                        }
                    }
                }

                if (pressed)
                {
                    _recentInteractBlockUntil[p] = Time.unscaledTime + 0.30f;
                    Collect();
                    return;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isCollected || !_isRevealed || _isDrifting || requireExplicitInteract) return;
            if (other == null) return;

            var bpc = other.GetComponentInParent<BasePlayerController>();
            string lower = other.name.ToLowerInvariant();
            if (bpc != null || other.CompareTag("Player") || lower.Contains("poly") || lower.Contains("olly"))
            {
                Collect();
            }
        }

        public void Collect()
        {
            if (_isCollected) return;
            _isCollected = true;
            _isRevealed = true;
            _isDrifting = false;

            SetVisualAndInteractionState(showVisual: false, enableInteract: false);

            if (!string.IsNullOrWhiteSpace(fragmentId))
            {
                SaveService.MarkPaperFragmentCollected(fragmentId);
            }

            if (Application.isPlaying)
            {
                if (audioSource != null && collectChime != null)
                {
                    audioSource.PlayOneShot(collectChime);
                }
                VFXManager.Play(VFXId.CheckpointConfetti, transform.position + Vector3.up * 0.6f, Vector3.up, 1.35f);
                AudioManager.Library?.vfxConfettiPopper?.PlayAt(transform.position, 0.92f);
                GameFeelManager.TriggerRumble(null, 0.35f, 0.55f, 0.22f);
            }

            if (linkedPortal != null)
            {
                linkedPortal.ActivatePortal();
            }

            Debug.Log($"<color=green>[ChapterPaperFragmentPickup]</color> Potongan kertas '{fragmentId}' diambil -> Portal diaktifkan!");
            OnFragmentCollected?.Invoke();
        }
    }
}
