using UnityEngine;
using TMPro;
using Chapter1.Common;

namespace Chapter1.GlassBridge
{
    /// <summary>
    /// Proyektor Hint di lantai tempat partner berdiri.
    /// Menampilkan teks nama bangun datar yang harus diinjak oleh pemain di jembatan seberang.
    /// </summary>
    public class BridgeHintDisplay : MonoBehaviour
    {
        [Header("Target Bridge")]
        [Tooltip("Jembatan mana yang di-hint oleh proyektor ini (0 = jembatan Poly, 1 = jembatan Olly).")]
        [SerializeField] private int targetBridgeId = 0;

        [Header("UI Text References")]
        [SerializeField] private TMP_Text targetHeaderLabel;
        [SerializeField] private TMP_Text shapeNameText;
        [SerializeField] private TMP_Text propertiesHintText;
        [SerializeField] private Renderer glowFrameRenderer;

        [Header("Colors")]
        [SerializeField] private Color activeColor = new Color(0.2f, 0.95f, 1.0f);
        [SerializeField] private Color waitingColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);

        private Geometry2DShapeType currentShape;
        private bool isHintActive = false;

        public int TargetBridgeId => targetBridgeId;
        public Geometry2DShapeType CurrentShape => currentShape;
        public bool IsHintActive => isHintActive;

        public void SetTargetHint(int stepIndex, Geometry2DShapeType targetShape, string partnerName, bool active)
        {
            currentShape = targetShape;
            isHintActive = active;

            var data = Geometry2DDatabase.GetData(targetShape);

            if (targetHeaderLabel != null)
            {
                targetHeaderLabel.text = active
                    ? $"[LANGKAH {stepIndex + 1}] PETUNJUK UNTUK {partnerName.ToUpper()}:"
                    : $"MENUNGGU GILIRAN {partnerName.ToUpper()}...";
            }

            if (shapeNameText != null)
            {
                shapeNameText.text = active ? data.displayName.ToUpper() : "---";
                shapeNameText.color = active ? data.themeColor : waitingColor;
            }

            if (propertiesHintText != null)
            {
                propertiesHintText.text = active
                    ? $"Ciri: {data.subtitle}\n{data.formulaDescription}"
                    : "Perhatikan jembatan pasanganmu...";
            }

            if (glowFrameRenderer != null && glowFrameRenderer.material != null)
            {
                Color borderCol = active ? data.themeColor : waitingColor;
                if (glowFrameRenderer.material.HasProperty("_Color")) glowFrameRenderer.material.SetColor("_Color", borderCol);
                if (glowFrameRenderer.material.HasProperty("_BaseColor")) glowFrameRenderer.material.SetColor("_BaseColor", borderCol);
            }
        }

        public void ClearHint()
        {
            isHintActive = false;
            if (targetHeaderLabel != null) targetHeaderLabel.text = "AREA AMAN";
            if (shapeNameText != null) shapeNameText.text = "BERSIAP UNTUK FASE BERIKUTNYA";
            if (propertiesHintText != null) propertiesHintText.text = "Kedua pemain berhasil melewati jembatan!";
        }
    }
}
