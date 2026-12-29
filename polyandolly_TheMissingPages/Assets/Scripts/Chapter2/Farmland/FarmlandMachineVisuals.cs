using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace Chapter2.Farmland
{
    /// <summary>
    /// Visual and conveyor detail enhancer for FenceCraftingMachine and GrassCraftingMachine.
    /// Procedurally builds high-detail industrial machinery:
    /// - Tiered heavy industrial machine body with hydraulic press stamp.
    /// - Dedicated output conveyor with horizontal rotating roller cylinders (lying flat in belt bed), solid bed collider, and safety guardrails.
    /// - Clean, minimalist digital readout screen (zero overlapping/tumpang tindih texts).
    /// - Generous button spacing (~1.8m-2.0m apart) placed well in front of the machine (z: -3.8m to -4.2m).
    /// - Minimalist button badges ([-], [+], [CETAK], [BENTUK]) with clean high-contrast icons.
    /// - Uses [ExecuteAlways] so the machine appearance matches 100% identically in both Scene View and Game View.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class FarmlandMachineVisuals : MonoBehaviour
    {
        [Header("Machine References")]
        [SerializeField] private FenceCraftingMachine fenceMachine;
        [SerializeField] private GrassCraftingMachine grassMachine;

        private GameObject _visualRig;
        private Transform _hydraulicStamp;
        private List<Transform> _conveyorRollers = new List<Transform>();
        private Renderer _beaconRenderer;
        private Light _beaconLight;
        private TextMeshPro _monitorText;

        private bool _isFenceMachine = false;

        private Material _matDarkSteel;
        private Material _matMachinePrimary;
        private Material _matRollerSteel;
        private Material _matYellowHazard;
        private Material _matRubberBelt;

        private void Awake()
        {
            SetupVisuals();
        }

        private void OnEnable()
        {
            SetupVisuals();
        }

        private void SetupVisuals()
        {
            if (fenceMachine == null) fenceMachine = GetComponent<FenceCraftingMachine>();
            if (grassMachine == null) grassMachine = GetComponent<GrassCraftingMachine>();
            _isFenceMachine = (fenceMachine != null);

            InitializeMaterials();
            BuildIndustrialMachineModel();
            DecorateSlamButtons();
            SilenceLegacySceneElements();

            if (Application.isPlaying)
            {
                HookMachineEvents();
            }
            UpdateMonitorDisplay();
        }

        private void SilenceLegacySceneElements()
        {
            // Sembunyikan elemen placeholder primitif dan teks floating lama dari scene agar tidak tumpang tindih
            Transform oldBody = transform.Find("Machine_Body");
            if (oldBody != null) oldBody.gameObject.SetActive(false);

            Transform oldChute = transform.Find("Conveyor_Chute");
            if (oldChute != null) oldChute.gameObject.SetActive(false);

            foreach (var txt in transform.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (_monitorText != null && txt == _monitorText) continue;
                if (_visualRig != null && txt.transform.IsChildOf(_visualRig.transform)) continue;

                // Jangan sembunyikan badge tombol yang baru
                if (txt.transform.name == "Badge_SlamSign") continue;

                // JANGAN sembunyikan display text panjang/kuota/bentuk bawaan scene!
                if (txt.transform.name.Contains("Length") || txt.transform.name.Contains("Quota") 
                    || txt.transform.name.Contains("Shape") || txt.transform.name.Contains("Area") || txt.transform.name.Contains("Status"))
                {
                    txt.gameObject.SetActive(true);
                    continue;
                }

                txt.gameObject.SetActive(false);
            }
        }

        private void InitializeMaterials()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") 
                ?? Shader.Find("Standard") 
                ?? Shader.Find("Sprites/Default");

            _matDarkSteel = new Material(litShader) { name = "M_Machine_DarkSteel", color = new Color(0.18f, 0.20f, 0.22f) };
            if (_matDarkSteel.HasProperty("_Metallic")) _matDarkSteel.SetFloat("_Metallic", 0.75f);
            if (_matDarkSteel.HasProperty("_Smoothness")) _matDarkSteel.SetFloat("_Smoothness", 0.65f);

            Color primColor = _isFenceMachine 
                ? new Color(0.72f, 0.42f, 0.18f) // Industrial Ochre/Orange-Brown for Fence Machine
                : new Color(0.20f, 0.55f, 0.32f); // Industrial Forest Green for Grass Machine

            _matMachinePrimary = new Material(litShader) { name = "M_Machine_Primary", color = primColor };
            if (_matMachinePrimary.HasProperty("_Metallic")) _matMachinePrimary.SetFloat("_Metallic", 0.45f);

            _matRollerSteel = new Material(litShader) { name = "M_Machine_RollerSteel", color = new Color(0.85f, 0.88f, 0.92f) };
            if (_matRollerSteel.HasProperty("_Metallic")) _matRollerSteel.SetFloat("_Metallic", 0.90f);
            if (_matRollerSteel.HasProperty("_Smoothness")) _matRollerSteel.SetFloat("_Smoothness", 0.85f);

            _matYellowHazard = new Material(litShader) { name = "M_Machine_HazardYellow", color = new Color(0.95f, 0.78f, 0.05f) };
            _matRubberBelt = new Material(litShader) { name = "M_Machine_RubberBelt", color = new Color(0.12f, 0.12f, 0.13f) };
        }

        private void BuildIndustrialMachineModel()
        {
            // Cek jika rig sudah ada
            Transform existingRig = transform.Find("Detailed_Machine_Rig");
            if (existingRig != null)
            {
                _visualRig = existingRig.gameObject;
                var stampT = _visualRig.transform.Find("Hydraulic_Press_Ram");
                if (stampT != null) _hydraulicStamp = stampT;
                var hudText = _visualRig.transform.Find("Machine_Digital_HUD/HUD_Text");
                if (hudText != null) _monitorText = hudText.GetComponent<TextMeshPro>();

                // Re-find rollers
                _conveyorRollers.Clear();
                Transform convRoot = _visualRig.transform.Find("Conveyor_Assembly");
                if (convRoot != null)
                {
                    for (int i = 0; i < 7; i++)
                    {
                        var r = convRoot.Find($"Roller_{i}");
                        if (r != null)
                        {
                            // Pastikan orientasi roller horizontal flat
                            r.localScale = new Vector3(0.09f, 0.75f, 0.09f);
                            r.localRotation = Quaternion.Euler(0f, 0f, 90f);
                            _conveyorRollers.Add(r);
                        }
                    }
                }
                return;
            }

            _visualRig = new GameObject("Detailed_Machine_Rig");
            _visualRig.transform.SetParent(transform, false);
            _visualRig.transform.localPosition = Vector3.zero;
            _visualRig.transform.localRotation = Quaternion.identity;

            // --- A. TIERED MACHINE HOUSING ---
            // 1. Heavy Base Platform
            CreateBoxPart("Platform_Base", _visualRig.transform, new Vector3(0f, 0.15f, -0.3f), new Vector3(3.6f, 0.3f, 3.4f), _matDarkSteel, true);

            // 2. Main Lower Engine Chassis (Chassis di belakang z = +0.6m)
            CreateBoxPart("Engine_Bay", _visualRig.transform, new Vector3(0f, 1.2f, 0.6f), new Vector3(3.2f, 1.8f, 2.0f), _matMachinePrimary, true);

            // Side vent louvers
            CreateBoxPart("SideVent_L", _visualRig.transform, new Vector3(-1.62f, 1.2f, 0.6f), new Vector3(0.06f, 1.0f, 1.2f), _matDarkSteel);
            CreateBoxPart("SideVent_R", _visualRig.transform, new Vector3(1.62f, 1.2f, 0.6f), new Vector3(0.06f, 1.0f, 1.2f), _matDarkSteel);

            // 3. Hydraulic Stamping Press Pillar Frame (Di atas pintu keluar z = -0.2m)
            CreateBoxPart("Hydraulic_Arch", _visualRig.transform, new Vector3(0f, 2.7f, -0.2f), new Vector3(2.6f, 0.4f, 1.0f), _matDarkSteel);
            CreateCylinderPart("Hydraulic_Shaft_L", _visualRig.transform, new Vector3(-1.1f, 2.0f, -0.2f), new Vector3(0.18f, 0.7f, 0.18f), _matRollerSteel);
            CreateCylinderPart("Hydraulic_Shaft_R", _visualRig.transform, new Vector3(1.1f, 2.0f, -0.2f), new Vector3(0.18f, 0.7f, 0.18f), _matRollerSteel);

            // 4. Moving Hydraulic Stamp / Press Ram
            GameObject stampObj = CreateBoxPart("Hydraulic_Press_Ram", _visualRig.transform, new Vector3(0f, 1.9f, -0.2f), new Vector3(1.8f, 0.35f, 0.8f), _matMachinePrimary);
            _hydraulicStamp = stampObj.transform;

            // 5. Raw Material Intake Hopper / Funnel (Di belakang mesin z = +1.0m)
            CreateCylinderPart("Intake_Hopper", _visualRig.transform, new Vector3(0f, 2.5f, 1.0f), new Vector3(1.1f, 0.6f, 1.1f), _matDarkSteel);

            // 6. Exhaust Chimney Pipe (Back z = +1.3m)
            CreateCylinderPart("Exhaust_Pipe", _visualRig.transform, new Vector3(1.0f, 2.8f, 1.3f), new Vector3(0.28f, 0.9f, 0.28f), _matDarkSteel);

            // --- B. DEDICATED OUTPUT CONVEYOR SYSTEM (Menghadap dan bergerak maju ke -Z ke arah pemain) ---
            Transform conveyorRoot = new GameObject("Conveyor_Assembly").transform;
            conveyorRoot.SetParent(_visualRig.transform, false);
            conveyorRoot.localPosition = new Vector3(0f, 0.5f, -1.4f);

            // Conveyor Bed Frame (Panjang 2.0m dari z = -0.4 ke z = -2.4 dengan solid collider)
            CreateBoxPart("Bed_Frame", conveyorRoot, new Vector3(0f, 0f, 0f), new Vector3(1.9f, 0.22f, 2.0f), _matDarkSteel, true);
            CreateBoxPart("Rubber_Belt", conveyorRoot, new Vector3(0f, 0.11f, 0f), new Vector3(1.5f, 0.03f, 1.95f), _matRubberBelt);

            // Conveyor Side Guardrails (Safety Yellow)
            CreateBoxPart("Guardrail_L", conveyorRoot, new Vector3(-0.85f, 0.28f, 0f), new Vector3(0.08f, 0.28f, 2.0f), _matYellowHazard, true);
            CreateBoxPart("Guardrail_R", conveyorRoot, new Vector3(0.85f, 0.28f, 0f), new Vector3(0.08f, 0.28f, 2.0f), _matYellowHazard, true);

            // Conveyor End Lip / Stopper di ujung depan (-Z, z = -1.0 relatif terhadap conveyorRoot = z = -2.4 relatif terhadap mesin)
            CreateBoxPart("End_Stopper", conveyorRoot, new Vector3(0f, 0.20f, -1.0f), new Vector3(1.9f, 0.18f, 0.08f), _matYellowHazard, true);

            // Array of Mechanical Roller Cylinders (7 roller horizontal melintang datar sumbu X)
            _conveyorRollers.Clear();
            int rollerCount = 7;
            float startZ = 0.85f;
            float endZ = -0.85f;
            for (int i = 0; i < rollerCount; i++)
            {
                float z = Mathf.Lerp(startZ, endZ, (float)i / (rollerCount - 1));
                GameObject roller = CreateCylinderPart($"Roller_{i}", conveyorRoot, new Vector3(0f, 0.13f, z), new Vector3(0.09f, 0.75f, 0.09f), _matRollerSteel);
                roller.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                _conveyorRollers.Add(roller.transform);
            }

            // Drive Motor Housing (Samping conveyor)
            CreateBoxPart("Drive_Motor", conveyorRoot, new Vector3(1.05f, 0.05f, -0.2f), new Vector3(0.35f, 0.3f, 0.6f), _matDarkSteel, true);

            // --- C. STATUS BEACON TOWER ---
            GameObject beaconRoot = new GameObject("Status_Beacon_Tower");
            beaconRoot.transform.SetParent(_visualRig.transform, false);
            beaconRoot.transform.localPosition = new Vector3(-1.1f, 2.95f, 0.6f);

            CreateCylinderPart("Pole", beaconRoot.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.08f, 0.5f, 0.08f), _matDarkSteel);
            GameObject dome = CreateCylinderPart("Dome_Light", beaconRoot.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.24f, 0.18f, 0.24f), _matYellowHazard);
            _beaconRenderer = dome.GetComponent<Renderer>();

            _beaconLight = beaconRoot.AddComponent<Light>();
            _beaconLight.type = LightType.Point;
            _beaconLight.range = 5.0f;
            _beaconLight.intensity = 1.2f;
            _beaconLight.color = Color.green;

            // --- D. DIGITAL HUD / MINIMALIST MONITOR (Menghadap langsung ke arah pemain di depan -Z) ---
            BuildMonitorHUD();
        }

        private void BuildMonitorHUD()
        {
            GameObject hudRoot = new GameObject("Machine_Digital_HUD");
            hudRoot.transform.SetParent(_visualRig.transform, false);
            hudRoot.transform.localPosition = new Vector3(0f, 3.3f, -0.6f);
            hudRoot.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);

            // Tiang penyangga monitor ke bodi mesin
            CreateCylinderPart("Strut_L", _visualRig.transform, new Vector3(-0.9f, 2.95f, -0.4f), new Vector3(0.06f, 0.45f, 0.06f), _matDarkSteel);
            CreateCylinderPart("Strut_R", _visualRig.transform, new Vector3(0.9f, 2.95f, -0.4f), new Vector3(0.06f, 0.45f, 0.06f), _matDarkSteel);

            // Casing layar monitor
            CreateBoxPart("Monitor_Screen_Back", hudRoot.transform, Vector3.zero, new Vector3(2.8f, 0.95f, 0.08f), _matDarkSteel);

            // Kaca bezel layar
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            Material glassMat = new Material(unlitShader) { color = new Color(0.04f, 0.06f, 0.08f) };
            CreateBoxPart("Monitor_Glass", hudRoot.transform, new Vector3(0f, 0f, -0.045f), new Vector3(2.68f, 0.85f, 0.02f), glassMat);

            GameObject textObj = new GameObject("HUD_Text");
            textObj.transform.SetParent(hudRoot.transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0f, -0.065f);

            _monitorText = textObj.AddComponent<TextMeshPro>();
            var fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/Fredoka SDF")
                ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null)
            {
                _monitorText.font = fontAsset;
            }
            else
            {
                var anyTmp = FindObjectOfType<TextMeshPro>();
                if (anyTmp != null && anyTmp.font != null) _monitorText.font = anyTmp.font;
            }

            _monitorText.fontSize = 3.6f;
            _monitorText.fontStyle = FontStyles.Bold;
            _monitorText.alignment = TextAlignmentOptions.Center;
            _monitorText.color = Color.white;
            _monitorText.outlineColor = Color.black;
            _monitorText.outlineWidth = 0.25f;
            _monitorText.rectTransform.sizeDelta = new Vector2(4.2f, 1.2f);
        }

        /// <summary>
        /// Mengatur posisi tombol di lantai dengan jarak longgar (~1.8m-2.0m) di z: -2.4m s/d -3.6m (di depan mesin)
        /// serta memberikan label simbol minimalis yang bersih.
        /// </summary>
        private void DecorateSlamButtons()
        {
            var slamButtons = GetComponentsInChildren<PolyAndOlly.Puzzle.SlamButton>(true);
            foreach (var btn in slamButtons)
            {
                btn.AllowStepActivation = false;

                string bName = btn.gameObject.name.ToLower();

                // Atur posisi tombol di scene (menghadap ke depan -Z di dekat pemain)
                if (_isFenceMachine)
                {
                    if (bName.Contains("sub")) btn.transform.localPosition = new Vector3(-2.0f, 0f, -2.6f);
                    else if (bName.Contains("add")) btn.transform.localPosition = new Vector3(0.0f, 0f, -3.6f);
                    else if (bName.Contains("craft")) btn.transform.localPosition = new Vector3(2.0f, 0f, -2.6f);
                }
                else
                {
                    if (bName.Contains("shape")) btn.transform.localPosition = new Vector3(-2.5f, 0f, -2.4f);
                    else if (bName.Contains("sub")) btn.transform.localPosition = new Vector3(-0.9f, 0f, -3.5f);
                    else if (bName.Contains("add")) btn.transform.localPosition = new Vector3(0.9f, 0f, -3.5f);
                    else if (bName.Contains("craft")) btn.transform.localPosition = new Vector3(2.5f, 0f, -2.4f);
                }

                // Lingkaran pengaman hazard
                Transform existingCollar = btn.transform.Find("Hazard_Collar");
                if (existingCollar == null)
                {
                    GameObject collar = CreateCylinderPart("Hazard_Collar", btn.transform, new Vector3(0f, 0.04f, 0f), new Vector3(1.25f, 0.05f, 1.25f), _matYellowHazard);
                    var col = collar.GetComponent<Collider>();
                    if (col != null) SafeDestroy(col);
                }

                // Bersihkan teks-teks lama di dalam button jika ada
                foreach (var oldTmp in btn.GetComponentsInChildren<TextMeshPro>(true))
                {
                    if (oldTmp.transform.name != "Badge_SlamSign")
                    {
                        oldTmp.gameObject.SetActive(false);
                    }
                }

                // Label simbol minimalis di atas tombol
                Transform existingBadge = btn.transform.Find("Badge_SlamSign");
                TextMeshPro badgeTmp = null;
                if (existingBadge == null)
                {
                    GameObject badgeObj = new GameObject("Badge_SlamSign");
                    badgeObj.transform.SetParent(btn.transform, false);
                    badgeObj.transform.localPosition = new Vector3(0f, 0.7f, 0f);

                    badgeTmp = badgeObj.AddComponent<TextMeshPro>();
                    var fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/Fredoka SDF")
                        ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                    if (fontAsset != null) badgeTmp.font = fontAsset;

                    badgeTmp.fontSize = 2.4f;
                    badgeTmp.fontStyle = FontStyles.Bold;
                    badgeTmp.alignment = TextAlignmentOptions.Center;
                    badgeTmp.outlineColor = Color.black;
                    badgeTmp.outlineWidth = 0.2f;
                    badgeTmp.rectTransform.sizeDelta = new Vector2(2.5f, 0.8f);
                }
                else
                {
                    badgeTmp = existingBadge.GetComponent<TextMeshPro>();
                }

                if (badgeTmp != null)
                {
                    if (bName.Contains("sub"))
                    {
                        badgeTmp.text = "<b>[-]</b>";
                        badgeTmp.color = new Color(1f, 0.45f, 0.45f);
                    }
                    else if (bName.Contains("add"))
                    {
                        badgeTmp.text = "<b>[+]</b>";
                        badgeTmp.color = new Color(0.45f, 1f, 0.45f);
                    }
                    else if (bName.Contains("shape"))
                    {
                        badgeTmp.text = "<b>[BENTUK]</b>";
                        badgeTmp.color = new Color(0.45f, 0.85f, 1f);
                    }
                    else if (bName.Contains("craft"))
                    {
                        string icon = _isFenceMachine ? "🔨" : "🌱";
                        badgeTmp.text = $"<b>[{icon} CETAK]</b>";
                        badgeTmp.color = new Color(1f, 0.9f, 0.3f);
                    }
                }
            }
        }

        private void HookMachineEvents()
        {
            if (fenceMachine != null)
            {
                fenceMachine.OnLengthChanged.AddListener(_ => UpdateMonitorDisplay());
                fenceMachine.OnFenceCrafted.AddListener(() =>
                {
                    UpdateMonitorDisplay();
                    TriggerCraftAnimation();
                });
            }

            if (grassMachine != null)
            {
                grassMachine.OnGrassConfigChanged.AddListener((_, _) => UpdateMonitorDisplay());
                grassMachine.OnGrassCrafted.AddListener(() =>
                {
                    UpdateMonitorDisplay();
                    TriggerCraftAnimation();
                });
            }
        }

        public void UpdateMonitorDisplay()
        {
            if (_monitorText == null) return;

            if (_isFenceMachine && fenceMachine != null)
            {
                int sisa = Mathf.Max(0, 10 - fenceMachine.TotalCraftsUsed);
                string salahStr = fenceMachine.FailuresCount > 0 ? $" | <color=#FF4444>Salah: {fenceMachine.FailuresCount}/2</color>" : "";
                _monitorText.text = $"<b><color=#FFEE44>PANJANG: {fenceMachine.CurrentLength}m</color></b>\n<size=70%><color=#CCDDEE>Sisa Kuota: {sisa}/10{salahStr}</color></size>";
            }
            else if (grassMachine != null)
            {
                string shapeStr = (grassMachine.CurrentShape == GrassShape.Square) ? "PERSEGI" : "SEGITIGA";
                string salahStr = grassMachine.FailuresCount > 0 ? $" | <color=#FF4444>Salah: {grassMachine.FailuresCount}/5</color>" : "";
                _monitorText.text = $"<b><color=#55FF88>LUAS: {grassMachine.CurrentArea}</color> <color=#FFFFFF>({shapeStr})</color></b>\n<size=70%><color=#CCDDEE>Sisa Salah: {5 - grassMachine.FailuresCount}/5{salahStr}</color></size>";
            }
        }

        /// <summary>
        /// Animates the hydraulic press stamping down and spins the conveyor rollers.
        /// </summary>
        public void TriggerCraftAnimation()
        {
            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                StartCoroutine(CraftVisualRoutine());
            }
        }

        private IEnumerator CraftVisualRoutine()
        {
            // 1. Hydraulic Stamp Press down
            if (_hydraulicStamp != null)
            {
                Vector3 origPos = _hydraulicStamp.localPosition;
                Vector3 stampedPos = origPos + Vector3.down * 0.45f;

                float stampTime = 0.15f;
                float el = 0f;
                while (el < stampTime)
                {
                    el += Time.deltaTime;
                    _hydraulicStamp.localPosition = Vector3.Lerp(origPos, stampedPos, el / stampTime);
                    yield return null;
                }

                yield return new WaitForSeconds(0.1f);

                el = 0f;
                while (el < stampTime)
                {
                    el += Time.deltaTime;
                    _hydraulicStamp.localPosition = Vector3.Lerp(stampedPos, origPos, el / stampTime);
                    yield return null;
                }
                _hydraulicStamp.localPosition = origPos;
            }

            // 2. Spin mechanical rollers horizontally
            float spinDuration = 1.2f;
            float spinElapsed = 0f;
            float spinSpeed = 360f; // degrees per second
            while (spinElapsed < spinDuration)
            {
                spinElapsed += Time.deltaTime;
                foreach (var roller in _conveyorRollers)
                {
                    if (roller != null)
                    {
                        // Rotating around local Y rotates around the horizontal cylinder's axis!
                        roller.Rotate(0f, -spinSpeed * Time.deltaTime, 0f, Space.Self);
                    }
                }
                yield return null;
            }
        }

        private void Update()
        {
            // Face button badges towards camera for crisp readability in split screen
            Camera cam = Camera.main;
            if (cam != null)
            {
                var slamButtons = GetComponentsInChildren<PolyAndOlly.Puzzle.SlamButton>(true);
                foreach (var btn in slamButtons)
                {
                    Transform badge = btn.transform.Find("Badge_SlamSign");
                    if (badge != null)
                    {
                        badge.rotation = cam.transform.rotation;
                    }
                }
            }
        }

        #region Helper Primitives Builders

        private GameObject CreateBoxPart(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = false)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;

            var col = part.GetComponent<Collider>();
            if (!keepCollider && col != null) SafeDestroy(col);

            var rend = part.GetComponent<Renderer>();
            if (rend != null) rend.material = mat;

            return part;
        }

        private GameObject CreateCylinderPart(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;

            var col = part.GetComponent<Collider>();
            if (col != null) SafeDestroy(col);

            var rend = part.GetComponent<Renderer>();
            if (rend != null) rend.material = mat;

            return part;
        }

        private void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        #endregion
    }
}
