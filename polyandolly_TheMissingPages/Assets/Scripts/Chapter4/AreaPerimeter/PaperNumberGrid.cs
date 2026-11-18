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
        [Header("Tiles (1..20)")]
        [SerializeField] private List<PaperNumberTile> tiles = new List<PaperNumberTile>();

        [Header("Evaluation Timing")]
        [SerializeField] private float settleDelay = 0.60f;
        [SerializeField] private float minPlayerHeight = -0.6f;
        [SerializeField] private float maxPlayerHeight = 2.6f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;

        private PolyController _poly;
        private OllyController _olly;

        private int _currentPolyNumber;
        private int _currentOllyNumber;
        private float _settleTimer;
        private bool _settledForCurrentPair;
        private bool _isLocked = true;

        // Mencegah langsung memicu evaluasi pada pasangan angka lama tepat setelah transisi step / jawaban salah
        private bool _requireChangeBeforeEval;
        private int _lockedPairPoly;
        private int _lockedPairOlly;

        public int CurrentPolyNumber => _currentPolyNumber;
        public int CurrentOllyNumber => _currentOllyNumber;
        public bool IsLocked => _isLocked;

        public event Action<int, int> OnSelectionChanged;
        public event Action<int, int> OnSelectionSettled;

        public void SetTiles(List<PaperNumberTile> newTiles)
        {
            tiles = newTiles ?? new List<PaperNumberTile>();
        }

        public void SetLocked(bool locked, bool clearVisuals = false)
        {
            _isLocked = locked;
            _settleTimer = 0f;
            _settledForCurrentPair = false;
            if (locked && clearVisuals)
            {
                RefreshTileVisuals(0, 0, true);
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
            RefreshTileVisuals(0, 0, true);
        }

        private void ResolvePlayers()
        {
            if (_poly == null) _poly = FindFirstObjectByType<PolyController>();
            if (_olly == null) _olly = FindFirstObjectByType<OllyController>();
        }

        private void Update()
        {
            if (_poly == null || _olly == null) ResolvePlayers();

            int polyNum = (_poly != null) ? DetectTileNumber(_poly.transform.position) : 0;
            int ollyNum = (_olly != null) ? DetectTileNumber(_olly.transform.position) : 0;

            if (_isLocked)
            {
                _currentPolyNumber = polyNum;
                _currentOllyNumber = ollyNum;
                return;
            }

            if (polyNum != _currentPolyNumber || ollyNum != _currentOllyNumber)
            {
                _currentPolyNumber = polyNum;
                _currentOllyNumber = ollyNum;
                _settleTimer = 0f;
                _settledForCurrentPair = false;

                if (_requireChangeBeforeEval &&
                    (_currentPolyNumber != _lockedPairPoly || _currentOllyNumber != _lockedPairOlly))
                {
                    _requireChangeBeforeEval = false;
                }

                RefreshTileVisuals(_currentPolyNumber, _currentOllyNumber, false);

                if ((polyNum > 0 || ollyNum > 0) && audioSource != null)
                {
                    audioSource.pitch = 1f;
                    audioSource.PlayOneShot(Chapter4AudioSynth.GetPencilSelectClip(), 0.7f);
                }

                OnSelectionChanged?.Invoke(_currentPolyNumber, _currentOllyNumber);
            }

            if (!_requireChangeBeforeEval &&
                !_settledForCurrentPair &&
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

        private int DetectTileNumber(Vector3 worldPos)
        {
            Vector3 localPos = transform.InverseTransformPoint(worldPos);
            if (localPos.y < minPlayerHeight || localPos.y > maxPlayerHeight)
            {
                return 0;
            }

            int bestNum = 0;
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
                        bestNum = tile.NumberValue;
                    }
                }
            }

            return bestNum;
        }

        private void RefreshTileVisuals(int polyNum, int ollyNum, bool immediate)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                PaperNumberTile tile = tiles[i];
                if (tile == null) continue;
                bool hasP = tile.NumberValue == polyNum && polyNum > 0;
                bool hasO = tile.NumberValue == ollyNum && ollyNum > 0;
                tile.SetOccupancy(hasP, hasO, immediate);
            }
        }
    }
}
