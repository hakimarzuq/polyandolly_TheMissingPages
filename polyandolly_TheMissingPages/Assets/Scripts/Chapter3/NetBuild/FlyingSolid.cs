using System.Collections;
using UnityEngine;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Mengatur animasi terbang lengkung (Bezier curve) bangun ruang solid dari platform ke slot bangunan.
    /// Jika solid tidak dibutuhkan (decoy atau kuota penuh), ia akan terlempar ke samping dan musnah.
    /// </summary>
    public class FlyingSolid : MonoBehaviour
    {
        [SerializeField] private float flightDuration = 1.35f;
        [SerializeField] private AnimationCurve speedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private TrailRenderer trail;

        public static void Launch(GameObject solid, NetBuildShape shape, StructureSlot slot, StructureBuilder builder, Vector3 startPos, System.Action onComplete = null)
        {
            if (solid == null) return;

            FlyingSolid flyer = solid.GetComponent<FlyingSolid>();
            if (flyer == null) flyer = solid.AddComponent<FlyingSolid>();

            if (slot != null && builder != null)
            {
                if (Application.isPlaying)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.ch3SolidFlyWhoosh?.PlayAt(startPos, 0.88f);
                }
                flyer.StartCoroutine(flyer.FlyToSlotRoutine(solid, slot, builder, startPos, onComplete));
            }
            else
            {
                if (Application.isPlaying)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.sharedError?.PlayAt(startPos, 0.88f);
                }
                flyer.StartCoroutine(flyer.RejectSolidRoutine(solid, startPos, onComplete));
            }
        }

        private IEnumerator FlyToSlotRoutine(GameObject solid, StructureSlot slot, StructureBuilder builder, Vector3 startPos, System.Action onComplete)
        {
            // Nonaktifkan collider sementara saat terbang agar tidak menabrak player/platform
            Collider col = solid.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            Vector3 startScale = solid.transform.localScale;
            Vector3 targetScale = slot.WorldScale;

            Vector3 endPos = slot.WorldPosition;
            Quaternion startRot = solid.transform.rotation;
            Quaternion targetRot = slot.WorldRotation;

            // Titik kontrol Bezier kurva melengkung ke atas
            float flightHeight = Mathf.Max(3.5f, Vector3.Distance(startPos, endPos) * 0.25f);
            Vector3 cp1 = startPos + Vector3.up * flightHeight;
            Vector3 cp2 = endPos + Vector3.up * flightHeight;

            float elapsed = 0f;
            while (elapsed < flightDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flightDuration);
                float curvedT = speedCurve != null ? speedCurve.Evaluate(t) : t;

                // Bezier cubic
                Vector3 p = CalculateCubicBezierPoint(curvedT, startPos, cp1, cp2, endPos);
                solid.transform.position = p;
                solid.transform.rotation = Quaternion.Slerp(startRot, targetRot, curvedT);
                solid.transform.localScale = Vector3.Lerp(startScale, targetScale, curvedT);

                yield return null;
            }

            solid.transform.position = endPos;
            solid.transform.rotation = targetRot;
            solid.transform.localScale = targetScale;

            if (col != null) col.enabled = true;

            builder.PlaceSolidInSlot(slot, solid);
            onComplete?.Invoke();

            Destroy(this); // Hapus script controller terbang
        }

        private IEnumerator RejectSolidRoutine(GameObject solid, Vector3 startPos, System.Action onComplete)
        {
            Collider col = solid.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            Vector3 sideOffset = (Random.value > 0.5f ? Vector3.right : Vector3.left) * 8f + Vector3.down * 4f;
            Vector3 endPos = startPos + sideOffset;
            Vector3 cp = startPos + Vector3.up * 5.5f;

            Vector3 startScale = solid.transform.localScale;

            float duration = 1.0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Quadratic Bezier
                Vector3 p = (1 - t) * (1 - t) * startPos + 2 * (1 - t) * t * cp + t * t * endPos;
                solid.transform.position = p;
                solid.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                solid.transform.Rotate(Vector3.up, 360f * Time.deltaTime);

                yield return null;
            }

            onComplete?.Invoke();
            Destroy(solid);
        }

        private static Vector3 CalculateCubicBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;
            float uuu = uu * u;
            float ttt = tt * t;

            Vector3 p = uuu * p0;
            p += 3 * uu * t * p1;
            p += 3 * u * tt * p2;
            p += ttt * p3;

            return p;
        }
    }
}
