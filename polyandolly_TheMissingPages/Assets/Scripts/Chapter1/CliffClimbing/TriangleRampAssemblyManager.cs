using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter1.CliffClimbing
{
    /// <summary>
    /// Manajer perakitan tanjakan segitiga tebing Chapter 1 (2 Balok Kotak + 4 Balok Segitiga).
    /// Ketika ke-6 balok terpasang, mengaktifkan jalan tanjakan miring halus untuk menaiki tebing.
    /// </summary>
    public class TriangleRampAssemblyManager : MonoBehaviour
    {
        [Header("Sockets (Total 6 Sockets)")]
        [Tooltip("Daftar 6 socket perakitan tanjakan.")]
        [SerializeField] private List<RampSocket> sockets = new List<RampSocket>();

        [Header("Actuator")]
        [Tooltip("Collider tanjakan miring halus yang diaktifkan setelah 6/6 balok terpasang.")]
        [SerializeField] private Collider fullRampWalkableCollider;

        [Tooltip("Efek visual/aura saat tanjakan selesai (opsional).")]
        [SerializeField] private GameObject completionEffect;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip completionSound;

        [Header("Events")]
        public UnityEvent<int, int> OnSocketProgressChanged;
        public UnityEvent OnRampCompleted;

        public int TotalSockets => sockets.Count;
        public int FilledSocketsCount { get; private set; }
        public int CorrectlyFilledSocketsCount { get; private set; }
        public bool IsRampCompleted { get; private set; }

        private void Awake()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (fullRampWalkableCollider != null)
            {
                fullRampWalkableCollider.enabled = false;
            }

            if (completionEffect != null)
            {
                completionEffect.SetActive(false);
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

        private void HandleSocketFilled(RampSocket socket)
        {
            FilledSocketsCount = 0;
            CorrectlyFilledSocketsCount = 0;
            foreach (var s in sockets)
            {
                if (s != null && s.IsFilled)
                {
                    FilledSocketsCount++;
                    if (s.IsCorrectlyFilled)
                    {
                        CorrectlyFilledSocketsCount++;
                    }
                }
            }

            OnSocketProgressChanged?.Invoke(CorrectlyFilledSocketsCount, TotalSockets);

            if (CorrectlyFilledSocketsCount >= TotalSockets && !IsRampCompleted)
            {
                CompleteRamp();
            }
        }

        private void HandleSocketUnfilled(RampSocket socket)
        {
            FilledSocketsCount = 0;
            CorrectlyFilledSocketsCount = 0;
            foreach (var s in sockets)
            {
                if (s != null && s.IsFilled)
                {
                    FilledSocketsCount++;
                    if (s.IsCorrectlyFilled)
                    {
                        CorrectlyFilledSocketsCount++;
                    }
                }
            }

            OnSocketProgressChanged?.Invoke(CorrectlyFilledSocketsCount, TotalSockets);

            if (CorrectlyFilledSocketsCount < TotalSockets && IsRampCompleted)
            {
                IsRampCompleted = false;
                if (fullRampWalkableCollider != null)
                {
                    fullRampWalkableCollider.enabled = false;
                }
                if (completionEffect != null)
                {
                    completionEffect.SetActive(false);
                }
            }
        }

        private void CompleteRamp()
        {
            IsRampCompleted = true;

            if (fullRampWalkableCollider != null)
            {
                fullRampWalkableCollider.enabled = true;
            }

            if (completionEffect != null)
            {
                completionEffect.SetActive(true);
            }

            if (audioSource != null && completionSound != null)
            {
                audioSource.PlayOneShot(completionSound);
            }

            Debug.Log($"[TriangleRampAssemblyManager] Seluruh 6 balok tanjakan berhasil dirakit! Pemain sekarang bisa menaiki tebing.");
            OnRampCompleted?.Invoke();
        }
    }
}
