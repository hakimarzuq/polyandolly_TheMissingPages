using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using PolyAndOlly.Core;

namespace Chapter1.Common
{
    /// <summary>
    /// Area portal / trigger untuk berpindah ke Scene Chapter berikutnya.
    /// Dilengkapi dengan efek visual Fade-Out layar ke hitam secara mulus,
    /// penyimpanan checkpoint persisten, dan penyelarasan alur Revisi.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SceneTransitionTrigger : MonoBehaviour
    {
        [Header("Target Scene")]
        [Tooltip("Nama Scene tujuan yang akan dimuat.")]
        [SerializeField] private string targetSceneName = "SC_Chapter2-Revisi";

        [Header("Detection")]
        [Tooltip("Tag pemain yang memicu transisi.")]
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private bool requireBothPlayers = true;

        [Header("Settings")]
        [Tooltip("Waktu jeda (detik) sebelum scene berganti (untuk memutar suara/efek transisi).")]
        [SerializeField] private float delayBeforeLoad = 0.5f;
        [SerializeField] private float fadeDuration = 1.2f;

        [Header("Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip transitionSound;
        [SerializeField] private GameObject activePortalEffect;
        [SerializeField] private TMPro.TMP_Text statusLabel;

        private bool _isTransitioning;
        private float _fadeAlpha = 0f;
        private string _bannerText = "";
        private Texture2D _fadeTexture;
        private GUIStyle _bannerLabelStyle;
        private readonly HashSet<GameObject> _playersInTrigger = new HashSet<GameObject>();

        public string TargetSceneName
        {
            get => targetSceneName;
            set => targetSceneName = value;
        }

        public bool IsTransitioning => _isTransitioning;
        public bool RequireBothPlayers { get => requireBothPlayers; set { requireBothPlayers = value; RefreshStatusLabel(); } }
        public int PlayersInsideCount => _playersInTrigger.Count;

        public void SetStatusLabel(TMPro.TMP_Text label)
        {
            statusLabel = label;
            RefreshStatusLabel();
        }

        public void ResetTriggerState()
        {
            _playersInTrigger.Clear();
            _isTransitioning = false;
            _fadeAlpha = 0f;
            _bannerText = "";
            RefreshStatusLabel();
        }

        public int GetRequiredPlayerCount()
        {
            if (!requireBothPlayers) return 1;
            var players = FindObjectsByType<PolyAndOlly.Player.BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            int activeCount = players != null ? players.Length : 0;
            if (activeCount <= 1) return 1; // Solo-safe testing fallback
            return 2;
        }

        public void RefreshStatusLabel()
        {
            if (statusLabel == null) return;
            if (_isTransitioning)
            {
                statusLabel.text = "<color=#7CFF6B>BERANGKAT!</color>";
                return;
            }
            int required = GetRequiredPlayerCount();
            int current = Mathf.Min(_playersInTrigger.Count, required);
            if (required <= 1)
            {
                statusLabel.text = "<color=#80E5FF>MASUK PORTAL</color>";
            }
            else if (current == 0)
            {
                statusLabel.text = "<color=#FFE082>MASUK BERDUA (0/2)</color>";
            }
            else if (current < required)
            {
                statusLabel.text = $"<color=#FFB74D>MENUNGGU REKAN ({current}/{required})</color>";
            }
            else
            {
                statusLabel.text = $"<color=#7CFF6B>BERANGKAT! ({current}/{required})</color>";
            }
        }

        public static bool DoesSceneExist(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            if (Application.CanStreamedLevelBeLoaded(sceneName)) return true;

            int sceneCount = SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < sceneCount; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (string.Equals(name, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static string ResolveNextSceneName(string requestedScene)
        {
            if (string.IsNullOrEmpty(requestedScene)) return "SC_MainMenu";

            if (!requestedScene.Contains("-Revisi") && !requestedScene.Equals("SC_MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                string candidate = requestedScene + "-Revisi";
                if (DoesSceneExist(candidate))
                {
                    return candidate;
                }
            }

            return requestedScene;
        }

        private void Awake()
        {
            useGUILayout = false;
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
        }

        private void OnEnable()
        {
            RefreshStatusLabel();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isTransitioning) return;

            if (IsPlayer(other, out GameObject playerObj))
            {
                _playersInTrigger.Add(playerObj);
                RefreshStatusLabel();

                if (_playersInTrigger.Count >= GetRequiredPlayerCount())
                {
                    TriggerSceneTransition();
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsPlayer(other, out GameObject playerObj))
            {
                _playersInTrigger.Remove(playerObj);
                RefreshStatusLabel();
            }
        }

        private bool IsPlayer(Collider other, out GameObject playerObj)
        {
            playerObj = null;
            if (other == null) return false;

            if (!string.IsNullOrEmpty(playerTag) && (other.CompareTag(playerTag) || other.transform.root.CompareTag(playerTag)))
            {
                playerObj = other.transform.root.gameObject;
                return true;
            }

            if (other.name.Contains("Poly") || other.name.Contains("Olly"))
            {
                playerObj = other.transform.root.gameObject;
                return true;
            }

            var bpc = other.GetComponentInParent<PolyAndOlly.Player.BasePlayerController>();
            if (bpc != null)
            {
                playerObj = bpc.gameObject;
                return true;
            }

            return false;
        }

        public void TriggerSceneTransition(string overrideSceneName = null)
        {
            if (_isTransitioning) return;
            StartCoroutine(TransitionRoutine(overrideSceneName));
        }

        private IEnumerator TransitionRoutine(string overrideSceneName = null)
        {
            _isTransitioning = true;
            RefreshStatusLabel();
            string destScene = !string.IsNullOrEmpty(overrideSceneName) ? overrideSceneName : targetSceneName;
            destScene = ResolveNextSceneName(destScene);

            Debug.Log($"<color=cyan>[SceneTransitionTrigger]</color> Memulai transisi scene ke '<b>{destScene}</b>'...");

            if (activePortalEffect != null)
            {
                activePortalEffect.SetActive(true);
            }

            if (audioSource != null && transitionSound != null)
            {
                audioSource.PlayOneShot(transitionSound);
            }

            if (delayBeforeLoad > 0f)
            {
                yield return new WaitForSeconds(delayBeforeLoad);
            }

            _bannerText = GetBannerTextForScene(destScene);

            // Animasi Fade Out ke Hitam secara mulus
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _fadeAlpha = Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }
            _fadeAlpha = 1f;

            yield return new WaitForSecondsRealtime(0.35f);

            // Simpan checkpoint awal di scene tujuan & tandai animasi keluar portal
            SaveService.SaveCheckpoint(destScene, 0);
            PolyAndOlly.ChapterFlow.ChapterPortalArrivalIntro.MarkPendingPortalArrival(destScene);

            SceneManager.LoadScene(destScene);
        }

        public static string GetBannerTextForScene(string destScene)
        {
            if (destScene.Contains("Chapter2")) return "CHAPTER 1 SELESAI!\nMENUJU CHAPTER 2...";
            if (destScene.Contains("Chapter3")) return "CHAPTER 2 SELESAI!\nMENUJU CHAPTER 3...";
            if (destScene.Contains("Chapter4")) return "CHAPTER 3 SELESAI!\nMENUJU CHAPTER 4...";
            if (destScene.Contains("Chapter5")) return "CHAPTER 4 SELESAI!\nMENUJU CHAPTER 5...";
            if (destScene.Contains("MainMenu")) return "PETUALANGAN SELESAI!\nKEMBALI KE MENU UTAMA...";
            return "BABAK SELESAI!\nMENUJU CHAPTER BERIKUTNYA...";
        }

        private void OnDestroy()
        {
            if (_fadeTexture != null)
            {
                Destroy(_fadeTexture);
                _fadeTexture = null;
            }
        }

        private void OnGUI()
        {
            if (_fadeAlpha <= 0f) return;
            {
                if (_fadeTexture == null)
                {
                    _fadeTexture = new Texture2D(1, 1);
                    _fadeTexture.SetPixel(0, 0, Color.black);
                    _fadeTexture.Apply();
                }

                GUI.depth = -99999;
                Color col = Color.black;
                col.a = Mathf.Clamp01(_fadeAlpha);
                GUI.color = col;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _fadeTexture);

                if (_fadeAlpha > 0.25f && !string.IsNullOrEmpty(_bannerText))
                {
                    if (_bannerLabelStyle == null)
                    {
                        _bannerLabelStyle = new GUIStyle(GUI.skin.label)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            fontStyle = FontStyle.Bold
                        };
                    }
                    _bannerLabelStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.045f), 22, 42);
                    _bannerLabelStyle.normal.textColor = new Color(0.2f, 1f, 0.85f, Mathf.Clamp01((_fadeAlpha - 0.25f) / 0.75f));
                    GUI.Label(new Rect(0, 0, Screen.width, Screen.height), _bannerText, _bannerLabelStyle);
                }
            }
        }
    }
}
