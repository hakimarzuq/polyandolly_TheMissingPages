using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Mengekspos kekuatan lontar BouncyPadObstacle langsung di child GeyserPad_Cap
    /// agar mudah diedit dari Inspector tanpa perlu memilih parent object.
    /// </summary>
    [DisallowMultipleComponent]
    public class GeyserPadLaunchSettings : MonoBehaviour
    {
        [Header("Kekuatan Lontar Geyser (Editable in Inspector)")]
        [Min(1f)]
        [SerializeField] private float kekuatanLontarAtas = 14f;
        [Min(1f)]
        [SerializeField] private float kekuatanSlamSuper = 17.5f;
        [Min(0f)]
        [SerializeField] private float doronganMaju = 5.0f;

        [SerializeField, HideInInspector] private BouncyPadObstacle targetPad;

        public void SyncFromParent(BouncyPadObstacle pad = null)
        {
            if (pad != null) targetPad = pad;
            if (targetPad == null) targetPad = GetComponentInParent<BouncyPadObstacle>();
            if (targetPad == null) return;

            kekuatanLontarAtas = targetPad.NormalBounceVelocity;
            kekuatanSlamSuper = targetPad.SlamSuperBounceVelocity;
            doronganMaju = targetPad.ForwardBoost;
        }

        private void Reset()
        {
            SyncFromParent();
        }

        private void Awake()
        {
            ApplyToParent();
        }

        private void OnValidate()
        {
            ApplyToParent();
        }

        public void ApplyToParent()
        {
            if (targetPad == null) targetPad = GetComponentInParent<BouncyPadObstacle>();
            if (targetPad == null) return;

            targetPad.NormalBounceVelocity = Mathf.Max(1f, kekuatanLontarAtas);
            targetPad.SlamSuperBounceVelocity = Mathf.Max(targetPad.NormalBounceVelocity, kekuatanSlamSuper);
            targetPad.ForwardBoost = Mathf.Max(0f, doronganMaju);
        }
    }
}
