"""Generate 4 bespoke Chapter 3 Ruined Recall Bridge SFX clips (pure numpy + wave).

Outputs (44.1 kHz, 16-bit PCM mono — ideal for crisp 3D spatialization on SFX_World):
  - SFX_Ch3_Bridge_Assemble.wav     (~2.70s) : reverse-recall sandstone wind-in + mystical chime rise
  - SFX_Ch3_Bridge_ChunkLock.wav    (~0.38s) : heavy stone slab lock-in thud-clack + sand grit
  - SFX_Ch3_Bridge_WarningCrack.wav (~0.95s) : brittle stone fracture cracks + trembling rumble
  - SFX_Ch3_Bridge_Disassemble.wav  (~2.20s) : sharp snap-crack -> cascading rubble -> chasm drop whoosh
"""
import os
import wave
import numpy as np

SR = 44100
OUT_DIR = r"D:\Adli\Dev\Games\polyandolly_TheMissingPages\polyandolly_TheMissingPages\Assets\Audio\SFX\Chapter3"
RNG = np.random.default_rng(30315)


def fft_bandpass(sig: np.ndarray, lo_hz: float, hi_hz: float) -> np.ndarray:
    n = len(sig)
    spec = np.fft.rfft(sig)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    lo = max(1.0, lo_hz)
    hi = min(SR * 0.49, hi_hz)
    # Smooth cosine-tapered passband to avoid ringing
    mask = np.ones_like(freqs)
    lo_edge = lo * 0.65
    hi_edge = min(SR * 0.495, hi * 1.45)
    mask[freqs < lo_edge] = 0.0
    low_tr = (freqs >= lo_edge) & (freqs < lo)
    if np.any(low_tr):
        mask[low_tr] = 0.5 - 0.5 * np.cos(np.pi * (freqs[low_tr] - lo_edge) / max(1e-3, lo - lo_edge))
    mask[freqs > hi_edge] = 0.0
    hi_tr = (freqs > hi) & (freqs <= hi_edge)
    if np.any(hi_tr):
        mask[hi_tr] = 0.5 + 0.5 * np.cos(np.pi * (freqs[hi_tr] - hi) / max(1e-3, hi_edge - hi))
    return np.fft.irfft(spec * mask, n=n)


def soft_limit(sig: np.ndarray, peak_db: float = -2.0) -> np.ndarray:
    sig = sig - np.mean(sig)
    # Soft tanh saturation for warm stone punch
    peak = np.max(np.abs(sig)) + 1e-9
    sig = np.tanh((sig / peak) * 1.35) / np.tanh(1.35)
    target = 10.0 ** (peak_db / 20.0)
    return sig * target


def write_wav_mono(name: str, sig: np.ndarray) -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    path = os.path.join(OUT_DIR, name)
    pcm = np.clip(sig, -0.999, 0.999)
    data = (pcm * 32767.0).astype(np.int16)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(data.tobytes())
    rms_db = 20.0 * np.log10(np.sqrt(np.mean(pcm ** 2)) + 1e-9)
    pk_db = 20.0 * np.log10(np.max(np.abs(pcm)) + 1e-9)
    print(f"WROTE {name}: dur={len(pcm)/SR:.2f}s rms={rms_db:.1f} dBFS peak={pk_db:.2f} dBFS size={os.path.getsize(path)}B")


def gen_stone_hit(dur: float, f_lo: float, f_hi: float, click_amp: float = 0.55) -> np.ndarray:
    n = int(dur * SR)
    t = np.arange(n) / SR
    # Modal resonant sandstone thud
    body = (
        0.70 * np.sin(2.0 * np.pi * f_lo * t) * np.exp(-t * 19.0)
        + 0.45 * np.sin(2.0 * np.pi * (f_lo * 1.72) * t + 0.4) * np.exp(-t * 28.0)
        + 0.30 * np.sin(2.0 * np.pi * f_hi * t + 1.1) * np.exp(-t * 42.0)
    )
    # Brittle rock snap transient (short filtered noise burst)
    raw = RNG.standard_normal(n)
    clack = fft_bandpass(raw, 900.0, 4200.0) * np.exp(-t * 78.0) * click_amp
    grit = fft_bandpass(RNG.standard_normal(n), 1800.0, 6800.0) * np.exp(-t * 26.0) * 0.24
    # Fade edges cleanly
    env = np.minimum(1.0, t / 0.0025) * np.minimum(1.0, (dur - t) / 0.03)
    return (body + clack + grit) * np.clip(env, 0.0, 1.0)


def make_assemble() -> np.ndarray:
    dur = 2.70
    n = int(dur * SR)
    t = np.arange(n) / SR
    u = t / dur

    # 1. Deep reverse-rumble pull rising smoothly from the chasm floor
    rumble_raw = fft_bandpass(RNG.standard_normal(n), 45.0, 260.0)
    rumble_env = (u ** 2.1) * np.exp(-np.maximum(0.0, u - 0.88) * 28.0)
    rumble = rumble_raw * rumble_env * 2.2

    # 2. Time-reversed cascading gravel/stone scatter ("sucked upward out of the abyss!")
    rubble = np.zeros(n)
    for k in range(28):
        pos_s = RNG.uniform(0.08, 2.35)
        idx = int(pos_s * SR)
        g_dur = RNG.uniform(0.06, 0.20)
        grain = gen_stone_hit(g_dur, RNG.uniform(110.0, 290.0), RNG.uniform(360.0, 880.0), click_amp=0.72)
        # Reverse each individual grain for unmistakable magical-recall feel!
        grain = grain[::-1]
        amp = (0.14 + 0.36 * (pos_s / 2.35)) * RNG.uniform(0.55, 1.0)
        end = min(n, idx + len(grain))
        rubble[idx:end] += grain[:end - idx] * amp

    # 3. Rising canyon sand-wind harmonic swell + warm sun-altar recall chord (D4 - A4 - D5 - F#5)
    sweep_f = 135.0 * (2.6 ** u)
    phase = 2.0 * np.pi * np.cumsum(sweep_f) / SR
    air = fft_bandpass(RNG.standard_normal(n), 320.0, 2400.0) * (u ** 1.6) * np.exp(-np.maximum(0.0, u - 0.86) * 20.0) * 0.65
    hum = np.sin(phase) * (u ** 1.4) * np.exp(-np.maximum(0.0, u - 0.90) * 24.0) * 0.14

    chord = np.zeros(n)
    for freq, start_s, w in [(293.66, 0.15, 0.16), (440.00, 0.65, 0.14), (587.33, 1.25, 0.13), (739.99, 1.85, 0.11)]:
        dt = np.maximum(0.0, t - start_s)
        c_env = (1.0 - np.exp(-dt * 4.5)) * np.exp(-np.maximum(0.0, t - 2.30) * 9.0) * (t >= start_s)
        chord += (np.sin(2.0 * np.pi * freq * t) + 0.3 * np.sin(2.0 * np.pi * freq * 2.0 * t)) * c_env * w

    # 4. Clean subtle lock swell tail fade
    tail = np.minimum(1.0, t / 0.025) * np.minimum(1.0, (dur - t) / 0.12)
    return soft_limit((rumble + rubble + air + hum + chord) * np.clip(tail, 0.0, 1.0), peak_db=-2.2)


def make_chunk_lock() -> np.ndarray:
    dur = 0.38
    n = int(dur * SR)
    t = np.arange(n) / SR
    hit = gen_stone_hit(dur, f_lo=98.0, f_hi=460.0, click_amp=0.85)
    # Subtle warm crystalline click reinforcing solid lock
    ping = np.sin(2.0 * np.pi * 660.0 * t) * np.exp(-t * 28.0) * 0.16 + np.sin(2.0 * np.pi * 990.0 * t) * np.exp(-t * 36.0) * 0.10
    # Tiny sand puff settle
    sand = fft_bandpass(RNG.standard_normal(n), 1200.0, 5200.0) * np.exp(-t * 14.0) * 0.14
    return soft_limit(hit + ping + sand, peak_db=-1.8)


def make_warning_crack() -> np.ndarray:
    dur = 0.95
    n = int(dur * SR)
    t = np.arange(n) / SR
    out = np.zeros(n)
    # 3 escalating brittle sandstone snaps ("creak... crack... CRACK!")
    for pos_s, f_lo, f_hi, amp in [(0.04, 150.0, 520.0, 0.48), (0.34, 130.0, 610.0, 0.68), (0.66, 108.0, 740.0, 0.95)]:
        idx = int(pos_s * SR)
        g = gen_stone_hit(0.24, f_lo, f_hi, click_amp=1.05)
        end = min(n, idx + len(g))
        out[idx:end] += g[:end - idx] * amp
    # Low tense trembling undertone
    trem = fft_bandpass(RNG.standard_normal(n), 50.0, 220.0) * (0.55 + 0.45 * np.sin(2.0 * np.pi * 16.0 * t)) * np.sin(np.pi * t / dur) * 0.85
    # High hairline fracture hiss
    hiss = fft_bandpass(RNG.standard_normal(n), 2800.0, 7500.0) * np.exp(-((t - 0.68) / 0.12) ** 2) * 0.25
    env = np.minimum(1.0, t / 0.01) * np.minimum(1.0, (dur - t) / 0.08)
    return soft_limit((out + trem + hiss) * np.clip(env, 0.0, 1.0), peak_db=-2.5)


def make_disassemble() -> np.ndarray:
    dur = 2.20
    n = int(dur * SR)
    t = np.arange(n) / SR
    u = t / dur

    # 1. Sharp breaking snap right at t=0.01s
    out = np.zeros(n)
    snap = gen_stone_hit(0.32, f_lo=84.0, f_hi=420.0, click_amp=1.15)
    out[:len(snap)] += snap * 1.15

    # 2. Cascading slab breaks & tumbling rubble dropping progressively lower in pitch (Doppler + distance!)
    for k in range(32):
        pos_s = RNG.uniform(0.05, 1.55)
        idx = int(pos_s * SR)
        frac = pos_s / 1.55
        g_dur = RNG.uniform(0.07, 0.24)
        g = gen_stone_hit(g_dur, RNG.uniform(75.0, 210.0) * (1.0 - 0.35 * frac), RNG.uniform(260.0, 720.0) * (1.0 - 0.40 * frac), click_amp=0.80)
        amp = (1.0 - 0.65 * frac) * RNG.uniform(0.28, 0.65)
        end = min(n, idx + len(g))
        out[idx:end] += g[:end - idx] * amp

    # 3. Falling chasm whoosh fading down into deep gorge reverb
    low_drop = fft_bandpass(RNG.standard_normal(n), 55.0, 340.0) * np.exp(-u * 2.1) * np.minimum(1.0, t / 0.06) * 1.35
    mid_fall = fft_bandpass(RNG.standard_normal(n), 320.0, 1450.0) * np.exp(-u * 2.9) * np.minimum(1.0, t / 0.04) * 0.72
    sub_sweep_f = 130.0 * (0.42 ** u)
    sub_ph = 2.0 * np.pi * np.cumsum(sub_sweep_f) / SR
    sub = np.sin(sub_ph) * np.exp(-u * 3.4) * np.minimum(1.0, t / 0.02) * 0.28

    env = np.minimum(1.0, t / 0.008) * np.minimum(1.0, (dur - t) / 0.18)
    return soft_limit((out + low_drop + mid_fall + sub) * np.clip(env, 0.0, 1.0), peak_db=-2.0)


if __name__ == "__main__":
    write_wav_mono("SFX_Ch3_Bridge_Assemble.wav", make_assemble())
    write_wav_mono("SFX_Ch3_Bridge_ChunkLock.wav", make_chunk_lock())
    write_wav_mono("SFX_Ch3_Bridge_WarningCrack.wav", make_warning_crack())
    write_wav_mono("SFX_Ch3_Bridge_Disassemble.wav", make_disassemble())
