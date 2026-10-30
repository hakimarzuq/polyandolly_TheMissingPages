using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;
using Chapter4.Sockets;
using Chapter4.Hazard;
using Chapter4.Printer;
using Chapter4.Tiles;

namespace Chapter4.Core
{
    /// <summary>
    /// Manager utama ruangan UFO di Chapter 4.
    /// Mengontrol progres 5 lubang lantai geometri dengan sistem:
    /// 1. Lubang muncul secara acak satu per satu (Lantai padat menghilang jadi lubang void).
    /// 2. Setiap lubang memiliki batas waktu 5 menit (300 detik) yang ditampilkan di HUD.
    /// 3. Jika berhasil ditambal, lubang berikutnya dibuka acak dan timer direset ke 5 menit.
    /// 4. Jika waktu habis sebelum lubang tertambal, pemain kalah dan tantangan diulang dari awal.
    /// </summary>
    public class UfoMothershipRoomManager : MonoBehaviour
    {
        [Header("Room Sockets & Hazard")]
        [SerializeField] private List<UfoFloorSocket> floorSockets = new List<UfoFloorSocket>();
        [SerializeField] private UfoLaserHazardCore laserHazardCore;

        [Header("Challenge Timer & Settings")]
        [SerializeField] private float timeLimitPerHole = 300f; // 5 Menit per lubang
        [SerializeField] private UfoChallengeTimerHUD timerHUD;
        [SerializeField] private SimpleCheckpoint startCheckpoint;
        [SerializeField] private AudioClip holeSpawnAlarm;
        [SerializeField] private AudioClip defeatAlarm;

        [Header("Progression Checkpoints & Gates")]
        [SerializeField] private SimpleCheckpoint clearedCheckpoint;
        [SerializeField] private GameObject exitBlastDoor;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip allHolesRepairedFanfare;

        private int _repairedCount = 0;
        private float _currentTimer = 0f;
        private bool _isChallengeActive = false;
        private List<UfoFloorSocket> _unopenedSockets = new List<UfoFloorSocket>();
        private UfoFloorSocket _currentActiveSocket;
        private Coroutine _restartCoroutine;

        public int RepairedCount => _repairedCount;
        public int TotalHoles => floorSockets != null ? floorSockets.Count : 0;
        public bool IsRoomComplete => _repairedCount >= TotalHoles && TotalHoles > 0;
        public float TimeLimitPerHole => timeLimitPerHole;
        public float CurrentHoleTimer => _currentTimer;
        public bool IsChallengeActive => _isChallengeActive;
        public UfoFloorSocket CurrentActiveSocket => _currentActiveSocket;
        public IReadOnlyList<UfoFloorSocket> FloorSockets => floorSockets;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (timerHUD == null) timerHUD = GetComponentInChildren<UfoChallengeTimerHUD>() ?? FindAnyObjectByType<UfoChallengeTimerHUD>();
            if (startCheckpoint == null)
            {
                var cpGo = GameObject.Find("Checkpoint_0_Start");
                if (cpGo != null) startCheckpoint = cpGo.GetComponent<SimpleCheckpoint>();
            }
        }

        private void Start()
        {
            // Pastikan timer HUD siap
            if (timerHUD == null)
            {
                var hudGo = new GameObject("UfoChallengeTimerHUD", typeof(UfoChallengeTimerHUD));
                hudGo.transform.SetParent(transform);
                timerHUD = hudGo.GetComponent<UfoChallengeTimerHUD>();
            }

            foreach (var socket in floorSockets)
            {
                if (socket != null)
                {
                    socket.OnHolePatched += HandleHolePatched;
                    socket.SetSocketDormant();
                }
            }

            if (laserHazardCore != null)
            {
                laserHazardCore.SetPatchedHolesCount(0);
            }

            StartChallenge();
        }

        private void OnDestroy()
        {
            foreach (var socket in floorSockets)
            {
                if (socket != null)
                {
                    socket.OnHolePatched -= HandleHolePatched;
                }
            }
        }

        private void Update()
        {
            if (!_isChallengeActive || IsRoomComplete) return;

            _currentTimer -= Time.deltaTime;
            if (_currentTimer <= 0f)
            {
                _currentTimer = 0f;
                OnChallengeFailed();
            }
        }

        public void StartChallenge()
        {
            _repairedCount = 0;
            _currentActiveSocket = null;

            if (floorSockets != null)
            {
                foreach (var s in floorSockets)
                {
                    if (s != null)
                    {
                        s.OnHolePatched -= HandleHolePatched;
                        s.OnHolePatched += HandleHolePatched;
                    }
                }
            }

            // Inisialisasi daftar soket belum dibuka
            _unopenedSockets = new List<UfoFloorSocket>(floorSockets);

            // Acak urutan kemunculan lubang (Fisher-Yates Shuffle)
            for (int i = 0; i < _unopenedSockets.Count; i++)
            {
                int rnd = UnityEngine.Random.Range(i, _unopenedSockets.Count);
                var temp = _unopenedSockets[i];
                _unopenedSockets[i] = _unopenedSockets[rnd];
                _unopenedSockets[rnd] = temp;
            }

            // Pastikan seluruh soket dalam kondisi tertutup (dormant)
            foreach (var socket in floorSockets)
            {
                if (socket != null)
                {
                    socket.ResetSocket();
                }
            }

            if (laserHazardCore != null)
            {
                laserHazardCore.SetPatchedHolesCount(0);
            }

            if (exitBlastDoor != null)
            {
                exitBlastDoor.SetActive(true);
            }

            Debug.Log("[UfoRoomManager] Memulai tantangan lubang UFO 5 menit...");
            ActivateNextRandomHole();
        }

        public void ActivateNextRandomHole()
        {
            if (_unopenedSockets == null || _unopenedSockets.Count == 0)
            {
                _isChallengeActive = false;
                if (timerHUD != null) timerHUD.StopTimer();
                OnAllHolesRepaired();
                return;
            }

            // Ambil lubang acak berikutnya
            _currentActiveSocket = _unopenedSockets[0];
            _unopenedSockets.RemoveAt(0);

            _currentActiveSocket.OpenAsActiveHole();
            _currentTimer = timeLimitPerHole;
            _isChallengeActive = true;

            if (timerHUD != null)
            {
                timerHUD.StartHoleCountdown(_repairedCount + 1, TotalHoles, _currentActiveSocket.RequiredShape, timeLimitPerHole);
            }

            if (audioSource != null && holeSpawnAlarm != null)
            {
                audioSource.PlayOneShot(holeSpawnAlarm);
            }

            Debug.Log($"[UfoRoomManager] Lubang acak {_repairedCount + 1}/{TotalHoles} dibuka: {_currentActiveSocket.RequiredShape}. Waktu: {timeLimitPerHole}s.");
        }

        private void HandleHolePatched(UfoFloorSocket socket)
        {
            if (socket == null) return;

            _repairedCount++;
            Debug.Log($"[UfoRoomManager] Lubang {socket.RequiredShape} DITAMBAL TEPAT WAKTU! Progres: {_repairedCount}/{TotalHoles}");

            if (laserHazardCore != null)
            {
                laserHazardCore.SetPatchedHolesCount(_repairedCount);
            }

            if (_repairedCount >= TotalHoles)
            {
                _isChallengeActive = false;
                if (timerHUD != null) timerHUD.StopTimer();
                OnAllHolesRepaired();
            }
            else
            {
                // Buka lubang acak berikutnya dan reset timer
                ActivateNextRandomHole();
            }
        }

        public void OnChallengeFailed()
        {
            _isChallengeActive = false;
            Debug.LogWarning("[UfoRoomManager] WAKTU 5 MENIT HABIS! Tantangan gagal. Mengulang dari awal...");

            if (timerHUD != null)
            {
                timerHUD.ShowFailureBanner("WAKTU HABIS! RUANGAN GAGAL!");
            }

            if (audioSource != null && defeatAlarm != null)
            {
                audioSource.PlayOneShot(defeatAlarm);
            }

            // Hancurkan semua ubin cetakan bebas yang belum terpasang
            var looseTiles = FindObjectsByType<UfoFloorTile>(FindObjectsSortMode.None);
            foreach (var tile in looseTiles)
            {
                if (tile != null && !tile.IsSnapped)
                {
                    if (Application.isPlaying)
                        Destroy(tile.gameObject);
                    else
                        DestroyImmediate(tile.gameObject);
                }
            }

            // Reset seluruh soket menjadi lantai dormant
            foreach (var socket in floorSockets)
            {
                if (socket != null)
                {
                    socket.ResetSocket();
                }
            }

            // Reset level laser hazard
            if (laserHazardCore != null)
            {
                laserHazardCore.SetPatchedHolesCount(0);
            }

            // Respawn kedua pemain ke Checkpoint_0_Start
            RespawnPlayersToStart();

            // Jadwalkan restart ronde tantangan
            if (_restartCoroutine != null) StopCoroutine(_restartCoroutine);
            _restartCoroutine = StartCoroutine(RestartChallengeRoutine());
        }

        private void RespawnPlayersToStart()
        {
            var poly = GameObject.Find("Poly");
            var olly = GameObject.Find("Olly");

            if (poly != null)
            {
                PlayerRespawnSystem.KillAndRespawn(poly, 1, startCheckpoint);
            }
            if (olly != null)
            {
                PlayerRespawnSystem.KillAndRespawn(olly, 2, startCheckpoint);
            }
        }

        private IEnumerator RestartChallengeRoutine()
        {
            yield return new WaitForSeconds(2.0f);
            StartChallenge();
        }

        public void TriggerTimeoutForTesting()
        {
            _currentTimer = 0f;
            OnChallengeFailed();
        }

        /// <summary>
        /// Menyelesaikan seluruh tantangan cetak ubin & penambalan lubang secara instan untuk Developer Mode.
        /// </summary>
        public void DevCompletePrinterChallenge()
        {
            if (IsRoomComplete)
            {
                Debug.Log("[UfoRoomManager] Tantangan Print UFO sudah selesai.");
                return;
            }

            if (_restartCoroutine != null)
            {
                StopCoroutine(_restartCoroutine);
                _restartCoroutine = null;
            }

            _isChallengeActive = false;
            if (timerHUD != null)
            {
                timerHUD.StopTimer();
            }

            if (_unopenedSockets != null)
            {
                _unopenedSockets.Clear();
            }

            // Hancurkan semua ubin cetakan bebas yang belum terpasang
            var looseTiles = FindObjectsByType<UfoFloorTile>(FindObjectsSortMode.None);
            foreach (var tile in looseTiles)
            {
                if (tile != null && !tile.IsSnapped)
                {
                    if (Application.isPlaying)
                        Destroy(tile.gameObject);
                    else
                        DestroyImmediate(tile.gameObject);
                }
            }

            // Tambal seluruh soket secara instan
            if (floorSockets != null)
            {
                foreach (var socket in floorSockets)
                {
                    if (socket != null)
                    {
                        socket.DevInstantPatch();
                    }
                }
                _repairedCount = floorSockets.Count;
            }
            else
            {
                _repairedCount = 5;
            }

            if (laserHazardCore != null)
            {
                laserHazardCore.SetPatchedHolesCount(_repairedCount);
            }

            OnAllHolesRepaired();
            Debug.Log("<color=green>[UfoRoomManager]</color> Developer Mode: Tantangan Print UFO berhasil diselesaikan secara instan!");
        }

        private void OnAllHolesRepaired()
        {
            Debug.Log("[UfoRoomManager] SELAMAT! Seluruh 5 lubang geometri lantai UFO telah tertambal!");

            if (clearedCheckpoint != null)
            {
                PlayerRespawnSystem.SetActiveCheckpoint(clearedCheckpoint);
            }

            if (exitBlastDoor != null)
            {
                exitBlastDoor.SetActive(false); // Buka pintu lorong berikutnya
            }

            if (audioSource != null && allHolesRepairedFanfare != null)
            {
                audioSource.PlayOneShot(allHolesRepairedFanfare);
            }
        }
    }
}
