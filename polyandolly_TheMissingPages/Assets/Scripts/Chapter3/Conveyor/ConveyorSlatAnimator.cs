using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.Conveyor
{
    /// <summary>
    /// Menggerakkan lempengan/balok-balok lantai conveyor belt secara visual dan looping,
    /// memutar drum drive/roller mekanis, dan mensinkronisasikan animasi dengan status conveyor.
    /// </summary>
    public class ConveyorSlatAnimator : MonoBehaviour
    {
        [Header("Conveyor Integration")]
        [SerializeField] private FactoryConveyorAndPusher conveyorManager;
        [SerializeField] private bool syncWithManager = true;
        [SerializeField] private bool alwaysActive = true;

        [Header("Slat Movement Settings")]
        [SerializeField] private float speed = 4.5f;
        [SerializeField] private float startZ = -52.5f;
        [SerializeField] private float endZ = 51.5f;
        [SerializeField] private List<Transform> slats = new List<Transform>();

        [Header("Drive Rollers / Drums")]
        [SerializeField] private List<Transform> driveRollers = new List<Transform>();
        [SerializeField] private float rollerRadius = 0.45f;

        [Header("Belt Surface UV Scrolling")]
        [SerializeField] private Renderer beltSurfaceRenderer;
        [SerializeField] private Vector2 uvScrollAxis = new Vector2(0f, 1f);
        [SerializeField] private float uvScale = 0.15f;

        private Vector2 _currentUvOffset = Vector2.zero;

        public void SetSlats(List<Transform> slatList, float start, float end, float spd)
        {
            slats = slatList;
            startZ = start;
            endZ = end;
            speed = spd;
        }

        public void AddDriveRoller(Transform roller)
        {
            if (roller != null && !driveRollers.Contains(roller))
            {
                driveRollers.Add(roller);
            }
        }

        private void Awake()
        {
            if (conveyorManager == null)
            {
                conveyorManager = GetComponentInParent<FactoryConveyorAndPusher>();
            }

            // Auto-populate slats jika list kosong
            if (slats == null || slats.Count == 0)
            {
                slats = new List<Transform>();
                for (int i = 0; i < transform.childCount; i++)
                {
                    var child = transform.GetChild(i);
                    if (child.name.Contains("Slat"))
                    {
                        slats.Add(child);
                    }
                }
            }
        }

        private void Update()
        {
            float currentSpeed = speed;
            if (syncWithManager && conveyorManager != null)
            {
                currentSpeed = conveyorManager.ConveyorSpeed;
                if (!alwaysActive && !conveyorManager.IsConveyorActive)
                {
                    return;
                }
            }

            // 1. Looping Pergerakan Slat Modular
            float totalLength = endZ - startZ;
            if (totalLength > 0.1f && slats != null && slats.Count > 0)
            {
                float moveStep = currentSpeed * Time.deltaTime;

                for (int i = 0; i < slats.Count; i++)
                {
                    var slat = slats[i];
                    if (slat == null) continue;

                    Vector3 pos = slat.localPosition;
                    pos.z += moveStep;

                    // Looping saat melewati ujung Z
                    if (pos.z > endZ)
                    {
                        pos.z -= totalLength;
                    }

                    slat.localPosition = pos;
                }
            }

            // 2. Rotasi Berkelanjutan Drum / Roller Penggerak Mekanis
            if (driveRollers != null && driveRollers.Count > 0)
            {
                // Kecepatan sudut derajat/detik = (v / r) * Rad2Deg
                float rollerDeg = (currentSpeed / Mathf.Max(0.05f, rollerRadius)) * Mathf.Rad2Deg * Time.deltaTime;
                for (int i = 0; i < driveRollers.Count; i++)
                {
                    var roller = driveRollers[i];
                    if (roller != null)
                    {
                        roller.Rotate(Vector3.right, rollerDeg, Space.Self);
                    }
                }
            }

            // 3. Scrolling Offset UV Tekstur Lantai Conveyor
            if (beltSurfaceRenderer != null && beltSurfaceRenderer.material != null)
            {
                _currentUvOffset += uvScrollAxis * (currentSpeed * uvScale * Time.deltaTime);
                beltSurfaceRenderer.material.mainTextureOffset = _currentUvOffset;
            }
        }
    }
}
