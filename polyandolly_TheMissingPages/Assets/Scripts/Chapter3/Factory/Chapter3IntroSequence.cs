using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Core;
using Chapter3.Painting;

namespace Chapter3.Factory
{
    /// <summary>
    /// Pengatur cutscene pembuka Chapter 3:
    /// - Truk Delivery_Truck mundur masuk melalui gerbang garasi pabrik.
    /// - Pintu garasi roll-up masuk (RollingGarageDoor) menggulung terbuka ke atas.
    /// - Input kedua pemain (Poly & Olly) dinonaktifkan di awal sekuens.
    /// - Pemain berada di dalam bak kargo truk, lalu melompat turun ke lantai pabrik setelah truk parkir.
    /// - Input pemain diaktifkan kembali dan gameplay dimulai.
    /// </summary>
    [DisallowMultipleComponent]
    public class Chapter3IntroSequence : MonoBehaviour
    {
        [Header("Truck Root & Anchors")]
        [Tooltip("Transform root truk pengangkut (Delivery_Truck).")]
        [SerializeField] private Transform truckRoot;

        [Tooltip("Titik penampung pemain di dalam bak kargo truk.")]
        [SerializeField] private Transform cargoBedAnchor;

        [Tooltip("Pintu belakang kiri bak truk.")]
        [SerializeField] private Transform rearCargoDoorLeft;

        [Tooltip("Pintu belakang kanan bak truk.")]
        [SerializeField] private Transform rearCargoDoorRight;

        [Tooltip("Sudut rotasi buka pintu kargo belakang (derajat). Default: 105°.")]
        [SerializeField] private float cargoDoorOpenAngle = 105f;

        [Header("Truck Positions & Speed")]
        [Tooltip("Posisi awal truk di luar gerbang pabrik (sebelum mundur). Default: Z = -40f.")]
        [SerializeField] private Vector3 truckOutsidePos = new Vector3(0f, 0f, -40f);

        [Tooltip("Posisi parkir truk di dalam pabrik (setelah mundur). Default: Z = -14f.")]
        [SerializeField] private Vector3 truckParkPos = new Vector3(0f, 0f, -14f);

        [Tooltip("Kecepatan mundur truk (m/s). Default: 5.5 m/s.")]
        [SerializeField] private float reverseSpeed = 5.5f;

        [Tooltip("Lampu mundur truk yang menyala saat bergerak mundur.")]
        [SerializeField] private Light[] reverseLights;

        [Header("Entrance Garage Roll-Up Door")]
        [Tooltip("Komponen RollingGarageDoor pintu masuk pabrik.")]
        [SerializeField] private RollingGarageDoor entranceDoor;

        [Tooltip("Fallback transform pintu garasi jika tidak menggunakan komponen RollingGarageDoor.")]
        [SerializeField] private Transform entranceGarageDoorTransform;

        [Tooltip("Ketinggian gulung buka pintu roll-up (meter). Default: 5.5 m.")]
        [SerializeField] private float rollUpOpenHeight = 5.5f;

        [Tooltip("Kecepatan naik pintu roll-up (meter/detik). Default: 2.2 m/s.")]
        [SerializeField] private float doorOpenSpeed = 2.2f;

        [Header("Player Exit Points")]
        [Tooltip("Titik mendarat Player 1 (Poly) di lantai pabrik.")]
        [SerializeField] private Transform cargoExitPointP1;

        [Tooltip("Titik mendarat Player 2 (Olly) di lantai pabrik.")]
        [SerializeField] private Transform cargoExitPointP2;

        [Tooltip("Durasi animasi lompat/turun pemain dari bak truk ke lantai (detik).")]
        [SerializeField] private float playerDismountHopDuration = 0.65f;

        [Header("Camera & Cutscene Settings")]
        [Tooltip("Kamera cutscene pengarah pandangan saat intro berlangsung.")]
        [SerializeField] private Camera cutsceneCamera;

        [Header("Split Screen & Player Cameras")]
        [Tooltip("Kamera Player 1 (Poly) yang akan diaktifkan setelah cutscene selesai.")]
        [SerializeField] private Camera polyCamera;

        [Tooltip("Kamera Player 2 (Olly) yang akan diaktifkan setelah cutscene selesai.")]
        [SerializeField] private Camera ollyCamera;

        [Tooltip("Canvas UI garis pemisah layar split-screen yang akan diaktifkan setelah cutscene selesai.")]
        [SerializeField] private GameObject splitScreenUI;

        [Tooltip("Izinkan melewati cutscene intro (Space / Escape / Gamepad South).")]
        [SerializeField] private bool allowSkip = true;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip truckReverseBeepSound;
        [SerializeField] private AudioClip truckEngineSound;
        [SerializeField] private AudioClip truckBrakeSound;
        [SerializeField] private AudioClip garageDoorRollSound;
        [SerializeField] private AudioClip cargoDoorOpenSound;

        [Header("Events")]
        public UnityEvent OnCutsceneStarted = new UnityEvent();
        public UnityEvent OnCutsceneFinished = new UnityEvent();

        public static Chapter3IntroSequence Instance { get; private set; }
        public bool IsCutscenePlaying => _isPlaying;
        public bool HasFinished => _hasFinished;

        private bool _isPlaying = false;
        private bool _hasFinished = false;
        private BasePlayerController _poly;
        private BasePlayerController _olly;
        private Coroutine _cutsceneCoroutine;
        private Vector3 _doorInitialLocalPos;
        private GameObject _cachedSeparatorLine;

        private void Awake()
        {
            Instance = this;
            _isPlaying = false;
            _hasFinished = false;

            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            AutoDiscoverReferences();

            if (entranceGarageDoorTransform != null)
            {
                _doorInitialLocalPos = entranceGarageDoorTransform.localPosition;
            }

            if (cutsceneCamera != null)
            {
                cutsceneCamera.transform.localPosition = new Vector3(-6.0f, 3.8f, -7.5f);
                cutsceneCamera.transform.localRotation = Quaternion.Euler(14f, 142f, 0f);
                cutsceneCamera.fieldOfView = 60f;
                cutsceneCamera.depth = 10f;
                cutsceneCamera.rect = new Rect(0f, 0f, 1f, 1f);

                if (cutsceneCamera.GetComponent<AudioListener>() == null)
                {
                    cutsceneCamera.gameObject.AddComponent<AudioListener>();
                }
            }

            // Nonaktifkan split screen selama intro agar layar tampil penuh (single full screen)
            SetSplitScreenActive(false);
            SetReverseLights(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private IEnumerator Start()
        {
            if (truckRoot != null) truckRoot.position = truckOutsidePos;
            SetReverseLights(false);

            // Tunggu 1 frame agar karakter & CoopInputManager terinisialisasi
            yield return null;

            ResolvePlayers();
            LockPlayers();
            PositionPlayersInCargoBed();


            ResolvePlayers();

            StartCutscene();
        }

        private void Update()
        {
            if (!_hasFinished)
            {
                // Safety Guard: Selama cutscene intro belum selesai (sejak Awake hingga pintu box truk terbuka),
                // paksa kamera pemain & garis pemisah split-screen tetap NONAKTIF, dan kamera cutscene tetap AKTIF!
                if (polyCamera != null && polyCamera.gameObject.activeSelf) polyCamera.gameObject.SetActive(false);
                if (ollyCamera != null && ollyCamera.gameObject.activeSelf) ollyCamera.gameObject.SetActive(false);
                if (splitScreenUI != null && splitScreenUI.activeSelf) splitScreenUI.SetActive(false);
                if (cutsceneCamera != null && !cutsceneCamera.gameObject.activeSelf) cutsceneCamera.gameObject.SetActive(true);

                // Garansi absolut: Jangan biarkan ada SeparatorLine yang aktif selama intro berlangsung (cached check)
                if (_cachedSeparatorLine == null && Time.frameCount % 15 == 1)
                {
                    var sepObj = GameObject.Find("SeparatorLine");
                    if (sepObj != null) _cachedSeparatorLine = sepObj;
                }
                if (_cachedSeparatorLine != null && _cachedSeparatorLine.activeSelf)
                {
                    _cachedSeparatorLine.SetActive(false);
                }
            }

            if (_isPlaying && allowSkip)
            {
                bool skipRequested = false;
                Keyboard kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                {
                    skipRequested = true;
                }

                Gamepad pad = Gamepad.current;
                if (pad != null && (pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))
                {
                    skipRequested = true;
                }

                if (skipRequested)
                {
                    SkipCutsceneImmediate();
                }
            }
        }

        private void AutoDiscoverReferences()
        {
            if (truckRoot == null)
            {
                var allTrans = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var t in allTrans)
                {
                    if (t.name == "Entrance_Delivery_Truck" || t.name == "Delivery_Truck")
                    {
                        truckRoot = t;
                        break;
                    }
                }
            }

            if (entranceDoor == null)
            {
                var allDoors = Object.FindObjectsByType<RollingGarageDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var d in allDoors)
                {
                    if (d.name.Contains("Entrance"))
                    {
                        entranceDoor = d;
                        break;
                    }
                }
                if (entranceDoor == null) entranceDoor = GetComponentInChildren<RollingGarageDoor>();
            }

            if (entranceGarageDoorTransform == null && entranceDoor != null)
            {
                entranceGarageDoorTransform = entranceDoor.transform;
            }

            if (cargoBedAnchor == null && truckRoot != null)
            {
                Transform bed = truckRoot.Find("Truck_Cargo_Bed") ?? truckRoot.Find("CargoBed") ?? truckRoot.Find("Bed");
                cargoBedAnchor = bed != null ? bed : truckRoot;
            }

            if (cargoExitPointP1 == null)
            {
                GameObject p1Anchor = GameObject.Find("CargoExitPoint_P1") ?? GameObject.Find("Poly_Floor_Spawn");
                if (p1Anchor != null) cargoExitPointP1 = p1Anchor.transform;
            }

            if (cargoExitPointP2 == null)
            {
                GameObject p2Anchor = GameObject.Find("CargoExitPoint_P2") ?? GameObject.Find("Olly_Floor_Spawn");
                if (p2Anchor != null) cargoExitPointP2 = p2Anchor.transform;
            }

            if (cutsceneCamera == null)
            {
                var allCams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in allCams)
                {
                    if (c.name == "Intro_Cutscene_Camera" || c.name == "CutsceneCamera")
                    {
                        cutsceneCamera = c;
                        break;
                    }
                }
            }

            if (polyCamera == null)
            {
                var allCams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in allCams)
                {
                    if (c.name == "Poly Camera")
                    {
                        polyCamera = c;
                        break;
                    }
                }
            }

            if (ollyCamera == null)
            {
                var allCams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in allCams)
                {
                    if (c.name == "Olly Camera")
                    {
                        ollyCamera = c;
                        break;
                    }
                }
            }

            if (splitScreenUI == null)
            {
                var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var canvas in allCanvases)
                {
                    if (canvas.name == "SplitScreenUI")
                    {
                        splitScreenUI = canvas.gameObject;
                        break;
                    }
                }
            }
        }

        public void StartCutscene()
        {
            if (_isPlaying || _hasFinished) return;

            ResolvePlayers();
            _cutsceneCoroutine = StartCoroutine(CutsceneSequenceRoutine());
        }

        public void SkipCutsceneImmediate()
        {
            if (_hasFinished) return;

            if (_cutsceneCoroutine != null)
            {
                StopCoroutine(_cutsceneCoroutine);
                _cutsceneCoroutine = null;
            }

            ResolvePlayers();

            if (truckRoot != null) truckRoot.position = truckParkPos;

            if (entranceDoor != null)
            {
                entranceDoor.OpenDoor();
            }
            else if (entranceGarageDoorTransform != null)
            {
                entranceGarageDoorTransform.localPosition = _doorInitialLocalPos + Vector3.up * rollUpOpenHeight;
            }

            OpenCargoDoorsImmediate();
            PositionPlayersInCargoBed();
            SetSplitScreenActive(true);
            UnlockPlayers();
            SetReverseLights(false);

            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }

            _isPlaying = false;
            _hasFinished = true;

            Debug.Log("<color=green>[Chapter3IntroSequence]</color> Cutscene intro dilewati. Layar beralih ke Split Screen & kontrol pemain aktif!");
            OnCutsceneFinished?.Invoke();
        }

        private IEnumerator CutsceneSequenceRoutine()
        {
            _isPlaying = true;
            OnCutsceneStarted?.Invoke();
            Debug.Log("<color=cyan>[Chapter3IntroSequence]</color> Memulai Cutscene Intro Chapter 3 (Full Screen)...");

            // 1. Nonaktifkan kontrol pemain, tempatkan di dalam bak truk, dan pastikan layar Single Full Screen
            LockPlayers();
            PositionPlayersInCargoBed();
            SetSplitScreenActive(false);

            if (truckRoot != null) truckRoot.position = truckOutsidePos;

            // Kamera intro awal memfokuskan pintu gerbang masuk pabrik
            if (cutsceneCamera != null)
            {
                cutsceneCamera.transform.localPosition = new Vector3(-6.0f, 3.8f, -7.5f);
                cutsceneCamera.transform.localRotation = Quaternion.Euler(14f, 142f, 0f);
            }

            yield return new WaitForSeconds(0.4f);

            // 2. Pintu garasi roll-up masuk menggulung terbuka ke atas
            if (entranceDoor != null)
            {
                entranceDoor.OpenDoor();
                yield return new WaitForSeconds(1.8f);
            }
            else if (entranceGarageDoorTransform != null)
            {
                PlaySound(garageDoorRollSound);
                Vector3 startPos = entranceGarageDoorTransform.localPosition;
                Vector3 targetPos = _doorInitialLocalPos + Vector3.up * rollUpOpenHeight;
                float duration = doorOpenSpeed > 0f ? (rollUpOpenHeight / doorOpenSpeed) : 2.0f;
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                    entranceGarageDoorTransform.localPosition = Vector3.Lerp(startPos, targetPos, t);
                    yield return null;
                }
                entranceGarageDoorTransform.localPosition = targetPos;
            }

            yield return new WaitForSeconds(0.3f);

            // 3. Truk menyalakan lampu mundur & alarm beeper, mundur masuk ke pabrik
            //    Kamera cutscene beranimasi melacak pergerakan truk (Smooth Cinematic Tracking)
            SetReverseLights(true);

            if (audioSource != null && truckReverseBeepSound != null)
            {
                audioSource.clip = truckReverseBeepSound;
                audioSource.loop = true;
                audioSource.Play();
            }

            if (truckRoot != null)
            {
                Vector3 startPos = truckRoot.position;
                float moveDist = Vector3.Distance(startPos, truckParkPos);
                float moveDuration = reverseSpeed > 0f ? (moveDist / reverseSpeed) : 3.5f;
                float moveElapsed = 0f;

                Vector3 camStartPos = cutsceneCamera != null ? cutsceneCamera.transform.position : new Vector3(-6.0f, 3.8f, -7.5f);
                Vector3 camEndPos = new Vector3(-5.0f, 3.2f, -8.5f);

                while (moveElapsed < moveDuration)
                {
                    moveElapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, moveElapsed / moveDuration);
                    truckRoot.position = Vector3.Lerp(startPos, truckParkPos, t);
                    KeepPlayersInCargoBed();

                    if (cutsceneCamera != null)
                    {
                        cutsceneCamera.transform.position = Vector3.Lerp(camStartPos, camEndPos, t);
                        Vector3 targetLookAt = truckRoot.position + Vector3.up * 1.6f + truckRoot.forward * -1.2f;
                        cutsceneCamera.transform.rotation = Quaternion.Slerp(
                            cutsceneCamera.transform.rotation,
                            Quaternion.LookRotation(targetLookAt - cutsceneCamera.transform.position),
                            4f * Time.deltaTime
                        );
                    }

                    yield return null;
                }
                truckRoot.position = truckParkPos;
            }

            SetReverseLights(false);
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
            PlaySound(truckBrakeSound);

            yield return new WaitForSeconds(0.4f);

            // 4. Buka pintu kargo belakang truk
            PlaySound(cargoDoorOpenSound);
            yield return StartCoroutine(AnimateCargoDoorsOpen());

            yield return new WaitForSeconds(0.35f);

            // 5. Matikan kamera cutscene, beralih ke Split Screen & aktifkan kontrol pemain
            //    Pemain TIDAK dilontar/dilompatkan otomatis: Pemain berada di bak truk dan berjalan keluar sendiri!
            SetSplitScreenActive(true);
            UnlockPlayers();

            _isPlaying = false;
            _hasFinished = true;

            Debug.Log("<color=green>[Chapter3IntroSequence]</color> Pintu box truk terbuka! Layar beralih ke Split Screen & pemain bebas berjalan keluar sendiri dari bak truk.");
            OnCutsceneFinished?.Invoke();
        }

        /// <summary>
        /// Mengatur transisi antara kamera cutscene (full screen tunggal) dan split-screen gameplay.
        /// Saat active = false: Layar full screen cutscene, player cameras & split divider dinonaktifkan.
        /// Saat active = true: Kamera cutscene nonaktif, player cameras & split divider aktif.
        /// </summary>
        public void SetSplitScreenActive(bool active)
        {
            if (cutsceneCamera != null)
            {
                cutsceneCamera.gameObject.SetActive(!active);
                var cutsceneListener = cutsceneCamera.GetComponent<AudioListener>();
                if (cutsceneListener != null) cutsceneListener.enabled = !active;
            }

            if (polyCamera != null)
            {
                polyCamera.gameObject.SetActive(active);
                var polyListener = polyCamera.GetComponent<AudioListener>();
                if (polyListener != null) polyListener.enabled = active;

                if (active)
                {
                    var polyCC = polyCamera.GetComponent<PolyAndOlly.Cameras.CameraController>();
                    if (polyCC != null) polyCC.SnapToTarget();
                }
            }

            if (ollyCamera != null)
            {
                ollyCamera.gameObject.SetActive(active);

                if (active)
                {
                    var ollyCC = ollyCamera.GetComponent<PolyAndOlly.Cameras.CameraController>();
                    if (ollyCC != null) ollyCC.SnapToTarget();
                }
            }

            if (splitScreenUI != null)
            {
                splitScreenUI.SetActive(active);
            }

            // Garansi absolut: Pastikan SEMUA objek bernama SeparatorLine disembunyikan saat cutscene
            var allImgs = Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var img in allImgs)
            {
                if (img.name == "SeparatorLine")
                {
                    img.gameObject.SetActive(active);
                }
            }
        }

        private void ResolvePlayers()
        {
            if (_poly == null)
            {
                GameObject polyGo = GameObject.Find("Poly");
                if (polyGo != null) _poly = polyGo.GetComponent<BasePlayerController>();
            }

            if (_olly == null)
            {
                GameObject ollyGo = GameObject.Find("Olly");
                if (ollyGo != null) _olly = ollyGo.GetComponent<BasePlayerController>();
            }
        }

        private void LockPlayers()
        {
            if (_poly != null)
            {
                _poly.IsMovementLocked = true;
                _poly.SetInputActive(false);
                CharacterController cc = _poly.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
            }

            if (_olly != null)
            {
                _olly.IsMovementLocked = true;
                _olly.SetInputActive(false);
                CharacterController cc = _olly.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
            }
        }

        private void UnlockPlayers()
        {
            if (_poly != null)
            {
                CharacterController cc = _poly.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = true;
                _poly.IsMovementLocked = false;
                _poly.SetInputActive(true);
            }

            if (_olly != null)
            {
                CharacterController cc = _olly.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = true;
                _olly.IsMovementLocked = false;
                _olly.SetInputActive(true);
            }
        }

        private void PositionPlayersInCargoBed()
        {
            Vector3 bedCenter = cargoBedAnchor != null ? cargoBedAnchor.position : (truckRoot != null ? truckRoot.position + Vector3.up * 1.0f : Vector3.zero);
            Vector3 bedOffset = Vector3.up * 0.15f;
            Vector3 lookDir = truckRoot != null ? -truckRoot.forward : Vector3.forward;

            if (_poly != null)
            {
                _poly.transform.position = bedCenter + (truckRoot != null ? truckRoot.right * -0.65f : Vector3.left * 0.65f) + bedOffset;
                _poly.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
            }

            if (_olly != null)
            {
                _olly.transform.position = bedCenter + (truckRoot != null ? truckRoot.right * 0.65f : Vector3.right * 0.65f) + bedOffset;
                _olly.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
            }
        }

        private void KeepPlayersInCargoBed()
        {
            Vector3 bedCenter = cargoBedAnchor != null ? cargoBedAnchor.position : (truckRoot != null ? truckRoot.position + Vector3.up * 1.0f : Vector3.zero);
            Vector3 bedOffset = Vector3.up * 0.15f;
            Vector3 lookDir = truckRoot != null ? -truckRoot.forward : Vector3.forward;

            if (_poly != null)
            {
                _poly.transform.position = bedCenter + (truckRoot != null ? truckRoot.right * -0.65f : Vector3.left * 0.65f) + bedOffset;
                _poly.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
            }

            if (_olly != null)
            {
                _olly.transform.position = bedCenter + (truckRoot != null ? truckRoot.right * 0.65f : Vector3.right * 0.65f) + bedOffset;
                _olly.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
            }
        }

        private IEnumerator AnimateCargoDoorsOpen()
        {
            float duration = 0.8f;
            float elapsed = 0f;

            Quaternion leftStart = rearCargoDoorLeft != null ? rearCargoDoorLeft.localRotation : Quaternion.identity;
            Quaternion rightStart = rearCargoDoorRight != null ? rearCargoDoorRight.localRotation : Quaternion.identity;

            Quaternion leftEnd = leftStart * Quaternion.Euler(0f, -cargoDoorOpenAngle, 0f);
            Quaternion rightEnd = rightStart * Quaternion.Euler(0f, cargoDoorOpenAngle, 0f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);

                if (rearCargoDoorLeft != null) rearCargoDoorLeft.localRotation = Quaternion.Slerp(leftStart, leftEnd, t);
                if (rearCargoDoorRight != null) rearCargoDoorRight.localRotation = Quaternion.Slerp(rightStart, rightEnd, t);
                yield return null;
            }

            if (rearCargoDoorLeft != null) rearCargoDoorLeft.localRotation = leftEnd;
            if (rearCargoDoorRight != null) rearCargoDoorRight.localRotation = rightEnd;
        }

        private void OpenCargoDoorsImmediate()
        {
            if (rearCargoDoorLeft != null) rearCargoDoorLeft.localRotation = Quaternion.Euler(0f, -cargoDoorOpenAngle, 0f);
            if (rearCargoDoorRight != null) rearCargoDoorRight.localRotation = Quaternion.Euler(0f, cargoDoorOpenAngle, 0f);
        }

        private IEnumerator AnimatePlayersDismount()
        {
            Vector3 polyTarget = cargoExitPointP1 != null ? cargoExitPointP1.position : new Vector3(-1.8f, 0.05f, -1.2f);
            Vector3 ollyTarget = cargoExitPointP2 != null ? cargoExitPointP2.position : new Vector3(1.8f, 0.05f, -1.2f);

            Vector3 polyStart = _poly != null ? _poly.transform.position : polyTarget;
            Vector3 ollyStart = _olly != null ? _olly.transform.position : ollyTarget;

            float duration = playerDismountHopDuration;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                float hopArc = Mathf.Sin(t * Mathf.PI) * 0.6f;

                if (_poly != null)
                {
                    Vector3 pos = Vector3.Lerp(polyStart, polyTarget, smoothT);
                    pos.y += hopArc;
                    _poly.transform.position = pos;
                    _poly.transform.rotation = Quaternion.Slerp(_poly.transform.rotation, Quaternion.LookRotation(Vector3.forward, Vector3.up), smoothT);
                }

                if (_olly != null)
                {
                    Vector3 pos = Vector3.Lerp(ollyStart, ollyTarget, smoothT);
                    pos.y += hopArc;
                    _olly.transform.position = pos;
                    _olly.transform.rotation = Quaternion.Slerp(_olly.transform.rotation, Quaternion.LookRotation(Vector3.forward, Vector3.up), smoothT);
                }

                yield return null;
            }

            if (_poly != null) _poly.transform.position = polyTarget;
            if (_olly != null) _olly.transform.position = ollyTarget;
        }

        private void SnapPlayersToFloor()
        {
            Vector3 polyTarget = cargoExitPointP1 != null ? cargoExitPointP1.position : new Vector3(-1.8f, 0.05f, -1.2f);
            Vector3 ollyTarget = cargoExitPointP2 != null ? cargoExitPointP2.position : new Vector3(1.8f, 0.05f, -1.2f);

            if (_poly != null)
            {
                _poly.transform.position = polyTarget;
                _poly.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            }

            if (_olly != null)
            {
                _olly.transform.position = ollyTarget;
                _olly.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            }
        }

        private void SetReverseLights(bool active)
        {
            if (reverseLights == null) return;
            for (int i = 0; i < reverseLights.Length; i++)
            {
                if (reverseLights[i] != null) reverseLights[i].enabled = active;
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
