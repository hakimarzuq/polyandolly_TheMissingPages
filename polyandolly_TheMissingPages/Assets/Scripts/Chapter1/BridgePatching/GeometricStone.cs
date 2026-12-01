using System;
using System.Collections;
using UnityEngine;
using Chapter1.Common;

namespace Chapter1.BridgePatching
{
    /// <summary>
    /// Komponen batu bangun datar (Geometri) yang dapat diangkat melalui telekinesis
    /// dan ditambal/disnap ke lubang jembatan yang cocok.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class GeometricStone : MonoBehaviour
    {
        [Header("Shape Definition")]
        [Tooltip("Jenis bangun datar dari batu ini.")]
        [SerializeField] private GeometryShapeType shapeType;

        [Header("Physics & Components")]
        [SerializeField] private Rigidbody rb;
        [SerializeField] private Collider stoneCollider;

        [Header("Snap Animation")]
        [Tooltip("Durasi animasi lerp saat menempel ke lubang jembatan.")]
        [SerializeField] private float snapDuration = 0.25f;

        public GeometryShapeType ShapeType => shapeType;
        public bool IsSnapped { get; private set; }
        public bool IsHeldByTelekinesis { get; private set; }
        public BridgeSocket CurrentSocket { get; private set; }

        public event Action<GeometricStone> OnSnapped;
        public event Action<GeometricStone> OnUnsnapped;
        public event Action<GeometricStone> OnRespawnedToInitialPlace;

        // Cached Initial State (Tempat Semula)
        private Transform _initialParent;
        private Vector3 _initialLocalPosition;
        private Quaternion _initialLocalRotation;
        private Vector3 _initialLocalScale;
        private Vector3 _initialWorldPosition;
        private Quaternion _initialWorldRotation;
        private Vector3 _initialWorldScale;
        private bool _initialIsKinematic;
        private bool _initialUseGravity;
        private bool _initialStateCached;

        public Transform InitialParent => _initialParent;
        public Vector3 InitialLocalPosition => _initialLocalPosition;
        public Vector3 InitialLocalScale => _initialLocalScale;
        public Vector3 InitialWorldPosition => _initialWorldPosition;
        public Vector3 InitialWorldScale => _initialWorldScale;

        /// <summary>
        /// Mengecek apakah batu saat ini sedang berada di tempat semula (misal saat beristirahat di atas RisingStone).
        /// </summary>
        public bool IsAtInitialPlace
        {
            get
            {
                if (IsSnapped) return false;
                if (IsHeldByTelekinesis) return false;
                if (_initialParent != null)
                {
                    return transform.parent == _initialParent &&
                           Vector3.Distance(transform.localPosition, _initialLocalPosition) < 0.05f;
                }
                return Vector3.Distance(transform.position, _initialWorldPosition) < 0.05f;
            }
        }

        private Camera[] _camBuffer;

        private void Awake()
        {
            useGUILayout = false;
            if (rb == null)
            {
                rb = GetComponent<Rigidbody>();
            }

            if (stoneCollider == null)
            {
                stoneCollider = GetComponent<Collider>();
            }

            CacheInitialStateIfNeeded();
        }

        /// <summary>
        /// Menyimpan titik awal batu jika belum tersimpan.
        /// </summary>
        public void CacheInitialStateIfNeeded(bool force = false)
        {
            if (_initialStateCached && !force) return;

            if (rb == null) rb = GetComponent<Rigidbody>();
            if (stoneCollider == null) stoneCollider = GetComponent<Collider>();

            _initialParent = transform.parent;
            _initialLocalPosition = transform.localPosition;
            _initialLocalRotation = transform.localRotation;
            _initialLocalScale = transform.localScale;
            _initialWorldPosition = transform.position;
            _initialWorldRotation = transform.rotation;
            _initialWorldScale = transform.lossyScale;

            // Normalisasi jika skala awal tersimpan cacat / pipih (misal Y < 0.05 pada Shape_Square)
            if (_initialParent != null && _initialLocalScale.y < 0.05f)
            {
                _initialLocalScale = new Vector3(0.53125f, 0.625f, 0.53125f);
                transform.localScale = _initialLocalScale;
                _initialWorldScale = transform.lossyScale;
            }

            _initialIsKinematic = (rb != null) ? rb.isKinematic : true;
            _initialUseGravity = (rb != null) ? rb.useGravity : false;

            // Jika batu memiliki parent (seperti RisingStone di Chapter 1), default resting state selalu kinematic
            if (_initialParent != null)
            {
                _initialIsKinematic = true;
                _initialUseGravity = false;
            }

            _initialStateCached = true;
        }

        private void Update()
        {
            // Safety Net: Jika batu terjatuh ke jurang tak terbatas di bawah map, kembalikan ke tempat semula
            if (!IsSnapped && !IsAtInitialPlace && transform.position.y < -15f)
            {
                RespawnToInitialPlace();
            }
        }

        /// <summary>
        /// Mengembalikan batu geometri ke posisi dan parent awalnya (tempat semula di atas RisingStone).
        /// Dipanggil saat batu jatuh ke air sungai atau saat pemain yang membawanya mati.
        /// </summary>
        public void RespawnToInitialPlace()
        {
            if (IsSnapped) return;

            if (rb == null) rb = GetComponent<Rigidbody>();
            if (stoneCollider == null) stoneCollider = GetComponent<Collider>();

            // 1. Lepaskan dari telekinesis terlebih dahulu jika sedang dipegang
            var ollyTele = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            if (ollyTele != null && ollyTele.HeldRigidbody == rb)
            {
                ollyTele.ReleaseObject();
            }
            if (IsHeldByTelekinesis)
            {
                OnTelekinesisRelease();
            }

            // 2. Sembunyikan UI overlay jika aktif
            if (GeometricShapeInspectorUI.Instance != null)
            {
                GeometricShapeInspectorUI.Instance.Hide();
            }

            StopAllCoroutines();

            // 3. Kembalikan ke parent dan posisi semula
            if (_initialParent != null)
            {
                transform.SetParent(_initialParent, false);
                transform.localPosition = _initialLocalPosition;
                transform.localRotation = _initialLocalRotation;
                transform.localScale = _initialLocalScale;
            }
            else
            {
                transform.SetParent(null, true);
                transform.position = _initialWorldPosition;
                transform.rotation = _initialWorldRotation;
                transform.localScale = _initialLocalScale;
            }

            // 4. Reset physics Rigidbody ke status awal
            if (rb != null)
            {
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
#else
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
#endif
                rb.isKinematic = _initialIsKinematic;
                rb.useGravity = _initialUseGravity;
            }

            Physics.SyncTransforms();

            Debug.Log($"<color=cyan>[GeometricStone]</color> Batu '{gameObject.name}' ({shapeType}) di-respawn kembali ke tempat semula.");
            OnRespawnedToInitialPlace?.Invoke(this);
        }

        /// <summary>
        /// Dipanggil oleh script telekinesis ketika pemain mulai mengangkat batu ini.
        /// </summary>
        public void OnTelekinesisGrab()
        {
            if (IsSnapped)
            {
                Unsnap();
            }

            IsHeldByTelekinesis = true;

            // Lepaskan dari parent (misal batu sungai atau socket jembatan) agar bergerak bebas
            transform.SetParent(null, true);
            if (_initialWorldScale != Vector3.zero)
            {
                transform.localScale = _initialWorldScale;
            }

            if (rb != null)
            {
                rb.useGravity = false;
            }

            // Tampilkan Full-Screen Educational Overlay Geometri
            GeometricShapeInspectorUI ui = GeometricShapeInspectorUI.Instance ?? GeometricShapeInspectorUI.EnsureInstanceExists();
            if (ui != null)
            {
                ui.Show(shapeType);
            }
        }

        /// <summary>
        /// Dipanggil oleh script telekinesis ketika pemain melepaskan batu ini.
        /// </summary>
        public void OnTelekinesisRelease()
        {
            IsHeldByTelekinesis = false;

            if (rb != null && !IsSnapped)
            {
                rb.useGravity = true;
                rb.isKinematic = false;
            }

            if (GeometricShapeInspectorUI.Instance != null)
            {
                GeometricShapeInspectorUI.Instance.Hide();
            }
        }

        private void OnDisable()
        {
            if (IsHeldByTelekinesis)
            {
                IsHeldByTelekinesis = false;
                if (GeometricShapeInspectorUI.Instance != null)
                {
                    GeometricShapeInspectorUI.Instance.Hide();
                }
            }
        }

        /// <summary>
        /// Melepaskan batu dari lubang jembatan jika pemain ingin mengambilnya kembali.
        /// </summary>
        public void Unsnap()
        {
            if (!IsSnapped) return;

            IsSnapped = false;
            transform.SetParent(null, true);
            if (_initialWorldScale != Vector3.zero)
            {
                transform.localScale = _initialWorldScale;
            }

            if (CurrentSocket != null)
            {
                CurrentSocket.Unfill();
                CurrentSocket = null;
            }

            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }

            OnUnsnapped?.Invoke(this);
        }

        /// <summary>
        /// Mengunci batu ke dalam socket/lubang jembatan secara instan tanpa animasi (untuk pemulihan checkpoint).
        /// </summary>
        public void ForceSnapImmediate(Transform targetSocket)
        {
            if (IsSnapped) return;

            IsSnapped = true;
            IsHeldByTelekinesis = false;
            CurrentSocket = targetSocket.GetComponent<BridgeSocket>() ?? targetSocket.GetComponentInParent<BridgeSocket>();

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            transform.position = targetSocket.position;
            transform.rotation = targetSocket.rotation;
            transform.SetParent(targetSocket, true);
            if (_initialWorldScale != Vector3.zero)
            {
                transform.localScale = _initialWorldScale;
            }

            OnSnapped?.Invoke(this);
        }

        /// <summary>
        /// Mengunci batu ke dalam socket/lubang jembatan secara permanen.
        /// </summary>
        public void SnapToSocket(Transform targetSocket, Action onComplete = null)
        {
            if (IsSnapped) return;

            IsSnapped = true;
            IsHeldByTelekinesis = false;
            CurrentSocket = targetSocket.GetComponent<BridgeSocket>() ?? targetSocket.GetComponentInParent<BridgeSocket>();

            // Nonaktifkan physics dinamis
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            StartCoroutine(SnapRoutine(targetSocket, onComplete));
        }

        private IEnumerator SnapRoutine(Transform targetSocket, Action onComplete)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            Vector3 targetPos = targetSocket.position;
            Quaternion targetRot = targetSocket.rotation;

            float elapsed = 0f;
            while (elapsed < snapDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / snapDuration);
                
                // Smooth step curve
                t = t * t * (3f - 2f * t);

                transform.position = Vector3.Lerp(startPos, targetPos, t);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            transform.position = targetPos;
            transform.rotation = targetRot;
            transform.SetParent(targetSocket, true);
            if (_initialWorldScale != Vector3.zero)
            {
                transform.localScale = _initialWorldScale;
            }

            if (GeometricShapeInspectorUI.Instance != null)
            {
                GeometricShapeInspectorUI.Instance.Hide();
            }

            OnSnapped?.Invoke(this);
            onComplete?.Invoke();
        }

        #region Floating Prompt UI

        private static GUIStyle _sharedPromptBoxStyle;
        private static GUIStyle _sharedPromptTextStyle;

        private void OnGUI()
        {
            if (GetComponent<PolyAndOlly.UI.InteractableUI>() != null) return;
            if (IsHeldByTelekinesis) return;

            var tele = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            if (tele == null || tele.IsHoldingObject) return;

            float distSqr = (tele.transform.position - transform.position).sqrMagnitude;
            if (distSqr > 25.0f) return;

            Vector3 worldPos = transform.position + Vector3.up * 0.7f;

            int camCount = PolyAndOlly.Core.RuntimeEntityRegistry.GetActiveCameras(ref _camBuffer);
            for (int i = 0; i < camCount; i++)
            {
                Camera cam = _camBuffer[i];
                if (cam == null || !cam.isActiveAndEnabled) continue;

                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                if (screenPos.z <= 0.1f) continue;

                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;

                InitStylesIfNeeded();

                float guiX = screenPos.x;
                float guiY = Screen.height - screenPos.y;

                float badgeWidth = 120f;
                float badgeHeight = 32f;
                Rect badgeRect = new Rect(guiX - badgeWidth * 0.5f, guiY - badgeHeight * 0.5f, badgeWidth, badgeHeight);

                GUI.Box(badgeRect, GUIContent.none, _sharedPromptBoxStyle);
                var olly = tele != null ? tele.GetComponent<PolyAndOlly.Player.BasePlayerController>() : null;
                string key = PolyAndOlly.Lobby.PlayerActionMapping.GetActionKeyName(PolyAndOlly.Lobby.ActionPromptType.TelekinesisGrab, olly);
                if (string.IsNullOrEmpty(key)) key = "RB";
                string text = IsSnapped ? $"🎮 <b>[{key}]</b> AMBIL" : $"🎮 <b>[{key}]</b> ANGKAT";
                GUI.Label(badgeRect, text, _sharedPromptTextStyle);
            }
        }

        private void InitStylesIfNeeded()
        {
            if (_sharedPromptBoxStyle == null)
            {
                _sharedPromptBoxStyle = new GUIStyle(GUI.skin.box);
                Texture2D bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.06f, 0.10f, 0.20f, 0.90f));
                bgTex.Apply();
                _sharedPromptBoxStyle.normal.background = bgTex;
            }

            if (_sharedPromptTextStyle == null)
            {
                _sharedPromptTextStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold
                };
                _sharedPromptTextStyle.normal.textColor = new Color(0.3f, 0.95f, 1f); // Sky Cyan
            }
        }

        #endregion
    }
}
