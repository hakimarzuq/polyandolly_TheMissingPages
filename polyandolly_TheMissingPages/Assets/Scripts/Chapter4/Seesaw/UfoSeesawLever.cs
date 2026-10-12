using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.Seesaw
{
    /// <summary>
    /// Ayunan Jungkat-Jungkit (Seesaw) di dalam UFO.
    /// Memperhitungkan berat:
    /// - Player 1: 50 kg
    /// - Player 2: 80 kg
    /// - Block A (Pemberat): 30 kg
    /// Jika Player 1 (50kg) + Block A (30kg) di Sisi Kiri, dan Player 2 (80kg) di Sisi Kanan -> Seimbang.
    /// Ketika Player 2 melompat/menginjak sisi kanan dengan momentum kuat,
    /// Player 1 di sisi kiri akan terlempar (diluncurkan) ke platform observasi atas!
    /// </summary>
    public class UfoSeesawLever : MonoBehaviour
    {
        [Header("Seesaw Transforms")]
        [SerializeField] private Transform beamTransform;
        [SerializeField] private Transform leftLaunchPoint;
        [SerializeField] private Transform rightLaunchPoint;

        [Header("Weight Configuration")]
        [SerializeField] private float p1Weight = 50f;
        [SerializeField] private float p2Weight = 80f;
        [SerializeField] private float blockAWeight = 30f;

        [Header("Tilt & Physics Settings")]
        [SerializeField] private float maxTiltAngle = 18f;
        [SerializeField] private float tiltSpeed = 4f;
        [SerializeField] private float launchUpwardVelocity = 15f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip seesawTiltSound;
        [SerializeField] private AudioClip launchPlayerSound;

        private readonly HashSet<Collider> _leftOccupants = new HashSet<Collider>();
        private readonly HashSet<Collider> _rightOccupants = new HashSet<Collider>();

        private float _targetAngleZ = 0f;
        private float _currentAngleZ = 0f;

        public float CurrentLeftWeight { get; private set; }
        public float CurrentRightWeight { get; private set; }

        public event Action<GameObject> OnPlayerLaunched;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (beamTransform == null) beamTransform = transform;
        }

        private void Update()
        {
            CalculateWeights();

            // Rotasikan bilah jungkat-jungkit halus menuju target tilt
            _currentAngleZ = Mathf.MoveTowards(_currentAngleZ, _targetAngleZ, tiltSpeed * 10f * Time.deltaTime);
            if (beamTransform != null)
            {
                beamTransform.localRotation = Quaternion.Euler(0f, 0f, _currentAngleZ);
            }
        }

        public void RegisterOccupant(Collider col, bool isLeftSide, bool entered)
        {
            var targetSet = isLeftSide ? _leftOccupants : _rightOccupants;

            if (entered)
            {
                targetSet.Add(col);
                CheckLaunchCondition(isLeftSide, col);
            }
            else
            {
                targetSet.Remove(col);
            }
        }

        private void CalculateWeights()
        {
            CurrentLeftWeight = SumWeights(_leftOccupants);
            CurrentRightWeight = SumWeights(_rightOccupants);

            float weightDiff = CurrentRightWeight - CurrentLeftWeight; // > 0 miring ke kanan (-Z), < 0 miring ke kiri (+Z)

            if (Mathf.Abs(weightDiff) < 5f)
            {
                _targetAngleZ = 0f; // Seimbang
            }
            else if (weightDiff > 0)
            {
                _targetAngleZ = -maxTiltAngle; // Sisi kanan turun, sisi kiri terangkat
            }
            else
            {
                _targetAngleZ = maxTiltAngle; // Sisi kiri turun, sisi kanan terangkat
            }
        }

        private float SumWeights(HashSet<Collider> set)
        {
            float total = 0f;
            foreach (var col in set)
            {
                if (col == null) continue;
                string n = col.gameObject.name.ToLower();

                if (n.Contains("player") || col.CompareTag("Player"))
                {
                    if (n.Contains("2") || n.Contains("dolly") || n.Contains("p2"))
                    {
                        total += p2Weight;
                    }
                    else
                    {
                        total += p1Weight;
                    }
                }
                else if (n.Contains("block") || n.Contains("pemberat"))
                {
                    total += blockAWeight;
                }
                else
                {
                    total += 20f;
                }
            }
            return total;
        }

        private void CheckLaunchCondition(bool isLeftSide, Collider enteringCol)
        {
            // Jika Player 2 masuk ke sisi kanan sementara Player 1 ada di sisi kiri
            if (!isLeftSide) // Masuk sisi kanan
            {
                string n = enteringCol.gameObject.name.ToLower();
                bool isP2 = n.Contains("2") || n.Contains("dolly") || n.Contains("p2") || (SumWeights(new HashSet<Collider> { enteringCol }) >= p2Weight);

                if (isP2)
                {
                    // Lontarkan semua player yang ada di sisi kiri
                    foreach (var leftCol in _leftOccupants)
                    {
                        if (leftCol != null && (leftCol.CompareTag("Player") || leftCol.name.ToLower().Contains("player")))
                        {
                            LaunchPlayer(leftCol.gameObject);
                        }
                    }
                }
            }
        }

        private void LaunchPlayer(GameObject player)
        {
            Debug.Log($"[UfoSeesaw] Melontarkan Player '{player.name}' ke platform observasi atas!");

            if (audioSource != null && launchPlayerSound != null)
            {
                audioSource.PlayOneShot(launchPlayerSound);
            }

            // Gunakan Rigidbody atau CharacterController impuls ke atas
            var rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, launchUpwardVelocity, rb.linearVelocity.z);
            }

            var cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                // Simple launch coroutine jika CharacterController aktif
                StartCoroutine(LaunchCharacterControllerRoutine(cc));
            }

            OnPlayerLaunched?.Invoke(player);
        }

        private System.Collections.IEnumerator LaunchCharacterControllerRoutine(CharacterController cc)
        {
            float elapsed = 0f;
            float duration = 0.8f;
            while (elapsed < duration && cc != null)
            {
                elapsed += Time.deltaTime;
                float verticalSpeed = Mathf.Lerp(launchUpwardVelocity, 0f, elapsed / duration);
                cc.Move(Vector3.up * verticalSpeed * Time.deltaTime);
                yield return null;
            }
        }
    }
}
