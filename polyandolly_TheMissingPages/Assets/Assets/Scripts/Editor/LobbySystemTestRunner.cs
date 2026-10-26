using System;
using System.Text;
using UnityEditor;
using UnityEngine;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Automated Test Suite verifying all 8 required lobby joining, device handling,
    /// anti-duplication, and disconnect/reconnect scenarios.
    /// Can be executed directly from the Unity Editor menu:
    /// 'Tools > Poly & Olly > Run Lobby Test Suite'.
    /// </summary>
    [InitializeOnLoad]
    public static class LobbySystemTestRunner
    {
        static LobbySystemTestRunner()
        {
            EditorApplication.delayCall += () =>
            {
                RunAllTests();
            };
        }

        [MenuItem("Tools/Poly & Olly/Run Lobby Test Suite")]
        public static void RunAllTests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<color=cyan>====================================================</color>");
            sb.AppendLine("<color=cyan>      LOCAL CO-OP LOBBY TEST SUITE EXECUTION       </color>");
            sb.AppendLine("<color=cyan>====================================================</color>");

            int passed = 0;
            int failed = 0;

            // Create an isolated GameObject with LocalPlayerJoinManager
            GameObject testGo = new GameObject("__LobbyTestRunner__");
            DeviceScanner scanner = testGo.AddComponent<DeviceScanner>();
            LocalPlayerJoinManager mgr = testGo.AddComponent<LocalPlayerJoinManager>();

            try
            {
                RunTest("1. 1 Keyboard (Solo P1)", () =>
                {
                    mgr.ResetLobby();
                    bool joinP1 = mgr.TryJoinPlayer(InputSourceType.KeyboardProfile1, -1, "Keyboard (Profile 1: WASD)", null);
                    Assert(joinP1, "Profile 1 join failed");
                    Assert(mgr.IsSlot1Occupied, "Slot 1 should be occupied");
                    Assert(!mgr.IsSlot2Occupied, "Slot 2 should be empty");
                    Assert(mgr.Slot1.sourceType == InputSourceType.KeyboardProfile1, "Slot 1 should be Profile 1");
                    Assert(mgr.JoinedCount == 1, "Joined count should be 1");
                }, ref passed, ref failed, sb);

                RunTest("2. 1 Keyboard (Co-op Dual-Profile)", () =>
                {
                    mgr.ResetLobby();
                    bool joinP1 = mgr.TryJoinPlayer(InputSourceType.KeyboardProfile1, -1, "Keyboard (Profile 1: WASD)", null);
                    bool joinP2 = mgr.TryJoinPlayer(InputSourceType.KeyboardProfile2, -1, "Keyboard (Profile 2: Arrows)", null);
                    Assert(joinP1 && joinP2, "Both profiles should join successfully");
                    Assert(mgr.IsLobbyFull, "Lobby should be full (2/2)");
                    Assert(mgr.Slot1.sourceType == InputSourceType.KeyboardProfile1, "Slot 1 is Profile 1");
                    Assert(mgr.Slot2.sourceType == InputSourceType.KeyboardProfile2, "Slot 2 is Profile 2");
                }, ref passed, ref failed, sb);

                RunTest("3. 1 Gamepad + 1 Keyboard (Both Orders)", () =>
                {
                    // Order A: Gamepad first, then Keyboard Profile 2
                    mgr.ResetLobby();
                    bool joinPad = mgr.TryJoinPlayer(InputSourceType.GamepadDevice, 10, "Xbox Controller", null);
                    bool joinKb = mgr.TryJoinPlayer(InputSourceType.KeyboardProfile2, -1, "Keyboard (Profile 2: Arrows)", null);
                    Assert(joinPad && joinKb, "Gamepad + Keyboard join should succeed");
                    Assert(mgr.Slot1.sourceType == InputSourceType.GamepadDevice, "Slot 1 is Gamepad");
                    Assert(mgr.Slot2.sourceType == InputSourceType.KeyboardProfile2, "Slot 2 is Profile 2");

                    // Order B: Keyboard Profile 1 first, then Gamepad
                    mgr.ResetLobby();
                    bool joinKb1 = mgr.TryJoinPlayer(InputSourceType.KeyboardProfile1, -1, "Keyboard (Profile 1: WASD)", null);
                    bool joinPad2 = mgr.TryJoinPlayer(InputSourceType.GamepadDevice, 10, "Xbox Controller", null);
                    Assert(joinKb1 && joinPad2, "Keyboard + Gamepad join should succeed");
                    Assert(mgr.Slot1.sourceType == InputSourceType.KeyboardProfile1, "Slot 1 is Profile 1");
                    Assert(mgr.Slot2.sourceType == InputSourceType.GamepadDevice, "Slot 2 is Gamepad");
                }, ref passed, ref failed, sb);

                RunTest("4. 2 Gamepads", () =>
                {
                    mgr.ResetLobby();
                    bool pad1 = mgr.TryJoinPlayer(InputSourceType.GamepadDevice, 11, "Gamepad 1", null);
                    bool pad2 = mgr.TryJoinPlayer(InputSourceType.GamepadDevice, 22, "Gamepad 2", null);
                    Assert(pad1 && pad2, "Both gamepads should join");
                    Assert(mgr.Slot1.deviceId == 11, "Slot 1 deviceId should be 11");
                    Assert(mgr.Slot2.deviceId == 22, "Slot 2 deviceId should be 22");
                    Assert(mgr.IsLobbyFull, "Lobby should be full with 2 gamepads");
                }, ref passed, ref failed, sb);

                RunTest("5. Anti-Duplikasi", () =>
                {
                    mgr.ResetLobby();
                    bool p1 = mgr.TryJoinPlayer(InputSourceType.KeyboardProfile1, -1, "Keyboard Profile 1", null);
                    Assert(p1, "First join must succeed");

                    // Attempt duplicate join from same profile
                    bool p1Dup = mgr.TryJoinPlayer(InputSourceType.KeyboardProfile1, -1, "Keyboard Profile 1", null);
                    Assert(!p1Dup, "Duplicate join of Profile 1 must be rejected");
                    Assert(mgr.JoinedCount == 1, "Joined count must still be 1");
                    Assert(!mgr.IsSlot2Occupied, "Slot 2 must remain free");

                    // Gamepad duplicate check
                    bool pad = mgr.TryJoinPlayer(InputSourceType.GamepadDevice, 15, "Gamepad 15", null);
                    Assert(pad, "Gamepad 15 join must succeed into Slot 2");
                    bool padDup = mgr.TryJoinPlayer(InputSourceType.GamepadDevice, 15, "Gamepad 15", null);
                    Assert(!padDup, "Duplicate join of same gamepad deviceId must be rejected");
                }, ref passed, ref failed, sb);

                RunTest("6. Slot Penuh (3rd Device Blocked)", () =>
                {
                    mgr.ResetLobby();
                    mgr.TryJoinPlayer(InputSourceType.KeyboardProfile1, -1, "Profile 1", null);
                    mgr.TryJoinPlayer(InputSourceType.KeyboardProfile2, -1, "Profile 2", null);
                    Assert(mgr.IsLobbyFull, "Lobby must be full");

                    bool thirdDevice = mgr.TryJoinPlayer(InputSourceType.GamepadDevice, 99, "Gamepad 3", null);
                    Assert(!thirdDevice, "Third device join must be rejected when full");
                    Assert(mgr.JoinedCount == 2, "Joined count must remain exactly 2");
                }, ref passed, ref failed, sb);

                RunTest("7. Controller Disconnect (Slot Freed)", () =>
                {
                    mgr.ResetLobby();
                    mgr.TryJoinPlayer(InputSourceType.GamepadDevice, 50, "Gamepad 50", null);
                    mgr.TryJoinPlayer(InputSourceType.KeyboardProfile2, -1, "Profile 2", null);
                    Assert(mgr.IsLobbyFull, "Lobby must be full");

                    // Simulate Gamepad 50 disconnection
                    mgr.RemovePlayer(0, "Simulated Controller Disconnect");
                    Assert(!mgr.IsSlot1Occupied, "Slot 1 should be reset to WAITING");
                    Assert(mgr.IsSlot2Occupied, "Slot 2 should remain occupied by Profile 2");
                    Assert(mgr.JoinedCount == 1, "Joined count should be 1");
                }, ref passed, ref failed, sb);

                RunTest("8. Controller Reconnect (Re-claim Slot)", () =>
                {
                    // Continuing from Scenario 7 where Slot 1 is free and Slot 2 is Profile 2:
                    bool reconnectedPad = mgr.TryJoinPlayer(InputSourceType.GamepadDevice, 50, "Gamepad 50 (Reconnected)", null);
                    Assert(reconnectedPad, "Reconnected gamepad should join successfully");
                    Assert(mgr.IsSlot1Occupied, "Slot 1 should be reclaimed");
                    Assert(mgr.Slot1.deviceId == 50, "Slot 1 should be Gamepad 50");
                    Assert(mgr.IsLobbyFull, "Lobby should be full (2/2) again");
                }, ref passed, ref failed, sb);

                RunTest("9. Session Storage & Transition Trigger", () =>
                {
                    mgr.ResetLobby();
                    mgr.TryJoinPlayer(InputSourceType.KeyboardProfile1, -1, "Profile 1", null);
                    mgr.TryJoinPlayer(InputSourceType.KeyboardProfile2, -1, "Profile 2", null);
                    Assert(mgr.IsLobbyFull, "Lobby must be full");

                    bool startedEventFired = false;
                    mgr.OnLobbyStarting += () => startedEventFired = true;

                    // Trigger StartGame
                    mgr.StartGame();
                    Assert(mgr.IsStarting, "Lobby state must be IsStarting");
                    Assert(startedEventFired, "OnLobbyStarting event should be fired");
                    Assert(LobbySessionData.HasSession, "LobbySessionData should have active session");
                    Assert(LobbySessionData.Player1 != null && LobbySessionData.Player1.sourceType == InputSourceType.KeyboardProfile1, "P1 session verified");
                    Assert(LobbySessionData.Player2 != null && LobbySessionData.Player2.sourceType == InputSourceType.KeyboardProfile2, "P2 session verified");
                }, ref passed, ref failed, sb);
            }
            finally
            {
                // Clean up test GameObject
                UnityEngine.Object.DestroyImmediate(testGo);
            }

            sb.AppendLine("<color=cyan>----------------------------------------------------</color>");
            sb.AppendLine($"<color=white>RESULTS: </color><color=green>{passed} PASSED</color> / <color={(failed > 0 ? "red" : "gray")}>{failed} FAILED</color>");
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
                sb.AppendLine($"  <color=green>✔ [PASS]</color>  {testName}");
            }
            catch (Exception ex)
            {
                failed++;
                sb.AppendLine($"  <color=red>✘ [FAIL]</color>  {testName} -> {ex.Message}");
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
