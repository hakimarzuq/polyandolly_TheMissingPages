using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Chapter3.Painting;

namespace PolyAndOlly.EditorTools
{
    public static class RedesignCoopSliderAndDeepPool
    {
        [MenuItem("Tools/Poly & Olly/Redesign Coop Slider & Deep Pool Tank")]
        public static void ExecuteRedesign()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.name.Contains("SC_Chapter3"))
            {
                EditorSceneManager.OpenScene("Assets/Scenes/SC_Chapter3.unity");
            }

            RedesignVolumeGenerator();
            RedesignPaintingPoolTank();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log("<color=green>[Redesign]</color> Sukses menerapkan tuas dua arah (Bidirectional Co-op Push) dan walkway lega di SC_Chapter3!");
        }

        private static void RedesignVolumeGenerator()
        {
            var genObj = GameObject.Find("Coop_Volume_Generator");
            if (genObj == null)
            {
                Debug.LogError("[Redesign] Coop_Volume_Generator tidak ditemukan!");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(genObj, "Redesign Coop Volume Slider Bidirectional");

            var slider = genObj.GetComponent<CoopVolumeSlider>();
            if (slider == null) slider = genObj.AddComponent<CoopVolumeSlider>();

            // 1. Generator Body shifted to right (X = 9.00 world) to provide spacious walkways
            var body = genObj.transform.Find("Generator_Body");
            if (body != null)
            {
                body.localPosition = new Vector3(2.50f, 1.20f, 0.00f);
                body.localScale = new Vector3(1.80f, 2.40f, 8.00f);
            }

            // 2. Big Volume Display with Front (South) and Back (North) faces
            var bvd = genObj.transform.Find("Big_Volume_Display");
            if (bvd == null)
            {
                var go = new GameObject("Big_Volume_Display");
                go.transform.SetParent(genObj.transform, false);
                bvd = go.transform;
            }
            bvd.localPosition = new Vector3(2.50f, 3.20f, 0.00f);
            bvd.localRotation = Quaternion.identity;

            // Front display (facing South)
            var dispFront = bvd.Find("Display_Front");
            if (dispFront == null)
            {
                var go = new GameObject("Display_Front");
                go.transform.SetParent(bvd, false);
                dispFront = go.transform;
            }
            dispFront.localPosition = new Vector3(0f, 0f, -0.05f);
            dispFront.localRotation = Quaternion.identity;
            var tmpF = dispFront.GetComponent<TextMeshPro>();
            if (tmpF == null) tmpF = dispFront.gameObject.AddComponent<TextMeshPro>();
            tmpF.fontSize = 3.2f;
            tmpF.alignment = TextAlignmentOptions.Center;
            tmpF.fontStyle = FontStyles.Bold;
            tmpF.color = Color.yellow;
            tmpF.text = "VOLUME: 0 m³\n(Target: 70 m³)";

            // Back display (facing North for opposite side)
            var dispBack = bvd.Find("Display_Back");
            if (dispBack == null)
            {
                var go = new GameObject("Display_Back");
                go.transform.SetParent(bvd, false);
                dispBack = go.transform;
            }
            dispBack.localPosition = new Vector3(0f, 0f, 0.05f);
            dispBack.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tmpB = dispBack.GetComponent<TextMeshPro>();
            if (tmpB == null) tmpB = dispBack.gameObject.AddComponent<TextMeshPro>();
            tmpB.fontSize = 3.2f;
            tmpB.alignment = TextAlignmentOptions.Center;
            tmpB.fontStyle = FontStyles.Bold;
            tmpB.color = Color.yellow;
            tmpB.text = "VOLUME: 0 m³\n(Target: 70 m³)";

            // 3. Slider Rail centered in corridor at X = 5.90 world (local X = -0.60)
            var rail = genObj.transform.Find("Slider_Rail");
            if (rail != null)
            {
                rail.localPosition = new Vector3(-0.60f, 0.25f, 0.00f);
                rail.localScale = new Vector3(0.50f, 0.30f, 7.00f);
            }

            // Rail End Stops
            var stopN = genObj.transform.Find("Rail_Stop_North");
            if (stopN == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Rail_Stop_North";
                go.transform.SetParent(genObj.transform, false);
                stopN = go.transform;
            }
            stopN.localPosition = new Vector3(-0.60f, 0.45f, 3.20f);
            stopN.localScale = new Vector3(0.70f, 0.50f, 0.40f);

            var stopS = genObj.transform.Find("Rail_Stop_South");
            if (stopS == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Rail_Stop_South";
                go.transform.SetParent(genObj.transform, false);
                stopS = go.transform;
            }
            stopS.localPosition = new Vector3(-0.60f, 0.45f, -3.20f);
            stopS.localScale = new Vector3(0.70f, 0.50f, 0.40f);

            // 4. Heavy Slider Handle (TWO-WAY BIDIRECTIONAL PUSH)
            var handle = genObj.transform.Find("Heavy_Slider_Handle");
            if (handle == null)
            {
                var go = new GameObject("Heavy_Slider_Handle");
                go.transform.SetParent(genObj.transform, false);
                handle = go.transform;
            }
            handle.localPosition = new Vector3(-0.60f, 0.60f, -3.00f);
            handle.localRotation = Quaternion.identity;
            handle.localScale = Vector3.one;

            // Clear old children of handle
            for (int i = handle.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(handle.GetChild(i).gameObject);
            }

            // Central Carriage Block
            var carriage = GameObject.CreatePrimitive(PrimitiveType.Cube);
            carriage.name = "Carriage_Block";
            carriage.transform.SetParent(handle, false);
            carriage.transform.localPosition = new Vector3(0f, 0f, 0f);
            carriage.transform.localScale = new Vector3(0.70f, 0.45f, 0.70f);

            // Main Widened Crossbeam (2.6m wide - leaving 0.7m left walkway and 0.9m right walkway!)
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "Main_Widened_Crossbeam";
            beam.transform.SetParent(handle, false);
            beam.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            beam.transform.localScale = new Vector3(2.60f, 0.35f, 0.35f);

            // Two-Way Push Stations:
            // Station P1 (Poly) on the Left (X = -0.70m)
            CreateTwoWayPushStation(handle, 1, -0.70f, "P1 [POLY]\n[W] MAJU (+)", "P1 [POLY]\n[W] MAJU (-)", Color.cyan);

            // Station P2 (Olly) on the Right (X = +0.70m)
            CreateTwoWayPushStation(handle, 2, 0.70f, "P2 [OLLY]\n[▲] MAJU (+)", "P2 [OLLY]\n[▲] MAJU (-)", new Color(1f, 0.55f, 0.1f));

            // Push Trigger Zone (Spanning BOTH South side Z < 0 and North side Z > 0!)
            var triggerObj = new GameObject("Push_Trigger_Zone");
            triggerObj.transform.SetParent(handle, false);
            triggerObj.transform.localPosition = new Vector3(0f, 0.70f, 0.00f);
            var boxTrigger = triggerObj.AddComponent<BoxCollider>();
            boxTrigger.isTrigger = true;
            boxTrigger.size = new Vector3(3.20f, 2.20f, 3.20f); // Depth 3.2m covers both sides!

            var pushTrigger = triggerObj.AddComponent<SliderPushHandleTrigger>();

            // Assign references in CoopVolumeSlider
            var so = new SerializedObject(slider);
            so.FindProperty("sliderHandle").objectReferenceValue = handle;
            so.FindProperty("minTrackZ").floatValue = -3.0f;
            so.FindProperty("maxTrackZ").floatValue = 3.0f;
            so.FindProperty("minVolume").floatValue = 0f;
            so.FindProperty("maxVolume").floatValue = 100f;
            so.FindProperty("volumeStep").floatValue = 10f;
            so.FindProperty("targetVolume").floatValue = 70f;
            so.FindProperty("volumeTolerance").floatValue = 1.0f;
            so.FindProperty("targetHoldDuration").floatValue = 0.8f;
            so.FindProperty("pushSpeed").floatValue = 1.8f;
            so.FindProperty("inputDeadzone").floatValue = 0.2f;

            so.FindProperty("volumeDisplayText").objectReferenceValue = tmpF;
            so.FindProperty("volumeDisplayTextReverse").objectReferenceValue = tmpB;

            so.ApplyModifiedProperties();
        }

        private static void CreateTwoWayPushStation(Transform parent, int playerNum, float localX, string labelFront, string labelBack, Color labelColor)
        {
            var station = new GameObject($"Station_P{playerNum}");
            station.transform.SetParent(parent, false);
            station.transform.localPosition = new Vector3(localX, 0f, 0f);

            // Left Vertical Handle Grip
            var gripL = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gripL.name = "Grip_Left";
            gripL.transform.SetParent(station.transform, false);
            gripL.transform.localPosition = new Vector3(-0.18f, 0.75f, 0f);
            gripL.transform.localScale = new Vector3(0.08f, 0.35f, 0.08f);

            // Right Vertical Handle Grip
            var gripR = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gripR.name = "Grip_Right";
            gripR.transform.SetParent(station.transform, false);
            gripR.transform.localPosition = new Vector3(0.18f, 0.75f, 0f);
            gripR.transform.localScale = new Vector3(0.08f, 0.35f, 0.08f);

            // Top Horizontal Crossgrip
            var gripTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gripTop.name = "Grip_Top";
            gripTop.transform.SetParent(station.transform, false);
            gripTop.transform.localPosition = new Vector3(0f, 1.10f, 0f);
            gripTop.transform.localScale = new Vector3(0.44f, 0.08f, 0.08f);

            // 1. South Push Bumper (Front / Increase)
            var bumperSouth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bumperSouth.name = "Push_Bumper_South";
            bumperSouth.transform.SetParent(station.transform, false);
            bumperSouth.transform.localPosition = new Vector3(0f, 0.35f, -0.22f);
            bumperSouth.transform.localScale = new Vector3(0.55f, 0.35f, 0.16f);

            // 2. North Push Bumper (Reverse / Decrease)
            var bumperNorth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bumperNorth.name = "Push_Bumper_North";
            bumperNorth.transform.SetParent(station.transform, false);
            bumperNorth.transform.localPosition = new Vector3(0f, 0.35f, 0.22f);
            bumperNorth.transform.localScale = new Vector3(0.55f, 0.35f, 0.16f);

            // 3. South Text Label (Facing South)
            var signSouth = new GameObject("Label_South_TMP");
            signSouth.transform.SetParent(station.transform, false);
            signSouth.transform.localPosition = new Vector3(0f, 1.35f, -0.05f);
            signSouth.transform.localRotation = Quaternion.identity;

            var tmpS = signSouth.AddComponent<TextMeshPro>();
            tmpS.fontSize = 1.6f;
            tmpS.alignment = TextAlignmentOptions.Center;
            tmpS.fontStyle = FontStyles.Bold;
            tmpS.color = labelColor;
            tmpS.text = labelFront;

            // 4. North Text Label (Facing North for players on opposite side)
            var signNorth = new GameObject("Label_North_TMP");
            signNorth.transform.SetParent(station.transform, false);
            signNorth.transform.localPosition = new Vector3(0f, 1.35f, 0.05f);
            signNorth.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var tmpN = signNorth.AddComponent<TextMeshPro>();
            tmpN.fontSize = 1.6f;
            tmpN.alignment = TextAlignmentOptions.Center;
            tmpN.fontStyle = FontStyles.Bold;
            tmpN.color = labelColor;
            tmpN.text = labelBack;
        }

        private static void RedesignPaintingPoolTank()
        {
            var poolObj = GameObject.Find("Painting_Pool_Structure");
            if (poolObj == null)
            {
                Debug.LogError("[Redesign] Painting_Pool_Structure tidak ditemukan!");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(poolObj, "Redesign Painting Pool Deep Tank");

            // Delete old shallow walls
            string[] oldWalls = { "PoolWall_North", "PoolWall_South", "PoolWall_East", "PoolWall_West" };
            foreach (var wName in oldWalls)
            {
                var oldW = poolObj.transform.Find(wName);
                if (oldW != null) Object.DestroyImmediate(oldW.gameObject);
            }

            // 1. Pool Base Floor Slab (deep sunken floor at Y = -2.5m)
            var baseFloor = poolObj.transform.Find("Pool_Base_Floor");
            if (baseFloor == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Pool_Base_Floor";
                go.transform.SetParent(poolObj.transform, false);
                baseFloor = go.transform;
            }
            baseFloor.localPosition = new Vector3(0.00f, -2.50f, 0.00f);
            baseFloor.localScale = new Vector3(7.80f, 0.40f, 5.80f);

            // 2. Four Deep Outer Concrete Retaining Walls (Height 3.5m, from Y = -2.5m up to Y = +1.0m)
            CreateWall(poolObj.transform, "PoolWall_North", new Vector3(0.00f, -0.75f, 2.70f), new Vector3(7.80f, 3.50f, 0.40f));
            CreateWall(poolObj.transform, "PoolWall_South", new Vector3(0.00f, -0.75f, -2.70f), new Vector3(7.80f, 3.50f, 0.40f));
            CreateWall(poolObj.transform, "PoolWall_East", new Vector3(3.70f, -0.75f, 0.00f), new Vector3(0.40f, 3.50f, 5.00f));
            CreateWall(poolObj.transform, "PoolWall_West", new Vector3(-3.70f, -0.75f, 0.00f), new Vector3(0.40f, 3.50f, 5.00f));

            // 3. Four Corner Buttress Columns
            CreatePillar(poolObj.transform, "Buttress_NE", new Vector3(3.70f, -0.75f, 2.70f), new Vector3(0.70f, 3.50f, 0.70f));
            CreatePillar(poolObj.transform, "Buttress_NW", new Vector3(-3.70f, -0.75f, 2.70f), new Vector3(0.70f, 3.50f, 0.70f));
            CreatePillar(poolObj.transform, "Buttress_SE", new Vector3(3.70f, -0.75f, -2.70f), new Vector3(0.70f, 3.50f, 0.70f));
            CreatePillar(poolObj.transform, "Buttress_SW", new Vector3(-3.70f, -0.75f, -2.70f), new Vector3(0.70f, 3.50f, 0.70f));

            // 4. Safety Hazard Curb Rim Along Top Edge (Y = 1.05m)
            CreateRim(poolObj.transform, "Rim_North", new Vector3(0.00f, 1.05f, 2.70f), new Vector3(7.80f, 0.15f, 0.50f));
            CreateRim(poolObj.transform, "Rim_South", new Vector3(0.00f, 1.05f, -2.70f), new Vector3(7.80f, 0.15f, 0.50f));
            CreateRim(poolObj.transform, "Rim_East", new Vector3(3.70f, 1.05f, 0.00f), new Vector3(0.50f, 0.15f, 5.00f));
            CreateRim(poolObj.transform, "Rim_West", new Vector3(-3.70f, 1.05f, 0.00f), new Vector3(0.50f, 0.15f, 5.00f));

            // 5. Interior Depth Gauge Measurement Board
            var gauge = poolObj.transform.Find("Depth_Gauge_Board");
            if (gauge == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Depth_Gauge_Board";
                go.transform.SetParent(poolObj.transform, false);
                gauge = go.transform;
            }
            gauge.localPosition = new Vector3(3.45f, -0.75f, 0.00f);
            gauge.localScale = new Vector3(0.05f, 3.30f, 0.90f);

            var gaugeTextObj = gauge.Find("Depth_Ruler_TMP");
            if (gaugeTextObj == null)
            {
                var go = new GameObject("Depth_Ruler_TMP");
                go.transform.SetParent(gauge, false);
                gaugeTextObj = go.transform;
            }
            gaugeTextObj.localPosition = new Vector3(-0.6f, 0.0f, 0.0f);
            gaugeTextObj.localRotation = Quaternion.Euler(0f, -90f, 0f);
            var gaugeTmp = gaugeTextObj.GetComponent<TextMeshPro>();
            if (gaugeTmp == null) gaugeTmp = gaugeTextObj.gameObject.AddComponent<TextMeshPro>();
            gaugeTmp.fontSize = 2.4f;
            gaugeTmp.alignment = TextAlignmentOptions.Left;
            gaugeTmp.fontStyle = FontStyles.Bold;
            gaugeTmp.color = Color.white;
            gaugeTmp.text = "[3.0m] MAKSIMUM\n\n[2.0m] TARGET CAT (70 m³)\n\n[1.0m] LEVEL RENDAH\n\n[0.0m] DASAR TANGKI";

            // 6. Paint Liquid Mesh
            var liquid = poolObj.transform.Find("Paint_Liquid_Mesh");
            if (liquid != null)
            {
                liquid.localPosition = new Vector3(0.00f, -2.20f, 0.00f);
                liquid.localScale = new Vector3(7.00f, 0.40f, 5.00f);
            }

            var waterRise = poolObj.GetComponent<PaintPoolWaterRise>();
            if (waterRise != null)
            {
                var soRise = new SerializedObject(waterRise);
                soRise.FindProperty("paintLiquidTransform").objectReferenceValue = liquid;
                soRise.FindProperty("emptyY").floatValue = -2.20f;
                soRise.FindProperty("fullY").floatValue = 0.80f;
                soRise.FindProperty("fillDuration").floatValue = 2.50f;
                soRise.ApplyModifiedProperties();
            }

            // 7. Formula Plaque Signpost (on South-West corner)
            var signPost = poolObj.transform.Find("Plaque_Signpost");
            if (signPost == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Plaque_Signpost";
                go.transform.SetParent(poolObj.transform, false);
                signPost = go.transform;
            }
            signPost.localPosition = new Vector3(-2.8f, 1.8f, -2.8f);
            signPost.localScale = new Vector3(0.1f, 1.6f, 0.1f);

            var signBack = poolObj.transform.Find("Plaque_Backing");
            if (signBack == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Plaque_Backing";
                go.transform.SetParent(poolObj.transform, false);
                signBack = go.transform;
            }
            signBack.localPosition = new Vector3(-2.8f, 2.5f, -2.8f);
            signBack.localRotation = Quaternion.identity;
            signBack.localScale = new Vector3(2.6f, 1.1f, 0.05f);

            var plaque = poolObj.transform.Find("Pool_Blueprint_Plaque");
            if (plaque == null)
            {
                var go = new GameObject("Pool_Blueprint_Plaque");
                go.transform.SetParent(poolObj.transform, false);
                plaque = go.transform;
            }
            plaque.localPosition = new Vector3(-2.8f, 2.5f, -2.85f);
            plaque.localRotation = Quaternion.identity;

            var plaqueTmp = plaque.GetComponent<TextMeshPro>();
            if (plaqueTmp == null) plaqueTmp = plaque.gameObject.AddComponent<TextMeshPro>();
            plaqueTmp.fontSize = 1.8f;
            plaqueTmp.alignment = TextAlignmentOptions.Center;
            plaqueTmp.fontStyle = FontStyles.Bold;
            plaqueTmp.color = Color.white;
            plaqueTmp.text = "<b>TANGKI PENCELUPAN CAT (70 m³)</b>\n" +
                            "<size=80%>Ukuran: P 7m × L 5m × T Cat 2m\n" +
                            "Volume: 7 × 5 × 2 = <color=yellow>70 m³</color>\n" +
                            "<i>P1 & P2 Dorong Tuas Maju Bersama!</i></size>";
        }

        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var wall = parent.Find(name);
            if (wall == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
                wall = go.transform;
            }
            wall.localPosition = pos;
            wall.localScale = scale;
        }

        private static void CreatePillar(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var pillar = parent.Find(name);
            if (pillar == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
                pillar = go.transform;
            }
            pillar.localPosition = pos;
            pillar.localScale = scale;
        }

        private static void CreateRim(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var rim = parent.Find(name);
            if (rim == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
                rim = go.transform;
            }
            rim.localPosition = pos;
            rim.localScale = scale;
        }
    }
}
