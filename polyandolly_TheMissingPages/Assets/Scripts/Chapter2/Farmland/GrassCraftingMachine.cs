using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using Chapter1.Common;
using TMPro;

namespace Chapter2.Farmland
{
    /// <summary>
    /// Mesin Pencetak Rumput (Grass Tile Crafting Machine).
    /// - Tombol Mode: Persegi (Normal) vs Segitiga (Kelipatan x2: 2, 4, 8, 16, 32).
    /// - Tombol: Tambah (+), Kurang (-), Craft.
    /// - Maksimal 5x kesalahan (Game Over jika gagal 5x).
    /// </summary>
    public class GrassCraftingMachine : MonoBehaviour
    {
        [Header("Crafting Settings")]
        [SerializeField] private GrassShape currentShape = GrassShape.Square;
        [SerializeField] private int currentArea = 4;
        [SerializeField] private int maxFailures = 5;

        [Header("Conveyor & Output")]
        [SerializeField] private Transform conveyorSpawnPoint;
        [SerializeField] private Transform conveyorEndPoint;
        [SerializeField] private GameObject grassPrefab;

        [Header("UI / 3D Text Display")]
        [SerializeField] private TextMeshPro shapeDisplayText;
        [SerializeField] private TextMeshPro areaDisplayText;
        [SerializeField] private TextMeshPro statusDisplayText;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip buttonClickSound;
        [SerializeField] private AudioClip modeSwitchSound;
        [SerializeField] private AudioClip craftSound;
        [SerializeField] private AudioClip errorSound;

        [Header("Events")]
        public UnityEvent<GrassShape, int> OnGrassConfigChanged;
        public UnityEvent OnGrassCrafted;
        public UnityEvent OnGameOver;

        private int _failuresCount = 0;
        private bool _isCrafting = false;

        public GrassShape CurrentShape => currentShape;
        public int CurrentArea => currentArea;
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

                bool toggleShape = (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame));
                bool sub = (pad != null && (pad.dpad.left.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame));
                bool add = (pad != null && (pad.dpad.right.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame));
                bool craft = (pad != null && pad.buttonWest.wasPressedThisFrame);

                if (kb != null)
                {
                    if (kb.tKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) toggleShape = true;
                    if (kb.qKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) sub = true;
                    if (kb.eKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) add = true;
                    if (kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) craft = true;
                }

                try
                {
                    if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)) toggleShape = true;
                    if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftArrow)) sub = true;
                    if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.RightArrow)) add = true;
                    if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetButtonDown("Fire1")) craft = true;
                }
                catch { }

                if (toggleShape)
                {
                    ButtonToggleShape();
                }
                else if (sub)
                {
                    ButtonSubtractArea();
                }
                else if (add)
                {
                    ButtonAddArea();
                }
                else if (craft)
                {
                    ButtonCraftGrass();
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
        /// Tombol (Bentuk): Toggle antara Persegi dan Segitiga.
        /// </summary>
        public void ButtonToggleShape()
        {
            if (_isCrafting) return;

            currentShape = (currentShape == GrassShape.Square) ? GrassShape.Triangle : GrassShape.Square;

            // Reset/sesuaikan nilai awal area yang sesuai
            if (currentShape == GrassShape.Triangle)
            {
                if (currentArea < 2 || !IsPowerOfTwo(currentArea))
                {
                    currentArea = 2;
                }
            }

            PlaySound(modeSwitchSound);
            UpdateDisplay();
            OnGrassConfigChanged?.Invoke(currentShape, currentArea);
        }

        /// <summary>
        /// Tombol (+): Tambah luas rumput.
        /// </summary>
        public void ButtonAddArea()
        {
            if (_isCrafting) return;

            if (currentShape == GrassShape.Square)
            {
                currentArea = Mathf.Clamp(currentArea + 1, 1, 32);
            }
            else // Segitiga: kelipatan x2 (2, 4, 8, 16, 32)
            {
                currentArea = Mathf.Clamp(currentArea * 2, 2, 32);
            }

            PlaySound(buttonClickSound);
            UpdateDisplay();
            OnGrassConfigChanged?.Invoke(currentShape, currentArea);
        }

        /// <summary>
        /// Tombol (-): Kurangi luas rumput.
        /// </summary>
        public void ButtonSubtractArea()
        {
            if (_isCrafting) return;

            if (currentShape == GrassShape.Square)
            {
                currentArea = Mathf.Clamp(currentArea - 1, 1, 32);
            }
            else // Segitiga: bagi 2
            {
                currentArea = Mathf.Max(2, currentArea / 2);
            }

            PlaySound(buttonClickSound);
            UpdateDisplay();
            OnGrassConfigChanged?.Invoke(currentShape, currentArea);
        }

        /// <summary>
        /// Tombol (Craft): Cetak rumput dan keluarkan dari conveyor.
        /// </summary>
        public void ButtonCraftGrass()
        {
            if (_isCrafting) return;

            StartCoroutine(CraftRoutine());
        }

        private IEnumerator CraftRoutine()
        {
            _isCrafting = true;
            PlaySound(craftSound);

            Vector3 startPos = conveyorSpawnPoint != null ? conveyorSpawnPoint.position : transform.position + Vector3.up * 0.5f;
            Vector3 endPos = conveyorEndPoint != null ? conveyorEndPoint.position : startPos + transform.forward * 2.5f;

            GameObject grassObj;
            if (grassPrefab != null)
            {
                grassObj = Instantiate(grassPrefab, startPos, transform.rotation);
            }
            else
            {
                grassObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                grassObj.name = $"CraftedGrass_{currentShape}_Area{currentArea}";
                grassObj.transform.position = startPos;
                grassObj.transform.rotation = transform.rotation;
                var rend = grassObj.GetComponent<Renderer>();
                if (rend != null) rend.material.color = new Color(0.2f, 0.7f, 0.2f);
            }

            grassObj.tag = "Telekinesable";

            var grassComp = grassObj.GetComponent<CraftedGrass>();
            if (grassComp == null) grassComp = grassObj.AddComponent<CraftedGrass>();
            grassComp.Initialize(currentShape, currentArea);

            var rb = grassObj.GetComponent<Rigidbody>();
            if (rb == null) rb = grassObj.AddComponent<Rigidbody>();
            rb.mass = 5f;
            rb.isKinematic = true;

            var col = grassObj.GetComponent<Collider>();
            if (col == null) grassObj.AddComponent<BoxCollider>();

            // Animasi conveyor keluar
            float duration = 1.0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                grassObj.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                yield return null;
            }

            if (rb != null) rb.isKinematic = false;

            _isCrafting = false;
            UpdateDisplay();
            OnGrassCrafted?.Invoke();
        }

        /// <summary>
        /// Dicatat jika rumput yang dicetak salah / berlebih.
        /// </summary>
        public void RegisterWrongCraft()
        {
            _failuresCount++;
            PlaySound(errorSound);
            UpdateDisplay();

            Debug.Log($"[GrassCraftingMachine] Kesalahan craft rumput: {_failuresCount}/{maxFailures}");

            if (_failuresCount >= maxFailures)
            {
                TriggerGameOver();
            }
        }

        private void TriggerGameOver()
        {
            Debug.LogError("[GrassCraftingMachine] GAME OVER! Terlalu banyak kesalahan craft rumput (5x). Mengulang dari checkpoint.");
            OnGameOver?.Invoke();

            var players = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in players)
            {
                int pNum = p.name.Contains("2") ? 2 : 1;
                PlayerRespawnSystem.KillAndRespawn(p, pNum);
            }
        }

        private void UpdateDisplay()
        {
            if (shapeDisplayText != null)
            {
                shapeDisplayText.text = $"Bentuk: {currentShape}";
            }

            if (areaDisplayText != null)
            {
                areaDisplayText.text = $"Luas: {currentArea}";
            }

            if (statusDisplayText != null)
            {
                statusDisplayText.text = $"Salah: {_failuresCount}/{maxFailures}";
            }
        }

        private bool IsPowerOfTwo(int x)
        {
            return (x != 0) && ((x & (x - 1)) == 0);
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
