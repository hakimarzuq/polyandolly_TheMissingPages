using System.Collections;
using UnityEngine;
using Chapter1.Common;

namespace Chapter2.ScarecrowBoss
{
    /// <summary>
    /// Proyektil rudal yang ditembakkan dari ransel Orang-orangan Sawah.
    /// Meluncur melambung ke langit lalu menghujam ke tanah di titik target dengan indikator lingkaran merah.
    /// </summary>
    public class ScarecrowMissile : MonoBehaviour
    {
        [Header("Flight Settings")]
        [SerializeField] private float flightDuration = 2.2f;
        [SerializeField] private float arcPeakHeight = 15f;
        [SerializeField] private float explosionRadius = 3.5f;

        [Header("Visuals & Audio")]
        [SerializeField] private GameObject dangerIndicatorPrefab;
        [SerializeField] private GameObject explosionEffectPrefab;
        [SerializeField] private AudioClip launchSound;
        [SerializeField] private AudioClip explosionSound;

        private Vector3 _startPosition;
        private Vector3 _targetPosition;
        private GameObject _activeIndicator;
        private bool _isLaunched;
        private float _elapsedTime;

        public void Launch(Vector3 startPos, Vector3 targetGroundPos, float duration = 2.2f)
        {
            _startPosition = startPos;
            _targetPosition = targetGroundPos;
            flightDuration = duration;
            transform.position = startPos;
            _elapsedTime = 0f;
            _isLaunched = true;

            // Buat indikator lingkaran bahaya di tanah jika ada
            SpawnGroundDangerIndicator(targetGroundPos);
        }

        private void SpawnGroundDangerIndicator(Vector3 targetGroundPos)
        {
            if (dangerIndicatorPrefab != null)
            {
                _activeIndicator = Instantiate(dangerIndicatorPrefab, targetGroundPos + Vector3.up * 0.05f, Quaternion.identity);
            }
            else
            {
                // Fallback: buat flat disk merah sederhana
                _activeIndicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _activeIndicator.name = "Missile_DangerMarker";
                _activeIndicator.transform.position = targetGroundPos + Vector3.up * 0.05f;
                _activeIndicator.transform.localScale = new Vector3(explosionRadius * 2f, 0.02f, explosionRadius * 2f);

                var col = _activeIndicator.GetComponent<Collider>();
                if (col != null) Destroy(col);

                var renderer = _activeIndicator.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material.color = new Color(1f, 0.1f, 0.1f, 0.4f);
                }
            }
        }

        private void Update()
        {
            if (!_isLaunched) return;

            _elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsedTime / flightDuration);

            // Interpolasi posisi X dan Z
            Vector3 currentPos = Vector3.Lerp(_startPosition, _targetPosition, t);

            // Tambahkan parabola kurva ketinggian Y (Arc)
            float heightOffset = Mathf.Sin(t * Mathf.PI) * arcPeakHeight;
            currentPos.y += heightOffset;

            // Orientasikan hidung rudal ke arah gerakan
            Vector3 moveDir = currentPos - transform.position;
            if (moveDir != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(moveDir);
            }

            transform.position = currentPos;

            // Berkedip indikator bahaya saat rudal mendekati tanah
            if (_activeIndicator != null)
            {
                float pulse = Mathf.PingPong(Time.time * 8f, 0.3f) + 0.7f;
                _activeIndicator.transform.localScale = new Vector3(explosionRadius * 2f * pulse, 0.02f, explosionRadius * 2f * pulse);
            }

            // Saat mendarat
            if (t >= 1.0f)
            {
                Explode();
            }
        }

        private void Explode()
        {
            _isLaunched = false;

            // Efek ledakan visual
            if (explosionEffectPrefab != null)
            {
                Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);
            }

            // Periksa pemain / objek di dalam radius ledakan
            Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (var hit in hits)
            {
                // Cek jika mengenai player
                if (hit.CompareTag("Player") || hit.name.ToLower().Contains("player"))
                {
                    int playerNum = hit.name.Contains("2") ? 2 : 1;
                    PlayerRespawnSystem.KillAndRespawn(hit.gameObject, playerNum);
                }
            }

            // Hancurkan indikator tanah & rudal
            if (_activeIndicator != null)
            {
                Destroy(_activeIndicator);
            }

            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_activeIndicator != null)
            {
                Destroy(_activeIndicator);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}
