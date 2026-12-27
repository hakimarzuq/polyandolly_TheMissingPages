using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter4.SkyAdventure
{
    /// <summary>
    /// Cakram roda gigi batu-kuningan berputar kinematis di atas lautan awan (CW / CCW).
    /// Membawa pemain dengan presisi menggunakan SetActivePlatformVelocity tanpa drift.
    /// </summary>
    [DisallowMultipleComponent]
    public class RotatingSkyGearDisk : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 22f;
        [SerializeField] private float riderRadius = 6.35f;
        [SerializeField] private float topSurfaceOffset = 0.0f;

        private Rigidbody _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }
        }

        private void FixedUpdate()
        {
            float dAngle = degreesPerSecond * Time.fixedDeltaTime;
            Quaternion deltaRot = Quaternion.Euler(0f, dAngle, 0f);
            if (_rb != null)
                _rb.MoveRotation(_rb.rotation * deltaRot);
            else
                transform.rotation = transform.rotation * deltaRot;

            float omegaRad = degreesPerSecond * Mathf.Deg2Rad;
            Vector3 center = transform.position;
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                Vector3 rel = p.transform.position - center;
                float r2 = rel.x * rel.x + rel.z * rel.z;
                if (r2 <= riderRadius * riderRadius && rel.y >= topSurfaceOffset - 0.6f && rel.y <= topSurfaceOffset + 1.4f)
                {
                    Vector3 tangVel = Vector3.Cross(Vector3.up * omegaRad, new Vector3(rel.x, 0f, rel.z));
                    p.SetActivePlatformVelocity(tangVel);
                }
            }
        }

        public void Configure(float degPerSec, float radius = 6.2f)
        {
            degreesPerSecond = degPerSec;
            riderRadius = radius;
        }
    }
}
