using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter1.RiverCrossing
{
    /// <summary>
    /// Tombol puzzle penyeberangan sungai Chapter 1.
    /// Didesain khusus untuk diaktifkan dengan kemampuan Ground Slam:
    /// Pemain harus LOMPAT (tombol A) lalu DASH/SLAM KE BAWAH (tombol B) membentur tombol ini.
    /// Bekerja selaras 100% dengan script PlayerSlam buatan rekan tim tanpa mengubah kontrol karakter.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PressureButton : MonoBehaviour
    {
        [Header("Visual Feedback")]
        [Tooltip("Transform bagian tombol yang bergerak turun.")]
        [SerializeField] private Transform buttonCap;

        [Tooltip("Seberapa dalam tombol tertekan ke bawah.")]
        [SerializeField] private float pressDepth = 0.25f;

        [Tooltip("Kecepatan transisi turun tombol.")]
        [SerializeField] private float moveSpeed = 10f;

        [Header("Prompt Visual")]
        [Tooltip("Label teks petunjuk di atas tombol.")]
        [SerializeField] private TMPro.TextMeshPro promptTextMesh;

        [Header("Audio & Effects")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pressSound;
        [SerializeField] private ParticleSystem slamImpactVFX;

        [Header("Events")]
        [Tooltip("Dipanggil saat tombol berhasil di-slam (true = aktif).")]
        public UnityEvent<bool> OnPressedStateChanged;

        public bool IsPressed { get; private set; }

        private Vector3 _unpressedLocalPos;
        private Vector3 _pressedLocalPos;

        private void Awake()
        {
            if (buttonCap == null)
            {
                buttonCap = transform;
            }

            _unpressedLocalPos = buttonCap.localPosition;
            _pressedLocalPos = _unpressedLocalPos - new Vector3(0f, pressDepth, 0f);

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            var slamBtn = GetComponent<PolyAndOlly.Puzzle.SlamButton>();
            if (slamBtn != null)
            {
                slamBtn.OnButtonPressed.AddListener(OnSlammed);
            }

            CreatePromptTextIfMissing();
            UpdatePromptUI();
        }

        private void CreatePromptTextIfMissing()
        {
            if (promptTextMesh != null) return;

            Transform existing = transform.Find("Prompt_Billboard_Text");
            if (existing != null)
            {
                promptTextMesh = existing.GetComponent<TMPro.TextMeshPro>();
                if (promptTextMesh != null) return;
            }

            GameObject promptGO = existing != null ? existing.gameObject : new GameObject("Prompt_Billboard_Text");
            if (existing == null)
            {
                promptGO.transform.SetParent(transform, false);
                promptGO.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            }

            var oldTm = promptGO.GetComponent<TextMesh>();
            if (oldTm != null) DestroyImmediate(oldTm);

            promptTextMesh = promptGO.GetComponent<TMPro.TextMeshPro>() ?? promptGO.AddComponent<TMPro.TextMeshPro>();
            promptTextMesh.alignment = TMPro.TextAlignmentOptions.Center;
            promptTextMesh.fontSize = 4.2f;
            promptTextMesh.fontStyle = TMPro.FontStyles.Bold;
            promptTextMesh.color = Color.yellow;
            promptTextMesh.text = "LOMPAT [A] & SLAM [B]\nUntuk Menekan Tombol!";
            var rt = promptTextMesh.rectTransform;
            if (rt != null) rt.sizeDelta = new Vector2(8f, 3f);
        }

        private void Update()
        {
            // Animasi posisi fisik tombol
            Vector3 targetPos = IsPressed ? _pressedLocalPos : _unpressedLocalPos;
            buttonCap.localPosition = Vector3.MoveTowards(buttonCap.localPosition, targetPos, moveSpeed * Time.deltaTime);

            // Hadapkan teks ke kamera utama
            if (promptTextMesh != null && Camera.main != null)
            {
                promptTextMesh.transform.rotation = Quaternion.LookRotation(promptTextMesh.transform.position - Camera.main.transform.position);
            }
        }

        /// <summary>
        /// Dipanggil oleh PlayerSlam (baik lewat interface SlamButton atau langsung) saat pemain membentur tombol dari udara!
        /// </summary>
        public void OnSlammed()
        {
            if (IsPressed) return;

            IsPressed = true;
            Debug.Log("<color=green>[PressureButton]</color> Tombol berhasil terkena Ground Slam (Lompat A -> Slam B)! Mengaktifkan batu sungai.");

            if (slamImpactVFX != null)
            {
                slamImpactVFX.Play();
            }

            if (audioSource != null && pressSound != null)
            {
                audioSource.PlayOneShot(pressSound);
            }

            UpdatePromptUI();
            OnPressedStateChanged?.Invoke(true);
        }

        private void UpdatePromptUI()
        {
            if (promptTextMesh == null) return;

            if (IsPressed)
            {
                promptTextMesh.color = Color.green;
                promptTextMesh.text = "SUKSES DI-SLAM!\nBatu Sungai Terbuka";
            }
            else
            {
                promptTextMesh.color = Color.yellow;
                promptTextMesh.text = "LOMPAT [A] & DASH KE BAWAH [B]\nUntuk Menekan Tombol!";
            }
        }

        // Hanya deteksi jika pemain melakukan Slam (Lompat [A] -> Slam/Dash ke bawah [B])
        private void OnTriggerEnter(Collider other)
        {
            CheckSlamInteraction(other.gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            CheckSlamInteraction(collision.gameObject);
        }

        private void CheckSlamInteraction(GameObject obj)
        {
            if (IsPressed) return;

            var slam = obj.GetComponent<PolyAndOlly.Player.PlayerSlam>() ?? obj.GetComponentInParent<PolyAndOlly.Player.PlayerSlam>();
            if (slam != null && (slam.IsDescending || slam.IsStunned))
            {
                OnSlammed();
            }
        }
    }
}
