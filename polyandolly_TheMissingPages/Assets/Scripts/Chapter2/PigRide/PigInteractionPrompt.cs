using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using PolyAndOlly.UI;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Trigger area interaksi di dekat babi.
    /// Pemain berjalan mendekat, melihat prompt visual kapsul InteractableUI di atas babi,
    /// dan menaiki babi jika menekan tombol [X] di Gamepad atau [E] di Keyboard.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PigInteractionPrompt : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Komponen kontroler babi utama.")]
        [SerializeField] private PigMountController pigController;

        [Tooltip("Objek visual teks/prompt 3D di atas babi (legacy).")]
        [SerializeField] private GameObject promptVisual;

        [Header("Settings")]
        [Tooltip("Radius deteksi pemain mendekati babi untuk memunculkan prompt.")]
        [SerializeField] private float interactionRadius = 2.2f;

        [SerializeField] private string playerTag = "Player";

        private readonly List<GameObject> _nearbyPlayers = new List<GameObject>();
        private InteractableUI _interactUI;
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

            if (interactionRadius < 2.8f)
            {
                interactionRadius = 2.8f;
            }

            // Modern InteractableUI Pill Badge
            _interactUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, "Naik Babi", interactionRadius);
            if (_interactUI != null)
            {
                _interactUI.TargetPlayer = PromptTargetPlayer.Anyone;
                _interactUI.MaxDistance = interactionRadius;
                _interactUI.PromptOffset = new Vector3(0f, 0.55f, 0f);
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

            // Hide old raw 3D TextMesh in favor of InteractableUI
            if (promptVisual != null)
            {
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
            if (_interactUI != null) _interactUI.enabled = false;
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
                if (_interactUI != null && _interactUI.enabled) _interactUI.enabled = false;
                if (promptVisual != null && promptVisual.activeSelf) promptVisual.SetActive(false);
                return;
            }

            if (_interactUI != null && !_interactUI.enabled)
            {
                _interactUI.enabled = true;
            }

            _isPlayerNear = CheckPlayerProximity();

            // HANYA naiki babi jika pemain menekan tombol [X] / [E] secara sengaja dan sedang berada di dekat babi!
            if (_isPlayerNear)
            {
                if (CheckInteractInputPressed())
                {
                    MountPig();
                }
            }
        }

        private BasePlayerController GetNearestActivePlayer()
        {
            Vector3 pos = pigController != null ? pigController.transform.position : transform.position;
            BasePlayerController best = null;
            float bestDist = float.MaxValue;
            var bpcList = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            foreach (var bpc in bpcList)
            {
                if (bpc != null && bpc.gameObject.activeInHierarchy)
                {
                    float d = Vector3.Distance(pos, bpc.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = bpc;
                    }
                }
            }
            return best;
        }

        private bool CheckPlayerProximity()
        {
            if (pigController != null && (pigController.IsMounted || pigController.IsFinished))
            {
                return false;
            }

            Vector3 pigPos = pigController != null ? pigController.transform.position : transform.position;

            // 1. Cek pemain terdekat via BasePlayerController
            var bpcList = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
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
            if (PolyAndOlly.Lobby.PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI()) return false;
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
            if (_interactUI != null) _interactUI.enabled = false;
            pigController.Mount(allPlayers);
            _nearbyPlayers.Clear();
        }
    }
}
