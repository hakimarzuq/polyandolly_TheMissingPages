using System;
using UnityEngine;
using Chapter1.Common;
using Chapter4.Tiles;
using Chapter4.Scanner;

namespace Chapter4.Sockets
{
    /// <summary>
    /// Soket lubang lantai UFO.
    /// Menerima UfoFloorTile hasil cetakan yang sesuai dengan bentuk geometrinya.
    /// Saat terpasang, lubang ditutup menjadi lantai padat yang aman dilalui
    /// dan memicu peningkatan level laser tengah.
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

        [Header("Audio & Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapSuccessSound;
        [SerializeField] private ParticleSystem snapParticles;

        public GeometryShapeType RequiredShape => requiredShape;
        public bool IsPatched { get; private set; }

        public event Action<UfoFloorSocket> OnHolePatched;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (snapTargetPoint == null) snapTargetPoint = transform;
            if (dimensionDisplay == null) dimensionDisplay = GetComponent<UfoHoleDimensionDisplay>();

            if (solidFloorMesh != null) solidFloorMesh.SetActive(false);
            if (voidHoleVisual != null) voidHoleVisual.SetActive(true);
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
            if (IsPatched || other == null) return;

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

            // Lepaskan genggaman telekinesis Olly secara bersih jika sedang dipegang
            var tileRb = tile.GetComponent<Rigidbody>();
            if (tileRb != null)
            {
                PolyAndOlly.Player.OllyTelekinesis.Instance?.NotifyObjectSnapped(tileRb);
            }
            tile.OnTelekinesisRelease();

            tile.SnapToSocket(snapTargetPoint, () =>
            {
                if (solidFloorMesh != null) solidFloorMesh.SetActive(true);
                if (voidHoleVisual != null) voidHoleVisual.SetActive(false);
                if (dimensionDisplay != null) dimensionDisplay.SetHolePatched();

                if (snapParticles != null) snapParticles.Play();
                if (audioSource != null && snapSuccessSound != null)
                {
                    audioSource.PlayOneShot(snapSuccessSound);
                }

                Debug.Log($"[UfoFloorSocket] Lubang '{requiredShape}' BERHASIL DITAMBAL!");
                OnHolePatched?.Invoke(this);
            });
        }
    }
}
