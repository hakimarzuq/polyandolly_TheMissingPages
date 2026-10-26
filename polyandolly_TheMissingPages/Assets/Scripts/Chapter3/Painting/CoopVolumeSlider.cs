using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using TMPro;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;

namespace Chapter3.Painting
{
    /// <summary>
    /// Slider 3D industri besar yang harus didorong bersama oleh Player 1 (Poly) dan Player 2 (Olly)
    /// untuk mengatur volume cairan cat (Kolam balok 7m x 5m x 2m = 70 m³).
    /// 
    /// ATURAN LOGIKA DUA ARAH (BIDIRECTIONAL CO-OP PUSH):
    /// 1. SISI DEPAN (SELATAN / SOUTH SIDE):
    ///    - Kedua pemain berdiri di sisi depan tuas (Z < Z_tuas).
    ///    - Keduanya sama-sama menyentuh kolider tuas DAN sama-sama berjalan maju ke depan (+Z).
    ///    - Tuas bergeser maju -> Volume BERTAMBAH (0 -> 10 -> ... -> 70 -> 80...).
    /// 
    /// 2. SISI SEBALIKNYA (UTARA / NORTH SIDE - JIKA KELEWATAN DARI 70):
    ///    - Jika pemain mendorong kelewatan target (misal: 80, 90, 100 m³),
    ///      kedua pemain berjalan ke SISI SEBALIKNYA (Z > Z_tuas).
    ///    - Di sisi sebaliknya, kedua pemain sama-sama mendorong maju ke arah tuas (-Z).
    ///    - Tuas bergeser mundur -> Volume BERKURANG (100 -> 90 -> 80 -> 70...).
    /// 
    /// 3. Jika satu pemain di sisi depan dan satu di sisi sebalik, atau salah satu berhenti dorong,
    ///    tuas TIDAK AKAN BERGERAK.
    /// 
    /// 4. Ketika mencapai target 70 m³ dan ditahan 0.8 detik, tuas terkunci permanen!
    /// </summary>
    public class CoopVolumeSlider : MonoBehaviour
    {
        [Header("Slider Track & Design Config")]
        [Tooltip("Transform gagang slider yang bergeser sepanjang sumbu lokal Z.")]
        [SerializeField] private Transform sliderHandle;

        [Tooltip("Batas posisi lokal Z minimum gagang slider (meter). Default: -3.0 m.")]
        [SerializeField] private float minTrackZ = -3f;

        [Tooltip("Batas posisi lokal Z maksimum gagang slider (meter). Default: 3.0 m.")]
        [SerializeField] private float maxTrackZ = 3f;

        [Tooltip("Nilai volume minimum pada ujung bawah slider (m³). Default: 0 m³.")]
        [SerializeField] private float minVolume = 0f;

        [Tooltip("Nilai volume maksimum pada ujung atas slider (m³). Default: 100 m³.")]
        [SerializeField] private float maxVolume = 100f;

        [Tooltip("Interval langkah pergeseran volume saat didorong (m³). Default: 10 m³ (setiap slide = 10).")]
        [SerializeField] private float volumeStep = 10f;

        [Tooltip("Target volume cairan cat kolam balok (m³). Default: 70 m³.")]
        [SerializeField] private float targetVolume = 70f;

        [Tooltip("Toleransi selisih volume terhadap target agar timer penguncian berjalan (±m³). Default: 1.0 m³.")]
        [SerializeField] private float volumeTolerance = 1f;

        [Tooltip("Durasi menahan slider pada rentang target sebelum terkunci otomatis (detik). Default: 0.8 detik.")]
        [SerializeField] private float targetHoldDuration = 0.8f;

        [Tooltip("Kecepatan pergeseran gagang slider saat didorong (meter/detik). Default: 1.8 m/s.")]
        [SerializeField] private float pushSpeed = 1.8f;

        [Tooltip("Ambang deadzone input stik/arah saat mendorong slider.")]
        [Range(0.05f, 0.5f)]
        [SerializeField] private float inputDeadzone = 0.2f;

        [Header("Display & Feedback (TextMeshPro World)")]
        [Tooltip("Komponen TextMeshPro (World) penampil angka volume 3D.")]
        [SerializeField] private TMP_Text volumeDisplayText;

        [Tooltip("Komponen TextMeshPro cadangan untuk sisi sebaliknya.")]
        [SerializeField] private TMP_Text volumeDisplayTextReverse;

        [Tooltip("Ukuran font default untuk TextMeshPro penampil volume.")]
        [SerializeField] private float displayFontSize = 3.2f;

        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip slideMovingSound;
        [SerializeField] private AudioClip targetSuccessSound;

        [Header("Events")]
        public UnityEvent<float> OnVolumeChanged = new UnityEvent<float>();
        public UnityEvent OnTargetVolumeReached = new UnityEvent();

        public float CurrentVolume => _currentVolume;
        public bool IsLocked => _isLocked;
        public bool IsCompleted => _isLocked;
        public float TargetVolume => targetVolume;
        public float VolumeStep => volumeStep;
        public float VolumeTolerance => volumeTolerance;
        public float TargetHoldDuration => targetHoldDuration;
        public float PushSpeed => pushSpeed;
        public TMP_Text VolumeDisplayText => volumeDisplayText;

        public bool P1InTrigger => _p1InTrigger;
        public bool P2InTrigger => _p2InTrigger;

        private float _currentVolume = 0f;
        private bool _p1InTrigger = false;
        private bool _p2InTrigger = false;
        private BasePlayerController _p1Controller;
        private BasePlayerController _p2Controller;
        private PolyController _cachedPoly;
        private OllyController _cachedOlly;
        private float _targetHoldTimer = 0f;
        private bool _isLocked = false;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            RefreshPlayerCache();
            EnsureVolumeDisplayTMP();
            UpdateVolumeDisplay();
        }

        private void OnEnable()
        {
            RefreshPlayerCache();
        }

        /// <summary>
        /// Meng-cache referensi pemain Poly dan Olly satu kali saat Awake/OnEnable
        /// sehingga tidak pernah memanggil GameObject.Find di dalam Update.
        /// </summary>
        public void RefreshPlayerCache()
        {
            if (_cachedPoly == null) _cachedPoly = Object.FindAnyObjectByType<PolyController>();
            if (_cachedOlly == null) _cachedOlly = Object.FindAnyObjectByType<OllyController>();

            if (_p1Controller == null && _cachedPoly != null) _p1Controller = _cachedPoly;
            if (_p2Controller == null && _cachedOlly != null) _p2Controller = _cachedOlly;
        }

        private void EnsureVolumeDisplayTMP()
        {
            Transform bvd = transform.Find("Big_Volume_Display");
            if (bvd != null)
            {
                var tmpFront = bvd.Find("Display_Front")?.GetComponent<TextMeshPro>() ?? bvd.GetComponent<TextMeshPro>();
                if (tmpFront == null) tmpFront = bvd.gameObject.AddComponent<TextMeshPro>();
                tmpFront.fontSize = displayFontSize;
                tmpFront.alignment = TextAlignmentOptions.Center;
                tmpFront.fontStyle = FontStyles.Bold;
                volumeDisplayText = tmpFront;

                var tmpBack = bvd.Find("Display_Back")?.GetComponent<TextMeshPro>();
                if (tmpBack != null)
                {
                    tmpBack.fontSize = displayFontSize;
                    tmpBack.alignment = TextAlignmentOptions.Center;
                    tmpBack.fontStyle = FontStyles.Bold;
                    volumeDisplayTextReverse = tmpBack;
                }
            }

            if (volumeDisplayText == null)
            {
                volumeDisplayText = GetComponentInChildren<TMP_Text>(true);
            }
        }

        private void Update()
        {
            if (_isLocked) return;

            HandlePushing();
            CheckTargetAlignment();
        }

        public void SetPlayerInTrigger(int playerNumber, bool inTrigger, BasePlayerController controller = null)
        {
            if (playerNumber == 1)
            {
                _p1InTrigger = inTrigger;
                if (controller != null) _p1Controller = controller;
                else if (inTrigger && _p1Controller == null) _p1Controller = _cachedPoly;
            }
            else if (playerNumber == 2)
            {
                _p2InTrigger = inTrigger;
                if (controller != null) _p2Controller = controller;
                else if (inTrigger && _p2Controller == null) _p2Controller = _cachedOlly;
            }
        }

        public void SetPlayerPushing(int playerNumber, bool isPushing)
        {
            SetPlayerInTrigger(playerNumber, isPushing);
        }

        public void SetPlayerPushing(BasePlayerController player, bool isPushing)
        {
            if (player == null) return;
            bool isP1 = (player.Type == PlayerType.Poly);
            SetPlayerInTrigger(isP1 ? 1 : 2, isPushing, player);
        }

        /// <summary>
        /// Mengecek apakah sesi berjalan dalam mode Solo (hanya 1 karakter aktif di scene atau Developer Mode aktif).
        /// </summary>
        private bool IsSoloOrDevMode()
        {
            if (PolyAndOlly.Core.DeveloperModeManager.IsDeveloperModeActive) return true;

            bool polyPresent = _cachedPoly != null && _cachedPoly.gameObject.activeInHierarchy;
            bool ollyPresent = _cachedOlly != null && _cachedOlly.gameObject.activeInHierarchy;

            return !(polyPresent && ollyPresent);
        }

        /// <summary>
        /// Mendapatkan posisi Z relatif pemain terhadap tuas (dalam sistem koordinat lokal sliderHandle).
        /// Jika relZ < -0.15f -> Pemain di Sisi Depan (Selatan / South).
        /// Jika relZ > +0.15f -> Pemain di Sisi Sebaliknya (Utara / North).
        /// </summary>
        public float GetPlayerRelativeZ(Transform playerTr)
        {
            if (sliderHandle == null || playerTr == null) return 0f;
            return sliderHandle.InverseTransformPoint(playerTr.position).z;
        }

        /// <summary>
        /// Memeriksa apakah pemain aktif bergerak menuju arah dunia target (worldDirection).
        /// Mendukung input kamera dinamis (DesiredMoveDirection), kecepatan fisik, maupun input tombol langsung.
        /// </summary>
        public bool IsPlayerMovingTowards(BasePlayerController controller, Vector3 worldDirection, InputSourceType fallbackProfile)
        {
            if (controller != null)
            {
                // 1. Arah gerak yang diinginkan (DesiredMoveDirection) dari kontroler pemain
                if (Vector3.Dot(controller.DesiredMoveDirection, worldDirection) > inputDeadzone)
                {
                    return true;
                }

                // 2. Kecepatan fisik jika pemain bergerak
                if (Vector3.Dot(controller.GetLinearVelocity(), worldDirection) > inputDeadzone)
                {
                    return true;
                }

                // 3. Jika karakter menghadap worldDirection dan menekan input maju
                if (Vector3.Dot(controller.transform.forward, worldDirection) > 0.4f && controller.RawMoveInput.y > inputDeadzone)
                {
                    return true;
                }

                // 4. Input langsung sumbu Y
                if (worldDirection.z > 0.4f && controller.RawMoveInput.y > inputDeadzone)
                {
                    return true;
                }
                if (worldDirection.z < -0.4f && controller.RawMoveInput.y < -inputDeadzone)
                {
                    return true;
                }
            }

            // 5. Input terisolasi PlayerActionMapping (anti-crosstalk)
            InputSourceType src = controller != null ? controller.GetEffectiveInputSource() : fallbackProfile;
            Gamepad pad = controller != null ? controller.GetEffectiveGamepad() : null;
            Vector2 move = PlayerActionMapping.ReadMoveInput(src, pad);

            if (worldDirection.z > 0.4f && move.y > inputDeadzone) return true;
            if (worldDirection.z < -0.4f && move.y < -inputDeadzone) return true;

            return false;
        }

        /// <summary>
        /// Mengecek apakah pemain di Sisi Depan (Selatan) dan mendorong maju (+Z) untuk MENAMBAH volume.
        /// </summary>
        public bool IsPlayerPushingForward(BasePlayerController controller, InputSourceType fallbackProfile)
        {
            Transform tr = controller != null ? controller.transform : null;
            if (tr == null)
            {
                // Fallback pencarian transform
                if (controller == null)
                {
                    var poly = _cachedPoly != null ? _cachedPoly.gameObject : GameObject.Find("Poly");
                    var olly = _cachedOlly != null ? _cachedOlly.gameObject : GameObject.Find("Olly");
                    tr = (fallbackProfile == InputSourceType.KeyboardProfile1) ? poly?.transform : olly?.transform;
                }
            }

            float relZ = GetPlayerRelativeZ(tr);
            // Pemain harus berada di sisi depan (Z lokal negatif)
            if (relZ > 0.15f) return false;

            return IsPlayerMovingTowards(controller, Vector3.forward, fallbackProfile);
        }

        /// <summary>
        /// Mengecek apakah pemain berada di Sisi Sebaliknya (Utara) dan mendorong maju (-Z) untuk MENGURANGI volume.
        /// </summary>
        public bool IsPlayerPushingReverse(BasePlayerController controller, InputSourceType fallbackProfile)
        {
            Transform tr = controller != null ? controller.transform : null;
            if (tr == null)
            {
                if (controller == null)
                {
                    var poly = _cachedPoly != null ? _cachedPoly.gameObject : GameObject.Find("Poly");
                    var olly = _cachedOlly != null ? _cachedOlly.gameObject : GameObject.Find("Olly");
                    tr = (fallbackProfile == InputSourceType.KeyboardProfile1) ? poly?.transform : olly?.transform;
                }
            }

            float relZ = GetPlayerRelativeZ(tr);
            // Pemain harus berada di sisi sebaliknya (Z lokal positif)
            if (relZ < -0.15f) return false;

            return IsPlayerMovingTowards(controller, Vector3.back, fallbackProfile);
        }

        private void HandlePushing()
        {
            bool isSoloMode = IsSoloOrDevMode();

            // Status dorongan P1 (Poly)
            bool p1PushFwd = _p1InTrigger && IsPlayerPushingForward(_p1Controller, InputSourceType.KeyboardProfile1);
            bool p1PushRev = _p1InTrigger && IsPlayerPushingReverse(_p1Controller, InputSourceType.KeyboardProfile1);

            // Status dorongan P2 (Olly)
            bool p2PushFwd = _p2InTrigger && IsPlayerPushingForward(_p2Controller, InputSourceType.KeyboardProfile2);
            bool p2PushRev = _p2InTrigger && IsPlayerPushingReverse(_p2Controller, InputSourceType.KeyboardProfile2);

            float pushDirection = 0f;

            if (isSoloMode)
            {
                if (p1PushFwd || p2PushFwd) pushDirection = 1f;
                else if (p1PushRev || p2PushRev) pushDirection = -1f;
            }
            else
            {
                // 1. KEDUA PEMAIN DI SISI DEPAN (SELATAN) & SAMA-SAMA DORONG MAJU -> MENAMBAH VOLUME (+10 m³)
                if (p1PushFwd && p2PushFwd)
                {
                    pushDirection = 1f;
                }
                // 2. KEDUA PEMAIN KE SISI SEBALIKNYA (UTARA) & SAMA-SAMA DORONG MAJU KE ARAH TUAS -> MENGURANGI VOLUME (-10 m³)
                else if (p1PushRev && p2PushRev)
                {
                    pushDirection = -1f;
                }
            }

            if (Mathf.Abs(pushDirection) > 0.01f && sliderHandle != null)
            {
                Vector3 localPos = sliderHandle.localPosition;
                localPos.z = Mathf.Clamp(localPos.z + pushDirection * pushSpeed * Time.deltaTime, minTrackZ, maxTrackZ);
                sliderHandle.localPosition = localPos;

                // Konversi posisi Z menjadi nilai volume dengan kelipatan volumeStep (setiap slide = 10)
                float t = Mathf.InverseLerp(minTrackZ, maxTrackZ, localPos.z);
                float rawVolume = Mathf.Lerp(minVolume, maxVolume, t);
                float steppedVolume = volumeStep > 0f
                    ? Mathf.Round(rawVolume / volumeStep) * volumeStep
                    : Mathf.Round(rawVolume);

                float newVolume = Mathf.Clamp(steppedVolume, minVolume, maxVolume);

                if (!Mathf.Approximately(newVolume, _currentVolume))
                {
                    _currentVolume = newVolume;
                    UpdateVolumeDisplay();
                    OnVolumeChanged?.Invoke(_currentVolume);

                    if (slideMovingSound != null && audioSource != null && !audioSource.isPlaying)
                    {
                        audioSource.PlayOneShot(slideMovingSound);
                    }
                }
            }
        }

        private void CheckTargetAlignment()
        {
            // Jika angka berada di dalam rentang targetVolume ± volumeTolerance (70 ± 1)
            if (Mathf.Abs(_currentVolume - targetVolume) <= volumeTolerance)
            {
                _targetHoldTimer += Time.deltaTime;

                if (_targetHoldTimer >= targetHoldDuration)
                {
                    LockAndActivate();
                }
            }
            else
            {
                _targetHoldTimer = 0f;
            }
        }

        public void LockAndActivate()
        {
            _isLocked = true;
            _currentVolume = targetVolume;

            if (sliderHandle != null)
            {
                float t = Mathf.InverseLerp(minVolume, maxVolume, targetVolume);
                Vector3 localPos = sliderHandle.localPosition;
                localPos.z = Mathf.Lerp(minTrackZ, maxTrackZ, t);
                sliderHandle.localPosition = localPos;
            }

            UpdateVolumeDisplay();

            if (volumeDisplayText != null)
            {
                volumeDisplayText.color = Color.green;
            }
            if (volumeDisplayTextReverse != null)
            {
                volumeDisplayTextReverse.color = Color.green;
            }

            if (targetSuccessSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(targetSuccessSound);
            }

            Debug.Log($"[CoopVolumeSlider] TARGET VOLUME TEPAT: {_currentVolume} m³! GENERATOR CAT AKTIF!");
            OnTargetVolumeReached?.Invoke();
        }

        /// <summary>
        /// Developer Cheat: Selesaikan puzzle slider volume secara instan ke targetVolume (70 m³).
        /// </summary>
        public void DevCompleteVolumeSlider()
        {
            LockAndActivate();
            Debug.Log("<color=green>[DeveloperMode]</color> Slider Volume 70 m³ selesai via cheat!");
        }

        private void UpdateVolumeDisplay()
        {
            bool isAtTarget = Mathf.Abs(_currentVolume - targetVolume) <= volumeTolerance;
            string txt = $"VOLUME: {_currentVolume:0} m³\n(Target: {targetVolume:0} m³)";
            Color col = isAtTarget ? Color.green : Color.yellow;

            if (volumeDisplayText != null)
            {
                volumeDisplayText.text = txt;
                volumeDisplayText.color = col;
            }

            if (volumeDisplayTextReverse != null)
            {
                volumeDisplayTextReverse.text = txt;
                volumeDisplayTextReverse.color = col;
            }
        }
    }
}
