using System;
using System.Collections;
using UnityEngine;

namespace Chapter1.CliffClimbing
{
    /// <summary>
    /// Balok penyusun tanjakan tebing (Kotak / Segitiga).
    /// Dapat diangkat via telekinesis dan disnap ke RampSocket di depan tebing.
    /// Mendukung pelepasan kembali (Unsnap) jika pemain ingin mengambil kembali balok.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BuildableBlock : MonoBehaviour
    {
        [Header("Block Configuration")]
        [Tooltip("Jenis balok (Cube atau Triangle).")]
        [SerializeField] private BuildableBlockType blockType;

        [Header("Components")]
        [SerializeField] private Rigidbody rb;

        [Header("Snap Animation")]
        [SerializeField] private float snapDuration = 0.25f;

        public BuildableBlockType BlockType => blockType;
        public bool IsSnapped { get; private set; }
        public bool IsHeldByTelekinesis { get; private set; }
        public RampSocket CurrentSocket { get; private set; }

        public event Action<BuildableBlock> OnSnapped;
        public event Action<BuildableBlock> OnUnsnapped;

        private Camera[] _camBuffer;

        private void Awake()
        {
            useGUILayout = false;
            if (rb == null)
            {
                rb = GetComponent<Rigidbody>();
            }
        }

        public void OnTelekinesisGrab()
        {
            if (IsSnapped)
            {
                Unsnap();
            }

            IsHeldByTelekinesis = true;
            transform.SetParent(null, true);

            if (rb != null)
            {
                rb.useGravity = false;
            }
        }

        public void OnTelekinesisRelease()
        {
            IsHeldByTelekinesis = false;

            if (rb != null && !IsSnapped)
            {
                rb.useGravity = true;
                rb.isKinematic = false;
            }
        }

        /// <summary>
        /// Melepaskan balok dari slot tanjakan jika pemain ingin mengambilnya kembali.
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

        public void SnapToSocket(Transform targetSocket, Action onComplete = null)
        {
            if (IsSnapped) return;

            IsSnapped = true;
            IsHeldByTelekinesis = false;
            CurrentSocket = targetSocket.GetComponent<RampSocket>() ?? targetSocket.GetComponentInParent<RampSocket>();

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
                t = t * t * (3f - 2f * t);

                transform.position = Vector3.Lerp(startPos, targetPos, t);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            transform.position = targetPos;
            transform.rotation = targetRot;
            transform.SetParent(targetSocket, true);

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
            if (distSqr > 30.25f) return;

            Vector3 worldPos = transform.position + Vector3.up * 1.0f;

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
                _sharedPromptTextStyle.normal.textColor = new Color(0.3f, 0.95f, 1f);
            }
        }

        #endregion
    }
}
