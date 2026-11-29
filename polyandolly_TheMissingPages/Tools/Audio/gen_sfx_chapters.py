"""
Phase 3 Audio Generator — Shared Puzzles & Chapter 1-5 Gameplay SFX
===================================================================
Produces ~90 distinct, multi-layer crafted WAV cues covering all 120+ AudioClip
slots audited across Chapters 1 through 5.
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
    room_reverb,
    wrap_seamless_loop,
    mix_layers,
    master_and_save,
)

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SFX_ROOT = os.path.join(ROOT, "Assets", "Audio", "SFX")


def save_sfx(results: List[dict], folder: str, name: str, sig: np.ndarray, lufs: float = -19.5, stereo: bool = False, is_loop: bool = False) -> None:
    path = os.path.join(SFX_ROOT, folder, f"{name}.wav")
    # Boost transient gameplay SFX (+3.5 dB) while keeping continuous loops gentle (<= -23 LUFS)
    eff_lufs = min(-23.0, lufs) if is_loop else min(-14.0, lufs + 3.5)
    results.append(master_and_save(path, sig, target_lufs=eff_lufs, stereo=stereo, is_loop=is_loop))


def make_loop(sig: np.ndarray, loop_sec: float, fade_sec: float = 0.25) -> np.ndarray:
    """Folds tail past loop_sec cleanly onto head so loops wrap seamlessly."""
    n_loop = int(round(loop_sec * SR))
    if sig.shape[0] < n_loop:
        sig = np.pad(sig, (0, n_loop - sig.shape[0]))
    return wrap_seamless_loop(sig[:n_loop + int(round(fade_sec * SR))], fade_sec=fade_sec)


def gen_shared(results: List[dict]) -> None:
    # 1. SlamButton Press (2 takes) & Reset
    for i in range(2):
        rng = np.random.default_rng(3000 + i)
        f_var = 1.0 + i * 0.03
        n = int(round(0.28 * SR))
        clunk = modal_resonator(mallet_impulse(n, 0.85, rng=rng), [
            (130.0 * f_var, 0.06, 1.0), (285.0 * f_var, 0.035, 0.65), (760.0 * f_var, 0.015, 0.35),
        ])
        punch = sub_punch(0.20, f_start=150.0, f_end=48.0, drive=1.6)
        spring = karplus_strong(220.0 * f_var, 0.18, brightness=0.55, damping=0.985, rng=rng)
        sig = room_reverb(mix_layers((clunk * 0.8, 0.0), (punch * 0.9, 0.0), (spring * 0.35, 0.02)), rt60=0.35, wet=0.14)
        save_sfx(results, "Shared", f"SFX_SlamButton_Press_{i+1:02d}", sig, lufs=-17.5)

    rng_r = np.random.default_rng(3005)
    pop_up = pitch_env_tone(180.0, 390.0, 0.14, curve="sqrt", harmonics=(1.0, 0.3)) * exp_decay(int(round(0.14 * SR)), 0.05)
    sig_r = room_reverb(mix_layers((pop_up * 0.7, 0.0), (karplus_strong(310.0, 0.16, 0.6, 0.985, rng=rng_r) * 0.4, 0.01)), rt60=0.28, wet=0.12)
    save_sfx(results, "Shared", "SFX_SlamButton_Reset", sig_r, lufs=-20.0)

    # 2. Pressure Button Press / Release
    rng_p = np.random.default_rng(3010)
    bp_dn = modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.78, rng=rng_p), [(310.0, 0.03, 0.9), (740.0, 0.015, 0.5)])
    bp_th = sub_punch(0.09, f_start=140.0, f_end=68.0, drive=1.2)
    save_sfx(results, "Shared", "SFX_PressureButton_Press", room_reverb(mix_layers((bp_dn * 0.8, 0.0), (bp_th * 0.6, 0.0)), 0.25, 0.1), lufs=-19.5)

    bp_up = pitch_env_tone(260.0, 440.0, 0.11, curve="exp", harmonics=(1.0, 0.2)) * exp_decay(int(round(0.11 * SR)), 0.035)
    save_sfx(results, "Shared", "SFX_PressureButton_Release", room_reverb(bp_up, 0.24, 0.1), lufs=-21.0)

    # 3. Socket Snap (3 takes) — crisp wood/cardboard lock + cheerful 5th ping
    for i in range(3):
        rng = np.random.default_rng(3020 + i)
        f_var = 1.0 + (i - 1) * 0.035
        n = int(round(0.24 * SR))
        knock = modal_resonator(mallet_impulse(n, 0.8, rng=rng), [(220.0 * f_var, 0.04, 0.9), (520.0 * f_var, 0.025, 0.6)])
        ping = modal_resonator(mallet_impulse(n, 0.65, rng=rng), [(784.0 * f_var, 0.11, 0.85), (1568.0 * f_var, 0.05, 0.35)])
        paper = paper_friction(0.07, center_hz=2600.0, grit=0.5, rng=rng) * exp_decay(int(round(0.07 * SR)), 0.02)
        sig = room_reverb(mix_layers((knock * 0.75, 0.0), (paper * 0.45, 0.0), (ping * 0.55, 0.015)), 0.34, 0.15)
        save_sfx(results, "Shared", f"SFX_Socket_Snap_{i+1:02d}", sig, lufs=-18.5)

    # 4. Checkpoint Activate — warm acoustic marimba + nylon ukulele rising chord (no HF laser shimmer)
    rng_cp = np.random.default_rng(3030)
    notes_cp = [523.25, 659.25, 783.99, 1046.50]
    layers_cp = []
    for k, fn in enumerate(notes_cp):
        bell = modal_resonator(
            mallet_impulse(int(round(0.38 * SR)), 0.58, rng=rng_cp),
            [(fn, 0.22, 1.0), (fn * 2.0, 0.09, 0.28)]
        )
        uke = karplus_strong(fn, 0.38, brightness=0.40, damping=0.996, rng=rng_cp)
        layers_cp.append((bell * 0.65 + uke * 0.32, k * 0.065))
    sh = paper_friction(0.30, center_hz=1750.0, bandwidth_hz=1200.0, grit=0.25, rng=rng_cp) * adsr(int(round(0.30 * SR)), 0.02, 0.1, 0.45, 0.14)
    layers_cp.append((sh * 0.22, 0.0))
    cp_mix = filter_lp(filter_hp(mix_layers(*layers_cp), 150.0, order=2), 4300.0, order=2)
    save_sfx(results, "Shared", "SFX_Checkpoint_Activate", room_reverb(cp_mix, 0.42, 0.16), lufs=-19.0, stereo=True)

    # 5. Collectible Breadcrumb (3 takes) — iconic Mario B5 -> E6 sparkling coin!
    for i in range(3):
        rng = np.random.default_rng(3040 + i)
        trans = 1.0 + i * 0.06  # subtle rising pitch variation across takes
        n1 = modal_resonator(mallet_impulse(int(round(0.24 * SR)), 0.75, rng=rng), [(987.77 * trans, 0.08, 1.0), (1975.53 * trans, 0.04, 0.4)])
        n2 = modal_resonator(mallet_impulse(int(round(0.35 * SR)), 0.75, rng=rng), [(1318.51 * trans, 0.16, 1.0), (2637.02 * trans, 0.07, 0.4)])
        sig = room_reverb(mix_layers((n1 * 0.65, 0.0), (n2 * 0.75, 0.065)), 0.42, 0.18)
        save_sfx(results, "Shared", f"SFX_Breadcrumb_Collect_{i+1:02d}", sig, lufs=-19.0)

    # 6. Bouncy Pad Boing (2 takes)
    for i in range(2):
        rng = np.random.default_rng(3050 + i)
        f_var = 1.0 + i * 0.05
        dur = 0.34
        boing = pitch_env_tone(185.0 * f_var, 620.0 * f_var, dur, curve="bounce", harmonics=(1.0, 0.35, 0.14), vib_hz=18.0, vib_cents=65.0)
        boing *= exp_decay(int(round(dur * SR)), 0.12)
        twang = karplus_strong(245.0 * f_var, dur, brightness=0.75, damping=0.992, rng=rng)
        th = sub_punch(0.12, f_start=140.0, f_end=55.0, drive=1.4)
        sig = room_reverb(mix_layers((boing * 0.75, 0.0), (twang * 0.50, 0.0), (th * 0.55, 0.0)), 0.35, 0.15)
        save_sfx(results, "Shared", f"SFX_BouncyPad_Boing_{i+1:02d}", sig, lufs=-18.0)

    # 7. Water Splash (2 takes)
    for i in range(2):
        rng = np.random.default_rng(3060 + i)
        dur = 0.48
        n = int(round(dur * SR))
        burst = filter_bp(pink_noise(n, rng), 550.0, 5600.0) * exp_decay(n, 0.14, attack_ms=3.0)
        low_plop = sub_punch(0.18, f_start=190.0, f_end=68.0, drive=1.2)
        b1 = pitch_env_tone(340.0, 920.0, 0.09, curve="exp") * exp_decay(int(round(0.09 * SR)), 0.03)
        b2 = pitch_env_tone(480.0, 1180.0, 0.08, curve="exp") * exp_decay(int(round(0.08 * SR)), 0.025)
        b3 = pitch_env_tone(610.0, 1420.0, 0.07, curve="exp") * exp_decay(int(round(0.07 * SR)), 0.02)
        sig = room_reverb(mix_layers((burst * 0.85, 0.0), (low_plop * 0.6, 0.0), (b1 * 0.45, 0.04), (b2 * 0.42, 0.11), (b3 * 0.35, 0.19)), 0.38, 0.16)
        save_sfx(results, "Shared", f"SFX_Water_Splash_{i+1:02d}", sig, lufs=-18.5)

    # 8. Gate Open, Puzzle Success, Puzzle Error, Phase Fanfare, Scene Transition
    rng_g = np.random.default_rng(3070)
    slide = paper_friction(0.42, center_hz=1100.0, bandwidth_hz=1200.0, grit=0.45, rng=rng_g) * adsr(int(round(0.42 * SR)), 0.03, 0.1, 0.7, 0.15)
    rumble = filter_lp(brown_noise(int(round(0.42 * SR)), rng_g), 220.0) * adsr(int(round(0.42 * SR)), 0.03, 0.1, 0.7, 0.15)
    clunk = modal_resonator(mallet_impulse(int(round(0.22 * SR)), 0.7, rng=rng_g), [(140.0, 0.06, 0.9), (320.0, 0.03, 0.5)])
    save_sfx(results, "Shared", "SFX_Gate_Open", room_reverb(mix_layers((slide * 0.65, 0.0), (rumble * 0.75, 0.0), (clunk * 0.7, 0.30)), 0.45, 0.18), lufs=-19.0)

    # Puzzle Success (C5 -> G5 bright acoustic marimba + glockenspiel)
    rng_s = np.random.default_rng(3080)
    s1 = modal_resonator(mallet_impulse(int(round(0.25 * SR)), 0.72, rng=rng_s), [(523.25, 0.12, 1.0), (1046.5, 0.06, 0.4)])
    s2 = modal_resonator(mallet_impulse(int(round(0.42 * SR)), 0.72, rng=rng_s), [(783.99, 0.22, 1.0), (1567.98, 0.10, 0.45), (2351.97, 0.05, 0.2)])
    save_sfx(results, "Shared", "SFX_Puzzle_Success", room_reverb(mix_layers((s1 * 0.65, 0.0), (s2 * 0.8, 0.095)), 0.48, 0.20), lufs=-18.5, stereo=True)

    # Puzzle Error (playful descending tuba/wood-bonk minor 2nd — never harsh)
    rng_e = np.random.default_rng(3090)
    e1 = pitch_env_tone(235.0, 195.0, 0.13, curve="exp", harmonics=(1.0, 0.42, 0.18)) * exp_decay(int(round(0.13 * SR)), 0.055)
    e2 = pitch_env_tone(185.0, 138.0, 0.22, curve="exp", harmonics=(1.0, 0.45, 0.20)) * exp_decay(int(round(0.22 * SR)), 0.09)
    save_sfx(results, "Shared", "SFX_Puzzle_Error", room_reverb(mix_layers((e1 * 0.75, 0.0), (e2 * 0.85, 0.11)), 0.30, 0.14), lufs=-19.5, stereo=True)

    # Phase Fanfare (C-E-G-C upbeat storybook celebration!)
    rng_f = np.random.default_rng(3100)
    fan_notes = [(523.25, 0.0), (659.25, 0.10), (783.99, 0.20), (1046.50, 0.32), (1318.51, 0.44)]
    layers_f = []
    for fn, st in fan_notes:
        mar = modal_resonator(mallet_impulse(int(round(0.48 * SR)), 0.72, rng=rng_f), [(fn, 0.24, 1.0), (fn * 2.0, 0.10, 0.38)])
        uke = karplus_strong(fn, 0.55, brightness=0.8, damping=0.9965, rng=rng_f)
        layers_f.append((mar * 0.55, st))
        layers_f.append((uke * 0.40, st))
    layers_f.append((sub_punch(0.18, 130.0, 52.0, 1.3) * 0.6, 0.32))
    save_sfx(results, "Shared", "SFX_Phase_Fanfare", room_reverb(mix_layers(*layers_f), 0.62, 0.22), lufs=-17.5, stereo=True)

    # Scene Transition Swoosh + Chime
    rng_tr = np.random.default_rng(3110)
    sw = paper_friction(0.55, center_hz=1800.0, bandwidth_hz=2200.0, grit=0.35, rng=rng_tr) * (np.sin(np.linspace(0, math.pi, int(round(0.55 * SR)))) ** 1.2)
    ch = modal_resonator(mallet_impulse(int(round(0.5 * SR)), 0.65, rng=rng_tr), [(659.25, 0.22, 0.9), (987.77, 0.24, 0.8)])
    save_sfx(results, "Shared", "SFX_Scene_Transition", room_reverb(mix_layers((sw * 0.7, 0.0), (ch * 0.5, 0.08)), 0.55, 0.22), lufs=-19.5, stereo=True)


def gen_chapter1(results: List[dict]) -> None:
    # Glass Chime (2 takes)
    for i in range(2):
        rng = np.random.default_rng(4000 + i)
        f = 1318.5 * (1.0 + i * 0.06)
        ch = modal_resonator(mallet_impulse(int(round(0.40 * SR)), 0.78, rng=rng), [
            (f, 0.18, 1.0), (f * 2.0, 0.09, 0.55), (f * 2.756, 0.05, 0.28)
        ])
        save_sfx(results, "Chapter1", f"SFX_Ch1_Glass_Chime_{i+1:02d}", room_reverb(ch, 0.52, 0.22), lufs=-19.0)

    # Glass Shatter (2 takes) — crisp crystalline cascade without harsh ear-piercing spike
    for i in range(2):
        rng = np.random.default_rng(4010 + i)
        crack = paper_friction(0.06, center_hz=4500.0, bandwidth_hz=3500.0, grit=0.85, crackle_rate=400.0, rng=rng) * exp_decay(int(round(0.06 * SR)), 0.018)
        shards = []
        for k in range(14):
            dt = k * 0.022 + rng.uniform(0.0, 0.015)
            f_sh = rng.uniform(1600.0, 4800.0)
            sh = modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.9, rng=rng), [(f_sh, 0.06, 0.8), (f_sh * 1.48, 0.03, 0.4)])
            shards.append((sh * rng.uniform(0.25, 0.55), dt))
        layers = [(crack * 0.85, 0.0), (sub_punch(0.10, 180.0, 75.0, 1.3) * 0.45, 0.0)] + shards
        sig = room_reverb(mix_layers(*layers), 0.45, 0.18)
        save_sfx(results, "Chapter1", f"SFX_Ch1_Glass_Shatter_{i+1:02d}", sig, lufs=-18.5)

    # Origami Fold + Break + Seesaw Launch
    rng_o = np.random.default_rng(4020)
    fold = paper_friction(0.24, center_hz=2500.0, bandwidth_hz=2000.0, grit=0.68, crackle_rate=180.0, rng=rng_o) * adsr(int(round(0.24 * SR)), 0.015, 0.08, 0.6, 0.08)
    creak = modal_resonator(mallet_impulse(int(round(0.15 * SR)), 0.7, rng=rng_o), [(480.0, 0.04, 0.7), (960.0, 0.02, 0.3)])
    save_sfx(results, "Chapter1", "SFX_Ch1_Origami_Fold", room_reverb(mix_layers((fold * 0.85, 0.0), (creak * 0.45, 0.04)), 0.30, 0.12), lufs=-20.0)

    rng_b = np.random.default_rng(4030)
    brk = mix_layers(
        (sub_punch(0.18, 145.0, 50.0, 1.6) * 0.85, 0.0),
        (paper_friction(0.22, center_hz=2200.0, bandwidth_hz=2400.0, grit=0.85, crackle_rate=260.0, rng=rng_b) * exp_decay(int(round(0.22 * SR)), 0.07), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.85, rng=rng_b), [(240.0, 0.04, 0.9), (620.0, 0.02, 0.5)]) * 0.7, 0.005),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_Barrier_Break", room_reverb(brk, 0.38, 0.15), lufs=-17.5)

    rng_sw = np.random.default_rng(4040)
    launch = mix_layers(
        (pitch_env_tone(160.0, 540.0, 0.28, curve="sqrt", harmonics=(1.0, 0.3)) * exp_decay(int(round(0.28 * SR)), 0.09), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.16 * SR)), 0.75, rng=rng_sw), [(210.0, 0.045, 0.9), (490.0, 0.02, 0.5)]) * 0.7, 0.0),
    )
    save_sfx(results, "Chapter1", "SFX_Ch1_Seesaw_Launch", room_reverb(launch, 0.34, 0.14), lufs=-18.5)


def gen_chapter2(results: List[dict]) -> None:
    rng = np.random.default_rng(5000)
    # Catapult Mount, Load, Launch, Boulder Impact
    save_sfx(results, "Chapter2", "SFX_Ch2_Catapult_Mount", room_reverb(mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.15 * SR)), 0.7, rng=rng), [(195.0, 0.04, 0.9), (420.0, 0.02, 0.4)]), 0.0),
        (pitch_env_tone(240.0, 460.0, 0.12, curve="exp") * exp_decay(int(round(0.12 * SR)), 0.04) * 0.5, 0.02),
    ), 0.28, 0.12), lufs=-19.5)

    save_sfx(results, "Chapter2", "SFX_Ch2_Catapult_Load", room_reverb(mix_layers(
        (sub_punch(0.16, 120.0, 52.0, 1.4) * 0.8, 0.0),
        (karplus_strong(165.0, 0.25, 0.5, 0.985, rng=rng) * 0.65, 0.02),
    ), 0.32, 0.14), lufs=-18.5)

    cat_launch = mix_layers(
        (karplus_strong(135.0, 0.38, 0.7, 0.990, rng=rng) * 0.75, 0.0),
        (pitch_env_tone(140.0, 520.0, 0.32, curve="bounce", harmonics=(1.0, 0.35, 0.12)) * exp_decay(int(round(0.32 * SR)), 0.11) * 0.75, 0.0),
        (paper_friction(0.28, center_hz=1800.0, grit=0.4, rng=rng) * adsr(int(round(0.28 * SR)), 0.02, 0.08, 0.6, 0.1) * 0.6, 0.02),
    )
    save_sfx(results, "Chapter2", "SFX_Ch2_Catapult_Launch", room_reverb(cat_launch, 0.42, 0.18), lufs=-17.5)

    boulder = mix_layers(
        (sub_punch(0.38, 125.0, 34.0, 1.9) * 1.0, 0.0),
        (modal_resonator(mallet_impulse(int(round(0.3 * SR)), 0.85, rng=rng), [(110.0, 0.08, 0.9), (260.0, 0.04, 0.5)]), 0.0),
        (paper_friction(0.32, center_hz=1500.0, grit=0.7, crackle_rate=180.0, rng=rng) * exp_decay(int(round(0.32 * SR)), 0.09) * 0.55, 0.01),
    )
    save_sfx(results, "Chapter2", "SFX_Ch2_Boulder_Impact", room_reverb(boulder, 0.48, 0.18), lufs=-16.5)

    # Craft Machine Click, ModeSwitch, CraftSuccess
    save_sfx(results, "Chapter2", "SFX_Ch2_Craft_Click", room_reverb(modal_resonator(mallet_impulse(int(round(0.08 * SR)), 0.85, rng=rng), [(640.0, 0.02, 0.9), (1380.0, 0.01, 0.45)]), 0.2, 0.1), lufs=-20.0)
    save_sfx(results, "Chapter2", "SFX_Ch2_Craft_ModeSwitch", room_reverb(pitch_env_tone(420.0, 660.0, 0.10, curve="exp") * exp_decay(int(round(0.10 * SR)), 0.03), 0.22, 0.1), lufs=-20.0)
    craft_ok = mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.15 * SR)), 0.8, rng=rng), [(220.0, 0.04, 0.9), (480.0, 0.025, 0.5)]), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.30 * SR)), 0.7, rng=rng), [(587.33, 0.14, 0.85), (880.0, 0.16, 0.9)]), 0.07),
    )
    save_sfx(results, "Chapter2", "SFX_Ch2_Craft_Success", room_reverb(craft_ok, 0.40, 0.18), lufs=-18.5)

    # Pig Ride: Mount (cute oink!), Jump, Crash
    oink1 = pitch_env_tone(155.0, 225.0, 0.10, curve="sqrt", harmonics=(1.0, 0.5, 0.25)) * adsr(int(round(0.10 * SR)), 0.01, 0.03, 0.7, 0.03)
    oink2 = pitch_env_tone(175.0, 260.0, 0.11, curve="sqrt", harmonics=(1.0, 0.5, 0.25)) * adsr(int(round(0.11 * SR)), 0.01, 0.03, 0.7, 0.03)
    oink = resonant_bp(mix_layers((oink1, 0.0), (oink2, 0.12)), 480.0, q=2.8) + mix_layers((oink1, 0.0), (oink2, 0.12)) * 0.4
    save_sfx(results, "Chapter2", "SFX_Ch2_Pig_Mount", room_reverb(oink, 0.28, 0.12), lufs=-19.0)
    save_sfx(results, "Chapter2", "SFX_Ch2_Pig_Jump", room_reverb(mix_layers(
        (pitch_env_tone(210.0, 480.0, 0.18, curve="sqrt", harmonics=(1.0, 0.35)) * exp_decay(int(round(0.18 * SR)), 0.06), 0.0),
        (oink1 * 0.55, 0.02),
    ), 0.28, 0.12), lufs=-19.0)
    save_sfx(results, "Chapter2", "SFX_Ch2_Pig_Crash", room_reverb(mix_layers(
        (sub_punch(0.24, 150.0, 45.0, 1.7) * 0.9, 0.0),
        (pitch_env_tone(320.0, 150.0, 0.20, curve="exp", harmonics=(1.0, 0.45)) * exp_decay(int(round(0.20 * SR)), 0.06) * 0.65, 0.0),
    ), 0.35, 0.14), lufs=-17.5)

    # Scarecrow Missile Launch & Explosion
    ms_l = mix_layers(
        (pitch_env_tone(480.0, 240.0, 0.26, curve="exp") * exp_decay(int(round(0.26 * SR)), 0.09) * 0.6, 0.0),
        (paper_friction(0.25, center_hz=2200.0, grit=0.45, rng=rng) * exp_decay(int(round(0.25 * SR)), 0.08) * 0.7, 0.0),
    )
    save_sfx(results, "Chapter2", "SFX_Ch2_Missile_Launch", room_reverb(ms_l, 0.35, 0.14), lufs=-18.5)
    ms_e = mix_layers(
        (sub_punch(0.38, 130.0, 32.0, 1.9) * 1.0, 0.0),
        (filter_lp(pink_noise(int(round(0.45 * SR)), rng), 2600.0) * exp_decay(int(round(0.45 * SR)), 0.13) * 0.85, 0.0),
    )
    save_sfx(results, "Chapter2", "SFX_Ch2_Missile_Explosion", room_reverb(ms_e, 0.55, 0.20), lufs=-16.5)

    # Truck Horn & Door Open
    t_ax = time_axis(0.42)
    horn = (np.sin(2 * math.pi * 277.18 * t_ax) + 0.6 * np.sin(2 * math.pi * 554.37 * t_ax) +
            0.9 * np.sin(2 * math.pi * 349.23 * t_ax) + 0.5 * np.sin(2 * math.pi * 698.46 * t_ax))
    horn = soft_saturate(horn, 1.4)
    horn_env1 = adsr(int(round(0.14 * SR)), 0.01, 0.03, 0.85, 0.02)
    horn_env2 = adsr(int(round(0.26 * SR)), 0.01, 0.04, 0.85, 0.05)
    horn_sig = mix_layers((horn[:len(horn_env1)] * horn_env1, 0.0), (horn[:len(horn_env2)] * horn_env2, 0.17))
    save_sfx(results, "Chapter2", "SFX_Ch2_Truck_Horn", room_reverb(horn_sig, 0.42, 0.16), lufs=-18.5)
    save_sfx(results, "Chapter2", "SFX_Ch2_Truck_DoorOpen", room_reverb(mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.20 * SR)), 0.8, rng=rng), [(220.0, 0.05, 0.8), (620.0, 0.025, 0.5)]), 0.0),
        (paper_friction(0.26, center_hz=1400.0, grit=0.4, rng=rng) * adsr(int(round(0.26 * SR)), 0.02, 0.06, 0.7, 0.08) * 0.65, 0.03),
    ), 0.35, 0.14), lufs=-19.0)

    # Capsule Ride & Hologram & Celebration
    save_sfx(results, "Chapter2", "SFX_Ch2_Capsule_LiftUp", room_reverb(pitch_env_tone(180.0, 460.0, 0.32, curve="sqrt", harmonics=(1.0, 0.3)) * adsr(int(round(0.32 * SR)), 0.02, 0.1, 0.7, 0.1), 0.35, 0.14), lufs=-19.0)
    save_sfx(results, "Chapter2", "SFX_Ch2_Capsule_Crash", room_reverb(mix_layers((sub_punch(0.28, 150.0, 42.0, 1.8), 0.0), (modal_resonator(mallet_impulse(int(round(0.25 * SR)), 0.8, rng=rng), [(180.0, 0.06, 0.9), (420.0, 0.03, 0.5)]) * 0.7, 0.0)), 0.4, 0.16), lufs=-17.0)
    holo = fm_tone(520.0, 130.0, 3.5, 0.6, 0.36) * adsr(int(round(0.36 * SR)), 0.03, 0.1, 0.6, 0.12)
    save_sfx(results, "Chapter2", "SFX_Ch2_Hologram_Transition", room_reverb(holo, 0.5, 0.22), lufs=-19.5)


def gen_chapter3(results: List[dict]) -> None:
    rng = np.random.default_rng(6000)

    # Truck Engine Loop (2.0s)
    dur_l = 2.0
    t = time_axis(dur_l + 0.25)
    eng = (0.65 * np.sin(2 * math.pi * 42.0 * t) + 0.45 * np.sin(2 * math.pi * 84.0 * t) +
           0.25 * np.sin(2 * math.pi * 126.0 * t) + 0.12 * filter_lp(pink_noise(len(t), rng), 260.0))
    eng = soft_saturate(eng, 1.3)
    save_sfx(results, "Chapter3", "SFX_Ch3_Truck_EngineLoop", make_loop(eng, dur_l, 0.2), lufs=-23.5, is_loop=True)

    # Reverse Beep (two crisp friendly factory beeps)
    b_t = time_axis(0.14)
    beep = (np.sin(2 * math.pi * 980.0 * b_t) + 0.2 * np.sin(2 * math.pi * 1960.0 * b_t)) * adsr(len(b_t), 0.006, 0.02, 0.85, 0.02)
    save_sfx(results, "Chapter3", "SFX_Ch3_Truck_ReverseBeep", room_reverb(mix_layers((beep, 0.0), (beep, 0.28)), 0.28, 0.12), lufs=-20.0)

    # Brake (air hiss + gentle squeak)
    hiss = filter_bp(pink_noise(int(round(0.45 * SR)), rng), 1800.0, 6200.0) * exp_decay(int(round(0.45 * SR)), 0.16)
    squeak = pitch_env_tone(1250.0, 960.0, 0.22, curve="exp") * adsr(int(round(0.22 * SR)), 0.02, 0.06, 0.5, 0.08) * 0.35
    save_sfx(results, "Chapter3", "SFX_Ch3_Truck_Brake", room_reverb(mix_layers((hiss * 0.8, 0.0), (squeak, 0.02)), 0.35, 0.14), lufs=-19.5)

    # Garage Roll Loop (1.8s) & Open Complete
    roll = filter_bp(pink_noise(int(round(2.0 * SR)), rng), 160.0, 920.0) * (0.7 + 0.3 * np.sin(2 * math.pi * 6.0 * time_axis(2.0)))
    save_sfx(results, "Chapter3", "SFX_Ch3_Garage_RollLoop", make_loop(roll, 1.8, 0.18), lufs=-22.5, is_loop=True)
    save_sfx(results, "Chapter3", "SFX_Ch3_Garage_OpenComplete", room_reverb(mix_layers(
        (sub_punch(0.22, 130.0, 48.0, 1.5), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.25 * SR)), 0.8, rng=rng), [(320.0, 0.05, 0.9), (740.0, 0.03, 0.4)]), 0.0),
    ), 0.40, 0.16), lufs=-18.5)

    # Factory Alarm (playful brass/synth two-tone)
    al_t = time_axis(0.55)
    al = np.where((al_t % 0.26) < 0.13, np.sin(2 * math.pi * 660.0 * al_t), np.sin(2 * math.pi * 523.25 * al_t))
    al = filter_lp(soft_saturate(al, 1.3), 2400.0) * adsr(len(al_t), 0.01, 0.05, 0.85, 0.06)
    save_sfx(results, "Chapter3", "SFX_Ch3_Factory_Alarm", room_reverb(al, 0.42, 0.16), lufs=-20.5)

    # Pusher Extend, Crane Move Loop, Claw Attach, Electromagnet On/Off
    save_sfx(results, "Chapter3", "SFX_Ch3_Conveyor_Pusher", room_reverb(mix_layers(
        (pitch_env_tone(190.0, 380.0, 0.16, curve="sqrt") * exp_decay(int(round(0.16 * SR)), 0.06), 0.0),
        (filter_bp(pink_noise(int(round(0.18 * SR)), rng), 800.0, 3600.0) * exp_decay(int(round(0.18 * SR)), 0.06) * 0.55, 0.0),
    ), 0.28, 0.12), lufs=-19.0)

    cm = 0.6 * np.sin(2 * math.pi * 96.0 * time_axis(2.0)) + 0.35 * np.sin(2 * math.pi * 192.0 * time_axis(2.0)) + 0.2 * filter_bp(pink_noise(int(round(2.0 * SR)), rng), 300.0, 1200.0)
    save_sfx(results, "Chapter3", "SFX_Ch3_Crane_MoveLoop", make_loop(cm, 1.8, 0.18), lufs=-24.0, is_loop=True)

    save_sfx(results, "Chapter3", "SFX_Ch3_Claw_Attach", room_reverb(modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.88, rng=rng), [(380.0, 0.04, 0.9), (980.0, 0.025, 0.6), (1920.0, 0.012, 0.3)]), 0.30, 0.14), lufs=-18.5)
    save_sfx(results, "Chapter3", "SFX_Ch3_Magnet_On", room_reverb(fm_tone(220.0, 55.0, 1.5, 4.0, 0.28) * adsr(int(round(0.28 * SR)), 0.01, 0.08, 0.75, 0.06), 0.35, 0.14), lufs=-19.0)
    save_sfx(results, "Chapter3", "SFX_Ch3_Magnet_Off", room_reverb(pitch_env_tone(320.0, 110.0, 0.22, curve="exp") * exp_decay(int(round(0.22 * SR)), 0.07), 0.32, 0.14), lufs=-19.5)

    # Barrier Rotate, Electric Zap, Capsule Pod Engine Loop
    save_sfx(results, "Chapter3", "SFX_Ch3_Barrier_Rotate", room_reverb(pitch_env_tone(180.0, 260.0, 0.28, curve="linear", harmonics=(1.0, 0.3)) * adsr(int(round(0.28 * SR)), 0.02, 0.08, 0.7, 0.08), 0.32, 0.14), lufs=-20.0)
    zap = mix_layers(
        (fm_tone(360.0, 95.0, 7.5, 1.2, 0.22) * exp_decay(int(round(0.22 * SR)), 0.07), 0.0),
        (filter_bp(pink_noise(int(round(0.16 * SR)), rng), 2000.0, 7000.0) * exp_decay(int(round(0.16 * SR)), 0.04) * 0.45, 0.0),
    )
    save_sfx(results, "Chapter3", "SFX_Ch3_Electric_Zap", room_reverb(zap, 0.34, 0.14), lufs=-18.5)

    pod_t = time_axis(2.2)
    pod_eng = 0.6 * np.sin(2 * math.pi * 80.0 * pod_t) + 0.35 * np.sin(2 * math.pi * 160.0 * pod_t) + 0.15 * np.sin(2 * math.pi * 240.0 * pod_t + 0.3 * np.sin(2 * math.pi * 5.0 * pod_t))
    save_sfx(results, "Chapter3", "SFX_Ch3_CapsulePod_EngineLoop", make_loop(pod_eng, 2.0, 0.2), lufs=-24.0, is_loop=True)

    # NetFolding Creak & Rhythm Hits (Perfect / Normal / Miss)
    creak_n = paper_friction(0.22, center_hz=1900.0, grit=0.6, crackle_rate=160.0, rng=rng) * adsr(int(round(0.22 * SR)), 0.02, 0.08, 0.6, 0.08)
    save_sfx(results, "Chapter3", "SFX_Ch3_NetFold_Creak", room_reverb(creak_n, 0.28, 0.12), lufs=-20.0)

    perf = mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.32 * SR)), 0.78, rng=rng), [(783.99, 0.14, 1.0), (1567.98, 0.07, 0.4)]), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.36 * SR)), 0.78, rng=rng), [(1046.50, 0.18, 1.0), (2093.0, 0.08, 0.4)]), 0.045),
    )
    save_sfx(results, "Chapter3", "SFX_Ch3_Rhythm_Perfect", room_reverb(perf, 0.45, 0.20), lufs=-18.0)
    save_sfx(results, "Chapter3", "SFX_Ch3_Rhythm_Normal", room_reverb(modal_resonator(mallet_impulse(int(round(0.22 * SR)), 0.7, rng=rng), [(523.25, 0.10, 0.9), (1046.5, 0.04, 0.35)]), 0.32, 0.14), lufs=-19.5)
    save_sfx(results, "Chapter3", "SFX_Ch3_Rhythm_Miss", room_reverb(pitch_env_tone(210.0, 125.0, 0.18, curve="exp", harmonics=(1.0, 0.45)) * exp_decay(int(round(0.18 * SR)), 0.07), 0.28, 0.12), lufs=-19.5)

    # Painting Slider Loop & Paint Pool Flow Loop
    sl_loop = paper_friction(2.0, center_hz=1500.0, bandwidth_hz=1400.0, grit=0.45, rng=rng)
    save_sfx(results, "Chapter3", "SFX_Ch3_Slider_MoveLoop", make_loop(sl_loop, 1.8, 0.2), lufs=-24.0, is_loop=True)
    fl_loop = filter_bp(pink_noise(int(round(2.2 * SR)), rng), 320.0, 2200.0)
    save_sfx(results, "Chapter3", "SFX_Ch3_PaintPool_FlowLoop", make_loop(fl_loop, 2.0, 0.22), lufs=-24.0, is_loop=True)

    # UFO Hum & Tractor Beam Loop (end of Ch3!)
    ufo_t = time_axis(2.2)
    ufo_hum = 0.55 * np.sin(2 * math.pi * 110.0 * ufo_t + 0.5 * np.sin(2 * math.pi * 4.0 * ufo_t)) + 0.30 * np.sin(2 * math.pi * 220.0 * ufo_t)
    save_sfx(results, "Chapter3", "SFX_Ch3_UFO_HumLoop", make_loop(ufo_hum, 2.0, 0.2), lufs=-23.5, is_loop=True)
    beam = 0.5 * np.sin(2 * math.pi * 330.0 * ufo_t + 0.9 * np.sin(2 * math.pi * 6.0 * ufo_t)) + 0.35 * np.sin(2 * math.pi * 495.0 * ufo_t)
    save_sfx(results, "Chapter3", "SFX_Ch3_Tractor_BeamLoop", make_loop(beam, 2.0, 0.2), lufs=-22.5, is_loop=True)


def gen_chapter4(results: List[dict]) -> None:
    rng = np.random.default_rng(7000)

    # Area/Perimeter Town Craft (upgrades Chapter4AudioSynth!)
    pencil = mix_layers(
        (paper_friction(0.085, center_hz=3000.0, bandwidth_hz=2200.0, grit=0.72, crackle_rate=240.0, rng=rng) * exp_decay(int(round(0.085 * SR)), 0.025), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.07 * SR)), 0.78, rng=rng), [(960.0, 0.015, 0.7), (1920.0, 0.008, 0.35)]), 0.0),
    )
    save_sfx(results, "Chapter4", "SFX_Ch4_Pencil_Select", room_reverb(pencil, 0.22, 0.1), lufs=-20.0)
    save_sfx(results, "Chapter4", "SFX_Ch4_Backspace", room_reverb(pitch_env_tone(560.0, 280.0, 0.09, curve="exp") * exp_decay(int(round(0.09 * SR)), 0.028), 0.22, 0.1), lufs=-20.5)
    save_sfx(results, "Chapter4", "SFX_Ch4_Fence_Pop", room_reverb(mix_layers(
        (pitch_env_tone(240.0, 560.0, 0.11, curve="sqrt") * exp_decay(int(round(0.11 * SR)), 0.035), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.12 * SR)), 0.75, rng=rng), [(440.0, 0.03, 0.9), (920.0, 0.015, 0.4)]), 0.0),
    ), 0.26, 0.12), lufs=-19.0)
    save_sfx(results, "Chapter4", "SFX_Ch4_Water_Grow", room_reverb(mix_layers(
        (pitch_env_tone(390.0, 940.0, 0.15, curve="exp") * exp_decay(int(round(0.15 * SR)), 0.05), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.65, rng=rng), [(880.0, 0.07, 0.8), (1320.0, 0.04, 0.4)]), 0.02),
    ), 0.34, 0.16), lufs=-19.5)
    save_sfx(results, "Chapter4", "SFX_Ch4_Stone_Place", room_reverb(mix_layers(
        (sub_punch(0.13, 175.0, 62.0, 1.4), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.78, rng=rng), [(310.0, 0.03, 0.9), (720.0, 0.015, 0.45)]), 0.0),
    ), 0.28, 0.12), lufs=-18.5)

    # UFO Mothership Mechanics
    save_sfx(results, "Chapter4", "SFX_Ch4_DualLock_Clunk", room_reverb(mix_layers(
        (sub_punch(0.18, 160.0, 55.0, 1.5), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.2 * SR)), 0.85, rng=rng), [(410.0, 0.04, 0.9), (980.0, 0.02, 0.45)]), 0.02),
    ), 0.35, 0.15), lufs=-18.0)

    save_sfx(results, "Chapter4", "SFX_Ch4_Cannon_Load", room_reverb(pitch_env_tone(140.0, 420.0, 0.28, curve="sqrt") * adsr(int(round(0.28 * SR)), 0.02, 0.08, 0.7, 0.08), 0.32, 0.14), lufs=-18.5)
    save_sfx(results, "Chapter4", "SFX_Ch4_Cannon_Fire", room_reverb(mix_layers(
        (sub_punch(0.36, 155.0, 34.0, 1.9) * 1.0, 0.0),
        (pitch_env_tone(320.0, 95.0, 0.32, curve="exp", harmonics=(1.0, 0.35)) * exp_decay(int(round(0.32 * SR)), 0.11) * 0.7, 0.0),
        (filter_lp(pink_noise(int(round(0.30 * SR)), rng), 3200.0) * exp_decay(int(round(0.30 * SR)), 0.09) * 0.7, 0.0),
    ), 0.48, 0.18), lufs=-16.5)

    turret_t = time_axis(2.0)
    turret = 0.55 * np.sin(2 * math.pi * 130.0 * turret_t) + 0.3 * np.sin(2 * math.pi * 260.0 * turret_t)
    save_sfx(results, "Chapter4", "SFX_Ch4_Turret_MotorLoop", make_loop(turret, 1.8, 0.18), lufs=-24.0, is_loop=True)

    alarm_t = time_axis(0.60)
    alarm_sig = np.sin(2 * math.pi * (480.0 + 180.0 * np.sin(2 * math.pi * 5.0 * alarm_t)) * alarm_t) * adsr(len(alarm_t), 0.02, 0.05, 0.85, 0.08)
    save_sfx(results, "Chapter4", "SFX_Ch4_Mothership_Alarm", room_reverb(alarm_sig, 0.4, 0.16), lufs=-19.5)
    defeat_sig = pitch_env_tone(440.0, 160.0, 0.55, curve="exp", harmonics=(1.0, 0.4)) * adsr(int(round(0.55 * SR)), 0.02, 0.1, 0.75, 0.15)
    save_sfx(results, "Chapter4", "SFX_Ch4_Mothership_DefeatAlarm", room_reverb(defeat_sig, 0.45, 0.18), lufs=-19.0)

    # Chains, Cube, Bridge, Hammer
    chain_layers = []
    for k in range(5):
        cl = modal_resonator(mallet_impulse(int(round(0.10 * SR)), 0.9, rng=rng), [(1450.0 + k * 140.0, 0.025, 0.8), (2800.0, 0.012, 0.4)])
        chain_layers.append((cl * 0.6, k * 0.045))
    save_sfx(results, "Chapter4", "SFX_Ch4_Chain_Rattle", room_reverb(mix_layers(*chain_layers), 0.32, 0.14), lufs=-19.5)
    save_sfx(results, "Chapter4", "SFX_Ch4_Chain_Strain", room_reverb(karplus_strong(140.0, 0.30, 0.4, 0.988, rng=rng), 0.32, 0.14), lufs=-20.0)
    save_sfx(results, "Chapter4", "SFX_Ch4_Chain_Connect", room_reverb(mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.88, rng=rng), [(420.0, 0.04, 0.9), (1240.0, 0.03, 0.6)]), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.22 * SR)), 0.7, rng=rng), [(880.0, 0.09, 0.8)]), 0.04),
    ), 0.35, 0.16), lufs=-18.5)

    save_sfx(results, "Chapter4", "SFX_Ch4_Cube_RotateStep", room_reverb(modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.8, rng=rng), [(220.0, 0.035, 0.9), (510.0, 0.02, 0.5)]), 0.28, 0.12), lufs=-19.0)
    save_sfx(results, "Chapter4", "SFX_Ch4_Cube_DockArrival", room_reverb(mix_layers((sub_punch(0.18, 145.0, 50.0, 1.5), 0.0), (modal_resonator(mallet_impulse(int(round(0.28 * SR)), 0.7, rng=rng), [(659.25, 0.12, 0.8), (987.77, 0.14, 0.9)]), 0.03)), 0.4, 0.16), lufs=-18.5)
    save_sfx(results, "Chapter4", "SFX_Ch4_Bridge_Extend", room_reverb(pitch_env_tone(220.0, 480.0, 0.34, curve="sqrt") * adsr(int(round(0.34 * SR)), 0.02, 0.08, 0.75, 0.1), 0.38, 0.16), lufs=-19.0)
    save_sfx(results, "Chapter4", "SFX_Ch4_Hammer_Hit", room_reverb(mix_layers((sub_punch(0.28, 150.0, 38.0, 1.85), 0.0), (modal_resonator(mallet_impulse(int(round(0.24 * SR)), 0.9, rng=rng), [(280.0, 0.05, 0.9), (740.0, 0.025, 0.5)]), 0.0)), 0.40, 0.16), lufs=-17.0)

    # Laser, Printer, Scanner, Treadmill
    save_sfx(results, "Chapter4", "SFX_Ch4_Laser_Zap", room_reverb(pitch_env_tone(1280.0, 260.0, 0.18, curve="exp", harmonics=(1.0, 0.35, 0.15)) * exp_decay(int(round(0.18 * SR)), 0.06), 0.30, 0.14), lufs=-18.5)
    lt = time_axis(2.2)
    lhum = 0.55 * np.sin(2 * math.pi * 150.0 * lt) + 0.3 * np.sin(2 * math.pi * 300.0 * lt + 0.4 * np.sin(2 * math.pi * 6.0 * lt))
    save_sfx(results, "Chapter4", "SFX_Ch4_Laser_HumLoop", make_loop(lhum, 2.0, 0.2), lufs=-24.0, is_loop=True)
    save_sfx(results, "Chapter4", "SFX_Ch4_Laser_LevelUp", room_reverb(pitch_env_tone(330.0, 880.0, 0.30, curve="sqrt") * adsr(int(round(0.30 * SR)), 0.02, 0.08, 0.7, 0.1), 0.36, 0.16), lufs=-19.0)
    save_sfx(results, "Chapter4", "SFX_Ch4_Laser_Shutdown", room_reverb(pitch_env_tone(640.0, 95.0, 0.38, curve="exp") * exp_decay(int(round(0.38 * SR)), 0.14), 0.40, 0.16), lufs=-19.0)

    conv_loop = 0.45 * np.sin(2 * math.pi * 88.0 * lt) + 0.35 * filter_bp(pink_noise(len(lt), rng), 250.0, 1400.0)
    save_sfx(results, "Chapter4", "SFX_Ch4_Conveyor_RunLoop", make_loop(conv_loop, 2.0, 0.2), lufs=-24.0, is_loop=True)
    save_sfx(results, "Chapter4", "SFX_Ch4_Print_Laser", room_reverb(fm_tone(880.0, 110.0, 2.5, 0.5, 0.24) * adsr(int(round(0.24 * SR)), 0.01, 0.06, 0.7, 0.06), 0.32, 0.14), lufs=-19.5)

    scan_loop = 0.5 * np.sin(2 * math.pi * 240.0 * lt + 0.5 * np.sin(2 * math.pi * 3.0 * lt)) + 0.25 * np.sin(2 * math.pi * 480.0 * lt)
    save_sfx(results, "Chapter4", "SFX_Ch4_Scanner_HumLoop", make_loop(scan_loop, 2.0, 0.2), lufs=-24.0, is_loop=True)
    save_sfx(results, "Chapter4", "SFX_Ch4_Scanner_Complete", room_reverb(mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.28 * SR)), 0.75, rng=rng), [(659.25, 0.12, 0.9), (1318.5, 0.05, 0.3)]), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.34 * SR)), 0.75, rng=rng), [(987.77, 0.16, 1.0), (1975.5, 0.07, 0.4)]), 0.08),
    ), 0.42, 0.18), lufs=-18.5)
    save_sfx(results, "Chapter4", "SFX_Ch4_Seesaw_Tilt", room_reverb(pitch_env_tone(210.0, 165.0, 0.18, curve="exp") * exp_decay(int(round(0.18 * SR)), 0.06), 0.28, 0.12), lufs=-20.0)
    tread_loop = 0.5 * np.sin(2 * math.pi * 115.0 * lt) + 0.25 * filter_bp(pink_noise(len(lt), rng), 400.0, 1800.0)
    save_sfx(results, "Chapter4", "SFX_Ch4_Treadmill_HumLoop", make_loop(tread_loop, 2.0, 0.2), lufs=-24.0, is_loop=True)


def gen_chapter5(results: List[dict]) -> None:
    rng = np.random.default_rng(8000)
    vt = time_axis(2.2)

    # Cardboard Vacuum Hum Loop (gentle suction turbine + paper tube warmth)
    vac = (0.35 * np.sin(2 * math.pi * 92.0 * vt) + 0.16 * np.sin(2 * math.pi * 184.0 * vt) +
           0.55 * filter_bp(pink_noise(len(vt), rng), 240.0, 1400.0))
    vac = filter_lp(vac, 1900.0, order=2)
    save_sfx(results, "Chapter5", "SFX_Ch5_Vacuum_HumLoop", make_loop(vac, 2.0, 0.2), lufs=-25.5, is_loop=True)

    # Vacuum Suck Leaf & Eject Paper
    suck = mix_layers(
        (pitch_env_tone(320.0, 880.0, 0.22, curve="exp") * exp_decay(int(round(0.22 * SR)), 0.07) * 0.65, 0.0),
        (paper_friction(0.18, center_hz=2600.0, grit=0.6, rng=rng) * exp_decay(int(round(0.18 * SR)), 0.05) * 0.7, 0.0),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_Vacuum_SuckLeaf", room_reverb(suck, 0.34, 0.14), lufs=-19.0)
    eject = mix_layers(
        (sub_punch(0.16, 165.0, 58.0, 1.5), 0.0),
        (paper_friction(0.28, center_hz=2200.0, grit=0.55, rng=rng) * exp_decay(int(round(0.28 * SR)), 0.09) * 0.8, 0.0),
        (pitch_env_tone(280.0, 740.0, 0.22, curve="bounce") * exp_decay(int(round(0.22 * SR)), 0.08) * 0.65, 0.01),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_Vacuum_EjectPaper", room_reverb(eject, 0.42, 0.16), lufs=-18.0)

    # Boss Hit Explosion & Moon Cannon Ready/Boom
    boss_boom = mix_layers(
        (sub_punch(0.52, 135.0, 30.0, 2.0) * 1.0, 0.0),
        (filter_lp(pink_noise(int(round(0.60 * SR)), rng), 2800.0) * exp_decay(int(round(0.60 * SR)), 0.18) * 0.9, 0.0),
        (modal_resonator(mallet_impulse(int(round(0.45 * SR)), 0.9, rng=rng), [(115.0, 0.15, 0.9), (310.0, 0.07, 0.5)]), 0.0),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_Boss_HitExplosion", room_reverb(boss_boom, 0.65, 0.22), lufs=-16.0)
    save_sfx(results, "Chapter5", "SFX_Ch5_MoonCannon_FireBoom", room_reverb(boss_boom, 0.70, 0.24), lufs=-16.0)

    ready_ch = mix_layers(
        (modal_resonator(mallet_impulse(int(round(0.32 * SR)), 0.72, rng=rng), [(587.33, 0.14, 0.9), (1174.66, 0.06, 0.35)]), 0.0),
        (modal_resonator(mallet_impulse(int(round(0.38 * SR)), 0.72, rng=rng), [(880.0, 0.18, 1.0), (1760.0, 0.08, 0.4)]), 0.08),
    )
    save_sfx(results, "Chapter5", "SFX_Ch5_MoonCannon_ReadyChime", room_reverb(ready_ch, 0.5, 0.2), lufs=-18.5)
    save_sfx(results, "Chapter5", "SFX_Ch5_PowerGrid_Online", room_reverb(mix_layers(
        (pitch_env_tone(120.0, 520.0, 0.45, curve="sqrt") * adsr(int(round(0.45 * SR)), 0.03, 0.1, 0.75, 0.15) * 0.7, 0.0),
        (ready_ch * 0.7, 0.12),
    ), 0.5, 0.2), lufs=-18.0)

    c_hum = 0.55 * np.sin(2 * math.pi * 138.0 * vt) + 0.35 * np.sin(2 * math.pi * 276.0 * vt + 0.4 * np.sin(2 * math.pi * 4.5 * vt))
    save_sfx(results, "Chapter5", "SFX_Ch5_Cannon_ChargedHumLoop", make_loop(c_hum, 2.0, 0.2), lufs=-23.5, is_loop=True)

    # Hydraulic, Mirror Rotate Hum, Solar Valve, Lever, Hatch, Chamber Load
    save_sfx(results, "Chapter5", "SFX_Ch5_Hydraulic_Open", room_reverb(mix_layers(
        (filter_bp(pink_noise(int(round(0.38 * SR)), rng), 700.0, 3800.0) * exp_decay(int(round(0.38 * SR)), 0.12) * 0.75, 0.0),
        (pitch_env_tone(190.0, 340.0, 0.34, curve="sqrt") * adsr(int(round(0.34 * SR)), 0.02, 0.1, 0.7, 0.1) * 0.65, 0.0),
    ), 0.38, 0.16), lufs=-19.0)
    save_sfx(results, "Chapter5", "SFX_Ch5_Mirror_RotateHumLoop", make_loop(0.5 * np.sin(2 * math.pi * 180.0 * vt) + 0.25 * np.sin(2 * math.pi * 360.0 * vt), 2.0, 0.2), lufs=-24.0, is_loop=True)
    save_sfx(results, "Chapter5", "SFX_Ch5_Solar_ValveOpen", room_reverb(mix_layers((modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.8, rng=rng), [(320.0, 0.04, 0.9), (860.0, 0.02, 0.5)]), 0.0), (filter_bp(pink_noise(int(round(0.24 * SR)), rng), 1500.0, 5000.0) * exp_decay(int(round(0.24 * SR)), 0.08) * 0.6, 0.03)), 0.34, 0.14), lufs=-19.0)
    save_sfx(results, "Chapter5", "SFX_Ch5_Lever_Pull", room_reverb(modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.82, rng=rng), [(210.0, 0.045, 0.9), (580.0, 0.02, 0.5)]), 0.3, 0.12), lufs=-19.0)
    save_sfx(results, "Chapter5", "SFX_Ch5_Hatch_Open", room_reverb(mix_layers((sub_punch(0.18, 140.0, 52.0, 1.4), 0.0), (paper_friction(0.26, center_hz=1600.0, grit=0.45, rng=rng) * adsr(int(round(0.26 * SR)), 0.02, 0.08, 0.6, 0.08) * 0.65, 0.02)), 0.36, 0.14), lufs=-18.5)
    save_sfx(results, "Chapter5", "SFX_Ch5_Rocket_ChamberLoad", room_reverb(mix_layers((sub_punch(0.20, 130.0, 48.0, 1.5), 0.0), (pitch_env_tone(240.0, 520.0, 0.24, curve="sqrt") * exp_decay(int(round(0.24 * SR)), 0.08) * 0.65, 0.04)), 0.38, 0.15), lufs=-18.5)

    # Missing Page Collect Chime (magical tearaway paper + crystal chord)
    mp_notes = [523.25, 659.25, 783.99, 987.77, 1318.51, 1567.98]
    mp_layers = [(paper_friction(0.45, center_hz=2800.0, grit=0.4, rng=rng) * adsr(int(round(0.45 * SR)), 0.02, 0.12, 0.55, 0.18) * 0.55, 0.0)]
    for k, fn in enumerate(mp_notes):
        bell = modal_resonator(mallet_impulse(int(round(0.55 * SR)), 0.72, rng=rng), [(fn, 0.28, 0.9), (fn * 2.0, 0.12, 0.35)])
        mp_layers.append((bell * 0.45, k * 0.055))
    save_sfx(results, "Chapter5", "SFX_Ch5_MissingPage_Collect", room_reverb(mix_layers(*mp_layers), 0.65, 0.25), lufs=-18.0, stereo=True)

    # Grand Victory Fanfare (triumphant Mario + Tearaway celebration!)
    gv_seq = [
        (523.25, 0.00), (659.25, 0.12), (783.99, 0.24),
        (1046.50, 0.38), (987.77, 0.54), (1046.50, 0.66),
        (1318.51, 0.84), (1567.98, 1.02),
    ]
    gv_layers = [
        (sub_punch(0.25, 130.0, 50.0, 1.4) * 0.7, 0.0),
        (sub_punch(0.32, 135.0, 44.0, 1.6) * 0.85, 0.38),
        (sub_punch(0.42, 140.0, 40.0, 1.7) * 0.95, 1.02),
    ]
    for fn, st in gv_seq:
        mar = modal_resonator(mallet_impulse(int(round(0.65 * SR)), 0.75, rng=rng), [(fn, 0.32, 1.0), (fn * 2.0, 0.14, 0.42)])
        uke = karplus_strong(fn * 0.5, 0.75, brightness=0.82, damping=0.997, rng=rng)
        gv_layers.append((mar * 0.58, st))
        gv_layers.append((uke * 0.42, st))
    # Final triumphant C major chord ring
    for cf in (523.25, 659.25, 783.99, 1046.50):
        gv_layers.append((karplus_strong(cf, 1.4, brightness=0.80, damping=0.9975, rng=rng) * 0.45, 1.02))
    save_sfx(results, "Chapter5", "SFX_Ch5_GrandVictory_Fanfare", room_reverb(mix_layers(*gv_layers), 0.85, 0.26), lufs=-16.5, stereo=True)


def main() -> None:
    results: List[dict] = []
    gen_shared(results)
    gen_chapter1(results)
    gen_chapter2(results)
    gen_chapter3(results)
    gen_chapter4(results)
    gen_chapter5(results)
    lufs_vals = [r["lufs"] for r in results]
    peak_vals = [r["peak_db"] for r in results]
    print(f"Generated {len(results)} Chapter/Shared WAVs. LUFS range: [{min(lufs_vals):.1f}, {max(lufs_vals):.1f}], Max Peak: {max(peak_vals):.2f} dBTP")


if __name__ == "__main__":
    main()
