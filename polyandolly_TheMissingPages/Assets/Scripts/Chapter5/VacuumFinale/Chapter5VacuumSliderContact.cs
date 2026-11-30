using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter5.VacuumFinale
{
    /// <summary>
    /// Detektor kontak collider fisik pada Vacuum_P1_SliderKnob agar pemain cukup
    /// menyentuh & mendorong balok slider ke kiri/kanan tanpa perlu klik tombol Interact!
    /// </summary>
    public class Chapter5VacuumSliderContact : MonoBehaviour
    {
        private readonly List<BasePlayerController> _touchingPlayers = new List<BasePlayerController>();

        public IReadOnlyList<BasePlayerController> TouchingPlayers
        {
            get
            {
                PruneStale();
                return _touchingPlayers;
            }
        }

        private void OnTriggerStay(Collider other) => RegisterCollider(other);
        private void OnCollisionStay(Collision collision) => RegisterCollider(collision.collider);

        private void OnTriggerExit(Collider other) => UnregisterCollider(other);
        private void OnCollisionExit(Collision collision) => UnregisterCollider(collision.collider);

        private void RegisterCollider(Collider col)
        {
            if (col == null) return;
            BasePlayerController player = col.GetComponentInParent<BasePlayerController>();
            if (player == null || !player.gameObject.activeInHierarchy) return;
            if (!_touchingPlayers.Contains(player))
            {
                _touchingPlayers.Add(player);
            }
        }

        private void UnregisterCollider(Collider col)
        {
            if (col == null) return;
            BasePlayerController player = col.GetComponentInParent<BasePlayerController>();
            if (player != null)
            {
                _touchingPlayers.Remove(player);
            }
        }

        private void PruneStale()
        {
            for (int i = _touchingPlayers.Count - 1; i >= 0; i--)
            {
                if (_touchingPlayers[i] == null || !_touchingPlayers[i].gameObject.activeInHierarchy)
                {
                    _touchingPlayers.RemoveAt(i);
                }
            }
        }
    }
}
