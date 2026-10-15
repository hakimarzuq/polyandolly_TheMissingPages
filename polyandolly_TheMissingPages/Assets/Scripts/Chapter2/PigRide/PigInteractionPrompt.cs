using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Trigger area interaksi di dekat babi.
    /// Pemain berjalan mendekat, melihat prompt visual 3D di atas babi, dan menaiki babi HANYA jika menekan tombol [X] di Gamepad atau [E]/[X] di Keyboard.
    /// - Hanya aktif jika pemain berada dalam radius dekat babi (interactionRadius).
    /// - Tidak mengizinkan mount jika babi sudah mencapai finish line (IsFinished).
    /// - Input yang diterima strictly [X] (Gamepad buttonWest) dan [E]/[X] (Keyboard), BUKAN tombol aksi lainnya (A/B/Y/RB).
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
        [Tooltip("Radius deteksi pemain mendekati babi untuk memunculkan prompt.")]
        [SerializeField] private float interactionRadius = 2.2f;

        [SerializeField] private string playerTag = "Player";

        private readonly List<GameObject> _nearbyPlayers = new List<GameObject>();
        private TMPro.TextMeshPro _promptTmp;
        private bool _isPlayerNear = false;
        private bool _isPromptDisabled = false;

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

        /// <summary>
        /// Dipanggil saat balapan babi selesai agar prompt tidak muncul lagi di arena selanjutnya.
        /// </summary>
        public void DisablePrompt()
        {
            _isPromptDisabled = true;
            _isPlayerNear = false;
            if (promptVisual != null) promptVisual.SetActive(false);
            _nearbyPlayers.Clear();
            enabled = false;
        }

        private void Update()
        {
            if (_isPromptDisabled) return;

            if (pigController != null && (pigController.IsMounted || pigController.IsFinished))
            {
                _isPlayerNear = false;
                if (promptVisual != null && promptVisual.activeSelf)
                {
                    promptVisual.SetActive(false);
                }
                return;
            }

            _isPlayerNear = CheckPlayerProximity();

            if (promptVisual != null)
            {
                if (promptVisual.activeSelf != _isPlayerNear)
                {
                    promptVisual.SetActive(_isPlayerNear);
                }

                if (_isPlayerNear)
                {
                    Camera cam = Camera.main;
                    if (cam != null)
                    {
                        promptVisual.transform.rotation = cam.transform.rotation;
                    }
                }
            }

            // HANYA naiki babi jika pemain menekan tombol [X] / [E] secara sengaja dan sedang berada di dekat babi!
            if (_isPlayerNear)
            {
                if (CheckInteractInputPressed())
                {
                    MountPig();
                }
            }
        }

        private bool CheckPlayerProximity()
        {
            if (pigController != null && (pigController.IsMounted || pigController.IsFinished))
            {
                return false;
            }

            Vector3 pigPos = pigController != null ? pigController.transform.position : transform.position;

            // 1. Cek pemain terdekat via BasePlayerController
            var bpcList = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var bpc in bpcList)
            {
                if (bpc != null && bpc.gameObject.activeInHierarchy)
                {
                    if (Vector3.Distance(pigPos, bpc.transform.position) <= interactionRadius)
                    {
                        return true;
                    }
                }
            }

            // 2. Cek tag "Player"
            var players = GameObject.FindGameObjectsWithTag(playerTag);
            foreach (var p in players)
            {
                if (p != null && p.activeInHierarchy)
                {
                    if (Vector3.Distance(pigPos, p.transform.position) <= interactionRadius)
                    {
                        return true;
                    }
                }
            }

            // 3. Cek trigger collider list
            if (_nearbyPlayers.Count > 0)
            {
                for (int i = _nearbyPlayers.Count - 1; i >= 0; i--)
                {
                    if (_nearbyPlayers[i] == null || !_nearbyPlayers[i].activeInHierarchy)
                    {
                        _nearbyPlayers.RemoveAt(i);
                    }
                    else if (Vector3.Distance(pigPos, _nearbyPlayers[i].transform.position) <= interactionRadius)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool CheckInteractInputPressed()
        {
            if (!_isPlayerNear) return false;
            if (pigController != null && (pigController.IsMounted || pigController.IsFinished)) return false;

            // HANYA tombol [X] di Gamepad (buttonWest) atau [E] / [X] di Keyboard!
            // JANGAN PERNAH gunakan buttonSouth (A), buttonEast (B), buttonNorth (Y), atau rightShoulder (RB)!
            bool pressed = false;

            if (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame)
            {
                pressed = true;
            }

            if (!pressed)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    var pad = Gamepad.all[i];
                    if (pad != null && pad.buttonWest.wasPressedThisFrame)
                    {
                        pressed = true;
                        break;
                    }
                }
            }

            if (!pressed)
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.xKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
                {
                    pressed = true;
                }
            }

            return pressed;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isPromptDisabled || (pigController != null && pigController.IsFinished)) return;

            if (IsValidPlayer(other, out GameObject playerObj))
            {
                if (!_nearbyPlayers.Contains(playerObj))
                {
                    _nearbyPlayers.Add(playerObj);
                }
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (_isPromptDisabled || (pigController != null && pigController.IsFinished)) return;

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
            if (pigController == null || pigController.IsMounted || pigController.IsFinished) return;
            if (!_isPlayerNear) return;

            if (promptVisual != null) promptVisual.SetActive(false);

            // Kumpulkan semua pemain aktif (Poly & Olly)
            var allPlayers = new List<GameObject>();

            var bpcList = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            foreach (var bpc in bpcList)
            {
                if (bpc != null && bpc.gameObject.activeInHierarchy && !allPlayers.Contains(bpc.gameObject))
                {
                    allPlayers.Add(bpc.gameObject);
                }
            }

            var foundPlayers = GameObject.FindGameObjectsWithTag(playerTag);
            foreach (var p in foundPlayers)
            {
                if (p != null && p.activeInHierarchy && !allPlayers.Contains(p))
                {
                    allPlayers.Add(p);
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

            // Validasi ketat: pastikan minimal ada 1 pemain yang berada di dekat babi
            Vector3 pigPos = pigController.transform.position;
            bool hasPlayerClose = false;
            foreach (var p in allPlayers)
            {
                if (p != null && Vector3.Distance(pigPos, p.transform.position) <= interactionRadius + 0.6f)
                {
                    hasPlayerClose = true;
                    break;
                }
            }

            if (!hasPlayerClose)
            {
                Debug.LogWarning("[PigInteractionPrompt] Pemain terlalu jauh dari babi untuk menaiki babi.");
                return;
            }

            Debug.Log("<color=green>[PigInteractionPrompt]</color> Pemain menekan tombol [X] naik babi! Babi mulai berjalan melaju.");
            pigController.Mount(allPlayers);
            _nearbyPlayers.Clear();
        }
    }
}
