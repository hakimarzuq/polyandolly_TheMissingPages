using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Audio;
using PolyAndOlly.Puzzle;
using PolyAndOlly.VFX;

namespace Chapter2.Obstacles
{
    /// <summary>
    /// Gerbang Kastil (Ch2_CastleBarrierGate) yang hanya terbuka bila 2 SlamButton
    /// di-Ground Slam secara bersamaan dalam rentang sinkronisasi.
    /// </summary>
    public class DualSlamCastleGate : MonoBehaviour
    {
        [Header("Simultaneous Slam Buttons")]
        [SerializeField] private SlamButton leftButton;
        [SerializeField] private SlamButton rightButton;
        [SerializeField] private float syncWindowSeconds = 1.15f;

        [Header("Castle Shutter Target")]
        [SerializeField] private Transform shutterDoor;
        [SerializeField] private Collider shutterCollider;
        [SerializeField] private Vector3 openLocalScale = new Vector3(1f, 1f, 0.04f);
        [SerializeField] private float openSpeed = 2.0f;

        [Header("UI & Events")]
        [SerializeField] private TextMeshPro statusText;
        [SerializeField] private UnityEvent onGateOpened = new UnityEvent();

        private float _leftSlamTime = -100f;
        private float _rightSlamTime = -100f;
        private bool _isOpened = false;
        private float _openProgress = 0f;
        private Vector3 _closedLocalPos;
        private Vector3 _closedLocalScale = Vector3.one;
        private bool _playedSlamAudio = false;
        private bool _bound = false;

        public bool IsOpened => _isOpened;
        public UnityEvent OnGateOpened => onGateOpened;

        public void Configure(SlamButton left, SlamButton right, Transform shutter, TextMeshPro label, float syncWindow = 1.15f)
        {
            leftButton = left;
            rightButton = right;
            shutterDoor = shutter;
            statusText = label;
            syncWindowSeconds = Mathf.Max(0.25f, syncWindow);
            if (shutterDoor != null)
            {
                shutterCollider = shutterDoor.GetComponentInChildren<Collider>();
                _closedLocalPos = shutterDoor.localPosition;
                _closedLocalScale = shutterDoor.localScale;
            }
            BindButtons();
        }

        private void Awake()
        {
            if (shutterDoor != null)
            {
                if (shutterCollider == null) shutterCollider = shutterDoor.GetComponentInChildren<Collider>();
                _closedLocalPos = shutterDoor.localPosition;
                _closedLocalScale = shutterDoor.localScale;
            }
            if (leftButton != null) leftButton.ConfigureBehavior(false, true, syncWindowSeconds);
            if (rightButton != null) rightButton.ConfigureBehavior(false, true, syncWindowSeconds);
            BindButtons();
            UpdateIdleText();
        }

        private void OnEnable() => BindButtons();
        private void OnDisable() => UnbindButtons();

        private void BindButtons()
        {
            if (_bound) return;
            if (leftButton != null)
            {
                leftButton.OnButtonPressed.RemoveListener(NotifyLeftSlammed);
                leftButton.OnButtonPressed.AddListener(NotifyLeftSlammed);
            }
            if (rightButton != null)
            {
                rightButton.OnButtonPressed.RemoveListener(NotifyRightSlammed);
                rightButton.OnButtonPressed.AddListener(NotifyRightSlammed);
            }
            _bound = true;
        }

        private void UnbindButtons()
        {
            if (!_bound) return;
            if (leftButton != null) leftButton.OnButtonPressed.RemoveListener(NotifyLeftSlammed);
            if (rightButton != null) rightButton.OnButtonPressed.RemoveListener(NotifyRightSlammed);
            _bound = false;
        }

        public void NotifyLeftSlammed()
        {
            if (_isOpened) return;
            _leftSlamTime = Time.time;
            EvaluateSync();
        }

        public void NotifyRightSlammed()
        {
            if (_isOpened) return;
            _rightSlamTime = Time.time;
            EvaluateSync();
        }

        private void EvaluateSync()
        {
            if (Mathf.Abs(_leftSlamTime - _rightSlamTime) <= syncWindowSeconds)
            {
                ActivateGate();
                return;
            }

            if (statusText != null)
            {
                bool leftLatest = _leftSlamTime >= _rightSlamTime;
                string prompt = leftLatest ? "TOMBOL KIRI SIAP! SLAM KANAN!" : "TOMBOL KANAN SIAP! SLAM KIRI!";
                statusText.text = $"<color=#FFD54F>{prompt}</color>\n<size=65%>Batas sinkron: {syncWindowSeconds:0.0} detik</size>";
            }
        }

        private void ActivateGate()
        {
            if (_isOpened) return;
            _isOpened = true;

            if (leftButton != null) leftButton.LockPressed();
            if (rightButton != null) rightButton.LockPressed();

            if (statusText != null)
                statusText.text = "<color=#7CFF6B>GERBANG KASTIL TERBUKA!</color>\n<size=65%>Silakan masuk ke Portal Chapter 3!</size>";

            if (Application.isPlaying)
            {
                var lib = AudioManager.Library;
                lib?.sharedSuccess?.PlayAt(transform.position, 0.90f);
                Vector3 gatePos = shutterDoor != null ? shutterDoor.position : transform.position;
                lib?.ch2BigDoorFall?.PlayAt(gatePos, 0.92f);
            }

            onGateOpened?.Invoke();
        }

        private void Update()
        {
            if (!_isOpened)
            {
                bool waiting = (Time.time - _leftSlamTime) <= syncWindowSeconds || (Time.time - _rightSlamTime) <= syncWindowSeconds;
                if (!waiting) UpdateIdleText();
                return;
            }

            if (shutterDoor != null && _openProgress < 1f)
            {
                _openProgress = Mathf.MoveTowards(_openProgress, 1f, Time.deltaTime * openSpeed);
                float smooth = Mathf.SmoothStep(0f, 1f, _openProgress);
                shutterDoor.localPosition = _closedLocalPos;
                shutterDoor.localScale = Vector3.Lerp(_closedLocalScale, openLocalScale, smooth);

                if (shutterCollider != null && _openProgress >= 0.45f)
                    shutterCollider.enabled = false;

                if (!_playedSlamAudio && _openProgress >= 0.95f && Application.isPlaying)
                {
                    _playedSlamAudio = true;
                    AudioManager.Library?.ch2BigDoorSlam?.PlayAt(shutterDoor.position, 1.0f);
                    GameFeelManager.AddCameraTrauma(0.32f, shutterDoor.position, 28f);
                }
            }
        }

        private void UpdateIdleText()
        {
            if (statusText == null || _isOpened) return;
            statusText.text = "GERBANG KASTIL AKHIR\n<size=68%>Ground Slam KIRI & KANAN bersamaan untuk membuka portal!</size>";
        }
    }
}
