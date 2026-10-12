using UnityEngine;

namespace Chapter3.HouseAssembly
{
    /// <summary>
    /// Kepala Crane Magnet Elektromagnetik Raksasa ala Film Toy Story.
    /// Memiliki lampu status (Hijau = Magnet Aktif / Merah = Standby), kumparan tembaga, dan efek medan magnet.
    /// </summary>
    public class ToyStoryElectromagnet : MonoBehaviour
    {
        [Header("Magnet Visual Parts")]
        [SerializeField] private Renderer magnetIndicatorLight;
        [SerializeField] private GameObject magneticFieldEffect;
        [SerializeField] private Transform cableTransform;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip magnetActivateSound;
        [SerializeField] private AudioClip magnetDeactivateSound;

        [Header("Status")]
        [SerializeField] private bool isMagnetActive = false;

        public bool IsMagnetActive => isMagnetActive;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            SetMagnetActive(isMagnetActive);
        }

        public void SetMagnetActive(bool active)
        {
            isMagnetActive = active;

            if (magnetIndicatorLight != null)
            {
                magnetIndicatorLight.material.color = active ? Color.green : Color.red;
            }

            if (magneticFieldEffect != null)
            {
                magneticFieldEffect.SetActive(active);
            }

            if (audioSource != null)
            {
                AudioClip clip = active ? magnetActivateSound : magnetDeactivateSound;
                if (clip != null) audioSource.PlayOneShot(clip);
            }
        }
    }
}
