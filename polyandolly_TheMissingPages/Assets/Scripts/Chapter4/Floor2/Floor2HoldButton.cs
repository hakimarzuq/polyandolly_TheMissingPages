using UnityEngine;
namespace Chapter4.Floor2
{
    /// <summary>
    /// Tombol TAHAN (hold), bukan tombol sekali tekan.
    /// IsHeld = true hanya selama ada pemain berdiri di area trigger.
    /// Begitu pemain pergi, IsHeld = false lagi.
    /// Dipakai untuk jembatan koop palu: satu pemain tahan, pemain lain lewat, lalu tukar peran.
    /// </summary>
    public class Floor2HoldButton : MonoBehaviour
    {
        public Transform buttonCap;
        public float pressDepth = 0.15f;
        private bool _isHeld = false;
        private int _playersInside = 0;
        private Vector3 _capUp;
        public bool IsHeld => _isHeld;
        private void Awake() { if (buttonCap != null) _capUp = buttonCap.localPosition; }
        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _playersInside++;
            UpdateHeld();
        }
        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _playersInside = Mathf.Max(0, _playersInside - 1);
            UpdateHeld();
        }
        private void UpdateHeld()
        {
            _isHeld = _playersInside > 0;
            if (buttonCap != null) buttonCap.localPosition = _isHeld ? _capUp - Vector3.up * pressDepth : _capUp;
        }
    }
}
