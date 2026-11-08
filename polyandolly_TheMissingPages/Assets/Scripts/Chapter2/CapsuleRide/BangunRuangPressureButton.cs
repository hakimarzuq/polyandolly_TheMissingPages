using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using Chapter1.Common;
using PolyAndOlly.Player;

namespace Chapter2.CapsuleRide
{
    /// <summary>
    /// Tombol Ground Slam / Dash Bangun Ruang 3D di peron stasiun.
    /// Diaktifkan saat pemain melakukan Ground Slam / Dash ke bawah (PlayerSlam).
    /// Membuka gerbang bangun ruang yang terhubung di sepanjang lintasan rel.
    /// Sesuai mekanisme Capsule Ride Chapter 3:
    /// - Pemain di stasiun melakukan Slam pada tombol bentuk yang sesuai untuk membukakan jalan bagi partnernya di kapsul.
    /// - Tombol amblas ke bawah, memancarkan partikel palet warna Lime (#89F336), dan memutar audio feedback.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class BangunRuangPressureButton : MonoBehaviour
    {
        [Header("Shape Configuration")]
        [SerializeField] private BangunRuangType shapeType = BangunRuangType.Kubus;
        [SerializeField] private BangunRuangGateRow linkedGate;
        [SerializeField] private List<BangunRuangObstacle> linkedObstacles = new List<BangunRuangObstacle>();

        [Header("Button Cap Mechanics")]
        [SerializeField] private Transform buttonCap;
        [SerializeField] private float pressDepth = 0.16f;
        [SerializeField] private float pressSpeed = 10f;
        [SerializeField] private bool allowStepActivation = false;

        [Header("Appearance & Colors")]
        [SerializeField] private Renderer capRenderer;
        [SerializeField] private Color idleColor = new Color(0.659f, 0.208f, 0.949f);   // #A835F2 Purple
        [SerializeField] private Color pressedColor = new Color(0.537f, 0.953f, 0.212f); // #89F336 Lime

        [Header("World UI Label")]
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Vector3 labelOffset = new Vector3(0f, 1.6f, 0f);

        [Header("Audio & FX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip slamSound;
        [SerializeField] private ParticleSystem slamParticles;

        [Header("Events")]
        public UnityEvent<bool> OnPressedStateChanged = new UnityEvent<bool>();

        public BangunRuangType ShapeType => shapeType;
        public BangunRuangGateRow LinkedGate { get => linkedGate; set => linkedGate = value; }
        public List<BangunRuangObstacle> LinkedObstacles => linkedObstacles;
        public bool IsPressed => _isPressed;
        public Transform ButtonCap => buttonCap;

        public void AddLinkedObstacle(BangunRuangObstacle obs)
        {
            if (obs != null && !linkedObstacles.Contains(obs))
            {
                linkedObstacles.Add(obs);
            }
        }

        public void ClearLinkedObstacles()
        {
            linkedObstacles.Clear();
        }

        private Vector3 _unpressedLocalPos;
        private Vector3 _pressedLocalPos;
        private bool _isPressed = false;
        private readonly HashSet<GameObject> _playersInTrigger = new HashSet<GameObject>();
        private MaterialPropertyBlock _propBlock;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            _propBlock = new MaterialPropertyBlock();

            if (buttonCap == null)
            {
                buttonCap = transform.Find("ButtonCap") ?? transform.Find("Cap") ?? transform;
            }

            if (buttonCap != null)
            {
                _unpressedLocalPos = buttonCap.localPosition;
                _pressedLocalPos = _unpressedLocalPos - Vector3.up * pressDepth;
            }

            if (capRenderer == null && buttonCap != null)
            {
                capRenderer = buttonCap.GetComponent<Renderer>();
            }

            EnsureTriggerBox();
            UpdateVisualState();
        }

        private void EnsureTriggerBox()
        {
            var col = GetComponent<BoxCollider>();
            if (col == null) col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.6f, 0f);
            col.size = new Vector3(2.2f, 1.2f, 2.2f);
        }

        private void Update()
        {
            // Interpolasi posisi cap turun saat ditekan / naik saat dilepas
            if (buttonCap != null)
            {
                Vector3 targetPos = _isPressed ? _pressedLocalPos : _unpressedLocalPos;
                buttonCap.localPosition = Vector3.Lerp(buttonCap.localPosition, targetPos, Time.deltaTime * pressSpeed);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;

            var player = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (player == null) return;

            _playersInTrigger.Add(player.gameObject);

            // Cek apakah pemain melakukan Ground Slam / Dash ke bawah
            bool isSlamming = false;

            var slamComp = player.GetComponent<PlayerSlam>() ?? player.GetComponentInChildren<PlayerSlam>();
            if (slamComp != null && slamComp.IsSlamming)
            {
                isSlamming = true;
            }

            var cc = player.GetComponent<CharacterController>();
            if (cc != null && cc.velocity.y < -2.5f)
            {
                isSlamming = true;
            }

            if (allowStepActivation || isSlamming)
            {
                PressButton();
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (_isPressed) return;
            if (other == null) return;

            var player = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (player == null) return;

            var slamComp = player.GetComponent<PlayerSlam>() ?? player.GetComponentInChildren<PlayerSlam>();
            if (slamComp != null && slamComp.IsSlamming)
            {
                PressButton();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null) return;

            var player = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (player == null) return;

            _playersInTrigger.Remove(player.gameObject);

            if (_playersInTrigger.Count == 0 && _isPressed)
            {
                ReleaseButton();
            }
        }

        public void PressButton()
        {
            if (_isPressed) return;
            _isPressed = true;

            if (audioSource != null && slamSound != null)
            {
                audioSource.PlayOneShot(slamSound);
            }

            if (slamParticles != null)
            {
                slamParticles.Play();
            }

            if (linkedGate != null)
            {
                linkedGate.SetGateOpenByButton(true);
            }

            if (linkedObstacles != null)
            {
                foreach (var obs in linkedObstacles)
                {
                    if (obs != null) obs.SetLifted(true);
                }
            }

            UpdateVisualState();
            OnPressedStateChanged?.Invoke(true);
            Debug.Log($"<color=lime>[BangunRuangPressureButton]</color> Tombol '{shapeType}' DI-SLAM! Rintangan {shapeType} TERANGKAT TERBANG.");
        }

        public void ReleaseButton()
        {
            if (!_isPressed) return;
            _isPressed = false;

            if (linkedGate != null)
            {
                linkedGate.SetGateOpenByButton(false);
            }

            if (linkedObstacles != null)
            {
                foreach (var obs in linkedObstacles)
                {
                    if (obs != null) obs.SetLifted(false);
                }
            }

            UpdateVisualState();
            OnPressedStateChanged?.Invoke(false);
            Debug.Log($"<color=yellow>[BangunRuangPressureButton]</color> Tombol '{shapeType}' dilepas. Rintangan {shapeType} TURUN.");
        }

        public void Configure(BangunRuangType shape, BangunRuangGateRow gate)
        {
            shapeType = shape;
            linkedGate = gate;
            UpdateVisualState();
        }

        public void UpdateVisualState()
        {
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();

            Color curColor = _isPressed ? pressedColor : idleColor;

            if (capRenderer != null)
            {
                capRenderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", curColor);
                _propBlock.SetColor("_Color", curColor);
                _propBlock.SetColor("_EmissionColor", curColor * (_isPressed ? 0.8f : 0.25f));
                capRenderer.SetPropertyBlock(_propBlock);
            }

            if (labelText != null)
            {
                string status = _isPressed ? "<color=#89F336>[TERBUKA]</color>" : "<color=#F23598>[TERTUTUP]</color>";
                labelText.text = $"{BangunRuangMetadata.GetIndonesianName(shapeType)}\n<size=75%>{status}</size>";
                labelText.color = Color.white;
            }
        }
    }
}
