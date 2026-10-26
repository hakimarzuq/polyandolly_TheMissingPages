using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Chapter1.Common;

namespace Chapter1.BridgePatching
{
    /// <summary>
    /// Manajer jembatan rusak pada Chapter 1.
    /// Memantau progres ke-7 lubang jembatan (BridgeSocket).
    /// Ketika ke-7 lubang terpasang, mengaktifkan jalan jembatan utuh dan memicu event penyelesaian.
    /// </summary>
    public class BrokenBridgeManager : MonoBehaviour, IRestorableCompletion
    {
        [Header("Sockets")]
        [Tooltip("Daftar 7 socket/lubang jembatan yang harus diisi.")]
        [SerializeField] private List<BridgeSocket> sockets = new List<BridgeSocket>();

        [Header("Bridge Completion Actuator")]
        [Tooltip("Collider lantai jembatan utuh yang diaktifkan setelah semua lubang tertambal.")]
        [SerializeField] private Collider fullWalkableCollider;

        [Tooltip("Objek visual/efek jembatan saat selesai (opsional).")]
        [SerializeField] private GameObject bridgeCompleteEffect;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip bridgeCompletedSound;

        [Header("Events")]
        [Tooltip("Dipanggil setiap kali 1 lubang berhasil ditambal (parameter: int jumlah_terisi, int total).")]
        public UnityEvent<int, int> OnSocketProgressChanged;

        [Tooltip("Dipanggil saat seluruh 7 lubang selesai ditambal dan jembatan siap dilewati.")]
        public UnityEvent OnBridgeCompleted;

        public static BrokenBridgeManager Instance { get; private set; }
        public static event System.Action<bool> OnWrongPlacementStateChanged;

        public int TotalSockets => sockets.Count;
        public int FilledSocketsCount { get; private set; }
        public int CorrectlyFilledSocketsCount { get; private set; }
        public bool IsBridgeCompleted { get; private set; }

        public bool HasWrongPlacement
        {
            get
            {
                foreach (var s in sockets)
                {
                    if (s != null && s.IsFilled && !s.IsCorrectlyFilled)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        private void Awake()
        {
            Instance = this;

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (fullWalkableCollider != null)
            {
                // Jembatan belum bisa dilewati secara penuh di awal
                fullWalkableCollider.enabled = false;
            }

            if (bridgeCompleteEffect != null)
            {
                bridgeCompleteEffect.SetActive(false);
            }
        }

        private void OnEnable()
        {
            foreach (var socket in sockets)
            {
                if (socket != null)
                {
                    socket.OnSocketFilled.AddListener(HandleSocketFilled);
                    socket.OnSocketUnfilled.AddListener(HandleSocketUnfilled);
                }
            }
        }

        private void OnDisable()
        {
            foreach (var socket in sockets)
            {
                if (socket != null)
                {
                    socket.OnSocketFilled.RemoveListener(HandleSocketFilled);
                    socket.OnSocketUnfilled.RemoveListener(HandleSocketUnfilled);
                }
            }
        }

        private void HandleSocketFilled(BridgeSocket socket)
        {
            FilledSocketsCount = 0;
            CorrectlyFilledSocketsCount = 0;
            bool hasWrong = false;

            foreach (var s in sockets)
            {
                if (s != null && s.IsFilled)
                {
                    FilledSocketsCount++;
                    if (s.IsCorrectlyFilled)
                    {
                        CorrectlyFilledSocketsCount++;
                    }
                    else
                    {
                        hasWrong = true;
                    }
                }
            }

            OnWrongPlacementStateChanged?.Invoke(hasWrong);
            OnSocketProgressChanged?.Invoke(CorrectlyFilledSocketsCount, TotalSockets);

            if (CorrectlyFilledSocketsCount >= TotalSockets && !IsBridgeCompleted)
            {
                CompleteBridge();
            }
        }

        private void HandleSocketUnfilled(BridgeSocket socket)
        {
            FilledSocketsCount = 0;
            CorrectlyFilledSocketsCount = 0;
            bool hasWrong = false;

            foreach (var s in sockets)
            {
                if (s != null && s.IsFilled)
                {
                    FilledSocketsCount++;
                    if (s.IsCorrectlyFilled)
                    {
                        CorrectlyFilledSocketsCount++;
                    }
                    else
                    {
                        hasWrong = true;
                    }
                }
            }

            OnWrongPlacementStateChanged?.Invoke(hasWrong);
            OnSocketProgressChanged?.Invoke(CorrectlyFilledSocketsCount, TotalSockets);

            if (CorrectlyFilledSocketsCount < TotalSockets && IsBridgeCompleted)
            {
                IsBridgeCompleted = false;
                if (fullWalkableCollider != null)
                {
                    fullWalkableCollider.enabled = false;
                }
                if (bridgeCompleteEffect != null)
                {
                    bridgeCompleteEffect.SetActive(false);
                }
            }
        }

        private void CompleteBridge()
        {
            IsBridgeCompleted = true;

            if (fullWalkableCollider != null)
            {
                fullWalkableCollider.enabled = true;
            }

            if (bridgeCompleteEffect != null)
            {
                bridgeCompleteEffect.SetActive(true);
            }

            if (audioSource != null && bridgeCompletedSound != null)
            {
                audioSource.PlayOneShot(bridgeCompletedSound);
            }

            Debug.Log($"[BrokenBridgeManager] Seluruh {TotalSockets} lubang jembatan berhasil ditambal! Jembatan sekarang dapat dilewati.");
            OnBridgeCompleted?.Invoke();
        }

        /// <summary>
        /// Memulihkan status jembatan sebagai selesai dan terpasang penuh secara instan (untuk pemulihan checkpoint).
        /// </summary>
        public void RestoreCompletedState()
        {
            IsBridgeCompleted = true;

            if (fullWalkableCollider != null)
            {
                fullWalkableCollider.enabled = true;
            }

            if (bridgeCompleteEffect != null)
            {
                bridgeCompleteEffect.SetActive(true);
            }

            var allStones = Object.FindObjectsByType<GeometricStone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var socket in sockets)
            {
                if (socket == null || socket.IsFilled) continue;
                foreach (var stone in allStones)
                {
                    if (stone != null && !stone.IsSnapped && stone.ShapeType == socket.ExpectedShape)
                    {
                        socket.ForceSnapImmediate(stone);
                        break;
                    }
                }
            }

            Debug.Log("[BrokenBridgeManager] Status jembatan berhasil dipulihkan ke selesai.");
        }
    }
}
