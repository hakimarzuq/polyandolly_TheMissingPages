"""
Phase 4 Audio Generator — Seamless Adaptive BGM Stems & Environmental Ambience
==============================================================================
Uses midiutil + FluidSynth (FluidR3_GM.sf2, MIT) to render acoustic-instrument
2-stem adaptive music tracks (Base + Action) with 2nd-pass tail-folding for
sample-accurate, click-free bar-aligned loops, plus 5 stereo ambience beds.
"""

from __future__ import annotations

import os
import sys
import wave
import math
import glob
import tempfile
import subprocess
from typing import List, Tuple, Sequence

import numpy as np
from midiutil import MIDIFile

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
    pink_noise,
    brown_noise,
    modal_resonator,
    mallet_impulse,
    paper_friction,
    pitch_env_tone,
    stereo_pan,
    room_reverb,
    wrap_seamless_loop,
    mix_layers,
    master_and_save,
)

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_BGM = os.path.join(ROOT, "Assets", "Audio", "BGM")
OUT_AMB = os.path.join(ROOT, "Assets", "Audio", "Ambience")
SF2_PATH = os.path.join(ROOT, "Tools", "Audio", "soundfonts", "FluidR3_GM.sf2")


def find_fluidsynth() -> str:
    hits = glob.glob(os.path.join(ROOT, "Tools", "Audio", "bin", "fluidsynth", "**", "fluidsynth.exe"), recursive=True)
    if not hits:
        raise FileNotFoundError("fluidsynth.exe not found under Tools/Audio/bin/fluidsynth")
    return hits[0]


def read_wav_stereo_float(path: str) -> Tuple[np.ndarray, int]:
    with wave.open(path, "rb") as wf:
        ch = wf.getnchannels()
        sr = wf.getframerate()
        raw = wf.readframes(wf.getnframes())
    data = np.frombuffer(raw, dtype="<i2").astype(np.float64) / 32768.0
    if ch == 2:
        data = data.reshape(-1, 2)
    else:
        data = np.column_stack([data, data])
    return data, sr


def render_midi_to_seamless_loop(
    midi: MIDIFile,
    bpm: float,
    loop_bars: int,
    beats_per_bar: int = 4,
    gain: float = 0.85,
) -> np.ndarray:
    """
    Renders a 2-pass MIDI (2 * loop_bars) via FluidSynth, slices the 2nd pass
    (bars loop_bars .. 2*loop_bars) so bar 1 already contains bar N's reverb tail,
    and folds any remaining decay past 2*loop_bars onto the head of the loop.
    """
    fs_exe = find_fluidsynth()
    if not os.path.isfile(SF2_PATH):
        raise FileNotFoundError(f"SoundFont missing: {SF2_PATH}")

    sec_per_beat = 60.0 / bpm
    loop_sec = loop_bars * beats_per_bar * sec_per_beat
    n_loop = int(round(loop_sec * SR))

    with tempfile.TemporaryDirectory() as tmp:
        mid_path = os.path.join(tmp, "track.mid")
        wav_path = os.path.join(tmp, "raw.wav")
        with open(mid_path, "wb") as f:
            midi.writeFile(f)

        cmd = [
            fs_exe,
            "-ni",
            "-F", wav_path,
            "-r", str(SR),
            "-g", f"{gain:.2f}",
            "-R", "1",   # FluidSynth built-in warm reverb
            "-C", "1",   # Gentle stereo chorus
            SF2_PATH,
            mid_path,
        ]
        res = subprocess.run(cmd, capture_output=True, text=True, check=True)
        if not os.path.isfile(wav_path):
            raise RuntimeError(f"FluidSynth failed to emit wav: {res.stderr}")
        audio, _ = read_wav_stereo_float(wav_path)

    # Extract 2nd pass starting at n_loop (so bar 1 inherits pass-1's tail!)
    if audio.shape[0] < n_loop * 2:
        audio = np.pad(audio, ((0, n_loop * 2 - audio.shape[0]), (0, 0)))

    second_pass = np.array(audio[n_loop:n_loop * 2], dtype=np.float64, copy=True)
    # Fold any tail beyond 2*n_loop onto start of second_pass
    extra = audio[n_loop * 2:]
    if extra.shape[0] > 0:
        copy_n = min(extra.shape[0], n_loop)
        fade = np.linspace(1.0, 0.0, copy_n)[:, None]
        second_pass[:copy_n] += extra[:copy_n] * fade

    # Final tiny crossfade safety over 25ms at seam
    seam = min(int(round(0.025 * SR)), n_loop // 8)
    w = np.linspace(0.0, 1.0, seam)[:, None]
    tail_end = np.array(second_pass[-seam:], copy=True)
    second_pass[:seam] = second_pass[:seam] * (0.5 + 0.5 * w) + tail_end * (0.5 - 0.5 * w)
    return second_pass


# ---------------------------------------------------------------------------
# Musical Helpers (2-pass helper writes every pattern at beat + pass2_offset)
# ---------------------------------------------------------------------------

def add_note_2pass(
    midi: MIDIFile,
    track: int,
    ch: int,
    pitch: int,
    beat: float,
    dur: float,
    vel: int,
    pass_beats: int,
) -> None:
    midi.addNote(track, ch, pitch, beat, dur, vel)
    midi.addNote(track, ch, pitch, beat + pass_beats, dur, vel)


def add_chord_2pass(
    midi: MIDIFile,
    track: int,
    ch: int,
    pitches: Sequence[int],
    beat: float,
    dur: float,
    vel: int,
    pass_beats: int,
    strum_beats: float = 0.0,
) -> None:
    for idx, p in enumerate(pitches):
        add_note_2pass(midi, track, ch, p, beat + idx * strum_beats, max(0.08, dur - idx * strum_beats), vel, pass_beats)


def build_two_stem_song(
    bpm: float,
    bars: int,
    chords: List[Tuple[int, List[int]]],  # per bar: (bass_midi, chord_pitches)
    melody_notes: List[Tuple[float, float, int, int]],  # (beat_in_loop, dur, pitch, vel)
    counter_notes: List[Tuple[float, float, int, int]],
    programs: dict,
    style: str,
) -> Tuple[np.ndarray, np.ndarray]:
    """
    Composes 2 synchronized MIDI stems (Base & Action) of identical bar length
    and renders both cleanly via FluidSynth.
    """
    beats_per_bar = 4
    pass_beats = bars * beats_per_bar

    def init_midi(num_tracks: int) -> MIDIFile:
        m = MIDIFile(num_tracks, deinterleave=False)
        m.addTempo(0, 0, bpm)
        return m

    # --- BASE STEM ---
    m_base = init_midi(4)
    # Channel 0: Lead/Mallet (Track 0), Channel 1: Strum/Chord (Track 1), Channel 2: Bass (Track 2), Channel 9: Soft Perc (Track 3)
    m_base.addProgramChange(0, 0, 0, programs["lead_base"])
    m_base.addProgramChange(1, 1, 0, programs["chord_base"])
    m_base.addProgramChange(2, 2, 0, programs["bass"])
    # Pan slightly for spacious storybook mix
    m_base.addControllerEvent(0, 0, 0, 10, 56)
    m_base.addControllerEvent(1, 1, 0, 10, 76)
    m_base.addControllerEvent(2, 2, 0, 10, 64)

    for b in range(bars):
        bass_p, chord_ps = chords[b % len(chords)]
        bar_start = b * 4.0
        # Bass groove
        if style == "waltz_bounce":
            add_note_2pass(m_base, 2, 2, bass_p, bar_start + 0.0, 0.85, 86, pass_beats)
            add_note_2pass(m_base, 2, 2, bass_p + 7, bar_start + 2.0, 0.75, 76, pass_beats)
            add_note_2pass(m_base, 2, 2, bass_p + 5, bar_start + 3.0, 0.45, 70, pass_beats)
        elif style == "oompah":
            add_note_2pass(m_base, 2, 2, bass_p, bar_start + 0.0, 0.45, 90, pass_beats)
            add_note_2pass(m_base, 2, 2, bass_p + 7, bar_start + 2.0, 0.45, 82, pass_beats)
            add_note_2pass(m_base, 2, 2, bass_p + 4, bar_start + 3.5, 0.35, 74, pass_beats)
        else:
            add_note_2pass(m_base, 2, 2, bass_p, bar_start + 0.0, 0.75, 92, pass_beats)
            add_note_2pass(m_base, 2, 2, bass_p, bar_start + 1.5, 0.45, 78, pass_beats)
            add_note_2pass(m_base, 2, 2, bass_p + 7, bar_start + 2.0, 0.75, 84, pass_beats)
            add_note_2pass(m_base, 2, 2, bass_p + 5, bar_start + 3.0, 0.45, 76, pass_beats)

        # Warm fingerpicked / alpine snow harp arpeggios / off-beat chord accompaniment
        if style == "alpine_snow":
            # Flowing wintry harp/celesta 8th-note snow-crystal arpeggio + gentle pizzicato pulse
            arp_seq = (chord_ps[0], chord_ps[1 % len(chord_ps)], chord_ps[2 % len(chord_ps)], chord_ps[-1])
            for step in range(8):
                ap = arp_seq[step % len(arp_seq)]
                add_note_2pass(m_base, 1, 1, ap, bar_start + step * 0.5, 0.55, 62 if step % 2 == 0 else 50, pass_beats)
        elif style in ("jungle", "factory", "oompah"):
            for off in (0.5, 1.5, 2.5, 3.5):
                add_chord_2pass(m_base, 1, 1, chord_ps, bar_start + off, 0.35, 68, pass_beats, strum_beats=0.02)
        else:
            add_chord_2pass(m_base, 1, 1, chord_ps, bar_start + 0.0, 1.8, 72, pass_beats, strum_beats=0.05)
            add_chord_2pass(m_base, 1, 1, chord_ps, bar_start + 2.0, 1.8, 66, pass_beats, strum_beats=0.05)

        # Light organic percussion (Shaker/Cabasa + Sleigh Bell/Bongo/Woodblock) on Channel 9
        for q in range(4):
            if style == "alpine_snow":
                add_note_2pass(m_base, 3, 9, 83 if q in (0, 2) else 69, bar_start + q, 0.25, 48 if q in (0, 2) else 38, pass_beats)  # Soft Jingle/Sleigh Bell & Cabasa
            else:
                add_note_2pass(m_base, 3, 9, 69 if q % 2 == 0 else 70, bar_start + q, 0.2, 54 if q % 2 == 0 else 44, pass_beats)  # Cabasa/Maracas
                if style == "jungle":
                    add_note_2pass(m_base, 3, 9, 60 if q in (0, 2) else 61, bar_start + q + 0.5, 0.25, 62, pass_beats)  # Bongos
                elif style == "factory":
                    add_note_2pass(m_base, 3, 9, 76 if q % 2 == 0 else 77, bar_start + q + 0.5, 0.2, 58, pass_beats)  # Woodblock

    for bt, dur, p, vel in melody_notes:
        add_note_2pass(m_base, 0, 0, p, bt, dur, vel, pass_beats)

    # --- ACTION STEM (adds energy, brass/strings/counterline + crisp drum groove) ---
    m_act = init_midi(4)
    m_act.addProgramChange(0, 3, 0, programs["counter_act"])
    m_act.addProgramChange(1, 4, 0, programs["pad_act"])
    m_act.addProgramChange(2, 5, 0, programs["arp_act"])
    m_act.addControllerEvent(0, 3, 0, 10, 42)
    m_act.addControllerEvent(1, 4, 0, 10, 84)
    m_act.addControllerEvent(2, 5, 0, 10, 64)

    for b in range(bars):
        _, chord_ps = chords[b % len(chords)]
        bar_start = b * 4.0
        # Sustained / punchy harmonic layer
        if style in ("heroic", "factory", "ufo"):
            add_chord_2pass(m_act, 1, 4, chord_ps, bar_start + 0.0, 3.7, 68, pass_beats)
        else:
            add_chord_2pass(m_act, 1, 4, chord_ps, bar_start + 0.0, 0.45, 76, pass_beats)
            add_chord_2pass(m_act, 1, 4, chord_ps, bar_start + 1.5, 0.45, 72, pass_beats)
            add_chord_2pass(m_act, 1, 4, chord_ps, bar_start + 2.5, 0.85, 76, pass_beats)

        # Driving 8th-note marimba/pizzicato arpeggio
        for step in range(8):
            p_arp = chord_ps[step % len(chord_ps)] + 12
            add_note_2pass(m_act, 2, 5, p_arp, bar_start + step * 0.5, 0.3, 66 if step % 2 == 0 else 54, pass_beats)

        # Energetic drum kit on Channel 9 (Kick 36, Snare 38, Closed HH 42, Conga 63/64)
        add_note_2pass(m_act, 3, 9, 36, bar_start + 0.0, 0.25, 88, pass_beats)
        add_note_2pass(m_act, 3, 9, 36, bar_start + 2.5, 0.25, 82, pass_beats)
        add_note_2pass(m_act, 3, 9, 38, bar_start + 1.0, 0.25, 76, pass_beats)
        add_note_2pass(m_act, 3, 9, 38, bar_start + 3.0, 0.25, 80, pass_beats)
        for eighth in range(8):
            add_note_2pass(m_act, 3, 9, 42, bar_start + eighth * 0.5, 0.15, 56 if eighth % 2 == 0 else 44, pass_beats)

    for bt, dur, p, vel in counter_notes:
        add_note_2pass(m_act, 0, 3, p, bt, dur, vel, pass_beats)

    base_audio = render_midi_to_seamless_loop(m_base, bpm=bpm, loop_bars=bars, gain=0.90)
    act_audio = render_midi_to_seamless_loop(m_act, bpm=bpm, loop_bars=bars, gain=0.85)
    return base_audio, act_audio


def make_melody_from_degrees(scale_root: int, scale: Sequence[int], pattern: List[Tuple[int, float, float]], bars: int) -> List[Tuple[float, float, int, int]]:
    out = []
    # Pattern loops across bars in 4-bar phrases
    phrase_bars = 4
    num_phrases = max(1, bars // phrase_bars)
    for ph in range(num_phrases):
        bar_off = ph * phrase_bars * 4.0
        for deg, beat, dur in pattern:
            oct_shift = 12 * (deg // len(scale))
            note = scale_root + scale[deg % len(scale)] + oct_shift
            # Slight melodic lift in 2nd half of song
            if ph % 2 == 1 and beat >= 12.0:
                note += 2
            vel = 96 if (beat % 2.0 == 0.0) else 84
            out.append((bar_off + beat, dur, note, vel))
    return out


def gen_all_bgm(results: List[dict]) -> None:
    MAJOR = (0, 2, 4, 5, 7, 9, 11)
    DORIAN = (0, 2, 3, 5, 7, 9, 10)
    NAT_MINOR = (0, 2, 3, 5, 7, 8, 10)

    songs = [
        {
            "name": "BGM_MainMenu",
            "bpm": 106.0,
            "bars": 16,
            "style": "waltz_bounce",
            "chords": [
                (48, [60, 64, 67, 71]),  # Cmaj7
                (43, [59, 62, 67]),      # G/B
                (45, [57, 60, 64, 67]),  # Am7
                (41, [57, 60, 65]),      # Fmaj
                (48, [60, 64, 67]),      # C
                (43, [59, 62, 67]),      # G
                (45, [57, 60, 64]),      # Am
                (43, [59, 62, 65, 67]),  # G7
            ],
            "root": 72,  # C5
            "scale": MAJOR,
            "melody": [
                (0, 0.0, 0.9), (2, 1.0, 0.8), (4, 2.0, 1.2), (3, 3.5, 0.45),
                (2, 4.0, 0.9), (1, 5.0, 0.8), (0, 6.0, 1.6),
                (2, 8.0, 0.7), (4, 9.0, 0.7), (5, 10.0, 1.0), (4, 11.25, 0.6),
                (3, 12.0, 0.9), (2, 13.0, 0.8), (1, 14.0, 1.7),
            ],
            "counter": [
                (4, 0.5, 1.2), (6, 2.5, 1.2),
                (5, 4.5, 1.2), (4, 6.5, 1.2),
                (7, 8.5, 1.2), (6, 10.5, 1.2),
                (5, 12.5, 1.2), (4, 14.5, 1.2),
            ],
            "programs": {"lead_base": 12, "chord_base": 24, "bass": 45, "counter_act": 73, "pad_act": 21, "arp_act": 9},
        },
        {
            "name": "BGM_Ch1",
            "bpm": 116.0,
            "bars": 16,
            "style": "jungle",
            "chords": [
                (41, [53, 57, 60]),      # F
                (48, [55, 60, 64]),      # C
                (46, [58, 62, 65]),      # Bb
                (48, [55, 60, 64]),      # C
                (41, [53, 57, 60]),      # F
                (45, [57, 60, 64]),      # Am
                (43, [55, 58, 62]),      # Gm
                (48, [55, 60, 64, 67]),  # C9
            ],
            "root": 65,  # F4
            "scale": MAJOR,
            "melody": [
                (0, 0.0, 0.45), (2, 0.5, 0.45), (4, 1.0, 0.8), (5, 2.0, 0.45), (4, 2.5, 0.45), (2, 3.0, 0.8),
                (3, 4.0, 0.45), (4, 4.5, 0.45), (5, 5.0, 0.8), (4, 6.0, 0.9), (2, 7.0, 0.8),
                (0, 8.0, 0.45), (1, 8.5, 0.45), (2, 9.0, 0.8), (4, 10.0, 0.9), (6, 11.0, 0.8),
                (7, 12.0, 1.0), (5, 13.5, 0.45), (4, 14.0, 0.9), (2, 15.0, 0.8),
            ],
            "counter": [
                (4, 0.0, 1.5), (7, 2.0, 1.5),
                (6, 4.0, 1.5), (4, 6.0, 1.5),
                (5, 8.0, 1.5), (7, 10.0, 1.5),
                (4, 12.0, 1.5), (2, 14.0, 1.5),
            ],
            "programs": {"lead_base": 12, "chord_base": 108, "bass": 32, "counter_act": 75, "pad_act": 60, "arp_act": 45},
        },
        {
            "name": "BGM_Ch2",
            "bpm": 108.0,
            "bars": 16,
            "style": "alpine_snow",
            "chords": [
                (41, [57, 60, 64, 67]),  # Fmaj9
                (43, [59, 62, 67]),      # G6
                (45, [57, 60, 64, 67]),  # Am7
                (40, [55, 59, 62, 64]),  # Em7
                (41, [57, 60, 65]),      # Fmaj
                (48, [60, 64, 67]),      # C
                (45, [57, 60, 64, 67]),  # Am7
                (43, [55, 60, 62, 67]),  # Gsus4
            ],
            "root": 72,  # C5 — Crystalline Alpine Hills / Snowy Mountain melody
            "scale": MAJOR,
            "melody": [
                # Phrase A (Bars 1-4): Sweeping winter mountain theme on Flute (73)
                (4, 0.0, 0.9), (7, 1.0, 0.9), (6, 2.0, 0.45), (5, 2.5, 0.45), (4, 3.0, 0.9),
                (2, 4.0, 0.9), (4, 5.0, 0.9), (5, 6.0, 0.8), (4, 7.0, 0.9),
                (2, 8.0, 0.9), (0, 9.0, 0.9), (2, 10.0, 0.45), (4, 10.5, 0.45), (5, 11.0, 0.9),
                (4, 12.0, 1.4), (2, 13.5, 0.45), (1, 14.0, 1.7),
            ],
            "counter": [
                # Crystalline Glockenspiel / Strings counter-melody for Snowy Action
                (7, 0.5, 0.7), (9, 2.5, 0.7),
                (6, 4.5, 0.7), (7, 6.5, 0.7),
                (9, 8.5, 0.7), (7, 10.5, 0.7),
                (6, 12.5, 0.7), (5, 14.5, 1.2),
            ],
            # Flute (73) lead, Orchestral Harp (46) snow arps, Cello/Pizz (42/45) bass, Glockenspiel (9), String Ens (48), Celesta (8)
            "programs": {"lead_base": 73, "chord_base": 46, "bass": 45, "counter_act": 9, "pad_act": 48, "arp_act": 8},
        },
        {
            "name": "BGM_Ch3",
            "bpm": 124.0,
            "bars": 16,
            "style": "factory",
            "chords": [
                (38, [50, 53, 57, 60]),  # Dm7
                (43, [55, 59, 62]),      # G
                (38, [50, 53, 57]),      # Dm
                (45, [57, 60, 64]),      # Am
                (46, [58, 62, 65]),      # Bb
                (48, [60, 64, 67]),      # C
                (43, [55, 59, 62]),      # G
                (45, [57, 61, 64]),      # A7
            ],
            "root": 62,  # D4
            "scale": DORIAN,
            "melody": [
                (0, 0.0, 0.4), (2, 0.5, 0.4), (3, 1.0, 0.4), (4, 1.5, 0.4), (6, 2.0, 0.7), (4, 3.0, 0.7),
                (5, 4.0, 0.4), (4, 4.5, 0.4), (3, 5.0, 0.7), (2, 6.0, 0.8), (0, 7.0, 0.7),
                (0, 8.0, 0.4), (4, 8.5, 0.4), (6, 9.0, 0.7), (7, 10.0, 0.8), (6, 11.0, 0.7),
                (5, 12.0, 0.4), (4, 12.5, 0.4), (3, 13.0, 0.7), (2, 14.0, 0.8), (1, 15.0, 0.7),
            ],
            "counter": [
                (7, 0.0, 0.6), (6, 2.0, 0.6), (5, 4.0, 0.6), (4, 6.0, 0.6),
                (7, 8.0, 0.6), (9, 10.0, 0.6), (8, 12.0, 0.6), (7, 14.0, 0.6),
            ],
            "programs": {"lead_base": 12, "chord_base": 7, "bass": 33, "counter_act": 61, "pad_act": 70, "arp_act": 13},
        },
        {
            "name": "BGM_Ch4",
            "bpm": 118.0,
            "bars": 16,
            "style": "ufo",
            "chords": [
                (45, [57, 60, 64, 67]),  # Am7
                (43, [55, 59, 62, 67]),  # G6
                (41, [53, 57, 60, 64]),  # Fmaj7
                (40, [52, 56, 59, 64]),  # E7
                (45, [57, 60, 64]),      # Am
                (50, [62, 66, 69]),      # D
                (41, [53, 57, 60]),      # F
                (40, [52, 55, 59]),      # Em
            ],
            "root": 69,  # A4
            "scale": DORIAN,
            "melody": [
                (0, 0.0, 0.8), (2, 1.0, 0.7), (4, 2.0, 0.8), (6, 3.0, 0.8),
                (5, 4.0, 0.8), (4, 5.0, 0.7), (2, 6.0, 1.4),
                (3, 8.0, 0.7), (4, 9.0, 0.7), (5, 10.0, 0.8), (7, 11.0, 0.8),
                (6, 12.0, 0.8), (4, 13.0, 0.7), (2, 14.0, 1.5),
            ],
            "counter": [
                (7, 0.5, 1.2), (9, 2.5, 1.2), (8, 4.5, 1.2), (7, 6.5, 1.2),
                (10, 8.5, 1.2), (9, 10.5, 1.2), (8, 12.5, 1.2), (7, 14.5, 1.2),
            ],
            "programs": {"lead_base": 8, "chord_base": 4, "bass": 38, "counter_act": 80, "pad_act": 88, "arp_act": 45},
        },
        {
            "name": "BGM_Ch5",
            "bpm": 132.0,
            "bars": 16,
            "style": "heroic",
            "chords": [
                (40, [52, 55, 59]),      # Em
                (48, [60, 64, 67]),      # C
                (43, [55, 59, 62]),      # G
                (50, [62, 66, 69]),      # D
                (40, [52, 55, 59]),      # Em
                (48, [60, 64, 67]),      # C
                (45, [57, 60, 64]),      # Am
                (47, [59, 63, 66]),      # B
            ],
            "root": 64,  # E4
            "scale": NAT_MINOR,
            "melody": [
                (0, 0.0, 0.45), (4, 0.5, 0.45), (7, 1.0, 0.8), (6, 2.0, 0.45), (4, 2.5, 0.45), (5, 3.0, 0.8),
                (4, 4.0, 0.8), (2, 5.0, 0.8), (3, 6.0, 0.8), (4, 7.0, 0.8),
                (0, 8.0, 0.45), (2, 8.5, 0.45), (4, 9.0, 0.8), (7, 10.0, 0.9), (9, 11.0, 0.8),
                (8, 12.0, 0.8), (7, 13.0, 0.8), (6, 14.0, 1.5),
            ],
            "counter": [
                (7, 0.0, 1.8), (9, 2.0, 1.8), (11, 4.0, 1.8), (10, 6.0, 1.8),
                (7, 8.0, 1.8), (11, 10.0, 1.8), (12, 12.0, 1.8), (11, 14.0, 1.8),
            ],
            "programs": {"lead_base": 12, "chord_base": 45, "bass": 47, "counter_act": 61, "pad_act": 48, "arp_act": 9},
        },
    ]

    for s in songs:
        mel = make_melody_from_degrees(s["root"], s["scale"], s["melody"], s["bars"])
        cnt = make_melody_from_degrees(s["root"], s["scale"], s["counter"], s["bars"])
        base_audio, act_audio = build_two_stem_song(
            bpm=s["bpm"],
            bars=s["bars"],
            chords=s["chords"],
            melody_notes=mel,
            counter_notes=cnt,
            programs=s["programs"],
            style=s["style"],
        )
        results.append(master_and_save(
            os.path.join(OUT_BGM, f"{s['name']}_Base.wav"),
            base_audio, target_lufs=-29.0, true_peak_db=-1.5, stereo=True, is_loop=True
        ))
        results.append(master_and_save(
            os.path.join(OUT_BGM, f"{s['name']}_Action.wav"),
            act_audio, target_lufs=-29.0, true_peak_db=-1.5, stereo=True, is_loop=True
        ))


def gen_all_ambience(results: List[dict]) -> None:
    dur = 10.0
    fade = 0.6
    total = dur + fade
    t = time_axis(total)

    # 1. Ch1 Jungle — soft breeze + brook + distant cheerful bird chirps
    rng1 = np.random.default_rng(9001)
    breeze = filter_bp(pink_noise(len(t), rng1), 240.0, 1400.0) * (0.65 + 0.35 * np.sin(2 * math.pi * 0.2 * t))
    brook = filter_bp(pink_noise(len(t), rng1), 900.0, 3600.0) * 0.35
    layers1 = [(stereo_pan(breeze * 0.7 + brook * 0.4, 0.0), 0.0)]
    for k in range(7):
        pos_s = 0.7 + k * 1.3
        pan = -0.65 if k % 2 == 0 else 0.65
        chirp = pitch_env_tone(2100.0 + k * 120, 2950.0 + k * 90, 0.09, curve="bounce") * exp_decay(int(round(0.09 * SR)), 0.03)
        layers1.append((stereo_pan(chirp * 0.25, pan), pos_s))
    amb1 = wrap_seamless_loop(room_reverb(mix_layers(*layers1), 0.5, 0.22), fade_sec=fade)[:int(round(dur * SR))]
    results.append(master_and_save(os.path.join(OUT_AMB, "AMB_Ch1_Jungle.wav"), amb1, target_lufs=-35.0, stereo=True, is_loop=True))

    # 2. Ch2 Snowy Hills & Alpine Valley — crisp winter ridge wind + subtle icy pine shimmer (zero summer crickets!)
    rng2 = np.random.default_rng(9002)
    wind_low = filter_bp(brown_noise(len(t), rng2), 85.0, 420.0) * (0.62 + 0.38 * np.sin(2 * math.pi * 0.14 * t))
    wind_air = filter_bp(pink_noise(len(t), rng2), 450.0, 2100.0) * (0.45 + 0.55 * np.sin(2 * math.pi * 0.22 * t + 1.1))
    layers2 = [(stereo_pan(wind_low * 0.80 + wind_air * 0.42, 0.0), 0.0)]
    for k in range(5):
        pos_s = 1.1 + k * 1.9
        pan = -0.55 if k % 2 == 0 else 0.55
        ice_chime = modal_resonator(mallet_impulse(int(round(0.24 * SR)), 0.5, rng=rng2), [(1046.5 + k * 196.0, 0.10, 0.5)])
        layers2.append((stereo_pan(ice_chime * 0.10, pan), pos_s))
    amb2 = wrap_seamless_loop(room_reverb(mix_layers(*layers2), 0.55, 0.22), fade_sec=fade)[:int(round(dur * SR))]
    results.append(master_and_save(os.path.join(OUT_AMB, "AMB_Ch2_Farmland.wav"), amb2, target_lufs=-34.5, stereo=True, is_loop=True))

    # 3. Ch3 Factory — gentle distant machinery + subtle air valve puffs
    rng3 = np.random.default_rng(9003)
    mach = (0.45 * np.sin(2 * math.pi * 65.0 * t) + 0.25 * np.sin(2 * math.pi * 130.0 * t) +
            0.5 * filter_bp(pink_noise(len(t), rng3), 180.0, 820.0))
    amb3 = wrap_seamless_loop(stereo_pan(mach, 0.0), fade_sec=fade)[:int(round(dur * SR))]
    results.append(master_and_save(os.path.join(OUT_AMB, "AMB_Ch3_Factory.wav"), amb3, target_lufs=-35.0, stereo=True, is_loop=True))

    # 4. Ch4 UFO Mothership — warm cosmic room tone + gentle sci-fi chimes
    rng4 = np.random.default_rng(9004)
    pad = (0.5 * np.sin(2 * math.pi * 110.0 * t) + 0.3 * np.sin(2 * math.pi * 165.0 * t) +
           0.2 * np.sin(2 * math.pi * 220.0 * t + 0.3 * np.sin(2 * math.pi * 0.5 * t)) +
           0.25 * filter_bp(pink_noise(len(t), rng4), 260.0, 950.0))
    layers4 = [(stereo_pan(pad, 0.0), 0.0)]
    for k in range(5):
        bl = modal_resonator(mallet_impulse(int(round(0.2 * SR)), 0.6, rng=rng4), [(880.0 + k * 220, 0.08, 0.6)])
        layers4.append((stereo_pan(bl * 0.14, -0.5 if k % 2 == 0 else 0.5), 1.2 + k * 1.8))
    amb4 = wrap_seamless_loop(room_reverb(mix_layers(*layers4), 0.6, 0.25), fade_sec=fade)[:int(round(dur * SR))]
    results.append(master_and_save(os.path.join(OUT_AMB, "AMB_Ch4_UfoMothership.wav"), amb4, target_lufs=-35.0, stereo=True, is_loop=True))

    # 5. Ch5 Windmill & Space Hilltop — brisk open-air breeze + faint wooden creak shimmer
    rng5 = np.random.default_rng(9005)
    breeze5 = filter_bp(pink_noise(len(t), rng5), 220.0, 1750.0) * (0.65 + 0.35 * np.sin(2 * math.pi * 0.3 * t))
    air_tone = 0.15 * np.sin(2 * math.pi * 164.81 * t) * (0.5 + 0.5 * np.sin(2 * math.pi * 0.25 * t))
    amb5 = wrap_seamless_loop(stereo_pan(breeze5 * 0.8 + air_tone, 0.0), fade_sec=fade)[:int(round(dur * SR))]
    results.append(master_and_save(os.path.join(OUT_AMB, "AMB_Ch5_WindmillSpace.wav"), amb5, target_lufs=-35.0, stereo=True, is_loop=True))


def main() -> None:
    results: List[dict] = []
    gen_all_bgm(results)
    gen_all_ambience(results)
    lufs_vals = [r["lufs"] for r in results]
    peak_vals = [r["peak_db"] for r in results]
    print(f"Generated {len(results)} BGM & Ambience WAVs. LUFS range: [{min(lufs_vals):.1f}, {max(lufs_vals):.1f}], Max Peak: {max(peak_vals):.2f} dBTP")


if __name__ == "__main__":
    main()
