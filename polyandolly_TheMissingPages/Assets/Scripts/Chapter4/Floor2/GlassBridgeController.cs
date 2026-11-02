using UnityEngine;
namespace Chapter4.Floor2
{
    /// <summary>
    /// Controller jembatan kaca: acak aman/pecah tiap pasang (satu aman, satu pecah, 50/50 kiri/kanan),
    /// pulihkan semua panel saat reset. Reset manual via tombol slam di pintu, atau otomatis saat
    /// kedua pemain sudah di Platform A (cek posisi, sekali per kedatangan, supaya pemain yang
    /// masih di jembatan tidak kehilangan jejak aman yang sudah dipelajari).
    /// </summary>
    public class GlassBridgeController : MonoBehaviour
    {
        public GlassBridgePanel[] leftPanels;
        public GlassBridgePanel[] rightPanels;
        public Transform platformA;
        public Transform polyPlayer;
        public Transform ollyPlayer;
        private bool _resetDoneForArrival = false;
        private void Start() { RandomizeBridge(); }
        public void RandomizeBridge()
        {
            if (leftPanels == null || rightPanels == null) return;
            int n = Mathf.Min(leftPanels.Length, rightPanels.Length);
            for (int i = 0; i < n; i++)
            {
                bool leftSafe = Random.Range(0, 2) == 0;
                if (leftPanels[i] != null) { leftPanels[i].Restore(); leftPanels[i].isSafe = leftSafe; }
                if (rightPanels[i] != null) { rightPanels[i].Restore(); rightPanels[i].isSafe = !leftSafe; }
            }
            Debug.Log("[GlassBridge] Jembatan diacak ulang, pasang=" + n);
        }
        public void ResetBridge() { RandomizeBridge(); _resetDoneForArrival = true; }
        private void Update()
        {
            if (platformA == null || polyPlayer == null || ollyPlayer == null) return;
            bool polyAtA = Vector3.Distance(new Vector3(polyPlayer.position.x, 0f, polyPlayer.position.z), new Vector3(platformA.position.x, 0f, platformA.position.z)) < 6f && Mathf.Abs(polyPlayer.position.y - 16.5f) < 2f;
            bool ollyAtA = Vector3.Distance(new Vector3(ollyPlayer.position.x, 0f, ollyPlayer.position.z), new Vector3(platformA.position.x, 0f, platformA.position.z)) < 6f && Mathf.Abs(ollyPlayer.position.y - 16.5f) < 2f;
            if (polyAtA && ollyAtA)
            {
                if (!_resetDoneForArrival) { ResetBridge(); }
            }
            else { _resetDoneForArrival = false; }
        }
    }
}
