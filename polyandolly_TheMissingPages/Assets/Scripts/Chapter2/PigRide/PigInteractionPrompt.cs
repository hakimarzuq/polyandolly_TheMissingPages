using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Trigger area interaksi di dekat babi.
    /// Pemain berjalan mendekat, melihat prompt visual, dan menaiki babi HANYA jika menekan tombol [X] / [E].
    /// TIDAK PERNAH auto-mount saat play/spawn agar pemain bisa jalan dulu.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PigInteractionPrompt : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Komponen kontroler babi utama.")]
        [SerializeField] private PigMountController pigController;

        [Tooltip("Objek visual teks/prompt 3D di atas babi.")]
        [SerializeField] private GameObject promptVisual;

        [Header("Settings")]
        [Tooltip("Radius deteksi pemain mendekati babi untuk memunculkan prompt (misal 3.5m).")]
        [SerializeField] private float interactionRadius = 3.5f;

        [SerializeField] private string playerTag = "Player";

        private readonly List<GameObject> _nearbyPlayers = new List<GameObject>();
        private TMPro.TextMeshPro _promptTmp;
        private bool _isPlayerNear = false;

        // Custom GUI styles for OnGUI Pop-Up
        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _subStyle;
        private Texture2D _boxBgTexture;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            if (pigController == null)
            {
                pigController = GetComponentInParent<PigMountController>();
            }

            EnsurePromptVisual();
        }

        private void EnsurePromptVisual()
        {
            if (promptVisual == null)
            {
                Transform existing = transform.parent != null ? transform.parent.Find("PromptVisual_PressX") : transform.Find("PromptVisual_PressX");
                if (existing == null)
                {
                    existing = transform.parent != null ? transform.parent.Find("PromptVisual_PressE") : transform.Find("PromptVisual_PressE");
                }
                if (existing != null)
                {
                    promptVisual = existing.gameObject;
                }
            }

            if (promptVisual != null)
            {
                // Bersihkan TextMesh lama jika masih menempel
                var oldTm = promptVisual.GetComponent<TextMesh>();
                if (oldTm != null) DestroyImmediate(oldTm);

                _promptTmp = promptVisual.GetComponent<TMPro.TextMeshPro>() ?? promptVisual.AddComponent<TMPro.TextMeshPro>();

                var fontAsset = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                if (fontAsset != null)
                {
                    _promptTmp.font = fontAsset;
                }

                _promptTmp.text = "TEKAN [X] / [E] UNTUK NAIK BABI";
                _promptTmp.fontSize = 4.2f;
                _promptTmp.alignment = TMPro.TextAlignmentOptions.Center;
                _promptTmp.color = new Color(1f, 0.95f, 0.2f); // Neon Gold
                _promptTmp.fontStyle = TMPro.FontStyles.Bold;
                _promptTmp.rectTransform.sizeDelta = new Vector2(5.5f, 1.2f);

                promptVisual.SetActive(false);
            }
        }

        private void Update()
        {
            if (pigController != null && pigController.IsMounted)
            {
                _isPlayerNear = false;
                if (promptVisual != null) promptVisual.SetActive(false);
                return;
            }

            _isPlayerNear = CheckPlayerProximity();

            if (promptVisual != null)
            {
                promptVisual.SetActive(_isPlayerNear);

                if (_isPlayerNear)
                {
                    Camera cam = Camera.main;
                    if (cam != null)
                    {
                        promptVisual.transform.rotation = cam.transform.rotation;
                    }
                }
            }

            // HANYA naiki babi jika pemain menekan tombol interaksi secara sengaja!
            // TIDAK ADA auto-mount agar pemain bisa jalan dulu saat play.
            if (_isPlayerNear)
            {
                if (CheckInteractInputPressed())
                {
                    MountPig();
                }
            }
        }

        private void OnGUI()
        {
            if (pigController != null && pigController.IsMounted) return;
            if (!_isPlayerNear) return;

            InitGUIStyles();

            float width = Mathf.Min(600f, Screen.width * 0.85f);
            float height = 75f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - 110f;

            GUI.Box(new Rect(x, y, width, height), GUIContent.none, _boxStyle);
            GUI.Label(new Rect(x, y + 8, width, 32), "🎮 TEKAN TOMBOL [X] DI GAMEPAD UNTUK MENAIKI BABI", _headerStyle);
            GUI.Label(new Rect(x, y + 42, width, 22), "(Atau tekan tombol [E] / [X] di Keyboard)", _subStyle);
        }

        private void InitGUIStyles()
        {
            if (_boxStyle == null)
            {
                _boxBgTexture = new Texture2D(1, 1);
                _boxBgTexture.SetPixel(0, 0, new Color(0.05f, 0.05f, 0.08f, 0.90f));
                _boxBgTexture.Apply();

                _boxStyle = new GUIStyle(GUI.skin.box);
                _boxStyle.normal.background = _boxBgTexture;
                _boxStyle.border = new RectOffset(4, 4, 4, 4);

                _headerStyle = new GUIStyle();
                _headerStyle.alignment = TextAnchor.MiddleCenter;
                _headerStyle.fontSize = 20;
                _headerStyle.fontStyle = FontStyle.Bold;
                _headerStyle.normal.textColor = new Color(1f, 0.95f, 0.2f); // Gold

                _subStyle = new GUIStyle();
                _subStyle.alignment = TextAnchor.MiddleCenter;
                _subStyle.fontSize = 14;
                _subStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
            }
        }

        private bool CheckPlayerProximity()
        {
            Vector3 myPos = transform.position;

            // 1. Cek nearby players yang tercatat dari trigger
            if (_nearbyPlayers.Count > 0)
            {
                for (int i = _nearbyPlayers.Count - 1; i >= 0; i--)
                {
                    if (_nearbyPlayers[i] == null || !_nearbyPlayers[i].activeInHierarchy)
                    {
                        _nearbyPlayers.RemoveAt(i);
                    }
                    else if (Vector3.Distance(myPos, _nearbyPlayers[i].transform.position) <= interactionRadius)
                    {
                        return true;
                    }
                }
            }

            // 2. Cek semua pemain bertag "Player"
            var players = GameObject.FindGameObjectsWithTag(playerTag);
            foreach (var p in players)
            {
                if (p != null && p.activeInHierarchy)
                {
                    if (Vector3.Distance(myPos, p.transform.position) <= interactionRadius)
                    {
                        return true;
                    }
                }
            }

            // 3. Cek BasePlayerController
            var bpcList = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var bpc in bpcList)
            {
                if (bpc != null && bpc.gameObject.activeInHierarchy)
                {
                    if (Vector3.Distance(myPos, bpc.transform.position) <= interactionRadius)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool CheckInteractInputPressed()
        {
            // 1. Gamepad: Tombol [X] (Xbox buttonWest / PlayStation buttonSouth), [A] / [RB]
            if (Gamepad.current != null)
            {
                if (Gamepad.current.buttonWest.wasPressedThisFrame ||   // [X] Xbox
                    Gamepad.current.buttonSouth.wasPressedThisFrame ||  // [X] PlayStation / [A] Xbox
                    Gamepad.current.buttonNorth.wasPressedThisFrame ||  // [Y] Xbox
                    Gamepad.current.buttonEast.wasPressedThisFrame ||   // [B] Xbox
                    Gamepad.current.rightShoulder.wasPressedThisFrame)  // [RB]
                {
                    return true;
                }
            }

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                var pad = Gamepad.all[i];
                if (pad != null)
                {
                    if (pad.buttonWest.wasPressedThisFrame ||
                        pad.buttonSouth.wasPressedThisFrame ||
                        pad.buttonNorth.wasPressedThisFrame ||
                        pad.buttonEast.wasPressedThisFrame ||
                        pad.rightShoulder.wasPressedThisFrame)
                    {
                        return true;
                    }
                }
            }

            // 2. Keyboard: Tombol E, X, Enter
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.xKey.wasPressedThisFrame ||
                    kb.eKey.wasPressedThisFrame ||
                    kb.fKey.wasPressedThisFrame ||
                    kb.enterKey.wasPressedThisFrame ||
                    kb.numpadEnterKey.wasPressedThisFrame)
                {
                    return true;
                }
            }

            // 3. Fallback Legacy
            try
            {
                if (Input.GetButtonDown("Fire1") || Input.GetButtonDown("Submit"))
                {
                    return true;
                }
            }
            catch { }

            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsValidPlayer(other, out GameObject playerObj))
            {
                if (!_nearbyPlayers.Contains(playerObj))
                {
                    _nearbyPlayers.Add(playerObj);
                }
                // Catatan: TIDAK memanggil MountPig() di sini agar pemain bisa jalan dulu!
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (IsValidPlayer(other, out GameObject playerObj))
            {
                if (!_nearbyPlayers.Contains(playerObj))
                {
                    _nearbyPlayers.Add(playerObj);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsValidPlayer(other, out GameObject playerObj))
            {
                _nearbyPlayers.Remove(playerObj);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsValidPlayer(collision.collider, out GameObject playerObj))
            {
                if (!_nearbyPlayers.Contains(playerObj))
                {
                    _nearbyPlayers.Add(playerObj);
                }
                // Catatan: TIDAK memanggil MountPig() di sini agar pemain bisa jalan dulu!
            }
        }

        private bool IsValidPlayer(Collider other, out GameObject playerObj)
        {
            playerObj = null;

            if (other.CompareTag(playerTag))
            {
                playerObj = other.gameObject;
                return true;
            }

            if (other.transform.root.CompareTag(playerTag))
            {
                playerObj = other.transform.root.gameObject;
                return true;
            }

            var bpc = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (bpc != null)
            {
                playerObj = bpc.gameObject;
                return true;
            }

            return false;
        }

        public void MountPig()
        {
            if (pigController != null && !pigController.IsMounted)
            {
                if (promptVisual != null) promptVisual.SetActive(false);

                // Kumpulkan semua pemain aktif (Poly & Olly)
                var allPlayers = new List<GameObject>();

                var foundPlayers = GameObject.FindGameObjectsWithTag(playerTag);
                foreach (var p in foundPlayers)
                {
                    if (p != null && p.activeInHierarchy && !allPlayers.Contains(p))
                    {
                        allPlayers.Add(p);
                    }
                }

                var bpcList = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
                foreach (var bpc in bpcList)
                {
                    if (bpc != null && bpc.gameObject.activeInHierarchy && !allPlayers.Contains(bpc.gameObject))
                    {
                        allPlayers.Add(bpc.gameObject);
                    }
                }

                string[] playerNames = new string[] { "Poly", "Olly", "Poly_Player", "Olly_Player" };
                foreach (var n in playerNames)
                {
                    var go = GameObject.Find(n);
                    if (go != null && go.activeInHierarchy && !allPlayers.Contains(go))
                    {
                        allPlayers.Add(go);
                    }
                }

                if (allPlayers.Count == 0)
                {
                    allPlayers.AddRange(_nearbyPlayers);
                }

                Debug.Log($"<color=green>[PigInteractionPrompt]</color> Pemain menekan tombol naik! Babi mulai berjalan melaju.");
                pigController.Mount(allPlayers);
                _nearbyPlayers.Clear();
            }
        }
    }
}
