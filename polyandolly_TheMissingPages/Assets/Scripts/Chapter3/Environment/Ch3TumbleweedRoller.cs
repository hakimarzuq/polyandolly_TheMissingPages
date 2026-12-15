using UnityEngine;

namespace Chapter3.Environment
{
    /// <summary>
    /// Rolls & gently bounces a visual-only origami desert tumbleweed across a safe lane span,
    /// reacting to Ch3CanyonWindController's gust strength.
    /// </summary>
    public class Ch3TumbleweedRoller : MonoBehaviour
    {
        [SerializeField] private Vector3 startPos;
        [SerializeField] private Vector3 endPos;
        [SerializeField] private float baseSpeed = 2.6f;
        [SerializeField] private float phaseOffset = 0f;
        [SerializeField] private float radius = 0.56f;
        [SerializeField] private Ch3CanyonWindController windController;

        private float _progress;
        private float _spinAngle;

        public void Configure(Vector3 start, Vector3 end, float speed, float phase, Ch3CanyonWindController wind)
        {
            startPos = start;
            endPos = end;
            baseSpeed = speed;
            phaseOffset = phase;
            windController = wind;
            _progress = Mathf.Repeat(phase, 1f);
            transform.position = Vector3.Lerp(startPos, endPos, _progress) + Vector3.up * radius;
        }

        private void Update()
        {
            Vector3 span = endPos - startPos;
            float dist = span.magnitude;
            if (dist < 0.1f) return;

            float rawWind = windController != null ? windController.CurrentWindStrength : 0.65f;
            if (!float.IsFinite(rawWind)) rawWind = 0.65f;
            float windMul = Mathf.Lerp(0.65f, 1.85f, Mathf.Clamp01((rawWind - 0.5f) / 0.8f));
            float step = baseSpeed * windMul * Time.deltaTime;
            _progress = Mathf.Repeat(_progress + step / dist, 1f);
            if (!float.IsFinite(_progress)) _progress = Mathf.Repeat(phaseOffset, 1f);

            Vector3 p = Vector3.Lerp(startPos, endPos, _progress);
            float hop = Mathf.Abs(Mathf.Sin((_progress * dist * 0.85f) + phaseOffset * 6f)) * 0.34f * Mathf.Clamp(windMul, 0.7f, 1.4f);
            p.y += radius + hop;
            transform.position = p;

            Vector3 dir = span / dist;
            Vector3 rollAxis = Vector3.Cross(Vector3.up, dir).normalized;
            _spinAngle += (step / Mathf.Max(0.2f, radius)) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.AngleAxis(_spinAngle, rollAxis) * Quaternion.AngleAxis(Mathf.Sin(_progress * 12f) * 14f, Vector3.up);
        }
    }
}
