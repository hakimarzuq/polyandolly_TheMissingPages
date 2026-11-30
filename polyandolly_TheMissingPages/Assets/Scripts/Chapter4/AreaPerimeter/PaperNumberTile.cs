using UnityEngine;
using TMPro;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Satu kotak angka (1..20) atau tombol keypad kertas (0..9, Backspace, Enter) di atas lembaran kertas berpetak ala It Takes Two.
    /// Menampilkan overlay lingkaran pensil (tekstur Tex_PencilCircle) ketika Poly dan/atau Olly berdiri di atasnya.
    /// </summary>
    public class PaperNumberTile : MonoBehaviour
    {
        public const int BackspaceKeyCode = -1;
        public const int EnterKeyCode = -2;
        public const int NoTileCode = int.MinValue;

        [Header("Tile Identity")]
        [SerializeField] private int numberValue = 1;
        [SerializeField] private Vector2 cellHalfExtents = new Vector2(0.82f, 0.82f);

        [Header("Visual References")]
        [SerializeField] private Transform polyCircleHolder;
        [SerializeField] private Transform ollyCircleHolder;
        [SerializeField] private TextMeshPro numberLabel;

        [Header("Circle Animation")]
        [SerializeField] private float polyTargetScale = 0.96f;
        [SerializeField] private float ollyTargetScale = 1.00f;
        [SerializeField] private float overlapOuterScale = 1.16f;
        [SerializeField] private float popSpeed = 14f;

        private bool _hasPoly;
        private bool _hasOlly;
        private float _polyAnim;
        private float _ollyAnim;
        private float _polyYaw;
        private float _ollyYaw;
        private float _pressPulseTimer;

        public int NumberValue => numberValue;
        public Vector2 CellHalfExtents => cellHalfExtents;
        public bool HasPoly => _hasPoly;
        public bool HasOlly => _hasOlly;

        public void Configure(
            int value,
            Vector2 halfExtents,
            Transform polyHolder,
            Transform ollyHolder,
            TextMeshPro label,
            string overrideDisplayText = null)
        {
            numberValue = value;
            cellHalfExtents = halfExtents;
            polyCircleHolder = polyHolder;
            ollyCircleHolder = ollyHolder;
            numberLabel = label;

            if (numberLabel != null && overrideDisplayText != string.Empty)
            {
                numberLabel.text = overrideDisplayText ?? value.ToString();
            }

            SetOccupancy(false, false, true);
        }

        public void TriggerKeyPressPulse()
        {
            _pressPulseTimer = 0.18f;
        }

        public void SetOccupancy(bool hasPoly, bool hasOlly, bool immediate = false)
        {
            bool polyEntered = hasPoly && !_hasPoly;
            bool ollyEntered = hasOlly && !_hasOlly;

            _hasPoly = hasPoly;
            _hasOlly = hasOlly;

            if (polyEntered)
            {
                _polyYaw = Random.Range(-10f, 10f);
                _polyAnim = immediate ? 1f : 0.25f;
            }
            if (ollyEntered)
            {
                _ollyYaw = Random.Range(-10f, 10f) + 18f;
                _ollyAnim = immediate ? 1f : 0.25f;
            }

            if (immediate)
            {
                _polyAnim = _hasPoly ? 1f : 0f;
                _ollyAnim = _hasOlly ? 1f : 0f;
                ApplyVisuals();
            }
        }

        private void Update()
        {
            float targetPoly = _hasPoly ? 1f : 0f;
            float targetOlly = _hasOlly ? 1f : 0f;

            if (_pressPulseTimer > 0f)
            {
                _pressPulseTimer = Mathf.Max(0f, _pressPulseTimer - Time.deltaTime);
                float pulseT = Mathf.Sin((_pressPulseTimer / 0.18f) * Mathf.PI);
                transform.localScale = Vector3.one * (1f + pulseT * 0.09f);
            }
            else if (transform.localScale != Vector3.one)
            {
                transform.localScale = Vector3.one;
            }

            if (!Mathf.Approximately(_polyAnim, targetPoly) || !Mathf.Approximately(_ollyAnim, targetOlly) || _hasPoly || _hasOlly)
            {
                _polyAnim = Mathf.MoveTowards(_polyAnim, targetPoly, Time.deltaTime * popSpeed);
                _ollyAnim = Mathf.MoveTowards(_ollyAnim, targetOlly, Time.deltaTime * popSpeed);
                ApplyVisuals();
            }
        }

        private void ApplyVisuals()
        {
            if (polyCircleHolder != null)
            {
                bool showPoly = _polyAnim > 0.01f;
                if (polyCircleHolder.gameObject.activeSelf != showPoly)
                {
                    polyCircleHolder.gameObject.SetActive(showPoly);
                }
                if (showPoly)
                {
                    float overshoot = EvaluateBounceScale(_polyAnim);
                    float s = polyTargetScale * overshoot;
                    polyCircleHolder.localScale = new Vector3(s, 1f, s);
                    polyCircleHolder.localRotation = Quaternion.Euler(0f, _polyYaw + (_hasPoly ? Mathf.Sin(Time.time * 2.1f + numberValue) * 1.8f : 0f), 0f);
                }
            }

            if (ollyCircleHolder != null)
            {
                bool showOlly = _ollyAnim > 0.01f;
                if (ollyCircleHolder.gameObject.activeSelf != showOlly)
                {
                    ollyCircleHolder.gameObject.SetActive(showOlly);
                }
                if (showOlly)
                {
                    float targetBase = (_hasPoly && _hasOlly) ? overlapOuterScale : ollyTargetScale;
                    float overshoot = EvaluateBounceScale(_ollyAnim);
                    float s = targetBase * overshoot;
                    ollyCircleHolder.localScale = new Vector3(s, 1f, s);
                    ollyCircleHolder.localRotation = Quaternion.Euler(0f, _ollyYaw - (_hasOlly ? Mathf.Sin(Time.time * 2.3f + numberValue) * 1.8f : 0f), 0f);
                }
            }
        }

        private static float EvaluateBounceScale(float t)
        {
            t = Mathf.Clamp01(t);
            if (t >= 1f) return 1f;
            // Smooth curve dengan overshoot halus saat muncul
            return Mathf.Sin(t * Mathf.PI * 0.5f) + Mathf.Sin(t * Mathf.PI) * 0.14f;
        }
    }
}
