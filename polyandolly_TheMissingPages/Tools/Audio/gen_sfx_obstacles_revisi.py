"""
Phase 5 Audio Generator — Chapter 1-5 Revisi Obstacles & Challenges SFX Pack
============================================================================
Synthesizes ~50 tactile, physical-modeled WAV assets covering every silent or
placeholder obstacle/challenge audited across SC_Chapter1-Revisi .. SC_Chapter5-Revisi,
plus Cross-Chapter systems (Checkpoint, Respawn, CircleZone, StudyBook).
"""

from __future__ import annotations

import os
import sys
import math
from typing import List

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dsp_core import (
    SR,
    time_axis,
    adsr,
    exp_decay,
    smooth_fade,
    filter_lp,
    filter_hp,
    filter_bp,
    peak_eq,
    resonant_bp,
    soft_saturate,
    pink_noise,
    brown_noise,
    modal_resonator,
    mallet_impulse,
    karplus_strong,
    paper_friction,
    pitch_env_tone,
    sub_punch,
    fm_tone,
    formant_chirp,
    room_reverb,
    wrap_seamless_loop,
    mix_layers,
    master_and_save,
)

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SFX_ROOT = os.path.join(ROOT, "Assets", "Audio", "SFX")


def save_sfx(
    results: List[dict],
    folder: str,
    name: str,
    sig: np.ndarray,
    lufs: float = -19.0,
    stereo: bool = False,
    is_loop: bool = False,
) -> None:
    path = os.path.join(SFX_ROOT, folder, f"{name}.wav")
    # Keep continuous world loops gentle (<= -23 LUFS) while boosting transient SFX (+3.5 dB)
    eff_lufs = min(-23.0, lufs) if is_loop else min(-14.5, lufs + 3.5)
    results.append(master_and_save(path, sig, target_lufs=eff_lufs, stereo=stereo, is_loop=is_loop))


def make_loop(sig: np.ndarray, dur_sec: float, fade_sec: float = 0.25) -> np.ndarray:
    need = int(round((dur_sec + fade_sec) * SR))
    if len(sig) > need:
        sig = sig[:need]
    return wrap_seamless_loop(sig, fade_sec=fade_sec)


# ---------------------------------------------------------------------------
# A. Cross-Chapter (Shared across Ch1-5)
# ---------------------------------------------------------------------------

def gen_cross_chapter(results: List[dict]) -> None:
    rng = np.random.default_rng(5100)

    # 1. SimpleCheckpoint gentle kalimba chime ("ting-liing~")
    n1 = modal_resonator(mallet_impulse(int(round(0.32 * SR)), 0.72, rng=rng), [(659.25, 0.16, 1.0), (1318.5, 0.07, 0.32)])
    n2 = modal_resonator(mallet_impulse(int(round(0.42 * SR)), 0.72, rng=rng), [(987.77, 0.22, 1.0), (1975.5, 0.09, 0.30)])
    save_sfx(results, "Shared", "SFX_Checkpoint_Gentle", room_reverb(mix_layers((n1 * 0.72, 0.0), (n2 * 0.85, 0.085)), 0.45, 0.22), lufs=-21.5)

    # 2. PlayerRespawnSystem ("wuuup... POP!")
    fold_whoosh = paper_friction(0.24, center_hz=1700.0, bandwidth_hz=1600.0, grit=0.45, rng=rng) * adsr(int(round(0.24 * SR)), 0.02, 0.08, 0.65, 0.08)
    rise = pitch_env_tone(220.0, 680.0, 0.20, curve="sqrt", harmonics=(1.0, 0.28)) * adsr(int(round(0.20 * SR)), 0.015, 0.05, 0.7, 0.05)
    pop = pitch_env_tone(340.0, 920.0, 0.11, curve="bounce", harmonics=(1.0, 0.3)) * exp_decay(int(round(0.11 * SR)), 0.038)
    spark = modal_resonator(mallet_impulse(int(round(0.22 * SR)), 0.8, rng=rng), [(1046.5, 0.10, 0.85), (1567.98, 0.07, 0.4)])
    save_sfx(results, "Shared", "SFX_Respawn_Pop", room_reverb(mix_layers((fold_whoosh * 0.65, 0.0), (rise * 0.55, 0.0), (pop * 0.85, 0.15), (spark * 0.45, 0.16)), 0.38, 0.16), lufs=-19.0)

    # 3. CheckpointCircleZone Step ("tung!") & Lock ("TING-TING!")
    step_ch = modal_resonator(mallet_impulse(int(round(0.26 * SR)), 0.75, rng=rng), [(440.0, 0.12, 1.0), (880.0, 0.05, 0.35), (220.0, 0.08, 0.3)])
    save_sfx(results, "Shared", "SFX_CircleZone_Step", room_reverb(step_ch, 0.35, 0.16), lufs=-20.0)

    lk1 = modal_resonator(mallet_impulse(int(round(0.34 * SR)), 0.78, rng=rng), [(587.33, 0.16, 0.9), (1174.66, 0.07, 0.35)])
    lk2 = modal_resonator(mallet_impulse(int(round(0.42 * SR)), 0.78, rng=rng), [(880.0, 0.22, 1.0), (1760.0, 0.09, 0.4)])
    lk3 = modal_resonator(mallet_impulse(int(round(0.45 * SR)), 0.78, rng=rng), [(1174.66, 0.24, 0.9), (2349.3, 0.09, 0.3)])
    save_sfx(results, "Shared", "SFX_CircleZone_Lock", room_reverb(mix_layers((lk1 * 0.7, 0.0), (lk2 * 0.8, 0.065), (lk3 * 0.75, 0.13)), 0.5, 0.22), lufs=-18.5)

    # 4. GeometryStudyGuideUI Tearaway Pop-Up Geometry Book Open & Close (zero sub-bass boom!)
    open_f1 = paper_friction(0.24, center_hz=1450.0, bandwidth_hz=1300.0, grit=0.45, crackle_rate=40.0, rng=rng) * adsr(int(round(0.24 * SR)), 0.015, 0.08, 0.60, 0.09)
    open_f2 = paper_friction(0.15, center_hz=2050.0, bandwidth_hz=1400.0, grit=0.40, crackle_rate=35.0, rng=rng) * exp_decay(int(round(0.15 * SR)), 0.048)
    wood_hinge = modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.55, rng=rng), [(290.0, 0.04, 0.8), (580.0, 0.02, 0.4)]) * 0.45
    open_layers = [(open_f1 * 0.72, 0.0), (open_f2 * 0.65, 0.095), (wood_hinge, 0.015)]
    for k, fn in enumerate([523.25, 659.25, 783.99]):
        mar = modal_resonator(mallet_impulse(int(round(0.30 * SR)), 0.58, rng=rng), [(fn, 0.16, 0.9), (fn * 2.0, 0.07, 0.25)])
        uke = karplus_strong(fn, 0.30, brightness=0.42, damping=0.995, rng=rng)
        open_layers.append((mar * 0.46 + uke * 0.24, 0.03 + k * 0.055))
    study_open_mix = filter_lp(filter_hp(mix_layers(*open_layers), 160.0, order=2), 3900.0, order=2)
    save_sfx(results, "Shared", "SFX_StudyBook_Open", room_reverb(study_open_mix, 0.34, 0.14), lufs=-19.5, stereo=True)

    cl_f = paper_friction(0.16, center_hz=1350.0, bandwidth_hz=1200.0, grit=0.45, crackle_rate=35.0, rng=rng) * exp_decay(int(round(0.16 * SR)), 0.048)
    cl_wood = modal_resonator(mallet_impulse(int(round(0.16 * SR)), 0.58, rng=rng), [(310.0, 0.035, 0.85), (210.0, 0.045, 0.60), (620.0, 0.016, 0.30)]) * 0.62
    cl_n1 = modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.55, rng=rng), [(392.0, 0.075, 0.8)]) * 0.36
    cl_n2 = modal_resonator(mallet_impulse(int(round(0.22 * SR)), 0.52, rng=rng), [(261.63, 0.09, 0.85)]) * 0.40
    study_close_mix = filter_lp(filter_hp(mix_layers((cl_f * 0.68, 0.0), (cl_wood, 0.025), (cl_n1, 0.01), (cl_n2, 0.065)), 160.0, order=2), 3400.0, order=2)
    save_sfx(results, "Shared", "SFX_StudyBook_Close", room_reverb(study_close_mix, 0.25, 0.11), lufs=-20.0, stereo=True)


# ---------------------------------------------------------------------------
# B. Chapter 1 — Adventure Obstacles & Glass Bridge
# ---------------------------------------------------------------------------

def gen_chapter1_revisi(results: List[dict]) -> None:
    rng = np.random.default_rng(5200)

    # 1. SkyDropPodIntro: Fall Wind Loop ("fiuuuu...") & Landing+Origami Unfold ("WUUUSH—DUK! KREK-POP!")
    t2 = time_axis(2.6)
    wind_fall = (
        filter_bp(pink_noise(len(t2), rng), 320.0, 1600.0) * (0.65 + 0.35 * np.sin(2 * math.pi * 0.5 * t2))
        + 0.18 * np.sin(2 * math.pi * 240.0 * t2 + 0.5 * np.sin(2 * math.pi * 1.5 * t2))
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_DropPod_FallLoop", make_loop(wind_fall, 2.2, 0.3), lufs=-23.5, is_loop=True)

    pod_land = mix_layers(
        (sub_punch(0.28, 155.0, 44.0, 1.7) * 0.95, 0.0),
        (paper_friction(0.32, center_hz=2000.0, bandwidth_hz=2200.0, grit=0.75, rng=rng) * exp_decay(int(round(0.32 * SR)), 0.10) * 0.85, 0.05),
        (modal_resonator(mallet_impulse(int(round(0.28 * SR)), 0.8, rng=rng), [(523.25, 0.12, 0.8), (783.99, 0.14, 0.85), (1046.5, 0.15, 0.7)]), 0.18),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_DropPod_Land", room_reverb(pod_land, 0.48, 0.20), lufs=-17.5)

    # 2. ChasingLogObstacle: Start ("GEDEBUK—GRRR!"), RollLoop ("du-du-du-du..."), Hit ("BRAK—BONK!")
    log_start = mix_layers(
        (sub_punch(0.38, 130.0, 36.0, 2.0) * 1.0, 0.0),
        (modal_resonator(mallet_impulse(int(round(0.34 * SR)), 0.7, rng=rng), [(115.0, 0.14, 1.0), (245.0, 0.07, 0.55)]), 0.0),
        (filter_lp(brown_noise(int(round(0.45 * SR)), rng), 420.0) * exp_decay(int(round(0.45 * SR)), 0.18) * 0.9, 0.03),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_ChasingLog_Start", room_reverb(log_start, 0.52, 0.20), lufs=-17.0)

    # Rolling log rumble with rhythmic thuds ("du-du-du-du-du...")
    t_log = time_axis(2.4)
    # 5.0 Hz pulse -> 10 exact beats in 2.0s loop
    thud_env = 0.45 + 0.55 * (0.5 + 0.5 * np.sin(2 * math.pi * 5.0 * t_log)) ** 2
    rumble = (
        filter_lp(brown_noise(len(t_log), rng), 260.0) * 1.15 * thud_env
        + filter_bp(pink_noise(len(t_log), rng), 240.0, 950.0) * 0.48 * thud_env
        + 0.30 * np.sin(2 * math.pi * 65.0 * t_log) * thud_env
        + 0.16 * np.sin(2 * math.pi * 130.0 * t_log) * (0.5 + 0.5 * np.sin(2 * math.pi * 10.0 * t_log))
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_ChasingLog_RollLoop", make_loop(rumble, 2.0, 0.25), lufs=-20.5, is_loop=True)

    log_hit = mix_layers(
        (sub_punch(0.30, 145.0, 38.0, 1.9) * 1.0, 0.0),
        (modal_resonator(mallet_impulse(int(round(0.24 * SR)), 0.85, rng=rng), [(170.0, 0.08, 1.0), (380.0, 0.04, 0.65)]), 0.0),
        (pitch_env_tone(280.0, 560.0, 0.16, curve="bounce", harmonics=(1.0, 0.25)) * exp_decay(int(round(0.16 * SR)), 0.055) * 0.48, 0.02),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_ChasingLog_Hit", room_reverb(log_hit, 0.42, 0.18), lufs=-17.0)

    # 3. SwingingPendulumObstacle: Whoosh ("SWUUUSH...") & Bonk ("BONGK—WUUUI!")
    n_sw = int(round(0.42 * SR))
    sw_env = np.sin(math.pi * np.linspace(0.0, 1.0, n_sw)) ** 1.4
    p_whoosh = mix_layers(
        (filter_bp(pink_noise(n_sw, rng), 220.0, 1450.0) * sw_env * 0.9, 0.0),
        (pitch_env_tone(180.0, 95.0, 0.42, curve="sqrt") * sw_env * 0.35, 0.0),
        (modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.55, rng=rng), [(620.0, 0.04, 0.45), (1120.0, 0.02, 0.25)]) * 0.32, 0.10),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_Pendulum_Whoosh", room_reverb(p_whoosh, 0.36, 0.14), lufs=-21.0)

    p_bonk = mix_layers(
        (sub_punch(0.24, 165.0, 50.0, 1.7) * 0.92, 0.0),
        (modal_resonator(mallet_impulse(int(round(0.22 * SR)), 0.85, rng=rng), [(220.0, 0.075, 1.0), (490.0, 0.035, 0.6)]), 0.0),
        (pitch_env_tone(240.0, 740.0, 0.22, curve="bounce", harmonics=(1.0, 0.28)) * exp_decay(int(round(0.22 * SR)), 0.075) * 0.58, 0.015),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_Pendulum_Bonk", room_reverb(p_bonk, 0.40, 0.17), lufs=-17.5)

    # 4. RotatingLogObstacle: Creaking Wood Loop ("krek-krek-gruk...")
    t_rot = time_axis(2.4)
    rot_pulse = (0.4 + 0.6 * (0.5 + 0.5 * np.sin(2 * math.pi * 2.5 * t_rot)) ** 3)
    rot_sig = (
        filter_bp(pink_noise(len(t_rot), rng), 260.0, 1100.0) * 0.55 * rot_pulse
        + 0.26 * np.sin(2 * math.pi * 110.0 * t_rot + 0.6 * np.sin(2 * math.pi * 2.5 * t_rot)) * rot_pulse
        + 0.15 * np.sin(2 * math.pi * 315.0 * t_rot) * (0.5 + 0.5 * np.sin(2 * math.pi * 5.0 * t_rot))
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_RotatingLog_Loop", make_loop(rot_sig, 2.0, 0.25), lufs=-24.0, is_loop=True)

    # 5. PeriodicWindZoneObstacle: Warm Natural Breeze Loop (no 340 Hz drone, no harsh HF hiss)
    t_w = time_axis(2.6)
    gust_mod = 0.60 + 0.40 * np.sin(2 * math.pi * (1.0 / 2.2) * t_w)
    w_zone = (
        filter_bp(pink_noise(len(t_w), rng), 210.0, 1450.0) * 0.88 * gust_mod
        + filter_bp(brown_noise(len(t_w), rng), 85.0, 320.0) * 0.48 * gust_mod
    )
    w_zone = filter_lp(w_zone, 1650.0, order=2)
    save_sfx(results, "Chapter1", "SFX_Ch1_WindZone_Loop", make_loop(w_zone, 2.2, 0.3), lufs=-26.5, is_loop=True)

    # 6. DualSlamWindGenerator: SpinUp & Soft Cardboard-Blade Updraft Loop
    n_sp = int(round(0.75 * SR))
    spin_tone = pitch_env_tone(95.0, 420.0, 0.75, curve="sqrt", harmonics=(1.0, 0.38, 0.14)) * adsr(n_sp, 0.03, 0.1, 0.80, 0.12)
    spin_air = filter_bp(pink_noise(n_sp, rng), 320.0, 2200.0) * np.linspace(0.15, 0.9, n_sp)
    save_sfx(results, "Chapter1", "SFX_Ch1_WindGenerator_SpinUp", room_reverb(filter_lp(mix_layers((spin_tone * 0.70, 0.0), (spin_air * 0.60, 0.05)), 2600.0), 0.40, 0.16), lufs=-22.0)

    blade_env = 0.52 + 0.48 * (0.5 + 0.5 * np.sin(2 * math.pi * (6.0 / 2.2) * t_w)) ** 2
    upd = (
        filter_bp(pink_noise(len(t_w), rng), 240.0, 1450.0) * 0.85 * blade_env
        + filter_bp(brown_noise(len(t_w), rng), 90.0, 360.0) * 0.45
        + 0.14 * np.sin(2 * math.pi * (198.0 / 2.2) * t_w) * blade_env
    )
    upd = filter_lp(upd, 2100.0, order=2)
    save_sfx(results, "Chapter1", "SFX_Ch1_WindGenerator_Loop", make_loop(upd, 2.2, 0.3), lufs=-26.0, is_loop=True)

    # 7. SlidingLaneBarrier ("kreeek—duk!" soft damped wood glide, zero harsh paper hiss)
    sl_fr = filter_bp(brown_noise(int(round(0.22 * SR)), rng), 180.0, 520.0) * adsr(int(round(0.22 * SR)), 0.02, 0.08, 0.55, 0.07)
    sl_th = modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.65, rng=rng), [(145.0, 0.045, 0.9), (310.0, 0.02, 0.45)])
    save_sfx(results, "Chapter1", "SFX_Ch1_SlidingBarrier_Move", room_reverb(filter_lp(mix_layers((sl_fr * 0.78, 0.0), (sl_th * 0.65, 0.16)), 1400.0), 0.24, 0.10), lufs=-24.0)

    # 8. BreakableForestProp — Ceramic Pot / Wooden Crate Shatter ("PRAK—KRAKKK—kleting-klotak!")
    for idx in range(1, 3):
        r2 = np.random.default_rng(5230 + idx)
        layers = [
            (sub_punch(0.16, 190.0, 62.0, 1.6) * 0.75, 0.0),
            (filter_bp(pink_noise(int(round(0.26 * SR)), r2), 900.0, 5600.0) * exp_decay(int(round(0.26 * SR)), 0.07) * 0.85, 0.0),
        ]
        freqs = [680.0, 1140.0, 1680.0, 2320.0, 890.0, 1450.0]
        for k, fn in enumerate(freqs):
            sh = modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.9, rng=r2), [(fn * (0.95 + 0.07 * idx), 0.045, 0.9), (fn * 1.72, 0.02, 0.45)])
            layers.append((sh * (0.55 - k * 0.05), k * 0.032))
        save_sfx(results, "Chapter1", f"SFX_Ch1_Break_Pot_{idx:02d}", room_reverb(mix_layers(*layers), 0.36, 0.16), lufs=-17.5)

    # 9. BreakableOrigamiBarrier — Cardboard Wall Tear ("BREEET—KRETEK—POOF!")
    for idx in range(1, 3):
        r2 = np.random.default_rng(5240 + idx)
        tear = paper_friction(0.34, center_hz=1550.0 + idx * 140.0, bandwidth_hz=2600.0, grit=0.92, rng=r2) * adsr(int(round(0.34 * SR)), 0.008, 0.10, 0.68, 0.10)
        punch = sub_punch(0.18, 150.0, 52.0, 1.5) * 0.78
        flutter = paper_friction(0.24, center_hz=2900.0, bandwidth_hz=2400.0, grit=0.6, rng=r2) * exp_decay(int(round(0.24 * SR)), 0.09)
        save_sfx(results, "Chapter1", f"SFX_Ch1_Break_Origami_{idx:02d}", room_reverb(mix_layers((punch, 0.0), (tear * 0.95, 0.0), (flutter * 0.65, 0.12)), 0.36, 0.15), lufs=-17.5)

    # 10. TimingPatternTilesObstacle — Mario 3D World Woodblock Tick ("tik!") & Flip ("KLEP—FUP!")
    tick = modal_resonator(mallet_impulse(int(round(0.11 * SR)), 0.88, rng=rng), [(960.0, 0.025, 1.0), (1940.0, 0.012, 0.45)])
    save_sfx(results, "Chapter1", "SFX_Ch1_TimingTile_Tick", room_reverb(tick, 0.22, 0.08), lufs=-19.5)

    flip = mix_layers(
        (paper_friction(0.14, center_hz=2100.0, bandwidth_hz=1800.0, grit=0.6, rng=rng) * exp_decay(int(round(0.14 * SR)), 0.045) * 0.8, 0.0),
        (modal_resonator(mallet_impulse(int(round(0.15 * SR)), 0.82, rng=rng), [(360.0, 0.04, 0.9), (740.0, 0.02, 0.45)]), 0.02),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_TimingTile_Flip", room_reverb(flip, 0.28, 0.12), lufs=-19.0)

    # 11. AnimatedBridgeOrLadder ("kreeek—DUK!") & CoopMovingRaft ("cipluk-cipluk-shhh...")
    br_creak = mix_layers(
        (pitch_env_tone(240.0, 155.0, 0.48, curve="sqrt", harmonics=(1.0, 0.55, 0.3)) * adsr(int(round(0.48 * SR)), 0.03, 0.12, 0.7, 0.12) * 0.55, 0.0),
        (paper_friction(0.45, center_hz=720.0, bandwidth_hz=800.0, grit=0.82, rng=rng) * adsr(int(round(0.45 * SR)), 0.03, 0.12, 0.65, 0.10) * 0.65, 0.0),
        (sub_punch(0.22, 145.0, 48.0, 1.6) * 0.9, 0.42),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_Bridge_Creak", room_reverb(br_creak, 0.45, 0.18), lufs=-18.5)

    t_rf = time_axis(2.5)
    lap = 0.55 + 0.45 * np.sin(2 * math.pi * 2.5 * t_rf)
    raft_w = filter_bp(pink_noise(len(t_rf), rng), 350.0, 2400.0) * 0.72 * lap + filter_bp(brown_noise(len(t_rf), rng), 110.0, 520.0) * 0.45
    save_sfx(results, "Chapter1", "SFX_Ch1_Raft_WaterLoop", make_loop(raft_w, 2.0, 0.3), lufs=-23.5, is_loop=True)

    # 12. TelekinesisCounterweightGate Stone Grind Loop ("GRRREK-krek-krek...")
    t_st = time_axis(2.4)
    st_grind = filter_bp(brown_noise(len(t_st), rng), 70.0, 380.0) * 0.95 + filter_bp(pink_noise(len(t_st), rng), 340.0, 1250.0) * 0.52
    save_sfx(results, "Chapter1", "SFX_Ch1_Gate_StoneGrindLoop", make_loop(st_grind, 2.0, 0.25), lufs=-22.0, is_loop=True)

    # 13. WeightSeesawObstacle: Weak Bounce ("tok-boing...") & Giant Launch ("DUG—TWOOOING—WUUUII!")
    w_weak = mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.16 * SR)), 0.72, rng=rng), [(220.0, 0.05, 0.9), (440.0, 0.025, 0.35)]), 0.0),
        (pitch_env_tone(210.0, 310.0, 0.18, curve="bounce") * exp_decay(int(round(0.18 * SR)), 0.06) * 0.55, 0.02),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_Seesaw_Weak", room_reverb(w_weak, 0.30, 0.12), lufs=-20.0)

    w_launch = mix_layers(
        (sub_punch(0.24, 160.0, 46.0, 1.7) * 0.95, 0.0),
        (pitch_env_tone(185.0, 960.0, 0.42, curve="bounce", harmonics=(1.0, 0.4, 0.18)) * exp_decay(int(round(0.42 * SR)), 0.16) * 0.85, 0.02),
        (paper_friction(0.30, center_hz=2300.0, bandwidth_hz=2000.0, grit=0.45, rng=rng) * exp_decay(int(round(0.30 * SR)), 0.10) * 0.55, 0.04),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_Seesaw_Launch", room_reverb(w_launch, 0.45, 0.18), lufs=-17.0)

    # 14. SimpleSymbolPlatePuzzle Marimba Note ("DO-RE-MI!") & ReunionGate Open ("GRRR—TRIIING!")
    sym = modal_resonator(mallet_impulse(int(round(0.32 * SR)), 0.76, rng=rng), [(523.25, 0.16, 1.0), (1046.5, 0.06, 0.38), (2093.0, 0.025, 0.15)])
    save_sfx(results, "Chapter1", "SFX_Ch1_SymbolPlate_Note", room_reverb(sym, 0.38, 0.18), lufs=-19.0)

    reun_layers = [
        (sub_punch(0.30, 130.0, 42.0, 1.6) * 0.8, 0.0),
        (filter_bp(brown_noise(int(round(0.55 * SR)), rng), 80.0, 450.0) * adsr(int(round(0.55 * SR)), 0.04, 0.15, 0.65, 0.16) * 0.65, 0.0),
    ]
    for k, fn in enumerate((523.25, 659.25, 783.99, 1046.50)):
        bell = modal_resonator(mallet_impulse(int(round(0.50 * SR)), 0.78, rng=rng), [(fn, 0.24, 0.95), (fn * 2.0, 0.10, 0.38)])
        reun_layers.append((bell * 0.55, 0.14 + k * 0.085))
    save_sfx(results, "Chapter1", "SFX_Ch1_ReunionGate_Open", room_reverb(mix_layers(*reun_layers), 0.65, 0.24), lufs=-17.5, stereo=True)

    # 15. GlassBridge: Turn Switch ("klak-ting!") + Ultra-Crisp Glass Shatter Upgrade ("PYAAAR—KRANGGG!")
    turn_sw = mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.10 * SR)), 0.85, rng=rng), [(620.0, 0.025, 0.85)]), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.24 * SR)), 0.78, rng=rng), [(1174.66, 0.11, 0.9), (2349.3, 0.05, 0.35)]), 0.045),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_Glass_TurnSwitch", room_reverb(turn_sw, 0.34, 0.15), lufs=-20.0)

    for idx in range(1, 3):
        r2 = np.random.default_rng(5290 + idx)
        gl_layers = [
            (filter_hp(pink_noise(int(round(0.26 * SR)), r2), 2600.0) * exp_decay(int(round(0.26 * SR)), 0.055) * 0.95, 0.0),
            (sub_punch(0.14, 210.0, 68.0, 1.3) * 0.52, 0.0),
        ]
        shard_freqs = [2480.0, 3310.0, 4180.0, 5240.0, 2940.0, 3890.0, 4760.0, 6120.0]
        for k, fn in enumerate(shard_freqs):
            f_var = fn * (0.95 + 0.06 * idx)
            sh = modal_resonator(mallet_impulse(int(round(0.26 * SR)), 0.94, rng=r2), [(f_var, 0.09, 0.95), (f_var * 1.48, 0.045, 0.5)])
            gl_layers.append((sh * (0.50 - k * 0.035), k * 0.028))
        save_sfx(results, "Chapter1", f"SFX_Ch1_Glass_Shatter_{idx:02d}", room_reverb(mix_layers(*gl_layers), 0.55, 0.22), lufs=-17.0)


# ---------------------------------------------------------------------------
# C. Chapter 2 — Capsule Ride (Lane Switch, Brake, Station Bell)
# ---------------------------------------------------------------------------

def gen_chapter2_revisi(results: List[dict]) -> None:
    rng = np.random.default_rng(5300)

    # 1. CapsulePodVehicle ShiftLane ("ZUUUP—SWISH!")
    lane = mix_layers(
        (pitch_env_tone(320.0, 740.0, 0.15, curve="exp", harmonics=(1.0, 0.25)) * exp_decay(int(round(0.15 * SR)), 0.05) * 0.65, 0.0),
        (filter_bp(pink_noise(int(round(0.16 * SR)), rng), 1100.0, 4400.0) * exp_decay(int(round(0.16 * SR)), 0.05) * 0.72, 0.0),
    )
    save_sfx(results, "Chapter2", "SFX_Ch2_Capsule_LaneSwitch", room_reverb(lane, 0.28, 0.12), lufs=-19.0)

    # 2. CapsulePodVehicle Brake/Arrive ("PSSSHT—KLIK!")
    brake = mix_layers(
        (filter_bp(pink_noise(int(round(0.32 * SR)), rng), 1400.0, 5800.0) * exp_decay(int(round(0.32 * SR)), 0.11) * 0.85, 0.0),
        (modal_resonator(mallet_impulse(int(round(0.16 * SR)), 0.85, rng=rng), [(420.0, 0.04, 0.85), (1080.0, 0.02, 0.5)]), 0.14),
    )
    save_sfx(results, "Chapter2", "SFX_Ch2_Capsule_Brake", room_reverb(brake, 0.34, 0.14), lufs=-19.0)

    # 3. CapsuleRideCoopManager Station Bell ("DING-DONG!")
    ding = modal_resonator(mallet_impulse(int(round(0.45 * SR)), 0.78, rng=rng), [(783.99, 0.22, 1.0), (1567.98, 0.10, 0.4), (2351.97, 0.04, 0.2)])
    dong = modal_resonator(mallet_impulse(int(round(0.55 * SR)), 0.78, rng=rng), [(622.25, 0.28, 1.0), (1244.5, 0.12, 0.38), (1866.75, 0.05, 0.18)])
    save_sfx(results, "Chapter2", "SFX_Ch2_Station_Bell", room_reverb(mix_layers((ding * 0.85, 0.0), (dong * 0.90, 0.20)), 0.60, 0.24), lufs=-18.0, stereo=True)


# ---------------------------------------------------------------------------
# D. Chapter 3 — Net Build, Flying Solid & Castle Portal
# ---------------------------------------------------------------------------

def gen_chapter3_revisi(results: List[dict]) -> None:
    rng = np.random.default_rng(5400)

    # 1. NetBuildMinigame Fold Crease ("KREP—flep!")
    for idx in range(1, 3):
        r2 = np.random.default_rng(5410 + idx)
        cr = paper_friction(0.18, center_hz=1750.0 + idx * 180.0, bandwidth_hz=2100.0, grit=0.78, rng=r2) * exp_decay(int(round(0.18 * SR)), 0.055)
        snap = modal_resonator(mallet_impulse(int(round(0.11 * SR)), 0.85, rng=r2), [(460.0 + idx * 45.0, 0.028, 0.85), (1220.0, 0.015, 0.4)])
        save_sfx(results, "Chapter3", f"SFX_Ch3_Net_FoldCrease_{idx:02d}", room_reverb(mix_layers((cr * 0.85, 0.0), (snap * 0.65, 0.03)), 0.28, 0.12), lufs=-19.0)

    # 2. FlyingSolid Launch Whoosh ("FWIIING—wuuuush!")
    fly = mix_layers(
        (pitch_env_tone(340.0, 1080.0, 0.42, curve="sqrt", harmonics=(1.0, 0.3, 0.12)) * adsr(int(round(0.42 * SR)), 0.02, 0.10, 0.65, 0.14) * 0.65, 0.0),
        (paper_friction(0.38, center_hz=2400.0, bandwidth_hz=2200.0, grit=0.4, rng=rng) * adsr(int(round(0.38 * SR)), 0.02, 0.12, 0.55, 0.12) * 0.65, 0.02),
        (modal_resonator(mallet_impulse(int(round(0.28 * SR)), 0.78, rng=rng), [(1046.5, 0.14, 0.75), (1567.98, 0.10, 0.4)]), 0.05),
    )
    save_sfx(results, "Chapter3", "SFX_Ch3_Solid_FlyWhoosh", room_reverb(fly, 0.48, 0.22), lufs=-18.5)

    # 3. NetBuildPlatform Respawn Pop ("blup—flep!")
    pop = mix_layers(
        (pitch_env_tone(290.0, 690.0, 0.13, curve="bounce") * exp_decay(int(round(0.13 * SR)), 0.045) * 0.72, 0.0),
        (paper_friction(0.12, center_hz=2300.0, bandwidth_hz=1700.0, grit=0.5, rng=rng) * exp_decay(int(round(0.12 * SR)), 0.04) * 0.65, 0.03),
    )
    save_sfx(results, "Chapter3", "SFX_Ch3_Net_RespawnPop", room_reverb(pop, 0.30, 0.14), lufs=-20.0)

    # 4. CastlePortalVortexSpinner Ambient Vortex Loop ("wuuu-oooom... shimmering...")
    t_pv = time_axis(2.8)
    # 2.4s loop -> integer cycles for 110, 165, 220, 330, 1.25 Hz
    lfo = 0.78 + 0.22 * np.sin(2 * math.pi * 1.25 * t_pv)
    vort = (
        0.48 * np.sin(2 * math.pi * 110.0 * t_pv + 0.35 * np.sin(2 * math.pi * 2.5 * t_pv))
        + 0.34 * np.sin(2 * math.pi * 165.0 * t_pv) * lfo
        + 0.22 * np.sin(2 * math.pi * 330.0 * t_pv + 0.25 * np.sin(2 * math.pi * 1.25 * t_pv))
        + filter_bp(pink_noise(len(t_pv), rng), 750.0, 2800.0) * 0.20 * lfo
    )
    save_sfx(results, "Chapter3", "SFX_Ch3_Portal_VortexLoop", make_loop(vort, 2.4, 0.35), lufs=-24.0, is_loop=True)


# ---------------------------------------------------------------------------
# E. Chapter 4 — Pump Bellows, Pond Fish Splash, Garden Bloom
# ---------------------------------------------------------------------------

def gen_chapter4_revisi(results: List[dict]) -> None:
    rng = np.random.default_rng(5500)

    # 1. PondJumpPumpPad Accordion Bellows ("PFUUU—BOING!")
    bellows = mix_layers(
        (filter_bp(pink_noise(int(round(0.28 * SR)), rng), 650.0, 3400.0) * adsr(int(round(0.28 * SR)), 0.015, 0.08, 0.65, 0.09) * 0.85, 0.0),
        (pitch_env_tone(210.0, 560.0, 0.24, curve="bounce", harmonics=(1.0, 0.35)) * exp_decay(int(round(0.24 * SR)), 0.08) * 0.72, 0.01),
        (sub_punch(0.14, 155.0, 62.0, 1.3) * 0.65, 0.0),
    )
    save_sfx(results, "Chapter4", "SFX_Ch4_Pump_Bellows", room_reverb(bellows, 0.34, 0.14), lufs=-18.0)

    # 2. AnimatedPondPlot Water Rise + Fish Splash ("blub-blub-byur... cipluk!")
    f_layers = [
        (filter_bp(pink_noise(int(round(0.42 * SR)), rng), 520.0, 3200.0) * exp_decay(int(round(0.42 * SR)), 0.15) * 0.78, 0.0),
    ]
    for k, (f0, f1, st) in enumerate([(340.0, 820.0, 0.02), (460.0, 1020.0, 0.11), (580.0, 1240.0, 0.22)]):
        blub = pitch_env_tone(f0, f1, 0.10, curve="exp") * exp_decay(int(round(0.10 * SR)), 0.038)
        f_layers.append((blub * 0.68, st))
    save_sfx(results, "Chapter4", "SFX_Ch4_Pond_FishSplash", room_reverb(mix_layers(*f_layers), 0.42, 0.18), lufs=-18.5)

    # 3. AnimatedGardenPlot Watering & Bloom ("SHHHH—bloop-PLOP!")
    g_layers = [
        (filter_bp(pink_noise(int(round(0.36 * SR)), rng), 1100.0, 4800.0) * adsr(int(round(0.36 * SR)), 0.02, 0.10, 0.55, 0.12) * 0.68, 0.0),
        (pitch_env_tone(320.0, 780.0, 0.13, curve="bounce") * exp_decay(int(round(0.13 * SR)), 0.048) * 0.72, 0.06),
        (modal_resonator(mallet_impulse(int(round(0.28 * SR)), 0.75, rng=rng), [(659.25, 0.12, 0.8), (987.77, 0.14, 0.85)]), 0.13),
    ]
    save_sfx(results, "Chapter4", "SFX_Ch4_Garden_Bloom", room_reverb(mix_layers(*g_layers), 0.42, 0.18), lufs=-18.5)


# ---------------------------------------------------------------------------
# F. Chapter 5 — Pigeon, Tent, Windmill, Drawbridge, Cable, Vacuum & Leaf Clusters
# ---------------------------------------------------------------------------

def gen_chapter5_revisi(results: List[dict]) -> None:
    rng = np.random.default_rng(5600)

    # 1. Pigeon Flap + Gentle Coo ("FRRR-flap-flap! kuuur~")
    p_layers = []
    for k in range(4):
        flap = paper_friction(0.09, center_hz=1100.0 + k * 90.0, bandwidth_hz=1300.0, grit=0.55, rng=rng) * exp_decay(int(round(0.09 * SR)), 0.032)
        p_layers.append((flap * 0.78, k * 0.085))
    coo = formant_chirp(390.0, 470.0, 0.24, vowel="u", formant_shift=1.08, breath=0.10, rng=rng)
    p_layers.append((coo * 0.68, 0.22))
    save_sfx(results, "Chapter5", "SFX_Ch5_Pigeon_FlapCoo", room_reverb(mix_layers(*p_layers), 0.46, 0.20), lufs=-19.0)

    # 2. Tent Prism Unfold ("FWAP—KREP!")
    tent = mix_layers(
        (sub_punch(0.15, 145.0, 56.0, 1.3) * 0.68, 0.0),
        (paper_friction(0.28, center_hz=1500.0, bandwidth_hz=2000.0, grit=0.68, rng=rng) * adsr(int(round(0.28 * SR)), 0.015, 0.09, 0.6, 0.08) * 0.9, 0.01),
        (modal_resonator(mallet_impulse(int(round(0.16 * SR)), 0.76, rng=rng), [(310.0, 0.05, 0.8), (640.0, 0.025, 0.4)]), 0.08),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_Tent_Unfold", room_reverb(tent, 0.36, 0.15), lufs=-18.5)

    # 3. Windmill Blades Loop ("WUUUSH—wuuush...") — gentle filtered breeze
    t_wm = time_axis(2.5)
    # 1.5 Hz blade swoosh -> 3 exact blade passes per 2.0s loop
    blade_env = 0.35 + 0.65 * (0.5 + 0.5 * np.sin(2 * math.pi * 1.5 * t_wm)) ** 2
    wm = (
        filter_bp(pink_noise(len(t_wm), rng), 190.0, 1150.0) * 0.88 * blade_env
        + 0.15 * np.sin(2 * math.pi * 95.0 * t_wm) * blade_env
    )
    wm = filter_lp(wm, 1500.0, order=2)
    save_sfx(results, "Chapter5", "SFX_Ch5_Windmill_Loop", make_loop(wm, 2.0, 0.3), lufs=-26.5, is_loop=True)

    # 4. Chapter5FoldingBridge Drawbridge Creak + Thud ("KREEEEEK—gerek—GEDEBUK!")
    db = mix_layers(
        (pitch_env_tone(215.0, 130.0, 0.85, curve="sqrt", harmonics=(1.0, 0.5, 0.28)) * adsr(int(round(0.85 * SR)), 0.04, 0.20, 0.68, 0.18) * 0.58, 0.0),
        (paper_friction(0.80, center_hz=620.0, bandwidth_hz=760.0, grit=0.85, rng=rng) * adsr(int(round(0.80 * SR)), 0.04, 0.18, 0.65, 0.15) * 0.65, 0.0),
        (sub_punch(0.36, 135.0, 38.0, 1.9) * 1.0, 0.78),
        (modal_resonator(mallet_impulse(int(round(0.28 * SR)), 0.82, rng=rng), [(125.0, 0.11, 0.95), (275.0, 0.05, 0.5)]), 0.78),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_Drawbridge_CreakThud", room_reverb(db, 0.55, 0.22), lufs=-17.0)

    # 5. Chapter5VacuumPowerCable Energy Surge ("BZZZ—WIIIIING—JEDAR-TING!")
    surge = mix_layers(
        (pitch_env_tone(140.0, 920.0, 0.72, curve="exp", harmonics=(1.0, 0.55, 0.3)) * adsr(int(round(0.72 * SR)), 0.03, 0.12, 0.8, 0.14) * 0.72, 0.0),
        (filter_bp(pink_noise(int(round(0.72 * SR)), rng), 1200.0, 5600.0) * np.linspace(0.2, 0.9, int(round(0.72 * SR))) * 0.45, 0.0),
        (sub_punch(0.22, 160.0, 52.0, 1.6) * 0.85, 0.64),
        (modal_resonator(mallet_impulse(int(round(0.45 * SR)), 0.85, rng=rng), [(880.0, 0.22, 0.95), (1318.5, 0.18, 0.75), (1760.0, 0.12, 0.45)]), 0.64),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_Cable_PowerSurge", room_reverb(surge, 0.55, 0.22), lufs=-17.0)

    # 6. Vacuum Start Spin-Up ("KLAK-DUG—NGUUUUUUNG!") & Stop Spin-Down ("wuung-phhh...")
    v_start = mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.9, rng=rng), [(260.0, 0.035, 1.0), (780.0, 0.02, 0.55)]), 0.0),
        (sub_punch(0.18, 145.0, 48.0, 1.5) * 0.75, 0.0),
        (pitch_env_tone(62.0, 195.0, 0.62, curve="sqrt", harmonics=(1.0, 0.5, 0.25)) * adsr(int(round(0.62 * SR)), 0.04, 0.10, 0.85, 0.10) * 0.75, 0.05),
        (filter_bp(pink_noise(int(round(0.60 * SR)), rng), 350.0, 2400.0) * np.linspace(0.15, 0.85, int(round(0.60 * SR))) * 0.62, 0.05),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_Vacuum_Start", room_reverb(v_start, 0.40, 0.16), lufs=-17.5)

    v_stop = mix_layers(
        (pitch_env_tone(195.0, 52.0, 0.58, curve="exp", harmonics=(1.0, 0.45, 0.2)) * exp_decay(int(round(0.58 * SR)), 0.24) * 0.78, 0.0),
        (filter_bp(pink_noise(int(round(0.55 * SR)), rng), 280.0, 1800.0) * exp_decay(int(round(0.55 * SR)), 0.20) * 0.55, 0.0),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_Vacuum_Stop", room_reverb(v_stop, 0.36, 0.14), lufs=-19.0)

    # 7. Vacuum Slider Move ("sreeet-klak!")
    sl_mv = mix_layers(
        (paper_friction(0.14, center_hz=1150.0, bandwidth_hz=1200.0, grit=0.72, rng=rng) * exp_decay(int(round(0.14 * SR)), 0.05) * 0.82, 0.0),
        (modal_resonator(mallet_impulse(int(round(0.09 * SR)), 0.85, rng=rng), [(420.0, 0.02, 0.85), (960.0, 0.012, 0.4)]), 0.06),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_Vacuum_SliderMove", room_reverb(sl_mv, 0.24, 0.10), lufs=-20.0)

    # 8. Leaf Cluster Rustle & Satisfying Pop Suction ("SHWUUUP—PLUP!")
    for idx in range(1, 3):
        r2 = np.random.default_rng(5640 + idx)
        lf = mix_layers(
            (paper_friction(0.24, center_hz=2350.0 + idx * 180.0, bandwidth_hz=2400.0, grit=0.78, rng=r2) * adsr(int(round(0.24 * SR)), 0.015, 0.08, 0.6, 0.07) * 0.85, 0.0),
            (pitch_env_tone(290.0 + idx * 30.0, 880.0 + idx * 55.0, 0.22, curve="exp", harmonics=(1.0, 0.28)) * exp_decay(int(round(0.22 * SR)), 0.075) * 0.72, 0.03),
            (pitch_env_tone(460.0, 1080.0, 0.09, curve="bounce") * exp_decay(int(round(0.09 * SR)), 0.032) * 0.78, 0.16),
        )
        save_sfx(results, "Chapter5", f"SFX_Ch5_Leaf_RustleSuck_{idx:02d}", room_reverb(lf, 0.34, 0.14), lufs=-18.0)

    # 9. TheMissingPagesItem Drift Sparkle ("shhh-tink-tink~")
    dr_layers = [
        (paper_friction(0.50, center_hz=3100.0, bandwidth_hz=2200.0, grit=0.32, rng=rng) * adsr(int(round(0.50 * SR)), 0.04, 0.12, 0.55, 0.18) * 0.48, 0.0),
    ]
    for k, fn in enumerate((1046.5, 1318.5, 1567.98, 2093.0, 1567.98)):
        sp = modal_resonator(mallet_impulse(int(round(0.32 * SR)), 0.75, rng=rng), [(fn, 0.16, 0.85), (fn * 2.0, 0.06, 0.25)])
        dr_layers.append((sp * 0.42, 0.04 + k * 0.11))
    save_sfx(results, "Chapter5", "SFX_Ch5_Page_DriftSparkle", room_reverb(mix_layers(*dr_layers), 0.62, 0.26), lufs=-20.0, stereo=True)


def main() -> None:
    results: List[dict] = []
    gen_cross_chapter(results)
    gen_chapter1_revisi(results)
    gen_chapter2_revisi(results)
    gen_chapter3_revisi(results)
    gen_chapter4_revisi(results)
    gen_chapter5_revisi(results)
    lufs_vals = [r["lufs"] for r in results]
    peak_vals = [r["peak_db"] for r in results]
    print(f"Generated {len(results)} Chapter 1-5 Revisi Obstacle WAVs. LUFS range: [{min(lufs_vals):.1f}, {max(lufs_vals):.1f}], Max Peak: {max(peak_vals):.2f} dBTP")


if __name__ == "__main__":
    main()
