using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter3.Painting
{
    /// <summary>
    /// Trigger deteksi pemain pada pegangan slider volume bersama (Co-op Volume Slider).
    /// Mendeteksi kedua pemain (Poly & Olly) yang menyentuh atau berada di zona dorong tuas.
    /// Menggunakan HashSet untuk mencegah masalah trigger exit akibat multi-collider pada karakter.
    /// </summary>
    public class SliderPushHandleTrigger : MonoBehaviour
    {
        [SerializeField] private CoopVolumeSlider volumeSlider;

        private readonly HashSet<Collider> _p1Colliders = new HashSet<Collider>();
        private readonly HashSet<Collider> _p2Colliders = new HashSet<Collider>();

        private void Awake()
        {
            if (volumeSlider == null) volumeSlider = GetComponentInParent<CoopVolumeSlider>();
        }

        private void OnTriggerEnter(Collider other)
        {
            int pNum = ResolvePlayerNumber(other, out BasePlayerController bpc);
            if (pNum == 1)
            {
                _p1Colliders.Add(other);
                if (volumeSlider != null)
                {
                    volumeSlider.SetPlayerInTrigger(1, true, bpc);
                    volumeSlider.SetPlayerPushing(1, true);
                    if (bpc != null) volumeSlider.SetPlayerPushing(bpc, true);
                }
            }
            else if (pNum == 2)
            {
                _p2Colliders.Add(other);
                if (volumeSlider != null)
                {
                    volumeSlider.SetPlayerInTrigger(2, true, bpc);
                    volumeSlider.SetPlayerPushing(2, true);
                    if (bpc != null) volumeSlider.SetPlayerPushing(bpc, true);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            int pNum = ResolvePlayerNumber(other, out BasePlayerController bpc);
            if (pNum == 1)
            {
                _p1Colliders.Remove(other);
                CleanNullColliders(_p1Colliders);
                if (_p1Colliders.Count == 0 && volumeSlider != null)
                {
                    volumeSlider.SetPlayerInTrigger(1, false, bpc);
                    volumeSlider.SetPlayerPushing(1, false);
                    if (bpc != null) volumeSlider.SetPlayerPushing(bpc, false);
                }
            }
            else if (pNum == 2)
            {
                _p2Colliders.Remove(other);
                CleanNullColliders(_p2Colliders);
                if (_p2Colliders.Count == 0 && volumeSlider != null)
                {
                    volumeSlider.SetPlayerInTrigger(2, false, bpc);
                    volumeSlider.SetPlayerPushing(2, false);
                    if (bpc != null) volumeSlider.SetPlayerPushing(bpc, false);
                }
            }
        }

        private int ResolvePlayerNumber(Collider col, out BasePlayerController controller)
        {
            controller = col.GetComponent<BasePlayerController>() ?? col.GetComponentInParent<BasePlayerController>();
            if (controller != null)
            {
                return (controller.Type == PlayerType.Poly) ? 1 : 2;
            }

            string n = col.gameObject.name.ToLower();
            if (col.CompareTag("Player") || n.Contains("poly") || n.Contains("olly") || n.Contains("player"))
            {
                if (n.Contains("2") || n.Contains("olly")) return 2;
                return 1;
            }

            return 0;
        }

        private void CleanNullColliders(HashSet<Collider> set)
        {
            set.RemoveWhere(c => c == null || !c.gameObject.activeInHierarchy);
        }

        public void ClearAll()
        {
            _p1Colliders.Clear();
            _p2Colliders.Clear();
        }
    }
}
