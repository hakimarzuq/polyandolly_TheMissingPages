using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Chapter5.Cannon;

namespace Chapter5.Rocket
{
    /// <summary>
    /// Stasiun perakitan roket peluru di dekat Meriam Bulan.
    /// Menerima 3 bagian geometri bangun ruang secara berurutan:
    /// 1. Ekor: Kubus (CubeBase)
    /// 2. Badan: Tabung (CylinderBody)
    /// 3. Ujung: Kerucut (ConeTip)
    /// Setelah ketiga bagian terpasang, menyatukannya menjadi 1 roket peluru utuh
    /// dan memasukkannya ke dalam kamar peluru Meriam Bulan.
    /// </summary>
    public class RocketAssemblerLoader : MonoBehaviour
    {
        [Header("Socket Snapping Transforms")]
        [SerializeField] private Transform baseSocket;       // Posisi Kubus (Y = 0)
        [SerializeField] private Transform bodySocket;       // Posisi Tabung (Y = 1.6)
        [SerializeField] private Transform tipSocket;        // Posisi Kerucut (Y = 3.6)
        [SerializeField] private Transform assemblyRoot;     // Parent roket gabungan
        [SerializeField] private Transform cannonChamberPoint;

        [Header("Target Cannon")]
        [SerializeField] private GiantMoonCannon targetCannon;

        [Header("Visual & Feedback")]
        [SerializeField] private TextMesh statusDisplayText;
        [SerializeField] private Light assemblyLight;
        [SerializeField] private ParticleSystem assembleSparkParticles;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip partSnapSound;
        [SerializeField] private AudioClip rocketFullyAssembledFanfare;
        [SerializeField] private AudioClip chamberLoadSound;

        private bool _hasBase = false;
        private bool _hasBody = false;
        private bool _hasTip = false;
        private bool _isAssembling = false;
        private bool _isLoadedIntoCannon = false;

        public bool IsFullyAssembled => _hasBase && _hasBody && _hasTip;
        public bool IsLoadedIntoCannon => _isLoadedIntoCannon;
        public bool IsAssembling => _isAssembling;

        public event Action OnRocketAssembled;
        public event Action OnRocketLoadedIntoCannon;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            UpdateStatusDisplay();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsFullyAssembled) return;

            var part = other.GetComponent<RocketComponentPart>();
            if (part != null && !part.IsSnapped)
            {
                TrySnapPart(part);
            }
        }

        public void TrySnapPart(RocketComponentPart part)
        {
            if (part == null || part.IsSnapped) return;

            Transform targetSocket = null;

            if (part.PartType == RocketPartType.CubeBase && !_hasBase)
            {
                targetSocket = baseSocket != null ? baseSocket : transform;
                _hasBase = true;
            }
            else if (part.PartType == RocketPartType.CylinderBody && _hasBase && !_hasBody)
            {
                targetSocket = bodySocket != null ? bodySocket : transform;
                _hasBody = true;
            }
            else if (part.PartType == RocketPartType.ConeTip && _hasBase && _hasBody && !_hasTip)
            {
                targetSocket = tipSocket != null ? tipSocket : transform;
                _hasTip = true;
            }
            else
            {
                Debug.Log($"[RocketAssembler] Bagian '{part.PartType}' belum dapat dipasang (urutan: Kubus -> Tabung -> Kerucut)!");
                return;
            }

            if (targetSocket != null)
            {
                part.SnapToAssembly(targetSocket, () =>
                {
                    if (audioSource != null && partSnapSound != null)
                    {
                        audioSource.PlayOneShot(partSnapSound);
                    }

                    if (assembleSparkParticles != null)
                    {
                        assembleSparkParticles.transform.position = targetSocket.position;
                        assembleSparkParticles.Play();
                    }

                    UpdateStatusDisplay();

                    if (IsFullyAssembled)
                    {
                        StartCoroutine(CompleteAssemblyAndLoadRoutine());
                    }
                });
            }
        }

        private IEnumerator CompleteAssemblyAndLoadRoutine()
        {
            _isAssembling = true;
            Debug.Log("[RocketAssembler] SELURUH 3 BAGIAN ROKET TERPASANG LENGKAP!");

            if (statusDisplayText != null) statusDisplayText.text = "ROKET UTUH! MEMASUKKAN KE MERIAM...";
            if (assemblyLight != null) assemblyLight.color = Color.cyan;

            if (audioSource != null && rocketFullyAssembledFanfare != null)
            {
                audioSource.PlayOneShot(rocketFullyAssembledFanfare);
            }

            OnRocketAssembled?.Invoke();
            yield return new WaitForSeconds(1.2f);

            // Geser roket dari meja perakitan masuk ke moncong/kamar meriam
            if (assemblyRoot != null && cannonChamberPoint != null)
            {
                Vector3 startPos = assemblyRoot.position;
                Vector3 endPos = cannonChamberPoint.position;
                float elapsed = 0f;
                float duration = 1.5f;

                if (audioSource != null && chamberLoadSound != null)
                {
                    audioSource.PlayOneShot(chamberLoadSound);
                }

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    t = t * t * (3f - 2f * t); // Smoothstep
                    assemblyRoot.position = Vector3.Lerp(startPos, endPos, t);
                    yield return null;
                }

                assemblyRoot.SetParent(cannonChamberPoint, true);
            }

            _isLoadedIntoCannon = true;
            if (statusDisplayText != null) statusDisplayText.text = "ROKET SIAP DI DALAM MERIAM!";
            if (assemblyLight != null) assemblyLight.color = Color.green;

            if (targetCannon != null)
            {
                targetCannon.SetRocketLoaded(true);
            }

            Debug.Log("[RocketAssembler] ROKET SUKSES DIMUAT KE DALAM MERIAM BULAN!");
            OnRocketLoadedIntoCannon?.Invoke();
        }

        private void UpdateStatusDisplay()
        {
            if (statusDisplayText != null && !IsFullyAssembled)
            {
                string baseText = _hasBase ? "[OK]" : "[--]";
                string bodyText = _hasBody ? "[OK]" : "[--]";
                string tipText = _hasTip ? "[OK]" : "[--]";
                statusDisplayText.text = $"RAKIT ROKET 3D:\n1. Kubus Ekor: {baseText}\n2. Tabung Badan: {bodyText}\n3. Kerucut Ujung: {tipText}";
            }
        }
    }
}
