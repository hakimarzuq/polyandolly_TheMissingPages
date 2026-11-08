using UnityEngine;
using PolyAndOlly.Puzzle;

namespace Chapter1.StudyMonument
{
    /// <summary>
    /// Monumen Tugu Geometri di area awal sebelum jembatan kaca.
    /// Memiliki SlamButton di depannya yang membuka GUI materi saat di-slam oleh pemain.
    /// </summary>
    public class GeometryStudyMonument : MonoBehaviour
    {
        [Header("Button Reference")]
        [SerializeField] private SlamButton slamButton;

        public SlamButton LinkedButton
        {
            get => slamButton;
            set => slamButton = value;
        }

        private void Awake()
        {
            ResolveButtonReference();
            RegisterListener();
        }

        private void Start()
        {
            // Re-check pada Start jika tombol baru ter-attach atau diatur via script setelah Awake
            if (slamButton == null)
            {
                ResolveButtonReference();
                RegisterListener();
            }
        }

        private void ResolveButtonReference()
        {
            if (slamButton == null)
            {
                slamButton = GetComponentInChildren<SlamButton>();
            }

            if (slamButton == null && transform.parent != null)
            {
                slamButton = transform.parent.GetComponentInChildren<SlamButton>();
            }

            if (slamButton == null)
            {
                slamButton = UnityEngine.Object.FindFirstObjectByType<SlamButton>();
            }
        }

        private void RegisterListener()
        {
            if (slamButton != null)
            {
                slamButton.OnButtonPressed.RemoveListener(HandleMonumentSlammed);
                slamButton.OnButtonPressed.AddListener(HandleMonumentSlammed);
            }
        }

        private void OnDestroy()
        {
            if (slamButton != null)
            {
                slamButton.OnButtonPressed.RemoveListener(HandleMonumentSlammed);
            }
        }

        private void HandleMonumentSlammed()
        {
            Debug.Log("<color=cyan>[GeometryStudyMonument]</color> Tombol Slam di depan Tugu ditekan! Membuka Ensiklopedia Geometri...");
            if (GeometryStudyGuideUI.Instance != null)
            {
                GeometryStudyGuideUI.Instance.Open();
            }
        }
    }
}
