using UnityEngine;

namespace PolyAndOlly.Audio
{
    /// <summary>
    /// Repositions a 3D looping AudioSource proxy every frame relative to whichever split-screen player (Poly or Olly)
    /// is closer to the true world sound anchor, fixing single-AudioListener attenuation in 2-player split-screen.
    /// </summary>
    public class SplitScreen3DAudioRelay : MonoBehaviour
    {
        [SerializeField] private Transform anchorTransform;
        [SerializeField] private bool useFixedWorldPosition = false;
        [SerializeField] private Vector3 fixedWorldPosition;

        public void Configure(Transform anchor)
        {
            anchorTransform = anchor;
            useFixedWorldPosition = false;
        }

        public void ConfigureFixedPosition(Vector3 worldPos)
        {
            useFixedWorldPosition = true;
            fixedWorldPosition = worldPos;
        }

        private void Awake()
        {
            if (anchorTransform == null && !useFixedWorldPosition)
            {
                useFixedWorldPosition = true;
                fixedWorldPosition = transform.position;
            }
        }

        private void LateUpdate()
        {
            if (AudioManager.Instance == null) return;
            Vector3 realPos = useFixedWorldPosition
                ? fixedWorldPosition
                : (anchorTransform != null ? anchorTransform.position : transform.position);
            transform.position = AudioManager.Instance.RemapToSplitScreenListener(realPos);
        }
    }
}
