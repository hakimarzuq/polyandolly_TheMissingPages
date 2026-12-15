using System.Collections;
using Chapter1.Common;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.ChapterFlow
{
    /// <summary>
    /// Animasi pembuka universal mulai Chapter 2 hingga Chapter 5:
    /// Poly & Olly melompat keluar secara bergantian dari portal biome di awal scene,
    /// lalu pusaran portal menutup sementara bingkai batunya tetap berdiri sebagai landmark.
    /// Aman untuk mode solo maupun co-op dan tidak memutar ulang saat Continue dari checkpoint > 0.
    /// </summary>
    public class ChapterPortalArrivalIntro : MonoBehaviour
    {
        private static string s_pendingArrivalScene = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFlag()
        {
            s_pendingArrivalScene = "";
        }

        public static void MarkPendingPortalArrival(string sceneName)
        {
            s_pendingArrivalScene = sceneName ?? "";
        }

        [Header("Biome & Checkpoint Guard")]
        [SerializeField] private ChapterPortalBiome biome = ChapterPortalBiome.AridCanyon_Ch3;
        [SerializeField] private SimpleCheckpoint expectedStartCheckpoint;
        [SerializeField] private bool alwaysPlayAtStartCheckpoint = true;

        [Header("Portal Visual References")]
        [SerializeField] private GameObject vortexRoot;
        [SerializeField] private Renderer vortexRenderer;
        [SerializeField] private Renderer archVortexBaseRenderer;
        [SerializeField] private Light portalLight;
        [SerializeField] private Transform portalExitCenter;
        [SerializeField] private Transform polyLandPoint;
        [SerializeField] private Transform ollyLandPoint;

        [Header("Animation Tuning")]
        [SerializeField] private float portalOpenDuration = 0.45f;
        [SerializeField] private float exitHopDuration = 0.68f;
        [SerializeField] private float exitArcHeight = 1.15f;
        [SerializeField] private float secondPlayerDelay = 0.35f;
        [SerializeField] private float portalCloseDuration = 0.55f;
        [SerializeField] private bool closeVortexAfterExit = true;

        private bool _hasPlayed = false;
        private bool _isPlaying = false;
        private Vector3 _vortexBaseScale = Vector3.one;

        public bool HasPlayed => _hasPlayed;
        public bool IsPlaying => _isPlaying;

        public void ConfigureReferences(
            ChapterPortalBiome portalBiome,
            SimpleCheckpoint startCheckpoint,
            GameObject vortexGo,
            Renderer vortexDiscRend,
            Renderer vortexBaseRend,
            Light glowLight,
            Transform exitCenter,
            Transform polyTarget,
            Transform ollyTarget)
        {
            biome = portalBiome;
            expectedStartCheckpoint = startCheckpoint;
            vortexRoot = vortexGo;
            vortexRenderer = vortexDiscRend;
            archVortexBaseRenderer = vortexBaseRend;
            portalLight = glowLight;
            portalExitCenter = exitCenter;
            polyLandPoint = polyTarget;
            ollyLandPoint = ollyTarget;
        }

        private void Awake()
        {
            if (vortexRoot != null) _vortexBaseScale = vortexRoot.transform.localScale;
            var palette = ChapterPortalBiomePalette.GetDefault(biome);
            ChapterPortalVisualUtility.ApplyTint(vortexRenderer, palette.vortexTint);
            ChapterPortalVisualUtility.ApplyTint(archVortexBaseRenderer, palette.vortexTint);
            ChapterPortalVisualUtility.ApplyLight(portalLight, palette);
        }

        private IEnumerator Start()
        {
            if (_hasPlayed) yield break;
            yield return null; // Tunggu checkpoint manager menyelesaikan inisialisasi frame pertama

            string activeScene = SceneManager.GetActiveScene().name;
            bool wasPending = !string.IsNullOrEmpty(s_pendingArrivalScene) &&
                              string.Equals(s_pendingArrivalScene, activeScene, System.StringComparison.OrdinalIgnoreCase);
            if (wasPending) s_pendingArrivalScene = "";

            // Jangan putar ulang jika pemain melanjutkan dari checkpoint pertengahan
            if (expectedStartCheckpoint != null &&
                PlayerRespawnSystem.ActiveCheckpoint != null &&
                (object)PlayerRespawnSystem.ActiveCheckpoint != (object)expectedStartCheckpoint)
            {
                CloseVortexImmediate();
                yield break;
            }

            if (!alwaysPlayAtStartCheckpoint && !wasPending)
            {
                CloseVortexImmediate();
                yield break;
            }

            var poly = FindAnyObjectByType<PolyController>();
            var olly = FindAnyObjectByType<OllyController>();
            if (poly == null && olly == null)
            {
                CloseVortexImmediate();
                yield break;
            }

            _hasPlayed = true;
            yield return StartCoroutine(PlayArrivalRoutine(poly, olly));
        }

        private void CloseVortexImmediate()
        {
            if (vortexRoot != null)
            {
                vortexRoot.SetActive(false);
                vortexRoot.transform.localScale = _vortexBaseScale;
            }
            if (archVortexBaseRenderer != null) archVortexBaseRenderer.enabled = false;
            if (portalLight != null) portalLight.enabled = false;
        }

        private IEnumerator PlayArrivalRoutine(PolyController poly, OllyController olly)
        {
            _isPlaying = true;
            bool polyPrevKinematic = false;
            bool ollyPrevKinematic = false;
            Vector3 polyBaseScale = poly != null ? poly.transform.localScale : Vector3.one;
            Vector3 ollyBaseScale = olly != null ? olly.transform.localScale : Vector3.one;

            Vector3 exitPos = portalExitCenter != null ? portalExitCenter.position : transform.position + Vector3.up * 1.15f;
            Vector3 forward = transform.forward;
            Vector3 polyTarget = polyLandPoint != null ? polyLandPoint.position : (poly != null ? poly.transform.position : exitPos + forward * 3.2f - transform.right * 1.2f);
            Vector3 ollyTarget = ollyLandPoint != null ? ollyLandPoint.position : (olly != null ? olly.transform.position : exitPos + forward * 3.2f + transform.right * 1.2f);
            Quaternion faceOutRot = Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.z).normalized, Vector3.up);

            AudioSource vortexAudio = null;
            try
            {
                if (poly != null)
                {
                    poly.SetInputActive(false);
                    poly.IsMovementLocked = true;
                    if (poly.RigidbodyComponent != null)
                    {
                        polyPrevKinematic = poly.RigidbodyComponent.isKinematic;
                        poly.RigidbodyComponent.isKinematic = true;
                    }
                    poly.transform.position = exitPos;
                    poly.transform.rotation = faceOutRot;
                    poly.transform.localScale = polyBaseScale * 0.05f;
                }

                if (olly != null)
                {
                    olly.SetInputActive(false);
                    olly.IsMovementLocked = true;
                    if (olly.RigidbodyComponent != null)
                    {
                        ollyPrevKinematic = olly.RigidbodyComponent.isKinematic;
                        olly.RigidbodyComponent.isKinematic = true;
                    }
                    olly.transform.position = exitPos;
                    olly.transform.rotation = faceOutRot;
                    olly.transform.localScale = ollyBaseScale * 0.05f;
                }

                // 1. Buka pusaran portal
                if (vortexRoot != null)
                {
                    vortexRoot.SetActive(true);
                    vortexRoot.transform.localScale = Vector3.zero;
                }
                if (archVortexBaseRenderer != null) archVortexBaseRenderer.enabled = true;
                if (portalLight != null) portalLight.enabled = true;

                var lib = AudioManager.Library;
                if (lib != null && lib.ch3PortalVortexLoop != null)
                {
                    vortexAudio = AudioManager.EnsureWorldLoopSource(gameObject, lib.ch3PortalVortexLoop, 0.55f, 3f, 22f, 0.90f);
                    vortexAudio?.Play();
                }

                float openT = 0f;
                while (openT < portalOpenDuration)
                {
                    openT += Time.deltaTime;
                    float u = Mathf.Clamp01(openT / Mathf.Max(0.05f, portalOpenDuration));
                    if (vortexRoot != null) vortexRoot.transform.localScale = _vortexBaseScale * u;
                    yield return null;
                }
                if (vortexRoot != null) vortexRoot.transform.localScale = _vortexBaseScale;

                // 2. Poly melompat keluar lebih dulu, diikuti Olly setelah jeda singkat
                Coroutine polyHop = (poly != null) ? StartCoroutine(HopOutRoutine(poly.transform, exitPos, polyTarget, polyBaseScale, faceOutRot)) : null;
                if (olly != null)
                {
                    yield return new WaitForSeconds(secondPlayerDelay);
                    yield return StartCoroutine(HopOutRoutine(olly.transform, exitPos, ollyTarget, ollyBaseScale, faceOutRot));
                }
                if (polyHop != null) yield return polyHop;

                // 3. Tutup pusaran portal setelah kedua pemain mendarat
                if (closeVortexAfterExit)
                {
                    float closeT = 0f;
                    while (closeT < portalCloseDuration)
                    {
                        closeT += Time.deltaTime;
                        float u = 1f - Mathf.Clamp01(closeT / Mathf.Max(0.05f, portalCloseDuration));
                        if (vortexRoot != null) vortexRoot.transform.localScale = _vortexBaseScale * u;
                        yield return null;
                    }
                    CloseVortexImmediate();
                }
            }
            finally
            {
                if (vortexAudio != null && vortexAudio.isPlaying) vortexAudio.Stop();

                if (poly != null)
                {
                    poly.transform.localScale = polyBaseScale;
                    if (poly.RigidbodyComponent != null) poly.RigidbodyComponent.isKinematic = polyPrevKinematic;
                    poly.IsMovementLocked = false;
                    poly.SetInputActive(true);
                }

                if (olly != null)
                {
                    olly.transform.localScale = ollyBaseScale;
                    if (olly.RigidbodyComponent != null) olly.RigidbodyComponent.isKinematic = ollyPrevKinematic;
                    olly.IsMovementLocked = false;
                    olly.SetInputActive(true);
                }

                _isPlaying = false;
            }
        }

        private IEnumerator HopOutRoutine(Transform actor, Vector3 fromPos, Vector3 toPos, Vector3 targetScale, Quaternion faceRot)
        {
            if (actor == null) yield break;
            float elapsed = 0f;
            float dur = Mathf.Max(0.15f, exitHopDuration);

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float smooth = t * t * (3f - 2f * t);
                Vector3 pos = Vector3.Lerp(fromPos, toPos, smooth);
                pos.y += Mathf.Sin(t * Mathf.PI) * exitArcHeight;
                actor.position = pos;
                actor.rotation = faceRot;
                actor.localScale = Vector3.Lerp(targetScale * 0.05f, targetScale, Mathf.Clamp01(t * 2.2f));
                yield return null;
            }

            actor.position = toPos;
            actor.rotation = faceRot;
            actor.localScale = targetScale;

            if (Application.isPlaying)
            {
                AudioManager.Library?.sharedRespawnPop?.PlayAt(toPos, 0.72f);
                VFXManager.Play(VFXId.CheckpointConfetti, toPos + Vector3.up * 0.35f, Vector3.up, 0.65f);
            }
        }
    }
}
