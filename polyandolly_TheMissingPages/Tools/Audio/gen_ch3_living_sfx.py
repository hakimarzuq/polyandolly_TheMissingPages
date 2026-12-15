"""Generate 3 seamless 3D spatial environment audio loops for Chapter 3 Living Canyon (pure numpy):
  1. Assets/Audio/Ambience/AMB_Ch3_WindGustSwell.wav   (12.0s howling gust layer synced to visual wind)
  2. Assets/Audio/Ambience/AMB_Ch3_OasisWater.wav      (10.0s gentle desert spring lapping water)
  3. Assets/Audio/Ambience/AMB_Ch3_CampfireCrackle.wav (8.0s warm wood crackle + cozy fire hum)
"""
import math, os, wave
import numpy as np

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_AMB = os.path.join(ROOT, "Assets", "Audio", "Ambience")
os.makedirs(OUT_AMB, exist_ok=True)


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


def save_wav(name: str, stereo: np.ndarray, target_rms_db: float, peak_ceil_db: float = -3.0) -> None:
    rms = math.sqrt(float(np.mean(stereo ** 2)) + 1e-12)
    gain = 10.0 ** ((target_rms_db - 20.0 * math.log10(rms)) / 20.0)
    out = stereo * gain
    ceil = 10.0 ** (peak_ceil_db / 20.0)
    pk = float(np.max(np.abs(out)) + 1e-12)
    if pk > ceil:
        out = out * (ceil / pk)
    pcm = np.int16(np.round(np.clip(out, -ceil, ceil) * 32767.0))
    path = os.path.join(OUT_AMB, name)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    f_rms = 20.0 * math.log10(math.sqrt(float(np.mean(out ** 2)) + 1e-12))
    f_pk = 20.0 * math.log10(float(np.max(np.abs(out)) + 1e-12))
    print(f"[LIVING AUDIO] {name} | dur={stereo.shape[0]/SR:.2f}s | rms={f_rms:.1f} dBFS | peak={f_pk:.2f} dBFS")


def gen_wind_gust_swell():
    dur = 12.0
    n = int(round(dur * SR))
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(4401)
    nl, nr = rng.normal(0.0, 1.0, n), rng.normal(0.0, 1.0, n)
    # Hollow whistling canyon resonance (~380-760Hz) + dry sand hiss (~2-4kHz)
    band_l = onepole_lp(nl, 760.0) - onepole_lp(nl, 280.0)
    band_r = onepole_lp(nr, 720.0) - onepole_lp(nr, 260.0)
    hiss_l = onepole_lp(nl, 4200.0) - onepole_lp(nl, 1850.0)
    hiss_r = onepole_lp(nr, 3900.0) - onepole_lp(nr, 1750.0)
    lfo_l = 0.65 + 0.35 * np.sin(2 * math.pi * (1.0 / dur) * t)
    lfo_r = 0.65 + 0.35 * np.sin(2 * math.pi * (1.0 / dur) * t + 1.2)
    whistle = (np.sin(2 * math.pi * (330.0 + 38.0 * np.sin(2 * math.pi * (2.0 / dur) * t)) * t) * 0.03)
    st = np.column_stack([
        band_l * 1.15 * lfo_l + hiss_l * 0.34 * lfo_l + whistle,
        band_r * 1.15 * lfo_r + hiss_r * 0.34 * lfo_r + whistle * 0.85,
    ])
    save_wav("AMB_Ch3_WindGustSwell.wav", seamless_crossfade(st, 0.6), target_rms_db=-20.0)


def gen_oasis_water():
    dur = 10.0
    n = int(round(dur * SR))
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(4402)
    nl, nr = rng.normal(0.0, 1.0, n), rng.normal(0.0, 1.0, n)
    # Soft lapping desert brook bed
    bed_l = onepole_lp(nl, 1500.0) - onepole_lp(nl, 360.0)
    bed_r = onepole_lp(nr, 1450.0) - onepole_lp(nr, 340.0)
    lap_l = 0.58 + 0.32 * np.sin(2 * math.pi * (3.0 / dur) * t) + 0.10 * np.sin(2 * math.pi * (7.0 / dur) * t)
    lap_r = 0.58 + 0.32 * np.sin(2 * math.pi * (3.0 / dur) * t + 1.5) + 0.10 * np.sin(2 * math.pi * (6.0 / dur) * t)
    st = np.column_stack([bed_l * lap_l, bed_r * lap_r])
    # Gentle bubble plops
    for _ in range(38):
        pos = int(rng.uniform(0.05, dur - 0.12) * SR)
        bn = int(0.045 * SR)
        bt = np.arange(bn, dtype=np.float64) / SR
        f0 = rng.uniform(520.0, 1380.0)
        bf = f0 * (1.0 + 0.75 * (bt / 0.045))
        b_sig = np.sin(2 * math.pi * np.cumsum(bf) / SR) * np.exp(-bt / 0.011) * rng.uniform(0.06, 0.14)
        ch = 0 if rng.random() < 0.5 else 1
        end = min(n, pos + bn)
        st[pos:end, ch] += b_sig[:end - pos]
    save_wav("AMB_Ch3_OasisWater.wav", seamless_crossfade(st, 0.5), target_rms_db=-24.0)


def gen_campfire_crackle():
    dur = 8.0
    n = int(round(dur * SR))
    rng = np.random.default_rng(4403)
    nl, nr = rng.normal(0.0, 1.0, n), rng.normal(0.0, 1.0, n)
    # Cozy warm low flame roar
    hum_l = onepole_lp(nl, 210.0) * 1.15
    hum_r = onepole_lp(nr, 200.0) * 1.15
    st = np.column_stack([hum_l, hum_r])
    # Crisp wood pops & soft sizzle crackles
    for _ in range(95):
        pos = int(rng.uniform(0.02, dur - 0.06) * SR)
        pn = int(rng.uniform(0.008, 0.028) * SR)
        pt = np.arange(pn, dtype=np.float64) / SR
        pop = rng.normal(0.0, 1.0, pn)
        pop = (pop - onepole_lp(pop, rng.uniform(1100.0, 2800.0))) * np.exp(-pt / rng.uniform(0.002, 0.006))
        g = rng.uniform(0.25, 0.95)
        pan = rng.uniform(-0.35, 0.35)
        end = min(n, pos + pn)
        st[pos:end, 0] += pop[:end - pos] * g * (0.7 - 0.3 * pan)
        st[pos:end, 1] += pop[:end - pos] * g * (0.7 + 0.3 * pan)
    save_wav("AMB_Ch3_CampfireCrackle.wav", seamless_crossfade(st, 0.4), target_rms_db=-24.0)


if __name__ == "__main__":
    gen_wind_gust_swell()
    gen_oasis_water()
    gen_campfire_crackle()
