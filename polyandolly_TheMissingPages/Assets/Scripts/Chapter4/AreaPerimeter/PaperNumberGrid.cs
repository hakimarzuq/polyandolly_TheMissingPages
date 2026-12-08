using System;
using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Lembaran Kertas Berpetak 1-20 ala It Takes Two.
    /// Melacak angka mana yang sedang diinjak Poly dan Olly dalam koordinat lokal lembaran kertas,
    /// menampilkan lingkaran pensil, dan memicu evaluasi setelah pemain diam sejenak (settle delay).
    /// </summary>
    public class PaperNumberGrid : MonoBehaviour
    {
        [Header("Tiles")]
        [SerializeField] private List<PaperNumberTile> tiles = new List<PaperNumberTile>();

        [Header("Mode & Evaluation Timing")]
        [SerializeField] private bool isKeypadMode = false;
        [SerializeField] private bool requireGrounded = true;
        [SerializeField] private float settleDelay = 0.60f;
        [SerializeField] private float keypadPressDelay = 0.20f;
        [SerializeField] private float minPlayerHeight = -0.35f;
        [SerializeField] private float maxPlayerHeight = 0.45f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;

        private struct PlayerKeypadTracker
        {
            public int activeKey;
            public float dwellTimer;
            public bool firedForCurrentStep;
        }

        private PolyController _poly;
        private OllyController _olly;

        private int _currentPolyNumber = PaperNumberTile.NoTileCode;
        private int _currentOllyNumber = PaperNumberTile.NoTileCode;
        private float _settleTimer;
        private bool _settledForCurrentPair;
        private bool _isLocked = true;

        private PlayerKeypadTracker _polyKeypad;
        private PlayerKeypadTracker _ollyKeypad;

        // Mencegah langsung memicu evaluasi pada pasangan angka lama tepat setelah transisi step / jawaban salah
        private bool _requireChangeBeforeEval;
        private int _lockedPairPoly = PaperNumberTile.NoTileCode;
        private int _lockedPairOlly = PaperNumberTile.NoTileCode;

        public bool IsKeypadMode => isKeypadMode;
        public int CurrentPolyNumber => _currentPolyNumber == PaperNumberTile.NoTileCode ? 0 : _currentPolyNumber;
        public int CurrentOllyNumber => _currentOllyNumber == PaperNumberTile.NoTileCode ? 0 : _currentOllyNumber;
        public bool IsLocked => _isLocked;

        public event Action<int, int> OnSelectionChanged;
        public event Action<int, int> OnSelectionSettled;
        public event Action<int> OnKeypadKeyPressed;

        public void SetTiles(List<PaperNumberTile> newTiles)
        {
            tiles = newTiles ?? new List<PaperNumberTile>();
        }

        public void SetKeypadMode(bool enabled)
        {
            isKeypadMode = enabled;
            ResetKeypadTrackers();
        }

        public void ResetKeypadTrackers(bool requireStepOffCurrent = true)
        {
            _polyKeypad = new PlayerKeypadTracker
            {
                activeKey = requireStepOffCurrent ? _currentPolyNumber : PaperNumberTile.NoTileCode,
                dwellTimer = 0f,
                firedForCurrentStep = requireStepOffCurrent && _currentPolyNumber != PaperNumberTile.NoTileCode
            };
            _ollyKeypad = new PlayerKeypadTracker
            {
                activeKey = requireStepOffCurrent ? _currentOllyNumber : PaperNumberTile.NoTileCode,
                dwellTimer = 0f,
                firedForCurrentStep = requireStepOffCurrent && _currentOllyNumber != PaperNumberTile.NoTileCode
            };
        }

        public void SetLocked(bool locked, bool clearVisuals = false)
        {
            _isLocked = locked;
            _settleTimer = 0f;
            _settledForCurrentPair = false;
            ResetKeypadTrackers();
            if (locked && clearVisuals)
            {
                RefreshTileVisuals(PaperNumberTile.NoTileCode, PaperNumberTile.NoTileCode, true);
            }
            else if (!locked)
            {
                RefreshTileVisuals(_currentPolyNumber, _currentOllyNumber, false);
            }
        }

        /// <summary>
        /// Mengharuskan setidaknya satu pemain mengubah angka dari posisi saat ini sebelum evaluasi berikutnya aktif
        /// (dipakai setelah pindah dari Step Keliling -> Step Luas, atau setelah jawaban salah).
        /// </summary>
        public void RequireChangeFromCurrentPair()
        {
            _requireChangeBeforeEval = true;
            _lockedPairPoly = _currentPolyNumber;
            _lockedPairOlly = _currentOllyNumber;
            _settleTimer = 0f;
            _settledForCurrentPair = false;
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }

            if (tiles == null || tiles.Count == 0)
            {
                tiles = new List<PaperNumberTile>(GetComponentsInChildren<PaperNumberTile>(true));
            }
        }

        private void Start()
        {
            ResolvePlayers();
            ResetKeypadTrackers();
            RefreshTileVisuals(PaperNumberTile.NoTileCode, PaperNumberTile.NoTileCode, true);
        }

        private void ResolvePlayers()
        {
            if (_poly == null) _poly = FindFirstObjectByType<PolyController>();
            if (_olly == null) _olly = FindFirstObjectByType<OllyController>();
        }

        private void Update()
        {
            if (_poly == null || _olly == null) ResolvePlayers();

            int polyKey = DetectTileKey(_poly);
            int ollyKey = DetectTileKey(_olly);

            if (_isLocked)
            {
                _currentPolyNumber = polyKey;
                _currentOllyNumber = ollyKey;
                return;
            }

            if (polyKey != _currentPolyNumber || ollyKey != _currentOllyNumber)
            {
                _currentPolyNumber = polyKey;
                _currentOllyNumber = ollyKey;
                _settleTimer = 0f;
                _settledForCurrentPair = false;

                if (_requireChangeBeforeEval &&
                    (_currentPolyNumber != _lockedPairPoly || _currentOllyNumber != _lockedPairOlly))
                {
                    _requireChangeBeforeEval = false;
                }

                RefreshTileVisuals(_currentPolyNumber, _currentOllyNumber, false);

                if ((polyKey != PaperNumberTile.NoTileCode || ollyKey != PaperNumberTile.NoTileCode) && audioSource != null && !isKeypadMode)
                {
                    audioSource.pitch = 1f;
                    audioSource.PlayOneShot(Chapter4AudioSynth.GetPencilSelectClip(), 0.7f);
                }

                OnSelectionChanged?.Invoke(CurrentPolyNumber, CurrentOllyNumber);
            }

            if (isKeypadMode)
            {
                UpdatePlayerKeypad(ref _polyKeypad, polyKey, Time.deltaTime);
                UpdatePlayerKeypad(ref _ollyKeypad, ollyKey, Time.deltaTime);
                return;
            }

            if (!_requireChangeBeforeEval &&
                !_settledForCurrentPair &&
                _currentPolyNumber != PaperNumberTile.NoTileCode &&
                _currentOllyNumber != PaperNumberTile.NoTileCode &&
                _currentPolyNumber > 0 &&
                _currentOllyNumber > 0)
            {
                _settleTimer += Time.deltaTime;
                if (_settleTimer >= settleDelay)
                {
                    _settledForCurrentPair = true;
                    OnSelectionSettled?.Invoke(_currentPolyNumber, _currentOllyNumber);
                }
            }
        }

        private void UpdatePlayerKeypad(ref PlayerKeypadTracker tracker, int detectedKey, float dt)
        {
            if (detectedKey == PaperNumberTile.NoTileCode)
            {
                tracker.activeKey = PaperNumberTile.NoTileCode;
                tracker.dwellTimer = 0f;
                tracker.firedForCurrentStep = false;
                return;
            }

            if (detectedKey != tracker.activeKey)
            {
                tracker.activeKey = detectedKey;
                tracker.dwellTimer = 0f;
                tracker.firedForCurrentStep = false;
                return;
            }

            if (tracker.firedForCurrentStep) return;

            tracker.dwellTimer += dt;
            if (tracker.dwellTimer >= keypadPressDelay)
            {
                tracker.firedForCurrentStep = true;
                PulseTile(detectedKey);

                if (audioSource != null)
                {
                    audioSource.pitch = 1f;
                    AudioClip clip = detectedKey == PaperNumberTile.BackspaceKeyCode
                        ? Chapter4AudioSynth.GetBackspaceClip()
                        : Chapter4AudioSynth.GetPencilSelectClip();
                    audioSource.PlayOneShot(clip, 0.75f);
                }

                OnKeypadKeyPressed?.Invoke(detectedKey);
            }
        }

        private void PulseTile(int keyCode)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i] != null && tiles[i].NumberValue == keyCode)
                {
                    tiles[i].TriggerKeyPressPulse();
                    break;
                }
            }
        }

        private int DetectTileKey(PolyAndOlly.Player.BasePlayerController player)
        {
            if (player == null)
            {
                return PaperNumberTile.NoTileCode;
            }

            // Jangan lingkari atau proses input sebelum pemain benar-benar napak di atas kertas.
            if (requireGrounded && !player.IsGrounded)
            {
                return PaperNumberTile.NoTileCode;
            }

            return DetectTileKey(player.transform.position);
        }

        private int DetectTileKey(Vector3 worldPos)
        {
            Vector3 localPos = transform.InverseTransformPoint(worldPos);
            if (localPos.y < minPlayerHeight || localPos.y > maxPlayerHeight)
            {
                return PaperNumberTile.NoTileCode;
            }

            int bestKey = PaperNumberTile.NoTileCode;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < tiles.Count; i++)
            {
                PaperNumberTile tile = tiles[i];
                if (tile == null) continue;

                Vector3 tileLocal = tile.transform.localPosition;
                float dx = Mathf.Abs(localPos.x - tileLocal.x);
                float dz = Mathf.Abs(localPos.z - tileLocal.z);

                if (dx <= tile.CellHalfExtents.x && dz <= tile.CellHalfExtents.y)
                {
                    float distSq = dx * dx + dz * dz;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestKey = tile.NumberValue;
                    }
                }
            }

            return bestKey;
        }

        private void RefreshTileVisuals(int polyKey, int ollyKey, bool immediate)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                PaperNumberTile tile = tiles[i];
                if (tile == null) continue;
                bool hasP = polyKey != PaperNumberTile.NoTileCode && tile.NumberValue == polyKey;
                bool hasO = ollyKey != PaperNumberTile.NoTileCode && tile.NumberValue == ollyKey;
                tile.SetOccupancy(hasP, hasO, immediate);
            }
        }
    }
}
