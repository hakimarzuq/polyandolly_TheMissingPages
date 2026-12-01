using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Chapter3.Factory;
using Chapter3.NetFolding;
using Chapter3.Painting;
using Chapter3.HouseAssembly;
using Chapter3.Conveyor;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Editor Utility untuk mengaplikasikan revamp permanen pada SC_Chapter3.unity:
    /// 1. Memasang Intro Cutscene (Entrance Delivery Truck, Pintu Roll-Up Masuk, Kamera Intro, dan Chapter3IntroSequence).
    /// 2. Mengubah Jaring Kubus menjadi Balok / Rectangular Cuboid (2.0 x 2.0 x 3.6) beserta penyesuaian engsel +Y.
    /// 3. Menyesuaikan alas Prisma Segitiga agar cocok presisi dengan penampang atas balok (2.0 x 3.6).
    /// 4. Memastikan InteractableUI terpasang pada kedua jaring di atas meja.
    /// 5. Menghubungkan TextMeshPro pada FactoryTimer_Display ke FactoryActivationManager.
    /// </summary>
    public static class Chapter3SceneRefurbisher
    {
        private const string Chapter3ScenePath = "Assets/Scenes/SC_Chapter3.unity";

        [MenuItem("Tools/Poly & Olly/Apply Chapter 3 Intro & Beam Refurbish")]
        public static void RefurbishChapter3Scene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != Chapter3ScenePath)
            {
                scene = EditorSceneManager.OpenScene(Chapter3ScenePath, OpenSceneMode.Single);
            }

            Debug.Log("<color=cyan>[Chapter3Refurbisher]</color> Memulai proses refurbish Chapter 3 Scene...");

            // 1. Setup Intro Sequence & Entrance Delivery Truck
            SetupEntranceIntroSequence();

            // 2. Transform Cube Net to Beam / Rectangular Cuboid
            TransformCubeNetToBeamCuboid();

            // 3. Setup InteractableUI on Nets & Wire Minigame
            SetupMinigameAndInteractableUI();

            // 4. Ensure Factory Timer & Buttons
            SetupFactoryTimerAndButtons();

            // 5. Mount Nets on Crane Spreader Head
            SetupNetsOnCraneSpreader();

            // 6. Setup House Structure Sockets and Enlarge Blast Gate Door
            SetupHouseStructureAndBlastGate();

            // 7. Setup Conveyor Solid Walking Deck, Roller Colliders, Pusher Colliders, and 105 Closed-Loop Slats
            SetupConveyorAndPusherColliders();

            // 8. Standardize & Refurbish Geometric Shape Pressure Buttons (No Floating UI)
            SetupShapePressureButtons();

            // 9. Setup Capsule Pods with InteractableUI and Functional Rotating Barrier Gates
            SetupCapsuleRideAndBarrierGates();

            // 10. Replace Primitive Dipping Crane with High-Fidelity Industrial Overhead Crane (Identical to Area 1)
            SetupPaintingDippingCrane();

            // Simpan perubahan scene
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("<color=green>[Chapter3Refurbisher]</color> SUKSES! Scene Chapter 3 telah diperbarui permanen.");
        }

        private static void SetupEntranceIntroSequence()
        {
            GameObject factoryEntrance = GameObject.Find("Factory_Entrance_Room");
            if (factoryEntrance == null)
            {
                GameObject root = GameObject.Find("Chapter3_GeometryFactory");
                factoryEntrance = new GameObject("Factory_Entrance_Room");
                if (root != null) factoryEntrance.transform.SetParent(root.transform, false);
            }

            // 0. Enlarge Factory Floor & Create Outside Driveway
            GameObject floorGo = GameObject.Find("Floor");
            if (floorGo == null && factoryEntrance != null)
            {
                Transform fl = factoryEntrance.transform.Find("Floor");
                if (fl != null) floorGo = fl.gameObject;
            }
            if (floorGo != null)
            {
                floorGo.transform.localPosition = new Vector3(0f, -0.25f, 2.0f);
                floorGo.transform.localScale = new Vector3(36f, 0.5f, 48f); // Spans Z = -22.0 to +26.0 (Area tantangan Z=0 berada 22m di dalam pabrik)
            }

            GameObject drivewayGo = GameObject.Find("Outside_Driveway_Floor");
            if (drivewayGo == null)
            {
                drivewayGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                drivewayGo.name = "Outside_Driveway_Floor";
                drivewayGo.transform.SetParent(factoryEntrance.transform, false);
            }
            drivewayGo.transform.localPosition = new Vector3(0f, -0.25f, -34f);
            drivewayGo.transform.localScale = new Vector3(36f, 0.5f, 24f); // Spans Z = -46.0 to -22.0

            if (floorGo != null && drivewayGo != null)
            {
                var flRenderer = floorGo.GetComponent<Renderer>();
                var dwRenderer = drivewayGo.GetComponent<Renderer>();
                if (flRenderer != null && dwRenderer != null)
                {
                    dwRenderer.sharedMaterial = flRenderer.sharedMaterial;
                }
            }

            // 1. Pintu Garasi Masuk (Rolling_Garage_Door_Entrance) di Z = -22m (Jauh dari area challenge Z=0)
            GameObject entranceDoorGo = GameObject.Find("Rolling_Garage_Door_Entrance");
            RollingGarageDoor rollingDoor = null;
            if (entranceDoorGo == null)
            {
                entranceDoorGo = new GameObject("Rolling_Garage_Door_Entrance");
                entranceDoorGo.transform.SetParent(factoryEntrance.transform, false);

                // Buat struktur frame pintu
                GameObject frameL = GameObject.CreatePrimitive(PrimitiveType.Cube);
                frameL.name = "Frame_Post_Left";
                frameL.transform.SetParent(entranceDoorGo.transform, false);
                frameL.transform.localPosition = new Vector3(-3.5f, 3.25f, 0f);
                frameL.transform.localScale = new Vector3(0.5f, 6.5f, 0.5f);

                GameObject frameR = GameObject.CreatePrimitive(PrimitiveType.Cube);
                frameR.name = "Frame_Post_Right";
                frameR.transform.SetParent(entranceDoorGo.transform, false);
                frameR.transform.localPosition = new Vector3(3.5f, 3.25f, 0f);
                frameR.transform.localScale = new Vector3(0.5f, 6.5f, 0.5f);

                GameObject slats = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slats.name = "DoorSlats";
                slats.transform.SetParent(entranceDoorGo.transform, false);
                slats.transform.localPosition = new Vector3(0f, 2.75f, 0f);
                slats.transform.localScale = new Vector3(6.5f, 5.5f, 0.15f);

                rollingDoor = entranceDoorGo.AddComponent<RollingGarageDoor>();
            }
            else
            {
                rollingDoor = entranceDoorGo.GetComponent<RollingGarageDoor>();
            }

            // Hapus silinder drum penggulung lama jika ada (agar tidak berputar/roll)
            Transform oldDrum = entranceDoorGo.transform.Find("TopDrumRoller");
            if (oldDrum != null) Object.DestroyImmediate(oldDrum.gameObject);

            // Kotak housing atas pintu (Header Shutter Box) statis
            Transform headerBox = entranceDoorGo.transform.Find("Header_Shutter_Box");
            if (headerBox == null)
            {
                GameObject hb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hb.name = "Header_Shutter_Box";
                hb.transform.SetParent(entranceDoorGo.transform, false);
                headerBox = hb.transform;
            }
            headerBox.localPosition = new Vector3(0f, 6.25f, 0f);
            headerBox.localScale = new Vector3(7.5f, 0.6f, 0.6f);

            Transform doorSlats = entranceDoorGo.transform.Find("DoorSlats");
            if (doorSlats != null) SetField(rollingDoor, "doorSlats", doorSlats);
            SetField(rollingDoor, "topDrumRoller", (Transform)null);
            SetField(rollingDoor, "rotateDrumRoller", false);
            SetField(rollingDoor, "autoOpenOnPaintingCompleted", false);
            SetField(rollingDoor, "rollUpHeight", 6.0f);
            SetField(rollingDoor, "rollSpeed", 2.8f);

            // Pastikan posisi gerbang selalu presisi di Z = -22m
            entranceDoorGo.transform.localPosition = new Vector3(0f, 0f, -22f);

            // Pasang dinding fasad depan & dinding samping pabrik
            EnsureEntranceFacadeAndWalls(factoryEntrance);

            // 2. Entrance Delivery Truck
            GameObject truckGo = GameObject.Find("Entrance_Delivery_Truck");
            if (truckGo == null)
            {
                // Duplikasi dari exit truck jika ada, atau buat baru
                GameObject exitTruck = GameObject.Find("Delivery_Truck");
                if (exitTruck != null)
                {
                    truckGo = Object.Instantiate(exitTruck, factoryEntrance.transform);
                    truckGo.name = "Entrance_Delivery_Truck";
                }
                else
                {
                    truckGo = new GameObject("Entrance_Delivery_Truck");
                    truckGo.transform.SetParent(factoryEntrance.transform, false);

                    GameObject chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    chassis.name = "Chassis_Base";
                    chassis.transform.SetParent(truckGo.transform, false);
                    chassis.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                    chassis.transform.localScale = new Vector3(3.2f, 0.35f, 8.8f);

                    GameObject cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cabin.name = "Truck_Cabin";
                    cabin.transform.SetParent(truckGo.transform, false);
                    cabin.transform.localPosition = new Vector3(0f, 1.8f, 2.6f);
                    cabin.transform.localScale = new Vector3(3.1f, 2.2f, 2.4f);

                    GameObject bed = new GameObject("Truck_Cargo_Bed");
                    bed.transform.SetParent(truckGo.transform, false);
                    bed.transform.localPosition = new Vector3(0f, 1.0f, -1.5f);

                    GameObject doorL = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    doorL.name = "CargoDoor_L";
                    doorL.transform.SetParent(truckGo.transform, false);
                    doorL.transform.localPosition = new Vector3(-1.4f, 1.6f, -4.4f);
                    doorL.transform.localScale = new Vector3(1.4f, 1.8f, 0.1f);

                    GameObject doorR = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    doorR.name = "CargoDoor_R";
                    doorR.transform.SetParent(truckGo.transform, false);
                    doorR.transform.localPosition = new Vector3(1.4f, 1.6f, -4.4f);
                    doorR.transform.localScale = new Vector3(1.4f, 1.8f, 0.1f);
                }
            }

            // Truk menghadap keluar (rotasi 180 Y), sehingga saat bergerak dari Z = -40 ke Z = -14, truk bergerak MUNDUR (reverse) masuk ke pabrik!
            // Bagian belakang (pintu kargo) menghadap langsung ke arah lantai pabrik & area tantangan (+Z)!
            truckGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            truckGo.transform.localPosition = new Vector3(0f, 0f, -40f); // Posisi awal di luar gerbang

            // Lengkapi Truk dengan Dinding Boks Kargo (Enclosed Box Truck) & Tailgate Ramp
            EnsureTruckBoxContainer(truckGo);

            // Setup Pintu Belakang Berengsel yang Membuka Keluar (Left & Right Swing Doors)
            Transform hingeL = EnsureCargoDoorHinge(truckGo, "Hinge_CargoDoor_L", new Vector3(-1.55f, 2.05f, -4.20f), true);
            Transform hingeR = EnsureCargoDoorHinge(truckGo, "Hinge_CargoDoor_R", new Vector3(1.55f, 2.05f, -4.20f), false);

            // 3. Titik Keluar Pemain (CargoExitPoint P1 & P2)
            Transform exitP1 = factoryEntrance.transform.Find("CargoExitPoint_P1");
            if (exitP1 == null)
            {
                GameObject p1Go = new GameObject("CargoExitPoint_P1");
                p1Go.transform.SetParent(factoryEntrance.transform, false);
                p1Go.transform.localPosition = new Vector3(-1.0f, 0.05f, -7.2f);
                exitP1 = p1Go.transform;
            }
            else
            {
                exitP1.localPosition = new Vector3(-1.0f, 0.05f, -7.2f);
            }

            Transform exitP2 = factoryEntrance.transform.Find("CargoExitPoint_P2");
            if (exitP2 == null)
            {
                GameObject p2Go = new GameObject("CargoExitPoint_P2");
                p2Go.transform.SetParent(factoryEntrance.transform, false);
                p2Go.transform.localPosition = new Vector3(1.0f, 0.05f, -7.2f);
                exitP2 = p2Go.transform;
            }
            else
            {
                exitP2.localPosition = new Vector3(1.0f, 0.05f, -7.2f);
            }

            // 4. Intro Cutscene Camera (Menyorot truk yang mundur dari arah dalam pabrik)
            GameObject cutsceneCamGo = null;
            Camera cutsceneCam = null;
            var allCamsInScene = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in allCamsInScene)
            {
                if (c.name == "Intro_Cutscene_Camera")
                {
                    cutsceneCamGo = c.gameObject;
                    cutsceneCam = c;
                    break;
                }
            }

            if (cutsceneCamGo == null)
            {
                cutsceneCamGo = new GameObject("Intro_Cutscene_Camera");
                cutsceneCamGo.transform.SetParent(factoryEntrance.transform, false);
                cutsceneCam = cutsceneCamGo.AddComponent<Camera>();
                cutsceneCam.fieldOfView = 60f;
            }
            cutsceneCamGo.transform.localPosition = new Vector3(-6.0f, 3.5f, -8.0f);
            cutsceneCamGo.transform.localRotation = Quaternion.Euler(14f, 142f, 0f);
            cutsceneCam.depth = 10f;
            cutsceneCam.rect = new Rect(0f, 0f, 1f, 1f);

            if (cutsceneCamGo.GetComponent<AudioListener>() == null)
            {
                cutsceneCamGo.AddComponent<AudioListener>();
            }

            var urpCamData = cutsceneCamGo.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (urpCamData == null)
            {
                urpCamData = cutsceneCamGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            }
            urpCamData.renderType = UnityEngine.Rendering.Universal.CameraRenderType.Base;

            // 5. Chapter3IntroSequence Manager
            GameObject introMgrGo = null;
            var allTransInScene = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in allTransInScene)
            {
                if (t.name == "Chapter3_Intro_Manager")
                {
                    introMgrGo = t.gameObject;
                    break;
                }
            }

            if (introMgrGo == null)
            {
                introMgrGo = new GameObject("Chapter3_Intro_Manager");
                introMgrGo.transform.SetParent(factoryEntrance.transform, false);
            }

            var introSeq = introMgrGo.GetComponent<Chapter3IntroSequence>();
            if (introSeq == null) introSeq = introMgrGo.AddComponent<Chapter3IntroSequence>();

            // Assign field inspector via reflection
            SetField(introSeq, "truckRoot", truckGo.transform);
            SetField(introSeq, "truckOutsidePos", new Vector3(0f, 0f, -40f));
            SetField(introSeq, "truckParkPos", new Vector3(0f, 0f, -14f));
            SetField(introSeq, "reverseSpeed", 5.5f);
            SetField(introSeq, "entranceDoor", rollingDoor);
            SetField(introSeq, "cargoExitPointP1", exitP1);
            SetField(introSeq, "cargoExitPointP2", exitP2);
            SetField(introSeq, "cutsceneCamera", cutsceneCam);
            SetField(introSeq, "rearCargoDoorLeft", hingeL);
            SetField(introSeq, "rearCargoDoorRight", hingeR);

            // Wire Split Screen Player Cameras & UI
            GameObject polyCamGo = null;
            GameObject ollyCamGo = null;
            foreach (var c in allCamsInScene)
            {
                if (c.name == "Poly Camera") polyCamGo = c.gameObject;
                else if (c.name == "Olly Camera") ollyCamGo = c.gameObject;
            }

            GameObject splitScreenUIGo = null;
            var allCanvasesInScene = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var cv in allCanvasesInScene)
            {
                if (cv.name == "SplitScreenUI")
                {
                    splitScreenUIGo = cv.gameObject;
                    break;
                }
            }

            if (polyCamGo != null) SetField(introSeq, "polyCamera", polyCamGo.GetComponent<Camera>());
            if (ollyCamGo != null) SetField(introSeq, "ollyCamera", ollyCamGo.GetComponent<Camera>());
            if (splitScreenUIGo != null) SetField(introSeq, "splitScreenUI", splitScreenUIGo);

            // State awal scene: Kamera Cutscene aktif penuh (single screen), player cameras & SplitScreen UI nonaktif
            cutsceneCamGo.SetActive(true);
            if (polyCamGo != null) polyCamGo.SetActive(false);
            if (ollyCamGo != null) ollyCamGo.SetActive(false);
            if (splitScreenUIGo != null) splitScreenUIGo.SetActive(false);

            // Setup Reverse Lights
            Transform lightL = truckGo.transform.Find("ReverseLight_L");
            if (lightL == null)
            {
                GameObject lGo = new GameObject("ReverseLight_L");
                lGo.transform.SetParent(truckGo.transform, false);
                Light lt = lGo.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = Color.white;
                lt.range = 5f;
                lt.intensity = 2f;
                lightL = lGo.transform;
            }
            lightL.localPosition = new Vector3(-1.4f, 0.8f, -4.3f);

            Transform lightR = truckGo.transform.Find("ReverseLight_R");
            if (lightR == null)
            {
                GameObject rGo = new GameObject("ReverseLight_R");
                rGo.transform.SetParent(truckGo.transform, false);
                Light lt = rGo.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = Color.white;
                lt.range = 5f;
                lt.intensity = 2f;
                lightR = rGo.transform;
            }
            lightR.localPosition = new Vector3(1.4f, 0.8f, -4.3f);

            Light[] lights = new Light[] { lightL.GetComponent<Light>(), lightR.GetComponent<Light>() };
            SetField(introSeq, "reverseLights", lights);

            Transform bedAnchor = truckGo.transform.Find("Truck_Cargo_Bed") ?? truckGo.transform.Find("CargoBed");
            if (bedAnchor != null) SetField(introSeq, "cargoBedAnchor", bedAnchor);

            Debug.Log("<color=green>[Chapter3Refurbisher]</color> Intro Cutscene & Delivery Truck berhasil disetup.");
        }

        private static void EnsureTruckBoxContainer(GameObject truckGo)
        {
            CreateOrUpdateBoxPart(truckGo, "Cargo_Wall_L", new Vector3(-1.55f, 2.05f, -1.3f), new Vector3(0.12f, 2.3f, 5.8f));
            CreateOrUpdateBoxPart(truckGo, "Cargo_Wall_R", new Vector3(1.55f, 2.05f, -1.3f), new Vector3(0.12f, 2.3f, 5.8f));
            CreateOrUpdateBoxPart(truckGo, "Cargo_Wall_Front", new Vector3(0f, 2.05f, 1.6f), new Vector3(3.0f, 2.3f, 0.12f));
            CreateOrUpdateBoxPart(truckGo, "Cargo_Roof", new Vector3(0f, 3.2f, -1.3f), new Vector3(3.22f, 0.12f, 5.8f));

            // Hapus ramp di belakang truk sesuai permintaan user
            Transform ramp = truckGo.transform.Find("Tailgate_Ramp");
            if (ramp != null)
            {
                Object.DestroyImmediate(ramp.gameObject);
            }
        }

        private static void EnsureEntranceFacadeAndWalls(GameObject factoryEntrance)
        {
            Material wallMat = null;
            GameObject floorGo = GameObject.Find("Floor");
            if (floorGo != null)
            {
                var rend = floorGo.GetComponent<Renderer>();
                if (rend != null) wallMat = rend.sharedMaterial;
            }

            // Dinding depan pabrik (mengapit pintu garasi di Z = -22m)
            CreateOrUpdateWall(factoryEntrance, "Entrance_Wall_Left", new Vector3(-10.75f, 3.25f, -22f), new Vector3(14.5f, 6.5f, 0.5f), wallMat);
            CreateOrUpdateWall(factoryEntrance, "Entrance_Wall_Right", new Vector3(10.75f, 3.25f, -22f), new Vector3(14.5f, 6.5f, 0.5f), wallMat);
            CreateOrUpdateWall(factoryEntrance, "Entrance_Wall_Header", new Vector3(0f, 6.5f, -22f), new Vector3(7.0f, 1.0f, 0.5f), wallMat);

            // Dinding pembatas samping dalam pabrik (X = -18m & +18m, dari Z = -22m ke +26m)
            CreateOrUpdateWall(factoryEntrance, "Factory_Wall_Left", new Vector3(-18f, 3.25f, 2.0f), new Vector3(0.5f, 6.5f, 48f), wallMat);
            CreateOrUpdateWall(factoryEntrance, "Factory_Wall_Right", new Vector3(18f, 3.25f, 2.0f), new Vector3(0.5f, 6.5f, 48f), wallMat);

            // Dinding pembatas jalan luar pabrik (driveway boundaries dari Z = -46m ke -22m)
            CreateOrUpdateWall(factoryEntrance, "Outside_Wall_Left", new Vector3(-18f, 2.0f, -34f), new Vector3(0.5f, 4.0f, 24f), wallMat);
            CreateOrUpdateWall(factoryEntrance, "Outside_Wall_Right", new Vector3(18f, 2.0f, -34f), new Vector3(0.5f, 4.0f, 24f), wallMat);
            CreateOrUpdateWall(factoryEntrance, "Outside_Wall_Back", new Vector3(0f, 2.0f, -46f), new Vector3(36f, 4.0f, 0.5f), wallMat);
        }

        private static void CreateOrUpdateWall(GameObject parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            Transform t = parent.transform.Find(name);
            if (t == null)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent.transform, false);
                t = go.transform;
            }
            t.localPosition = localPos;
            t.localScale = localScale;
            t.localRotation = Quaternion.identity;

            if (mat != null)
            {
                var rend = t.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = mat;
            }
        }

        private static void CreateOrUpdateBoxPart(GameObject parent, string name, Vector3 localPos, Vector3 localScale)
        {
            Transform t = parent.transform.Find(name);
            if (t == null)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent.transform, false);
                t = go.transform;
            }
            t.localPosition = localPos;
            t.localScale = localScale;
            t.localRotation = Quaternion.identity;

            Transform bed = parent.transform.Find("Truck_Cargo_Bed") ?? parent.transform.Find("Truck_Chassis_Frame");
            if (bed != null)
            {
                var bedRend = bed.GetComponent<Renderer>();
                var tRend = t.GetComponent<Renderer>();
                if (bedRend != null && tRend != null) tRend.sharedMaterial = bedRend.sharedMaterial;
            }
        }

        private static Transform EnsureCargoDoorHinge(GameObject truckGo, string hingeName, Vector3 hingeLocalPos, bool isLeft)
        {
            // Hapus pintu kubus lama yang tidak berengsel jika ada
            string legacyName = isLeft ? "CargoDoor_L" : "CargoDoor_R";
            Transform legacy = truckGo.transform.Find(legacyName);
            if (legacy != null && legacy.parent == truckGo.transform && legacy.childCount == 0 && legacy.name == legacyName && legacy.name != hingeName)
            {
                Object.DestroyImmediate(legacy.gameObject);
            }

            Transform hinge = truckGo.transform.Find(hingeName);
            if (hinge == null)
            {
                GameObject hGo = new GameObject(hingeName);
                hGo.transform.SetParent(truckGo.transform, false);
                hinge = hGo.transform;
            }
            hinge.localPosition = hingeLocalPos;
            hinge.localRotation = Quaternion.identity;

            string panelName = isLeft ? "Panel_Door_L" : "Panel_Door_R";
            Transform panel = hinge.Find(panelName);
            if (panel == null)
            {
                GameObject pGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pGo.name = panelName;
                pGo.transform.SetParent(hinge, false);
                panel = pGo.transform;
            }
            // Panel mengembang ke arah tengah dari engsel
            panel.localPosition = new Vector3(isLeft ? 0.75f : -0.75f, 0f, 0f);
            panel.localScale = new Vector3(1.5f, 2.3f, 0.08f);
            panel.localRotation = Quaternion.identity;

            Transform bed = truckGo.transform.Find("Truck_Cargo_Bed") ?? truckGo.transform.Find("Truck_Chassis_Frame");
            if (bed != null)
            {
                var bedRend = bed.GetComponent<Renderer>();
                var pRend = panel.GetComponent<Renderer>();
                if (bedRend != null && pRend != null) pRend.sharedMaterial = bedRend.sharedMaterial;
            }

            return hinge;
        }

        private static Material EnsurePersistentMaterial(string path, Color color, float metallic = 0.25f, float smoothness = 0.55f)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Chapter3"))
            {
                AssetDatabase.CreateFolder("Assets/Materials", "Chapter3");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void TransformCubeNetToBeamCuboid()
        {
            GameObject netsContainer = GameObject.Find("Nets_Container");
            GameObject netObj = GameObject.Find("Cube_Net_Object") ?? GameObject.Find("Cuboid_Net_Object");
            if (netObj == null)
            {
                Debug.LogWarning("[Chapter3Refurbisher] Cube_Net_Object tidak ditemukan di hierarki scene!");
                return;
            }

            netObj.name = "Cuboid_Net_Object";
            if (netsContainer != null)
            {
                netObj.transform.SetParent(netsContainer.transform, false);
                netObj.transform.localPosition = new Vector3(-2.8f, 0f, 0f);
                netObj.transform.localRotation = Quaternion.identity;
            }

            Material beamMat = EnsurePersistentMaterial("Assets/Materials/Chapter3/Mat_Cuboid_Beam.mat", new Color(0.85f, 0.55f, 0.20f, 1f));
            Material roofMat = EnsurePersistentMaterial("Assets/Materials/Chapter3/Mat_Prism_Roof.mat", new Color(0.75f, 0.22f, 0.18f, 1f));

            // 1. Base Panel: Lebar (X) = 2.0, Panjang (Z) = 3.6, Tebal (Y) = 0.05
            Transform baseTransform = netObj.transform.Find("Base_Panel") 
                ?? netObj.transform.Find("Base") 
                ?? netObj.transform.Find("BasePanel");
            if (baseTransform != null)
            {
                baseTransform.localPosition = new Vector3(0f, 0.025f, 0f);
                baseTransform.localScale = new Vector3(2.0f, 0.05f, 3.6f);
                var r = baseTransform.GetComponent<Renderer>();
                if (r != null && beamMat != null) r.sharedMaterial = beamMat;
            }

            // 2. Dinding Kiri (Hinge_Left): Engsel di X = -1.0, Z = 0
            Transform hingeLeft = netObj.transform.Find("Hinge_Left");
            if (hingeLeft != null)
            {
                hingeLeft.localPosition = new Vector3(-1.0f, 0.05f, 0f);
                hingeLeft.localRotation = Quaternion.identity;

                Transform panelLeft = hingeLeft.Find("Panel_Left") ?? hingeLeft.GetChild(0);
                if (panelLeft != null)
                {
                    // Panel terbentang ke arah -X dari engsel sebesar 2.0
                    panelLeft.localPosition = new Vector3(-1.0f, 0f, 0f);
                    panelLeft.localScale = new Vector3(2.0f, 0.05f, 3.6f);
                    var r = panelLeft.GetComponent<Renderer>();
                    if (r != null && beamMat != null) r.sharedMaterial = beamMat;
                }
            }

            // 3. Dinding Kanan (Hinge_Right): Engsel di X = 1.0, Z = 0
            Transform hingeRight = netObj.transform.Find("Hinge_Right");
            if (hingeRight != null)
            {
                hingeRight.localPosition = new Vector3(1.0f, 0.05f, 0f);
                hingeRight.localRotation = Quaternion.identity;

                Transform panelRight = hingeRight.Find("Panel_Right") ?? hingeRight.GetChild(0);
                if (panelRight != null)
                {
                    // Panel terbentang ke arah +X dari engsel sebesar 2.0
                    panelRight.localPosition = new Vector3(1.0f, 0f, 0f);
                    panelRight.localScale = new Vector3(2.0f, 0.05f, 3.6f);
                    var r = panelRight.GetComponent<Renderer>();
                    if (r != null && beamMat != null) r.sharedMaterial = beamMat;
                }
            }

            // 4. Dinding Depan (Hinge_Front): Engsel di X = 0, Z = 1.8
            Transform hingeFront = netObj.transform.Find("Hinge_Front");
            if (hingeFront != null)
            {
                hingeFront.localPosition = new Vector3(0f, 0.05f, 1.8f);
                hingeFront.localRotation = Quaternion.identity;

                Transform panelFront = hingeFront.Find("Panel_Front");
                if (panelFront == null && hingeFront.childCount > 0) panelFront = hingeFront.GetChild(0);

                if (panelFront != null)
                {
                    // Panel terbentang ke arah +Z dari engsel sebesar 2.0
                    panelFront.localPosition = new Vector3(0f, 0f, 1.0f);
                    panelFront.localScale = new Vector3(2.0f, 0.05f, 2.0f);
                    var r = panelFront.GetComponent<Renderer>();
                    if (r != null && beamMat != null) r.sharedMaterial = beamMat;
                }

                // Tutup Atas (Hinge_TopLid) menempel pada ujung dinding depan (Z = 2.0 relatif ke engsel depan)
                Transform hingeTopLid = hingeFront.Find("Hinge_TopLid");
                if (hingeTopLid != null)
                {
                    hingeTopLid.localPosition = new Vector3(0f, 0f, 2.0f);
                    hingeTopLid.localRotation = Quaternion.identity;

                    Transform panelTop = hingeTopLid.Find("Panel_Top") ?? hingeTopLid.GetChild(0);
                    if (panelTop != null)
                    {
                        // Tutup atas berukuran 2.0 x 3.6
                        panelTop.localPosition = new Vector3(0f, 0f, 1.8f);
                        panelTop.localScale = new Vector3(2.0f, 0.05f, 3.6f);
                        var r = panelTop.GetComponent<Renderer>();
                        if (r != null && beamMat != null) r.sharedMaterial = beamMat;
                    }
                }
            }

            // 5. Dinding Belakang (Hinge_Back): Engsel di X = 0, Z = -1.8
            Transform hingeBack = netObj.transform.Find("Hinge_Back");
            if (hingeBack != null)
            {
                hingeBack.localPosition = new Vector3(0f, 0.05f, -1.8f);
                hingeBack.localRotation = Quaternion.identity;

                Transform panelBack = hingeBack.Find("Panel_Back") ?? hingeBack.GetChild(0);
                if (panelBack != null)
                {
                    // Panel terbentang ke arah -Z dari engsel sebesar 2.0
                    panelBack.localPosition = new Vector3(0f, 0f, -1.0f);
                    panelBack.localScale = new Vector3(2.0f, 0.05f, 2.0f);
                    var r = panelBack.GetComponent<Renderer>();
                    if (r != null && beamMat != null) r.sharedMaterial = beamMat;
                }
            }

            // 6. Update GeometricNet component
            var geoNet = netObj.GetComponent<GeometricNet>();
            if (geoNet != null)
            {
                SetField(geoNet, "shapeType", NetShapeType.Cuboid);
                SetField(geoNet, "shapeDimensions", new Vector3(2.0f, 2.0f, 3.6f));
                SetField(geoNet, "invertLeftHinge", false);
                SetField(geoNet, "invertRightHinge", false);
                SetField(geoNet, "foldProgress", 0f);
                geoNet.ApplyFoldAngle(0f);
            }

            // 7. Update Prism Net (Atap Prisma) agar penampang alasnya 2.0 x 3.6
            GameObject prismNetObj = GameObject.Find("Prism_Net_Object");
            if (prismNetObj != null)
            {
                if (netsContainer != null)
                {
                    prismNetObj.transform.SetParent(netsContainer.transform, false);
                    prismNetObj.transform.localPosition = new Vector3(2.8f, 0f, 0f);
                    prismNetObj.transform.localRotation = Quaternion.identity;
                }

                var pGeo = prismNetObj.GetComponent<GeometricNet>();
                if (pGeo != null)
                {
                    SetField(pGeo, "shapeType", NetShapeType.TriangularPrism);
                    SetField(pGeo, "shapeDimensions", new Vector3(2.0f, 1.25f, 3.6f));
                    SetField(pGeo, "basePanelDimensions", new Vector3(2.0f, 0.05f, 3.6f));
                    SetField(pGeo, "fullPrismSlopeFoldAngle", 128.66f);
                    SetField(pGeo, "fullWallFoldAngle", 90.0f);
                    SetField(pGeo, "invertLeftHinge", false);
                    SetField(pGeo, "invertRightHinge", false);
                    SetField(pGeo, "invertFrontHinge", false);
                    SetField(pGeo, "invertBackHinge", false);
                    SetField(pGeo, "foldProgress", 0f);
                }

                Transform prismBase = prismNetObj.transform.Find("Base_Panel") ?? prismNetObj.transform.Find("Base") ?? prismNetObj.transform.Find("BasePanel");
                if (prismBase != null)
                {
                    prismBase.localPosition = new Vector3(0f, 0.03f, 0f);
                    prismBase.localScale = new Vector3(2.0f, 0.05f, 3.6f);
                    var r = prismBase.GetComponent<Renderer>();
                    if (r != null && roofMat != null) r.sharedMaterial = roofMat;
                }

                // Left Slope: hinge at X = -1.0, panel extends outward -X by 1.60m, pin at X = -1.0
                Transform prismSlopeL = prismNetObj.transform.Find("Hinge_Slope_Left");
                if (prismSlopeL != null)
                {
                    prismSlopeL.localPosition = new Vector3(-1.0f, 0.05f, 0f);
                    Transform panel = prismSlopeL.Find("Panel_Slope_Left") ?? prismSlopeL.GetChild(0);
                    if (panel != null)
                    {
                        panel.localPosition = new Vector3(-0.80f, 0f, 0f);
                        panel.localScale = new Vector3(1.60f, 0.05f, 3.6f);
                        var r = panel.GetComponent<Renderer>();
                        if (r != null && roofMat != null) r.sharedMaterial = roofMat;
                    }
                }
                Transform pinSlopeL = prismNetObj.transform.Find("Pin_Slope_Left");
                if (pinSlopeL != null)
                {
                    pinSlopeL.localPosition = new Vector3(-1.0f, 0.05f, 0f);
                    pinSlopeL.localScale = new Vector3(0.04f, 1.80f, 0.04f);
                }

                // Right Slope: hinge at X = +1.0, panel extends outward +X by 1.60m, pin at X = +1.0
                Transform prismSlopeR = prismNetObj.transform.Find("Hinge_Slope_Right");
                if (prismSlopeR != null)
                {
                    prismSlopeR.localPosition = new Vector3(1.0f, 0.05f, 0f);
                    Transform panel = prismSlopeR.Find("Panel_Slope_Right") ?? prismSlopeR.GetChild(0);
                    if (panel != null)
                    {
                        panel.localPosition = new Vector3(0.80f, 0f, 0f);
                        panel.localScale = new Vector3(1.60f, 0.05f, 3.6f);
                        var r = panel.GetComponent<Renderer>();
                        if (r != null && roofMat != null) r.sharedMaterial = roofMat;
                    }
                }
                Transform pinSlopeR = prismNetObj.transform.Find("Pin_Slope_Right");
                if (pinSlopeR != null)
                {
                    pinSlopeR.localPosition = new Vector3(1.0f, 0.05f, 0f);
                    pinSlopeR.localScale = new Vector3(0.04f, 1.80f, 0.04f);
                }

                // Front Triangle: hinge at Z = +1.80, panel extends forward +Z by 1.25m, pin at Z = +1.80
                Transform prismTriFront = prismNetObj.transform.Find("Hinge_Triangle_Front");
                if (prismTriFront != null)
                {
                    prismTriFront.localPosition = new Vector3(0f, 0.05f, 1.80f);
                    Transform panel = prismTriFront.Find("Panel_Triangle_Front") ?? prismTriFront.GetChild(0);
                    if (panel != null)
                    {
                        panel.localPosition = new Vector3(0f, 0f, 0.625f);
                        panel.localScale = new Vector3(2.0f, 0.05f, 1.25f);
                        var r = panel.GetComponent<Renderer>();
                        if (r != null && roofMat != null) r.sharedMaterial = roofMat;
                    }
                }
                Transform pinTriFront = prismNetObj.transform.Find("Pin_Triangle_Front");
                if (pinTriFront != null)
                {
                    pinTriFront.localPosition = new Vector3(0f, 0.05f, 1.80f);
                    pinTriFront.localScale = new Vector3(0.04f, 1.00f, 0.04f);
                }

                // Back Triangle: hinge at Z = -1.80, panel extends backward -Z by 1.25m, pin at Z = -1.80
                Transform prismTriBack = prismNetObj.transform.Find("Hinge_Triangle_Back");
                if (prismTriBack != null)
                {
                    prismTriBack.localPosition = new Vector3(0f, 0.05f, -1.80f);
                    Transform panel = prismTriBack.Find("Panel_Triangle_Back") ?? prismTriBack.GetChild(0);
                    if (panel != null)
                    {
                        panel.localPosition = new Vector3(0f, 0f, -0.625f);
                        panel.localScale = new Vector3(2.0f, 0.05f, 1.25f);
                        var r = panel.GetComponent<Renderer>();
                        if (r != null && roofMat != null) r.sharedMaterial = roofMat;
                    }
                }
                Transform pinTriBack = prismNetObj.transform.Find("Pin_Triangle_Back");
                if (pinTriBack != null)
                {
                    pinTriBack.localPosition = new Vector3(0f, 0.05f, -1.80f);
                    pinTriBack.localScale = new Vector3(0.04f, 1.00f, 0.04f);
                }

                if (pGeo != null)
                {
                    pGeo.ApplyFoldAngle(0f);
                }
            }

            Debug.Log("<color=green>[Chapter3Refurbisher]</color> Jaring Balok (Beam 2.0 x 2.0 x 3.6) dan Atap Prisma berhasil dikalibrasi.");
        }

        private static void SetupMinigameAndInteractableUI()
        {
            GameObject cuboidNetGo = GameObject.Find("Cuboid_Net_Object") ?? GameObject.Find("Cube_Net_Object");
            GameObject prismNetGo = GameObject.Find("Prism_Net_Object");

            // Pastikan GameObject NetFolding_Minigame_Controller / NetFolding_Minigame_UI aktif dan terpasang
            GameObject minigameGo = GameObject.Find("NetFolding_Minigame_Controller") ?? GameObject.Find("NetFolding_Minigame_UI");
            if (minigameGo == null)
            {
                var allGos = Resources.FindObjectsOfTypeAll<GameObject>();
                for (int i = 0; i < allGos.Length; i++)
                {
                    if (allGos[i].name == "NetFolding_Minigame_Controller" || allGos[i].name == "NetFolding_Minigame_UI")
                    {
                        minigameGo = allGos[i];
                        break;
                    }
                }
            }

            if (minigameGo == null)
            {
                minigameGo = new GameObject("NetFolding_Minigame_Controller");
                GameObject factoryRoot = GameObject.Find("Chapter3_GeometryFactory");
                if (factoryRoot != null) minigameGo.transform.SetParent(factoryRoot.transform, false);
            }
            minigameGo.SetActive(true);

            var minigame = minigameGo.GetComponent<NetFoldingMinigame>();
            if (minigame == null)
            {
                minigame = minigameGo.AddComponent<NetFoldingMinigame>();
            }

            if (minigame != null)
            {
                minigame.gameObject.SetActive(true);

                if (cuboidNetGo != null)
                {
                    var cNet = cuboidNetGo.GetComponent<GeometricNet>();
                    minigame.CubeNet = cNet;
                    SetField(minigame, "cuboidNet", cNet);
                    SetField(minigame, "cubeNet", cNet);
                }

                if (prismNetGo != null)
                {
                    var pNet = prismNetGo.GetComponent<GeometricNet>();
                    SetField(minigame, "prismNet", pNet);
                }

                SetField(minigame, "autoActivateIfOnTable", true);
                SetField(minigame, "maxInteractionDistance", 4.5f);

                // Hubungkan target jaring dan radius pada masing-masing stasiun
                var cStationField = typeof(NetFoldingMinigame).GetField("cuboidStation", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (cStationField != null)
                {
                    var cStation = cStationField.GetValue(minigame) as NetFoldingMinigame.NetStation;
                    if (cStation != null && cuboidNetGo != null)
                    {
                        cStation.netTarget = cuboidNetGo.GetComponent<GeometricNet>();
                        cStation.interactionRadius = 4.5f;
                    }
                }

                var pStationField = typeof(NetFoldingMinigame).GetField("prismStation", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (pStationField != null)
                {
                    var pStation = pStationField.GetValue(minigame) as NetFoldingMinigame.NetStation;
                    if (pStation != null && prismNetGo != null)
                    {
                        pStation.netTarget = prismNetGo.GetComponent<GeometricNet>();
                        pStation.interactionRadius = 4.5f;
                    }
                }
            }

            if (cuboidNetGo != null)
            {
                var ui = InteractableUI.EnsureAttached(cuboidNetGo, ActionPromptType.Interact, "Lipat Jaring Balok", 4.5f);
                if (ui != null)
                {
                    ui.TargetPlayer = PromptTargetPlayer.Anyone;
                    ui.PromptOffset = new Vector3(0f, 1.4f, 0f);
                    ui.MaxDistance = 4.5f;
                }
            }

            if (prismNetGo != null)
            {
                var ui = InteractableUI.EnsureAttached(prismNetGo, ActionPromptType.Interact, "Lipat Jaring Atap", 4.5f);
                if (ui != null)
                {
                    ui.TargetPlayer = PromptTargetPlayer.Anyone;
                    ui.PromptOffset = new Vector3(0f, 1.4f, 0f);
                    ui.MaxDistance = 4.5f;
                }
            }

            Debug.Log("<color=green>[Chapter3Refurbisher]</color> InteractableUI & NetFoldingMinigame berhasil diintegrasikan.");
        }

        private static void SetupFactoryTimerAndButtons()
        {
            var activationManager = Object.FindAnyObjectByType<FactoryActivationManager>();
            GameObject timerObj = GameObject.Find("FactoryTimer_Display");

            if (timerObj != null && activationManager != null)
            {
                var legacy = timerObj.GetComponent<TextMesh>();
                var tmp = timerObj.GetComponent<TextMeshPro>();
                if (tmp == null)
                {
                    tmp = timerObj.AddComponent<TextMeshPro>();
                    tmp.fontSize = 4.5f;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.text = "05:00";
                    tmp.color = Color.yellow;
                }

                tmp.enabled = true;
                if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
                {
                    tmp.font = TMP_Settings.defaultFontAsset;
                }

                SetField(activationManager, "timerDisplay3D", tmp);
                if (legacy != null)
                {
                    SetField(activationManager, "legacyTimerDisplay", legacy);
                    SetField(activationManager, "_legacyTextMesh", legacy);
                }
            }

            var buttons = Object.FindObjectsByType<FactoryPressureButton>(FindObjectsInactive.Include);
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].AllowStepActivation = false;
            }

            Debug.Log("<color=green>[Chapter3Refurbisher]</color> FactoryTimer & PressureButtons berhasil disinkronkan.");
        }

        private static void SetupNetsOnCraneSpreader()
        {
            GameObject spreader = GameObject.Find("Crane_Spreader_Head");
            GameObject netsContainer = GameObject.Find("Nets_Container");
            if (spreader != null && netsContainer != null)
            {
                netsContainer.transform.SetParent(spreader.transform, false);

                // Ditempatkan persis di bawah Copper_Induction_Coil (bounds min Y)
                GameObject coilObj = GameObject.Find("Copper_Induction_Coil");
                if (coilObj != null)
                {
                    Renderer coilRenderer = coilObj.GetComponent<Renderer>();
                    if (coilRenderer != null)
                    {
                        float bottomY = coilRenderer.bounds.min.y;
                        netsContainer.transform.position = new Vector3(spreader.transform.position.x, bottomY - 0.05f, spreader.transform.position.z);
                    }
                    else
                    {
                        netsContainer.transform.localPosition = new Vector3(0f, -0.72f, 0f);
                    }
                }
                else
                {
                    netsContainer.transform.localPosition = new Vector3(0f, -0.72f, 0f);
                }

                netsContainer.transform.localRotation = Quaternion.identity;
                Debug.Log("<color=green>[Chapter3Refurbisher]</color> Nets_Container berhasil dipasang tepat di bawah Copper Induction Coil pada Crane_Spreader_Head.");
            }

            // Hubungkan field netsContainer pada FactoryCraneController
            var crane = Object.FindAnyObjectByType<FactoryCraneController>();
            if (crane != null && netsContainer != null)
            {
                SetField(crane, "netsContainer", netsContainer);
            }
        }

        private static void SetupHouseStructureAndBlastGate()
        {
            // 1. Posisikan House_Structure tepat di posisi Balok (Beam) di atas meja kerja
            GameObject houseObj = GameObject.Find("House_Structure");
            if (houseObj == null)
            {
                GameObject root = GameObject.Find("Chapter3_GeometryFactory");
                houseObj = new GameObject("House_Structure");
                if (root != null) houseObj.transform.SetParent(root.transform, false);
            }

            if (houseObj != null)
            {
                houseObj.transform.position = new Vector3(-2.80f, 0.90f, 10.00f);
                houseObj.transform.rotation = Quaternion.identity;

                // Hapus BoxCollider raksasa pada House_Structure agar deteksi mengandalkan 3 HouseSocket individual (seperti Chapter 1 BridgeSocket)
                var boxCol = houseObj.GetComponent<BoxCollider>();
                if (boxCol != null) Object.DestroyImmediate(boxCol);

                var socketMgr = houseObj.GetComponent<HouseSocketManager>();
                if (socketMgr == null) socketMgr = houseObj.AddComponent<HouseSocketManager>();

                // Setup soket pintu dan 2 jendela di dinding samping kanan balok (X = +1.03m) menghadap area tengah meja / pemain
                Transform doorSocket = houseObj.transform.Find("Socket_Door_Main");
                if (doorSocket == null)
                {
                    doorSocket = new GameObject("Socket_Door_Main").transform;
                    doorSocket.SetParent(houseObj.transform, false);
                }
                doorSocket.localPosition = new Vector3(1.03f, 0.65f, 0.00f);
                doorSocket.localRotation = Quaternion.Euler(0f, 90f, 0f);

                Transform win1Socket = houseObj.transform.Find("Socket_Window_Left");
                if (win1Socket == null)
                {
                    win1Socket = new GameObject("Socket_Window_Left").transform;
                    win1Socket.SetParent(houseObj.transform, false);
                }
                win1Socket.localPosition = new Vector3(1.03f, 1.25f, -0.90f);
                win1Socket.localRotation = Quaternion.Euler(0f, 90f, 0f);

                Transform win2Socket = houseObj.transform.Find("Socket_Window_Right");
                if (win2Socket == null)
                {
                    win2Socket = new GameObject("Socket_Window_Right").transform;
                    win2Socket.SetParent(houseObj.transform, false);
                }
                win2Socket.localPosition = new Vector3(1.03f, 1.25f, 0.90f);
                win2Socket.localRotation = Quaternion.Euler(0f, 90f, 0f);

                socketMgr.SetSockets(doorSocket, win1Socket, win2Socket);
                SetField(socketMgr, "socketDoor", doorSocket);
                SetField(socketMgr, "socketWindow1", win1Socket);
                SetField(socketMgr, "socketWindow2", win2Socket);

                // Pastikan komponen HouseSocket terpasang dan aktif di masing-masing soket
                var dsComp = doorSocket.GetComponent<HouseSocket>();
                if (dsComp == null) dsComp = doorSocket.gameObject.AddComponent<HouseSocket>();
                dsComp.enabled = true;
                dsComp.ExpectedPartType = HousePartType.Door;
                dsComp.EnsureVisualOutlineExists(true);

                var w1Comp = win1Socket.GetComponent<HouseSocket>();
                if (w1Comp == null) w1Comp = win1Socket.gameObject.AddComponent<HouseSocket>();
                w1Comp.enabled = true;
                w1Comp.ExpectedPartType = HousePartType.Window;
                w1Comp.EnsureVisualOutlineExists(true);

                var w2Comp = win2Socket.GetComponent<HouseSocket>();
                if (w2Comp == null) w2Comp = win2Socket.gameObject.AddComponent<HouseSocket>();
                w2Comp.enabled = true;
                w2Comp.ExpectedPartType = HousePartType.Window;
                w2Comp.EnsureVisualOutlineExists(true);

                // Sembunyikan soket di awal - soket baru akan muncul setelah atap prisma ditumpuk ke atas balok
                socketMgr.SetSocketsActive(false);
            }

            // Pastikan FactoryConveyorAndPusher tidak aktif sejak awal di scene agar tidak menarik House_Structure dari meja
            var conveyor = Object.FindAnyObjectByType<FactoryConveyorAndPusher>();
            if (conveyor != null)
            {
                SetField(conveyor, "isConveyorActive", false);
                EditorUtility.SetDirty(conveyor);
            }

            // 2. Perbesar Pintu Gerbang Conveyor (BlastGate_Door) agar sangat besar (14m x 7m x 0.8m)
            GameObject blastGate = GameObject.Find("BlastGate_Door");
            if (blastGate != null)
            {
                blastGate.transform.position = new Vector3(0f, 3.50f, 25.00f);
                blastGate.transform.localScale = new Vector3(14.0f, 7.0f, 0.8f);
            }

            // 3. Konfigurasi FactoryCraneController dengan target lengkap
            var crane = Object.FindAnyObjectByType<FactoryCraneController>();
            if (crane != null)
            {
                if (blastGate != null) SetField(crane, "blastGateDoor", blastGate.transform);
                if (houseObj != null) SetField(crane, "houseStructureObject", houseObj.transform);

                GameObject cuboidGo = GameObject.Find("Cuboid_Net_Object") ?? GameObject.Find("Cube_Net_Object");
                if (cuboidGo != null) SetField(crane, "cubeBaseObject", cuboidGo.transform);

                GameObject prismGo = GameObject.Find("Prism_Net_Object");
                if (prismGo != null) SetField(crane, "prismRoofObject", prismGo.transform);

                GameObject conveyorDrop = GameObject.Find("Conveyor_House_Drop_Point");
                if (conveyorDrop != null) SetField(crane, "conveyorDropPosition", conveyorDrop.transform);

                SetField(crane, "blastGateOpenHeight", 8.0f);
                SetField(crane, "spreaderStandbyY", 7.5f);
                SetField(crane, "liftClearanceY", 6.5f);
            }

            Debug.Log("<color=green>[Chapter3Refurbisher]</color> House_Structure, Sockets, dan Pintu Gerbang Conveyor Besar (14x7m) berhasil disiapkan.");
        }

        private static void SetupConveyorAndPusherColliders()
        {
            var conveyorRoot = GameObject.Find("Conveyor_Production_Line");
            if (conveyorRoot == null)
            {
                Debug.LogWarning("[Chapter3Refurbisher] Conveyor_Production_Line tidak ditemukan di scene!");
                return;
            }

            // 1. Solid Walkable Deck Collider (Lantai conveyor yang solid agar pemain bisa berjalan tanpa tenggelam)
            var deckObj = conveyorRoot.transform.Find("Conveyor_Walkable_Deck");
            if (deckObj == null)
            {
                var go = new GameObject("Conveyor_Walkable_Deck");
                go.transform.SetParent(conveyorRoot.transform, false);
                deckObj = go.transform;
            }
            deckObj.localPosition = new Vector3(0f, 0.05f, 0f);
            deckObj.localScale = Vector3.one;
            deckObj.localRotation = Quaternion.identity;

            var deckCol = deckObj.GetComponent<BoxCollider>();
            if (deckCol == null) deckCol = deckObj.gameObject.AddComponent<BoxCollider>();
            deckCol.center = Vector3.zero;
            deckCol.size = new Vector3(4.80f, 0.20f, 106.00f);
            deckCol.isTrigger = false;

            // 2. Hapus Conveyor_Drive_Drums agar tidak ada silinder yang menggelinding/berputar aneh di lantai depan pintu masuk
            var driveDrums = GameObject.Find("Conveyor_Drive_Drums");
            if (driveDrums != null)
            {
                if (Application.isPlaying) Object.Destroy(driveDrums);
                else Object.DestroyImmediate(driveDrums);
            }

            // Pindahkan papan Sign_2_ConveyorPusher ke dekat pintu masuk conveyor (Z = 30) agar tidak melayang di atas pendorong
            var sign2Obj = GameObject.Find("Sign_2_ConveyorPusher");
            if (sign2Obj != null)
            {
                sign2Obj.transform.position = new Vector3(3.80f, 3.20f, 30.00f);
                sign2Obj.transform.rotation = Quaternion.Euler(0f, -25f, 0f);
            }

            // 3. Pagar Pembatas Kiri & Kanan (Guard Rails) dengan Celah Terbuka 6 Meter di Area Pendorong (Z = -6 s/d 0)
            Material railMat = null;
            var oldRightRail = conveyorRoot.transform.Find("Hazard_GuardRail_Right");
            if (oldRightRail != null)
            {
                var mr = oldRightRail.GetComponent<MeshRenderer>();
                if (mr != null) railMat = mr.sharedMaterial;

                oldRightRail.name = "Hazard_GuardRail_Right_Front";
                oldRightRail.localPosition = new Vector3(2.60f, 0.25f, -29.50f);
                oldRightRail.localScale = new Vector3(0.35f, 0.70f, 47.00f);
            }

            var rearRightRail = conveyorRoot.transform.Find("Hazard_GuardRail_Right_Rear");
            if (rearRightRail == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Hazard_GuardRail_Right_Rear";
                go.transform.SetParent(conveyorRoot.transform, false);
                rearRightRail = go.transform;
            }
            rearRightRail.localPosition = new Vector3(2.60f, 0.25f, 26.50f);
            rearRightRail.localScale = new Vector3(0.35f, 0.70f, 53.00f);
            rearRightRail.localRotation = Quaternion.identity;
            if (railMat != null)
            {
                var mr = rearRightRail.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = railMat;
            }

            // Guard Rail Kiri juga harus diberi celah agar lengan pendorong terpasang menyatu dengan konveyor
            var oldLeftRail = conveyorRoot.transform.Find("Hazard_GuardRail_Left");
            if (oldLeftRail != null)
            {
                oldLeftRail.name = "Hazard_GuardRail_Left_Front";
                oldLeftRail.localPosition = new Vector3(-2.60f, 0.25f, -29.50f);
                oldLeftRail.localScale = new Vector3(0.35f, 0.70f, 47.00f);
            }

            var rearLeftRail = conveyorRoot.transform.Find("Hazard_GuardRail_Left_Rear");
            if (rearLeftRail == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Hazard_GuardRail_Left_Rear";
                go.transform.SetParent(conveyorRoot.transform, false);
                rearLeftRail = go.transform;
            }
            rearLeftRail.localPosition = new Vector3(-2.60f, 0.25f, 26.50f);
            rearLeftRail.localScale = new Vector3(0.35f, 0.70f, 53.00f);
            rearLeftRail.localRotation = Quaternion.identity;
            if (railMat != null)
            {
                var mr = rearLeftRail.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = railMat;
            }

            // Material Khusus Komponen Industri Pusher
            var darkSteelMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            darkSteelMat.name = "Pusher_DarkSteel_Mat";
            darkSteelMat.SetColor("_BaseColor", new Color(0.18f, 0.19f, 0.21f));
            darkSteelMat.SetFloat("_Smoothness", 0.35f);
            darkSteelMat.SetFloat("_Metallic", 0.75f);

            var rubberBumperMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            rubberBumperMat.name = "Pusher_RubberBumper_Mat";
            rubberBumperMat.SetColor("_BaseColor", new Color(0.09f, 0.09f, 0.11f));
            rubberBumperMat.SetFloat("_Smoothness", 0.10f);

            var cautionYellowMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            cautionYellowMat.name = "Pusher_CautionYellow_Mat";
            cautionYellowMat.SetColor("_BaseColor", new Color(0.95f, 0.75f, 0.05f));
            cautionYellowMat.SetFloat("_Smoothness", 0.40f);

            // 4. Redesign Lengkap Mekanik Pendorong (Heavy Industrial Ram Station)
            var pusherRoot = conveyorRoot.transform.Find("Mechanical_Pusher");
            if (pusherRoot == null)
            {
                var go = new GameObject("Mechanical_Pusher");
                go.transform.SetParent(conveyorRoot.transform, false);
                pusherRoot = go.transform;
            }
            pusherRoot.localPosition = new Vector3(-3.00f, 0.00f, -3.00f);
            pusherRoot.localRotation = Quaternion.identity;

            // Plat Dudukan Bawah (Base Plate)
            var basePlate = pusherRoot.Find("Pusher_Base_Plate");
            if (basePlate == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Pusher_Base_Plate";
                go.transform.SetParent(pusherRoot, false);
                basePlate = go.transform;
            }
            basePlate.localPosition = new Vector3(-0.60f, 0.10f, 0.00f);
            basePlate.localScale = new Vector3(2.20f, 0.20f, 5.20f);
            var baseMr = basePlate.GetComponent<MeshRenderer>();
            if (baseMr != null) baseMr.sharedMaterial = darkSteelMat;

            // Tiang Penyangga Gantry Kiri & Kanan
            var pillarFront = pusherRoot.Find("Pusher_Pillar_Front");
            if (pillarFront == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Pusher_Pillar_Front";
                go.transform.SetParent(pusherRoot, false);
                pillarFront = go.transform;
            }
            pillarFront.localPosition = new Vector3(-0.60f, 2.00f, -2.40f);
            pillarFront.localScale = new Vector3(0.40f, 4.00f, 0.40f);
            var pfMr = pillarFront.GetComponent<MeshRenderer>();
            if (pfMr != null) pfMr.sharedMaterial = darkSteelMat;

            var pillarRear = pusherRoot.Find("Pusher_Pillar_Rear");
            if (pillarRear == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Pusher_Pillar_Rear";
                go.transform.SetParent(pusherRoot, false);
                pillarRear = go.transform;
            }
            pillarRear.localPosition = new Vector3(-0.60f, 2.00f, 2.40f);
            pillarRear.localScale = new Vector3(0.40f, 4.00f, 0.40f);
            var prMr = pillarRear.GetComponent<MeshRenderer>();
            if (prMr != null) prMr.sharedMaterial = darkSteelMat;

            // Balok Melintang Atas (Overhead Beam)
            var overheadBeam = pusherRoot.Find("Pusher_Overhead_Beam");
            if (overheadBeam == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Pusher_Overhead_Beam";
                go.transform.SetParent(pusherRoot, false);
                overheadBeam = go.transform;
            }
            overheadBeam.localPosition = new Vector3(-0.60f, 3.90f, 0.00f);
            overheadBeam.localScale = new Vector3(0.60f, 0.40f, 5.20f);
            var obMr = overheadBeam.GetComponent<MeshRenderer>();
            if (obMr != null) obMr.sharedMaterial = cautionYellowMat;

            // Lampu Strobo Peringatan (Warning Beacon)
            var beaconObj = pusherRoot.Find("Pusher_Warning_Beacon");
            if (beaconObj == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Pusher_Warning_Beacon";
                go.transform.SetParent(pusherRoot, false);
                beaconObj = go.transform;
            }
            beaconObj.localPosition = new Vector3(-0.60f, 4.30f, 0.00f);
            beaconObj.localScale = new Vector3(0.50f, 0.35f, 0.50f);
            var beaconCol = beaconObj.GetComponent<Collider>();
            if (beaconCol != null) Object.DestroyImmediate(beaconCol);

            var lightObj = pusherRoot.Find("Pusher_Beacon_Light");
            Light beaconLight = null;
            if (lightObj == null)
            {
                var go = new GameObject("Pusher_Beacon_Light");
                go.transform.SetParent(pusherRoot, false);
                lightObj = go.transform;
                beaconLight = go.AddComponent<Light>();
            }
            else
            {
                beaconLight = lightObj.GetComponent<Light>();
            }
            lightObj.localPosition = new Vector3(-0.60f, 4.60f, 0.00f);
            beaconLight.type = LightType.Point;
            beaconLight.color = new Color(1f, 0.55f, 0.05f);
            beaconLight.range = 10f;
            beaconLight.intensity = 1.5f;

            // Papan Peringatan Ram Pendorong Terpasang di Balok Atas
            var warningSignObj = pusherRoot.Find("Pusher_Warning_Sign");
            if (warningSignObj == null)
            {
                var go = new GameObject("Pusher_Warning_Sign");
                go.transform.SetParent(pusherRoot, false);
                warningSignObj = go.transform;
            }
            warningSignObj.localPosition = new Vector3(-0.25f, 3.90f, 0.00f);
            warningSignObj.localRotation = Quaternion.Euler(0f, 90f, 0f);
            warningSignObj.localScale = new Vector3(0.30f, 0.30f, 0.30f);
            var warningTmp = warningSignObj.GetComponent<TMPro.TextMeshPro>();
            if (warningTmp == null) warningTmp = warningSignObj.gameObject.AddComponent<TMPro.TextMeshPro>();
            warningTmp.text = "<color=black><b>⚠️ HYDRAULIC EJECTOR RAM ⚠️\n<size=70%>AUTOMATIC PASS-THROUGH</size></b></color>";
            warningTmp.fontSize = 5.0f;
            warningTmp.alignment = TMPro.TextAlignmentOptions.Center;

            // Tabung Silinder Hidrolik (Berbentuk Silinder Tabung Sempurna)
            var cylinder = pusherRoot.Find("Pusher_Hydraulic_Cylinder");
            if (cylinder != null)
            {
                var mf = cylinder.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.name.Contains("Cylinder"))
                {
                    if (Application.isPlaying) Object.Destroy(cylinder.gameObject);
                    else Object.DestroyImmediate(cylinder.gameObject);
                    cylinder = null;
                }
            }
            if (cylinder == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Pusher_Hydraulic_Cylinder";
                go.transform.SetParent(pusherRoot, false);
                cylinder = go.transform;
            }
            cylinder.localPosition = new Vector3(-0.95f, 1.30f, 0.00f);
            cylinder.localRotation = Quaternion.Euler(0f, 0f, -90f);
            cylinder.localScale = new Vector3(0.70f, 0.85f, 0.70f);
            var cylCol = cylinder.GetComponent<Collider>();
            if (cylCol != null) Object.DestroyImmediate(cylCol);
            var cylMr = cylinder.GetComponent<MeshRenderer>();
            if (cylMr != null) cylMr.sharedMaterial = darkSteelMat;

            // Batang Piston Krom Mengkilap (Piston Rod - Tabung Silinder Sempurna)
            var pistonRod = pusherRoot.Find("Pusher_Piston_Rod");
            if (pistonRod != null)
            {
                var mf = pistonRod.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.name.Contains("Cylinder"))
                {
                    if (Application.isPlaying) Object.Destroy(pistonRod.gameObject);
                    else Object.DestroyImmediate(pistonRod.gameObject);
                    pistonRod = null;
                }
            }
            if (pistonRod == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Pusher_Piston_Rod";
                go.transform.SetParent(pusherRoot, false);
                pistonRod = go.transform;
            }
            pistonRod.localPosition = new Vector3(0.05f, 1.30f, 0.00f);
            pistonRod.localRotation = Quaternion.Euler(0f, 0f, -90f);
            pistonRod.localScale = new Vector3(0.42f, 0.60f, 0.42f);
            var rodCol = pistonRod.GetComponent<Collider>();
            if (rodCol != null) Object.DestroyImmediate(rodCol);
            var rodMr = pistonRod.GetComponent<MeshRenderer>();
            var chromeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            chromeMat.name = "Pusher_ChromeRod_Mat";
            chromeMat.SetColor("_BaseColor", new Color(0.92f, 0.94f, 0.96f));
            chromeMat.SetFloat("_Metallic", 0.95f);
            chromeMat.SetFloat("_Smoothness", 0.90f);
            if (rodMr != null) rodMr.sharedMaterial = chromeMat;

            // Kepala Ram Pendorong (Pusher Arm Head)
            var pusherArm = pusherRoot.Find("Pusher_Arm_Head");
            if (pusherArm == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Pusher_Arm_Head";
                go.transform.SetParent(pusherRoot, false);
                pusherArm = go.transform;
            }
            pusherArm.localPosition = new Vector3(0.55f, 1.30f, 0.00f);
            pusherArm.localRotation = Quaternion.identity;
            pusherArm.localScale = new Vector3(0.90f, 1.80f, 4.20f);

            var armRb = pusherArm.GetComponent<Rigidbody>();
            if (armRb == null) armRb = pusherArm.gameObject.AddComponent<Rigidbody>();
            armRb.isKinematic = true;
            armRb.interpolation = RigidbodyInterpolation.Interpolate;

            var armCol = pusherArm.GetComponent<BoxCollider>();
            if (armCol == null) armCol = pusherArm.gameObject.AddComponent<BoxCollider>();
            armCol.size = Vector3.one;
            armCol.center = Vector3.zero;
            armCol.isTrigger = false;

            // Bantalan Karet Hantam Depan (Rubber Bumper Face)
            var bumperObj = pusherArm.Find("Pusher_Bumper_Face");
            if (bumperObj == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Pusher_Bumper_Face";
                go.transform.SetParent(pusherArm, false);
                bumperObj = go.transform;
            }
            bumperObj.localPosition = new Vector3(0.48f, 0f, 0f);
            bumperObj.localScale = new Vector3(0.12f, 0.95f, 0.95f);
            bumperObj.localRotation = Quaternion.identity;
            var bumperCol = bumperObj.GetComponent<Collider>();
            if (bumperCol != null) Object.DestroyImmediate(bumperCol);
            var bumperMr = bumperObj.GetComponent<MeshRenderer>();
            if (bumperMr != null) bumperMr.sharedMaterial = rubberBumperMat;

            // 5. Jembatan Peluncur & Gapura Masuk Side Room (Ejection Chute Bridge & Portal Archway)
            var bridgeObj = conveyorRoot.transform.Find("Pusher_Ejection_Chute_Bridge");
            if (bridgeObj == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Pusher_Ejection_Chute_Bridge";
                go.transform.SetParent(conveyorRoot.transform, false);
                bridgeObj = go.transform;
            }
            bridgeObj.localPosition = new Vector3(5.35f, 0.00f, -3.00f);
            bridgeObj.localScale = new Vector3(5.50f, 0.30f, 5.00f);
            bridgeObj.localRotation = Quaternion.identity;
            var bridgeCol = bridgeObj.GetComponent<BoxCollider>();
            if (bridgeCol == null) bridgeCol = bridgeObj.gameObject.AddComponent<BoxCollider>();
            bridgeCol.isTrigger = false;
            if (railMat != null)
            {
                var mr = bridgeObj.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = railMat;
            }

            // Pembatas tepi jembatan peluncur (Funnel Curbs)
            var curbFrontObj = bridgeObj.Find("Chute_Curb_Front");
            if (curbFrontObj == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Chute_Curb_Front";
                go.transform.SetParent(bridgeObj, false);
                curbFrontObj = go.transform;
            }
            curbFrontObj.localPosition = new Vector3(0f, 1.0f, -0.47f);
            curbFrontObj.localScale = new Vector3(1.0f, 1.2f, 0.06f);

            var curbRearObj = bridgeObj.Find("Chute_Curb_Rear");
            if (curbRearObj == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Chute_Curb_Rear";
                go.transform.SetParent(bridgeObj, false);
                curbRearObj = go.transform;
            }
            curbRearObj.localPosition = new Vector3(0f, 1.0f, 0.47f);
            curbRearObj.localScale = new Vector3(1.0f, 1.2f, 0.06f);

            // Gapura Masuk Side Room (Portal Archway) yang berdiri tegak (langsung di bawah conveyorRoot tanpa distorsi skala)
            var archObj = conveyorRoot.transform.Find("Chute_Exit_Archway");
            if (archObj == null)
            {
                var go = new GameObject("Chute_Exit_Archway");
                go.transform.SetParent(conveyorRoot.transform, false);
                archObj = go.transform;
            }
            archObj.localPosition = new Vector3(8.00f, 0.00f, -3.00f);
            archObj.localScale = Vector3.one;
            archObj.localRotation = Quaternion.identity;

            // Tiang Kiri & Kanan Gapura
            var archPillarFront = archObj.Find("Arch_Pillar_Front");
            if (archPillarFront == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Arch_Pillar_Front";
                go.transform.SetParent(archObj, false);
                archPillarFront = go.transform;
            }
            archPillarFront.localPosition = new Vector3(0f, 1.80f, -2.50f);
            archPillarFront.localScale = new Vector3(0.40f, 3.60f, 0.40f);
            var apfMr = archPillarFront.GetComponent<MeshRenderer>();
            if (apfMr != null) apfMr.sharedMaterial = darkSteelMat;

            var archPillarRear = archObj.Find("Arch_Pillar_Rear");
            if (archPillarRear == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Arch_Pillar_Rear";
                go.transform.SetParent(archObj, false);
                archPillarRear = go.transform;
            }
            archPillarRear.localPosition = new Vector3(0f, 1.80f, 2.50f);
            archPillarRear.localScale = new Vector3(0.40f, 3.60f, 0.40f);
            var aprMr = archPillarRear.GetComponent<MeshRenderer>();
            if (aprMr != null) aprMr.sharedMaterial = darkSteelMat;

            // Palang Atas & Teks Penunjuk Arah
            var archBeam = archObj.Find("Arch_Header_Beam");
            if (archBeam == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Arch_Header_Beam";
                go.transform.SetParent(archObj, false);
                archBeam = go.transform;
            }
            archBeam.localPosition = new Vector3(0f, 3.60f, 0f);
            archBeam.localScale = new Vector3(0.45f, 0.60f, 5.40f);
            var abMr = archBeam.GetComponent<MeshRenderer>();
            if (abMr != null) abMr.sharedMaterial = cautionYellowMat;

            var archSign = archObj.Find("Arch_Glowing_Sign");
            if (archSign == null)
            {
                var go = new GameObject("Arch_Glowing_Sign");
                go.transform.SetParent(archObj, false);
                archSign = go.transform;
            }
            archSign.localPosition = new Vector3(-0.25f, 3.60f, 0f);
            archSign.localRotation = Quaternion.Euler(0f, 90f, 0f);
            archSign.localScale = new Vector3(0.30f, 0.30f, 0.30f);
            var archTmp = archSign.GetComponent<TMPro.TextMeshPro>();
            if (archTmp == null) archTmp = archSign.gameObject.AddComponent<TMPro.TextMeshPro>();
            archTmp.text = "<color=#ffdd00><b>>>> AREA 3: CAPSULE DOCK >>>\n<size=65%>[ STAND ON GREEN LANDING PAD ]</size></b></color>";
            archTmp.fontSize = 5.5f;
            archTmp.alignment = TMPro.TextAlignmentOptions.Center;

            // Hubungkan referensi pusher ke FactoryConveyorAndPusher
            var conveyorScript = conveyorRoot.GetComponent<Chapter3.Conveyor.FactoryConveyorAndPusher>();
            if (conveyorScript != null)
            {
                SetField(conveyorScript, "pusherArm", pusherArm);
                SetField(conveyorScript, "pistonRod", pistonRod);
                SetField(conveyorScript, "warningBeaconLight", beaconLight);
                SetField(conveyorScript, "pushDistance", 6.8f);
                EditorUtility.SetDirty(conveyorScript);
            }

            // Hapus sisa lama Chute_Exit_Archway yang berada di dalam bridgeObj jika ada
            var oldBridgeArch = bridgeObj.Find("Chute_Exit_Archway");
            if (oldBridgeArch != null)
            {
                if (Application.isPlaying) Object.Destroy(oldBridgeArch.gameObject);
                else Object.DestroyImmediate(oldBridgeArch.gameObject);
            }

            // Hapus sisa lama Pusher_Wall_Mount jika ada
            var oldMount = pusherRoot.Find("Pusher_Wall_Mount");
            if (oldMount != null)
            {
                if (Application.isPlaying) Object.Destroy(oldMount.gameObject);
                else Object.DestroyImmediate(oldMount.gameObject);
            }

            // 5. Penataan 53 Balok Slat di Dek Atas (Sama Persis di Scene Editor dan PlayMode, Tanpa Dihide)
            var slatsGroup = GameObject.Find("Modular_Slats_Group");
            if (slatsGroup != null)
            {
                // Hapus balok berlebih (index >= 53)
                var toRemove = new List<GameObject>();
                for (int i = 0; i < slatsGroup.transform.childCount; i++)
                {
                    var child = slatsGroup.transform.GetChild(i);
                    if (child.name.StartsWith("ConveyorSlat_"))
                    {
                        if (int.TryParse(child.name.Replace("ConveyorSlat_", ""), out int idx))
                        {
                            if (idx >= 53) toRemove.Add(child.gameObject);
                        }
                    }
                }
                foreach (var go in toRemove)
                {
                    if (Application.isPlaying) Object.Destroy(go);
                    else Object.DestroyImmediate(go);
                }

                // Jika balok kurang dari 53, tambahkan dari template
                if (slatsGroup.transform.childCount > 0)
                {
                    Transform template = slatsGroup.transform.GetChild(0);
                    int currentCount = slatsGroup.transform.childCount;
                    for (int i = currentCount; i < 53; i++)
                    {
                        var newGo = Object.Instantiate(template.gameObject, slatsGroup.transform);
                        newGo.name = $"ConveyorSlat_{i}";
                    }
                }

                // Posisikan seluruh 53 balok secara rapi di permukaan dek atas (Y = 0.05f)
                for (int i = 0; i < slatsGroup.transform.childCount; i++)
                {
                    var child = slatsGroup.transform.GetChild(i);
                    child.localPosition = new Vector3(0f, 0.05f, -52.5f + (i * 2.0f));
                    child.localRotation = Quaternion.identity;
                    child.localScale = new Vector3(4.80f, 0.20f, 1.80f);
                    child.gameObject.SetActive(true);
                }

                var animator = slatsGroup.GetComponent<ConveyorSlatAnimator>();
                if (animator != null)
                {
                    animator.CollectExistingSlats();
                    SetField(animator, "startZ", -52.5f);
                    SetField(animator, "endZ", 51.5f);
                    SetField(animator, "slatSpacing", 2.0f);
                    EditorUtility.SetDirty(animator);
                }
            }

            Debug.Log("<color=green>[Chapter3Refurbisher]</color> Conveyor Slats berhasil disinkronkan rapi.");
        }

        private static void SetupShapePressureButtons()
        {
            var shapeConfigs = new[]
            {
                new { Name = "Button_Square", Shape = Chapter1.Common.GeometryShapeType.Square, GateName = "Gate_Square", Color = new Color(0.05f, 0.55f, 1.0f, 1.0f) },
                new { Name = "Button_Kite", Shape = Chapter1.Common.GeometryShapeType.Kite, GateName = "Gate_Kite", Color = new Color(0.1f, 0.85f, 0.45f, 1.0f) },
                new { Name = "Button_Triangle", Shape = Chapter1.Common.GeometryShapeType.Triangle, GateName = "Gate_Triangle", Color = new Color(0.0f, 0.85f, 0.95f, 1.0f) },
                new { Name = "Button_Circle", Shape = Chapter1.Common.GeometryShapeType.Circle, GateName = "Gate_Circle", Color = new Color(1.0f, 0.72f, 0.05f, 1.0f) },
                new { Name = "Button_Parallelogram", Shape = Chapter1.Common.GeometryShapeType.Parallelogram, GateName = "Gate_Parallelogram", Color = new Color(0.85f, 0.25f, 0.95f, 1.0f) },
                new { Name = "Button_Trapezoid", Shape = Chapter1.Common.GeometryShapeType.Trapezoid, GateName = "Gate_Trapezoid", Color = new Color(0.55f, 0.35f, 0.95f, 1.0f) },
                new { Name = "Button_Rhombus", Shape = Chapter1.Common.GeometryShapeType.Rhombus, GateName = "Gate_Rhombus", Color = new Color(0.65f, 0.30f, 0.95f, 1.0f) },
                new { Name = "Button_Pentagon", Shape = Chapter1.Common.GeometryShapeType.Pentagon, GateName = "Gate_Pentagon", Color = new Color(0.98f, 0.45f, 0.10f, 1.0f) },
            };

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            foreach (var cfg in shapeConfigs)
            {
                GameObject btnGo = GameObject.Find(cfg.Name);
                if (btnGo == null) continue;

                // 1. Setup Base & Cap Visuals
                Transform cap = btnGo.transform.Find("ButtonCap") ?? btnGo.transform.Find("Cap") ?? btnGo.transform.Find("Visual");
                Transform baseT = btnGo.transform.Find("Base") ?? btnGo.transform.Find("Pedestal");

                // Base material
                if (baseT != null)
                {
                    Renderer baseRend = baseT.GetComponent<Renderer>();
                    if (baseRend != null)
                    {
                        Material baseMat = new Material(litShader);
                        baseMat.name = "Mat_ButtonBase_DarkSlate";
                        baseMat.color = new Color(0.12f, 0.14f, 0.18f, 1.0f);
                        if (baseMat.HasProperty("_BaseColor")) baseMat.SetColor("_BaseColor", new Color(0.12f, 0.14f, 0.18f, 1.0f));
                        if (baseMat.HasProperty("_Metallic")) baseMat.SetFloat("_Metallic", 0.5f);
                        if (baseMat.HasProperty("_Smoothness")) baseMat.SetFloat("_Smoothness", 0.5f);
                        baseRend.sharedMaterial = baseMat;
                    }
                }

                // Cap material
                Renderer capRend = null;
                if (cap != null)
                {
                    capRend = cap.GetComponent<Renderer>();
                    if (capRend != null)
                    {
                        Material capMat = new Material(litShader);
                        capMat.name = $"Mat_ShapeCap_{cfg.Shape}";
                        capMat.color = cfg.Color;
                        if (capMat.HasProperty("_BaseColor")) capMat.SetColor("_BaseColor", cfg.Color);
                        if (capMat.HasProperty("_Metallic")) capMat.SetFloat("_Metallic", 0.35f);
                        if (capMat.HasProperty("_Smoothness")) capMat.SetFloat("_Smoothness", 0.75f);
                        capRend.sharedMaterial = capMat;
                    }
                }

                // 2. Setup Particle System Burst VFX
                Transform particleT = btnGo.transform.Find("SlamParticles");
                ParticleSystem ps = null;
                if (particleT == null)
                {
                    GameObject pgo = new GameObject("SlamParticles");
                    pgo.transform.SetParent(btnGo.transform, false);
                    pgo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                    particleT = pgo.transform;
                }
                ps = particleT.GetComponent<ParticleSystem>();
                if (ps == null) ps = particleT.gameObject.AddComponent<ParticleSystem>();

                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.5f;
                main.startLifetime = 0.6f;
                main.startSpeed = 4.5f;
                main.startSize = 0.25f;
                main.startColor = cfg.Color;

                var emission = ps.emission;
                emission.rateOverTime = 0f;
                if (emission.burstCount == 0)
                {
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0.0f, (short)25) });
                }

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 45f;
                shape.radius = 0.6f;

                PolyAndOlly.VFX.StylizedWindVfxHelper.ConfigureSparkleParticles(ps);

                // 3. Ensure Colliders
                var rootCol = btnGo.GetComponent<BoxCollider>();
                if (rootCol == null) rootCol = btnGo.AddComponent<BoxCollider>();
                rootCol.isTrigger = true;
                rootCol.center = new Vector3(0f, 0.5f, 0f);
                rootCol.size = new Vector3(2.2f, 1.0f, 2.2f);

                // 4. Find Linked Gate
                Chapter3.CapsuleRide.RotatingBarrierGate linkedGate = null;
                GameObject gateGo = GameObject.Find(cfg.GateName);
                if (gateGo != null)
                {
                    linkedGate = gateGo.GetComponent<Chapter3.CapsuleRide.RotatingBarrierGate>();
                }

                // 5. Setup ShapePressureButton Component (Push-Button Spring Back, Ground Slam Only, Simple UI)
                var spb = btnGo.GetComponent<Chapter3.CapsuleRide.ShapePressureButton>();
                if (spb == null) spb = btnGo.AddComponent<Chapter3.CapsuleRide.ShapePressureButton>();

                SetField(spb, "shapeType", cfg.Shape);
                SetField(spb, "linkedGate", linkedGate);
                SetField(spb, "buttonCap", cap);
                SetField(spb, "buttonRenderer", capRend);
                SetField(spb, "pressDepth", 0.12f);
                SetField(spb, "pressSpeed", 12f);
                SetField(spb, "springBackDelay", 0.35f);
                SetField(spb, "allowStepActivation", false); // HANYA Ground Slam!
                SetField(spb, "idleShapeColor", cfg.Color);
                SetField(spb, "activeEmissionColor", new Color(0.15f, 1.0f, 0.4f, 1.0f));
                SetField(spb, "showWorldUI", true); // UI Sederhana Aktif
                SetField(spb, "promptOffset", new Vector3(0f, 1.35f, 0f));
                SetField(spb, "labelFontSize", 1.4f);
                SetField(spb, "slamParticles", ps);

                // Setup Simple TMP UI
                Transform labelTr = btnGo.transform.Find("ShapeLabel_TMP");
                if (labelTr == null)
                {
                    GameObject lgo = new GameObject("ShapeLabel_TMP");
                    lgo.transform.SetParent(btnGo.transform, false);
                    lgo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                    labelTr = lgo.transform;
                }
                labelTr.gameObject.SetActive(true);

                var tmp = labelTr.GetComponent<TMPro.TextMeshPro>();
                if (tmp == null) tmp = labelTr.gameObject.AddComponent<TMPro.TextMeshPro>();
                tmp.fontSize = 1.4f;
                tmp.alignment = TMPro.TextAlignmentOptions.Center;
                tmp.fontStyle = TMPro.FontStyles.Bold;
                tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

                SetField(spb, "shapeLabelText", tmp);
                spb.RefreshShapeLabel();

                EditorUtility.SetDirty(spb);
                EditorUtility.SetDirty(btnGo);
            }

            Debug.Log("<color=green>[Chapter3Refurbisher]</color> Seluruh 8 Tombol Bentuk Geometri (Start & End Station) berhasil distandardisasi push-button spring back dengan UI sederhana.");
        }

        private static void SetupCapsuleRideAndBarrierGates()
        {
            var track = Object.FindAnyObjectByType<Chapter3.CapsuleRide.CurvedPathTrack>();
            if (track != null)
            {
                track.BakePath();
                track.EnsureVisualTrackLines();
                EditorUtility.SetDirty(track);
            }

            // 0. Solid Walking Catwalk/Floor under Capsule Ride Section (Z = 75 to 185)
            GameObject capsuleSecGo = GameObject.Find("Capsule_Ride_Section");
            if (capsuleSecGo != null)
            {
                Transform flTr = capsuleSecGo.transform.Find("Capsule_Ride_Floor");
                if (flTr == null)
                {
                    GameObject flGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    flGo.name = "Capsule_Ride_Floor";
                    flGo.transform.SetParent(capsuleSecGo.transform, false);
                    flTr = flGo.transform;
                }
                flTr.position = new Vector3(29f, -0.25f, 130f);
                flTr.localScale = new Vector3(36f, 0.5f, 114f);

                GameObject startPlat = GameObject.Find("Start_Station_Platform");
                if (startPlat != null)
                {
                    var rend = startPlat.GetComponentInChildren<Renderer>();
                    if (rend != null)
                    {
                        var flRend = flTr.GetComponent<Renderer>();
                        if (flRend != null) flRend.sharedMaterial = rend.sharedMaterial;
                    }
                }
            }

            // 1. Refurbish Capsule Pod 1 & Capsule Pod 2 (Side-by-side berdampingan di Stasiun A)
            string[] podNames = { "Capsule_Pod_1", "Capsule_Pod_2" };
            for (int i = 0; i < podNames.Length; i++)
            {
                GameObject podGo = GameObject.Find(podNames[i]);
                if (podGo == null) continue;

                int lane = (i == 0 ? 0 : 2);
                Vector3 fwd = Vector3.forward;
                Vector3 startPos = (track != null)
                    ? track.GetPointOnTrack(0f, (float)lane, out fwd)
                    : new Vector3(i == 0 ? 15.5f : 20.5f, 0.5f, 85.0f);

                podGo.transform.position = startPos;
                if (track != null && fwd != Vector3.zero)
                {
                    podGo.transform.rotation = Quaternion.LookRotation(fwd);
                }

                // Hapus prompt 3D lawas jika ada
                Transform oldPrompt = podGo.transform.Find("Prompt_PressE_ToMount");
                if (oldPrompt != null)
                {
                    if (Application.isPlaying) Object.Destroy(oldPrompt.gameObject);
                    else Object.DestroyImmediate(oldPrompt.gameObject);
                }

                // Setup Rigidbody kinematis
                Rigidbody rb = podGo.GetComponent<Rigidbody>();
                if (rb == null) rb = podGo.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;

                // Setup Trigger Collider
                SphereCollider sc = podGo.GetComponent<SphereCollider>();
                if (sc == null) sc = podGo.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 1.3f;
                sc.center = new Vector3(0f, 0.4f, 0f);

                // Setup SeatPoint
                Transform seat = podGo.transform.Find("SeatPoint");
                if (seat == null)
                {
                    GameObject seatGo = new GameObject("SeatPoint");
                    seatGo.transform.SetParent(podGo.transform, false);
                    seatGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                    seat = seatGo.transform;
                }

                // Pasang InteractableUI standar emas modern
                var ui = PolyAndOlly.UI.InteractableUI.EnsureAttached(podGo, PolyAndOlly.Lobby.ActionPromptType.Interact, "Naik Kapsul", 3.5f);
                if (ui != null)
                {
                    ui.PromptOffset = new Vector3(0f, 0.35f, 0f);
                    ui.TargetPlayer = PolyAndOlly.UI.PromptTargetPlayer.Anyone;
                    ui.MaxDistance = 3.5f;
                    ui.enabled = true;
                    EditorUtility.SetDirty(ui);
                }

                // Setup CapsulePodVehicle script
                var podScript = podGo.GetComponent<Chapter3.CapsuleRide.CapsulePodVehicle>();
                if (podScript == null) podScript = podGo.AddComponent<Chapter3.CapsuleRide.CapsulePodVehicle>();

                SetField(podScript, "track", track);
                SetField(podScript, "seatPoint", seat);
                SetField(podScript, "speed", 7.5f);
                SetField(podScript, "laneSwitchSpeed", 8.5f);
                SetField(podScript, "mountInteractionDistance", 3.5f);
                SetField(podScript, "promptBadgeOffset", new Vector3(0f, 0.35f, 0f));
                SetField(podScript, "initialStartLane", lane);
                SetField(podScript, "currentLane", lane);

                podScript.RefreshTrackLength();
                EditorUtility.SetDirty(podScript);
                EditorUtility.SetDirty(podGo);
            }

            // 2. Refurbish All 12 RotatingBarrierGates (4 Rows x 3 Lanes: Kiri/Tengah/Kanan)
            // Setiap baris wajib memiliki 3 gerbang penuh (Lane 0, Lane 1, Lane 2), semuanya tertutup,
            // ikut miring sesuai rotasi jalan/line (tangent spline), dan membuka ikut rotasi local!
            var gateConfigs = new[]
            {
                // Row 1 (t = 0.24f): Kiri = Jajar Genjang (Pos B), Tengah = Persegi (Pos A), Kanan = Barikade Statis
                new { Name = "Gate_Parallelogram", Shape = Chapter1.Common.GeometryShapeType.Parallelogram, Lane = 0, TrackT = 0.24f, IsStatic = false, Color = new Color(0.85f, 0.25f, 0.95f, 1.0f) },
                new { Name = "Gate_Square",        Shape = Chapter1.Common.GeometryShapeType.Square,        Lane = 1, TrackT = 0.24f, IsStatic = false, Color = new Color(0.05f, 0.55f, 1.0f, 1.0f) },
                new { Name = "Gate_Row1_Right",    Shape = Chapter1.Common.GeometryShapeType.Square,        Lane = 2, TrackT = 0.24f, IsStatic = true,  Color = new Color(0.75f, 0.15f, 0.18f, 1.0f) },

                // Row 2 (t = 0.43f): Kiri = Layang-Layang (Pos A), Tengah = Barikade Statis, Kanan = Belah Ketupat (Pos B)
                new { Name = "Gate_Kite",          Shape = Chapter1.Common.GeometryShapeType.Kite,          Lane = 0, TrackT = 0.43f, IsStatic = false, Color = new Color(0.1f, 0.85f, 0.45f, 1.0f) },
                new { Name = "Gate_Row2_Center",   Shape = Chapter1.Common.GeometryShapeType.Kite,          Lane = 1, TrackT = 0.43f, IsStatic = true,  Color = new Color(0.75f, 0.15f, 0.18f, 1.0f) },
                new { Name = "Gate_Rhombus",       Shape = Chapter1.Common.GeometryShapeType.Rhombus,       Lane = 2, TrackT = 0.43f, IsStatic = false, Color = new Color(0.65f, 0.30f, 0.95f, 1.0f) },

                // Row 3 (t = 0.58f): Kiri = Barikade Statis, Tengah = Trapesium (Pos B), Kanan = Lingkaran (Pos A)
                new { Name = "Gate_Row3_Left",     Shape = Chapter1.Common.GeometryShapeType.Trapezoid,     Lane = 0, TrackT = 0.58f, IsStatic = true,  Color = new Color(0.75f, 0.15f, 0.18f, 1.0f) },
                new { Name = "Gate_Trapezoid",     Shape = Chapter1.Common.GeometryShapeType.Trapezoid,     Lane = 1, TrackT = 0.58f, IsStatic = false, Color = new Color(0.55f, 0.35f, 0.95f, 1.0f) },
                new { Name = "Gate_Circle",        Shape = Chapter1.Common.GeometryShapeType.Circle,        Lane = 2, TrackT = 0.58f, IsStatic = false, Color = new Color(1.0f, 0.72f, 0.05f, 1.0f) },

                // Row 4 (t = 0.78f): Kiri = Segitiga (Pos A), Tengah = Segi Lima (Pos B), Kanan = Barikade Statis
                new { Name = "Gate_Triangle",      Shape = Chapter1.Common.GeometryShapeType.Triangle,      Lane = 0, TrackT = 0.78f, IsStatic = false, Color = new Color(0.0f, 0.85f, 0.95f, 1.0f) },
                new { Name = "Gate_Pentagon",      Shape = Chapter1.Common.GeometryShapeType.Pentagon,      Lane = 1, TrackT = 0.78f, IsStatic = false, Color = new Color(0.98f, 0.45f, 0.10f, 1.0f) },
                new { Name = "Gate_Row4_Right",    Shape = Chapter1.Common.GeometryShapeType.Pentagon,      Lane = 2, TrackT = 0.78f, IsStatic = true,  Color = new Color(0.75f, 0.15f, 0.18f, 1.0f) },
            };

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            foreach (var gcfg in gateConfigs)
            {
                GameObject gateGo = GameObject.Find(gcfg.Name);
                if (gateGo == null)
                {
                    gateGo = new GameObject(gcfg.Name);
                    if (capsuleSecGo != null) gateGo.transform.SetParent(capsuleSecGo.transform, false);
                }

                // Posisikan & miringkan gerbang mengikuti arah jalan/line (tangent spline)
                if (track != null)
                {
                    Vector3 lanePos = track.GetPointOnTrack(gcfg.TrackT, (float)gcfg.Lane, out Vector3 fwdDir);
                    gateGo.transform.position = lanePos;
                    if (fwdDir != Vector3.zero)
                    {
                        gateGo.transform.rotation = Quaternion.LookRotation(fwdDir, Vector3.up);
                    }
                }

                // Tiang Kiri & Kanan (Post_Left & Post_Right) mengikuti rotasi local gerbang (localRotation = identity)
                string[] postNames = { "Post_Left", "Post_Right" };
                float[] postX = { -1.35f, 1.35f };
                for (int p = 0; p < 2; p++)
                {
                    Transform postTr = gateGo.transform.Find(postNames[p]);
                    if (postTr == null)
                    {
                        GameObject pGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        pGo.name = postNames[p];
                        pGo.transform.SetParent(gateGo.transform, false);
                        postTr = pGo.transform;
                    }
                    postTr.localPosition = new Vector3(postX[p], 1.20f, 0f);
                    postTr.localRotation = Quaternion.identity;
                    postTr.localScale = new Vector3(0.28f, 2.40f, 0.28f);

                    Renderer postRend = postTr.GetComponent<Renderer>();
                    if (postRend != null)
                    {
                        Material postMat = new Material(litShader);
                        postMat.name = "Mat_GatePost_DarkSteel";
                        postMat.color = new Color(0.14f, 0.16f, 0.20f, 1.0f);
                        if (postMat.HasProperty("_BaseColor")) postMat.SetColor("_BaseColor", new Color(0.14f, 0.16f, 0.20f, 1.0f));
                        postRend.sharedMaterial = postMat;
                    }
                }

                // Arm Pivot berada di sudut atas gerbang dengan localRotation = identity agar selaras dengan kemiringan line
                Transform arm = gateGo.transform.Find("Arm_Pivot");
                if (arm == null)
                {
                    GameObject armGo = new GameObject("Arm_Pivot");
                    armGo.transform.SetParent(gateGo.transform, false);
                    arm = armGo.transform;
                }
                arm.localPosition = new Vector3(-1.35f, 2.30f, 0f);
                arm.localRotation = Quaternion.identity;

                // 2a. Top Bar (Hinge Bar Atas)
                Transform topBar = arm.Find("Top_Bar");
                if (topBar == null)
                {
                    GameObject tbGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tbGo.name = "Top_Bar";
                    tbGo.transform.SetParent(arm, false);
                    topBar = tbGo.transform;
                }
                topBar.localPosition = new Vector3(1.35f, 0.0f, 0.0f);
                topBar.localRotation = Quaternion.identity;
                topBar.localScale = new Vector3(2.70f, 0.25f, 0.22f);
                Collider tbCol = topBar.GetComponent<Collider>();
                if (tbCol != null) Object.DestroyImmediate(tbCol);

                Renderer tbRend = topBar.GetComponent<Renderer>();
                if (tbRend != null)
                {
                    Material darkMat = new Material(litShader);
                    darkMat.name = "Mat_Gate_TopBar";
                    darkMat.color = new Color(0.12f, 0.15f, 0.18f, 1.0f);
                    if (darkMat.HasProperty("_BaseColor")) darkMat.SetColor("_BaseColor", new Color(0.12f, 0.15f, 0.18f, 1.0f));
                    tbRend.sharedMaterial = darkMat;
                }

                // 2b. Gate Panel (PENUTUP GERBANG PENUH - menutup jalur rel dari Y=0.15 sampai Y=2.25)
                Transform panelTr = arm.Find("Gate_Panel");
                if (panelTr == null)
                {
                    Transform oldVis = arm.Find("Barrier_Arm_Visual");
                    if (oldVis != null)
                    {
                        oldVis.name = "Gate_Panel";
                        panelTr = oldVis;
                    }
                    else
                    {
                        GameObject pGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        pGo.name = "Gate_Panel";
                        pGo.transform.SetParent(arm, false);
                        panelTr = pGo.transform;
                    }
                }
                panelTr.localPosition = new Vector3(1.35f, -1.05f, 0.0f);
                panelTr.localRotation = Quaternion.identity;
                panelTr.localScale = new Vector3(2.55f, 2.00f, 0.16f);
                Collider pCol = panelTr.GetComponent<Collider>();
                if (pCol != null) Object.DestroyImmediate(pCol);

                Renderer panelRend = panelTr.GetComponent<Renderer>();
                if (panelRend != null)
                {
                    Material armMat = new Material(litShader);
                    armMat.name = $"Mat_GateArm_{gcfg.Name}";
                    armMat.color = gcfg.Color;
                    if (armMat.HasProperty("_BaseColor")) armMat.SetColor("_BaseColor", gcfg.Color);
                    if (armMat.HasProperty("_Metallic")) armMat.SetFloat("_Metallic", 0.45f);
                    if (armMat.HasProperty("_Smoothness")) armMat.SetFloat("_Smoothness", 0.75f);
                    panelRend.sharedMaterial = armMat;
                }

                // 2c. Papan Teks Bentuk Geometri 3D pada Penutup Gerbang
                Transform signChild = arm.Find("GateSign_TMP");
                if (signChild == null)
                {
                    GameObject sgo = new GameObject("GateSign_TMP");
                    sgo.transform.SetParent(arm, false);
                    signChild = sgo.transform;
                }
                signChild.localPosition = new Vector3(1.35f, -0.90f, -0.10f);
                signChild.localRotation = Quaternion.identity;
                signChild.localScale = Vector3.one;

                TMPro.TextMeshPro signTmp = signChild.GetComponent<TMPro.TextMeshPro>();
                if (signTmp == null) signTmp = signChild.gameObject.AddComponent<TMPro.TextMeshPro>();
                signTmp.fontSize = 2.2f;
                signTmp.alignment = TMPro.TextAlignmentOptions.Center;
                signTmp.fontStyle = TMPro.FontStyles.Bold;
                signTmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                if (gcfg.IsStatic)
                {
                    signTmp.text = "<b><color=#ff4444>[ TERKUNCI ]</color></b>\n<size=70%>JALUR TERTUTUP</size>";
                }
                else
                {
                    string sym = Chapter3.CapsuleRide.ShapePressureButton.GetShapeSymbol(gcfg.Shape);
                    string nameId = Chapter3.CapsuleRide.ShapePressureButton.GetShapeIndonesianName(gcfg.Shape);
                    signTmp.text = $"<b><color=#ff4444>[ TERTUTUP ]</color></b>\n<size=75%>{sym} {nameId}</size>";
                }

                // 2d. Solid Physical Blocker Collider (Mencegah player dan kapsul lewat saat tertutup)
                Transform solidColTr = arm.Find("Gate_Solid_Collider");
                if (solidColTr == null)
                {
                    GameObject scGo = new GameObject("Gate_Solid_Collider");
                    scGo.transform.SetParent(arm, false);
                    solidColTr = scGo.transform;
                }
                solidColTr.localPosition = new Vector3(1.35f, -1.05f, 0.0f);
                solidColTr.localRotation = Quaternion.identity;
                BoxCollider solidCol = solidColTr.GetComponent<BoxCollider>();
                if (solidCol == null) solidCol = solidColTr.gameObject.AddComponent<BoxCollider>();
                solidCol.isTrigger = false;
                solidCol.size = new Vector3(2.55f, 2.05f, 0.22f);

                // 2e. Deadly Hazard Trigger (Menyetrum & Respawn player jalan kaki jika menyentuh gerbang tertutup)
                Transform hazTrigTr = arm.Find("Gate_Hazard_Trigger");
                if (hazTrigTr == null)
                {
                    GameObject htGo = new GameObject("Gate_Hazard_Trigger");
                    htGo.transform.SetParent(arm, false);
                    hazTrigTr = htGo.transform;
                }
                hazTrigTr.localPosition = new Vector3(1.35f, -1.05f, 0.0f);
                hazTrigTr.localRotation = Quaternion.identity;
                BoxCollider hazTrig = hazTrigTr.GetComponent<BoxCollider>();
                if (hazTrig == null) hazTrig = hazTrigTr.gameObject.AddComponent<BoxCollider>();
                hazTrig.isTrigger = true;
                hazTrig.size = new Vector3(2.60f, 2.15f, 0.80f);

                // 2f. Root Trigger untuk deteksi jalur kapsul
                BoxCollider rootTrigger = gateGo.GetComponent<BoxCollider>();
                if (rootTrigger == null) rootTrigger = gateGo.AddComponent<BoxCollider>();
                rootTrigger.isTrigger = true;
                rootTrigger.center = new Vector3(0f, 1.2f, 0f);
                rootTrigger.size = new Vector3(2.60f, 2.5f, 1.5f);

                // 2g. Konfigurasi RotatingBarrierGate Component
                var gateScript = gateGo.GetComponent<Chapter3.CapsuleRide.RotatingBarrierGate>();
                if (gateScript == null) gateScript = gateGo.AddComponent<Chapter3.CapsuleRide.RotatingBarrierGate>();

                SetField(gateScript, "requiredShape", gcfg.Shape);
                SetField(gateScript, "onLane", gcfg.Lane);
                SetField(gateScript, "isStaticLockedGate", gcfg.IsStatic);
                SetField(gateScript, "barrierArm", arm);
                SetField(gateScript, "barrierCollider", solidCol);
                SetField(gateScript, "hazardTrigger", hazTrig);
                SetField(gateScript, "gatePanel", panelTr);
                SetField(gateScript, "openAngle", 90f);
                SetField(gateScript, "rotateSpeed", 6f);
                SetField(gateScript, "barrierRenderer", panelRend);
                SetField(gateScript, "gateSignText", signTmp);
                SetField(gateScript, "shapeColor", gcfg.Color);
                SetField(gateScript, "_isOpen", false);

                gateScript.SetupVisualAppearance();
                gateScript.UpdateVisualState();

                EditorUtility.SetDirty(gateScript);
                EditorUtility.SetDirty(gateGo);
            }

            // 3. Setup & Initialize CapsuleRideCoopManager
            if (capsuleSecGo != null)
            {
                var coopMgr = capsuleSecGo.GetComponent<Chapter3.CapsuleRide.CapsuleRideCoopManager>();
                if (coopMgr == null) coopMgr = capsuleSecGo.AddComponent<Chapter3.CapsuleRide.CapsuleRideCoopManager>();
                coopMgr.ResolveReferences();
                coopMgr.InitializePhase1();
                EditorUtility.SetDirty(coopMgr);
            }

            Debug.Log("<color=green>[Chapter3Refurbisher]</color> Capsule Pods dan 8 RotatingBarrierGates dengan Penutup Penuh & Deadly Hazard berhasil disiapkan.");
        }

        [MenuItem("Tools/Poly & Olly/Replace Dipping Crane With Industrial Crane")]
        public static void SetupPaintingDippingCrane()
        {
            GameObject crane1 = GameObject.Find("Factory_Crane_Overhead");
            if (crane1 == null)
            {
                Debug.LogWarning("[Chapter3Refurbisher] Factory_Crane_Overhead tidak ditemukan di Area 1!");
                return;
            }

            GameObject paintingSec = GameObject.Find("Painting_And_Exit_Section");
            if (paintingSec == null)
            {
                Debug.LogWarning("[Chapter3Refurbisher] Painting_And_Exit_Section tidak ditemukan!");
                return;
            }

            GameObject immersionCraneGo = GameObject.Find("Immersion_Dipping_Crane");
            if (immersionCraneGo == null)
            {
                immersionCraneGo = new GameObject("Immersion_Dipping_Crane");
                immersionCraneGo.transform.SetParent(paintingSec.transform, false);
            }

            immersionCraneGo.transform.localPosition = Vector3.zero;
            immersionCraneGo.transform.localRotation = Quaternion.identity;
            immersionCraneGo.transform.localScale = Vector3.one;

            // Hapus anak-anak lama dari Immersion_Dipping_Crane jika ada (geometry primitif kotak)
            var oldChildren = new List<GameObject>();
            foreach (Transform c in immersionCraneGo.transform)
            {
                oldChildren.Add(c.gameObject);
            }
            foreach (var oc in oldChildren)
            {
                Object.DestroyImmediate(oc);
            }

            // Kloning hierarchy lengkap dari Factory_Crane_Overhead ke dalam Immersion_Dipping_Crane
            foreach (Transform child in crane1.transform)
            {
                GameObject clonedChild = Object.Instantiate(child.gameObject, immersionCraneGo.transform);
                clonedChild.name = child.name;
                clonedChild.transform.localPosition = child.localPosition;
                clonedChild.transform.localRotation = child.localRotation;
                clonedChild.transform.localScale = child.localScale;
            }

            // Hapus Nets_Container dari Crane_Spreader_Head jika ada (karena jaring-jaring hanya untuk Area 1)
            Transform nets = immersionCraneGo.transform.Find("Crane_Spreader_Head/Nets_Container");
            if (nets != null)
            {
                Object.DestroyImmediate(nets.gameObject);
            }

            // Sesuaikan Sign SWL pada Girder Depan & Belakang dengan TextMeshPro presisi
            Transform gantryFrame = immersionCraneGo.transform.Find("Gantry_Bridge_Frame");
            if (gantryFrame != null)
            {
                var oldFront = gantryFrame.Find("Girder_Front_Red/Sign_SWL_Front");
                if (oldFront != null) Object.DestroyImmediate(oldFront.gameObject);
                var oldRear = gantryFrame.Find("Girder_Rear_Red/Sign_SWL_Rear");
                if (oldRear != null) Object.DestroyImmediate(oldRear.gameObject);

                SetupGirderSignOnGantry(gantryFrame, "Sign_SWL_Rear", new Vector3(0f, 10.5f, -1.47f), Quaternion.identity, "SWL 35t   |   PAINTING IMMERSION & LOADING CRANE");
                SetupGirderSignOnGantry(gantryFrame, "Sign_SWL_Front", new Vector3(0f, 10.5f, 1.47f), Quaternion.Euler(0f, 180f, 0f), "SWL 35t   |   PAINTING IMMERSION & LOADING CRANE");
            }

            // Pastikan komponen PaintingCraneDipping terpasang pada Immersion_Dipping_Crane
            var dipping = immersionCraneGo.GetComponent<PaintingCraneDipping>();
            if (dipping == null)
            {
                dipping = immersionCraneGo.AddComponent<PaintingCraneDipping>();
            }

            // Hapus FactoryCraneController jika ada di Immersion_Dipping_Crane
            var oldFcc = immersionCraneGo.GetComponent<FactoryCraneController>();
            if (oldFcc != null) Object.DestroyImmediate(oldFcc);

            // Hubungkan semua komponen crane ke PaintingCraneDipping
            Transform trolleyTr = immersionCraneGo.transform.Find("Gantry_Bridge_Frame/Trolley_Carriage");
            Transform spreaderTr = immersionCraneGo.transform.Find("Crane_Spreader_Head");
            Transform cablesTr = immersionCraneGo.transform.Find("Crane_4_Steel_Cables");

            LineRenderer[] cables = cablesTr != null ? cablesTr.GetComponentsInChildren<LineRenderer>() : null;
            Transform[] topAnchors = new Transform[4];
            Transform[] botAnchors = new Transform[4];

            if (trolleyTr != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    topAnchors[i] = trolleyTr.Find("Cable_Top_Anchor_" + i);
                }
            }

            if (spreaderTr != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    botAnchors[i] = spreaderTr.Find("Cable_Bot_Anchor_" + i);
                }
            }

            ToyStoryElectromagnet magnet = spreaderTr != null ? spreaderTr.GetComponentInChildren<ToyStoryElectromagnet>() : null;
            if (magnet != null)
            {
                magnet.SetMagnetActive(false);
            }

            Transform poolObj = GameObject.Find("Paint_Liquid_Mesh")?.transform;
            Transform truckBedObj = GameObject.Find("Truck_Cargo_Bed_Socket")?.transform ?? GameObject.Find("Truck_Cargo_Bed")?.transform;
            Transform truckObj = GameObject.Find("Delivery_Truck")?.transform;
            Transform houseObj = GameObject.Find("House_Structure")?.transform;

            SetField(dipping, "craneTrolley", trolleyTr);
            SetField(dipping, "craneSpreader", spreaderTr);
            SetField(dipping, "hoistCables", cables);
            SetField(dipping, "cableTopAnchors", topAnchors);
            SetField(dipping, "cableBottomAnchors", botAnchors);
            SetField(dipping, "electromagnet", magnet);
            SetField(dipping, "insidePoolPosition", poolObj);
            SetField(dipping, "truckCargoBedPosition", truckBedObj);
            SetField(dipping, "truckTransform", truckObj);
            SetField(dipping, "houseTransform", houseObj);
            SetField(dipping, "spreaderStandbyY", 7.5f);
            SetField(dipping, "liftClearanceY", 7.2f);

            dipping.AutoResolveReferences();
            dipping.SynchronizeSpreaderKinematics();

            // Set posisi awal kabel baja
            if (cables != null && topAnchors != null && botAnchors != null)
            {
                for (int i = 0; i < cables.Length; i++)
                {
                    if (cables[i] != null && topAnchors[i] != null && botAnchors[i] != null)
                    {
                        cables[i].positionCount = 2;
                        cables[i].SetPosition(0, topAnchors[i].position);
                        cables[i].SetPosition(1, botAnchors[i].position);
                    }
                }
            }

            EditorUtility.SetDirty(dipping);
            EditorUtility.SetDirty(immersionCraneGo);
            Debug.Log("<color=green>[Chapter3Refurbisher]</color> Derek celup cat (Immersion_Dipping_Crane) berhasil diganti dengan replika persis Factory_Crane_Overhead!");
        }

        private static void SetupGirderSignOnGantry(Transform gantry, string signName, Vector3 localPos, Quaternion localRot, string text)
        {
            if (gantry == null) return;
            Transform signTr = gantry.Find(signName);
            if (signTr == null)
            {
                GameObject sGo = new GameObject(signName);
                sGo.transform.SetParent(gantry, false);
                signTr = sGo.transform;
            }
            signTr.localPosition = localPos;
            signTr.localRotation = localRot;
            signTr.localScale = Vector3.one;

            var tm = signTr.GetComponent<TextMesh>();
            if (tm != null) Object.DestroyImmediate(tm);

            var tmp = signTr.GetComponent<TMPro.TextMeshPro>();
            if (tmp == null) tmp = signTr.gameObject.AddComponent<TMPro.TextMeshPro>();

            tmp.text = text;
            tmp.fontSize = 7f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(20f, 1.2f);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            if (target == null) return;
            var f = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (f != null)
            {
                f.SetValue(target, value);
            }
        }
    }
}
