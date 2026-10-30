using System;
using UnityEngine;
using Chapter1.Common;
using Chapter4.Tiles;
using Chapter4.Scanner;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using TMPro;

namespace Chapter4.Sockets
{
    /// <summary>
    /// Soket lubang lantai UFO.
    /// Mendukung transisi acak per putaran:
    /// - Dormant (Lantai padat utuh, collider soket mati, tidak ada lubang).
    /// - Active Hole (Lantai padat menghilang, lubang void terbuka, collider soket aktif).
    /// - Patched (Ditambal ubin cetakan geometri).
    /// Menampilkan UI Snap dinamis ([RB] / [F] PASANG) saat Olly membawa ubin yang cocok.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class UfoFloorSocket : MonoBehaviour
    {
        [Header("Socket Target Configuration")]
        [SerializeField] private GeometryShapeType requiredShape = GeometryShapeType.Square;
        [SerializeField] private Transform snapTargetPoint;
        [SerializeField] private GameObject voidHoleVisual;
        [SerializeField] private GameObject solidFloorMesh;
        [SerializeField] private UfoHoleDimensionDisplay dimensionDisplay;
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.1f, 0f);
        [SerializeField] private bool startDormant = false;

        [Header("Audio & Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapSuccessSound;
        [SerializeField] private ParticleSystem snapParticles;

        private GameObject _snapPromptObj;
        private TextMeshPro _snapPromptTmp;
        private Collider _socketCollider;

        public GeometryShapeType RequiredShape => requiredShape;
        public bool IsPatched { get; private set; }
        public bool IsActiveHole { get; private set; } = true;
        public bool IsSnapPromptVisible => _snapPromptObj != null && _snapPromptObj.activeSelf;
        public string SnapPromptText => _snapPromptTmp != null ? _snapPromptTmp.text : "";

        public event Action<UfoFloorSocket> OnHolePatched;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (snapTargetPoint == null) snapTargetPoint = transform;
            if (dimensionDisplay == null) dimensionDisplay = GetComponent<UfoHoleDimensionDisplay>();
            _socketCollider = GetComponent<Collider>();

            if (startDormant)
            {
                SetSocketDormant();
            }
            else
            {
                IsActiveHole = true;
                if (solidFloorMesh != null) solidFloorMesh.SetActive(false);
                if (voidHoleVisual != null) voidHoleVisual.SetActive(true);
                if (_socketCollider != null) _socketCollider.enabled = true;
            }
        }

        private void Start()
        {
            EnsureSnapPromptCreated();
        }

        public void SetSocketDormant()
        {
            IsActiveHole = false;
            if (solidFloorMesh != null) solidFloorMesh.SetActive(true);
            if (voidHoleVisual != null) voidHoleVisual.SetActive(false);
            if (_socketCollider == null) _socketCollider = GetComponent<Collider>();
            if (_socketCollider != null) _socketCollider.enabled = false;
            if (_snapPromptObj != null) _snapPromptObj.SetActive(false);
            if (dimensionDisplay != null) dimensionDisplay.SetHologramVisible(false);
        }

        public void OpenAsActiveHole()
        {
            if (IsPatched) return;
            IsActiveHole = true;
            if (solidFloorMesh != null) solidFloorMesh.SetActive(false);
            if (voidHoleVisual != null) voidHoleVisual.SetActive(true);
            if (_socketCollider == null) _socketCollider = GetComponent<Collider>();
            if (_socketCollider != null) _socketCollider.enabled = true;
            Debug.Log($"[UfoFloorSocket] Lubang '{requiredShape}' terbuka aktif!");
        }

        public void ResetSocket()
        {
            IsPatched = false;
            IsActiveHole = false;
            if (dimensionDisplay != null) dimensionDisplay.ResetHole();

            // Bersihkan jika ada ubin yang tertempel
            if (snapTargetPoint != null)
            {
                var existingTile = snapTargetPoint.GetComponentInChildren<UfoFloorTile>();
                if (existingTile != null)
                {
                    if (Application.isPlaying)
                        Destroy(existingTile.gameObject);
                    else
                        DestroyImmediate(existingTile.gameObject);
                }
            }

            SetSocketDormant();
        }

        /// <summary>
        /// Menyelesaikan penambalan soket lubang secara instan untuk Developer Mode / Cheats.
        /// </summary>
        public void DevInstantPatch()
        {
            if (IsPatched) return;
            IsPatched = true;
            IsActiveHole = false;

            if (_snapPromptObj != null)
            {
                _snapPromptObj.SetActive(false);
            }

            if (solidFloorMesh != null) solidFloorMesh.SetActive(true);
            if (voidHoleVisual != null) voidHoleVisual.SetActive(false);
            if (_socketCollider == null) _socketCollider = GetComponent<Collider>();
            if (_socketCollider != null) _socketCollider.enabled = false;
            if (dimensionDisplay != null) dimensionDisplay.SetHolePatched();
            if (snapParticles != null) snapParticles.Play();
        }

        private void EnsureSnapPromptCreated()
        {
            if (_snapPromptObj != null) return;

            Transform existing = transform.Find("Prompt_Snap");
            if (existing != null)
            {
                _snapPromptObj = existing.gameObject;
                _snapPromptTmp = _snapPromptObj.GetComponent<TextMeshPro>();
                return;
            }

            _snapPromptObj = new GameObject("Prompt_Snap");
            _snapPromptObj.transform.SetParent(transform, false);
            _snapPromptObj.transform.localPosition = promptOffset;

            _snapPromptTmp = _snapPromptObj.AddComponent<TextMeshPro>();
            _snapPromptTmp.fontSize = 3.8f;
            _snapPromptTmp.alignment = TextAlignmentOptions.Center;
            _snapPromptTmp.text = "<color=#38B6FF><b>[RB]</b></color> PASANG";
            _snapPromptTmp.rectTransform.sizeDelta = new Vector2(4.5f, 1.5f);

            _snapPromptObj.SetActive(false);
        }

        private void Update()
        {
            if (IsPatched || !IsActiveHole)
            {
                if (_snapPromptObj != null && _snapPromptObj.activeSelf)
                {
                    _snapPromptObj.SetActive(false);
                }
                return;
            }

            EnsureSnapPromptCreated();
            UpdateSnapPromptState();
        }

        private void UpdateSnapPromptState()
        {
            var ollys = UnityEngine.Object.FindObjectsByType<OllyController>(FindObjectsSortMode.None);
            OllyController closestOlly = null;
            OllyTelekinesis activeTk = null;
            float minDist = 999f;
            Vector3 pos = transform.position;

            foreach (var o in ollys)
            {
                if (o == null) continue;
                var tk = o.GetComponent<OllyTelekinesis>();
                if (tk != null && tk.IsHoldingObject)
                {
                    closestOlly = o;
                    activeTk = tk;
                    break;
                }
                float d = Vector3.Distance(pos, o.transform.position);
                if (d < minDist)
                {
                    minDist = d;
                    closestOlly = o;
                    activeTk = tk;
                }
            }

            var olly = closestOlly;
            var ollyTk = (activeTk != null) ? activeTk : ((olly != null) ? olly.GetComponent<OllyTelekinesis>() : OllyTelekinesis.Instance);

            bool canSnap = false;

            if (ollyTk != null && ollyTk.IsHoldingObject && ollyTk.HeldRigidbody != null)
            {
                var heldTile = ollyTk.HeldRigidbody.GetComponent<UfoFloorTile>() ?? ollyTk.HeldRigidbody.GetComponentInParent<UfoFloorTile>();
                if (heldTile != null && !heldTile.IsSnapped && heldTile.ShapeType == requiredShape)
                {
                    float distTile = Vector3.Distance(transform.position, ollyTk.HeldRigidbody.position);
                    float distOlly = (olly != null) ? Vector3.Distance(transform.position, olly.transform.position) : 999f;
                    if (distTile < 3.5f || distOlly < 3.5f)
                    {
                        canSnap = true;
                    }
                }
            }

            if (canSnap)
            {
                if (_snapPromptObj != null && !_snapPromptObj.activeSelf)
                {
                    _snapPromptObj.SetActive(true);
                }

                Camera cam = ResolveOllyCamera(olly);
                if (cam != null && _snapPromptObj != null)
                {
                    _snapPromptObj.transform.rotation = cam.transform.rotation;
                }

                bool isGamepad = PlayerActionMapping.IsPlayerUsingGamepad(olly);
                string keyBadge = isGamepad ? "<color=#38B6FF><b>[RB]</b></color>" : "<color=#FFCC00><b>[F]</b></color>";
                if (_snapPromptTmp != null)
                {
                    _snapPromptTmp.text = $"{keyBadge} PASANG";
                }
            }
            else
            {
                if (_snapPromptObj != null && _snapPromptObj.activeSelf)
                {
                    _snapPromptObj.SetActive(false);
                }
            }
        }

        private Camera ResolveOllyCamera(OllyController olly)
        {
            if (olly != null)
            {
                Camera activeCam = olly.GetActiveCamera();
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

        private void OnTriggerEnter(Collider other)
        {
            CheckAndSnapTile(other);
        }

        private void OnTriggerStay(Collider other)
        {
            CheckAndSnapTile(other);
        }

        private void CheckAndSnapTile(Collider other)
        {
            if (IsPatched || !IsActiveHole || other == null) return;

            var tile = other.GetComponent<UfoFloorTile>() ?? other.GetComponentInParent<UfoFloorTile>();
            if (tile != null && !tile.IsSnapped)
            {
                // Jangan auto-snap jika ubin masih digenggam Telekinesis Olly.
                // Snapping saat digenggam dikonfirmasi melalui OllyTelekinesis.TryConfirmNearbySocketSnap().
                if (tile.IsHeldByTelekinesis) return;

                if (tile.ShapeType == requiredShape)
                {
                    PatchHole(tile);
                }
                else
                {
                    Debug.Log($"[UfoFloorSocket] Ubin '{tile.ShapeType}' tidak cocok untuk soket '{requiredShape}'!");
                }
            }
        }

        public void PatchHole(UfoFloorTile tile)
        {
            if (IsPatched || tile == null) return;
            IsPatched = true;
            IsActiveHole = false;

            if (_snapPromptObj != null)
            {
                _snapPromptObj.SetActive(false);
            }

            // Lepaskan genggaman telekinesis Olly secara bersih jika sedang dipegang
            var tileRb = tile.GetComponent<Rigidbody>();
            if (tileRb != null)
            {
                PolyAndOlly.Player.OllyTelekinesis.Instance?.NotifyObjectSnapped(tileRb);
            }
            tile.OnTelekinesisRelease();

            // Beritahu manager dan subscriber bahwa lubang telah tertambal
            OnHolePatched?.Invoke(this);

            tile.SnapToSocket(snapTargetPoint, () =>
            {
                if (solidFloorMesh != null) solidFloorMesh.SetActive(true);
                if (voidHoleVisual != null) voidHoleVisual.SetActive(false);
                if (_socketCollider == null) _socketCollider = GetComponent<Collider>();
                if (_socketCollider != null) _socketCollider.enabled = false;
                if (dimensionDisplay != null) dimensionDisplay.SetHolePatched();

                if (snapParticles != null) snapParticles.Play();
                if (audioSource != null && snapSuccessSound != null)
                {
                    audioSource.PlayOneShot(snapSuccessSound);
                }

                Debug.Log($"[UfoFloorSocket] Lubang '{requiredShape}' BERHASIL DITAMBAL!");
            });
        }
    }
}
