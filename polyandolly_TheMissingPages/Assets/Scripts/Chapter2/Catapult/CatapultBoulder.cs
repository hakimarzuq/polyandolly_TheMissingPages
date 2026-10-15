using UnityEngine;

namespace Chapter2.Catapult
{
    public enum BoulderState
    {
        Loose,      // Di tanah / bebas diangkat telekinesis
        Loaded,     // Terpasang di mangkuk / ember pelontar Catapult
        Launched    // Sedang meluncur di udara sebagai proyektil aktif
    }

    /// <summary>
    /// Peluru batu untuk Catapult.
    /// - Dapat diangkat oleh Player 2 (Olly via Telekinesis).
    /// - Masuk ke soket mangkuk Catapult (CatapultAmmoSocket).
    /// - Dilontarkan menjadi proyektil mematikan terhadap Scarecrow Boss.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CatapultBoulder : MonoBehaviour
    {
        [Header("Status")]
        [SerializeField] private BoulderState state = BoulderState.Loose;
        [SerializeField] private float launchLifetime = 6f;

        [Header("Effects")]
        [SerializeField] private GameObject impactEffectPrefab;
        [SerializeField] private AudioClip impactSound;

        public BoulderState State => state;
        public bool IsActiveProjectile => state == BoulderState.Launched;

        private Rigidbody _rb;
        private float _launchTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void Update()
        {
            if (state == BoulderState.Launched)
            {
                _launchTimer += Time.deltaTime;
                if (_launchTimer >= launchLifetime)
                {
                    Destroy(gameObject);
                }
            }
        }

        [Header("Snapping")]
        [SerializeField] private float snapDuration = 0.25f;

        /// <summary>
        /// Masukkan batu ke mangkuk ketapel dengan animasi snap halus (mengikuti Chapter 1).
        /// </summary>
        public void LoadIntoCatapult(Transform socketTransform, System.Action onComplete = null)
        {
            state = BoulderState.Loaded;
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
#if UNITY_6000_0_OR_NEWER
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
#else
                _rb.velocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
#endif
            }

            StartCoroutine(SnapRoutine(socketTransform, onComplete));
        }

        private System.Collections.IEnumerator SnapRoutine(Transform socketTransform, System.Action onComplete)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;

            float elapsed = 0f;
            while (elapsed < snapDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / snapDuration);
                // SmoothStep interpolation curve
                t = t * t * (3f - 2f * t);

                Vector3 targetPos = socketTransform != null ? socketTransform.position : startPos;
                Quaternion targetRot = socketTransform != null ? socketTransform.rotation : startRot;

                transform.position = Vector3.Lerp(startPos, targetPos, t);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            if (socketTransform != null)
            {
                transform.SetParent(socketTransform, true);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }

            onComplete?.Invoke();
        }

        /// <summary>
        /// Lontarkan batu ke arah target.
        /// </summary>
        public void Launch(Vector3 velocity)
        {
            state = BoulderState.Launched;
            transform.SetParent(null);
            _rb.isKinematic = false;
            _rb.linearVelocity = velocity;
            _rb.angularVelocity = Random.insideUnitSphere * 10f;
            _launchTimer = 0f;
        }

        /// <summary>
        /// Efek hancur saat menghantam bos atau permukaan tanah.
        /// </summary>
        public void ExplodeOnImpact()
        {
            if (impactEffectPrefab != null)
            {
                Instantiate(impactEffectPrefab, transform.position, Quaternion.identity);
            }

            Destroy(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (state == BoulderState.Launched)
            {
                // Jika mengenai tanah atau objek keras setelah terbang
                if (_launchTimer > 0.5f)
                {
                    ExplodeOnImpact();
                }
            }
        }
    }
}
