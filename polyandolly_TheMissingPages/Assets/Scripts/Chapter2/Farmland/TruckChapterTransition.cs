using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chapter2.Farmland
{
    /// <summary>
    /// Mengatur cutscene kedatangan Truk setelah perbaikan lahan selesai.
    /// Membuka pintu boks truk dan memicu transisi ke Chapter 3 saat kedua pemain masuk.
    /// </summary>
    public class TruckChapterTransition : MonoBehaviour
    {
        [Header("Scene Transition Settings")]
        [SerializeField] private string nextSceneName = "SC_Chapter3";
        [SerializeField] private bool requireBothPlayers = false;

        [Header("Truck Movement Animation")]
        [SerializeField] private Transform truckRoot;
        [SerializeField] private Vector3 offscreenStartPos = new Vector3(-35f, 0f, 170f);
        [SerializeField] private Vector3 parkingStopPos = new Vector3(-18f, 0f, 170f);
        [SerializeField] private float driveSpeed = 8f;

        [Header("Cargo Door Animation")]
        [SerializeField] private Transform rearDoorLeft;
        [SerializeField] private Transform rearDoorRight;
        [SerializeField] private float doorOpenAngle = 110f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip truckHornSound;
        [SerializeField] private AudioClip doorOpenSound;

        private bool _isTruckArrived = false;
        private bool _isTransitioning = false;
        private readonly HashSet<GameObject> _playersInTruck = new HashSet<GameObject>();

        private void OnEnable()
        {
            FarmPlotSocketManager.OnAllPlotsRepaired += TriggerTruckArrival;
        }

        private void OnDisable()
        {
            FarmPlotSocketManager.OnAllPlotsRepaired -= TriggerTruckArrival;
        }

        private void Awake()
        {
            if (truckRoot != null)
            {
                truckRoot.position = offscreenStartPos;
                truckRoot.gameObject.SetActive(false); // Sembunyikan dulu sampai puzzle selesai
            }
        }

        /// <summary>
        /// Dipanggil otomatis saat kedua lahan selesai diperbaiki.
        /// </summary>
        public void TriggerTruckArrival()
        {
            if (_isTruckArrived) return;
            StartCoroutine(TruckArrivalRoutine());
        }

        private IEnumerator TruckArrivalRoutine()
        {
            _isTruckArrived = true;

            if (truckRoot != null)
            {
                truckRoot.gameObject.SetActive(true);
                truckRoot.position = offscreenStartPos;

                if (audioSource != null && truckHornSound != null)
                {
                    audioSource.PlayOneShot(truckHornSound);
                }

                // Animasi truk berjalan maju di sumbu X
                while (Vector3.Distance(truckRoot.position, parkingStopPos) > 0.1f)
                {
                    truckRoot.position = Vector3.MoveTowards(truckRoot.position, parkingStopPos, driveSpeed * Time.deltaTime);
                    yield return null;
                }

                truckRoot.position = parkingStopPos;
            }

            yield return new WaitForSeconds(0.6f);

            // Buka pintu boks belakang
            yield return StartCoroutine(OpenRearDoorsRoutine());
        }

        private IEnumerator OpenRearDoorsRoutine()
        {
            if (audioSource != null && doorOpenSound != null)
            {
                audioSource.PlayOneShot(doorOpenSound);
            }

            float duration = 1.2f;
            float elapsed = 0f;

            Quaternion leftStartRot = rearDoorLeft != null ? rearDoorLeft.localRotation : Quaternion.identity;
            Quaternion rightStartRot = rearDoorRight != null ? rearDoorRight.localRotation : Quaternion.identity;

            Quaternion leftEndRot = leftStartRot * Quaternion.Euler(0f, -doorOpenAngle, 0f);
            Quaternion rightEndRot = rightStartRot * Quaternion.Euler(0f, doorOpenAngle, 0f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                if (rearDoorLeft != null) rearDoorLeft.localRotation = Quaternion.Slerp(leftStartRot, leftEndRot, t);
                if (rearDoorRight != null) rearDoorRight.localRotation = Quaternion.Slerp(rightStartRot, rightEndRot, t);

                yield return null;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isTransitioning) return;

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _playersInTruck.Add(other.gameObject);
                Debug.Log($"[TruckTransition] Player '{other.name}' masuk ke dalam boks truk ({_playersInTruck.Count}/2)!");

                CheckTransitionReady();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (_playersInTruck.Contains(other.gameObject))
            {
                _playersInTruck.Remove(other.gameObject);
            }
        }

        private void CheckTransitionReady()
        {
            bool ready = !requireBothPlayers ? (_playersInTruck.Count >= 1) : (_playersInTruck.Count >= 2);

            if (ready && !_isTransitioning)
            {
                _isTransitioning = true;
                Debug.Log($"[TruckTransition] KEDUA PEMAIN SUDAH DI DALAM TRUK! Memulai transisi ke '{nextSceneName}'...");
                StartCoroutine(TransitionRoutine());
            }
        }

        private IEnumerator TransitionRoutine()
        {
            yield return new WaitForSeconds(1.0f);

            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.LogWarning($"[TruckTransition] Scene '{nextSceneName}' belum terdaftar di Build Settings!");
            }
        }
    }
}
