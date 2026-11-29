using TMPro;
using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Mengelola Gerbang Pertemuan di ujung kedua gua tutorial Chapter 1.
    /// Kedua gerbang dan sekat tengah baru terbuka setelah Poly dan Olly sama-sama
    /// menuntaskan totem tutorial di gua masing-masing (2/2).
    /// </summary>
    public class ReunionGateController : MonoBehaviour
    {
        [Header("Doors & Separating Wall")]
        [SerializeField] private Transform polyDoor;
        [SerializeField] private Transform ollyDoor;
        [SerializeField] private Transform centerDividerWall;
        [SerializeField] private Vector3 doorOpenLocalOffset = new Vector3(0f, -4.6f, 0f);
        [SerializeField] private Vector3 dividerOpenLocalOffset = new Vector3(0f, -5.0f, 0f);
        [SerializeField] private float openSpeed = 3.2f;

        [Header("Status Indicators")]
        [SerializeField] private Renderer polyStatusCrystal;
        [SerializeField] private Renderer ollyStatusCrystal;
        [SerializeField] private TextMeshPro statusLabel;

        [SerializeField] private bool _polyCompleted = false;
        [SerializeField] private bool _ollyCompleted = false;
        [SerializeField] private bool _isOpened = false;

        private Vector3 _polyClosedLocal;
        private Vector3 _ollyClosedLocal;
        private Vector3 _dividerClosedLocal;
        private float _openRatio = 0f;
        private bool _collidersDisabled = false;

        public bool IsPolyCompleted => _polyCompleted;
        public bool IsOllyCompleted => _ollyCompleted;
        public bool IsOpened => _isOpened;

        public void Configure(
            Transform leftDoor,
            Transform rightDoor,
            Transform dividerWall,
            Renderer leftCrystal,
            Renderer rightCrystal,
            TextMeshPro label)
        {
            polyDoor = leftDoor;
            ollyDoor = rightDoor;
            centerDividerWall = dividerWall;
            polyStatusCrystal = leftCrystal;
            ollyStatusCrystal = rightCrystal;
            statusLabel = label;

            CacheInitialPositions();
            RefreshVisuals();
        }

        private void Awake()
        {
            CacheInitialPositions();
            RefreshVisuals();
        }

        private void CacheInitialPositions()
        {
            if (polyDoor != null) _polyClosedLocal = polyDoor.localPosition;
            if (ollyDoor != null) _ollyClosedLocal = ollyDoor.localPosition;
            if (centerDividerWall != null) _dividerClosedLocal = centerDividerWall.localPosition;
        }

        public void NotifyPolyTutorialComplete()
        {
            if (_polyCompleted) return;
            _polyCompleted = true;
            CheckBothCompleted();
        }

        public void NotifyOllyTutorialComplete()
        {
            if (_ollyCompleted) return;
            _ollyCompleted = true;
            CheckBothCompleted();
        }

        private void CheckBothCompleted()
        {
            if (_polyCompleted && _ollyCompleted && !_isOpened)
            {
                _isOpened = true;
                PlayGateOpenChime();
                Debug.Log("<color=green>[ReunionGate]</color> Kedua tutorial gua selesai (2/2)! Gerbang pertemuan terbuka!");
            }
            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            Color readyColor = new Color(0.22f, 0.98f, 0.42f);
            Color waitColor = new Color(1.0f, 0.25f, 0.25f);

            SetCrystalColor(polyStatusCrystal, _polyCompleted ? readyColor : waitColor);
            SetCrystalColor(ollyStatusCrystal, _ollyCompleted ? readyColor : waitColor);

            if (statusLabel != null)
            {
                if (_isOpened)
                {
                    statusLabel.text = "<color=#7CFF6B>GERBANG PERTEMUAN TERBUKA (2/2)!</color>\n<size=65%>Maju ke depan untuk berkumpul kembali!</size>";
                }
                else if (_polyCompleted && !_ollyCompleted)
                {
                    statusLabel.text = "<b>GERBANG PERTEMUAN (1/2)</b>\n<size=65%><color=#7CFF6B>Poly Siap!</color> Menunggu Olly menyelesaikan gua...</size>";
                }
                else if (!_polyCompleted && _ollyCompleted)
                {
                    statusLabel.text = "<b>GERBANG PERTEMUAN (1/2)</b>\n<size=65%><color=#7CFF6B>Olly Siap!</color> Menunggu Poly menyelesaikan gua...</size>";
                }
                else
                {
                    statusLabel.text = "<b>GERBANG PERTEMUAN (0/2)</b>\n<size=65%>Tuntaskan tutorial gua masing-masing untuk membuka gerbang!</size>";
                }
            }
        }

        private static void SetCrystalColor(Renderer rend, Color col)
        {
            if (rend == null) return;
            Material m = Application.isPlaying ? rend.material : rend.sharedMaterial;
            if (m != null)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                m.color = col;
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", col * 1.4f);
                }
            }
        }

        private void Update()
        {
            if (!_isOpened) return;

            _openRatio = Mathf.MoveTowards(_openRatio, 1f, Time.deltaTime * openSpeed * 0.35f);

            if (polyDoor != null)
                polyDoor.localPosition = Vector3.Lerp(_polyClosedLocal, _polyClosedLocal + doorOpenLocalOffset, _openRatio);
            if (ollyDoor != null)
                ollyDoor.localPosition = Vector3.Lerp(_ollyClosedLocal, _ollyClosedLocal + doorOpenLocalOffset, _openRatio);
            if (centerDividerWall != null)
                centerDividerWall.localPosition = Vector3.Lerp(_dividerClosedLocal, _dividerClosedLocal + dividerOpenLocalOffset, _openRatio);

            if (!_collidersDisabled && _openRatio >= 0.65f)
            {
                _collidersDisabled = true;
                DisableDoorColliders(polyDoor);
                DisableDoorColliders(ollyDoor);
                DisableDoorColliders(centerDividerWall);
            }
        }

        private static void DisableDoorColliders(Transform t)
        {
            if (t == null) return;
            foreach (var c in t.GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }
        }

        private void PlayGateOpenChime()
        {
            if (!Application.isPlaying) return;
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.ch1ReunionGateOpen != null)
            {
                PolyAndOlly.Audio.AudioManager.Instance?.PlayFanfare(lib.ch1ReunionGateOpen, 0.94f);
                return;
            }
            AudioSource src = GetComponent<AudioSource>();
            if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.volume = 0.32f;

            int sr = 44100;
            int samples = (int)(sr * 0.45f);
            AudioClip clip = AudioClip.Create("ReunionGateOpen", samples, 1, sr, false);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 6f);
                float freq = t < 0.16f ? 523.25f : (t < 0.30f ? 659.25f : 783.99f);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.35f;
            }
            clip.SetData(data, 0);
            src.PlayOneShot(clip);
        }
    }
}
