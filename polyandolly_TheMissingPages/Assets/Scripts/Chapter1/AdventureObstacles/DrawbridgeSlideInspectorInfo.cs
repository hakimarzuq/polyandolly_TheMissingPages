using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Menampilkan jarak & offset pergeseran Ch2_FrostDrawbridge_Deck_Mesh langsung di Inspector
    /// saat memilih mesh deck drawbridge.
    /// </summary>
    [DisallowMultipleComponent]
    public class DrawbridgeSlideInspectorInfo : MonoBehaviour
    {
        [Header("Jarak Geser Drawbridge (Inspector Preview)")]
        [Tooltip("Jarak total (meter) posisi aktif terhadap posisi awal.")]
        [SerializeField] private float jarakGeserMeter;
        [Tooltip("Offset lokal pergeseran (X, Y, Z) dari posisi awal ke posisi aktif.")]
        [SerializeField] private Vector3 offsetGeserLokal;
        [Tooltip("Rotasi lokal tujuan (Euler) saat aktif.")]
        [SerializeField] private Vector3 rotasiTujuanEuler;

        [SerializeField, HideInInspector] private AnimatedBridgeOrLadder linkedBridge;

        public void SyncFromParent()
        {
            if (linkedBridge == null) linkedBridge = GetComponentInParent<AnimatedBridgeOrLadder>();
            if (linkedBridge != null)
            {
                linkedBridge.SyncSlideInfo();
                jarakGeserMeter = linkedBridge.SlideDistanceMeters;
                offsetGeserLokal = linkedBridge.SlideOffset;
                rotasiTujuanEuler = linkedBridge.ActiveLocalEuler;
                return;
            }

            var platePuzzle = GetComponentInParent<SimpleSymbolPlatePuzzle>();
            if (platePuzzle != null)
            {
                jarakGeserMeter = 0f;
                offsetGeserLokal = Vector3.zero;
            }
        }

        private void Reset()
        {
            SyncFromParent();
        }

        private void OnValidate()
        {
            if (linkedBridge == null) linkedBridge = GetComponentInParent<AnimatedBridgeOrLadder>();
            if (linkedBridge != null)
            {
                Transform part = linkedBridge.transform;
                Vector3 origin = part.localPosition;
                if (offsetGeserLokal != linkedBridge.SlideOffset)
                {
                    linkedBridge.ActiveLocalPosition = origin + offsetGeserLokal;
                }
                linkedBridge.ActiveLocalEuler = rotasiTujuanEuler;
                linkedBridge.SyncSlideInfo();
                jarakGeserMeter = linkedBridge.SlideDistanceMeters;
            }
        }
    }
}
