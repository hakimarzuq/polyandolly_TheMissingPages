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

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;

        private Coroutine _markAnimCoroutine;

        public string CurrentHeaderText => headerText != null ? headerText.text : string.Empty;
        public string CurrentFormulaText => formulaText != null ? formulaText.text : string.Empty;
        public string CurrentFeedbackText => feedbackText != null ? feedbackText.text : string.Empty;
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

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            HideMarks();
        }

        public void SetLockedDisplay(string phaseTitle, string npcName)
        {
            HideMarks();
            if (headerText != null) headerText.text = phaseTitle;
            if (formulaText != null) formulaText.text = "TERKUNCI";
            if (feedbackText != null) feedbackText.text = $"Tanya {npcName} terlebih dahulu!";
        }

        public void SetPromptDisplay(string phaseTitle, string formulaLine, string hintLine)
        {
            HideMarks();
            if (headerText != null) headerText.text = phaseTitle;
            if (formulaText != null) formulaText.text = formulaLine;
            if (feedbackText != null) feedbackText.text = hintLine;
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
                _markAnimCoroutine = StartCoroutine(PopMarkRoutine(checkMarkRoot, 0f));
            }

            if (audioSource != null)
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
                _markAnimCoroutine = StartCoroutine(PopMarkRoutine(wrongMarkRoot, 1.55f));
            }

            if (audioSource != null)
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
