using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Pengontrol mekanik "Chained Together" yang menghubungkan Player 1 (Poly) dan Player 2 (Olly)
    /// dengan batasan jarak fisik realistis dan kurva lendutan rantai prosedural (catenary sag).
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class CoopChainController : MonoBehaviour
    {
        [Header("Target Pemain & Titik Kait")]
        [SerializeField] private Rigidbody polyRb;
        [SerializeField] private Rigidbody ollyRb;
        [SerializeField] private Transform polyAnchorTransform;
        [SerializeField] private Transform ollyAnchorTransform;
        [SerializeField] private Vector3 polyOffset = new Vector3(0f, 0.48f, 0f);
        [SerializeField] private Vector3 ollyOffset = new Vector3(0f, 0.44f, 0f);

        [Header("Pengaturan Rantai Fisika")]
        [Tooltip("Panjang maksimum rantai sebelum tegangan penuh menarik kedua pemain (meter).")]
        [SerializeField] private float maxChainLength = 2.4f;

        [Tooltip("Batas panjang saat rantai mulai tegang dan menghasilkan hambatan elastis.")]
        [SerializeField] private float slackLength = 1.6f;

        [Tooltip("Konstanta kekakuan tegangan pegas saat rantai tegang (N/m).")]
        [SerializeField] private float tensionStiffness = 380.0f;

        [Tooltip("Koefisien peredam getaran tegangan.")]
        [SerializeField] private float dampingCoefficient = 30.0f;

        [Tooltip("Gaya maksimum yang boleh diterapkan (N) untuk mencegah instabilitas fisika.")]
        [SerializeField] private float maxTensionForce = 650.0f;

        [Header("Visualisasi Rantai")]
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private int segmentCount = 18;
        [SerializeField] private float maxSagAmount = 0.45f;
        [SerializeField] private float chainWidth = 0.08f;

        [Header("Efek Suara")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip chainRattleSound;
        [SerializeField] private AudioClip chainStrainSound;

        // State Runtime
        private bool _isChainActive = false;
        private float _currentDistance = 0f;
        private float _currentTension = 0f;
        private float _lastRattleTime = 0f;
        private float _lastStrainTime = 0f;
        private float _polyExternalLiftTimer = 0f;
        private float _ollyExternalLiftTimer = 0f;
        private BasePlayerController _polyCtrl;
        private BasePlayerController _ollyCtrl;

        public bool IsChainActive => _isChainActive;
        public float CurrentDistance => _currentDistance;
        public float CurrentTension => _currentTension;
        public float MaxChainLength => maxChainLength;
        public float SlackLength => slackLength;
        public Rigidbody PolyRb => polyRb;
        public Rigidbody OllyRb => ollyRb;
        public Transform PolyAnchorTransform => polyAnchorTransform;
        public Transform OllyAnchorTransform => ollyAnchorTransform;
        public Vector3 PolyOffset => polyOffset;
        public Vector3 OllyOffset => ollyOffset;

        /// <summary>
        /// Mendaftarkan bahwa pemain sedang diangkat oleh pengangkat eksternal (misal: RisingGrid platform)
        /// sehingga mode derek bergelantungan (airborne dangling) diperbolehkan aktif.
        /// </summary>
        public void NotifyExternalLift(Rigidbody rb, float duration = 0.35f)
        {
            if (rb == polyRb) _polyExternalLiftTimer = Mathf.Max(_polyExternalLiftTimer, duration);
            else if (rb == ollyRb) _ollyExternalLiftTimer = Mathf.Max(_ollyExternalLiftTimer, duration);
        }

        public Vector3 GetPolyAnchorPosition()
        {
            if (polyAnchorTransform != null) return polyAnchorTransform.position;
            if (polyRb != null) return polyRb.position + polyOffset;
            return Vector3.zero;
        }

        public Vector3 GetOllyAnchorPosition()
        {
            if (ollyAnchorTransform != null) return ollyAnchorTransform.position;
            if (ollyRb != null) return ollyRb.position + ollyOffset;
            return Vector3.zero;
        }

        private void Awake()
        {
            if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            SetupLineRenderer();
            FindPlayersIfNull();
        }

        private Vector3 GetVelocity(Rigidbody rb)
        {
            if (rb == null) return Vector3.zero;
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        private void SetVelocity(Rigidbody rb, Vector3 vel)
        {
            if (rb == null) return;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = vel;
#else
            rb.velocity = vel;
#endif
        }

        private void SetupLineRenderer()
        {
            if (lineRenderer == null) return;
            lineRenderer.positionCount = segmentCount;
            lineRenderer.startWidth = chainWidth;
            lineRenderer.endWidth = chainWidth;
            lineRenderer.useWorldSpace = true;
            lineRenderer.enabled = _isChainActive;
        }

        private void FindPlayersIfNull()
        {
            if (polyRb == null)
            {
                var polyGo = GameObject.Find("Poly");
                if (polyGo != null)
                {
                    polyRb = polyGo.GetComponent<Rigidbody>();
                    if (polyAnchorTransform == null) polyAnchorTransform = FindBodyBone(polyGo.transform);
                }
            }
            else if (polyAnchorTransform == null)
            {
                polyAnchorTransform = FindBodyBone(polyRb.transform);
            }

            if (ollyRb == null)
            {
                var ollyGo = GameObject.Find("Olly");
                if (ollyGo != null)
                {
                    ollyRb = ollyGo.GetComponent<Rigidbody>();
                    if (ollyAnchorTransform == null) ollyAnchorTransform = FindBodyBone(ollyGo.transform);
                }
            }
            else if (ollyAnchorTransform == null)
            {
                ollyAnchorTransform = FindBodyBone(ollyRb.transform);
            }
        }

        private Transform FindBodyBone(Transform root)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                if (t.name == "mixamorig:Spine" || t.name == "mixamorig:Hips")
                    return t;
            }
            return null;
        }

        private void FixedUpdate()
        {
            if (!_isChainActive) return;
            StepPhysics(Time.fixedDeltaTime);
        }

        private void LateUpdate()
        {
            if (!_isChainActive) return;
            UpdateVisuals();
        }

        /// <summary>
        /// Menjalankan kalkulasi fisika tegangan rantai untuk satu tick fisika.
        /// Dapat dipanggil langsung pada EditMode unit testing dengan delta time terkontrol.
        /// </summary>
        public void StepPhysics(float dt)
        {
            if (polyRb == null || ollyRb == null)
            {
                FindPlayersIfNull();
                if (polyRb == null || ollyRb == null) return;
            }

            if (_polyExternalLiftTimer > 0f) _polyExternalLiftTimer -= dt;
            if (_ollyExternalLiftTimer > 0f) _ollyExternalLiftTimer -= dt;

            EnsurePlayerControllers();
            bool isPolyGrounded = (_polyCtrl != null) ? _polyCtrl.IsGrounded : (polyRb.position.y <= 16.15f);
            bool isOllyGrounded = (_ollyCtrl != null) ? _ollyCtrl.IsGrounded : (ollyRb.position.y <= 16.15f);

            Vector3 a1 = GetPolyAnchorPosition();
            Vector3 a2 = GetOllyAnchorPosition();

            // Seseorang dianggap diangkat pilar eksternal jika timer pengangkat aktif ATAU selisih tinggi melebihi lompatan (> 2.5m)
            bool isPolyPlatformLifted = _polyExternalLiftTimer > 0f || (a1.y - a2.y > 2.5f);
            bool isOllyPlatformLifted = _ollyExternalLiftTimer > 0f || (a2.y - a1.y > 2.5f);

            Vector3 delta = a2 - a1;
            float d = delta.magnitude;
            _currentDistance = d;

            if (d < 0.001f)
            {
                _currentTension = 0f;
                return;
            }

            Vector3 u = delta / d; // Arah dari Poly ke Olly

            // 1. Regime Kendur (Slack): Jarak di bawah slackLength -> Rantai bebas tanpa gaya
            if (d <= slackLength)
            {
                _currentTension = 0f;
                return;
            }

            // Kecepatan pemisahan relatif di sepanjang garis rantai
            Vector3 v1 = GetVelocity(polyRb);
            Vector3 v2 = GetVelocity(ollyRb);
            float vRel = Vector3.Dot(v2 - v1, u);

            // 2. Regime Tegang (Taut Constraint):
            float stretch = d - slackLength;
            float stiffness = (d >= maxChainLength) ? tensionStiffness : (tensionStiffness * 0.4f);
            float tension = stiffness * stretch + dampingCoefficient * Mathf.Max(0f, vRel);
            tension = Mathf.Clamp(tension, 0f, maxTensionForce);
            _currentTension = tension;

            if (tension > 0.01f)
            {
                Vector3 forcePoly = u * tension;
                Vector3 forceOlly = -u * tension;

                // Anti-Lompat Paksa: Jika pemain berada di tanah dan rekannya melompat biasa (bukan pilar lifter),
                // jangan biarkan gaya tali mengangkat pemain dari tanah.
                if (isPolyGrounded && !isOllyPlatformLifted)
                {
                    if (forcePoly.y > 0f) forcePoly.y = 0f;
                }
                if (isOllyGrounded && !isPolyPlatformLifted)
                {
                    if (forceOlly.y > 0f) forceOlly.y = 0f;
                }

                // Terapkan gaya berlawanan: Poly ditarik ke arah Olly, Olly ditarik ke arah Poly
                polyRb.AddForce(forcePoly, ForceMode.Force);
                ollyRb.AddForce(forceOlly, ForceMode.Force);

                // Jika jarak melebihi maxChainLength dan pemain saling menjauh, redam kecepatan pemisahan
                if (d >= maxChainLength && vRel > 0f)
                {
                    Vector3 cancelVel = u * (vRel * 0.5f);

                    // Poly:
                    Vector3 polyCancel = cancelVel;
                    // Jika Poly di atas diangkat oleh pilar, pertahankan kecepatan naik Poly:
                    if (isPolyPlatformLifted && a1.y > a2.y + 0.3f && v1.y > 0.1f)
                    {
                        polyCancel.y = 0f;
                    }
                    // Jika Poly di tanah dan Olly melompat, jangan tambahkan kecepatan naik ke Poly:
                    if (isPolyGrounded && !isOllyPlatformLifted && polyCancel.y > 0f)
                    {
                        polyCancel.y = 0f;
                    }
                    SetVelocity(polyRb, v1 + polyCancel);

                    // Olly:
                    Vector3 ollyCancel = cancelVel;
                    // Jika Olly di atas diangkat oleh pilar, pertahankan kecepatan naik Olly:
                    if (isOllyPlatformLifted && a2.y > a1.y + 0.3f && v2.y > 0.1f)
                    {
                        ollyCancel.y = 0f;
                    }
                    // Jika Olly di tanah dan Poly melompat, jangan tambahkan kecepatan naik ke Olly:
                    if (isOllyGrounded && !isPolyPlatformLifted && ollyCancel.y < 0f)
                    {
                        ollyCancel.y = 0f;
                    }
                    SetVelocity(ollyRb, v2 - ollyCancel);
                }

                // Mekanik Derek Bergelantungan (Airborne Dangling):
                // Hanya aktif jika pemain atas terkonfirmasi diangkat pilar eksternal (RisingGrid)
                // ATAU jika pemain bawah memang sudah melayang / tidak berada di tanah (!isGrounded).
                // Jika pemain bawah berdiri di tanah dan pemain atas HANYA melompat biasa, pemain bawah TIDAK IKUT MELOMPAT!
                if (d > maxChainLength)
                {
                    float excess = d - maxChainLength;
                    if (a1.y > a2.y + 0.4f)
                    {
                        // Poly di atas, Olly di bawah:
                        if (isPolyPlatformLifted || !isOllyGrounded)
                        {
                            float liftAmount = Mathf.Min(excess, 30f * dt);
                            ollyRb.position += Vector3.up * liftAmount;
                            ollyRb.transform.position = ollyRb.position;
                            Vector3 curOllyV = GetVelocity(ollyRb);
                            if (curOllyV.y < 0f || v1.y > 0f)
                            {
                                SetVelocity(ollyRb, new Vector3(curOllyV.x, Mathf.Max(curOllyV.y, Mathf.Min(v1.y, 12f)), curOllyV.z));
                            }
                        }
                    }
                    else if (a2.y > a1.y + 0.4f)
                    {
                        // Olly di atas, Poly di bawah:
                        if (isOllyPlatformLifted || !isPolyGrounded)
                        {
                            float liftAmount = Mathf.Min(excess, 30f * dt);
                            polyRb.position += Vector3.up * liftAmount;
                            polyRb.transform.position = polyRb.position;
                            Vector3 curPolyV = GetVelocity(polyRb);
                            if (curPolyV.y < 0f || v2.y > 0f)
                            {
                                SetVelocity(polyRb, new Vector3(curPolyV.x, Mathf.Max(curPolyV.y, Mathf.Min(v2.y, 12f)), curPolyV.z));
                            }
                        }
                    }
                }

                // Audio tegangan rantai
                if (tension > maxTensionForce * 0.5f && Time.time - _lastStrainTime > 0.6f)
                {
                    _lastStrainTime = Time.time;
                    if (audioSource != null && chainStrainSound != null)
                    {
                        audioSource.PlayOneShot(chainStrainSound, 0.7f);
                    }
                }
            }
        }

        /// <summary>
        /// Menggambar kurva rantai prosedural dengan lendutan gravitasi parabolik (catenary).
        /// </summary>
        public void UpdateVisuals()
        {
            if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer == null || polyRb == null || ollyRb == null) return;

            Vector3 a1 = GetPolyAnchorPosition();
            Vector3 a2 = GetOllyAnchorPosition();

            Vector3 delta = a2 - a1;
            float d = delta.magnitude;

            if (lineRenderer.positionCount != segmentCount)
            {
                lineRenderer.positionCount = segmentCount;
            }

            // Rasio kelonggaran: 1 jika berhimpitan, 0 jika meregang penuh pada maxChainLength
            float slackRatio = Mathf.Clamp01(1f - (d / Mathf.Max(maxChainLength, 0.1f)));
            float sag = slackRatio * maxSagAmount;

            for (int i = 0; i < segmentCount; i++)
            {
                float t = (float)i / (segmentCount - 1);
                // Interpolasi linier titik tumpu
                Vector3 p = Vector3.Lerp(a1, a2, t);
                // Lendutan parabolik di sumbu Y (puncak di t = 0.5)
                float sagOffset = 4.0f * t * (1.0f - t) * sag;
                p.y -= sagOffset;

                lineRenderer.SetPosition(i, p);
            }

            // Audio gesekan rantai saat bergerak kendur
            Vector3 curV1 = GetVelocity(polyRb);
            Vector3 curV2 = GetVelocity(ollyRb);
            if (d < maxChainLength && (curV1.sqrMagnitude > 1f || curV2.sqrMagnitude > 1f))
            {
                if (Time.time - _lastRattleTime > 0.45f)
                {
                    _lastRattleTime = Time.time;
                    if (audioSource != null && chainRattleSound != null)
                    {
                        audioSource.PlayOneShot(chainRattleSound, 0.25f);
                    }
                }
            }
        }

        public void ActivateChain()
        {
            _isChainActive = true;
            if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer != null) lineRenderer.enabled = true;
            FindPlayersIfNull();
            Debug.Log("<color=cyan>[CoopChainController] Rantai Chained Together diaktifkan!</color>");
        }

        public void DeactivateChain()
        {
            _isChainActive = false;
            _currentTension = 0f;
            if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer != null) lineRenderer.enabled = false;
            Debug.Log("<color=cyan>[CoopChainController] Rantai Chained Together dinonaktifkan.</color>");
        }

        public void ConfigureTargets(Rigidbody p1, Rigidbody p2, Transform anchor1 = null, Transform anchor2 = null)
        {
            polyRb = p1;
            ollyRb = p2;
            polyAnchorTransform = anchor1;
            ollyAnchorTransform = anchor2;
            _polyCtrl = (p1 != null) ? p1.GetComponent<BasePlayerController>() : null;
            _ollyCtrl = (p2 != null) ? p2.GetComponent<BasePlayerController>() : null;
        }

        private void EnsurePlayerControllers()
        {
            if (_polyCtrl == null && polyRb != null) _polyCtrl = polyRb.GetComponent<BasePlayerController>();
            if (_ollyCtrl == null && ollyRb != null) _ollyCtrl = ollyRb.GetComponent<BasePlayerController>();
        }

        public void ConfigureParameters(float maxLen, float slackLen, float stiffness, float damping, float maxForce)
        {
            maxChainLength = maxLen;
            slackLength = slackLen;
            tensionStiffness = stiffness;
            dampingCoefficient = damping;
            maxTensionForce = maxForce;
        }
    }
}
