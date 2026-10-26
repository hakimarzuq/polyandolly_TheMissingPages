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
    [ExecuteAlways]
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

        private static readonly int[] SquarePresets = new int[] { 8, 12, 16, 20, 24, 28, 32 };
        private static readonly int[] TrianglePresets = new int[] { 3, 4, 6, 8, 10, 12 };

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            EnsureConveyorPoints();

            int[] presets = (currentShape == GrassShape.Square) ? SquarePresets : TrianglePresets;
            if (System.Array.IndexOf(presets, currentArea) < 0)
            {
                currentArea = (currentShape == GrassShape.Square) ? 20 : 6;
            }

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
        /// Tombol (Bentuk): Toggle antara Persegi dan Segitiga, menyetel nilai awal preset.
        /// </summary>
        public void ButtonToggleShape()
        {
            if (_isCrafting) return;

            currentShape = (currentShape == GrassShape.Square) ? GrassShape.Triangle : GrassShape.Square;
            currentArea = (currentShape == GrassShape.Square) ? 20 : 6;

            PlaySound(modeSwitchSound);
            UpdateDisplay();
            OnGrassConfigChanged?.Invoke(currentShape, currentArea);
        }

        /// <summary>
        /// Tombol (+): Lompat ke angka preset lebih tinggi berikutnya.
        /// </summary>
        public void ButtonAddArea()
        {
            if (_isCrafting) return;

            int[] presets = (currentShape == GrassShape.Square) ? SquarePresets : TrianglePresets;
            int idx = System.Array.IndexOf(presets, currentArea);
            if (idx < 0)
            {
                int next = presets[0];
                for (int i = 0; i < presets.Length; i++)
                {
                    if (presets[i] > currentArea) { next = presets[i]; break; }
                }
                currentArea = next;
            }
            else if (idx < presets.Length - 1)
            {
                currentArea = presets[idx + 1];
            }

            PlaySound(buttonClickSound);
            UpdateDisplay();
            OnGrassConfigChanged?.Invoke(currentShape, currentArea);
        }

        /// <summary>
        /// Tombol (-): Lompat ke angka preset lebih rendah sebelumnya.
        /// </summary>
        public void ButtonSubtractArea()
        {
            if (_isCrafting) return;

            int[] presets = (currentShape == GrassShape.Square) ? SquarePresets : TrianglePresets;
            int idx = System.Array.IndexOf(presets, currentArea);
            if (idx < 0)
            {
                int prev = presets[presets.Length - 1];
                for (int i = presets.Length - 1; i >= 0; i--)
                {
                    if (presets[i] < currentArea) { prev = presets[i]; break; }
                }
                currentArea = prev;
            }
            else if (idx > 0)
            {
                currentArea = presets[idx - 1];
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

            Vector3 startPos = conveyorSpawnPoint != null ? conveyorSpawnPoint.position : transform.position + new Vector3(0f, 0.7f, -0.4f);
            Vector3 endPos = conveyorEndPoint != null ? conveyorEndPoint.position : transform.position + new Vector3(0f, 0.7f, -2.4f);

            GameObject grassObj;
            if (grassPrefab != null)
            {
                grassObj = Instantiate(grassPrefab, startPos, transform.rotation);
            }
            else
            {
                grassObj = new GameObject($"CraftedGrass_{currentShape}_Area{currentArea}");
                grassObj.transform.position = startPos;
                grassObj.transform.rotation = transform.rotation;
            }

            grassObj.tag = "Telekinesable";

            var grassComp = grassObj.GetComponent<CraftedGrass>();
            if (grassComp == null) grassComp = grassObj.AddComponent<CraftedGrass>();
            grassComp.Initialize(currentShape, currentArea);

            var rb = grassObj.GetComponent<Rigidbody>();
            if (rb == null) rb = grassObj.AddComponent<Rigidbody>();
            rb.mass = 5f;
            rb.isKinematic = true;
            rb.useGravity = false;

            var col = grassObj.GetComponent<Collider>();
            if (col == null) grassObj.AddComponent<BoxCollider>();

            // Animasi conveyor keluar ke arah depan
            float duration = 1.2f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                grassObj.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                yield return null;
            }
            grassObj.transform.position = endPos;

            // Rumput tetap kinematic di atas conveyor sampai diangkat Telekinesis Olly
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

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
            if (shapeDisplayText == null)
            {
                var found = transform.Find("ShapeDisplay_Text") ?? transform.Find("Shape_Text");
                if (found != null) shapeDisplayText = found.GetComponent<TMPro.TextMeshPro>();
            }
            if (areaDisplayText == null)
            {
                var found = transform.Find("AreaDisplay_Text") ?? transform.Find("Area_Text");
                if (found != null) areaDisplayText = found.GetComponent<TMPro.TextMeshPro>();
            }
            if (statusDisplayText == null)
            {
                var found = transform.Find("StatusDisplay_Text") ?? transform.Find("Status_Text");
                if (found != null) statusDisplayText = found.GetComponent<TMPro.TextMeshPro>();
            }

            string shapeStr = (currentShape == GrassShape.Square) ? "Persegi" : "Segitiga";

            if (shapeDisplayText != null)
            {
                shapeDisplayText.gameObject.SetActive(true);
                shapeDisplayText.transform.localPosition = new Vector3(0f, 4.0f, -0.6f);
                shapeDisplayText.transform.localRotation = Quaternion.identity;
                shapeDisplayText.text = $"<color=#55FF88><b>Bentuk: {shapeStr}</b></color>";
                shapeDisplayText.fontSize = 3.6f;
                shapeDisplayText.alignment = TMPro.TextAlignmentOptions.Center;
            }

            if (areaDisplayText != null)
            {
                areaDisplayText.gameObject.SetActive(true);
                areaDisplayText.transform.localPosition = new Vector3(0f, 3.55f, -0.6f);
                areaDisplayText.transform.localRotation = Quaternion.identity;
                areaDisplayText.text = $"<color=#FFEE44><b>Luas: {currentArea}</b></color>";
                areaDisplayText.fontSize = 3.8f;
                areaDisplayText.alignment = TMPro.TextAlignmentOptions.Center;
            }

            if (statusDisplayText != null)
            {
                statusDisplayText.gameObject.SetActive(true);
                statusDisplayText.transform.localPosition = new Vector3(0f, 3.1f, -0.6f);
                statusDisplayText.transform.localRotation = Quaternion.identity;
                string salahStr = _failuresCount > 0 ? $" | <color=#FF4444>Salah: {_failuresCount}/{maxFailures}</color>" : "";
                statusDisplayText.text = $"Sisa Salah: {maxFailures - _failuresCount}/{maxFailures}{salahStr}";
                statusDisplayText.fontSize = 2.6f;
                statusDisplayText.alignment = TMPro.TextAlignmentOptions.Center;
            }

            var visuals = GetComponent<FarmlandMachineVisuals>();
            if (visuals != null)
            {
                visuals.UpdateMonitorDisplay();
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
