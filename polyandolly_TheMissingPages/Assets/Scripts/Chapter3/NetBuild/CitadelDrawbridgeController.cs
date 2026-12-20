using System.Collections;
using PolyAndOlly.Audio;
using PolyAndOlly.VFX;
using UnityEngine;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Mengendalikan kedua pintu jembatan gantung Istana Fase 3 (Masuk Selatan & Keluar Utara)
    /// di antara dua jurang: berotasi ke bawah 90° dengan efek puli/rantai, suara derit kayu/benturan batu,
    /// dan partikel debu agar pintu menjadi jembatan penghubung antar tebing.
    /// </summary>
    [DisallowMultipleComponent]
    public class CitadelDrawbridgeController : MonoBehaviour
    {
        [Header("Hinged Drawbridge Doors")]
        [SerializeField] private Transform entranceDoorPivot; // South doorway: rotates -90 deg on X to drop South
        [SerializeField] private Transform exitDoorPivot;     // North doorway: rotates +90 deg on X to drop North
        [SerializeField] private float openDuration = 1.65f;
        [SerializeField] private AnimationCurve dropCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Bridge Walk Colliders (Enabled once lowered)")]
        [SerializeField] private Collider[] loweredBridgeColliders;
        [SerializeField] private Collider[] closedDoorBlockers;

        [Header("Audio & VFX")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip chainCreakClip;
        [SerializeField] private AudioClip bridgeSlamClip;

        private bool _isOpened = false;

        public bool IsOpened => _isOpened;

        public void Configure(
            Transform southDoor,
            Transform northDoor,
            Collider[] bridgeCols,
            Collider[] closedCols,
            AudioClip creak,
            AudioClip slam,
            AudioSource src = null)
        {
            entranceDoorPivot = southDoor;
            exitDoorPivot = northDoor;
            loweredBridgeColliders = bridgeCols;
            closedDoorBlockers = closedCols;
            chainCreakClip = creak;
            bridgeSlamClip = slam;
            sfxSource = src;
        }

        private void Awake()
        {
            if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
            if (!_isOpened)
            {
                SetDoorsClosedImmediate();
            }
        }

        public void SetDoorsClosedImmediate()
        {
            _isOpened = false;
            if (entranceDoorPivot != null) entranceDoorPivot.localRotation = Quaternion.identity;
            if (exitDoorPivot != null) exitDoorPivot.localRotation = Quaternion.identity;
            SetColliderArray(loweredBridgeColliders, false);
            SetColliderArray(closedDoorBlockers, true);
        }

        public void OpenDrawbridges()
        {
            if (_isOpened) return;
            _isOpened = true;
            if (!Application.isPlaying)
            {
                OpenDrawbridgesImmediate();
                return;
            }
            StartCoroutine(OpenRoutine());
        }

        public void OpenDrawbridgesImmediate()
        {
            _isOpened = true;
            if (entranceDoorPivot != null) entranceDoorPivot.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            if (exitDoorPivot != null) exitDoorPivot.localRotation = Quaternion.Euler(90f, 0f, 0f);
            SetColliderArray(closedDoorBlockers, false);
            SetColliderArray(loweredBridgeColliders, true);
        }

        private IEnumerator OpenRoutine()
        {
            SetColliderArray(closedDoorBlockers, false);

            var lib = AudioManager.Library;
            AudioClip creak = chainCreakClip ?? lib?.ch1ReunionGateOpen?.GetFirstValidClip() ?? lib?.sharedGateOpen?.GetFirstValidClip();
            if (creak != null)
            {
                if (sfxSource != null) sfxSource.PlayOneShot(creak, 0.9f);
                else AudioSource.PlayClipAtPoint(creak, transform.position, 0.9f);
            }

            if (entranceDoorPivot != null)
            {
                VFXManager.Play(VFXId.SlamImpact, entranceDoorPivot.position + Vector3.up * 0.4f, Vector3.up, 1.0f);
                VFXManager.PlayOrigamiDebris(entranceDoorPivot.position + Vector3.up * 0.4f, new Color(0.78f, 0.56f, 0.34f), 1.0f, entranceDoorPivot.position);
            }
            if (exitDoorPivot != null)
            {
                VFXManager.Play(VFXId.SlamImpact, exitDoorPivot.position + Vector3.up * 0.4f, Vector3.up, 1.0f);
                VFXManager.PlayOrigamiDebris(exitDoorPivot.position + Vector3.up * 0.4f, new Color(0.78f, 0.56f, 0.34f), 1.0f, exitDoorPivot.position);
            }

            float elapsed = 0f;
            float dur = Mathf.Max(0.4f, openDuration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float rawT = Mathf.Clamp01(elapsed / dur);
                // Slightly accelerate near bottom slam like gravity drawbridge drop
                float t = dropCurve != null ? dropCurve.Evaluate(rawT) : (rawT * rawT);

                if (entranceDoorPivot != null)
                    entranceDoorPivot.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -90f, t), 0f, 0f);
                if (exitDoorPivot != null)
                    exitDoorPivot.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 90f, t), 0f, 0f);

                yield return null;
            }

            OpenDrawbridgesImmediate();

            AudioClip slam = bridgeSlamClip ?? lib?.ch2BigDoorSlam?.GetFirstValidClip() ?? lib?.slamImpact?.GetFirstValidClip();
            if (slam != null)
            {
                if (sfxSource != null) sfxSource.PlayOneShot(slam, 0.95f);
                else AudioSource.PlayClipAtPoint(slam, transform.position, 0.95f);
            }

            if (entranceDoorPivot != null)
            {
                Vector3 southTip = entranceDoorPivot.position + Vector3.back * 8.4f;
                VFXManager.PlaySnowImpactBurst(southTip, 1.6f);
                GameFeelManager.AddCameraTrauma(0.28f, southTip, 28f, null);
            }
            if (exitDoorPivot != null)
            {
                Vector3 northTip = exitDoorPivot.position + Vector3.forward * 8.4f;
                VFXManager.PlaySnowImpactBurst(northTip, 1.6f);
                GameFeelManager.AddCameraTrauma(0.28f, northTip, 28f, null);
            }
        }

        private static void SetColliderArray(Collider[] arr, bool enabledState)
        {
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null) arr[i].enabled = enabledState;
            }
        }
    }
}
