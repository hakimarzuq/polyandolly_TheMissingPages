using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter4.SkyAdventure
{
    /// <summary>
    /// Jembatan Geser Horizontal Co-Op berprofil rendah (ZERO tiang tinggi / ZERO halangan pandang!):
    /// - Awalnya kedua daun jembatan (_LeafL & _LeafR) terbuka mendatar ke samping (±3.65m) di atas rel kuningan bawah.
    /// - Saat Poly atau Olly menginjak salah satu pelat pijak simetris (PadEntry / PadExit),
    ///   kedua daun jembatan meluncur menutup rapat di tengah (0.48s) membentuk jalur rata 12m x 8.6m.
    /// - Estafet Co-Op: P1 tahan PadEntry -> P2 menyeberang & tahan PadExit -> P1 menyusul menyeberang!
    /// - Jeda aman 1.1s setelah semua pelat dilepas sebelum kedua daun bergeser terbuka kembali.
    /// </summary>
    [DisallowMultipleComponent]
    public class CoopSlidingSkyBridge : MonoBehaviour
    {
        [Header("Sliding Leaves")]
        [SerializeField] private Transform leafLeft;
        [SerializeField] private Transform leafRight;
        [SerializeField] private Collider leafLeftCollider;
        [SerializeField] private Collider leafRightCollider;

        [Header("Co-Op Pressure Pads")]
        [SerializeField] private Transform padEntry;
        [SerializeField] private Transform padExit;
        [SerializeField] private Light entryLight;
        [SerializeField] private Light exitLight;

        [Header("Tuning")]
        [SerializeField] private float slideOutDistance = 3.65f;
        [SerializeField] private float slideSpeed = 2.15f; // ~0.46s full close/open
        [SerializeField] private float releaseGraceDelay = 1.10f;
        [SerializeField] private float padDetectRadius = 1.65f;
        [SerializeField] private float padDepressDepth = 0.08f;

        private Rigidbody _rbLeft;
        private Rigidbody _rbRight;
        private Vector3 _closedLeftWorld;
        private Vector3 _closedRightWorld;
        private Vector3 _outLeftDir;
        private Vector3 _outRightDir;
        private Vector3 _padEntryRestLocal;
        private Vector3 _padExitRestLocal;

        private float _openFraction = 1f; // Starts OPEN so co-op button purpose is immediately clear!
        private float _graceTimer;
        private bool _entryPressed;
        private bool _exitPressed;
        private BasePlayerController[] _players;

        public float OpenFraction => _openFraction;
        public bool IsEntryPressed => _entryPressed;
        public bool IsExitPressed => _exitPressed;
        public bool IsClosedSolid => _openFraction < 0.25f;

        private void Awake()
        {
            SetupLeafRb(leafLeft, out _rbLeft);
            SetupLeafRb(leafRight, out _rbRight);

            if (leafLeft != null) _closedLeftWorld = leafLeft.position;
            if (leafRight != null) _closedRightWorld = leafRight.position;

            // Auto-detect exact outward slide direction from actual mesh renderer centers (immune to FBX axis flips!)
            _outLeftDir = DetermineOutwardDir(leafLeft, -transform.right);
            _outRightDir = DetermineOutwardDir(leafRight, transform.right);

            if (padEntry != null) _padEntryRestLocal = padEntry.localPosition;
            if (padExit != null) _padExitRestLocal = padExit.localPosition;
        }

        private void Start()
        {
            _players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            _openFraction = 1f;
            ApplyLeafPositionsImmediate();
        }

        private void SetupLeafRb(Transform leaf, out Rigidbody rb)
        {
            rb = null;
            if (leaf == null) return;
            rb = leaf.GetComponent<Rigidbody>();
            if (rb == null) rb = leaf.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private Vector3 DetermineOutwardDir(Transform leaf, Vector3 fallback)
        {
            if (leaf == null) return fallback.normalized;
            var r = leaf.GetComponentInChildren<Renderer>();
            if (r == null) return fallback.normalized;
            Vector3 toLeaf = r.bounds.center - transform.position;
            float sideDot = Vector3.Dot(toLeaf, transform.right);
            return (sideDot >= 0f ? transform.right : -transform.right).normalized;
        }

        private void FixedUpdate()
        {
            if (_players == null || _players.Length == 0)
                _players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);

            _entryPressed = IsAnyPlayerOnPad(padEntry);
            _exitPressed = IsAnyPlayerOnPad(padExit);
            bool anyPressed = _entryPressed || _exitPressed;

            if (anyPressed)
            {
                _graceTimer = releaseGraceDelay;
                _openFraction = Mathf.MoveTowards(_openFraction, 0f, slideSpeed * Time.fixedDeltaTime);
            }
            else
            {
                if (_graceTimer > 0f)
                {
                    _graceTimer -= Time.fixedDeltaTime;
                }
                else
                {
                    _openFraction = Mathf.MoveTowards(_openFraction, 1f, slideSpeed * 0.85f * Time.fixedDeltaTime);
                }
            }

            // Smooth S-curve easing for tactile mechanical slide!
            float eased = _openFraction * _openFraction * (3f - 2f * _openFraction);
            if (_rbLeft != null)
                _rbLeft.MovePosition(_closedLeftWorld + _outLeftDir * (slideOutDistance * eased));
            if (_rbRight != null)
                _rbRight.MovePosition(_closedRightWorld + _outRightDir * (slideOutDistance * eased));

            bool solid = _openFraction < 0.55f;
            if (leafLeftCollider != null) leafLeftCollider.enabled = solid;
            if (leafRightCollider != null) leafRightCollider.enabled = solid;

            AnimatePad(padEntry, _padEntryRestLocal, _entryPressed, entryLight);
            AnimatePad(padExit, _padExitRestLocal, _exitPressed, exitLight);
        }

        private void ApplyLeafPositionsImmediate()
        {
            if (leafLeft != null) leafLeft.position = _closedLeftWorld + _outLeftDir * (slideOutDistance * _openFraction);
            if (leafRight != null) leafRight.position = _closedRightWorld + _outRightDir * (slideOutDistance * _openFraction);
            bool solid = _openFraction < 0.55f;
            if (leafLeftCollider != null) leafLeftCollider.enabled = solid;
            if (leafRightCollider != null) leafRightCollider.enabled = solid;
        }

        private bool IsAnyPlayerOnPad(Transform pad)
        {
            if (pad == null || _players == null) return false;
            Vector3 padPos = pad.position;
            float rSq = padDetectRadius * padDetectRadius;
            for (int i = 0; i < _players.Length; i++)
            {
                var p = _players[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                Vector3 pos = p.transform.position;
                float dx = pos.x - padPos.x;
                float dz = pos.z - padPos.z;
                if (dx * dx + dz * dz <= rSq && Mathf.Abs(pos.y - padPos.y) <= 1.85f)
                    return true;
            }
            return false;
        }

        private void AnimatePad(Transform pad, Vector3 restLocal, bool pressed, Light statusLight)
        {
            if (pad != null)
            {
                Vector3 target = restLocal + (pressed ? Vector3.down * padDepressDepth : Vector3.zero);
                pad.localPosition = Vector3.Lerp(pad.localPosition, target, 14f * Time.fixedDeltaTime);
            }
            if (statusLight != null)
            {
                bool warning = !pressed && _graceTimer > 0f && _graceTimer < 0.55f && _openFraction < 0.5f;
                if (pressed)
                {
                    statusLight.color = new Color(0.32f, 0.96f, 0.72f);
                    statusLight.intensity = 14f;
                }
                else if (warning)
                {
                    statusLight.color = new Color(1.0f, 0.65f, 0.18f);
                    statusLight.intensity = Mathf.PingPong(Time.time * 28f, 12f) + 2f;
                }
                else
                {
                    statusLight.color = new Color(1.0f, 0.84f, 0.36f);
                    statusLight.intensity = 4.5f;
                }
            }
        }

        public void Configure(Transform lLeaf, Transform rLeaf, Collider lCol, Collider rCol,
            Transform entryPad, Transform exitPad, Light lEntry, Light lExit)
        {
            leafLeft = lLeaf;
            leafRight = rLeaf;
            leafLeftCollider = lCol;
            leafRightCollider = rCol;
            padEntry = entryPad;
            padExit = exitPad;
            entryLight = lEntry;
            exitLight = lExit;
        }
    }
}
