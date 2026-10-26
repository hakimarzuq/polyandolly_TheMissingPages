using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;

namespace Chapter1.RiverCrossing
{
    /// <summary>
    /// Koordinator puzzle penyeberangan sungai Chapter 1.
    /// Menghubungkan PressureButton dengan ke-7 RisingStone.
    /// </summary>
    public class RiverPuzzleManager : MonoBehaviour, IRestorableCompletion
    {
        [Header("References")]
        [Tooltip("Tombol injak pemicu batu sungai.")]
        [SerializeField] private PressureButton pressureButton;

        [Tooltip("Daftar 7 batu yang akan naik-turun dari air.")]
        [SerializeField] private List<RisingStone> risingStones = new List<RisingStone>();

        private void OnEnable()
        {
            if (pressureButton != null)
            {
                pressureButton.OnPressedStateChanged.AddListener(HandleButtonPressedState);
            }
        }

        private void OnDisable()
        {
            if (pressureButton != null)
            {
                pressureButton.OnPressedStateChanged.RemoveListener(HandleButtonPressedState);
            }
        }

        public void HandleButtonPressedState(bool isPressed)
        {
            foreach (var stone in risingStones)
            {
                if (stone != null)
                {
                    stone.SetRaised(isPressed);
                }
            }
        }

        /// <summary>
        /// Menambahkan batu ke dalam daftar kontrol secara dinamis jika diperlukan.
        /// </summary>
        public void RegisterRisingStone(RisingStone stone)
        {
            if (stone != null && !risingStones.Contains(stone))
            {
                risingStones.Add(stone);
            }
        }

        /// <summary>
        /// Memulihkan status puzzle sungai sebagai selesai (semua batu dinaikkan).
        /// </summary>
        public void RestoreCompletedState()
        {
            foreach (var stone in risingStones)
            {
                if (stone != null)
                {
                    stone.SnapToRaisedImmediately();
                }
            }
        }
    }
}
