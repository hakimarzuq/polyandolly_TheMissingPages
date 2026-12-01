using System;
using UnityEngine;
using TMPro;
using PolyAndOlly.Player;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Pos Petunjuk Co-op Asimetris (misal Terowongan Mini khusus Poly Small atau Peti Telekinesis Olly).
    /// Memberi tahu pemain nilai ukuran sisi kebun dan ikut membuka penanda '?' pada lahan kebun saat ditemukan.
    /// </summary>
    public class CoopClueStation : MonoBehaviour
    {
        public enum ClueRole
        {
            PolyOnly,
            OllyOnly,
            EitherPlayer
        }

        [Header("Station Settings")]
        [SerializeField] private ClueRole targetRole = ClueRole.PolyOnly;
        [SerializeField] private string lockedMessage = "Bicara ke Pak Tani dulu!";
        [SerializeField] private string revealedMessage = "Panjang (p) = 5 meter";
        [SerializeField] private int linkedGardenStakeIndex = -1;
        [SerializeField] private Vector3 localDetectionHalfExtents = new Vector3(1.8f, 2.0f, 1.8f);

        [Header("Telekinesis Blocker (Khusus Pos Olly)")]
        [SerializeField] private Transform telekinesisCrate;
        [SerializeField] private float requiredCrateMoveDistance = 1.15f;

        [Header("Visual References")]
        [SerializeField] private TextMeshPro boardText;
        [SerializeField] private Renderer highlightFrameRenderer;
        [SerializeField] private Material lockedMat;
        [SerializeField] private Material unlockedMat;
        [SerializeField] private Material discoveredMat;
        [SerializeField] private Transform popBoardTransform;

        private bool _isUnlocked;
        private bool _isDiscovered;
        private Vector3 _initialCratePos;
        private PolyController _poly;
        private OllyController _olly;
        private AudioSource _audioSource;

        public bool IsUnlocked => _isUnlocked;
        public bool IsDiscovered => _isDiscovered;
        public int LinkedGardenStakeIndex => linkedGardenStakeIndex;

        public event Action<CoopClueStation> OnDiscovered;

        public void Configure(
            ClueRole role,
            string lockedMsg,
            string unlockedMsg,
            int stakeIndex,
            Vector3 detectionHalfExtents,
            TextMeshPro textComp,
            Renderer frameRenderer,
            Material lockM,
            Material unlockM,
            Material discoverM,
            Transform popBoard,
            Transform blockerCrate = null)
        {
            targetRole = role;
            lockedMessage = lockedMsg;
            revealedMessage = unlockedMsg;
            linkedGardenStakeIndex = stakeIndex;
            localDetectionHalfExtents = detectionHalfExtents;
            boardText = textComp;
            highlightFrameRenderer = frameRenderer;
            lockedMat = lockM;
            unlockedMat = unlockM;
            discoveredMat = discoverM;
            popBoardTransform = popBoard;
            telekinesisCrate = blockerCrate;

            if (telekinesisCrate != null)
            {
                _initialCratePos = telekinesisCrate.position;
            }

            SetUnlocked(false);
        }

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
            }
            if (telekinesisCrate != null)
            {
                _initialCratePos = telekinesisCrate.position;
            }
            RefreshDisplay();
        }

        private void Start()
        {
            _poly = PolyAndOlly.Core.RuntimeEntityRegistry.GetPoly();
            _olly = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
            RefreshDisplay();
        }

        public void SetUnlocked(bool unlocked)
        {
            _isUnlocked = unlocked;
            if (!unlocked) _isDiscovered = false;
            RefreshDisplay();
        }

        public void ForceDiscover()
        {
            if (!_isUnlocked) _isUnlocked = true;
            if (!_isDiscovered)
            {
                MarkDiscovered(false);
            }
        }

        private void Update()
        {
            if (!_isUnlocked || _isDiscovered) return;

            if (_poly == null) _poly = PolyAndOlly.Core.RuntimeEntityRegistry.GetPoly();
            if (_olly == null) _olly = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();

            bool crateCleared = true;
            if (telekinesisCrate != null)
            {
                float moved = Vector3.Distance(telekinesisCrate.position, _initialCratePos);
                crateCleared = moved >= requiredCrateMoveDistance;
                if (crateCleared)
                {
                    MarkDiscovered(true);
                    return;
                }
            }

            bool polyInside = _poly != null && IsInsideDetection(_poly.transform.position);
            bool ollyInside = _olly != null && IsInsideDetection(_olly.transform.position);

            bool matched = false;
            switch (targetRole)
            {
                case ClueRole.PolyOnly:
                    matched = polyInside;
                    break;
                case ClueRole.OllyOnly:
                    matched = ollyInside;
                    break;
                case ClueRole.EitherPlayer:
                    matched = polyInside || ollyInside;
                    break;
            }

            if (matched && crateCleared)
            {
                MarkDiscovered(true);
            }
        }

        private bool IsInsideDetection(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            return Mathf.Abs(local.x) <= localDetectionHalfExtents.x &&
                   Mathf.Abs(local.y) <= localDetectionHalfExtents.y &&
                   Mathf.Abs(local.z) <= localDetectionHalfExtents.z;
        }

        private void MarkDiscovered(bool playAudio)
        {
            _isDiscovered = true;
            RefreshDisplay();
            if (playAudio && _audioSource != null)
            {
                _audioSource.PlayOneShot(Chapter4AudioSynth.GetChalkSuccessClip(), 0.6f);
            }
            OnDiscovered?.Invoke(this);
        }

        private void RefreshDisplay()
        {
            if (boardText != null)
            {
                if (!_isUnlocked)
                {
                    boardText.text = lockedMessage;
                }
                else
                {
                    boardText.text = revealedMessage;
                }
            }

            if (highlightFrameRenderer != null)
            {
                if (!_isUnlocked && lockedMat != null) highlightFrameRenderer.sharedMaterial = lockedMat;
                else if (_isDiscovered && discoveredMat != null) highlightFrameRenderer.sharedMaterial = discoveredMat;
                else if (_isUnlocked && unlockedMat != null) highlightFrameRenderer.sharedMaterial = unlockedMat;
            }

            if (popBoardTransform != null)
            {
                popBoardTransform.localScale = _isDiscovered ? Vector3.one * 1.06f : Vector3.one;
            }
        }
    }
}
