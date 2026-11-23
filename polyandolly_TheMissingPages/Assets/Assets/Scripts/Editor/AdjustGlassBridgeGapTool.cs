using System.Collections.Generic;
using Chapter1.AdventureObstacles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Menyesuaikan jarak celah antar-baris Glass Bridge di SC_Chapter1-Revisi.unity secara non-destruktif
    /// menjadi 2.15m (StepSpacingZ = 4.65m) agar ideal untuk Walk Jump Olly tanpa harus Sprint,
    /// sambil menggeser seluruh platform landing, Adventure Zone, KillZones, dan ChasingLog secara presisi.
    /// </summary>
    public static class AdjustGlassBridgeGapTool
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        public const float TileLengthZ = 2.50f;
        public const float RowGapZ = 2.15f;
        public const float StepSpacingZ = TileLengthZ + RowGapZ; // 4.65m
        public const float EdgeGapZ = 1.70f;
        public const float PlatformHalfDepthZ = 5.0f;
        public const float BridgeSpanZ = (EdgeGapZ * 2f) + (8f * TileLengthZ) + (7f * RowGapZ); // 38.45m
        public const float TargetPlatformCenterDistanceZ = PlatformHalfDepthZ + BridgeSpanZ + PlatformHalfDepthZ; // 48.45m

        [MenuItem("Tools/Poly & Olly/Adjust Chapter 1 Glass Bridge Gap (2.15m)", priority = 24)]
        public static void ApplyGapAdjustmentMenu()
        {
            ApplyGapAdjustment(true);
        }

        public static void ApplyGapAdjustment(bool showDialog = false)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            Scene active = SceneManager.GetActiveScene();
            if (active.path != ScenePath)
            {
                active = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            GameObject[] stages = new GameObject[4];
            Transform[] startPlatforms = new Transform[4];
            Transform[] bridgeSegments = new Transform[4];
            Transform[] landPlatforms = new Transform[4];

            for (int p = 0; p < 4; p++)
            {
                stages[p] = GameObject.Find($"Stage_Puzzle_0{p + 1}");
                if (stages[p] == null || stages[p].transform.childCount < 3)
                {
                    Debug.LogError($"[AdjustGlassBridgeGap] Stage_Puzzle_0{p + 1} tidak lengkap atau tidak ditemukan.");
                    return;
                }
                startPlatforms[p] = stages[p].transform.GetChild(0);
                bridgeSegments[p] = stages[p].transform.GetChild(1);
                landPlatforms[p] = stages[p].transform.GetChild(2);
            }

            float[] deltas = new float[4];
            float totalDelta = 0f;
            for (int p = 0; p < 4; p++)
            {
                float currentCenterDist = landPlatforms[p].position.z - startPlatforms[p].position.z;
                deltas[p] = TargetPlatformCenterDistanceZ - currentCenterDist;
                totalDelta += deltas[p];
            }

            float cum0 = deltas[0];
            float cum1 = deltas[0] + deltas[1];
            float cum2 = deltas[0] + deltas[1] + deltas[2];
            float cum3 = totalDelta;

            float[] startShifts = { 0f, cum0, cum1, cum2 };
            float[] landShifts = { cum0, cum1, cum2, cum3 };

            GameObject zone2 = GameObject.Find("Zone_Adventure_02_PendulumGorge");
            GameObject zone3 = GameObject.Find("Zone_Adventure_03_SteppeCliffs");
            GameObject zone4 = GameObject.Find("Zone_Adventure_04_WindCanyon");
            GameObject zone5 = GameObject.Find("Zone_Adventure_05_OrigamiClimax");
            GameObject endGoal = GameObject.Find("Stage_EndGoal");

            float oldEndZ = endGoal != null ? GetAverageRenderZ(endGoal) : 550f;

            // 1. Update tiap Stage Puzzle (Start Platform, Baris Ubin Step, Rails, dan Landing Platform)
            for (int p = 0; p < 4; p++)
            {
                if (Mathf.Abs(startShifts[p]) > 0.0001f)
                {
                    ShiftTransformZ(startPlatforms[p], startShifts[p]);
                    ShiftTelekinesisHomesInRoot(startPlatforms[p].gameObject, startShifts[p]);
                }

                float startPlatformZ = startPlatforms[p].position.z;
                UpdateBridgeSegmentLayout(bridgeSegments[p], startPlatformZ);

                if (Mathf.Abs(landShifts[p]) > 0.0001f)
                {
                    ShiftTransformZ(landPlatforms[p], landShifts[p]);
                    ShiftTelekinesisHomesInRoot(landPlatforms[p].gameObject, landShifts[p]);
                }
            }

            // 2. Geser seluruh Adventure Zone 2..5 & Stage_EndGoal secara kumulatif agar tetap rapat
            ShiftZoneRoot(zone2, cum0);
            ShiftZoneRoot(zone3, cum1);
            ShiftZoneRoot(zone4, cum2);
            ShiftZoneRoot(zone5, cum3);
            ShiftZoneRoot(endGoal, cum3);

            // 3. Perbarui KillZones agar mencakup jembatan yang memanjang & zona yang bergeser
            UpdateKillZones(deltas);

            // 4. Sesuaikan sebaran dekorasi latar belakang & kamera farClipPlane
            float newEndZ = endGoal != null ? GetAverageRenderZ(endGoal) : (oldEndZ + cum3);
            if (Mathf.Abs(cum3) > 0.01f && oldEndZ > 1f)
            {
                ScaleBackdropZ(oldEndZ, newEndZ);
            }
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (cam != null && cam.farClipPlane < 720f)
                {
                    cam.farClipPlane = 720f;
                    EditorUtility.SetDirty(cam);
                }
            }

            if (!Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorSceneManager.MarkSceneDirty(active);
                EditorSceneManager.SaveScene(active, ScenePath);
            }

            Debug.Log($"<color=green>[AdjustGlassBridgeGap]</color> Jarak celah Glass Bridge diatur ke {RowGapZ:F2}m (StepSpacing={StepSpacingZ:F2}m, Span={BridgeSpanZ:F2}m, totalDeltaZ={totalDelta:+0.00;-0.00;0.00}m).");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Glass Bridge Gap Updated",
                    $"Celah antar-ubin Glass Bridge diatur ke {RowGapZ:F2}m (StepSpacingZ = {StepSpacingZ:F2}m, Entry/Exit = {EdgeGapZ:F2}m) dan seluruh zona hilir telah diselaraskan.",
                    "OK");
            }
        }

        private static void UpdateBridgeSegmentLayout(Transform segRoot, float startPlatformZ)
        {
            float bridgeMidZ = startPlatformZ + PlatformHalfDepthZ + (BridgeSpanZ * 0.5f);

            for (int i = 0; i < segRoot.childCount; i++)
            {
                Transform child = segRoot.GetChild(i);
                if (child.name.StartsWith("Step_"))
                {
                    string[] parts = child.name.Split('_');
                    if (parts.Length >= 2 && int.TryParse(parts[1], out int stepIndex))
                    {
                        int localStep = stepIndex % 8;
                        float targetRowZ = startPlatformZ + PlatformHalfDepthZ + EdgeGapZ + (TileLengthZ * 0.5f) + (localStep * StepSpacingZ);

                        // Hitung posisi Z aktual ubin anak saat ini agar pergeseran selalu akurat & idempoten
                        float currentRowZ = child.childCount > 0 ? child.GetChild(0).position.z : child.position.z;
                        float stepShiftZ = targetRowZ - currentRowZ;
                        if (Mathf.Abs(stepShiftZ) > 0.0001f)
                        {
                            ShiftTransformZ(child, stepShiftZ);
                        }
                    }
                }
                else if (child.name == "CenterDividerRail_Bridge" || child.name == "NeonRailing")
                {
                    Vector3 p = child.position;
                    p.z = bridgeMidZ;
                    child.position = p;

                    Vector3 s = child.localScale;
                    s.z = BridgeSpanZ;
                    child.localScale = s;
                    EditorUtility.SetDirty(child);
                }
            }
        }

        private static void ShiftZoneRoot(GameObject root, float deltaZ)
        {
            if (root == null || Mathf.Abs(deltaZ) < 0.0001f) return;

            ShiftTransformZ(root.transform, deltaZ);
            ShiftTelekinesisHomesInRoot(root, deltaZ);

            foreach (var chase in root.GetComponentsInChildren<ChasingLogObstacle>(true))
            {
                SerializedObject so = new SerializedObject(chase);
                IncrementFloatProp(so, "startTriggerZ", deltaZ);
                IncrementFloatProp(so, "stopTargetZ", deltaZ);
                IncrementFloatProp(so, "finishSafeZ", deltaZ);
                SerializedProperty initPosProp = so.FindProperty("_initialLogPosition");
                if (initPosProp != null)
                {
                    Vector3 v = initPosProp.vector3Value;
                    v.z += deltaZ;
                    initPosProp.vector3Value = v;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(chase);
            }
        }

        private static void ShiftTelekinesisHomesInRoot(GameObject root, float deltaZ)
        {
            foreach (var item in root.GetComponentsInChildren<TelekinesisAnchorItem>(true))
            {
                SerializedObject so = new SerializedObject(item);
                SerializedProperty homeProp = so.FindProperty("_homePosition");
                if (homeProp != null)
                {
                    Vector3 v = homeProp.vector3Value;
                    v.z += deltaZ;
                    homeProp.vector3Value = v;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);
            }
        }

        private static void UpdateKillZones(float[] deltas)
        {
            GameObject kzRoot = GameObject.Find("Adventure_KillZones");
            if (kzRoot == null) return;

            float d0 = deltas[0];
            float d1 = deltas[1];
            float d2 = deltas[2];
            float d3 = deltas[3];

            AdjustSingleKillZone(kzRoot.transform, "KillZone_Z1_P1_Y0", d0 * 0.5f, d0);
            AdjustSingleKillZone(kzRoot.transform, "KillZone_Z2_Low_Y0", d0, 0f);
            AdjustSingleKillZone(kzRoot.transform, "KillZone_Z2Mid_P2_Y10", d0 + d1 * 0.5f, d1);
            AdjustSingleKillZone(kzRoot.transform, "KillZone_Z3_Low_Y10", d0 + d1, 0f);
            AdjustSingleKillZone(kzRoot.transform, "KillZone_Z3High_P3_Y25", d0 + d1 + d2 * 0.5f, d2);
            AdjustSingleKillZone(kzRoot.transform, "KillZone_Z4_Canyon_Y25", d0 + d1 + d2, 0f);
            AdjustSingleKillZone(kzRoot.transform, "KillZone_Z4P4_Z5_Y40", d0 + d1 + d2 + d3 * 0.5f, d3);
        }

        private static void AdjustSingleKillZone(Transform kzRoot, string name, float shiftZ, float addSizeZ)
        {
            Transform t = kzRoot.Find(name);
            if (t == null) return;

            if (Mathf.Abs(shiftZ) > 0.0001f)
            {
                ShiftTransformZ(t, shiftZ);
            }

            if (Mathf.Abs(addSizeZ) > 0.0001f)
            {
                BoxCollider bc = t.GetComponent<BoxCollider>();
                if (bc != null)
                {
                    Vector3 sz = bc.size;
                    sz.z += addSizeZ;
                    bc.size = sz;
                    EditorUtility.SetDirty(bc);
                }
            }
        }

        private static void ScaleBackdropZ(float oldEndZ, float newEndZ)
        {
            GameObject bd = GameObject.Find("Highlands_Backdrop_Scenery");
            if (bd == null) return;
            float ratio = newEndZ / oldEndZ;

            for (int i = 0; i < bd.transform.childCount; i++)
            {
                Transform ch = bd.transform.GetChild(i);
                Vector3 p = ch.position;
                p.z *= ratio;
                ch.position = p;
                EditorUtility.SetDirty(ch);
            }
        }

        private static void ShiftTransformZ(Transform t, float deltaZ)
        {
            Vector3 p = t.position;
            p.z += deltaZ;
            t.position = p;
            EditorUtility.SetDirty(t);
        }

        private static void IncrementFloatProp(SerializedObject so, string propName, float delta)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.floatValue += delta;
        }

        private static float GetAverageRenderZ(GameObject go)
        {
            var r = go.GetComponentInChildren<Renderer>(true);
            return r != null ? r.bounds.center.z : go.transform.position.z;
        }
    }
}
