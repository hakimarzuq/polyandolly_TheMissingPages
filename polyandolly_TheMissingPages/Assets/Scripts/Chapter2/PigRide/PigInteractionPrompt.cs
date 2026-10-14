using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Trigger area interaksi di sekitar babi.
    /// Menampilkan instruksi Pop-Up "TEKAN TOMBOL [X] DI GAMEPAD UNTUK MENAIKI BABI".
    /// Mendukung keyboard dan seluruh tipe gamepad (Xbox / PlayStation) via New Input System.
    /// Begitu pemain mendekat/menaiki atau menekan tombol, babi LANGSUNG jalan melaju.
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
        [Tooltip("Radius deteksi pemain mendekati babi.")]
        [SerializeField] private float interactionRadius = 8.5f;

        [Tooltip("Jarak sangat dekat untuk otomatis menaiki babi (langsung jalan).")]
        [SerializeField] private float autoMountRadius = 2.2f;

        [SerializeField] private string playerTag = "Player";

        private readonly List<GameObject> _nearbyPlayers = new List<GameObject>();
        private TextMesh _promptTextMesh;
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
                _promptTextMesh = promptVisual.GetComponent<TextMesh>() ?? promptVisual.GetComponentInChildren<TextMesh>();
                if (_promptTextMesh == null)
                {
                    _promptTextMesh = promptVisual.AddComponent<TextMesh>();
                }

                _promptTextMesh.text = "TEKAN TOMBOL [X] DI GAMEPAD UNTUK NAIK BABI";
                _promptTextMesh.fontSize = 34;
                _promptTextMesh.characterSize = 0.08f;
                _promptTextMesh.alignment = TextAlignment.Center;
                _promptTextMesh.anchor = TextAnchor.MiddleCenter;
                _promptTextMesh.color = new Color(1f, 0.95f, 0.2f); // Neon Gold
                _promptTextMesh.fontStyle = FontStyle.Bold;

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

            float closestDistance;
            _isPlayerNear = CheckPlayerProximity(out closestDistance);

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

            if (_isPlayerNear)
            {
                // 1. Jika tombol ditekan (Gamepad X / A / RB atau Keyboard E / X / Space)
                if (CheckInteractInputPressed())
                {
                    MountPig();
                    return;
                }

                // 2. Jika pemain menyentuh / berjalan sangat dekat ke babi, otomatis langsung naiki dan jalan!
                if (closestDistance <= autoMountRadius)
                {
                    MountPig();
                    return;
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
            GUI.Label(new Rect(x, y + 42, width, 22), "(Atau sentuh babi langsung / tekan [E], [X], [Space] di Keyboard)", _subStyle);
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

        private bool CheckPlayerProximity(out float closestDistance)
        {
            closestDistance = float.MaxValue;
            Vector3 myPos = transform.position;

            if (_nearbyPlayers.Count > 0)
            {
                for (int i = _nearbyPlayers.Count - 1; i >= 0; i--)
                {
                    if (_nearbyPlayers[i] == null || !_nearbyPlayers[i].activeInHierarchy)
                    {
                        _nearbyPlayers.RemoveAt(i);
                    }
                    else
                    {
                        float d = Vector3.Distance(myPos, _nearbyPlayers[i].transform.position);
                        if (d < closestDistance) closestDistance = d;
                    }
                }
                if (_nearbyPlayers.Count > 0) return true;
            }

            var players = GameObject.FindGameObjectsWithTag(playerTag);
            foreach (var p in players)
            {
                if (p != null && p.activeInHierarchy)
                {
                    float d = Vector3.Distance(myPos, p.transform.position);
                    if (d < closestDistance) closestDistance = d;
                    if (d <= interactionRadius)
                    {
                        return true;
                    }
                }
            }

            var bpcList = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var bpc in bpcList)
            {
                if (bpc != null && bpc.gameObject.activeInHierarchy)
                {
                    float d = Vector3.Distance(myPos, bpc.transform.position);
                    if (d < closestDistance) closestDistance = d;
                    if (d <= interactionRadius)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool CheckInteractInputPressed()
        {
            // 1. New Input System Gamepad
            if (Gamepad.current != null)
            {
                if (Gamepad.current.buttonWest.wasPressedThisFrame ||   // [X] Xbox / [Square] PS
                    Gamepad.current.buttonSouth.wasPressedThisFrame ||  // [A] Xbox / [Cross/X] PS
                    Gamepad.current.buttonNorth.wasPressedThisFrame ||  // [Y] Xbox / [Triangle] PS
                    Gamepad.current.buttonEast.wasPressedThisFrame ||   // [B] Xbox / [Circle] PS
                    Gamepad.current.rightShoulder.wasPressedThisFrame || // [RB]
                    Gamepad.current.leftShoulder.wasPressedThisFrame ||  // [LB]
                    Gamepad.current.rightTrigger.wasPressedThisFrame ||  // [RT]
                    Gamepad.current.startButton.wasPressedThisFrame)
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
                        pad.rightShoulder.wasPressedThisFrame ||
                        pad.leftShoulder.wasPressedThisFrame ||
                        pad.rightTrigger.wasPressedThisFrame ||
                        pad.startButton.wasPressedThisFrame)
                    {
                        return true;
                    }
                }
            }

            // 2. New Input System Keyboard
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.xKey.wasPressedThisFrame ||
                    kb.eKey.wasPressedThisFrame ||
                    kb.fKey.wasPressedThisFrame ||
                    kb.spaceKey.wasPressedThisFrame ||
                    kb.enterKey.wasPressedThisFrame ||
                    kb.numpadEnterKey.wasPressedThisFrame)
                {
                    return true;
                }
            }

            // 3. Fallback Legacy Safe Try
            try
            {
                if (Input.GetButtonDown("Fire1") || Input.GetButtonDown("Submit") || Input.GetButtonDown("Jump"))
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
                // Jika player langsung menabrak trigger babi, langsung naiki dan jalan!
                MountPig();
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
                MountPig();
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

                var bpcList = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                foreach (var bpc in bpcList)
                {
                    if (bpc != null && bpc.gameObject.activeInHierarchy && !allPlayers.Contains(bpc.gameObject))
                    {
                        allPlayers.Add(bpc.gameObject);
                    }
                }

                // Cek nama umum Poly dan Olly jika belum ditemukan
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

                Debug.Log($"<color=green>[PigInteractionPrompt]</color> Pemain menaiki babi! Babi langsung jalan melaju.");
                pigController.Mount(allPlayers);
                _nearbyPlayers.Clear();
            }
        }
    }
}
