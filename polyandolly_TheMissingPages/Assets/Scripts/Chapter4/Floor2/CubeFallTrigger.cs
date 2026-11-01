using UnityEngine;
using Chapter1.Common;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Trigger jurang di bawah rintangan kubus timur (East Cube).
    /// Pemain yang terjatuh ke jurang hampa udara langsung di-respawn ke checkpoint aktif
    /// (Checkpoint 9 di dermaga barat) dengan aman.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CubeFallTrigger : MonoBehaviour
    {
        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;

            GameObject targetPlayer = null;
            if (other.CompareTag("Player"))
            {
                targetPlayer = other.gameObject;
            }
            else if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"))
            {
                targetPlayer = other.attachedRigidbody.gameObject;
            }
            else
            {
                string n = other.name.ToLower();
                if (n.Contains("poly") || n.Contains("olly"))
                {
                    targetPlayer = other.gameObject;
                }
            }

            if (targetPlayer == null) return;

            string nameLower = targetPlayer.name.ToLower();
            int pNum = (nameLower.Contains("2") || nameLower.Contains("olly") || nameLower.Contains("dolly")) ? 2 : 1;

            Debug.LogWarning($"[CubeFallTrigger] Player '{targetPlayer.name}' (P{pNum}) jatuh ke jurang East Cube! Me-respawn ke checkpoint...");
            PlayerRespawnSystem.KillAndRespawn(targetPlayer, pNum);
        }
    }
}
