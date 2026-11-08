using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Chapter3.CapsuleRide;

namespace Chapter2.CapsuleRide
{
    public enum GateQuestionMode
    {
        DirectName,       // "LEWATI: KUBUS"
        Characteristic    // "6 sisi persegi kongruen"
    }

    /// <summary>
    /// Gerbang Geometri Bangun Ruang 3 Lajur (Kiri = 0, Tengah = 1, Kanan = 2) tanpa objek Pivot.
    /// Mengelola 3 model 3D FBX (Kubus, Balok, Bola, Tabung, Kerucut, Prisma, Torus).
    /// Mengimplementasikan mekanik otentik Capsule Ride Chapter 3:
    /// - Gerbang secara default berstatus TERTUTUP.
    /// - Partner di stasiun harus melakukan Ground Slam / Dash pada tombol bangun ruang yang sesuai untuk MEMBUKA gerbang ini.
    /// - Saat terbuka: lajur benar berubah menjadi Lime (#89F336) dan barikade terangkat sehingga kapsul aman melintas.
    /// - Jika pemain di kapsul menabrak gerbang yang masih tertutup -> CRASH & respawn ke awal!
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class BangunRuangGateRow : MonoBehaviour
    {
        [Header("Gate Configuration")]
        [SerializeField] private BangunRuangType targetShape = BangunRuangType.Kubus;
        [Range(0, 2)]
        [SerializeField] private int correctLane = 1;
        [SerializeField] private GateQuestionMode questionMode = GateQuestionMode.DirectName;
        [SerializeField] private bool isOpen = false;

        [Header("Track Association")]
        [SerializeField] private CurvedPathTrack associatedTrack;
        [Range(0f, 1f)]
        [SerializeField] private float trackProgressOnTrack = 0f;

        [Header("Shapes per Lane (0 = Left, 1 = Center, 2 = Right)")]
        [SerializeField] private BangunRuangType[] laneShapes = new BangunRuangType[3]
        {
            BangunRuangType.Balok,
            BangunRuangType.Kubus,
            BangunRuangType.Bola
        };

        [Header("Scene References (Clean Hierarchy - No Pivots)")]
        [SerializeField] private Transform[] laneContainers = new Transform[3];
        [SerializeField] private Transform[] shapeMountPoints = new Transform[3];
        [SerializeField] private GameObject[] hazardBarriers = new GameObject[3];
        [SerializeField] private Collider[] hazardTriggers = new Collider[3];
        [SerializeField] private Renderer[] archRenderers = new Renderer[3];
        [SerializeField] private TMP_Text questionText;

        [Header("Color Palette (The Missing Pages)")]
        [SerializeField] private Color colorLime = new Color(0.537f, 0.953f, 0.212f);    // #89F336
        [SerializeField] private Color colorEmerald = new Color(0.220f, 0.655f, 0.067f); // #38A711
        [SerializeField] private Color colorPink = new Color(0.949f, 0.208f, 0.596f);    // #F23598
        [SerializeField] private Color colorPurple = new Color(0.659f, 0.208f, 0.949f);  // #A835F2

        [Header("Audio & FX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip passSuccessSound;
        [SerializeField] private AudioClip barrierHitSound;
        [SerializeField] private AudioClip gateOpenSound;
        [SerializeField] private ParticleSystem successParticles;

        public BangunRuangType TargetShape => targetShape;
        public int CorrectLane => correctLane;
        public GateQuestionMode QuestionMode => questionMode;
        public BangunRuangType[] LaneShapes => laneShapes;
        public bool IsOpen => isOpen;
        public CurvedPathTrack AssociatedTrack { get => associatedTrack; set => associatedTrack = value; }
        public float TrackProgressOnTrack { get => trackProgressOnTrack; set => trackProgressOnTrack = Mathf.Clamp01(value); }

        private readonly BangunRuangFloatingVisual[] _floatingVisuals = new BangunRuangFloatingVisual[3];
        private readonly HashSet<CapsulePodVehicle> _passedVehicles = new HashSet<CapsulePodVehicle>();
        private MaterialPropertyBlock _propBlock;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            _propBlock = new MaterialPropertyBlock();
            CacheFloatingVisuals();
            ApplyVisualState();
        }

        private void OnEnable()
        {
            _passedVehicles.Clear();
            ApplyVisualState();
        }

        public void CacheFloatingVisuals()
        {
            for (int i = 0; i < 3; i++)
            {
                if (shapeMountPoints != null && i < shapeMountPoints.Length && shapeMountPoints[i] != null)
                {
                    _floatingVisuals[i] = shapeMountPoints[i].GetComponentInChildren<BangunRuangFloatingVisual>(true);
                }
            }
        }

        /// <summary>
        /// Mengatur apakah gerbang terbuka atau tertutup via tombol ground slam partner.
        /// </summary>
        public void SetGateOpenByButton(bool open)
        {
            if (isOpen == open) return;
            isOpen = open;

            if (isOpen && audioSource != null && gateOpenSound != null)
            {
                audioSource.PlayOneShot(gateOpenSound);
            }

            ApplyVisualState();
        }

        /// <summary>
        /// Mengatur ulang soal, lajur benar, dan variasi bentuk bangun ruang secara dinamis.
        /// </summary>
        public void ConfigureGate(BangunRuangType target, int safeLane, BangunRuangType distractor1, BangunRuangType distractor2, GateQuestionMode mode)
        {
            targetShape = target;
            correctLane = Mathf.Clamp(safeLane, 0, 2);
            questionMode = mode;
            isOpen = false; // Selalu tertutup secara default sampai ditekan tombolnya

            laneShapes = new BangunRuangType[3];
            laneShapes[correctLane] = targetShape;

            int dIndex = 0;
            BangunRuangType[] distractors = new BangunRuangType[] { distractor1, distractor2 };
            for (int i = 0; i < 3; i++)
            {
                if (i != correctLane)
                {
                    laneShapes[i] = distractors[Mathf.Clamp(dIndex, 0, 1)];
                    dIndex++;
                }
            }

            _passedVehicles.Clear();
            ApplyVisualState();
        }

        public void ApplyVisualState()
        {
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();

            // 1. Perbarui teks billboard TextMeshPro
            if (questionText != null)
            {
                string statusHint = isOpen ? "<color=#89F336>[TERBUKA / AMAN]</color>" : "<color=#F23598>[TERTUTUP - TEKAN TOMBOL]</color>";
                if (questionMode == GateQuestionMode.Characteristic)
                {
                    questionText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(colorLime)}>PETUNJUK:</color>\n<size=75%>{BangunRuangMetadata.GetCharacteristicClue(targetShape)}</size>\n<size=60%>{statusHint}</size>";
                }
                else
                {
                    questionText.text = $"LEWATI: <color=#{ColorUtility.ToHtmlStringRGB(colorLime)}>{BangunRuangMetadata.GetIndonesianName(targetShape)}</color>\n<size=65%>{statusHint}</size>";
                }
            }

            // 2. Perbarui tampilan 3 lajur
            for (int i = 0; i < 3; i++)
            {
                bool isCorrectLane = (i == correctLane);
                bool laneIsPassable = isCorrectLane && isOpen;

                // Barikade & collider
                if (hazardBarriers != null && i < hazardBarriers.Length && hazardBarriers[i] != null)
                {
                    hazardBarriers[i].SetActive(!laneIsPassable);
                }
                if (hazardTriggers != null && i < hazardTriggers.Length && hazardTriggers[i] != null)
                {
                    hazardTriggers[i].enabled = !laneIsPassable;
                }

                // Warna arch
                if (archRenderers != null && i < archRenderers.Length && archRenderers[i] != null)
                {
                    Color targetColor = laneIsPassable ? colorLime : colorPink;
                    archRenderers[i].GetPropertyBlock(_propBlock);
                    _propBlock.SetColor("_BaseColor", targetColor);
                    _propBlock.SetColor("_Color", targetColor);
                    _propBlock.SetColor("_EmissionColor", targetColor * (laneIsPassable ? 0.75f : 0.4f));
                    archRenderers[i].SetPropertyBlock(_propBlock);
                }

                // Model bangun ruang visual
                if (_floatingVisuals[i] != null)
                {
                    _floatingVisuals[i].ShapeType = laneShapes[i];
                    if (laneIsPassable)
                    {
                        _floatingVisuals[i].SetHighlightSafe();
                    }
                    else
                    {
                        _floatingVisuals[i].SetHighlightHazard();
                    }
                }
            }
        }

        private void Update()
        {
            CheckVehiclesProximity();
        }

        private void CheckVehiclesProximity()
        {
            var manager = Chapter2CapsuleRideManager.Instance;
            if (manager == null) return;

            CheckSingleVehicle(manager.Pod1);
            CheckSingleVehicle(manager.Pod2);
        }

        private void CheckSingleVehicle(CapsulePodVehicle pod)
        {
            if (pod == null || !pod.IsMounted) return;
            if (_passedVehicles.Contains(pod)) return;
            if (associatedTrack != null && pod.Track != null && pod.Track != associatedTrack) return;

            Vector3 localPodPos = transform.InverseTransformPoint(pod.transform.position);

            // Hanya deteksi kendaraan yang berada dalam koridor selebar gerbang (-4.5m s/d +4.5m X, -3.5m s/d +3.5m Y, dan -1.6m s/d +1.6m Z)
            if (Mathf.Abs(localPodPos.x) < 4.5f && Mathf.Abs(localPodPos.z) < 1.6f && Mathf.Abs(localPodPos.y) < 3.5f)
            {
                int currentPodLane = pod.CurrentLane;

                // Jika lajur benar dan gerbang sudah dibuka oleh partner via tombol slam
                if (currentPodLane == correctLane && isOpen)
                {
                    _passedVehicles.Add(pod);
                    PlaySafePassFX(pod.transform.position);
                }
                else
                {
                    // Menabrak rintangan tertutup atau lajur salah
                    _passedVehicles.Add(pod);
                    HandleCrash(pod);
                }
            }
        }

        private void HandleCrash(CapsulePodVehicle pod)
        {
            string reason = (pod.CurrentLane == correctLane && !isOpen)
                ? $"Gerbang '{targetShape}' masih TERTUTUP (Partner belum menekan tombol slam!)"
                : $"Lajur salah '{laneShapes[pod.CurrentLane]}' (Target yang benar: {targetShape})";

            Debug.LogWarning($"<color=red>[BangunRuangGateRow]</color> TABRAKAN! {reason}");

            if (audioSource != null && barrierHitSound != null)
            {
                audioSource.PlayOneShot(barrierHitSound);
            }

            pod.Crash();
            Chapter2CapsuleRideManager.Instance?.OnPodCrash(pod);
        }

        private void PlaySafePassFX(Vector3 pos)
        {
            if (audioSource != null && passSuccessSound != null)
            {
                audioSource.PlayOneShot(passSuccessSound);
            }
            if (successParticles != null)
            {
                successParticles.transform.position = pos;
                successParticles.Play();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            var pod = other.GetComponent<CapsulePodVehicle>() ?? other.GetComponentInParent<CapsulePodVehicle>();
            if (pod != null && pod.IsMounted && !_passedVehicles.Contains(pod))
            {
                if (pod.CurrentLane == correctLane && isOpen)
                {
                    _passedVehicles.Add(pod);
                    PlaySafePassFX(pod.transform.position);
                }
                else
                {
                    _passedVehicles.Add(pod);
                    HandleCrash(pod);
                }
            }
        }

        public void AssignReferences(
            Transform[] containers,
            Transform[] mounts,
            GameObject[] barriers,
            Collider[] triggers,
            Renderer[] renderers,
            TMP_Text billboardText)
        {
            laneContainers = containers;
            shapeMountPoints = mounts;
            hazardBarriers = barriers;
            hazardTriggers = triggers;
            archRenderers = renderers;
            questionText = billboardText;
            CacheFloatingVisuals();
        }
    }
}
