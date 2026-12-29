using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Off-world 3D studio rendering live animated monochrome-papercraft Olly & Poly sprinting side-by-side
    /// toward +X (right) into a transparent ARGB32 RenderTexture for the Loading Screen.
    /// Runs on AnimatorUpdateMode.UnscaledTime so running stays smooth across async scene transitions.
    /// </summary>
    public class LoadingScreen3DStage : MonoBehaviour
    {
        [SerializeField] private Vector3 stageOrigin = new Vector3(0f, -640f, 0f);
        [SerializeField] private int rtWidth = 512;
        [SerializeField] private int rtHeight = 288;

        private GameObject _stageRoot;
        private Camera _cam;
        private RenderTexture _rt;
        private Transform _ollyHolder;
        private Transform _polyHolder;
        private GameObject _ollyModel;
        private GameObject _polyModel;
        private Animator _ollyAnim;
        private Animator _polyAnim;
        private Material _paperMatPrimary;
        private Material _paperMatAccent;
        private bool _initialized;

        public RenderTexture Texture => _rt;

        public void EnsureActive()
        {
            EnsureStageBuilt();
            SetStageActive(true);
            ForceSprint(_ollyAnim, 0.0f);
            ForceSprint(_polyAnim, 0.42f);
        }

        public void SetPaused(bool paused)
        {
            SetStageActive(!paused);
        }

        private void OnDestroy()
        {
            ReleaseStage();
        }

        private void LateUpdate()
        {
            if (!_initialized || _stageRoot == null || !_stageRoot.activeSelf) return;

            EnsureSprintPlaying(_ollyAnim);
            EnsureSprintPlaying(_polyAnim);

            RecenterModelInHolder(_ollyHolder, _ollyModel);
            RecenterModelInHolder(_polyHolder, _polyModel);
        }

        private void EnsureStageBuilt()
        {
            if (_initialized && _stageRoot != null && _rt != null) return;

            GameObject ollyPref = Resources.Load<GameObject>("Prefabs/Olly_Player");
            GameObject polyPref = Resources.Load<GameObject>("Prefabs/Poly_Player");
            if (ollyPref == null && polyPref == null)
            {
                Debug.LogWarning("[LoadingScreen3DStage] Poly_Player / Olly_Player prefabs not found under Resources/Prefabs/.");
                return;
            }

            _stageRoot = new GameObject("LoadingScreen3DStage_Studio");
            _stageRoot.transform.position = stageOrigin;
            DontDestroyOnLoad(_stageRoot);

            _rt = new RenderTexture(rtWidth, rtHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "RT_LoadingRunners3D",
                antiAliasing = 4,
                filterMode = FilterMode.Bilinear,
                useMipMap = false
            };
            _rt.Create();

            CreateMonochromePaperMaterials();

            // Olly (left) trails Poly (right), both sprinting toward +X matching mockup composition
            if (ollyPref != null)
            {
                _ollyHolder = SpawnRunner(ollyPref, "Olly_LoadingRunner", new Vector3(-0.76f, 0f, 0.20f), 106f, 0.0f, out _ollyModel, out _ollyAnim);
            }
            if (polyPref != null)
            {
                _polyHolder = SpawnRunner(polyPref, "Poly_LoadingRunner", new Vector3(0.68f, 0f, -0.06f), 110f, 0.42f, out _polyModel, out _polyAnim);
            }

            GameObject camGo = new GameObject("LoadingRunnersCamera");
            camGo.transform.SetParent(_stageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.94f, -4.55f);
            camGo.transform.LookAt(_stageRoot.transform.TransformPoint(new Vector3(0f, 0.78f, 0f)), Vector3.up);

            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.fieldOfView = 31f;
            _cam.nearClipPlane = 0.2f;
            _cam.farClipPlane = 16f;
            _cam.depth = -18f;
            _cam.targetTexture = _rt;
            _cam.allowHDR = false;
            _cam.allowMSAA = true;

            var urpData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderType = CameraRenderType.Base;
            urpData.renderPostProcessing = false;
            urpData.renderShadows = false;
            urpData.requiresColorOption = CameraOverrideOption.Off;
            urpData.requiresDepthOption = CameraOverrideOption.Off;

            AddStudioLights();
            _initialized = true;
        }

        private void CreateMonochromePaperMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Standard");

            _paperMatPrimary = new Material(urpLit);
            _paperMatPrimary.color = new Color(0.95f, 0.95f, 0.95f, 1f);
            if (_paperMatPrimary.HasProperty("_BaseColor")) _paperMatPrimary.SetColor("_BaseColor", new Color(0.95f, 0.95f, 0.95f, 1f));
            if (_paperMatPrimary.HasProperty("_Smoothness")) _paperMatPrimary.SetFloat("_Smoothness", 0.05f);
            if (_paperMatPrimary.HasProperty("_Metallic")) _paperMatPrimary.SetFloat("_Metallic", 0f);

            _paperMatAccent = new Material(urpLit);
            _paperMatAccent.color = new Color(0.76f, 0.76f, 0.76f, 1f);
            if (_paperMatAccent.HasProperty("_BaseColor")) _paperMatAccent.SetColor("_BaseColor", new Color(0.76f, 0.76f, 0.76f, 1f));
            if (_paperMatAccent.HasProperty("_Smoothness")) _paperMatAccent.SetFloat("_Smoothness", 0.05f);
            if (_paperMatAccent.HasProperty("_Metallic")) _paperMatAccent.SetFloat("_Metallic", 0f);
        }

        private void ApplyMonochromePaperLook(GameObject model)
        {
            if (model == null || _paperMatPrimary == null) return;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                int slotCount = Mathf.Max(1, r.sharedMaterials != null ? r.sharedMaterials.Length : 1);
                Material[] mats = new Material[slotCount];
                for (int i = 0; i < slotCount; i++)
                {
                    mats[i] = (i % 2 == 1 && _paperMatAccent != null) ? _paperMatAccent : _paperMatPrimary;
                }
                r.sharedMaterials = mats;
            }
        }

        private Transform SpawnRunner(
            GameObject prefab,
            string rigName,
            Vector3 localPos,
            float yawDeg,
            float startNormTime,
            out GameObject modelOut,
            out Animator animOut)
        {
            GameObject holder = new GameObject(rigName);
            holder.transform.SetParent(_stageRoot.transform, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            bool prevActive = prefab.activeSelf;
            GameObject inst = Instantiate(prefab, holder.transform);
            inst.name = rigName + "_Model";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            modelOut = inst;

            string[][] orderedStripPasses =
            {
                new[] { "PlayerAudioController", "SecondaryBonePhysics", "PlayerSlam", "OllyTelekinesis", "PolyController", "OllyController", "BasePlayerController", "PlayerInput", "AudioSource", "AudioListener", "Camera" },
                new[] { "CapsuleCollider", "BoxCollider", "SphereCollider", "MeshCollider", "CharacterController", "Rigidbody" }
            };

            foreach (string[] passTypes in orderedStripPasses)
            {
                foreach (Component comp in inst.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null || comp is Transform) continue;
                    string tName = comp.GetType().Name;
                    for (int i = 0; i < passTypes.Length; i++)
                    {
                        if (tName == passTypes[i])
                        {
                            Destroy(comp);
                            break;
                        }
                    }
                }
            }

            if (prevActive) inst.SetActive(true);
            ApplyMonochromePaperLook(inst);

            animOut = inst.GetComponentInChildren<Animator>(true);
            if (animOut != null)
            {
                animOut.applyRootMotion = false;
                animOut.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animOut.updateMode = AnimatorUpdateMode.UnscaledTime;
                ForceSprint(animOut, startNormTime);
                animOut.Update(0f);
            }

            Bounds combined = CalculateHierarchyBounds(inst, out bool hasBounds);
            if (hasBounds)
            {
                float h = Mathf.Max(0.2f, combined.size.y);
                float normScale = Mathf.Clamp(1.58f / h, 0.45f, 2.5f);
                inst.transform.localScale *= normScale;
            }
            RecenterModelInHolder(holder.transform, inst);

            return holder.transform;
        }

        private void AddStudioLights()
        {
            // High-contrast crisp studio lights so white paper facets shade sharply like the reference art
            GameObject keyGo = new GameObject("LoadingKeyLight");
            keyGo.transform.SetParent(_stageRoot.transform, false);
            keyGo.transform.localPosition = new Vector3(2.2f, 3.4f, -3.2f);
            Light keyL = keyGo.AddComponent<Light>();
            keyL.type = LightType.Point;
            keyL.color = Color.white;
            keyL.intensity = 28f;
            keyL.range = 14f;
            keyL.shadows = LightShadows.None;

            GameObject fillGo = new GameObject("LoadingFillLight");
            fillGo.transform.SetParent(_stageRoot.transform, false);
            fillGo.transform.localPosition = new Vector3(-2.6f, 1.4f, -2.0f);
            Light fillL = fillGo.AddComponent<Light>();
            fillL.type = LightType.Point;
            fillL.color = new Color(0.84f, 0.84f, 0.84f);
            fillL.intensity = 10f;
            fillL.range = 12f;
            fillL.shadows = LightShadows.None;

            GameObject rimGo = new GameObject("LoadingRimLight");
            rimGo.transform.SetParent(_stageRoot.transform, false);
            rimGo.transform.localPosition = new Vector3(-0.6f, 2.8f, 2.8f);
            Light rimL = rimGo.AddComponent<Light>();
            rimL.type = LightType.Point;
            rimL.color = Color.white;
            rimL.intensity = 18f;
            rimL.range = 14f;
            rimL.shadows = LightShadows.None;
        }

        private static void ForceSprint(Animator anim, float normalizedOffset)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            anim.updateMode = AnimatorUpdateMode.UnscaledTime;
            anim.speed = 1.08f;
            try
            {
                foreach (var p in anim.parameters)
                {
                    if (p.type == AnimatorControllerParameterType.Float && (p.name == "Speed" || p.name == "MoveSpeed"))
                        anim.SetFloat(p.name, 8f);
                    else if (p.type == AnimatorControllerParameterType.Bool && (p.name == "IsGrounded" || p.name == "IsWalking" || p.name == "IsSprinting"))
                        anim.SetBool(p.name, true);
                }

                if (anim.HasState(0, Animator.StringToHash("Sprint")))
                {
                    anim.Play("Sprint", 0, normalizedOffset);
                }
                else if (anim.HasState(0, Animator.StringToHash("Walk")))
                {
                    anim.Play("Walk", 0, normalizedOffset);
                }
            }
            catch { }
        }

        private static void EnsureSprintPlaying(Animator anim)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            if (anim.updateMode != AnimatorUpdateMode.UnscaledTime)
                anim.updateMode = AnimatorUpdateMode.UnscaledTime;

            var st = anim.GetCurrentAnimatorStateInfo(0);
            if (!st.IsName("Sprint") && anim.HasState(0, Animator.StringToHash("Sprint")))
            {
                anim.Play("Sprint", 0, 0f);
            }
        }

        private static void RecenterModelInHolder(Transform holder, GameObject model)
        {
            if (holder == null || model == null) return;
            Bounds b = CalculateHierarchyBounds(model, out bool hasBounds);
            if (!hasBounds) return;

            Vector3 targetWorld = holder.position;
            Vector3 shift = new Vector3(
                targetWorld.x - b.center.x,
                targetWorld.y - b.min.y,
                targetWorld.z - b.center.z);
            model.transform.position += shift;
        }

        private static Bounds CalculateHierarchyBounds(GameObject root, out bool hasBounds)
        {
            Bounds combined = new Bounds(root.transform.position, Vector3.zero);
            hasBounds = false;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                if (!hasBounds)
                {
                    combined = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }
            return combined;
        }

        private void SetStageActive(bool active)
        {
            if (_stageRoot != null) _stageRoot.SetActive(active);
            if (_cam != null) _cam.enabled = active;
        }

        private void ReleaseStage()
        {
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
                _rt = null;
            }
            if (_paperMatPrimary != null) { Destroy(_paperMatPrimary); _paperMatPrimary = null; }
            if (_paperMatAccent != null) { Destroy(_paperMatAccent); _paperMatAccent = null; }
            if (_stageRoot != null)
            {
                Destroy(_stageRoot);
                _stageRoot = null;
            }
            _initialized = false;
        }
    }
}
