"""Generate 5 bespoke Chapter 3 Shockwave Wind & Quicksand Melt SFX clips (pure numpy + wave).

Outputs (44.1 kHz, 16-bit PCM mono — crisp 3D spatialization on SFX_World):
  - SFX_Ch3_Shockwave_Charge.wav  (~0.85s) : rising sand-wind inhale during orb telegraph
  - SFX_Ch3_Shockwave_Whoosh.wav  (~1.45s) : punchy roaring brown wind-ring blast ("WUSHH!")
  - SFX_Ch3_Shockwave_Hit.wav     (~0.35s) : crisp air-thump pushback when player gets knocked back
  - SFX_Ch3_Quicksand_Crumble.wav (~1.50s) : grainy dry sandstone collapse & rushing sand cascade
  - SFX_Ch3_Quicksand_Reform.wav  (~0.95s) : reverse airy sand suction rising back solid
"""
import os
import wave
import numpy as np

SR = 44100
OUT_DIR = r"D:\Adli\Dev\Games\polyandolly_TheMissingPages\polyandolly_TheMissingPages\Assets\Audio\SFX\Chapter3"
RNG = np.random.default_rng(30322)


def fft_bandpass(sig: np.ndarray, lo_hz: float, hi_hz: float) -> np.ndarray:
    n = len(sig)
    spec = np.fft.rfft(sig)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    lo = max(1.0, lo_hz)
    hi = min(SR * 0.49, hi_hz)
    mask = np.ones_like(freqs)
    lo_edge = lo * 0.65
    hi_edge = min(SR * 0.495, hi * 1.45)
    mask[freqs < lo_edge] = 0.0
    lt = (freqs >= lo_edge) & (freqs < lo)
    if np.any(lt):
        mask[lt] = 0.5 - 0.5 * np.cos(np.pi * (freqs[lt] - lo_edge) / max(1e-3, lo - lo_edge))
    mask[freqs > hi_edge] = 0.0
    ht = (freqs > hi) & (freqs <= hi_edge)
    if np.any(ht):
        mask[ht] = 0.5 + 0.5 * np.cos(np.pi * (freqs[ht] - hi) / max(1e-3, hi_edge - hi))
    return np.fft.irfft(spec * mask, n=n)


def sweep_band_noise(n: int, f_start: float, f_end: float, bw_ratio: float = 0.65) -> np.ndarray:
    """Smooth time-varying resonant wind sweep via crossfaded overlapping bands."""
    raw = RNG.standard_normal(n)
    t_norm = np.linspace(0.0, 1.0, n)
    num_bands = 6
    out = np.zeros(n, dtype=np.float64)
    centers = np.geomspace(max(40.0, f_start), max(40.0, f_end), num_bands)
    for idx, fc in enumerate(centers):
        pos = idx / (num_bands - 1)
        w = np.exp(-((t_norm - pos) / 0.28) ** 2)
        band = fft_bandpass(raw, fc * (1.0 - bw_ratio * 0.5), fc * (1.0 + bw_ratio * 0.6))
        out += band * w
    return out


def soft_limit(sig: np.ndarray, peak_db: float = -2.0) -> np.ndarray:
    sig = sig - np.mean(sig)
    peak = np.max(np.abs(sig)) + 1e-9
    sig = np.tanh((sig / peak) * 1.40) / np.tanh(1.40)
    return sig * (10.0 ** (peak_db / 20.0))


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


def make_shockwave_charge() -> np.ndarray:
    dur = 0.85
    n = int(dur * SR)
    t = np.arange(n) / SR
    u = t / dur
    inhale = sweep_band_noise(n, 160.0, 1450.0, 0.55) * (u ** 1.85) * 1.4
    grit = fft_bandpass(RNG.standard_normal(n), 2200.0, 6200.0) * (u ** 2.4) * 0.45
    tone = np.sin(2.0 * np.pi * (140.0 * u + 190.0 * u * u) * t) * (u ** 1.6) * 0.14
    fade = np.minimum(1.0, t / 0.03) * np.minimum(1.0, (dur - t) / 0.02)
    return soft_limit((inhale + grit + tone) * fade, -3.0)


def make_shockwave_whoosh() -> np.ndarray:
    dur = 1.45
    n = int(dur * SR)
    t = np.arange(n) / SR
    u = t / dur
    # Punchy initial wind boom + fast downward WUSHH sweep + trailing sand hiss
    boom = np.sin(2.0 * np.pi * (112.0 * np.exp(-t * 9.5) + 46.0) * t) * np.exp(-t * 6.5) * 0.72
    gust = sweep_band_noise(n, 1850.0, 210.0, 0.72) * np.minimum(1.0, t / 0.045) * np.exp(-t * 2.15) * 2.8
    swirl = fft_bandpass(RNG.standard_normal(n), 420.0, 1600.0) * (0.65 + 0.35 * np.sin(2.0 * np.pi * 6.5 * t))
    swirl *= np.minimum(1.0, t / 0.06) * np.exp(-t * 2.4) * 0.85
    sand = fft_bandpass(RNG.standard_normal(n), 2400.0, 6800.0) * np.minimum(1.0, t / 0.08) * np.exp(-t * 2.9) * 0.55
    fade = np.minimum(1.0, (dur - t) / 0.12)
    return soft_limit((boom + gust + swirl + sand) * fade, -1.8)


def make_shockwave_hit() -> np.ndarray:
    dur = 0.35
    n = int(dur * SR)
    t = np.arange(n) / SR
    thump = np.sin(2.0 * np.pi * (165.0 * np.exp(-t * 22.0) + 58.0) * t) * np.exp(-t * 15.0) * 0.90
    snap = fft_bandpass(RNG.standard_normal(n), 320.0, 2600.0) * np.exp(-t * 18.0) * 1.15
    tail = fft_bandpass(RNG.standard_normal(n), 1200.0, 4600.0) * np.exp(-t * 11.0) * 0.35
    fade = np.minimum(1.0, t / 0.002) * np.minimum(1.0, (dur - t) / 0.05)
    return soft_limit((thump + snap + tail) * fade, -1.8)


def make_quicksand_crumble() -> np.ndarray:
    dur = 1.50
    n = int(dur * SR)
    t = np.arange(n) / SR
    # Soft crack bursts + continuous cascading dry sand hiss
    cracks = np.zeros(n, dtype=np.float64)
    for pos_s, amp in [(0.04, 0.70), (0.28, 0.52), (0.58, 0.60), (0.92, 0.45)]:
        d = np.maximum(0.0, t - pos_s)
        mask = t >= pos_s
        burst = fft_bandpass(RNG.standard_normal(n), 550.0, 3200.0) * np.exp(-d * 34.0) * mask * amp
        cracks += burst
    pour = sweep_band_noise(n, 2800.0, 620.0, 0.85)
    env_pour = np.minimum(1.0, t / 0.12) * np.exp(-np.maximum(0.0, t - 0.55) * 1.85)
    low = fft_bandpass(RNG.standard_normal(n), 70.0, 280.0) * np.minimum(1.0, t / 0.10) * np.exp(-np.maximum(0.0, t - 0.40) * 2.1) * 1.15
    fade = np.minimum(1.0, (dur - t) / 0.14)
    return soft_limit((cracks + pour * env_pour * 1.35 + low) * fade, -2.2)


def make_quicksand_reform() -> np.ndarray:
    dur = 0.95
    n = int(dur * SR)
    t = np.arange(n) / SR
    u = t / dur
    # Reverse airy sand rush pulling back together + gentle solid settle thud
    rush = sweep_band_noise(n, 520.0, 3200.0, 0.70) * (u ** 1.7) * np.exp(-np.maximum(0.0, u - 0.85) * 20.0) * 1.55
    settle_t = np.maximum(0.0, t - 0.74)
    settle = np.sin(2.0 * np.pi * 105.0 * settle_t) * np.exp(-settle_t * 24.0) * (t >= 0.74) * 0.42
    fade = np.minimum(1.0, t / 0.04) * np.minimum(1.0, (dur - t) / 0.06)
    return soft_limit((rush + settle) * fade, -2.5)


if __name__ == "__main__":
    write_wav_mono("SFX_Ch3_Shockwave_Charge.wav", make_shockwave_charge())
    write_wav_mono("SFX_Ch3_Shockwave_Whoosh.wav", make_shockwave_whoosh())
    write_wav_mono("SFX_Ch3_Shockwave_Hit.wav", make_shockwave_hit())
    write_wav_mono("SFX_Ch3_Quicksand_Crumble.wav", make_quicksand_crumble())
    write_wav_mono("SFX_Ch3_Quicksand_Reform.wav", make_quicksand_reform())
