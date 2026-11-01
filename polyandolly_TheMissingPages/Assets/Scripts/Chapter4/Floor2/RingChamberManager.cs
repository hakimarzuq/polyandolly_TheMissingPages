using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Pengontrol Ruang Persiapan Beratap & Berdinding di Platform_Poros_To_Ring (Lantai 2 Chapter 4).
    /// Mengunci akses keluar menuju Ring (Ring_Access_Gate) hingga KEDUA pemain (Poly & Olly) masuk ke dalam ruangan.
    /// Begitu kedua pemain hadir, gerbang terbuka otomatis dan fitur "Chained Together" (CoopChainController) diaktifkan.
    /// </summary>
    public class RingChamberManager : MonoBehaviour
    {
        [Header("Gerbang Akses Ring")]
        [Tooltip("Objek pembatas/pintu penghalang akses menuju RingSegment_0.")]
        [SerializeField] private GameObject ringAccessGate;
        [SerializeField] private Collider gateCollider;
        [SerializeField] private MeshRenderer gateRenderer;

        [Header("Kontroler Rantai Co-op")]
        [SerializeField] private CoopChainController chainController;

        [Header("Efek Suara")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip gateOpenSound;
        [SerializeField] private AudioClip chainConnectSound;

        // State Kehadiran Pemain
        private bool _isPolyInside = false;
        private bool _isOllyInside = false;
        private bool _isGateOpen = false;
        private bool _isChainActivated = false;

        public bool IsPolyInside => _isPolyInside;
        public bool IsOllyInside => _isOllyInside;
        public bool BothPlayersInside => _isPolyInside && _isOllyInside;
        public bool IsGateOpen => _isGateOpen;
        public bool IsChainActivated => _isChainActivated;
        public GameObject RingAccessGate => ringAccessGate;
        public CoopChainController ChainController => chainController;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (chainController == null) chainController = GetComponent<CoopChainController>() ?? FindFirstObjectByType<CoopChainController>();

            InitializeGate();
        }

        private void InitializeGate()
        {
            if (ringAccessGate != null)
            {
                if (gateCollider == null) gateCollider = ringAccessGate.GetComponent<Collider>();
                if (gateRenderer == null) gateRenderer = ringAccessGate.GetComponent<MeshRenderer>();
            }

            // Secara default gerbang terkunci rapat
            LockGate();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            EvaluatePresenceChange(other.gameObject, true);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other == null) return;
            EvaluatePresenceChange(other.gameObject, true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null) return;
            EvaluatePresenceChange(other.gameObject, false);
        }

        private void EvaluatePresenceChange(GameObject go, bool entering)
        {
            if (go == null) return;

            bool isPoly = IsPoly(go);
            bool isOlly = IsOlly(go);

            if (!isPoly && !isOlly) return;

            bool changed = false;
            if (isPoly && _isPolyInside != entering)
            {
                _isPolyInside = entering;
                changed = true;
            }
            if (isOlly && _isOllyInside != entering)
            {
                _isOllyInside = entering;
                changed = true;
            }

            if (changed)
            {
                EvaluateChamberState();
            }
        }

        private void EvaluateChamberState()
        {
            if (_isPolyInside && _isOllyInside)
            {
                if (!_isGateOpen)
                {
                    OpenGate();
                }

                if (!_isChainActivated && chainController != null)
                {
                    chainController.ActivateChain();
                    _isChainActivated = true;

                    if (audioSource != null && chainConnectSound != null)
                    {
                        audioSource.PlayOneShot(chainConnectSound);
                    }
                }
            }
        }

        public void OpenGate()
        {
            _isGateOpen = true;

            if (gateCollider != null)
            {
                gateCollider.enabled = false;
            }
            if (gateRenderer != null)
            {
                gateRenderer.enabled = false;
            }
            if (ringAccessGate != null)
            {
                // Tetap aktif jika memiliki efek/komponen lain, atau deaktifkan collider
                gateCollider = ringAccessGate.GetComponent<Collider>();
                if (gateCollider != null) gateCollider.enabled = false;
            }

            if (audioSource != null && gateOpenSound != null)
            {
                audioSource.PlayOneShot(gateOpenSound);
            }

            Debug.Log("<color=green>[RingChamberManager] Kedua pemain siap di Ruang Persiapan! Gerbang Ring TERBUKA & Rantai TERHUBUNG!</color>");
        }

        public void LockGate()
        {
            _isGateOpen = false;

            if (gateCollider != null)
            {
                gateCollider.enabled = true;
            }
            if (gateRenderer != null)
            {
                gateRenderer.enabled = true;
            }
            if (ringAccessGate != null)
            {
                gateCollider = ringAccessGate.GetComponent<Collider>();
                if (gateCollider != null) gateCollider.enabled = true;
                ringAccessGate.SetActive(true);
            }
        }

        public void ResetChamber()
        {
            _isPolyInside = false;
            _isOllyInside = false;
            _isChainActivated = false;
            LockGate();
            if (chainController != null)
            {
                chainController.DeactivateChain();
            }
        }

        private bool IsPoly(GameObject go)
        {
            if (go == null) return false;
            string n = go.name.ToLower();
            if (n == "poly" || n.Contains("poly")) return true;
            var bpc = go.GetComponent<BasePlayerController>();
            return bpc != null && bpc.Type == PlayerType.Poly;
        }

        private bool IsOlly(GameObject go)
        {
            if (go == null) return false;
            string n = go.name.ToLower();
            if (n == "olly" || n.Contains("olly")) return true;
            var bpc = go.GetComponent<BasePlayerController>();
            return bpc != null && bpc.Type == PlayerType.Olly;
        }

        /// <summary>
        /// Mengatur presence secara manual untuk kebutuhan pengujian unit test terisolasi.
        /// </summary>
        public void SetPlayerPresenceForTesting(bool polyInside, bool ollyInside)
        {
            _isPolyInside = polyInside;
            _isOllyInside = ollyInside;
            EvaluateChamberState();
        }

        public void ConfigureReferencesForTesting(GameObject gateGo, CoopChainController chain)
        {
            ringAccessGate = gateGo;
            if (ringAccessGate != null)
            {
                gateCollider = ringAccessGate.GetComponent<Collider>();
                gateRenderer = ringAccessGate.GetComponent<MeshRenderer>();
            }
            chainController = chain;
            InitializeGate();
        }
    }
}
