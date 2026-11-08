using UnityEngine;

namespace Chapter2.CapsuleRide
{
    /// <summary>
    /// Efek visual mengapung, berputar, dan pencahayaan untuk model 3D Bangun Ruang
    /// di gerbang Chapter 2 Revisi.
    /// Menerapkan warna dari palet resmi (#89F336, #38A711, #F23598, #A835F2).
    /// </summary>
    [DisallowMultipleComponent]
    public class BangunRuangFloatingVisual : MonoBehaviour
    {
        [Header("Floating Animation")]
        [SerializeField] private float bobbingAmplitude = 0.15f;
        [SerializeField] private float bobbingFrequency = 1.5f;
        [SerializeField] private float rotationSpeed = 22.0f;
        [SerializeField] private Vector3 rotationAxis = new Vector3(0f, 1f, 0.25f);

        [Header("Appearance & Colors")]
        [SerializeField] private BangunRuangType shapeType;
        [SerializeField] private Color primaryColor = new Color(0.537f, 0.953f, 0.212f); // #89F336 Lime default

        private Vector3 _initialLocalPosition;
        private Quaternion _initialLocalRotation;
        private float _timeOffset;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _propBlock;

        public BangunRuangType ShapeType
        {
            get => shapeType;
            set => shapeType = value;
        }

        public Color PrimaryColor
        {
            get => primaryColor;
            set
            {
                primaryColor = value;
                ApplyColor();
            }
        }

        private void Awake()
        {
            _initialLocalPosition = transform.localPosition;
            _initialLocalRotation = transform.localRotation;
            _timeOffset = Random.Range(0f, 10f);
            _renderers = GetComponentsInChildren<Renderer>(true);
            _propBlock = new MaterialPropertyBlock();
            ApplyColor();
        }

        private void Update()
        {
            // Bobbing vertikal halus
            float newY = _initialLocalPosition.y + Mathf.Sin((Time.time + _timeOffset) * bobbingFrequency) * bobbingAmplitude;
            transform.localPosition = new Vector3(_initialLocalPosition.x, newY, _initialLocalPosition.z);

            // Rotasi berkesinambungan
            transform.Rotate(rotationAxis, rotationSpeed * Time.deltaTime, Space.Self);
        }

        public void ApplyColor()
        {
            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
            }
            if (_propBlock == null)
            {
                _propBlock = new MaterialPropertyBlock();
            }

            foreach (var rend in _renderers)
            {
                if (rend == null) continue;
                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", primaryColor);
                _propBlock.SetColor("_Color", primaryColor);
                _propBlock.SetColor("_EmissionColor", primaryColor * 0.45f);
                rend.SetPropertyBlock(_propBlock);
            }
        }

        public void SetHighlightSafe()
        {
            // Warna Lime terang #89F336
            PrimaryColor = new Color(0.537f, 0.953f, 0.212f);
        }

        public void SetHighlightHazard()
        {
            // Warna Hot Pink #F23598
            PrimaryColor = new Color(0.949f, 0.208f, 0.596f);
        }

        public void ResetPosition()
        {
            transform.localPosition = _initialLocalPosition;
            transform.localRotation = _initialLocalRotation;
        }
    }
}
