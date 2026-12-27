using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.SkyAdventure
{
    /// <summary>
    /// Menggerakkan awan low-poly & kabut awan lembut, osilasi pulau satelit,
    /// serta kawanan burung langit (soaring sky-gulls) dengan kepakan sayap & banking mulus.
    /// </summary>
    public class Ch4LivingSkyController : MonoBehaviour
    {
        [System.Serializable]
        public class CloudDriftItem
        {
            public Transform target;
            public Vector3 origin;
            public float speed = 1.6f;
            public float range = 28f;
            public float phase;
        }

        [System.Serializable]
        public class BobbingIsletItem
        {
            public Transform target;
            public Vector3 origin;
            public float amp = 0.85f;
            public float freq = 0.55f;
            public float phase;
        }

        [System.Serializable]
        public class SkyBirdItem
        {
            public Transform root;
            public Transform leftWing;
            public Transform rightWing;
            public Vector3 orbitCenter;
            public float radiusX = 48f;
            public float radiusZ = 34f;
            public float orbitSpeed = 0.28f;
            public float verticalBob = 3.2f;
            public float flapSpeed = 5.5f;
            public float phase;
        }

        [SerializeField] private List<CloudDriftItem> clouds = new List<CloudDriftItem>();
        [SerializeField] private List<BobbingIsletItem> islets = new List<BobbingIsletItem>();
        [SerializeField] private List<SkyBirdItem> birds = new List<SkyBirdItem>();

        public int BirdCount => birds != null ? birds.Count : 0;

        public void Configure(List<CloudDriftItem> cloudItems, List<BobbingIsletItem> isletItems, List<SkyBirdItem> birdItems = null)
        {
            clouds = cloudItems ?? new List<CloudDriftItem>();
            islets = isletItems ?? new List<BobbingIsletItem>();
            birds = birdItems ?? new List<SkyBirdItem>();
        }

        private static readonly int WindTimeId = Shader.PropertyToID("_Ch4WindTime");
        private static readonly int WindDirId = Shader.PropertyToID("_Ch4WindDir");
        private static readonly int WindStrengthId = Shader.PropertyToID("_Ch4WindStrength");

        private void Update()
        {
            float t = Time.time;

            // Global Sky-Citadel breeze driving all Castle Spire Pennants, Road Banners, Vines, Shrubs & Trees!
            float gust = 0.82f + 0.28f * Mathf.Sin(t * 0.55f) + 0.14f * Mathf.Sin(t * 1.45f + 1.2f);
            Shader.SetGlobalFloat(WindTimeId, t);
            Shader.SetGlobalVector(WindDirId, new Vector4(0.45f, 0.0f, -0.89f, 0.0f));
            Shader.SetGlobalFloat(WindStrengthId, gust);

            for (int i = 0; i < clouds.Count; i++)
            {
                var c = clouds[i];
                if (c?.target == null) continue;
                float x = Mathf.Sin(t * c.speed * 0.12f + c.phase) * c.range;
                float y = Mathf.Cos(t * 0.35f + c.phase) * 0.6f;
                c.target.position = c.origin + new Vector3(x, y, 0f);
            }

            for (int i = 0; i < islets.Count; i++)
            {
                var isl = islets[i];
                if (isl?.target == null) continue;
                isl.target.position = isl.origin + Vector3.up * (Mathf.Sin(t * isl.freq + isl.phase) * isl.amp);
            }

            for (int i = 0; i < birds.Count; i++)
            {
                var b = birds[i];
                if (b?.root == null) continue;

                float ang = t * b.orbitSpeed + b.phase;
                float cosA = Mathf.Cos(ang);
                float sinA = Mathf.Sin(ang);

                Vector3 pos = b.orbitCenter + new Vector3(
                    cosA * b.radiusX,
                    Mathf.Sin(ang * 2.0f + b.phase) * b.verticalBob,
                    sinA * b.radiusZ
                );
                Vector3 vel = new Vector3(
                    -sinA * b.radiusX * b.orbitSpeed,
                    Mathf.Cos(ang * 2.0f + b.phase) * b.verticalBob * 2.0f * b.orbitSpeed,
                    cosA * b.radiusZ * b.orbitSpeed
                );

                b.root.position = pos;
                if (vel.sqrMagnitude > 0.001f)
                {
                    Quaternion look = Quaternion.LookRotation(vel.normalized, Vector3.up);
                    float bank = b.orbitSpeed >= 0f ? 14f : -14f;
                    b.root.rotation = look * Quaternion.Euler(0f, 0f, bank);
                }

                // Graceful periodic flap + glide cycle (looks like real soaring gulls!)
                float glideWave = Mathf.Sin(t * 0.65f + b.phase * 1.7f);
                float flapAmp = glideWave > -0.15f ? 34f : 7f;
                float flapAngle = Mathf.Sin(t * b.flapSpeed + b.phase * 3.1f) * flapAmp;
                if (b.leftWing != null) b.leftWing.localRotation = Quaternion.Euler(0f, 0f, flapAngle);
                if (b.rightWing != null) b.rightWing.localRotation = Quaternion.Euler(0f, 0f, -flapAngle);
            }
        }
    }
}
