using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Core;

namespace PolyAndOlly.VFX
{
    /// <summary>
    /// Visual-only elastic Squash & Stretch spring-damper + MaterialPropertyBlock Hit-Flash.
    /// IMPORTANT: Never modifies root transform.localScale when attached to a player or physics root
    /// so PolyController.UpdateSizeTransition() and physics colliders remain 100% untouched.
    /// </summary>
    public class JuiceSquashStretch : MonoBehaviour
    {
        [Tooltip("Optional explicit visual child transform. If null, resolves child Animator/Renderer safely.")]
        [SerializeField] private Transform visualTarget;
        [SerializeField] private float defaultStiffness = 280f;
        [SerializeField] private float defaultDamping = 17f;

        private Vector3 _restScale = Vector3.one;
        private Vector3 _currentRatio = Vector3.one;
        private Vector3 _velocity = Vector3.zero;
        private float _activeStiffness = 280f;
        private float _activeDamping = 17f;
        private bool _isSettled = true;
        private bool _targetResolved = false;

        // Hit-flash state (MaterialPropertyBlock — zero material leak)
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private Coroutine _flashRoutine;
        private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            ResolveVisualTarget();
        }

        private void OnDisable()
        {
            ResetScaleImmediate();
            ClearFlashImmediate();
        }

        private void ResolveVisualTarget()
        {
            if (_targetResolved) return;
            _targetResolved = true;

            if (visualTarget != null && visualTarget != transform)
            {
                _restScale = visualTarget.localScale;
                return;
            }

            // Prefer child Animator (typical character rig visual root under Player root)
            var anim = GetComponentInChildren<Animator>(true);
            if (anim != null && anim.transform != transform)
            {
                visualTarget = anim.transform;
                _restScale = visualTarget.localScale;
                return;
            }

            // Next prefer child SkinnedMeshRenderer / MeshRenderer
            var smr = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr != null && smr.transform != transform)
            {
                visualTarget = smr.transform;
                _restScale = visualTarget.localScale;
                return;
            }

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform c = transform.GetChild(i);
                if (c.GetComponentInChildren<Renderer>(true) != null && c.GetComponent<Collider>() == null)
                {
                    visualTarget = c;
                    _restScale = visualTarget.localScale;
                    return;
                }
            }

            // Only animate root scale if this object has NO Rigidbody (e.g. visual prop/collectible)
            if (GetComponent<Rigidbody>() == null)
            {
                visualTarget = transform;
                _restScale = visualTarget.localScale;
            }
            else
            {
                visualTarget = null; // Safety: do not fight root physics/PolySize scale
            }
        }

        private void Update()
        {
            if (_isSettled || visualTarget == null) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            if (dt <= 0f) return;

            // Spring-damper back toward Vector3.one
            Vector3 displacement = _currentRatio - Vector3.one;
            Vector3 accel = (-_activeStiffness * displacement) - (_activeDamping * _velocity);
            _velocity += accel * dt;
            _currentRatio += _velocity * dt;

            // Clamp extreme values for safety
            _currentRatio.x = Mathf.Clamp(_currentRatio.x, 0.45f, 1.85f);
            _currentRatio.y = Mathf.Clamp(_currentRatio.y, 0.45f, 1.85f);
            _currentRatio.z = Mathf.Clamp(_currentRatio.z, 0.45f, 1.85f);

            visualTarget.localScale = Vector3.Scale(_restScale, _currentRatio);

            if ((_currentRatio - Vector3.one).sqrMagnitude < 0.00001f && _velocity.sqrMagnitude < 0.0001f)
            {
                _currentRatio = Vector3.one;
                _velocity = Vector3.zero;
                visualTarget.localScale = _restScale;
                _isSettled = true;
            }
        }

        public void Pulse(Vector3 scaleRatio, float stiffness = -1f, float damping = -1f)
        {
            ResolveVisualTarget();
            if (visualTarget == null) return;

            _currentRatio = scaleRatio;
            _velocity = Vector3.zero;
            _activeStiffness = stiffness > 0f ? stiffness : defaultStiffness;
            _activeDamping = damping > 0f ? damping : defaultDamping;
            _isSettled = false;
            visualTarget.localScale = Vector3.Scale(_restScale, _currentRatio);
        }

        public void PulseJump()
        {
            Pulse(new Vector3(0.84f, 1.24f, 0.84f), 290f, 16f);
        }

        public void PulseDoubleJump()
        {
            Pulse(new Vector3(0.78f, 1.32f, 0.78f), 320f, 15f);
        }

        public void PulseLand(float intensity01)
        {
            float t = Mathf.Clamp01(intensity01);
            float squashY = Mathf.Lerp(0.86f, 0.64f, t);
            float stretchXZ = 1f / Mathf.Sqrt(squashY);
            Pulse(new Vector3(stretchXZ, squashY, stretchXZ), 300f, 16f);
        }

        public void PulsePop(float amount = 0.28f)
        {
            float a = Mathf.Clamp(amount, 0.05f, 0.6f);
            Pulse(new Vector3(1f + a, 1f - a * 0.45f, 1f + a), 310f, 15f);
        }

        public void ResetScaleImmediate()
        {
            _currentRatio = Vector3.one;
            _velocity = Vector3.zero;
            _isSettled = true;
            if (visualTarget != null)
            {
                visualTarget.localScale = _restScale;
            }
        }

        public void PlayHitFlash(Color flashColor, float duration = 0.09f)
        {
            if (SettingsService.ReduceFlashing)
            {
                // Replace bright flash with subtle tinted pulse for photosensitivity safety (WCAG 2.3.1)
                flashColor = Color.Lerp(Color.white, flashColor, 0.35f) * 0.45f;
            }

            if (_renderers == null)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
            }
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(flashColor, Mathf.Max(0.03f, duration)));
        }

        private IEnumerator FlashRoutine(Color flashColor, float duration)
        {
            SetFlashColor(flashColor);
            yield return new WaitForSecondsRealtime(duration);
            ClearFlashImmediate();
            _flashRoutine = null;
        }

        private void SetFlashColor(Color col)
        {
            if (_renderers == null || _mpb == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorProp, col);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void ClearFlashImmediate()
        {
            if (_renderers == null || _mpb == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorProp, Color.black);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
