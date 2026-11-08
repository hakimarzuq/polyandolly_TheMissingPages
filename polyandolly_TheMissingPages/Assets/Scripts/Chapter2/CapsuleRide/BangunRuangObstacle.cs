using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Chapter3.CapsuleRide;

namespace Chapter2.CapsuleRide
{
    /// <summary>
    /// Rintangan Bangun Ruang 3D Melayang Simpel di atas rel 3 lajur.
    /// Tanpa gapura/portal besar. Model 3D langsung melayang di atas jalur rel:
    /// - Posisi Normal (Blocking): Melayang di ketinggian Y ~1.35m menghalangi lajur. Kapsul yang menabrak akan crash & respawn.
    /// - Posisi Terangkat (Lifted): Saat tombol di-slam oleh partner di stasiun, objek terbang tinggi ke udara (Y ~6.5m)
    ///   sehingga kapsul dapat meluncur bebas di bawahnya tanpa tabrakan.
    /// - Torus: Rintangan tetap (Fixed Obstacle) tanpa tombol, tidak bisa diangkat sehingga pemain wajib pindah lajur.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class BangunRuangObstacle : MonoBehaviour
    {
        [Header("Shape & Lane Config")]
        [SerializeField] private BangunRuangType shapeType = BangunRuangType.Kubus;
        [Range(0, 2)]
        [SerializeField] private int laneIndex = 1; // 0 = Kiri, 1 = Tengah, 2 = Kanan
        [Range(0f, 1f)]
        [SerializeField] private float trackProgress = 0f;
        [SerializeField] private CurvedPathTrack associatedTrack;
        [SerializeField] private bool isFixedObstacle = false; // True untuk Torus

        [Header("Hover & Lift Heights")]
        [SerializeField] private float blockingHeight = 1.35f; // Ketinggian saat menutupi jalur
        [SerializeField] private float liftedHeight = 6.5f;    // Ketinggian saat tombol di-slam
        [SerializeField] private float liftSpeed = 14f;
        [SerializeField] private bool isLifted = false;

        [Header("Floating Visual Bobbing")]
        [SerializeField] private Transform modelContainer;
        [SerializeField] private float bobAmplitude = 0.18f;
        [SerializeField] private float bobSpeed = 2.5f;
        [SerializeField] private float rotateSpeed = 25f;

        [Header("Colors (Palette)")]
        [SerializeField] private Color colorLime = new Color(0.537f, 0.953f, 0.212f);    // #89F336
        [SerializeField] private Color colorPink = new Color(0.949f, 0.208f, 0.596f);    // #F23598
        [SerializeField] private Color colorPurple = new Color(0.659f, 0.208f, 0.949f);  // #A835F2

        [Header("Audio & FX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip liftUpSound;
        [SerializeField] private AudioClip safePassSound;
        [SerializeField] private AudioClip crashSound;
        [SerializeField] private ParticleSystem auraFX;

        [Header("World UI Label (Optional)")]
        [SerializeField] private TMP_Text nameLabel;

        public BangunRuangType ShapeType => shapeType;
        public int LaneIndex => laneIndex;
        public float TrackProgress => trackProgress;
        public CurvedPathTrack AssociatedTrack { get => associatedTrack; set => associatedTrack = value; }
        public bool IsFixedObstacle => isFixedObstacle;
        public bool IsLifted => isLifted;
        public float CurrentHeight => _currentHeight;

        private float _currentHeight;
        private Vector3 _baseTrackPosition;
        private Quaternion _baseTrackRotation;
        private readonly HashSet<CapsulePodVehicle> _passedVehicles = new HashSet<CapsulePodVehicle>();
        private Renderer[] _modelRenderers;
        private MaterialPropertyBlock _propBlock;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            _propBlock = new MaterialPropertyBlock();

            if (shapeType == BangunRuangType.Torus)
            {
                isFixedObstacle = true;
            }

            _currentHeight = blockingHeight;
            SnapToTrack();
            CacheRenderers();
            UpdateVisualColor();
        }

        private void OnEnable()
        {
            _passedVehicles.Clear();
            _currentHeight = isLifted ? liftedHeight : blockingHeight;
            SnapToTrack();
            UpdateVisualColor();
        }

        public void Configure(BangunRuangType shape, int lane, float progress, CurvedPathTrack track)
        {
            shapeType = shape;
            laneIndex = Mathf.Clamp(lane, 0, 2);
            trackProgress = Mathf.Clamp01(progress);
            associatedTrack = track;
            isFixedObstacle = (shape == BangunRuangType.Torus);
            isLifted = false;
            _currentHeight = blockingHeight;

            SnapToTrack();
            CacheRenderers();
            UpdateVisualColor();
            UpdateLabel();
        }

        public void SnapToTrack()
        {
            if (associatedTrack == null) return;

            _baseTrackPosition = associatedTrack.GetPointOnTrack(trackProgress, laneIndex, out Vector3 forwardDir);
            if (forwardDir != Vector3.zero)
            {
                _baseTrackRotation = Quaternion.LookRotation(forwardDir, Vector3.up);
            }
            else
            {
                _baseTrackRotation = Quaternion.identity;
            }

            transform.position = _baseTrackPosition + Vector3.up * _currentHeight;
            transform.rotation = _baseTrackRotation;
        }

        private void CacheRenderers()
        {
            if (modelContainer != null)
            {
                _modelRenderers = modelContainer.GetComponentsInChildren<Renderer>(true);
            }
            else
            {
                _modelRenderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        public void SetLifted(bool lifted)
        {
            if (isFixedObstacle) return; // Torus tidak bisa diangkat!
            if (isLifted == lifted) return;

            isLifted = lifted;

            if (isLifted && audioSource != null && liftUpSound != null)
            {
                audioSource.PlayOneShot(liftUpSound);
            }

            UpdateVisualColor();
            UpdateLabel();
        }

        private void Update()
        {
            // 1. Interpolasi ketinggian halus (blockingHeight <-> liftedHeight)
            float targetHeight = isLifted ? liftedHeight : blockingHeight;
            _currentHeight = Mathf.MoveTowards(_currentHeight, targetHeight, Time.deltaTime * liftSpeed);

            // 2. Animasi bobbing & rotasi halus model
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = _baseTrackPosition + Vector3.up * (_currentHeight + bob);

            if (modelContainer != null)
            {
                modelContainer.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.Self);
            }

            // 3. Deteksi tabrakan kendaraan kapsul yang melintas
            CheckCapsuleProximity();
        }

        private void CheckCapsuleProximity()
        {
            var manager = Chapter2CapsuleRideManager.Instance;
            if (manager == null) return;

            CheckSinglePod(manager.Pod1);
            CheckSinglePod(manager.Pod2);
        }

        private void CheckSinglePod(CapsulePodVehicle pod)
        {
            if (pod == null || !pod.IsMounted) return;
            if (_passedVehicles.Contains(pod)) return;
            if (associatedTrack != null && pod.Track != null && pod.Track != associatedTrack) return;

            // Hitung jarak longitudinal di sepanjang rel
            Vector3 diff = pod.transform.position - _baseTrackPosition;
            float distSq = diff.sqrMagnitude;

            // Jika kapsul berada dalam radius 2.0 meter dari rintangan
            if (distSq < 4.0f)
            {
                int podLane = pod.CurrentLane;

                // Jika kapsul berada di lajur yang sama dengan rintangan ini
                if (podLane == laneIndex)
                {
                    // Cek apakah objek sudah terangkat cukup tinggi (>= 2.5m)
                    if (_currentHeight >= 2.5f)
                    {
                        // Kapsul meluncur aman di bawah objek yang terbang tinggi!
                        _passedVehicles.Add(pod);
                        PlaySafePassFX();
                    }
                    else
                    {
                        // Kapsul menabrak objek yang masih melayang di bawah!
                        _passedVehicles.Add(pod);
                        HandleCrash(pod);
                    }
                }
                else
                {
                    // Kapsul berada di lajur lain (berhasil mengelak / pindah jalur)
                    _passedVehicles.Add(pod);
                }
            }
        }

        private void HandleCrash(CapsulePodVehicle pod)
        {
            string obstacleDesc = isFixedObstacle
                ? $"TORUS (Rintangan Tetap - Anda harus pindah jalur!)"
                : $"{BangunRuangMetadata.GetIndonesianName(shapeType)} (Masih di bawah - partner belum slam tombol!)";

            Debug.LogWarning($"<color=red>[BangunRuangObstacle]</color> TABRAKAN! Menabrak {obstacleDesc} di Lajur {laneIndex}!");

            if (audioSource != null && crashSound != null)
            {
                audioSource.PlayOneShot(crashSound);
            }

            pod.Crash();
            Chapter2CapsuleRideManager.Instance?.OnPodCrash(pod);
        }

        private void PlaySafePassFX()
        {
            if (audioSource != null && safePassSound != null)
            {
                audioSource.PlayOneShot(safePassSound);
            }
            if (auraFX != null)
            {
                auraFX.Play();
            }
        }

        public void UpdateVisualColor()
        {
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
            if (_modelRenderers == null || _modelRenderers.Length == 0) CacheRenderers();

            Color targetColor;
            if (isFixedObstacle)
            {
                targetColor = colorPurple; // Torus ungu khas rintangan tetap
            }
            else
            {
                targetColor = isLifted ? colorLime : colorPink;
            }

            foreach (var rend in _modelRenderers)
            {
                if (rend == null) continue;
                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", targetColor);
                _propBlock.SetColor("_Color", targetColor);
                _propBlock.SetColor("_EmissionColor", targetColor * (isLifted ? 0.75f : 0.4f));
                rend.SetPropertyBlock(_propBlock);
            }
        }

        public void UpdateLabel()
        {
            if (nameLabel == null) return;

            string idName = BangunRuangMetadata.GetIndonesianName(shapeType);
            if (isFixedObstacle)
            {
                nameLabel.text = $"<color=#A835F2><b>{idName}</b></color>\n<size=65%><color=#F23598>[RINTANGAN TETAP - GESER LAJUR]</color></size>";
            }
            else
            {
                string status = isLifted ? "<color=#89F336>[TERBANG / AMAN]</color>" : "<color=#F23598>[DI JALUR - SLAM TOMBOL]</color>";
                nameLabel.text = $"<b>{idName}</b>\n<size=65%>{status}</size>";
            }
        }

        public void SetModelContainer(Transform container)
        {
            modelContainer = container;
            CacheRenderers();
            UpdateVisualColor();
        }

        public void SetNameLabel(TMP_Text label)
        {
            nameLabel = label;
            UpdateLabel();
        }
    }
}
