using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Chapter4.Floor2;

namespace Chapter4.Editor
{
    public static class BatteryTerminalSetup
    {
        [MenuItem("Tools/Poly & Olly/Chapter 4/Setup Battery Terminal Sci-Fi UI")]
        public static void SetupScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.name != "SC_Chapter4")
            {
                activeScene = EditorSceneManager.OpenScene("Assets/Scenes/SC_Chapter4.unity");
            }

            // 0. Bersihkan SEMUA BatteryTerminalCanvas, BatteryTerminalUI, dan orphan DimOverlay dari scene
            var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            for (int i = allCanvases.Length - 1; i >= 0; i--)
            {
                var c = allCanvases[i];
                if (c != null && (c.name == "BatteryTerminalCanvas" || c.name == "Canvas_Floor2_UI"))
                {
                    Object.DestroyImmediate(c.gameObject);
                }
            }

            var allUIs = Object.FindObjectsByType<BatteryTerminalUI>(FindObjectsInactive.Include);
            for (int i = allUIs.Length - 1; i >= 0; i--)
            {
                var u = allUIs[i];
                if (u != null) Object.DestroyImmediate(u.gameObject);
            }

            var allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = allTransforms.Length - 1; i >= 0; i--)
            {
                var t = allTransforms[i];
                if (t != null && (t.name == "DimOverlay" || t.name == "ModalDialog") && t.GetComponentInParent<BatteryTerminalUI>() == null)
                {
                    Object.DestroyImmediate(t.gameObject);
                }
            }

            var b1Go = GameObject.Find("Battery1_Cylinder_Station");
            var b2Go = GameObject.Find("Battery2_Prism_Station");

            if (b1Go == null || b2Go == null)
            {
                Debug.LogWarning("[BatteryTerminalSetup] Battery1 atau Battery2 tidak ditemukan di scene!");
                return;
            }

            var b1 = b1Go.GetComponent<BatteryVolumeChallenge>();
            var b2 = b2Go.GetComponent<BatteryVolumeChallenge>();

            // 1. Update Target Nilai Baterai Tabung Bilangan Bulat (r=5, t=4, V=314)
            if (b1 != null)
            {
                b1.correctRadius = 5f;
                b1.correctHeight = 4f;
                b1.correctVolume = 314f;
                EditorUtility.SetDirty(b1);
            }

            // 2. Update Papan Petunjuk Battery1_Sign
            var b1Sign = GameObject.Find("Battery1_Sign");
            if (b1Sign != null)
            {
                var tm = b1Sign.GetComponentInChildren<TextMesh>();
                if (tm != null)
                {
                    tm.text = "BATERAI 1: TABUNG\nr = 5 m, t = 4 m\nV = phi x r^2 x t = 3.14 x 25 x 4 = 314 m³";
                    EditorUtility.SetDirty(tm);
                }
            }

            // 3. Buat 1 GameObject tunggal mandiri BatteryTerminalCanvas dengan komponen BatteryTerminalUI
            var terminalGo = new GameObject("BatteryTerminalCanvas", typeof(RectTransform), typeof(BatteryTerminalUI));
            BatteryTerminalUI terminalUI = terminalGo.GetComponent<BatteryTerminalUI>();
            terminalUI.EnsureUIBuilt();
            if (terminalUI.PanelRoot != null) terminalUI.PanelRoot.SetActive(false);

            // Pasang referensi ke b1 dan b2
            if (b1 != null)
            {
                var so1 = new SerializedObject(b1);
                so1.FindProperty("terminalUI").objectReferenceValue = terminalUI;
                so1.ApplyModifiedProperties();
            }

            if (b2 != null)
            {
                var so2 = new SerializedObject(b2);
                so2.FindProperty("terminalUI").objectReferenceValue = terminalUI;
                so2.ApplyModifiedProperties();
            }

            // 4. Setup Hamster Treadmill Station (Containment Colliders & 3D Progress Slider)
            var hamsterGo = GameObject.Find("Hamster_Treadmill_Station");
            if (hamsterGo != null)
            {
                var treadmill = hamsterGo.GetComponent<HamsterTreadmill>();
                if (treadmill != null)
                {
                    var oldSlider = hamsterGo.transform.Find("Hamster_Progress_Slider");
                    if (oldSlider != null && (oldSlider.Find("Stand_Left_Pillar") == null || oldSlider.GetComponentInChildren<Canvas>() != null))
                    {
                        Object.DestroyImmediate(oldSlider.gameObject);
                    }
                    treadmill.EnsureContainmentColliders();
                    treadmill.EnsureSliderBuilt();
                    EditorUtility.SetDirty(treadmill);
                }
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log("<color=green>[BatteryTerminalSetup]</color> Sukses membersihkan orphan canvas & setup BatteryTerminalUI TMP mandiri, Baterai Tabung Bilangan Bulat 314 m³, serta Hamster Treadmill Colliders & Slider!");
        }
    }
}
