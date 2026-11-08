using System;
using UnityEngine;
using TMPro;

namespace Chapter2.CapsuleRide
{
    /// <summary>
    /// Gerbang Jawaban (Billboard) untuk Fase 2.
    /// Diletakkan di jalan pemain pasangan yang bertindak sebagai pemberi informasi jawaban.
    /// Menampilkan gapura terbuka yang aman dilewati di ketiga lajur,
    /// serta papan teks 3D besar di bagian atas gapura yang menerangkan bentuk target yang harus ditabrak pasangan.
    /// </summary>
    public class Fase2AnswerBillboard : MonoBehaviour
    {
        [Header("UI & Display")]
        [SerializeField] private TMP_Text answerTitleText;
        [SerializeField] private TMP_Text clueSubtitleText;
        [SerializeField] private Renderer billboardBackdropRenderer;
        [SerializeField] private Light billboardLight;

        [Header("Current Target Data")]
        [SerializeField] private BangunRuangType targetShape = BangunRuangType.Kubus;

        public BangunRuangType TargetShape => targetShape;

        private void Awake()
        {
            if (answerTitleText == null)
            {
                answerTitleText = GetComponentInChildren<TMP_Text>();
            }
        }

        /// <summary>
        /// Mengatur teks jawaban dan petunjuk ciri bangun ruang pada billboard.
        /// </summary>
        public void SetAnswer(BangunRuangType shape)
        {
            targetShape = shape;

            string shapeName = BangunRuangMetadata.GetIndonesianName(shape);
            string clue = BangunRuangMetadata.GetCharacteristicClue(shape);
            string symbol = BangunRuangMetadata.GetSymbol(shape);
            Color shapeColor = BangunRuangMetadata.GetTemplateColor(shape);

            if (answerTitleText != null)
            {
                answerTitleText.text = $"<b>{symbol} {shapeName}</b>";
                answerTitleText.color = shapeColor;
            }

            if (clueSubtitleText != null)
            {
                clueSubtitleText.text = $"<size=75%><i>\"{clue}\"</i></size>";
            }

            if (billboardBackdropRenderer != null)
            {
                billboardBackdropRenderer.material.color = Color.Lerp(Color.black, shapeColor, 0.25f);
                if (billboardBackdropRenderer.material.HasProperty("_EmissionColor"))
                {
                    billboardBackdropRenderer.material.EnableKeyword("_EMISSION");
                    billboardBackdropRenderer.material.SetColor("_EmissionColor", shapeColor * 0.4f);
                }
            }

            if (billboardLight != null)
            {
                billboardLight.color = shapeColor;
            }
        }
    }
}
