using UnityEngine;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Controls the flying Animator loop (HoverFly / TalkFly) and 2D texture-based facial emotes
    /// on the 3D Superhero Calculator Guide's flat Guide_Face_Screen mesh.
    /// </summary>
    public class CalculatorGuideVisual : MonoBehaviour
    {
        [Header("Rig & Screen References")]
        [SerializeField] private Animator guideAnimator;
        [SerializeField] private Renderer faceScreenRenderer;

        [Header("2D Emote Textures")]
        [SerializeField] private Texture2D idleSmileTexture;
        [SerializeField] private Texture2D happyWinkTexture;
        [SerializeField] private Texture2D talkingTexture;
        [SerializeField] private Texture2D ideaStarTexture;

        [Header("Hover & Emote Tuning")]
        [SerializeField] private bool enableIdleHoverOffset = true;
        [SerializeField] private float hoverBaseHeight = 0.28f;
        [SerializeField] private bool respondToGlobalTutorialUI = true;
        [SerializeField] private bool forceTalking = false;

        private static readonly int IsTalkingHash = Animator.StringToHash("IsTalking");
        private static readonly int BaseMapProp = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexProp = Shader.PropertyToID("_MainTex");
        private static readonly int EmissionMapProp = Shader.PropertyToID("_EmissionMap");

        private MaterialPropertyBlock _mpb;
        private Vector3 _initialLocalPos;
        private Texture2D _lastAppliedTex;
        private float _emoteTimer;
        private bool _wasTalking;

        private void Awake()
        {
            _initialLocalPos = transform.localPosition;
            _mpb = new MaterialPropertyBlock();
            AutoBindIfNeeded();
        }

        private void OnEnable()
        {
            _emoteTimer = 0f;
            _lastAppliedTex = null;
            ApplyFaceTexture(idleSmileTexture != null ? idleSmileTexture : happyWinkTexture);
        }

        private void AutoBindIfNeeded()
        {
            if (guideAnimator == null)
            {
                guideAnimator = GetComponentInChildren<Animator>(true);
            }

            if (faceScreenRenderer == null)
            {
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "Guide_Face_Screen")
                    {
                        faceScreenRenderer = r;
                        break;
                    }
                }
            }
        }

        public void SetForceTalking(bool talking)
        {
            forceTalking = talking;
        }

        public void ConfigureReferences(
            Animator anim,
            Renderer screen,
            Texture2D idleTex,
            Texture2D winkTex,
            Texture2D talkTex,
            Texture2D ideaTex)
        {
            guideAnimator = anim;
            faceScreenRenderer = screen;
            idleSmileTexture = idleTex;
            happyWinkTexture = winkTex;
            talkingTexture = talkTex;
            ideaStarTexture = ideaTex;
        }

        private void Update()
        {
            bool talking = forceTalking || (respondToGlobalTutorialUI && TutorialGuideUI.IsOpen);

            if (guideAnimator != null)
            {
                guideAnimator.SetBool(IsTalkingHash, talking);
            }

            if (enableIdleHoverOffset)
            {
                float bob = hoverBaseHeight + Mathf.Sin(Time.time * 2.2f) * 0.06f;
                transform.localPosition = _initialLocalPos + new Vector3(0f, bob, 0f);
            }

            if (talking != _wasTalking)
            {
                _wasTalking = talking;
                _emoteTimer = 0f;
            }

            _emoteTimer += Time.unscaledDeltaTime;

            Texture2D desired;
            if (talking)
            {
                float cycle = _emoteTimer % 2.4f;
                desired = (cycle < 1.55f)
                    ? (talkingTexture != null ? talkingTexture : happyWinkTexture)
                    : (ideaStarTexture != null ? ideaStarTexture : happyWinkTexture);
            }
            else
            {
                float cycle = _emoteTimer % 3.6f;
                desired = (cycle < 2.85f)
                    ? (idleSmileTexture != null ? idleSmileTexture : happyWinkTexture)
                    : (happyWinkTexture != null ? happyWinkTexture : idleSmileTexture);
            }

            if (desired != null && desired != _lastAppliedTex)
            {
                ApplyFaceTexture(desired);
            }
        }

        private void ApplyFaceTexture(Texture2D tex)
        {
            if (faceScreenRenderer == null || tex == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            _lastAppliedTex = tex;
            faceScreenRenderer.GetPropertyBlock(_mpb);
            _mpb.SetTexture(BaseMapProp, tex);
            _mpb.SetTexture(MainTexProp, tex);
            _mpb.SetTexture(EmissionMapProp, tex);
            faceScreenRenderer.SetPropertyBlock(_mpb);
        }
    }
}
