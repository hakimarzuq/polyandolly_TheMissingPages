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
            var b1Go = GameObject.Find("Battery1_Cylinder_Station");
            var b2Go = GameObject.Find("Battery2_Prism_Station");

            if (b1Go == null || b2Go == null)
            {
                Debug.LogWarning("[BatteryTerminalSetup] Battery1 atau Battery2 tidak ditemukan di scene!");
                return;
            }

            var b1 = b1Go.GetComponent<BatteryVolumeChallenge>();
            var b2 = b2Go.GetComponent<BatteryVolumeChallenge>();

            // Cari atau buat BatteryTerminalUI GameObject
            var terminalGo = GameObject.Find("BatteryTerminalUI");
            BatteryTerminalUI terminalUI = null;
            if (terminalGo != null)
            {
                terminalUI = terminalGo.GetComponent<BatteryTerminalUI>();
            }

            if (terminalUI == null)
            {
                var canvasGo = GameObject.Find("Canvas_Floor2_UI") ?? GameObject.Find("Canvas_Chapter4_HUD");
                terminalGo = new GameObject("BatteryTerminalUI", typeof(BatteryTerminalUI));
                if (canvasGo != null)
                {
                    terminalGo.transform.SetParent(canvasGo.transform, false);
                }
                terminalUI = terminalGo.GetComponent<BatteryTerminalUI>();
            }

            terminalUI.EnsureUIBuilt();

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

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("<color=green>[BatteryTerminalSetup]</color> Sukses setup BatteryTerminalUI dan wired ke Battery1 & Battery2!");
        }
    }
}
