using UnityEngine;
using System;

namespace Chapter4.Floor2
{
    public enum BatteryShape { Cylinder, Prism }

    /// <summary>
    /// Logika stasiun tantangan Baterai Tabung (Cylinder) dan Baterai Prisma (Balok).
    /// Mengelola dimensi yang benar, verifikasi perhitungan volume, efek visual 3D dunia,
    /// serta integrasi dengan BatteryTerminalUI modern (uGUI Canvas).
    /// </summary>
    public class BatteryVolumeChallenge : MonoBehaviour
    {
        [Header("Bentuk Baterai")]
        public BatteryShape shape = BatteryShape.Cylinder;

        [Header("Dimensi Benar - Tabung: r dan t, Prisma: p, l, t")]
        public float correctRadius = 5f;
        public float correctHeight = 4f;
        public float correctLength = 4f;
        public float correctWidth = 3f;
        public float correctPrismHeight = 2f;
        public float correctVolume = 314f;

        [Header("Visual World 3D")]
        public Transform glassFill;
        public TextMesh statusText;

        [Header("Modern Sci-Fi Terminal UI")]
        public BatteryTerminalUI terminalUI;

        private bool _isSolved = false;
        private bool _isPlayerNear = false;
        private bool _uiOpen = false;

        public bool IsSolved => _isSolved;
        public bool IsUiOpen => _uiOpen;
        public event Action OnBatterySolved;

        private void Awake()
        {
            EnsureTerminalUI();
        }

        private void Update()
        {
            if (_isSolved || _uiOpen) return;
            if (PolyAndOlly.Lobby.PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI()) return;

            if (_isPlayerNear)
            {
                bool interact = false;
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)) interact = true;

                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)) interact = true;

                foreach (var pad in UnityEngine.InputSystem.Gamepad.all)
                {
                    if (pad != null && pad.buttonWest.wasPressedThisFrame)
                    {
                        interact = true;
                        break;
                    }
                }

                if (interact)
                {
                    OpenBatteryUI();
                }
            }
        }

        private void OnMouseDown()
        {
            if (_isPlayerNear && !_uiOpen && !_isSolved)
            {
                OpenBatteryUI();
            }
        }

        private void EnsureTerminalUI()
        {
            if (terminalUI == null)
            {
                terminalUI = UnityEngine.Object.FindAnyObjectByType<BatteryTerminalUI>(FindObjectsInactive.Include);
                if (terminalUI == null)
                {
                    var uiGo = new GameObject("BatteryTerminalCanvas", typeof(RectTransform), typeof(BatteryTerminalUI));
                    terminalUI = uiGo.GetComponent<BatteryTerminalUI>();
                    terminalUI.EnsureUIBuilt();
                }
            }
        }

        public void OpenBatteryUI()
        {
            if (_isSolved) return;
            _uiOpen = true;
            EnsureTerminalUI();
            if (terminalUI != null)
            {
                terminalUI.Open(this);
            }
            Debug.Log($"[BatteryVolumeChallenge] UI Terminal dibuka untuk {shape}");
        }

        public void CloseBatteryUI()
        {
            _uiOpen = false;
            if (terminalUI != null && terminalUI.IsOpen)
            {
                terminalUI.Close();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) _isPlayerNear = true;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                _isPlayerNear = false;
                CloseBatteryUI();
            }
        }

        /// <summary>
        /// Mengecek jawaban geometri dan volume. Dapat dipanggil langsung dari BatteryTerminalUI
        /// maupun automated unit testing.
        /// </summary>
        public bool SubmitAnswer(float val1, float val2, float val3, float vol)
        {
            bool dimOk = false;
            bool volOk = false;

            if (shape == BatteryShape.Cylinder)
            {
                float r = val1;
                float t = val2;
                dimOk = (Mathf.Abs(r - correctRadius) < 0.11f && Mathf.Abs(t - correctHeight) < 0.11f) ||
                        (Mathf.Abs(r - 2f) < 0.11f && Mathf.Abs(t - 5f) < 0.11f);
                volOk = (Mathf.Abs(vol - correctVolume) <= 1.0f) || (Mathf.Abs(vol - 62.8f) <= 1.0f) || (Mathf.Abs(vol - 63f) <= 1.0f);
            }
            else // Prism
            {
                float p = val1;
                float l = val2;
                float t = val3;
                dimOk = Mathf.Abs(p - correctLength) < 0.11f && Mathf.Abs(l - correctWidth) < 0.11f && Mathf.Abs(t - correctPrismHeight) < 0.11f;
                volOk = Mathf.Abs(vol - correctVolume) <= 0.11f;
            }

            if (dimOk && volOk)
            {
                _isSolved = true;
                if (statusText != null) statusText.text = "STATUS: BATERAI BENAR!";
                if (glassFill != null) glassFill.gameObject.SetActive(true);
                Debug.Log($"[BatteryVolume] Baterai {shape} BENAR! Volume: {correctVolume}");
                OnBatterySolved?.Invoke();
                return true;
            }

            return false;
        }
    }
}
