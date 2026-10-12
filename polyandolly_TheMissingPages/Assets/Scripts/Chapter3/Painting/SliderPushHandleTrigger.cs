using UnityEngine;

namespace Chapter3.Painting
{
    /// <summary>
    /// Trigger deteksi dorongan pemain pada pegangan slider.
    /// </summary>
    public class SliderPushHandleTrigger : MonoBehaviour
    {
        [SerializeField] private CoopVolumeSlider volumeSlider;

        private void Awake()
        {
            if (volumeSlider == null) volumeSlider = GetComponentInParent<CoopVolumeSlider>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                int detectedPNum = other.name.Contains("2") ? 2 : 1;
                if (volumeSlider != null)
                {
                    volumeSlider.SetPlayerPushing(detectedPNum, true);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                int detectedPNum = other.name.Contains("2") ? 2 : 1;
                if (volumeSlider != null)
                {
                    volumeSlider.SetPlayerPushing(detectedPNum, false);
                }
            }
        }
    }
}
