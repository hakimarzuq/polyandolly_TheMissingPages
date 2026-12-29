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
        [SerializeField] private List<Transform> logVisuals = new List<Transform>();
        [Tooltip("Kecepatan rotasi visual silinder (derajat per detik). Tanda +/- menentukan arah putaran.")]
        [SerializeField] private float angularSpeedDeg = 60f;
        [Tooltip("Kecepatan geser melintang (m/s) yang bekerja pada pemain yang berdiri di atas batang kayu.")]
        [SerializeField] private float tangentialDriftSpeed = 2.0f;

        private readonly HashSet<BasePlayerController> _riders = new HashSet<BasePlayerController>();
        private AudioSource _creakLoopSource;

        public float AngularSpeedDeg { get => angularSpeedDeg; set => angularSpeedDeg = value; }
        public float TangentialDriftSpeed { get => tangentialDriftSpeed; set => tangentialDriftSpeed = value; }

        public void SetVisual(Transform visual)
        {
            logVisual = visual;
            CollectAllLogVisuals();
        }

        private void Awake()
        {
            CollectAllLogVisuals();
        }

        public void CollectAllLogVisuals()
        {
            if (logVisuals == null) logVisuals = new List<Transform>();
            logVisuals.Clear();

            if (logVisual != null && !logVisuals.Contains(logVisual))
            {
                logVisuals.Add(logVisual);
            }

            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child == null || child == transform) continue;
                if (child.name.StartsWith("LogCylinder", System.StringComparison.OrdinalIgnoreCase) && !logVisuals.Contains(child))
                {
                    logVisuals.Add(child);
                }
            }

            if (logVisuals.Count == 0)
            {
                Transform found = transform.Find("LogCylinder");
                logVisuals.Add(found != null ? found : transform);
            }

            if (logVisual == null && logVisuals.Count > 0)
            {
                logVisual = logVisuals[0];
            }

            // Pastikan setiap LogCylinder duplikat punya collider & relay agar pemain ikut bergeser saat berdiri di atasnya
            for (int i = 0; i < logVisuals.Count; i++)
            {
                Transform t = logVisuals[i];
                if (t == null || t == transform) continue;
                Collider col = t.GetComponent<Collider>();
                if (col == null)
                {
                    MeshFilter mf = t.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        var mc = t.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        mc.convex = false;
                        col = mc;
                    }
                }
                if (Application.isPlaying && col != null && t.GetComponent<LogChildCollisionRelay>() == null)
                {
                    var relay = t.gameObject.AddComponent<LogChildCollisionRelay>();
                    relay.Owner = this;
                }
            }
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.ch1RotatingLogLoop != null)
            {
                _creakLoopSource = PolyAndOlly.Audio.AudioManager.EnsureWorldLoopSource(gameObject, lib.ch1RotatingLogLoop, 0.40f, 2.5f, 16f, 0.95f);
                _creakLoopSource?.Play();
            }
        }

        private void FixedUpdate()
        {
            float step = angularSpeedDeg * Time.fixedDeltaTime;
            if (logVisuals != null && logVisuals.Count > 0)
            {
                for (int i = 0; i < logVisuals.Count; i++)
                {
                    if (logVisuals[i] != null)
                    {
                        // LogCylinder dirotasi 90 deg X, sehingga sumbu memanjangnya adalah sumbu Y lokal
                        logVisuals[i].Rotate(0f, step, 0f, Space.Self);
                    }
                }
            }
            else if (logVisual != null)
            {
                logVisual.Rotate(0f, step, 0f, Space.Self);
            }

            if (_creakLoopSource != null)
            {
                float targetVol = _riders.Count > 0 ? 0.68f : 0.36f;
                _creakLoopSource.volume = Mathf.MoveTowards(_creakLoopSource.volume, targetVol, Time.fixedDeltaTime * 2f);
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

        internal void NotifyChildEnter(Collider col) => RegisterPlayer(col);
        internal void NotifyChildStay(Collider col) => RegisterPlayer(col);
        internal void NotifyChildExit(Collider col) => UnregisterPlayer(col);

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

        private sealed class LogChildCollisionRelay : MonoBehaviour
        {
            public RotatingLogObstacle Owner;

            private void OnCollisionEnter(Collision c) => Owner?.NotifyChildEnter(c.collider);
            private void OnCollisionStay(Collision c) => Owner?.NotifyChildStay(c.collider);
            private void OnCollisionExit(Collision c) => Owner?.NotifyChildExit(c.collider);
        }
    }
}
