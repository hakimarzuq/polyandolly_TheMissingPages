using UnityEngine;

namespace Chapter3.Environment
{
    /// <summary>
    /// Lightweight camera-hugging atmospheric dust & wind-streak rig exclusively for Chapter 3.
    /// Ensures lush sunlit sand motes & crisp horizontal wind ribbons always sweep past the player
    /// without wasting thousands of off-camera particles across the 1.5km canyon.
    /// </summary>
    public class Ch3CameraDustRig : MonoBehaviour
    {
        [SerializeField] private Ch3CanyonWindController windController;
        [SerializeField] private ParticleSystem goldenMotes;
        [SerializeField] private ParticleSystem windStreaks;
        [SerializeField] private float baseMotesRate = 28f;
        [SerializeField] private float baseStreaksRate = 14f;
        [SerializeField] private Vector3 cameraForwardOffset = new Vector3(0f, 1.5f, 12f);

        private Transform _followTarget;

        public void Configure(
            Ch3CanyonWindController ctrl,
            ParticleSystem motes,
            ParticleSystem streaks,
            float motesRate = 28f,
            float streaksRate = 14f)
        {
            windController = ctrl;
            goldenMotes = motes;
            windStreaks = streaks;
            baseMotesRate = motesRate;
            baseStreaksRate = streaksRate;
        }

        public float CurrentMotesRate => goldenMotes != null ? goldenMotes.emission.rateOverTimeMultiplier : 0f;
        public float CurrentStreaksRate => windStreaks != null ? windStreaks.emission.rateOverTimeMultiplier : 0f;

        private void LateUpdate()
        {
            if (_followTarget == null)
            {
                var mainCam = Camera.main;
                if (mainCam != null) _followTarget = mainCam.transform;
                else
                {
                    var polyCam = GameObject.Find("Poly Camera");
                    if (polyCam != null) _followTarget = polyCam.transform;
                }
            }
            if (_followTarget != null)
            {
                Vector3 fwd = _followTarget.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
                else fwd = Vector3.forward;
                transform.position = _followTarget.position + fwd * cameraForwardOffset.z + Vector3.up * cameraForwardOffset.y;
            }

            float rawWind = windController != null ? windController.CurrentWindStrength : 0.65f;
            if (!float.IsFinite(rawWind)) rawWind = 0.65f;
            float gust01 = Mathf.Clamp01((rawWind - 0.56f) / 0.68f);
            float rateMul = Mathf.Lerp(0.85f, 1.85f, gust01);

            if (goldenMotes != null)
            {
                var em = goldenMotes.emission;
                em.rateOverTimeMultiplier = baseMotesRate * rateMul;
            }
            if (windStreaks != null)
            {
                var em = windStreaks.emission;
                em.rateOverTimeMultiplier = baseStreaksRate * rateMul;
            }
        }
    }
}
