using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Rintangan jembatan batang kayu berputar (Obstacle_RotatingLog).
    /// Silinder berputar konstan dan menggeser karakter secara menyamping agar pemain harus menyeimbangkan diri.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RotatingLogObstacle : MonoBehaviour
    {
        [Header("Rotation & Drift")]
        [SerializeField] private Transform logVisual;
        [Tooltip("Kecepatan rotasi visual silinder (derajat per detik). Tanda +/- menentukan arah putaran.")]
        [SerializeField] private float angularSpeedDeg = 60f;
        [Tooltip("Kecepatan geser melintang (m/s) yang bekerja pada pemain yang berdiri di atas batang kayu.")]
        [SerializeField] private float tangentialDriftSpeed = 2.0f;

        private readonly HashSet<BasePlayerController> _riders = new HashSet<BasePlayerController>();

        public float AngularSpeedDeg { get => angularSpeedDeg; set => angularSpeedDeg = value; }
        public float TangentialDriftSpeed { get => tangentialDriftSpeed; set => tangentialDriftSpeed = value; }

        public void SetVisual(Transform visual)
        {
            logVisual = visual;
        }

        private void Awake()
        {
            if (logVisual == null) logVisual = transform.Find("LogCylinder") ?? transform;
        }

        private void FixedUpdate()
        {
            if (logVisual != null)
            {
                // LogCylinder dirotasi 90 deg X, sehingga sumbu memanjangnya adalah sumbu Y lokal
                logVisual.Rotate(0f, angularSpeedDeg * Time.fixedDeltaTime, 0f, Space.Self);
            }

            if (_riders.Count == 0) return;

            // Rotasi positif menggeser permukaan atas ke samping melintang terhadap arah batang kayu (transform.right)
            float dirSign = -Mathf.Sign(angularSpeedDeg);
            Vector3 driftVelocity = transform.right * (dirSign * tangentialDriftSpeed);

            var toRemove = new List<BasePlayerController>();
            foreach (var p in _riders)
            {
                if (p == null)
                {
                    toRemove.Add(p);
                    continue;
                }

                Vector3 diff = p.transform.position - transform.position;
                if (diff.y < -0.5f || diff.y > 4.0f)
                {
                    p.ClearPlatformVelocity();
                    toRemove.Add(p);
                    continue;
                }

                p.SetActivePlatformVelocity(driftVelocity);
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                _riders.Remove(toRemove[i]);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            RegisterPlayer(collision.collider);
        }

        private void OnCollisionStay(Collision collision)
        {
            RegisterPlayer(collision.collider);
        }

        private void OnCollisionExit(Collision collision)
        {
            UnregisterPlayer(collision.collider);
        }

        private void RegisterPlayer(Collider col)
        {
            if (col == null) return;
            var player = col.GetComponent<BasePlayerController>() ?? col.GetComponentInParent<BasePlayerController>();
            if (player != null) _riders.Add(player);
        }

        private void UnregisterPlayer(Collider col)
        {
            if (col == null) return;
            var player = col.GetComponent<BasePlayerController>() ?? col.GetComponentInParent<BasePlayerController>();
            if (player != null)
            {
                _riders.Remove(player);
                player.ClearPlatformVelocity();
            }
        }
    }
}
