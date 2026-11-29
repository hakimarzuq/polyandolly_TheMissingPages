using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using TMPro;
using PolyAndOlly.UI;

namespace PolyAndOlly.EditorTools
{
    public static class TutorialNpcSetup
    {
        public const string PrefabDir = "Assets/Assets/Prefabs/Npc";
        public const string PrefabPath = "Assets/Assets/Prefabs/Npc/TutorialNpc.prefab";
        public const string GuideRootDir = "Assets/TearawayJungleKit/GuideCharacter";
        public const string GuideFbxPath = "Assets/TearawayJungleKit/GuideCharacter/Models/CalculatorGuide_Rigged.fbx";
        public const string GuideTexDir = "Assets/TearawayJungleKit/GuideCharacter/Textures";
        public const string GuideMatDir = "Assets/TearawayJungleKit/GuideCharacter/Materials";
        public const string GuideAnimDir = "Assets/TearawayJungleKit/GuideCharacter/Animations";
        public const string GuideControllerPath = "Assets/TearawayJungleKit/GuideCharacter/Animations/CalculatorGuide_Animator.controller";
        public const string SceneChapter1Path = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        public const string SceneChapter2Path = "Assets/Scenes/SC_Chapter2-Revisi.unity";

        [MenuItem("Tools/Poly & Olly/Setup Tutorial NPCs in Scenes", priority = 22)]
        public static void SetupAll()
        {
            GameObject prefab = CreateOrUpdateNpcPrefab();
            SetupChapter1NPC(prefab);
            SetupChapter2NPCs(prefab);
            Debug.Log("<color=lime><b>[TutorialNpcSetup] SELESAI! Seluruh NPC Tutorial berhasil dikonfigurasi di Chapter 1 & Chapter 2 Revisi!</b></color>");
        }

        public static RuntimeAnimatorController EnsureGuideAnimatorController()
        {
            Directory.CreateDirectory(GuideAnimDir);

            AnimationClip hoverClip = null;
            AnimationClip talkClip = null;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(GuideFbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    if (clip.name.Contains("HoverFly")) hoverClip = clip;
                    else if (clip.name.Contains("TalkFly")) talkClip = clip;
                }
            }

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(GuideControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(GuideControllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(GuideControllerPath);
            controller.AddParameter("IsTalking", AnimatorControllerParameterType.Bool);

            var rootSm = controller.layers[0].stateMachine;
            var hoverState = rootSm.AddState("HoverFly");
            hoverState.motion = hoverClip;
            rootSm.defaultState = hoverState;

            var talkState = rootSm.AddState("TalkFly");
            talkState.motion = talkClip != null ? talkClip : hoverClip;

            var toTalk = hoverState.AddTransition(talkState);
            toTalk.hasExitTime = false;
            toTalk.duration = 0.2f;
            toTalk.AddCondition(AnimatorConditionMode.If, 0f, "IsTalking");

            var toHover = talkState.AddTransition(hoverState);
            toHover.hasExitTime = false;
            toHover.duration = 0.25f;
            toHover.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsTalking");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        public static GameObject CreateOrUpdateNpcPrefab()
        {
            if (!Directory.Exists(PrefabDir))
            {
                Directory.CreateDirectory(PrefabDir);
            }
            Directory.CreateDirectory(GuideMatDir);

            // Buat root NPC
            var root = new GameObject("TutorialNpc");

            // Collider solid (agar pemain tidak menembus badan NPC)
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.05f, 0f);
            col.radius = 0.55f;
            col.height = 2.0f;

            var npc = root.AddComponent<TutorialNpc>();
            Transform visualHeadTarget;

            GameObject guideFbx = AssetDatabase.LoadAssetAtPath<GameObject>(GuideFbxPath);
            if (guideFbx != null)
            {
                var visualRoot = (GameObject)PrefabUtility.InstantiatePrefab(guideFbx);
                PrefabUtility.UnpackPrefabInstance(visualRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                visualRoot.name = "CalculatorGuide_Visual";
                visualRoot.transform.SetParent(root.transform, false);
                visualRoot.transform.localPosition = Vector3.zero;
                visualRoot.transform.localRotation = Quaternion.identity;

                // Ensure Animator Controller is bound (never use ?? on UnityEngine.Object)
                var animator = visualRoot.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = visualRoot.AddComponent<Animator>();
                }
                animator.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(GuideFbxPath);
                animator.runtimeAnimatorController = EnsureGuideAnimatorController();
                animator.applyRootMotion = false;
                EditorUtility.SetDirty(animator);

                // Load 4 Face Emote Textures
                var texIdle = AssetDatabase.LoadAssetAtPath<Texture2D>($"{GuideTexDir}/Guide_Face_IdleSmile.png");
                var texWink = AssetDatabase.LoadAssetAtPath<Texture2D>($"{GuideTexDir}/Guide_Face_HappyWink.png");
                var texTalk = AssetDatabase.LoadAssetAtPath<Texture2D>($"{GuideTexDir}/Guide_Face_Talking.png");
                var texIdea = AssetDatabase.LoadAssetAtPath<Texture2D>($"{GuideTexDir}/Guide_Face_IdeaStar.png");

                // Build crisp matte low-poly URP materials
                var matOuter = GetOrCreateGuideMaterial("Mat_Guide_BodyOuter", new Color(0.769f, 0.780f, 0.816f), 0.28f);
                var matInner = GetOrCreateGuideMaterial("Mat_Guide_BodyInner", new Color(0.635f, 0.651f, 0.690f), 0.25f);
                var matBezel = GetOrCreateGuideMaterial("Mat_Guide_BezelRim", new Color(0.533f, 0.553f, 0.596f), 0.22f);
                var matBtnGrey = GetOrCreateGuideMaterial("Mat_Guide_ButtonGrey", new Color(0.812f, 0.792f, 0.765f), 0.30f);
                var matBtnRed = GetOrCreateGuideMaterial("Mat_Guide_ButtonRed", new Color(0.918f, 0.231f, 0.220f), 0.34f);
                var matCape = GetOrCreateGuideMaterial("Mat_Guide_CapeRed", new Color(0.776f, 0.141f, 0.149f), 0.28f);
                var matArm = GetOrCreateGuideMaterial("Mat_Guide_ArmGrey", new Color(0.616f, 0.635f, 0.675f), 0.28f);
                var matLeg = GetOrCreateGuideMaterial("Mat_Guide_LegSlate", new Color(0.455f, 0.471f, 0.510f), 0.24f);
                var matScreen = GetOrCreateGuideScreenMaterial("Mat_Guide_FaceScreen", texWink != null ? texWink : texIdle);

                Renderer screenRenderer = null;
                foreach (var r in visualRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "Guide_Body_Chassis") r.sharedMaterials = new[] { matOuter, matInner, matBezel };
                    else if (r.name == "Guide_Face_Screen") { r.sharedMaterials = new[] { matScreen }; screenRenderer = r; }
                    else if (r.name == "Guide_Keypad_Buttons") r.sharedMaterials = new[] { matBtnGrey, matBtnRed };
                    else if (r.name.StartsWith("Guide_Arm_")) r.sharedMaterials = new[] { matArm };
                    else if (r.name.StartsWith("Guide_Leg_")) r.sharedMaterials = new[] { matLeg };
                    else if (r.name == "Guide_Cape_Hero") r.sharedMaterials = new[] { matCape };
                }

                var guideVisual = visualRoot.AddComponent<CalculatorGuideVisual>();
                guideVisual.ConfigureReferences(animator, screenRenderer, texIdle, texWink, texTalk, texIdea);
                visualHeadTarget = visualRoot.transform;
            }
            else
            {
                // Fallback visual jika FBX belum tersedia
                var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                body.name = "Body_Cylinder";
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                body.transform.localScale = new Vector3(0.7f, 0.65f, 0.7f);
                var bodyCol = body.GetComponent<Collider>();
                if (bodyCol != null) Object.DestroyImmediate(bodyCol);
                body.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Mat_Npc_Body", new Color(0.12f, 0.60f, 0.72f), 0.35f);
                visualHeadTarget = body.transform;
            }

            // 3. Floating Question Mark Icon (?)
            var qmGO = new GameObject("QuestionMark_Icon");
            qmGO.transform.SetParent(root.transform, false);
            qmGO.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            var tmp = qmGO.AddComponent<TextMeshPro>();
            tmp.text = "<b>?</b>";
            tmp.fontSize = 5.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.88f, 0.2f, 1f);

            // Serialized properties
            var so = new SerializedObject(npc);
            so.FindProperty("headTransform").objectReferenceValue = visualHeadTarget;
            so.FindProperty("questionMarkIcon").objectReferenceValue = qmGO.transform;
            so.FindProperty("interactDistance").floatValue = 3.8f;
            so.FindProperty("promptOffset").vector3Value = new Vector3(0f, 1.25f, 0f);
            so.FindProperty("useProximityPopIn").boolValue = true;
            so.FindProperty("appearRadius").floatValue = 6.8f;
            so.FindProperty("disappearRadius").floatValue = 11.5f;
            so.FindProperty("popDuration").floatValue = 0.38f;
            so.FindProperty("showIdleFloorBeacon").boolValue = true;
            so.ApplyModifiedProperties();

            // Simpan Prefab
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"<color=green>[TutorialNpcSetup]</color> Prefab Calculator Guide berhasil dibuat/diperbarui di: {PrefabPath}");
            return prefab;
        }

        private static Material GetOrCreateGuideMaterial(string matName, Color color, float smoothness)
        {
            string matPath = $"{GuideMatDir}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(litShader) { name = matName };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = litShader;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateGuideScreenMaterial(string matName, Texture2D defaultTex)
        {
            string matPath = $"{GuideMatDir}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(litShader) { name = matName };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = litShader;
            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_BaseMap") && defaultTex != null) mat.SetTexture("_BaseMap", defaultTex);
            if (mat.HasProperty("_MainTex") && defaultTex != null) mat.SetTexture("_MainTex", defaultTex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            // Soft warm screen glow so face emotes stay clear in cave shade
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.28f, 0.27f, 0.24f, 1f));
            if (mat.HasProperty("_EmissionMap") && defaultTex != null) mat.SetTexture("_EmissionMap", defaultTex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void SetupChapter1NPC(GameObject prefab = null)
        {
            if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = CreateOrUpdateNpcPrefab();

            var currentScene = EditorSceneManager.GetActiveScene();
            bool needRestore = false;
            string prevPath = currentScene.path;

            if (currentScene.path != SceneChapter1Path)
            {
                needRestore = true;
                EditorSceneManager.OpenScene(SceneChapter1Path, OpenSceneMode.Single);
            }

            Debug.Log("<color=cyan>[TutorialNpcSetup]</color> Mengkonfigurasi NPC Tutorial di Chapter 1 Revisi...");

            var existing = GameObject.Find("NPC_Tutorial_Ch1");
            if (existing != null) Object.DestroyImmediate(existing);

            var npcGO = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            npcGO.name = "NPC_Tutorial_Ch1";
            // Posisi di pelataran depan Puzzle 1 (Jembatan Kaca Fase 1), sebelum sekat pembagi Poly/Olly
            npcGO.transform.position = new Vector3(31.5f, 0.08f, 63.0f);
            npcGO.transform.rotation = Quaternion.Euler(0f, -140f, 0f);

            var npc = npcGO.GetComponent<TutorialNpc>();
            npc.NpcTitle = "PANDUAN CHAPTER 1: JEMBATAN KACA";

            var so = new SerializedObject(npc);
            so.FindProperty("npcTitle").stringValue = "PANDUAN CHAPTER 1: JEMBATAN KACA";
            var pagesProp = so.FindProperty("pages");
            pagesProp.ClearArray();

            AddPage(pagesProp, 0, "Selamat Datang di Jembatan Kaca!",
                "Halo petualang! Di chapter ini, kalian berdua (Poly & Olly) harus saling bekerja sama untuk menyeberangi jembatan kaca Squid Game.\n\nSetiap langkah memiliki 3 lajur ubin kaca:\n• 1 ubin kaca kokoh yang aman dipijak.\n• 2 ubin kaca jebakan yang akan langsung pecah jika diinjak!");

            AddPage(pagesProp, 1, "Giliran Melompat Bergantian",
                "Jembatan ini memerlukan kerja sama penuh tanpa tergesa-gesa:\n• Satu pemain melompat ke depan untuk menebak ubin.\n• Pemain pasangannya mengamati pola nama bentuk geometri pada ubinnya sendiri sebagai petunjuk (hint).\n• Sampaikan nama bentuk yang benar kepada partner kalian!");

            AddPage(pagesProp, 2, "Lingkaran Materi & Jurnal",
                "Sebelum melompat di setiap fase, berdirilah berdua di lingkaran neon di lantai untuk mempelajari materi bangun datar.\n\nKalian juga dapat membuka Jurnal Materi kapan saja dengan menekan tombol <b>[L1]</b> di Gamepad atau <b>[Y]</b> di Keyboard!");

            AddPage(pagesProp, 3, "Kontrol Permainan",
                "• Bergerak: Analog Kiri / Tombol Arah\n• Melompat: {JUMP}\n• Berbicara / Interaksi: {INTERACT}\n• Pindah Karakter (Solo): [F1] di Keyboard\n\nSelamat berpetualang dan hati-hati dengan ubin kaca!");

            so.ApplyModifiedProperties();

            npc.EnsureInteractUI();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("<color=green>[TutorialNpcSetup]</color> NPC Chapter 1 berhasil dikonfigurasi & disimpan!");

            if (needRestore && !string.IsNullOrEmpty(prevPath))
            {
                EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
            }
        }

        public static void SetupChapter2NPCs(GameObject prefab = null)
        {
            if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = CreateOrUpdateNpcPrefab();

            var currentScene = EditorSceneManager.GetActiveScene();
            if (currentScene.path != SceneChapter2Path)
            {
                EditorSceneManager.OpenScene(SceneChapter2Path, OpenSceneMode.Single);
            }

            Debug.Log("<color=cyan>[TutorialNpcSetup]</color> Mengkonfigurasi 2 NPC Tutorial di Chapter 2 Revisi...");

            // 1. NPC Awal di Checkpoint_0_Start (Fase 1)
            var existing1 = GameObject.Find("NPC_Tutorial_Ch2_Start");
            if (existing1 != null) Object.DestroyImmediate(existing1);

            var npc1GO = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            npc1GO.name = "NPC_Tutorial_Ch2_Start";
            // Checkpoint 0 spawn P1: (15.5, 0.5, 69), P2: (20.5, 0.5, 69). Letakkan NPC di sisi kanan platform
            npc1GO.transform.position = new Vector3(23.5f, 0.0f, 70.0f);
            npc1GO.transform.rotation = Quaternion.Euler(0f, -60f, 0f);

            var npc1 = npc1GO.GetComponent<TutorialNpc>();
            var so1 = new SerializedObject(npc1);
            so1.FindProperty("npcTitle").stringValue = "PANDUAN CHAPTER 2: WAHANA KAPSUL";
            var p1 = so1.FindProperty("pages");
            p1.ClearArray();

            AddPage(p1, 0, "Selamat Datang di Babak Bangun Ruang!",
                "Wahana rel cepat bangun ruang telah siap! Namun sebelum kapsul dapat dinaiki, kalian berdua harus berdiri bersama di kedua Lingkaran Neon di lantai untuk mempelajari materi bangun ruang terlebih dahulu.");

            AddPage(p1, 1, "Mengendalikan Kapsul Rel",
                "Setelah materi dibaca, kapsul di jalur tengah akan terbuka:\n• Dekati kapsul dan tekan {INTERACT} untuk naik.\n• Geser lajur ke Kiri atau Kanan untuk menghindari palang bangun ruang yang salah.\n• Hanya palang dengan bentuk yang benar yang dapat ditembus dengan selamat!");

            AddPage(p1, 2, "Membuka Palang di Stasiun",
                "Di stasiun perhentian, kalian harus bekerja sama menekan Tombol Tekan Bangun Ruang di lantai yang sesuai dengan nama yang tertera agar rute wahana berikutnya terbuka.\n\nKapsul akan otomatis kembali menjemput partner kalian!");

            so1.ApplyModifiedProperties();
            npc1.EnsureInteractUI();

            // 2. NPC Fase 3 di Checkpoint_2_Fase2End
            var existing2 = GameObject.Find("NPC_Tutorial_Ch2_Fase3");
            if (existing2 != null) Object.DestroyImmediate(existing2);

            var npc2GO = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            npc2GO.name = "NPC_Tutorial_Ch2_Fase3";
            // Checkpoint 2 spawn P1: (56.5, 0.5, 862), P2: (61.5, 0.5, 862). Letakkan NPC di sisi kiri platform
            npc2GO.transform.position = new Vector3(53.0f, 0.0f, 863.0f);
            npc2GO.transform.rotation = Quaternion.Euler(0f, 45f, 0f);

            var npc2 = npc2GO.GetComponent<TutorialNpc>();
            var so2 = new SerializedObject(npc2);
            so2.FindProperty("npcTitle").stringValue = "PANDUAN FASE 3: KERJA SAMA REL GANDA";
            var p2 = so2.FindProperty("pages");
            p2.ClearArray();

            AddPage(p2, 0, "Tantangan Rel Ganda Berkecepatan Tinggi!",
                "Di Fase 3, kalian akan meluncur di dua rel terpisah secara bersamaan (Poly di Track A dan Olly di Track B)!\n\nKedua kapsul harus dinaiki oleh kedua pemain sebelum wahana mulai meluncur.");

            AddPage(p2, 1, "Komunikasi Soal & Jawaban (Q&A)",
                "Terdapat 8 deret gerbang yang bergantian tugas:\n• Pemain Soal melihat 3 bangun ruang melayang di 3 lajur.\n• Pemain Jawaban melihat Panel Hologram bertuliskan nama bangun ruang yang benar.\n• Sebutkan bentuknya kepada partner agar partner dapat berpindah ke lajur yang tepat!");

            AddPage(p2, 2, "Gerbang Menghilang & Kemenangan",
                "Bangun ruang yang benar akan berubah menjadi hologram transparan saat didekati, sedangkan bangun ruang yang salah tetap padat dan akan menyebabkan tabrakan.\n\nSelesaikan seluruh 8 baris untuk mencapai Stasiun Akhir dan menyelesaikan Chapter 2!");

            so2.ApplyModifiedProperties();
            npc2.EnsureInteractUI();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("<color=green>[TutorialNpcSetup]</color> 2 NPC Chapter 2 Revisi berhasil dikonfigurasi & disimpan!");
        }

        [MenuItem("Tools/Poly & Olly/Replace Chapter 1 Signboards with Calculator Guides", priority = 23)]
        public static void ReplaceChapter1SignboardsWithGuides()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != SceneChapter1Path)
            {
                scene = EditorSceneManager.OpenScene(SceneChapter1Path, OpenSceneMode.Single);
            }

            GameObject prefab = CreateOrUpdateNpcPrefab();

            // 1. Hapus sisa prolog dari Chapter 1 (akan dipindah ke scene prolog khusus nantinya)
            string[] prologueNames = { "NPC_Guide_CavePrologue_Poly", "NPC_Guide_CavePrologue_Olly" };
            foreach (var pName in prologueNames)
            {
                var old = GameObject.Find(pName);
                if (old != null) Object.DestroyImmediate(old);
            }

            // 2. Hapus seluruh papan tutorial statis yang lama di Gua & Zona Adventure 1-5
            string[] oldSignNames = {
                "Sign_Poly_Movement", "Sign_Poly_Shrink", "Sign_Poly_Grow", "Sign_Poly_Slam",
                "Sign_Olly_Movement", "Sign_Olly_Telekinesis", "Sign_Olly_Slam",
                "IntroBanner", "Z1_SymbolClueSign", "Z2_Banner", "SeesawGuide",
                "Z3_Banner", "Zona4Banner", "WindCanyonGuide", "DualSlamLabel", "Zona5Banner"
            };
            int removedCount = 0;
            foreach (var sName in oldSignNames)
            {
                foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                {
                    if (tr != null && tr.name == sName)
                    {
                        Object.DestroyImmediate(tr.gameObject);
                        removedCount++;
                    }
                }
            }
            // Hapus OrbHintSign di Z1_OrbPuzzle & Z3_OrbSocket_Final
            foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (tr != null && tr.name == "OrbHintSign")
                {
                    Object.DestroyImmediate(tr.gameObject);
                    removedCount++;
                }
            }

            // 3. Container stasiun Mr. Kalkulator Chapter 1
            var oldRoot = GameObject.Find("Chapter1_TutorialGuides");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);
            var container = new GameObject("Chapter1_TutorialGuides");

            // 4. Pindahkan NPC_Tutorial_Ch1 ke pelataran depan Puzzle 1 (Z1_FinalApron_ToBridge1) agar terlihat Poly & Olly
            var npcCh1Obj = GameObject.Find("NPC_Tutorial_Ch1");
            var npcCh1 = npcCh1Obj != null ? npcCh1Obj.GetComponent<TutorialNpc>() : null;
            if (npcCh1 != null)
            {
                Vector3 p1Pos = new Vector3(31.5f, SampleLocalFloorY(new Vector3(31.5f, 0.5f, 63.0f)) + 0.08f, 63.0f);
                npcCh1.transform.position = p1Pos;
                npcCh1.transform.rotation = Quaternion.Euler(0f, -140f, 0f);
                var soCh1 = new SerializedObject(npcCh1);
                soCh1.FindProperty("useProximityPopIn").boolValue = true;
                soCh1.FindProperty("appearRadius").floatValue = 7.0f;
                soCh1.FindProperty("disappearRadius").floatValue = 12.0f;
                soCh1.ApplyModifiedProperties();
                npcCh1.EnsureInteractUI();
                EditorUtility.SetDirty(npcCh1);
            }

            // 5. Bangun hanya 7 Stasiun Goa Awal + 1 Penyambut Keluar Pintu Goa
            // (Seluruh tutorial Zone Adventure 1-5 ditiadakan agar player eksplorasi & temukan caranya sendiri!)
            // --- GUA POLY (BARAT) ---
            SpawnTutorialGuide(container.transform, prefab, "Guide_Ch1_Cave_PolyMove",
                new Vector3(-43.5f, 0.3f, -77.5f), 180f, "PANDUAN POLY: GERAK & LOMPAT GANDA",
                new (string, string)[] {
                    ("Gerak & Double Jump Poly",
                     "Halo Poly! Gunakan kontrol ini untuk menaklukkan tebing gua:\n• Berjalan: <b>[WASD]</b> / Analog Kiri\n• Berlari Cepat (Sprint): <b>[Shift]</b> / <b>[R1]</b>\n• Buka Jurnal Materi: <b>[L1]</b>\n• Double Jump Naik Tebing: Tekan {JUMP} <b>2 kali</b> berturut-turut!")
                });

            SpawnTutorialGuide(container.transform, prefab, "Guide_Ch1_Cave_PolyShrink",
                new Vector3(-37.4f, 0.3f, -45.2f), 180f, "PANDUAN POLY: MENYUSUT (SHRINK)",
                new (string, string)[] {
                    ("Melewati Celah Akar Rendah",
                     "Lihat celah akar setinggi 0.80m di depanmu!\n• Tekan <b>[C]</b> di Keyboard atau <b>[X]</b> di Gamepad untuk <b>mengecilkan tubuh Poly</b>.\n• Lewati celah sempit, lalu tekan <b>[Y]</b> di Gamepad (atau <b>[F]</b> di Keyboard) untuk kembali ke ukuran normal!")
                });

            SpawnTutorialGuide(container.transform, prefab, "Guide_Ch1_Cave_PolyGrow",
                new Vector3(-40.2f, 0.3f, -24.8f), 180f, "PANDUAN POLY: MEMBESAR (GROW)",
                new (string, string)[] {
                    ("Menghancurkan Batu Retak!",
                     "Batu retak itu menghalangi jalanmu!\n• Tekan <b>[F] / [R]</b> di Keyboard atau <b>[Y]</b> di Gamepad agar Poly <b>membesar (1.5x)</b>.\n• Berlari dengan <b>[R1]</b> dan tabrak batu retak tersebut saat sedang besar untuk menghancurkannya!")
                });

            SpawnTutorialGuide(container.transform, prefab, "Guide_Ch1_Cave_PolySlam",
                new Vector3(-33.5f, 0.3f, -10.5f), 180f, "PANDUAN POLY: GROUND SLAM",
                new (string, string)[] {
                    ("Menginjak Tombol Pintu Reuni Kiri",
                     "Saatnya membuka Pintu Reuni Kiri!\n• Lompat ke atas tombol mekanis, lalu tekan <b>[Q]</b> atau <b>[B]</b> di udara untuk melakukan <b>Ground Slam</b>.\n• Tunggu Olly menyelesaikan sisi timurnya agar kalian bertemu kembali!")
                });

            // --- GUA OLLY (TIMUR) ---
            SpawnTutorialGuide(container.transform, prefab, "Guide_Ch1_Cave_OllyMove",
                new Vector3(-7.5f, 0.3f, -77.5f), 180f, "PANDUAN OLLY: GERAK & LOMPAT",
                new (string, string)[] {
                    ("Gerak & Melompati Sungai Gua",
                     "Halo Olly! Siap menyeberangi aliran sungai gua?\n• Berjalan: <b>[Tombol Panah]</b> / Analog Kiri\n• Berlari Cepat (Sprint): <b>[R-Shift]</b> / <b>[R1]</b>\n• Buka Jurnal Materi: <b>[L1]</b>\n• Lompat Menyeberang: Tekan {JUMP} saat mendekati tepi batu!")
                });

            SpawnTutorialGuide(container.transform, prefab, "Guide_Ch1_Cave_OllyTelekinesis",
                new Vector3(-11.0f, 0.3f, -48.5f), 180f, "PANDUAN OLLY: TELEKINESIS",
                new (string, string)[] {
                    ("Mengangkat & Melepas Kubus Emas",
                     "Gunakan kekuatan Telekinesis Olly untuk menggerakkan kubus berat:\n• Dekati Kubus Emas lalu tekan <b>[X]</b> (atau <b>[F]</b>) untuk mengangkat (Pick Up), dan tekan <b>[Y]</b> untuk melepas (Drop).\n• Geser ke Lingkaran Dock dengan <b>[D-Pad]</b> & <b>[LT/RT]</b> (atau <b>[I/J/K/L]</b>) untuk membuka gerbang!")
                });

            SpawnTutorialGuide(container.transform, prefab, "Guide_Ch1_Cave_OllySlam",
                new Vector3(-16.5f, 0.3f, -10.5f), 180f, "PANDUAN OLLY: GROUND SLAM",
                new (string, string)[] {
                    ("Menginjak Tombol Pintu Reuni Kanan",
                     "Satu langkah lagi menuju Pintu Reuni!\n• Lompat tepat di atas tombol, lalu tekan <b>[L] / [Num1] / [B]</b> untuk melakukan <b>Ground Slam</b>.\n• Setelah kedua pintu aktif, Gerbang Pertemuan akan terbuka lebar!")
                });

            // --- PENYAMBUT KELUAR PINTU GOA (GREETING ONLY) ---
            SpawnTutorialGuide(container.transform, prefab, "Guide_Ch1_Reunion_Welcome",
                new Vector3(-25.0f, 0.3f, 4.5f), 180f, "SELAMAT BERSATU KEMBALI!",
                new (string, string)[] {
                    ("Selamat Datang di Awakening Woods!",
                     "Wah, hebat Poly dan Olly! Kalian berdua berhasil menaklukkan rintangan goa dan membuka Pintu Reuni!\n\nSekarang kalian sudah bersatu kembali. Jelajahi pulau-pulau hutan ini berdua, pecahkan setiap rintangan bersama, dan temukan jalan menuju garis akhir!")
                });

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"<color=lime><b>[TutorialNpcSetup]</b> Berhasil menghapus {removedCount} papan tutorial lama & menyisakan 7 Pos Goa + 1 Penyambut Keluar Goa + NPC_Tutorial_Ch1 (Puzzle 1)!</color>");
        }

        private static float SampleLocalFloorY(Vector3 hintPos)
        {
            var hits = Physics.RaycastAll(new Vector3(hintPos.x, hintPos.y + 4.5f, hintPos.z), Vector3.down, 16.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = hintPos.y;
            bool found = false;
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                string colName = h.collider.name;
                if (colName == "Poly" || colName == "Olly" || colName.StartsWith("Guide_") || colName.StartsWith("NPC_")) continue;
                if (!found || h.point.y > bestY)
                {
                    bestY = h.point.y;
                    found = true;
                }
            }
            return bestY;
        }

        private static TutorialNpc SpawnTutorialGuide(
            Transform parent,
            GameObject prefab,
            string name,
            Vector3 hintPos,
            float rotY,
            string title,
            (string pageTitle, string content)[] pageEntries)
        {
            Vector3 finalPos = new Vector3(hintPos.x, SampleLocalFloorY(hintPos) + 0.08f, hintPos.z);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.position = finalPos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            var npc = go.GetComponent<TutorialNpc>();
            var so = new SerializedObject(npc);
            so.FindProperty("npcTitle").stringValue = title;
            so.FindProperty("useProximityPopIn").boolValue = true;
            so.FindProperty("appearRadius").floatValue = 6.8f;
            so.FindProperty("disappearRadius").floatValue = 11.5f;

            var pagesProp = so.FindProperty("pages");
            pagesProp.ClearArray();
            for (int i = 0; i < pageEntries.Length; i++)
            {
                AddPage(pagesProp, i, pageEntries[i].pageTitle, pageEntries[i].content);
            }
            so.ApplyModifiedProperties();
            npc.EnsureInteractUI();
            EditorUtility.SetDirty(npc);
            return npc;
        }

        private static void AddPage(SerializedProperty pagesProp, int index, string title, string content)
        {
            pagesProp.InsertArrayElementAtIndex(index);
            var elem = pagesProp.GetArrayElementAtIndex(index);
            elem.FindPropertyRelative("pageTitle").stringValue = title;
            elem.FindPropertyRelative("pageContent").stringValue = content;
        }

        private static Material GetOrCreateMaterial(string matName, Color color, float smoothness = 0.25f)
        {
            string matPath = $"Assets/Assets/Materials/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(litShader);
                mat.name = matName;
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smoothness);

                if (!Directory.Exists("Assets/Assets/Materials"))
                {
                    Directory.CreateDirectory("Assets/Assets/Materials");
                }
                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }
    }
}
