using System;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PolyAndOlly.UI;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Automated Test Suite verifying the standardized VehicleOperatingHUD and Catapult mount UI:
    /// 1. VehicleOperatingHUD hierarchy & bottom-center anchoring.
    /// 2. ShowCatapultHUD dynamic formatting (Keyboard P1, P2, Gamepad; Waiting vs Loaded).
    /// 3. ShowPigRideHUD dynamic formatting (Co-op P1 Steer • P2 Jump).
    /// 4. HideHUD visibility toggling.
    /// 5. InteractableUI configuration (MaxDistance, PromptOffset, TargetPlayer).
    /// Can be executed from Unity Editor menu:
    /// 'Tools > Poly & Olly > Run Vehicle HUD Test Suite'.
    /// </summary>
    [InitializeOnLoad]
    public static class VehicleHUDTestRunner
    {
        static VehicleHUDTestRunner()
        {
            EditorApplication.delayCall += () =>
            {
                RunAllTests();
            };
        }

        [MenuItem("Tools/Poly & Olly/Run Vehicle HUD Test Suite")]
        public static void RunAllTests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<color=cyan>====================================================</color>");
            sb.AppendLine("<color=cyan>    VEHICLE OPERATING HUD & MOUNT UI TEST SUITE    </color>");
            sb.AppendLine("<color=cyan>====================================================</color>");

            int passed = 0;
            int failed = 0;

            VehicleOperatingHUD.ResetInstance();
            GameObject testHudGo = new GameObject("__VehicleHUDTestRunner__");
            var hud = testHudGo.AddComponent<VehicleOperatingHUD>();

            try
            {
                // Test 1: Hierarchy and Bottom-Center RectTransform
                RunTest("1. Hierarchy and Bottom-Center Anchoring", () =>
                {
                    hud.ShowCatapultHUD(false, null);

                    var canvas = testHudGo.GetComponent<Canvas>();
                    Assert(canvas != null, "Canvas component must be present.");
                    Assert(canvas.renderMode == RenderMode.ScreenSpaceOverlay, "Canvas must be ScreenSpaceOverlay.");
                    Assert(canvas.overrideSorting || canvas.isRootCanvas, "Canvas overrideSorting must be true or canvas must be root canvas.");
                    Assert(canvas.sortingOrder == 140, "Canvas sortingOrder must be 140.");

                    var pill = testHudGo.transform.Find("HUD_BottomPill");
                    Assert(pill != null, "HUD_BottomPill container must exist.");

                    var rt = pill.GetComponent<RectTransform>();
                    Assert(rt != null, "RectTransform must exist on pill.");
                    Assert(Mathf.Approximately(rt.anchorMin.x, 0.5f) && Mathf.Approximately(rt.anchorMin.y, 0f), "anchorMin must be (0.5, 0) in merged mode.");
                    Assert(Mathf.Approximately(rt.anchorMax.x, 0.5f) && Mathf.Approximately(rt.anchorMax.y, 0f), "anchorMax must be (0.5, 0) in merged mode.");
                    Assert(Mathf.Approximately(rt.pivot.x, 0.5f) && Mathf.Approximately(rt.pivot.y, 0f), "pivot must be (0.5, 0).");
                    Assert(Mathf.Approximately(rt.anchoredPosition.y, 36f), "anchoredPosition.y must be 36.");

                    var bg = pill.GetComponent<Image>();
                    Assert(bg != null, "pillBackground Image must exist.");
                    Assert(!bg.raycastTarget, "pillBackground raycastTarget must be false.");

                    var tmp = pill.GetComponentInChildren<TextMeshProUGUI>();
                    Assert(tmp != null, "TextMeshProUGUI label must exist inside pill.");
                    Assert(tmp.fontSharedMaterial != null, "TextMeshProUGUI fontSharedMaterial must be assigned.");
                }, ref passed, ref failed, sb);

                // Test 2: Catapult HUD - Waiting for boulder
                RunTest("2. Catapult HUD (Waiting For Boulder - Keyboard)", () =>
                {
                    hud.ShowCatapultHUD(false, null);

                    var pill = testHudGo.transform.Find("HUD_BottomPill");
                    var tmp = pill.GetComponentInChildren<TextMeshProUGUI>();
                    string text = tmp.text;

                    Assert(text.Contains("Geser"), "Prompt must contain 'Geser'.");
                    Assert(text.Contains("Sudut"), "Prompt must contain 'Sudut'.");
                    Assert(text.Contains("Tunggu Batu"), "Prompt must show '(Tunggu Batu)'.");
                    Assert(text.Contains("Turun"), "Prompt must contain 'Turun'.");
                    Assert(pill.gameObject.activeSelf, "Pill must be active.");
                }, ref passed, ref failed, sb);

                // Test 3: Catapult HUD - Loaded boulder
                RunTest("3. Catapult HUD (Loaded Boulder - Keyboard)", () =>
                {
                    hud.ShowCatapultHUD(true, null);

                    var pill = testHudGo.transform.Find("HUD_BottomPill");
                    var tmp = pill.GetComponentInChildren<TextMeshProUGUI>();
                    string text = tmp.text;

                    Assert(text.Contains("Tembak"), "Prompt must contain 'Tembak'.");
                    Assert(text.Contains("Geser"), "Prompt must contain 'Geser'.");
                    Assert(text.Contains("Sudut"), "Prompt must contain 'Sudut'.");
                    Assert(!text.Contains("Tunggu Batu"), "Prompt must NOT show '(Tunggu Batu)' when loaded.");
                }, ref passed, ref failed, sb);

                // Test 4: Pig Ride HUD - Concise 1-2 words per action
                RunTest("4. Pig Ride HUD (P1 Steer • P2 Jump)", () =>
                {
                    hud.ShowPigRideHUD(null, null);

                    var pill = testHudGo.transform.Find("HUD_BottomPill");
                    var tmp = pill.GetComponentInChildren<TextMeshProUGUI>();
                    string text = tmp.text;

                    Assert(text.Contains("P1") && text.Contains("Setir"), "P1 Setir action must be present.");
                    Assert(text.Contains("P2") && text.Contains("Lompat"), "P2 Lompat action must be present.");
                    Assert(text.Contains("•"), "Must use bullet separator '•'.");
                }, ref passed, ref failed, sb);

                // Test 5: HideHUD functionality
                RunTest("5. HideHUD Deactivates Container", () =>
                {
                    hud.ShowCatapultHUD(true, null);
                    var pill = testHudGo.transform.Find("HUD_BottomPill");
                    Assert(pill.gameObject.activeSelf, "Pill should be active after ShowCatapultHUD.");

                    hud.HideHUD();
                    Assert(!pill.gameObject.activeSelf, "Pill should be inactive after HideHUD.");
                }, ref passed, ref failed, sb);

                // Test 6: InteractableUI EnsureAttached and properties
                RunTest("6. InteractableUI EnsureAttached Configuration", () =>
                {
                    GameObject targetObj = new GameObject("__InteractableTestTarget__");
                    try
                    {
                        var interactUI = InteractableUI.EnsureAttached(targetObj, ActionPromptType.Interact, "Naik Kemudi", 4.5f);
                        Assert(interactUI != null, "InteractableUI must be attached.");
                        Assert(Mathf.Approximately(interactUI.MaxDistance, 4.5f), "MaxDistance must be 4.5f.");
                        Assert(interactUI.ActionLabel == "Naik Kemudi", "ActionLabel must be 'Naik Kemudi'.");
                        Assert(interactUI.PromptAction == ActionPromptType.Interact, "PromptAction must be Interact.");

                        interactUI.TargetPlayer = PromptTargetPlayer.Anyone;
                        Assert(interactUI.TargetPlayer == PromptTargetPlayer.Anyone, "TargetPlayer must be Anyone.");

                        interactUI.PromptOffset = new Vector3(0f, 2.2f, 0.4f);
                        Assert(interactUI.PromptOffset == new Vector3(0f, 2.2f, 0.4f), "PromptOffset must match.");
                    }
                    finally
                    {
                        GameObject.DestroyImmediate(targetObj);
                    }
                }, ref passed, ref failed, sb);

                // Test 7: Dynamic Viewport Positioning on Split-Screen
                RunTest("7. Dynamic Viewport Positioning on Split-Screen", () =>
                {
                    // Case A: Merged / No split -> returns 0.5f
                    float mergedAnchor = hud.DetermineTargetAnchorX(null);
                    Assert(Mathf.Approximately(mergedAnchor, 0.5f), "Merged anchor must be 0.5f.");

                    // Case B: Split Screen active (simulate with Poly Camera viewport rect < 0.9f)
                    GameObject polyCamObj = new GameObject("Poly Camera");
                    var cam = polyCamObj.AddComponent<Camera>();
                    cam.rect = new Rect(0f, 0f, 0.5f, 1f);

                    GameObject polyObj = new GameObject("__TestPoly__");
                    var poly = polyObj.AddComponent<PolyController>();

                    GameObject ollyObj = new GameObject("__TestOlly__");
                    var olly = ollyObj.AddComponent<OllyController>();
                    typeof(OllyController).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(olly, null);

                    try
                    {
                        float polyAnchor = hud.DetermineTargetAnchorX(poly);
                        Assert(Mathf.Approximately(polyAnchor, 0.25f), $"Poly anchor on split screen must be 0.25f, got {polyAnchor}.");

                        float ollyAnchor = hud.DetermineTargetAnchorX(olly);
                        Assert(Mathf.Approximately(ollyAnchor, 0.75f), $"Olly anchor on split screen must be 0.75f, got {ollyAnchor}.");

                        // Test applying to HUD RectTransform
                        hud.ShowCatapultHUD(false, poly);
                        var pill = testHudGo.transform.Find("HUD_BottomPill");
                        var rt = pill.GetComponent<RectTransform>();
                        Assert(Mathf.Approximately(rt.anchorMin.x, 0.25f), $"Pill anchorMin.x must be 0.25f for Poly, got {rt.anchorMin.x}.");
                        Assert(Mathf.Approximately(rt.anchorMax.x, 0.25f), $"Pill anchorMax.x must be 0.25f for Poly, got {rt.anchorMax.x}.");
                    }
                    finally
                    {
                        GameObject.DestroyImmediate(polyCamObj);
                        GameObject.DestroyImmediate(polyObj);
                        GameObject.DestroyImmediate(ollyObj);
                        OllyController.ResetInstance();
                    }
                }, ref passed, ref failed, sb);

                // Test 8: Singleton HasInstance Guard
                RunTest("8. Singleton HasInstance Guard", () =>
                {
                    Assert(VehicleOperatingHUD.HasInstance, "HasInstance must be true while instance exists.");
                }, ref passed, ref failed, sb);
            }
            finally
            {
                if (testHudGo != null)
                {
                    GameObject.DestroyImmediate(testHudGo);
                }
                VehicleOperatingHUD.ResetInstance();
            }

            sb.AppendLine("<color=cyan>----------------------------------------------------</color>");
            sb.AppendLine($"<color=white>SUMMARY: </color><color=green>{passed} PASSED</color>, <color={(failed > 0 ? "red" : "white")}>{failed} FAILED</color>");
            sb.AppendLine("<color=cyan>====================================================</color>");

            if (failed > 0)
            {
                Debug.LogError(sb.ToString());
            }
            else
            {
                Debug.Log(sb.ToString());
            }
        }

        private static void RunTest(string testName, Action action, ref int passed, ref int failed, StringBuilder sb)
        {
            try
            {
                action();
                passed++;
                sb.AppendLine($"  <color=green>[PASS]</color> {testName}");
            }
            catch (Exception ex)
            {
                failed++;
                sb.AppendLine($"  <color=red>[FAIL]</color> {testName}: {ex.Message}");
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }
    }
}
