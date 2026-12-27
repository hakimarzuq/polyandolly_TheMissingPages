using System.Collections;
using Chapter4.AreaPerimeter;
using Chapter5.Ending;
using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter4.SkyAdventure
{
    /// <summary>
    /// Pengendali klimaks Massive Enterable Grand Sky-Castle:
    /// 1. Saat Kertas Ajaib terakhir (TheMissingPagesItem) diambil di Taman Pohon Raksasa,
    ///    Pintu Gerbang Emas Kembar Kastil berayun terbuka lebar menuju Grand Cathedral Hall.
    /// 2. Saat Poly atau Olly berjalan masuk menaiki Tangga Agung ke Altar Penyatuan di bawah
    ///    Rose Window 20m, VictoryEndingManager.TriggerVictory() dipicu!
    /// </summary>
    [DisallowMultipleComponent]
    public class GrandCastleClimaxAltar : MonoBehaviour
    {
        [Header("Gate Doors & Seal")]
        [SerializeField] private Transform doorLeft;
        [SerializeField] private Transform doorRight;
        [SerializeField] private GameObject sealBarrier;
        [Tooltip("Gerbang Jembatan Biru Phase 4 menuju Taman Pohon Suci yang ikut turun ke lantai saat Kertas Ajaib diambil.")]
        [SerializeField] private GameObject phase4BridgeBarrier;
        [SerializeField] private float openAngleDegrees = 104f;
        [SerializeField] private float doorOpenDuration = 2.4f;

        [Header("Reunion Altar Trigger")]
        [SerializeField] private Transform altarCenter;
        [SerializeField] private float altarTriggerRadius = 7.2f;
        [SerializeField] private Light altarBeaconLight;
        [SerializeField] private ParticleSystem altarSparkles;

        [Header("References")]
        [SerializeField] private TheMissingPagesItem missingPagesItem;
        [SerializeField] private VictoryEndingManager endingManager;

        private bool _doorsUnlocked;
        private bool _victoryTriggered;
        private Quaternion _leftClosedRot;
        private Quaternion _rightClosedRot;
        private AudioSource _audio;

        public bool DoorsUnlocked => _doorsUnlocked;
        public bool VictoryTriggered => _victoryTriggered;

        private void Awake()
        {
            if (doorLeft != null) _leftClosedRot = doorLeft.localRotation;
            if (doorRight != null) _rightClosedRot = doorRight.localRotation;
            if (phase4BridgeBarrier == null)
                phase4BridgeBarrier = GameObject.Find("Bridge_Phase4ToTree_Barrier");
            if (altarBeaconLight != null) altarBeaconLight.enabled = false;
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
        }

        private void OnEnable()
        {
            if (missingPagesItem == null)
                missingPagesItem = FindAnyObjectByType<TheMissingPagesItem>(FindObjectsInactive.Include);
            if (endingManager == null)
                endingManager = FindAnyObjectByType<VictoryEndingManager>(FindObjectsInactive.Include);

            if (missingPagesItem != null)
                missingPagesItem.OnPagesCollected += HandlePagesCollected;
        }

        private void OnDisable()
        {
            if (missingPagesItem != null)
                missingPagesItem.OnPagesCollected -= HandlePagesCollected;
        }

        private void HandlePagesCollected()
        {
            UnlockCastleDoorsNow();
        }

        public void UnlockCastleDoorsNow()
        {
            if (_doorsUnlocked) return;
            _doorsUnlocked = true;

            if (sealBarrier != null) sealBarrier.SetActive(false);
            if (phase4BridgeBarrier != null)
            {
                foreach (var col in phase4BridgeBarrier.GetComponentsInChildren<Collider>(true))
                    if (col != null) col.enabled = false;
                StartCoroutine(RetractPhase4BridgeBarrierRoutine(phase4BridgeBarrier));
            }
            if (altarBeaconLight != null) altarBeaconLight.enabled = true;
            if (altarSparkles != null) altarSparkles.Play();

            var clip = Chapter4AudioSynth.GetPhaseCompleteClip();
            if (clip != null && _audio != null) _audio.PlayOneShot(clip, 0.88f);

            Debug.Log("[GrandCastleClimaxAltar] GERBANG JEMBATAN PHASE 4 & GERBANG EMAS ISTANA LANGIT TERBUKA! Silakan masuk menuju Altar Penyatuan!");
            StartCoroutine(SwingDoorsOpenRoutine());
        }

        private IEnumerator RetractPhase4BridgeBarrierRoutine(GameObject barrier)
        {
            if (barrier == null) yield break;
            Vector3 startPos = barrier.transform.localPosition;
            Vector3 endPos = startPos + Vector3.down * 3.2f;
            float elapsed = 0f;
            float dur = 1.1f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                barrier.transform.localPosition = Vector3.LerpUnclamped(startPos, endPos, ease);
                yield return null;
            }
            barrier.transform.localPosition = endPos;
            barrier.SetActive(false);
        }

        private IEnumerator SwingDoorsOpenRoutine()
        {
            // Doors swing INWARD (+Z into the Grand Hall): Door_L rotates CW around +Y (-angle), Door_R rotates CCW (+angle)
            Quaternion targetL = _leftClosedRot * Quaternion.Euler(0f, -openAngleDegrees, 0f);
            Quaternion targetR = _rightClosedRot * Quaternion.Euler(0f, +openAngleDegrees, 0f);
            float elapsed = 0f;
            float dur = Mathf.Max(0.25f, doorOpenDuration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                if (doorLeft != null) doorLeft.localRotation = Quaternion.Slerp(_leftClosedRot, targetL, ease);
                if (doorRight != null) doorRight.localRotation = Quaternion.Slerp(_rightClosedRot, targetR, ease);
                yield return null;
            }
            if (doorLeft != null) doorLeft.localRotation = targetL;
            if (doorRight != null) doorRight.localRotation = targetR;
        }

        private void Update()
        {
            if (!_doorsUnlocked || _victoryTriggered || altarCenter == null) return;
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                Vector3 d = p.transform.position - altarCenter.position;
                float horizSq = d.x * d.x + d.z * d.z;
                if (horizSq <= altarTriggerRadius * altarTriggerRadius && Mathf.Abs(d.y) < 4.5f)
                {
                    TriggerAltarReunion();
                    break;
                }
            }
        }

        public void TriggerAltarReunion()
        {
            if (_victoryTriggered) return;
            _victoryTriggered = true;
            if (endingManager == null)
                endingManager = FindAnyObjectByType<VictoryEndingManager>(FindObjectsInactive.Include);
            Debug.Log("[GrandCastleClimaxAltar] Poly & Olly tiba di Altar Penyatuan! Memulai Cutscene The Missing Pages!");
            if (endingManager != null)
                endingManager.TriggerVictory();
        }

        public void Configure(
            Transform leftDoor, Transform rightDoor, GameObject barrier,
            Transform altar, Light beacon, ParticleSystem sparkles,
            TheMissingPagesItem pages, VictoryEndingManager ending)
        {
            doorLeft = leftDoor;
            doorRight = rightDoor;
            sealBarrier = barrier;
            altarCenter = altar;
            altarBeaconLight = beacon;
            altarSparkles = sparkles;
            missingPagesItem = pages;
            endingManager = ending;
            if (doorLeft != null) _leftClosedRot = doorLeft.localRotation;
            if (doorRight != null) _rightClosedRot = doorRight.localRotation;
        }
    }
}
