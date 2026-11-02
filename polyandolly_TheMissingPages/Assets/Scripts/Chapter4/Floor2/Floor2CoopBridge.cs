using UnityEngine;
namespace Chapter4.Floor2
{
    /// <summary>
    /// Jembatan koop palu, pola dari UfoCoopExtendableBridge lama, tapi TAHAN bukan sekali tekan.
    /// 4 lempeng naik dari posisi tertarik (y -6) ke posisi jalan hanya selama
    /// Button A ATAU Button B ditahan oleh pemain.
    /// Alur: A tahan tombol A, B lewat jembatan ke sisi baterai,
    /// B tahan tombol B, A lewat jembatan, berdua sampai di baterai.
    /// Kalau tidak ada yang menahan, lempeng turun lagi.
    /// </summary>
    public class Floor2CoopBridge : MonoBehaviour
    {
        public Transform[] bridgeSlabs;
        public Floor2HoldButton buttonA;
        public Floor2HoldButton buttonB;
        public float retractedOffsetY = -6f;
        public float extendSpeed = 3f;
        private float[] _extendedY;
        private void Awake()
        {
            _extendedY = new float[bridgeSlabs.Length];
            for (int i = 0; i < bridgeSlabs.Length; i++)
            {
                if (bridgeSlabs[i] == null) continue;
                _extendedY[i] = bridgeSlabs[i].position.y;
                var p = bridgeSlabs[i].position;
                bridgeSlabs[i].position = new Vector3(p.x, p.y + retractedOffsetY, p.z);
            }
        }
        private void Update()
        {
            bool held = (buttonA != null && buttonA.IsHeld) || (buttonB != null && buttonB.IsHeld);
            for (int i = 0; i < bridgeSlabs.Length; i++)
            {
                if (bridgeSlabs[i] == null) continue;
                float target = held ? _extendedY[i] : _extendedY[i] + retractedOffsetY;
                var p = bridgeSlabs[i].position;
                float ny = Mathf.MoveTowards(p.y, target, extendSpeed * Time.deltaTime);
                bridgeSlabs[i].position = new Vector3(p.x, ny, p.z);
            }
        }
    }
}
