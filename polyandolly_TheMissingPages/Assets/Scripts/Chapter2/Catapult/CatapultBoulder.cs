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
    /// - Dapat diangkat oleh Player 1 (Telekinesis).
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

        /// <summary>
        /// Masukkan batu ke mangkuk ketapel.
        /// </summary>
        public void LoadIntoCatapult(Transform socketTransform)
        {
            state = BoulderState.Loaded;
            _rb.isKinematic = true;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;

            transform.SetParent(socketTransform);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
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
