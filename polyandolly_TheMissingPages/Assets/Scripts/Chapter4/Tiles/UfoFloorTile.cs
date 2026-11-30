using System;
using System.Collections;
using UnityEngine;
using Chapter1.Common;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using TMPro;

namespace Chapter4.Tiles
{
    /// <summary>
    /// Ubin lantai hasil cetak mesin 3D printer di dalam UFO.
    /// Memiliki tipe bentuk geometri dan nilai luas.
    /// Dapat diangkat menggunakan Telekinesis dan dipasang ke UfoFloorSocket.
    /// Menampilkan UI Ambil mengambang yang fleksibel (Gamepad [RB] vs Keyboard [F]).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class UfoFloorTile : MonoBehaviour
    {
        [Header("Tile Properties")]
        [SerializeField] private GeometryShapeType shapeType = GeometryShapeType.Square;
        [SerializeField] private float areaValue = 16f;

        [Header("Visual & Physics")]
        [SerializeField] private Rigidbody rb;
        [SerializeField] private float snapDuration = 0.35f;
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.85f, 0f);

        private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private Transform _ollyTransform;
        private OllyController _ollyController;
        private Color _baseEmission = new Color(0.05f, 0.4f, 0.6f);
        private Color _highlightEmission = new Color(0.2f, 1.0f, 1.2f) * 2.2f;
        private bool _inRange = false;

        private GameObject _pickupPromptObj;
        private TextMeshPro _pickupPromptTmp;

        public GeometryShapeType ShapeType => shapeType;
        public float AreaValue => areaValue;
        public bool IsSnapped { get; private set; }
        public bool IsHeldByTelekinesis { get; private set; }
        public bool IsInTelekinesisRange => _inRange;
        public bool IsPickupPromptVisible => _pickupPromptObj != null && _pickupPromptObj.activeSelf;
        public string PickupPromptText => _pickupPromptTmp != null ? _pickupPromptTmp.text : "";

        public event Action<UfoFloorTile> OnSnapped;

        private void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            _renderer = GetComponent<Renderer>();
            _propBlock = new MaterialPropertyBlock();
        }

        private void Start()
        {
            EnsurePickupPromptCreated();
        }

        private void EnsurePickupPromptCreated()
        {
            if (_pickupPromptObj != null) return;

            Transform existing = transform.Find("Prompt_Pickup");
            if (existing != null)
            {
                _pickupPromptObj = existing.gameObject;
                _pickupPromptTmp = _pickupPromptObj.GetComponent<TextMeshPro>();
                return;
            }

            _pickupPromptObj = new GameObject("Prompt_Pickup");
            _pickupPromptObj.transform.SetParent(transform, false);
            _pickupPromptObj.transform.localPosition = promptOffset;

            _pickupPromptTmp = _pickupPromptObj.AddComponent<TextMeshPro>();
            _pickupPromptTmp.fontSize = 3.6f;
            _pickupPromptTmp.alignment = TextAlignmentOptions.Center;
            _pickupPromptTmp.text = "<color=#38B6FF><b>[RB]</b></color> AMBIL";
            _pickupPromptTmp.rectTransform.sizeDelta = new Vector2(4f, 1.5f);

            _pickupPromptObj.SetActive(false);
        }

        private void Update()
        {
            if (IsSnapped)
            {
                if (_pickupPromptObj != null && _pickupPromptObj.activeSelf)
                {
                    _pickupPromptObj.SetActive(false);
                }
                return;
            }

            EnsurePickupPromptCreated();

            // Cari Olly terdekat dari RuntimeEntityRegistry (zero-alloc)
            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            OllyController closestOlly = null;
            float minDistSqr = float.MaxValue;
            Vector3 pos = transform.position;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] is OllyController o && o != null)
                {
                    float dSqr = (pos - o.transform.position).sqrMagnitude;
                    if (dSqr < minDistSqr)
                    {
                        minDistSqr = dSqr;
                        closestOlly = o;
                    }
                }
            }
            if (closestOlly == null)
            {
                closestOlly = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
                if (closestOlly != null) minDistSqr = (pos - closestOlly.transform.position).sqrMagnitude;
            }
            _ollyController = closestOlly;
            _ollyTransform = closestOlly != null ? closestOlly.transform : null;
            _inRange = minDistSqr <= 36.0f;

            var ollyTk = (_ollyController != null) ? (_ollyController.TelekinesisModule ?? _ollyController.GetComponent<OllyTelekinesis>()) : null;
            bool ollyIsHolding = (ollyTk != null && ollyTk.IsHoldingObject);

            // Kondisi tampilkan UI Ambil: ubin belum dipegang, belum terpasang, Olly dalam range, dan Olly tidak sedang membawa objek lain
            bool shouldShowPrompt = _inRange && !IsHeldByTelekinesis && !ollyIsHolding;

            if (shouldShowPrompt)
            {
                if (_pickupPromptObj != null && !_pickupPromptObj.activeSelf)
                {
                    _pickupPromptObj.SetActive(true);
                }

                Camera cam = ResolveOllyCamera();
                if (cam != null && _pickupPromptObj != null)
                {
                    _pickupPromptObj.transform.rotation = cam.transform.rotation;
                }

                bool isGamepad = PlayerActionMapping.IsPlayerUsingGamepad(_ollyController);
                string keyBadge = isGamepad ? "<color=#38B6FF><b>[RB]</b></color>" : "<color=#FFCC00><b>[F]</b></color>";
                if (_pickupPromptTmp != null)
                {
                    _pickupPromptTmp.text = $"{keyBadge} AMBIL";
                }
            }
            else
            {
                if (_pickupPromptObj != null && _pickupPromptObj.activeSelf)
                {
                    _pickupPromptObj.SetActive(false);
                }
            }

            // Visual pulsing emission
            if (_renderer != null)
            {
                _renderer.GetPropertyBlock(_propBlock);

                if (IsHeldByTelekinesis)
                {
                    _propBlock.SetColor("_EmissionColor", _highlightEmission);
                }
                else if (_inRange)
                {
                    float pulse = (Mathf.Sin(Time.time * 4.5f) + 1f) * 0.5f;
                    Color curColor = Color.Lerp(_baseEmission, _highlightEmission, pulse);
                    _propBlock.SetColor("_EmissionColor", curColor);
                }
                else
                {
                    _propBlock.SetColor("_EmissionColor", _baseEmission);
                }

                _renderer.SetPropertyBlock(_propBlock);
            }
        }

        private Camera ResolveOllyCamera()
        {
            if (_ollyController != null)
            {
                Camera activeCam = _ollyController.GetActiveCamera();
                if (activeCam != null && activeCam.isActiveAndEnabled) return activeCam;
            }

            GameObject ollyCamObj = GameObject.Find("Olly Camera");
            if (ollyCamObj != null)
            {
                var foundCam = ollyCamObj.GetComponent<Camera>();
                if (foundCam != null && foundCam.isActiveAndEnabled) return foundCam;
            }

            return Camera.main;
        }

        public void Initialize(GeometryShapeType type, float area)
        {
            shapeType = type;
            areaValue = area;
        }

        public void OnTelekinesisGrab()
        {
            if (IsSnapped) return;
            IsHeldByTelekinesis = true;
            transform.SetParent(null, true);

            if (_pickupPromptObj != null)
            {
                _pickupPromptObj.SetActive(false);
            }

            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.linearVelocity = Vector3.zero;
            }
        }

        public void OnTelekinesisRelease()
        {
            if (IsSnapped) return;
            IsHeldByTelekinesis = false;

            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }
        }

        public void SnapToSocket(Transform targetSocket, Action onComplete = null)
        {
            if (IsSnapped) return;
            IsSnapped = true;
            IsHeldByTelekinesis = false;

            if (_pickupPromptObj != null)
            {
                _pickupPromptObj.SetActive(false);
            }

            if (rb == null) rb = GetComponent<Rigidbody>();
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
            Vector3 targetPos = targetSocket != null ? targetSocket.position : transform.position;
            Quaternion targetRot = targetSocket != null ? targetSocket.rotation : transform.rotation;

            float elapsed = 0f;
            while (elapsed < snapDuration)
            {
                float dt = Time.deltaTime > 0f ? Time.deltaTime : 0.05f;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / snapDuration);
                t = t * t * (3f - 2f * t); // Smoothstep

                transform.position = Vector3.Lerp(startPos, targetPos, t);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            transform.position = targetPos;
            transform.rotation = targetRot;
            if (targetSocket != null) transform.SetParent(targetSocket, true);

            OnSnapped?.Invoke(this);
            onComplete?.Invoke();
        }
    }
}
