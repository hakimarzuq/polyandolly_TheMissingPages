using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Audio;

namespace Chapter2.Obstacles
{
    /// <summary>
    /// Spawner berpola ritmik untuk Bola Salju Raksasa (RollingSnowballHazard) menuruni tanjakan Adv 3.
    /// Menggunakan pool 4 objek sehingga 0 alokasi GC selama bermain.
    /// </summary>
    public class RollingSnowballSpawner : MonoBehaviour
    {
        [Header("Spawn & Trajectory")]
        [SerializeField] private GameObject snowballTemplate;
        [SerializeField] private Vector3 rollDirection = Vector3.right;
        [SerializeField] private float laneLateralJitter = 1.6f;
        [SerializeField] private float spawnInterval = 4.2f;
        [SerializeField] private float rollSpeed = 9.5f;
        [SerializeField] private float maxTravelDistance = 114f;
        [SerializeField] private int poolSize = 4;

        private readonly Queue<RollingSnowballHazard> _pool = new Queue<RollingSnowballHazard>();
        private float _timer = 0.8f;
        private int _spawnSeq = 0;

        public void Configure(GameObject template, Vector3 dir, float interval, float speed, float maxDist)
        {
            snowballTemplate = template;
            rollDirection = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.right;
            spawnInterval = Mathf.Max(1.6f, interval);
            rollSpeed = Mathf.Max(3.0f, speed);
            maxTravelDistance = Mathf.Max(10f, maxDist);
        }

        private void Awake()
        {
            if (snowballTemplate == null) return;
            snowballTemplate.SetActive(false);

            for (int i = 0; i < poolSize; i++)
            {
                var inst = Instantiate(snowballTemplate, transform);
                inst.name = $"Snowball_Pool_{i + 1}";
                var hazard = inst.GetComponent<RollingSnowballHazard>() ?? inst.AddComponent<RollingSnowballHazard>();
                inst.SetActive(false);
                _pool.Enqueue(hazard);
            }
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = spawnInterval;

            if (_pool.Count == 0) return;
            var sb = _pool.Dequeue();
            if (sb == null) return;

            // Alternate slight left/right lane offsets so players weave between cliff alcoves
            Vector3 right = Vector3.Cross(Vector3.up, rollDirection).normalized;
            float offset = (_spawnSeq % 3 == 0 ? 0f : (_spawnSeq % 3 == 1 ? -laneLateralJitter : laneLateralJitter));
            _spawnSeq++;

            Vector3 spawnPos = transform.position + right * offset + Vector3.up * 1.42f;
            Transform vis = sb.transform.childCount > 0 ? sb.transform.GetChild(0) : sb.transform;
            sb.Launch(this, spawnPos, rollDirection, rollSpeed, maxTravelDistance, vis);
        }

        public void NotifyRecycled(RollingSnowballHazard sb)
        {
            if (sb != null && !_pool.Contains(sb))
                _pool.Enqueue(sb);
        }
    }
}
