using System.Collections;
using UnityEngine;
using TMPro;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Papan Tulis 3D gaya It Takes Two:
    /// Menampilkan soal rumus secara dinamis sesuai angka yang diinjak Poly & Olly,
    /// lalu otomatis menghitung jawaban dan memunculkan centang hijau (✓) atau silang merah (✗) bersuara.
    /// </summary>
    public class ChalkboardController : MonoBehaviour
    {
        [Header("Text Displays")]
        [SerializeField] private TextMeshPro headerText;
        [SerializeField] private TextMeshPro formulaText;
        [SerializeField] private TextMeshPro feedbackText;

        [Header("3D Chalk Marks (Dibangun dari Mesh 3D agar selalu tampil tajam)")]
        [SerializeField] private Transform checkMarkRoot;
        [SerializeField] private Transform wrongMarkRoot;

        [Header("Blueprint Mode (Fase 2 Sumur & Tahap Lanjutan)")]
        [SerializeField] private Renderer blueprintQuadRenderer;
        [SerializeField] private Material blueprintStage1Material;
        [SerializeField] private Material blueprintStage2Material;
        [SerializeField] private Material blueprintStage3Material;
        [SerializeField] private TextMeshPro blueprintAnswerText;
        [SerializeField] private TextMeshPro blueprintAnswerUnitText;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;

        private Coroutine _markAnimCoroutine;
        private static readonly Color InkNavyColor = new Color(0.06f, 0.17f, 0.36f, 1f);
        private static readonly Color InkCorrectColor = new Color(0.07f, 0.42f, 0.17f, 1f);
        private static readonly Color InkWrongColor = new Color(0.72f, 0.11f, 0.14f, 1f);

        public bool HasBlueprintMode => blueprintQuadRenderer != null;
        public bool HasBlueprintAnswerBox => blueprintAnswerText != null;
        public string CurrentHeaderText => headerText != null ? headerText.text : string.Empty;
        public string CurrentFormulaText => formulaText != null ? formulaText.text : string.Empty;
        public string CurrentFeedbackText => feedbackText != null ? feedbackText.text : string.Empty;
        public string CurrentBlueprintAnswerText => blueprintAnswerText != null ? blueprintAnswerText.text : string.Empty;
        public bool IsCheckmarkShowing => checkMarkRoot != null && checkMarkRoot.gameObject.activeSelf;

        public void ConfigureReferences(
            TextMeshPro header,
            TextMeshPro formula,
            TextMeshPro feedback,
            Transform checkRoot,
            Transform wrongRoot)
        {
            headerText = header;
            formulaText = formula;
            feedbackText = feedback;
            checkMarkRoot = checkRoot;
            wrongMarkRoot = wrongRoot;
            HideMarks();
        }

        public void ConfigureBlueprintReferences(
            Renderer quadRenderer,
            Material stage1Mat,
            Material stage2Mat,
            TextMeshPro answerText,
            Material stage3Mat = null)
        {
            blueprintQuadRenderer = quadRenderer;
            blueprintStage1Material = stage1Mat;
            blueprintStage2Material = stage2Mat;
            if (stage3Mat != null) blueprintStage3Material = stage3Mat;
            blueprintAnswerText = answerText;
        }

        public void ConfigureBlueprintUnitText(TextMeshPro unitText)
        {
            blueprintAnswerUnitText = unitText;
        }

        public void SetBlueprintMaterials(Material stage1Mat, Material stage2Mat)
        {
            blueprintStage1Material = stage1Mat;
            blueprintStage2Material = stage2Mat;
        }

        public void SetBlueprintStage3Material(Material stage3Mat)
        {
            blueprintStage3Material = stage3Mat;
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            EnsureStorybookRenderOrder();
            HideMarks();
        }

        private void EnsureStorybookRenderOrder()
        {
            foreach (string quadName in new[] { "BlueprintQuad", "RightNoteCard", "BottomHintStrip" })
            {
                Transform q = transform.Find(quadName);
                Renderer r = q != null ? q.GetComponent<Renderer>() : null;
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.renderQueue >= 3000)
                {
                    r.material.renderQueue = 2950;
                }
            }

            if (headerText != null) headerText.sortingOrder = 10;
            if (formulaText != null)
            {
                formulaText.sortingOrder = 10;
                formulaText.alignment = TextAlignmentOptions.TopLeft;
            }
            if (feedbackText != null)
            {
                feedbackText.sortingOrder = 10;
                feedbackText.alignment = TextAlignmentOptions.TopLeft;
            }
            if (blueprintAnswerText != null) blueprintAnswerText.sortingOrder = 10;
            if (blueprintAnswerUnitText != null) blueprintAnswerUnitText.sortingOrder = 10;
        }

        public void SetLockedDisplay(string phaseTitle, string npcName)
        {
            HideMarks();
            SetBlueprintActive(false, 0);
            if (headerText != null) headerText.text = phaseTitle;
            if (formulaText != null) formulaText.text = "TERKUNCI";
            if (feedbackText != null) feedbackText.text = "Bicara dengan paman terlebih dulu!";
        }

        private void UpdateAnswerUnitDisplay(string unitText, Color color, bool visible)
        {
            if (blueprintAnswerUnitText == null) return;
            bool show = visible && !string.IsNullOrEmpty(unitText);
            blueprintAnswerUnitText.gameObject.SetActive(show);
            if (show)
            {
                blueprintAnswerUnitText.text = unitText;
                blueprintAnswerUnitText.color = color;
            }
        }

        public void SetBlueprintLockedDisplay(string phaseTitle, string npcName)
        {
            HideMarks();
            SetBlueprintActive(true, 0);
            if (headerText != null) headerText.text = phaseTitle;
            if (formulaText != null) formulaText.text = "TERKUNCI";
            if (blueprintAnswerText != null)
            {
                blueprintAnswerText.text = "?";
                blueprintAnswerText.color = InkNavyColor;
            }
            UpdateAnswerUnitDisplay(null, InkNavyColor, false);
            if (feedbackText != null) feedbackText.text = "Bicara dengan paman terlebih dulu!";
        }

        public void SetBlueprintHiddenLockedDisplay(string headerTitle, string feedbackMessage)
        {
            HideMarks();
            SetBlueprintActive(false, 0);
            if (headerText != null) headerText.text = headerTitle;
            if (formulaText != null) formulaText.text = "Terkunci";
            UpdateAnswerUnitDisplay(null, InkNavyColor, false);
            if (feedbackText != null) feedbackText.text = feedbackMessage;
        }

        public void SetBlueprintPromptDisplay(int stageIndex, string headerTitle, string typedDigits, string hintLine, string statusFormula = null, string unitText = null)
        {
            HideMarks();
            SetBlueprintActive(true, stageIndex);
            if (headerText != null) headerText.text = headerTitle;
            if (formulaText != null) formulaText.text = statusFormula ?? string.Empty;
            if (blueprintAnswerText != null)
            {
                blueprintAnswerText.text = string.IsNullOrEmpty(typedDigits) ? "..." : typedDigits;
                blueprintAnswerText.color = InkNavyColor;
            }
            UpdateAnswerUnitDisplay(unitText, InkNavyColor, true);
            if (feedbackText != null) feedbackText.text = hintLine;
        }

        public void ShowBlueprintCorrect(int stageIndex, string finalDigits, string praiseLine, string statusFormula = null, string unitText = null)
        {
            SetBlueprintActive(true, stageIndex);
            if (blueprintAnswerText != null)
            {
                blueprintAnswerText.text = finalDigits;
                blueprintAnswerText.color = InkCorrectColor;
            }
            UpdateAnswerUnitDisplay(unitText, InkCorrectColor, true);
            ShowCorrect(statusFormula ?? string.Empty, praiseLine);
        }

        public void ShowBlueprintWrong(int stageIndex, string attemptedDigits, string correctionHint, string statusFormula = null, string unitText = null)
        {
            SetBlueprintActive(true, stageIndex);
            if (blueprintAnswerText != null)
            {
                blueprintAnswerText.text = string.IsNullOrEmpty(attemptedDigits) ? "?" : attemptedDigits;
                blueprintAnswerText.color = InkWrongColor;
            }
            UpdateAnswerUnitDisplay(unitText, InkWrongColor, true);
            ShowWrong(statusFormula ?? string.Empty, correctionHint);
        }

        private void SetBlueprintActive(bool active, int stageIndex)
        {
            if (blueprintQuadRenderer != null)
            {
                blueprintQuadRenderer.gameObject.SetActive(active);
                if (active)
                {
                    Material targetMat = stageIndex == 0
                        ? blueprintStage1Material
                        : (stageIndex >= 2 && blueprintStage3Material != null
                            ? blueprintStage3Material
                            : blueprintStage2Material);
                    if (targetMat != null)
                    {
                        blueprintQuadRenderer.sharedMaterial = targetMat;
                    }
                }
            }
            if (blueprintAnswerText != null)
            {
                blueprintAnswerText.gameObject.SetActive(active);
            }
            if (blueprintAnswerUnitText != null && !active)
            {
                blueprintAnswerUnitText.gameObject.SetActive(false);
            }
        }

        public void SetPromptDisplay(string phaseTitle, string formulaLine, string hintLine)
        {
            HideMarks();
            if (headerText != null) headerText.text = phaseTitle;
            if (formulaText != null) formulaText.text = formulaLine;
            if (feedbackText != null) feedbackText.text = hintLine;
        }

        public void PreviewBlueprintMarkImmediate(
            int stageIndex,
            string headerTitle,
            string digits,
            string statusFormula,
            string feedbackLine,
            bool showCheckmark,
            bool showCrossmark,
            string unitText = null)
        {
            HideMarks();
            SetBlueprintActive(true, stageIndex);
            if (headerText != null) headerText.text = headerTitle ?? string.Empty;
            if (formulaText != null) formulaText.text = statusFormula ?? string.Empty;
            if (feedbackText != null) feedbackText.text = feedbackLine ?? string.Empty;
            Color inkCol = showCheckmark
                ? InkCorrectColor
                : (showCrossmark ? InkWrongColor : InkNavyColor);
            if (blueprintAnswerText != null)
            {
                blueprintAnswerText.text = string.IsNullOrEmpty(digits) ? "..." : digits;
                blueprintAnswerText.color = inkCol;
            }
            UpdateAnswerUnitDisplay(unitText, inkCol, true);
            if (checkMarkRoot != null)
            {
                checkMarkRoot.localScale = Vector3.one;
                checkMarkRoot.gameObject.SetActive(showCheckmark);
            }
            if (wrongMarkRoot != null)
            {
                wrongMarkRoot.localScale = Vector3.one;
                wrongMarkRoot.gameObject.SetActive(showCrossmark);
            }
        }

        public void ShowCorrect(string completedEquation, string praiseLine)
        {
            if (_markAnimCoroutine != null) StopCoroutine(_markAnimCoroutine);
            if (formulaText != null) formulaText.text = completedEquation;
            if (feedbackText != null) feedbackText.text = praiseLine;

            if (wrongMarkRoot != null) wrongMarkRoot.gameObject.SetActive(false);
            if (checkMarkRoot != null)
            {
                checkMarkRoot.gameObject.SetActive(true);
                if (Application.isPlaying)
                    _markAnimCoroutine = StartCoroutine(PopMarkRoutine(checkMarkRoot, 0f));
                else
                    checkMarkRoot.localScale = Vector3.one;
            }

            if (Application.isPlaying && audioSource != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(Chapter4AudioSynth.GetChalkSuccessClip(), 0.85f);
            }
        }

        public void ShowWrong(string attemptedEquation, string correctionHint)
        {
            if (_markAnimCoroutine != null) StopCoroutine(_markAnimCoroutine);
            if (formulaText != null) formulaText.text = attemptedEquation;
            if (feedbackText != null) feedbackText.text = correctionHint;

            if (checkMarkRoot != null) checkMarkRoot.gameObject.SetActive(false);
            if (wrongMarkRoot != null)
            {
                wrongMarkRoot.gameObject.SetActive(true);
                if (Application.isPlaying)
                    _markAnimCoroutine = StartCoroutine(PopMarkRoutine(wrongMarkRoot, 1.55f));
                else
                    wrongMarkRoot.localScale = Vector3.one;
            }

            if (Application.isPlaying && audioSource != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(Chapter4AudioSynth.GetChalkWrongClip(), 0.8f);
            }
        }

        public void HideMarks()
        {
            if (_markAnimCoroutine != null)
            {
                StopCoroutine(_markAnimCoroutine);
                _markAnimCoroutine = null;
            }
            if (checkMarkRoot != null) checkMarkRoot.gameObject.SetActive(false);
            if (wrongMarkRoot != null) wrongMarkRoot.gameObject.SetActive(false);
        }

        private IEnumerator PopMarkRoutine(Transform target, float autoHideDelay)
        {
            if (target == null) yield break;

            float elapsed = 0f;
            const float popDur = 0.28f;
            while (elapsed < popDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / popDur);
                float scale = Mathf.Sin(t * Mathf.PI * 0.5f) + Mathf.Sin(t * Mathf.PI) * 0.24f;
                target.localScale = Vector3.one * Mathf.Max(0.01f, scale);
                yield return null;
            }
            target.localScale = Vector3.one;

            if (autoHideDelay > 0f)
            {
                yield return new WaitForSeconds(autoHideDelay);
                if (target != null) target.gameObject.SetActive(false);
            }
        }
    }
}
