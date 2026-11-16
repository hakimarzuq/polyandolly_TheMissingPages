using System;
using UnityEngine;
using TMPro;
using Chapter3.NetFolding;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Objek jaring-jaring individu yang berada di atas platform.
    /// Memiliki penanda visual bentuk (3D label) dan berintegrasi dengan InteractableUI & NetBuildMinigame.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class NetBuildItem : MonoBehaviour
    {
        [Header("Shape Definition")]
        [SerializeField] private NetBuildShape shape = NetBuildShape.Balok;
        [SerializeField] private GeometricNet geometricNet;
        [SerializeField] private Transform solidSpawnAnchor;
        [SerializeField] private GameObject solidPrefab;

        [Header("Runtime State")]
        [SerializeField] private bool isCompleted = false;

        public NetBuildShape Shape => shape;
        public GeometricNet Net => geometricNet;
        public bool IsCompleted => isCompleted;
        public Transform SolidSpawnAnchor => solidSpawnAnchor != null ? solidSpawnAnchor : transform;

        public event Action<NetBuildItem> OnFoldCompleted;

        private InteractableUI _interactUI;

        private void Awake()
        {
            if (geometricNet == null) geometricNet = GetComponent<GeometricNet>();
            if (geometricNet != null)
            {
                geometricNet.OnNetFullyFolded.AddListener(HandleNetFullyFolded);
            }

            RemoveLabelVisual();
        }

        public void Initialize(NetBuildShape shapeType, GameObject solidTemplate = null)
        {
            this.shape = shapeType;
            if (solidTemplate != null) this.solidPrefab = solidTemplate;

            if (geometricNet != null)
            {
                geometricNet.SetShapeType(NetBuildHelper.ToNetShapeType(shapeType));
            }

            RemoveLabelVisual();
        }

        private void RemoveLabelVisual()
        {
            // Sesuai revisi: tidak perlu diberi teks UI judul melayang di atas jaring
            Transform labelTr = transform.Find("Shape_Label");
            if (labelTr != null)
            {
                labelTr.gameObject.SetActive(false);
                Destroy(labelTr.gameObject);
            }
        }

        public void AttachInteractUI(float maxDistance = 3.5f)
        {
            _interactUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, "Rangkai", maxDistance);
            if (_interactUI != null)
            {
                _interactUI.TargetPlayer = PromptTargetPlayer.Anyone;
                _interactUI.PromptOffset = new Vector3(0f, 0.65f, 0f);
                _interactUI.enabled = !isCompleted;
            }
        }

        public void SetInteractEnabled(bool enabled)
        {
            if (_interactUI != null)
            {
                _interactUI.enabled = enabled && !isCompleted;
            }
        }

        private void HandleNetFullyFolded()
        {
            if (isCompleted) return;
            isCompleted = true;

            if (_interactUI != null) _interactUI.enabled = false;

            OnFoldCompleted?.Invoke(this);
        }

        /// <summary>
        /// Menghasilkan instance solid 3D dari jaring yang selesai dilipat untuk diterbangkan ke struktur.
        /// </summary>
        public GameObject DetachSolidInstance()
        {
            Vector3 spawnPos = SolidSpawnAnchor.position;
            Quaternion spawnRot = SolidSpawnAnchor.rotation;

            GameObject solidInstance = null;

            if (geometricNet != null && geometricNet.Solid3DVisual != null)
            {
                // Instantiate dari solid visual yang sudah ada
                solidInstance = Instantiate(geometricNet.Solid3DVisual, spawnPos, spawnRot);
                solidInstance.SetActive(true);
            }
            else if (solidPrefab != null)
            {
                solidInstance = Instantiate(solidPrefab, spawnPos, spawnRot);
                solidInstance.SetActive(true);
            }
            else
            {
                // Fallback primitive
                solidInstance = CreateFallbackPrimitive(shape, spawnPos, spawnRot);
            }

            // Sembunyikan jaring asal di platform
            gameObject.SetActive(false);

            return solidInstance;
        }

        private static GameObject CreateFallbackPrimitive(NetBuildShape shape, Vector3 pos, Quaternion rot)
        {
            GameObject go;
            switch (shape)
            {
                case NetBuildShape.Balok:
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "Solid_Balok";
                    go.transform.localScale = new Vector3(2f, 1f, 1.5f);
                    break;
                case NetBuildShape.Tabung:
                    go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "Solid_Tabung";
                    go.transform.localScale = new Vector3(1.2f, 2f, 1.2f);
                    break;
                case NetBuildShape.Kerucut:
                    go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // Fallback jika tidak ada mesh kerucut
                    go.name = "Solid_Kerucut";
                    go.transform.localScale = new Vector3(1.2f, 1.5f, 1.2f);
                    break;
                case NetBuildShape.Prisma:
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "Solid_Prisma";
                    go.transform.localScale = new Vector3(2f, 1.2f, 2f);
                    break;
                default:
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    break;
            }
            go.transform.position = pos;
            go.transform.rotation = rot;
            return go;
        }
    }
}
