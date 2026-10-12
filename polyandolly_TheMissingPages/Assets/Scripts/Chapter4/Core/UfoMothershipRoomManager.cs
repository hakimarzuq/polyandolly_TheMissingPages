using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;
using Chapter4.Sockets;
using Chapter4.Hazard;

namespace Chapter4.Core
{
    /// <summary>
    /// Manager utama ruangan UFO di Chapter 4.
    /// Mengontrol progres 5 lubang lantai geometri, memicu kenaikan bahaya laser,
    /// dan membuka jalur berikutnya saat seluruh lantai berhasil diperbaiki.
    /// </summary>
    public class UfoMothershipRoomManager : MonoBehaviour
    {
        [Header("Room Sockets & Hazard")]
        [SerializeField] private List<UfoFloorSocket> floorSockets = new List<UfoFloorSocket>();
        [SerializeField] private UfoLaserHazardCore laserHazardCore;

        [Header("Progression Checkpoints & Gates")]
        [SerializeField] private SimpleCheckpoint clearedCheckpoint;
        [SerializeField] private GameObject exitBlastDoor;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip allHolesRepairedFanfare;

        private int _repairedCount = 0;
        public int RepairedCount => _repairedCount;
        public int TotalHoles => floorSockets.Count;
        public bool IsRoomComplete => _repairedCount >= TotalHoles && TotalHoles > 0;

        private void Start()
        {
            foreach (var socket in floorSockets)
            {
                if (socket != null)
                {
                    socket.OnHolePatched += HandleHolePatched;
                }
            }

            if (laserHazardCore != null)
            {
                laserHazardCore.SetPatchedHolesCount(0);
            }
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

        private void HandleHolePatched(UfoFloorSocket socket)
        {
            _repairedCount++;
            Debug.Log($"[UfoRoomManager] Lubang {socket.RequiredShape} ditambal! Progres: {_repairedCount}/{TotalHoles}");

            if (laserHazardCore != null)
            {
                laserHazardCore.SetPatchedHolesCount(_repairedCount);
            }

            if (_repairedCount >= TotalHoles)
            {
                OnAllHolesRepaired();
            }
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
