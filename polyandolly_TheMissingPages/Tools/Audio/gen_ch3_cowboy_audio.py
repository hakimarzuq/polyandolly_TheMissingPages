"""Procedural Cowboy / Spaghetti-Western 2-Stem BGM + Desert Canyon Ambience Generator (pure numpy).

Produces 3 stereo 44.1kHz 16-bit WAV seamless bar-aligned loops (zero external FluidSynth/scipy deps):
  1. Assets/Audio/BGM/BGM_Ch3_Cowboy_Base.wav   (108 BPM, 16 bars = 35.56s)
  2. Assets/Audio/BGM/BGM_Ch3_Cowboy_Action.wav (108 BPM, 16 bars = 35.56s, sample-locked!)
  3. Assets/Audio/Ambience/AMB_Ch3_DesertCanyon.wav (16.0s seamless loop)
"""

import math
import os
import wave
import numpy as np

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_BGM = os.path.join(ROOT, "Assets", "Audio", "BGM")
OUT_AMB = os.path.join(ROOT, "Assets", "Audio", "Ambience")


def midi_to_hz(m: float) -> float:
    return 440.0 * (2.0 ** ((m - 69.0) / 12.0))


def onepole_lp(x: np.ndarray, cutoff_hz: float) -> np.ndarray:
    alpha = math.exp(-2.0 * math.pi * max(20.0, min(cutoff_hz, SR * 0.45)) / SR)
    y = np.empty_like(x)
    acc = 0.0
    b = 1.0 - alpha
    for i in range(x.shape[0]):
        acc = b * x[i] + alpha * acc
        y[i] = acc
    return y


def add_stereo(buf: np.ndarray, sig: np.ndarray, start_s: float, pan: float = 0.0, gain: float = 1.0) -> None:
    """Wrap-aware stereo additive placement so reverb tails/decay fold seamlessly around loop seam."""
    n_total = buf.shape[0]
    n_sig = sig.shape[0]
    start = int(round(start_s * SR)) % n_total
    ang = (max(-1.0, min(1.0, pan)) + 1.0) * (math.pi * 0.25)
    gl = math.cos(ang) * gain
    gr = math.sin(ang) * gain

    end = start + n_sig
    if end <= n_total:
        buf[start:end, 0] += sig * gl
        buf[start:end, 1] += sig * gr
    else:
        first = n_total - start
        buf[start:n_total, 0] += sig[:first] * gl
        buf[start:n_total, 1] += sig[:first] * gr
        rem = n_sig - first
        if rem <= n_total:
            buf[:rem, 0] += sig[first:] * gl
            buf[:rem, 1] += sig[first:] * gr
        else:
            idx = first
            while idx < n_sig:
                chunk = min(n_total, n_sig - idx)
                buf[:chunk, 0] += sig[idx:idx + chunk] * gl
                buf[:chunk, 1] += sig[idx:idx + chunk] * gr
                idx += chunk


def ks_pluck(freq: float, dur_s: float, rng: np.random.Generator, decay: float = 0.996, bright: float = 0.55) -> np.ndarray:
    """Karplus-Strong twangy acoustic/western guitar string."""
    n = max(16, int(round(dur_s * SR)))
    period = max(4, int(round(SR / max(40.0, freq))))
    # Initial plectrum excitation shaped with brightness control
    noise = rng.uniform(-1.0, 1.0, period)
    buf = noise * bright + np.sin(np.linspace(0, 2 * math.pi, period)) * (1.0 - bright) * 0.5
    out = np.zeros(n, dtype=np.float64)
    idx = 0
    prev = 0.0
    for i in range(n):
        val = buf[idx]
        out[i] = val
        avg = 0.5 * (val + prev) * decay
        prev = val
        buf[idx] = avg
        idx += 1
        if idx >= period:
            idx = 0
    # Slight body resonance fade out
    fo = min(n // 5, int(0.03 * SR))
    if fo > 2:
        out[-fo:] *= np.linspace(1.0, 0.0, fo)
    return out


def western_bass(freq: float, dur_s: float) -> np.ndarray:
    n = max(16, int(round(dur_s * SR)))
    t = np.arange(n, dtype=np.float64) / SR
    # Plucked upright bass with warm 2nd harmonic and fast woody transient
    env = np.exp(-t / max(0.08, dur_s * 0.52))
    att = min(n // 4, int(0.006 * SR))
    if att > 1:
        env[:att] *= np.linspace(0.0, 1.0, att)
    sig = (
        0.72 * np.sin(2.0 * math.pi * freq * t)
        + 0.24 * np.sin(4.0 * math.pi * freq * t) * np.exp(-t / 0.14)
        + 0.08 * np.sin(6.0 * math.pi * freq * t) * np.exp(-t / 0.07)
    )
    return sig * env


def lonely_whistle(freq_from: float, freq_to: float, dur_s: float, rng: np.random.Generator) -> np.ndarray:
    """Breathy Morricone-style desert whistle with gentle slide & vibrato."""
    n = max(16, int(round(dur_s * SR)))
    t = np.arange(n, dtype=np.float64) / SR
    glide = np.exp(-t / 0.09)
    vib = 1.0 + 0.009 * np.sin(2.0 * math.pi * 5.6 * t) * np.clip((t - 0.12) / 0.25, 0.0, 1.0)
    f = (freq_to + (freq_from - freq_to) * glide) * vib
    phase = 2.0 * math.pi * np.cumsum(f) / SR
    tone = np.sin(phase) + 0.12 * np.sin(2.0 * phase)
    breath = onepole_lp(rng.normal(0.0, 1.0, n), 1800.0) * 0.08
    # Soft swell envelope
    a = min(n // 3, int(0.065 * SR))
    r = min(n // 2, int(0.11 * SR))
    env = np.ones(n, dtype=np.float64)
    if a > 1:
        env[:a] = 0.5 * (1.0 - np.cos(np.pi * np.arange(a) / a))
    if r > 1:
        env[-r:] = 0.5 * (1.0 + np.cos(np.pi * np.arange(r) / r))
    return (tone + breath) * env


def brass_trumpet(freq: float, dur_s: float, rng: np.random.Generator) -> np.ndarray:
    """Warm Spaghetti-Western muted brass lead."""
    n = max(16, int(round(dur_s * SR)))
    t = np.arange(n, dtype=np.float64) / SR
    vib = 1.0 + 0.007 * np.sin(2.0 * math.pi * 5.2 * t) * np.clip((t - 0.08) / 0.20, 0.0, 1.0)
    f = freq * vib * (1.0 - 0.015 * np.exp(-t / 0.04))
    phase = 2.0 * math.pi * np.cumsum(f) / SR
    # Saw-like muted brass harmonic stack
    sig = (
        0.55 * np.sin(phase)
        + 0.42 * np.sin(2.0 * phase)
        + 0.28 * np.sin(3.0 * phase)
        + 0.18 * np.sin(4.0 * phase)
        + 0.10 * np.sin(5.0 * phase)
    )
    sig = np.tanh(sig * 1.15) * 0.85
    sig = onepole_lp(sig, 2200.0)
    a = min(n // 4, int(0.035 * SR))
    r = min(n // 2, int(0.09 * SR))
    env = np.ones(n, dtype=np.float64)
    if a > 1:
        env[:a] = np.linspace(0.0, 1.0, a)
    if r > 1:
        env[-r:] = np.linspace(1.0, 0.0, r)
    return sig * env


def shaker_hit(dur_s: float, rng: np.random.Generator, brightness: float = 0.7) -> np.ndarray:
    n = max(16, int(round(dur_s * SR)))
    t = np.arange(n, dtype=np.float64) / SR
    raw = rng.normal(0.0, 1.0, n)
    # Pseudo-HP by subtracting LP
    hp = raw - onepole_lp(raw, 2600.0 * (1.2 - brightness * 0.4))
    env = np.exp(-t / max(0.018, dur_s * 0.35))
    env[:min(n // 4, int(0.004 * SR))] *= np.linspace(0.0, 1.0, min(n // 4, int(0.004 * SR)))
    return hp * env * 0.65


def horse_clip_clop(high: bool, rng: np.random.Generator) -> np.ndarray:
    """Woodblock / rimshot cowboy horse-trot percussion."""
    dur = 0.085
    n = int(round(dur * SR))
    t = np.arange(n, dtype=np.float64) / SR
    f = 920.0 if high else 680.0
    body = (np.sin(2 * math.pi * f * t) + 0.45 * np.sin(2 * math.pi * f * 1.9 * t)) * np.exp(-t / 0.017)
    click = rng.normal(0.0, 1.0, n) * np.exp(-t / 0.004) * 0.35
    return (body + click) * 0.8


def kick_hit() -> np.ndarray:
    dur = 0.22
    n = int(round(dur * SR))
    t = np.arange(n, dtype=np.float64) / SR
    f = 54.0 + 98.0 * np.exp(-t / 0.032)
    phase = 2.0 * math.pi * np.cumsum(f) / SR
    return np.sin(phase) * np.exp(-t / 0.095)


def brush_snare(rng: np.random.Generator) -> np.ndarray:
    dur = 0.14
    n = int(round(dur * SR))
    t = np.arange(n, dtype=np.float64) / SR
    n_sig = rng.normal(0.0, 1.0, n)
    n_sig = n_sig - onepole_lp(n_sig, 900.0)
    tone = np.sin(2 * math.pi * 195.0 * t) * np.exp(-t / 0.025) * 0.25
    return (n_sig * np.exp(-t / 0.038) * 0.55 + tone)


def simple_canyon_delay(buf: np.ndarray, delay_s: float = 0.278, feedback: float = 0.26, wet: float = 0.22) -> np.ndarray:
    """Ping-pong canyon slapback echo that wraps seamlessly around the loop boundary!"""
    n = buf.shape[0]
    d = int(round(delay_s * SR)) % n
    out = np.array(buf, dtype=np.float64, copy=True)
    # 2 clean taps (L->R, R->L) wrapped modulo n
    tap1 = np.roll(buf, d, axis=0)
    tap2 = np.roll(buf, (2 * d) % n, axis=0)
    out[:, 0] += (tap1[:, 1] * wet + tap2[:, 0] * wet * feedback)
    out[:, 1] += (tap1[:, 0] * wet + tap2[:, 1] * wet * feedback)
    return out


def normalize_and_write(path: str, stereo: np.ndarray, target_rms_db: float = -17.0, peak_ceil_db: float = -1.5) -> dict:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    rms = math.sqrt(float(np.mean(stereo ** 2)) + 1e-12)
    cur_rms_db = 20.0 * math.log10(rms)
    gain = 10.0 ** ((target_rms_db - cur_rms_db) / 20.0)
    out = stereo * gain
    peak = float(np.max(np.abs(out)) + 1e-12)
    ceil = 10.0 ** (peak_ceil_db / 20.0)
    if peak > ceil:
        out = out * (ceil / peak)
    # Gentle soft safety limit
    out = np.clip(out, -ceil, ceil)
    pcm = np.int16(np.round(out * 32767.0))
    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    final_rms = 20.0 * math.log10(math.sqrt(float(np.mean(out ** 2)) + 1e-12))
    final_pk = 20.0 * math.log10(float(np.max(np.abs(out)) + 1e-12))
    print(f"[AUDIO] Saved {os.path.basename(path)} | dur={stereo.shape[0]/SR:.2f}s | rms={final_rms:.1f} dBFS | peak={final_pk:.2f} dBFS")
    return {"path": path, "dur": stereo.shape[0] / SR, "rms": final_rms, "peak": final_pk}


def build_cowboy_bgm():
    bpm = 108.0
    beat_s = 60.0 / bpm
    bars = 16
    loop_s = bars * 4 * beat_s
    n_samples = int(round(loop_s * SR))

    base = np.zeros((n_samples, 2), dtype=np.float64)
    action = np.zeros((n_samples, 2), dtype=np.float64)
    rng = np.random.default_rng(1889)

    # Classic Spaghetti-Western minor chord progression (D minor, Morricone feel!)
    # 8-bar progression repeated x2 with melodic lift on bars 9..16
    prog = [
        (38, [50, 53, 57, 62]),  # Dm
        (41, [53, 57, 60, 65]),  # F
        (43, [55, 58, 62, 67]),  # Gm
        (38, [50, 53, 57, 62]),  # Dm
        (46, [58, 62, 65, 70]),  # Bb
        (48, [60, 64, 67, 72]),  # C
        (45, [57, 61, 64, 69]),  # A7
        (38, [50, 53, 57, 62]),  # Dm
    ]

    for b in range(bars):
        bt0 = b * 4.0
        bass_m, chord_ms = prog[b % len(prog)]

        # --- BASE: Galloping Upright Bass + Twang Guitar Strum + Horse-Trot Perc ---
        for (off, pitch, d, g) in [
            (0.0, bass_m, 0.42, 0.46),
            (1.5, bass_m + 7, 0.28, 0.34),
            (2.0, bass_m + 7, 0.40, 0.42),
            (3.0, bass_m + (5 if b % 2 == 0 else 10), 0.36, 0.34),
        ]:
            add_stereo(base, western_bass(midi_to_hz(pitch), d * beat_s), (bt0 + off) * beat_s, pan=0.0, gain=g)

        # Twang guitar strum on off-beats (classic boom-chick cowboy pulse!)
        for off, vel in [(0.5, 0.22), (1.0, 0.28), (2.5, 0.22), (3.0, 0.28)]:
            for idx, cm in enumerate(chord_ms):
                pluck = ks_pluck(midi_to_hz(cm), 0.48 * beat_s, rng, decay=0.992, bright=0.62)
                add_stereo(base, pluck, (bt0 + off + idx * 0.018) * beat_s, pan=0.30, gain=vel * 0.42)

        # Clip-clop woodblock trot & desert shaker
        for (off, hi, g) in [(0.0, False, 0.14), (0.66, True, 0.10), (1.0, False, 0.13), (2.0, False, 0.14), (2.66, True, 0.10), (3.0, False, 0.13)]:
            add_stereo(base, horse_clip_clop(hi, rng), (bt0 + off) * beat_s, pan=-0.22, gain=g)
        for q in range(8):
            sh = shaker_hit(0.09, rng, brightness=0.8 if q % 2 == 0 else 0.55)
            add_stereo(base, sh, (bt0 + q * 0.5) * beat_s, pan=0.18 if q % 2 == 0 else -0.18, gain=0.10 if q % 2 == 0 else 0.06)

        # --- ACTION: Frontier Driving Train-Beat + Twang Arp + Banjo Picking ---
        add_stereo(action, kick_hit(), (bt0 + 0.0) * beat_s, pan=0.0, gain=0.52)
        add_stereo(action, kick_hit(), (bt0 + 2.0) * beat_s, pan=0.0, gain=0.48)
        add_stereo(action, kick_hit(), (bt0 + 2.75) * beat_s, pan=0.0, gain=0.34)
        for off, g in [(1.0, 0.34), (1.5, 0.16), (3.0, 0.36), (3.5, 0.18)]:
            add_stereo(action, brush_snare(rng), (bt0 + off) * beat_s, pan=0.05, gain=g)

        # Fast Western banjo / surf-guitar picking arpeggio (16th feel on 8ths)
        arp_idx = [0, 2, 1, 3, 2, 1, 3, 2]
        for s_i, ci in enumerate(arp_idx):
            p = chord_ms[ci] + 12
            tw = ks_pluck(midi_to_hz(p), 0.34 * beat_s, rng, decay=0.990, bright=0.78)
            add_stereo(action, tw, (bt0 + s_i * 0.5) * beat_s, pan=-0.42 if s_i % 2 == 0 else 0.42, gain=0.20 if s_i % 2 == 0 else 0.15)

    # --- BASE LEAD: Iconic Lonely Desert Whistle Melody (Morricone intervals!) ---
    whistle_phrase = [
        # (beat, dur, midi_from, midi_to)
        (0.0, 1.4, 67, 69), (1.5, 0.8, 69, 69), (2.5, 1.4, 72, 74),    # Bar 1 (Dm: G->A, A, C->D)
        (4.0, 1.8, 72, 69), (6.0, 1.6, 65, 65),                         # Bar 2 (F)
        (8.0, 1.1, 67, 67), (9.2, 0.7, 69, 70), (10.0, 1.8, 69, 67),    # Bar 3 (Gm)
        (12.0, 2.8, 62, 62),                                            # Bar 4 (Dm long desert hold)
        (16.0, 1.4, 70, 70), (17.5, 0.9, 69, 67), (18.5, 1.3, 65, 62),  # Bar 5 (Bb)
        (20.0, 1.5, 64, 67), (22.0, 1.6, 72, 72),                       # Bar 6 (C)
        (24.0, 1.6, 73, 73), (26.0, 1.5, 69, 64),                       # Bar 7 (A7 — raised C# tension!)
        (28.0, 3.0, 62, 62),                                            # Bar 8 (Dm resolve)
    ]
    for rep in (0, 1):
        bar_off = rep * 32.0
        shift = 0 if rep == 0 else 0  # octave double harmony on Action brass!
        for bt, dur, mf, mt in whistle_phrase:
            w = lonely_whistle(midi_to_hz(mf + shift), midi_to_hz(mt + shift), dur * beat_s, rng)
            add_stereo(base, w, (bar_off + bt) * beat_s, pan=-0.10, gain=0.25 if rep == 0 else 0.28)

    # --- ACTION LEAD: Spaghetti-Western Muted Brass Counter-Fanfare ---
    brass_phrase = [
        (0.0, 1.2, 62), (1.5, 0.5, 65), (2.0, 1.5, 69),
        (4.0, 1.6, 72), (6.0, 1.5, 69),
        (8.0, 1.2, 70), (9.5, 0.5, 69), (10.0, 1.6, 67),
        (12.0, 2.2, 69),
        (16.0, 1.4, 74), (17.5, 0.8, 72), (18.5, 1.3, 70),
        (20.0, 1.6, 72), (22.0, 1.5, 67),
        (24.0, 1.8, 69), (26.0, 1.4, 73),
        (28.0, 2.6, 74),
    ]
    for rep in (0, 1):
        bar_off = rep * 32.0
        for bt, dur, m in brass_phrase:
            br = brass_trumpet(midi_to_hz(m), dur * beat_s, rng)
            add_stereo(action, br, (bar_off + bt) * beat_s, pan=0.14, gain=0.22 if rep == 0 else 0.26)

    # Add wide canyon slapback echo!
    base = simple_canyon_delay(base, delay_s=beat_s * 0.75, feedback=0.28, wet=0.22)
    action = simple_canyon_delay(action, delay_s=beat_s * 0.50, feedback=0.24, wet=0.18)

    normalize_and_write(os.path.join(OUT_BGM, "BGM_Ch3_Cowboy_Base.wav"), base, target_rms_db=-18.0, peak_ceil_db=-1.5)
    normalize_and_write(os.path.join(OUT_BGM, "BGM_Ch3_Cowboy_Action.wav"), action, target_rms_db=-17.0, peak_ceil_db=-1.5)


def build_desert_canyon_ambience():
    dur = 16.0
    n = int(round(dur * SR))
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(1891)

    # Stereo hollow canyon wind (layered LP + pseudo-BP wind gusts!)
    raw_l = rng.normal(0.0, 1.0, n)
    raw_r = rng.normal(0.0, 1.0, n)
    low_l = onepole_lp(raw_l, 260.0)
    low_r = onepole_lp(raw_r, 240.0)
    mid_l = onepole_lp(raw_l, 880.0) - low_l
    mid_r = onepole_lp(raw_r, 820.0) - low_r

    # Cyclic LFO so loop wraps with ZERO click (exact integer cycles in 16s!)
    gust_l = 0.52 + 0.34 * np.sin(2 * math.pi * (1.0 / dur) * t) + 0.14 * np.sin(2 * math.pi * (3.0 / dur) * t + 0.8)
    gust_r = 0.52 + 0.34 * np.sin(2 * math.pi * (1.0 / dur) * t + 1.1) + 0.14 * np.sin(2 * math.pi * (2.0 / dur) * t + 0.4)

    # High wispy dry sand hiss across cliff rims
    sand_l = (onepole_lp(raw_l, 4200.0) - onepole_lp(raw_l, 1900.0)) * (0.25 + 0.25 * np.maximum(0.0, np.sin(2 * math.pi * (2.0 / dur) * t)))
    sand_r = (onepole_lp(raw_r, 4000.0) - onepole_lp(raw_r, 1800.0)) * (0.25 + 0.25 * np.maximum(0.0, np.sin(2 * math.pi * (2.0 / dur) * t + 1.4)))

    amb = np.column_stack([
        low_l * 1.45 * gust_l + mid_l * 0.55 * gust_l + sand_l * 0.24,
        low_r * 1.45 * gust_r + mid_r * 0.55 * gust_r + sand_r * 0.24,
    ])

    # Subtle distant canyon hawk cry (at 4.2s & 11.4s)
    for pos_s, pan in [(4.2, -0.58), (11.4, 0.62)]:
        hn = int(round(0.75 * SR))
        ht = np.arange(hn, dtype=np.float64) / SR
        hf = 2480.0 - 760.0 * (ht / 0.75) ** 0.7 + 45.0 * np.sin(2 * math.pi * 16.0 * ht)
        hp = 2.0 * math.pi * np.cumsum(hf) / SR
        cry = (np.sin(hp) + 0.22 * np.sin(2 * hp)) * np.sin(math.pi * ht / 0.75) ** 1.4
        add_stereo(amb, cry, pos_s, pan=pan, gain=0.055)

    # Seam crossfade guarantee (0.5s cos blend with rolled tail)
    seam = int(0.5 * SR)
    w = 0.5 * (1.0 - np.cos(np.pi * np.arange(seam) / seam))[:, None]
    amb[:seam] = amb[:seam] * w + amb[-seam:] * (1.0 - w)

    normalize_and_write(os.path.join(OUT_AMB, "AMB_Ch3_DesertCanyon.wav"), amb, target_rms_db=-23.5, peak_ceil_db=-3.0)


if __name__ == "__main__":
    build_cowboy_bgm()
    build_desert_canyon_ambience()
