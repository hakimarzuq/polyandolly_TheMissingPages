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
            UpdateDisplay();
        }

        private void Update()
        {
            CheckPlayerInput();
        }

        private void CheckPlayerInput()
        {
            if (_isCrafting) return;

            bool isPlayerNear = IsAnyPlayerNear();
            if (interactionPromptVisual != null)
            {
                interactionPromptVisual.SetActive(isPlayerNear);
            }

            if (isPlayerNear)
            {
                var pad = UnityEngine.InputSystem.Gamepad.all.Count > 0 ? UnityEngine.InputSystem.Gamepad.all[0] : UnityEngine.InputSystem.Gamepad.current;
                var kb = UnityEngine.InputSystem.Keyboard.current;

                bool sub = (pad != null && (pad.dpad.left.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame));
                bool add = (pad != null && (pad.dpad.right.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame));
                bool craft = (pad != null && (pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame));

                if (kb != null)
                {
                    if (kb.qKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) sub = true;
                    if (kb.eKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) add = true;
                    if (kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) craft = true;
                }

                try
                {
                    if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftArrow)) sub = true;
                    if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.RightArrow)) add = true;
                    if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetButtonDown("Fire1")) craft = true;
                }
                catch { }

                if (sub)
                {
                    ButtonSubtractLength();
                }
                else if (add)
                {
                    ButtonAddLength();
                }
                else if (craft)
                {
                    ButtonCraftFence();
                }
            }
        }

        private bool IsAnyPlayerNear()
        {
            var players = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in players)
            {
                if (p != null && p.activeInHierarchy && Vector3.Distance(transform.position, p.transform.position) <= interactionRadius)
                {
                    return true;
                }
            }
            return false;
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

            Vector3 startPos = conveyorSpawnPoint != null ? conveyorSpawnPoint.position : transform.position + Vector3.up * 0.5f;
            Vector3 endPos = conveyorEndPoint != null ? conveyorEndPoint.position : startPos + transform.forward * 2.5f;

            GameObject fenceObj;
            if (fencePrefab != null)
            {
                fenceObj = Instantiate(fencePrefab, startPos, transform.rotation);
            }
            else
            {
                fenceObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fenceObj.name = $"CraftedFence_Len{currentLength}";
                fenceObj.transform.position = startPos;
                fenceObj.transform.rotation = transform.rotation;
                var rend = fenceObj.GetComponent<Renderer>();
                if (rend != null) rend.material.color = new Color(0.7f, 0.5f, 0.3f);
            }

            fenceObj.tag = "Telekinesable";

            var fenceComp = fenceObj.GetComponent<CraftedFence>();
            if (fenceComp == null) fenceComp = fenceObj.AddComponent<CraftedFence>();
            fenceComp.Initialize(currentLength);

            var rb = fenceObj.GetComponent<Rigidbody>();
            if (rb == null) rb = fenceObj.AddComponent<Rigidbody>();
            rb.mass = 5f;
            rb.isKinematic = true;

            var col = fenceObj.GetComponent<Collider>();
            if (col == null) fenceObj.AddComponent<BoxCollider>();

            // Animasi conveyor keluar
            float duration = 1.0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                fenceObj.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                yield return null;
            }

            if (rb != null) rb.isKinematic = false;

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
            if (lengthDisplayText != null)
            {
                lengthDisplayText.text = $"Panjang: {currentLength}";
            }

            if (quotaDisplayText != null)
            {
                quotaDisplayText.text = $"Sisa: {maxCraftCount - _totalCraftsUsed} | Salah: {_failuresCount}/{maxFailureCount}";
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
