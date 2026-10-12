using System.Collections.Generic;
using UnityEngine;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Trigger area interaksi di sekitar babi.
    /// Menampilkan instruksi "Tekan E untuk Naik Babi" dan memasukkan player ke dalam babi saat E ditekan.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PigInteractionPrompt : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Komponen kontroler babi utama.")]
        [SerializeField] private PigMountController pigController;

        [Tooltip("Objek visual teks/prompt 3D 'Tekan E untuk Naik'.")]
        [SerializeField] private GameObject promptVisual;

        [Header("Settings")]
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private string playerTag = "Player";

        private readonly List<GameObject> _nearbyPlayers = new List<GameObject>();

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

            if (promptVisual != null)
            {
                promptVisual.SetActive(false);
            }
        }

        private void Update()
        {
            if (pigController != null && pigController.IsMounted)
            {
                if (promptVisual != null) promptVisual.SetActive(false);
                return;
            }

            if (_nearbyPlayers.Count > 0)
            {
                if (promptVisual != null) promptVisual.SetActive(true);

                if (Input.GetKeyDown(interactKey))
                {
                    MountPig();
                }
            }
            else
            {
                if (promptVisual != null) promptVisual.SetActive(false);
            }
        }

        private void OnTriggerEnter(Collider other)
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

            return false;
        }

        private void MountPig()
        {
            if (pigController != null)
            {
                if (promptVisual != null) promptVisual.SetActive(false);
                pigController.Mount(new List<GameObject>(_nearbyPlayers));
                _nearbyPlayers.Clear();
            }
        }
    }
}
