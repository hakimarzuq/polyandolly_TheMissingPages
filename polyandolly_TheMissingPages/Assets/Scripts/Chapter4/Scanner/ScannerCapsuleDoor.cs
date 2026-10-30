using System.Collections;
using UnityEngine;
namespace Chapter4.Scanner
{
    public class ScannerCapsuleDoor : MonoBehaviour
    {
        [SerializeField] private UfoScannerCapsule capsule;
        [SerializeField] private Transform glassTube;
        [SerializeField] private Transform roofDome;
        [SerializeField] private Light capsuleLight;
        [SerializeField] private float openBackDistance = 1.0f;
        [SerializeField] private float closeDuration = 0.8f;
        [SerializeField] private float openDuration = 0.8f;
        [SerializeField] private ParticleSystem[] electricParticles;
        [SerializeField] private LineRenderer[] electricArcs;
        [SerializeField] private float arcUpdateInterval = 0.08f;
        private Vector3 glassOpen;
        private Vector3 glassClosed;
        private Vector3 domeOpen;
        private Vector3 domeClosed;
        private bool doorBusy = false;
        private bool electricActive = false;
        private float arcTimer = 0f;
        private float[] arcAngles;
        private float lightBaseIntensity = 3f;
        private void Awake()
        {
            if (glassTube != null) { glassOpen = glassTube.localPosition; glassClosed = glassOpen + new Vector3(0f, 0f, openBackDistance); }
            if (roofDome != null) { domeOpen = roofDome.localPosition; domeClosed = domeOpen + new Vector3(0f, 0f, openBackDistance); }
            if (electricArcs != null) { arcAngles = new float[electricArcs.Length]; for (int i = 0; i < electricArcs.Length; i++) { arcAngles[i] = i * 1.5708f; if (electricArcs[i] != null) electricArcs[i].enabled = false; } }
            if (capsuleLight != null) lightBaseIntensity = capsuleLight.intensity;
        }
        private void Start()
        {
            if (glassTube != null) glassTube.localPosition = glassOpen;
            if (roofDome != null) roofDome.localPosition = domeOpen;
            StopElectric();
        }
        public void OnSlamButtonPressed()
        {
            if (doorBusy) return;
            if (capsule == null) return;
            if (capsule.IsScanning) return;
            if (!capsule.IsPlayerInside) { capsule.TriggerScan(); return; }
            StartCoroutine(DoorScanSequence());
        }
        private IEnumerator DoorScanSequence()
        {
            doorBusy = true;
            yield return StartCoroutine(MoveDoor(glassClosed, domeClosed, closeDuration));
            capsule.TriggerScan();
            yield return new WaitUntil(() => capsule.IsScanning);
            PlayElectric();
            yield return new WaitUntil(() => !capsule.IsScanning);
            StopElectric();
            yield return StartCoroutine(MoveDoor(glassOpen, domeOpen, openDuration));
            doorBusy = false;
        }
        private IEnumerator MoveDoor(Vector3 glassTarget, Vector3 domeTarget, float duration)
        {
            Vector3 glassFrom = glassTube != null ? glassTube.localPosition : Vector3.zero;
            Vector3 domeFrom = roofDome != null ? roofDome.localPosition : Vector3.zero;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float s = t * t * (3f - 2f * t);
                if (glassTube != null) glassTube.localPosition = Vector3.Lerp(glassFrom, glassTarget, s);
                if (roofDome != null) roofDome.localPosition = Vector3.Lerp(domeFrom, domeTarget, s);
                yield return null;
            }
            if (glassTube != null) glassTube.localPosition = glassTarget;
            if (roofDome != null) roofDome.localPosition = domeTarget;
        }
        private void PlayElectric()
        {
            electricActive = true;
            if (electricParticles != null) { for (int i = 0; i < electricParticles.Length; i++) { if (electricParticles[i] != null) { electricParticles[i].gameObject.SetActive(true); electricParticles[i].Play(); } } }
            if (electricArcs != null) { for (int i = 0; i < electricArcs.Length; i++) { if (electricArcs[i] != null) electricArcs[i].enabled = true; } }
            UpdateArcs();
        }
        private void StopElectric()
        {
            electricActive = false;
            if (electricParticles != null) { for (int i = 0; i < electricParticles.Length; i++) { if (electricParticles[i] != null) electricParticles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); } }
            if (electricArcs != null) { for (int i = 0; i < electricArcs.Length; i++) { if (electricArcs[i] != null) electricArcs[i].enabled = false; } }
            if (capsuleLight != null) capsuleLight.intensity = lightBaseIntensity;
        }
        private void Update()
        {
            if (!electricActive) return;
            arcTimer -= Time.deltaTime;
            if (arcTimer <= 0f) { UpdateArcs(); arcTimer = arcUpdateInterval; }
            if (capsuleLight != null) capsuleLight.intensity = Random.Range(2f, 6f);
        }
        private void UpdateArcs()
        {
            if (electricArcs == null) return;
            for (int a = 0; a < electricArcs.Length; a++)
            {
                LineRenderer lr = electricArcs[a];
                if (lr == null) continue;
                int points = 6;
                if (lr.positionCount != points) lr.positionCount = points;
                float baseAngle = arcAngles != null && a < arcAngles.Length ? arcAngles[a] : a * 1.5708f;
                for (int i = 0; i < points; i++)
                {
                    float t = (float)i / (float)(points - 1);
                    float y = Mathf.Lerp(3.7f, 0.3f, t);
                    float radius = 0.95f + Random.Range(-0.15f, 0.15f);
                    float angle = baseAngle + Random.Range(-0.25f, 0.25f);
                    lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius));
                }
            }
        }
    }
}
