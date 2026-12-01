"""
Poly & Olly: The Missing Pages — Hybrid Acoustic + Pedalboard Juice SFX Generator
===================================================================================
Combines FluidSynth (GeneralUser-GS.sf2 acoustic marimba, glockenspiel, woodblock,
timpani, orchestral percussion) with physical-modeled papercraft foley (dsp_core.py)
and Spotify Pedalboard mastering into Assets/Audio/SFX/VFX/.

Generates 20 new anti-repetition WAV takes across 6 VFX & Game Feel events:
  - SFX_Player_Skid_Paper_01..04.wav       (Mario/Tearaway sprint skid paper friction)
  - SFX_Player_AirWhoosh_Bounce_01..03.wav (Bouncy Pad upward wind whoosh + sparkle)
  - SFX_VFX_Confetti_Popper_01..04.wav     (Tearaway party popper snap + flutter + chime)
  - SFX_VFX_Slam_SubImpact_01..03.wav      (DK Bananza sub punch + cardboard crack + timpani)
  - SFX_VFX_Tk_TargetLock_01..03.wav       (It Takes Two crisp crystal target highlight)
  - SFX_VFX_Combo_Chime_01..03.wav         (Mario bright marimba-glockenspiel socket/coin pop)
"""

from __future__ import annotations

import glob
import os
import sys
import tempfile
import subprocess
import wave
from typing import List, Tuple

import numpy as np
from midiutil import MIDIFile
from pedalboard import Pedalboard, HighpassFilter, PeakFilter, Compressor, Reverb, Limiter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dsp_core import (
    SR,
    exp_decay,
    smooth_fade,
    filter_lp,
    filter_bp,
    mallet_impulse,
    modal_resonator,
    paper_friction,
    sub_punch,
    pink_noise,
    stereo_widen,
    mix_layers,
    master_and_save,
)

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_VFX = os.path.join(ROOT, "Assets", "Audio", "SFX", "VFX")
SF2_GU = os.path.join(ROOT, "Tools", "Audio", "soundfonts", "GeneralUser-GS.sf2")
SF2_FR = os.path.join(ROOT, "Tools", "Audio", "soundfonts", "FluidR3_GM.sf2")


def find_fluidsynth() -> str:
    hits = glob.glob(os.path.join(ROOT, "Tools", "Audio", "bin", "fluidsynth", "**", "fluidsynth.exe"), recursive=True)
    if not hits:
        raise FileNotFoundError("fluidsynth.exe missing")
    return hits[0]


def pick_soundfont() -> str:
    return SF2_GU if os.path.isfile(SF2_GU) else SF2_FR


def render_midi_notes(program: int, notes: List[Tuple[int, float, float, int]], dur_sec: float, channel: int = 0) -> np.ndarray:
    fs = find_fluidsynth()
    sf2 = pick_soundfont()
    midi = MIDIFile(1)
    midi.addTempo(0, 0, 120)
    if channel != 9:
        midi.addProgramChange(0, channel, 0, program)
    for pitch, start_beat, dur_beat, vel in notes:
        midi.addNote(0, channel, pitch, start_beat, dur_beat, vel)

    with tempfile.TemporaryDirectory() as td:
        mid_p = os.path.join(td, "in.mid")
        wav_p = os.path.join(td, "out.wav")
        with open(mid_p, "wb") as f:
            midi.writeFile(f)
        res = subprocess.run([fs, "-ni", "-F", wav_p, "-r", str(SR), "-g", "1.1", sf2, mid_p], capture_output=True)
        if res.returncode != 0 or not os.path.isfile(wav_p):
            raise RuntimeError(f"FluidSynth failed: {res.stderr.decode('utf-8', 'ignore')}")
        with wave.open(wav_p, "rb") as wf:
            ch = wf.getnchannels()
            raw = wf.readframes(wf.getnframes())
    data = np.frombuffer(raw, dtype="<i2").astype(np.float64) / 32768.0
    if ch == 2:
        data = data.reshape(-1, 2)
    else:
        data = np.column_stack([data, data])
    target_n = int(round(dur_sec * SR))
    if len(data) < target_n:
        data = np.pad(data, ((0, target_n - len(data)), (0, 0)))
    return data[:target_n]


def pedal_polish(sig: np.ndarray, brightness_hz: float = 3400.0, room: float = 0.18) -> np.ndarray:
    arr = sig.astype(np.float32)
    if arr.ndim == 1:
        arr = np.column_stack([arr, arr])
    board = Pedalboard([
        HighpassFilter(cutoff_frequency_hz=35.0),
        PeakFilter(cutoff_frequency_hz=brightness_hz, gain_db=2.2, q=0.9),
        Compressor(threshold_db=-16.0, ratio=2.6, attack_ms=3.0, release_ms=65.0),
        Reverb(room_size=room, damping=0.55, wet_level=0.10, dry_level=0.90),
        Limiter(threshold_db=-1.2, release_ms=50.0),
    ])
    return board(arr.T, SR).T.astype(np.float64)


def gen_all(results: List[dict]) -> None:
    os.makedirs(OUT_VFX, exist_ok=True)

    # 1. Player Skid Paper (4 takes) — crisp cardstock slide friction + short pitch dip
    for i in range(4):
        rng = np.random.default_rng(9100 + i)
        dur = 0.22
        n = int(round(dur * SR))
        f_var = 1.0 + (i - 1.5) * 0.04
        fric = paper_friction(dur, center_hz=2350.0 * f_var, bandwidth_hz=2000.0, grit=0.72, crackle_rate=180.0, rng=rng)
        env = exp_decay(n, 0.085, attack_ms=4.0)
        fric *= env
        slide_tone = sub_punch(dur, f_start=340.0 * f_var, f_end=145.0, drive=1.1) * 0.28
        sig = mix_layers((fric * 0.85, 0.0), (slide_tone, 0.0))
        sig = pedal_polish(stereo_widen(sig, width=0.25, haas_ms=3.0), brightness_hz=2900.0, room=0.14)
        sig = smooth_fade(sig, 2.0, 18.0)
        results.append(master_and_save(os.path.join(OUT_VFX, f"SFX_Player_Skid_Paper_{i+1:02d}.wav"), sig, target_lufs=-20.0, stereo=True))

    # 2. Player Air Whoosh Bounce (3 takes) — breezy ascending swoosh + soft chime lift
    for i in range(3):
        rng = np.random.default_rng(9200 + i)
        dur = 0.42
        n = int(round(dur * SR))
        noise = pink_noise(n, rng)
        t = np.linspace(0.0, dur, n, endpoint=False)
        env = np.sin(np.pi * np.clip(t / dur, 0.0, 1.0)) ** 0.85
        # Sweeping dual bandpass wind
        low_w = filter_bp(noise, 550.0 + i * 40.0, 480.0) * env
        high_w = filter_bp(noise, 1850.0 + i * 90.0, 1200.0) * (env ** 1.3)
        glock = render_midi_notes(9, [(79 + i, 0.02, 0.4, 92), (84 + i, 0.10, 0.5, 105)], dur) * 0.42
        wind = stereo_widen(mix_layers((low_w * 0.65, -0.15), (high_w * 0.55, 0.15)), width=0.35, haas_ms=4.0)
        sig = mix_layers((wind, 0.0), (glock, 0.0))
        sig = pedal_polish(sig, brightness_hz=3600.0, room=0.24)
        sig = smooth_fade(sig, 4.0, 24.0)
        results.append(master_and_save(os.path.join(OUT_VFX, f"SFX_Player_AirWhoosh_Bounce_{i+1:02d}.wav"), sig, target_lufs=-19.0, stereo=True))

    # 3. Tearaway Confetti Popper (4 takes) — crisp cork pop + paper burst + bright marimba sparkle
    for i in range(4):
        rng = np.random.default_rng(9300 + i)
        dur = 0.55
        n = int(round(dur * SR))
        pop = sub_punch(0.10, f_start=310.0 + i * 18.0, f_end=88.0, drive=1.8)
        pop_pad = np.pad(pop, (0, max(0, n - len(pop))))[:n]
        burst = paper_friction(0.30, center_hz=3300.0, bandwidth_hz=2600.0, grit=0.8, crackle_rate=240.0, rng=rng)
        burst *= exp_decay(len(burst), 0.075, attack_ms=1.5)
        burst_pad = np.pad(burst, (0, max(0, n - len(burst))))[:n]
        notes = [(72 + (i % 2) * 2, 0.03, 0.35, 108), (76 + (i % 2) * 2, 0.09, 0.35, 108), (79 + (i % 2) * 2, 0.15, 0.45, 114)]
        chimes = render_midi_notes(12, notes, dur) * 0.55
        base = stereo_widen(mix_layers((pop_pad * 0.90, 0.0), (burst_pad * 0.72, 0.0)), width=0.4, haas_ms=5.0)
        sig = mix_layers((base, 0.0), (chimes, 0.0))
        sig = pedal_polish(sig, brightness_hz=4200.0, room=0.22)
        sig = smooth_fade(sig, 1.5, 25.0)
        results.append(master_and_save(os.path.join(OUT_VFX, f"SFX_VFX_Confetti_Popper_{i+1:02d}.wav"), sig, target_lufs=-18.0, stereo=True))

    # 4. DK Bananza Slam Sub-Impact Layer (3 takes) — deep timpani/sub thump + cardboard crunch
    for i in range(3):
        rng = np.random.default_rng(9400 + i)
        dur = 0.46
        n = int(round(dur * SR))
        sub = sub_punch(0.28, f_start=145.0 - i * 6.0, f_end=42.0, drive=2.2)
        sub_pad = np.pad(sub, (0, max(0, n - len(sub))))[:n]
        crunch = paper_friction(0.18, center_hz=1550.0, bandwidth_hz=1400.0, grit=0.9, crackle_rate=220.0, rng=rng)
        crunch *= exp_decay(len(crunch), 0.042, attack_ms=1.0)
        crunch_pad = np.pad(crunch, (0, max(0, n - len(crunch))))[:n]
        timpani = render_midi_notes(47, [(43 + i, 0.0, 0.55, 120)], dur) * 0.55
        base = stereo_widen(mix_layers((sub_pad * 0.95, 0.0), (crunch_pad * 0.65, 0.0)), width=0.25, haas_ms=3.0)
        sig = mix_layers((base, 0.0), (timpani, 0.0))
        sig = pedal_polish(sig, brightness_hz=1800.0, room=0.20)
        sig = smooth_fade(sig, 1.5, 22.0)
        results.append(master_and_save(os.path.join(OUT_VFX, f"SFX_VFX_Slam_SubImpact_{i+1:02d}.wav"), sig, target_lufs=-17.0, stereo=True))

    # 5. Telekinesis Target Lock Tick (3 takes) — subtle airy celesta/wood micro-ping
    for i in range(3):
        rng = np.random.default_rng(9500 + i)
        dur = 0.16
        n = int(round(dur * SR))
        exc = mallet_impulse(n, hardness=0.72, rng=rng)
        f_var = 1.0 + (i - 1) * 0.03
        ping = modal_resonator(exc, [(1318.5 * f_var, 0.045, 0.8), (2637.0 * f_var, 0.025, 0.35)])
        celesta = render_midi_notes(8, [(88 + i, 0.0, 0.22, 84)], dur) * 0.45
        sig = mix_layers((stereo_widen(ping * 0.75, width=0.28, haas_ms=2.5), 0.0), (celesta, 0.0))
        sig = pedal_polish(sig, brightness_hz=3800.0, room=0.16)
        sig = smooth_fade(sig, 1.5, 16.0)
        results.append(master_and_save(os.path.join(OUT_VFX, f"SFX_VFX_Tk_TargetLock_{i+1:02d}.wav"), sig, target_lufs=-22.5, stereo=True))

    # 6. Mario/Biped Combo Chime (3 takes) — bright marimba + glockenspiel dyad for snaps & popups
    for i in range(3):
        dur = 0.36
        notes = [(76 + i, 0.0, 0.35, 108), (83 + i, 0.06, 0.45, 112)]
        marimba = render_midi_notes(12, notes, dur) * 0.65
        glock = render_midi_notes(9, notes, dur) * 0.48
        sig = pedal_polish(marimba + glock, brightness_hz=4000.0, room=0.20)
        sig = smooth_fade(sig, 1.5, 22.0)
        results.append(master_and_save(os.path.join(OUT_VFX, f"SFX_VFX_Combo_Chime_{i+1:02d}.wav"), sig, target_lufs=-18.5, stereo=True))


if __name__ == "__main__":
    res = []
    gen_all(res)
    print(f"Generated {len(res)} hybrid VFX SFX files into {OUT_VFX}")
