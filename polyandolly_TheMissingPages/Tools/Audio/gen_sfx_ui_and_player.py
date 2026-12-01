"""
Phase 2 Audio Generator — UI (Tearaway Paper Craft) & Player Core (Poly & Olly)
================================================================================
Generates multi-layer physical-modeled WAV assets into Assets/Audio/SFX/UI and
Assets/Audio/SFX/Player, ready for SoundEventSO & Unity AudioMixer integration.
"""

from __future__ import annotations

import os
import sys
import math
from typing import List, Dict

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
    stereo_widen,
    room_reverb,
    wrap_seamless_loop,
    mix_layers,
    master_and_save,
)

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_UI = os.path.join(ROOT, "Assets", "Audio", "SFX", "UI")
OUT_PLAYER = os.path.join(ROOT, "Assets", "Audio", "SFX", "Player")
OUT_FOOTSTEPS = os.path.join(OUT_PLAYER, "Footsteps")
OUT_VOCALS = os.path.join(OUT_PLAYER, "Vocals")


# ---------------------------------------------------------------------------
# UI — Tearaway Papercraft / Spiral Notebook Pack
# ---------------------------------------------------------------------------

def gen_ui_pack(results: List[dict]) -> None:
    # 1. Hover tick (4 takes) — crisp tiny cardstock flick + soft wood micro-tap
    for i in range(4):
        rng = np.random.default_rng(100 + i)
        f_var = 1.0 + (i - 1.5) * 0.035
        dur = 0.045
        n = int(round(dur * SR))
        exc = mallet_impulse(n, hardness=0.75, rng=rng)
        wood = modal_resonator(exc, [
            (920.0 * f_var, 0.014, 0.7),
            (1850.0 * f_var, 0.009, 0.4),
        ])
        paper = paper_friction(dur, center_hz=3600.0 * f_var, bandwidth_hz=2200.0, grit=0.5, crackle_rate=140.0, rng=rng)
        paper *= exp_decay(n, 0.011, attack_ms=0.5)
        sig = mix_layers((wood * 0.65, 0.0), (paper * 0.48, 0.0))
        sig = filter_lp(stereo_widen(sig, width=0.22, haas_ms=2.5), 5800.0, order=1)
        results.append(master_and_save(
            os.path.join(OUT_UI, f"UI_Paper_Hover_{i+1:02d}.wav"),
            sig, target_lufs=-22.5, stereo=True
        ))

    # 2. Click (4 takes) — tactile kraft button press + warm marimba tap
    for i in range(4):
        rng = np.random.default_rng(200 + i)
        f_var = 1.0 + (i - 1.5) * 0.03
        dur = 0.095
        n = int(round(dur * SR))
        exc = mallet_impulse(n, hardness=0.72, rng=rng)
        tap = modal_resonator(exc, [
            (540.0 * f_var, 0.026, 1.0),
            (1090.0 * f_var, 0.016, 0.55),
            (2180.0 * f_var, 0.008, 0.20),
        ])
        crisp = paper_friction(0.04, center_hz=2300.0 * f_var, bandwidth_hz=1800.0, grit=0.45, crackle_rate=80.0, rng=rng)
        crisp *= exp_decay(len(crisp), 0.012, attack_ms=0.5)
        thump = sub_punch(0.055, f_start=190.0 * f_var, f_end=95.0, drive=1.1)
        sig = mix_layers((tap * 0.78, 0.0), (crisp * 0.42, 0.0), (thump * 0.16, 0.0))
        sig = filter_lp(room_reverb(sig, rt60=0.22, wet=0.10, predelay_ms=4.0), 5200.0, order=1)
        results.append(master_and_save(
            os.path.join(OUT_UI, f"UI_Paper_Click_{i+1:02d}.wav"),
            sig, target_lufs=-18.5, stereo=True
        ))

    # 3. Stamp Confirm (3 takes) — chunky rubber/paper stamp + bright C5-G5 marimba sparkle
    for i in range(3):
        rng = np.random.default_rng(300 + i)
        f_var = 1.0 + (i - 1) * 0.018
        n_stamp = int(round(0.18 * SR))
        exc = mallet_impulse(n_stamp, hardness=0.78, rng=rng)
        stamp_body = modal_resonator(exc, [
            (185.0 * f_var, 0.045, 1.0),
            (410.0 * f_var, 0.028, 0.55),
            (1260.0, 0.012, 0.25),
        ])
        punch = sub_punch(0.12, f_start=170.0, f_end=64.0, drive=1.5)
        rustle = paper_friction(0.09, center_hz=2100.0, bandwidth_hz=1600.0, grit=0.42, crackle_rate=60.0, rng=rng) * exp_decay(int(round(0.09 * SR)), 0.028)
        n_ch = int(round(0.32 * SR))
        exc_c1 = mallet_impulse(n_ch, hardness=0.65, rng=rng)
        c1 = modal_resonator(exc_c1, [(523.25 * f_var, 0.14, 0.9), (1046.5 * f_var, 0.07, 0.35), (2093.0 * f_var, 0.03, 0.15)])
        c2 = modal_resonator(exc_c1, [(783.99 * f_var, 0.18, 1.0), (1567.98 * f_var, 0.09, 0.42), (3135.96 * f_var, 0.04, 0.18)])
        sig = mix_layers(
            (punch * 0.55, 0.0),
            (stamp_body * 0.65, 0.0),
            (rustle * 0.40, 0.004),
            (c1 * 0.55, 0.015),
            (c2 * 0.62, 0.068),
        )
        sig = filter_lp(room_reverb(sig, rt60=0.32, wet=0.14), 5200.0, order=1)
        results.append(master_and_save(
            os.path.join(OUT_UI, f"UI_Paper_StampConfirm_{i+1:02d}.wav"),
            sig, target_lufs=-17.0, stereo=True
        ))

    # 4. Back / Cancel (3 takes) — downward paper fold + soft wood drop
    for i in range(3):
        rng = np.random.default_rng(400 + i)
        f_var = 1.0 + (i - 1) * 0.025
        dur = 0.14
        n = int(round(dur * SR))
        slide = pitch_env_tone(460.0 * f_var, 230.0 * f_var, dur, curve="exp", harmonics=(1.0, 0.25, 0.06))
        slide *= exp_decay(n, 0.045, attack_ms=2.0)
        fol = paper_friction(0.11, center_hz=1650.0, bandwidth_hz=1400.0, grit=0.40, crackle_rate=45.0, rng=rng) * exp_decay(int(round(0.11 * SR)), 0.035)
        sig = mix_layers((slide * 0.55, 0.0), (fol * 0.65, 0.0))
        sig = filter_lp(filter_hp(room_reverb(sig, rt60=0.25, wet=0.12), 160.0, order=2), 4600.0, order=1)
        results.append(master_and_save(
            os.path.join(OUT_UI, f"UI_Paper_Back_{i+1:02d}.wav"),
            sig, target_lufs=-18.5, stereo=True
        ))

    # 5. Book Page Turn (4 takes) — organic Tearaway fluttering leaf sweep + soft thumb settle (zero sub-bass boom!)
    for i in range(4):
        rng = np.random.default_rng(500 + i)
        bright = 1550.0 + i * 160.0
        sweep_dur = 0.22
        n_sw = int(round(sweep_dur * SR))
        t_sw = np.linspace(0.0, 1.0, n_sw)
        sw_env = (np.sin(math.pi * t_sw) ** 1.35) * (0.65 + 0.35 * t_sw)
        sw1 = paper_friction(sweep_dur, center_hz=bright, bandwidth_hz=1500.0, grit=0.38, crackle_rate=38.0, rng=rng) * sw_env
        sw2 = paper_friction(0.14, center_hz=bright + 600.0, bandwidth_hz=1600.0, grit=0.35, crackle_rate=42.0, rng=rng) * (np.sin(np.linspace(0.0, math.pi, int(round(0.14 * SR)))) ** 1.2)
        n_set = int(round(0.075 * SR))
        settle = paper_friction(0.075, center_hz=1180.0, bandwidth_hz=1000.0, grit=0.42, crackle_rate=30.0, rng=rng) * exp_decay(n_set, 0.022, attack_ms=1.5)
        felt_tap = modal_resonator(mallet_impulse(n_set, 0.45, rng=rng), [(360.0, 0.018, 0.65), (720.0, 0.009, 0.22)]) * 0.28
        sig = mix_layers((sw1 * 0.85, 0.0), (sw2 * 0.62, 0.055), (settle * 0.68, 0.14), (felt_tap, 0.145))
        sig = filter_lp(filter_hp(room_reverb(sig, rt60=0.24, wet=0.10), 180.0, order=2), 5000.0, order=2)
        results.append(master_and_save(
            os.path.join(OUT_UI, f"UI_Book_PageTurn_{i+1:02d}.wav"),
            sig, target_lufs=-18.5, stereo=True
        ))

    # 6. Tab Flip (3 takes) — crisp cardstock index divider + warm woodblock tap (no karplus zap!)
    for i in range(3):
        rng = np.random.default_rng(600 + i)
        f_var = 1.0 + (i - 1) * 0.045
        card = paper_friction(0.075, center_hz=1900.0 * f_var, bandwidth_hz=1500.0, grit=0.42, crackle_rate=36.0, rng=rng)
        card *= exp_decay(len(card), 0.024, attack_ms=1.0)
        wood = modal_resonator(
            mallet_impulse(int(round(0.09 * SR)), 0.62, rng=rng),
            [(493.88 * f_var, 0.030, 0.85), (987.77 * f_var, 0.014, 0.28)]
        )
        sig = mix_layers((card * 0.72, 0.0), (wood * 0.62, 0.008))
        sig = filter_lp(filter_hp(room_reverb(sig, rt60=0.22, wet=0.10), 190.0, order=2), 4300.0, order=2)
        results.append(master_and_save(
            os.path.join(OUT_UI, f"UI_Book_TabFlip_{i+1:02d}.wav"),
            sig, target_lufs=-18.0, stereo=True
        ))

    # 7. Slider Tick (4 takes) — subtle wooden pencil ratchet
    for i in range(4):
        rng = np.random.default_rng(700 + i)
        f_var = 1.0 + (i - 1.5) * 0.045
        n = int(round(0.038 * SR))
        exc = mallet_impulse(n, 0.82, rng=rng)
        tick = modal_resonator(exc, [(1180.0 * f_var, 0.009, 0.9), (2420.0 * f_var, 0.005, 0.45)])
        sig = filter_lp(stereo_widen(tick, width=0.18, haas_ms=1.8), 4800.0, order=1)
        results.append(master_and_save(
            os.path.join(OUT_UI, f"UI_Slider_Tick_{i+1:02d}.wav"),
            sig, target_lufs=-20.5, stereo=True
        ))

    # 8. Dialog Open / Close (warm folded craft card + marimba chime)
    for is_open in (True, False):
        rng = np.random.default_rng(800 if is_open else 801)
        dur = 0.26
        n = int(round(dur * SR))
        whoosh = paper_friction(dur, center_hz=1450.0, bandwidth_hz=1300.0, grit=0.35, crackle_rate=30.0, rng=rng)
        whoosh *= (np.sin(np.linspace(0.0, math.pi, n)) ** 1.1)
        notes = [523.25, 659.25, 783.99] if is_open else [659.25, 523.25]
        layers = [(whoosh * 0.58, 0.0)]
        for k, f_note in enumerate(notes):
            nt = modal_resonator(mallet_impulse(int(round(0.22 * SR)), 0.55, rng=rng), [(f_note, 0.12, 0.95), (f_note * 2.0, 0.05, 0.25)])
            layers.append((nt * 0.65, 0.02 + k * 0.050))
        sig = filter_lp(filter_hp(room_reverb(mix_layers(*layers), rt60=0.30, wet=0.13), 160.0, order=2), 3800.0, order=2)
        fname = "UI_Dialog_Open.wav" if is_open else "UI_Dialog_Close.wav"
        results.append(master_and_save(os.path.join(OUT_UI, fname), sig, target_lufs=-18.0, stereo=True))

    # 8b. Journal Open / Close (tactile leather scrapbook cover + warm G4-B4-D5 kalimba)
    rng_jo = np.random.default_rng(810)
    jo_cover = modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.52, rng=rng_jo), [(230.0, 0.045, 0.85), (470.0, 0.022, 0.42)]) * 0.48
    jo_paper = paper_friction(0.24, center_hz=1550.0, bandwidth_hz=1400.0, grit=0.45, crackle_rate=38.0, rng=rng_jo) * adsr(int(round(0.24 * SR)), 0.015, 0.08, 0.58, 0.09)
    jo_layers = [(jo_cover, 0.0), (jo_paper * 0.72, 0.015)]
    for k, f_n in enumerate([392.00, 493.88, 587.33]):
        kal = modal_resonator(mallet_impulse(int(round(0.28 * SR)), 0.54, rng=rng_jo), [(f_n, 0.14, 0.95), (f_n * 2.0, 0.06, 0.25)])
        jo_layers.append((kal * 0.58, 0.03 + k * 0.055))
    sig_jo = filter_lp(filter_hp(room_reverb(mix_layers(*jo_layers), rt60=0.32, wet=0.14), 155.0, order=2), 3600.0, order=2)
    results.append(master_and_save(os.path.join(OUT_UI, "UI_Journal_Open.wav"), sig_jo, target_lufs=-17.5, stereo=True))

    rng_jc = np.random.default_rng(811)
    jc_paper = paper_friction(0.15, center_hz=1250.0, bandwidth_hz=1100.0, grit=0.40, crackle_rate=32.0, rng=rng_jc) * exp_decay(int(round(0.15 * SR)), 0.048)
    jc_shut = modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.56, rng=rng_jc), [(280.0, 0.032, 0.85), (195.0, 0.045, 0.55)]) * 0.58
    jc_n1 = modal_resonator(mallet_impulse(int(round(0.16 * SR)), 0.52, rng=rng_jc), [(587.33, 0.065, 0.8)]) * 0.35
    jc_n2 = modal_resonator(mallet_impulse(int(round(0.20 * SR)), 0.50, rng=rng_jc), [(392.00, 0.085, 0.85)]) * 0.42
    sig_jc = filter_lp(filter_hp(room_reverb(mix_layers((jc_paper * 0.65, 0.0), (jc_n1, 0.005), (jc_n2, 0.055), (jc_shut, 0.04)), rt60=0.24, wet=0.10), 155.0, order=2), 3200.0, order=2)
    results.append(master_and_save(os.path.join(OUT_UI, "UI_Journal_Close.wav"), sig_jc, target_lufs=-18.0, stereo=True))

    # 9. Join Manager Lobby SFX
    for i in range(3):
        rng = np.random.default_rng(900 + i)
        f_var = 1.0 + (i - 1) * 0.03
        slide = paper_friction(0.12, center_hz=2100.0, bandwidth_hz=1600.0, grit=0.45, rng=rng) * exp_decay(int(round(0.12 * SR)), 0.04)
        peg = modal_resonator(mallet_impulse(int(round(0.12 * SR)), 0.75, rng=rng), [(460.0 * f_var, 0.035, 1.0), (940.0 * f_var, 0.018, 0.4)])
        sig = room_reverb(mix_layers((slide * 0.55, 0.0), (peg * 0.75, 0.025)), rt60=0.26, wet=0.14)
        results.append(master_and_save(os.path.join(OUT_UI, f"UI_Lobby_ChipMove_{i+1:02d}.wav"), sig, target_lufs=-18.0, stereo=True))

    for i in range(2):
        rng = np.random.default_rng(910 + i)
        bonk1 = pitch_env_tone(220.0, 145.0, 0.11, curve="exp", harmonics=(1.0, 0.35, 0.12)) * exp_decay(int(round(0.11 * SR)), 0.04)
        bonk2 = modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.5, rng=rng), [(175.0, 0.04, 0.9), (360.0, 0.02, 0.4)])
        sig = room_reverb(mix_layers((bonk1 * 0.6, 0.0), (bonk2 * 0.6, 0.03)), rt60=0.24, wet=0.12)
        results.append(master_and_save(os.path.join(OUT_UI, f"UI_Lobby_ChipBlocked_{i+1:02d}.wav"), sig, target_lufs=-18.0, stereo=True))

    # Poly Ready (Bright marimba + cheerful Biped chirp)
    rng_p = np.random.default_rng(920)
    m_p1 = modal_resonator(mallet_impulse(int(round(0.22 * SR)), 0.7, rng=rng_p), [(659.25, 0.11, 1.0), (1318.5, 0.05, 0.35)])
    m_p2 = modal_resonator(mallet_impulse(int(round(0.25 * SR)), 0.7, rng=rng_p), [(987.77, 0.13, 1.0), (1975.5, 0.06, 0.35)])
    chirp_p = formant_chirp(460.0, 660.0, 0.16, vowel="i", formant_shift=1.22, rng=rng_p)
    sig_pr = room_reverb(mix_layers((m_p1 * 0.55, 0.0), (m_p2 * 0.65, 0.06), (chirp_p * 0.48, 0.02)), rt60=0.35, wet=0.16)
    results.append(master_and_save(os.path.join(OUT_UI, "UI_Lobby_PlayerReady_Poly.wav"), sig_pr, target_lufs=-17.0, stereo=True))

    # Olly Ready (Warm celesta/bell + cute warm chirp)
    rng_o = np.random.default_rng(921)
    m_o1 = modal_resonator(mallet_impulse(int(round(0.24 * SR)), 0.55, rng=rng_o), [(523.25, 0.13, 1.0), (1046.5, 0.07, 0.42), (1568.0, 0.04, 0.2)])
    m_o2 = modal_resonator(mallet_impulse(int(round(0.28 * SR)), 0.55, rng=rng_o), [(783.99, 0.16, 1.0), (1567.98, 0.08, 0.42)])
    chirp_o = formant_chirp(290.0, 410.0, 0.17, vowel="o", formant_shift=0.95, rng=rng_o)
    sig_or = room_reverb(mix_layers((m_o1 * 0.55, 0.0), (m_o2 * 0.65, 0.065), (chirp_o * 0.45, 0.02)), rt60=0.36, wet=0.16)
    results.append(master_and_save(os.path.join(OUT_UI, "UI_Lobby_PlayerReady_Olly.wav"), sig_or, target_lufs=-17.0, stereo=True))

    # All Ready Start (It Takes Two-inspired ukulele + marimba rising flourish)
    rng_st = np.random.default_rng(930)
    chord_freqs = [523.25, 659.25, 783.99, 1046.50]
    layers_st = []
    for k, cf in enumerate(chord_freqs):
        uke = karplus_strong(cf, 0.48, brightness=0.72, damping=0.9965, rng=rng_st)
        mar = modal_resonator(mallet_impulse(int(round(0.35 * SR)), 0.68, rng=rng_st), [(cf, 0.16, 0.9), (cf * 2.0, 0.08, 0.35)])
        layers_st.append((uke * 0.55, k * 0.055))
        layers_st.append((mar * 0.48, k * 0.055))
    pop_low = sub_punch(0.14, f_start=150.0, f_end=60.0, drive=1.3)
    layers_st.append((pop_low * 0.45, 0.0))
    sig_st = room_reverb(mix_layers(*layers_st), rt60=0.45, wet=0.20)
    results.append(master_and_save(os.path.join(OUT_UI, "UI_Lobby_AllReadyStart.wav"), sig_st, target_lufs=-16.0, stereo=True))


# ---------------------------------------------------------------------------
# Player Core — Footsteps, Jumps, Slam, Size-Shift, Telekinesis, Vocals
# ---------------------------------------------------------------------------

def gen_footsteps(results: List[dict]) -> None:
    surfaces = ("Cardboard", "Grass", "Wood", "Stone", "Metal", "Water")
    for s_idx, surf in enumerate(surfaces):
        for take in range(4):
            rng = np.random.default_rng(1000 + s_idx * 20 + take)
            f_var = 1.0 + (take - 1.5) * 0.045
            dur = 0.13 if surf != "Water" else 0.22
            n = int(round(dur * SR))
            exc = mallet_impulse(n, hardness=0.55 if surf in ("Grass", "Water") else 0.72, rng=rng)

            if surf == "Cardboard":
                # Tearaway signature: hollow kraft box tap + subtle paper crinkle
                body = modal_resonator(exc, [
                    (145.0 * f_var, 0.032, 1.0),
                    (290.0 * f_var, 0.020, 0.65),
                    (620.0 * f_var, 0.010, 0.30),
                ])
                crinkle = paper_friction(0.06, center_hz=2400.0 * f_var, bandwidth_hz=1900.0, grit=0.55, crackle_rate=170.0, rng=rng)
                crinkle *= exp_decay(len(crinkle), 0.018)
                sig = mix_layers((body * 0.85, 0.0), (crinkle * 0.45, 0.0))

            elif surf == "Grass":
                # Soft muffled earth thud + leafy brush swish
                thud = sub_punch(0.08, f_start=135.0 * f_var, f_end=62.0, drive=1.1)
                swish = paper_friction(0.11, center_hz=3100.0 * f_var, bandwidth_hz=2800.0, grit=0.7, crackle_rate=220.0, rng=rng)
                swish *= exp_decay(len(swish), 0.028, attack_ms=3.0)
                sig = mix_layers((thud * 0.45, 0.0), (swish * 0.78, 0.003))

            elif surf == "Wood":
                # Warm hollow plank knock
                body = modal_resonator(exc, [
                    (195.0 * f_var, 0.036, 1.0),
                    (395.0 * f_var, 0.022, 0.6),
                    (890.0 * f_var, 0.011, 0.25),
                ])
                thud = sub_punch(0.07, f_start=150.0, f_end=70.0, drive=1.15)
                sig = mix_layers((body * 0.85, 0.0), (thud * 0.40, 0.0))

            elif surf == "Stone":
                # Crisp cobblestone/tile tap + tiny grit
                body = modal_resonator(exc, [
                    (360.0 * f_var, 0.018, 0.85),
                    (1150.0 * f_var, 0.011, 0.60),
                    (2600.0 * f_var, 0.006, 0.30),
                ])
                grit = filter_bp(pink_noise(int(round(0.04 * SR)), rng), 1800.0, 6500.0) * exp_decay(int(round(0.04 * SR)), 0.009)
                sig = mix_layers((body * 0.85, 0.0), (grit * 0.35, 0.0))

            elif surf == "Metal":
                # Playful factory / UFO hull clink-thud (controlled ring so not harsh)
                body = modal_resonator(exc, [
                    (260.0 * f_var, 0.045, 0.85),
                    (615.0 * f_var, 0.032, 0.55),
                    (1490.0 * f_var, 0.018, 0.30),
                ])
                thud = sub_punch(0.08, f_start=165.0, f_end=68.0, drive=1.2)
                sig = mix_layers((body * 0.72, 0.0), (thud * 0.45, 0.0))

            else:  # Water
                # Shallow splash + 2 quick water bubbles
                spl = filter_bp(pink_noise(n, rng), 900.0, 5800.0) * exp_decay(n, 0.052, attack_ms=2.0)
                b1 = pitch_env_tone(380.0 * f_var, 860.0 * f_var, 0.06, curve="exp", harmonics=(1.0, 0.15)) * exp_decay(int(round(0.06 * SR)), 0.018)
                b2 = pitch_env_tone(510.0 * f_var, 1140.0 * f_var, 0.055, curve="exp", harmonics=(1.0, 0.15)) * exp_decay(int(round(0.055 * SR)), 0.016)
                sig = mix_layers((spl * 0.75, 0.0), (b1 * 0.55, 0.015), (b2 * 0.48, 0.055))

            sig = room_reverb(sig, rt60=0.22, wet=0.08)
            results.append(master_and_save(
                os.path.join(OUT_FOOTSTEPS, f"Footstep_{surf}_{take+1:02d}.wav"),
                sig, target_lufs=-17.5, stereo=False
            ))


def gen_player_actions(results: List[dict]) -> None:
    # 1. Poly Jump (3 takes) — Mario-style elastic upward wood-spring
    for i in range(3):
        rng = np.random.default_rng(2000 + i)
        f_var = 1.0 + (i - 1) * 0.03
        dur = 0.18
        n = int(round(dur * SR))
        sw = pitch_env_tone(250.0 * f_var, 610.0 * f_var, dur, curve="sqrt", harmonics=(1.0, 0.30, 0.10))
        sw *= exp_decay(n, 0.065, attack_ms=2.0)
        pop = modal_resonator(mallet_impulse(int(round(0.10 * SR)), 0.72, rng=rng), [(420.0 * f_var, 0.032, 0.85), (860.0 * f_var, 0.016, 0.35)])
        whoosh = paper_friction(0.11, center_hz=2200.0, bandwidth_hz=1800.0, grit=0.35, rng=rng) * exp_decay(int(round(0.11 * SR)), 0.032)
        sig = room_reverb(mix_layers((sw * 0.75, 0.0), (pop * 0.55, 0.0), (whoosh * 0.35, 0.005)), rt60=0.24, wet=0.10)
        results.append(master_and_save(os.path.join(OUT_PLAYER, f"Poly_Jump_{i+1:02d}.wav"), sig, target_lufs=-15.5, stereo=False))

    # 2. Poly Double Jump (3 takes) — crisp spin whoosh + 4th-higher sparkly harmonic pop!
    for i in range(3):
        rng = np.random.default_rng(2020 + i)
        f_var = 1.0 + (i - 1) * 0.025
        dur = 0.22
        n = int(round(dur * SR))
        sw = pitch_env_tone(370.0 * f_var, 880.0 * f_var, dur, curve="sqrt", harmonics=(1.0, 0.32, 0.14))
        sw *= exp_decay(n, 0.072, attack_ms=2.0)
        sparkle = modal_resonator(mallet_impulse(int(round(0.18 * SR)), 0.65, rng=rng), [(987.77 * f_var, 0.065, 0.8), (1480.0 * f_var, 0.035, 0.4)])
        spin = paper_friction(0.16, center_hz=3000.0, bandwidth_hz=2400.0, grit=0.45, rng=rng) * (np.sin(np.linspace(0, math.pi, int(round(0.16 * SR)))) ** 1.1)
        sig = room_reverb(mix_layers((sw * 0.72, 0.0), (sparkle * 0.55, 0.02), (spin * 0.45, 0.0)), rt60=0.28, wet=0.12)
        results.append(master_and_save(os.path.join(OUT_PLAYER, f"Poly_DoubleJump_{i+1:02d}.wav"), sig, target_lufs=-15.0, stereo=False))

    # 3. Olly Jump (3 takes) — warm felt-spring + soft celesta tint (distinct from Poly!)
    for i in range(3):
        rng = np.random.default_rng(2040 + i)
        f_var = 1.0 + (i - 1) * 0.03
        dur = 0.19
        n = int(round(dur * SR))
        sw = pitch_env_tone(205.0 * f_var, 495.0 * f_var, dur, curve="sqrt", harmonics=(1.0, 0.18, 0.05))
        sw *= exp_decay(n, 0.070, attack_ms=3.0)
        bell = modal_resonator(mallet_impulse(int(round(0.16 * SR)), 0.55, rng=rng), [(659.25 * f_var, 0.06, 0.7), (1318.5 * f_var, 0.03, 0.25)])
        whoosh = paper_friction(0.11, center_hz=1750.0, bandwidth_hz=1500.0, grit=0.3, rng=rng) * exp_decay(int(round(0.11 * SR)), 0.035)
        sig = room_reverb(mix_layers((sw * 0.78, 0.0), (bell * 0.50, 0.01), (whoosh * 0.35, 0.0)), rt60=0.25, wet=0.10)
        results.append(master_and_save(os.path.join(OUT_PLAYER, f"Olly_Jump_{i+1:02d}.wav"), sig, target_lufs=-15.5, stereo=False))

    # 4. Player Land Soft & Heavy (3 takes each)
    for heavy in (False, True):
        for i in range(3):
            rng = np.random.default_rng((2100 if heavy else 2080) + i)
            f_var = 1.0 + (i - 1) * 0.04
            dur = 0.22 if heavy else 0.13
            punch = sub_punch(dur, f_start=(155.0 if heavy else 135.0) * f_var, f_end=(45.0 if heavy else 68.0), drive=(1.65 if heavy else 1.2))
            box = modal_resonator(mallet_impulse(int(round(dur * SR)), 0.65, rng=rng), [
                (140.0 * f_var, 0.045 if heavy else 0.024, 0.9),
                (310.0 * f_var, 0.025 if heavy else 0.014, 0.5),
            ])
            dust = paper_friction(dur * 0.75, center_hz=1900.0, bandwidth_hz=1800.0, grit=0.55, rng=rng)
            dust *= exp_decay(len(dust), 0.045 if heavy else 0.022)
            sig = room_reverb(mix_layers((punch * (0.95 if heavy else 0.65), 0.0), (box * 0.7, 0.0), (dust * 0.45, 0.004)), rt60=0.28, wet=0.12)
            label = "Heavy" if heavy else "Soft"
            results.append(master_and_save(
                os.path.join(OUT_PLAYER, f"Player_Land_{label}_{i+1:02d}.wav"),
                sig, target_lufs=(-14.5 if heavy else -16.8), stereo=False
            ))

    # 5. Ground Slam: Hang, Descent Whoosh, Impact (DK Bananza chunky!)
    for i in range(2):
        rng = np.random.default_rng(2120 + i)
        # Hang: tight mid-air coil-up zip
        dur = 0.15
        n = int(round(dur * SR))
        zip_up = pitch_env_tone(320.0, 940.0, dur, curve="quad", harmonics=(1.0, 0.35, 0.14))
        zip_up *= adsr(n, a=0.01, d=0.04, s=0.7, r=0.04)
        twang = karplus_strong(440.0 + i * 22.0, dur, brightness=0.8, damping=0.985, rng=rng)
        sig = room_reverb(mix_layers((zip_up * 0.68, 0.0), (twang * 0.45, 0.0)), rt60=0.25, wet=0.12)
        results.append(master_and_save(os.path.join(OUT_PLAYER, f"Player_Slam_Hang_{i+1:02d}.wav"), sig, target_lufs=-15.5, stereo=False))

    # Descent Whoosh
    rng_dw = np.random.default_rng(2130)
    dw_dur = 0.45
    dw_n = int(round(dw_dur * SR))
    wind = paper_friction(dw_dur, center_hz=1450.0, bandwidth_hz=2000.0, grit=0.25, crackle_rate=30.0, rng=rng_dw)
    drop = pitch_env_tone(640.0, 190.0, dw_dur, curve="exp", harmonics=(1.0, 0.25))
    env_dw = adsr(dw_n, a=0.03, d=0.1, s=0.85, r=0.08)
    sig_dw = room_reverb((wind * 0.65 + drop * 0.45) * env_dw, rt60=0.30, wet=0.14)
    results.append(master_and_save(os.path.join(OUT_PLAYER, "Player_Slam_DescentWhoosh.wav"), sig_dw, target_lufs=-16.0, stereo=False))

    # Slam Impact (3 takes) — DK Bananza style heavy punch + cardboard/wood crack + sub drop + debris
    for i in range(3):
        rng = np.random.default_rng(2140 + i)
        f_var = 1.0 + (i - 1) * 0.035
        dur = 0.42
        n = int(round(dur * SR))
        # Layer 1: Crisp kraft/wood transient snap
        snap = paper_friction(0.055, center_hz=3200.0 * f_var, bandwidth_hz=2800.0, grit=0.75, crackle_rate=260.0, rng=rng)
        snap *= exp_decay(len(snap), 0.015, attack_ms=0.5)
        # Layer 2: Huge sub-punch drop
        sub = sub_punch(0.34, f_start=140.0 * f_var, f_end=36.0, drive=1.9)
        # Layer 3: Hollow wooden/cardboard crate boom
        boom = modal_resonator(mallet_impulse(n, 0.85, rng=rng), [
            (92.0 * f_var, 0.11, 1.0),
            (188.0 * f_var, 0.065, 0.72),
            (430.0 * f_var, 0.025, 0.35),
        ])
        # Layer 4: Scatter debris / paper flutter tail
        deb = paper_friction(0.28, center_hz=1900.0, bandwidth_hz=2100.0, grit=0.65, crackle_rate=160.0, rng=rng)
        deb *= exp_decay(len(deb), 0.085, attack_ms=8.0)
        sig = room_reverb(mix_layers((snap * 0.75, 0.0), (sub * 1.05, 0.0), (boom * 0.85, 0.0), (deb * 0.48, 0.018)), rt60=0.45, wet=0.18)
        results.append(master_and_save(os.path.join(OUT_PLAYER, f"Player_Slam_Impact_{i+1:02d}.wav"), sig, target_lufs=-13.5, stereo=False))

    # 6. Poly Size Shifting (Grow & Shrink — Mario mushroom + Tearaway paper-fan unfold!)
    for is_grow in (True, False):
        for i in range(2):
            rng = np.random.default_rng((2200 if is_grow else 2220) + i)
            dur = 0.52
            n = int(round(dur * SR))
            if is_grow:
                sweep = pitch_env_tone(210.0, 680.0, dur, curve="bounce", harmonics=(1.0, 0.32, 0.12, 0.05), vib_hz=14.0, vib_cents=45.0)
                sweep *= adsr(n, a=0.015, d=0.12, s=0.72, r=0.14)
                fan = paper_friction(0.38, center_hz=2300.0, bandwidth_hz=2000.0, grit=0.5, crackle_rate=120.0, rng=rng)
                fan *= adsr(len(fan), a=0.02, d=0.1, s=0.6, r=0.12)
                arp_notes = [523.25, 659.25, 783.99, 1046.50]
            else:
                sweep = pitch_env_tone(780.0, 220.0, dur, curve="exp", harmonics=(1.0, 0.28, 0.10), vib_hz=16.0, vib_cents=50.0)
                sweep *= adsr(n, a=0.012, d=0.12, s=0.68, r=0.14)
                fan = paper_friction(0.36, center_hz=2900.0, bandwidth_hz=2200.0, grit=0.6, crackle_rate=150.0, rng=rng)
                fan *= adsr(len(fan), a=0.015, d=0.1, s=0.55, r=0.12)
                arp_notes = [1046.50, 783.99, 659.25, 523.25]

            layers = [(sweep * 0.72, 0.0), (fan * 0.55, 0.02)]
            for k, fn in enumerate(arp_notes):
                m = modal_resonator(mallet_impulse(int(round(0.22 * SR)), 0.65, rng=rng), [(fn, 0.08, 0.8), (fn * 2.0, 0.035, 0.3)])
                layers.append((m * 0.42, 0.03 + k * 0.075))
            sig = room_reverb(mix_layers(*layers), rt60=0.38, wet=0.18)
            tag = "Grow" if is_grow else "Shrink"
            results.append(master_and_save(os.path.join(OUT_PLAYER, f"Poly_Size_{tag}_{i+1:02d}.wav"), sig, target_lufs=-15.0, stereo=False))

    # 7. Olly Telekinesis (Grab, Seamless Hold Loop, Release)
    for i in range(2):
        rng = np.random.default_rng(2300 + i)
        dur = 0.32
        n = int(round(dur * SR))
        sw = pitch_env_tone(320.0, 760.0, dur, curve="sqrt", harmonics=(1.0, 0.25, 0.12))
        sw *= adsr(n, a=0.015, d=0.08, s=0.6, r=0.10)
        chime1 = modal_resonator(mallet_impulse(int(round(0.26 * SR)), 0.75, rng=rng), [(880.0, 0.14, 0.9), (1760.0, 0.07, 0.4)])
        chime2 = modal_resonator(mallet_impulse(int(round(0.26 * SR)), 0.75, rng=rng), [(1318.5, 0.15, 0.9), (2637.0, 0.07, 0.35)])
        whoosh = paper_friction(0.20, center_hz=2600.0, bandwidth_hz=2000.0, grit=0.2, rng=rng) * adsr(int(round(0.20 * SR)), 0.02, 0.05, 0.5, 0.08)
        sig = room_reverb(mix_layers((sw * 0.62, 0.0), (chime1 * 0.48, 0.01), (chime2 * 0.52, 0.055), (whoosh * 0.35, 0.0)), rt60=0.45, wet=0.22)
        results.append(master_and_save(os.path.join(OUT_PLAYER, f"Olly_TK_Grab_{i+1:02d}.wav"), sig, target_lufs=-15.5, stereo=False))

    # Telekinesis Hold Loop (seamless 2.4s warm crystalline warble)
    loop_dur = 2.40
    fade_s = 0.30
    total_dur = loop_dur + fade_s
    t = time_axis(total_dur)
    # Integer cycle frequencies on loop_dur=2.4s (base = 1/2.4 Hz) so phase wraps cleanly!
    # 220.0 Hz * 2.4 = 528.0 exact cycles! 330.0 * 2.4 = 792 exact! 440.0 * 2.4 = 1056! 5.0 * 2.4 = 12 LFO cycles!
    lfo = 1.0 + 0.12 * np.sin(2.0 * math.pi * 2.5 * t)
    fm_pad = (
        0.55 * np.sin(2.0 * math.pi * 220.0 * t + 0.35 * np.sin(2.0 * math.pi * 5.0 * t)) +
        0.35 * np.sin(2.0 * math.pi * 330.0 * t) * lfo +
        0.22 * np.sin(2.0 * math.pi * 440.0 * t + 0.25 * np.sin(2.0 * math.pi * 2.5 * t)) +
        0.12 * np.sin(2.0 * math.pi * 660.0 * t)
    )
    shimmer = filter_bp(pink_noise(len(t), np.random.default_rng(2310)), 1400.0, 3800.0) * 0.08 * lfo
    hold_sig = wrap_seamless_loop(fm_pad + shimmer, fade_sec=fade_s)
    results.append(master_and_save(os.path.join(OUT_PLAYER, "Olly_TK_HoldLoop.wav"), hold_sig, target_lufs=-20.0, stereo=False, is_loop=True))

    for i in range(2):
        rng = np.random.default_rng(2320 + i)
        dur = 0.22
        sw = pitch_env_tone(640.0, 260.0, dur, curve="exp", harmonics=(1.0, 0.22))
        sw *= exp_decay(int(round(dur * SR)), 0.065)
        pop = modal_resonator(mallet_impulse(int(round(0.14 * SR)), 0.65, rng=rng), [(523.25, 0.05, 0.8), (1046.5, 0.025, 0.3)])
        sig = room_reverb(mix_layers((sw * 0.65, 0.0), (pop * 0.55, 0.03)), rt60=0.35, wet=0.16)
        results.append(master_and_save(os.path.join(OUT_PLAYER, f"Olly_TK_Release_{i+1:02d}.wav"), sig, target_lufs=-16.0, stereo=False))

    # 8. Biped / Mario-Style Vocal Chirps (Poly & Olly)
    poly_happy = [(460.0, 680.0, 0.14, "i"), (420.0, 720.0, 0.17, "e"), (500.0, 760.0, 0.15, "a")]
    for idx, (f0, f1, d, v) in enumerate(poly_happy, 1):
        rng = np.random.default_rng(2400 + idx)
        c = formant_chirp(f0, f1, d, vowel=v, formant_shift=1.24, breath=0.07, rng=rng)
        c = room_reverb(c, rt60=0.25, wet=0.10)
        results.append(master_and_save(os.path.join(OUT_VOCALS, f"Poly_Chirp_Happy_{idx:02d}.wav"), c, target_lufs=-17.0, stereo=False))

    poly_effort = [(380.0, 520.0, 0.09, "a"), (410.0, 560.0, 0.10, "e"), (360.0, 495.0, 0.09, "u")]
    for idx, (f0, f1, d, v) in enumerate(poly_effort, 1):
        rng = np.random.default_rng(2410 + idx)
        c = formant_chirp(f0, f1, d, vowel=v, formant_shift=1.20, breath=0.10, rng=rng)
        c = room_reverb(c, rt60=0.22, wet=0.09)
        results.append(master_and_save(os.path.join(OUT_VOCALS, f"Poly_Chirp_Effort_{idx:02d}.wav"), c, target_lufs=-17.5, stereo=False))

    olly_happy = [(270.0, 410.0, 0.16, "o"), (290.0, 440.0, 0.18, "u"), (260.0, 390.0, 0.16, "a")]
    for idx, (f0, f1, d, v) in enumerate(olly_happy, 1):
        rng = np.random.default_rng(2420 + idx)
        c = formant_chirp(f0, f1, d, vowel=v, formant_shift=0.92, breath=0.06, rng=rng)
        c = room_reverb(c, rt60=0.25, wet=0.10)
        results.append(master_and_save(os.path.join(OUT_VOCALS, f"Olly_Chirp_Happy_{idx:02d}.wav"), c, target_lufs=-17.0, stereo=False))

    olly_effort = [(240.0, 325.0, 0.10, "u"), (255.0, 345.0, 0.11, "o"), (235.0, 315.0, 0.10, "e")]
    for idx, (f0, f1, d, v) in enumerate(olly_effort, 1):
        rng = np.random.default_rng(2430 + idx)
        c = formant_chirp(f0, f1, d, vowel=v, formant_shift=0.90, breath=0.09, rng=rng)
        c = room_reverb(c, rt60=0.22, wet=0.09)
        results.append(master_and_save(os.path.join(OUT_VOCALS, f"Olly_Chirp_Effort_{idx:02d}.wav"), c, target_lufs=-17.5, stereo=False))

    # Tutorial NPC Sparkle Pop-In (Mr. Kalkulator!)
    for i in range(2):
        rng = np.random.default_rng(2500 + i)
        pop = pitch_env_tone(280.0, 820.0, 0.12, curve="bounce", harmonics=(1.0, 0.3)) * exp_decay(int(round(0.12 * SR)), 0.045)
        notes = [783.99, 987.77, 1174.66, 1567.98]
        layers = [(pop * 0.65, 0.0)]
        for k, fn in enumerate(notes):
            bell = modal_resonator(mallet_impulse(int(round(0.24 * SR)), 0.8, rng=rng), [(fn, 0.11, 0.9), (fn * 2.0, 0.05, 0.35)])
            layers.append((bell * 0.42, 0.02 + k * 0.042))
        sig = room_reverb(mix_layers(*layers), rt60=0.45, wet=0.22)
        results.append(master_and_save(os.path.join(OUT_PLAYER, f"NPC_PopIn_Sparkle_{i+1:02d}.wav"), sig, target_lufs=-15.5, stereo=False))


def main() -> None:
    results: List[dict] = []
    gen_ui_pack(results)
    gen_footsteps(results)
    gen_player_actions(results)
    lufs_vals = [r["lufs"] for r in results]
    peak_vals = [r["peak_db"] for r in results]
    print(f"Generated {len(results)} UI + Player WAVs. LUFS range: [{min(lufs_vals):.1f}, {max(lufs_vals):.1f}], Max Peak: {max(peak_vals):.2f} dBTP")


if __name__ == "__main__":
    main()
