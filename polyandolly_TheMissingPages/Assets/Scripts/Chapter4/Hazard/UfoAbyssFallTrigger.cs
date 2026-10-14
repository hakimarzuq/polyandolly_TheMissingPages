using UnityEngine;
using Chapter1.Common;

namespace Chapter4.Hazard
{
    /// <summary>
    /// Trigger jurang angkasa / abyss di Chapter 4.
    /// Me-respawn pemain ke checkpoint aktif jika jatuh dari platform/jembatan.
    /// </summary>
    public class UfoAbyssFallTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                int playerNum = other.name.Contains("2") || other.name.ToLower().Contains("olly") ? 2 : 1;
                PlayerRespawnSystem.KillAndRespawn(other.gameObject, playerNum);
            }
        }
    }
}
