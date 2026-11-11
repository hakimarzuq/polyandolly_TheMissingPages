using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using PolyAndOlly.UI;

namespace PolyAndOlly.EditorTools
{
    public static class TutorialNpcSetup
    {
        public const string PrefabDir = "Assets/Assets/Prefabs/Npc";
        public const string PrefabPath = "Assets/Assets/Prefabs/Npc/TutorialNpc.prefab";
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

        public static GameObject CreateOrUpdateNpcPrefab()
        {
            if (!Directory.Exists(PrefabDir))
            {
                Directory.CreateDirectory(PrefabDir);
            }

            // Buat root NPC
            var root = new GameObject("TutorialNpc");

            // Collider solid (agar pemain tidak menembus badan NPC)
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = 0.45f;
            col.height = 1.8f;

            var npc = root.AddComponent<TutorialNpc>();

            // 1. Badan (Cylinder)
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body_Cylinder";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.65f, 0.7f);
            var bodyCol = body.GetComponent<Collider>();
            if (bodyCol != null) Object.DestroyImmediate(bodyCol);
            body.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Mat_Npc_Body", new Color(0.12f, 0.60f, 0.72f), 0.35f);

            // 2. Kepala (Cube)
            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Head_Cube";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            head.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
            var headCol = head.GetComponent<Collider>();
            if (headCol != null) Object.DestroyImmediate(headCol);
            head.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Mat_Npc_Head", new Color(0.18f, 0.75f, 0.88f), 0.35f);

            // Mata Kiri & Kanan (Cube Putih Tipis)
            var eyeLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eyeLeft.name = "Eye_Left";
            eyeLeft.transform.SetParent(head.transform, false);
            eyeLeft.transform.localPosition = new Vector3(-0.16f, 0.06f, 0.51f);
            eyeLeft.transform.localScale = new Vector3(0.16f, 0.22f, 0.05f);
            var eyeLCol = eyeLeft.GetComponent<Collider>();
            if (eyeLCol != null) Object.DestroyImmediate(eyeLCol);
            eyeLeft.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Mat_Npc_Eye", Color.white, 0.5f);

            var eyeRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eyeRight.name = "Eye_Right";
            eyeRight.transform.SetParent(head.transform, false);
            eyeRight.transform.localPosition = new Vector3(0.16f, 0.06f, 0.51f);
            eyeRight.transform.localScale = new Vector3(0.16f, 0.22f, 0.05f);
            var eyeRCol = eyeRight.GetComponent<Collider>();
            if (eyeRCol != null) Object.DestroyImmediate(eyeRCol);
            eyeRight.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Mat_Npc_Eye", Color.white, 0.5f);

            // Topi / Cap (Cylinder Kuning)
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "Cap_Cylinder";
            cap.transform.SetParent(head.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            cap.transform.localScale = new Vector3(0.85f, 0.12f, 0.85f);
            var capCol = cap.GetComponent<Collider>();
            if (capCol != null) Object.DestroyImmediate(capCol);
            cap.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Mat_Npc_Cap", new Color(1.0f, 0.78f, 0.12f), 0.4f);

            // 3. Floating Question Mark Icon (?)
            var qmGO = new GameObject("QuestionMark_Icon");
            qmGO.transform.SetParent(root.transform, false);
            qmGO.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            var tmp = qmGO.AddComponent<TextMeshPro>();
            tmp.text = "<b>?</b>";
            tmp.fontSize = 5.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.88f, 0.2f, 1f);

            // Serialized properties
            var so = new SerializedObject(npc);
            so.FindProperty("headTransform").objectReferenceValue = head.transform;
            so.FindProperty("questionMarkIcon").objectReferenceValue = qmGO.transform;
            so.FindProperty("interactDistance").floatValue = 3.5f;
            so.FindProperty("promptOffset").vector3Value = new Vector3(0f, 2.4f, 0f);
            so.ApplyModifiedProperties();

            // Simpan Prefab
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"<color=green>[TutorialNpcSetup]</color> Prefab berhasil dibuat/diperbarui di: {PrefabPath}");
            return prefab;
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
            // Posisi aman di pulau awal Chapter 1, di samping lintasan
            npcGO.transform.position = new Vector3(5.5f, 0.0f, -2.5f);
            npcGO.transform.rotation = Quaternion.Euler(0f, -45f, 0f);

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
                "Sebelum melompat di setiap fase, berdirilah berdua di lingkaran neon di lantai untuk mempelajari materi bangun datar.\n\nKalian juga dapat membuka Jurnal Materi kapan saja dengan menekan tombol <b>[Y]</b> di Keyboard!");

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
