using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// Self-contained off-world 3D portrait studio that renders live 3D Poly & Olly
    /// playing their Idle animations onto transparent RenderTextures for JoinManagerPanel.
    /// Uses AnimatorUpdateMode.UnscaledTime so Idle animations remain smooth even when
    /// opened inside PauseMenu (Time.timeScale == 0) across Chapters 1-5 as well as Main Menu.
    /// </summary>
    public class CoopCharacter3DStage : MonoBehaviour
    {
        [Header("Character Prefabs (Optional — falls back to Resources/Prefabs/)")]
        [SerializeField] private GameObject polyPrefab;
        [SerializeField] private GameObject ollyPrefab;

        [Header("Target RawImages on JoinManagerPanel")]
        [SerializeField] private RawImage polyTargetImage;
        [SerializeField] private RawImage ollyTargetImage;

        [Header("Render Settings")]
        [SerializeField] private int renderTextureSize = 512;
        [SerializeField] private Vector3 stageOrigin = new Vector3(0f, -480f, 0f);

        private GameObject _stageRoot;
        private Camera _polyCam;
        private Camera _ollyCam;
        private RenderTexture _polyRT;
        private RenderTexture _ollyRT;
        private Transform _polyRig;
        private Transform _ollyRig;
        private GameObject _polyModel;
        private GameObject _ollyModel;
        private Animator _polyAnim;
        private Animator _ollyAnim;

        private bool _polyReady;
        private bool _ollyReady;
        private float _animTime;
        private bool _initialized;
        private bool _postAnimCentered;

        public void ConfigureTargets(RawImage polyImg, RawImage ollyImg, GameObject polyPref = null, GameObject ollyPref = null)
        {
            polyTargetImage = polyImg;
            ollyTargetImage = ollyImg;
            if (polyPref != null) polyPrefab = polyPref;
            if (ollyPref != null) ollyPrefab = ollyPref;
        }

        public void SetReadyStates(bool polyReady, bool ollyReady)
        {
            _polyReady = polyReady;
            _ollyReady = ollyReady;
        }

        private void OnEnable()
        {
            EnsureStageBuilt();
            SetStageActive(true);
            ForceIdleAnimation(_polyAnim);
            ForceIdleAnimation(_ollyAnim);
        }

        private void OnDisable()
        {
            SetStageActive(false);
        }

        private void OnDestroy()
        {
            ReleaseStage();
        }

        private void Update()
        {
            if (!_initialized || _stageRoot == null || !_stageRoot.activeSelf) return;

            _animTime += Time.unscaledDeltaTime;

            // Gentle turntable sway so 3D depth reads immediately; subtle celebratory bob when Ready
            if (_polyRig != null)
            {
                float targetYaw = _polyReady ? Mathf.Sin(_animTime * 2.4f) * 16f : Mathf.Sin(_animTime * 1.1f) * 9f;
                float bob = _polyReady ? Mathf.Abs(Mathf.Sin(_animTime * 3.8f)) * 0.08f : Mathf.Sin(_animTime * 1.8f) * 0.02f;
                _polyRig.localRotation = Quaternion.Euler(0f, 180f + targetYaw, 0f);
                _polyRig.localPosition = new Vector3(-6f, bob, 0f);
            }

            if (_ollyRig != null)
            {
                float targetYaw = _ollyReady ? Mathf.Sin(_animTime * 2.4f + 0.7f) * 16f : Mathf.Sin(_animTime * 1.1f + 0.9f) * 9f;
                float bob = _ollyReady ? Mathf.Abs(Mathf.Sin(_animTime * 3.8f + 0.5f)) * 0.08f : Mathf.Sin(_animTime * 1.8f + 0.8f) * 0.02f;
                _ollyRig.localRotation = Quaternion.Euler(0f, 180f + targetYaw, 0f);
                _ollyRig.localPosition = new Vector3(6f, bob, 0f);
            }

            // Keep idle animators ticking smoothly during Pause (Time.timeScale == 0)
            EnsureIdlePlaying(_polyAnim);
            EnsureIdlePlaying(_ollyAnim);
        }

        private void LateUpdate()
        {
            if (!_initialized || _stageRoot == null || !_stageRoot.activeSelf) return;

            // After the Animator evaluates frame 0, re-center each model onto its holder pivot
            // so characters with non-zero FBX/clip root offsets stay dead-center in their portrait cameras!
            if (!_postAnimCentered)
            {
                RecenterModelInHolder(_polyRig, _polyModel);
                RecenterModelInHolder(_ollyRig, _ollyModel);
                _postAnimCentered = true;
            }
        }

        private void EnsureStageBuilt()
        {
            if (_initialized && _stageRoot != null) return;

            GameObject pPref = polyPrefab != null ? polyPrefab : Resources.Load<GameObject>("Prefabs/Poly_Player");
            GameObject oPref = ollyPrefab != null ? ollyPrefab : Resources.Load<GameObject>("Prefabs/Olly_Player");

            if (pPref == null && oPref == null)
            {
                Debug.LogWarning("[CoopCharacter3DStage] Poly_Player / Olly_Player prefabs not found; keeping fallback textures.");
                return;
            }

            _stageRoot = new GameObject("CoopCharacter3DStage_Studio");
            _stageRoot.transform.position = stageOrigin;
            DontDestroyOnLoad(_stageRoot);

            int size = Mathf.Clamp(renderTextureSize, 256, 1024);
            _polyRT = CreatePortraitRT("RT_CoopPoly3D", size);
            _ollyRT = CreatePortraitRT("RT_CoopOlly3D", size);

            // Spawn Poly bay at local (-6, 0, 0) & Olly bay at local (+6, 0, 0) so each camera sees only its own character
            if (pPref != null)
            {
                _polyRig = SpawnDisplayRig(pPref, "Poly_CoopPreviewIdle", new Vector3(-6f, 0f, 0f), 1.0f, out _polyModel, out _polyAnim);
                _polyCam = CreatePortraitCamera("PolyPortraitCamera", new Vector3(-6f, 0.96f, -3.15f), new Vector3(-6f, 0.80f, 0f), _polyRT);
                AddStudioLights("PolyLights", new Vector3(-6f, 0f, 0f), new Color(1.0f, 0.96f, 0.88f), new Color(0.68f, 0.88f, 1.0f));
                if (polyTargetImage != null)
                {
                    polyTargetImage.texture = _polyRT;
                    polyTargetImage.color = Color.white;
                }
            }

            if (oPref != null)
            {
                _ollyRig = SpawnDisplayRig(oPref, "Olly_CoopPreviewIdle", new Vector3(6f, 0f, 0f), 1.0f, out _ollyModel, out _ollyAnim);
                _ollyCam = CreatePortraitCamera("OllyPortraitCamera", new Vector3(6f, 0.96f, -3.15f), new Vector3(6f, 0.80f, 0f), _ollyRT);
                AddStudioLights("OllyLights", new Vector3(6f, 0f, 0f), new Color(1.0f, 0.96f, 0.88f), new Color(1.0f, 0.80f, 0.86f));
                if (ollyTargetImage != null)
                {
                    ollyTargetImage.texture = _ollyRT;
                    ollyTargetImage.color = Color.white;
                }
            }

            _postAnimCentered = false;
            _initialized = true;
        }

        private RenderTexture CreatePortraitRT(string rtName, int size)
        {
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32)
            {
                name = rtName,
                antiAliasing = 4,
                filterMode = FilterMode.Bilinear,
                useMipMap = false
            };
            rt.Create();
            return rt;
        }

        private Transform SpawnDisplayRig(GameObject prefab, string rigName, Vector3 localPos, float scale, out GameObject modelOut, out Animator animOut)
        {
            GameObject holder = new GameObject(rigName);
            holder.transform.SetParent(_stageRoot.transform, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            bool prevActive = prefab.activeSelf;
            GameObject inst = Instantiate(prefab, holder.transform);
            inst.name = rigName + "_Model";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * scale;
            modelOut = inst;

            // Strip gameplay, physics, input, audio & camera components cleanly
            string[][] orderedStripPasses =
            {
                new[] { "PlayerSlam", "OllyTelekinesis", "PolyController", "OllyController", "BasePlayerController", "PlayerInput", "AudioSource", "AudioListener", "Camera" },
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

            // Start Idle BEFORE measuring bounds so animated root offsets are already evaluated!
            animOut = inst.GetComponentInChildren<Animator>(true);
            if (animOut != null)
            {
                animOut.applyRootMotion = false;
                animOut.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animOut.updateMode = AnimatorUpdateMode.UnscaledTime;
                ForceIdleAnimation(animOut);
                animOut.Update(0f);
            }

            // Normalize height to ~1.58m and center X / feet Y / Z onto holder pivot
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

        private Camera CreatePortraitCamera(string camName, Vector3 localPos, Vector3 localLookAt, RenderTexture rt)
        {
            GameObject camGo = new GameObject(camName);
            camGo.transform.SetParent(_stageRoot.transform, false);
            camGo.transform.localPosition = localPos;
            camGo.transform.LookAt(_stageRoot.transform.TransformPoint(localLookAt), Vector3.up);

            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f); // Transparent alpha over crinkled Tearaway paper!
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 12f;
            cam.depth = -20f;
            cam.targetTexture = rt;
            cam.allowHDR = false;
            cam.allowMSAA = true;

            var urpData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderType = CameraRenderType.Base;
            urpData.renderPostProcessing = false;
            urpData.renderShadows = false;
            urpData.requiresColorOption = CameraOverrideOption.Off;
            urpData.requiresDepthOption = CameraOverrideOption.Off;

            return cam;
        }

        private void AddStudioLights(string groupName, Vector3 bayCenter, Color keyCol, Color fillCol)
        {
            GameObject grp = new GameObject(groupName);
            grp.transform.SetParent(_stageRoot.transform, false);
            grp.transform.localPosition = bayCenter;

            // Key light front-left-top
            GameObject keyGo = new GameObject("KeyLight");
            keyGo.transform.SetParent(grp.transform, false);
            keyGo.transform.localPosition = new Vector3(-1.8f, 2.5f, -2.6f);
            Light keyL = keyGo.AddComponent<Light>();
            keyL.type = LightType.Point;
            keyL.color = keyCol;
            keyL.intensity = 14f;
            keyL.range = 8.5f;
            keyL.shadows = LightShadows.None;

            // Soft rim/fill light front-right
            GameObject fillGo = new GameObject("FillLight");
            fillGo.transform.SetParent(grp.transform, false);
            fillGo.transform.localPosition = new Vector3(2.0f, 1.4f, -2.0f);
            Light fillL = fillGo.AddComponent<Light>();
            fillL.type = LightType.Point;
            fillL.color = fillCol;
            fillL.intensity = 6.5f;
            fillL.range = 7.5f;
            fillL.shadows = LightShadows.None;
        }

        private static void ForceIdleAnimation(Animator anim)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            anim.updateMode = AnimatorUpdateMode.UnscaledTime;
            anim.speed = 1f;
            try
            {
                foreach (var p in anim.parameters)
                {
                    if (p.type == AnimatorControllerParameterType.Float && (p.name == "Speed" || p.name == "MoveSpeed"))
                        anim.SetFloat(p.name, 0f);
                    else if (p.type == AnimatorControllerParameterType.Bool && p.name == "IsGrounded")
                        anim.SetBool(p.name, true);
                    else if (p.type == AnimatorControllerParameterType.Bool && (p.name == "IsMoving" || p.name == "IsSprinting" || p.name == "IsWalking"))
                        anim.SetBool(p.name, false);
                }
                if (anim.HasState(0, Animator.StringToHash("Idle")))
                {
                    anim.Play("Idle", 0, 0f);
                }
            }
            catch { }
        }

        private static void EnsureIdlePlaying(Animator anim)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            if (anim.updateMode != AnimatorUpdateMode.UnscaledTime)
                anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        private void SetStageActive(bool active)
        {
            if (_stageRoot != null) _stageRoot.SetActive(active);
            if (_polyCam != null) _polyCam.enabled = active;
            if (_ollyCam != null) _ollyCam.enabled = active;
        }

        private void ReleaseStage()
        {
            if (polyTargetImage != null && polyTargetImage.texture == _polyRT) polyTargetImage.texture = null;
            if (ollyTargetImage != null && ollyTargetImage.texture == _ollyRT) ollyTargetImage.texture = null;

            if (_polyRT != null) { _polyRT.Release(); Destroy(_polyRT); _polyRT = null; }
            if (_ollyRT != null) { _ollyRT.Release(); Destroy(_ollyRT); _ollyRT = null; }
            if (_stageRoot != null) { Destroy(_stageRoot); _stageRoot = null; }
            _initialized = false;
        }
    }
}
