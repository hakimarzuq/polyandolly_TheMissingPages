using UnityEngine;

namespace Chapter5.Cannon
{
    /// <summary>
    /// Pelatuk besar di bagian atas moncong Meriam Bulan.
    /// Player 2 menggunakan Double Jump untuk melompat ke atas meriam
    /// dan menginjak pelatuk ini untuk melepaskan tembakan roket!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CannonFirePlungerTrigger : MonoBehaviour
    {
        [SerializeField] private GiantMoonCannon cannon;
        [SerializeField] private Transform plungerButtonCap;
        [SerializeField] private Renderer plungerRenderer;
        [SerializeField] private Color normalColor = Color.red;
        [SerializeField] private Color pressedColor = Color.yellow;

        private void Awake()
        {
            if (cannon == null) cannon = GetComponentInParent<GiantMoonCannon>();
            if (plungerRenderer != null) plungerRenderer.material.color = normalColor;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                if (plungerButtonCap != null) plungerButtonCap.localPosition -= Vector3.up * 0.15f;
                if (plungerRenderer != null) plungerRenderer.material.color = pressedColor;

                if (cannon != null && cannon.IsReadyToFire)
                {
                    cannon.TriggerFire();
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                if (plungerButtonCap != null) plungerButtonCap.localPosition += Vector3.up * 0.15f;
                if (plungerRenderer != null) plungerRenderer.material.color = normalColor;
            }
        }
    }
}
