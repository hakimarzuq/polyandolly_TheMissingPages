using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Core;

namespace Chapter3.Factory
{
    /// <summary>
    /// Cutscene Intro Chapter 3: Kedatangan Truk Pengantar & Pintu Garasi Masuk Roll-Up.
    /// Alur Sekuens:
    /// 1. Scene Start: Poly dan Olly berada di dalam bak kargo truk (Delivery_Truck). Input pemain dinonaktifkan.
    /// 2. Pintu garasi roll-up (EntranceGarageDoor) tertutup rapat.
    /// 3. Kamera cutscene memfokuskan gerbang. Motor garasi berderak, pintu roll-up menggulung naik ke atas.
    /// 4. Truk membunyikan alarm mundur (reverse beeper), lampu mundur menyala, dan truk bergerak mundur masuk ke pabrik.
    /// 5. Truk berhenti di posisi parkir, pintu bak truk terbuka.
    /// 6. Poly dan Olly otomatis melangkah/melompat turun ke lantai pabrik (di depan tombol slam).
    /// 7. Kontrol pemain diaktifkan kembali, gameplay dimulai!
    /// </summary>
    [DisallowMultipleComponent]
    public class Chapter3IntroTruckCutscene : MonoBehaviour
    {
        [Header("Truck Transforms")]
        [Tooltip("Transform root truk pengangkut.")]
        [SerializeField] private Transform truckRoot;

        [Tooltip("Titik penampung pemain di dalam bak kargo truk.")]
        [SerializeField] private Transform cargoBedAnchor;

        [Tooltip("Pintu belakang kiri bak truk.")]
        [SerializeField] private Transform rearCargoDoorLeft;

        [Tooltip("Pintu belakang kanan bak truk.")]
        [SerializeField] private Transform rearCargoDoorRight;

        [Tooltip("Sudut rotasi buka pintu kargo belakang (derajat). Default: 105°.")]
        [SerializeField] private float cargoDoorOpenAngle = 105f;

        [Header("Truck Movement")]
        [Tooltip("Posisi awal truk di luar gerbang pabrik (sebelum mundur).")]
        [SerializeField] private Vector3 outsideStartPos = new Vector3(0f, 0f, -22f);

        [Tooltip("Posisi parkir truk di dalam pabrik (setelah mundur).")]
        [SerializeField] private Vector3 parkedStopPos = new Vector3(0f, 0f, -4f);

        [Tooltip("Kecepatan mundur truk (meter/detik). Default: 4.5 m/s.")]
        [SerializeField] private float reverseSpeed = 4.5f;

        [Tooltip("Lampu mundur truk yang menyala saat bergerak mundur.")]
        [SerializeField] private Light[] reverseLights;

        [Header("Entrance Garage Roll-Up Door")]
        [Tooltip("Pintu roll-up garasi masuk pabrik yang menggulung ke atas.")]
        [SerializeField] private Transform entranceGarageDoor;

        [Tooltip("Ketinggian buka pintu roll-up garasi (meter). Default: 5.5 m.")]
        [SerializeField] private float rollUpOpenHeight = 5.5f;

        [Tooltip("Kecepatan naik pintu roll-up (meter/detik). Default: 2.2 m/s.")]
        [SerializeField] private float doorOpenSpeed = 2.2f;

        [Header("Player Drop / Spawn Points")]
        [Tooltip("Titik mendarat Poly (P1) di lantai pabrik.")]
        [SerializeField] private Transform polyFloorSpawn;

        [Tooltip("Titik mendarat Olly (P2) di lantai pabrik.")]
        [SerializeField] private Transform ollyFloorSpawn;

        [Tooltip("Durasi animasi lompat/turun pemain dari bak truk ke lantai (detik).")]
        [SerializeField] private float playerDismountHopDuration = 0.65f;

        [Header("Camera & Cutscene")]
        [Tooltip("Kamera cutscene pengarah pandangan saat intro berlangsung.")]
        [SerializeField] private Camera cutsceneCamera;

        [Tooltip("Lewati cutscene jika Developer Mode aktif atau tombol Skip ditekan.")]
        [SerializeField] private bool allowSkip = true;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip garageDoorRollSound;
        [SerializeField] private AudioClip reverseBeeperSound;
        [SerializeField] private AudioClip truckBrakeSound;
        [SerializeField] private AudioClip cargoDoorOpenSound;

        [Header("Events")]
        public UnityEvent OnCutsceneStarted = new UnityEvent();
        public UnityEvent OnCutsceneFinished = new UnityEvent();

        public bool IsCutscenePlaying => _isPlaying;

        private bool _isPlaying = false;
        private bool _hasFinished = false;
        private BasePlayerController _poly;
        private BasePlayerController _olly;
        private Coroutine _cutsceneCoroutine;
        private Vector3 _doorInitialPos;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            if (entranceGarageDoor != null)
            {
                _doorInitialPos = entranceGarageDoor.position;
            }

            SetReverseLights(false);
        }

        private void Start()
        {
            // Cari referensi pemain
            ResolvePlayers();

            if (allowSkip && DeveloperModeManager.IsDeveloperModeActive)
            {
                SkipCutsceneImmediate();
                return;
            }

            StartCutscene();
        }

        private void Update()
        {
            if (_isPlaying && allowSkip)
            {
                bool skipPressed = false;
                Keyboard kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                {
                    skipPressed = true;
                }

                Gamepad pad = Gamepad.current;
                if (pad != null && (pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))
                {
                    skipPressed = true;
                }

                if (skipPressed)
                {
                    SkipCutsceneImmediate();
                }
            }
        }

        public void StartCutscene()
        {
            if (_isPlaying || _hasFinished) return;

            ResolvePlayers();
            _cutsceneCoroutine = StartCoroutine(CutsceneSequence());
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

            // Posisikan truk di parkir
            if (truckRoot != null) truckRoot.position = parkedStopPos;

            // Buka pintu garasi penuh
            if (entranceGarageDoor != null)
            {
                entranceGarageDoor.position = _doorInitialPos + Vector3.up * rollUpOpenHeight;
            }

            // Buka pintu kargo belakang
            OpenCargoDoorsImmediate();

            // Tempatkan pemain di titik spawn lantai
            SnapPlayersToFloor();

            // Kembalikan kontrol pemain
            UnlockPlayers();

            // Matikan kamera cutscene
            if (cutsceneCamera != null) cutsceneCamera.gameObject.SetActive(false);

            SetReverseLights(false);

            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }

            _isPlaying = false;
            _hasFinished = true;

            Debug.Log("<color=green>[Chapter3Intro]</color> Cutscene intro dilewati. Kontrol pemain aktif!");
            OnCutsceneFinished?.Invoke();
        }

        private IEnumerator CutsceneSequence()
        {
            _isPlaying = true;
            OnCutsceneStarted?.Invoke();

            Debug.Log("<color=cyan>[Chapter3Intro]</color> Memulai Sekuens Intro: Truk Mundur & Pintu Garasi Masuk...");

            // 1. Kunci input pemain dan tempatkan mereka di bak kargo truk
            LockPlayers();
            PositionPlayersInCargoBed();

            // Posisikan truk di luar gerbang
            if (truckRoot != null) truckRoot.position = outsideStartPos;

            // Aktifkan kamera cutscene
            if (cutsceneCamera != null) cutsceneCamera.gameObject.SetActive(true);

            yield return new WaitForSeconds(0.5f);

            // 2. Pintu garasi roll-up mulai menggulung naik ke atas
            if (entranceGarageDoor != null)
            {
                PlaySound(garageDoorRollSound);
                Vector3 startDoorPos = entranceGarageDoor.position;
                Vector3 targetDoorPos = _doorInitialPos + Vector3.up * rollUpOpenHeight;

                float doorDist = Vector3.Distance(startDoorPos, targetDoorPos);
                float doorDuration = doorOpenSpeed > 0f ? (doorDist / doorOpenSpeed) : 2.0f;
                float elapsed = 0f;

                while (elapsed < doorDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / doorDuration);
                    entranceGarageDoor.position = Vector3.Lerp(startDoorPos, targetDoorPos, t);
                    yield return null;
                }
                entranceGarageDoor.position = targetDoorPos;
            }

            yield return new WaitForSeconds(0.4f);

            // 3. Truk menyalakan lampu mundur, alarm beeper, dan mulai mundur ke dalam pabrik
            SetReverseLights(true);
            if (reverseBeeperSound != null && audioSource != null)
            {
                audioSource.clip = reverseBeeperSound;
                audioSource.loop = true;
                audioSource.Play();
            }

            if (truckRoot != null)
            {
                Vector3 startPos = truckRoot.position;
                float moveDist = Vector3.Distance(startPos, parkedStopPos);
                float moveDuration = reverseSpeed > 0f ? (moveDist / reverseSpeed) : 4.0f;
                float moveElapsed = 0f;

                while (moveElapsed < moveDuration)
                {
                    moveElapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, moveElapsed / moveDuration);
                    truckRoot.position = Vector3.Lerp(startPos, parkedStopPos, t);

                    // Pastikan pemain tetap menempel di bak truk
                    KeepPlayersInCargoBed();
                    yield return null;
                }
                truckRoot.position = parkedStopPos;
            }

            // Truk berhenti, matikan alarm dan lampu mundur
            SetReverseLights(false);
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
            PlaySound(truckBrakeSound);

            yield return new WaitForSeconds(0.5f);

            // 4. Pintu kargo belakang terbuka
            PlaySound(cargoDoorOpenSound);
            yield return StartCoroutine(AnimateCargoDoorsOpen());

            yield return new WaitForSeconds(0.35f);

            // 5. Matikan kamera cutscene & pulihkan kontrol pemain penuh
            //    Pemain TIDAK dilontar: Pemain berjalan keluar sendiri dari bak truk
            if (cutsceneCamera != null) cutsceneCamera.gameObject.SetActive(false);
            UnlockPlayers();

            _isPlaying = false;
            _hasFinished = true;

            Debug.Log("<color=green>[Chapter3Intro]</color> Cutscene intro selesai! Poly & Olly siap beraksi di Pabrik Geometri.");
            OnCutsceneFinished?.Invoke();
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

            if (_poly != null)
            {
                _poly.transform.position = bedCenter + (truckRoot != null ? truckRoot.right * -0.65f : Vector3.left * 0.65f);
                if (truckRoot != null) _poly.transform.rotation = Quaternion.LookRotation(-truckRoot.forward, Vector3.up);
            }

            if (_olly != null)
            {
                _olly.transform.position = bedCenter + (truckRoot != null ? truckRoot.right * 0.65f : Vector3.right * 0.65f);
                if (truckRoot != null) _olly.transform.rotation = Quaternion.LookRotation(-truckRoot.forward, Vector3.up);
            }
        }

        private void KeepPlayersInCargoBed()
        {
            Vector3 bedCenter = cargoBedAnchor != null ? cargoBedAnchor.position : (truckRoot != null ? truckRoot.position + Vector3.up * 1.0f : Vector3.zero);

            if (_poly != null)
            {
                _poly.transform.position = bedCenter + (truckRoot != null ? truckRoot.right * -0.65f : Vector3.left * 0.65f);
            }

            if (_olly != null)
            {
                _olly.transform.position = bedCenter + (truckRoot != null ? truckRoot.right * 0.65f : Vector3.right * 0.65f);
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
            if (rearCargoDoorLeft != null)
            {
                rearCargoDoorLeft.localRotation = Quaternion.Euler(0f, -cargoDoorOpenAngle, 0f);
            }
            if (rearCargoDoorRight != null)
            {
                rearCargoDoorRight.localRotation = Quaternion.Euler(0f, cargoDoorOpenAngle, 0f);
            }
        }

        private IEnumerator AnimatePlayersHopDownToFloor()
        {
            Vector3 polyTarget = polyFloorSpawn != null ? polyFloorSpawn.position : new Vector3(-1.8f, 0.05f, -1.2f);
            Vector3 ollyTarget = ollyFloorSpawn != null ? ollyFloorSpawn.position : new Vector3(1.8f, 0.05f, -1.2f);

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
            Vector3 polyTarget = polyFloorSpawn != null ? polyFloorSpawn.position : new Vector3(-1.8f, 0.05f, -1.2f);
            Vector3 ollyTarget = ollyFloorSpawn != null ? ollyFloorSpawn.position : new Vector3(1.8f, 0.05f, -1.2f);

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
