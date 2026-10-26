using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using Chapter1.Common;
using TMPro;

namespace Chapter2.Farmland
{
    /// <summary>
    /// Mesin Pencetak Pagar (Fence Crafting Machine).
    /// - 3 Tombol kontrol: Tambah (+), Kurang (-), Craft.
    /// - Menampilkan display panjang pagar yang akan dicetak.
    /// - Memiliki batas 10x craft dan maksimal 2x kesalahan (Game Over jika gagal 2x).
    /// </summary>
    [ExecuteAlways]
    public class FenceCraftingMachine : MonoBehaviour
    {
        [Header("Crafting Settings")]
        [SerializeField] private int currentLength = 4;
        [SerializeField] private int minLength = 1;
        [SerializeField] private int maxLength = 12;
        [SerializeField] private int maxCraftCount = 10;
        [SerializeField] private int maxFailureCount = 2;

        [Header("Conveyor & Output")]
        [SerializeField] private Transform conveyorSpawnPoint;
        [SerializeField] private Transform conveyorEndPoint;
        [SerializeField] private GameObject fencePrefab;

        [Header("UI / 3D Text Display")]
        [SerializeField] private TextMeshPro lengthDisplayText;
        [SerializeField] private TextMeshPro quotaDisplayText;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip buttonClickSound;
        [SerializeField] private AudioClip craftSound;
        [SerializeField] private AudioClip errorSound;

        [Header("Events")]
        public UnityEvent<int> OnLengthChanged;
        public UnityEvent OnFenceCrafted;
        public UnityEvent OnGameOver;

        private int _totalCraftsUsed = 0;
        private int _failuresCount = 0;
        private bool _isCrafting = false;

        public int CurrentLength => currentLength;
        public int TotalCraftsUsed => _totalCraftsUsed;
        public int FailuresCount => _failuresCount;

        [Header("Interaction Settings")]
        [SerializeField] private float interactionRadius = 5.0f;
        [SerializeField] private GameObject interactionPromptVisual;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            EnsureConveyorPoints();

            // Pastikan tombol fisik lantai hanya aktif dengan lompat slam (bukan diinjak biasa)
            var buttons = GetComponentsInChildren<PolyAndOlly.Puzzle.SlamButton>(true);
            foreach (var btn in buttons)
            {
                btn.AllowStepActivation = false;
            }

            // Pasang modul visual detail mesin & conveyor
            if (GetComponent<FarmlandMachineVisuals>() == null)
            {
                gameObject.AddComponent<FarmlandMachineVisuals>();
            }

            UpdateDisplay();
        }

        private void EnsureConveyorPoints()
        {
            if (conveyorSpawnPoint == null)
            {
                Transform found = transform.Find("Conveyor_SpawnPoint");
                if (found == null)
                {
                    GameObject spObj = new GameObject("Conveyor_SpawnPoint");
                    spObj.transform.SetParent(transform, false);
                    found = spObj.transform;
                }
                conveyorSpawnPoint = found;
            }
            conveyorSpawnPoint.localPosition = new Vector3(0f, 0.7f, -0.4f);

            if (conveyorEndPoint == null)
            {
                Transform found = transform.Find("Conveyor_EndPoint");
                if (found == null)
                {
                    GameObject epObj = new GameObject("Conveyor_EndPoint");
                    epObj.transform.SetParent(transform, false);
                    found = epObj.transform;
                }
                conveyorEndPoint = found;
            }
            conveyorEndPoint.localPosition = new Vector3(0f, 0.7f, -2.4f);
        }

        private void Update()
        {
            // Mesin sepenuhnya dioperasikan melalui tombol fisik lantai yang harus di-slam oleh pemain.
            // Tidak ada bypass keyboard jarak dekat saat berjalan.
        }

        /// <summary>
        /// Tombol (+): Tambah panjang pagar.
        /// </summary>
        public void ButtonAddLength()
        {
            if (_isCrafting) return;

            currentLength = Mathf.Clamp(currentLength + 1, minLength, maxLength);
            PlaySound(buttonClickSound);
            UpdateDisplay();
            OnLengthChanged?.Invoke(currentLength);
        }

        /// <summary>
        /// Tombol (-): Kurangi panjang pagar.
        /// </summary>
        public void ButtonSubtractLength()
        {
            if (_isCrafting) return;

            currentLength = Mathf.Clamp(currentLength - 1, minLength, maxLength);
            PlaySound(buttonClickSound);
            UpdateDisplay();
            OnLengthChanged?.Invoke(currentLength);
        }

        /// <summary>
        /// Tombol (Craft): Cetak pagar dan keluarkan dari conveyor.
        /// </summary>
        public void ButtonCraftFence()
        {
            if (_isCrafting) return;

            if (_totalCraftsUsed >= maxCraftCount)
            {
                Debug.LogWarning("[FenceCraftingMachine] Kuota craft habis (10/10)!");
                PlaySound(errorSound);
                return;
            }

            _totalCraftsUsed++;
            StartCoroutine(CraftRoutine());
        }

        private IEnumerator CraftRoutine()
        {
            _isCrafting = true;
            PlaySound(craftSound);

            Vector3 startPos = conveyorSpawnPoint != null ? conveyorSpawnPoint.position : transform.position + new Vector3(0f, 0.7f, -0.4f);
            Vector3 endPos = conveyorEndPoint != null ? conveyorEndPoint.position : transform.position + new Vector3(0f, 0.7f, -2.4f);

            // Rotasi pagar diputar Y 90 derajat agar memanjang sejajar dengan jalur rel conveyor
            Quaternion fenceSpawnRot = transform.rotation * Quaternion.Euler(0f, 90f, 0f);

            GameObject fenceObj;
            if (fencePrefab != null)
            {
                fenceObj = Instantiate(fencePrefab, startPos, fenceSpawnRot);
            }
            else
            {
                fenceObj = new GameObject($"CraftedFence_Len{currentLength}");
                fenceObj.transform.position = startPos;
                fenceObj.transform.rotation = fenceSpawnRot;
            }

            fenceObj.tag = "Telekinesable";

            var fenceComp = fenceObj.GetComponent<CraftedFence>();
            if (fenceComp == null) fenceComp = fenceObj.AddComponent<CraftedFence>();
            fenceComp.Initialize(currentLength);

            var rb = fenceObj.GetComponent<Rigidbody>();
            if (rb == null) rb = fenceObj.AddComponent<Rigidbody>();
            rb.mass = 5f;
            rb.isKinematic = true;
            rb.useGravity = false;

            // Animasi conveyor keluar ke arah depan (-Z)
            float duration = 1.2f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                fenceObj.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                yield return null;
            }
            fenceObj.transform.position = endPos;

            // Pagar tetap kinematic di atas conveyor sampai diangkat Telekinesis Olly
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            _isCrafting = false;
            UpdateDisplay();
            OnFenceCrafted?.Invoke();
        }

        /// <summary>
        /// Dicatat jika pagar yang dicetak salah/tidak pas di lahan.
        /// </summary>
        public void RegisterWrongCraft()
        {
            _failuresCount++;
            PlaySound(errorSound);
            UpdateDisplay();

            Debug.Log($"[FenceCraftingMachine] Kesalahan craft pagar: {_failuresCount}/{maxFailureCount}");

            if (_failuresCount >= maxFailureCount)
            {
                TriggerGameOver();
            }
        }

        private void TriggerGameOver()
        {
            Debug.LogError("[FenceCraftingMachine] GAME OVER! Terlalu banyak kesalahan craft pagar (2x). Mengulang dari checkpoint.");
            OnGameOver?.Invoke();

            // Respawn semua pemain ke Checkpoint Boss / Chapter 2
            var players = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in players)
            {
                int pNum = p.name.Contains("2") ? 2 : 1;
                PlayerRespawnSystem.KillAndRespawn(p, pNum);
            }
        }

        private void UpdateDisplay()
        {
            if (lengthDisplayText == null)
            {
                var found = transform.Find("LengthDisplay_Text");
                if (found != null) lengthDisplayText = found.GetComponent<TMPro.TextMeshPro>();
            }
            if (quotaDisplayText == null)
            {
                var found = transform.Find("QuotaDisplay_Text");
                if (found != null) quotaDisplayText = found.GetComponent<TMPro.TextMeshPro>();
            }

            if (lengthDisplayText != null)
            {
                lengthDisplayText.gameObject.SetActive(true);
                lengthDisplayText.transform.localPosition = new Vector3(0f, 3.85f, -0.6f);
                lengthDisplayText.transform.localRotation = Quaternion.identity;
                lengthDisplayText.text = $"<color=#FFEE44><b>Panjang: {currentLength}m</b></color>";
                lengthDisplayText.fontSize = 4.2f;
                lengthDisplayText.alignment = TMPro.TextAlignmentOptions.Center;
            }

            if (quotaDisplayText != null)
            {
                quotaDisplayText.gameObject.SetActive(true);
                quotaDisplayText.transform.localPosition = new Vector3(0f, 3.4f, -0.6f);
                quotaDisplayText.transform.localRotation = Quaternion.identity;
                string salahStr = _failuresCount > 0 ? $" | <color=#FF4444>Salah: {_failuresCount}/{maxFailureCount}</color>" : "";
                quotaDisplayText.text = $"Sisa: {maxCraftCount - _totalCraftsUsed}/{maxCraftCount}{salahStr}";
                quotaDisplayText.fontSize = 2.6f;
                quotaDisplayText.alignment = TMPro.TextAlignmentOptions.Center;
            }

            var visuals = GetComponent<FarmlandMachineVisuals>();
            if (visuals != null)
            {
                visuals.UpdateMonitorDisplay();
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
