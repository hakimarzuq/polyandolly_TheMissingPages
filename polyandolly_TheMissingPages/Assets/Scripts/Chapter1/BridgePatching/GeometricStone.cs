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

        private void Awake()
        {
            if (rb == null)
            {
                rb = GetComponent<Rigidbody>();
            }

            if (stoneCollider == null)
            {
                stoneCollider = GetComponent<Collider>();
            }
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

            var tele = PolyAndOlly.Player.OllyTelekinesis.Instance ?? FindAnyObjectByType<PolyAndOlly.Player.OllyTelekinesis>();
            if (tele == null || tele.IsHoldingObject) return;

            float dist = Vector3.Distance(tele.transform.position, transform.position);
            if (dist > 5.0f) return;

            Vector3 worldPos = transform.position + Vector3.up * 0.7f;

            foreach (Camera cam in Camera.allCameras)
            {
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
