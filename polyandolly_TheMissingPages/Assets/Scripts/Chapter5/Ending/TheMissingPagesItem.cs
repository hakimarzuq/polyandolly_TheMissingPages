using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Lobby;
using PolyAndOlly.Audio;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using PolyAndOlly.UI;
using PolyAndOlly.VFX;

namespace Chapter5.Ending
{
    /// <summary>
    /// Item Halaman Buku yang Hilang (The Missing Pages) berwarna emas berkilau.
    /// Mendukung mode sentuh langsung (legacy) maupun mode interaktif eksplisit (Chapter 5 Revisi:
    /// tersangkut di Pohon Raksasa -> tersedot Vacuum -> keluar dari moncong depan -> Interact untuk tamat!).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TheMissingPagesItem : MonoBehaviour
    {
        [Header("Visual & Effects")]
        [SerializeField] private Transform pagesMesh;
        [SerializeField] private ParticleSystem goldenSparkles;
        [SerializeField] private Light goldenGlowLight;
        [SerializeField] private float bobAmplitude = 0.22f;
        [SerializeField] private float bobFrequency = 2.2f;
        [SerializeField] private float rotateSpeed = 65f;

        [Header("Explicit Interact Mode (Chapter 5 Vacuum Finale)")]
        [SerializeField] private bool requireExplicitInteract = false;
        [SerializeField] private float interactRadius = 4.6f;
        [SerializeField] private string interactLabel = "Ambil Kertas Ajaib";
        [Tooltip("Jika true (Chapter 4 Sky-Castle), mengambil kertas membuka Gerbang Emas Kastil agar pemain berjalan masuk ke Altar Penyatuan dulu.")]
        [SerializeField] private bool deferVictoryToCastleAltar = false;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pageCollectChime;

        private bool _isDrifting = false;
        private bool _isCollected = false;
        private bool _isSnaggedOnTree = false;
        private bool _isInteractableReady = true;
        private float _readyAtTime = -1f;
        private Vector3 _groundPos;
        private Collider _cachedCollider;
        private InteractableUI _interactUI;
        private float _baseLightIntensity = 3.2f;

        public bool IsCollected => _isCollected;
        public bool IsSnaggedOnTree => _isSnaggedOnTree;
        public bool IsInteractableReady => _isInteractableReady;
        public bool RequireExplicitInteract => requireExplicitInteract;
        public event Action OnPagesCollected;

        private static readonly List<TheMissingPagesItem> _activeItems = new List<TheMissingPagesItem>();
        private static readonly Dictionary<BasePlayerController, float> _recentInteractBlockUntil = new Dictionary<BasePlayerController, float>();

        public static bool IsAnyItemClaimingInteract(BasePlayerController player)
        {
            if (player == null || !player.gameObject.activeInHierarchy || player.IsMountedVehicle) return false;
            if (_recentInteractBlockUntil.TryGetValue(player, out float until) && Time.unscaledTime <= until)
                return true;
            for (int i = 0; i < _activeItems.Count; i++)
            {
                var item = _activeItems[i];
                if (item == null || !item.isActiveAndEnabled || item._isCollected || item._isDrifting) continue;
                if (!item.requireExplicitInteract || !item._isInteractableReady || Time.time < item._readyAtTime) continue;
                Vector3 delta = player.transform.position - item.transform.position;
                float flatDist = new Vector2(delta.x, delta.z).magnitude;
                if (flatDist <= item.interactRadius + 0.55f && Mathf.Abs(delta.y) <= 3.5f)
                    return true;
            }
            return false;
        }

        private void OnEnable()
        {
            if (!_activeItems.Contains(this)) _activeItems.Add(this);
        }

        private void OnDisable()
        {
            _activeItems.Remove(this);
        }

        public void ConfigureVisualReferences(Transform mesh, Light glowLight = null, ParticleSystem sparkles = null)
        {
            pagesMesh = mesh;
            goldenGlowLight = glowLight;
            goldenSparkles = sparkles;
            if (goldenGlowLight != null)
            {
                _baseLightIntensity = Mathf.Max(2.2f, goldenGlowLight.intensity);
            }
        }

        public void ConfigureExplicitInteractMode(bool explicitInteract, float radius = 4.6f, string label = "Ambil Kertas Ajaib")
        {
            requireExplicitInteract = explicitInteract;
            interactRadius = Mathf.Max(2.2f, radius);
            interactLabel = string.IsNullOrEmpty(label) ? "Ambil Kertas Ajaib" : label;
        }

        public void SetSnaggedOnTree(bool snagged)
        {
            _isSnaggedOnTree = snagged;
            _isInteractableReady = !snagged && !requireExplicitInteract;
            if (_cachedCollider == null) _cachedCollider = GetComponent<Collider>();
            if (_cachedCollider != null) _cachedCollider.enabled = !snagged;
            if (_interactUI != null) _interactUI.enabled = false;
        }

        public void SetInteractableReady(bool ready)
        {
            _isSnaggedOnTree = false;
            _isInteractableReady = ready;
            _readyAtTime = Time.time + 0.2f;
            if (_cachedCollider == null) _cachedCollider = GetComponent<Collider>();
            if (_cachedCollider != null) _cachedCollider.enabled = ready;

            if (ready && requireExplicitInteract)
            {
                _interactUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, interactLabel, interactRadius);
                if (_interactUI != null)
                {
                    _interactUI.TargetPlayer = PromptTargetPlayer.Anyone;
                    _interactUI.ActionLabel = interactLabel;
                    _interactUI.MaxDistance = interactRadius;
                    _interactUI.PromptOffset = new Vector3(0f, 0.60f, 0f);
                    _interactUI.enabled = true;
                }
            }
            else if (_interactUI != null)
            {
                _interactUI.enabled = false;
            }
        }

        private void Awake()
        {
            _cachedCollider = GetComponent<Collider>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (goldenGlowLight != null) _baseLightIntensity = Mathf.Max(2.2f, goldenGlowLight.intensity);
        }

        private void Update()
        {
            if (_isCollected) return;

            // Efek melayang / berkilau
            if (!_isDrifting && pagesMesh != null)
            {
                if (_isSnaggedOnTree)
                {
                    // Saat tersangkut di pohon: berkibar lembut menghadap ke depan tanpa berputar 360° agar selalu terbaca dari jauh
                    float flutter = Mathf.Sin(Time.time * 2.8f) * 5.5f;
                    pagesMesh.localRotation = Quaternion.Euler(-8f, flutter, Mathf.Sin(Time.time * 1.9f) * 3.5f);
                    pagesMesh.localPosition = Vector3.up * (Mathf.Sin(Time.time * 2.1f) * 0.08f);
                }
                else
                {
                    pagesMesh.Rotate(0f, rotateSpeed * Time.deltaTime, 0f);
                    float yOffset = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
                    pagesMesh.localPosition = Vector3.up * yOffset;
                }
            }

            if (goldenGlowLight != null)
            {
                goldenGlowLight.intensity = _baseLightIntensity * (0.85f + 0.25f * Mathf.Sin(Time.time * 3.8f));
            }

            // Explicit Interact check (E / F / X / Gamepad West/South) saat sudah keluar dari moncong Vacuum
            if (requireExplicitInteract && _isInteractableReady && !_isDrifting && Time.time >= _readyAtTime)
            {
                CheckPlayerInteractInput();
            }
        }

        private void CheckPlayerInteractInput()
        {
            var players = RuntimeEntityRegistry.GetPlayers();
            for (int i = 0; i < players.Count; i++)
            {
                BasePlayerController p = players[i];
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
                    CollectPages();
                    return;
                }
            }
        }

        public void StartDriftToGround(Vector3 groundTarget)
        {
            _isDrifting = true;
            _groundPos = groundTarget + Vector3.up * 0.8f;
            StartCoroutine(DriftDownRoutine());
        }

        private IEnumerator DriftDownRoutine()
        {
            Vector3 startPos = transform.position;
            float duration = 4.0f;
            float elapsed = 0f;

            if (goldenSparkles != null) goldenSparkles.Play();
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.ch5PageDriftSparkle?.PlayAt(transform.position, 0.84f);
            }

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                t = t * t * (3f - 2f * t);

                float sway = Mathf.Sin(elapsed * 4f) * 1.5f;
                transform.position = Vector3.Lerp(startPos, _groundPos, t) + Vector3.right * sway;
                transform.Rotate(0f, 45f * Time.deltaTime, 20f * Time.deltaTime);

                yield return null;
            }

            transform.position = _groundPos;
            transform.rotation = Quaternion.identity;
            _isDrifting = false;
            Debug.Log("[TheMissingPages] Halaman buku mendarat! Siap diambil.");
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isCollected || _isDrifting || _isSnaggedOnTree || requireExplicitInteract) return;

            string lowerName = other.name.ToLowerInvariant();
            if (other.CompareTag("Player") || lowerName.Contains("player") || lowerName.Contains("poly") || lowerName.Contains("olly"))
            {
                CollectPages();
            }
        }

        public void CollectPages()
        {
            if (_isCollected) return;
            _isCollected = true;
            _isInteractableReady = false;

            if (_interactUI != null) _interactUI.enabled = false;

            Debug.Log("[TheMissingPages] PLAYER MENGAMBIL KERTAS AJAIB (THE MISSING PAGES)! MEMULAI CUTSCENE TAMAT...");

            if (audioSource != null && pageCollectChime != null)
            {
                audioSource.PlayOneShot(pageCollectChime);
            }
            VFXManager.Play(VFXId.CheckpointConfetti, transform.position, Vector3.up, 1.35f);
            AudioManager.Library?.vfxConfettiPopper?.PlayAt(transform.position, 0.92f);
            GameFeelManager.TriggerRumble(null, 0.35f, 0.55f, 0.22f);

            if (!deferVictoryToCastleAltar)
            {
                var endingMgr = FindAnyObjectByType<VictoryEndingManager>();
                if (endingMgr != null)
                {
                    endingMgr.TriggerVictory();
                }
            }
            else
            {
                Debug.Log("[TheMissingPages] Kertas Ajaib terkumpul! Membuka Gerbang Emas Istana Langit menuju Altar Penyatuan...");
            }

            OnPagesCollected?.Invoke();
            gameObject.SetActive(false);
        }
    }
}
