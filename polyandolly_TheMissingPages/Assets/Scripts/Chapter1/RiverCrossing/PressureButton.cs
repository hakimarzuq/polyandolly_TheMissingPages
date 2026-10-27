using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Player;

namespace Chapter1.RiverCrossing
{
    /// <summary>
    /// Tombol puzzle penyeberangan sungai Chapter 1.
    /// Dibuat mengadopsi arsitektur Push & Hold Chapter 3 (ShapePressureButton):
    /// - Memiliki collider solid (dapat diinjak kokoh) dan trigger presence.
    /// - 100% bebas dari Canvas / UI TextMeshPro untuk tampilan murni gameplay.
    /// - Diaktifkan melalui Ground Slam / Dash ke bawah (PlayerSlam.cs).
    /// - Selama player (atau objek pemberat) masih berada di atas tombol, tombol tetap ON (cap di bawah).
    /// - Begitu player keluar dari tombol, tombol langsung meluncur naik dan status berubah menjadi OFF.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class PressureButton : MonoBehaviour
    {
        [Header("Visual & Press Feedback")]
        [Tooltip("Transform bagian atas tombol yang bergerak turun.")]
        [SerializeField] private Transform buttonCap;

        [Tooltip("Kedalaman gerak turun tombol saat tertekan (meter).")]
        [SerializeField] private float pressDepth = 0.12f;

        [Tooltip("Kecepatan interpolasi gerak turun/naik tombol.")]
        [SerializeField] private float pressSpeed = 12f;

        [Tooltip("Batas radius horizontal (XZ) dari pusat tombol untuk mendeteksi keberadaan player di atas tombol.")]
        [SerializeField] private float boxHoldRadiusXZ = 1.45f;

        [Tooltip("Izinkan aktivasi dengan diinjak biasa (berjalan). Default false (hanya slam/dash).")]
        [SerializeField] private bool allowStepActivation = false;

        [Tooltip("Jika true, objek fisik (seperti GeometricStone) juga dapat menahan tombol tetap tertekan.")]
        [SerializeField] private bool allowObjectHold = true;

        [Header("Audio & Effects")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pressSound;
        [SerializeField] private AudioClip releaseSound;
        [SerializeField] private ParticleSystem slamImpactVFX;

        [Header("Events")]
        [Tooltip("Dipanggil saat status tombol berubah (true = ditekan/ON, false = dilepas/OFF).")]
        public UnityEvent<bool> OnPressedStateChanged = new UnityEvent<bool>();

        public bool IsPressed => _isPressed;
        public Transform ButtonCap => buttonCap;
        public float PressDepth
        {
            get => pressDepth;
            set => pressDepth = value;
        }
        public float PressSpeed
        {
            get => pressSpeed;
            set => pressSpeed = value;
        }
        public float BoxHoldRadiusXZ
        {
            get => boxHoldRadiusXZ;
            set => boxHoldRadiusXZ = value;
        }
        public bool AllowStepActivation
        {
            get => allowStepActivation;
            set => allowStepActivation = value;
        }
        public bool AllowObjectHold
        {
            get => allowObjectHold;
            set => allowObjectHold = value;
        }

        private Vector3 _unpressedLocalPos;
        private Vector3 _pressedLocalPos;
        private bool _isPressed = false;
        private bool _isCapDown = false;
        private float _lastSlamTime = -10f;

        // Melacak player dan objek yang berada di dalam trigger box
        private readonly HashSet<GameObject> _playersInBox = new HashSet<GameObject>();
        private readonly HashSet<GameObject> _objectsInBox = new HashSet<GameObject>();
        private GameObject _activePressingPlayer = null;

        private void Awake()
        {
            EnsureTriggerBoxSize();

            if (buttonCap == null)
            {
                Transform cap = transform.Find("ButtonCap") ?? transform.Find("Cap") ?? transform.Find("Visual");
                buttonCap = cap != null ? cap : transform;
            }

            if (buttonCap != null)
            {
                _unpressedLocalPos = buttonCap.localPosition;
                _pressedLocalPos = _unpressedLocalPos - Vector3.up * pressDepth;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (slamImpactVFX == null)
            {
                slamImpactVFX = GetComponentInChildren<ParticleSystem>();
            }
        }

        private void Start()
        {
            if (buttonCap != null)
            {
                buttonCap.localPosition = _unpressedLocalPos;
            }
            _isPressed = false;
            _isCapDown = false;
        }

        private void EnsureTriggerBoxSize()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc != null && bc.isTrigger)
            {
                if (bc.size.y < 1.0f)
                {
                    bc.center = new Vector3(bc.center.x, 0.5f, bc.center.z);
                    bc.size = new Vector3(Mathf.Max(2.0f, bc.size.x), 1.2f, Mathf.Max(2.0f, bc.size.z));
                }
            }
        }

        private void Update()
        {
            // 1. Jika tombol sedang tertekan, periksa apakah penekan (player atau objek) masih berada di atas tombol
            if (_isPressed)
            {
                bool hasPlayer = HasAnyValidPlayerInsideBox();
                bool hasObject = allowObjectHold && HasAnyValidObjectInsideBox();

                if (!hasPlayer && !hasObject)
                {
                    ReleaseButton();
                }
            }

            // 2. Animasi halus pergerakan buttonCap (turun saat ditekan, naik saat dilepas)
            if (buttonCap != null)
            {
                Vector3 targetPos = _isCapDown ? _pressedLocalPos : _unpressedLocalPos;
                if (Vector3.Distance(buttonCap.localPosition, targetPos) > 0.0005f)
                {
                    buttonCap.localPosition = Vector3.MoveTowards(buttonCap.localPosition, targetPos, pressSpeed * Time.deltaTime);
                }
            }
        }

        private bool IsPlayerStillInsideBox(GameObject playerObj)
        {
            if (playerObj == null || !playerObj.activeInHierarchy) return false;

            Vector3 btnPos = transform.position;
            Vector3 pPos = playerObj.transform.position;
            float dx = Mathf.Abs(pPos.x - btnPos.x);
            float dz = Mathf.Abs(pPos.z - btnPos.z);

            return dx <= boxHoldRadiusXZ && dz <= boxHoldRadiusXZ;
        }

        private bool IsObjectStillInsideBox(GameObject obj)
        {
            if (obj == null || !obj.activeInHierarchy) return false;

            Vector3 btnPos = transform.position;
            Vector3 oPos = obj.transform.position;
            float dx = Mathf.Abs(oPos.x - btnPos.x);
            float dz = Mathf.Abs(oPos.z - btnPos.z);

            return dx <= boxHoldRadiusXZ && dz <= boxHoldRadiusXZ;
        }

        private bool HasAnyValidPlayerInsideBox()
        {
            _playersInBox.RemoveWhere(p => p == null || !IsPlayerStillInsideBox(p));
            if (_playersInBox.Count > 0)
            {
                foreach (var p in _playersInBox)
                {
                    _activePressingPlayer = p;
                    return true;
                }
            }
            _activePressingPlayer = null;
            return false;
        }

        private bool HasAnyValidObjectInsideBox()
        {
            _objectsInBox.RemoveWhere(o => o == null || !IsObjectStillInsideBox(o));
            return _objectsInBox.Count > 0;
        }

        /// <summary>
        /// Dipanggil saat pemain sukses melakukan Ground Slam / Dash ke bawah membentur tombol ini.
        /// </summary>
        public void OnSlammed()
        {
            // Debounce singkat mencegah pemicuan ganda
            if (_isPressed && Time.time - _lastSlamTime < 0.2f) return;
            _lastSlamTime = Time.time;

            GameObject slammingPlayer = FindNearestPlayerInBox();
            if (slammingPlayer != null)
            {
                _activePressingPlayer = slammingPlayer;
                _playersInBox.Add(slammingPlayer);
            }

            _isPressed = true;
            _isCapDown = true;

            if (audioSource != null && pressSound != null)
            {
                audioSource.PlayOneShot(pressSound);
            }

            if (slamImpactVFX != null)
            {
                slamImpactVFX.Play();
            }

            OnPressedStateChanged?.Invoke(true);
            Debug.Log("<color=green>[PressureButton]</color> Tombol DI-SLAM! Status ON, batu sungai terangkat.");
        }

        /// <summary>
        /// Dipanggil otomatis begitu player melangkah / melompat keluar dari tombol ini.
        /// Tombol langsung meluncur naik dan status berubah menjadi OFF.
        /// </summary>
        public void ReleaseButton()
        {
            if (!_isPressed && !_isCapDown) return;

            _isPressed = false;
            _isCapDown = false;
            _activePressingPlayer = null;
            _playersInBox.Clear();
            _objectsInBox.Clear();

            if (audioSource != null && releaseSound != null)
            {
                audioSource.PlayOneShot(releaseSound);
            }

            OnPressedStateChanged?.Invoke(false);
            Debug.Log("<color=yellow>[PressureButton]</color> Player keluar dari tombol! Tombol naik kembali (OFF), batu sungai tenggelam.");
        }

        /// <summary>
        /// Kontrol manual untuk pengujian programmatic / unit test.
        /// </summary>
        public void SetPressed(bool pressed)
        {
            if (pressed)
            {
                OnSlammed();
            }
            else
            {
                ReleaseButton();
            }
        }

        private GameObject FindNearestPlayerInBox()
        {
            foreach (var p in _playersInBox)
            {
                if (p != null && IsPlayerStillInsideBox(p)) return p;
            }

            BasePlayerController[] controllers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            GameObject best = null;
            float bestDist = float.MaxValue;
            foreach (var c in controllers)
            {
                if (c == null) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d <= 3.0f && d < bestDist)
                {
                    bestDist = d;
                    best = c.gameObject;
                }
            }
            return best;
        }

        private static GameObject ResolvePlayerRoot(GameObject obj)
        {
            if (obj == null) return null;
            BasePlayerController ctrl = obj.GetComponentInParent<BasePlayerController>();
            if (ctrl != null) return ctrl.gameObject;
            PlayerSlam slam = obj.GetComponentInParent<PlayerSlam>();
            if (slam != null) return slam.gameObject;
            CharacterController cc = obj.GetComponentInParent<CharacterController>();
            if (cc != null) return cc.gameObject;
            return obj;
        }

        private static bool IsPlayerObject(GameObject obj)
        {
            if (obj == null) return false;
            if (obj.GetComponentInParent<BasePlayerController>() != null) return true;
            if (obj.GetComponentInParent<PlayerSlam>() != null) return true;
            return obj.CompareTag("Player") || obj.name.ToLowerInvariant().Contains("player") || obj.name.ToLowerInvariant().Contains("poly") || obj.name.ToLowerInvariant().Contains("olly");
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;

            if (IsPlayerObject(other.gameObject))
            {
                GameObject playerRoot = ResolvePlayerRoot(other.gameObject);
                if (playerRoot != null)
                {
                    _playersInBox.Add(playerRoot);
                }

                CheckPressInteraction(other.gameObject);
            }
            else if (allowObjectHold && other.attachedRigidbody != null)
            {
                _objectsInBox.Add(other.attachedRigidbody.gameObject);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (other == null) return;

            if (IsPlayerObject(other.gameObject))
            {
                GameObject playerRoot = ResolvePlayerRoot(other.gameObject);
                if (playerRoot != null)
                {
                    _playersInBox.Add(playerRoot);
                }

                if (!_isPressed)
                {
                    CheckPressInteraction(other.gameObject);
                }
            }
            else if (allowObjectHold && other.attachedRigidbody != null)
            {
                _objectsInBox.Add(other.attachedRigidbody.gameObject);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null) return;

            if (IsPlayerObject(other.gameObject))
            {
                GameObject playerRoot = ResolvePlayerRoot(other.gameObject);
                if (playerRoot != null)
                {
                    _playersInBox.Remove(playerRoot);
                }

                if (_isPressed && _playersInBox.Count == 0 && (!allowObjectHold || _objectsInBox.Count == 0))
                {
                    ReleaseButton();
                }
            }
            else if (allowObjectHold && other.attachedRigidbody != null)
            {
                _objectsInBox.Remove(other.attachedRigidbody.gameObject);
                if (_isPressed && _playersInBox.Count == 0 && _objectsInBox.Count == 0)
                {
                    ReleaseButton();
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null) return;

            if (IsPlayerObject(collision.gameObject))
            {
                GameObject playerRoot = ResolvePlayerRoot(collision.gameObject);
                if (playerRoot != null)
                {
                    _playersInBox.Add(playerRoot);
                }

                CheckPressInteraction(collision.gameObject);
            }
            else if (allowObjectHold && collision.rigidbody != null)
            {
                _objectsInBox.Add(collision.rigidbody.gameObject);
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (collision == null) return;

            if (IsPlayerObject(collision.gameObject))
            {
                GameObject playerRoot = ResolvePlayerRoot(collision.gameObject);
                if (playerRoot != null && !IsPlayerStillInsideBox(playerRoot))
                {
                    _playersInBox.Remove(playerRoot);
                    if (_isPressed && _playersInBox.Count == 0 && (!allowObjectHold || _objectsInBox.Count == 0))
                    {
                        ReleaseButton();
                    }
                }
            }
            else if (allowObjectHold && collision.rigidbody != null)
            {
                if (!IsObjectStillInsideBox(collision.rigidbody.gameObject))
                {
                    _objectsInBox.Remove(collision.rigidbody.gameObject);
                    if (_isPressed && _playersInBox.Count == 0 && _objectsInBox.Count == 0)
                    {
                        ReleaseButton();
                    }
                }
            }
        }

        private void CheckPressInteraction(GameObject obj)
        {
            if (obj == null || !IsPlayerObject(obj)) return;

            // 1. Cek Ground Slam (PlayerSlam.cs)
            PlayerSlam slam = obj.GetComponent<PlayerSlam>() ?? obj.GetComponentInParent<PlayerSlam>();
            if (slam != null && (slam.IsDescending || slam.IsSlamming))
            {
                OnSlammed();
                return;
            }

            // 2. Cek kecepatan vertikal jatuh tajam (dash/slam ke bawah)
            CharacterController cc = obj.GetComponent<CharacterController>() ?? obj.GetComponentInParent<CharacterController>();
            if (cc != null && cc.velocity.y < -3.0f)
            {
                OnSlammed();
                return;
            }

            // Injak biasa HANYA jika allowStepActivation diaktifkan (default: false)
            if (allowStepActivation)
            {
                OnSlammed();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = _isPressed ? Color.green : Color.yellow;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f, new Vector3(boxHoldRadiusXZ * 2f, 1.2f, boxHoldRadiusXZ * 2f));
        }
    }
}
