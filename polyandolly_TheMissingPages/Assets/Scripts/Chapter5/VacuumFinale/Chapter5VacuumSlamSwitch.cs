using System.Collections;
using UnityEngine;
using PolyAndOlly.Cameras;
using PolyAndOlly.Lobby;
using PolyAndOlly.Puzzle;
using PolyAndOlly.UI;
using Chapter4.AreaPerimeter;

namespace Chapter5.VacuumFinale
{
    /// <summary>
    /// Saklar Daya ON/OFF Mesin Vacuum Kardus yang dioperasikan dengan mekanik Dash Kebawah (PlayerSlam).
    /// Membungkus SlamButton agar:
    /// - Ditolak bila Menara Kincir Utama belum selesai mengalirkan daya via kabel.
    /// - Menyalakan Vacuum (Merah -> Hijau Menyala) saat di-Slam pertama kali.
    /// - Mematikan Vacuum & mengeluarkan Kertas Ajaib dari moncong depan saat di-Slam kembali sesudah kertas tersedot!
    /// </summary>
    [RequireComponent(typeof(SlamButton))]
    public class Chapter5VacuumSlamSwitch : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SlamButton slamButton;
        [SerializeField] private Chapter5VacuumController vacuumController;
        [SerializeField] private Renderer capRenderer;
        [SerializeField] private Light statusLight;
        [SerializeField] private Material capOffRedMaterial;
        [SerializeField] private Material capOnGreenMaterial;
        [SerializeField] private Material capCapturePulseMaterial;

        private AudioSource _audioSource;

        public SlamButton SlamButtonComponent => slamButton;

        public void ConfigureSwitch(
            Chapter5VacuumController vacuum,
            Renderer capMeshRenderer,
            Light lightComp,
            Material offRedMat,
            Material onGreenMat,
            Material capturePulseMat)
        {
            vacuumController = vacuum;
            capRenderer = capMeshRenderer;
            statusLight = lightComp;
            capOffRedMaterial = offRedMat;
            capOnGreenMaterial = onGreenMat;
            capCapturePulseMaterial = capturePulseMat;
        }

        private void Awake()
        {
            if (slamButton == null) slamButton = GetComponent<SlamButton>();
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0.5f;
            }

            if (slamButton != null)
            {
                // Strictly Dash Kebawah (PlayerSlam), repeatable toggle with quick auto-pop reset
                slamButton.AllowStepActivation = false;
                slamButton.ConfigureBehavior(oneTime: false, enableAutoReset: true, delay: 0.65f);
                slamButton.OnButtonPressed.RemoveListener(HandleButtonSlammed);
                slamButton.OnButtonPressed.AddListener(HandleButtonSlammed);
            }
        }

        private void OnDestroy()
        {
            if (slamButton != null)
            {
                slamButton.OnButtonPressed.RemoveListener(HandleButtonSlammed);
            }
        }

        private void Start()
        {
            RefreshVisualState();
        }

        private void Update()
        {
            if (vacuumController == null) return;

            // Denyut berkedip saat Kertas Ajaib sudah tersedot agar pemain langsung tahu harus Dash Kebawah mematikan Vacuum!
            if (vacuumController.State == VacuumClimaxState.PaperCapturedInside && statusLight != null)
            {
                statusLight.enabled = true;
                statusLight.color = new Color(1f, 0.85f, 0.22f);
                statusLight.intensity = 2.6f + 1.8f * Mathf.Abs(Mathf.Sin(Time.time * 6.0f));
            }
        }

        private void HandleButtonSlammed()
        {
            if (vacuumController == null) return;

            if (vacuumController.State == VacuumClimaxState.Unpowered)
            {
                Debug.Log("<color=orange>[Chapter5VacuumSlamSwitch]</color> Tombol Slam ditekan sebelum Menara Kincir aktif!");
                if (_audioSource != null)
                {
                    AudioClip err = Chapter4AudioSynth.GetChalkWrongClip();
                    if (err != null) _audioSource.PlayOneShot(err, 0.7f);
                }
                PulseCameraShake(0.14f);
                return;
            }

            if (vacuumController.State == VacuumClimaxState.PaperEjectedReady ||
                vacuumController.State == VacuumClimaxState.Completed)
            {
                return;
            }

            vacuumController.TogglePowerFromSlam();
            PulseCameraShake(0.28f);
            RefreshVisualState();
        }

        public void RefreshVisualState()
        {
            if (vacuumController == null) return;

            VacuumClimaxState state = vacuumController.State;
            switch (state)
            {
                case VacuumClimaxState.Unpowered:
                    SetCapMaterial(capOffRedMaterial);
                    if (statusLight != null) statusLight.enabled = false;
                    break;

                case VacuumClimaxState.PoweredOff:
                    SetCapMaterial(capOffRedMaterial);
                    if (statusLight != null)
                    {
                        statusLight.enabled = true;
                        statusLight.color = new Color(1f, 0.28f, 0.20f);
                        statusLight.intensity = 2.0f;
                    }
                    break;

                case VacuumClimaxState.ActiveSuction:
                    SetCapMaterial(capOnGreenMaterial);
                    if (statusLight != null)
                    {
                        statusLight.enabled = true;
                        statusLight.color = new Color(0.25f, 0.96f, 0.42f);
                        statusLight.intensity = 2.8f;
                    }
                    break;

                case VacuumClimaxState.PaperCapturedInside:
                    SetCapMaterial(capCapturePulseMaterial != null ? capCapturePulseMaterial : capOnGreenMaterial);
                    if (statusLight != null)
                    {
                        statusLight.enabled = true;
                        statusLight.color = new Color(1f, 0.85f, 0.22f);
                        statusLight.intensity = 3.6f;
                    }
                    break;

                case VacuumClimaxState.PaperEjectedReady:
                case VacuumClimaxState.Completed:
                    SetCapMaterial(capOffRedMaterial);
                    if (statusLight != null) statusLight.enabled = false;
                    break;
            }
        }

        private void SetCapMaterial(Material mat)
        {
            if (capRenderer != null && mat != null)
            {
                capRenderer.sharedMaterial = mat;
            }
        }

        private void PulseCameraShake(float trauma)
        {
            var cams = FindObjectsByType<CameraController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null) cams[i].AddShakeTrauma(trauma);
            }
        }
    }
}
