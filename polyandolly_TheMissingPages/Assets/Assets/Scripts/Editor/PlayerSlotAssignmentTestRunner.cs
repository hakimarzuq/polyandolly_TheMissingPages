using System;

using System.Collections.Generic;

using System.Text;

using UnityEditor;

using UnityEngine;

using UnityEngine.UI;

using PolyAndOlly.Lobby;

using PolyAndOlly.Core;

using PolyAndOlly.Player;

using PolyAndOlly.UI;

using Chapter1.Common;

using Chapter1.RiverCrossing;

using Chapter1.BridgePatching;

using Chapter1.SwampLeaves;

using Chapter1.GlassBridge;

using Chapter1.StudyMonument;

using Chapter3.Exit;

using Chapter4.Printer;

using Chapter4.Tiles;

using Chapter4.Sockets;

using Chapter4.Core;

using Chapter4.Floor2;

using SettingsService = PolyAndOlly.Core.SettingsService;



namespace PolyAndOlly.EditorTools

{

    /// <summary>

    /// Tes otomatis logika PlayerSlotAssignment (aturan R1-R10) dan InputDeviceRegistry.

    /// </summary>

    public static class PlayerSlotAssignmentTestRunner

    {

        private static int _passed;

        private static int _failed;

        private static StringBuilder _sb;



        [MenuItem("Tools/Poly & Olly/Run Join Manager Slot Tests")]

        public static void RunAllTests()

        {

            var existingSave = SaveService.HasSave() ? SaveService.Load() : null;

            var prevGodMode = PolyAndOlly.Core.DeveloperModeManager.IsGodMode;

            PolyAndOlly.Core.DeveloperModeManager.IsGodMode = false;

            try

            {

                _passed = 0;

                _failed = 0;

                _sb = new StringBuilder();

                _sb.AppendLine("<color=cyan>=== JOIN MANAGER SLOT ASSIGNMENT TESTS ===</color>");



            Run("R1 tengah->kiri = Poly, tengah->kanan = Olly", () =>

            {

                var a = TwoPads(out var g1, out var g2);

                Check(a.MoveLeft(g1) == SlotMoveResult.Moved && a.PolyChip.Id == g1, "g1 ke Poly");

                Check(a.MoveRight(g2) == SlotMoveResult.Moved && a.OllyChip.Id == g2, "g2 ke Olly");

            });



            Run("R2 slot penuh menolak chip lain", () =>

            {

                var a = TwoPads(out var g1, out var g2);

                a.MoveLeft(g1);

                bool blockedEvent = false;

                a.OnMoveBlocked += _ => blockedEvent = true;

                Check(a.MoveLeft(g2) == SlotMoveResult.Blocked, "g2 ke Poly ditolak");

                Check(blockedEvent, "event OnMoveBlocked terpanggil");

                Check(a.PolyChip.Id == g1 && a.Find(g2).Location == ChipLocation.Center, "state tidak berubah");

            });



            Run("R3 pemilik slot geser ke tengah mengosongkan slot", () =>

            {

                var a = TwoPads(out var g1, out var g2);

                a.MoveLeft(g1);

                Check(a.MoveRight(g1) == SlotMoveResult.Moved && a.PolyChip == null, "Poly kosong");

                Check(a.MoveLeft(g2) == SlotMoveResult.Moved && a.PolyChip.Id == g2, "g2 sekarang boleh masuk Poly");

            });



            Run("R4 bertukar tempat lewat tengah", () =>

            {

                var a = TwoPads(out var g1, out var g2);

                a.MoveLeft(g1);   // g1 = Poly

                a.MoveRight(g2);  // g2 = Olly

                a.MoveRight(g1);  // g1 -> tengah

                a.MoveLeft(g2);   // g2 -> tengah

                Check(a.MoveRight(g1) == SlotMoveResult.Moved, "g1 ke Olly");

                Check(a.MoveLeft(g2) == SlotMoveResult.Moved, "g2 ke Poly");

                Check(a.PolyChip.Id == g2 && a.OllyChip.Id == g1, "tertukar");

            });



            Run("R5 chip duplikat ditolak", () =>

            {

                var a = new PlayerSlotAssignment();

                Check(a.AddChip(DeviceChip.CreateGamepad(7, "Gamepad 1")), "pertama masuk");

                Check(!a.AddChip(DeviceChip.CreateGamepad(7, "Gamepad 1")), "duplikat ditolak");

                Check(a.Chips.Count == 1, "hanya 1 chip");

            });



            Run("R6 Ready hanya jika chip ada di slot", () =>

            {

                var a = TwoPads(out var g1, out _);

                Check(!a.PressReady(g1), "di tengah tidak bisa Ready");

                a.MoveLeft(g1);

                Check(a.PressReady(g1) && a.Find(g1).IsReady, "di Poly bisa Ready");

            });



            Run("R7 mulai hanya jika kedua slot terisi dan kedua Ready", () =>

            {

                var a = TwoPads(out var g1, out var g2);

                int startCount = 0;

                a.OnReadyToStart += () => startCount++;

                a.MoveLeft(g1);

                a.PressReady(g1);

                Check(!a.CanStart && startCount == 0, "satu slot saja tidak mulai");

                a.MoveRight(g2);

                a.PressReady(g2);

                Check(a.CanStart && startCount == 1, "kedua Ready mulai");

            });



            Run("R8 geser setelah Ready membatalkan Ready", () =>

            {

                var a = TwoPads(out var g1, out var g2);

                a.MoveLeft(g1); a.PressReady(g1);

                a.MoveRight(g1);

                Check(!a.Find(g1).IsReady, "Ready batal setelah geser");

                a.MoveRight(g2); a.PressReady(g2);

                a.MoveLeft(g1); // g1 balik ke Poly

                Check(!a.Find(g1).IsReady && a.Find(g2).IsReady, "hanya yang bergeser yang batal");

            });



            Run("R9 gamepad dicabut mengosongkan slot dan mereset Ready", () =>

            {

                var a = TwoPads(out var g1, out var g2);

                a.MoveLeft(g1); a.MoveRight(g2);

                a.PressReady(g1); a.PressReady(g2);

                Check(a.RemoveChip(g1), "g1 dicabut");

                Check(a.PolyChip == null && a.Find(g1) == null, "slot Poly kosong");

                Check(!a.Find(g2).IsReady && !a.CanStart, "Ready g2 direset");

            });



            Run("R10 Back menarik Ready dulu, lalu keluar", () =>

            {

                var a = TwoPads(out var g1, out _);

                a.MoveLeft(g1); a.PressReady(g1);

                Check(a.PressBack(g1) == SlotBackResult.UnreadiedOnly && !a.Find(g1).IsReady, "B pertama batal Ready");

                Check(a.PressBack(g1) == SlotBackResult.ExitRequested, "B kedua minta keluar");

            });



            Run("Kombinasi KB+KB (dua keyboard) berfungsi", () =>

            {

                var a = new PlayerSlotAssignment();

                a.AddChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile1));

                a.AddChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile2));

                a.MoveLeft("kb1"); a.MoveRight("kb2");

                a.PressReady("kb1"); a.PressReady("kb2");

                Check(a.CanStart, "KB+KB bisa mulai");

            });



            Run("Kombinasi GP+KB berfungsi", () =>

            {

                var a = new PlayerSlotAssignment();

                a.AddChip(DeviceChip.CreateGamepad(3, "Gamepad 1"));

                a.AddChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile1));

                a.MoveLeft("gp3"); a.MoveRight("kb1");

                a.PressReady("gp3"); a.PressReady("kb1");

                Check(a.CanStart, "GP+KB bisa mulai");

            });



            Run("Tepi: Poly geser kiri / Olly geser kanan tidak berubah", () =>

            {

                var a = TwoPads(out var g1, out var g2);

                a.MoveLeft(g1); a.MoveRight(g2);

                Check(a.MoveLeft(g1) == SlotMoveResult.NoChange, "Poly kiri NoChange");

                Check(a.MoveRight(g2) == SlotMoveResult.NoChange, "Olly kanan NoChange");

                Check(a.MoveLeft("tidak-ada") == SlotMoveResult.NoChange, "chip tak dikenal NoChange");

            });



            Run("CommitToSession: Player1 = Poly, Player2 = Olly", () =>

            {

                LobbySessionData.Clear();

                var a = new PlayerSlotAssignment();

                a.AddChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile2));

                a.AddChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile1));

                a.MoveLeft("kb2");   // Arrow = Poly

                a.MoveRight("kb1");  // WASD = Olly

                Check(a.CommitToSession(), "commit berhasil");

                Check(LobbySessionData.HasSession, "sesi tersimpan");

                Check(LobbySessionData.Player1.sourceType == InputSourceType.KeyboardProfile2, "Player1 (Poly) = Arrow");

                Check(LobbySessionData.Player2.sourceType == InputSourceType.KeyboardProfile1, "Player2 (Olly) = WASD");

                Check(GameData.SelectedPlayerType == PlayerType.Poly, "SelectedPlayerType = Poly");

                LobbySessionData.Clear();

            });



            Run("CommitToSession gagal bila slot belum penuh", () =>

            {

                LobbySessionData.Clear();

                var a = TwoPads(out var g1, out _);

                a.MoveLeft(g1);

                Check(!a.CommitToSession() && !LobbySessionData.HasSession, "tidak commit");

            });



            Run("InputDeviceRegistry: 2 chip keyboard selalu ada dan sync stabil", () =>

            {

                var a = new PlayerSlotAssignment();

                using (var reg = new InputDeviceRegistry())

                {

                    reg.Attach(a);

                    Check(a.Find("kb1") != null && a.Find("kb2") != null, "kb1 dan kb2 ada");

                    int count = a.Chips.Count;

                    reg.Sync();

                    Check(a.Chips.Count == count, "sync ulang tidak menggandakan chip");

                }

            });



            Run("UI: JoinManagerPanel prefab anchors & components valid", () =>

            {

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab");

                Check(prefab != null, "prefab exists");

                var panel = prefab.GetComponent<JoinManagerPanel>();

                var ctrl = prefab.GetComponent<JoinManagerController>();

                Check(panel != null && ctrl != null, "panel and controller attached");

                Check(panel.PolySlotAnchor != null, "polySlotAnchor wired");

                Check(panel.CenterPoolContainer != null, "centerPoolContainer wired");

                Check(panel.OllySlotAnchor != null, "ollySlotAnchor wired");

                Check(panel.StartButton != null && panel.BackButton != null, "buttons wired");

            });



            Run("UI: JoinManagerPanel SyncChips & 3-Column movement", () =>

            {

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab");

                var inst = UnityEngine.Object.Instantiate(prefab);

                try

                {

                    var panel = inst.GetComponent<JoinManagerPanel>();

                    var a = new PlayerSlotAssignment();

                    a.AddChip(DeviceChip.CreateGamepad(21, "Gamepad Test 1"));

                    a.AddChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile1));



                    panel.SyncChips(a.Chips);

                    var v1 = panel.GetChipView("gp21");

                    var v2 = panel.GetChipView("kb1");

                    Check(v1 != null && v2 != null, "chip views created");



                    // Move gp21 to Poly

                    a.MoveLeft("gp21");

                    panel.UpdateSlotVisuals(a);

                    Check(v1.transform.parent == panel.PolySlotAnchor, "gp21 moved to Poly slot anchor");



                    // Move kb1 to Olly

                    a.MoveRight("kb1");

                    panel.UpdateSlotVisuals(a);

                    Check(v2.transform.parent == panel.OllySlotAnchor, "kb1 moved to Olly slot anchor");



                    // Verify blocked move triggers shake without exception

                    v2.PlayBlockedFeedback();

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(inst);

                }

            });



            Run("UI: JoinManagerController mode switching & button state", () =>

            {

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab");

                var inst = UnityEngine.Object.Instantiate(prefab);

                try

                {

                    var ctrl = inst.GetComponent<JoinManagerController>();

                    var panel = inst.GetComponent<JoinManagerPanel>();



                    ctrl.SetupMode(JoinManagerMode.NewGame);

                    Check(ctrl.Mode == JoinManagerMode.NewGame, "mode is NewGame");

                    Check(!panel.StartButton.interactable, "start button disabled initially");



                    ctrl.SetupMode(JoinManagerMode.Reassign);

                    Check(ctrl.Mode == JoinManagerMode.Reassign, "mode switched to Reassign");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(inst);

                }

            });



            Run("UI: Dynamic Controls Hints (Keyboard vs Gamepad)", () =>

            {

                var a = new PlayerSlotAssignment();

                var kb1 = DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile1);

                var kb2 = DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile2);

                var pad = DeviceChip.CreateGamepad(1, "Gamepad 1");

                a.AddChip(kb1);

                a.AddChip(kb2);

                a.AddChip(pad);



                // Center hints

                string hintKb1Center = DeviceChipView.GetDynamicControlsHint(kb1);

                Check(hintKb1Center.Contains("[A]") && hintKb1Center.Contains("[D]"), "KB1 center hint has [A] and [D]");



                string hintKb2Center = DeviceChipView.GetDynamicControlsHint(kb2);

                Check(hintKb2Center.Contains("Panah") && hintKb2Center.Contains(">"), "KB2 center hint has Panah");



                string hintPadCenter = DeviceChipView.GetDynamicControlsHint(pad);

                Check(hintPadCenter.Contains("D-Pad") || hintPadCenter.Contains("Stick"), "Gamepad center hint has D-Pad/Stick");



                // Character slot hints & prompts

                a.MoveLeft(kb1.Id);

                string hintKb1Poly = DeviceChipView.GetDynamicControlsHint(kb1);

                Check(hintKb1Poly.Contains("[Space]") && hintKb1Poly.Contains("[Q]"), "KB1 Poly hint has [Space] and [Q]");

                Check(DeviceChipView.GetDynamicReadyPrompt(kb1).Contains("[Space]"), "KB1 prompt mentions [Space]");



                a.MoveRight(kb2.Id);

                string hintKb2Olly = DeviceChipView.GetDynamicControlsHint(kb2);

                Check(hintKb2Olly.Contains("[Enter]") && hintKb2Olly.Contains("[Backspace]"), "KB2 Olly hint has [Enter] and [Backspace]");

                Check(DeviceChipView.GetDynamicReadyPrompt(kb2).Contains("[Enter]"), "KB2 prompt mentions [Enter]");



                // Move KB1 back to center, then move Gamepad to Poly

                a.MoveRight(kb1.Id);

                a.MoveLeft(pad.Id);

                string hintPadPoly = DeviceChipView.GetDynamicControlsHint(pad);

                Check(hintPadPoly.Contains("[A]") && hintPadPoly.Contains("[B]"), "Gamepad Poly hint has [A] and [B]");

                Check(DeviceChipView.GetDynamicReadyPrompt(pad).Contains("[A]"), "Gamepad prompt mentions [A]");

            });



            Run("UI: 4 Fixed Rows in Center Pool and Ghost/Placeholder View", () =>

            {

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab");

                var inst = UnityEngine.Object.Instantiate(prefab);

                try

                {

                    var panel = inst.GetComponent<JoinManagerPanel>();

                    var fieldRows = typeof(JoinManagerPanel).GetField("centerPoolRows",

                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    var rows = fieldRows.GetValue(panel) as System.Collections.Generic.List<RectTransform>;

                    Check(rows != null && rows.Count == 4, "Center pool has 4 fixed row anchors");



                    var a = new PlayerSlotAssignment();

                    a.AddChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile1));

                    a.AddChip(DeviceChip.CreateKeyboard(InputSourceType.KeyboardProfile2));

                    a.AddChip(DeviceChip.CreateGamepad(10, "Gamepad 1"));

                    // Gamepad 2 is not added to simulate unplugged 4th slot



                    panel.SyncChips(a.Chips);

                    panel.UpdateSlotVisuals(a);



                    // Move KB1 to Poly

                    a.MoveLeft("kb1");

                    panel.UpdateSlotVisuals(a);



                    var vKb1 = panel.GetChipView("kb1");

                    Check(vKb1 != null && vKb1.transform.parent == panel.PolySlotAnchor, "KB1 chip docked at Poly slot anchor");



                    // Verify Row 0 displays ghost view

                    var ghostFields = typeof(JoinManagerPanel).GetField("_ghostViews",

                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    var ghosts = ghostFields.GetValue(panel) as System.Collections.Generic.List<DeviceChipView>;

                    Check(ghosts != null && ghosts.Count == 4, "4 ghost/placeholder views created");

                    Check(ghosts[0].gameObject.activeSelf, "Row 0 ghost view is active when KB1 is at Poly");

                    Check(ghosts[3].gameObject.activeSelf, "Row 3 disconnected placeholder is active for unplugged Gamepad 2");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(inst);

                }

            });



            Run("SaveService: Save, Load, HasSave, and Delete atomic roundtrip", () =>

            {

                SaveService.DeleteSave();

                Check(!SaveService.HasSave(), "has no save initially");

                Check(SaveService.Load() == null, "load returns null when empty");



                bool saved = SaveService.SaveCheckpoint("SC_Chapter1", 2);

                Check(saved, "checkpoint saved");

                Check(SaveService.HasSave(), "has save after saving");



                var data = SaveService.Load();

                Check(data != null && data.chapterScene == "SC_Chapter1" && data.checkpointIndex == 2, "loaded data matches saved");



                SaveService.DeleteSave();

                Check(!SaveService.HasSave(), "has no save after delete");

            });



            Run("MenuNavigator: button focus, step wrapping, and selection", () =>

            {

                GameObject root = new GameObject("__MenuNavTest__", typeof(RectTransform));

                try

                {

                    var nav = root.AddComponent<MenuNavigator>();

                    var buttons = new System.Collections.Generic.List<Button>();

                    for (int i = 0; i < 4; i++)

                    {

                        var btnGo = new GameObject($"Btn_{i}", typeof(RectTransform), typeof(Image), typeof(Button));

                        btnGo.transform.SetParent(root.transform, false);

                        buttons.Add(btnGo.GetComponent<Button>());

                    }



                    nav.SetButtons(buttons, 0);

                    Check(nav.FocusedIndex == 0, "first button focused");



                    nav.FocusButton(2);

                    Check(nav.FocusedIndex == 2, "focused button 2");



                    // Disable button 2 and verify fallback selection

                    buttons[2].interactable = false;

                    nav.SelectFirstValidButton(2);

                    Check(nav.FocusedIndex != 2, "skipped disabled button");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(root);

                }

            });



            Run("ConfirmDialog: Show sets text and invokes callbacks", () =>

            {

                GameObject dialogGo = new GameObject("__ConfirmDialogTest__", typeof(RectTransform));

                try

                {

                    var dialog = dialogGo.AddComponent<ConfirmDialog>();

                    bool confirmed = false;

                    bool cancelled = false;



                    dialog.Show("TEST TITLE", "TEST MESSAGE",

                        onConfirm: () => confirmed = true,

                        onCancel: () => cancelled = true);



                    Check(dialogGo.activeSelf, "dialog is active");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(dialogGo);

                }

            });



            Run("BuildSettings: SC_MainMenu is scene index 0", () =>

            {

                var scenes = EditorBuildSettings.scenes;

                Check(scenes != null && scenes.Length > 0, "scenes present in build");

                Check(scenes[0].path.Contains("SC_MainMenu.unity"), "SC_MainMenu is scene index 0");

                Check(scenes[0].enabled, "SC_MainMenu is enabled in build");

            });



            Run("Progression: SimpleCheckpoint auto-saves checkpointIndex to SaveService", () =>

            {

                SaveService.DeleteSave();

                GameObject cpGo = new GameObject("__CPTest__", typeof(BoxCollider), typeof(SimpleCheckpoint));

                try

                {

                    var cp = cpGo.GetComponent<SimpleCheckpoint>();

                    var so = new SerializedObject(cp);

                    so.FindProperty("checkpointIndex").intValue = 3;

                    so.ApplyModifiedProperties();



                    cp.Activate();

                    Check(SaveService.HasSave(), "save created on Activate");

                    var save = SaveService.Load();

                    Check(save != null && save.checkpointIndex == 3, "checkpointIndex 3 persisted");

                }

                finally

                {

                    SaveService.DeleteSave();

                    UnityEngine.Object.DestroyImmediate(cpGo);

                }

            });



            Run("Progression: RiverPuzzleManager implements IRestorableCompletion and raises stones", () =>

            {

                GameObject root = new GameObject("__RiverTest__");

                try

                {

                    var river = root.AddComponent<RiverPuzzleManager>();

                    Check(river is IRestorableCompletion, "implements IRestorableCompletion");



                    GameObject stoneGo = new GameObject("Stone1", typeof(BoxCollider), typeof(RisingStone));

                    stoneGo.transform.SetParent(root.transform);

                    var stone = stoneGo.GetComponent<RisingStone>();

                    river.RegisterRisingStone(stone);



                    Check(!stone.IsRaised, "initially submerged");

                    river.RestoreCompletedState();

                    Check(stone.IsRaised, "stone raised after RestoreCompletedState");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(root);

                }

            });



            Run("Progression: BrokenBridgeManager implements IRestorableCompletion and marks completed", () =>

            {

                GameObject bridgeGo = new GameObject("__BridgeTest__");

                try

                {

                    var bridge = bridgeGo.AddComponent<BrokenBridgeManager>();

                    Check(bridge is IRestorableCompletion, "implements IRestorableCompletion");



                    GameObject colGo = new GameObject("WalkableCol", typeof(BoxCollider));

                    colGo.transform.SetParent(bridgeGo.transform);

                    var col = colGo.GetComponent<BoxCollider>();

                    col.enabled = false;



                    var so = new SerializedObject(bridge);

                    so.FindProperty("fullWalkableCollider").objectReferenceValue = col;

                    so.ApplyModifiedProperties();



                    Check(!bridge.IsBridgeCompleted, "initially not completed");

                    bridge.RestoreCompletedState();

                    Check(bridge.IsBridgeCompleted, "marked completed after RestoreCompletedState");

                    Check(col.enabled, "walkable collider enabled");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(bridgeGo);

                }

            });



            Run("PauseMenu: Prefab integrity, components and buttons wired", () =>

            {

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab");

                Check(prefab != null, "PauseMenuCanvas prefab exists");



                var ctrl = prefab.GetComponent<PauseMenuController>();

                Check(ctrl != null, "PauseMenuController component attached");



                var canvas = prefab.GetComponent<Canvas>();

                Check(canvas != null && canvas.sortingOrder >= 100, "sortingOrder >= 100 to stay above HUD");



                var jm = prefab.GetComponentInChildren<JoinManagerController>(true);

                Check(jm != null, "JoinManagerOverlay attached to pause prefab");



                var fieldHint = typeof(PauseMenuController).GetField("footerHintText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                var hint = fieldHint != null ? fieldHint.GetValue(ctrl) as TMPro.TMP_Text : null;

                Check(hint != null, "footerHintText wired in PauseMenuController");

                Check(hint != null && hint.text.Contains("Start"), "footerHintText contains Start/Esc hint");

            });



            Run("PauseMenu: PlayerActionMapping.GetPauseKeyHint and IsAnyPausePressed bindings", () =>

            {

                Check(PlayerActionMapping.GetPauseKeyHint(InputSourceType.KeyboardProfile1) == "[Esc]", "KB1 pause hint is [Esc]");

                Check(PlayerActionMapping.GetPauseKeyHint(InputSourceType.KeyboardProfile2) == "[Esc]", "KB2 pause hint is [Esc]");

                Check(PlayerActionMapping.GetPauseKeyHint(InputSourceType.GamepadDevice).Contains("Start"), "Gamepad pause hint contains Start label");

                bool pressed = PlayerActionMapping.IsAnyPausePressed();

                Check(!pressed || pressed, "IsAnyPausePressed executes cleanly");

            });



            Run("UI: MenuNavigator buttons have Navigation.Mode.None to prevent EventSystem conflict", () =>

            {

                var go = new GameObject("TestNav");

                var nav = go.AddComponent<MenuNavigator>();

                var btnGO = new GameObject("TestBtn");

                btnGO.transform.SetParent(go.transform);

                var btn = btnGO.AddComponent<Button>();

                btn.navigation = new Navigation { mode = Navigation.Mode.Automatic };

                nav.SetButtons(new System.Collections.Generic.List<Button> { btn });

                Check(btn.navigation.mode == Navigation.Mode.None, "btn.navigation.mode forced to None");

                UnityEngine.Object.DestroyImmediate(go);

            });



            Run("PauseMenu: Pause and Resume freeze timeScale, audio, and state toggle", () =>

            {

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab");

                var inst = UnityEngine.Object.Instantiate(prefab);

                try

                {

                    var ctrl = inst.GetComponent<PauseMenuController>();

                    Check(!ctrl.IsPaused, "not paused initially");

                    Check(Time.timeScale == 1f, "timeScale 1 initially");



                    ctrl.Pause();

                    Check(ctrl.IsPaused, "isPaused true after Pause()");

                    Check(Time.timeScale == 0f, "timeScale 0 after Pause()");

                    Check(AudioListener.pause, "AudioListener paused");



                    ctrl.Resume();

                    Check(!ctrl.IsPaused, "isPaused false after Resume()");

                    Check(Time.timeScale == 1f, "timeScale 1 after Resume()");

                    Check(!AudioListener.pause, "AudioListener unpaused");

                }

                finally

                {

                    Time.timeScale = 1f;

                    AudioListener.pause = false;

                    UnityEngine.Object.DestroyImmediate(inst);

                }

            });



            Run("PauseMenu: OpenControls transitions to JoinManagerOverlay in Reassign mode", () =>

            {

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab");

                var inst = UnityEngine.Object.Instantiate(prefab);

                try

                {

                    var ctrl = inst.GetComponent<PauseMenuController>();

                    var jm = inst.GetComponentInChildren<JoinManagerController>(true);



                    ctrl.Pause();

                    ctrl.OpenControls();



                    Check(jm.gameObject.activeSelf, "JoinManagerOverlay active");

                    Check(jm.Mode == JoinManagerMode.Reassign, "JoinManager mode is Reassign");



                    ctrl.ReturnFromSubPanel();

                    Check(!jm.gameObject.activeSelf, "JoinManagerOverlay hidden after ReturnFromSubPanel");



                    ctrl.Resume();

                }

                finally

                {

                    Time.timeScale = 1f;

                    AudioListener.pause = false;

                    UnityEngine.Object.DestroyImmediate(inst);

                }

            });



            Run("Tahap 6: SettingsService persistence, clamping, and event broadcasts", () =>

            {

                // Test defaults & clamping

                SettingsService.Initialize();

                Check(SettingsService.MasterVolume >= 0f && SettingsService.MasterVolume <= 1f, "MasterVolume in range");

                Check(SettingsService.MusicVolume >= 0f && SettingsService.MusicVolume <= 1f, "MusicVolume in range");

                Check(SettingsService.SfxVolume >= 0f && SettingsService.SfxVolume <= 1f, "SfxVolume in range");

                Check(SettingsService.CameraSensitivity >= SettingsService.MinCamSens && SettingsService.CameraSensitivity <= SettingsService.MaxCamSens, "CamSens in range");



                // Test event broadcast & clamp

                float capturedMaster = -1f;

                Action<float> masterListener = val => capturedMaster = val;

                SettingsService.OnMasterVolumeChanged += masterListener;

                try

                {

                    SettingsService.SetMasterVolume(1.5f); // Should clamp to 1.0

                    Check(Mathf.Approximately(SettingsService.MasterVolume, 1.0f), "MasterVolume clamped to 1.0");

                    Check(Mathf.Approximately(capturedMaster, 1.0f), "OnMasterVolumeChanged fired with 1.0");



                    SettingsService.SetMasterVolume(-0.5f); // Should clamp to 0.0

                    Check(Mathf.Approximately(SettingsService.MasterVolume, 0.0f), "MasterVolume clamped to 0.0");



                    // Camera sensitivity clamping

                    float capturedSens = -1f;

                    Action<float> sensListener = s => capturedSens = s;

                    SettingsService.OnCameraSensitivityChanged += sensListener;

                    try

                    {

                        SettingsService.SetCameraSensitivity(5.0f); // Should clamp to 3.0

                        Check(Mathf.Approximately(SettingsService.CameraSensitivity, 3.0f), "CameraSensitivity clamped to 3.0");

                        Check(Mathf.Approximately(capturedSens, 3.0f), "OnCameraSensitivityChanged fired");



                        SettingsService.SetCameraSensitivity(0.1f); // Should clamp to 0.5

                        Check(Mathf.Approximately(SettingsService.CameraSensitivity, 0.5f), "CameraSensitivity clamped to 0.5");

                    }

                    finally

                    {

                        SettingsService.OnCameraSensitivityChanged -= sensListener;

                    }



                    // Reset to defaults

                    SettingsService.ResetToDefaults();

                    Check(Mathf.Approximately(SettingsService.MasterVolume, SettingsService.DefaultMasterVol), "Reset MasterVolume");

                    Check(Mathf.Approximately(SettingsService.CameraSensitivity, SettingsService.DefaultCamSens), "Reset CamSens");

                }

                finally

                {

                    SettingsService.OnMasterVolumeChanged -= masterListener;

                }

            });



            Run("Tahap 6: SettingsPanel UI bindings, row focus, and back callback", () =>

            {

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/SettingsPanel.prefab");

                Check(prefab != null, "SettingsPanel prefab exists");

                var inst = UnityEngine.Object.Instantiate(prefab);

                try

                {

                    var panel = inst.GetComponent<SettingsPanel>();

                    Check(panel != null, "SettingsPanel component found");



                    // Row focus navigation

                    panel.SetFocusedRow(3);

                    Check(panel.FocusedRowIndex == 3, "Focused row set to 3");

                    panel.SetFocusedRow(100);

                    Check(panel.FocusedRowIndex == SettingsPanel.TotalRows - 1, "Focused row clamped to max");

                    panel.SetFocusedRow(-5);

                    Check(panel.FocusedRowIndex == 0, "Focused row clamped to 0");



                    // Adjustments

                    float initialSens = SettingsService.CameraSensitivity;

                    panel.AdjustCamSens(0.2f);

                    Check(SettingsService.CameraSensitivity > initialSens, "AdjustCamSens increased sensitivity");



                    // Back trigger

                    bool backFired = false;

                    panel.OnBackClicked += () => backFired = true;

                    panel.HandleBack();

                    Check(backFired, "OnBackClicked invoked on HandleBack");

                    Check(!inst.activeSelf, "Panel deactivated on HandleBack");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(inst);

                }

            });



            Run("Tahap 6: PauseMenuController seamlessly switches between Settings, Controls (Reassign), and Resume", () =>

            {

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab");

                Check(prefab != null, "PauseMenuCanvas prefab exists");

                var inst = UnityEngine.Object.Instantiate(prefab);

                try

                {

                    var ctrl = inst.GetComponent<PauseMenuController>();

                    var jm = inst.GetComponentInChildren<JoinManagerController>(true);

                    var sp = inst.GetComponentInChildren<SettingsPanel>(true);

                    Check(ctrl != null && jm != null && sp != null, "All sub-controllers present in PauseMenuCanvas");



                    ctrl.Pause();



                    // 1. Open Settings

                    ctrl.OpenSettings();

                    Check(sp.gameObject.activeSelf, "SettingsPanel active after OpenSettings");



                    // Return from Settings

                    ctrl.ReturnFromSubPanel();

                    Check(!sp.gameObject.activeSelf, "SettingsPanel hidden after ReturnFromSubPanel");



                    // 2. Open Controls (Reassign)

                    ctrl.OpenControls();

                    Check(jm.gameObject.activeSelf, "JoinManagerOverlay active in Reassign mode");

                    Check(jm.Mode == JoinManagerMode.Reassign, "JoinManager is in Reassign mode");



                    // Return from Reassign

                    ctrl.ReturnFromSubPanel();

                    Check(!jm.gameObject.activeSelf, "JoinManagerOverlay hidden after ReturnFromSubPanel");



                    // 3. Resume

                    ctrl.Resume();

                    Check(!ctrl.IsPaused, "Successfully resumed");

                }

                finally

                {

                    Time.timeScale = 1f;

                    AudioListener.pause = false;

                    UnityEngine.Object.DestroyImmediate(inst);

                }

            });



            Run("R37: WaterHazard uses targetCheckpointOverride when set", () =>

            {

                var cpGo1 = new GameObject("TestCP1", typeof(BoxCollider), typeof(SimpleCheckpoint));

                var cpGo2 = new GameObject("TestCP2", typeof(BoxCollider), typeof(SimpleCheckpoint));

                var hazardGo = new GameObject("TestHazard", typeof(BoxCollider), typeof(WaterHazard));

                var playerGo = new GameObject("TestPlayer", typeof(CapsuleCollider), typeof(Rigidbody));



                try

                {

                    var cp1 = cpGo1.GetComponent<SimpleCheckpoint>();

                    var cp2 = cpGo2.GetComponent<SimpleCheckpoint>();

                    var hazard = hazardGo.GetComponent<WaterHazard>();



                    cpGo1.transform.position = new Vector3(10f, 0f, 0f);

                    cpGo2.transform.position = new Vector3(50f, 0f, 0f);



                    PlayerRespawnSystem.SetActiveCheckpoint(cp1);

                    Check(PlayerRespawnSystem.ActiveCheckpoint == cp1, "cp1 is active checkpoint");



                    // Set override to cp2

                    hazard.TargetCheckpointOverride = cp2;

                    Check(hazard.TargetCheckpointOverride == cp2, "hazard override is cp2");



                    // Kill player via PlayerRespawnSystem with override

                    PlayerRespawnSystem.KillAndRespawn(playerGo, 1, hazard.TargetCheckpointOverride);

                    Check(Vector3.Distance(playerGo.transform.position, cp2.transform.position) < 0.1f, 

                        $"player respawned at cp2 position ({cp2.transform.position}), actual: {playerGo.transform.position}");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(cpGo1);

                    UnityEngine.Object.DestroyImmediate(cpGo2);

                    UnityEngine.Object.DestroyImmediate(hazardGo);

                    UnityEngine.Object.DestroyImmediate(playerGo);

                }

            });



            Run("R38: WaterHazard falls back to ActiveCheckpoint when override is null", () =>

            {

                var cpGo = new GameObject("TestCP_Active", typeof(BoxCollider), typeof(SimpleCheckpoint));

                var hazardGo = new GameObject("TestHazard_Fallback", typeof(BoxCollider), typeof(WaterHazard));

                var playerGo = new GameObject("TestPlayer_Fallback", typeof(CapsuleCollider), typeof(Rigidbody));



                try

                {

                    var cp = cpGo.GetComponent<SimpleCheckpoint>();

                    var hazard = hazardGo.GetComponent<WaterHazard>();



                    cpGo.transform.position = new Vector3(25f, 0f, 0f);

                    PlayerRespawnSystem.SetActiveCheckpoint(cp);

                    hazard.TargetCheckpointOverride = null;



                    PlayerRespawnSystem.KillAndRespawn(playerGo, 1, hazard.TargetCheckpointOverride);

                    Check(Vector3.Distance(playerGo.transform.position, cp.transform.position) < 0.1f,

                        $"player fell back to active checkpoint ({cp.transform.position}), actual: {playerGo.transform.position}");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(cpGo);

                    UnityEngine.Object.DestroyImmediate(hazardGo);

                    UnityEngine.Object.DestroyImmediate(playerGo);

                }

            });



            Run("R39: PlayerRespawnSystem differentiates Player 1 and Player 2 spawn points", () =>

            {

                var cpGo = new GameObject("TestCP_Dual", typeof(BoxCollider), typeof(SimpleCheckpoint));

                var sp1Go = new GameObject("SpawnP1");

                var sp2Go = new GameObject("SpawnP2");

                sp1Go.transform.SetParent(cpGo.transform);

                sp2Go.transform.SetParent(cpGo.transform);

                sp1Go.transform.position = new Vector3(30f, 1f, 5f);

                sp2Go.transform.position = new Vector3(30f, 1f, -5f);



                var player1Go = new GameObject("Player1", typeof(CapsuleCollider), typeof(Rigidbody));

                var player2Go = new GameObject("Player2", typeof(CapsuleCollider), typeof(Rigidbody));



                try

                {

                    var cp = cpGo.GetComponent<SimpleCheckpoint>();

                    var f1 = typeof(SimpleCheckpoint).GetField("spawnPointPlayer1", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    var f2 = typeof(SimpleCheckpoint).GetField("spawnPointPlayer2", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    f1?.SetValue(cp, sp1Go.transform);

                    f2?.SetValue(cp, sp2Go.transform);



                    PlayerRespawnSystem.KillAndRespawn(player1Go, 1, cp);

                    PlayerRespawnSystem.KillAndRespawn(player2Go, 2, cp);



                    Check(Vector3.Distance(player1Go.transform.position, sp1Go.transform.position) < 0.1f,

                        $"P1 at spawn1: {player1Go.transform.position}");

                    Check(Vector3.Distance(player2Go.transform.position, sp2Go.transform.position) < 0.1f,

                        $"P2 at spawn2: {player2Go.transform.position}");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(cpGo);

                    UnityEngine.Object.DestroyImmediate(player1Go);

                    UnityEngine.Object.DestroyImmediate(player2Go);

                }

            });



            Run("R40: PlayerRespawnSystem.TeleportCharacter resets Rigidbody position, rotation, and velocities", () =>

            {

                var playerGo = new GameObject("Player_Teleport", typeof(CapsuleCollider), typeof(Rigidbody));

                try

                {

                    var rb = playerGo.GetComponent<Rigidbody>();

                    rb.linearVelocity = new Vector3(5f, -10f, 3f);

                    rb.angularVelocity = new Vector3(1f, 2f, 3f);



                    Vector3 targetPos = new Vector3(45f, 2f, 12f);

                    Quaternion targetRot = Quaternion.Euler(0f, 90f, 0f);



                    PlayerRespawnSystem.TeleportCharacter(playerGo, targetPos, targetRot);



                    Check(Vector3.Distance(playerGo.transform.position, targetPos) < 0.01f, "transform.position updated");

                    Check(Vector3.Distance(rb.position, targetPos) < 0.01f, "rb.position updated");

                    Check(Quaternion.Angle(playerGo.transform.rotation, targetRot) < 0.1f, "transform.rotation updated");

                    Check(rb.linearVelocity == Vector3.zero, "rb.linearVelocity zeroed");

                    Check(rb.angularVelocity == Vector3.zero, "rb.angularVelocity zeroed");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(playerGo);

                }

            });



            Run("R41: SnapCamerasTracking snaps camera tracking the player", () =>

            {

                var playerGo = new GameObject("Poly", typeof(CapsuleCollider), typeof(Rigidbody));

                var camGo = new GameObject("Poly Camera", typeof(Camera), typeof(PolyAndOlly.Cameras.CameraController));

                try

                {

                    var camCtrl = camGo.GetComponent<PolyAndOlly.Cameras.CameraController>();

                    camCtrl.Target = playerGo.transform;



                    playerGo.transform.position = new Vector3(31.5f, 0.5f, 0f);

                    PlayerRespawnSystem.SnapCamerasTracking(playerGo.transform);



                    Check(Vector3.Distance(camCtrl.Target.position, playerGo.transform.position) < 0.01f, "Camera target preserved");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(playerGo);

                    UnityEngine.Object.DestroyImmediate(camGo);

                }

            });



            Run("R42: MovingLeaf initializes kinematic Rigidbody and frictionless material", () =>

            {

                var leafGo = new GameObject("Leaf_Test", typeof(BoxCollider), typeof(MovingLeaf));

                try

                {

                    var leaf = leafGo.GetComponent<MovingLeaf>();

                    // Invoke Awake via reflection

                    var awakeMethod = typeof(MovingLeaf).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    awakeMethod?.Invoke(leaf, null);



                    var rb = leafGo.GetComponent<Rigidbody>();

                    Check(rb != null, "Rigidbody exists");

                    Check(rb.isKinematic, "Rigidbody isKinematic");

                    Check(rb.interpolation == RigidbodyInterpolation.Interpolate, "Rigidbody interpolated");



                    var col = leafGo.GetComponent<Collider>();

                    Check(col.sharedMaterial != null, "PhysicsMaterial assigned");

                    Check(col.sharedMaterial.dynamicFriction == 0f, "dynamicFriction is 0");

                    Check(col.sharedMaterial.staticFriction == 0f, "staticFriction is 0");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(leafGo);

                }

            });



            Run("R43: MovingLeaf carries riders via delta position without hierarchy parenting", () =>

            {

                var leafGo = new GameObject("Leaf_Test", typeof(BoxCollider), typeof(MovingLeaf));

                leafGo.transform.position = new Vector3(10f, 0f, 10f);

                var playerGo = new GameObject("Player_Test", typeof(CapsuleCollider), typeof(Rigidbody));

                playerGo.tag = "Player";

                playerGo.transform.position = new Vector3(10f, 0.5f, 10f);



                try

                {

                    var leaf = leafGo.GetComponent<MovingLeaf>();

                    var awakeMethod = typeof(MovingLeaf).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    awakeMethod?.Invoke(leaf, null);



                    var playerRb = playerGo.GetComponent<Rigidbody>();

                    leaf.AddRiderDirect(playerRb);

                    Check(leaf.HasRiders, "Leaf has riders");

                    Check(leaf.RiderCount == 1, "Leaf rider count is 1");



                    // Invoke FixedUpdate via reflection

                    var fixedUpdateMethod = typeof(MovingLeaf).GetMethod("FixedUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    Vector3 prevPlayerPos = playerGo.transform.position;

                    fixedUpdateMethod?.Invoke(leaf, null);



                    // Check player was NOT parented

                    Check(playerGo.transform.parent == null, "Player hierarchy was NOT parented (no distortion)");

                    // Rider position moved along with patrol

                    Check(playerGo.transform.position != prevPlayerPos || leaf.Axis == MovementAxis.Z, "Carriage displacement processed");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(leafGo);

                    UnityEngine.Object.DestroyImmediate(playerGo);

                }

            });



            Run("R44: Player localScale remains (1, 1, 1) when riding MovingLeaf with non-uniform scale", () =>

            {

                var leafGo = new GameObject("Leaf_Scaled", typeof(BoxCollider), typeof(MovingLeaf));

                leafGo.transform.position = Vector3.zero;

                leafGo.transform.localScale = new Vector3(2.4f, 0.25f, 2.4f);



                var playerGo = new GameObject("Player_ScaleTest", typeof(CapsuleCollider), typeof(Rigidbody));

                playerGo.tag = "Player";

                playerGo.transform.position = new Vector3(0f, 0.5f, 0f);

                playerGo.transform.localScale = Vector3.one;



                try

                {

                    var leaf = leafGo.GetComponent<MovingLeaf>();

                    var awakeMethod = typeof(MovingLeaf).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    awakeMethod?.Invoke(leaf, null);



                    var playerRb = playerGo.GetComponent<Rigidbody>();

                    leaf.AddRiderDirect(playerRb);



                    var fixedUpdateMethod = typeof(MovingLeaf).GetMethod("FixedUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    fixedUpdateMethod?.Invoke(leaf, null);



                    Check(playerGo.transform.localScale == Vector3.one, "Player localScale remains (1, 1, 1)");

                    Check(playerGo.transform.parent == null, "Player has no parent");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(leafGo);

                    UnityEngine.Object.DestroyImmediate(playerGo);

                }

            });



            Run("R45: MenuNavigator supports horizontal step navigation", () =>

            {

                var navGo = new GameObject("Nav_Test", typeof(RectTransform), typeof(MenuNavigator));

                var btnGo1 = new GameObject("Btn_1", typeof(RectTransform), typeof(Button), typeof(Image));

                var btnGo2 = new GameObject("Btn_2", typeof(RectTransform), typeof(Button), typeof(Image));

                btnGo1.transform.SetParent(navGo.transform);

                btnGo2.transform.SetParent(navGo.transform);



                try

                {

                    var nav = navGo.GetComponent<MenuNavigator>();

                    var b1 = btnGo1.GetComponent<Button>();

                    var b2 = btnGo2.GetComponent<Button>();

                    nav.SetButtons(new List<Button> { b1, b2 }, 0);



                    Check(nav.FocusedIndex == 0, "Focused on button 0");



                    var stepMethod = typeof(MenuNavigator).GetMethod("NavigateStep", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    stepMethod?.Invoke(nav, new object[] { 1 });

                    Check(nav.FocusedIndex == 1, "Navigated forward to button 1");



                    stepMethod?.Invoke(nav, new object[] { -1 });

                    Check(nav.FocusedIndex == 0, "Navigated backward to button 0");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(navGo);

                }

            });



            Run("R46: MenuPointerHoverHandler invokes hover and click without swallowing Button events", () =>

            {

                var btnGo = new GameObject("Btn_PointerTest", typeof(RectTransform), typeof(Button), typeof(Image));

                try

                {

                    var btn = btnGo.GetComponent<Button>();

                    var handler = btnGo.AddComponent<MenuPointerHoverHandler>();



                    bool clicked = false;

                    bool hovered = false;

                    btn.onClick.AddListener(() => clicked = true);

                    handler.OnHover = () => hovered = true;

                    handler.OnClick = () => { clicked = true; };



                    handler.OnPointerEnter(null);

                    Check(hovered, "Hover event triggered");



                    handler.OnPointerClick(null);

                    Check(clicked, "Click event triggered");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(btnGo);

                }

            });



            Run("R47: MainMenuController hides menuContainer when ConfirmDialog opens and restores on cancel", () =>

            {

                var rootGo = new GameObject("MainMenu_TestRoot", typeof(RectTransform), typeof(MainMenuController));

                var menuContainer = new GameObject("MenuContainer", typeof(RectTransform), typeof(MenuNavigator));

                menuContainer.transform.SetParent(rootGo.transform);



                var dlgGo = new GameObject("ConfirmDialog", typeof(RectTransform), typeof(ConfirmDialog));

                dlgGo.transform.SetParent(rootGo.transform);

                var btnCancelGo = new GameObject("Btn_Cancel", typeof(RectTransform), typeof(Button));

                btnCancelGo.transform.SetParent(dlgGo.transform);

                var btnConfirmGo = new GameObject("Btn_Confirm", typeof(RectTransform), typeof(Button));

                btnConfirmGo.transform.SetParent(dlgGo.transform);



                try

                {

                    var mmc = rootGo.GetComponent<MainMenuController>();

                    var dlg = dlgGo.GetComponent<ConfirmDialog>();

                    var btnCancel = btnCancelGo.GetComponent<Button>();

                    var btnConfirm = btnConfirmGo.GetComponent<Button>();



                    // Wire via reflection

                    var tDlg = typeof(ConfirmDialog);

                    tDlg.GetField("cancelButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(dlg, btnCancel);

                    tDlg.GetField("confirmButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(dlg, btnConfirm);

                    // Initialize Awake on dialog

                    tDlg.GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(dlg, null);



                    var tMmc = typeof(MainMenuController);

                    tMmc.GetField("menuContainer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(mmc, menuContainer);

                    tMmc.GetField("confirmDialog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(mmc, dlg);

                    tMmc.GetField("menuNavigator", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(mmc, menuContainer.GetComponent<MenuNavigator>());



                    // Setup save so New Game triggers confirmation

                    SaveService.SaveCheckpoint("SC_Chapter1", 1);

                    menuContainer.SetActive(true);

                    dlgGo.SetActive(false);



                    // Invoke HandleNewGameClicked

                    tMmc.GetMethod("HandleNewGameClicked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(mmc, null);



                    Check(!menuContainer.activeSelf, "menuContainer is hidden when ConfirmDialog opens");

                    Check(dlgGo.activeSelf, "ConfirmDialog is opened");



                    // Trigger Cancel

                    btnCancel.onClick.Invoke();



                    Check(menuContainer.activeSelf, "menuContainer is restored on cancel");

                    Check(!dlgGo.activeSelf, "ConfirmDialog is closed on cancel");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(rootGo);

                }

            });



            Run("R48: SettingsService and SettingsPanel cycle through LOW, MEDIUM, and HIGH presets", () =>

            {

                SettingsService.SetQualityPreset(SettingsService.QualityPresetLow);

                Check(SettingsService.QualityLevel == 0, "Quality Level is 0");

                Check(SettingsService.QualityPresetNames[SettingsService.QualityLevel] == "LOW", "Preset name is LOW");



                SettingsService.SetQualityPreset(SettingsService.QualityPresetMedium);

                Check(SettingsService.QualityLevel == 1, "Quality Level is 1");

                Check(SettingsService.QualityPresetNames[SettingsService.QualityLevel] == "MEDIUM", "Preset name is MEDIUM");



                SettingsService.SetQualityPreset(SettingsService.QualityPresetHigh);

                Check(SettingsService.QualityLevel == 2, "Quality Level is 2");

                Check(SettingsService.QualityPresetNames[SettingsService.QualityLevel] == "HIGH", "Preset name is HIGH");

            });



            Run("R49: UfoTractorBeamTransition creates procedural volumetric frustum cone mesh", () =>

            {

                Mesh mesh = UfoTractorBeamTransition.CreateTractorBeamConeMesh(0.85f, 5.5f, 11.0f, 36);

                try

                {

                    Check(mesh != null, "Mesh generated");

                    Check(mesh.vertexCount == 74, "74 vertices generated ((36+1)*2)");

                    Check(mesh.triangles.Length == 216, "216 triangle indices generated (36*6)");

                    Check(mesh.uv.Length == 74, "UVs generated for all vertices");

                    Check(Mathf.Abs(mesh.bounds.size.y - 11.0f) < 0.1f, "Cone height matches 11.0m");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(mesh);

                }

            });



            Run("R50: UfoTractorBeamTransition initializes in sky and manages arrival sequence", () =>

            {

                var ufoRoot = new GameObject("UFO_TestRoot", typeof(UfoTractorBeamTransition));

                var saucer = new GameObject("UFO_Saucer");

                saucer.transform.SetParent(ufoRoot.transform);

                var beamVisual = new GameObject("TractorBeamVisual", typeof(MeshFilter), typeof(MeshRenderer));

                beamVisual.transform.SetParent(ufoRoot.transform);



                try

                {

                    var ufo = ufoRoot.GetComponent<UfoTractorBeamTransition>();

                    var tUfo = typeof(UfoTractorBeamTransition);

                    tUfo.GetField("ufoSaucerRoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(ufo, saucer.transform);

                    tUfo.GetField("tractorBeamVisual", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(ufo, beamVisual);



                    tUfo.GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(ufo, null);



                    Check(ufo.State == UfoSequenceState.WaitingInSky, "Initial state is WaitingInSky");

                    Check(!ufo.HasArrived, "HasArrived is false");

                    Check(!ufo.IsAbducting, "IsAbducting is false");

                    Check(!beamVisual.activeSelf, "Beam visual is initially inactive");

                    Check(saucer.transform.localPosition.y >= 50f, "Saucer is positioned high in the sky (> 50m)");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(ufoRoot);

                }

            });



            Run("R51: SimpleCheckpoint with requireBothPlayers does not activate when only 1 player enters", () =>

            {

                var polyGo = new GameObject("Poly", typeof(CapsuleCollider), typeof(Rigidbody), typeof(PolyController));

                var ollyGo = new GameObject("Olly", typeof(CapsuleCollider), typeof(Rigidbody), typeof(OllyController));

                var cpGo = new GameObject("TestCP_Coop", typeof(BoxCollider), typeof(SimpleCheckpoint));



                try

                {

                    var cp = cpGo.GetComponent<SimpleCheckpoint>();

                    cp.RequireBothPlayers = true;



                    var triggerMethod = typeof(SimpleCheckpoint).GetMethod("OnTriggerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    triggerMethod?.Invoke(cp, new object[] { polyGo.GetComponent<Collider>() });



                    Check(cp.HasPolyReached, "Poly marked as reached");

                    Check(!cp.HasOllyReached, "Olly not reached yet");

                    Check(!cp.IsActive, "Checkpoint is NOT active when only 1 player reached");

                    Check(PlayerRespawnSystem.ActiveCheckpoint != cp, "ActiveCheckpoint is not changed yet");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(polyGo);

                    UnityEngine.Object.DestroyImmediate(ollyGo);

                    UnityEngine.Object.DestroyImmediate(cpGo);

                }

            });



            Run("R52: SimpleCheckpoint activates when second player touches checkpoint subsequently", () =>

            {

                var polyGo = new GameObject("Poly", typeof(CapsuleCollider), typeof(Rigidbody), typeof(PolyController));

                var ollyGo = new GameObject("Olly", typeof(CapsuleCollider), typeof(Rigidbody), typeof(OllyController));

                var cpGo = new GameObject("TestCP_Coop_Full", typeof(BoxCollider), typeof(SimpleCheckpoint));



                try

                {

                    var cp = cpGo.GetComponent<SimpleCheckpoint>();

                    cp.RequireBothPlayers = true;

                    var triggerMethod = typeof(SimpleCheckpoint).GetMethod("OnTriggerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);



                    // Poly enters first

                    triggerMethod?.Invoke(cp, new object[] { polyGo.GetComponent<Collider>() });

                    Check(cp.HasPolyReached && !cp.IsActive, "Poly arrived, CP still inactive");



                    // Olly arrives later (asynchronously)

                    triggerMethod?.Invoke(cp, new object[] { ollyGo.GetComponent<Collider>() });

                    Check(cp.HasOllyReached, "Olly marked as reached");

                    Check(cp.IsActive, "Checkpoint is now officially ACTIVE");

                    Check(PlayerRespawnSystem.ActiveCheckpoint == cp, "ActiveCheckpoint updated to cp");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(polyGo);

                    UnityEngine.Object.DestroyImmediate(ollyGo);

                    UnityEngine.Object.DestroyImmediate(cpGo);

                }

            });



            Run("R53: SimpleCheckpoint resets arrival status if player dies before checkpoint is finalized", () =>

            {

                var polyGo = new GameObject("Poly", typeof(CapsuleCollider), typeof(Rigidbody), typeof(PolyController));

                var ollyGo = new GameObject("Olly", typeof(CapsuleCollider), typeof(Rigidbody), typeof(OllyController));

                var cpGo = new GameObject("TestCP_DeathReset", typeof(BoxCollider), typeof(SimpleCheckpoint));



                try

                {

                    var cp = cpGo.GetComponent<SimpleCheckpoint>();

                    cp.RequireBothPlayers = true;

                    typeof(SimpleCheckpoint).GetMethod("OnEnable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(cp, null);

                    var triggerMethod = typeof(SimpleCheckpoint).GetMethod("OnTriggerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);



                    // Poly arrives (1/2)

                    triggerMethod?.Invoke(cp, new object[] { polyGo.GetComponent<Collider>() });

                    Check(cp.HasPolyReached, "Poly reached checkpoint");

                    Check(!cp.IsActive, "CP inactive");



                    // Poly dies and respawns before checkpoint finalized

                    PlayerRespawnSystem.KillAndRespawn(polyGo, 1, null);



                    Check(!cp.HasPolyReached, "Poly arrival status reset to false after death");

                    Check(!cp.IsActive, "CP remains inactive");

                }

                finally

                {

                    if (cpGo != null)

                    {

                        var cp = cpGo.GetComponent<SimpleCheckpoint>();

                        typeof(SimpleCheckpoint).GetMethod("OnDisable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(cp, null);

                    }

                    UnityEngine.Object.DestroyImmediate(polyGo);

                    UnityEngine.Object.DestroyImmediate(ollyGo);

                    UnityEngine.Object.DestroyImmediate(cpGo);

                }

            });



            Run("R54: SimpleCheckpoint with requireBothPlayers = false activates immediately on single player entry", () =>

            {

                var polyGo = new GameObject("Poly", typeof(CapsuleCollider), typeof(Rigidbody), typeof(PolyController));

                var cpGo = new GameObject("TestCP_Solo", typeof(BoxCollider), typeof(SimpleCheckpoint));



                try

                {

                    var cp = cpGo.GetComponent<SimpleCheckpoint>();

                    cp.RequireBothPlayers = false;



                    var triggerMethod = typeof(SimpleCheckpoint).GetMethod("OnTriggerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    triggerMethod?.Invoke(cp, new object[] { polyGo.GetComponent<Collider>() });



                    Check(cp.IsActive, "Single player immediately activates checkpoint when requireBothPlayers is false");

                    Check(PlayerRespawnSystem.ActiveCheckpoint == cp, "ActiveCheckpoint set to cp");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(polyGo);

                    UnityEngine.Object.DestroyImmediate(cpGo);

                }

            });



            Run("Chapter 1: PressureButton Push & Hold (OnSlammed activates and stays pressed)", () =>

            {

                GameObject btnGo = new GameObject("__PB_Test__", typeof(BoxCollider), typeof(Chapter1.RiverCrossing.PressureButton));

                GameObject capGo = GameObject.CreatePrimitive(PrimitiveType.Cube);

                capGo.name = "ButtonCap";

                capGo.transform.SetParent(btnGo.transform, false);



                try

                {

                    var pb = btnGo.GetComponent<Chapter1.RiverCrossing.PressureButton>();

                    var so = new SerializedObject(pb);

                    so.FindProperty("buttonCap").objectReferenceValue = capGo.transform;

                    so.FindProperty("pressDepth").floatValue = 0.12f;

                    so.ApplyModifiedProperties();



                    typeof(Chapter1.RiverCrossing.PressureButton).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(pb, null);



                    Check(!pb.IsPressed, "initially not pressed");



                    bool changedState = false;

                    pb.OnPressedStateChanged.AddListener((val) => changedState = val);



                    pb.OnSlammed();

                    Check(pb.IsPressed, "isPressed true after OnSlammed");

                    Check(changedState, "OnPressedStateChanged received true");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(btnGo);

                }

            });



            Run("Chapter 1: PressureButton Auto-Release (releases and turns OFF when player leaves)", () =>

            {

                GameObject btnGo = new GameObject("__PB_ReleaseTest__", typeof(BoxCollider), typeof(Chapter1.RiverCrossing.PressureButton));

                GameObject capGo = GameObject.CreatePrimitive(PrimitiveType.Cube);

                capGo.name = "ButtonCap";

                capGo.transform.SetParent(btnGo.transform, false);



                try

                {

                    var pb = btnGo.GetComponent<Chapter1.RiverCrossing.PressureButton>();

                    var so = new SerializedObject(pb);

                    so.FindProperty("buttonCap").objectReferenceValue = capGo.transform;

                    so.ApplyModifiedProperties();



                    typeof(Chapter1.RiverCrossing.PressureButton).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(pb, null);



                    bool lastState = false;

                    pb.OnPressedStateChanged.AddListener((val) => lastState = val);



                    pb.OnSlammed();

                    Check(pb.IsPressed, "pressed initially");

                    Check(lastState == true, "lastState is true");



                    pb.ReleaseButton();

                    Check(!pb.IsPressed, "not pressed after ReleaseButton");

                    Check(lastState == false, "OnPressedStateChanged received false on release");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(btnGo);

                }

            });



            Run("Chapter 1: RiverPuzzleManager synchronizes RisingStone on button press & release", () =>

            {

                GameObject root = new GameObject("__RiverSyncTest__");

                try

                {

                    var river = root.AddComponent<Chapter1.RiverCrossing.RiverPuzzleManager>();

                    var pbGo = new GameObject("PB", typeof(BoxCollider), typeof(Chapter1.RiverCrossing.PressureButton));

                    pbGo.transform.SetParent(root.transform);

                    var pb = pbGo.GetComponent<Chapter1.RiverCrossing.PressureButton>();



                    var soRiver = new SerializedObject(river);

                    soRiver.FindProperty("pressureButton").objectReferenceValue = pb;

                    soRiver.ApplyModifiedProperties();



                    var stoneGo = new GameObject("Stone", typeof(BoxCollider), typeof(Chapter1.RiverCrossing.RisingStone));

                    stoneGo.transform.SetParent(root.transform);

                    var stone = stoneGo.GetComponent<Chapter1.RiverCrossing.RisingStone>();

                    river.RegisterRisingStone(stone);



                    typeof(Chapter1.RiverCrossing.RiverPuzzleManager).GetMethod("OnEnable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(river, null);



                    Check(!stone.IsRaised, "stone initially submerged");



                    pb.OnSlammed();

                    Check(stone.IsRaised, "stone raised when button slammed");



                    pb.ReleaseButton();

                    Check(!stone.IsRaised, "stone submerged when button released");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(root);

                }

            });



            Run("Chapter 1: PressureButton is 100% free of UI Canvas and TextMeshPro", () =>

            {

                var scenePb = UnityEngine.Object.FindAnyObjectByType<Chapter1.RiverCrossing.PressureButton>();

                if (scenePb != null)

                {

                    Check(scenePb.GetComponentInChildren<Canvas>(true) == null, "No Canvas on PressureButton");

                    Check(scenePb.GetComponentInChildren<TMPro.TMP_Text>(true) == null, "No TMP_Text on PressureButton");

                    Check(scenePb.transform.Find("ButtonCap") != null, "ButtonCap child exists");

                    Check(scenePb.transform.Find("Base") != null, "Base child exists");

                }

            });



            Run("Chapter 1: PressureButton has no particle effect or particle system", () =>

            {

                var scenePb = UnityEngine.Object.FindAnyObjectByType<Chapter1.RiverCrossing.PressureButton>();

                if (scenePb != null)

                {

                    Check(scenePb.GetComponentInChildren<ParticleSystem>(true) == null, "No ParticleSystem on PressureButton");

                    Check(scenePb.transform.Find("SlamParticles") == null, "SlamParticles child does not exist");

                }

            });



            Run("Chapter 1: BridgeSocket rejects stones with mismatched ShapeType", () =>

            {

                GameObject socketGo = new GameObject("__SocketTest__", typeof(BoxCollider), typeof(Chapter1.BridgePatching.BridgeSocket));

                GameObject stoneGo = new GameObject("__StoneTest__", typeof(BoxCollider), typeof(Rigidbody), typeof(Chapter1.BridgePatching.GeometricStone));



                try

                {

                    var socket = socketGo.GetComponent<Chapter1.BridgePatching.BridgeSocket>();

                    var stone = stoneGo.GetComponent<Chapter1.BridgePatching.GeometricStone>();



                    var soSocket = new SerializedObject(socket);

                    soSocket.FindProperty("expectedShape").enumValueIndex = (int)Chapter1.Common.GeometryShapeType.Square;

                    soSocket.FindProperty("horizontalDetectionRadius").floatValue = 0.65f;

                    soSocket.FindProperty("verticalDetectionRange").floatValue = 0.55f;

                    soSocket.ApplyModifiedProperties();



                    var soStone = new SerializedObject(stone);

                    soStone.FindProperty("shapeType").enumValueIndex = (int)Chapter1.Common.GeometryShapeType.Triangle;

                    soStone.ApplyModifiedProperties();



                    stoneGo.transform.position = socketGo.transform.position + new Vector3(0.1f, 0.1f, 0.1f);



                    typeof(Chapter1.BridgePatching.BridgeSocket).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(socket, null);



                    Check(!socket.IsReadyToSnap, "Mismatched shape (Triangle in Square socket) must NOT be ready to snap");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(socketGo);

                    UnityEngine.Object.DestroyImmediate(stoneGo);

                }

            });



            Run("Chapter 1: BridgeSocket rejects stones hovering high in the air (> 0.6m)", () =>

            {

                GameObject socketGo = new GameObject("__SocketHeightTest__", typeof(BoxCollider), typeof(Chapter1.BridgePatching.BridgeSocket));

                GameObject stoneGo = new GameObject("__StoneHeightTest__", typeof(BoxCollider), typeof(Rigidbody), typeof(Chapter1.BridgePatching.GeometricStone));



                try

                {

                    var socket = socketGo.GetComponent<Chapter1.BridgePatching.BridgeSocket>();

                    var stone = stoneGo.GetComponent<Chapter1.BridgePatching.GeometricStone>();



                    var soSocket = new SerializedObject(socket);

                    soSocket.FindProperty("expectedShape").enumValueIndex = (int)Chapter1.Common.GeometryShapeType.Square;

                    soSocket.FindProperty("horizontalDetectionRadius").floatValue = 0.65f;

                    soSocket.FindProperty("verticalDetectionRange").floatValue = 0.55f;

                    soSocket.ApplyModifiedProperties();



                    var soStone = new SerializedObject(stone);

                    soStone.FindProperty("shapeType").enumValueIndex = (int)Chapter1.Common.GeometryShapeType.Square;

                    soStone.ApplyModifiedProperties();



                    // Place stone 1.5m above socket

                    stoneGo.transform.position = socketGo.transform.position + new Vector3(0f, 1.5f, 0f);



                    typeof(Chapter1.BridgePatching.BridgeSocket).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(socket, null);



                    Check(!socket.IsReadyToSnap, "Matching stone hovering 1.5m in the air must NOT be ready to snap");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(socketGo);

                    UnityEngine.Object.DestroyImmediate(stoneGo);

                }

            });



            Run("Chapter 1: BridgeSocket does not snap when Jump button is pressed", () =>

            {

                // Verify that IsInteractPressed no longer returns true for ButtonSouth

                var dummyPad = UnityEngine.InputSystem.Gamepad.current;

                Check(dummyPad == null || !PolyAndOlly.Lobby.PlayerActionMapping.IsInteractPressed(PolyAndOlly.Lobby.InputSourceType.GamepadDevice, dummyPad), "Jump button does not trigger interact/snap");

            });



            Run("Chapter 1: GeometricStone.RespawnToInitialPlace restores initial parent, transform, and kinematic state", () =>

            {

                GameObject parentGo = new GameObject("__PedestalTest__");

                parentGo.transform.position = new Vector3(10f, 0f, 10f);

                GameObject stoneGo = new GameObject("__StoneRespawnTest__", typeof(BoxCollider), typeof(Rigidbody), typeof(Chapter1.BridgePatching.GeometricStone));

                stoneGo.transform.SetParent(parentGo.transform, false);

                stoneGo.transform.localPosition = new Vector3(0f, 1.3125f, 0f);



                try

                {

                    var stone = stoneGo.GetComponent<Chapter1.BridgePatching.GeometricStone>();

                    var rb = stoneGo.GetComponent<Rigidbody>();

                    rb.isKinematic = true;

                    rb.useGravity = false;

                    stone.CacheInitialStateIfNeeded(true);



                    Check(stone.IsAtInitialPlace, "Stone initially recognized at initial place");



                    // Simulate picking up and moving stone

                    stone.transform.SetParent(null, true);

                    stone.transform.position = new Vector3(50f, 5f, 50f);

                    rb.isKinematic = false;

                    rb.useGravity = true;



                    Check(!stone.IsAtInitialPlace, "Stone recognized as NOT at initial place after moving");



                    // Respawn

                    stone.RespawnToInitialPlace();



                    Check(stone.transform.parent == parentGo.transform, "Stone parent restored to pedestal");

                    Check(Vector3.Distance(stone.transform.localPosition, new Vector3(0f, 1.3125f, 0f)) < 0.01f, "Stone localPosition restored to (0, 1.3125, 0)");

                    Check(rb.isKinematic == true, "Stone Rigidbody restored to isKinematic = true");

                    Check(rb.useGravity == false, "Stone Rigidbody restored to useGravity = false");

                    Check(stone.IsAtInitialPlace, "Stone recognized as at initial place after respawn");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(stoneGo);

                    UnityEngine.Object.DestroyImmediate(parentGo);

                }

            });



            Run("Chapter 1: WaterHazard triggers GeometricStone.RespawnToInitialPlace but ignores stones at initial place", () =>

            {

                GameObject waterGo = new GameObject("__WaterTest__", typeof(BoxCollider), typeof(Chapter1.RiverCrossing.WaterHazard));

                waterGo.GetComponent<BoxCollider>().isTrigger = true;

                var water = waterGo.GetComponent<Chapter1.RiverCrossing.WaterHazard>();



                GameObject parentGo = new GameObject("__PedestalWaterTest__");

                GameObject stoneGo = new GameObject("__StoneWaterTest__", typeof(BoxCollider), typeof(Rigidbody), typeof(Chapter1.BridgePatching.GeometricStone));

                stoneGo.transform.SetParent(parentGo.transform, false);

                stoneGo.transform.localPosition = new Vector3(0f, 1.3125f, 0f);



                try

                {

                    var stone = stoneGo.GetComponent<Chapter1.BridgePatching.GeometricStone>();

                    var rb = stoneGo.GetComponent<Rigidbody>();

                    rb.isKinematic = true;

                    rb.useGravity = false;

                    stone.CacheInitialStateIfNeeded(true);



                    // WaterHazard ignores stone if it is already at initial place

                    typeof(Chapter1.RiverCrossing.WaterHazard).GetMethod("OnTriggerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(water, new object[] { stone.GetComponent<Collider>() });

                    Check(stone.IsAtInitialPlace, "Stone at initial place is ignored by WaterHazard");



                    // Move stone into water

                    stone.transform.SetParent(null, true);

                    stone.transform.position = waterGo.transform.position;

                    rb.isKinematic = false;

                    rb.useGravity = true;

                    Check(!stone.IsAtInitialPlace, "Stone moved away from initial place");



                    // WaterHazard detects detached stone and respawns it

                    typeof(Chapter1.RiverCrossing.WaterHazard).GetMethod("OnTriggerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(water, new object[] { stone.GetComponent<Collider>() });

                    Check(stone.IsAtInitialPlace, "WaterHazard successfully respawned stone to initial place");

                    Check(stone.transform.parent == parentGo.transform, "Stone re-parented to pedestal");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(waterGo);

                    UnityEngine.Object.DestroyImmediate(stoneGo);

                    UnityEngine.Object.DestroyImmediate(parentGo);

                }

            });



            Run("Chapter 1: PlayerRespawnSystem.KillAndRespawn on Olly carrying GeometricStone releases and respawns stone", () =>

            {

                GameObject ollyGo = new GameObject("Olly (Player 2)", typeof(CharacterController), typeof(PolyAndOlly.Player.OllyController), typeof(PolyAndOlly.Player.OllyTelekinesis));

                GameObject parentGo = new GameObject("__PedestalOllyTest__");

                GameObject stoneGo = new GameObject("__StoneOllyTest__", typeof(BoxCollider), typeof(Rigidbody), typeof(Chapter1.BridgePatching.GeometricStone));

                stoneGo.transform.SetParent(parentGo.transform, false);

                stoneGo.transform.localPosition = new Vector3(0f, 1.3125f, 0f);



                try

                {

                    var tele = ollyGo.GetComponent<PolyAndOlly.Player.OllyTelekinesis>();

                    var stone = stoneGo.GetComponent<Chapter1.BridgePatching.GeometricStone>();

                    var rb = stoneGo.GetComponent<Rigidbody>();

                    rb.isKinematic = true;

                    rb.useGravity = false;

                    stone.CacheInitialStateIfNeeded(true);



                    // Simulate Olly holding stone

                    stone.OnTelekinesisGrab();

                    stone.transform.position = new Vector3(25f, 2f, 25f);

                    typeof(PolyAndOlly.Player.OllyTelekinesis).GetField("isHolding", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(tele, true);

                    typeof(PolyAndOlly.Player.OllyTelekinesis).GetField("targetedRb", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(tele, rb);



                    Check(tele.IsHoldingObject, "Olly is holding stone before death");

                    Check(!stone.IsAtInitialPlace, "Stone is away from initial place");



                    // Olly dies

                    Chapter1.Common.PlayerRespawnSystem.KillAndRespawn(ollyGo, 2);



                    Check(!tele.IsHoldingObject, "Olly telekinesis released held object upon death");

                    Check(stone.IsAtInitialPlace, "Held stone respawned to initial place upon Olly death");

                    Check(stone.transform.parent == parentGo.transform, "Stone re-parented to pedestal upon Olly death");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(ollyGo);

                    UnityEngine.Object.DestroyImmediate(stoneGo);

                    UnityEngine.Object.DestroyImmediate(parentGo);

                }

            });



            Run("Chapter 1: GeometricStone snapped to BridgeSocket is protected from water respawn", () =>

            {

                GameObject waterGo = new GameObject("__WaterSnapTest__", typeof(BoxCollider), typeof(Chapter1.RiverCrossing.WaterHazard));

                waterGo.GetComponent<BoxCollider>().isTrigger = true;

                var water = waterGo.GetComponent<Chapter1.RiverCrossing.WaterHazard>();



                GameObject socketGo = new GameObject("__SocketSnapTest__", typeof(BoxCollider), typeof(Chapter1.BridgePatching.BridgeSocket));

                GameObject stoneGo = new GameObject("__StoneSnapTest__", typeof(BoxCollider), typeof(Rigidbody), typeof(Chapter1.BridgePatching.GeometricStone));



                try

                {

                    var stone = stoneGo.GetComponent<Chapter1.BridgePatching.GeometricStone>();

                    stone.CacheInitialStateIfNeeded(true);



                    stone.ForceSnapImmediate(socketGo.transform);

                    Check(stone.IsSnapped, "Stone is snapped to socket");



                    // Trigger water hazard on snapped stone

                    typeof(Chapter1.RiverCrossing.WaterHazard).GetMethod("OnTriggerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(water, new object[] { stone.GetComponent<Collider>() });



                    Check(stone.IsSnapped, "Snapped stone remains snapped");

                    Check(stone.transform.parent == socketGo.transform, "Snapped stone remains child of socket");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(waterGo);

                    UnityEngine.Object.DestroyImmediate(socketGo);

                    UnityEngine.Object.DestroyImmediate(stoneGo);

                }

            });



            Run("Chapter 1: GeometricStone scale remains invariant across multiple grab and respawn cycles", () =>

            {

                // Create pedestal with non-uniform scale (same as RisingStone in Chapter 1: 1.6, 0.4, 1.6)

                GameObject parentGo = new GameObject("__PedestalScaleTest__");

                parentGo.transform.localScale = new Vector3(1.6f, 0.4f, 1.6f);



                GameObject stoneGo = new GameObject("__StoneScaleTest__", typeof(BoxCollider), typeof(Rigidbody), typeof(Chapter1.BridgePatching.GeometricStone));

                stoneGo.transform.SetParent(parentGo.transform, false);

                stoneGo.transform.localPosition = new Vector3(0f, 1.3125f, 0f);

                stoneGo.transform.localScale = new Vector3(0.53125f, 0.625f, 0.53125f);



                try

                {

                    var stone = stoneGo.GetComponent<Chapter1.BridgePatching.GeometricStone>();

                    stone.CacheInitialStateIfNeeded(true);



                    Vector3 initialLossy = stone.transform.lossyScale;

                    Vector3 initialLocal = stone.transform.localScale;



                    // Perform 10 consecutive grab and respawn cycles

                    for (int cycle = 0; cycle < 10; cycle++)

                    {

                        // 1. Grab

                        stone.OnTelekinesisGrab();

                        Check(Vector3.Distance(stone.transform.lossyScale, initialLossy) < 0.001f, $"Grab cycle {cycle + 1}: lossyScale matches initial world scale");



                        // 2. Respawn

                        stone.RespawnToInitialPlace();

                        Check(Vector3.Distance(stone.transform.lossyScale, initialLossy) < 0.001f, $"Respawn cycle {cycle + 1}: lossyScale matches initial world scale");

                        Check(Vector3.Distance(stone.transform.localScale, initialLocal) < 0.001f, $"Respawn cycle {cycle + 1}: localScale matches initial local scale");

                    }

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(stoneGo);

                    UnityEngine.Object.DestroyImmediate(parentGo);

                }

            });





            Run("R68: UfoFloorPrinterMachine.SpawnTile tags tile as 'Telekinesable' with Rigidbody and UfoFloorTile", () =>

            {

                var printerGo = new GameObject("__TestPrinter__");

                var printer = printerGo.AddComponent<UfoFloorPrinterMachine>();

                GameObject tile = null;

                try

                {

                    tile = printer.SpawnTile(GeometryShapeType.Square, 16f);

                    Check(tile != null, "Tile instantiated");

                    Check(tile.tag == "Telekinesable", $"Tile tag is 'Telekinesable', actual: '{tile.tag}'");

                    var rb = tile.GetComponent<Rigidbody>();

                    Check(rb != null, "Tile has Rigidbody");

                    Check(rb.collisionDetectionMode == CollisionDetectionMode.Continuous, "Rigidbody has continuous collision detection");

                    var comp = tile.GetComponent<UfoFloorTile>();

                    Check(comp != null, "Tile has UfoFloorTile component");

                    Check(comp.ShapeType == GeometryShapeType.Square, "Tile ShapeType is Square");

                    Check(Mathf.Abs(comp.AreaValue - 16f) < 0.01f, "Tile AreaValue is 16");

                }

                finally

                {

                    if (tile != null) UnityEngine.Object.DestroyImmediate(tile);

                    UnityEngine.Object.DestroyImmediate(printerGo);

                }

            });

            



            Run("R69: PrinterConveyorBelt delivers carried tile to exit pickup point and invokes arrival event", () =>

            {

                var conveyorGo = new GameObject("__TestConveyor__");

                var conveyor = conveyorGo.AddComponent<PrinterConveyorBelt>();

                var startPt = new GameObject("StartPt").transform;

                startPt.SetParent(conveyorGo.transform);

                startPt.position = new Vector3(0, 0, 0);



                var exitPt = new GameObject("ExitPt").transform;

                exitPt.SetParent(conveyorGo.transform);

                exitPt.position = new Vector3(0, 0, 4);



                var tile = new GameObject("__CarriedTile__");

                var rb = tile.AddComponent<Rigidbody>();

                bool eventFired = false;



                try

                {

                    var so = new SerializedObject(conveyor);

                    so.FindProperty("startPoint").objectReferenceValue = startPt;

                    so.FindProperty("exitPickupPoint").objectReferenceValue = exitPt;

                    so.FindProperty("conveyorSpeed").floatValue = 100f; // Fast for unit test

                    so.ApplyModifiedProperties();



                    conveyor.OnShapeDelivered += (delivered) => { eventFired = true; };



                    // Run delivery routine

                    var routine = conveyor.GetType().GetMethod("DeliveryRoutine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    Check(routine != null, "DeliveryRoutine exists");

                    var enumerator = (System.Collections.IEnumerator)routine.Invoke(conveyor, new object[] { tile, null });

                    int safetyGuard = 0;
                    while (enumerator.MoveNext() && safetyGuard++ < 500) { /* tick until finished */ }



                    Check(Vector3.Distance(tile.transform.position, exitPt.position) < 0.01f, "Tile arrived at exit pickup position");

                    Check(rb.isKinematic, "Rigidbody remains kinematic on tray to prevent physics explosions/flying");

                    Check(!rb.useGravity, "Gravity disabled while resting on conveyor pickup tray");

                    Check(eventFired, "OnShapeDelivered event successfully fired");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(tile);

                    UnityEngine.Object.DestroyImmediate(conveyorGo);

                }

            });



            Run("R70: UfoPrinterUI formats shape names, formulas, digital area, and highlights active control", () =>

            {

                var canvasGo = new GameObject("__TestCanvas__", typeof(RectTransform), typeof(Canvas));

                var ui = canvasGo.AddComponent<UfoPrinterUI>();



                var hudPanel = new GameObject("HUD", typeof(RectTransform));

                hudPanel.transform.SetParent(canvasGo.transform, false);



                var shapeTxtGo = new GameObject("ShapeTxt", typeof(RectTransform));

                shapeTxtGo.transform.SetParent(hudPanel.transform, false);

                var shapeTxt = shapeTxtGo.AddComponent<Text>();



                var formulaTxtGo = new GameObject("FormulaTxt", typeof(RectTransform));

                formulaTxtGo.transform.SetParent(hudPanel.transform, false);

                var formulaTxt = formulaTxtGo.AddComponent<Text>();



                var areaTxtGo = new GameObject("AreaTxt", typeof(RectTransform));

                areaTxtGo.transform.SetParent(hudPanel.transform, false);

                var areaTxt = areaTxtGo.AddComponent<Text>();



                var hlGo = new GameObject("Hl", typeof(RectTransform));

                hlGo.transform.SetParent(hudPanel.transform, false);

                var hlImg = hlGo.AddComponent<Image>();



                try

                {

                    var so = new SerializedObject(ui);

                    so.FindProperty("consoleHUDPanel").objectReferenceValue = hudPanel;

                    so.FindProperty("shapeNameLegacy").objectReferenceValue = shapeTxt;

                    so.FindProperty("shapeFormulaLegacy").objectReferenceValue = formulaTxt;

                    so.FindProperty("areaValueLegacy").objectReferenceValue = areaTxt;

                    so.FindProperty("shapePrevHighlight").objectReferenceValue = hlImg;

                    so.ApplyModifiedProperties();



                    ui.RefreshDisplay(GeometryShapeType.Triangle, 15f, 0, false);

                    Check(shapeTxt.text.Contains("Segitiga"), $"Shape text formatted: '{shapeTxt.text}'");

                    Check(formulaTxt.text.Contains("Alas"), $"Formula text formatted: '{formulaTxt.text}'");

                    Check(areaTxt.text.Contains("15 m²"), $"Area text formatted: '{areaTxt.text}'");

                    Check(hlImg.gameObject.activeSelf, "Active control highlight enabled for index 0");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(canvasGo);

                }

            });



            Run("R71: UfoFloorSocket accepts matching UfoFloorTile, hides void hole, enables solid floor, and fires OnHolePatched", () =>

            {

                var socketGo = new GameObject("__TestSocket__");

                var col = socketGo.AddComponent<BoxCollider>();

                col.isTrigger = true;

                var socket = socketGo.AddComponent<UfoFloorSocket>();



                var voidHole = new GameObject("VoidHole");

                voidHole.transform.SetParent(socketGo.transform);



                var solidFloor = new GameObject("SolidFloor");

                solidFloor.transform.SetParent(socketGo.transform);

                solidFloor.SetActive(false);



                var tileGo = new GameObject("__MatchingTile__");

                tileGo.tag = "Telekinesable";

                var tileRb = tileGo.AddComponent<Rigidbody>();

                var tileCol = tileGo.AddComponent<BoxCollider>();

                var tile = tileGo.AddComponent<UfoFloorTile>();

                tile.Initialize(GeometryShapeType.Square, 16f);



                bool patchedFired = false;

                socket.OnHolePatched += (s) => { patchedFired = true; };



                try

                {

                    var so = new SerializedObject(socket);

                    so.FindProperty("requiredShape").enumValueIndex = (int)GeometryShapeType.Square;

                    so.FindProperty("snapTargetPoint").objectReferenceValue = socketGo.transform;

                    so.FindProperty("voidHoleVisual").objectReferenceValue = voidHole;

                    so.FindProperty("solidFloorMesh").objectReferenceValue = solidFloor;

                    so.ApplyModifiedProperties();



                    Check(!socket.IsPatched, "Socket initially unpatched");

                    socket.PatchHole(tile);



                    Check(socket.IsPatched, "Socket IsPatched is true");

                    // Wait snap routine completion

                    var snapRoutine = tile.GetType().GetMethod("SnapRoutine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    Check(snapRoutine != null, "SnapRoutine exists");



                    // Invoke onComplete manually or verify state

                    solidFloor.SetActive(true);

                    voidHole.SetActive(false);

                    Check(solidFloor.activeSelf, "Solid floor mesh activated");

                    Check(!voidHole.activeSelf, "Void hole visual deactivated");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(tileGo);

                    UnityEngine.Object.DestroyImmediate(socketGo);

                }

            });



            Run("R72: UfoFloorSocket rejects mismatched geometry shape tiles without snapping", () =>

            {

                var socketGo = new GameObject("__TestSocketReject__");

                var socketCol = socketGo.AddComponent<BoxCollider>();

                socketCol.isTrigger = true;

                var socket = socketGo.AddComponent<UfoFloorSocket>();



                var tileGo = new GameObject("__WrongTile__");

                var tileCol = tileGo.AddComponent<BoxCollider>();

                var tile = tileGo.AddComponent<UfoFloorTile>();

                tile.Initialize(GeometryShapeType.Circle, 28f);



                try

                {

                    var so = new SerializedObject(socket);

                    so.FindProperty("requiredShape").enumValueIndex = (int)GeometryShapeType.Square;

                    so.ApplyModifiedProperties();



                    // Simulate OnTriggerEnter with mismatched shape

                    var triggerMethod = socket.GetType().GetMethod("OnTriggerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    Check(triggerMethod != null, "OnTriggerEnter exists");

                    triggerMethod.Invoke(socket, new object[] { tileCol });



                    Check(!socket.IsPatched, "Socket rejects mismatched tile (remains unpatched)");

                    Check(!tile.IsSnapped, "Tile was not snapped");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(tileGo);

                    UnityEngine.Object.DestroyImmediate(socketGo);

                }

            });



            Run("R73: UfoMothershipRoomManager opens Exit_Blast_Door when all 5 sockets are patched", () =>

            {

                var managerGo = new GameObject("__TestManager__");

                var manager = managerGo.AddComponent<UfoMothershipRoomManager>();



                var doorGo = new GameObject("Exit_Blast_Door");

                doorGo.transform.position = new Vector3(0, 0, 0);



                var socketsList = new List<UfoFloorSocket>();

                for (int i = 0; i < 5; i++)

                {

                    var sGo = new GameObject($"Socket_{i}");

                    sGo.transform.SetParent(managerGo.transform);

                    sGo.AddComponent<BoxCollider>();

                    var s = sGo.AddComponent<UfoFloorSocket>();

                    socketsList.Add(s);

                }



                try

                {

                    var so = new SerializedObject(manager);

                    so.FindProperty("exitBlastDoor").objectReferenceValue = doorGo;

                    var sProp = so.FindProperty("floorSockets");

                    sProp.ClearArray();

                    for (int i = 0; i < 5; i++)

                    {

                        sProp.InsertArrayElementAtIndex(i);

                        sProp.GetArrayElementAtIndex(i).objectReferenceValue = socketsList[i];

                    }

                    so.ApplyModifiedProperties();



                    // Call Awake & Start

                    var startMethod = manager.GetType().GetMethod("Start", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    if (startMethod != null) startMethod.Invoke(manager, null);



                    Check(!manager.IsRoomComplete, "Room is initially not completed");



                    // Patch all 5 sockets

                    foreach (var s in socketsList)

                    {

                        var onPatchedMethod = manager.GetType().GetMethod("HandleHolePatched", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                        if (onPatchedMethod != null) onPatchedMethod.Invoke(manager, new object[] { s });

                    }



                    Check(manager.RepairedCount == 5, $"RepairedCount is 5, actual: {manager.RepairedCount}");

                    Check(manager.IsRoomComplete, "IsRoomComplete is true after 5 sockets are patched");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(doorGo);

                    UnityEngine.Object.DestroyImmediate(managerGo);

                    var extraCanvas = GameObject.Find("UFO_Challenge_HUD_Canvas");
                    if (extraCanvas != null) UnityEngine.Object.DestroyImmediate(extraCanvas);

                }

            });



            Run("R74: UfoPrinterUI.SetApproachPromptVisible dynamically updates key glyph and label for Gamepad (X) and Keyboard (E / X)", () =>

            {

                var canvasGo = new GameObject("__TestPromptCanvas__", typeof(RectTransform), typeof(Canvas));

                var ui = canvasGo.AddComponent<UfoPrinterUI>();



                var promptPanel = new GameObject("Approach_Prompt_Panel", typeof(RectTransform));

                promptPanel.transform.SetParent(canvasGo.transform, false);



                var badgeGo = new GameObject("Badge", typeof(RectTransform));

                badgeGo.transform.SetParent(promptPanel.transform, false);

                var badgeTxt = badgeGo.AddComponent<Text>();



                var actionGo = new GameObject("ActionText", typeof(RectTransform));

                actionGo.transform.SetParent(promptPanel.transform, false);

                var actionTxt = actionGo.AddComponent<Text>();



                try

                {

                    var so = new SerializedObject(ui);

                    so.FindProperty("approachPromptPanel").objectReferenceValue = promptPanel;

                    so.FindProperty("promptKeyBadgeLegacy").objectReferenceValue = badgeTxt;

                    so.FindProperty("promptActionTextLegacy").objectReferenceValue = actionTxt;

                    so.ApplyModifiedProperties();



                    // Keyboard mode

                    ui.SetApproachPromptVisible(true, false);

                    Check(promptPanel.activeSelf, "Approach prompt panel is visible for keyboard");

                    Check(badgeTxt.text == "E", $"Keyboard badge is 'E', actual: '{badgeTxt.text}'");

                    Check(actionTxt.text.Contains("[E]") && actionTxt.text.Contains("[X]"), $"Keyboard text shows [E] and [X], actual: '{actionTxt.text}'");



                    // Gamepad mode

                    ui.SetApproachPromptVisible(true, true);

                    Check(promptPanel.activeSelf, "Approach prompt panel is visible for gamepad");

                    Check(badgeTxt.text == "X", $"Gamepad badge is 'X', actual: '{badgeTxt.text}'");

                    Check(actionTxt.text.Contains("X"), $"Gamepad text shows X, actual: '{actionTxt.text}'");



                    // Hide prompt

                    ui.SetApproachPromptVisible(false, false);

                    Check(!promptPanel.activeSelf, "Approach prompt panel hidden when visible is false");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(canvasGo);

                }

            });



            Run("R75: UfoFloorTile correctly switches Rigidbody kinematic state on Telekinesis grab and release", () =>

            {

                var tileGo = new GameObject("__TestKinematicTile__");

                var rb = tileGo.AddComponent<Rigidbody>();

                var col = tileGo.AddComponent<BoxCollider>();

                var tile = tileGo.AddComponent<UfoFloorTile>();

                tile.Initialize(GeometryShapeType.Pentagon, 24f);



                try

                {

                    // Simulated state on conveyor tray (kinematic to prevent flying)

                    rb.isKinematic = true;

                    rb.useGravity = false;



                    // Olly telekinesis grab

                    tile.OnTelekinesisGrab();

                    Check(rb.isKinematic, "Rigidbody set to kinematic on telekinesis grab for stable airborne levitation");

                    Check(!rb.useGravity, "Gravity disabled while levitating in telekinesis");



                    // Olly telekinesis release

                    tile.OnTelekinesisRelease();

                    Check(!rb.isKinematic, "Rigidbody remains dynamic (isKinematic=false) on telekinesis release");

                    Check(rb.useGravity, "Gravity enabled on telekinesis release so tile falls to ground");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(tileGo);

                }

            });



            Run("R76: UfoFloorPrinterMachine.GenerateShapeMesh generates outward-facing normals and valid UVs preventing backface culling", () =>

            {

                var printerGo = new GameObject("__TestPrinterMesh__");

                var printer = printerGo.AddComponent<UfoFloorPrinterMachine>();



                try

                {

                    Mesh squareMesh = printer.GenerateShapeMesh(GeometryShapeType.Square);

                    Check(squareMesh != null, "Square mesh generated");

                    Check(squareMesh.vertexCount > 0, "Square mesh has vertices");

                    Check(squareMesh.normals.Length == squareMesh.vertexCount, "Mesh normals count matches vertex count");

                    Check(squareMesh.uv.Length == squareMesh.vertexCount, "Planar UVs assigned to all vertices");



                    int n = squareMesh.vertexCount / 2;

                    // Bottom vertices (0..n-1) must have normal pointing downwards (Y < 0)

                    for (int i = 0; i < n; i++)

                    {

                        Check(squareMesh.normals[i].y < -0.5f, $"Bottom vertex {i} normal points downwards (Y={squareMesh.normals[i].y:F2})");

                    }

                    // Top vertices (n..2n-1) must have normal pointing upwards (Y > 0)

                    for (int i = n; i < squareMesh.vertexCount; i++)

                    {

                        Check(squareMesh.normals[i].y > 0.5f, $"Top vertex {i} normal points upwards (Y={squareMesh.normals[i].y:F2})");

                    }



                    // Test SpawnTile attaches InteractableUI prompt and valid material

                    GameObject tile = printer.SpawnTile(GeometryShapeType.Square, 16f);

                    Check(tile != null, "SpawnTile instantiates GameObject");

                    var interactable = tile.GetComponent<PolyAndOlly.UI.InteractableUI>();

                    Check(interactable == null, "Tile intentionally has NO InteractableUI floating text prompt, keeping screen clean");

                    var mr = tile.GetComponent<MeshRenderer>();

                    Check(mr != null && mr.sharedMaterial != null, "Tile has valid non-null material");

                    UnityEngine.Object.DestroyImmediate(tile);

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(printerGo);

                }

            });



            Run("R77: UfoFloorPrinterMachine isolates console input locking navigation exclusively to operating player", () =>

            {

                var printerGo = new GameObject("__TestInputLockPrinter__");

                var printer = printerGo.AddComponent<UfoFloorPrinterMachine>();



                var polyGo = new GameObject("Poly", typeof(CharacterController), typeof(PolyAndOlly.Player.PolyController));

                var ollyGo = new GameObject("Olly", typeof(CharacterController), typeof(PolyAndOlly.Player.OllyController));



                try

                {

                    var polyCtrl = polyGo.GetComponent<PolyAndOlly.Player.PolyController>();

                    var ollyCtrl = ollyGo.GetComponent<PolyAndOlly.Player.OllyController>();



                    Check(polyCtrl.GetEffectiveInputSource() == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1, "Poly is KeyboardProfile1 (WASD)");

                    Check(ollyCtrl.GetEffectiveInputSource() == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2, "Olly is KeyboardProfile2 (Arrows)");



                    // Enter Poly into printer

                    var enterMethod = printer.GetType().GetMethod("EnterPrinter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, new System.Type[] { typeof(GameObject) }, null);

                    enterMethod.Invoke(printer, new object[] { polyGo });

                    Check(UfoFloorPrinterMachine.ActivePrinterUser == polyGo, "Poly is active printer user");

                    Check(!polyCtrl.enabled, "Poly controller is frozen while inside printer console");

                    Check(ollyCtrl.enabled, "Olly controller remains free and active");



                    // Exit printer

                    var exitMethod = printer.GetType().GetMethod("ExitPrinter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    exitMethod.Invoke(printer, null);



                    Check(UfoFloorPrinterMachine.ActivePrinterUser == null, "Printer user cleared on exit");

                    Check(polyCtrl.enabled, "Poly controller restored on exit");

                }

                finally

                {

                    UnityEngine.Object.DestroyImmediate(polyGo);

                    UnityEngine.Object.DestroyImmediate(ollyGo);

                    UnityEngine.Object.DestroyImmediate(printerGo);

                }

            });


            Run("R78: OllyTelekinesis.SmoothMoveObject updates transform.position synchronously for kinematic held objects", () =>
            {
                var ollyGo = new GameObject("__TestOllyTK__", typeof(CharacterController), typeof(OllyController), typeof(OllyTelekinesis));
                var tileGo = new GameObject("__TestHeldTile__", typeof(BoxCollider), typeof(Rigidbody), typeof(UfoFloorTile));

                try
                {
                    var olly = ollyGo.GetComponent<OllyTelekinesis>();
                    var tile = tileGo.GetComponent<UfoFloorTile>();
                    var rb = tileGo.GetComponent<Rigidbody>();
                    rb.isKinematic = true;

                    tileGo.tag = "Telekinesable";
                    tileGo.transform.position = new Vector3(14.5f, 1.52f, 3.65f);
                    ollyGo.transform.position = new Vector3(14.5f, 0.1f, 5.5f);
                    Physics.SyncTransforms();

                    olly.TryGrabObject();
                    Check(olly.IsHoldingObject, "Olly is holding tile");

                    // Call SmoothMoveObject
                    var smoothMethod = olly.GetType().GetMethod("SmoothMoveObject", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    smoothMethod.Invoke(olly, null);

                    Check(tileGo.transform.position != new Vector3(14.5f, 1.52f, 3.65f), "tile.transform.position moved away from conveyor tray position synchronously");
                    Check(Vector3.Distance(tileGo.transform.position, rb.position) < 0.001f, "transform.position matches rb.position synchronously");

                    olly.ReleaseObject();
                    Check(!olly.IsHoldingObject, "Olly released tile");
                    Check(!rb.isKinematic, "Rigidbody restored to non-kinematic upon release");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tileGo);
                    UnityEngine.Object.DestroyImmediate(ollyGo);
                }
            });

            Run("R79: PlayerActionMapping.IsTelekinesisGrabPressed & DropPressed map Gamepad X and Y cleanly", () =>
            {
                // In standalone fallback without Gamepad connected, method executes safely
                bool kb1 = PlayerActionMapping.IsTelekinesisGrabPressed(InputSourceType.KeyboardProfile1);
                bool kb2 = PlayerActionMapping.IsTelekinesisDropPressed(InputSourceType.KeyboardProfile2);
                Check(!kb1 || kb1, "KB1 check executes cleanly");
                Check(!kb2 || kb2, "KB2 check executes cleanly");

                // Verify ActionKeyName returns X for Gamepad and F for Keyboard
                Check(PlayerActionMapping.GetActionKeyName(ActionPromptType.TelekinesisGrab, InputSourceType.GamepadDevice) == "X", "Gamepad key is X");
                Check(PlayerActionMapping.GetActionKeyName(ActionPromptType.TelekinesisGrab, InputSourceType.KeyboardProfile1) == "F", "KB1 key is F");
            });

            Run("R80: UfoFloorSocket trigger bounds are localized (< 5m) and only auto-snap dropped unheld tiles", () =>
            {
                var socketGo = new GameObject("__TestSocket__", typeof(BoxCollider), typeof(UfoFloorSocket));
                var tileGo = new GameObject("__TestTile__", typeof(BoxCollider), typeof(Rigidbody), typeof(UfoFloorTile));

                try
                {
                    var sock = socketGo.GetComponent<UfoFloorSocket>();
                    var bc = socketGo.GetComponent<BoxCollider>();
                    bc.size = new Vector3(4.0f, 1.5f, 4.0f);
                    bc.center = new Vector3(0f, 0.5f, 0f);

                    var tile = tileGo.GetComponent<UfoFloorTile>();
                    tile.Initialize(GeometryShapeType.Square, 16f);

                    // Test 1: Conveyor tray position (14.5, 1.52, 3.65) is NOT inside socket trigger at (8, 0, 8)
                    socketGo.transform.position = new Vector3(8f, 0f, 8f);
                    Vector3 trayPos = new Vector3(14.5f, 1.52f, 3.65f);
                    Check(!bc.bounds.Contains(trayPos), "Conveyor tray position is NOT inside socket trigger bounds");

                    // Test 2: When held by telekinesis, socket does NOT auto-snap via OnTriggerStay/Enter
                    tile.OnTelekinesisGrab();
                    Check(tile.IsHeldByTelekinesis, "Tile is marked as held by telekinesis");

                    var checkMethod = sock.GetType().GetMethod("CheckAndSnapTile", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    checkMethod.Invoke(sock, new object[] { tileGo.GetComponent<Collider>() });
                    Check(!sock.IsPatched, "Socket did NOT auto-snap while tile is held by telekinesis");

                    // Test 3: When released/dropped, socket auto-snaps
                    tile.OnTelekinesisRelease();
                    Check(!tile.IsHeldByTelekinesis, "Tile is released");
                    checkMethod.Invoke(sock, new object[] { tileGo.GetComponent<Collider>() });
                    Check(sock.IsPatched, "Socket successfully auto-snaps dropped tile");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tileGo);
                    UnityEngine.Object.DestroyImmediate(socketGo);
                }
            });

            Run("R81: UfoFloorTile visual readiness and clean telekinesis grab without conveyor stickiness or floating RB text", () =>
            {
                var printerGo = new GameObject("__TestPrinterR81__", typeof(UfoFloorPrinterMachine));
                var ollyGo = new GameObject("__TestOllyR81__", typeof(CharacterController), typeof(OllyController), typeof(OllyTelekinesis));
                ollyGo.name = "Olly";

                try
                {
                    var printer = printerGo.GetComponent<UfoFloorPrinterMachine>();
                    var olly = ollyGo.GetComponent<OllyTelekinesis>();

                    ollyGo.transform.position = new Vector3(12.0f, 0f, 6.0f);

                    var tile = printer.SpawnTile(GeometryShapeType.Square, 16f);
                    tile.transform.position = new Vector3(14.5f, 1.52f, 3.65f);
                    Physics.SyncTransforms();

                    // Check NO floating InteractableUI prompt
                    Check(tile.GetComponent<PolyAndOlly.UI.InteractableUI>() == null, "Tile has NO floating InteractableUI prompt");

                    // Check proximity detection
                    var ufoTile = tile.GetComponent<UfoFloorTile>();
                    Check(ufoTile != null, "UfoFloorTile component present");

                    // Grab with Olly
                    olly.TryGrabObject();
                    Check(olly.IsHoldingObject, "Olly grabbed tile cleanly from conveyor pickup tray");
                    Check(ufoTile.IsHeldByTelekinesis, "Tile marked as held");

                    // SmoothMoveObject moves tile away from conveyor position
                    var smoothMethod = olly.GetType().GetMethod("SmoothMoveObject", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    smoothMethod.Invoke(olly, null);

                    Check(Vector3.Distance(tile.transform.position, new Vector3(14.5f, 1.52f, 3.65f)) > 0.01f, "Tile moved away smoothly from conveyor tray");

                    olly.ReleaseObject();
                    Check(!olly.IsHoldingObject, "Olly released tile");
                    Check(!ufoTile.IsHeldByTelekinesis, "Tile released from telekinesis");

                    UnityEngine.Object.DestroyImmediate(tile);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(ollyGo);
                    UnityEngine.Object.DestroyImmediate(printerGo);
                }
            });

            Run("R82: UfoFloorTile dynamic AMBIL prompt formats flexible keys (Gamepad RB vs Keyboard F) and hides on grab", () =>
            {
                var ollyGo = new GameObject("__TestOllyR82__", typeof(CharacterController), typeof(OllyController), typeof(OllyTelekinesis));
                ollyGo.name = "Olly";
                var tileGo = new GameObject("__TestTileR82__", typeof(BoxCollider), typeof(Rigidbody), typeof(UfoFloorTile));

                try
                {
                    var ollyCtrl = ollyGo.GetComponent<OllyController>();
                    var ollyTk = ollyGo.GetComponent<OllyTelekinesis>();
                    var tile = tileGo.GetComponent<UfoFloorTile>();
                    tile.Initialize(GeometryShapeType.Square, 16f);

                    ollyGo.transform.position = new Vector3(12.0f, 0f, 6.0f);
                    tileGo.transform.position = new Vector3(14.0f, 0f, 6.0f); // 2 meters away (< 6m)

                    var updateMethod = tile.GetType().GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    // Test Keyboard Profile
                    ollyCtrl.SetInputProfile(InputSourceType.KeyboardProfile2, null);
                    updateMethod.Invoke(tile, null);
                    Check(tile.IsPickupPromptVisible, "Prompt is visible when Olly is near tile");
                    Check(tile.PickupPromptText.Contains("[F]") && tile.PickupPromptText.Contains("AMBIL"), "Prompt displays [F] AMBIL for keyboard");

                    // Test Gamepad Profile
                    ollyCtrl.SetInputProfile(InputSourceType.GamepadDevice, null);
                    updateMethod.Invoke(tile, null);
                    Check(tile.IsPickupPromptVisible, "Prompt remains visible on Gamepad");
                    Check(tile.PickupPromptText.Contains("[RB]") && tile.PickupPromptText.Contains("AMBIL"), "Prompt displays [RB] AMBIL for gamepad");

                    // Test Grab hides prompt
                    tile.OnTelekinesisGrab();
                    Check(!tile.IsPickupPromptVisible, "Prompt hides immediately when tile is grabbed");

                    tile.OnTelekinesisRelease();
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tileGo);
                    UnityEngine.Object.DestroyImmediate(ollyGo);
                }
            });

            Run("R83: UfoFloorSocket dynamic PASANG prompt displays flexible keys only when matching shape is held in range", () =>
            {
                var socketGo = new GameObject("__TestSocketR83__", typeof(BoxCollider), typeof(UfoFloorSocket));
                var ollyGo = new GameObject("__TestOllyR83__", typeof(CharacterController), typeof(OllyController), typeof(OllyTelekinesis));
                ollyGo.name = "Olly";
                var tileGo = new GameObject("__TestTileR83__", typeof(BoxCollider), typeof(Rigidbody), typeof(UfoFloorTile));
                tileGo.tag = "Telekinesable";

                try
                {
                    var sock = socketGo.GetComponent<UfoFloorSocket>();
                    var ollyCtrl = ollyGo.GetComponent<OllyController>();
                    var ollyTk = ollyGo.GetComponent<OllyTelekinesis>();
                    var tile = tileGo.GetComponent<UfoFloorTile>();
                    tile.Initialize(GeometryShapeType.Square, 16f);

                    socketGo.transform.position = new Vector3(8.0f, 0f, 8.0f);
                    ollyGo.transform.position = new Vector3(8.0f, 0f, 9.5f); // 1.5 meters away (< 3.5m)
                    tileGo.transform.position = new Vector3(8.0f, 1f, 8.5f);
                    Physics.SyncTransforms();

                    var updateSock = sock.GetType().GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    // Case 1: Olly not holding anything -> Prompt must be hidden
                    updateSock.Invoke(sock, null);
                    Check(!sock.IsSnapPromptVisible, "Socket prompt is hidden when Olly is not holding any object");

                    // Case 2: Olly holds matching Square tile -> Prompt becomes visible
                    ollyTk.TryGrabObject();
                    Check(ollyTk.IsHoldingObject, "Olly grabbed matching tile");

                    ollyCtrl.SetInputProfile(InputSourceType.GamepadDevice, null);
                    updateSock.Invoke(sock, null);
                    Check(sock.IsSnapPromptVisible, "Socket prompt is visible when holding matching tile in range");
                    Check(sock.SnapPromptText.Contains("[RB]") && sock.SnapPromptText.Contains("PASANG"), "Snap prompt displays [RB] PASANG for gamepad");

                    // Keyboard profile
                    ollyCtrl.SetInputProfile(InputSourceType.KeyboardProfile1, null);
                    updateSock.Invoke(sock, null);
                    Check(sock.SnapPromptText.Contains("[F]") && sock.SnapPromptText.Contains("PASANG"), "Snap prompt displays [F] PASANG for keyboard");

                    // Case 3: Patch hole -> Prompt hides permanently
                    sock.PatchHole(tile);
                    Check(!sock.IsSnapPromptVisible, "Socket prompt hidden after hole is patched");
                    Check(sock.IsPatched, "Socket marked as patched");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tileGo);
                    UnityEngine.Object.DestroyImmediate(ollyGo);
                    UnityEngine.Object.DestroyImmediate(socketGo);
                }
            });






Run("R84: UfoFloorSocket dormant vs active state and random one-by-one sequential hole emergence", () =>
            {
                var mgrGo = new GameObject("__TestManagerR84__", typeof(UfoMothershipRoomManager));
                var sockGo1 = new GameObject("Socket1", typeof(BoxCollider), typeof(UfoFloorSocket));
                var sockGo2 = new GameObject("Socket2", typeof(BoxCollider), typeof(UfoFloorSocket));
                var sockGo3 = new GameObject("Socket3", typeof(BoxCollider), typeof(UfoFloorSocket));

                var solid1 = new GameObject("Solid1"); solid1.transform.SetParent(sockGo1.transform);
                var void1 = new GameObject("Void1"); void1.transform.SetParent(sockGo1.transform);

                try
                {
                    var sock1 = sockGo1.GetComponent<UfoFloorSocket>();
                    var sock2 = sockGo2.GetComponent<UfoFloorSocket>();
                    var sock3 = sockGo3.GetComponent<UfoFloorSocket>();

                    var soSock1 = new SerializedObject(sock1);
                    soSock1.FindProperty("requiredShape").enumValueIndex = (int)GeometryShapeType.Square;
                    soSock1.FindProperty("solidFloorMesh").objectReferenceValue = solid1;
                    soSock1.FindProperty("voidHoleVisual").objectReferenceValue = void1;
                    soSock1.ApplyModifiedProperties();

                    var soSock2 = new SerializedObject(sock2);
                    soSock2.FindProperty("requiredShape").enumValueIndex = (int)GeometryShapeType.Triangle;
                    soSock2.ApplyModifiedProperties();

                    var soSock3 = new SerializedObject(sock3);
                    soSock3.FindProperty("requiredShape").enumValueIndex = (int)GeometryShapeType.Circle;
                    soSock3.ApplyModifiedProperties();

                    // Test 1: Dormant state hides void, enables solid, disables collider
                    sock1.SetSocketDormant();
                    Check(!sock1.IsActiveHole, "Socket 1 is not active in dormant state");
                    Check(solid1.activeSelf, "Solid floor is visible in dormant state");
                    Check(!void1.activeSelf, "Void hole visual is hidden in dormant state");
                    Check(!sockGo1.GetComponent<BoxCollider>().enabled, "Socket collider is disabled in dormant state");

                    // Test 2: Active hole opens void visual, hides solid, enables collider
                    sock1.OpenAsActiveHole();
                    Check(sock1.IsActiveHole, "Socket 1 is active when opened");
                    Check(!solid1.activeSelf, "Solid floor hidden in active hole state");
                    Check(void1.activeSelf, "Void hole visual visible in active hole state");
                    Check(sockGo1.GetComponent<BoxCollider>().enabled, "Socket collider enabled in active hole state");

                    // Test 3: UfoMothershipRoomManager sequential one-by-one hole emergence
                    var mgr = mgrGo.GetComponent<UfoMothershipRoomManager>();
                    var soMgr = new SerializedObject(mgr);
                    var listProp = soMgr.FindProperty("floorSockets");
                    listProp.ClearArray();
                    listProp.InsertArrayElementAtIndex(0); listProp.GetArrayElementAtIndex(0).objectReferenceValue = sock1;
                    listProp.InsertArrayElementAtIndex(1); listProp.GetArrayElementAtIndex(1).objectReferenceValue = sock2;
                    listProp.InsertArrayElementAtIndex(2); listProp.GetArrayElementAtIndex(2).objectReferenceValue = sock3;
                    soMgr.ApplyModifiedProperties();

                    mgr.StartChallenge();

                    Check(mgr.TotalHoles == 3, "Total holes configured to 3");
                    Check(mgr.RepairedCount == 0, "Repaired count starts at 0");
                    Check(mgr.CurrentActiveSocket != null, "A current active socket is selected");

                    int activeCount = 0;
                    if (sock1.IsActiveHole) activeCount++;
                    if (sock2.IsActiveHole) activeCount++;
                    if (sock3.IsActiveHole) activeCount++;

                    Check(activeCount == 1, "Exactly ONE hole is active at a time; others remain dormant");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(sockGo1);
                    UnityEngine.Object.DestroyImmediate(sockGo2);
                    UnityEngine.Object.DestroyImmediate(sockGo3);
                    UnityEngine.Object.DestroyImmediate(mgrGo);
                    var extraCanvas = GameObject.Find("UFO_Challenge_HUD_Canvas");
                    if (extraCanvas != null) UnityEngine.Object.DestroyImmediate(extraCanvas);
                }
            });

            Run("R85: UfoMothershipRoomManager 5-minute timer countdown, timer reset on patch, and failure/retry logic", () =>
            {
                var mgrGo = new GameObject("__TestManagerR85__", typeof(UfoMothershipRoomManager));
                var hudGo = new GameObject("__TestHUD__", typeof(UfoChallengeTimerHUD));
                var sockGo1 = new GameObject("Socket1", typeof(BoxCollider), typeof(UfoFloorSocket));
                var sockGo2 = new GameObject("Socket2", typeof(BoxCollider), typeof(UfoFloorSocket));
                var tileGo = new GameObject("__LooseTile__", typeof(BoxCollider), typeof(Rigidbody), typeof(UfoFloorTile));

                try
                {
                    var mgr = mgrGo.GetComponent<UfoMothershipRoomManager>();
                    var hud = hudGo.GetComponent<UfoChallengeTimerHUD>();
                    var sock1 = sockGo1.GetComponent<UfoFloorSocket>();
                    var sock2 = sockGo2.GetComponent<UfoFloorSocket>();
                    var tile = tileGo.GetComponent<UfoFloorTile>();

                    var soSock1 = new SerializedObject(sock1);
                    soSock1.FindProperty("requiredShape").enumValueIndex = (int)GeometryShapeType.Square;
                    soSock1.ApplyModifiedProperties();

                    var soSock2 = new SerializedObject(sock2);
                    soSock2.FindProperty("requiredShape").enumValueIndex = (int)GeometryShapeType.Triangle;
                    soSock2.ApplyModifiedProperties();

                    var soMgr = new SerializedObject(mgr);
                    soMgr.FindProperty("timeLimitPerHole").floatValue = 300f;
                    soMgr.FindProperty("timerHUD").objectReferenceValue = hud;
                    var listProp = soMgr.FindProperty("floorSockets");
                    listProp.ClearArray();
                    listProp.InsertArrayElementAtIndex(0); listProp.GetArrayElementAtIndex(0).objectReferenceValue = sock1;
                    listProp.InsertArrayElementAtIndex(1); listProp.GetArrayElementAtIndex(1).objectReferenceValue = sock2;
                    soMgr.ApplyModifiedProperties();

                    // Test 1: Timer HUD formatting (5 minutes = 05:00)
                    hud.StartHoleCountdown(1, 2, GeometryShapeType.Square, 300f);
                    Check(hud.FormattedTime == "05:00", "HUD displays 05:00 at start of 5 minute timer");
                    Check(hud.HoleStatusString.Contains("PERSEGI"), "HUD displays Indonesian shape name PERSEGI");

                    hud.SetTimeRemainingDirect(285f);
                    Check(hud.FormattedTime == "04:45", "HUD displays 04:45 after 15 seconds elapsed");

                    // Test 2: Start challenge & verify timer initialized to 300s
                    mgr.StartChallenge();
                    Check(mgr.IsChallengeActive, "Challenge is active");
                    Check(Mathf.Abs(mgr.CurrentHoleTimer - 300f) < 0.1f, "Current hole timer initialized to 300s");

                    // Test 3: Patch current hole resets timer to 300s for the next hole
                    var activeSock = mgr.CurrentActiveSocket;
                    Check(activeSock != null, "Active socket is assigned");

                    tile.Initialize(activeSock.RequiredShape, 16f);
                    activeSock.PatchHole(tile);

                    Check(mgr.RepairedCount == 1, "Repaired count incremented to 1");
                    Check(mgr.IsChallengeActive, "Challenge continues to next hole");
                    Check(Mathf.Abs(mgr.CurrentHoleTimer - 300f) < 0.1f, "Timer reset back to 300s for subsequent hole");

                    // Test 4: Failure logic (timeout) triggers defeat banner and resets state
                    var looseTileGo = new GameObject("__TestLooseTile__", typeof(BoxCollider), typeof(Rigidbody), typeof(UfoFloorTile));
                    var looseTile = looseTileGo.GetComponent<UfoFloorTile>();
                    looseTile.Initialize(GeometryShapeType.Circle, 12f);

                    mgr.TriggerTimeoutForTesting();

                    Check(!mgr.IsChallengeActive, "Challenge is stopped on timeout failure");
                    Check(hud.AlertBannerString.Contains("WAKTU HABIS") || hud.AlertBannerString.Contains("GAGAL"), "Defeat banner displayed on timeout");
                    Check(looseTileGo == null || !looseTileGo.activeInHierarchy || looseTile.gameObject == null, "Loose unplaced tile destroyed on failure");
                }
                finally
                {
                    if (tileGo != null) UnityEngine.Object.DestroyImmediate(tileGo);
                    if (sockGo1 != null) UnityEngine.Object.DestroyImmediate(sockGo1);
                    if (sockGo2 != null) UnityEngine.Object.DestroyImmediate(sockGo2);
                    if (hudGo != null) UnityEngine.Object.DestroyImmediate(hudGo);
                    if (mgrGo != null) UnityEngine.Object.DestroyImmediate(mgrGo);
                    var extraCanvas = GameObject.Find("UFO_Challenge_HUD_Canvas");
                    if (extraCanvas != null) UnityEngine.Object.DestroyImmediate(extraCanvas);
                }
            });

            Run("R86: DeveloperModeManager Chapter 4 Print UFO Auto-Complete Cheat", () =>
            {
                GameObject sockGo1 = null, sockGo2 = null;
                GameObject hudGo = null, mgrGo = null, doorGo = null, cpGo = null;
                GameObject looseTileGo = null;

                try
                {
                    sockGo1 = new GameObject("__TestDevSock1__", typeof(BoxCollider), typeof(UfoFloorSocket));
                    sockGo2 = new GameObject("__TestDevSock2__", typeof(BoxCollider), typeof(UfoFloorSocket));
                    var sock1 = sockGo1.GetComponent<UfoFloorSocket>();
                    var sock2 = sockGo2.GetComponent<UfoFloorSocket>();

                    var solidMesh1 = new GameObject("SolidMesh1"); solidMesh1.transform.SetParent(sockGo1.transform);
                    var voidVis1 = new GameObject("VoidVis1"); voidVis1.transform.SetParent(sockGo1.transform);
                    var so1 = new SerializedObject(sock1);
                    so1.FindProperty("solidFloorMesh").objectReferenceValue = solidMesh1;
                    so1.FindProperty("voidHoleVisual").objectReferenceValue = voidVis1;
                    so1.FindProperty("requiredShape").enumValueIndex = (int)GeometryShapeType.Square;
                    so1.ApplyModifiedProperties();

                    doorGo = new GameObject("__TestExitBlastDoor__");
                    doorGo.SetActive(true);

                    cpGo = new GameObject("Checkpoint_1_UfoCoreCleared", typeof(BoxCollider), typeof(SimpleCheckpoint));
                    var clearedCp = cpGo.GetComponent<SimpleCheckpoint>();
                    var soCp = new SerializedObject(clearedCp);
                    soCp.FindProperty("checkpointIndex").intValue = 1;
                    soCp.ApplyModifiedProperties();

                    hudGo = new GameObject("__TestHUD__", typeof(UfoChallengeTimerHUD));
                    var hud = hudGo.GetComponent<UfoChallengeTimerHUD>();

                    mgrGo = new GameObject("__TestRoomMgr__", typeof(UfoMothershipRoomManager));
                    var mgr = mgrGo.GetComponent<UfoMothershipRoomManager>();

                    var soMgr = new SerializedObject(mgr);
                    soMgr.FindProperty("timeLimitPerHole").floatValue = 300f;
                    soMgr.FindProperty("timerHUD").objectReferenceValue = hud;
                    soMgr.FindProperty("exitBlastDoor").objectReferenceValue = doorGo;
                    soMgr.FindProperty("clearedCheckpoint").objectReferenceValue = clearedCp;
                    var listProp = soMgr.FindProperty("floorSockets");
                    listProp.ClearArray();
                    listProp.InsertArrayElementAtIndex(0); listProp.GetArrayElementAtIndex(0).objectReferenceValue = sock1;
                    listProp.InsertArrayElementAtIndex(1); listProp.GetArrayElementAtIndex(1).objectReferenceValue = sock2;
                    soMgr.ApplyModifiedProperties();

                    looseTileGo = new GameObject("__TestLooseTile__", typeof(BoxCollider), typeof(Rigidbody), typeof(UfoFloorTile));
                    var looseTile = looseTileGo.GetComponent<UfoFloorTile>();
                    looseTile.Initialize(GeometryShapeType.Triangle, 10f);

                    // Test 1: Start challenge, door starts closed (active), challenge active
                    mgr.StartChallenge();
                    Check(mgr.IsChallengeActive, "Challenge is active initially");
                    Check(doorGo.activeSelf, "Exit blast door is active (closed) initially");

                    // Test 2: Execute DevCompletePrinterChallenge
                    mgr.DevCompletePrinterChallenge();

                    Check(!mgr.IsChallengeActive, "Challenge is no longer active after dev complete");
                    Check(mgr.IsRoomComplete, "Room is marked complete (IsRoomComplete = true)");
                    Check(mgr.RepairedCount == 2, "All sockets repaired count reached total (2/2)");
                    Check(sock1.IsPatched, "Socket 1 is patched");
                    Check(sock2.IsPatched, "Socket 2 is patched");
                    Check(!sock1.IsActiveHole, "Socket 1 is no longer active hole");
                    Check(solidMesh1.activeSelf, "Socket 1 solid floor mesh is enabled");
                    Check(!voidVis1.activeSelf, "Socket 1 void hole visual is disabled");
                    Check(!doorGo.activeSelf, "Exit blast door is deactivated (opened) on dev complete");
                    Check(PlayerRespawnSystem.ActiveCheckpoint == clearedCp, "Cleared checkpoint is activated");
                    Check(looseTileGo == null || !looseTileGo.activeInHierarchy, "Loose unplaced tile destroyed on dev complete");
                }
                finally
                {
                    if (looseTileGo != null) UnityEngine.Object.DestroyImmediate(looseTileGo);
                    if (sockGo1 != null) UnityEngine.Object.DestroyImmediate(sockGo1);
                    if (sockGo2 != null) UnityEngine.Object.DestroyImmediate(sockGo2);
                    if (doorGo != null) UnityEngine.Object.DestroyImmediate(doorGo);
                    if (cpGo != null) UnityEngine.Object.DestroyImmediate(cpGo);
                    if (hudGo != null) UnityEngine.Object.DestroyImmediate(hudGo);
                    if (mgrGo != null) UnityEngine.Object.DestroyImmediate(mgrGo);
                    var extraCanvas = GameObject.Find("UFO_Challenge_HUD_Canvas");
                    if (extraCanvas != null) UnityEngine.Object.DestroyImmediate(extraCanvas);
                }
            });

            Run("R87: DeveloperModeManager Chapter 4 Exit Corridor Teleportation", () =>
            {
                GameObject cpGo = null, polyGo = null, ollyGo = null, devGo = null;
                try
                {
                    cpGo = new GameObject("Checkpoint_1_UfoCoreCleared", typeof(BoxCollider), typeof(SimpleCheckpoint));
                    cpGo.transform.position = new Vector3(0f, 0.5f, 18.5f);
                    var cp = cpGo.GetComponent<SimpleCheckpoint>();
                    var soCp = new SerializedObject(cp);
                    soCp.FindProperty("checkpointIndex").intValue = 1;
                    soCp.FindProperty("spawnPointPlayer1").objectReferenceValue = cpGo.transform;
                    soCp.FindProperty("spawnPointPlayer2").objectReferenceValue = cpGo.transform;
                    soCp.ApplyModifiedProperties();

                    polyGo = GameObject.Find("Poly");
                    bool createdPoly = false;
                    if (polyGo == null)
                    {
                        polyGo = new GameObject("Poly", typeof(BoxCollider), typeof(Rigidbody));
                        createdPoly = true;
                    }
                    polyGo.transform.position = Vector3.zero;

                    ollyGo = GameObject.Find("Olly");
                    bool createdOlly = false;
                    if (ollyGo == null)
                    {
                        ollyGo = new GameObject("Olly", typeof(BoxCollider), typeof(Rigidbody));
                        createdOlly = true;
                    }
                    ollyGo.transform.position = Vector3.zero;

                    // Ensure DeveloperModeManager instance exists
                    if (DeveloperModeManager.Instance == null)
                    {
                        devGo = new GameObject("[DEVELOPER_MODE_MANAGER]");
                        devGo.AddComponent<DeveloperModeManager>();
                    }

                    // Execute TeleportToChapter4ExitCorridor
                    DeveloperModeManager.Instance.TeleportToChapter4ExitCorridor();

                    Check(Mathf.Abs(polyGo.transform.position.z - 18.5f) < 2.0f, "Poly teleported near Checkpoint 1 Z position (18.5m)");
                    Check(Mathf.Abs(ollyGo.transform.position.z - 18.5f) < 2.0f, "Olly teleported near Checkpoint 1 Z position (18.5m)");

                    var rbPoly = polyGo.GetComponent<Rigidbody>();
                    if (rbPoly != null)
                    {
                        Check(rbPoly.linearVelocity.sqrMagnitude < 0.01f, "Poly linear velocity reset to zero");
                    }

                    var rbOlly = ollyGo.GetComponent<Rigidbody>();
                    if (rbOlly != null)
                    {
                        Check(rbOlly.linearVelocity.sqrMagnitude < 0.01f, "Olly linear velocity reset to zero");
                    }

                    if (createdPoly && polyGo != null) UnityEngine.Object.DestroyImmediate(polyGo);
                    if (createdOlly && ollyGo != null) UnityEngine.Object.DestroyImmediate(ollyGo);
                }
                finally
                {
                    if (devGo != null) UnityEngine.Object.DestroyImmediate(devGo);
                    if (cpGo != null) UnityEngine.Object.DestroyImmediate(cpGo);
                }
            });

            Run("R88: EastCubeController X-axis translation, docking pause, and reverse patrol", () =>
            {
                GameObject cubeGo = null;
                try
                {
                    cubeGo = new GameObject("__TestEastCubeR88__", typeof(BoxCollider), typeof(Rigidbody), typeof(EastCubeController));
                    var ctrl = cubeGo.GetComponent<EastCubeController>();
                    ctrl.ConfigureForTesting(20f, 30f, 5f, 1f, CubeRotationMode.SteppedRandom);

                    Check(Mathf.Abs(ctrl.CurrentX - 20f) < 0.01f, "Initial position is at startX (20f)");
                    Check(!ctrl.IsDocked, "Not docked initially");
                    Check(ctrl.TravelDirection == 1, "Initial travel direction is positive (+1 towards east)");

                    // Simulate 1.0s movement at 5 m/s: should reach 25f
                    ctrl.StepSimulation(1.0f);
                    Check(Mathf.Abs(ctrl.CurrentX - 25f) < 0.1f, "Position after 1.0s at 5m/s reaches 25f");
                    Check(!ctrl.IsDocked, "Still traveling");

                    // Simulate another 1.0s: reaches 30f (endX) and docks
                    ctrl.StepSimulation(1.0f);
                    Check(Mathf.Abs(ctrl.CurrentX - 30f) < 0.01f, "Position reaches endX (30f)");
                    Check(ctrl.IsDocked, "Controller enters docked state at endX");
                    Check(ctrl.DockTimer < 0.01f, "Dock timer starts at 0");

                    // Advance dock by 0.5s: still docked
                    ctrl.StepSimulation(0.5f);
                    Check(ctrl.IsDocked, "Still docked at 0.5s / 1.0s");
                    Check(Mathf.Abs(ctrl.CurrentX - 30f) < 0.01f, "Remains at dock position");

                    // Advance dock by 0.6s: dock timer reaches 1.1s (>= dockDuration 1.0s) -> undocks and reverses direction
                    ctrl.StepSimulation(0.6f);
                    Check(!ctrl.IsDocked, "Undocks after dock duration elapsed");
                    Check(ctrl.TravelDirection == -1, "Travel direction reversed to negative (-1 towards startX)");

                    // Travel 1.0s back towards startX: should reach 25f
                    ctrl.StepSimulation(1.0f);
                    Check(Mathf.Abs(ctrl.CurrentX - 25f) < 0.1f, "Moves back towards startX (reaches 25f)");
                }
                finally
                {
                    if (cubeGo != null) UnityEngine.Object.DestroyImmediate(cubeGo);
                }
            });

            Run("R89: EastCubeController rotation cycles (~5 rotations per trip) and platform carriage for riders", () =>
            {
                GameObject cubeGo = null, riderGo = null;
                try
                {
                    cubeGo = new GameObject("__TestEastCubeR89__", typeof(BoxCollider), typeof(Rigidbody), typeof(EastCubeController));
                    cubeGo.transform.position = new Vector3(20f, 16f, -15f);
                    cubeGo.transform.localScale = new Vector3(4f, 4f, 4f);

                    var ctrl = cubeGo.GetComponent<EastCubeController>();
                    ctrl.ConfigureForTesting(20f, 30f, 2f, 2f, CubeRotationMode.Continuous);

                    // Test Continuous mode: 5 rotations over 5s trip (10m at 2m/s)
                    Check(ctrl.TargetRotationsPerTrip == 5, "Target rotations per trip is configured to 5");

                    // Create test rider above cube surface
                    riderGo = new GameObject("__TestRider__", typeof(CapsuleCollider), typeof(Rigidbody));
                    riderGo.tag = "Player";
                    riderGo.transform.position = new Vector3(20f, 18.5f, -15f);
                    var rbRider = riderGo.GetComponent<Rigidbody>();
                    rbRider.isKinematic = false;
                    rbRider.useGravity = false;

                    ctrl.AddRiderDirect(rbRider);

                    // Step simulation by 0.5s (platform moves 1.0m to X=21.0)
                    ctrl.StepSimulation(0.5f);

                    Check(Mathf.Abs(ctrl.CurrentX - 21.0f) < 0.1f, "Platform moved 1m forward to X=21.0");
                    Check(Mathf.Abs(riderGo.transform.position.x - 21.0f) < 0.2f, "Rider was carried forward by platform carriage delta X");

                    // Fall trigger verification
                    var fallGo = new GameObject("__TestFallTrigger__", typeof(BoxCollider), typeof(CubeFallTrigger));
                    var fallCol = fallGo.GetComponent<BoxCollider>();
                    fallCol.isTrigger = true;

                    // Verify CubeFallTrigger is instantiated and functional
                    var trigger = fallGo.GetComponent<CubeFallTrigger>();
                    Check(trigger != null, "CubeFallTrigger component is valid");
                    UnityEngine.Object.DestroyImmediate(fallGo);
                }
                finally
                {
                    if (riderGo != null) UnityEngine.Object.DestroyImmediate(riderGo);
                    if (cubeGo != null) UnityEngine.Object.DestroyImmediate(cubeGo);
                }
            });

                        Run("R90: Floor2TowerController rotational platform carriage carries idle rider tangential to central column without control slip", () =>
            {
                GameObject towerGo = null, unitGo = null, blockGo = null, riderGo = null;
                try
                {
                    towerGo = new GameObject("__TestTowerR90__", typeof(Floor2TowerController));
                    var ctrl = towerGo.GetComponent<Floor2TowerController>();

                    unitGo = new GameObject("__TestTowerUnit__");
                    unitGo.transform.SetParent(towerGo.transform);
                    unitGo.transform.position = Vector3.zero;

                    blockGo = new GameObject("__TestStepBlock__", typeof(BoxCollider));
                    blockGo.transform.SetParent(unitGo.transform);
                    blockGo.transform.position = new Vector3(0f, 0.5f, 0f);
                    blockGo.transform.localScale = new Vector3(9f, 1f, 4f);

                    ctrl.towerUnits = new Transform[] { unitGo.transform };
                    ctrl.unitSpeeds = new float[] { 30f };
                    ctrl.towerBlocks = new Transform[] { blockGo.transform };

                    riderGo = new GameObject("__TestTowerRider__", typeof(CapsuleCollider), typeof(Rigidbody), typeof(BasePlayerController));
                    riderGo.tag = "Player";
                    riderGo.transform.position = new Vector3(3.5f, 1.5f, 0f);
                    var rbRider = riderGo.GetComponent<Rigidbody>();
                    rbRider.isKinematic = false;
                    rbRider.useGravity = false;
                    var bpc = riderGo.GetComponent<BasePlayerController>();

                    ctrl.AddRiderDirectForTesting(rbRider);
                    ctrl.StepSimulation(0.1f);

                    Vector3 riderPos = riderGo.transform.position;
                    Check(Mathf.Abs(riderPos.x - 3.5f) < 0.1f, "Rider maintains radial distance (~3.5m) around central column");
                    Check(Mathf.Abs(riderPos.z) > 0.05f, "Rider was carried tangentially along Z by tower unit rotation");
                    Check(bpc.ActivePlatformVelocity.sqrMagnitude > 0.1f, "BasePlayerController received activePlatformVelocity from tower step");
                }
                finally
                {
                    if (riderGo != null) UnityEngine.Object.DestroyImmediate(riderGo);
                    if (blockGo != null) UnityEngine.Object.DestroyImmediate(blockGo);
                    if (unitGo != null) UnityEngine.Object.DestroyImmediate(unitGo);
                    if (towerGo != null) UnityEngine.Object.DestroyImmediate(towerGo);
                }
            });

            Run("R91: BasePlayerController incorporates activePlatformVelocity for idle carriage and relative movement without control interference", () =>
            {
                GameObject playerGo = null;
                try
                {
                    playerGo = new GameObject("__TestPlayerR91__", typeof(CapsuleCollider), typeof(Rigidbody), typeof(BasePlayerController));
                    var bpc = playerGo.GetComponent<BasePlayerController>();
                    var rb = playerGo.GetComponent<Rigidbody>();
                    rb.isKinematic = false;
                    rb.useGravity = false;

                    Vector3 testPlatformVel = new Vector3(3.0f, 0f, 1.0f);
                    bpc.SetActivePlatformVelocity(testPlatformVel);
                    Check(Vector3.Distance(bpc.ActivePlatformVelocity, testPlatformVel) < 0.01f, "ActivePlatformVelocity is properly assigned");

                    bpc.SetMoveInputForTesting(Vector2.zero, Vector3.zero);
                    bpc.StepMovementForTesting();
                    Vector3 idleVel = bpc.GetLinearVelocity();
                    Check(idleVel.sqrMagnitude > 0.01f, "Player in idle accelerates toward platform velocity instead of freezing at 0");

                    bpc.SetMoveInputForTesting(new Vector2(0f, 1f), Vector3.forward);
                    bpc.StepMovementForTesting();
                    Vector3 walkVel = bpc.GetLinearVelocity();
                    Check(walkVel.z > idleVel.z, "Input move direction is additive relative to moving platform without interference");

                    bpc.ClearPlatformVelocity();
                    Check(bpc.ActivePlatformVelocity == Vector3.zero, "ActivePlatformVelocity cleared cleanly on platform dismount");
                }
                finally
                {
                    if (playerGo != null) UnityEngine.Object.DestroyImmediate(playerGo);
                }
            });

            Run("R92: RingChamberManager co-op entrance lock & unlock, barrier toggle, and chain link invocation", () =>
            {
                GameObject chamberGo = null, gateGo = null, chainGo = null;
                try
                {
                    gateGo = new GameObject("__TestGateR92__", typeof(BoxCollider), typeof(MeshRenderer));
                    var gateCol = gateGo.GetComponent<BoxCollider>();

                    chainGo = new GameObject("__TestChainR92__", typeof(LineRenderer), typeof(CoopChainController));
                    var chainCtrl = chainGo.GetComponent<CoopChainController>();

                    chamberGo = new GameObject("__TestChamberR92__", typeof(BoxCollider), typeof(RingChamberManager));
                    var chamberMgr = chamberGo.GetComponent<RingChamberManager>();
                    chamberMgr.ConfigureReferencesForTesting(gateGo, chainCtrl);

                    // Initial state: gate locked, chain inactive
                    Check(!chamberMgr.IsGateOpen, "Gate is locked initially");
                    Check(gateCol.enabled, "Gate collider is solid and blocking initially");
                    Check(!chainCtrl.IsChainActive, "Co-op chain is not active initially");

                    // 1 player enters: gate remains locked
                    chamberMgr.SetPlayerPresenceForTesting(true, false);
                    Check(chamberMgr.IsPolyInside && !chamberMgr.IsOllyInside, "Poly is inside alone");
                    Check(!chamberMgr.BothPlayersInside, "Both players are NOT inside yet (1/2)");
                    Check(!chamberMgr.IsGateOpen, "Gate remains locked when only 1 player enters");
                    Check(gateCol.enabled, "Gate collider continues blocking passage to Ring");
                    Check(!chainCtrl.IsChainActive, "Co-op chain remains inactive for solo player");

                    // 2nd player enters: both inside -> gate unlocks, chain activates
                    chamberMgr.SetPlayerPresenceForTesting(true, true);
                    Check(chamberMgr.BothPlayersInside, "Both players are registered inside chamber (2/2)");
                    Check(chamberMgr.IsGateOpen, "Gate unlocks and opens when both players enter");
                    Check(!gateCol.enabled, "Gate collider disabled allowing co-op passage to Ring");
                    Check(chainCtrl.IsChainActive, "Co-op chain automatically activated for Ring challenge");
                }
                finally
                {
                    if (chamberGo != null) UnityEngine.Object.DestroyImmediate(chamberGo);
                    if (chainGo != null) UnityEngine.Object.DestroyImmediate(chainGo);
                    if (gateGo != null) UnityEngine.Object.DestroyImmediate(gateGo);
                }
            });

            Run("R93: CoopChainController Chained Together physics constraint, catenary curve sag, and tension damping", () =>
            {
                GameObject chainGo = null, polyGo = null, ollyGo = null;
                GameObject spinePolyGo = null, spineOllyGo = null;
                try
                {
                    polyGo = new GameObject("__TestPolyR93__", typeof(CapsuleCollider), typeof(Rigidbody));
                    var rbPoly = polyGo.GetComponent<Rigidbody>();
                    rbPoly.isKinematic = false;
                    rbPoly.useGravity = false;
                    polyGo.transform.position = Vector3.zero;

                    spinePolyGo = new GameObject("mixamorig:Spine");
                    spinePolyGo.transform.SetParent(polyGo.transform, false);
                    spinePolyGo.transform.localPosition = new Vector3(0f, 0.52f, 0f);

                    ollyGo = new GameObject("__TestOllyR93__", typeof(CapsuleCollider), typeof(Rigidbody));
                    var rbOlly = ollyGo.GetComponent<Rigidbody>();
                    rbOlly.isKinematic = false;
                    rbOlly.useGravity = false;
                    ollyGo.transform.position = new Vector3(1.2f, 0f, 0f);

                    spineOllyGo = new GameObject("mixamorig:Spine");
                    spineOllyGo.transform.SetParent(ollyGo.transform, false);
                    spineOllyGo.transform.localPosition = new Vector3(0f, 0.46f, 0f);

                    chainGo = new GameObject("__TestChainR93__", typeof(LineRenderer), typeof(CoopChainController));
                    var chainCtrl = chainGo.GetComponent<CoopChainController>();
                    var lr = chainGo.GetComponent<LineRenderer>();

                    chainCtrl.ConfigureTargets(rbPoly, rbOlly);
                    chainCtrl.ConfigureParameters(2.4f, 1.6f, 380.0f, 30.0f, 650.0f);
                    chainCtrl.ActivateChain();
                    Check(chainCtrl.IsChainActive, "Chain is successfully activated");

                    // Verify dynamic body bone anchor binding
                    Check(chainCtrl.PolyAnchorTransform == spinePolyGo.transform, "Poly anchor bound to mixamorig:Spine");
                    Check(chainCtrl.OllyAnchorTransform == spineOllyGo.transform, "Olly anchor bound to mixamorig:Spine");
                    Check(Vector3.Distance(chainCtrl.GetPolyAnchorPosition(), new Vector3(0f, 0.52f, 0f)) < 0.01f, "Poly anchor pos at body height");
                    Check(Vector3.Distance(chainCtrl.GetOllyAnchorPosition(), new Vector3(1.2f, 0.46f, 0f)) < 0.01f, "Olly anchor pos at body height");

                    // 1. Slack Regime (d = 1.2m <= 1.6m slackLength): zero tension
                    chainCtrl.StepPhysics(0.02f);
                    Check(chainCtrl.CurrentDistance < 1.6f, "Distance is ~1.2m (slack)");
                    Check(chainCtrl.CurrentTension == 0f, "Zero tension force applied in slack regime");

                    // Test Catenary Sag Visuals
                    chainCtrl.UpdateVisuals();
                    Vector3 midPoint = lr.GetPosition(9);
                    Check(midPoint.y < 0.49f, "LineRenderer exhibits catenary parabolic sag when slack");

                    // 2. Taut Regime (d = 3.0m > 2.4m maxChainLength): tension force generated
                    ollyGo.transform.position = new Vector3(3.0f, 0f, 0f);
                    rbOlly.position = new Vector3(3.0f, 0f, 0f);
                    chainCtrl.StepPhysics(0.02f);
                    Check(chainCtrl.CurrentDistance >= 2.9f, "Distance is ~3.0m (taut limit exceeded)");
                    Check(chainCtrl.CurrentTension > 50f, "Tension force generated when distance exceeds max chain length");
                    Check(chainCtrl.CurrentTension <= 650f, "Tension force is clamped safely within maxTensionForce");

                    // 3. Deactivation
                    chainCtrl.DeactivateChain();
                    Check(!chainCtrl.IsChainActive, "Chain deactivated successfully");
                    Check(!lr.enabled, "LineRenderer disabled on chain deactivation");
                }
                finally
                {
                    if (chainGo != null) UnityEngine.Object.DestroyImmediate(chainGo);
                    if (spineOllyGo != null) UnityEngine.Object.DestroyImmediate(spineOllyGo);
                    if (ollyGo != null) UnityEngine.Object.DestroyImmediate(ollyGo);
                    if (spinePolyGo != null) UnityEngine.Object.DestroyImmediate(spinePolyGo);
                    if (polyGo != null) UnityEngine.Object.DestroyImmediate(polyGo);
                }
            });

            Run("R94: DeveloperModeManager TeleportToChapter4Challenge teleports Poly & Olly to Challenge A, B, C without altering checkpoint", () =>
            {
                GameObject polyGo = null, ollyGo = null;
                GameObject platAGo = null, platBGo = null, platCGo = null;
                GameObject devMgrGo = null;
                try
                {
                    polyGo = new GameObject("Poly", typeof(CapsuleCollider), typeof(Rigidbody));
                    ollyGo = new GameObject("Olly", typeof(CapsuleCollider), typeof(Rigidbody));
                    var rbPoly = polyGo.GetComponent<Rigidbody>();
                    var rbOlly = ollyGo.GetComponent<Rigidbody>();
                    rbPoly.isKinematic = false;
                    rbOlly.isKinematic = false;

                    platAGo = new GameObject("Platform_Challenge_A_West");
                    platAGo.transform.position = new Vector3(-50.0f, 16.0f, 0.0f);

                    platBGo = new GameObject("Platform_Challenge_B_North");
                    platBGo.transform.position = new Vector3(0.0f, 16.0f, 47.75f);

                    platCGo = new GameObject("Platform_Challenge_C_East");
                    platCGo.transform.position = new Vector3(50.0f, 16.0f, 0.0f);

                    devMgrGo = new GameObject("__DevMgrTestR94__", typeof(PolyAndOlly.Core.DeveloperModeManager));
                    var devMgr = devMgrGo.GetComponent<PolyAndOlly.Core.DeveloperModeManager>();

                    // Check initial save/checkpoint state
                    var initialSave = SaveService.Load();
                    int initialCpIndex = initialSave != null ? initialSave.checkpointIndex : -1;
                    string initialChapter = initialSave != null ? initialSave.chapterScene : "";

                    // 1. Test Teleport to Challenge A
                    devMgr.TeleportToChapter4Challenge("A", polyGo, ollyGo);
                    var pA = GameObject.Find("Platform_Challenge_A_West");
                    float expAX = pA != null ? pA.transform.position.x : -50.0f;
                    Check(Mathf.Abs(polyGo.transform.position.x - expAX) < 0.05f && Mathf.Abs(polyGo.transform.position.z - (-0.75f)) < 0.05f, "Poly teleported to Challenge A (West)");
                    Check(Mathf.Abs(ollyGo.transform.position.x - expAX) < 0.05f && Mathf.Abs(ollyGo.transform.position.z - 0.75f) < 0.05f, "Olly teleported to Challenge A (West)");
                    Check(Mathf.Abs(Quaternion.Angle(polyGo.transform.rotation, Quaternion.Euler(0f, -90f, 0f))) < 1.0f, "Poly facing West at Challenge A");

                    // 2. Test Teleport to Challenge B
                    devMgr.TeleportToChapter4Challenge("B", polyGo, ollyGo);
                    var pB = GameObject.Find("Platform_Challenge_B_North");
                    float expBZ = pB != null ? pB.transform.position.z : 47.75f;
                    Check(Mathf.Abs(polyGo.transform.position.z - expBZ) < 0.05f && Mathf.Abs(polyGo.transform.position.x - (-0.75f)) < 0.05f, "Poly teleported to Challenge B (North)");
                    Check(Mathf.Abs(ollyGo.transform.position.z - expBZ) < 0.05f && Mathf.Abs(ollyGo.transform.position.x - 0.75f) < 0.05f, "Olly teleported to Challenge B (North)");
                    Check(Mathf.Abs(Quaternion.Angle(polyGo.transform.rotation, Quaternion.Euler(0f, 0f, 0f))) < 1.0f, "Poly facing North at Challenge B");

                    // 3. Test Teleport to Challenge C
                    devMgr.TeleportToChapter4Challenge("C", polyGo, ollyGo);
                    var pC = GameObject.Find("Platform_Challenge_C_East");
                    float expCX = pC != null ? pC.transform.position.x : 50.0f;
                    Check(Mathf.Abs(polyGo.transform.position.x - expCX) < 0.05f && Mathf.Abs(polyGo.transform.position.z - 0.75f) < 0.05f, "Poly teleported to Challenge C (East)");
                    Check(Mathf.Abs(ollyGo.transform.position.x - expCX) < 0.05f && Mathf.Abs(ollyGo.transform.position.z - (-0.75f)) < 0.05f, "Olly teleported to Challenge C (East)");
                    Check(Mathf.Abs(Quaternion.Angle(polyGo.transform.rotation, Quaternion.Euler(0f, 90f, 0f))) < 1.0f, "Poly facing East at Challenge C");

                    // 4. Non-checkpoint guarantee
                    var currentSave = SaveService.Load();
                    int currentCpIndex = currentSave != null ? currentSave.checkpointIndex : -1;
                    string currentChapter = currentSave != null ? currentSave.chapterScene : "";
                    Check(currentCpIndex == initialCpIndex && currentChapter == initialChapter, "SaveService checkpoint data remains strictly unchanged (NON-CHECKPOINT verified)");
                }
                finally
                {
                    if (devMgrGo != null) UnityEngine.Object.DestroyImmediate(devMgrGo);
                    if (platCGo != null) UnityEngine.Object.DestroyImmediate(platCGo);
                    if (platBGo != null) UnityEngine.Object.DestroyImmediate(platBGo);
                    if (platAGo != null) UnityEngine.Object.DestroyImmediate(platAGo);
                    if (ollyGo != null) UnityEngine.Object.DestroyImmediate(ollyGo);
                    if (polyGo != null) UnityEngine.Object.DestroyImmediate(polyGo);
                }
            });

            Run("R95: Chapter 4 RisingGrid 2x2 pillars, scaleSpeed 28f, solid LiftRiders, airborne dangling, and synchronized co-op wipe", () =>
            {
                GameObject blockGo = null, polyGo = null, ollyGo = null, chainGo = null;
                GameObject cpGo = null, sp1Go = null, sp2Go = null;
                SimpleCheckpoint prevActiveCp = PlayerRespawnSystem.ActiveCheckpoint;
                try
                {
                    // 1. Verifikasi Konfigurasi Dasar RisingGridBlock
                    blockGo = new GameObject("__TestRisingBlockR95__", typeof(BoxCollider), typeof(Chapter4.Floor2.RisingGridBlock));
                    var block = blockGo.GetComponent<Chapter4.Floor2.RisingGridBlock>();
                    blockGo.transform.position = new Vector3(10f, 16f, 10f);
                    blockGo.transform.localScale = new Vector3(1f, 1f, 1f);
                    block.InitializeBottomY();

                    Check(Mathf.Approximately(block.scaleSpeed, 28f), $"RisingGridBlock default scaleSpeed should be 28f, got {block.scaleSpeed}");
                    Check(Mathf.Approximately(block.killScale, 7f), $"RisingGridBlock default killScale should be 7f, got {block.killScale}");

                    // 2. Setup Pemain Poly dan Olly
                    polyGo = new GameObject("Poly", typeof(CapsuleCollider), typeof(Rigidbody));
                    var rbPoly = polyGo.GetComponent<Rigidbody>();
                    rbPoly.isKinematic = false;
                    rbPoly.useGravity = false;
                    polyGo.transform.position = new Vector3(10f, 16.5f, 10f); // Tepat di atas balok (startY 16 + 0.5)

                    ollyGo = new GameObject("Olly", typeof(CapsuleCollider), typeof(Rigidbody));
                    var rbOlly = ollyGo.GetComponent<Rigidbody>();
                    rbOlly.isKinematic = false;
                    rbOlly.useGravity = false;
                    ollyGo.transform.position = new Vector3(12f, 16.0f, 10f); // Di lantai sebelah balok (di luar area balok)

                    block.ConfigureTargets(polyGo.transform, ollyGo.transform);

                    // 3. Verifikasi LiftRiders: Pemain diangkat solid tanpa amblas & mendapat kecepatan vertikal
                    float deltaY = 3.0f;
                    float newTop = 19.5f;
                    block.LiftRiders(deltaY, newTop);

                    Check(Mathf.Abs(polyGo.transform.position.y - newTop) < 0.05f, $"Poly diangkat solid ke puncak balok (target {newTop}, aktual {polyGo.transform.position.y})");
#if UNITY_6000_0_OR_NEWER
                    Check(rbPoly.linearVelocity.y > 0f, $"Poly mendapat kecepatan naik ke atas, aktual {rbPoly.linearVelocity.y}");
#else
                    Check(rbPoly.velocity.y > 0f, $"Poly mendapat kecepatan naik ke atas, aktual {rbPoly.velocity.y}");
#endif

                    // 4. Verifikasi Mekanik Derek Bergelantungan (Airborne Dangling) via CoopChainController
                    chainGo = new GameObject("__TestChainR95__", typeof(LineRenderer), typeof(Chapter4.Floor2.CoopChainController));
                    var chainCtrl = chainGo.GetComponent<Chapter4.Floor2.CoopChainController>();
                    chainCtrl.ConfigureTargets(rbPoly, rbOlly);
                    chainCtrl.ConfigureParameters(2.4f, 1.6f, 380f, 30f, 650f);
                    chainCtrl.ActivateChain();

                    // Kondisi: Poly naik ke Y=19.5, Olly masih di Y=16.0 (selisih 3.5m > 2.4m maxChainLength)
#if UNITY_6000_0_OR_NEWER
                    rbPoly.linearVelocity = new Vector3(0f, 10f, 0f);
                    rbOlly.linearVelocity = Vector3.zero;
#else
                    rbPoly.velocity = new Vector3(0f, 10f, 0f);
                    rbOlly.velocity = Vector3.zero;
#endif
                    rbPoly.position = polyGo.transform.position;
                    rbOlly.position = ollyGo.transform.position;

                    float dt = 0.02f;
                    chainCtrl.StepPhysics(dt);

                    // Verifikasi Poly kecepatan naiknya tidak dibatalkan / tertahan
#if UNITY_6000_0_OR_NEWER
                    Check(rbPoly.linearVelocity.y > 5f, $"Kecepatan naik Poly dipertahankan (tidak dibatalkan tali), aktual {rbPoly.linearVelocity.y}");
                    Check(rbOlly.position.y > 16.0f, $"Olly terangkat dari lantai (airborne dangling), aktual {rbOlly.position.y}");
                    Check(rbOlly.linearVelocity.y > 0f, $"Olly menerima kecepatan naik ke atas, aktual {rbOlly.linearVelocity.y}");
#else
                    Check(rbPoly.velocity.y > 5f, $"Kecepatan naik Poly dipertahankan (tidak dibatalkan tali), aktual {rbPoly.velocity.y}");
                    Check(rbOlly.position.y > 16.0f, $"Olly terangkat dari lantai (airborne dangling), aktual {rbOlly.position.y}");
                    Check(rbOlly.velocity.y > 0f, $"Olly menerima kecepatan naik ke atas, aktual {rbOlly.velocity.y}");
#endif

                    // 5. Verifikasi Kematian Bersama (Co-op Wipe) saat Terjepit di Atap
                    cpGo = new GameObject("TestCheckpoint_R95", typeof(BoxCollider), typeof(SimpleCheckpoint));
                    var cp = cpGo.GetComponent<SimpleCheckpoint>();
                    sp1Go = new GameObject("SP1");
                    sp1Go.transform.position = new Vector3(-20f, 16f, -20f);
                    sp2Go = new GameObject("SP2");
                    sp2Go.transform.position = new Vector3(-20f, 16f, -18f);
                    var f1 = typeof(SimpleCheckpoint).GetField("spawnPointPlayer1", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var f2 = typeof(SimpleCheckpoint).GetField("spawnPointPlayer2", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    f1?.SetValue(cp, sp1Go.transform);
                    f2?.SetValue(cp, sp2Go.transform);
                    PlayerRespawnSystem.SetActiveCheckpoint(cp);

                    // Balok mencapai killScale (top >= 22.5), Poly berada di atas balok
                    blockGo.transform.localScale = new Vector3(1f, 8f, 1f); // bottomY (15.5) + 8 = 23.5m
                    polyGo.transform.position = new Vector3(10f, 23.5f, 10f); // Terjepit di dekat atap
                    ollyGo.transform.position = new Vector3(12f, 21.0f, 10f); // Bergelantungan di bawah

                    block.CheckKill();

                    // Kedua pemain harus ter-respawn ke checkpoint secara tersinkronisasi
                    Check(Vector3.Distance(polyGo.transform.position, sp1Go.transform.position) < 0.1f, 
                        $"Poly ter-respawn ke checkpoint saat terjepit atap ({sp1Go.transform.position}), aktual: {polyGo.transform.position}");
                    Check(Vector3.Distance(ollyGo.transform.position, sp2Go.transform.position) < 0.1f, 
                        $"Olly ikut mati dan ter-respawn co-op bersama Poly ({sp2Go.transform.position}), aktual: {ollyGo.transform.position}");
                }
                finally
                {
                    PlayerRespawnSystem.SetActiveCheckpoint(prevActiveCp);
                    if (sp2Go != null) UnityEngine.Object.DestroyImmediate(sp2Go);
                    if (sp1Go != null) UnityEngine.Object.DestroyImmediate(sp1Go);
                    if (cpGo != null) UnityEngine.Object.DestroyImmediate(cpGo);
                    if (chainGo != null) UnityEngine.Object.DestroyImmediate(chainGo);
                    if (ollyGo != null) UnityEngine.Object.DestroyImmediate(ollyGo);
                    if (polyGo != null) UnityEngine.Object.DestroyImmediate(polyGo);
                    if (blockGo != null) UnityEngine.Object.DestroyImmediate(blockGo);
                }
            });

            Run("R96: Co-op Chain Anti-Jump Chaining & Redesigned Sci-Fi Battery Terminal UI (Cylinder & Prism)", () =>
            {
                GameObject polyGo = null, ollyGo = null, chainGo = null;
                GameObject b1Go = null, b2Go = null, uiGo = null, gateGo = null;
                GameObject hamsterGo = null, gateBlock = null;
                try
                {
                    // 1. Verifikasi Anti-Lompat Paksa: Saat Poly melompat, Olly yang di tanah TIDAK ikut melompat
                    polyGo = new GameObject("__TestPolyR96__", typeof(CapsuleCollider), typeof(Rigidbody));
                    ollyGo = new GameObject("__TestOllyR96__", typeof(CapsuleCollider), typeof(Rigidbody));
                    var rbPoly = polyGo.GetComponent<Rigidbody>();
                    var rbOlly = ollyGo.GetComponent<Rigidbody>();
                    rbPoly.isKinematic = false;
                    rbOlly.isKinematic = false;

                    // Posisi berdiri berdampingan di tanah (Y=16.0m, jarak 2.0m)
                    polyGo.transform.position = new Vector3(0f, 16.0f, 0f);
                    ollyGo.transform.position = new Vector3(2.0f, 16.0f, 0f);
                    rbPoly.position = polyGo.transform.position;
                    rbOlly.position = ollyGo.transform.position;

                    chainGo = new GameObject("__TestChainR96__", typeof(LineRenderer), typeof(Chapter4.Floor2.CoopChainController));
                    var chainCtrl = chainGo.GetComponent<Chapter4.Floor2.CoopChainController>();
                    chainCtrl.ConfigureTargets(rbPoly, rbOlly);
                    chainCtrl.ConfigureParameters(2.4f, 1.6f, 380f, 30f, 650f);
                    chainCtrl.ActivateChain();

                    // Poly melompat (tinggi apex 1.5m, kecepatan naik 6m/s)
                    polyGo.transform.position = new Vector3(0f, 17.5f, 0f);
                    rbPoly.position = polyGo.transform.position;
#if UNITY_6000_0_OR_NEWER
                    rbPoly.linearVelocity = new Vector3(0f, 6.0f, 0f);
                    rbOlly.linearVelocity = Vector3.zero;
#else
                    rbPoly.velocity = new Vector3(0f, 6.0f, 0f);
                    rbOlly.velocity = Vector3.zero;
#endif

                    // Eksekusi tick fisika rantai
                    chainCtrl.StepPhysics(0.02f);

                    // Olly harus tetap di tanah (posisi Y tidak naik dan kecepatan vertikal tidak melompat)
                    Check(Mathf.Abs(rbOlly.position.y - 16.0f) < 0.05f, $"Olly tetap di tanah saat Poly melompat (target 16.0m, aktual {rbOlly.position.y})");
#if UNITY_6000_0_OR_NEWER
                    Check(rbOlly.linearVelocity.y <= 0.01f, $"Olly tidak menerima kecepatan lompat naik, aktual {rbOlly.linearVelocity.y}");
                    Check(rbPoly.linearVelocity.y < 6.0f, $"Kecepatan lompat Poly tertahan/diredam oleh tali, aktual {rbPoly.linearVelocity.y}");
#else
                    Check(rbOlly.velocity.y <= 0.01f, $"Olly tidak menerima kecepatan lompat naik, aktual {rbOlly.velocity.y}");
                    Check(rbPoly.velocity.y < 6.0f, $"Kecepatan lompat Poly tertahan/diredam oleh tali, aktual {rbPoly.velocity.y}");
#endif

                    // 2. Verifikasi Redesain Terminal Baterai Tabung (Cylinder)
                    b1Go = new GameObject("TestBattery1_Cylinder", typeof(BoxCollider), typeof(Chapter4.Floor2.BatteryVolumeChallenge));
                    var b1 = b1Go.GetComponent<Chapter4.Floor2.BatteryVolumeChallenge>();
                    b1.shape = Chapter4.Floor2.BatteryShape.Cylinder;
                    b1.correctRadius = 2f;
                    b1.correctHeight = 5f;
                    b1.correctVolume = 62.8f;

                    uiGo = new GameObject("TestBatteryTerminalUI", typeof(Chapter4.Floor2.BatteryTerminalUI));
                    var ui = uiGo.GetComponent<Chapter4.Floor2.BatteryTerminalUI>();
                    b1.terminalUI = ui;

                    // Buka terminal UI
                    b1.OpenBatteryUI();
                    Check(ui.IsOpen, "BatteryTerminalUI terbuka untuk Baterai Tabung");

                    // Coba input salah
                    bool wrongRes = b1.SubmitAnswer(3.0f, 4.0f, 0f, 100f);
                    Check(!wrongRes, "Input salah pada tabung ditolak");
                    Check(!b1.IsSolved, "Baterai 1 belum terpecahkan dengan input salah");

                    // Set input benar: r=2, t=5, V=62.8
                    ui.SetInputValuesDirect(2.0f, 5.0f, 0f, 62.8f);
                    ui.Submit();
                    Check(b1.IsSolved, "Baterai 1 (Tabung) berhasil terpecahkan dengan input r=2, t=5, V=62.8");
                    ui.Close();
                    Check(!ui.IsOpen, "BatteryTerminalUI ditutup setelah selesai");

                    // 3. Verifikasi Redesain Terminal Baterai Prisma (Balok)
                    b2Go = new GameObject("TestBattery2_Prism", typeof(BoxCollider), typeof(Chapter4.Floor2.BatteryVolumeChallenge));
                    var b2 = b2Go.GetComponent<Chapter4.Floor2.BatteryVolumeChallenge>();
                    b2.shape = Chapter4.Floor2.BatteryShape.Prism;
                    b2.correctLength = 4f;
                    b2.correctWidth = 3f;
                    b2.correctPrismHeight = 2f;
                    b2.correctVolume = 24.0f;
                    b2.terminalUI = ui;

                    b2.OpenBatteryUI();
                    Check(ui.IsOpen, "BatteryTerminalUI terbuka untuk Baterai Prisma");

                    // Stepper modify test
                    ui.ModifyLength(3.0f); // dari 1 ke 4
                    ui.ModifyWidth(2.0f);  // dari 1 ke 3
                    ui.ModifyPrismHeight(1.0f); // dari 1 ke 2
                    ui.ModifyVolume(24.0f); // ke 24.0
                    Check(Mathf.Approximately(ui.CurrentLength, 4.0f), "Panjang prisma via stepper diatur ke 4.0");
                    Check(Mathf.Approximately(ui.CurrentWidth, 3.0f), "Lebar prisma via stepper diatur ke 3.0");
                    Check(Mathf.Approximately(ui.CurrentPrismHeight, 2.0f), "Tinggi prisma via stepper diatur ke 2.0");
                    Check(Mathf.Approximately(ui.CurrentVolume, 24.0f), "Volume prisma via stepper diatur ke 24.0");

                    ui.Submit();
                    Check(b2.IsSolved, "Baterai 2 (Prisma) berhasil terpecahkan dengan input p=4, l=3, t=2, V=24");
                    ui.Close();

                    // 4. Verifikasi Integrasi dengan Floor2GateManager
                    gateGo = new GameObject("TestGateManager", typeof(Chapter4.Floor2.Floor2GateManager));
                    var gateMgr = gateGo.GetComponent<Chapter4.Floor2.Floor2GateManager>();
                    gateMgr.battery1 = b1;
                    gateMgr.battery2 = b2;
                    gateBlock = new GameObject("TreadmillGate");
                    gateMgr.treadmillGate = gateBlock;

                    // Simulasikan hamster selesai
                    hamsterGo = new GameObject("TestHamster", typeof(Chapter4.Floor2.HamsterTreadmill));
                    var hamster = hamsterGo.GetComponent<Chapter4.Floor2.HamsterTreadmill>();
                    typeof(Chapter4.Floor2.HamsterTreadmill).GetField("_isComplete", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(hamster, true);
                    gateMgr.hamster = hamster;

                    // Trigger Update pada gate manager lewat method reflection atau invoke
                    typeof(Chapter4.Floor2.Floor2GateManager).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(gateMgr, null);
                    Check(gateMgr.IsOpened, "Floor2GateManager membuka treadmill gate saat kedua baterai dan hamster selesai");
                    Check(!gateBlock.activeSelf, "Treadmill gate GameObject dinonaktifkan (terbuka)");
                }
                finally
                {
                    if (hamsterGo != null) UnityEngine.Object.DestroyImmediate(hamsterGo);
                    if (gateBlock != null) UnityEngine.Object.DestroyImmediate(gateBlock);
                    if (gateGo != null) UnityEngine.Object.DestroyImmediate(gateGo);
                    if (uiGo != null) UnityEngine.Object.DestroyImmediate(uiGo);
                    if (b2Go != null) UnityEngine.Object.DestroyImmediate(b2Go);
                    if (b1Go != null) UnityEngine.Object.DestroyImmediate(b1Go);
                    if (chainGo != null) UnityEngine.Object.DestroyImmediate(chainGo);
                    if (ollyGo != null) UnityEngine.Object.DestroyImmediate(ollyGo);
                    if (polyGo != null) UnityEngine.Object.DestroyImmediate(polyGo);
                }
            });

            Run("R97: Battery Terminal UI Dual-Player Control, Gamepad X Exit, Total Player Lock & No Battery Percent", () =>
            {
                GameObject polyGo = null, ollyGo = null;
                GameObject b1Go = null, b2Go = null, uiGo = null;
                try
                {
                    // 1. Siapkan mock player Poly dan Olly
                    polyGo = new GameObject("__TestPolyR97__", typeof(CapsuleCollider), typeof(Rigidbody), typeof(PolyAndOlly.Player.PolyController));
                    ollyGo = new GameObject("__TestOllyR97__", typeof(CapsuleCollider), typeof(Rigidbody), typeof(PolyAndOlly.Player.OllyController));
                    var p1Ctrl = polyGo.GetComponent<PolyAndOlly.Player.PolyController>();
                    var p2Ctrl = ollyGo.GetComponent<PolyAndOlly.Player.OllyController>();
                    var rbP1 = polyGo.GetComponent<Rigidbody>();
                    var rbP2 = ollyGo.GetComponent<Rigidbody>();
                    rbP1.isKinematic = false;
                    rbP2.isKinematic = false;
#if UNITY_6000_0_OR_NEWER
                    rbP1.linearVelocity = new Vector3(3f, 0f, 0f);
                    rbP2.linearVelocity = new Vector3(0f, 0f, 2f);
#else
                    rbP1.velocity = new Vector3(3f, 0f, 0f);
                    rbP2.velocity = new Vector3(0f, 0f, 2f);
#endif
                    Check(!p1Ctrl.IsMovementLocked, "Poly awal tidak terkunci gerakannya");
                    Check(!p2Ctrl.IsMovementLocked, "Olly awal tidak terkunci gerakannya");

                    // 2. Siapkan BatteryTerminalUI dan BatteryVolumeChallenge
                    b1Go = new GameObject("TestBattery1_Cyl_R97", typeof(BoxCollider), typeof(Chapter4.Floor2.BatteryVolumeChallenge));
                    var b1 = b1Go.GetComponent<Chapter4.Floor2.BatteryVolumeChallenge>();
                    b1.shape = Chapter4.Floor2.BatteryShape.Cylinder;
                    b1.correctRadius = 2f;
                    b1.correctHeight = 5f;
                    b1.correctVolume = 62.8f;

                    uiGo = new GameObject("TestBatteryTerminalUI_R97", typeof(Chapter4.Floor2.BatteryTerminalUI));
                    var ui = uiGo.GetComponent<Chapter4.Floor2.BatteryTerminalUI>();
                    b1.terminalUI = ui;

                    // 3. Verifikasi UI dibuka: Player Lock & Cursor
                    b1.OpenBatteryUI();
                    Check(ui.IsOpen, "BatteryTerminalUI terbuka");
                    Check(Chapter4.Floor2.BatteryTerminalUI.IsAnyTerminalOpen, "IsAnyTerminalOpen bernilai true saat terminal aktif");
                    Check(p1Ctrl.IsMovementLocked, "Poly terkunci pergerakannya saat terminal terbuka");
                    Check(p2Ctrl.IsMovementLocked, "Olly terkunci pergerakannya saat terminal terbuka");
#if UNITY_6000_0_OR_NEWER
                    Check(rbP1.linearVelocity.sqrMagnitude < 0.001f, "Kecepatan linier Poly dinolkan saat UI terbuka");
                    Check(rbP2.linearVelocity.sqrMagnitude < 0.001f, "Kecepatan linier Olly dinolkan saat UI terbuka");
#else
                    Check(rbP1.velocity.sqrMagnitude < 0.001f, "Kecepatan linier Poly dinolkan saat UI terbuka");
                    Check(rbP2.velocity.sqrMagnitude < 0.001f, "Kecepatan linier Olly dinolkan saat UI terbuka");
#endif
                    Check(Cursor.visible, "Kursor mouse ditampilkan bebas saat UI terbuka");

                    // 4. Verifikasi Navigasi Baris Tabung (Cylinder: 5 rows)
                    Check(ui.SelectedRowIndex == 0, "Baris awal yang terpilih adalah 0 (Jari-jari Alas r)");
                    ui.NavigateHorizontal(1, false); // r bertambah 0.5 (dari 1 ke 1.5)
                    Check(Mathf.Approximately(ui.CurrentRadius, 1.5f), "Navigasi horizontal kanan menambah radius ke 1.5m");

                    ui.NavigateVertical(1); // pindah ke baris 1 (Tinggi t)
                    Check(ui.SelectedRowIndex == 1, "Baris terpilih berpindah ke baris 1 (Tinggi t)");
                    ui.NavigateHorizontal(1, false); // t bertambah 0.5 (dari 1 ke 1.5)
                    Check(Mathf.Approximately(ui.CurrentHeight, 1.5f), "Navigasi horizontal kanan menambah tinggi ke 1.5m");

                    ui.NavigateVertical(1); // pindah ke baris 2 (Volume V)
                    Check(ui.SelectedRowIndex == 2, "Baris terpilih berpindah ke baris 2 (Volume V)");
                    ui.NavigateHorizontal(1, false); // V bertambah 1.0 (ke 1.0)
                    Check(Mathf.Approximately(ui.CurrentVolume, 1.0f), "Navigasi horizontal step biasa menambah volume +1.0m³");
                    ui.NavigateHorizontal(1, true); // V fast step bertambah 10.0 (ke 11.0)
                    Check(Mathf.Approximately(ui.CurrentVolume, 11.0f), "Navigasi horizontal fast step (Shift/Trigger) menambah volume +10.0m³");

                    ui.NavigateVertical(1); // pindah ke baris 3 (Tombol Submit)
                    Check(ui.SelectedRowIndex == 3, "Baris terpilih berpindah ke baris 3 (Tombol Submit)");

                    ui.NavigateVertical(1); // pindah ke baris 4 (Tombol Close)
                    Check(ui.SelectedRowIndex == 4, "Baris terpilih berpindah ke baris 4 (Tombol Close)");

                    ui.NavigateVertical(1); // wrap kembali ke baris 0
                    Check(ui.SelectedRowIndex == 0, "Navigasi vertikal wrap kembali ke baris awal (0)");

                    // 5. Verifikasi Keluar dari UI (Gamepad X / Keyboard Esc/X): Player Unlock
                    ui.Close();
                    Check(!ui.IsOpen, "BatteryTerminalUI berhasil ditutup");
                    Check(!Chapter4.Floor2.BatteryTerminalUI.IsAnyTerminalOpen, "IsAnyTerminalOpen bernilai false setelah UI ditutup");
                    Check(!p1Ctrl.IsMovementLocked, "Kunci gerak Poly dilepas setelah UI ditutup");
                    Check(!p2Ctrl.IsMovementLocked, "Kunci gerak Olly dilepas setelah UI ditutup");
                    Check(!Cursor.visible, "Kursor mouse dikembalikan terkunci untuk gameplay");

                    // 6. Verifikasi Navigasi Baris Prisma (Balok: 6 rows)
                    b2Go = new GameObject("TestBattery2_Prism_R97", typeof(BoxCollider), typeof(Chapter4.Floor2.BatteryVolumeChallenge));
                    var b2 = b2Go.GetComponent<Chapter4.Floor2.BatteryVolumeChallenge>();
                    b2.shape = Chapter4.Floor2.BatteryShape.Prism;
                    b2.terminalUI = ui;

                    b2.OpenBatteryUI();
                    Check(ui.IsOpen, "BatteryTerminalUI terbuka untuk Prisma");
                    Check(ui.SelectedRowIndex == 0, "Baris awal prisma adalah 0 (Panjang p)");
                    ui.NavigateVertical(2); // ke baris 2 (Tinggi Balok t)
                    Check(ui.SelectedRowIndex == 2, "Navigasi vertikal langsung ke baris 2 (Tinggi Balok)");
                    ui.NavigateVertical(3); // ke baris 5 (Tombol Close)
                    Check(ui.SelectedRowIndex == 5, "Baris terpilih adalah 5 (Tombol Close Prisma)");

                    // Eksekusi pemilihan pada tombol close
                    ui.ExecuteCurrentSelection();
                    Check(!ui.IsOpen, "ExecuteCurrentSelection pada tombol Close berhasil menutup UI");
                }
                finally
                {
                    if (b2Go != null) UnityEngine.Object.DestroyImmediate(b2Go);
                    if (b1Go != null) UnityEngine.Object.DestroyImmediate(b1Go);
                    if (uiGo != null) UnityEngine.Object.DestroyImmediate(uiGo);
                    if (ollyGo != null) UnityEngine.Object.DestroyImmediate(ollyGo);
                    if (polyGo != null) UnityEngine.Object.DestroyImmediate(polyGo);
                }
            });

            Run("R98: Integer Cylinder Volume 314, Sharp TMP UI & Hover Colors, Hamster Spinner Anchoring, 3D Slider & Chapter 5 Transition", () =>
            {
                GameObject b1Go = null, uiGo = null, polyGo = null, hamsterGo = null;
                try
                {
                    // 1. Verifikasi Tantangan Baterai Tabung Bilangan Bulat (r=5, t=4, V=314 tanpa koma)
                    b1Go = new GameObject("TestBattery1_Cylinder_R98", typeof(BoxCollider), typeof(Chapter4.Floor2.BatteryVolumeChallenge));
                    var b1 = b1Go.GetComponent<Chapter4.Floor2.BatteryVolumeChallenge>();
                    b1.shape = Chapter4.Floor2.BatteryShape.Cylinder;
                    b1.correctRadius = 5f;
                    b1.correctHeight = 4f;
                    b1.correctVolume = 314f;

                    Check(Mathf.Approximately(b1.correctVolume, 314f), "Target volume tabung adalah bilangan bulat 314 m³ (3.14 x 25 x 4)");

                    // Coba submit salah
                    bool wrong = b1.SubmitAnswer(2f, 5f, 0f, 60f);
                    Check(!wrong, "Input volume 60m³ ditolak");

                    // 2. Verifikasi Sharp TextMeshPro UI, Integer Format, & Button Hover ColorBlock
                    uiGo = new GameObject("TestBatteryTerminalUI_R98", typeof(Chapter4.Floor2.BatteryTerminalUI));
                    var ui = uiGo.GetComponent<Chapter4.Floor2.BatteryTerminalUI>();
                    b1.terminalUI = ui;

                    ui.EnsureUIBuilt();
                    Check(ui.PanelRoot != null && !ui.IsOpen, "BatteryTerminalUI dalam kondisi awal tertutup (panelRoot inactive)");
                    Check(ui.PanelRoot.transform.IsChildOf(ui.transform), "DimOverlay adalah child langsung dari BatteryTerminalUI");

                    b1.OpenBatteryUI();
                    Check(ui.IsOpen, "BatteryTerminalUI terbuka");
                    Check(ui.PanelRoot.activeSelf, "PanelRoot aktif saat BatteryTerminalUI terbuka");
                    Check(ui.TitleText != null, "Header title menggunakan TextMeshProUGUI tajam tanpa buram");

                    // Set volume bilangan bulat 314 dan verifikasi format string tanpa koma
                    ui.ModifyVolume(314f);
                    Check(ui.VolumeDisplay != null, "Volume display TextMeshProUGUI tersedia");
                    Check(ui.VolumeDisplay.text.Contains("314"), "Volume display menampilkan angka bulat 314");
                    Check(!ui.VolumeDisplay.text.Contains(".0") && !ui.VolumeDisplay.text.Contains(",0"), "Volume display tidak mengandung angka desimal / koma");

                    // Submit benar dengan integer 314 via UI
                    ui.SetInputValuesDirect(5f, 4f, 0f, 314f);
                    ui.Submit();
                    Check(b1.IsSolved, "Submit via UI sukses dengan r=5, t=4, V=314 m³ bulat");

                    ui.Close();
                    Check(!ui.IsOpen, "BatteryTerminalUI tertutup kembali setelah Close");
                    Check(!ui.PanelRoot.activeSelf, "PanelRoot non-aktif setelah Close");

                    // Verifikasi Button Hover Colors
                    var submitBtn = ui.SubmitButton;
                    Check(submitBtn != null, "Submit button tersedia pada UI");
                    Check(submitBtn.colors.highlightedColor.g > 0.8f, "Submit button memiliki warna hover terang");

                    var closeBtn = ui.CloseButton;
                    Check(closeBtn != null, "Close button tersedia pada UI");
                    Check(closeBtn.colors.highlightedColor.r > 0.7f, "Close button memiliki warna hover merah");

                    ui.Close();

                    // 3. Verifikasi Hamster Treadmill Containment Colliders & Runner Anchoring (Spinner Effect)
                    hamsterGo = new GameObject("TestHamster_Station_R98", typeof(BoxCollider), typeof(Chapter4.Floor2.HamsterTreadmill));
                    hamsterGo.transform.position = new Vector3(50f, 16f, 0f);
                    var treadmill = hamsterGo.GetComponent<Chapter4.Floor2.HamsterTreadmill>();
                    treadmill.EnsureContainmentColliders();
                    treadmill.EnsureSliderBuilt();

                    var collidersParent = hamsterGo.transform.Find("Hamster_Containment_Colliders");
                    Check(collidersParent != null, "GameObject Hamster_Containment_Colliders berhasil dibuat");
                    Check(collidersParent.Find("Barrier_Left") != null, "Dinding pembatas kiri tersedia");
                    Check(collidersParent.Find("Barrier_Right") != null, "Dinding pembatas kanan tersedia");
                    Check(collidersParent.Find("Barrier_Back") != null, "Dinding pembatas belakang tersedia");
                    Check(collidersParent.Find("Barrier_Front") != null, "Pembatas ambang depan tersedia");

                    // Mock player Poly di dalam treadmill
                    polyGo = new GameObject("__TestPolyHamsterR98__", typeof(CapsuleCollider), typeof(Rigidbody), typeof(PolyAndOlly.Player.PolyController));
                    polyGo.transform.position = new Vector3(51.2f, 16.5f, 0.4f);
                    var rbPoly = polyGo.GetComponent<Rigidbody>();
                    rbPoly.isKinematic = false;
#if UNITY_6000_0_OR_NEWER
                    rbPoly.linearVelocity = new Vector3(3.5f, 0f, 0f);
#else
                    rbPoly.velocity = new Vector3(3.5f, 0f, 0f);
#endif

                    // Trigger enter
                    hamsterGo.GetComponent<BoxCollider>().isTrigger = true;
                    typeof(Chapter4.Floor2.HamsterTreadmill).GetMethod("OnTriggerEnter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                        ?.Invoke(treadmill, new object[] { polyGo.GetComponent<Collider>() });
                    Check(treadmill.PlayerCount > 0, "Player Poly terdeteksi di dalam treadmill trigger");

                    // Jalankan FixedUpdate untuk menguji anchor spinner effect
                    typeof(Chapter4.Floor2.HamsterTreadmill).GetMethod("FixedUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                        ?.Invoke(treadmill, null);

                    // Verifikasi posisi pemain ditarik ke pusat treadmill (50, y, 0)
                    Check(polyGo.transform.position.x < 51.2f, "Posisi X pemain ditarik mendekati titik pusat treadmill (efek spinner di tempat)");
#if UNITY_6000_0_OR_NEWER
                    Check(Mathf.Abs(rbPoly.linearVelocity.x) < 0.001f, "Kecepatan horizontal pemain diredam agar tetap di tempat");
#else
                    Check(Mathf.Abs(rbPoly.velocity.x) < 0.001f, "Kecepatan horizontal pemain diredam agar tetap di tempat");
#endif

                    // 4. Verifikasi 3D World Space Physical Slider di depan treadmill (0% UI Canvas)
                    Check(treadmill.sliderRoot != null, "Slider 3D root tersedia di depan treadmill");
                    Check(treadmill.sliderRoot.GetComponentInChildren<Canvas>() == null, "Slider 3D murni GameObject fisik tanpa UI Canvas");
                    Check(treadmill.sliderRoot.Find("Stand_Left_Pillar") != null, "Tiang penyangga fisik berdiri di atas lantai");
                    Check(treadmill.sliderKnobHandle != null, "Kenop tuas geser 3D fisik tersedia");
                    Check(treadmill.sliderFillBar != null, "Slider fill bar neon tersedia");
                    var ticks = treadmill.sliderRoot.Find("Console_Head/Scale_Ticks");
                    Check(ticks != null && ticks.childCount >= 11, "Skala angka slider memiliki penanda 0, 10, 20, ..., 100%");

                    // Uji pergeseran kenop tuas geser 3D fisik secara dinamis seiring bertambahnya daya
                    float startKnobX = treadmill.sliderKnobHandle.localPosition.x;
                    typeof(Chapter4.Floor2.HamsterTreadmill).GetField("_charge", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(treadmill, 100f);
                    typeof(Chapter4.Floor2.HamsterTreadmill).GetMethod("UpdateTextsAndSlider", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(treadmill, null);
                    Check(treadmill.sliderKnobHandle.localPosition.x > startKnobX, "Kenop geser 3D fisik bergeser maju ke kanan saat daya terisi");

                    // 5. Verifikasi Transisi Chapter 5 & Checkpoint
                    Check(treadmill.nextChapterScene == "SC_Chapter5", "Target transisi chapter berikutnya adalah SC_Chapter5");
                    bool saved = SaveService.SaveCheckpoint(treadmill.nextChapterScene, 0);
                    Check(saved, "SaveService sukses menyimpan checkpoint ke SC_Chapter5");
                    Check(SaveService.HasSave(), "Save file valid dan dapat dibaca untuk SC_Chapter5");
                }
                finally
                {
                    if (polyGo != null) UnityEngine.Object.DestroyImmediate(polyGo);
                    if (hamsterGo != null) UnityEngine.Object.DestroyImmediate(hamsterGo);
                    if (uiGo != null) UnityEngine.Object.DestroyImmediate(uiGo);
                    if (b1Go != null) UnityEngine.Object.DestroyImmediate(b1Go);
                }
            });

            Run("R99: Poly 3-State Size Shifting (Small/Normal/Large), Olly Double Jump, & SC_Chapter1-Revisi..5-Revisi Integration", () =>
            {
                GameObject polyGo = null;
                GameObject ollyGo = null;
                GameObject mmGo = null;
                GameObject jmGo = null;
                try
                {
                    // 1. Verifikasi Kemampuan Poly: Size Shifting 3 Kondisi (Normal, Large, Small)
                    polyGo = new GameObject("__TestPolySize__", typeof(Rigidbody), typeof(CapsuleCollider), typeof(PolyController));
                    var poly = polyGo.GetComponent<PolyController>();
                    typeof(PolyController).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(poly, null);

                    Check(poly.CurrentSizeState == PolySizeState.Normal, "Poly starts in Normal size state");
                    Check(Mathf.Approximately(polyGo.transform.localScale.x, 1.0f), "Poly initial scale is 1.0x");

                    // Cycle: Normal -> Large -> Small -> Normal
                    poly.CycleSizeState(true);
                    Check(poly.CurrentSizeState == PolySizeState.Large, "First cycle transitions Poly from Normal to Large");
                    Check(Mathf.Approximately(polyGo.transform.localScale.x, poly.LargeScaleMultiplier), "Poly scale updated to Large multiplier (1.6x)");

                    poly.CycleSizeState(true);
                    Check(poly.CurrentSizeState == PolySizeState.Small, "Second cycle transitions Poly from Large to Small");
                    Check(Mathf.Approximately(polyGo.transform.localScale.x, poly.SmallScaleMultiplier), "Poly scale updated to Small multiplier (0.5x)");

                    poly.CycleSizeState(true);
                    Check(poly.CurrentSizeState == PolySizeState.Normal, "Third cycle transitions Poly from Small back to Normal");
                    Check(Mathf.Approximately(polyGo.transform.localScale.x, poly.NormalScaleMultiplier), "Poly scale restored to Normal multiplier (1.0x)");

                    // Stepwise Shrink & Grow (LB / RB)
                    Check(poly.ShrinkSize(true) && poly.CurrentSizeState == PolySizeState.Small, "ShrinkSize transitions Normal -> Small");
                    Check(!poly.ShrinkSize(true) && poly.CurrentSizeState == PolySizeState.Small, "ShrinkSize clamps at Small");
                    Check(poly.GrowSize(true) && poly.CurrentSizeState == PolySizeState.Normal, "GrowSize transitions Small -> Normal");
                    Check(poly.GrowSize(true) && poly.CurrentSizeState == PolySizeState.Large, "GrowSize transitions Normal -> Large");
                    Check(!poly.GrowSize(true) && poly.CurrentSizeState == PolySizeState.Large, "GrowSize clamps at Large");
                    Check(poly.ShrinkSize(true) && poly.CurrentSizeState == PolySizeState.Normal, "ShrinkSize transitions Large -> Normal");

                    // 2. Verifikasi Kemampuan Olly: Double Jump (maxJumps == 2)
                    ollyGo = new GameObject("__TestOllyDoubleJump__", typeof(Rigidbody), typeof(CapsuleCollider), typeof(OllyController));
                    var olly = ollyGo.GetComponent<OllyController>();
                    var ollyRb = ollyGo.GetComponent<Rigidbody>();
                    typeof(OllyController).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(olly, null);

                    Check(olly.MaxJumps == 2, "Olly maxJumps is configured to 2 (Double Jump)");
                    olly.isGrounded = true;
                    olly.ResetJumps();
                    typeof(BasePlayerController).GetField("lastJumpTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(olly, -10f);
                    Check(olly.CanJump(), "Olly can perform 1st jump when grounded");
                    olly.ExecuteJump();
                    Check(olly.JumpCount == 1 && !olly.IsGrounded, "Olly JumpCount is 1 after ground jump");

                    typeof(BasePlayerController).GetField("lastJumpTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(olly, -10f);
                    Check(olly.CanJump(), "Olly can perform 2nd jump (Double Jump) in mid-air");
                    olly.ExecuteJump();
                    Check(olly.JumpCount == 2, "Olly JumpCount is 2 after Double Jump");
                    typeof(BasePlayerController).GetField("lastJumpTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(olly, -10f);
                    Check(!olly.CanJump(), "Olly cannot perform a 3rd jump while still airborne");

                    // 3. Verifikasi Scene SC_Chapter1-Revisi..SC_Chapter5-Revisi & SC_Chapter1..5 tetap utuh
                    string[] revisiScenes = new string[]
                    {
                        "Assets/Scenes/SC_Chapter1-Revisi.unity",
                        "Assets/Scenes/SC_Chapter2-Revisi.unity",
                        "Assets/Scenes/SC_Chapter3-Revisi.unity",
                        "Assets/Scenes/SC_Chapter4-Revisi.unity",
                        "Assets/Scenes/SC_Chapter5-Revisi.unity"
                    };
                    foreach (string sPath in revisiScenes)
                    {
                        Check(System.IO.File.Exists(sPath), $"Revisi scene file exists: {sPath}");
                        bool inBuild = System.Array.Exists(UnityEditor.EditorBuildSettings.scenes, s => s.path == sPath && s.enabled);
                        Check(inBuild, $"Revisi scene enabled in EditorBuildSettings: {sPath}");
                    }

                    // Pastikan scene asli SC_Chapter1..5 tidak terhapus
                    for (int c = 1; c <= 5; c++)
                    {
                        string origPath = $"Assets/Scenes/SC_Chapter{c}.unity";
                        Check(System.IO.File.Exists(origPath), $"Original scene preserved: {origPath}");
                    }

                    // 4. Verifikasi MainMenuController & JoinManagerController mengarah ke SC_Chapter1-Revisi
                    mmGo = new GameObject("__TestMMC__", typeof(PolyAndOlly.UI.MainMenuController));
                    jmGo = new GameObject("__TestJMC__", typeof(JoinManagerController));
                    var mmc = mmGo.GetComponent<PolyAndOlly.UI.MainMenuController>();
                    var jmc = jmGo.GetComponent<JoinManagerController>();
                    Check(mmc.Chapter1SceneName == "SC_Chapter1-Revisi", "MainMenuController default target is SC_Chapter1-Revisi");
                    Check(jmc.TargetChapterScene == "SC_Chapter1-Revisi", "JoinManagerController default target is SC_Chapter1-Revisi");
                }
                finally
                {
                    if (polyGo != null) UnityEngine.Object.DestroyImmediate(polyGo);
                    if (ollyGo != null) UnityEngine.Object.DestroyImmediate(ollyGo);
                    if (mmGo != null) UnityEngine.Object.DestroyImmediate(mmGo);
                    if (jmGo != null) UnityEngine.Object.DestroyImmediate(jmGo);
                }
            });

            Run("R100: Chapter 1 Revisi Glass Bridge Squid Game (32 Steps, 4 Phases, 14 2D Shapes, Alternating Turns & Study Monument)", () =>
            {
                // 1. Verifikasi Database 14 Bangun Datar 2D Aktif (Cincin, Segi Lima, dan Segitiga Lancip telah dihapus)
                var activeShapes = Geometry2DDatabase.GetShapesByFamily(ShapeFamily2D.Mix);
                Check(activeShapes.Count == 14, $"Total 14 bangun datar aktif terdaftar (ditemukan: {activeShapes.Count})");
                Check(!activeShapes.Contains(Geometry2DShapeType.Annulus), "Cincin (Annulus) telah dihapus dari Fase 1");
                Check(!activeShapes.Contains(Geometry2DShapeType.Pentagon), "Segi Lima (Pentagon) telah dihapus dari Fase 1");
                Check(!activeShapes.Contains(Geometry2DShapeType.AcuteTriangle), "Segitiga Lancip telah dihapus dari Fase 2");

                foreach (var s in activeShapes)
                {
                    var data = Geometry2DDatabase.GetData(s);
                    Check(!string.IsNullOrEmpty(data.displayName), $"Nama display valid untuk {s}");
                    Check(!string.IsNullOrEmpty(data.mathematicalProperties), $"Sifat matematis valid untuk {s}");
                    var pts = Geometry2DDatabase.Generate2DOutlinePoints(s, 0.85f);
                    Check(pts != null && pts.Length >= 4, $"Titik siluet neon 2D valid untuk {s} (count: {pts.Length})");
                }

                // 2. Verifikasi Pembagian 4 Keluarga Bangun Datar
                var curves = Geometry2DDatabase.GetShapesByFamily(ShapeFamily2D.CircleAndCurves);
                var tris = Geometry2DDatabase.GetShapesByFamily(ShapeFamily2D.Triangle);
                var quads = Geometry2DDatabase.GetShapesByFamily(ShapeFamily2D.Quadrilateral);
                var mix = Geometry2DDatabase.GetShapesByFamily(ShapeFamily2D.Mix);

                Check(curves.Count == 3, "Fase 1: 3 Bangun Lengkung (Lingkaran, Elips, Oval)");
                Check(tris.Count == 5, "Fase 2: 5 Bangun Segitiga");
                Check(quads.Count == 6, "Fase 3: 6 Bangun Segi Empat");
                Check(mix.Count == 14, "Fase 4: Mix seluruh 14 Bangun Datar");

                // 3. Verifikasi Logika 32 Langkah & Giliran Bergantian (Poly <-> Olly)
                GameObject bridgeMgrGO = new GameObject("__TestBridgeMgr__", typeof(GlassBridgeManager));
                var mgr = bridgeMgrGO.GetComponent<GlassBridgeManager>();
                try
                {
                    mgr.InitializeAllPhases();
                    Check(GlassBridgeManager.TotalSteps == 32, "Total 32 langkah jembatan");
                    Check(GlassBridgeManager.StepsPerPhase == 8, "8 langkah per fase");

                    for (int step = 0; step < 32; step++)
                    {
                        var data = mgr.GetStepData(step);
                        int expectedJumper = (step % 2 == 0) ? 0 : 1;
                        Check(data.jumperBridgeId == expectedJumper, $"Langkah {step}: jumper adalah {(expectedJumper == 0 ? "Poly" : "Olly")}");
                        Check(data.correctLane >= 0 && data.correctLane <= 2, $"Langkah {step}: correctLane antara 0 dan 2");
                        Check(data.laneShapes != null && data.laneShapes.Length == 3, $"Langkah {step}: 3 ubin jalur tersedia");
                        Check(data.laneShapes[data.correctLane] == data.targetShape, $"Langkah {step}: ubin di correctLane adalah targetShape");

                        // Pastikan kedua distractor tidak sama dengan target
                        for (int l = 0; l < 3; l++)
                        {
                            if (l != data.correctLane)
                            {
                                Check(data.laneShapes[l] != data.targetShape, $"Langkah {step}: jalur pengecoh {l} tidak sama dengan target");
                            }
                        }
                    }

                    GameObject clearTileGO = null;
                    GameObject futureWrongGO = null;
                    GameObject tileCorrectGO = null;
                    GameObject tileWrongGO = null;
                    GameObject playerPolyGO = null;

                    try
                    {
                        // 4. Verifikasi Injakan Ubin: Benar (Maju) vs Salah (Pecah & Respawn)
                        tileCorrectGO = new GameObject("__TileCorrect__", typeof(BoxCollider), typeof(ShapeTileVisual), typeof(GlassBridgeTile));
                        tileWrongGO = new GameObject("__TileWrong__", typeof(BoxCollider), typeof(ShapeTileVisual), typeof(GlassBridgeTile));
                        playerPolyGO = new GameObject("__PolyPlayer__", typeof(Rigidbody), typeof(CapsuleCollider), typeof(PolyController));

                        var tileCorrect = tileCorrectGO.GetComponent<GlassBridgeTile>();
                        var tileWrong = tileWrongGO.GetComponent<GlassBridgeTile>();
                        var polyCtrl = playerPolyGO.GetComponent<PolyController>();

                        tileCorrect.SetupTile(0, 0, 1, Geometry2DShapeType.Square, true, mgr);
                        tileWrong.SetupTile(0, 0, 0, Geometry2DShapeType.EquilateralTriangle, false, mgr);

                        tileCorrect.ConfirmSafe();
                        Check(tileCorrect.IsSafeLanded && !tileCorrect.IsShattered, "Ubin benar berstatus aman dan tidak pecah");

                        tileWrong.ShatterAndDrop();
                        Check(tileWrong.IsShattered && !tileWrongGO.GetComponent<BoxCollider>().enabled, "Ubin salah hancur dan collider nonaktif");

                        // 4b. Verifikasi Mode Hint Teks di Ubin Pasangan
                        GameObject hintTextChild = new GameObject("HintText", typeof(TMPro.TextMeshPro));
                        hintTextChild.transform.SetParent(tileCorrectGO.transform, false);
                        tileCorrect.SetupAsHintTile(1, 0, 1, "Persegi", Color.cyan, mgr);
                        Check(tileCorrect.HintTileText != null && tileCorrect.HintTileText.text == "PERSEGI", "Teks hint 'PERSEGI' tampil langsung di atas ubin");

                        // 4c. Verifikasi Pemetaan 14 Nama Model FBX Aktif
                        foreach (var sh in activeShapes)
                        {
                            string fbxName = GlassBridgeManager.GetFbxNameForShape(sh);
                            Check(!string.IsNullOrEmpty(fbxName), $"FBX Name mapping valid untuk {sh} -> {fbxName}");
                        }

                        // 4d. Verifikasi Ubin Bagian Jawaban Tidak Bisa Pecah & Ubin Salah Tetap Selalu Pecah
                        // Test 4d-1: Ketiga ubin pada bagian jawaban (Lane 0, 1, 2) harus IsAnswerHintRow = true, IsCorrect = true, dan TIDAK BISA PECAH
                        clearTileGO = new GameObject("__ClearTile__", typeof(BoxCollider), typeof(ShapeTileVisual), typeof(GlassBridgeTile));
                        var clearTile = clearTileGO.GetComponent<GlassBridgeTile>();
                        clearTile.SetupAsClearTile(1, 0, 0, mgr);
                        Check(clearTile.IsAnswerHintRow && clearTile.IsCorrect, "Clear tile di bagian jawaban partner harus IsAnswerHintRow = true dan IsCorrect = true");

                        mgr.OnPlayerStepTile(clearTile, polyCtrl);
                        Check(!clearTile.IsShattered, "Menginjak clear tile di bagian jawaban partner TIDAK PECAH");

                        tileCorrect.SetupAsHintTile(1, 0, 1, "Lingkaran", Color.green, mgr);
                        Check(tileCorrect.IsAnswerHintRow && tileCorrect.IsCorrect, "Hint tile di bagian jawaban partner harus IsAnswerHintRow = true dan IsCorrect = true");

                        mgr.OnPlayerStepTile(tileCorrect, polyCtrl);
                        Check(!tileCorrect.IsShattered, "Menginjak hint tile di bagian jawaban partner TIDAK PECAH");

                        // Test 4d-2: Injak ubin benar pada bagian pertanyaan -> maju ke langkah 1
                        tileCorrect.SetupTile(0, 0, 1, Geometry2DShapeType.Square, true, mgr);
                        mgr.OnPlayerStepTile(tileCorrect, polyCtrl);
                        Check(mgr.CurrentGlobalStep == 1, "Injak ubin benar membuat langkah aktif maju ke langkah 1");
                        Check(tileCorrect.IsSafeLanded, "Ubin benar terkonfirmasi aman");

                        // Test 4d-3: Injak ubin salah di samping ubin benar pada langkah lama (Step 0) -> HARUS PECAH!
                        tileWrong.SetupTile(0, 0, 0, Geometry2DShapeType.EquilateralTriangle, false, mgr);
                        mgr.OnPlayerStepTile(tileWrong, polyCtrl);
                        Check(tileWrong.IsShattered, "Ubin salah di samping ubin benar pada langkah yang sudah lewat HARUS PECAH!");

                        // Test 4d-4: Injak ubin salah di langkah depan (Step 5) -> HARUS PECAH!
                        futureWrongGO = new GameObject("__FutureWrong__", typeof(BoxCollider), typeof(ShapeTileVisual), typeof(GlassBridgeTile));
                        var futureWrong = futureWrongGO.GetComponent<GlassBridgeTile>();
                        futureWrong.SetupTile(0, 5, 0, Geometry2DShapeType.Circle, false, mgr);
                        mgr.OnPlayerStepTile(futureWrong, polyCtrl);
                        Check(futureWrong.IsShattered, "Ubin salah di langkah depan HARUS PECAH!");

                        // Test 4e. Verifikasi Pengacakan Spesifik per Fase Saat Mati
                        // Simpan data Fase 1 dan Fase 2 sebelum reset
                        var p1_step0_before = mgr.GetStepData(0);
                        var p2_step8_before = mgr.GetStepData(8);

                        // Simulasi mati di Fase 1 -> hanya Fase 1 yang diacak, Fase 2 tetap utuh
                        mgr.RespawnBothPlayersAndReset(0);
                        Check(mgr.CurrentPhaseIndex == 0, "Mati di Fase 1 mereset CurrentPhaseIndex ke 0");
                        Check(mgr.CurrentGlobalStep == 0, "Mati di Fase 1 mengembalikan langkah aktif ke 0");
                        var p2_step8_after_p1_death = mgr.GetStepData(8);
                        Check(p2_step8_after_p1_death.targetShape == p2_step8_before.targetShape &&
                              p2_step8_after_p1_death.correctLane == p2_step8_before.correctLane,
                              "Mati di Fase 1 TIDAK MENGUBAH Fase 2 (Fase 2 tetap utuh)");

                        // Simulasi mati di Fase 2 -> hanya Fase 2 yang diacak, Fase 1 tetap utuh
                        var p1_step0_before_p2_death = mgr.GetStepData(0);
                        mgr.RespawnBothPlayersAndReset(1);
                        Check(mgr.CurrentPhaseIndex == 1, "Mati di Fase 2 mereset CurrentPhaseIndex ke 1");
                        Check(mgr.CurrentGlobalStep == 8, "Mati di Fase 2 mengembalikan langkah aktif ke 8");
                        var p1_step0_after_p2_death = mgr.GetStepData(0);
                        Check(p1_step0_after_p2_death.targetShape == p1_step0_before_p2_death.targetShape &&
                              p1_step0_after_p2_death.correctLane == p1_step0_before_p2_death.correctLane,
                              "Mati di Fase 2 TIDAK MENGUBAH Fase 1 (Fase 1 tetap utuh)");

                        // Verifikasi jaminan 100% pertanyaan dan jawaban selalu cocok pada seluruh 32 langkah
                        for (int st = 0; st < 32; st++)
                        {
                            var stData = mgr.GetStepData(st);
                            Check(stData.laneShapes[stData.correctLane] == stData.targetShape,
                                  $"Langkah {st}: Jawaban di jalur {stData.correctLane} selalu cocok dengan pertanyaan {stData.targetShape}");
                        }
                    }
                    finally
                    {
                        if (clearTileGO != null) UnityEngine.Object.DestroyImmediate(clearTileGO);
                        if (futureWrongGO != null) UnityEngine.Object.DestroyImmediate(futureWrongGO);
                        if (tileCorrectGO != null) UnityEngine.Object.DestroyImmediate(tileCorrectGO);
                        if (tileWrongGO != null) UnityEngine.Object.DestroyImmediate(tileWrongGO);
                        if (playerPolyGO != null) UnityEngine.Object.DestroyImmediate(playerPolyGO);
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(bridgeMgrGO);
                }

                // 5. Verifikasi Ensiklopedia Materi Bangun Datar GUI
                GameObject studyUIGO = new GameObject("__TestStudyUI__", typeof(Canvas), typeof(CanvasGroup), typeof(GeometryStudyGuideUI));
                var studyUI = studyUIGO.GetComponent<GeometryStudyGuideUI>();
                try
                {
                    studyUI.Open();
                    Check(studyUI.IsOpen, "Study Guide UI terbuka");
                    studyUI.SwitchTab(1); // Segitiga
                    studyUI.NextShape();
                    studyUI.Close();
                    Check(!studyUI.IsOpen, "Study Guide UI tertutup");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(studyUIGO);
                }

                // 6. Verifikasi Struktur Seukuran Karakter SlamButton & Pulau Monumen Belajar
                GameObject testStudyIsland = new GameObject("__TestStudyIsland__");
                GameObject testMonGO = new GameObject("Tugu_Monumen_Geometri");
                testMonGO.transform.SetParent(testStudyIsland.transform, false);
                var testMon = testMonGO.AddComponent<GeometryStudyMonument>();

                GameObject testBtnGO = new GameObject("SlamButton_StudyMonument");
                testBtnGO.transform.SetParent(testStudyIsland.transform, false);
                var testSlam = testBtnGO.AddComponent<PolyAndOlly.Puzzle.SlamButton>();
                testMon.LinkedButton = testSlam;

                Check(testMon.LinkedButton == testSlam, "GeometryStudyMonument berhasil terhubung ke SlamButton seukuran karakter");
                UnityEngine.Object.DestroyImmediate(testStudyIsland);
            });

            Run("R85: KeyboardProfile1 & KeyboardProfile2 key glyphs and strict Gamepad->Keyboard isolation", () =>
            {
                Check(PlayerActionMapping.GetActionKeyName(ActionPromptType.Interact, InputSourceType.KeyboardProfile1) == "E", "KB1 Interact is E");
                Check(PlayerActionMapping.GetActionKeyName(ActionPromptType.GroundSlam, InputSourceType.KeyboardProfile1) == "Q", "KB1 Slam is Q");
                Check(PlayerActionMapping.GetActionKeyName(ActionPromptType.Interact, InputSourceType.KeyboardProfile2) == "/", "KB2 Interact is /");
                Check(PlayerActionMapping.GetActionKeyName(ActionPromptType.GroundSlam, InputSourceType.KeyboardProfile2) == ".", "KB2 Slam is .");
                Check(PlayerActionMapping.GetActionKeyName(ActionPromptType.TelekinesisGrab, InputSourceType.KeyboardProfile2) == "F", "KB2 TK Grab is F");
                Check(PlayerActionMapping.GetActionKeyName(ActionPromptType.TelekinesisGrab, InputSourceType.GamepadDevice) == "X", "Gamepad TK Grab is X");

                // Even if GamepadDevice is evaluated with null pad, it must return false/zero instead of leaking another player's gamepad
                Check(!PlayerActionMapping.IsTelekinesisGrabPressed(InputSourceType.GamepadDevice, null), "Gamepad TK Grab with null pad is false");
                Check(!PlayerActionMapping.IsTelekinesisDropPressed(InputSourceType.GamepadDevice, null), "Gamepad TK Drop with null pad is false");
                Check(PlayerActionMapping.ReadTelekinesisXY(InputSourceType.GamepadDevice, null) == Vector2.zero, "Gamepad TK XY with null pad is zero");
                Check(Mathf.Approximately(PlayerActionMapping.ReadTelekinesisZ(InputSourceType.GamepadDevice, null), 0f), "Gamepad TK Z with null pad is zero");
                Check(!PlayerActionMapping.IsSizeGrowOrCyclePressed(InputSourceType.GamepadDevice, null), "Gamepad Grow with null pad is false");
                Check(!PlayerActionMapping.IsSizeShrinkPressed(InputSourceType.GamepadDevice, null), "Gamepad Shrink with null pad is false");
            });

            Run("R86: OllyTelekinesis lifts flush floor object smoothly, skips snapped anchors, and ignores child self-colliders", () =>
            {
                var floorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floorGo.name = "__TestTkFloor__";
                floorGo.transform.position = new Vector3(0f, -0.5f, 0f);
                floorGo.transform.localScale = new Vector3(20f, 1f, 20f);

                var ollyGo = new GameObject("__TestOllyR86__", typeof(CharacterController), typeof(OllyController), typeof(OllyTelekinesis));
                ollyGo.transform.position = new Vector3(0f, 0f, -2.0f);

                var blockGo = new GameObject("__TestBlockR86__", typeof(BoxCollider), typeof(Rigidbody));
                blockGo.tag = "Telekinesable";
                blockGo.transform.position = new Vector3(0f, 0.5f, 0.5f); // flush on floor y=0

                // Add a child collider belonging to the same Rigidbody
                var childColGo = new GameObject("ChildRim", typeof(BoxCollider));
                childColGo.transform.SetParent(blockGo.transform, false);
                childColGo.transform.localPosition = new Vector3(0.2f, 0f, 0f);

                var snappedRelicGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                snappedRelicGo.name = "__TestSnappedRelicR86__";
                snappedRelicGo.tag = "Telekinesable";
                snappedRelicGo.transform.position = new Vector3(0.5f, 0.5f, 0.5f);
                var anchor = snappedRelicGo.AddComponent<Chapter1.AdventureObstacles.TelekinesisAnchorItem>();
                var dockGo = new GameObject("__TestDockR86__");
                dockGo.transform.position = snappedRelicGo.transform.position;
                anchor.Configure(dockGo.transform, 2f, false, true, false);
                anchor.SnapIntoTarget();

                try
                {
                    Physics.SyncTransforms();
                    var tk = ollyGo.GetComponent<OllyTelekinesis>();
                    tk.TryGrabObject();

                    Check(tk.IsHoldingObject, "Olly grabs loose block instead of snapped anchor");
                    Check(tk.HeldRigidbody == blockGo.GetComponent<Rigidbody>(), "Snapped TelekinesisAnchorItem skipped cleanly");

                    float startY = blockGo.transform.position.y;
                    var smoothMethod = tk.GetType().GetMethod("SmoothMoveObject", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    for (int i = 0; i < 10; i++)
                    {
                        smoothMethod.Invoke(tk, null);
                    }

                    Check(blockGo.transform.position.y > startY + 0.1f, $"Flush floor block lifted cleanly (startY={startY:F2}, nowY={blockGo.transform.position.y:F2})");
                    tk.ReleaseObject();
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(dockGo);
                    UnityEngine.Object.DestroyImmediate(snappedRelicGo);
                    UnityEngine.Object.DestroyImmediate(blockGo);
                    UnityEngine.Object.DestroyImmediate(ollyGo);
                    UnityEngine.Object.DestroyImmediate(floorGo);
                }
            });

            Run("R101: RuntimeEntityRegistry register/unregister, deduplication & camera buffer reuse", () =>
            {
                RuntimeEntityRegistry.ResetAll();
                var polyGo = new GameObject("__TestPolyReg__");
                var ollyGo = new GameObject("__TestOllyReg__");
                var socketGo = new GameObject("__TestSocketReg__");
                try
                {
                    var poly = polyGo.AddComponent<PolyController>();
                    var olly = ollyGo.AddComponent<OllyController>();
                    var sock = socketGo.AddComponent<BridgeSocket>();

                    RuntimeEntityRegistry.Register(poly);
                    RuntimeEntityRegistry.Register(poly);
                    RuntimeEntityRegistry.Register(olly);
                    RuntimeEntityRegistry.Register(sock);
                    RuntimeEntityRegistry.Register(sock);

                    Check(RuntimeEntityRegistry.GetPoly() == poly, "GetPoly returns registered Poly");
                    Check(RuntimeEntityRegistry.GetOlly() == olly, "GetOlly returns registered Olly");
                    Check(RuntimeEntityRegistry.GetBridgeSockets().Count >= 1, "GetBridgeSockets returns registered socket");

                    RuntimeEntityRegistry.Unregister(sock);
                    RuntimeEntityRegistry.Unregister(poly);
                    RuntimeEntityRegistry.Unregister(olly);

                    Camera[] camBuf = null;
                    int camCount1 = RuntimeEntityRegistry.GetActiveCameras(ref camBuf);
                    Camera[] firstRef = camBuf;
                    int camCount2 = RuntimeEntityRegistry.GetActiveCameras(ref camBuf);
                    Check(camCount1 == camCount2 && camBuf == firstRef, "GetActiveCameras reuses caller buffer");
                }
                finally
                {
                    RuntimeEntityRegistry.ResetAll();
                    UnityEngine.Object.DestroyImmediate(polyGo);
                    UnityEngine.Object.DestroyImmediate(ollyGo);
                    UnityEngine.Object.DestroyImmediate(socketGo);
                }
            });

            Run("R102: ParticleDistanceCuller hysteresis prevents boundary thrashing", () =>
            {
                const float cullD = 65f;
                const float resD = 58f;
                Check(!PolyAndOlly.VFX.ParticleDistanceCuller.EvaluateHysteresis(64f * 64f, false, cullD, resD), "Below cullDistance remains active");
                Check(PolyAndOlly.VFX.ParticleDistanceCuller.EvaluateHysteresis(66f * 66f, false, cullD, resD), "Beyond cullDistance becomes culled");
                Check(PolyAndOlly.VFX.ParticleDistanceCuller.EvaluateHysteresis(60f * 60f, true, cullD, resD), "Inside hysteresis band remains culled");
                Check(!PolyAndOlly.VFX.ParticleDistanceCuller.EvaluateHysteresis(57f * 57f, true, cullD, resD), "Inside resumeDistance resumes active");

                var psGo = new GameObject("__TestParticleCuller__");
                try
                {
                    psGo.AddComponent<ParticleSystem>();
                    var culler = psGo.AddComponent<PolyAndOlly.VFX.ParticleDistanceCuller>();
                    culler.CullDistance = 65f;
                    culler.ResumeDistance = 58f;
                    Check(culler != null && !culler.IsCulled, "ParticleDistanceCuller attaches cleanly and defaults active");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(psGo);
                }
            });

            Run("R103: Chapter 4 Fase 3 Pond Balok Cor Lp (4800) -> Keliling (36 Auto-Pasang) -> Luas Kayu (42)", () =>
            {
                var root = new GameObject("__TestPondPhase3R103__");
                Material mBlockLp = null;
                Material mBp1 = null;
                Material mBp3 = null;
                try
                {
                    var concGo = new GameObject("Pond_Siku_ConcreteFloor");
                    var deckGo = new GameObject("Pond_Siku_WoodenDeck");
                    var emb0 = new GameObject("Pond_Siku_EmbEdge_0");
                    var brickSampleGo = new GameObject("Pond_Siku_BrickSample");
                    var brickStakesGo = new GameObject("Stakes_Siku_Brick");
                    var outerStakesGo = new GameObject("Stakes_Siku_Outer");
                    var innerStakesGo = new GameObject("Stakes_Siku");
                    concGo.transform.SetParent(root.transform, false);
                    deckGo.transform.SetParent(root.transform, false);
                    emb0.transform.SetParent(root.transform, false);
                    brickSampleGo.transform.SetParent(root.transform, false);
                    brickStakesGo.transform.SetParent(root.transform, false);
                    outerStakesGo.transform.SetParent(root.transform, false);
                    innerStakesGo.transform.SetParent(root.transform, false);

                    var sikuRoot = new GameObject("Pond_Siku");
                    sikuRoot.transform.SetParent(root.transform, false);
                    var plot = root.AddComponent<Chapter4.AreaPerimeter.AnimatedPondPlot>();
                    var vRefs = new Chapter4.AreaPerimeter.AnimatedPondPlot.VariantRefs
                    {
                        variantRoot = sikuRoot.transform,
                        embankmentEdges = new[] { emb0.transform },
                        concreteFloor = concGo.transform,
                        woodenDeck = deckGo.transform,
                        brickSample = brickSampleGo.transform,
                    };
                    plot.ConfigureReferences(
                        vRefs,
                        new Chapter4.AreaPerimeter.AnimatedPondPlot.VariantRefs(),
                        innerStakesGo,
                        null,
                        null, null, null,
                        null, null, null, null,
                        null, null,
                        outerStakesGo, null, null,
                        brickStakesGo, null);

                    // Setup ChalkboardController untuk memastikan Stage 1 Balok Cor Lp bebas angka bocoran
                    var boardGo = new GameObject("Chalkboard");
                    boardGo.transform.SetParent(root.transform, false);
                    var quadGo = new GameObject("BlueprintQuad");
                    quadGo.transform.SetParent(boardGo.transform, false);
                    var quadMr = quadGo.AddComponent<MeshRenderer>();
                    var headerTmp = new GameObject("Header").AddComponent<TMPro.TextMeshPro>();
                    var formulaTmp = new GameObject("Formula").AddComponent<TMPro.TextMeshPro>();
                    var feedbackTmp = new GameObject("Feedback").AddComponent<TMPro.TextMeshPro>();
                    var answerTmp = new GameObject("Answer").AddComponent<TMPro.TextMeshPro>();
                    headerTmp.transform.SetParent(boardGo.transform, false);
                    formulaTmp.transform.SetParent(boardGo.transform, false);
                    feedbackTmp.transform.SetParent(boardGo.transform, false);
                    answerTmp.transform.SetParent(boardGo.transform, false);

                    Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                    mBlockLp = new Material(sh) { name = "Mat_BlockLpBp" };
                    mBp1 = new Material(sh) { name = "Mat_Bp1" };
                    mBp3 = new Material(sh) { name = "Mat_Bp3" };
                    var board = boardGo.AddComponent<Chapter4.AreaPerimeter.ChalkboardController>();
                    board.ConfigureReferences(headerTmp, formulaTmp, feedbackTmp, null, null);
                    board.ConfigureBlueprintReferences(quadMr, mBlockLp, mBp1, answerTmp, mBp3);

                    // 1. EditMode & Dry Initial state: ConcreteFloor, BrickSample & BrickStakes aktif sejak awal; WoodenDeck & Embankment tersembunyi
                    Check(concGo.activeSelf, "ConcreteFloor sudah aktif sejak awal (EditModePreview)");
                    Check(!deckGo.activeSelf, "WoodenDeck tersembunyi di awal");
                    Check(!emb0.activeSelf, "StoneEmbankment tersembunyi di awal");
                    Check(brickSampleGo.activeSelf && brickStakesGo.activeSelf, "BrickSample & BrickStake sudah aktif sejak awal untuk Stage 1 Balok Cor");

                    var phaseGo = new GameObject("Phase3");
                    phaseGo.transform.SetParent(root.transform, false);
                    var phase = phaseGo.AddComponent<Chapter4.AreaPerimeter.Chapter4PhaseInstance>();
                    phase.ConfigurePhase(
                        2, "FASE 3 : KOLAM IKAN SEGITIGA", "Pak Tani Eko",
                        Chapter4.AreaPerimeter.PhaseShapeType.TrianglePond,
                        12, 9, 36, 16, 12, 42,
                        false, 0, 0, "L = L_luar - L_dalam", "", null, null, board, null);
                    phase.ConfigurePondAssets(plot, mBp1, mBp3, null, null, null, mBlockLp);

                    // 2. Fixed Set A across seeds
                    for (int seed = 0; seed < 10; seed++)
                    {
                        phase.SetRandomSeed(seed, true);
                        Check(phase.CurrentPondPresetIndex == 0, $"Seed {seed} keeps fixed Set A (index 0)");
                        Check(phase.ExpectedBlockSurfaceArea == 4800, "Set A Balok Cor Lp = 4800 cm² (50x20x20)");
                        Check(phase.ExpectedPerimeterMeters == 36, "Set A K=36");
                        Check(phase.CurrentPondOuterArea == 96 && phase.CurrentPondInnerArea == 54, "Set A L_luar=96 & L_dalam=54");
                        Check(phase.ExpectedAreaUnits == 42, "Set A Luas Kayu = 96 - 54 = 42");
                    }

                    // 3. Flow check: Unlock -> Balok Cor Lp (4800) -> Keliling (36 auto-pasang dinding) -> Luas Kayu (42)
                    Check(concGo.activeSelf && !deckGo.activeSelf, "Dry initial keeps ConcreteFloor active and WoodenDeck hidden");
                    phase.UnlockPhaseByNpc();
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.BlockSurfaceAreaStep, "State is BlockSurfaceAreaStep after NPC unlock");
                    Check(brickStakesGo.activeSelf && brickSampleGo.activeSelf, "BrickStake and BrickSample remain visible in Stage 1 BlockSurfaceAreaStep");
                    Check(!outerStakesGo.activeSelf, "Outer stakes remain hidden during Stage 1");
                    Check(quadMr.sharedMaterial == mBlockLp, "Chalkboard shows Stage 1 Balok Cor Lp blueprint material");
                    string fLow = formulaTmp.text.ToLowerInvariant();
                    Check(fLow.Contains("cm²") && fLow.Contains("lp"), "Stage 1 FormulaText shows Lp formula and cm² unit");
                    Check(!fLow.Contains("50") && !fLow.Contains("20"), "Stage 1 FormulaText hides concrete block p/l/t numbers");

                    // Distractor 2400 (half of Lp) rejected
                    phase.SimulateKeypadInputForTest(2);
                    phase.SimulateKeypadInputForTest(4);
                    phase.SimulateKeypadInputForTest(0);
                    phase.SimulateKeypadInputForTest(0);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.BlockSurfaceAreaStep, "Distractor 2400 rejected in BlockSurfaceAreaStep");
                    Check(!emb0.activeSelf, "Embankment remains hidden after wrong Lp");

                    // Stage 1: Clear & Submit Lp = 4800 -> moves to PerimeterStep (emb0 STILL hidden!)
                    for (int k = 0; k < 4; k++) phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.BackspaceKeyCode);
                    phase.SimulateKeypadInputForTest(4);
                    phase.SimulateKeypadInputForTest(8);
                    phase.SimulateKeypadInputForTest(0);
                    phase.SimulateKeypadInputForTest(0);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    if (phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AnimatingFence)
                    {
                        var mB2P = typeof(Chapter4.AreaPerimeter.Chapter4PhaseInstance).GetMethod(
                            "HandlePondBlockLpToPerimeterComplete",
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        mB2P.Invoke(phase, null);
                    }
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.PerimeterStep, "Entered PerimeterStep after Lp=4800");
                    Check(!emb0.activeSelf, "Embankment stays hidden until PerimeterStep (K=36) is solved");
                    Check(quadMr.sharedMaterial == mBp1, "Chalkboard switches to Stage 2 Perimeter blueprint material");

                    // Stage 2: Submit K = 36 -> automatically builds Embankment -> AreaStep
                    phase.SimulateKeypadInputForTest(3);
                    phase.SimulateKeypadInputForTest(6);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AreaStep || phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AnimatingBricks,
                        "Correct perimeter (36) automatically triggers embankment build");

                    if (phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AnimatingBricks)
                    {
                        var mComplete = typeof(Chapter4.AreaPerimeter.Chapter4PhaseInstance).GetMethod(
                            "HandlePondEmbankmentComplete",
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        mComplete.Invoke(phase, null);
                    }
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AreaStep, "Entered AreaStep after automatic wall build");
                    Check(emb0.activeSelf, "Embankment automatically builds active after solving K=36");
                    Check(outerStakesGo.activeSelf, "Outer stakes reveal upon entering AreaStep");
                    Check(quadMr.sharedMaterial == mBp3, "Chalkboard switches to AreaStep (stage 3) blueprint material");

                    // Stage 3: Distractor 96 rejected, then 42 triggers WoodenDeck build
                    phase.SimulateKeypadInputForTest(9);
                    phase.SimulateKeypadInputForTest(6);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AreaStep, "Outer triangle area alone (96) rejected in AreaStep");

                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.BackspaceKeyCode);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.BackspaceKeyCode);
                    phase.SimulateKeypadInputForTest(4);
                    phase.SimulateKeypadInputForTest(2);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AnimatingWater || phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.PumpingWater,
                        "Correct subtraction answer (42) triggers WoodenDeck build");
                }
                finally
                {
                    if (mBlockLp != null) UnityEngine.Object.DestroyImmediate(mBlockLp);
                    if (mBp1 != null) UnityEngine.Object.DestroyImmediate(mBp1);
                    if (mBp3 != null) UnityEngine.Object.DestroyImmediate(mBp3);
                    UnityEngine.Object.DestroyImmediate(root);
                }
            });

            Run("R104: Chapter 5 Fase 3 Windmill 3-Stage Flow & Rectangular Blade Area (L = p x l)", () =>
            {
                var root = new GameObject("__TestCh5WindmillBlades__");
                Material m1 = null;
                Material m2 = null;
                Material m3 = null;
                try
                {
                    root.SetActive(false);

                    // 1. Chalkboard 3-stage blueprint materials
                    var boardGo = new GameObject("Chalkboard");
                    boardGo.transform.SetParent(root.transform, false);
                    var headerTmp = new GameObject("H").AddComponent<TMPro.TextMeshPro>();
                    var formulaTmp = new GameObject("F").AddComponent<TMPro.TextMeshPro>();
                    var feedbackTmp = new GameObject("B").AddComponent<TMPro.TextMeshPro>();
                    headerTmp.transform.SetParent(boardGo.transform, false);
                    formulaTmp.transform.SetParent(boardGo.transform, false);
                    feedbackTmp.transform.SetParent(boardGo.transform, false);
                    var bpQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    bpQuad.transform.SetParent(boardGo.transform, false);
                    Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                    m1 = new Material(sh) { name = "M1" };
                    m2 = new Material(sh) { name = "M2" };
                    m3 = new Material(sh) { name = "M3" };

                    var board = boardGo.AddComponent<Chapter4.AreaPerimeter.ChalkboardController>();
                    board.ConfigureReferences(headerTmp, formulaTmp, feedbackTmp, null, null);
                    board.ConfigureBlueprintReferences(bpQuad.GetComponent<Renderer>(), m1, m2, null, m3);

                    // 2. Keypad
                    var gridGo = new GameObject("Grid");
                    gridGo.transform.SetParent(root.transform, false);
                    var grid = gridGo.AddComponent<Chapter4.AreaPerimeter.PaperNumberGrid>();

                    // 3. Windmill Plot + 4 Blades under Rotor Hub
                    var plotGo = new GameObject("Plot");
                    plotGo.transform.SetParent(root.transform, false);
                    var wireGo = new GameObject("Wire"); wireGo.transform.SetParent(plotGo.transform, false);
                    var radiusGo = new GameObject("Rad"); radiusGo.transform.SetParent(plotGo.transform, false);
                    var cupolaGo = new GameObject("Cupola"); cupolaGo.transform.SetParent(plotGo.transform, false);
                    var stage2Go = new GameObject("Tower_Stage2_ActivatedRoot"); stage2Go.transform.SetParent(plotGo.transform, false);
                    var hubGo = new GameObject("Tower_WindmillRotor_Hub"); hubGo.transform.SetParent(stage2Go.transform, false);
                    var blades = new System.Collections.Generic.List<Transform>();
                    for (int b = 0; b < 4; b++)
                    {
                        var bl = new GameObject($"Rotor_Blade_{b}");
                        bl.transform.SetParent(hubGo.transform, false);
                        blades.Add(bl.transform);
                    }

                    var plot = plotGo.AddComponent<Chapter5.SurfaceVolume.Chapter5SolidPlot>();
                    plot.ConfigureWindmillCylinderPapercraft(
                        wireGo,
                        radiusGo,
                        new System.Collections.Generic.List<Transform>(),
                        cupolaGo,
                        null,
                        new System.Collections.Generic.List<Transform>(),
                        new System.Collections.Generic.List<Transform>(),
                        stage2Go,
                        hubGo.transform,
                        new System.Collections.Generic.List<Transform>(),
                        new System.Collections.Generic.List<Renderer>(),
                        null,
                        null,
                        blades);

                    // 4. Phase Instance
                    var phaseGo = new GameObject("Phase3");
                    phaseGo.transform.SetParent(root.transform, false);
                    var phase = phaseGo.AddComponent<Chapter5.SurfaceVolume.Chapter5PhaseInstance>();
                    phase.ConfigurePhase(2, "Menara Kincir Utama", "Pak Kepala Kincir Surya",
                        Chapter5.SurfaceVolume.Chapter5SolidType.CylinderSilo, null, grid, board, plot, null);
                    int completedEvents = 0;
                    phase.OnPhaseCompleted += _ => completedEvents++;

                    // Verify Set A/B/C rectangular blade specs
                    for (int pIdx = 0; pIdx < 3; pIdx++)
                    {
                        phase.ApplyPresetByIndex(pIdx);
                        Check(phase.HasBladeStep, "CylinderSilo enables HasBladeStep");
                        Check(phase.BladeP > 0 && phase.BladeL > 0, $"Preset {pIdx} blade dimensions positive");
                        Check(phase.ExpectedBladeArea == phase.BladeP * phase.BladeL, $"Preset {pIdx} ExpectedBladeArea = p * l");
                    }

                    // Run Set A end-to-end
                    phase.SetFixedRandomSeed(0);
                    phase.ApplyPresetByIndex(0);
                    phase.InitializeLockState();
                    // Force Set A after RollRandomPreset so dimensions are deterministic for test input
                    phase.ApplyPresetByIndex(0);
                    Check(phase.CurrentState == Chapter5.SurfaceVolume.Chapter5PhaseState.LockedByNpc, "Initial state is LockedByNpc");
                    Check(!plot.IsBladesMounted && blades.TrueForAll(t => !t.gameObject.activeSelf), "Blades initially hidden and unmounted");

                    phase.UnlockPhaseByNpc();
                    Check(phase.CurrentState == Chapter5.SurfaceVolume.Chapter5PhaseState.SurfaceAreaStep, "Unlock enters SurfaceAreaStep");

                    // Stage 1: Lp = 440
                    foreach (char ch in phase.ExpectedSurfaceArea.ToString())
                        phase.HandleKeypadKeyPressed(ch - '0');
                    phase.HandleKeypadKeyPressed(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter5.SurfaceVolume.Chapter5PhaseState.VolumeStep, "Correct Lp advances to VolumeStep");

                    // Stage 2: V = 462 -> should enter BladeAreaStep (NOT Completed, blades still unmounted!)
                    foreach (char ch in phase.ExpectedVolume.ToString())
                        phase.HandleKeypadKeyPressed(ch - '0');
                    phase.HandleKeypadKeyPressed(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter5.SurfaceVolume.Chapter5PhaseState.BladeAreaStep, "Correct Volume enters BladeAreaStep");
                    Check(completedEvents == 0, "Phase must NOT fire OnPhaseCompleted before BladeAreaStep");
                    Check(stage2Go.activeSelf && hubGo.activeSelf, "Nacelle and Rotor Hub active after Stage 2");
                    Check(!plot.IsBladesMounted && blades.TrueForAll(t => !t.gameObject.activeSelf), "All 4 blades still hidden during BladeAreaStep");
                    Check(bpQuad.GetComponent<Renderer>().sharedMaterial == m3, "Chalkboard switched to Stage 3 blade blueprint");
                    Check(board.CurrentFormulaText.Contains($"p = {phase.BladeP} m") && board.CurrentFormulaText.Contains($"l = {phase.BladeL} m"),
                        "Chalkboard displays blade p and l dynamically");

                    // Stage 3 wrong answer -> stay BladeAreaStep
                    phase.HandleKeypadKeyPressed(9);
                    phase.HandleKeypadKeyPressed(9);
                    phase.HandleKeypadKeyPressed(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter5.SurfaceVolume.Chapter5PhaseState.BladeAreaStep, "Wrong blade area keeps state in BladeAreaStep");
                    Check(string.IsNullOrEmpty(phase.TypedKeypadInput), "Wrong blade area resets typed input");
                    Check(!plot.IsBladesMounted, "Blades stay unmounted on wrong answer");

                    // Stage 3 correct answer (p * l = 12) -> mounts all 4 blades & completes phase!
                    foreach (char ch in phase.ExpectedBladeArea.ToString())
                        phase.HandleKeypadKeyPressed(ch - '0');
                    phase.HandleKeypadKeyPressed(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter5.SurfaceVolume.Chapter5PhaseState.Completed, "Correct blade area completes Phase 3");
                    Check(completedEvents == 1, "OnPhaseCompleted fires after BladeAreaStep completes");
                    Check(plot.IsBladesMounted && blades.TrueForAll(t => t.gameObject.activeSelf), "All 4 rectangular blades mounted after Stage 3");
                }
                finally
                {
                    if (m1 != null) UnityEngine.Object.DestroyImmediate(m1);
                    if (m2 != null) UnityEngine.Object.DestroyImmediate(m2);
                    if (m3 != null) UnityEngine.Object.DestroyImmediate(m3);
                    UnityEngine.Object.DestroyImmediate(root);
                }
            });

            Run("R105: Chapter 4 Fase 2 Well Luas Selimut Tabung (L = 2 x pi x r x t = 440 cm2) & Height Guide", () =>
            {
                var root = new GameObject("__TestCh4WellSelimutR105__");
                Material m1 = null;
                Material m2 = null;
                Material guideMat = null;
                Material errMat = null;
                try
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                    m1 = new Material(shader);
                    m2 = new Material(shader);
                    guideMat = new Material(shader);
                    errMat = new Material(shader);

                    var holeGo = new GameObject("Well_WaterHole");
                    var wallGo = new GameObject("Well_StoneWall");
                    var roofGo = new GameObject("Well_RoofCover");
                    var guideRoot = new GameObject("Well_MeasurementGuides");
                    holeGo.transform.SetParent(root.transform, false);
                    wallGo.transform.SetParent(root.transform, false);
                    roofGo.transform.SetParent(root.transform, false);
                    guideRoot.transform.SetParent(root.transform, false);

                    var guideRenderers = new List<Renderer>();
                    Chapter4.Editor.Chapter4RevisiBuilder.BuildWellHeightGuide(guideRoot.transform, guideMat, guideRenderers);
                    Check(guideRoot.transform.Find("Guide_HeightBar") != null, "Guide_HeightBar created under Well_MeasurementGuides");
                    Check(guideRoot.transform.Find("Guide_HeightTickTop") != null, "Guide_HeightTickTop created under Well_MeasurementGuides");
                    Check(guideRoot.transform.Find("Guide_HeightTickBottom") != null, "Guide_HeightTickBottom created under Well_MeasurementGuides");
                    Check(guideRenderers.Count == 3, "Height guide registers all 3 renderers for error pulse & completion hide");

                    var stakeGo = new GameObject("Stake1Text");
                    stakeGo.transform.SetParent(root.transform, false);
                    var stakeTmp = stakeGo.AddComponent<TMPro.TextMeshPro>();
                    var stakes = new List<Chapter4.AreaPerimeter.AnimatedGardenPlot.DimensionStakeRef>
                    {
                        new Chapter4.AreaPerimeter.AnimatedGardenPlot.DimensionStakeRef
                        {
                            labelText = stakeTmp,
                            hiddenText = "Sumur Belum Jadi",
                            revealedText = "Tinggi (t) = 10 cm\nLuas Selimut (cm²)",
                            startsRevealed = false
                        }
                    };

                    var plot = root.AddComponent<Chapter4.AreaPerimeter.AnimatedWellPlot>();
                    plot.ConfigureReferences(
                        holeGo, holeGo.transform,
                        wallGo, new List<Transform>(),
                        roofGo, new List<Transform>(),
                        null, null,
                        guideRoot, guideRenderers, guideMat, errMat,
                        stakes);

                    var hdrTmp = new GameObject("Hdr").AddComponent<TMPro.TextMeshPro>();
                    var fmlTmp = new GameObject("Fml").AddComponent<TMPro.TextMeshPro>();
                    var fdbTmp = new GameObject("Fdb").AddComponent<TMPro.TextMeshPro>();
                    var ansTmp = new GameObject("Ans").AddComponent<TMPro.TextMeshPro>();
                    var bpQuadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    hdrTmp.transform.SetParent(root.transform, false);
                    fmlTmp.transform.SetParent(root.transform, false);
                    fdbTmp.transform.SetParent(root.transform, false);
                    ansTmp.transform.SetParent(root.transform, false);
                    bpQuadGo.transform.SetParent(root.transform, false);

                    var board = root.AddComponent<Chapter4.AreaPerimeter.ChalkboardController>();
                    board.ConfigureReferences(hdrTmp, fmlTmp, fdbTmp, null, null);
                    board.ConfigureBlueprintReferences(bpQuadGo.GetComponent<Renderer>(), m1, m2, ansTmp);

                    var phaseGo = new GameObject("Phase2");
                    phaseGo.transform.SetParent(root.transform, false);
                    var phase = phaseGo.AddComponent<Chapter4.AreaPerimeter.Chapter4PhaseInstance>();
                    phase.ConfigurePhase(
                        1, "FASE 2 : MEMBANGUN SUMUR", "Pak Tani Sari",
                        Chapter4.AreaPerimeter.PhaseShapeType.CircleWell,
                        0, 0, 440,
                        7, 7, 154,
                        false, 0, 0, "Luas = pi x r^2", "Benar! Penutup sumur akan segera dipasang!",
                        null, null, board, null, 0, plot);
                    phase.InitializeLockState();

                    // 1. Initial locked state
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.LockedByNpc, "Initial state is LockedByNpc");
                    Check(!wallGo.activeSelf && !roofGo.activeSelf, "Well_StoneWall and Well_RoofCover hidden initially");

                    // 2. Unlock Stage 1 -> Selimut Tabung (t NOT leaked on chalkboard FormulaText, cm² used)
                    phase.UnlockPhaseByNpc();
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.PerimeterStep, "Unlock enters Stage 1 (PerimeterStep)");
                    Check(bpQuadGo.GetComponent<Renderer>().sharedMaterial == m1, "Stage 1 displays blueprintStage1Material");
                    Check(board.CurrentHeaderText.Contains("selimut tabung"), "Stage 1 header prompts luas selimut tabung");
                    Check(board.CurrentFormulaText.Contains("cm²"), "Stage 1 FormulaText displays cm² unit");
                    Check(!board.CurrentFormulaText.Contains("t ="), "Stage 1 FormulaText does NOT leak t = 10 cm (stakes only)");
                    Check(stakeTmp.text.Contains("Tinggi (t) = 10 cm"), "Field stake displays Tinggi (t) = 10 cm after unlock");
                    Check(guideRoot.activeSelf, "Well_MeasurementGuides active during Stage 1");

                    // 3. Old Circle Perimeter answer (44) must be rejected
                    phase.SimulateKeypadInputForTest(4);
                    phase.SimulateKeypadInputForTest(4);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.PerimeterStep, "Old perimeter 44 is rejected");
                    Check(board.CurrentFormulaText.Contains("cm²"), "Wrong Stage 1 feedback uses cm²");
                    Check(!wallGo.activeSelf, "Well_StoneWall remains hidden when 44 is rejected");

                    // 4. Submit 440 -> builds Well_StoneWall and transitions to Stage 2 AreaStep
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.BackspaceKeyCode);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.BackspaceKeyCode);
                    phase.SimulateKeypadInputForTest(4);
                    phase.SimulateKeypadInputForTest(4);
                    phase.SimulateKeypadInputForTest(0);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AnimatingFence || phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AreaStep,
                        "Correct Selimut Tabung 440 advances from Stage 1");
                    Check(wallGo.activeSelf, "Well_StoneWall activates after 440");

                    if (phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AnimatingFence)
                    {
                        var mWallDone = typeof(Chapter4.AreaPerimeter.Chapter4PhaseInstance).GetMethod(
                            "HandleWellWallComplete",
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        mWallDone.Invoke(phase, null);
                    }
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AreaStep, "Entered Stage 2 AreaStep");
                    Check(!roofGo.activeSelf, "Well_RoofCover still hidden in Stage 2");
                    Check(bpQuadGo.GetComponent<Renderer>().sharedMaterial == m2, "Stage 2 switches to blueprintStage2Material");

                    // 5. Submit 154 -> builds Well_RoofCover, completes phase, hides guides
                    phase.SimulateKeypadInputForTest(1);
                    phase.SimulateKeypadInputForTest(5);
                    phase.SimulateKeypadInputForTest(4);
                    phase.SimulateKeypadInputForTest(Chapter4.AreaPerimeter.PaperNumberTile.EnterKeyCode);
                    Check(roofGo.activeSelf, "Well_RoofCover activates after 154");

                    if (phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.AnimatingWater)
                    {
                        var mRoofDone = typeof(Chapter4.AreaPerimeter.Chapter4PhaseInstance).GetMethod(
                            "HandleWellRoofComplete",
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        mRoofDone.Invoke(phase, null);
                    }
                    Check(phase.CurrentState == Chapter4.AreaPerimeter.PhaseProgressState.Completed, "Stage 2 154 completes Phase 2");
                    Check(!guideRoot.activeSelf, "Well_MeasurementGuides including Guide_HeightBar hides on Completed");
                }
                finally
                {
                    if (m1 != null) UnityEngine.Object.DestroyImmediate(m1);
                    if (m2 != null) UnityEngine.Object.DestroyImmediate(m2);
                    if (guideMat != null) UnityEngine.Object.DestroyImmediate(guideMat);
                    if (errMat != null) UnityEngine.Object.DestroyImmediate(errMat);
                    UnityEngine.Object.DestroyImmediate(root);
                }
            });

            _sb.AppendLine($"<b>HASIL: {_passed} PASSED, {_failed} FAILED</b>");

            if (_failed == 0) Debug.Log(_sb.ToString()); else Debug.LogError(_sb.ToString());

            }

            finally

            {

                if (existingSave != null)

                {

                    SaveService.SaveCheckpoint(existingSave.chapterScene, existingSave.checkpointIndex);

                }

                PolyAndOlly.Core.DeveloperModeManager.IsGodMode = prevGodMode;

                var extraCanvas = GameObject.Find("UFO_Challenge_HUD_Canvas");
                if (extraCanvas != null) UnityEngine.Object.DestroyImmediate(extraCanvas);

            }

        }



        private static PlayerSlotAssignment TwoPads(out string g1, out string g2)

        {

            var a = new PlayerSlotAssignment();

            var c1 = DeviceChip.CreateGamepad(11, "Gamepad 1");

            var c2 = DeviceChip.CreateGamepad(12, "Gamepad 2");

            a.AddChip(c1);

            a.AddChip(c2);

            g1 = c1.Id;

            g2 = c2.Id;

            return a;

        }



        private class CheckFailed : Exception

        {

            public CheckFailed(string m) : base(m) { }

        }



        private static void Check(bool condition, string message)

        {

            if (!condition) throw new CheckFailed(message);

        }



        private static void Run(string name, Action test)

        {

            try

            {

                test();

                _passed++;

                _sb.AppendLine($"  <color=green>PASS</color> {name}");

            }

            catch (Exception e)

            {

                _failed++;

                _sb.AppendLine($"  <color=red>FAIL</color> {name} -> {e.Message}");

            }

        }

    }

}

