"""
Poly & Olly: The Missing Pages — Multi-Layer Physical-Modeling DSP & Mastering Core
=================================================================================
Studio-grade synthesis, tactile foley modeling, formant vocal synthesis,
ITU-R BS.1770 K-weighted loudness mastering, and true-peak limiting.

Dependencies: numpy, scipy
"""

from __future__ import annotations

import os
import wave
import math
from typing import Iterable, Sequence, Tuple, Callable, Optional

import numpy as np
from scipy import signal

SR = 44100


# ---------------------------------------------------------------------------
# Utilities & Envelopes
# ---------------------------------------------------------------------------

def ensure_dir(path: str) -> None:
    d = os.path.dirname(os.path.abspath(path))
    if d and not os.path.isdir(d):
        os.makedirs(d, exist_ok=True)


def db_to_lin(db: float) -> float:
    return float(10.0 ** (db / 20.0))


def lin_to_db(lin: float, floor_db: float = -120.0) -> float:
    return float(20.0 * np.log10(max(abs(lin), 10.0 ** (floor_db / 20.0))))


def time_axis(dur: float, sr: int = SR) -> np.ndarray:
    n = max(1, int(round(dur * sr)))
    return np.arange(n, dtype=np.float64) / float(sr)


def adsr(n: int, a: float = 0.005, d: float = 0.05, s: float = 0.6, r: float = 0.05, sr: int = SR) -> np.ndarray:
    na = max(1, int(round(a * sr)))
    nd = max(1, int(round(d * sr)))
    nr = max(1, int(round(r * sr)))
    if na + nd + nr > n:
        scale = n / float(na + nd + nr)
        na = max(1, int(na * scale))
        nd = max(1, int(nd * scale))
        nr = max(1, n - na - nd)
    ns = max(0, n - na - nd - nr)
    parts = [
        np.linspace(0.0, 1.0, na, endpoint=False),
        np.linspace(1.0, s, nd, endpoint=False),
    ]
    if ns > 0:
        parts.append(np.full(ns, s, dtype=np.float64))
    parts.append(np.linspace(s, 0.0, max(1, nr), endpoint=True))
    env = np.concatenate(parts)[:n]
    if len(env) < n:
        env = np.pad(env, (0, n - len(env)))
    return env


def exp_decay(n: int, tau_sec: float, attack_ms: float = 1.5, sr: int = SR) -> np.ndarray:
    t = np.arange(n, dtype=np.float64) / float(sr)
    env = np.exp(-t / max(1e-4, tau_sec))
    na = int(round(attack_ms * 0.001 * sr))
    if na > 1 and na < n:
        env[:na] *= np.linspace(0.0, 1.0, na, endpoint=False)
    fade_out = min(n // 6, int(0.010 * sr))
    if fade_out > 2:
        env[-fade_out:] *= np.linspace(1.0, 0.0, fade_out, endpoint=True)
    return env


def smooth_fade(sig: np.ndarray, fade_in_ms: float = 2.0, fade_out_ms: float = 10.0, sr: int = SR) -> np.ndarray:
    out = np.array(sig, dtype=np.float64, copy=True)
    n = out.shape[0]
    fi = min(n // 2, int(round(fade_in_ms * 0.001 * sr)))
    fo = min(n // 2, int(round(fade_out_ms * 0.001 * sr)))
    if fi > 1:
        ramp = 0.5 * (1.0 - np.cos(np.pi * np.arange(fi) / float(fi)))
        if out.ndim == 2:
            out[:fi, :] *= ramp[:, None]
        else:
            out[:fi] *= ramp
    if fo > 1:
        ramp = 0.5 * (1.0 + np.cos(np.pi * np.arange(fo) / float(fo)))
        if out.ndim == 2:
            out[-fo:, :] *= ramp[:, None]
        else:
            out[-fo:] *= ramp
    return out


# ---------------------------------------------------------------------------
# Filters & Nonlinear Shaping
# ---------------------------------------------------------------------------

def dc_block(sig: np.ndarray, cutoff_hz: float = 22.0, sr: int = SR) -> np.ndarray:
    sos = signal.butter(2, cutoff_hz, btype="highpass", fs=sr, output="sos")
    return signal.sosfilt(sos, sig, axis=0)


def filter_lp(sig: np.ndarray, cutoff_hz: float, order: int = 2, sr: int = SR) -> np.ndarray:
    nyq = 0.49 * sr
    fc = min(max(20.0, cutoff_hz), nyq)
    sos = signal.butter(order, fc, btype="lowpass", fs=sr, output="sos")
    return signal.sosfilt(sos, sig, axis=0)


def filter_hp(sig: np.ndarray, cutoff_hz: float, order: int = 2, sr: int = SR) -> np.ndarray:
    nyq = 0.49 * sr
    fc = min(max(15.0, cutoff_hz), nyq)
    sos = signal.butter(order, fc, btype="highpass", fs=sr, output="sos")
    return signal.sosfilt(sos, sig, axis=0)


def filter_bp(sig: np.ndarray, low_hz: float, high_hz: float, order: int = 2, sr: int = SR) -> np.ndarray:
    nyq = 0.49 * sr
    lo = min(max(20.0, low_hz), nyq - 50.0)
    hi = min(max(lo + 30.0, high_hz), nyq)
    sos = signal.butter(order, [lo, hi], btype="bandpass", fs=sr, output="sos")
    return signal.sosfilt(sos, sig, axis=0)


def peak_eq(sig: np.ndarray, freq_hz: float, gain_db: float, q: float = 1.4, sr: int = SR) -> np.ndarray:
    if abs(gain_db) < 0.05:
        return sig
    A = 10.0 ** (gain_db / 40.0)
    w0 = 2.0 * math.pi * min(max(20.0, freq_hz), 0.48 * sr) / float(sr)
    alpha = math.sin(w0) / (2.0 * max(0.1, q))
    cosw = math.cos(w0)
    b0 = 1.0 + alpha * A
    b1 = -2.0 * cosw
    b2 = 1.0 - alpha * A
    a0 = 1.0 + alpha / A
    a1 = -2.0 * cosw
    a2 = 1.0 - alpha / A
    b = np.array([b0 / a0, b1 / a0, b2 / a0], dtype=np.float64)
    a = np.array([1.0, a1 / a0, a2 / a0], dtype=np.float64)
    return signal.lfilter(b, a, sig, axis=0)


def resonant_bp(sig: np.ndarray, freq_hz: float, q: float = 8.0, sr: int = SR) -> np.ndarray:
    w0 = 2.0 * math.pi * min(max(20.0, freq_hz), 0.48 * sr) / float(sr)
    alpha = math.sin(w0) / (2.0 * max(0.2, q))
    cosw = math.cos(w0)
    b0 = alpha
    b1 = 0.0
    b2 = -alpha
    a0 = 1.0 + alpha
    a1 = -2.0 * cosw
    a2 = 1.0 - alpha
    b = np.array([b0 / a0, b1 / a0, b2 / a0], dtype=np.float64)
    a = np.array([1.0, a1 / a0, a2 / a0], dtype=np.float64)
    return signal.lfilter(b, a, sig, axis=0)


def soft_saturate(sig: np.ndarray, drive: float = 1.5) -> np.ndarray:
    if drive <= 1e-3:
        return sig
    norm = math.tanh(drive)
    return np.tanh(sig * drive) / norm


# ---------------------------------------------------------------------------
# Noise & Physical-Modeling Primitives
# ---------------------------------------------------------------------------

def white_noise(n: int, rng: np.random.Generator) -> np.ndarray:
    return rng.standard_normal(n)


def pink_noise(n: int, rng: np.random.Generator) -> np.ndarray:
    # Voss-McCartney / spectral 1/sqrt(f) approximation in FFT domain
    x = rng.standard_normal(n)
    X = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(n, d=1.0 / SR)
    scale = 1.0 / np.maximum(freqs, 18.0) ** 0.5
    scale[0] = 0.0
    y = np.fft.irfft(X * scale, n=n)
    mx = np.max(np.abs(y))
    return y / max(mx, 1e-9)


def brown_noise(n: int, rng: np.random.Generator) -> np.ndarray:
    x = rng.standard_normal(n)
    y = np.cumsum(x)
    y = filter_hp(y, 25.0)
    mx = np.max(np.abs(y))
    return y / max(mx, 1e-9)


def modal_resonator(
    excitation: np.ndarray,
    modes: Sequence[Tuple[float, float, float]],
    sr: int = SR,
) -> np.ndarray:
    """
    Physical-modeling modal resonator bank.
    modes: sequence of (freq_hz, decay_tau_sec, amp_weight).
    Uses damped 2-pole resonators excited by the input signal.
    """
    n = len(excitation)
    out = np.zeros(n, dtype=np.float64)
    for freq_hz, tau_sec, amp in modes:
        if freq_hz <= 20.0 or freq_hz >= 0.47 * sr:
            continue
        r = math.exp(-1.0 / (max(1e-4, tau_sec) * sr))
        w0 = 2.0 * math.pi * freq_hz / float(sr)
        a = np.array([1.0, -2.0 * r * math.cos(w0), r * r], dtype=np.float64)
        # RMS-consistent 2-pole resonator scaling: sqrt(1 - r^2) * sin(w0) prevents
        # long-decay chimes from being attenuated by ~200x relative to broadband noise.
        norm_gain = math.sqrt(max(1e-8, 1.0 - r * r)) * max(0.05, math.sin(w0))
        b = np.array([amp * norm_gain * 1.35], dtype=np.float64)
        out += signal.lfilter(b, a, excitation)
    return out


def mallet_impulse(
    n: int,
    hardness: float = 0.6,
    rng: Optional[np.random.Generator] = None,
    sr: int = SR,
) -> np.ndarray:
    """Short half-sine + micro noise burst representing a mallet, finger, or tap transient."""
    if rng is None:
        rng = np.random.default_rng(42)
    exc = np.zeros(n, dtype=np.float64)
    pulse_ms = 0.6 + (1.0 - np.clip(hardness, 0.0, 1.0)) * 5.5
    npulse = max(4, min(n, int(round(pulse_ms * 0.001 * sr))))
    exc[:npulse] = np.sin(np.linspace(0.0, math.pi, npulse))
    # Subtle micro-noise grit for realistic contact skin/wood/paper click
    grit_len = min(n, max(8, int(0.004 * sr)))
    exc[:grit_len] += rng.standard_normal(grit_len) * (0.25 * hardness) * np.linspace(1.0, 0.0, grit_len)
    return exc


def karplus_strong(
    freq_hz: float,
    dur: float,
    brightness: float = 0.65,
    damping: float = 0.996,
    rng: Optional[np.random.Generator] = None,
    sr: int = SR,
) -> np.ndarray:
    """Karplus-Strong plucked string / elastic boing / toy harp synthesis."""
    if rng is None:
        rng = np.random.default_rng(101)
    n = max(64, int(round(dur * sr)))
    delay = max(2, int(round(sr / max(30.0, freq_hz))))
    # Noise burst filtered by brightness
    burst = rng.uniform(-1.0, 1.0, delay)
    burst = filter_lp(burst, 900.0 + brightness * 9000.0, order=1, sr=sr)
    buf = np.zeros(n + delay, dtype=np.float64)
    buf[:delay] = burst
    blend = 0.5 * (1.0 - 0.35 * (1.0 - brightness))
    for i in range(delay, n + delay):
        buf[i] = damping * (blend * buf[i - delay] + (1.0 - blend) * buf[i - delay - 1])
    out = dc_block(buf[delay:delay + n], 28.0, sr=sr)
    return smooth_fade(out, 1.0, 15.0, sr=sr)


def paper_friction(
    dur: float,
    center_hz: float = 2400.0,
    bandwidth_hz: float = 1800.0,
    grit: float = 0.45,
    crackle_rate: float = 95.0,
    rng: Optional[np.random.Generator] = None,
    sr: int = SR,
) -> np.ndarray:
    """
    Tactile Tearaway-style paper / cardboard / pencil / page-turn texture.
    Uses smooth multi-band pink noise + organic fiber flutter AM and a clean 240 Hz high-pass
    (no Dirac spike zaps or narrow high-Q comb/laser resonances).
    """
    if rng is None:
        rng = np.random.default_rng(77)
    n = max(64, int(round(dur * sr)))
    pink = pink_noise(n, rng)
    white = white_noise(n, rng) / 3.2
    raw = 0.78 * pink + 0.22 * white

    # Smooth paper-fiber grain modulation
    mod_hz = min(48.0, 14.0 + crackle_rate * 0.22)
    grain_mod = rng.uniform(0.32, 1.25, size=n)
    grain_env = np.clip(filter_lp(grain_mod, mod_hz, order=2, sr=sr), 0.22, 1.45)

    lo_air = max(320.0, center_hz - bandwidth_hz * 0.45)
    hi_air = min(11500.0, center_hz + bandwidth_hz * 0.50)
    if hi_air <= lo_air + 120.0:
        hi_air = min(12000.0, lo_air + 600.0)
    tex = filter_bp(raw, lo_air, hi_air, order=2, sr=sr) * grain_env

    # Wide warm cardstock body (low-order, zero high-Q ringing)
    lo_body = max(250.0, center_hz * 0.36)
    hi_body = max(lo_body + 240.0, min(3200.0, center_hz * 0.92))
    body = filter_bp(pink, lo_body, hi_body, order=1, sr=sr)

    # Soft enveloped paper crease accents (no Dirac impulses)
    crease = np.zeros(n, dtype=np.float64)
    num_creases = max(2, min(14, int(round(dur * max(8.0, crackle_rate * 0.28)))))
    win_len = max(16, int(0.004 * sr))
    win = np.hanning(win_len)
    for _ in range(num_creases):
        pos = int(rng.integers(0, max(1, n - win_len)))
        amp = float(rng.uniform(0.18, 0.55)) * float(grit)
        crease[pos : pos + win_len] += white[pos : pos + win_len] * win * amp
    crease = filter_bp(crease, max(500.0, center_hz * 0.55), min(8200.0, center_hz * 2.1), order=1, sr=sr)

    sig = tex * (0.78 - 0.18 * grit) + body * 0.44 + crease * 0.65
    sig = filter_hp(sig, 240.0, order=2, sr=sr)
    return smooth_fade(sig, 2.5, 14.0, sr=sr)


def pitch_env_tone(
    f_start: float,
    f_end: float,
    dur: float,
    curve: str = "exp",
    harmonics: Sequence[float] = (1.0, 0.28, 0.10, 0.04),
    vib_hz: float = 0.0,
    vib_cents: float = 0.0,
    sr: int = SR,
) -> np.ndarray:
    """Phase-continuous frequency-swept harmonic oscillator for Mario/cartoon/sci-fi shapes."""
    t = time_axis(dur, sr)
    u = np.linspace(0.0, 1.0, len(t))
    if curve == "exp":
        freq = f_start * ((f_end / max(1e-3, f_start)) ** u)
    elif curve == "quad":
        freq = f_start + (f_end - f_start) * (u * u)
    elif curve == "sqrt":
        freq = f_start + (f_end - f_start) * np.sqrt(u)
    elif curve == "bounce":
        # Slight overshoot curve great for rubbery boings
        freq = f_start + (f_end - f_start) * (u + 0.18 * np.sin(u * math.pi * 2.5) * np.exp(-u * 2.5))
        freq = np.maximum(25.0, freq)
    else:
        freq = f_start + (f_end - f_start) * u

    if vib_hz > 0.0 and vib_cents > 0.0:
        vib_ratio = 2.0 ** ((vib_cents / 1200.0) * np.sin(2.0 * math.pi * vib_hz * t))
        freq = freq * vib_ratio

    phase = 2.0 * math.pi * np.cumsum(freq) / float(sr)
    sig = np.zeros_like(t)
    for k, amp in enumerate(harmonics, start=1):
        if amp != 0.0:
            sig += amp * np.sin(k * phase)
    return sig


def sub_punch(
    dur: float = 0.24,
    f_start: float = 145.0,
    f_end: float = 42.0,
    drive: float = 1.6,
    sr: int = SR,
) -> np.ndarray:
    """DK Bananza-style chunky low-end impact punch."""
    t = time_axis(dur, sr)
    u = np.linspace(0.0, 1.0, len(t))
    freq = f_end + (f_start - f_end) * np.exp(-u * 11.0)
    phase = 2.0 * math.pi * np.cumsum(freq) / float(sr)
    sig = np.sin(phase) + 0.35 * np.sin(2.0 * phase) * np.exp(-t * 28.0)
    env = exp_decay(len(t), dur * 0.42, attack_ms=1.0, sr=sr)
    return dc_block(soft_saturate(sig * env, drive=drive), 24.0, sr=sr)


def fm_tone(
    fc: float,
    fm: float,
    mod_index_start: float,
    mod_index_end: float,
    dur: float,
    sr: int = SR,
) -> np.ndarray:
    t = time_axis(dur, sr)
    idx = np.linspace(mod_index_start, mod_index_end, len(t))
    mod = idx * np.sin(2.0 * math.pi * fm * t)
    return np.sin(2.0 * math.pi * fc * t + mod)


# Vowel formants (F1, F2, F3 in Hz, Qs)
VOWELS = {
    "a": ((740.0, 7.0, 1.0), (1250.0, 9.0, 0.7), (2600.0, 11.0, 0.25)),
    "e": ((520.0, 7.0, 1.0), (1950.0, 10.0, 0.65), (2750.0, 12.0, 0.22)),
    "i": ((340.0, 8.0, 1.0), (2350.0, 11.0, 0.60), (3100.0, 12.0, 0.22)),
    "o": ((500.0, 7.0, 1.0), (920.0, 9.0, 0.65), (2450.0, 11.0, 0.20)),
    "u": ((350.0, 8.0, 1.0), (760.0, 9.0, 0.55), (2300.0, 11.0, 0.18)),
}


def formant_chirp(
    f0_start: float,
    f0_end: float,
    dur: float,
    vowel: str = "a",
    formant_shift: float = 1.0,
    breath: float = 0.08,
    rng: Optional[np.random.Generator] = None,
    sr: int = SR,
) -> np.ndarray:
    """
    Expressive Biped/Mario-style non-verbal vocal chirp using bandlimited glottal train + 3 vowel formants.
    """
    if rng is None:
        rng = np.random.default_rng(31)
    t = time_axis(dur, sr)
    u = np.linspace(0.0, 1.0, len(t))
    f0 = f0_start * ((f0_end / max(20.0, f0_start)) ** u)
    # Tiny natural vibrato
    f0 *= 2.0 ** ((18.0 / 1200.0) * np.sin(2.0 * math.pi * 6.5 * t))
    phase = 2.0 * math.pi * np.cumsum(f0) / float(sr)

    # Rich glottal-like excitation (rolloff 1/k^1.3)
    glot = np.zeros_like(t)
    for k in range(1, 16):
        glot += (1.0 / (k ** 1.25)) * np.sin(k * phase)
    if breath > 0.0:
        glot += pink_noise(len(t), rng) * breath

    formants = VOWELS.get(vowel, VOWELS["a"])
    sig = np.zeros_like(t)
    for f_hz, q, w in formants:
        sig += resonant_bp(glot, f_hz * formant_shift, q=q, sr=sr) * w

    env = adsr(len(t), a=0.012, d=dur * 0.25, s=0.65, r=max(0.025, dur * 0.35), sr=sr)
    return dc_block(soft_saturate(sig * env, drive=1.15), 80.0, sr=sr)


# ---------------------------------------------------------------------------
# Spatial & Room Processing
# ---------------------------------------------------------------------------

def stereo_pan(mono: np.ndarray, pan: float = 0.0) -> np.ndarray:
    """Constant-power pan (-1 left .. +1 right)."""
    p = np.clip(pan, -1.0, 1.0)
    theta = (p + 1.0) * 0.25 * math.pi
    return np.column_stack([mono * math.cos(theta), mono * math.sin(theta)])


def stereo_widen(sig: np.ndarray, width: float = 0.32, haas_ms: float = 6.0, sr: int = SR) -> np.ndarray:
    if sig.ndim == 1:
        # Create decorrelated side via tiny Haas offset + gentle allpass feel
        delay_samp = max(1, int(round(haas_ms * 0.001 * sr)))
        right = np.roll(sig, delay_samp)
        right[:delay_samp] = 0.0
        left = sig
        mid = 0.5 * (left + right)
        side = 0.5 * (left - right) * width
        return np.column_stack([mid + side, mid - side])
    mid = 0.5 * (sig[:, 0] + sig[:, 1])
    side = 0.5 * (sig[:, 0] - sig[:, 1]) * width
    return np.column_stack([mid + side, mid - side])


def room_reverb(
    sig: np.ndarray,
    rt60: float = 0.42,
    wet: float = 0.16,
    predelay_ms: float = 8.0,
    damping_hz: float = 4800.0,
    sr: int = SR,
) -> np.ndarray:
    """Diffuse velvet-noise convolution stereo room reverb (warm studio craft table, zero comb ringing)."""
    is_mono = (sig.ndim == 1)
    dry = np.column_stack([sig, sig]) if is_mono else np.array(sig, dtype=np.float64, copy=True)
    n = dry.shape[0]
    tail_pad = min(int(0.42 * sr), max(int(0.08 * sr), int(rt60 * sr * 0.85)))
    dry_padded = np.pad(dry, ((0, tail_pad), (0, 0)))
    m = dry_padded.shape[0]

    eff_rt60 = max(0.08, float(rt60))
    ir_len = max(int(0.10 * sr), min(int(0.65 * sr), int(eff_rt60 * sr * 1.05)))
    pd = max(1, int(round(max(2.0, predelay_ms) * 0.001 * sr)))
    ir_len = max(ir_len, pd + 256)

    rng = np.random.default_rng(1337)
    ir = np.zeros((ir_len, 2), dtype=np.float64)

    # Smooth randomized early reflections across first 28ms
    er_times_ms = [4.3, 7.8, 11.4, 15.9, 20.6, 25.3]
    for k, ms in enumerate(er_times_ms):
        base_idx = pd + int(round(ms * 0.001 * sr))
        idx_L = min(ir_len - 1, base_idx + int(rng.integers(-8, 9)))
        idx_R = min(ir_len - 1, base_idx + int(rng.integers(5, 22)))
        amp = (0.55 ** (k * 0.42))
        sL = 1.0 if (k % 2 == 0) else -1.0
        sR = -1.0 if ((k // 2) % 2 == 1) else 1.0
        ir[idx_L, 0] += sL * amp
        ir[idx_R, 1] += sR * amp

    # Dense velvet-noise stereo tail (~2600 pulses/sec) -> zero periodic comb peaks
    grid = max(8, int(round(sr / 2600.0)))
    t_arr = np.arange(ir_len, dtype=np.float64) / float(sr)
    decay_env = np.power(10.0, -3.0 * np.maximum(0.0, t_arr - predelay_ms * 0.001) / eff_rt60)
    # Soft fade-in over predelay+18ms to avoid sharp slapback
    fade_samples = min(ir_len - pd, int(0.018 * sr))
    if fade_samples > 1:
        ramp = np.linspace(0.15, 1.0, fade_samples)
        decay_env[pd : pd + fade_samples] *= ramp

    for ch in range(2):
        starts = np.arange(pd, ir_len - grid, grid)
        offsets = rng.integers(0, grid, size=len(starts))
        signs = rng.choice([-1.0, 1.0], size=len(starts)) * rng.uniform(0.7, 1.0, size=len(starts))
        idxs = starts + offsets
        ir[idxs, ch] += signs * decay_env[idxs]

    # Natural air & tabletop high-frequency damping on both channels
    eff_damp = min(float(damping_hz), 3800.0)
    for ch in range(2):
        ir[:, ch] = filter_hp(ir[:, ch], 95.0, order=1, sr=sr)
        ir[:, ch] = filter_lp(ir[:, ch], eff_damp, order=2, sr=sr)
        # Progressive second gentle warm tilt on tail
        ir[:, ch] = 0.65 * ir[:, ch] + 0.35 * filter_lp(ir[:, ch], min(2400.0, eff_damp * 0.72), order=1, sr=sr)
        norm = math.sqrt(float(np.sum(ir[:, ch] ** 2))) + 1e-12
        ir[:, ch] *= (0.78 / norm)

    wet_L = signal.fftconvolve(dry_padded[:, 0], ir[:, 0], mode="full")[:m]
    wet_R = signal.fftconvolve(dry_padded[:, 1], ir[:, 1], mode="full")[:m]
    wet_st = np.column_stack([wet_L, wet_R])

    mixed = dry_padded * (1.0 - wet * 0.25) + wet_st * wet
    mixed = smooth_fade(mixed, fade_in_ms=0.5, fade_out_ms=25.0, sr=sr)
    if is_mono:
        return 0.5 * (mixed[:, 0] + mixed[:, 1])
    return mixed


# ---------------------------------------------------------------------------
# Mastering, Loudness (ITU-R BS.1770 K-Weighted) & Loop Wrapping
# ---------------------------------------------------------------------------

def measure_k_lufs(sig: np.ndarray, sr: int = SR) -> float:
    """
    ITU-R BS.1770-4 K-weighted integrated loudness estimate (in LUFS).
    """
    x = np.array(sig, dtype=np.float64)
    if x.ndim == 1:
        x = x[:, None]

    # Stage 1: High-shelf pre-filter (+4 dB above ~1.5 kHz)
    # Exact BS.1770 coefficients for 44100/48000 Hz (bilinear at 44.1 kHz)
    f0 = 1681.974450955533
    G = 3.999843853973347
    Q = 0.7071752369554196
    K = math.tan(math.pi * f0 / sr)
    Vh = 10.0 ** (G / 20.0)
    Vb = Vh ** 0.4996667741545416
    a0 = 1.0 + K / Q + K * K
    b_hs = np.array([
        (Vh + Vb * K / Q + K * K) / a0,
        2.0 * (K * K - Vh) / a0,
        (Vh - Vb * K / Q + K * K) / a0,
    ])
    a_hs = np.array([1.0, 2.0 * (K * K - 1.0) / a0, (1.0 - K / Q + K * K) / a0])

    # Stage 2: RLB high-pass (~38 Hz)
    f_hp = 38.13547087602444
    Q_hp = 0.5003270373238773
    K2 = math.tan(math.pi * f_hp / sr)
    a0_2 = 1.0 + K2 / Q_hp + K2 * K2
    b_hp = np.array([1.0, -2.0, 1.0]) / a0_2
    a_hp = np.array([1.0, 2.0 * (K2 * K2 - 1.0) / a0_2, (1.0 - K2 / Q_hp + K2 * K2) / a0_2])

    y = signal.lfilter(b_hs, a_hs, x, axis=0)
    y = signal.lfilter(b_hp, a_hp, y, axis=0)

    # Gate silent edges (-70 LUFS absolute gate, then -10 dB relative gate)
    block = int(0.4 * sr)
    step = max(1, int(0.1 * sr))
    if y.shape[0] <= block:
        ms = float(np.mean(np.sum(y * y, axis=1)))
        return -0.691 + 10.0 * math.log10(max(ms, 1e-12))

    powers = []
    for start in range(0, y.shape[0] - block + 1, step):
        seg = y[start:start + block]
        p = float(np.mean(np.sum(seg * seg, axis=1)))
        if -0.691 + 10.0 * math.log10(max(p, 1e-12)) > -70.0:
            powers.append(p)
    if not powers:
        return -70.0
    avg_abs = float(np.mean(powers))
    rel_thresh = -0.691 + 10.0 * math.log10(max(avg_abs, 1e-12)) - 10.0
    gated = [p for p in powers if (-0.691 + 10.0 * math.log10(max(p, 1e-12))) > rel_thresh]
    mean_p = float(np.mean(gated)) if gated else avg_abs
    return -0.691 + 10.0 * math.log10(max(mean_p, 1e-12))


def zero_latency_trim(sig: np.ndarray, thresh_db: float = -30.0, keep_pre_ms: float = 1.5, sr: int = SR) -> np.ndarray:
    """Trim leading silence so transients fire at 0-2 ms (Mario-style responsiveness)."""
    amp = np.abs(sig) if sig.ndim == 1 else np.max(np.abs(sig), axis=1)
    mx = float(np.max(amp))
    if mx < 1e-8:
        return sig
    thr = mx * db_to_lin(thresh_db)
    hits = np.where(amp >= thr)[0]
    if len(hits) == 0:
        return sig
    pre = int(round(keep_pre_ms * 0.001 * sr))
    start = max(0, int(hits[0]) - pre)
    trimmed = sig[start:]
    # Also trim trailing dead silence (< -65 dB)
    amp2 = np.abs(trimmed) if trimmed.ndim == 1 else np.max(np.abs(trimmed), axis=1)
    hits2 = np.where(amp2 >= mx * db_to_lin(-65.0))[0]
    if len(hits2) > 0:
        tail_keep = min(len(trimmed), int(hits2[-1]) + int(0.02 * sr))
        trimmed = trimmed[:tail_keep]
    return smooth_fade(trimmed, fade_in_ms=1.0, fade_out_ms=8.0, sr=sr)


def wrap_seamless_loop(sig: np.ndarray, fade_sec: float = 0.35, sr: int = SR) -> np.ndarray:
    """Overlap-adds the tail over the head with equal-power crossfade so loop wrap is click-free."""
    n_fade = max(64, int(round(fade_sec * sr)))
    if sig.shape[0] <= n_fade * 2:
        return sig
    body_len = sig.shape[0] - n_fade
    head = np.array(sig[:n_fade], dtype=np.float64, copy=True)
    tail = np.array(sig[body_len:], dtype=np.float64, copy=True)
    t = np.linspace(0.0, 0.5 * math.pi, n_fade)
    w_in = np.sin(t)
    w_out = np.cos(t)
    if sig.ndim == 2:
        w_in = w_in[:, None]
        w_out = w_out[:, None]
    out = np.array(sig[:body_len], dtype=np.float64, copy=True)
    out[:n_fade] = head * w_in + tail * w_out
    return out


def master_and_save(
    path: str,
    sig: np.ndarray,
    target_lufs: float = -20.0,
    true_peak_db: float = -1.2,
    stereo: bool = False,
    trim_start: bool = True,
    is_loop: bool = False,
    sr: int = SR,
) -> dict:
    """
    Normalizes to target K-weighted LUFS, applies smooth true-peak safety limiting,
    and writes 16-bit PCM WAV. Returns telemetry dict.
    """
    x = np.array(sig, dtype=np.float64)
    if is_loop:
        x = x - np.mean(x, axis=0)
    else:
        x = dc_block(x, 22.0, sr=sr)
    if trim_start and not is_loop:
        x = zero_latency_trim(x, sr=sr)

    if stereo and x.ndim == 1:
        x = stereo_widen(x, width=0.28, haas_ms=4.5, sr=sr)
    elif not stereo and x.ndim == 2:
        x = 0.5 * (x[:, 0] + x[:, 1])

    # Pre-scale peak safely before loudness measurement so gain_db never saturates
    pre_pk = float(np.max(np.abs(x)))
    if pre_pk > 1e-9:
        x = x * (0.5 / pre_pk)

    # Gain staging toward target LUFS
    cur_lufs = measure_k_lufs(x, sr=sr)
    gain_db = float(np.clip(target_lufs - cur_lufs, -80.0, 48.0))
    x = x * db_to_lin(gain_db)

    # Soft-knee lookahead-style peak limiter at true_peak_db
    ceiling = db_to_lin(true_peak_db)
    pk = float(np.max(np.abs(x)))
    if pk > ceiling:
        # Compress peaks smoothly without flat-topping clicks
        over_ratio = pk / ceiling
        if over_ratio > 1.35:
            # Gentle hyperbolic tangent limiting above 75% ceiling
            thresh = ceiling * 0.75
            mag = np.abs(x)
            over = np.maximum(0.0, mag - thresh)
            head = ceiling - thresh
            shaped = thresh + head * np.tanh(over / max(head, 1e-9))
            x = np.sign(x) * np.minimum(mag, shaped)
        pk2 = float(np.max(np.abs(x)))
        if pk2 > ceiling:
            x = x * (ceiling / pk2)

    if not is_loop:
        x = smooth_fade(x, fade_in_ms=0.8, fade_out_ms=8.0, sr=sr)

    ensure_dir(path)
    pcm = np.clip(np.round(x * 32767.0), -32768, 32767).astype("<i2")
    channels = 2 if (pcm.ndim == 2 and pcm.shape[1] == 2) else 1
    with wave.open(path, "wb") as wf:
        wf.setnchannels(channels)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())

    final_lufs = measure_k_lufs(x, sr=sr)
    final_peak = lin_to_db(float(np.max(np.abs(x))))
    return {
        "path": path,
        "channels": channels,
        "duration_s": float(x.shape[0]) / float(sr),
        "lufs": round(final_lufs, 2),
        "peak_db": round(final_peak, 2),
    }


def mix_layers(*layers: Tuple[np.ndarray, float], sr: int = SR) -> np.ndarray:
    """Time-aligned layer mixer where each item is (array, start_sec)."""
    max_len = 1
    parsed = []
    for arr, start_sec in layers:
        a = np.array(arr, dtype=np.float64)
        off = max(0, int(round(start_sec * sr)))
        max_len = max(max_len, off + a.shape[0])
        parsed.append((a, off))

    has_stereo = any(a.ndim == 2 for a, _ in parsed)
    out = np.zeros((max_len, 2), dtype=np.float64) if has_stereo else np.zeros(max_len, dtype=np.float64)
    for a, off in parsed:
        end = off + a.shape[0]
        if has_stereo:
            if a.ndim == 1:
                out[off:end, 0] += a
                out[off:end, 1] += a
            else:
                out[off:end, :] += a
        else:
            out[off:end] += a
    return out
