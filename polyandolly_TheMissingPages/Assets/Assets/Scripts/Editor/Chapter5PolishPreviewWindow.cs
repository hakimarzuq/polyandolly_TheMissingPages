using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter4.AreaPerimeter;
using Chapter5.Ending;
using Chapter5.SurfaceVolume;
using Chapter5.VacuumFinale;

namespace Chapter5.Editor
{
    /// <summary>
    /// Jendela Editor non-destruktif untuk menampilkan seluruh objek 3D tersembunyi & seluruh tulisan
    /// pada SC_Chapter5-Revisi.unity di Edit Mode agar mudah dirapikan secara manual tanpa mengganggu Play Mode
    /// dan tanpa menimpa perubahan posisi/rotasi/skala maupun editan teks manual milik pengguna.
    /// </summary>
    [InitializeOnLoad]
    public class Chapter5PolishPreviewWindow : EditorWindow
    {
        private static readonly string[] ChalkboardModeLabels =
        {
            "Terkunci",
            "Tahap 1",
            "Tahap 2",
            "Tahap 3",
            "Benar ✓",
            "Salah ✗"
        };

        private static int MapToolbarToPreviewMode(int toolbarIdx)
        {
            switch (toolbarIdx)
            {
                case 3: return 5; // Tahap 3 (Baling-Baling)
                case 4: return 3; // Benar ✓
                case 5: return 4; // Salah ✗
                default: return Mathf.Clamp(toolbarIdx, 0, 2);
            }
        }

        private static readonly string[] PresetLabels = { "Set A", "Set B", "Set C" };

        private const string DefaultDocxPath = @"F:\ollypolychat\Chapter5_Revisi_Daftar_Tulisan_Dan_Objek.docx";

        // Static guard untuk memastikan preview pose selang Vacuum selalu dikembalikan ke rest pose
        // serta editan langsung pada TextMeshPro papan tulis tersinkron sebelum Play Mode dimulai atau scene disimpan.
        private static Chapter5VacuumController s_PreviewedVacuum;
        private static Quaternion[] s_CapturedBoneRestRots;
        private static Vector3 s_CapturedSliderRestPos;
        private static bool s_HosePreviewActive;

        private Vector2 _scrollPos;
        private bool _showGuideFoldout = true;
        private bool _showWireframeOverlay;
        private int _globalChalkboardMode = 1; // Default Tahap 1 saat Preview All
        private int _globalPresetIdx = 0;
        private readonly bool[] _inlineTextFoldout = new bool[4];
        private bool _previewCablePowered = true;
        private bool _previewVacuumEffects = true;
        private bool _previewLoosePetals = false;
        private bool _previewEndingStage = true;
        private float _hosePitchPreview = 0f;
        private float _hoseYawPreview = 0f;

        static Chapter5PolishPreviewWindow()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorSceneManager.sceneSaving += OnSceneSaving;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                SyncAllPhaseTmpEdits(recordUndo: false);
                RestoreHoseRestPoseIfNeeded(logNotice: false);
            }
        }

        private static void OnSceneSaving(Scene scene, string path)
        {
            SyncAllPhaseTmpEdits(recordUndo: false);
            if (s_HosePreviewActive)
            {
                RestoreHoseRestPoseIfNeeded(logNotice: true);
            }
        }

        [MenuItem("Tools/Chapter5/Inspect & Polish Mode", priority = 10)]
        public static void OpenWindow()
        {
            var win = GetWindow<Chapter5PolishPreviewWindow>("Ch5 Inspect & Polish");
            win.minSize = new Vector2(410f, 560f);
            win.Show();
        }

        [MenuItem("Tools/Chapter5/Preview - Tampilkan Semua Objek & Tulisan (Edit Mode)", priority = 11)]
        public static void ShowAllEditModePreview()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Chapter 5 Inspect & Polish", "Hentikan Play Mode terlebih dahulu sebelum memakai preview Edit Mode.", "OK");
                return;
            }

            RestoreHoseRestPoseIfNeeded(logNotice: false);
            SyncAllPhaseTmpEdits(recordUndo: true);

            var phases = FindSortedPhases();
            foreach (var p in phases)
            {
                if (p == null) continue;
                Undo.RecordObject(p, "Tampilkan Preview Chapter 5");
                if (p.SolidPlot != null) p.SolidPlot.ApplyEditModeFullPreview(showWireframeAlso: false);
                p.ApplyEditModeChalkboardPreview(previewMode: 1, presetIndex: p.ActivePresetIndex, syncTmpBeforeApply: false);
                EditorUtility.SetDirty(p);
            }

            var cable = Object.FindAnyObjectByType<Chapter5VacuumPowerCable>(FindObjectsInactive.Include);
            if (cable != null) cable.ApplyEditModePreview(powered: true);

            var vacuum = Object.FindAnyObjectByType<Chapter5VacuumController>(FindObjectsInactive.Include);
            if (vacuum != null) vacuum.ApplyEditModeEffectsPreview(showSuctionEffects: true, showLoosePetals: false);

            var ending = Object.FindAnyObjectByType<VictoryEndingManager>(FindObjectsInactive.Include);
            if (ending != null) ending.ApplyEditModeStagePreview(visible: true);

            MarkActiveSceneDirty();
            SceneView.RepaintAll();
            Debug.Log("<color=cyan>[Chapter5Polish]</color> SEMUA objek 3D & papan tulis aktif telah ditampilkan di Edit Mode (editan teks manual tetap dipertahankan & aman saat Play Mode).");
        }

        [MenuItem("Tools/Chapter5/Preview - Kembalikan ke Tampilan Awal Gameplay", priority = 12)]
        public static void ResetToInitialGameplayLook()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Chapter 5 Inspect & Polish", "Hentikan Play Mode terlebih dahulu sebelum mereset tampilan Edit Mode.", "OK");
                return;
            }

            RestoreHoseRestPoseIfNeeded(logNotice: false);
            SyncAllPhaseTmpEdits(recordUndo: true);

            var phases = FindSortedPhases();
            foreach (var p in phases)
            {
                if (p == null) continue;
                Undo.RecordObject(p, "Kembalikan ke Tampilan Awal Gameplay");
                if (p.SolidPlot != null) p.SolidPlot.ResetToInitialWireframeState();
                p.ApplyEditModeChalkboardPreview(previewMode: 0, presetIndex: 0, syncTmpBeforeApply: false);
                EditorUtility.SetDirty(p);
            }

            var cable = Object.FindAnyObjectByType<Chapter5VacuumPowerCable>(FindObjectsInactive.Include);
            if (cable != null) cable.ApplyEditModePreview(powered: false);

            var vacuum = Object.FindAnyObjectByType<Chapter5VacuumController>(FindObjectsInactive.Include);
            if (vacuum != null) vacuum.ApplyEditModeEffectsPreview(showSuctionEffects: false, showLoosePetals: false);

            var ending = Object.FindAnyObjectByType<VictoryEndingManager>(FindObjectsInactive.Include);
            if (ending != null) ending.ApplyEditModeStagePreview(visible: false);

            MarkActiveSceneDirty();
            SceneView.RepaintAll();
            Debug.Log("<color=yellow>[Chapter5Polish]</color> Tampilan Edit Mode dikembalikan ke kondisi awal gameplay (wireframe, papan terkunci, buku & efek vacuum tersembunyi). Editan teks Anda tetap tersimpan aman di Phase_1..3_Manager.");
        }

        private void OnEnable()
        {
            var phases = FindSortedPhases();
            bool anyPopulated = false;
            foreach (var p in phases)
            {
                if (p == null) continue;
                if (p.PopulateDefaultEditableTextsIfEmpty())
                {
                    EditorUtility.SetDirty(p);
                    anyPopulated = true;
                }
            }

            if (phases.Length > 0 && phases[0] != null)
            {
                _globalPresetIdx = Mathf.Clamp(phases[0].ActivePresetIndex, 0, 2);
                if (phases[0].Chalkboard != null &&
                    (phases[0].Chalkboard.CurrentFormulaText == "Terkunci" || phases[0].Chalkboard.CurrentFormulaText == "TERKUNCI"))
                {
                    _globalChalkboardMode = 0;
                }
            }

            if (anyPopulated)
            {
                MarkActiveSceneDirty();
            }
        }

        private void OnDisable()
        {
            if (!EditorApplication.isPlaying)
            {
                SyncAllPhaseTmpEdits(recordUndo: false);
            }
            RestoreHoseRestPoseIfNeeded(logNotice: false);
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Chapter 5 Revisi — Inspect & Polish Mode", EditorStyles.boldLabel);

            _showGuideFoldout = EditorGUILayout.Foldout(_showGuideFoldout, "Panduan Cara Pakai (Edit Objek & Tulisan — Baca Dulu)", true, EditorStyles.foldoutHeader);
            if (_showGuideFoldout)
            {
                EditorGUILayout.HelpBox(
                    "1. Ubah POSISI / UKURAN FONT / WARNA TEKS:\n" +
                    "   Klik objek teksnya di Scene View (HeaderText, FormulaText, FeedbackText, StakeText_Front) lalu ubah Transform / Font Size / Color di Inspector. Gaya visual & posisi SELALU aman tidak pernah di-reset.\n\n" +
                    "2. Ubah ISI KALIMAT / RUMUS PAPAN TULIS:\n" +
                    "   • Cara A: Ketik langsung di Text Input TextMeshPro pada papan tulis yang sedang tampil (pakai {0} atau ... untuk posisi ketikan angka pemain).\n" +
                    "   • Cara B: Buka lipatan 'Edit Teks Papan Tulis' di bawah tiap pulau di jendela ini.\n" +
                    "   Keduanya OTOMATIS TERSINKRON dan TIDAK AKAN HILANG saat pindah Set A/B/C, ganti Tahap, Save, atau Play Mode!\n\n" +
                    "3. Fungsi Tombol Set A / Set B / Set C:\n" +
                    "   Hanya untuk menguji 3 variasi ANGKA PATOK 3D & kunci jawaban (mis. s = 4 / 5 / 7 m). Rumus & judul papan tulis dipakai bersama untuk Set A, B, dan C.\n\n" +
                    "4. Peringatan: JANGAN jalankan 'Tools > Chapter5 > Build All Chapter 5 Revisi' setelah mengedit manual!",
                    MessageType.Info);
            }

            if (EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Play Mode sedang berjalan. Hentikan Play Mode untuk memakai kontrol Edit Mode Preview.", MessageType.Warning);
                return;
            }

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            DrawGlobalControls();
            EditorGUILayout.Space(8f);
            DrawThreeIslandsSection();
            EditorGUILayout.Space(8f);
            DrawVacuumFinaleSection();
            EditorGUILayout.Space(8f);
            DrawQuickNavigationSection();

            EditorGUILayout.EndScrollView();
        }

        private void DrawGlobalControls()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("1. Aksi Global (1 Klik)", EditorStyles.boldLabel);

            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.55f, 0.95f, 0.65f);
            if (GUILayout.Button("Tampilkan SEMUA Objek & Tulisan (Edit Mode)", GUILayout.Height(32f)))
            {
                _globalChalkboardMode = 1;
                _previewCablePowered = true;
                _previewVacuumEffects = true;
                _previewEndingStage = true;
                _hosePitchPreview = 0f;
                _hoseYawPreview = 0f;
                ShowAllEditModePreview();
            }
            GUI.backgroundColor = prevBg;

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Kembalikan ke Tampilan Awal Gameplay", GUILayout.Height(24f)))
            {
                _globalChalkboardMode = 0;
                _previewCablePowered = false;
                _previewVacuumEffects = false;
                _previewLoosePetals = false;
                _previewEndingStage = false;
                _hosePitchPreview = 0f;
                _hoseYawPreview = 0f;
                ResetToInitialGameplayLook();
            }

            if (GUILayout.Button("Simpan Scene", GUILayout.Width(105f), GUILayout.Height(24f)))
            {
                SyncAllPhaseTmpEdits(recordUndo: false);
                RestoreHoseRestPoseIfNeeded(logNotice: false);
                _hosePitchPreview = 0f;
                _hoseYawPreview = 0f;
                EditorSceneManager.SaveOpenScenes();
            }
            EditorGUILayout.EndHorizontal();

            bool newWire = EditorGUILayout.ToggleLeft("Tampilkan Overlay Wireframe Kuning di atas bangunan jadi", _showWireframeOverlay);
            if (newWire != _showWireframeOverlay)
            {
                _showWireframeOverlay = newWire;
                foreach (var p in FindSortedPhases())
                {
                    if (p != null && p.SolidPlot != null)
                        p.SolidPlot.ApplyEditModeFullPreview(_showWireframeOverlay);
                }
                MarkActiveSceneDirty();
                SceneView.RepaintAll();
            }

            if (File.Exists(DefaultDocxPath))
            {
                if (GUILayout.Button("Buka Lokasi Daftar Tulisan & Objek (.docx)"))
                {
                    EditorUtility.RevealInFinder(DefaultDocxPath);
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawThreeIslandsSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("2. Tiga Pulau — Bangunan, Papan Tulis & Patok", EditorStyles.boldLabel);

            var phases = FindSortedPhases();
            if (phases.Length == 0)
            {
                EditorGUILayout.HelpBox("Tidak ditemukan Chapter5PhaseInstance di scene aktif. Pastikan SC_Chapter5-Revisi.unity sedang terbuka.", MessageType.Warning);
                EditorGUILayout.EndVertical();
                return;
            }

            EditorGUILayout.LabelField("Mode Semua Papan Tulis (Chalkboard_Phase1..3):", EditorStyles.miniBoldLabel);
            int nextMode = GUILayout.Toolbar(_globalChalkboardMode, ChalkboardModeLabels);
            if (nextMode != _globalChalkboardMode)
            {
                // Sinkronkan dulu editan langsung TMP sebelum berganti tahap/mode papan tulis!
                SyncAllPhaseTmpEdits(recordUndo: true);
                _globalChalkboardMode = nextMode;
                int mappedMode = MapToolbarToPreviewMode(_globalChalkboardMode);
                foreach (var p in phases)
                {
                    if (p == null) continue;
                    Undo.RecordObject(p, "Ganti Mode Preview Papan Tulis");
                    p.ApplyEditModeChalkboardPreview(mappedMode, _globalPresetIdx, syncTmpBeforeApply: false);
                    EditorUtility.SetDirty(p);
                }
                MarkActiveSceneDirty();
                SceneView.RepaintAll();
            }

            EditorGUILayout.Space(2f);
            EditorGUILayout.LabelField("Uji Variasi Angka Patok 3D & Kunci Jawaban (Set A / B / C — Tidak Menghapus Teks Anda):", EditorStyles.miniBoldLabel);
            int nextPreset = GUILayout.Toolbar(_globalPresetIdx, PresetLabels);
            if (nextPreset != _globalPresetIdx)
            {
                // Sinkronkan dulu editan langsung TMP supaya ketikan Anda di TMP tersimpan permanen sebelum Set B/C dirender!
                SyncAllPhaseTmpEdits(recordUndo: true);
                _globalPresetIdx = nextPreset;
                int mappedMode = MapToolbarToPreviewMode(_globalChalkboardMode);
                foreach (var p in phases)
                {
                    if (p == null) continue;
                    Undo.RecordObject(p, "Ganti Preset Angka Patok");
                    p.ApplyEditModeChalkboardPreview(mappedMode, _globalPresetIdx, syncTmpBeforeApply: false);
                    EditorUtility.SetDirty(p);
                }
                MarkActiveSceneDirty();
                SceneView.RepaintAll();
            }

            // Tampilkan ringkasan angka aktif per preset agar jelas fungsi Set A / B / C
            string summary = "";
            foreach (var p in phases)
            {
                if (p == null) continue;
                if (summary.Length > 0) summary += "  |  ";
                if (p.SolidType == Chapter5SolidType.Cube)
                    summary += $"P1: s={p.DimA}m (Lp={p.ExpectedSurfaceArea}, V={p.ExpectedVolume})";
                else if (p.SolidType == Chapter5SolidType.TriangularPrism)
                    summary += $"P2: a={p.DimA}, t={p.DimB}, s={p.DimC}, tp={p.DimH} (V={p.ExpectedVolume}, Lp={p.ExpectedSurfaceArea})";
                else if (p.SolidType == Chapter5SolidType.CylinderSilo)
                    summary += $"P3: r={p.DimA}, t={p.DimH} (Lp={p.ExpectedSurfaceArea}, V={p.ExpectedVolume}) | Bilah {p.BladeP}x{p.BladeL} (L={p.ExpectedBladeArea})";
            }
            if (!string.IsNullOrEmpty(summary))
            {
                EditorGUILayout.LabelField(summary, EditorStyles.wordWrappedMiniLabel);
            }

            EditorGUILayout.Space(4f);
            for (int i = 0; i < phases.Length; i++)
            {
                Chapter5PhaseInstance p = phases[i];
                if (p == null) continue;

                EditorGUILayout.BeginVertical("helpbox");
                EditorGUILayout.LabelField($"Pulau {p.PhaseIndex + 1}: {p.IslandTitle} ({p.SolidType})", EditorStyles.boldLabel);

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Wireframe"))
                {
                    p.SolidPlot?.ResetToInitialWireframeState();
                    MarkActiveSceneDirty();
                    SceneView.RepaintAll();
                }
                string stage1Label = p.SolidType == Chapter5SolidType.TriangularPrism ? "Tahap 1 (Kerangka+Isi)" : "Tahap 1 (Kulit)";
                if (GUILayout.Button(stage1Label))
                {
                    p.SolidPlot?.ApplyEditModeStage1Preview(_showWireframeOverlay);
                    MarkActiveSceneDirty();
                    SceneView.RepaintAll();
                }
                if (p.HasBladeStep && GUILayout.Button("Tahap 2 (Hub Kosong)"))
                {
                    p.SolidPlot?.ApplyEditModeStage2NoBladesPreview(_showWireframeOverlay);
                    MarkActiveSceneDirty();
                    SceneView.RepaintAll();
                }
                if (GUILayout.Button("Lengkap"))
                {
                    p.SolidPlot?.ApplyEditModeFullPreview(_showWireframeOverlay);
                    MarkActiveSceneDirty();
                    SceneView.RepaintAll();
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Pilih Plot")) FocusObject(p.SolidPlot);
                if (GUILayout.Button("Pilih Papan")) FocusObject(p.Chalkboard);
                if (GUILayout.Button("Pilih NPC")) FocusObject(p.PhaseNpc);
                if (GUILayout.Button("Inspector Teks")) FocusObject(p);
                EditorGUILayout.EndHorizontal();

                int foldIdx = Mathf.Clamp(i, 0, _inlineTextFoldout.Length - 1);
                _inlineTextFoldout[foldIdx] = EditorGUILayout.Foldout(_inlineTextFoldout[foldIdx], "Edit Teks Papan Tulis (Otomatis Sinkron)", true);
                if (_inlineTextFoldout[foldIdx])
                {
                    DrawInlinePhaseTextEditor(p);
                }

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawInlinePhaseTextEditor(Chapter5PhaseInstance phase)
        {
            if (phase == null) return;

            // Jika barusan mengedit langsung lewat TextMeshPro di Scene View, tarik dulu ke PhaseInstance
            if (phase.SyncManualTmpEditsIntoConfig())
            {
                EditorUtility.SetDirty(phase);
            }

            var so = new SerializedObject(phase);
            so.Update();

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(so.FindProperty("islandTitle"), new GUIContent("Judul Terkunci"));
            EditorGUILayout.PropertyField(so.FindProperty("customLockedFeedback"), new GUIContent("Feedback Terkunci"));
            EditorGUILayout.PropertyField(so.FindProperty("customStage1Header"), new GUIContent("Header Tahap 1"));
            EditorGUILayout.PropertyField(so.FindProperty("customStage1Formula"), new GUIContent("Rumus Tahap 1 ({0}=angka)"));
            EditorGUILayout.PropertyField(so.FindProperty("customStage2Header"), new GUIContent("Header Tahap 2"));
            EditorGUILayout.PropertyField(so.FindProperty("customStage2Formula"), new GUIContent("Rumus Tahap 2 ({0}=angka)"));
            if (phase.HasBladeStep)
            {
                EditorGUILayout.PropertyField(so.FindProperty("customStage3Header"), new GUIContent("Header Tahap 3"));
                EditorGUILayout.PropertyField(so.FindProperty("customStage3Formula"), new GUIContent("Rumus Tahap 3 ({1}=p, {2}=l, {0}=angka)"));
            }
            EditorGUILayout.PropertyField(so.FindProperty("customKeypadHint"), new GUIContent("Petunjuk Keypad"));
            EditorGUILayout.PropertyField(so.FindProperty("customWrongFeedback"), new GUIContent("Pesan Salah (✗)"));
            EditorGUILayout.PropertyField(so.FindProperty("customSurfaceAreaPraise"), new GUIContent("Pesan Benar Lp"));
            EditorGUILayout.PropertyField(so.FindProperty("customVolumePraise"), new GUIContent("Pesan Benar V"));
            if (phase.HasBladeStep)
            {
                EditorGUILayout.PropertyField(so.FindProperty("customBladePraise"), new GUIContent("Pesan Benar Baling"));
            }

            if (EditorGUI.EndChangeCheck())
            {
                so.ApplyModifiedProperties();
                phase.ApplyEditModeChalkboardPreview(MapToolbarToPreviewMode(_globalChalkboardMode), _globalPresetIdx, syncTmpBeforeApply: false);
                EditorUtility.SetDirty(phase);
                MarkActiveSceneDirty();
                SceneView.RepaintAll();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Terapkan ke Papan Tulis"))
            {
                phase.ApplyEditModeChalkboardPreview(MapToolbarToPreviewMode(_globalChalkboardMode), _globalPresetIdx, syncTmpBeforeApply: false);
                MarkActiveSceneDirty();
                SceneView.RepaintAll();
            }
            if (GUILayout.Button("Reset Teks Default Pulau Ini"))
            {
                Undo.RecordObject(phase, "Reset Teks Default Pulau");
                phase.ResetAllEditableTextsToDefault();
                phase.ApplyEditModeChalkboardPreview(MapToolbarToPreviewMode(_globalChalkboardMode), _globalPresetIdx, syncTmpBeforeApply: false);
                EditorUtility.SetDirty(phase);
                MarkActiveSceneDirty();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawVacuumFinaleSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("3. Klimaks Pulau 3 — Kabel, Vacuum, Pohon & Ending", EditorStyles.boldLabel);

            var cable = Object.FindAnyObjectByType<Chapter5VacuumPowerCable>(FindObjectsInactive.Include);
            var vacuum = Object.FindAnyObjectByType<Chapter5VacuumController>(FindObjectsInactive.Include);
            var ending = Object.FindAnyObjectByType<VictoryEndingManager>(FindObjectsInactive.Include);

            bool nextCable = EditorGUILayout.ToggleLeft("Kabel Daya Bertenaga + 4 Bola Energi (PowerPulse_Orb)", _previewCablePowered);
            if (nextCable != _previewCablePowered)
            {
                _previewCablePowered = nextCable;
                cable?.ApplyEditModePreview(_previewCablePowered);
                MarkActiveSceneDirty();
                SceneView.RepaintAll();
            }

            bool nextFx = EditorGUILayout.ToggleLeft("Efek Vacuum (Kerucut Angin + Cincin Bidik + Cahaya Moncong)", _previewVacuumEffects);
            bool nextPetals = EditorGUILayout.ToggleLeft("Intip 4 Template Kelopak Lepas Pohon (Tree_LoosePetal_*)", _previewLoosePetals);
            if (nextFx != _previewVacuumEffects || nextPetals != _previewLoosePetals)
            {
                _previewVacuumEffects = nextFx;
                _previewLoosePetals = nextPetals;
                vacuum?.ApplyEditModeEffectsPreview(_previewVacuumEffects, _previewLoosePetals);
                MarkActiveSceneDirty();
                SceneView.RepaintAll();
            }

            bool nextEnding = EditorGUILayout.ToggleLeft("Panggung Ending (Buku Raksasa + Halaman Emas + Spotlight)", _previewEndingStage);
            if (nextEnding != _previewEndingStage)
            {
                _previewEndingStage = nextEnding;
                ending?.ApplyEditModeStagePreview(_previewEndingStage);
                MarkActiveSceneDirty();
                SceneView.RepaintAll();
            }

            if (vacuum != null)
            {
                EditorGUILayout.Space(4f);
                EditorGUILayout.LabelField("Preview Pose Selang 16-Bone (Otomatis Reset saat Play / Save):", EditorStyles.miniBoldLabel);

                float newPitch = EditorGUILayout.Slider("Pitch (P1 Slider Naik/Turun)", _hosePitchPreview, 0f, 1f);
                float newYaw = EditorGUILayout.Slider("Yaw (P2 Selang Kiri/Kanan)", _hoseYawPreview, -1f, 1f);

                if (!Mathf.Approximately(newPitch, _hosePitchPreview) || !Mathf.Approximately(newYaw, _hoseYawPreview))
                {
                    if (!s_HosePreviewActive || s_PreviewedVacuum != vacuum)
                    {
                        RestoreHoseRestPoseIfNeeded(logNotice: false);
                        vacuum.CaptureEditModeRestPose(out s_CapturedBoneRestRots, out s_CapturedSliderRestPos);
                        s_PreviewedVacuum = vacuum;
                        s_HosePreviewActive = true;
                    }

                    _hosePitchPreview = newPitch;
                    _hoseYawPreview = newYaw;
                    vacuum.ApplyEditModeHosePreview(_hosePitchPreview, _hoseYawPreview, s_CapturedBoneRestRots, s_CapturedSliderRestPos);
                    SceneView.RepaintAll();
                }

                if (s_HosePreviewActive)
                {
                    if (GUILayout.Button("Reset Pose Selang ke Lantai (Rest Pose)"))
                    {
                        RestoreHoseRestPoseIfNeeded(logNotice: false);
                        _hosePitchPreview = 0f;
                        _hoseYawPreview = 0f;
                        SceneView.RepaintAll();
                    }
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawQuickNavigationSection()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("4. Navigasi Cepat Objek 3D & Komponen Teks", EditorStyles.boldLabel);

            DrawNavRow("Kantor Pos (Pulau 1)", "Island1_PosOffice_Building", "Jembatan 1 -> 2", "Bridge_1to2_Folding");
            DrawNavRow("Jembatan 2 -> 3", "Bridge_2to3_Ascending", "Kabel Daya Kincir", "Windmill_To_Vacuum_PowerCable");
            DrawNavRow("Mesin Vacuum (Teks HUD)", "Finale_CardboardVacuum", "Tombol Slam (Teks)", "Vacuum_PowerSlamButton_Host");
            DrawNavRow("Pohon Raksasa", "Finale_GiantPapercraftTree", "Kertas Ajaib (Teks)", "Sobekan_Kertas_Keramat");
            DrawNavRow("Buku Raksasa Ending", "GiantStorybook_TheMissingPages", "Kamera Cutscene Ending", "EndingCutscene_CamAnchor");
            DrawNavRow("Manager Ending (Teks)", "Finale_Vacuum_And_GiantTree", "Latar Bukit Kincir", "Background_WindmillHills");

            EditorGUILayout.EndVertical();
        }

        private static void DrawNavRow(string labelA, string objectNameA, string labelB, string objectNameB)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(labelA)) FocusObjectByName(objectNameA);
            if (GUILayout.Button(labelB)) FocusObjectByName(objectNameB);
            EditorGUILayout.EndHorizontal();
        }

        private static void FocusObject(Component comp)
        {
            if (comp == null) return;
            Selection.activeGameObject = comp.gameObject;
            EditorGUIUtility.PingObject(comp.gameObject);
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.FrameSelected();
            }
        }

        private static void FocusObjectByName(string goName)
        {
            GameObject target = FindSceneObjectByName(goName);
            if (target == null)
            {
                Debug.LogWarning($"[Chapter5Polish] Objek '{goName}' tidak ditemukan di scene aktif.");
                return;
            }
            Selection.activeGameObject = target;
            EditorGUIUtility.PingObject(target);
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.FrameSelected();
            }
        }

        private static GameObject FindSceneObjectByName(string targetName)
        {
            Scene active = SceneManager.GetActiveScene();
            if (!active.IsValid()) return null;
            foreach (GameObject root in active.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name == targetName)
                        return t.gameObject;
                }
            }
            return null;
        }

        private static Chapter5PhaseInstance[] FindSortedPhases()
        {
            var phases = Object.FindObjectsByType<Chapter5PhaseInstance>(FindObjectsInactive.Include);
            System.Array.Sort(phases, (a, b) => a.PhaseIndex.CompareTo(b.PhaseIndex));
            return phases;
        }

        private static void SyncAllPhaseTmpEdits(bool recordUndo)
        {
            var phases = FindSortedPhases();
            bool anyChanged = false;
            foreach (var p in phases)
            {
                if (p == null) continue;
                if (recordUndo) Undo.RecordObject(p, "Sinkronkan Edit Teks TMP Papan Tulis");
                if (p.SyncManualTmpEditsIntoConfig())
                {
                    EditorUtility.SetDirty(p);
                    anyChanged = true;
                }
            }
            if (anyChanged) MarkActiveSceneDirty();
        }

        private static void RestoreHoseRestPoseIfNeeded(bool logNotice)
        {
            if (!s_HosePreviewActive) return;
            if (s_PreviewedVacuum != null && s_CapturedBoneRestRots != null)
            {
                s_PreviewedVacuum.RestoreEditModeHoseRestPose(s_CapturedBoneRestRots, s_CapturedSliderRestPos);
                if (logNotice)
                {
                    Debug.Log("<color=cyan>[Chapter5Polish]</color> Pose preview selang Vacuum otomatis dikembalikan ke rest pose lantai sebelum menyimpan scene agar kalibrasi Play Mode tetap akurat.");
                }
            }
            s_HosePreviewActive = false;
            s_PreviewedVacuum = null;
            s_CapturedBoneRestRots = null;
        }

        private static void MarkActiveSceneDirty()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(active);
            }
        }
    }
}
