"""Procedural Chapter 2 Alpine Snow Audio Generator (pure numpy + wave, zero external deps).

Generates 44.1kHz stereo/mono 16-bit WAVs replacing legacy farmland audio for the Chapter 2 Overhaul:
  BGM (108 BPM, 16 bars = 35.556s sample-locked seamless loops):
    - Assets/Audio/BGM/BGM_Ch2_AlpineSnow_Base.wav
    - Assets/Audio/BGM/BGM_Ch2_AlpineSnow_Action.wav
  Ambience (seamless loops):
    - Assets/Audio/Ambience/AMB_Ch2_SnowValley.wav        (16.0s high-altitude breeze & pine whisper)
    - Assets/Audio/Ambience/AMB_Ch2_BlizzardGustSwell.wav (12.0s wind-gust loop coupled to Ch2LivingSnowController)
    - Assets/Audio/Ambience/AMB_Ch2_HearthCrackle.wav     (8.0s  cozy expedition hearth fire)
    - Assets/Audio/Ambience/AMB_Ch2_GlacialStream.wav     (10.0s icy glacial brook & shimmer)
    - Assets/Audio/Ambience/AMB_Ch2_IceCaveDrone.wav      (12.0s Goa Es sub-glacial cavern hum & drips)
  SFX (Assets/Audio/SFX/Chapter2/):
    - SFX_Ch2_IceSkate_Glide.wav
    - SFX_Ch2_Snowball_Roll.wav
    - SFX_Ch2_Snowball_Shatter.wav
    - SFX_Ch2_Snow_Footstep_01..03.wav
"""
import math
import os
import wave
import numpy as np

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_BGM = os.path.join(ROOT, "Assets", "Audio", "BGM")
OUT_AMB = os.path.join(ROOT, "Assets", "Audio", "Ambience")
OUT_SFX = os.path.join(ROOT, "Assets", "Audio", "SFX", "Chapter2")

for d in (OUT_BGM, OUT_AMB, OUT_SFX):
    os.makedirs(d, exist_ok=True)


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


def seamless_crossfade(stereo: np.ndarray, fade_s: float = 0.5) -> np.ndarray:
    seam = min(stereo.shape[0] // 4, int(round(fade_s * SR)))
    w = 0.5 * (1.0 - np.cos(np.pi * np.arange(seam) / seam))[:, None]
    out = np.array(stereo, dtype=np.float64, copy=True)
    out[:seam] = out[:seam] * w + out[-seam:] * (1.0 - w)
    return out


def save_wav(out_dir: str, name: str, audio: np.ndarray, target_rms_db: float, peak_ceil_db: float = -2.5) -> None:
    arr = np.asarray(audio, dtype=np.float64)
    if arr.ndim == 1:
        arr = np.column_stack([arr, arr])
    rms = math.sqrt(float(np.mean(arr ** 2)) + 1e-12)
    gain = 10.0 ** ((target_rms_db - 20.0 * math.log10(rms)) / 20.0)
    out = arr * gain
    ceil = 10.0 ** (peak_ceil_db / 20.0)
    pk = float(np.max(np.abs(out)) + 1e-12)
    if pk > ceil:
        out = out * (ceil / pk)
    pcm = np.int16(np.round(np.clip(out, -ceil, ceil) * 32767.0))
    path = os.path.join(out_dir, name)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    f_rms = 20.0 * math.log10(math.sqrt(float(np.mean(out ** 2)) + 1e-12))
    f_pk = 20.0 * math.log10(float(np.max(np.abs(out)) + 1e-12))
    print(f"[CH2 AUDIO] {name:34s} | dur={out.shape[0]/SR:5.2f}s | rms={f_rms:5.1f} dBFS | peak={f_pk:5.2f} dBFS")


def add_stereo_wrap(buf: np.ndarray, sig: np.ndarray, start_s: float, pan: float = 0.0, gain: float = 1.0) -> None:
    n_total = buf.shape[0]
    n_sig = sig.shape[0]
    start = int(round(start_s * SR)) % n_total
    ang = (max(-1.0, min(1.0, pan)) + 1.0) * (math.pi * 0.25)
    gl, gr = math.cos(ang) * gain, math.sin(ang) * gain
    end = start + n_sig
    if end <= n_total:
        buf[start:end, 0] += sig * gl
        buf[start:end, 1] += sig * gr
    else:
        first = n_total - start
        buf[start:n_total, 0] += sig[:first] * gl
        buf[start:n_total, 1] += sig[:first] * gr
        rem = n_sig - first
        buf[:rem, 0] += sig[first:first + min(rem, n_total)] * gl
        buf[:rem, 1] += sig[first:first + min(rem, n_total)] * gr


def celesta_note(freq: float, dur_s: float) -> np.ndarray:
    n = max(16, int(round(dur_s * SR)))
    t = np.arange(n, dtype=np.float64) / SR
    attack = np.minimum(1.0, t / 0.005)
    sig = (
        np.sin(2.0 * math.pi * freq * t) * np.exp(-t / 0.42)
        + 0.34 * np.sin(2.0 * math.pi * freq * 2.0 * t) * np.exp(-t / 0.20)
        + 0.14 * np.sin(2.0 * math.pi * freq * 4.0 * t) * np.exp(-t / 0.07)
    ) * attack
    return sig


def warm_pad_chord(freqs, dur_s: float) -> np.ndarray:
    n = max(16, int(round(dur_s * SR)))
    t = np.arange(n, dtype=np.float64) / SR
    env = np.minimum(1.0, t / 0.22) * np.minimum(1.0, (dur_s - t).clip(0.0) / 0.28)
    sig = np.zeros(n, dtype=np.float64)
    for f in freqs:
        sig += np.sin(2.0 * math.pi * f * t) + 0.25 * np.sin(2.0 * math.pi * f * 2.0 * t)
    return (sig / max(1, len(freqs))) * env


def sleigh_shaker(rng: np.random.Generator, accent: float = 1.0) -> np.ndarray:
    n = int(round(0.075 * SR))
    t = np.arange(n, dtype=np.float64) / SR
    nz = rng.normal(0.0, 1.0, n)
    hi = onepole_lp(nz, 11000.0) - onepole_lp(nz, 5600.0)
    bells = (
        np.sin(2.0 * math.pi * 6450.0 * t)
        + 0.7 * np.sin(2.0 * math.pi * 7820.0 * t)
    ) * np.exp(-t / 0.028) * 0.22
    return (hi * np.exp(-t / 0.018) * 0.7 + bells) * accent


def soft_kick(dur_s: float = 0.14) -> np.ndarray:
    n = int(round(dur_s * SR))
    t = np.arange(n, dtype=np.float64) / SR
    f = 48.0 + 72.0 * np.exp(-t / 0.022)
    return np.sin(2.0 * math.pi * np.cumsum(f) / SR) * np.exp(-t / 0.055)


def gen_bgm_alpine():
    bpm = 108.0
    beat_s = 60.0 / bpm
    bar_s = beat_s * 4.0
    bars = 16
    total_n = int(round(bars * bar_s * SR))
    base = np.zeros((total_n, 2), dtype=np.float64)
    action = np.zeros((total_n, 2), dtype=np.float64)
    rng = np.random.default_rng(2026)

    # D major alpine progression (16 bars: 2x 8-bar phrase)
    prog = [
        (50, [62, 66, 69, 73]),  # Dmaj7
        (55, [67, 71, 74, 78]),  # Gmaj7
        (47, [62, 66, 71, 74]),  # Bm7
        (45, [64, 69, 73, 76]),  # A6
        (52, [64, 67, 71, 74]),  # Em7
        (45, [64, 69, 74, 76]),  # A7sus4
        (50, [62, 66, 69, 74]),  # D
        (45, [61, 64, 69, 76]),  # A/C#
    ]

    melody_a = [74, 78, 81, 78, 79, 78, 76, 74]  # D5 F#5 A5 F#5 G5 F#5 E5 D5
    melody_b = [81, 78, 74, 76, 78, 74, 71, 73]

    for b in range(bars):
        bass_m, chord = prog[b % len(prog)]
        t0 = b * bar_s

        # Soft snow pad & deep alpine bass in both stems
        pad = warm_pad_chord([midi_to_hz(m) for m in chord], bar_s + 0.25)
        add_stereo_wrap(base, pad, t0, pan=-0.12, gain=0.22)
        add_stereo_wrap(action, pad, t0, pan=-0.12, gain=0.24)

        tb = np.arange(int(round(beat_s * 1.9 * SR)), dtype=np.float64) / SR
        bass_sig = (
            np.sin(2.0 * math.pi * midi_to_hz(bass_m - 12) * tb)
            + 0.32 * np.sin(2.0 * math.pi * midi_to_hz(bass_m) * tb)
        ) * np.exp(-tb / 0.38) * np.minimum(1.0, tb / 0.01)
        add_stereo_wrap(base, bass_sig, t0, pan=0.0, gain=0.32)
        add_stereo_wrap(action, bass_sig, t0, pan=0.0, gain=0.38)
        add_stereo_wrap(base, bass_sig * 0.72, t0 + 2.0 * beat_s, pan=0.0, gain=0.24)
        add_stereo_wrap(action, bass_sig, t0 + 2.0 * beat_s, pan=0.0, gain=0.36)

        # Gentle 8th-note celesta snowflake arpeggio
        for step in range(8):
            st_t = t0 + step * (beat_s * 0.5)
            note_m = chord[step % len(chord)] + (12 if step in (3, 7) else 0)
            cel = celesta_note(midi_to_hz(note_m), 0.75)
            pan = -0.35 + (step % 4) * 0.23
            add_stereo_wrap(base, cel, st_t, pan=pan, gain=0.20 if step % 2 == 0 else 0.13)
            add_stereo_wrap(action, cel, st_t, pan=pan, gain=0.22)

            # Action stem extra sleigh pulse & upbeat chime
            if step % 2 == 1:
                sh = sleigh_shaker(rng, accent=0.95 if step in (3, 7) else 0.6)
                add_stereo_wrap(action, sh, st_t, pan=0.30, gain=0.14)
            if step in (0, 4):
                add_stereo_wrap(action, soft_kick(), st_t, pan=0.0, gain=0.34)
            if b >= 4 and step in (0, 2, 4, 6):
                mel_idx = (b + step // 2) % len(melody_a)
                m_note = melody_a[mel_idx] if b < 12 else melody_b[mel_idx]
                lead = celesta_note(midi_to_hz(m_note), 0.85)
                add_stereo_wrap(action, lead, st_t, pan=-0.18, gain=0.24)
                if b % 2 == 0 and step in (0, 4):
                    add_stereo_wrap(base, lead, st_t, pan=-0.10, gain=0.14)

    save_wav(OUT_BGM, "BGM_Ch2_AlpineSnow_Base.wav", base, target_rms_db=-16.0)
    save_wav(OUT_BGM, "BGM_Ch2_AlpineSnow_Action.wav", action, target_rms_db=-14.0)


def gen_ambience():
    rng = np.random.default_rng(2027)

    # 1. AMB_Ch2_SnowValley (16s clean high-altitude breeze + delicate chime shimmer)
    dur = 16.0
    n = int(round(dur * SR))
    t = np.arange(n, dtype=np.float64) / SR
    nl, nr = rng.normal(0.0, 1.0, n), rng.normal(0.0, 1.0, n)
    breeze_l = onepole_lp(nl, 560.0) - onepole_lp(nl, 150.0)
    breeze_r = onepole_lp(nr, 540.0) - onepole_lp(nr, 145.0)
    air_l = onepole_lp(nl, 2900.0) - onepole_lp(nl, 1200.0)
    air_r = onepole_lp(nr, 2700.0) - onepole_lp(nr, 1150.0)
    mod_l = 0.65 + 0.35 * np.sin(2.0 * math.pi * (2.0 / dur) * t)
    mod_r = 0.65 + 0.35 * np.sin(2.0 * math.pi * (2.0 / dur) * t + 1.1)
    st = np.column_stack([breeze_l * 1.1 * mod_l + air_l * 0.25 * mod_l,
                          breeze_r * 1.1 * mod_r + air_r * 0.25 * mod_r])
    for i in range(10):
        pos_s = rng.uniform(0.4, dur - 1.5)
        chime = celesta_note(rng.choice([1174.7, 1318.5, 1480.0, 1760.0]), 1.2) * 0.04
        add_stereo_wrap(st, chime, pos_s, pan=rng.uniform(-0.7, 0.7), gain=1.0)
    save_wav(OUT_AMB, "AMB_Ch2_SnowValley.wav", seamless_crossfade(st, 0.6), target_rms_db=-23.0)

    # 2. AMB_Ch2_BlizzardGustSwell (12s spatial gust layer driven by Ch2LivingSnowController)
    dur_g = 12.0
    ng = int(round(dur_g * SR))
    tg = np.arange(ng, dtype=np.float64) / SR
    nl, nr = rng.normal(0.0, 1.0, ng), rng.normal(0.0, 1.0, ng)
    howl_l = onepole_lp(nl, 840.0) - onepole_lp(nl, 280.0)
    howl_r = onepole_lp(nr, 800.0) - onepole_lp(nr, 260.0)
    snow_l = onepole_lp(nl, 4800.0) - onepole_lp(nl, 2100.0)
    snow_r = onepole_lp(nr, 4600.0) - onepole_lp(nr, 2000.0)
    lf_l = 0.60 + 0.40 * np.sin(2.0 * math.pi * (1.0 / dur_g) * tg)
    lf_r = 0.60 + 0.40 * np.sin(2.0 * math.pi * (1.0 / dur_g) * tg + 1.3)
    whistle = np.sin(2.0 * math.pi * (360.0 + 42.0 * np.sin(2.0 * math.pi * (2.0 / dur_g) * tg)) * tg) * 0.03
    stg = np.column_stack([howl_l * 1.15 * lf_l + snow_l * 0.36 * lf_l + whistle,
                           howl_r * 1.15 * lf_r + snow_r * 0.36 * lf_r + whistle * 0.85])
    save_wav(OUT_AMB, "AMB_Ch2_BlizzardGustSwell.wav", seamless_crossfade(stg, 0.6), target_rms_db=-20.0)

    # 3. AMB_Ch2_HearthCrackle (8s cozy expedition campfire)
    dur_h = 8.0
    nh = int(round(dur_h * SR))
    nl, nr = rng.normal(0.0, 1.0, nh), rng.normal(0.0, 1.0, nh)
    rum_l = onepole_lp(nl, 390.0) - onepole_lp(nl, 75.0)
    rum_r = onepole_lp(nr, 390.0) - onepole_lp(nr, 75.0)
    sth = np.column_stack([rum_l * 0.55, rum_r * 0.55])
    for _ in range(95):
        pos = int(rng.uniform(0.04, dur_h - 0.08) * SR)
        cn = int(0.022 * SR)
        ct = np.arange(cn, dtype=np.float64) / SR
        pop = (onepole_lp(rng.normal(0, 1, cn), 5500.0) - onepole_lp(rng.normal(0, 1, cn), 1600.0)) * np.exp(-ct / 0.004)
        ch = 0 if rng.random() < 0.5 else 1
        sth[pos:pos + cn, ch] += pop * rng.uniform(0.45, 1.35)
    save_wav(OUT_AMB, "AMB_Ch2_HearthCrackle.wav", seamless_crossfade(sth, 0.4), target_rms_db=-22.0)

    # 4. AMB_Ch2_GlacialStream (10s icy river flow + frost clinks)
    dur_w = 10.0
    nw = int(round(dur_w * SR))
    tw = np.arange(nw, dtype=np.float64) / SR
    nl, nr = rng.normal(0.0, 1.0, nw), rng.normal(0.0, 1.0, nw)
    flow_l = onepole_lp(nl, 1750.0) - onepole_lp(nl, 380.0)
    flow_r = onepole_lp(nr, 1700.0) - onepole_lp(nr, 360.0)
    swirl_l = 0.62 + 0.28 * np.sin(2.0 * math.pi * (3.0 / dur_w) * tw)
    swirl_r = 0.62 + 0.28 * np.sin(2.0 * math.pi * (3.0 / dur_w) * tw + 1.4)
    stw = np.column_stack([flow_l * swirl_l, flow_r * swirl_r])
    for _ in range(36):
        pos_s = rng.uniform(0.05, dur_w - 0.15)
        bn = int(0.04 * SR)
        bt = np.arange(bn, dtype=np.float64) / SR
        f0 = rng.uniform(620.0, 1650.0)
        bub = np.sin(2.0 * math.pi * np.cumsum(f0 * (1.0 + 0.65 * bt / 0.04)) / SR) * np.exp(-bt / 0.01) * 0.10
        add_stereo_wrap(stw, bub, pos_s, pan=rng.uniform(-0.8, 0.8), gain=1.0)
    save_wav(OUT_AMB, "AMB_Ch2_GlacialStream.wav", seamless_crossfade(stw, 0.5), target_rms_db=-21.0)

    # 5. AMB_Ch2_IceCaveDrone (12s sub-glacial cavern hum & water drops for Goa Es)
    dur_c = 12.0
    nc = int(round(dur_c * SR))
    tc = np.arange(nc, dtype=np.float64) / SR
    nl, nr = rng.normal(0.0, 1.0, nc), rng.normal(0.0, 1.0, nc)
    cav_l = onepole_lp(nl, 340.0) - onepole_lp(nl, 90.0)
    cav_r = onepole_lp(nr, 330.0) - onepole_lp(nr, 88.0)
    harm = (
        0.10 * np.sin(2.0 * math.pi * 73.42 * tc)
        + 0.06 * np.sin(2.0 * math.pi * 110.0 * tc)
        + 0.04 * np.sin(2.0 * math.pi * 164.8 * tc)
    ) * (0.75 + 0.25 * np.sin(2.0 * math.pi * (2.0 / dur_c) * tc))
    stc = np.column_stack([cav_l * 0.9 + harm, cav_r * 0.9 + harm])
    for _ in range(14):
        pos_s = rng.uniform(0.2, dur_c - 0.5)
        dn = int(0.18 * SR)
        dt = np.arange(dn, dtype=np.float64) / SR
        f0 = rng.uniform(880.0, 1480.0)
        drip = np.sin(2.0 * math.pi * f0 * dt) * np.exp(-dt / 0.032) * 0.14
        add_stereo_wrap(stc, drip, pos_s, pan=rng.uniform(-0.7, 0.7), gain=1.0)
    save_wav(OUT_AMB, "AMB_Ch2_IceCaveDrone.wav", seamless_crossfade(stc, 0.6), target_rms_db=-22.0)


def gen_sfx():
    rng = np.random.default_rng(2028)

    # 1. IceSkate_Glide (0.42s clean airy frost-carve brush, zero harsh synth ring)
    dur_s = 0.42
    n = int(round(dur_s * SR))
    t = np.arange(n, dtype=np.float64) / SR
    nz = rng.normal(0.0, 1.0, n)
    nz2 = rng.normal(0.0, 1.0, n)
    # Soft blade edge low contact + crisp natural powdery ice sweep (800..3600 Hz, gentle rolloff)
    heel_thump = (onepole_lp(nz2, 260.0) - onepole_lp(nz2, 55.0)) * np.exp(-t / 0.055)
    frost_shave = onepole_lp(nz, 3400.0) - onepole_lp(nz, 780.0)
    air_swish = onepole_lp(nz2, 1600.0) - onepole_lp(nz2, 420.0)
    env = np.minimum(1.0, t / 0.032) * np.exp(-t / 0.14)
    skate_mix = heel_thump * 0.65 + (frost_shave * 0.55 + air_swish * 0.75) * env
    save_wav(OUT_SFX, "SFX_Ch2_IceSkate_Glide.wav", skate_mix, target_rms_db=-17.5)

    # 2. Snowball_Roll (2.4s seamless looping heavy packed-snow boulder roll)
    dur_r = 2.4
    nr = int(round(dur_r * SR))
    tr = np.arange(nr, dtype=np.float64) / SR
    nzr = rng.normal(0.0, 1.0, nr)
    nzr2 = rng.normal(0.0, 1.0, nr)
    # Deep muffled earth/snowpack weight (35..145 Hz) + slow natural rotation wobble
    deep_rumble = onepole_lp(nzr, 145.0) - onepole_lp(nzr, 28.0)
    rotation_cadence = (
        0.72
        + 0.16 * np.sin(2.0 * math.pi * (1.25 * 1.0) * tr + 0.4)
        + 0.12 * np.sin(2.0 * math.pi * (2.50 * 1.0) * tr + 1.9)
    )
    # Dense muffled packed-snow grain & crust crunch (avoid harsh metallic white hiss)
    snow_body = onepole_lp(nzr2, 950.0) - onepole_lp(nzr2, 220.0)
    crust_high = onepole_lp(nzr, 2400.0) - onepole_lp(nzr, 950.0)
    # Granular snow compaction bursts synced gently to boulder rotation
    grain_mod = 0.55 + 0.45 * np.maximum(0.0, onepole_lp(rng.normal(0.0, 1.0, nr), 9.0))
    grain_mod = np.clip(grain_mod, 0.25, 1.15)
    roll = (
        deep_rumble * 2.10 * rotation_cadence
        + snow_body * 0.72 * grain_mod
        + crust_high * 0.24 * grain_mod
    )
    roll = seamless_crossfade(np.column_stack([roll, roll]), fade_s=0.42)[:, 0]
    save_wav(OUT_SFX, "SFX_Ch2_Snowball_Roll.wav", roll, target_rms_db=-14.5)

    # 3. Snowball_Shatter (0.68s heavy packed thump + wide powder ice burst)
    dur_sh = 0.68
    ns = int(round(dur_sh * SR))
    ts = np.arange(ns, dtype=np.float64) / SR
    nzs = rng.normal(0.0, 1.0, ns)
    thump = np.sin(2.0 * math.pi * (42.0 + 95.0 * np.exp(-ts / 0.035)) * ts) * np.exp(-ts / 0.08)
    spray = (onepole_lp(nzs, 5800.0) - onepole_lp(nzs, 720.0)) * np.exp(-ts / 0.14)
    crunch_hi = (onepole_lp(nzs, 9500.0) - onepole_lp(nzs, 3200.0)) * np.exp(-ts / 0.09)
    shatter = thump * 0.95 + spray * 0.65 + crunch_hi * 0.40
    save_wav(OUT_SFX, "SFX_Ch2_Snowball_Shatter.wav", shatter, target_rms_db=-12.0)

    # 4. Snow_Footstep_01..03 (0.20s compressed snow crunch)
    for idx in range(1, 4):
        nf = int(round(0.20 * SR))
        tf = np.arange(nf, dtype=np.float64) / SR
        nzf = rng.normal(0.0, 1.0, nf)
        th = onepole_lp(nzf, 340.0) * np.exp(-tf / 0.038)
        cr = (onepole_lp(nzf, 5200.0 + idx * 350.0) - onepole_lp(nzf, 1400.0)) * np.exp(-tf / 0.045)
        grain = 0.7 + 0.3 * np.sin(2.0 * math.pi * (32.0 + idx * 5.0) * tf)
        save_wav(OUT_SFX, f"SFX_Ch2_Snow_Footstep_0{idx}.wav", (th * 0.9 + cr * 0.7) * grain, target_rms_db=-15.0)


if __name__ == "__main__":
    gen_bgm_alpine()
    gen_ambience()
    gen_sfx()
