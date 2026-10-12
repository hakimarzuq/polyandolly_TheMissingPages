using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter1.BridgePatching
{
    /// <summary>
    /// Manajer jembatan rusak pada Chapter 1.
    /// Memantau progres ke-7 lubang jembatan (BridgeSocket).
    /// Ketika ke-7 lubang terpasang, mengaktifkan jalan jembatan utuh dan memicu event penyelesaian.
    /// </summary>
    public class BrokenBridgeManager : MonoBehaviour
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

        public int TotalSockets => sockets.Count;
        public int FilledSocketsCount { get; private set; }
        public bool IsBridgeCompleted { get; private set; }

        private void Awake()
        {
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
                }
            }
        }

        private void HandleSocketFilled(BridgeSocket socket)
        {
            FilledSocketsCount = 0;
            foreach (var s in sockets)
            {
                if (s != null && s.IsFilled)
                {
                    FilledSocketsCount++;
                }
            }

            OnSocketProgressChanged?.Invoke(FilledSocketsCount, TotalSockets);

            if (FilledSocketsCount >= TotalSockets && !IsBridgeCompleted)
            {
                CompleteBridge();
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
    }
}
