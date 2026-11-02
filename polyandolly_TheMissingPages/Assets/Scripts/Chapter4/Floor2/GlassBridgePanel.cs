using UnityEngine;
using Chapter1.Common;
namespace Chapter4.Floor2
{
    /// <summary>
    /// Satu panel kaca jembatan Squid Game. Panel aman dan pecah terlihat identik (material sama).
    /// Panel solid (BoxCollider, bukan trigger) supaya pemain bisa berdiri di atasnya.
    /// Saat pemain menyentuh panel (OnCollisionEnter): kalau aman, tidak terjadi apa-apa.
    /// Kalau pecah dan belum pecah: panel langsung pecah (collider + renderer dimatikan, jadi lubang)
    /// dan pemain di-respawn ke checkpoint aktif dengan pola yang sama seperti laser/palu.
    /// </summary>
    public class GlassBridgePanel : MonoBehaviour
    {
        public bool isSafe = true;
        public bool isBroken = false;
        private void OnCollisionEnter(Collision collision)
        {
            if (isBroken) return;
            var other = collision.gameObject;
            if (!other.CompareTag("Player") && !other.name.ToLower().Contains("player")) return;
            if (isSafe) return;
            isBroken = true;
            Debug.LogWarning("[GlassBridge] Panel pecah di " + transform.position.ToString() + ", player " + other.name);
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            var rend = GetComponent<Renderer>();
            if (rend != null) rend.enabled = false;
            int pNum = other.name.Contains("2") || other.name.ToLower().Contains("dolly") ? 2 : 1;
            PlayerRespawnSystem.KillAndRespawn(other, pNum);
        }
        public void Restore()
        {
            isBroken = false;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
            var rend = GetComponent<Renderer>();
            if (rend != null) rend.enabled = true;
        }
    }
}
