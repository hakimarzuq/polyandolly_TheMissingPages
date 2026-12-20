using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Studio-grade automated Unity Audio setup & wiring tool:
    /// 1. Configures import settings on all WAV assets under Assets/Audio/
    /// 2. Builds PolyAndOllyAudioMixer.mixer with Master, MusicDuck (Sidechain), Music (LPF Pause snapshot),
    ///    SFX (Player/World/Ambience), UI, and Fanfare (Send -> MusicDuck)
    /// 3. Generates SoundEventSO assets & populates Resources/Audio/AudioLibrary.asset
    /// 4. Wires Poly/Olly prefabs, shared prefabs, and all 120+ AudioClip/AudioSource slots across all Build Settings scenes
    /// </summary>
    public static class AudioSetupAndWiringTool
    {
        private const string AudioRoot = "Assets/Audio";
        private const string MixerPath = "Assets/Audio/Mixers/PolyAndOllyAudioMixer.mixer";
        private const string EventsRoot = "Assets/Audio/Events";
        private const string LibraryPath = "Assets/Resources/Audio/AudioLibrary.asset";

        [MenuItem("Poly & Olly/Audio/1. Full Audio Setup, Mixer & Wire All Scenes")]
        public static void RunFullAudioSetupAndWiring()
        {
            AssetDatabase.Refresh();
            ConfigureAudioImporters();
            var lib = BuildMixerAndLibrary();
            WireAllPrefabs(lib);
            WireAllBuildScenes(lib);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            AuditAllScenesAndPrefabs();
        }

        public static AudioLibrarySO BuildMixerAndLibrary()
        {
            var mixerInfo = BuildOrUpdateAudioMixer();
            var library = BuildSoundEventsAndLibrary(mixerInfo);
            AssetDatabase.SaveAssets();
            return library;
        }

        public static string WirePrefabsAndGetSummary()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(LibraryPath);
            if (lib == null) lib = BuildMixerAndLibrary();
            WireAllPrefabs(lib);
            AssetDatabase.SaveAssets();
            return "Prefabs wired OK";
        }

        public static string WireSceneByPath(string scenePath)
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(LibraryPath);
            if (lib == null) return "Library missing!";
            Scene sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            bool anyChanged = false;
            foreach (var root in sc.GetRootGameObjects())
            {
                if (WireHierarchy(root, lib, isPlayerPrefab: false))
                {
                    anyChanged = true;
                }
            }
            if (anyChanged)
            {
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }
            return $"{scenePath} -> changed={anyChanged}";
        }

        [MenuItem("Poly & Olly/Audio/2. Audit Audio Slots & Mixer Routing")]
        public static void AuditAllScenesAndPrefabs()
        {
            Debug.Log(AuditAndReturnSummary());
        }

        public static string AuditAndReturnSummary()
        {
            var sb = new StringBuilder();
            int missingClips = 0;
            int unroutedSources = 0;

            string[] prefabPaths = {
                "Assets/Assets/Prefabs/Characters/Poly_Player.prefab",
                "Assets/Assets/Prefabs/Characters/Olly_Player.prefab",
                "Assets/Resources/Prefabs/Poly_Player.prefab",
                "Assets/Resources/Prefabs/Olly_Player.prefab",
                "Assets/Assets/Prefabs/SlamButton_Floor.prefab",
                "Assets/Assets/Prefabs/SimpleCheckpoint.prefab",
                "Assets/Assets/Prefabs/Obstacles/Obstacle_BouncyPad.prefab"
            };

            foreach (var pp in prefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pp);
                if (prefab == null) continue;
                AuditGameObjectHierarchy(prefab, pp, ref missingClips, ref unroutedSources, sb);
            }

            string originalScene = SceneManager.GetActiveScene().path;
            foreach (var bs in EditorBuildSettings.scenes)
            {
                if (!bs.enabled || string.IsNullOrEmpty(bs.path)) continue;
                if (bs.path.Contains("Backdrop3D")) continue;
                var sc = EditorSceneManager.OpenScene(bs.path, OpenSceneMode.Single);
                foreach (var root in sc.GetRootGameObjects())
                {
                    AuditGameObjectHierarchy(root, bs.path, ref missingClips, ref unroutedSources, sb);
                }
            }
            if (!string.IsNullOrEmpty(originalScene) && File.Exists(originalScene))
            {
                EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
            }

            return $"[AudioAudit] Missing mapped AudioClip slots: {missingClips} | Unrouted AudioSources: {unroutedSources}\n{sb}";
        }

        private static void AuditGameObjectHierarchy(GameObject root, string context, ref int missingClips, ref int unroutedSources, StringBuilder sb)
        {
            foreach (var src in root.GetComponentsInChildren<AudioSource>(true))
            {
                if (src.outputAudioMixerGroup == null)
                {
                    unroutedSources++;
                    sb.AppendLine($"  UNROUTED AudioSource: {context} -> {GetPath(src.transform)}");
                }
            }

            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                var map = GetClipMappingForType(mb.GetType().Name);
                if (map == null) continue;

                var so = new SerializedObject(mb);
                foreach (var kv in map)
                {
                    var prop = so.FindProperty(kv.Key);
                    if (prop != null && prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null)
                    {
                        missingClips++;
                        sb.AppendLine($"  EMPTY CLIP: {context} -> {GetPath(mb.transform)} ({mb.GetType().Name}.{kv.Key})");
                    }
                }
            }
        }

        // -------------------------------------------------------------------
        // 1. Audio Import Settings
        // -------------------------------------------------------------------

        public static void ConfigureAudioImporters()
        {
            ConfigureAudioImportersBatch(0, int.MaxValue);
        }

        public static string ConfigureAudioImportersBatch(int startIndex, int count)
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot });
            int updated = 0;
            int end = Mathf.Min(guids.Length, startIndex + count);

            for (int i = startIndex; i < end; i++)
            {
                string guid = guids[i];
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) continue;
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;

                if (path.Contains("/SFX/VFX/")) continue;

                bool isMusicOrAmb = path.Contains("/BGM/") || path.Contains("/Ambience/");
                bool isUi = path.Contains("/SFX/UI/");
                bool isLoop = path.EndsWith("Loop.wav", StringComparison.OrdinalIgnoreCase);
                bool isStereoSfx = isUi || path.Contains("Fanfare") || path.Contains("Transition") || path.Contains("MissingPage") || path.Contains("Checkpoint_Activate") || path.Contains("SFX_StudyBook");

                AudioImporterSampleSettings settings = imp.defaultSampleSettings;
                AudioClipLoadType targetLoadType = isMusicOrAmb
                    ? AudioClipLoadType.Streaming
                    : (isLoop || path.Contains("Fanfare") || path.Contains("GrandVictory")
                        ? AudioClipLoadType.CompressedInMemory
                        : AudioClipLoadType.DecompressOnLoad);
                float targetQuality = isMusicOrAmb ? 0.78f : 0.85f;
                bool targetMono = isMusicOrAmb ? false : !isStereoSfx;
                bool targetBg = isMusicOrAmb;

                if (settings.compressionFormat == AudioCompressionFormat.Vorbis &&
                    settings.loadType == targetLoadType &&
                    Mathf.Abs(settings.quality - targetQuality) < 0.02f &&
                    imp.forceToMono == targetMono &&
                    imp.loadInBackground == targetBg)
                {
                    continue;
                }

                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.loadType = targetLoadType;
                settings.quality = targetQuality;
                imp.forceToMono = targetMono;
                imp.loadInBackground = targetBg;

                imp.defaultSampleSettings = settings;
                imp.SaveAndReimport();
                updated++;
            }
            Debug.Log($"[AudioSetup] Configured AudioImporter settings on {updated} WAV clips ({startIndex}..{end} / {guids.Length}).");
            return $"Configured {updated} / {guids.Length}";
        }

        // -------------------------------------------------------------------
        // 2. AudioMixer Construction via UnityEditor.Audio Reflection
        // -------------------------------------------------------------------

        private class MixerSetupResult
        {
            public AudioMixer mixer;
            public AudioMixerGroup master, musicDuck, music, sfx, sfxPlayer, sfxWorld, sfxAmbience, ui, fanfare;
            public AudioMixerSnapshot gameplaySnap, pausedSnap;
        }

        private static MixerSetupResult BuildOrUpdateAudioMixer()
        {
            EnsureFolder(Path.GetDirectoryName(MixerPath));

            // Recreate cleanly so structure, exposed params, and snapshots are deterministic
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null)
            {
                AssetDatabase.DeleteAsset(MixerPath);
            }

            Assembly edAsm = typeof(UnityEditor.Editor).Assembly;
            Type tController = edAsm.GetType("UnityEditor.Audio.AudioMixerController");
            Type tGroup = edAsm.GetType("UnityEditor.Audio.AudioMixerGroupController");
            Type tEffect = edAsm.GetType("UnityEditor.Audio.AudioMixerEffectController");
            Type tSnap = edAsm.GetType("UnityEditor.Audio.AudioMixerSnapshotController");
            Type tGroupPath = edAsm.GetType("UnityEditor.Audio.AudioGroupParameterPath");

            MethodInfo mCreateAtPath = tController.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.Static);
            object ctrlObj = mCreateAtPath.Invoke(null, new object[] { MixerPath });
            AudioMixer mixer = ctrlObj as AudioMixer;

            const BindingFlags InstFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            PropertyInfo pMasterGroup = tController.GetProperty("masterGroup", InstFlags);
            PropertyInfo pStartSnap = tController.GetProperty("startSnapshot", InstFlags);
            PropertyInfo pTargetSnap = tController.GetProperty("TargetSnapshot", InstFlags);
            PropertyInfo pSnapshots = tController.GetProperty("snapshots", InstFlags);
            PropertyInfo pExposed = tController.GetProperty("exposedParameters", InstFlags);

            MethodInfo mCreateGroup = tController.GetMethod("CreateNewGroup", InstFlags);
            MethodInfo mAddChild = tController.GetMethod("AddChildToParent", InstFlags);
            MethodInfo mAddSubAsset = tController.GetMethod("AddNewSubAsset", InstFlags);
            MethodInfo mAddExposed = tController.GetMethod("AddExposedParameter", InstFlags);
            MethodInfo mCloneSnap = tController.GetMethod("CloneNewSnapshotFromTarget", InstFlags);

            object gMaster = pMasterGroup.GetValue(ctrlObj);
            object gameplaySnapObj = pStartSnap.GetValue(ctrlObj);
            if (gameplaySnapObj != null)
            {
                ((UnityEngine.Object)gameplaySnapObj).name = "Gameplay";
                pTargetSnap.SetValue(ctrlObj, gameplaySnapObj);
            }

            object CreateGroup(string name, object parent)
            {
                object g = mCreateGroup.Invoke(ctrlObj, new object[] { name, false });
                mAddChild.Invoke(ctrlObj, new object[] { g, parent });
                return g;
            }

            object gMusicDuck = CreateGroup("MusicDuck", gMaster);
            object gMusic = CreateGroup("Music", gMusicDuck);
            object gSfx = CreateGroup("SFX", gMaster);
            object gSfxPlayer = CreateGroup("SFX_Player", gSfx);
            object gSfxWorld = CreateGroup("SFX_World", gSfx);
            object gSfxAmbience = CreateGroup("SFX_Ambience", gSfx);
            object gUi = CreateGroup("UI", gSfx);
            object gFanfare = CreateGroup("Fanfare", gSfx);

            // Helper to insert an effect on a group
            MethodInfo mInsertEff = tGroup.GetMethod("InsertEffect", InstFlags);
            MethodInfo mEffPrealloc = tEffect.GetMethod("PreallocateGUIDs", InstFlags);
            PropertyInfo pEffSendTarget = tEffect.GetProperty("sendTarget", InstFlags);
            MethodInfo mEffSetParam = tEffect.GetMethod("SetValueForParameter", InstFlags);
            MethodInfo mEffSetMix = tEffect.GetMethod("SetValueForMixLevel", InstFlags);
            MethodInfo mGrpSetVol = tGroup.GetMethod("SetValueForVolume", InstFlags);

            object AddEffect(object group, string effectName, int index)
            {
                object eff = Activator.CreateInstance(tEffect, new object[] { effectName });
                mEffPrealloc.Invoke(eff, null);
                mAddSubAsset.Invoke(ctrlObj, new object[] { eff, false });
                mInsertEff.Invoke(group, new object[] { eff, index });
                return eff;
            }

            // Master safety Compressor (-2 dB threshold, fast attack)
            object effComp = AddEffect(gMaster, "Compressor", 1);
            mEffSetParam.Invoke(effComp, new object[] { ctrlObj, gameplaySnapObj, "Threshold", -2.0f });
            mEffSetParam.Invoke(effComp, new object[] { ctrlObj, gameplaySnapObj, "Attack", 10.0f });
            mEffSetParam.Invoke(effComp, new object[] { ctrlObj, gameplaySnapObj, "Release", 120.0f });
            mEffSetParam.Invoke(effComp, new object[] { ctrlObj, gameplaySnapObj, "Make up gain", 0.0f });

            // Gameplay bus balance: duck Music -5 dB and boost World/Player/Fanfare/UI clarity
            mGrpSetVol.Invoke(gMusicDuck, new object[] { ctrlObj, gameplaySnapObj, -5.0f });
            mGrpSetVol.Invoke(gSfxWorld, new object[] { ctrlObj, gameplaySnapObj, 3.0f });
            mGrpSetVol.Invoke(gSfxPlayer, new object[] { ctrlObj, gameplaySnapObj, 2.5f });
            mGrpSetVol.Invoke(gFanfare, new object[] { ctrlObj, gameplaySnapObj, 2.0f });
            mGrpSetVol.Invoke(gUi, new object[] { ctrlObj, gameplaySnapObj, 0.5f });
            mGrpSetVol.Invoke(gSfxAmbience, new object[] { ctrlObj, gameplaySnapObj, -3.0f });

            // MusicDuck: Duck Volume sidechained from both Fanfare and SFX_World
            object effDuck = AddEffect(gMusicDuck, "Duck Volume", 1);
            mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, gameplaySnapObj, "Threshold", -20.0f });
            mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, gameplaySnapObj, "Ratio", 2.8f });
            mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, gameplaySnapObj, "Attack Time", 0.012f });
            mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, gameplaySnapObj, "Release Time", 0.35f });
            mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, gameplaySnapObj, "Knee", 8.0f });
            mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, gameplaySnapObj, "Sidechain Mix", 1.0f });

            object effSend = AddEffect(gFanfare, "Send", 1);
            pEffSendTarget.SetValue(effSend, effDuck);
            mEffSetMix.Invoke(effSend, new object[] { ctrlObj, gameplaySnapObj, 0.0f });

            object effWorldSend = AddEffect(gSfxWorld, "Send", 1);
            pEffSendTarget.SetValue(effWorldSend, effDuck);
            mEffSetMix.Invoke(effWorldSend, new object[] { ctrlObj, gameplaySnapObj, -7.0f });

            // Music: Lowpass Simple (22000 Hz in Gameplay, 850 Hz in Paused)
            object effLpf = AddEffect(gMusic, "Lowpass Simple", 1);
            mEffSetParam.Invoke(effLpf, new object[] { ctrlObj, gameplaySnapObj, "Cutoff freq", 22000.0f });

            // Clone Paused Snapshot and apply LowPass + clear UI emphasis
            mCloneSnap.Invoke(ctrlObj, new object[] { false });
            Array snaps = pSnapshots.GetValue(ctrlObj) as Array;
            object pausedSnapObj = null;
            if (snaps != null && snaps.Length >= 2)
            {
                pausedSnapObj = snaps.GetValue(snaps.Length - 1);
                ((UnityEngine.Object)pausedSnapObj).name = "Paused";
                mEffSetParam.Invoke(effLpf, new object[] { ctrlObj, pausedSnapObj, "Cutoff freq", 850.0f });
                // Attenuate MusicDuck (not Music, so player's MusicVolume slider stays intact!)
                mGrpSetVol.Invoke(gMusicDuck, new object[] { ctrlObj, pausedSnapObj, -11.0f });
                mGrpSetVol.Invoke(gSfxWorld, new object[] { ctrlObj, pausedSnapObj, -8.0f });
                mGrpSetVol.Invoke(gSfxPlayer, new object[] { ctrlObj, pausedSnapObj, -6.0f });
                mGrpSetVol.Invoke(gSfxAmbience, new object[] { ctrlObj, pausedSnapObj, -10.0f });
                mGrpSetVol.Invoke(gFanfare, new object[] { ctrlObj, pausedSnapObj, 2.0f });
                mGrpSetVol.Invoke(gUi, new object[] { ctrlObj, pausedSnapObj, 0.5f });
                // Copy Master comp / Duck params cleanly
                mEffSetParam.Invoke(effComp, new object[] { ctrlObj, pausedSnapObj, "Threshold", -2.0f });
                mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, pausedSnapObj, "Threshold", -20.0f });
                mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, pausedSnapObj, "Ratio", 2.8f });
                mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, pausedSnapObj, "Attack Time", 0.012f });
                mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, pausedSnapObj, "Release Time", 0.35f });
                mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, pausedSnapObj, "Knee", 8.0f });
                mEffSetParam.Invoke(effDuck, new object[] { ctrlObj, pausedSnapObj, "Sidechain Mix", 1.0f });
                mEffSetMix.Invoke(effSend, new object[] { ctrlObj, pausedSnapObj, 0.0f });
                mEffSetMix.Invoke(effWorldSend, new object[] { ctrlObj, pausedSnapObj, -12.0f });
            }

            // Expose MasterVolume, MusicVolume, SFXVolume
            MethodInfo mGetVolGuid = tGroup.GetMethod("GetGUIDForVolume");
            void ExposeVolume(object grp, string paramName)
            {
                GUID guid = (GUID)mGetVolGuid.Invoke(grp, null);
                object pathObj = Activator.CreateInstance(tGroupPath, new object[] { grp, guid });
                mAddExposed.Invoke(ctrlObj, new object[] { pathObj });
                Array exArr = pExposed.GetValue(ctrlObj) as Array;
                if (exArr != null && exArr.Length > 0)
                {
                    int idx = exArr.Length - 1;
                    object item = exArr.GetValue(idx);
                    FieldInfo fName = item.GetType().GetField("name");
                    fName.SetValue(item, paramName);
                    exArr.SetValue(item, idx);
                    pExposed.SetValue(ctrlObj, exArr);
                }
            }

            ExposeVolume(gMaster, "MasterVolume");
            ExposeVolume(gMusic, "MusicVolume");
            ExposeVolume(gSfx, "SFXVolume");

            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();

            return new MixerSetupResult
            {
                mixer = mixer,
                master = gMaster as AudioMixerGroup,
                musicDuck = gMusicDuck as AudioMixerGroup,
                music = gMusic as AudioMixerGroup,
                sfx = gSfx as AudioMixerGroup,
                sfxPlayer = gSfxPlayer as AudioMixerGroup,
                sfxWorld = gSfxWorld as AudioMixerGroup,
                sfxAmbience = gSfxAmbience as AudioMixerGroup,
                ui = gUi as AudioMixerGroup,
                fanfare = gFanfare as AudioMixerGroup,
                gameplaySnap = gameplaySnapObj as AudioMixerSnapshot,
                pausedSnap = pausedSnapObj as AudioMixerSnapshot,
            };
        }

        // -------------------------------------------------------------------
        // 3. SoundEventSO & AudioLibrarySO Construction
        // -------------------------------------------------------------------

        private static AudioLibrarySO BuildSoundEventsAndLibrary(MixerSetupResult mx)
        {
            EnsureFolder(EventsRoot + "/UI");
            EnsureFolder(EventsRoot + "/Player");
            EnsureFolder(EventsRoot + "/Shared");
            EnsureFolder(Path.GetDirectoryName(LibraryPath));

            AudioLibrarySO lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<AudioLibrarySO>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            lib.masterMixer = mx.mixer;
            lib.masterGroup = mx.master;
            lib.musicDuckGroup = mx.musicDuck;
            lib.musicGroup = mx.music;
            lib.sfxGroup = mx.sfx;
            lib.sfxPlayerGroup = mx.sfxPlayer;
            lib.sfxWorldGroup = mx.sfxWorld;
            lib.sfxAmbienceGroup = mx.sfxAmbience;
            lib.uiGroup = mx.ui;
            lib.fanfareGroup = mx.fanfare;
            lib.gameplaySnapshot = mx.gameplaySnap;
            lib.pausedSnapshot = mx.pausedSnap;

            // UI Tearaway Pack (2D, ignoreListenerPause = true!)
            lib.uiHover = CreateOrUpdateEvent("UI/SE_UI_Hover", mx.ui, 0.55f, 0.96f, 1.05f, 0f, 0.04f, true,
                LoadClips("SFX/UI/UI_Paper_Hover_01", "SFX/UI/UI_Paper_Hover_02", "SFX/UI/UI_Paper_Hover_03", "SFX/UI/UI_Paper_Hover_04"));
            lib.uiClick = CreateOrUpdateEvent("UI/SE_UI_Click", mx.ui, 0.85f, 0.96f, 1.04f, 0f, 0.04f, true,
                LoadClips("SFX/UI/UI_Paper_Click_01", "SFX/UI/UI_Paper_Click_02", "SFX/UI/UI_Paper_Click_03", "SFX/UI/UI_Paper_Click_04"));
            lib.uiStampConfirm = CreateOrUpdateEvent("UI/SE_UI_StampConfirm", mx.ui, 0.92f, 0.97f, 1.03f, 0f, 0.06f, true,
                LoadClips("SFX/UI/UI_Paper_StampConfirm_01", "SFX/UI/UI_Paper_StampConfirm_02", "SFX/UI/UI_Paper_StampConfirm_03"));
            lib.uiBack = CreateOrUpdateEvent("UI/SE_UI_Back", mx.ui, 0.85f, 0.96f, 1.04f, 0f, 0.05f, true,
                LoadClips("SFX/UI/UI_Paper_Back_01", "SFX/UI/UI_Paper_Back_02", "SFX/UI/UI_Paper_Back_03"));
            lib.uiPageTurn = CreateOrUpdateEvent("UI/SE_UI_PageTurn", mx.ui, 0.90f, 0.96f, 1.05f, 0f, 0.08f, true,
                LoadClips("SFX/UI/UI_Book_PageTurn_01", "SFX/UI/UI_Book_PageTurn_02", "SFX/UI/UI_Book_PageTurn_03", "SFX/UI/UI_Book_PageTurn_04"));
            lib.uiTabFlip = CreateOrUpdateEvent("UI/SE_UI_TabFlip", mx.ui, 0.88f, 0.96f, 1.04f, 0f, 0.06f, true,
                LoadClips("SFX/UI/UI_Book_TabFlip_01", "SFX/UI/UI_Book_TabFlip_02", "SFX/UI/UI_Book_TabFlip_03"));
            lib.uiSliderTick = CreateOrUpdateEvent("UI/SE_UI_SliderTick", mx.ui, 0.55f, 0.95f, 1.06f, 0f, 0.06f, true,
                LoadClips("SFX/UI/UI_Slider_Tick_01", "SFX/UI/UI_Slider_Tick_02", "SFX/UI/UI_Slider_Tick_03", "SFX/UI/UI_Slider_Tick_04"));
            lib.uiDialogOpen = CreateOrUpdateEvent("UI/SE_UI_DialogOpen", mx.ui, 0.88f, 0.98f, 1.02f, 0f, 0.1f, true,
                LoadClips("SFX/UI/UI_Dialog_Open"));
            lib.uiDialogClose = CreateOrUpdateEvent("UI/SE_UI_DialogClose", mx.ui, 0.85f, 0.98f, 1.02f, 0f, 0.1f, true,
                LoadClips("SFX/UI/UI_Dialog_Close"));
            lib.uiJournalOpen = CreateOrUpdateEvent("UI/SE_UI_JournalOpen", mx.ui, 0.90f, 0.98f, 1.02f, 0f, 0.1f, true,
                LoadClips("SFX/UI/UI_Journal_Open"));
            lib.uiJournalClose = CreateOrUpdateEvent("UI/SE_UI_JournalClose", mx.ui, 0.86f, 0.98f, 1.02f, 0f, 0.1f, true,
                LoadClips("SFX/UI/UI_Journal_Close"));
            lib.uiLobbyChipMove = CreateOrUpdateEvent("UI/SE_UI_LobbyChipMove", mx.ui, 0.85f, 0.95f, 1.05f, 0f, 0.05f, true,
                LoadClips("SFX/UI/UI_Lobby_ChipMove_01", "SFX/UI/UI_Lobby_ChipMove_02", "SFX/UI/UI_Lobby_ChipMove_03"));
            lib.uiLobbyChipBlocked = CreateOrUpdateEvent("UI/SE_UI_LobbyChipBlocked", mx.ui, 0.85f, 0.96f, 1.04f, 0f, 0.08f, true,
                LoadClips("SFX/UI/UI_Lobby_ChipBlocked_01", "SFX/UI/UI_Lobby_ChipBlocked_02"));
            lib.uiLobbyReadyPoly = CreateOrUpdateEvent("UI/SE_UI_LobbyReadyPoly", mx.ui, 0.90f, 0.99f, 1.02f, 0f, 0.1f, true,
                LoadClips("SFX/UI/UI_Lobby_PlayerReady_Poly"));
            lib.uiLobbyReadyOlly = CreateOrUpdateEvent("UI/SE_UI_LobbyReadyOlly", mx.ui, 0.90f, 0.99f, 1.02f, 0f, 0.1f, true,
                LoadClips("SFX/UI/UI_Lobby_PlayerReady_Olly"));
            lib.uiLobbyAllReadyStart = CreateOrUpdateEvent("UI/SE_UI_LobbyAllReadyStart", mx.fanfare, 0.95f, 1f, 1f, 0f, 0.2f, true,
                LoadClips("SFX/UI/UI_Lobby_AllReadyStart"));

            // Player Footsteps (3D, spatial 0.7)
            lib.footstepCardboard = CreateOrUpdateEvent("Player/SE_Footstep_Cardboard", mx.sfxPlayer, 0.58f, 0.93f, 1.07f, 0.7f, 0.06f, false,
                LoadClips("SFX/Player/Footsteps/Footstep_Cardboard_01", "SFX/Player/Footsteps/Footstep_Cardboard_02", "SFX/Player/Footsteps/Footstep_Cardboard_03", "SFX/Player/Footsteps/Footstep_Cardboard_04"));
            lib.footstepGrass = CreateOrUpdateEvent("Player/SE_Footstep_Grass", mx.sfxPlayer, 0.52f, 0.92f, 1.08f, 0.7f, 0.06f, false,
                LoadClips("SFX/Player/Footsteps/Footstep_Grass_01", "SFX/Player/Footsteps/Footstep_Grass_02", "SFX/Player/Footsteps/Footstep_Grass_03", "SFX/Player/Footsteps/Footstep_Grass_04"));
            lib.footstepWood = CreateOrUpdateEvent("Player/SE_Footstep_Wood", mx.sfxPlayer, 0.60f, 0.94f, 1.06f, 0.7f, 0.06f, false,
                LoadClips("SFX/Player/Footsteps/Footstep_Wood_01", "SFX/Player/Footsteps/Footstep_Wood_02", "SFX/Player/Footsteps/Footstep_Wood_03", "SFX/Player/Footsteps/Footstep_Wood_04"));
            lib.footstepStone = CreateOrUpdateEvent("Player/SE_Footstep_Stone", mx.sfxPlayer, 0.58f, 0.94f, 1.06f, 0.7f, 0.06f, false,
                LoadClips("SFX/Player/Footsteps/Footstep_Stone_01", "SFX/Player/Footsteps/Footstep_Stone_02", "SFX/Player/Footsteps/Footstep_Stone_03", "SFX/Player/Footsteps/Footstep_Stone_04"));
            lib.footstepMetal = CreateOrUpdateEvent("Player/SE_Footstep_Metal", mx.sfxPlayer, 0.56f, 0.94f, 1.06f, 0.7f, 0.06f, false,
                LoadClips("SFX/Player/Footsteps/Footstep_Metal_01", "SFX/Player/Footsteps/Footstep_Metal_02", "SFX/Player/Footsteps/Footstep_Metal_03", "SFX/Player/Footsteps/Footstep_Metal_04"));
            lib.footstepWater = CreateOrUpdateEvent("Player/SE_Footstep_Water", mx.sfxPlayer, 0.62f, 0.94f, 1.07f, 0.7f, 0.06f, false,
                LoadClips("SFX/Player/Footsteps/Footstep_Water_01", "SFX/Player/Footsteps/Footstep_Water_02", "SFX/Player/Footsteps/Footstep_Water_03", "SFX/Player/Footsteps/Footstep_Water_04"));

            // Player Actions & Vocals
            lib.polyJump = CreateOrUpdateEvent("Player/SE_Poly_Jump", mx.sfxPlayer, 0.75f, 0.96f, 1.05f, 0.65f, 0.05f, false,
                LoadClips("SFX/Player/Poly_Jump_01", "SFX/Player/Poly_Jump_02", "SFX/Player/Poly_Jump_03"));
            lib.polyDoubleJump = CreateOrUpdateEvent("Player/SE_Poly_DoubleJump", mx.sfxPlayer, 0.80f, 0.97f, 1.04f, 0.65f, 0.05f, false,
                LoadClips("SFX/Player/Poly_DoubleJump_01", "SFX/Player/Poly_DoubleJump_02", "SFX/Player/Poly_DoubleJump_03"));
            lib.ollyJump = CreateOrUpdateEvent("Player/SE_Olly_Jump", mx.sfxPlayer, 0.75f, 0.96f, 1.05f, 0.65f, 0.05f, false,
                LoadClips("SFX/Player/Olly_Jump_01", "SFX/Player/Olly_Jump_02", "SFX/Player/Olly_Jump_03"));
            lib.landSoft = CreateOrUpdateEvent("Player/SE_Land_Soft", mx.sfxPlayer, 0.62f, 0.94f, 1.06f, 0.7f, 0.06f, false,
                LoadClips("SFX/Player/Player_Land_Soft_01", "SFX/Player/Player_Land_Soft_02", "SFX/Player/Player_Land_Soft_03"));
            lib.landHeavy = CreateOrUpdateEvent("Player/SE_Land_Heavy", mx.sfxPlayer, 0.82f, 0.94f, 1.05f, 0.75f, 0.08f, false,
                LoadClips("SFX/Player/Player_Land_Heavy_01", "SFX/Player/Player_Land_Heavy_02", "SFX/Player/Player_Land_Heavy_03"));
            lib.slamHang = CreateOrUpdateEvent("Player/SE_Slam_Hang", mx.sfxPlayer, 0.80f, 0.97f, 1.04f, 0.6f, 0.08f, false,
                LoadClips("SFX/Player/Player_Slam_Hang_01", "SFX/Player/Player_Slam_Hang_02"));
            lib.slamDescent = CreateOrUpdateEvent("Player/SE_Slam_Descent", mx.sfxPlayer, 0.72f, 0.96f, 1.04f, 0.6f, 0.10f, false,
                LoadClips("SFX/Player/Player_Slam_DescentWhoosh"));
            lib.slamImpact = CreateOrUpdateEvent("Player/SE_Slam_Impact", mx.sfxPlayer, 0.95f, 0.96f, 1.04f, 0.75f, 0.08f, false,
                LoadClips("SFX/Player/Player_Slam_Impact_01", "SFX/Player/Player_Slam_Impact_02", "SFX/Player/Player_Slam_Impact_03"));
            lib.polyGrow = CreateOrUpdateEvent("Player/SE_Poly_Grow", mx.sfxPlayer, 0.88f, 0.98f, 1.03f, 0.6f, 0.12f, false,
                LoadClips("SFX/Player/Poly_Size_Grow_01", "SFX/Player/Poly_Size_Grow_02"));
            lib.polyShrink = CreateOrUpdateEvent("Player/SE_Poly_Shrink", mx.sfxPlayer, 0.88f, 0.98f, 1.03f, 0.6f, 0.12f, false,
                LoadClips("SFX/Player/Poly_Size_Shrink_01", "SFX/Player/Poly_Size_Shrink_02"));
            lib.ollyTkGrab = CreateOrUpdateEvent("Player/SE_Olly_TK_Grab", mx.sfxPlayer, 0.82f, 0.97f, 1.04f, 0.65f, 0.08f, false,
                LoadClips("SFX/Player/Olly_TK_Grab_01", "SFX/Player/Olly_TK_Grab_02"));
            lib.ollyTkRelease = CreateOrUpdateEvent("Player/SE_Olly_TK_Release", mx.sfxPlayer, 0.78f, 0.97f, 1.04f, 0.65f, 0.08f, false,
                LoadClips("SFX/Player/Olly_TK_Release_01", "SFX/Player/Olly_TK_Release_02"));
            lib.ollyTkHoldLoop = LoadClip("SFX/Player/Olly_TK_HoldLoop");

            lib.polyChirpHappy = CreateOrUpdateEvent("Player/SE_Poly_ChirpHappy", mx.sfxPlayer, 0.65f, 0.96f, 1.06f, 0.55f, 0.25f, false,
                LoadClips("SFX/Player/Vocals/Poly_Chirp_Happy_01", "SFX/Player/Vocals/Poly_Chirp_Happy_02", "SFX/Player/Vocals/Poly_Chirp_Happy_03"));
            lib.polyChirpEffort = CreateOrUpdateEvent("Player/SE_Poly_ChirpEffort", mx.sfxPlayer, 0.58f, 0.96f, 1.06f, 0.55f, 0.25f, false,
                LoadClips("SFX/Player/Vocals/Poly_Chirp_Effort_01", "SFX/Player/Vocals/Poly_Chirp_Effort_02", "SFX/Player/Vocals/Poly_Chirp_Effort_03"));
            lib.ollyChirpHappy = CreateOrUpdateEvent("Player/SE_Olly_ChirpHappy", mx.sfxPlayer, 0.65f, 0.96f, 1.06f, 0.55f, 0.25f, false,
                LoadClips("SFX/Player/Vocals/Olly_Chirp_Happy_01", "SFX/Player/Vocals/Olly_Chirp_Happy_02", "SFX/Player/Vocals/Olly_Chirp_Happy_03"));
            lib.ollyChirpEffort = CreateOrUpdateEvent("Player/SE_Olly_ChirpEffort", mx.sfxPlayer, 0.58f, 0.96f, 1.06f, 0.55f, 0.25f, false,
                LoadClips("SFX/Player/Vocals/Olly_Chirp_Effort_01", "SFX/Player/Vocals/Olly_Chirp_Effort_02", "SFX/Player/Vocals/Olly_Chirp_Effort_03"));
            lib.npcPopInSparkle = CreateOrUpdateEvent("Player/SE_NPC_PopInSparkle", mx.sfxWorld, 0.72f, 0.97f, 1.04f, 0.75f, 0.15f, false,
                LoadClips("SFX/Player/NPC_PopIn_Sparkle_01", "SFX/Player/NPC_PopIn_Sparkle_02"));

            // Shared & Chapter Library Upgrades
            lib.sharedSlamButtonPress = CreateOrUpdateEvent("Shared/SE_SlamButton_Press", mx.sfxWorld, 0.9f, 0.96f, 1.04f, 0.8f, 0.08f, false,
                LoadClips("SFX/Shared/SFX_SlamButton_Press_01", "SFX/Shared/SFX_SlamButton_Press_02"));
            lib.sharedSlamButtonReset = CreateOrUpdateEvent("Shared/SE_SlamButton_Reset", mx.sfxWorld, 0.75f, 0.97f, 1.04f, 0.8f, 0.08f, false,
                LoadClips("SFX/Shared/SFX_SlamButton_Reset"));
            lib.sharedPressurePress = CreateOrUpdateEvent("Shared/SE_Pressure_Press", mx.sfxWorld, 0.8f, 0.97f, 1.04f, 0.8f, 0.05f, false,
                LoadClips("SFX/Shared/SFX_PressureButton_Press"));
            lib.sharedPressureRelease = CreateOrUpdateEvent("Shared/SE_Pressure_Release", mx.sfxWorld, 0.75f, 0.97f, 1.04f, 0.8f, 0.05f, false,
                LoadClips("SFX/Shared/SFX_PressureButton_Release"));
            lib.sharedSocketSnap = CreateOrUpdateEvent("Shared/SE_Socket_Snap", mx.sfxWorld, 0.88f, 0.95f, 1.06f, 0.8f, 0.05f, false,
                LoadClips("SFX/Shared/SFX_Socket_Snap_01", "SFX/Shared/SFX_Socket_Snap_02", "SFX/Shared/SFX_Socket_Snap_03"));
            lib.sharedCheckpoint = CreateOrUpdateEvent("Shared/SE_Checkpoint", mx.fanfare, 0.94f, 1f, 1f, 0f, 0.2f, false,
                LoadClips("SFX/Shared/SFX_Checkpoint_Activate"));
            lib.sharedBreadcrumb = CreateOrUpdateEvent("Shared/SE_Breadcrumb_Collect", mx.sfxWorld, 0.78f, 0.96f, 1.06f, 0.65f, 0.04f, false,
                LoadClips("SFX/Shared/SFX_Breadcrumb_Collect_01", "SFX/Shared/SFX_Breadcrumb_Collect_02", "SFX/Shared/SFX_Breadcrumb_Collect_03"));
            lib.sharedBouncyPad = CreateOrUpdateEvent("Shared/SE_BouncyPad", mx.sfxWorld, 0.88f, 0.95f, 1.06f, 0.8f, 0.08f, false,
                LoadClips("SFX/Shared/SFX_BouncyPad_Boing_01", "SFX/Shared/SFX_BouncyPad_Boing_02"));
            lib.sharedWaterSplash = CreateOrUpdateEvent("Shared/SE_Water_Splash", mx.sfxWorld, 0.82f, 0.95f, 1.05f, 0.8f, 0.08f, false,
                LoadClips("SFX/Shared/SFX_Water_Splash_01", "SFX/Shared/SFX_Water_Splash_02"));
            lib.sharedGateOpen = CreateOrUpdateEvent("Shared/SE_Gate_Open", mx.sfxWorld, 0.85f, 0.97f, 1.03f, 0.75f, 0.1f, false,
                LoadClips("SFX/Shared/SFX_Gate_Open"));
            lib.sharedSuccess = CreateOrUpdateEvent("Shared/SE_Puzzle_Success", mx.fanfare, 0.9f, 0.99f, 1.02f, 0f, 0.1f, false,
                LoadClips("SFX/Shared/SFX_Puzzle_Success"));
            lib.sharedError = CreateOrUpdateEvent("Shared/SE_Puzzle_Error", mx.sfxWorld, 0.85f, 0.97f, 1.03f, 0f, 0.1f, false,
                LoadClips("SFX/Shared/SFX_Puzzle_Error"));
            lib.sharedPhaseFanfare = CreateOrUpdateEvent("Shared/SE_Phase_Fanfare", mx.fanfare, 0.95f, 1f, 1f, 0f, 0.25f, false,
                LoadClips("SFX/Shared/SFX_Phase_Fanfare"));
            lib.sharedTransition = CreateOrUpdateEvent("Shared/SE_Scene_Transition", mx.fanfare, 0.9f, 1f, 1f, 0f, 0.25f, true,
                LoadClips("SFX/Shared/SFX_Scene_Transition"));

            lib.ch4PencilSelect = CreateOrUpdateEvent("Shared/SE_Ch4_PencilSelect", mx.sfxWorld, 0.75f, 0.96f, 1.05f, 0.5f, 0.04f, false,
                LoadClips("SFX/Chapter4/SFX_Ch4_Pencil_Select"));
            lib.ch4Backspace = CreateOrUpdateEvent("Shared/SE_Ch4_Backspace", mx.sfxWorld, 0.75f, 0.96f, 1.05f, 0.5f, 0.04f, false,
                LoadClips("SFX/Chapter4/SFX_Ch4_Backspace"));
            lib.ch4FencePop = CreateOrUpdateEvent("Shared/SE_Ch4_FencePop", mx.sfxWorld, 0.8f, 0.95f, 1.07f, 0.7f, 0.03f, false,
                LoadClips("SFX/Chapter4/SFX_Ch4_Fence_Pop"));
            lib.ch4WaterGrow = CreateOrUpdateEvent("Shared/SE_Ch4_WaterGrow", mx.sfxWorld, 0.8f, 0.95f, 1.07f, 0.7f, 0.04f, false,
                LoadClips("SFX/Chapter4/SFX_Ch4_Water_Grow"));
            lib.ch4StonePlace = CreateOrUpdateEvent("Shared/SE_Ch4_StonePlace", mx.sfxWorld, 0.85f, 0.96f, 1.05f, 0.75f, 0.05f, false,
                LoadClips("SFX/Chapter4/SFX_Ch4_Stone_Place"));
            lib.ch1GlassChime = CreateOrUpdateEvent("Shared/SE_Ch1_GlassChime", mx.sfxWorld, 0.85f, 0.96f, 1.06f, 0.8f, 0.05f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Glass_Chime_01", "SFX/Chapter1/SFX_Ch1_Glass_Chime_02"));
            lib.ch1GlassShatter = CreateOrUpdateEvent("Shared/SE_Ch1_GlassShatter", mx.sfxWorld, 0.92f, 0.95f, 1.05f, 0.85f, 0.06f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Glass_Shatter_01", "SFX/Chapter1/SFX_Ch1_Glass_Shatter_02"));
            lib.ch5GrandVictory = CreateOrUpdateEvent("Shared/SE_Ch5_GrandVictory", mx.fanfare, 0.98f, 1f, 1f, 0f, 0.3f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_GrandVictory_Fanfare"));

            // Cross-Chapter Revisi Systems
            lib.sharedCheckpointGentle = CreateOrUpdateEvent("Shared/SE_Checkpoint_Gentle", mx.sfxWorld, 0.65f, 0.97f, 1.04f, 0.35f, 0.25f, false,
                LoadClips("SFX/Shared/SFX_Checkpoint_Gentle"));
            lib.sharedRespawnPop = CreateOrUpdateEvent("Shared/SE_Respawn_Pop", mx.sfxPlayer, 0.85f, 0.95f, 1.06f, 0.55f, 0.12f, false,
                LoadClips("SFX/Shared/SFX_Respawn_Pop"));
            lib.sharedCircleZoneStep = CreateOrUpdateEvent("Shared/SE_CircleZone_Step", mx.sfxWorld, 0.78f, 0.97f, 1.04f, 0.65f, 0.08f, false,
                LoadClips("SFX/Shared/SFX_CircleZone_Step"));
            lib.sharedCircleZoneLock = CreateOrUpdateEvent("Shared/SE_CircleZone_Lock", mx.sfxWorld, 0.88f, 0.99f, 1.02f, 0.45f, 0.15f, false,
                LoadClips("SFX/Shared/SFX_CircleZone_Lock"));
            lib.sharedStudyBookOpen = CreateOrUpdateEvent("UI/SE_StudyBook_Open", mx.ui, 0.92f, 0.97f, 1.03f, 0f, 0.12f, true,
                LoadClips("SFX/Shared/SFX_StudyBook_Open"));
            lib.sharedStudyBookClose = CreateOrUpdateEvent("UI/SE_StudyBook_Close", mx.ui, 0.88f, 0.97f, 1.03f, 0f, 0.12f, true,
                LoadClips("SFX/Shared/SFX_StudyBook_Close"));

            // Chapter 1 — Adventure Obstacles & Glass Bridge
            lib.ch1DropPodFallLoop = LoadClip("SFX/Chapter1/SFX_Ch1_DropPod_FallLoop");
            lib.ch1DropPodLand = CreateOrUpdateEvent("Chapter1/SE_Ch1_DropPod_Land", mx.sfxWorld, 0.92f, 0.97f, 1.03f, 0.45f, 0.2f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_DropPod_Land"));
            lib.ch1ChasingLogStart = CreateOrUpdateEvent("Chapter1/SE_Ch1_ChasingLog_Start", mx.sfxWorld, 0.95f, 0.96f, 1.04f, 0.65f, 0.2f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_ChasingLog_Start"));
            lib.ch1ChasingLogRollLoop = LoadClip("SFX/Chapter1/SFX_Ch1_ChasingLog_RollLoop");
            lib.ch1ChasingLogHit = CreateOrUpdateEvent("Chapter1/SE_Ch1_ChasingLog_Hit", mx.sfxWorld, 0.98f, 0.95f, 1.05f, 0.65f, 0.12f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_ChasingLog_Hit"));
            lib.ch1PendulumWhoosh = CreateOrUpdateEvent("Chapter1/SE_Ch1_Pendulum_Whoosh", mx.sfxWorld, 0.55f, 0.93f, 1.07f, 1.0f, 0.18f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Pendulum_Whoosh"), 4f, 20f, true, true);
            lib.ch1PendulumBonk = CreateOrUpdateEvent("Chapter1/SE_Ch1_Pendulum_Bonk", mx.sfxWorld, 0.94f, 0.95f, 1.06f, 0.75f, 0.10f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Pendulum_Bonk"));
            lib.ch1RotatingLogLoop = LoadClip("SFX/Chapter1/SFX_Ch1_RotatingLog_Loop");
            lib.ch1WindZoneLoop = LoadClip("SFX/Chapter1/SFX_Ch1_WindZone_Loop");
            lib.ch1WindGeneratorSpinUp = CreateOrUpdateEvent("Chapter1/SE_Ch1_WindGenerator_SpinUp", mx.sfxWorld, 0.78f, 0.98f, 1.03f, 0.85f, 0.2f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_WindGenerator_SpinUp"), 8f, 34f, true);
            lib.ch1WindGeneratorLoop = LoadClip("SFX/Chapter1/SFX_Ch1_WindGenerator_Loop");
            lib.ch1SlidingBarrierMove = CreateOrUpdateEvent("Chapter1/SE_Ch1_SlidingBarrier_Move", mx.sfxWorld, 0.78f, 0.94f, 1.06f, 0.85f, 0.10f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_SlidingBarrier_Move"), 10f, 34f, true, true);
            lib.ch1BreakPot = CreateOrUpdateEvent("Chapter1/SE_Ch1_Break_Pot", mx.sfxWorld, 0.92f, 0.94f, 1.08f, 0.85f, 0.06f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Break_Pot_01", "SFX/Chapter1/SFX_Ch1_Break_Pot_02"));
            lib.ch1BreakOrigami = CreateOrUpdateEvent("Chapter1/SE_Ch1_Break_Origami", mx.sfxWorld, 0.92f, 0.94f, 1.08f, 0.85f, 0.06f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Break_Origami_01", "SFX/Chapter1/SFX_Ch1_Break_Origami_02"));
            lib.ch1TimingTileTick = CreateOrUpdateEvent("Chapter1/SE_Ch1_TimingTile_Tick", mx.sfxWorld, 0.65f, 0.98f, 1.02f, 1.0f, 0.08f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_TimingTile_Tick"), 4f, 22f, true, true);
            lib.ch1TimingTileFlip = CreateOrUpdateEvent("Chapter1/SE_Ch1_TimingTile_Flip", mx.sfxWorld, 0.72f, 0.95f, 1.05f, 1.0f, 0.12f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_TimingTile_Flip"), 4f, 24f, true, true);
            lib.ch1BridgeCreak = CreateOrUpdateEvent("Chapter1/SE_Ch1_Bridge_Creak", mx.sfxWorld, 0.76f, 0.96f, 1.04f, 1.0f, 0.25f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Bridge_Creak"), 5f, 26f, true, true);
            lib.ch1RaftWaterLoop = LoadClip("SFX/Chapter1/SFX_Ch1_Raft_WaterLoop");
            lib.ch1GateStoneGrindLoop = LoadClip("SFX/Chapter1/SFX_Ch1_Gate_StoneGrindLoop");
            lib.ch1SeesawWeak = CreateOrUpdateEvent("Chapter1/SE_Ch1_Seesaw_Weak", mx.sfxWorld, 0.80f, 0.96f, 1.04f, 0.80f, 0.10f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Seesaw_Weak"));
            lib.ch1SeesawLaunch = CreateOrUpdateEvent("Chapter1/SE_Ch1_Seesaw_Launch", mx.sfxWorld, 0.95f, 0.96f, 1.05f, 0.72f, 0.15f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Seesaw_Launch"));
            lib.ch1SymbolPlateNote = CreateOrUpdateEvent("Chapter1/SE_Ch1_SymbolPlate_Note", mx.sfxWorld, 0.85f, 0.99f, 1.01f, 0.75f, 0.05f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_SymbolPlate_Note"));
            lib.ch1ReunionGateOpen = CreateOrUpdateEvent("Chapter1/SE_Ch1_ReunionGate_Open", mx.fanfare, 0.94f, 1f, 1f, 0f, 0.3f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_ReunionGate_Open"));
            lib.ch1GlassTurnSwitch = CreateOrUpdateEvent("Chapter1/SE_Ch1_Glass_TurnSwitch", mx.sfxWorld, 0.75f, 0.98f, 1.03f, 0.35f, 0.15f, false,
                LoadClips("SFX/Chapter1/SFX_Ch1_Glass_TurnSwitch"));

            // Chapter 2 — Capsule Ride, Ice Boulder & Glider
            lib.ch2CapsuleLaneSwitch = CreateOrUpdateEvent("Chapter2/SE_Ch2_Capsule_LaneSwitch", mx.sfxPlayer, 0.82f, 0.95f, 1.06f, 0.65f, 0.06f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_Capsule_LaneSwitch"));
            lib.ch2CapsuleBrake = CreateOrUpdateEvent("Chapter2/SE_Ch2_Capsule_Brake", mx.sfxWorld, 0.84f, 0.96f, 1.04f, 0.75f, 0.15f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_Capsule_Brake"));
            lib.ch2StationBell = CreateOrUpdateEvent("Chapter2/SE_Ch2_Station_Bell", mx.fanfare, 0.88f, 1f, 1f, 0f, 0.25f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_Station_Bell"));
            lib.ch2IceBoulderCrack = CreateOrUpdateEvent("Chapter2/SE_Ch2_IceBoulder_Crack", mx.sfxWorld, 0.90f, 0.95f, 1.05f, 0.82f, 0.10f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_IceBoulder_Crack"));
            lib.ch2IceBoulderShatter = CreateOrUpdateEvent("Chapter2/SE_Ch2_IceBoulder_Shatter", mx.sfxWorld, 0.98f, 0.94f, 1.06f, 0.82f, 0.12f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_IceBoulder_Shatter"));
            lib.ch2BigDoorFall = CreateOrUpdateEvent("Chapter2/SE_Ch2_BigDoor_Fall", mx.sfxWorld, 0.92f, 0.96f, 1.04f, 0.65f, 0.2f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_BigDoor_FallCreak"));
            lib.ch2BigDoorSlam = CreateOrUpdateEvent("Chapter2/SE_Ch2_BigDoor_Slam", mx.sfxWorld, 1.00f, 0.95f, 1.05f, 0.55f, 0.2f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_BigDoor_GroundSlam"));
            lib.ch2MinecartRailLoop = LoadClip("SFX/Chapter2/SFX_Ch2_Minecart_RailLoop");
            lib.ch2GliderSputterEngine = LoadClip("SFX/Chapter2/SFX_Ch2_Glider_SputterEngine");
            lib.ch2IceSkateGlide = CreateOrUpdateEvent("Chapter2/SE_Ch2_IceSkate_Glide", mx.sfxPlayer, 0.72f, 0.94f, 1.08f, 0.78f, 0.22f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_IceSkate_Glide"), 4f, 22f, true, true);
            lib.ch2SnowballRollLoop = CreateOrUpdateEvent("Chapter2/SE_Ch2_Snowball_Roll", mx.sfxWorld, 0.78f, 0.93f, 1.07f, 0.85f, 0.20f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_Snowball_Roll"), 5f, 38f, true, true);
            lib.ch2SnowballShatter = CreateOrUpdateEvent("Chapter2/SE_Ch2_Snowball_Shatter", mx.sfxWorld, 0.92f, 0.95f, 1.05f, 0.80f, 0.10f, false,
                LoadClips("SFX/Chapter2/SFX_Ch2_Snowball_Shatter"), 5f, 36f, true, true);

            // Chapter 3 — Net Build & Portal
            lib.ch3NetFoldCrease = CreateOrUpdateEvent("Chapter3/SE_Ch3_Net_FoldCrease", mx.sfxWorld, 0.84f, 0.94f, 1.08f, 0.60f, 0.05f, false,
                LoadClips("SFX/Chapter3/SFX_Ch3_Net_FoldCrease_01", "SFX/Chapter3/SFX_Ch3_Net_FoldCrease_02"));
            lib.ch3SolidFlyWhoosh = CreateOrUpdateEvent("Chapter3/SE_Ch3_Solid_FlyWhoosh", mx.sfxWorld, 0.86f, 0.95f, 1.06f, 0.75f, 0.08f, false,
                LoadClips("SFX/Chapter3/SFX_Ch3_Solid_FlyWhoosh"));
            lib.ch3NetRespawnPop = CreateOrUpdateEvent("Chapter3/SE_Ch3_Net_RespawnPop", mx.sfxWorld, 0.76f, 0.94f, 1.07f, 0.82f, 0.08f, false,
                LoadClips("SFX/Chapter3/SFX_Ch3_Net_RespawnPop"));
            lib.ch3PortalVortexLoop = LoadClip("SFX/Chapter3/SFX_Ch3_Portal_VortexLoop");

            // Chapter 4 — Garden, Well & Pond
            lib.ch4PumpBellows = CreateOrUpdateEvent("Chapter4/SE_Ch4_Pump_Bellows", mx.sfxWorld, 0.88f, 0.95f, 1.06f, 0.75f, 0.06f, false,
                LoadClips("SFX/Chapter4/SFX_Ch4_Pump_Bellows"));
            lib.ch4PondFishSplash = CreateOrUpdateEvent("Chapter4/SE_Ch4_Pond_FishSplash", mx.sfxWorld, 0.85f, 0.95f, 1.06f, 0.78f, 0.12f, false,
                LoadClips("SFX/Chapter4/SFX_Ch4_Pond_FishSplash"));
            lib.ch4GardenBloom = CreateOrUpdateEvent("Chapter4/SE_Ch4_Garden_Bloom", mx.sfxWorld, 0.86f, 0.96f, 1.05f, 0.75f, 0.12f, false,
                LoadClips("SFX/Chapter4/SFX_Ch4_Garden_Bloom"));

            // Chapter 5 — Surface/Volume, Vacuum & Ending
            lib.ch5PigeonFlapCoo = CreateOrUpdateEvent("Chapter5/SE_Ch5_Pigeon_FlapCoo", mx.sfxWorld, 0.85f, 0.95f, 1.06f, 0.75f, 0.18f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Pigeon_FlapCoo"));
            lib.ch5TentUnfold = CreateOrUpdateEvent("Chapter5/SE_Ch5_Tent_Unfold", mx.sfxWorld, 0.86f, 0.96f, 1.05f, 0.75f, 0.15f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Tent_Unfold"));
            lib.ch5WindmillLoop = LoadClip("SFX/Chapter5/SFX_Ch5_Windmill_Loop");
            lib.ch5DrawbridgeCreakThud = CreateOrUpdateEvent("Chapter5/SE_Ch5_Drawbridge_CreakThud", mx.sfxWorld, 0.92f, 0.97f, 1.03f, 0.72f, 0.25f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Drawbridge_CreakThud"));
            lib.ch5CablePowerSurge = CreateOrUpdateEvent("Chapter5/SE_Ch5_Cable_PowerSurge", mx.sfxWorld, 0.92f, 0.98f, 1.02f, 0.65f, 0.25f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Cable_PowerSurge"));
            lib.ch5VacuumStart = CreateOrUpdateEvent("Chapter5/SE_Ch5_Vacuum_Start", mx.sfxWorld, 0.92f, 0.98f, 1.02f, 0.72f, 0.15f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Vacuum_Start"));
            lib.ch5VacuumStop = CreateOrUpdateEvent("Chapter5/SE_Ch5_Vacuum_Stop", mx.sfxWorld, 0.86f, 0.98f, 1.02f, 0.72f, 0.15f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Vacuum_Stop"));
            lib.ch5VacuumHumLoop = LoadClip("SFX/Chapter5/SFX_Ch5_Vacuum_HumLoop");
            lib.ch5VacuumSliderMove = CreateOrUpdateEvent("Chapter5/SE_Ch5_Vacuum_SliderMove", mx.sfxWorld, 0.75f, 0.94f, 1.06f, 0.78f, 0.14f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Vacuum_SliderMove"));
            lib.ch5VacuumSuckLeaf = CreateOrUpdateEvent("Chapter5/SE_Ch5_Vacuum_SuckLeaf", mx.sfxWorld, 0.86f, 0.95f, 1.06f, 0.75f, 0.08f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Vacuum_SuckLeaf"));
            lib.ch5VacuumEjectPaper = CreateOrUpdateEvent("Chapter5/SE_Ch5_Vacuum_EjectPaper", mx.fanfare, 0.95f, 1f, 1f, 0.35f, 0.25f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Vacuum_EjectPaper"));
            lib.ch5LeafRustleSuck = CreateOrUpdateEvent("Chapter5/SE_Ch5_Leaf_RustleSuck", mx.sfxWorld, 0.86f, 0.94f, 1.08f, 0.78f, 0.06f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Leaf_RustleSuck_01", "SFX/Chapter5/SFX_Ch5_Leaf_RustleSuck_02"));
            lib.ch5PageDriftSparkle = CreateOrUpdateEvent("Chapter5/SE_Ch5_Page_DriftSparkle", mx.sfxWorld, 0.82f, 0.98f, 1.03f, 0.50f, 0.25f, false,
                LoadClips("SFX/Chapter5/SFX_Ch5_Page_DriftSparkle"));

            // Scene Adaptive Music & Ambience
            lib.sceneMusic = new List<SceneMusicEntry>
            {
                new SceneMusicEntry { sceneKey = "MainMenu", baseStem = LoadClip("BGM/BGM_MainMenu_Base"), actionStem = LoadClip("BGM/BGM_MainMenu_Action"), bpm = 106f, beatsPerBar = 4, ambienceLoop = null, ambienceVolume = 0f },
                new SceneMusicEntry { sceneKey = "Chapter1", baseStem = LoadClip("BGM/BGM_Ch1_Base"), actionStem = LoadClip("BGM/BGM_Ch1_Action"), bpm = 116f, beatsPerBar = 4, ambienceLoop = LoadClip("Ambience/AMB_Ch1_Jungle"), ambienceVolume = 0.42f },
                new SceneMusicEntry { sceneKey = "Chapter2", baseStem = LoadClip("BGM/BGM_Ch2_AlpineSnow_Base"), actionStem = LoadClip("BGM/BGM_Ch2_AlpineSnow_Action"), bpm = 108f, beatsPerBar = 4, ambienceLoop = LoadClip("Ambience/AMB_Ch2_SnowValley"), ambienceVolume = 0.07f },
                new SceneMusicEntry { sceneKey = "Chapter3", baseStem = LoadClip("BGM/BGM_Ch3_Cowboy_Base"), actionStem = LoadClip("BGM/BGM_Ch3_Cowboy_Action"), bpm = 108f, beatsPerBar = 4, ambienceLoop = LoadClip("Ambience/AMB_Ch3_DesertCanyon"), ambienceVolume = 0.16f },
                new SceneMusicEntry { sceneKey = "Chapter4", baseStem = LoadClip("BGM/BGM_Ch4_Base"), actionStem = LoadClip("BGM/BGM_Ch4_Action"), bpm = 118f, beatsPerBar = 4, ambienceLoop = LoadClip("Ambience/AMB_Ch4_UfoMothership"), ambienceVolume = 0.38f },
                new SceneMusicEntry { sceneKey = "Chapter5", baseStem = LoadClip("BGM/BGM_Ch5_Base"), actionStem = LoadClip("BGM/BGM_Ch5_Action"), bpm = 132f, beatsPerBar = 4, ambienceLoop = LoadClip("Ambience/AMB_Ch5_WindmillSpace"), ambienceVolume = 0.44f },
            };

            // Re-wire VFX events cleanly so AudioMixer rebuild preserves VFX MixerGroups & co-op spatial settings
            AudioClip[] LoadVfxPrefix(string prefix)
            {
                string dir = $"{AudioRoot}/SFX/VFX";
                if (!Directory.Exists(dir)) return Array.Empty<AudioClip>();
                var files = Directory.GetFiles(dir, $"{prefix}*.wav");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                var list = new List<AudioClip>(files.Length);
                foreach (var f in files)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace('\\', '/'));
                    if (clip != null) list.Add(clip);
                }
                return list.ToArray();
            }

            lib.playerSkidPaper = CreateOrUpdateEvent("VFX/SE_Player_SkidPaper", mx.sfxPlayer, 0.62f, 0.96f, 1.04f, 0.85f, 0.15f, false, LoadVfxPrefix("SFX_Player_Skid_Paper_"), 6f, 26f, true, true);
            lib.playerAirWhooshBounce = CreateOrUpdateEvent("VFX/SE_Player_AirWhooshBounce", mx.sfxPlayer, 0.90f, 0.96f, 1.04f, 0.55f, 0.12f, false, LoadVfxPrefix("SFX_Player_AirWhoosh_Bounce_"));
            lib.vfxConfettiPopper = CreateOrUpdateEvent("VFX/SE_VFX_ConfettiPopper", mx.sfxWorld, 0.94f, 0.96f, 1.04f, 0.45f, 0.12f, false, LoadVfxPrefix("SFX_VFX_Confetti_Popper_"));
            lib.vfxSlamSubImpact = CreateOrUpdateEvent("VFX/SE_VFX_SlamSubImpact", mx.sfxPlayer, 0.96f, 0.96f, 1.04f, 0.55f, 0.08f, false, LoadVfxPrefix("SFX_VFX_Slam_SubImpact_"));
            lib.vfxTkTargetLock = CreateOrUpdateEvent("VFX/SE_VFX_TkTargetLock", mx.sfxPlayer, 0.82f, 0.96f, 1.04f, 0.45f, 0.12f, false, LoadVfxPrefix("SFX_VFX_Tk_TargetLock_"));
            lib.vfxComboChime = CreateOrUpdateEvent("VFX/SE_VFX_ComboChime", mx.sfxWorld, 0.92f, 0.96f, 1.04f, 0.35f, 0.04f, false, LoadVfxPrefix("SFX_VFX_Combo_Chime_"));

            EditorUtility.SetDirty(lib);
            return lib;
        }

        private static SoundEventSO CreateOrUpdateEvent(
            string relAssetPath,
            AudioMixerGroup grp,
            float vol,
            float pMin,
            float pMax,
            float spatial,
            float cooldown,
            bool ignorePause,
            AudioClip[] clips,
            float minDist = 16f,
            float maxDist = 65f,
            bool preserveSpatialAndVol = false,
            bool localizedCustomRolloff = false)
        {
            string fullPath = $"{EventsRoot}/{relAssetPath}.asset";
            EnsureFolder(Path.GetDirectoryName(fullPath));
            var evt = AssetDatabase.LoadAssetAtPath<SoundEventSO>(fullPath);
            if (evt == null)
            {
                evt = ScriptableObject.CreateInstance<SoundEventSO>();
                AssetDatabase.CreateAsset(evt, fullPath);
            }
            float effVol;
            float effSpatial;
            if (preserveSpatialAndVol)
            {
                effVol = vol;
                effSpatial = spatial;
            }
            else
            {
                effVol = relAssetPath.StartsWith("UI/")
                    ? vol
                    : (relAssetPath.StartsWith("Player/SE_Footstep")
                        ? Mathf.Max(vol, 0.82f)
                        : Mathf.Clamp(Mathf.Max(vol, 0.88f), 0f, 1.0f));
                effSpatial = spatial > 0f ? Mathf.Clamp(spatial, 0.35f, 0.55f) : 0f;
            }
            evt.Configure(clips, grp, effVol, pMin, pMax, effSpatial, cooldown, ignorePause, minDist, maxDist, localizedCustomRolloff);
            EditorUtility.SetDirty(evt);
            return evt;
        }

        private static AudioClip LoadClip(string relNoExt)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{relNoExt}.wav");
        }

        private static AudioClip[] LoadClips(params string[] relsNoExt)
        {
            var list = new List<AudioClip>(relsNoExt.Length);
            foreach (var r in relsNoExt)
            {
                var c = LoadClip(r);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        // -------------------------------------------------------------------
        // 4. Prefab & Scene Wiring
        // -------------------------------------------------------------------

        private static void WireAllPrefabs(AudioLibrarySO lib)
        {
            string[] prefabPaths = {
                "Assets/Assets/Prefabs/Characters/Poly_Player.prefab",
                "Assets/Assets/Prefabs/Characters/Olly_Player.prefab",
                "Assets/Resources/Prefabs/Poly_Player.prefab",
                "Assets/Resources/Prefabs/Olly_Player.prefab",
                "Assets/Assets/Prefabs/SlamButton_Floor.prefab",
                "Assets/Assets/Prefabs/SimpleCheckpoint.prefab",
                "Assets/Assets/Prefabs/Obstacles/Obstacle_BouncyPad.prefab",
                "Assets/Assets/Prefabs/StudyMonument/SlamButton_StudyMonument.prefab",
                "Assets/Assets/Prefabs/StudyMonument/PhaseStudyCircle_System.prefab",
                "Assets/Assets/Prefabs/StudyMonument/Study_Island_System.prefab",
                "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section.prefab",
                "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section_BangunRuang.prefab",
                "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section_Fase2.prefab",
                "Assets/Assets/Prefabs/CapsuleRide/Gate_Section_4Rows_BangunRuang.prefab",
                "Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab",
                "Assets/Resources/Prefabs/PauseMenuCanvas.prefab"
            };

            foreach (var pp in prefabPaths)
            {
                if (!File.Exists(pp)) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(pp);
                if (root == null) continue;
                try
                {
                    bool changed = WireHierarchy(root, lib, isPlayerPrefab: pp.Contains("_Player"));
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, pp);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log("[AudioSetup] Wired Player, Puzzle, and UI prefabs.");
        }

        private static void WireAllBuildScenes(AudioLibrarySO lib)
        {
            string originalScene = SceneManager.GetActiveScene().path;
            int wiredScenes = 0;

            foreach (var bs in EditorBuildSettings.scenes)
            {
                if (!bs.enabled || string.IsNullOrEmpty(bs.path)) continue;
                if (bs.path.Contains("Backdrop3D")) continue;

                Scene sc = EditorSceneManager.OpenScene(bs.path, OpenSceneMode.Single);
                bool anyChanged = false;
                foreach (var root in sc.GetRootGameObjects())
                {
                    if (WireHierarchy(root, lib, isPlayerPrefab: false))
                    {
                        anyChanged = true;
                    }
                }
                if (anyChanged)
                {
                    EditorSceneManager.MarkSceneDirty(sc);
                    EditorSceneManager.SaveScene(sc);
                }
                wiredScenes++;
            }

            if (!string.IsNullOrEmpty(originalScene) && File.Exists(originalScene))
            {
                EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
            }
            Debug.Log($"[AudioSetup] Wired audio across {wiredScenes} Build Settings scenes.");
        }

        private static bool WireHierarchy(GameObject root, AudioLibrarySO lib, bool isPlayerPrefab)
        {
            bool changed = false;

            // Ensure PlayerAudioController on any player root
            if (isPlayerPrefab || root.GetComponent<BasePlayerController>() != null)
            {
                foreach (var bpc in root.GetComponentsInChildren<BasePlayerController>(true))
                {
                    if (bpc.GetComponent<PlayerAudioController>() == null)
                    {
                        bpc.gameObject.AddComponent<PlayerAudioController>();
                        changed = true;
                    }
                }
            }

            // Ensure any existing AudioSource has a valid MixerGroup AND 3rd-person co-op spatial balance
            foreach (var src in root.GetComponentsInChildren<AudioSource>(true))
            {
                bool isUiObj = src.GetComponentInParent<Canvas>(true) != null;
                bool isPlayerObj = src.GetComponentInParent<BasePlayerController>(true) != null;
                bool srcChanged = false;

                if (src.outputAudioMixerGroup == null)
                {
                    src.outputAudioMixerGroup = isUiObj ? lib.uiGroup : (isPlayerObj ? lib.sfxPlayerGroup : lib.sfxWorldGroup);
                    srcChanged = true;
                }

                if (isUiObj)
                {
                    if (src.spatialBlend != 0f || !src.ignoreListenerPause)
                    {
                        src.spatialBlend = 0f;
                        src.ignoreListenerPause = true;
                        srcChanged = true;
                    }
                }
                else if (src.loop)
                {
                    // Class A Continuous 3D Loops: keep pure 3D spatialization & tight distance falloff to 0 at maxDistance
                    float targetSpatial = src.spatialBlend <= 0.01f ? 0f : 1.0f;
                    float targetMinDist = Mathf.Clamp(src.minDistance, 4f, 10f);
                    float targetMaxDist = Mathf.Clamp(src.maxDistance, 22f, 36f);
                    if (targetSpatial > 0.01f &&
                        (src.rolloffMode != AudioRolloffMode.Custom ||
                         Mathf.Abs(src.minDistance - targetMinDist) > 0.1f ||
                         Mathf.Abs(src.maxDistance - targetMaxDist) > 0.1f ||
                         Mathf.Abs(src.spatialBlend - targetSpatial) > 0.01f ||
                         src.dopplerLevel != 0f))
                    {
                        src.minDistance = targetMinDist;
                        src.maxDistance = targetMaxDist;
                        src.spatialBlend = targetSpatial;
                        src.dopplerLevel = 0f;
                        src.rolloffMode = AudioRolloffMode.Custom;
                        src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AudioManager.BuildSmoothWorldLoopCurve(targetMinDist, targetMaxDist));
                        srcChanged = true;
                    }
                }
                else
                {
                    // Class B One-Shot SFX: preserve co-op split-screen range across partner screen
                    float targetSpatial = src.spatialBlend <= 0.01f ? 0f : Mathf.Min(src.spatialBlend, 0.55f);
                    float targetMinDist = Mathf.Max(src.minDistance, 16f);
                    float targetMaxDist = Mathf.Max(src.maxDistance, 65f);
                    if (src.rolloffMode != AudioRolloffMode.Linear ||
                        Mathf.Abs(src.minDistance - targetMinDist) > 0.1f ||
                        Mathf.Abs(src.maxDistance - targetMaxDist) > 0.1f ||
                        Mathf.Abs(src.spatialBlend - targetSpatial) > 0.01f ||
                        src.dopplerLevel != 0f)
                    {
                        src.rolloffMode = AudioRolloffMode.Linear;
                        src.minDistance = targetMinDist;
                        src.maxDistance = targetMaxDist;
                        src.spatialBlend = targetSpatial;
                        src.dopplerLevel = 0f;
                        srcChanged = true;
                    }
                }

                if (srcChanged)
                {
                    EditorUtility.SetDirty(src);
                    changed = true;
                }
            }

            // Wire all MonoBehaviours that expose AudioClip / AudioSource slots
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                string typeName = mb.GetType().Name;
                var map = GetClipMappingForType(typeName);
                bool isUiComp = (typeName == "CharacterSelectUI") || (mb.GetComponentInParent<Canvas>(true) != null);
                bool isPlayerComp = (typeName == "PlayerSlam" || typeName == "OllyTelekinesis");
                bool is2DManager = isUiComp || typeName.Contains("Manager") || typeName.Contains("Victory") || typeName.Contains("Intro") || typeName.Contains("PondJump");

                SerializedObject so = new SerializedObject(mb);
                bool mbDirty = false;

                // Ensure AudioSource if script has serialized audioSource field
                SerializedProperty srcProp = so.FindProperty("audioSource");
                if (srcProp != null && srcProp.propertyType == SerializedPropertyType.ObjectReference)
                {
                    AudioSource src = srcProp.objectReferenceValue as AudioSource;
                    if (src == null)
                    {
                        src = mb.GetComponent<AudioSource>();
                        if (src == null)
                        {
                            src = mb.gameObject.AddComponent<AudioSource>();
                            src.playOnAwake = false;
                            src.dopplerLevel = 0f;
                            src.spatialBlend = is2DManager ? 0f : 0.55f;
                            src.rolloffMode = AudioRolloffMode.Linear;
                            src.minDistance = 16f;
                            src.maxDistance = 65f;
                        }
                        srcProp.objectReferenceValue = src;
                        mbDirty = true;
                    }

                    if (src != null)
                    {
                        AudioMixerGroup targetGrp = isUiComp ? lib.uiGroup : (isPlayerComp ? lib.sfxPlayerGroup : lib.sfxWorldGroup);
                        if (src.outputAudioMixerGroup != targetGrp)
                        {
                            src.outputAudioMixerGroup = targetGrp;
                            EditorUtility.SetDirty(src);
                            mbDirty = true;
                        }
                        if (isUiComp && !src.ignoreListenerPause)
                        {
                            src.ignoreListenerPause = true;
                            EditorUtility.SetDirty(src);
                            mbDirty = true;
                        }
                    }
                }

                if (map != null)
                {
                    foreach (var kv in map)
                    {
                        SerializedProperty clipProp = so.FindProperty(kv.Key);
                        if (clipProp != null && clipProp.propertyType == SerializedPropertyType.ObjectReference)
                        {
                            AudioClip targetClip = LoadClip(kv.Value);
                            if (targetClip != null && clipProp.objectReferenceValue != targetClip)
                            {
                                clipProp.objectReferenceValue = targetClip;
                                mbDirty = true;
                            }
                        }
                    }
                }

                if (mbDirty)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(mb);
                    changed = true;
                }
            }

            return changed;
        }

        // -------------------------------------------------------------------
        // 5. Complete 1-to-1 Field Mapping Table (120+ Slots)
        // -------------------------------------------------------------------

        private static readonly Dictionary<string, Dictionary<string, string>> ClipMappings =
            new Dictionary<string, Dictionary<string, string>>
        {
            // Player & UI
            ["OllyTelekinesis"] = new Dictionary<string, string> {
                ["grabSound"] = "SFX/Player/Olly_TK_Grab_01",
                ["releaseSound"] = "SFX/Player/Olly_TK_Release_01",
            },
            ["PlayerSlam"] = new Dictionary<string, string> {
                ["hangSound"] = "SFX/Player/Player_Slam_Hang_01",
                ["impactSound"] = "SFX/Player/Player_Slam_Impact_01",
            },
            ["CharacterSelectUI"] = new Dictionary<string, string> {
                ["navigateClip"] = "SFX/UI/UI_Paper_Hover_01",
                ["confirmClip"] = "SFX/UI/UI_Paper_StampConfirm_01",
            },
            ["SlamButton"] = new Dictionary<string, string> {
                ["pressSound"] = "SFX/Shared/SFX_SlamButton_Press_01",
                ["resetSound"] = "SFX/Shared/SFX_SlamButton_Reset",
            },

            // Chapter 1
            ["BridgeSocket"] = new Dictionary<string, string> { ["snapSound"] = "SFX/Shared/SFX_Socket_Snap_01" },
            ["BrokenBridgeManager"] = new Dictionary<string, string> { ["bridgeCompletedSound"] = "SFX/Shared/SFX_Phase_Fanfare" },
            ["RampSocket"] = new Dictionary<string, string> { ["snapSound"] = "SFX/Shared/SFX_Socket_Snap_02" },
            ["TriangleRampAssemblyManager"] = new Dictionary<string, string> { ["completionSound"] = "SFX/Shared/SFX_Phase_Fanfare" },
            ["Checkpoint"] = new Dictionary<string, string> { ["activateSound"] = "SFX/Shared/SFX_Checkpoint_Activate" },
            ["SceneTransitionTrigger"] = new Dictionary<string, string> { ["transitionSound"] = "SFX/Shared/SFX_Scene_Transition" },
            ["PhaseCheckpointGateController"] = new Dictionary<string, string> {
                ["doorLowerSound"] = "SFX/Shared/SFX_Gate_Open",
                ["activationSound"] = "SFX/Shared/SFX_Checkpoint_Activate",
            },
            ["PressureButton"] = new Dictionary<string, string> {
                ["pressSound"] = "SFX/Shared/SFX_PressureButton_Press",
                ["releaseSound"] = "SFX/Shared/SFX_PressureButton_Release",
            },
            ["WaterHazard"] = new Dictionary<string, string> { ["splashSound"] = "SFX/Shared/SFX_Water_Splash_01" },
            ["MovingLeaf"] = new Dictionary<string, string> { ["bounceSound"] = "SFX/Shared/SFX_BouncyPad_Boing_02" },

            // Chapter 2
            ["BangunRuangGateRow"] = new Dictionary<string, string> {
                ["passSuccessSound"] = "SFX/Shared/SFX_Puzzle_Success",
                ["barrierHitSound"] = "SFX/Shared/SFX_Puzzle_Error",
                ["gateOpenSound"] = "SFX/Shared/SFX_Gate_Open",
            },
            ["BangunRuangObstacle"] = new Dictionary<string, string> {
                ["liftUpSound"] = "SFX/Chapter2/SFX_Ch2_Capsule_LiftUp",
                ["safePassSound"] = "SFX/Shared/SFX_Puzzle_Success",
                ["crashSound"] = "SFX/Chapter2/SFX_Ch2_Capsule_Crash",
            },
            ["BangunRuangPressureButton"] = new Dictionary<string, string> { ["slamSound"] = "SFX/Shared/SFX_SlamButton_Press_01" },
            ["Chapter2CapsuleRideManager"] = new Dictionary<string, string> {
                ["trip1CompleteSound"] = "SFX/Shared/SFX_Phase_Fanfare",
                ["celebrationFanfareSound"] = "SFX/Shared/SFX_Phase_Fanfare",
            },
            ["Fase2AnswerGate"] = new Dictionary<string, string> { ["openSound"] = "SFX/Shared/SFX_Gate_Open" },
            ["Fase2QACoopManager"] = new Dictionary<string, string> { ["chapterCompleteFanfare"] = "SFX/Shared/SFX_Phase_Fanfare" },
            ["Fase2TargetGate"] = new Dictionary<string, string> {
                ["successSound"] = "SFX/Shared/SFX_Puzzle_Success",
                ["wrongCrashSound"] = "SFX/Shared/SFX_Puzzle_Error",
                ["hologramTransitionSound"] = "SFX/Chapter2/SFX_Ch2_Hologram_Transition",
            },
            ["CatapultBoulder"] = new Dictionary<string, string> { ["impactSound"] = "SFX/Chapter2/SFX_Ch2_Boulder_Impact" },
            ["CatapultBucketSocket"] = new Dictionary<string, string> { ["snapSound"] = "SFX/Shared/SFX_Socket_Snap_03" },
            ["CatapultController"] = new Dictionary<string, string> {
                ["loadSound"] = "SFX/Chapter2/SFX_Ch2_Catapult_Load",
                ["launchSound"] = "SFX/Chapter2/SFX_Ch2_Catapult_Launch",
                ["mountSound"] = "SFX/Chapter2/SFX_Ch2_Catapult_Mount",
            },
            ["FenceCraftingMachine"] = new Dictionary<string, string> {
                ["buttonClickSound"] = "SFX/Chapter2/SFX_Ch2_Craft_Click",
                ["craftSound"] = "SFX/Chapter2/SFX_Ch2_Craft_Success",
                ["errorSound"] = "SFX/Shared/SFX_Puzzle_Error",
            },
            ["GrassCraftingMachine"] = new Dictionary<string, string> {
                ["buttonClickSound"] = "SFX/Chapter2/SFX_Ch2_Craft_Click",
                ["modeSwitchSound"] = "SFX/Chapter2/SFX_Ch2_Craft_ModeSwitch",
                ["craftSound"] = "SFX/Chapter2/SFX_Ch2_Craft_Success",
                ["errorSound"] = "SFX/Shared/SFX_Puzzle_Error",
            },
            ["TruckChapterTransition"] = new Dictionary<string, string> {
                ["truckHornSound"] = "SFX/Chapter2/SFX_Ch2_Truck_Horn",
                ["doorOpenSound"] = "SFX/Chapter2/SFX_Ch2_Truck_DoorOpen",
            },
            ["PigMountController"] = new Dictionary<string, string> {
                ["mountSound"] = "SFX/Chapter2/SFX_Ch2_Pig_Mount",
                ["jumpSound"] = "SFX/Chapter2/SFX_Ch2_Pig_Jump",
                ["crashSound"] = "SFX/Chapter2/SFX_Ch2_Pig_Crash",
            },
            ["ScarecrowMissile"] = new Dictionary<string, string> {
                ["launchSound"] = "SFX/Chapter2/SFX_Ch2_Missile_Launch",
                ["explosionSound"] = "SFX/Chapter2/SFX_Ch2_Missile_Explosion",
            },

            // Chapter 2/3 — Minecart Rail Ride (CapsulePodVehicle)
            ["CapsulePodVehicle"] = new Dictionary<string, string> {
                ["mountSound"] = "SFX/Chapter2/SFX_Ch2_Catapult_Mount",
                ["crashSound"] = "SFX/Chapter2/SFX_Ch2_Capsule_Crash",
                ["engineHumSound"] = "SFX/Chapter2/SFX_Ch2_Minecart_RailLoop",
            },
            ["RotatingBarrierGate"] = new Dictionary<string, string> {
                ["gateRotateSound"] = "SFX/Chapter3/SFX_Ch3_Barrier_Rotate",
                ["electricZapSound"] = "SFX/Chapter3/SFX_Ch3_Electric_Zap",
            },
            ["ShapePressureButton"] = new Dictionary<string, string> { ["buttonClickSound"] = "SFX/Shared/SFX_PressureButton_Press" },
            ["FactoryConveyorAndPusher"] = new Dictionary<string, string> { ["pusherExtendSound"] = "SFX/Chapter3/SFX_Ch3_Conveyor_Pusher" },
            ["UfoTractorBeamTransition"] = new Dictionary<string, string> {
                ["ufoHumSound"] = "SFX/Chapter3/SFX_Ch3_UFO_HumLoop",
                ["abductionBeamSound"] = "SFX/Chapter3/SFX_Ch3_Tractor_BeamLoop",
            },
            ["Chapter3IntroSequence"] = new Dictionary<string, string> {
                ["truckReverseBeepSound"] = "SFX/Chapter3/SFX_Ch3_Truck_ReverseBeep",
                ["truckEngineSound"] = "SFX/Chapter3/SFX_Ch3_Truck_EngineLoop",
                ["truckBrakeSound"] = "SFX/Chapter3/SFX_Ch3_Truck_Brake",
                ["garageDoorRollSound"] = "SFX/Chapter3/SFX_Ch3_Garage_RollLoop",
                ["cargoDoorOpenSound"] = "SFX/Chapter2/SFX_Ch2_Truck_DoorOpen",
            },
            ["Chapter3IntroTruckCutscene"] = new Dictionary<string, string> {
                ["garageDoorRollSound"] = "SFX/Chapter3/SFX_Ch3_Garage_RollLoop",
                ["reverseBeeperSound"] = "SFX/Chapter3/SFX_Ch3_Truck_ReverseBeep",
                ["truckBrakeSound"] = "SFX/Chapter3/SFX_Ch3_Truck_Brake",
                ["cargoDoorOpenSound"] = "SFX/Chapter2/SFX_Ch2_Truck_DoorOpen",
            },
            ["FactoryActivationManager"] = new Dictionary<string, string> {
                ["alarmSirenSound"] = "SFX/Chapter3/SFX_Ch3_Factory_Alarm",
                ["buttonClickSound"] = "SFX/Shared/SFX_PressureButton_Press",
            },
            ["FactoryPressureButton"] = new Dictionary<string, string> { ["slamSound"] = "SFX/Shared/SFX_SlamButton_Press_02" },
            ["FactoryCraneController"] = new Dictionary<string, string> {
                ["craneMoveSound"] = "SFX/Chapter3/SFX_Ch3_Crane_MoveLoop",
                ["clawAttachSound"] = "SFX/Chapter3/SFX_Ch3_Claw_Attach",
                ["gateOpenSound"] = "SFX/Shared/SFX_Gate_Open",
            },
            ["HouseSocket"] = new Dictionary<string, string> { ["snapSound"] = "SFX/Shared/SFX_Socket_Snap_01" },
            ["ToyStoryElectromagnet"] = new Dictionary<string, string> {
                ["magnetActivateSound"] = "SFX/Chapter3/SFX_Ch3_Magnet_On",
                ["magnetDeactivateSound"] = "SFX/Chapter3/SFX_Ch3_Magnet_Off",
            },
            ["NetBuildMinigame"] = new Dictionary<string, string> {
                ["perfectHitSound"] = "SFX/Chapter3/SFX_Ch3_Rhythm_Perfect",
                ["normalHitSound"] = "SFX/Chapter3/SFX_Ch3_Rhythm_Normal",
                ["missHitSound"] = "SFX/Chapter3/SFX_Ch3_Rhythm_Miss",
            },
            ["StructureBuilder"] = new Dictionary<string, string> {
                ["slotPlacedSound"] = "SFX/Shared/SFX_Socket_Snap_02",
                ["structureCompletedSound"] = "SFX/Shared/SFX_Phase_Fanfare",
            },
            ["GeometricNet"] = new Dictionary<string, string> { ["foldingCreakSound"] = "SFX/Chapter3/SFX_Ch3_NetFold_Creak" },
            ["NetFoldingMinigame"] = new Dictionary<string, string> {
                ["perfectHitSound"] = "SFX/Chapter3/SFX_Ch3_Rhythm_Perfect",
                ["normalHitSound"] = "SFX/Chapter3/SFX_Ch3_Rhythm_Normal",
                ["missHitSound"] = "SFX/Chapter3/SFX_Ch3_Rhythm_Miss",
                ["allCompletedSound"] = "SFX/Shared/SFX_Phase_Fanfare",
            },
            ["CoopVolumeSlider"] = new Dictionary<string, string> {
                ["slideMovingSound"] = "SFX/Chapter3/SFX_Ch3_Slider_MoveLoop",
                ["targetSuccessSound"] = "SFX/Shared/SFX_Puzzle_Success",
            },
            ["PaintingCraneDipping"] = new Dictionary<string, string> {
                ["craneMoveSound"] = "SFX/Chapter3/SFX_Ch3_Crane_MoveLoop",
                ["splashSound"] = "SFX/Shared/SFX_Water_Splash_02",
                ["clawAttachSound"] = "SFX/Chapter3/SFX_Ch3_Claw_Attach",
                ["completionChime"] = "SFX/Shared/SFX_Phase_Fanfare",
            },
            ["PaintPoolWaterRise"] = new Dictionary<string, string> { ["waterFlowSound"] = "SFX/Chapter3/SFX_Ch3_PaintPool_FlowLoop" },
            ["RollingGarageDoor"] = new Dictionary<string, string> {
                ["garageMotorSound"] = "SFX/Chapter3/SFX_Ch3_Garage_RollLoop",
                ["doorOpenCompleteSound"] = "SFX/Chapter3/SFX_Ch3_Garage_OpenComplete",
            },

            // Chapter 4
            ["UfoBatteryCuboidStation"] = new Dictionary<string, string> {
                ["volumeSuccessSound"] = "SFX/Shared/SFX_Puzzle_Success",
                ["volumeErrorSound"] = "SFX/Shared/SFX_Puzzle_Error",
                ["dualLockClunkSound"] = "SFX/Chapter4/SFX_Ch4_DualLock_Clunk",
            },
            ["UfoHumanCannonController"] = new Dictionary<string, string> {
                ["cannonLoadSound"] = "SFX/Chapter4/SFX_Ch4_Cannon_Load",
                ["cannonFireSound"] = "SFX/Chapter4/SFX_Ch4_Cannon_Fire",
                ["turretMotorSound"] = "SFX/Chapter4/SFX_Ch4_Turret_MotorLoop",
            },
            ["UfoMothershipRoomManager"] = new Dictionary<string, string> {
                ["holeSpawnAlarm"] = "SFX/Chapter4/SFX_Ch4_Mothership_Alarm",
                ["defeatAlarm"] = "SFX/Chapter4/SFX_Ch4_Mothership_DefeatAlarm",
                ["allHolesRepairedFanfare"] = "SFX/Shared/SFX_Phase_Fanfare",
            },
            ["CoopChainController"] = new Dictionary<string, string> {
                ["chainRattleSound"] = "SFX/Chapter4/SFX_Ch4_Chain_Rattle",
                ["chainStrainSound"] = "SFX/Chapter4/SFX_Ch4_Chain_Strain",
            },
            ["EastCubeController"] = new Dictionary<string, string> {
                ["rotateStepSound"] = "SFX/Chapter4/SFX_Ch4_Cube_RotateStep",
                ["dockArrivalSound"] = "SFX/Chapter4/SFX_Ch4_Cube_DockArrival",
            },
            ["RingChamberManager"] = new Dictionary<string, string> {
                ["gateOpenSound"] = "SFX/Shared/SFX_Gate_Open",
                ["chainConnectSound"] = "SFX/Chapter4/SFX_Ch4_Chain_Connect",
            },
            ["UfoCoopExtendableBridge"] = new Dictionary<string, string> { ["bridgeExtendSound"] = "SFX/Chapter4/SFX_Ch4_Bridge_Extend" },
            ["UfoSpinningHammerHazard"] = new Dictionary<string, string> { ["hammerHitSound"] = "SFX/Chapter4/SFX_Ch4_Hammer_Hit" },
            ["UfoLaserBeam"] = new Dictionary<string, string> { ["laserZapSound"] = "SFX/Chapter4/SFX_Ch4_Laser_Zap" },
            ["UfoLaserHazardCore"] = new Dictionary<string, string> {
                ["laserHumSound"] = "SFX/Chapter4/SFX_Ch4_Laser_HumLoop",
                ["levelUpSound"] = "SFX/Chapter4/SFX_Ch4_Laser_LevelUp",
                ["shutdownSound"] = "SFX/Chapter4/SFX_Ch4_Laser_Shutdown",
            },
            ["PrinterConveyorBelt"] = new Dictionary<string, string> {
                ["conveyorRunSound"] = "SFX/Chapter4/SFX_Ch4_Conveyor_RunLoop",
                ["deliveryCompleteSound"] = "SFX/Chapter4/SFX_Ch4_Cube_DockArrival",
            },
            ["UfoFloorPrinterMachine"] = new Dictionary<string, string> {
                ["printLaserSound"] = "SFX/Chapter4/SFX_Ch4_Print_Laser",
                ["printSuccessSound"] = "SFX/Shared/SFX_Puzzle_Success",
                ["printErrorSound"] = "SFX/Shared/SFX_Puzzle_Error",
            },
            ["UfoScannerCapsule"] = new Dictionary<string, string> {
                ["scanHumSound"] = "SFX/Chapter4/SFX_Ch4_Scanner_HumLoop",
                ["scanCompleteSound"] = "SFX/Chapter4/SFX_Ch4_Scanner_Complete",
            },
            ["UfoCylinderVolumeStation"] = new Dictionary<string, string> {
                ["successChime"] = "SFX/Shared/SFX_Puzzle_Success",
                ["errorBuzzer"] = "SFX/Shared/SFX_Puzzle_Error",
            },
            ["UfoSeesawLever"] = new Dictionary<string, string> {
                ["seesawTiltSound"] = "SFX/Chapter4/SFX_Ch4_Seesaw_Tilt",
                ["launchPlayerSound"] = "SFX/Chapter1/SFX_Ch1_Seesaw_Launch",
            },
            ["UfoFloorSocket"] = new Dictionary<string, string> { ["snapSuccessSound"] = "SFX/Shared/SFX_Socket_Snap_03" },
            ["UfoKineticTreadmillCharger"] = new Dictionary<string, string> {
                ["treadmillHumSound"] = "SFX/Chapter4/SFX_Ch4_Treadmill_HumLoop",
                ["fullyChargedFanfare"] = "SFX/Shared/SFX_Phase_Fanfare",
            },

            // Chapter 5
            ["UfoBossController"] = new Dictionary<string, string> {
                ["ufoHumLoopSound"] = "SFX/Chapter3/SFX_Ch3_UFO_HumLoop",
                ["bossHitExplosionSound"] = "SFX/Chapter5/SFX_Ch5_Boss_HitExplosion",
            },
            ["GiantMoonCannon"] = new Dictionary<string, string> {
                ["cannonReadyChime"] = "SFX/Chapter5/SFX_Ch5_MoonCannon_ReadyChime",
                ["cannonFireBoomSound"] = "SFX/Chapter5/SFX_Ch5_MoonCannon_FireBoom",
            },
            ["TheMissingPagesItem"] = new Dictionary<string, string> { ["pageCollectChime"] = "SFX/Chapter5/SFX_Ch5_MissingPage_Collect" },
            ["VictoryEndingManager"] = new Dictionary<string, string> { ["grandFanfareMusic"] = "SFX/Chapter5/SFX_Ch5_GrandVictory_Fanfare" },
            ["CannonLaserReceptor"] = new Dictionary<string, string> {
                ["powerGridOnlineSound"] = "SFX/Chapter5/SFX_Ch5_PowerGrid_Online",
                ["cannonFullyChargedHum"] = "SFX/Chapter5/SFX_Ch5_Cannon_ChargedHumLoop",
            },
            ["CapsuleVolumePuzzleManager"] = new Dictionary<string, string> {
                ["buttonClickSound"] = "SFX/Shared/SFX_PressureButton_Press",
                ["errorBuzzerSound"] = "SFX/Shared/SFX_Puzzle_Error",
                ["successChimeSound"] = "SFX/Shared/SFX_Puzzle_Success",
                ["hydraulicOpenSound"] = "SFX/Chapter5/SFX_Ch5_Hydraulic_Open",
            },
            ["LaserMirror"] = new Dictionary<string, string> {
                ["alignSuccessChime"] = "SFX/Shared/SFX_Puzzle_Success",
                ["rotateHumSound"] = "SFX/Chapter5/SFX_Ch5_Mirror_RotateHumLoop",
            },
            ["SolarLaserEmitter"] = new Dictionary<string, string> {
                ["valveOpenSound"] = "SFX/Chapter5/SFX_Ch5_Solar_ValveOpen",
                ["laserHumSound"] = "SFX/Chapter4/SFX_Ch4_Laser_HumLoop",
            },
            ["HighLedgePartDropLever"] = new Dictionary<string, string> {
                ["leverPullSound"] = "SFX/Chapter5/SFX_Ch5_Lever_Pull",
                ["hatchOpenSound"] = "SFX/Chapter5/SFX_Ch5_Hatch_Open",
            },
            ["RocketAssemblerLoader"] = new Dictionary<string, string> {
                ["partSnapSound"] = "SFX/Shared/SFX_Socket_Snap_01",
                ["rocketFullyAssembledFanfare"] = "SFX/Shared/SFX_Phase_Fanfare",
                ["chamberLoadSound"] = "SFX/Chapter5/SFX_Ch5_Rocket_ChamberLoad",
            },
        };

        private static Dictionary<string, string> GetClipMappingForType(string typeName)
        {
            return ClipMappings.TryGetValue(typeName, out var map) ? map : null;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            assetPath = assetPath.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string[] parts = assetPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(cur, parts[i]);
                }
                cur = next;
            }
        }

        private static string GetPath(Transform t)
        {
            var sb = new StringBuilder(t.name);
            while (t.parent != null)
            {
                t = t.parent;
                sb.Insert(0, t.name + "/");
            }
            return sb.ToString();
        }
    }
}
