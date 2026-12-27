using System;
using System.Collections;
using UnityEngine;
using Chapter4.AreaPerimeter;

namespace Chapter5.SurfaceVolume
{
    /// <summary>
    /// Mengendalikan akses keluar tiap pulau di Chapter 5 Revisi:
    /// - Pulau 1, 2, 3: Jembatan kayu lipat (Folding Drawbridge) yang awalnya terangkat tegak dan melipat turun setelah Tahap 2 (Volume) selesai.
    /// - Pulau 4: Gerbang kayu mekanis dengan roda gigi yang terangkat setelah Silo Tabung penuh untuk membuka akses ke Sobekan Kertas Keramat.
    /// </summary>
    public class Chapter5FoldingBridge : MonoBehaviour
    {
        [Header("Mode")]
        [SerializeField] private bool isMechanicalGate = false;
        [SerializeField] private bool startAlwaysOpen = false;

        [Header("Folding Bridge References")]
        [SerializeField] private Transform hingePivot;
        [SerializeField] private Collider blockerCollider;
        [SerializeField] private float closedPitchDegrees = -74f;
        [SerializeField] private float openPitchDegrees = 0f;

        [Header("Mechanical Gate References (Pulau 4)")]
        [SerializeField] private Transform gateBarrierTransform;
        [SerializeField] private Transform[] gearTransforms;
        [SerializeField] private float gateLiftHeight = 3.1f;

        [Header("Timing")]
        [SerializeField] private float transitionDuration = 1.05f;

        private bool _isOpen;
        private Vector3 _gateClosedLocalPos;
        private bool _gatePosRecorded;
        private Coroutine _animRoutine;

        public bool IsOpen => _isOpen;
        public bool IsMechanicalGate => isMechanicalGate;
        public bool StartAlwaysOpen => startAlwaysOpen;

        public void ConfigureFoldingBridge(
            Transform pivot,
            Collider blocker,
            float closedPitch,
            float openPitch,
            bool alwaysOpen = false)
        {
            isMechanicalGate = false;
            startAlwaysOpen = alwaysOpen;
            hingePivot = pivot;
            blockerCollider = blocker;
            closedPitchDegrees = closedPitch;
            openPitchDegrees = openPitch;
        }

        public void ConfigureMechanicalGate(
            Transform gateBarrier,
            Transform[] gears,
            Collider blocker,
            float liftHeight = 3.1f)
        {
            isMechanicalGate = true;
            startAlwaysOpen = false;
            gateBarrierTransform = gateBarrier;
            gearTransforms = gears;
            blockerCollider = blocker;
            gateLiftHeight = liftHeight;
        }

        private void Awake()
        {
            RecordInitialGatePosition();
        }

        private void RecordInitialGatePosition()
        {
            if (_gatePosRecorded || gateBarrierTransform == null) return;
            _gateClosedLocalPos = gateBarrierTransform.localPosition;
            _gatePosRecorded = true;
        }

        public void ResetToClosedImmediate()
        {
            if (startAlwaysOpen && !isMechanicalGate)
            {
                SetOpenImmediate();
                return;
            }

            if (_animRoutine != null)
            {
                StopCoroutine(_animRoutine);
                _animRoutine = null;
            }

            RecordInitialGatePosition();
            _isOpen = false;

            if (isMechanicalGate)
            {
                if (gateBarrierTransform != null)
                {
                    gateBarrierTransform.gameObject.SetActive(true);
                    gateBarrierTransform.localPosition = _gateClosedLocalPos;
                    SetCollidersEnabled(gateBarrierTransform, true);
                }
            }
            else
            {
                if (hingePivot != null)
                {
                    hingePivot.localRotation = Quaternion.Euler(closedPitchDegrees, 0f, 0f);
                }
            }

            if (blockerCollider != null)
            {
                blockerCollider.enabled = true;
            }
        }

        public void SetOpenImmediate()
        {
            if (_animRoutine != null)
            {
                StopCoroutine(_animRoutine);
                _animRoutine = null;
            }

            RecordInitialGatePosition();
            _isOpen = true;

            if (isMechanicalGate)
            {
                if (gateBarrierTransform != null)
                {
                    gateBarrierTransform.localPosition = _gateClosedLocalPos + Vector3.up * gateLiftHeight;
                    SetCollidersEnabled(gateBarrierTransform, false);
                    if (gateLiftHeight < 0f) gateBarrierTransform.gameObject.SetActive(false);
                }
            }
            else
            {
                if (hingePivot != null)
                {
                    hingePivot.localRotation = Quaternion.Euler(openPitchDegrees, 0f, 0f);
                }
            }

            if (blockerCollider != null)
            {
                blockerCollider.enabled = false;
            }
        }

        public void PlayOpenSequence(Action onComplete = null)
        {
            if (_isOpen)
            {
                onComplete?.Invoke();
                return;
            }

            if (_animRoutine != null)
            {
                StopCoroutine(_animRoutine);
            }

            if (!gameObject.activeInHierarchy)
            {
                SetOpenImmediate();
                onComplete?.Invoke();
                return;
            }

            _animRoutine = StartCoroutine(OpenSequenceRoutine(onComplete));
        }

        private IEnumerator OpenSequenceRoutine(Action onComplete)
        {
            RecordInitialGatePosition();
            _isOpen = true;

            if (blockerCollider != null)
            {
                blockerCollider.enabled = false;
            }

            if (Application.isPlaying && PolyAndOlly.Audio.AudioManager.Library?.ch5DrawbridgeCreakThud != null)
            {
                PolyAndOlly.Audio.AudioManager.Library.ch5DrawbridgeCreakThud.PlayAt(transform.position, 0.92f);
                PolyAndOlly.Audio.AudioManager.Library.sharedPhaseFanfare?.Play(0.75f);
            }
            else
            {
                AudioSource sfx = GetComponent<AudioSource>();
                if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
                sfx.playOnAwake = false;
                sfx.spatialBlend = 0f;
                AudioClip clip = Chapter4AudioSynth.GetPhaseCompleteClip();
                if (clip != null) sfx.PlayOneShot(clip, 0.78f);
            }

            float dur = Mathf.Max(0.2f, transitionDuration);
            float elapsed = 0f;

            if (isMechanicalGate)
            {
                if (gateBarrierTransform != null)
                {
                    SetCollidersEnabled(gateBarrierTransform, false);
                }

                Vector3 startPos = gateBarrierTransform != null ? gateBarrierTransform.localPosition : Vector3.zero;
                Vector3 endPos = _gateClosedLocalPos + Vector3.up * gateLiftHeight;

                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / dur);
                    float ease = t * t * (3f - 2f * t);

                    if (gateBarrierTransform != null)
                    {
                        gateBarrierTransform.localPosition = Vector3.LerpUnclamped(startPos, endPos, ease);
                    }

                    if (gearTransforms != null)
                    {
                        for (int i = 0; i < gearTransforms.Length; i++)
                        {
                            if (gearTransforms[i] == null) continue;
                            float dir = (i % 2 == 0) ? 1f : -1f;
                            gearTransforms[i].Rotate(0f, 0f, dir * 220f * Time.deltaTime, Space.Self);
                        }
                    }

                    yield return null;
                }

                if (gateBarrierTransform != null)
                {
                    gateBarrierTransform.localPosition = endPos;
                    if (gateLiftHeight < 0f) gateBarrierTransform.gameObject.SetActive(false);
                }
            }
            else
            {
                Quaternion startRot = hingePivot != null
                    ? hingePivot.localRotation
                    : Quaternion.Euler(closedPitchDegrees, 0f, 0f);
                Quaternion endRot = Quaternion.Euler(openPitchDegrees, 0f, 0f);

                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / dur);
                    float ease = 1f - Mathf.Pow(1f - t, 3f);

                    if (hingePivot != null)
                    {
                        hingePivot.localRotation = Quaternion.SlerpUnclamped(startRot, endRot, ease);
                    }

                    yield return null;
                }

                if (hingePivot != null)
                {
                    hingePivot.localRotation = endRot;
                }
            }

            _animRoutine = null;
            onComplete?.Invoke();
        }

        private static void SetCollidersEnabled(Transform root, bool enabled)
        {
            if (root == null) return;
            Collider[] cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) cols[i].enabled = enabled;
            }
        }
    }
}
