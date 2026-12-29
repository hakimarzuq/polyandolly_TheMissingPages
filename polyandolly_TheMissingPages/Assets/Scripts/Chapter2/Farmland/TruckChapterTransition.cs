using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter1.Common;
using PolyAndOlly.Core;

namespace Chapter2.Farmland
{
    /// <summary>
    /// Mengatur cutscene kedatangan Truk setelah:
    /// 1. Seluruh musuh (Scarecrow Boss) telah dikalahkan.
    /// 2. Kedua lahan pertanian telah selesai diperbaiki (100% rumput + pagar).
    /// 
    /// Membuka bak/pintu belakang truk, menampilkan instruksi bagi pemain untuk naik ke bak truk,
    /// melakukan efek visual Fade Out layar ke hitam, lalu memuat Chapter 3 (SC_Chapter3).
    /// </summary>
    public class TruckChapterTransition : MonoBehaviour
    {
        [Header("Scene Transition Settings")]
        [SerializeField] private string nextSceneName = "SC_Chapter3";
        [SerializeField] private bool requireBothPlayers = false;
        [SerializeField] private float fadeDuration = 1.5f;

        [Header("Truck Movement Animation")]
        [SerializeField] private Transform truckRoot;
        [SerializeField] private Vector3 offscreenStartPos = new Vector3(-35f, 0f, 170f);
        [SerializeField] private Vector3 parkingStopPos = new Vector3(-2f, 0f, 170f);
        [SerializeField] private float driveSpeed = 8f;

        [Header("Cargo Door Animation")]
        [SerializeField] private Transform rearDoorLeft;
        [SerializeField] private Transform rearDoorRight;
        [SerializeField] private float doorOpenAngle = 110f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip truckHornSound;
        [SerializeField] private AudioClip doorOpenSound;

        private bool _isTruckArrived = false;
        private bool _isTransitioning = false;
        private readonly HashSet<GameObject> _playersInTruck = new HashSet<GameObject>();
        private List<Transform> _wheelTransforms = new List<Transform>();

        private GameObject _promptBadgeObj;
        private TMPro.TextMeshPro _promptBadgeText;

        private float _fadeAlpha = 0f;
        private Texture2D _fadeTexture;
        private GUIStyle _bannerLabelStyle;
        private float _lastCheckTime = 0f;

        private void OnEnable()
        {
            FarmPlotSocketManager.OnAllPlotsRepaired += HandleConditionUpdated;
            Chapter2.ScarecrowBoss.ScarecrowBossController.OnAllBossesDefeated += HandleConditionUpdated;
        }

        private void OnDisable()
        {
            FarmPlotSocketManager.OnAllPlotsRepaired -= HandleConditionUpdated;
            Chapter2.ScarecrowBoss.ScarecrowBossController.OnAllBossesDefeated -= HandleConditionUpdated;
        }

        private void Awake()
        {
            useGUILayout = false;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            // PENTING: Lepaskan script manager ini dari parent (truckRoot) agar tetap aktif
            // dan tidak ikut dinonaktifkan ketika truckRoot disembunyikan di awal game.
            transform.SetParent(null);
            transform.position = new Vector3(9999f, 9999f, 9999f); // Jauhkan trigger sampai truk tiba

            // Pastikan posisi parkir berhenti di tengah (X = -2)
            if (parkingStopPos.x < -10f)
            {
                parkingStopPos = new Vector3(-2f, 0f, 170f);
            }

            if (truckRoot != null)
            {
                // Temukan roda-roda truk untuk animasi putar saat berjalan
                _wheelTransforms.Clear();
                foreach (Transform child in truckRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name.ToLower().Contains("wheel"))
                    {
                        _wheelTransforms.Add(child);
                    }
                }

                truckRoot.position = offscreenStartPos;
                truckRoot.gameObject.SetActive(true);
                SetTruckVisible(false); // Sembunyikan visual truk sampai syarat terpenuhi
            }

            SetupWalkableTruckBed();
            CreateWorldPromptBadge();
        }

        public void SetTruckVisible(bool visible)
        {
            if (truckRoot != null)
            {
                foreach (var r in truckRoot.GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled = visible;
                }
            }
        }

        private void Start()
        {
            CheckBothConditionsMet();
        }

        private void Update()
        {
            // Periksa berkala (safety check) jika kedua kondisi sudah terpenuhi
            if (!_isTruckArrived && Time.time - _lastCheckTime > 1.0f)
            {
                _lastCheckTime = Time.time;
                CheckBothConditionsMet();
            }

            // Arahkan billboard badge UI ke kamera aktif
            if (_promptBadgeObj != null && _promptBadgeObj.activeSelf)
            {
                Camera cam = GetActiveCamera();
                if (cam != null)
                {
                    _promptBadgeObj.transform.rotation = cam.transform.rotation;
                }
            }
        }

        private void HandleConditionUpdated()
        {
            CheckBothConditionsMet();
        }

        /// <summary>
        /// Memverifikasi bahwa KEDUA syarat telah terpenuhi:
        /// 1. Seluruh musuh (Scarecrow Boss) telah dikalahkan.
        /// 2. Kedua ladang pertanian telah 100% diperbaiki.
        /// </summary>
        public void CheckBothConditionsMet()
        {
            if (_isTruckArrived) return;

            bool enemiesDefeated = Chapter2.ScarecrowBoss.ScarecrowBossController.AreAllBossesDefeated();
            bool farmlandRepaired = FarmPlotSocketManager.AreAllPlotsRepaired();

            Debug.Log($"[TruckTransition] Status: Musuh Kalah = {enemiesDefeated}, Ladang Selesai = {farmlandRepaired}");

            if (enemiesDefeated && farmlandRepaired)
            {
                TriggerTruckArrival();
            }
        }

        /// <summary>
        /// Memulai kedatangan truk penjemput.
        /// </summary>
        public void TriggerTruckArrival()
        {
            if (_isTruckArrived) return;
            StartCoroutine(TruckArrivalRoutine());
        }

        private IEnumerator TruckArrivalRoutine()
        {
            _isTruckArrived = true;
            Debug.Log("[TruckTransition] Syarat terpenuhi! Truk penjemput berangkat menuju ladang...");

            if (truckRoot != null)
            {
                truckRoot.gameObject.SetActive(true);
                SetTruckVisible(true);
                truckRoot.position = offscreenStartPos;

                if (audioSource != null && truckHornSound != null)
                {
                    audioSource.PlayOneShot(truckHornSound);
                }

                // Animasi truk berjalan maju ke lokasi parkir ladang
                while (Vector3.Distance(truckRoot.position, parkingStopPos) > 0.1f)
                {
                    Vector3 prevPos = truckRoot.position;
                    truckRoot.position = Vector3.MoveTowards(truckRoot.position, parkingStopPos, driveSpeed * Time.deltaTime);
                    float moveDist = Vector3.Distance(prevPos, truckRoot.position);

                    // Putar roda saat truk melaju
                    float wheelRotAngle = (moveDist / 0.45f) * Mathf.Rad2Deg;
                    foreach (var wheel in _wheelTransforms)
                    {
                        if (wheel != null)
                        {
                            wheel.Rotate(Vector3.up, wheelRotAngle, Space.Self);
                        }
                    }

                    yield return null;
                }

                truckRoot.position = parkingStopPos;
            }

            // Pindahkan trigger collider ke dalam bak truk yang sudah terparkir
            transform.position = parkingStopPos + new Vector3(-1f, 1.2f, 0f);

            yield return new WaitForSeconds(0.5f);

            // Buka pintu bak truk belakang
            yield return StartCoroutine(OpenRearDoorsRoutine());

            // Tampilkan badge petunjuk di atas bak truk
            if (_promptBadgeObj != null)
            {
                _promptBadgeObj.SetActive(true);
            }
        }

        private IEnumerator OpenRearDoorsRoutine()
        {
            Debug.Log("[TruckTransition] Truk berhenti di lokasi. Pintu bak belakang terbuka!");
            if (audioSource != null && doorOpenSound != null)
            {
                audioSource.PlayOneShot(doorOpenSound);
            }

            float duration = 1.2f;
            float elapsed = 0f;

            Quaternion leftStartRot = rearDoorLeft != null ? rearDoorLeft.localRotation : Quaternion.identity;
            Quaternion rightStartRot = rearDoorRight != null ? rearDoorRight.localRotation : Quaternion.identity;

            Quaternion leftEndRot = leftStartRot * Quaternion.Euler(0f, -doorOpenAngle, 0f);
            Quaternion rightEndRot = rightStartRot * Quaternion.Euler(0f, doorOpenAngle, 0f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                if (rearDoorLeft != null) rearDoorLeft.localRotation = Quaternion.Slerp(leftStartRot, leftEndRot, t);
                if (rearDoorRight != null) rearDoorRight.localRotation = Quaternion.Slerp(rightStartRot, rightEndRot, t);

                yield return null;
            }

            if (rearDoorLeft != null) rearDoorLeft.localRotation = leftEndRot;
            if (rearDoorRight != null) rearDoorRight.localRotation = rightEndRot;
        }

        private void SetupWalkableTruckBed()
        {
            if (truckRoot == null) return;

            // Cari CargoBox untuk memastikan pemain dapat masuk ke dalam bak tanpa terhalang collider solid
            Transform cargoBox = truckRoot.Find("CargoBox");
            if (cargoBox != null)
            {
                var solidCol = cargoBox.GetComponent<BoxCollider>();
                if (solidCol != null)
                {
                    // Nonaktifkan collider blok solid agar bagian dalam bak dapat dimasuki
                    solidCol.enabled = false;
                }

                // Tambahkan collider lantai bak (Floor)
                Transform floorChild = cargoBox.Find("BedFloor");
                if (floorChild == null)
                {
                    GameObject bedFloor = new GameObject("BedFloor");
                    bedFloor.transform.SetParent(cargoBox, false);
                    bedFloor.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                    var floorCol = bedFloor.AddComponent<BoxCollider>();
                    floorCol.size = new Vector3(1f, 0.1f, 1f); // Menyesuaikan scale parent
                }

                // Tambahkan collider tanjakan (Ramp) di pintu belakang agar pemain dapat berjalan naik dengan mulus
                Transform rampChild = cargoBox.Find("BedRamp");
                if (rampChild == null)
                {
                    GameObject bedRamp = new GameObject("BedRamp");
                    bedRamp.transform.SetParent(cargoBox, false);
                    bedRamp.transform.localPosition = new Vector3(-0.6f, -0.55f, 0f);
                    bedRamp.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                    var rampCol = bedRamp.AddComponent<BoxCollider>();
                    rampCol.size = new Vector3(0.4f, 0.1f, 0.9f);
                }
            }

            // Pastikan trigger pendeteksi pemain berada di dalam bak dengan ukuran yang pas
            var triggerCol = GetComponent<BoxCollider>();
            if (triggerCol != null)
            {
                triggerCol.isTrigger = true;
                triggerCol.center = new Vector3(0f, 0.2f, 0f);
                triggerCol.size = new Vector3(4.5f, 2.5f, 2.4f);
            }
        }

        private void CreateWorldPromptBadge()
        {
            if (_promptBadgeObj != null) return;

            _promptBadgeObj = new GameObject("Prompt_Truck_Badge");
            _promptBadgeObj.transform.SetParent(transform, false);
            _promptBadgeObj.transform.localPosition = new Vector3(0f, 2.2f, 0f);

            _promptBadgeText = _promptBadgeObj.AddComponent<TMPro.TextMeshPro>();
            var fontAsset = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/Fredoka SDF")
                ?? Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null) _promptBadgeText.font = fontAsset;

            _promptBadgeText.text = "<color=#55FF88><b>NAIK KE BAK TRUK</b></color>\n<size=70%><color=#FFDD44>Menuju Chapter 3</color></size>";
            _promptBadgeText.fontSize = 4.2f;
            _promptBadgeText.fontStyle = TMPro.FontStyles.Bold;
            _promptBadgeText.alignment = TMPro.TextAlignmentOptions.Center;
            _promptBadgeText.outlineColor = Color.black;
            _promptBadgeText.outlineWidth = 0.25f;
            _promptBadgeText.rectTransform.sizeDelta = new Vector2(5f, 1.8f);

            _promptBadgeObj.SetActive(false);
        }

        private Camera GetActiveCamera()
        {
            GameObject ollyCam = GameObject.Find("Olly Camera") ?? GameObject.Find("Camera_Olly") ?? GameObject.Find("OllyCamera");
            if (ollyCam != null)
            {
                var c = ollyCam.GetComponent<Camera>();
                if (c != null && c.isActiveAndEnabled) return c;
            }
            return Camera.main;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isTransitioning) return;

            if (IsPlayer(other))
            {
                GameObject playerObj = GetPlayerRoot(other);
                if (playerObj != null && !_playersInTruck.Contains(playerObj))
                {
                    _playersInTruck.Add(playerObj);
                    Debug.Log($"[TruckTransition] Pemain '{playerObj.name}' naik ke dalam bak truk! ({_playersInTruck.Count} pemain di dalam)");
                    CheckTransitionReady();
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (_isTransitioning) return;

            if (IsPlayer(other))
            {
                GameObject playerObj = GetPlayerRoot(other);
                if (playerObj != null && _playersInTruck.Contains(playerObj))
                {
                    _playersInTruck.Remove(playerObj);
                }
            }
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null) return false;
            if (other.CompareTag("Player") || other.transform.root.CompareTag("Player")) return true;
            if (other.name.Contains("Poly") || other.name.Contains("Olly")) return true;
            if (other.GetComponentInParent<PolyAndOlly.Player.BasePlayerController>() != null) return true;
            if (other.GetComponentInParent<Chapter2.PigRide.PigMountController>() != null) return true;
            return false;
        }

        private GameObject GetPlayerRoot(Collider other)
        {
            var bpc = other.GetComponentInParent<PolyAndOlly.Player.BasePlayerController>();
            if (bpc != null) return bpc.gameObject;
            var pig = other.GetComponentInParent<Chapter2.PigRide.PigMountController>();
            if (pig != null) return pig.gameObject;
            return other.transform.root.gameObject;
        }

        private void CheckTransitionReady()
        {
            bool ready = !requireBothPlayers ? (_playersInTruck.Count >= 1) : (_playersInTruck.Count >= 2);

            if (ready && !_isTransitioning)
            {
                _isTransitioning = true;
                Debug.Log($"[TruckTransition] Pemain sudah di bak truk! Memulai Fade Out layar dan transisi ke '{nextSceneName}'...");
                StartCoroutine(TransitionRoutine());
            }
        }

        private IEnumerator TransitionRoutine()
        {
            // Sembunyikan badge prompt
            if (_promptBadgeObj != null) _promptBadgeObj.SetActive(false);

            // Fade Out layar ke hitam secara halus
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                _fadeAlpha = Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }
            _fadeAlpha = 1f;

            yield return new WaitForSeconds(0.4f);

            // Muat Chapter 3 (mendukung alur standar & Revisi)
            string targetScene = SceneTransitionTrigger.ResolveNextSceneName(nextSceneName);
            SaveService.SaveCheckpoint(targetScene, 0);

            if (Application.CanStreamedLevelBeLoaded(targetScene))
            {
                PolyAndOlly.UI.LoadingScreenController.LoadScene(targetScene, onlyChapters1To4: true, startOpaque: true);
                _fadeAlpha = 0f;
            }
            else
            {
                Debug.LogWarning($"[TruckTransition] Scene '{targetScene}' belum terdaftar di Build Settings!");
                // Coba muat berdasarkan index jika nama gagal
                PolyAndOlly.UI.LoadingScreenController.LoadScene(3, startOpaque: true);
                _fadeAlpha = 0f;
            }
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

                string banner = SceneTransitionTrigger.GetBannerTextForScene(nextSceneName);
                if (_fadeAlpha > 0.25f && !string.IsNullOrEmpty(banner))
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
                    GUI.Label(new Rect(0, 0, Screen.width, Screen.height), banner, _bannerLabelStyle);
                }
            }
        }
    }
}
