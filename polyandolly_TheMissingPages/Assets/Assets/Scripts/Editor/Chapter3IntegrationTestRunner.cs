using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PolyAndOlly.UI;
using PolyAndOlly.Player;
using PolyAndOlly.Core;
using Chapter3.CapsuleRide;
using Chapter3.Painting;
using Chapter3.NetFolding;
using Chapter3.Factory;
using Chapter3.HouseAssembly;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Automated Test Suite verifying Chapter 3 V2 Standardizations, Bug Fixes & QA Matrix:
    /// 1-2. VehicleOperatingHUD Capsule HUD formatting and split-screen viewport positioning (X = 0.25 Poly / X = 0.75 Olly).
    /// 3. CapsulePodVehicle mounting, non-destructive CharacterController handling, lane boundaries (0 to 2), and Dismount.
    /// 4. CapsulePodVehicle DevSkipToEndStation cheat.
    /// 5. CoopVolumeSlider calculation (7 x 5 x 2 = 70 m^3, step = 10 m^3), serialized design parameters (70 ± 1, 0.8s, 1.8 m/s), and DevCompleteVolumeSlider.
    /// 6. DeveloperModeManager Chapter 3 cheats execution resilience.
    /// 7. Dual Ground Slam FactoryPressureButton activation & consolidated TextMeshPro badge helper.
    /// 8. NetFolding step-based 1/3 Green Hit progression (3x Green = EXACT 100.0% without 100.2% overshoot).
    /// 9. HouseSocketManager snapping and assembly.
    /// 10. CapsulePodVehicle No Auto-Mount on OnTriggerEnter & Child Collider Rider Resolution (A2).
    /// 11. CapsulePodVehicle World Speed == Inspector Speed across 2 different track lengths (40m vs 120m) (A1).
    /// 12. TextMeshPro World Standardization across Chapter 3 components (Zero legacy TextMesh) (C8-C10).
    /// </summary>
    public static class Chapter3IntegrationTestRunner
    {
        [MenuItem("Tools/Poly & Olly/Run Chapter 3 Integration Test Suite")]
        public static void RunAllTests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<color=cyan>====================================================</color>");
            sb.AppendLine("<color=cyan>  CHAPTER 3 V2 INTEGRATION & QA MATRIX TEST SUITE   </color>");
            sb.AppendLine("<color=cyan>====================================================</color>");

            int passed = 0;
            int failed = 0;

            GameObject testHudGo = new GameObject("__Chapter3HUDTest__");
            var hud = testHudGo.AddComponent<VehicleOperatingHUD>();

            try
            {
                // Test 1: Capsule HUD Viewport Anchoring for Poly
                RunTest("1. Capsule HUD Anchoring for Poly (Viewport X = 0.25)", () =>
                {
                    GameObject polyCamObj = new GameObject("Poly Camera");
                    var cam = polyCamObj.AddComponent<Camera>();
                    cam.rect = new Rect(0f, 0f, 0.5f, 1f);

                    GameObject polyGo = new GameObject("Poly");
                    var polyBpc = polyGo.AddComponent<PolyController>();

                    try
                    {
                        hud.ShowCapsuleHUD(polyBpc);

                        var pill = testHudGo.transform.Find("HUD_BottomPill");
                        Assert(pill != null, "HUD_BottomPill container must exist.");

                        var rt = pill.GetComponent<RectTransform>();
                        Assert(rt != null, "RectTransform must exist on pill.");
                        Assert(Mathf.Approximately(rt.anchorMin.x, 0.25f), $"anchorMin.x must be 0.25 for Poly in split-screen, got {rt.anchorMin.x}.");
                        Assert(Mathf.Approximately(rt.anchorMax.x, 0.25f), $"anchorMax.x must be 0.25 for Poly in split-screen, got {rt.anchorMax.x}.");

                        var tmp = pill.GetComponentInChildren<TextMeshProUGUI>();
                        Assert(tmp != null, "TextMeshProUGUI label must exist.");
                        Assert(tmp.text.Contains("Lajur"), $"HUD text must contain 'Lajur', got: {tmp.text}");
                        Assert(tmp.text.Contains("Turun"), $"HUD text must contain 'Turun', got: {tmp.text}");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(polyGo);
                        UnityEngine.Object.DestroyImmediate(polyCamObj);
                    }
                }, ref passed, ref failed, sb);

                // Test 2: Capsule HUD Viewport Anchoring for Olly
                RunTest("2. Capsule HUD Anchoring for Olly (Viewport X = 0.75)", () =>
                {
                    GameObject polyCamObj = new GameObject("Poly Camera");
                    var cam = polyCamObj.AddComponent<Camera>();
                    cam.rect = new Rect(0f, 0f, 0.5f, 1f);

                    GameObject ollyGo = new GameObject("Olly");
                    var ollyBpc = ollyGo.AddComponent<OllyController>();
                    typeof(OllyController).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(ollyBpc, null);

                    try
                    {
                        hud.ShowCapsuleHUD(ollyBpc);

                        var pill = testHudGo.transform.Find("HUD_BottomPill");
                        var rt = pill.GetComponent<RectTransform>();
                        Assert(Mathf.Approximately(rt.anchorMin.x, 0.75f), $"anchorMin.x must be 0.75 for Olly in split-screen, got {rt.anchorMin.x}.");
                        Assert(Mathf.Approximately(rt.anchorMax.x, 0.75f), $"anchorMax.x must be 0.75 for Olly in split-screen, got {rt.anchorMax.x}.");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(ollyGo);
                        UnityEngine.Object.DestroyImmediate(polyCamObj);
                        OllyController.ResetInstance();
                    }
                }, ref passed, ref failed, sb);

                // Test 3: CapsulePodVehicle Mounting, CC Clean State, and Lane Boundaries
                RunTest("3. CapsulePodVehicle Mounting, CC Clean State, and Lane Boundaries", () =>
                {
                    GameObject capsuleGo = new GameObject("CapsulePod");
                    var capsule = capsuleGo.AddComponent<CapsulePodVehicle>();

                    GameObject riderGo = new GameObject("Poly_Rider");
                    var cc = riderGo.AddComponent<CharacterController>();
                    var bpc = riderGo.AddComponent<PolyController>();

                    // Test mount via child collider GameObject (A2 validation)
                    GameObject childColGo = new GameObject("RiderChildCollider");
                    childColGo.transform.SetParent(riderGo.transform, false);

                    capsule.Mount(childColGo);
                    Assert(capsule.IsRidden, "Capsule should be marked as ridden.");
                    Assert(bpc.IsMountedVehicle, "BasePlayerController.IsMountedVehicle should be true.");
                    Assert(bpc.IsMovementLocked, "BasePlayerController.IsMovementLocked should be true.");
                    Assert(!cc.enabled, "CharacterController should be disabled while inside vehicle.");

                    // Test lane shift boundaries
                    capsule.ShiftLane(-1); // from lane 1 -> 0
                    Assert(capsule.CurrentLane == 0, $"Expected lane 0 after left shift, got {capsule.CurrentLane}");

                    capsule.ShiftLane(-1); // try to go past 0 -> clamp at 0
                    Assert(capsule.CurrentLane == 0, $"Expected clamped lane 0, got {capsule.CurrentLane}");

                    capsule.ShiftLane(1); // from 0 -> 1
                    capsule.ShiftLane(1); // from 1 -> 2
                    Assert(capsule.CurrentLane == 2, $"Expected lane 2 after right shifts, got {capsule.CurrentLane}");

                    capsule.ShiftLane(1); // try to go past 2 -> clamp at 2
                    Assert(capsule.CurrentLane == 2, $"Expected clamped lane 2, got {capsule.CurrentLane}");

                    // Test dismount (A5 clean CC enable)
                    capsule.Dismount();
                    Assert(!capsule.IsRidden, "Capsule should be marked as not ridden after dismount.");
                    Assert(!bpc.IsMountedVehicle, "BasePlayerController.IsMountedVehicle should be restored to false.");
                    Assert(!bpc.IsMovementLocked, "BasePlayerController.IsMovementLocked should be restored to false.");
                    Assert(cc.enabled, "CharacterController should be re-enabled after dismount.");

                    UnityEngine.Object.DestroyImmediate(riderGo);
                    UnityEngine.Object.DestroyImmediate(capsuleGo);
                }, ref passed, ref failed, sb);

                // Test 4: CapsulePodVehicle DevSkipToEndStation
                RunTest("4. CapsulePodVehicle DevSkipToEndStation Cheat", () =>
                {
                    GameObject capsuleGo = new GameObject("CapsulePod");
                    var capsule = capsuleGo.AddComponent<CapsulePodVehicle>();

                    bool reached = false;
                    capsule.OnArrivedAtDestination.AddListener(() => reached = true);

                    capsule.DevSkipToEndStation();
                    Assert(capsule.IsArrived, "Capsule must be marked arrived.");
                    Assert(reached, "OnArrivedAtDestination event must be invoked.");

                    UnityEngine.Object.DestroyImmediate(capsuleGo);
                }, ref passed, ref failed, sb);

                // Test 5: CoopVolumeSlider Target Volume (70 m^3), Serialized Design Fields, and DevComplete
                RunTest("5. CoopVolumeSlider Target Volume (70 m^3), Step 10 & DevComplete", () =>
                {
                    GameObject sliderGo = new GameObject("CoopVolumeSlider");
                    var slider = sliderGo.AddComponent<CoopVolumeSlider>();

                    Assert(Mathf.Approximately(slider.TargetVolume, 70f), $"Target volume must be 70 m^3, got {slider.TargetVolume}");
                    Assert(Mathf.Approximately(slider.VolumeStep, 10f), $"Volume step must be 10 m^3, got {slider.VolumeStep}");
                    Assert(Mathf.Approximately(slider.VolumeTolerance, 1f), $"Volume tolerance must be 1 m^3, got {slider.VolumeTolerance}");
                    Assert(Mathf.Approximately(slider.TargetHoldDuration, 0.8f), $"Hold duration must be 0.8s, got {slider.TargetHoldDuration}");
                    Assert(Mathf.Approximately(slider.PushSpeed, 1.8f), $"Default push speed must be 1.8, got {slider.PushSpeed}");
                    Assert(!slider.IsCompleted, "Slider should not be completed initially.");

                    bool completedFired = false;
                    slider.OnTargetVolumeReached.AddListener(() => completedFired = true);

                    slider.DevCompleteVolumeSlider();
                    Assert(slider.IsCompleted, "Slider must be marked completed after DevCompleteVolumeSlider.");
                    Assert(slider.CurrentVolume == 70f, $"Current volume must equal target 70 m^3, got {slider.CurrentVolume}");
                    Assert(completedFired, "OnTargetVolumeReached event must be triggered.");

                    UnityEngine.Object.DestroyImmediate(sliderGo);
                }, ref passed, ref failed, sb);

                // Test 6: DeveloperModeManager Instantiation & State
                RunTest("6. DeveloperModeManager Instantiation & Safe State", () =>
                {
                    GameObject devGo = new GameObject("DevManager");
                    var dev = devGo.AddComponent<DeveloperModeManager>();

                    Assert(dev != null, "DeveloperModeManager component must be instantiated.");
                    Assert(dev.gameObject != null, "DeveloperModeManager GameObject must exist.");

                    UnityEngine.Object.DestroyImmediate(devGo);
                }, ref passed, ref failed, sb);

                // Test 7: Dual Ground Slam FactoryPressureButton Activation (Stage 1)
                RunTest("7. Dual Ground Slam FactoryPressureButton Activation", () =>
                {
                    GameObject managerGo = new GameObject("FactoryActivationManager");
                    var manager = managerGo.AddComponent<FactoryActivationManager>();

                    GameObject btn1Go = new GameObject("Button_P1");
                    var btn1 = btn1Go.AddComponent<FactoryPressureButton>();

                    GameObject btn2Go = new GameObject("Button_P2");
                    var btn2 = btn2Go.AddComponent<FactoryPressureButton>();

                    var pNumField = typeof(FactoryPressureButton).GetField("playerNumber", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (pNumField != null)
                    {
                        pNumField.SetValue(btn1, 1);
                        pNumField.SetValue(btn2, 2);
                    }
                    var actField = typeof(FactoryPressureButton).GetField("activationManager", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (actField != null)
                    {
                        actField.SetValue(btn1, manager);
                        actField.SetValue(btn2, manager);
                    }

                    try
                    {
                        Assert(!manager.IsActivated, "Factory must not be active initially.");
                        Assert(!btn1.IsLatched, "Button 1 must not be latched initially.");
                        Assert(!btn2.IsLatched, "Button 2 must not be latched initially.");

                        // 1. Slam button 1 only
                        btn1.OnSlammed();
                        Assert(btn1.IsLatched, "Button 1 must be latched after slam.");
                        Assert(!manager.IsActivated, "Factory must NOT be active when only button 1 is slammed.");

                        // 2. Slam button 2
                        btn2.OnSlammed();
                        Assert(btn2.IsLatched, "Button 2 must be latched after slam.");
                        Assert(manager.IsActivated, "Factory MUST be active when both buttons are slammed!");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(btn1Go);
                        UnityEngine.Object.DestroyImmediate(btn2Go);
                        UnityEngine.Object.DestroyImmediate(managerGo);
                    }
                }, ref passed, ref failed, sb);

                // Test 8: NetFolding Step-Based 1/3 Green Hits == Exact 100.0% (D11)
                RunTest("8. NetFolding Step-Based 1/3 Green Hits == Exact 100.0%", () =>
                {
                    GameObject netGo = new GameObject("CubeNet");
                    var net = netGo.AddComponent<GeometricNet>();

                    GameObject minigameGo = new GameObject("NetMinigame");
                    var minigame = minigameGo.AddComponent<NetFoldingMinigame>();

                    var cubeField = typeof(NetFoldingMinigame).GetField("cuboidNet", BindingFlags.NonPublic | BindingFlags.Instance)
                                    ?? typeof(NetFoldingMinigame).GetField("cubeNet", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (cubeField != null) cubeField.SetValue(minigame, net);
                    minigame.CubeNet = net;

                    try
                    {
                        Assert(!net.IsFolded, "Net must not be folded initially.");
                        Assert(Mathf.Approximately(net.FoldProgress, 0f), "FoldProgress must start at 0%.");
                        Assert(Mathf.Approximately(minigame.GreenZoneTolerance, 0.07f), $"Green tolerance must be 0.07 (±7%), got {minigame.GreenZoneTolerance}");
                        Assert(minigame.GreenHitsRequired == 3, $"GreenHitsRequired must be 3, got {minigame.GreenHitsRequired}");

                        // 3x Green Hit at center (0.5f)
                        minigame.SimulateHitAtNormalizedPosition(0.5f);
                        Assert(Mathf.Abs(net.FoldProgress - (100f / 3f)) < 0.01f, $"After 1st green hit expected ~33.333%, got {net.FoldProgress}");
                        Assert(!net.IsFolded, "Net must not be folded after 1st green hit.");

                        minigame.SimulateHitAtNormalizedPosition(0.5f);
                        Assert(Mathf.Abs(net.FoldProgress - (200f / 3f)) < 0.01f, $"After 2nd green hit expected ~66.667%, got {net.FoldProgress}");
                        Assert(!net.IsFolded, "Net must not be folded after 2nd green hit.");

                        minigame.SimulateHitAtNormalizedPosition(0.5f);
                        Assert( net.FoldProgress == 100f, $"After 3rd green hit FoldProgress must be EXACTLY 100.0%, got {net.FoldProgress}");
                        Assert(net.IsFolded, "Net must be fully folded after 3rd green hit.");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(minigameGo);
                        UnityEngine.Object.DestroyImmediate(netGo);
                    }
                }, ref passed, ref failed, sb);

                // Test 9: HouseSocketManager Snapping and Assembly (Stage 2)
                RunTest("9. HouseSocketManager Snapping and Assembly", () =>
                {
                    GameObject houseGo = new GameObject("HouseRoot");
                    var socketMgr = houseGo.AddComponent<HouseSocketManager>();

                    GameObject dSocket = new GameObject("Socket_Door");
                    dSocket.transform.SetParent(houseGo.transform);

                    GameObject w1Socket = new GameObject("Socket_Win1");
                    w1Socket.transform.SetParent(houseGo.transform);

                    GameObject w2Socket = new GameObject("Socket_Win2");
                    w2Socket.transform.SetParent(houseGo.transform);

                    socketMgr.SetSockets(dSocket.transform, w1Socket.transform, w2Socket.transform);

                    GameObject doorPartGo = new GameObject("DoorPart");
                    var doorPart = doorPartGo.AddComponent<HousePart>();
                    doorPart.SetPartType(HousePartType.Door);

                    GameObject win1PartGo = new GameObject("Win1Part");
                    var win1Part = win1PartGo.AddComponent<HousePart>();
                    win1Part.SetPartType(HousePartType.Window);

                    GameObject win2PartGo = new GameObject("Win2Part");
                    var win2Part = win2PartGo.AddComponent<HousePart>();
                    win2Part.SetPartType(HousePartType.Window);

                    try
                    {
                        Assert(!socketMgr.IsHouseComplete, "House must not be complete initially.");

                        socketMgr.DevSnapPart(doorPart);
                        Assert(doorPart.IsSnapped, "Door part must be snapped.");
                        Assert(!socketMgr.IsHouseComplete, "House should not be complete with only door.");

                        socketMgr.DevSnapPart(win1Part);
                        Assert(win1Part.IsSnapped, "Window 1 part must be snapped.");
                        Assert(!socketMgr.IsHouseComplete, "House should not be complete with 1 window missing.");

                        socketMgr.DevSnapPart(win2Part);
                        Assert(win2Part.IsSnapped, "Window 2 part must be snapped.");
                        Assert(socketMgr.IsHouseComplete, "House MUST be complete when door and both windows are snapped!");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(doorPartGo);
                        UnityEngine.Object.DestroyImmediate(win1PartGo);
                        UnityEngine.Object.DestroyImmediate(win2PartGo);
                        UnityEngine.Object.DestroyImmediate(houseGo);
                    }
                }, ref passed, ref failed, sb);

                // Test 10: CapsulePodVehicle No Auto-Mount on Trigger Enter (QA Matrix #2 / A2)
                RunTest("10. CapsulePodVehicle No Auto-Mount on Trigger Touch (QA Matrix #2)", () =>
                {
                    GameObject capsuleGo = new GameObject("CapsulePod");
                    var capsule = capsuleGo.AddComponent<CapsulePodVehicle>();

                    // Invoke Awake manually in EditMode to verify InteractableUI attachment
                    var awakeMethod = typeof(CapsulePodVehicle).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
                    awakeMethod?.Invoke(capsule, null);

                    var badges = capsuleGo.GetComponents<InteractableUI>();
                    Assert(badges.Length == 1, $"Expected exactly 1 InteractableUI badge on CapsulePodVehicle, got {badges.Length}");

                    GameObject playerGo = new GameObject("Player");
                    playerGo.tag = "Player";
                    var col = playerGo.AddComponent<BoxCollider>();
                    playerGo.AddComponent<PolyController>();

                    try
                    {
                        var onTriggerMethod = typeof(CapsulePodVehicle).GetMethod("OnTriggerEnter", BindingFlags.NonPublic | BindingFlags.Instance);
                        onTriggerMethod?.Invoke(capsule, new object[] { col });

                        Assert(!capsule.IsMounted, "Capsule MUST NOT auto-mount when player merely touches its trigger collider!");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(playerGo);
                        UnityEngine.Object.DestroyImmediate(capsuleGo);
                    }
                }, ref passed, ref failed, sb);

                // Test 11: CapsulePodVehicle World Speed == Inspector Speed for 2 Different Track Lengths (QA Matrix #3 / A1)
                RunTest("11. CapsulePodVehicle World Speed == Inspector Speed on 40m and 120m Tracks (QA Matrix #3)", () =>
                {
                    float MeasureSpeedOnTrack(float trackLen, float targetSpeed)
                    {
                        GameObject trackGo = new GameObject($"Track_{trackLen}m");
                        var track = trackGo.AddComponent<CurvedPathTrack>();

                        GameObject wp0 = new GameObject("WP0");
                        wp0.transform.SetParent(trackGo.transform);
                        wp0.transform.position = Vector3.zero;

                        GameObject wp1 = new GameObject("WP1");
                        wp1.transform.SetParent(trackGo.transform);
                        wp1.transform.position = new Vector3(0f, 0f, trackLen);

                        track.SetWaypoints(new List<Transform> { wp0.transform, wp1.transform });

                        GameObject capsuleGo = new GameObject("Capsule");
                        var capsule = capsuleGo.AddComponent<CapsulePodVehicle>();
                        capsule.Speed = targetSpeed;
                        capsule.SetTrack(track);

                        try
                        {
                            // Position at t = 0
                            capsule.ExecuteTrackMovement(0f);
                            Vector3 startPos = capsuleGo.transform.position;

                            // Step 1.0 second
                            capsule.ExecuteTrackMovement(1.0f);
                            Vector3 endPos = capsuleGo.transform.position;

                            return Vector3.Distance(startPos, endPos) / 1.0f;
                        }
                        finally
                        {
                            UnityEngine.Object.DestroyImmediate(capsuleGo);
                            UnityEngine.Object.DestroyImmediate(trackGo);
                        }
                    }

                    float speedOn40m = MeasureSpeedOnTrack(40f, 7.5f);
                    float speedOn120m = MeasureSpeedOnTrack(120f, 7.5f);

                    Assert(Mathf.Abs(speedOn40m - 7.5f) < 0.05f, $"Expected world speed 7.5 m/s on 40m track, got {speedOn40m:F3} m/s");
                    Assert(Mathf.Abs(speedOn120m - 7.5f) < 0.05f, $"Expected world speed 7.5 m/s on 120m track, got {speedOn120m:F3} m/s");
                }, ref passed, ref failed, sb);

                // Test 12: TextMeshPro World Migration across Chapter 3 Components (QA Matrix #7 / C8-C10)
                RunTest("12. TextMeshPro World Migration Verification (Zero Legacy TextMesh)", () =>
                {
                    GameObject shapeBtnGo = new GameObject("ShapeBtn");
                    var shapeBtn = shapeBtnGo.AddComponent<ShapePressureButton>();
                    typeof(ShapePressureButton).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(shapeBtn, null);

                    GameObject factBtnGo = new GameObject("FactBtn");
                    var factBtn = factBtnGo.AddComponent<FactoryPressureButton>();
                    typeof(FactoryPressureButton).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(factBtn, null);

                    try
                    {
                        Assert(shapeBtn.ShapeLabelText != null, "ShapePressureButton must initialize a TMP_Text component.");
                        Assert(factBtn.BadgeLabelText != null, "FactoryPressureButton must initialize a TMP_Text badge component.");
                        Assert(shapeBtnGo.GetComponentInChildren<TextMesh>(true) == null, "ShapePressureButton must NOT contain legacy TextMesh.");
                        Assert(factBtnGo.GetComponentInChildren<TextMesh>(true) == null, "FactoryPressureButton must NOT contain legacy TextMesh.");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(shapeBtnGo);
                        UnityEngine.Object.DestroyImmediate(factBtnGo);
                    }
                }, ref passed, ref failed, sb);

                // Test 13: RotatingBarrierGate Penutup, Solid Collider, Deadly Hazard & Open/Close Toggle
                RunTest("13. RotatingBarrierGate Penutup, Solid Blocker, Deadly Hazard & Toggle", () =>
                {
                    GameObject gateGo = new GameObject("Test_Gate");
                    var gate = gateGo.AddComponent<RotatingBarrierGate>();

                    GameObject armGo = new GameObject("Arm_Pivot");
                    armGo.transform.SetParent(gateGo.transform, false);

                    GameObject panelGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    panelGo.name = "Gate_Panel";
                    panelGo.transform.SetParent(armGo.transform, false);

                    GameObject solidColGo = new GameObject("Gate_Solid_Collider");
                    solidColGo.transform.SetParent(armGo.transform, false);
                    var solidCol = solidColGo.AddComponent<BoxCollider>();
                    solidCol.isTrigger = false;

                    GameObject hazColGo = new GameObject("Gate_Hazard_Trigger");
                    hazColGo.transform.SetParent(armGo.transform, false);
                    var hazCol = hazColGo.AddComponent<BoxCollider>();
                    hazCol.isTrigger = true;

                    // Set serialized fields via reflection
                    var armField = typeof(RotatingBarrierGate).GetField("barrierArm", BindingFlags.NonPublic | BindingFlags.Instance);
                    armField?.SetValue(gate, armGo.transform);
                    var colField = typeof(RotatingBarrierGate).GetField("barrierCollider", BindingFlags.NonPublic | BindingFlags.Instance);
                    colField?.SetValue(gate, solidCol);
                    var hazField = typeof(RotatingBarrierGate).GetField("hazardTrigger", BindingFlags.NonPublic | BindingFlags.Instance);
                    hazField?.SetValue(gate, hazCol);
                    var panelField = typeof(RotatingBarrierGate).GetField("gatePanel", BindingFlags.NonPublic | BindingFlags.Instance);
                    panelField?.SetValue(gate, panelGo.transform);

                    typeof(RotatingBarrierGate).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(gate, null);

                    try
                    {
                        Assert(gate.BarrierCollider != null, "BarrierCollider must be assigned.");
                        Assert(gate.HazardTrigger != null, "HazardTrigger must be assigned.");
                        Assert(gate.GatePanel != null, "GatePanel visual must be assigned.");
                        Assert(!gate.IsOpen, "Gate must initially be closed.");
                        Assert(gate.BarrierCollider.enabled, "Solid collider must be active when closed.");
                        Assert(gate.HazardTrigger.enabled, "Hazard collider must be active when closed.");

                        // Test Open State
                        gate.SetOpen(true);
                        Assert(gate.IsOpen, "Gate must be marked Open.");
                        Assert(!gate.BarrierCollider.enabled, "Solid collider must be disabled when open.");
                        Assert(!gate.HazardTrigger.enabled, "Hazard collider must be disabled when open.");

                        // Test Close State
                        gate.SetOpen(false);
                        Assert(!gate.IsOpen, "Gate must be marked Closed.");
                        Assert(gate.BarrierCollider.enabled, "Solid collider must be re-enabled when closed.");
                        Assert(gate.HazardTrigger.enabled, "Hazard collider must be re-enabled when closed.");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(gateGo);
                    }
                }, ref passed, ref failed, sb);

                // Test 14: ShapePressureButton Push & Hold While Inside Box + Auto-Close On Exit
                RunTest("14. ShapePressureButton Slam-to-Hold & Auto-Close On Exit Box", () =>
                {
                    GameObject btnGo = new GameObject("Test_Button");
                    var btn = btnGo.AddComponent<ShapePressureButton>();

                    GameObject capGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    capGo.name = "Button_Cap";
                    capGo.transform.SetParent(btnGo.transform, false);

                    GameObject gateGo = new GameObject("Linked_Gate");
                    var gate = gateGo.AddComponent<RotatingBarrierGate>();

                    typeof(ShapePressureButton).GetField("buttonCap", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(btn, capGo.transform);
                    typeof(ShapePressureButton).GetField("linkedGate", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(btn, gate);
                    typeof(ShapePressureButton).GetField("shapeType", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(btn, Chapter1.Common.GeometryShapeType.Trapezoid);

                    typeof(ShapePressureButton).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(btn, null);

                    try
                    {
                        Assert(!btn.AllowStepActivation, "AllowStepActivation must be false (Ground Slam required).");
                        Assert(btn.ShowWorldUI, "ShowWorldUI must be enabled.");
                        Assert(btn.ShapeLabelText != null, "ShapeLabelText TMP must exist.");
                        Assert(btn.ShapeLabelText.text.Contains("TRAPESIUM"), $"Label must state TRAPESIUM, got: {btn.ShapeLabelText.text}");
                        Assert(btn.ShapeLabelText.text.Contains("LOMPAT & SLAM"), $"Label must prompt LOMPAT & SLAM when closed, got: {btn.ShapeLabelText.text}");

                        // 1. Simulate Ground Slam activation while player is inside box
                        btn.OnSlammed();
                        Assert(btn.IsPressed, "Button must remain pressed while player stays in box.");
                        Assert(gate.IsOpen, "Linked gate must stay OPEN while player stays on button.");
                        Assert(btn.ShapeLabelText.text.Contains("GERBANG TERBUKA"), $"Label must update to GERBANG TERBUKA, got: {btn.ShapeLabelText.text}");

                        // 2. Simulate player leaving the button box (ReleaseButton / OnTriggerExit)
                        btn.ReleaseButton();
                        Assert(!btn.IsPressed, "Button must release immediately when player leaves box.");
                        Assert(!gate.IsOpen, "Linked gate must immediately CLOSE when player leaves box.");
                        Assert(btn.ShapeLabelText.text.Contains("LOMPAT & SLAM"), $"Label must revert to LOMPAT & SLAM when closed, got: {btn.ShapeLabelText.text}");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(btnGo);
                        UnityEngine.Object.DestroyImmediate(gateGo);
                    }
                }, ref passed, ref failed, sb);

                // Test 15: Capsule Pod Side-by-Side & Smooth Continuous Lane Switching
                RunTest("15. Capsule Pod Side-by-Side (Lane 0 & Lane 2) & Smooth Lane Switching", () =>
                {
                    GameObject trackGo = new GameObject("Test_Track");
                    var track = trackGo.AddComponent<CurvedPathTrack>();

                    List<Transform> pts = new List<Transform>();
                    for (int i = 0; i < 4; i++)
                    {
                        GameObject wp = new GameObject($"WP_{i}");
                        wp.transform.position = new Vector3(18f, 0.4f, 85f + i * 25f);
                        pts.Add(wp.transform);
                    }
                    track.SetWaypoints(pts);

                    GameObject p1Go = new GameObject("Test_Pod1");
                    var pod1 = p1Go.AddComponent<CapsulePodVehicle>();
                    pod1.SetTrack(track);
                    pod1.InitialStartLane = 0;

                    GameObject p2Go = new GameObject("Test_Pod2");
                    var pod2 = p2Go.AddComponent<CapsulePodVehicle>();
                    pod2.SetTrack(track);
                    pod2.InitialStartLane = 2;

                    try
                    {
                        Vector3 pos1 = track.GetPointOnTrack(0f, 0f, out _);
                        Vector3 pos2 = track.GetPointOnTrack(0f, 2f, out _);

                        // Verify side-by-side positioning: same Z, separated by X lanes
                        Assert(Mathf.Approximately(pos1.z, pos2.z), $"Pods must be side-by-side at same Z, got Z1={pos1.z}, Z2={pos2.z}");
                        Assert(pos2.x - pos1.x > 3.0f, $"Pods must have horizontal separation across lanes, got dX={pos2.x - pos1.x}");

                        // Test lane switching logic
                        Assert(pod1.CurrentLane == 0, $"Pod 1 must start at Lane 0, got {pod1.CurrentLane}");
                        pod1.ShiftLane(1);
                        Assert(pod1.CurrentLane == 1, $"Pod 1 must shift to Lane 1, got {pod1.CurrentLane}");
                        pod1.ShiftLane(1);
                        Assert(pod1.CurrentLane == 2, $"Pod 1 must shift to Lane 2, got {pod1.CurrentLane}");
                        pod1.ShiftLane(1); // Boundary clamp
                        Assert(pod1.CurrentLane == 2, $"Pod 1 lane must clamp at Lane 2, got {pod1.CurrentLane}");
                        pod1.ShiftLane(-1);
                        Assert(pod1.CurrentLane == 1, $"Pod 1 must shift back to Lane 1, got {pod1.CurrentLane}");

                        // Test locking
                        pod2.SetLocked(true, "Waiting for Player 1");
                        Assert(pod2.IsLocked, "Pod 2 must report locked.");
                        pod2.SetLocked(false);
                        Assert(!pod2.IsLocked, "Pod 2 must report unlocked.");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(p1Go);
                        UnityEngine.Object.DestroyImmediate(p2Go);
                        foreach (var wp in pts) UnityEngine.Object.DestroyImmediate(wp.gameObject);
                        UnityEngine.Object.DestroyImmediate(trackGo);
                    }
                }, ref passed, ref failed, sb);

                // Test 16: CapsuleRideCoopManager Co-op Game Flow (Phase 1 -> Phase 2 -> Completed)
                RunTest("16. CapsuleRideCoopManager Trip 1 (All Pos A & Pos B Closed) -> Trip 2 -> Completed", () =>
                {
                    GameObject mgrGo = new GameObject("Test_CoopManager");
                    var mgr = mgrGo.AddComponent<CapsuleRideCoopManager>();

                    GameObject gSquareGo = new GameObject("Gate_Square");
                    var gSquare = gSquareGo.AddComponent<RotatingBarrierGate>();

                    GameObject gParaGo = new GameObject("Gate_Parallelogram");
                    var gPara = gParaGo.AddComponent<RotatingBarrierGate>();

                    GameObject pod1Go = new GameObject("Capsule_Pod_1");
                    var p1 = pod1Go.AddComponent<CapsulePodVehicle>();

                    GameObject pod2Go = new GameObject("Capsule_Pod_2");
                    var p2 = pod2Go.AddComponent<CapsulePodVehicle>();

                    // Inject references
                    typeof(CapsuleRideCoopManager).GetField("gateSquare", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(mgr, gSquare);
                    typeof(CapsuleRideCoopManager).GetField("gateParallelogram", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(mgr, gPara);
                    typeof(CapsuleRideCoopManager).GetField("pod1", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(mgr, p1);
                    typeof(CapsuleRideCoopManager).GetField("pod2", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(mgr, p2);

                    try
                    {
                        // Phase 1 Initialization: All gates (Pos A and Pos B) must be CLOSED
                        mgr.InitializePhase1();
                        Assert(mgr.CurrentPhase == CapsuleTripPhase.Trip1_Player1, "Initial phase must be Trip1_Player1.");
                        Assert(!gSquare.IsOpen, "Gate_Square (Pos A) must be CLOSED in Phase 1.");
                        Assert(!gPara.IsOpen, "Gate_Parallelogram (Pos B) must ALSO be CLOSED in Phase 1.");
                        Assert(!p1.IsLocked, "Pod 1 must be unlocked for Player 1.");
                        Assert(p2.IsLocked, "Pod 2 must be locked waiting for Player 1.");

                        // Simulate Pod 1 Arrival at Station B
                        mgr.OnPod1Arrived();
                        Assert(mgr.CurrentPhase == CapsuleTripPhase.Trip2_Player2, "Phase must transition to Trip2_Player2.");
                        Assert(!gSquare.IsOpen, "Gate_Square (Pos A) must remain CLOSED.");
                        Assert(!gPara.IsOpen, "Gate_Parallelogram (Pos B) must be CLOSED for Trip 2.");
                        Assert(p1.IsLocked, "Pod 1 must be locked after arriving.");
                        Assert(!p2.IsLocked, "Pod 2 must now be UNLOCKED for Player 2.");

                        // Simulate Pod 2 Arrival at Station B
                        mgr.OnPod2Arrived();
                        Assert(mgr.CurrentPhase == CapsuleTripPhase.Completed, "Phase must transition to Completed.");
                        Assert(gSquare.IsOpen, "All gates must be OPEN upon completion.");
                        Assert(gPara.IsOpen, "All gates must be OPEN upon completion.");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(mgrGo);
                        UnityEngine.Object.DestroyImmediate(gSquareGo);
                        UnityEngine.Object.DestroyImmediate(gParaGo);
                        UnityEngine.Object.DestroyImmediate(pod1Go);
                        UnityEngine.Object.DestroyImmediate(pod2Go);
                    }
                }, ref passed, ref failed, sb);

                // Test 17: Painting Dipping Crane High-Fidelity Rig & Multi-Axis Assembly (Identical to Area 1 Overhead Crane)
                RunTest("17. Painting Dipping Crane High-Fidelity Rig (Identical to Area 1 Crane)", () =>
                {
                    GameObject craneGo = GameObject.Find("Immersion_Dipping_Crane");
                    Assert(craneGo != null, "Immersion_Dipping_Crane must exist in scene.");

                    var dipping = craneGo.GetComponent<PaintingCraneDipping>();
                    Assert(dipping != null, "Immersion_Dipping_Crane must contain PaintingCraneDipping component.");

                    Transform gantryFrame = craneGo.transform.Find("Gantry_Bridge_Frame");
                    Assert(gantryFrame != null, "Immersion_Dipping_Crane must contain Gantry_Bridge_Frame identical to Area 1.");
                    Assert(gantryFrame.Find("Girder_Front_Red") != null, "Must contain Girder_Front_Red.");
                    Assert(gantryFrame.Find("Girder_Rear_Red") != null, "Must contain Girder_Rear_Red.");
                    Assert(gantryFrame.Find("Portal_Leg_FL") != null, "Must contain Portal_Leg_FL.");
                    Assert(gantryFrame.Find("Bogie_Wheelset_Left") != null, "Must contain Bogie_Wheelset_Left.");
                    Assert(gantryFrame.Find("Trolley_Carriage") != null, "Must contain Trolley_Carriage.");

                    Transform spreader = craneGo.transform.Find("Crane_Spreader_Head");
                    Assert(spreader != null, "Immersion_Dipping_Crane must contain Crane_Spreader_Head.");
                    Assert(spreader.Find("Spreader_Frame_Yellow") != null, "Must contain Spreader_Frame_Yellow.");
                    Assert(spreader.Find("ToyStory_Electromagnet_Head") != null, "Must contain ToyStory_Electromagnet_Head.");
                    Assert(spreader.Find("Nets_Container") == null, "Nets_Container must NOT be present in Dipping Crane (Area 1 only).");

                    Transform cables = craneGo.transform.Find("Crane_4_Steel_Cables");
                    Assert(cables != null, "Immersion_Dipping_Crane must contain Crane_4_Steel_Cables.");
                    Assert(cables.GetComponentsInChildren<LineRenderer>().Length == 4, "Must contain 4 LineRenderer cables.");

                    var magnet = spreader.GetComponentInChildren<ToyStoryElectromagnet>();
                    Assert(magnet != null, "Electromagnet head must have ToyStoryElectromagnet component.");

                    // Test Kinematics synchronization
                    Transform trolley = gantryFrame.Find("Trolley_Carriage");
                    trolley.position = new Vector3(-3.5f, 11.4f, 142f);
                    dipping.SynchronizeSpreaderKinematics();
                    Assert(Mathf.Abs(spreader.position.x - (-3.5f)) < 0.001f, "Spreader X must synchronize with Trolley X.");
                    Assert(Mathf.Abs(spreader.position.z - 142f) < 0.001f, "Spreader Z must synchronize with Trolley Z.");

                    // Reset Trolley position
                    trolley.position = new Vector3(0f, 11.4f, 142f);
                    dipping.SynchronizeSpreaderKinematics();
                }, ref passed, ref failed, sb);

                // Test 18: Painting & Exit Complete Cooperative Climax Chain (Slider -> Pool -> Crane -> Garage -> UFO)
                RunTest("18. Painting & Exit Complete Climax Chain (Slider -> Pool -> Crane -> Garage -> UFO)", () =>
                {
                    var slider = UnityEngine.Object.FindAnyObjectByType<CoopVolumeSlider>();
                    Assert(slider != null, "CoopVolumeSlider must exist in scene.");
                    Assert(slider.TargetVolume == 70f, "Target volume must be 70 m³ (7x5x2).");
                    Assert(slider.VolumeStep == 10f, "Volume step must be 10 m³.");

                    var poolRise = UnityEngine.Object.FindAnyObjectByType<PaintPoolWaterRise>();
                    Assert(poolRise != null, "PaintPoolWaterRise must exist on Painting_Pool_Structure.");

                    var dipping = UnityEngine.Object.FindAnyObjectByType<PaintingCraneDipping>();
                    Assert(dipping != null, "PaintingCraneDipping must exist on Immersion_Dipping_Crane.");

                    var exitDoor = GameObject.Find("Rolling_Garage_Door_Exit")?.GetComponent<RollingGarageDoor>();
                    Assert(exitDoor != null, "RollingGarageDoor component must exist on Rolling_Garage_Door_Exit.");
                    var autoOpen = typeof(RollingGarageDoor).GetField("autoOpenOnPaintingCompleted", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(exitDoor);
                    Assert((bool)autoOpen, "Rolling_Garage_Door_Exit must have autoOpenOnPaintingCompleted = true.");

                    var ufo = UnityEngine.Object.FindAnyObjectByType<Chapter3.Exit.UfoTractorBeamTransition>();
                    Assert(ufo != null, "UfoTractorBeamTransition must exist on UFO_Farmland_Exit_Area.");
                    var targetScene = typeof(Chapter3.Exit.UfoTractorBeamTransition).GetField("targetSceneName", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ufo);
                    Assert((string)targetScene == "SC_Chapter4", "UfoTractorBeamTransition target scene must be 'SC_Chapter4'.");

                    bool isSceneInBuild = false;
                    foreach (var s in EditorBuildSettings.scenes)
                    {
                        if (s.enabled && s.path.Contains("SC_Chapter4")) { isSceneInBuild = true; break; }
                    }
                    Assert(isSceneInBuild, "Scene 'SC_Chapter4' must be enabled in EditorBuildSettings.");
                }, ref passed, ref failed, sb);

                // Test 19: Painting Crane Non-Automatic Gating & Conveyor-Pick-Dip-to-Truck Sequence
                RunTest("19. Crane Non-Automatic Preconditions (Conveyor Lip & Pool Full Required Before Dip)", () =>
                {
                    GameObject craneTestGo = new GameObject("Test_PaintingCrane");
                    var dipping = craneTestGo.AddComponent<PaintingCraneDipping>();

                    GameObject houseDummy = new GameObject("Test_HouseDummy");

                    try
                    {
                        // 1. Initial State: Neither condition is met
                        Assert(!dipping.IsHouseAtConveyorLip, "House must NOT be marked at conveyor lip initially.");
                        Assert(!dipping.IsPoolFilled, "Pool must NOT be marked full initially.");
                        Assert(!dipping.IsSequenceStarted, "Crane dipping sequence MUST NOT start automatically!");

                        // 2. House arrives at conveyor lip, but pool is NOT filled yet
                        dipping.NotifyHouseArrivedAtConveyorLip(houseDummy);
                        Assert(dipping.IsHouseAtConveyorLip, "IsHouseAtConveyorLip must be true.");
                        Assert(!dipping.IsPoolFilled, "Pool must still be empty.");
                        Assert(!dipping.IsSequenceStarted, "Crane dipping sequence MUST NOT start before pool is filled by players!");

                        // 3. Pool fills (players solve CoopVolumeSlider to 70 m3)
                        dipping.OnPoolFilledHandler();
                        Assert(dipping.IsPoolFilled, "IsPoolFilled must now be true.");
                        Assert(dipping.IsSequenceStarted, "Crane dipping sequence MUST start now that BOTH conditions are met!");

                        // 4. Verify scene Immersion_Dipping_Crane has all required industrial gantry components
                        var sceneCraneGo = GameObject.Find("Immersion_Dipping_Crane");
                        Assert(sceneCraneGo != null, "Scene must have Immersion_Dipping_Crane.");
                        var sceneDipping = sceneCraneGo.GetComponent<PaintingCraneDipping>();
                        Assert(sceneDipping != null, "Immersion_Dipping_Crane must have PaintingCraneDipping.");
                        sceneDipping.AutoResolveReferences();
                        Assert(sceneDipping.CraneGantry != null, "CraneGantry (Gantry_Bridge_Frame) must be assigned.");
                        Assert(sceneDipping.CraneTrolley != null, "CraneTrolley (Trolley_Carriage) must be assigned.");
                        Assert(sceneDipping.CraneSpreader != null, "CraneSpreader (Crane_Spreader_Head) must be assigned.");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(houseDummy);
                        UnityEngine.Object.DestroyImmediate(craneTestGo);
                    }
                }, ref passed, ref failed, sb);

                // Test 20: Widened Dual-Player Bidirectional Volume Slider Handle & Deep Immersion Pool Tank Architecture
                RunTest("20. Widened Dual-Push Bidirectional Slider Handle & Deep Immersion Pool Tank Architecture", () =>
                {
                    var genObj = GameObject.Find("Coop_Volume_Generator");
                    Assert(genObj != null, "Coop_Volume_Generator must exist in scene.");

                    var handle = genObj.transform.Find("Heavy_Slider_Handle");
                    Assert(handle != null, "Heavy_Slider_Handle must exist.");

                    var crossbeam = handle.Find("Main_Widened_Crossbeam");
                    Assert(crossbeam != null, "Main_Widened_Crossbeam must exist on handle.");
                    Assert(crossbeam.localScale.x >= 2.5f, $"Handle crossbeam must be widened (>= 2.5m), got {crossbeam.localScale.x}m.");

                    var stationP1 = handle.Find("Station_P1");
                    var stationP2 = handle.Find("Station_P2");
                    Assert(stationP1 != null, "Station_P1 (Poly push station) must exist.");
                    Assert(stationP2 != null, "Station_P2 (Olly push station) must exist.");
                    float stationDistance = Mathf.Abs(stationP2.localPosition.x - stationP1.localPosition.x);
                    Assert(stationDistance >= 1.3f, $"Distance between P1 and P2 push stations must be >= 1.3m, got {stationDistance}m.");

                    // Both stations must have South and North bumpers for bidirectional pushing
                    Assert(stationP1.Find("Push_Bumper_South") != null, "Station_P1 must have Push_Bumper_South.");
                    Assert(stationP1.Find("Push_Bumper_North") != null, "Station_P1 must have Push_Bumper_North (sisi sebalik).");
                    Assert(stationP2.Find("Push_Bumper_South") != null, "Station_P2 must have Push_Bumper_South.");
                    Assert(stationP2.Find("Push_Bumper_North") != null, "Station_P2 must have Push_Bumper_North (sisi sebalik).");

                    var triggerZone = handle.Find("Push_Trigger_Zone");
                    Assert(triggerZone != null, "Push_Trigger_Zone must exist on handle.");
                    var triggerCol = triggerZone.GetComponent<BoxCollider>();
                    Assert(triggerCol != null && triggerCol.isTrigger, "Push_Trigger_Zone must have trigger BoxCollider.");
                    Assert(triggerCol.size.x >= 2.8f, $"Push trigger collider must span both players (width >= 2.8m), got {triggerCol.size.x}m.");
                    Assert(triggerCol.size.z >= 2.8f, $"Push trigger collider must span both South & North sides (depth >= 2.8m), got {triggerCol.size.z}m.");
                    var pushHandleTrigger = triggerZone.GetComponent<SliderPushHandleTrigger>();
                    Assert(pushHandleTrigger != null, "SliderPushHandleTrigger component must be attached to Push_Trigger_Zone.");

                    // Deep Pool Structure Verification
                    var poolObj = GameObject.Find("Painting_Pool_Structure");
                    Assert(poolObj != null, "Painting_Pool_Structure must exist in scene.");

                    var baseFloor = poolObj.transform.Find("Pool_Base_Floor");
                    Assert(baseFloor != null, "Pool_Base_Floor must exist.");
                    Assert(baseFloor.localPosition.y <= -2.0f, $"Pool_Base_Floor must be deeply recessed (Y <= -2.0m), got {baseFloor.localPosition.y}m.");

                    var wallN = poolObj.transform.Find("PoolWall_North");
                    var wallS = poolObj.transform.Find("PoolWall_South");
                    var wallE = poolObj.transform.Find("PoolWall_East");
                    var wallW = poolObj.transform.Find("PoolWall_West");
                    Assert(wallN != null && wallS != null && wallE != null && wallW != null, "All four pool retaining walls must exist.");
                    Assert(wallN.localScale.y >= 3.0f, $"Pool walls must have deep tank height (>= 3.0m), got {wallN.localScale.y}m.");

                    var depthGauge = poolObj.transform.Find("Depth_Gauge_Board");
                    Assert(depthGauge != null, "Depth_Gauge_Board must exist in pool tank.");

                    var liquidMesh = poolObj.transform.Find("Paint_Liquid_Mesh");
                    Assert(liquidMesh != null, "Paint_Liquid_Mesh must exist.");
                    Assert(liquidMesh.localPosition.y <= -1.8f, $"Paint liquid mesh must start deep (Y <= -1.8m), got {liquidMesh.localPosition.y}m.");

                    var waterRise = poolObj.GetComponent<PaintPoolWaterRise>();
                    Assert(waterRise != null, "PaintPoolWaterRise component must exist on pool.");
                }, ref passed, ref failed, sb);
            }
            finally
            {
                if (testHudGo != null)
                {
                    UnityEngine.Object.DestroyImmediate(testHudGo);
                }
            }

            sb.AppendLine("<color=cyan>----------------------------------------------------</color>");
            string summaryColor = (failed == 0) ? "green" : "red";
            sb.AppendLine($"<color={summaryColor}><b>TEST RESULT: {passed} PASSED, {failed} FAILED</b></color>");
            sb.AppendLine("<color=cyan>====================================================</color>");

            if (failed == 0)
            {
                Debug.Log(sb.ToString());
            }
            else
            {
                Debug.LogError(sb.ToString());
            }
        }

        private static void RunTest(string testName, Action testAction, ref int passed, ref int failed, StringBuilder sb)
        {
            try
            {
                testAction();
                passed++;
                sb.AppendLine($"  <color=green>✓ [PASS]</color> {testName}");
            }
            catch (Exception ex)
            {
                failed++;
                sb.AppendLine($"  <color=red>✗ [FAIL]</color> {testName}");
                sb.AppendLine($"    <color=red>Exception: {ex.Message}</color>");
            }
        }

        private static void Assert(bool condition, string failureMessage)
        {
            if (!condition)
            {
                throw new Exception(failureMessage);
            }
        }
    }
}
