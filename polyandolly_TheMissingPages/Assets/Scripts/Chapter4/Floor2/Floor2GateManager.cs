using UnityEngine;

namespace Chapter4.Floor2
{
    public class Floor2GateManager : MonoBehaviour
    {
        public BatteryVolumeChallenge battery1;
        public BatteryVolumeChallenge battery2;
        public HamsterTreadmill hamster;
        public GameObject treadmillGate;
        public TextMesh gateStatusText;
        private bool _opened = false;
        public bool IsOpened => _opened;
        private void Update()
        {
            if (_opened) return;
            bool b1 = battery1 != null && battery1.IsSolved;
            bool b2 = battery2 != null && battery2.IsSolved;
            bool h = hamster != null && hamster.IsComplete;
            if (gateStatusText != null) gateStatusText.text = "TREADMILL: Baterai1 " + (b1 ? "OK" : "-") + " | Baterai2 " + (b2 ? "OK" : "-") + " | Hamster " + (hamster != null ? hamster.ChargePercent.ToString("F0") + "%" : "-");
            if (b1 && b2 && h)
            {
                _opened = true;
                if (treadmillGate != null) treadmillGate.SetActive(false);
                if (gateStatusText != null) gateStatusText.text = "TREADMILL TERBUKA! Silakan ke treadmill akhir.";
                Debug.Log("[Floor2Gate] Semua challenge selesai, gate treadmill dibuka.");
            }
        }
    }
}
