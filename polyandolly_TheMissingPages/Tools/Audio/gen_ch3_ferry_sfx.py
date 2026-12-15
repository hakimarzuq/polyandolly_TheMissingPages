"""Generate bespoke Chapter 3 Sandstone Ferry slide SFX (mono 44.1 kHz, 16-bit PCM).

Output: Assets/Audio/SFX/Chapter3/SFX_Ch3_Ferry_Slide.wav (~1.55s gentle stone-on-rail glide + sand hiss)
"""
import os
import wave
import numpy as np

SR = 44100
OUT_PATH = r"D:\Adli\Dev\Games\polyandolly_TheMissingPages\polyandolly_TheMissingPages\Assets\Audio\SFX\Chapter3\SFX_Ch3_Ferry_Slide.wav"
RNG = np.random.default_rng(30344)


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


def main() -> None:
    dur = 1.55
    n = int(dur * SR)
    t = np.arange(n) / SR
    u = t / dur

    env = np.sin(np.pi * u) ** 0.75
    rumble = fft_bandpass(RNG.standard_normal(n), 75.0, 290.0) * env * 1.1
    scrape = fft_bandpass(RNG.standard_normal(n), 480.0, 1850.0) * env * (0.72 + 0.28 * np.sin(2.0 * np.pi * 5.2 * t)) * 0.75
    grit = fft_bandpass(RNG.standard_normal(n), 2100.0, 5200.0) * env * 0.22
    # Gentle bronze rail clunk at end of glide
    ct = np.maximum(0.0, t - 1.38)
    clunk = np.sin(2.0 * np.pi * 145.0 * ct) * np.exp(-ct * 24.0) * (t >= 1.38) * 0.36

    sig = rumble + scrape + grit + clunk
    sig = sig - np.mean(sig)
    peak = np.max(np.abs(sig)) + 1e-9
    sig = np.tanh((sig / peak) * 1.30) / np.tanh(1.30) * (10.0 ** (-4.0 / 20.0))

    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    pcm = (np.clip(sig, -0.999, 0.999) * 32767.0).astype(np.int16)
    with wave.open(OUT_PATH, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    rms_db = 20.0 * np.log10(np.sqrt(np.mean((pcm / 32767.0) ** 2)) + 1e-9)
    print(f"WROTE SFX_Ch3_Ferry_Slide.wav: dur={dur:.2f}s rms={rms_db:.1f} dBFS size={os.path.getsize(OUT_PATH)}B")


if __name__ == "__main__":
    main()
