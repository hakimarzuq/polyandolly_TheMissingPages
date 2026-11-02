using UnityEngine;
using Chapter1.Common;
namespace Chapter4.Floor2
{
    /// <summary>
    /// Rintangan bergerak yang mematikan saat kena, pola sama seperti UfoLaserBeam dan UfoSpinningHammerHazard:
    /// OnTriggerEnter, cek tag Player, hitung playerNumber dengan cara yang sama seperti laser
    /// (nama mengandung "2" atau "dolly" = player 2, sisanya player 1), lalu PlayerRespawnSystem.KillAndRespawn.
    /// Script ini TIDAK memutar / menggerakkan objek — gerakannya dari SimpleRotator / Floor2MovingPlatform
    /// yang sudah ada, supaya platform bergerak tidak ikut berputar.
    /// Mati di sini = respawn ke checkpoint aktif (ring Floor 2), bukan game over, sama seperti kena laser.
    /// </summary>
    public class Floor2DeadlyObstacle : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                Debug.LogWarning("[Floor2Deadly] Player '" + other.name + "' kena rintangan bergerak, respawn.");
                int pNum = other.name.Contains("2") || other.name.ToLower().Contains("dolly") ? 2 : 1;
                PlayerRespawnSystem.KillAndRespawn(other.gameObject, pNum);
            }
        }
    }
}
