using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace PolyAndOlly.Audio
{
    [Serializable]
    public class SceneMusicEntry
    {
        public string sceneKey;
        public AudioClip baseStem;
        public AudioClip actionStem;
        public float bpm = 120f;
        public int beatsPerBar = 4;
        public AudioClip ambienceLoop;
        [Range(0f, 1f)] public float ambienceVolume = 0.45f;
    }

    /// <summary>
    /// Centralized audio catalog loaded from Resources/Audio/AudioLibrary.asset.
    /// Holds Mixer routing, UI Tearaway cues, Player Co-op cues, Shared cues, and Adaptive BGM/Ambience.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "Poly & Olly/Audio/Audio Library")]
    public class AudioLibrarySO : ScriptableObject
    {
        [Header("AudioMixer & Snapshots")]
        public AudioMixer masterMixer;
        public AudioMixerGroup masterGroup;
        public AudioMixerGroup musicDuckGroup;
        public AudioMixerGroup musicGroup;
        public AudioMixerGroup sfxGroup;
        public AudioMixerGroup sfxPlayerGroup;
        public AudioMixerGroup sfxWorldGroup;
        public AudioMixerGroup sfxAmbienceGroup;
        public AudioMixerGroup uiGroup;
        public AudioMixerGroup fanfareGroup;
        public AudioMixerSnapshot gameplaySnapshot;
        public AudioMixerSnapshot pausedSnapshot;

        [Header("UI — Tearaway Paper Craft")]
        public SoundEventSO uiHover;
        public SoundEventSO uiClick;
        public SoundEventSO uiStampConfirm;
        public SoundEventSO uiBack;
        public SoundEventSO uiPageTurn;
        public SoundEventSO uiTabFlip;
        public SoundEventSO uiSliderTick;
        public SoundEventSO uiDialogOpen;
        public SoundEventSO uiDialogClose;
        public SoundEventSO uiJournalOpen;
        public SoundEventSO uiJournalClose;
        public SoundEventSO uiLobbyChipMove;
        public SoundEventSO uiLobbyChipBlocked;
        public SoundEventSO uiLobbyReadyPoly;
        public SoundEventSO uiLobbyReadyOlly;
        public SoundEventSO uiLobbyAllReadyStart;

        [Header("Player — Footsteps")]
        public SoundEventSO footstepCardboard;
        public SoundEventSO footstepGrass;
        public SoundEventSO footstepWood;
        public SoundEventSO footstepStone;
        public SoundEventSO footstepMetal;
        public SoundEventSO footstepWater;

        [Header("Player — Actions & Vocals")]
        public SoundEventSO polyJump;
        public SoundEventSO polyDoubleJump;
        public SoundEventSO ollyJump;
        public SoundEventSO landSoft;
        public SoundEventSO landHeavy;
        public SoundEventSO slamHang;
        public SoundEventSO slamDescent;
        public SoundEventSO slamImpact;
        public SoundEventSO polyGrow;
        public SoundEventSO polyShrink;
        public SoundEventSO ollyTkGrab;
        public SoundEventSO ollyTkRelease;
        public AudioClip ollyTkHoldLoop;
        public SoundEventSO polyChirpHappy;
        public SoundEventSO polyChirpEffort;
        public SoundEventSO ollyChirpHappy;
        public SoundEventSO ollyChirpEffort;
        public SoundEventSO npcPopInSparkle;

        [Header("Shared & Legacy Synth Upgrades")]
        public SoundEventSO sharedSlamButtonPress;
        public SoundEventSO sharedSlamButtonReset;
        public SoundEventSO sharedPressurePress;
        public SoundEventSO sharedPressureRelease;
        public SoundEventSO sharedSocketSnap;
        public SoundEventSO sharedCheckpoint;
        public SoundEventSO sharedBreadcrumb;
        public SoundEventSO sharedBouncyPad;
        public SoundEventSO sharedWaterSplash;
        public SoundEventSO sharedGateOpen;
        public SoundEventSO sharedSuccess;
        public SoundEventSO sharedError;
        public SoundEventSO sharedPhaseFanfare;
        public SoundEventSO sharedTransition;

        public SoundEventSO ch4PencilSelect;
        public SoundEventSO ch4Backspace;
        public SoundEventSO ch4FencePop;
        public SoundEventSO ch4WaterGrow;
        public SoundEventSO ch4StonePlace;
        public SoundEventSO ch1GlassChime;
        public SoundEventSO ch1GlassShatter;
        public SoundEventSO ch5GrandVictory;

        [Header("Cross-Chapter Revisi Systems")]
        public SoundEventSO sharedCheckpointGentle;
        public SoundEventSO sharedRespawnPop;
        public SoundEventSO sharedCircleZoneStep;
        public SoundEventSO sharedCircleZoneLock;
        public SoundEventSO sharedStudyBookOpen;
        public SoundEventSO sharedStudyBookClose;

        [Header("Chapter 1 — Adventure Obstacles & Glass Bridge")]
        public AudioClip ch1DropPodFallLoop;
        public SoundEventSO ch1DropPodLand;
        public SoundEventSO ch1ChasingLogStart;
        public AudioClip ch1ChasingLogRollLoop;
        public SoundEventSO ch1ChasingLogHit;
        public SoundEventSO ch1PendulumWhoosh;
        public SoundEventSO ch1PendulumBonk;
        public AudioClip ch1RotatingLogLoop;
        public AudioClip ch1WindZoneLoop;
        public SoundEventSO ch1WindGeneratorSpinUp;
        public AudioClip ch1WindGeneratorLoop;
        public SoundEventSO ch1SlidingBarrierMove;
        public SoundEventSO ch1BreakPot;
        public SoundEventSO ch1BreakOrigami;
        public SoundEventSO ch1TimingTileTick;
        public SoundEventSO ch1TimingTileFlip;
        public SoundEventSO ch1BridgeCreak;
        public AudioClip ch1RaftWaterLoop;
        public AudioClip ch1GateStoneGrindLoop;
        public SoundEventSO ch1SeesawWeak;
        public SoundEventSO ch1SeesawLaunch;
        public SoundEventSO ch1SymbolPlateNote;
        public SoundEventSO ch1ReunionGateOpen;
        public SoundEventSO ch1GlassTurnSwitch;

        [Header("Chapter 2 — Capsule Ride, Ice Boulder & Glider")]
        public SoundEventSO ch2CapsuleLaneSwitch;
        public SoundEventSO ch2CapsuleBrake;
        public SoundEventSO ch2StationBell;
        public SoundEventSO ch2IceBoulderCrack;
        public SoundEventSO ch2IceBoulderShatter;
        public SoundEventSO ch2BigDoorFall;
        public SoundEventSO ch2BigDoorSlam;
        public AudioClip ch2MinecartRailLoop;
        public AudioClip ch2GliderSputterEngine;
        public SoundEventSO ch2IceSkateGlide;
        public SoundEventSO ch2SnowballRollLoop;
        public SoundEventSO ch2SnowballShatter;

        [Header("Chapter 3 — Net Build & Portal")]
        public SoundEventSO ch3NetFoldCrease;
        public SoundEventSO ch3SolidFlyWhoosh;
        public SoundEventSO ch3NetRespawnPop;
        public AudioClip ch3PortalVortexLoop;

        [Header("Chapter 4 — Garden, Well & Pond")]
        public SoundEventSO ch4PumpBellows;
        public SoundEventSO ch4PondFishSplash;
        public SoundEventSO ch4GardenBloom;

        [Header("Chapter 5 — Surface/Volume, Vacuum & Ending")]
        public SoundEventSO ch5PigeonFlapCoo;
        public SoundEventSO ch5TentUnfold;
        public AudioClip ch5WindmillLoop;
        public SoundEventSO ch5DrawbridgeCreakThud;
        public SoundEventSO ch5CablePowerSurge;
        public SoundEventSO ch5VacuumStart;
        public SoundEventSO ch5VacuumStop;
        public AudioClip ch5VacuumHumLoop;
        public SoundEventSO ch5VacuumSliderMove;
        public SoundEventSO ch5VacuumSuckLeaf;
        public SoundEventSO ch5VacuumEjectPaper;
        public SoundEventSO ch5LeafRustleSuck;
        public SoundEventSO ch5PageDriftSparkle;

        [Header("VFX & Game Feel Juice")]
        public SoundEventSO playerSkidPaper;
        public SoundEventSO playerAirWhooshBounce;
        public SoundEventSO vfxConfettiPopper;
        public SoundEventSO vfxSlamSubImpact;
        public SoundEventSO vfxTkTargetLock;
        public SoundEventSO vfxComboChime;

        [Header("Scene Adaptive Music & Ambience")]
        public List<SceneMusicEntry> sceneMusic = new List<SceneMusicEntry>();

        public SceneMusicEntry FindMusicForScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || sceneMusic == null) return null;
            for (int i = 0; i < sceneMusic.Count; i++)
            {
                var entry = sceneMusic[i];
                if (entry != null && !string.IsNullOrEmpty(entry.sceneKey) &&
                    sceneName.IndexOf(entry.sceneKey, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return entry;
                }
            }
            return null;
        }
    }
}
