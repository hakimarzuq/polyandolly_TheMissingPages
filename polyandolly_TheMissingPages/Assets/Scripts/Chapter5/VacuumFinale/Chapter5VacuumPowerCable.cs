using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Chapter4.AreaPerimeter;

namespace Chapter5.VacuumFinale
{
    /// <summary>
    /// Kabel daya penghubung dari Menara Kincir Utama (Plot_Phase3_CylinderSilo) menuju
    /// soket kabel Mesin Vacuum Kardus (PowerCable_AttachPoint).
    /// Saat Fase 3 selesai, bola energi keemasan melaju sepanjang segmen kabel dan mengaktifkan Vacuum!
    /// </summary>
    public class Chapter5VacuumPowerCable : MonoBehaviour
    {
        [Header("Cable Visual References")]
        [SerializeField] private List<Renderer> cableSegmentRenderers = new List<Renderer>();
        [SerializeField] private List<Transform> energyPulseNodes = new List<Transform>();
        [SerializeField] private List<Vector3> worldWaypoints = new List<Vector3>();
        [SerializeField] private Material unpoweredCableMat;
        [SerializeField] private Material poweredCableMat;
        [SerializeField] private Light vacuumSocketGlowLight;

        [Header("Style & Animation")]
        [SerializeField] private bool plainBlackCableStyle = true;
        [SerializeField] private float surgeDuration = 1.35f;
        [SerializeField] private float ambientPulseSpeed = 0.65f;

        private bool _isPowered = false;
        private bool _isSurging = false;
        private AudioSource _audioSource;

        public bool IsPowered => _isPowered;

        public void ConfigureCable(
            List<Renderer> segmentRenderers,
            List<Transform> pulseNodes,
            List<Vector3> waypoints,
            Material unpoweredMat,
            Material poweredMat,
            Light socketGlow = null)
        {
            cableSegmentRenderers = segmentRenderers ?? new List<Renderer>();
            energyPulseNodes = pulseNodes ?? new List<Transform>();
            worldWaypoints = waypoints ?? new List<Vector3>();
            unpoweredCableMat = unpoweredMat;
            poweredCableMat = poweredMat;
            vacuumSocketGlowLight = socketGlow;
        }

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0.4f;
            }
            SetInitialUnpoweredVisual();
        }

        public void SetInitialUnpoweredVisual()
        {
            _isPowered = false;
            _isSurging = false;
            ApplyCableMaterial(unpoweredCableMat);
            for (int i = 0; i < energyPulseNodes.Count; i++)
            {
                if (energyPulseNodes[i] != null) energyPulseNodes[i].gameObject.SetActive(false);
            }
            if (vacuumSocketGlowLight != null) vacuumSocketGlowLight.enabled = false;
        }

        /// <summary>
        /// Helper khusus Edit Mode Inspect & Polish untuk meninjau jalur kabel & 4 bola energi.
        /// Saat Play Mode dimulai, Awake() tetap memanggil SetInitialUnpoweredVisual().
        /// </summary>
        public void ApplyEditModePreview(bool powered)
        {
            if (!powered || plainBlackCableStyle)
            {
                SetInitialUnpoweredVisual();
                return;
            }

            ApplyCableMaterial(poweredCableMat != null ? poweredCableMat : unpoweredCableMat);
            for (int i = 0; i < energyPulseNodes.Count; i++)
            {
                Transform node = energyPulseNodes[i];
                if (node == null) continue;
                node.gameObject.SetActive(true);
                float u = (i + 1f) / (energyPulseNodes.Count + 1f);
                node.position = SampleCablePoint(u) + Vector3.up * 0.14f;
                node.localScale = Vector3.one * 0.24f;
            }
            if (vacuumSocketGlowLight != null) vacuumSocketGlowLight.enabled = true;
        }

        public void ActivatePowerFlow(Action onPowerArrived = null)
        {
            if (_isPowered || _isSurging)
            {
                onPowerArrived?.Invoke();
                return;
            }

            StartCoroutine(PowerSurgeRoutine(onPowerArrived));
        }

        private IEnumerator PowerSurgeRoutine(Action onPowerArrived)
        {
            _isSurging = true;
            Debug.Log("<color=yellow>[Chapter5VacuumPowerCable]</color> Energi dari Menara Kincir mulai mengalir melalui kabel menuju Mesin Vacuum!");

            if (Application.isPlaying && PolyAndOlly.Audio.AudioManager.Library?.ch5CablePowerSurge != null)
            {
                PolyAndOlly.Audio.AudioManager.Library.ch5CablePowerSurge.PlayAt(transform.position, 0.92f);
            }
            else if (_audioSource != null)
            {
                AudioClip clip = Chapter4AudioSynth.GetChalkSuccessClip();
                if (clip != null) _audioSource.PlayOneShot(clip, 0.7f);
            }

            if (plainBlackCableStyle)
            {
                // Gaya kabel hitam polos: tetap pertahankan warna hitam tanpa bola cahaya, beri jeda singkat lalu aktifkan Vacuum
                ApplyCableMaterial(unpoweredCableMat);
                yield return new WaitForSeconds(0.45f);
                _isSurging = false;
                _isPowered = true;
                Debug.Log("<color=green>[Chapter5VacuumPowerCable]</color> Daya dari Menara Kincir mengalir lewat kabel hitam polos ke Mesin Vacuum!");
                onPowerArrived?.Invoke();
                yield break;
            }

            for (int i = 0; i < energyPulseNodes.Count; i++)
            {
                if (energyPulseNodes[i] != null) energyPulseNodes[i].gameObject.SetActive(true);
            }

            int segCount = cableSegmentRenderers.Count;
            float elapsed = 0f;
            while (elapsed < surgeDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / surgeDuration);

                // Nyalakan segmen kabel secara berurutan dari Kincir -> Vacuum
                if (poweredCableMat != null && segCount > 0)
                {
                    int litCount = Mathf.Clamp(Mathf.CeilToInt(u * segCount), 0, segCount);
                    for (int s = 0; s < litCount; s++)
                    {
                        if (cableSegmentRenderers[s] != null)
                        {
                            cableSegmentRenderers[s].sharedMaterial = poweredCableMat;
                        }
                    }
                }

                // Gerakkan simpul cahaya energi meluncur mulus sepanjang kurva kabel
                for (int i = 0; i < energyPulseNodes.Count; i++)
                {
                    Transform node = energyPulseNodes[i];
                    if (node == null) continue;
                    float localU = Mathf.Clamp01(u - i * 0.14f);
                    node.position = SampleCablePoint(localU) + Vector3.up * 0.14f;
                    float pulseScale = 0.24f + 0.10f * Mathf.Sin(Time.time * 18f + i * 2f);
                    node.localScale = Vector3.one * pulseScale;
                }

                yield return null;
            }

            ApplyCableMaterial(poweredCableMat);
            if (vacuumSocketGlowLight != null) vacuumSocketGlowLight.enabled = true;
            _isSurging = false;
            _isPowered = true;

            Debug.Log("<color=green>[Chapter5VacuumPowerCable]</color> Daya listrik tiba di Mesin Vacuum Kardus! Tombol Dash Kebawah ON/OFF kini aktif!");
            onPowerArrived?.Invoke();
        }

        private void Update()
        {
            if (plainBlackCableStyle || !_isPowered || worldWaypoints == null || worldWaypoints.Count < 2) return;

            // Aliran energi kontinu yang menandakan kabel sedang dialiri tenaga kincir angin
            for (int i = 0; i < energyPulseNodes.Count; i++)
            {
                Transform node = energyPulseNodes[i];
                if (node == null) continue;
                if (!node.gameObject.activeSelf) node.gameObject.SetActive(true);
                float u = Mathf.Repeat(Time.time * ambientPulseSpeed + i / (float)Mathf.Max(1, energyPulseNodes.Count), 1f);
                node.position = SampleCablePoint(u) + Vector3.up * 0.14f;
                float s = 0.19f + 0.05f * Mathf.Sin(Time.time * 10f + i);
                node.localScale = Vector3.one * s;
            }
        }

        private void ApplyCableMaterial(Material mat)
        {
            if (mat == null) return;
            for (int i = 0; i < cableSegmentRenderers.Count; i++)
            {
                if (cableSegmentRenderers[i] != null)
                    cableSegmentRenderers[i].sharedMaterial = mat;
            }
        }

        private Vector3 SampleCablePoint(float u)
        {
            if (worldWaypoints == null || worldWaypoints.Count == 0) return transform.position;
            if (worldWaypoints.Count == 1) return worldWaypoints[0];

            float scaled = Mathf.Clamp01(u) * (worldWaypoints.Count - 1);
            int idx = Mathf.Min(worldWaypoints.Count - 2, Mathf.FloorToInt(scaled));
            float frac = scaled - idx;
            return Vector3.Lerp(worldWaypoints[idx], worldWaypoints[idx + 1], frac);
        }
    }
}
