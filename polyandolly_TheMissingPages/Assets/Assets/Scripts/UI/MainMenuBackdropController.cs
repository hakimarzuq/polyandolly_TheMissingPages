using System.Collections.Generic;
using UnityEngine;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Animates the additive 3D Tearaway diorama backdrop (SC_MainMenu_Backdrop3D):
    /// gentle floating clouds, waving castle flags, subtle sun breathing, idle Poly & Olly,
    /// and soft storybook camera sway between Title Screen and Main Menu states.
    /// </summary>
    public class MainMenuBackdropController : MonoBehaviour
    {
        [Header("Diorama Animated Parts")]
        [SerializeField] private Transform sunTransform;
        [SerializeField] private List<Transform> cloudTransforms = new List<Transform>();
        [SerializeField] private List<Transform> flagTransforms = new List<Transform>();

        [Header("Character Display Idle")]
        [SerializeField] private Animator polyAnimator;
        [SerializeField] private Animator ollyAnimator;

        [Header("Storybook Sky & Lighting")]
        [SerializeField] private Material skyboxMaterial;
        [SerializeField] private Light directionalSunLight;
        [SerializeField] private Color ambientSkyColor = new Color(0.48f, 0.60f, 0.84f);
        [SerializeField] private Color ambientEquatorColor = new Color(0.90f, 0.76f, 0.62f);
        [SerializeField] private Color ambientGroundColor = new Color(0.28f, 0.31f, 0.42f);
        [SerializeField] private Color fogColor = new Color(0.84f, 0.85f, 0.92f);
        [SerializeField] private float fogDensity = 0.0012f;

        [Header("Storybook Camera Framing")]
        [SerializeField] private Camera backdropCamera;
        [SerializeField] private Vector3 titleCameraOffset = new Vector3(0.0f, 0.0f, 0.0f);
        [SerializeField] private Vector3 mainMenuCameraOffset = new Vector3(-0.35f, 0.08f, -0.35f);
        [SerializeField] private float swayAmplitudeX = 0.14f;
        [SerializeField] private float swayAmplitudeY = 0.07f;

        private Vector3 _baseCamPos;
        private Quaternion _baseCamRot;
        private Vector3 _sunBaseScale = Vector3.one;
        private Vector3[] _cloudBasePos;
        private Quaternion[] _flagBaseRot;
        private bool _isMainMenuActive;
        private float _modeBlend;

        private void Awake()
        {
            if (skyboxMaterial != null)
            {
                RenderSettings.skybox = skyboxMaterial;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = ambientSkyColor;
                RenderSettings.ambientEquatorColor = ambientEquatorColor;
                RenderSettings.ambientGroundColor = ambientGroundColor;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = fogDensity;
                if (directionalSunLight != null) RenderSettings.sun = directionalSunLight;
                DynamicGI.UpdateEnvironment();
            }
            if (backdropCamera == null)
            {
                backdropCamera = GetComponentInChildren<Camera>();
            }
            if (backdropCamera != null)
            {
                _baseCamPos = backdropCamera.transform.localPosition;
                _baseCamRot = backdropCamera.transform.localRotation;
            }
            if (sunTransform != null)
            {
                _sunBaseScale = sunTransform.localScale;
            }

            _cloudBasePos = new Vector3[cloudTransforms.Count];
            for (int i = 0; i < cloudTransforms.Count; i++)
            {
                if (cloudTransforms[i] != null)
                {
                    _cloudBasePos[i] = cloudTransforms[i].position;
                }
            }

            _flagBaseRot = new Quaternion[flagTransforms.Count];
            for (int i = 0; i < flagTransforms.Count; i++)
            {
                if (flagTransforms[i] != null)
                {
                    _flagBaseRot[i] = flagTransforms[i].localRotation;
                }
            }
        }

        private void Start()
        {
            StartIdlePlayback(polyAnimator, 0.0f);
            StartIdlePlayback(ollyAnimator, 0.37f);
        }

        public void SetMainMenuActive(bool active)
        {
            _isMainMenuActive = active;
        }

        private void Update()
        {
            float t = Time.unscaledTime;

            // Gentle floating clouds in world X/Y regardless of FBX axis conversion
            for (int i = 0; i < cloudTransforms.Count; i++)
            {
                Transform cld = cloudTransforms[i];
                if (cld == null) continue;
                float phase = i * 1.45f;
                float driftX = Mathf.Sin(t * 0.22f + phase) * (0.28f + (i % 2) * 0.10f);
                float bobY = Mathf.Cos(t * 0.45f + phase) * 0.08f;
                cld.position = _cloudBasePos[i] + new Vector3(driftX, bobY, 0f);
            }

            // Papercraft pennant breeze around flag pole axis (local Z in diorama space)
            for (int i = 0; i < flagTransforms.Count; i++)
            {
                Transform flg = flagTransforms[i];
                if (flg == null) continue;
                float phase = i * 0.92f;
                float yaw = Mathf.Sin(t * 2.15f + phase) * 7.5f;
                float roll = Mathf.Cos(t * 1.65f + phase) * 3.0f;
                flg.localRotation = _flagBaseRot[i] * Quaternion.Euler(roll, 0f, yaw);
            }

            // Subtle warm sun breathing
            if (sunTransform != null)
            {
                float s = 1.0f + Mathf.Sin(t * 0.55f) * 0.015f;
                sunTransform.localScale = _sunBaseScale * s;
            }

            // Subtle handheld camera breath + smooth transition shift
            if (backdropCamera != null)
            {
                float targetBlend = _isMainMenuActive ? 1f : 0f;
                _modeBlend = Mathf.MoveTowards(_modeBlend, targetBlend, Time.unscaledDeltaTime * 2.4f);
                float smooth = Mathf.SmoothStep(0f, 1f, _modeBlend);

                Vector3 modeOffset = Vector3.Lerp(titleCameraOffset, mainMenuCameraOffset, smooth);
                Vector3 swayOffset = new Vector3(
                    Mathf.Sin(t * 0.28f) * swayAmplitudeX,
                    Mathf.Cos(t * 0.38f) * swayAmplitudeY,
                    0f);

                backdropCamera.transform.localPosition = _baseCamPos + modeOffset + swayOffset;
                backdropCamera.transform.localRotation = _baseCamRot;
            }
        }

        private static void StartIdlePlayback(Animator anim, float normalizedOffset)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.Play("Idle", 0, normalizedOffset);
        }
    }
}
