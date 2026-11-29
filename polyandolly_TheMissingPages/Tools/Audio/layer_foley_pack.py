"""
Poly & Olly: The Missing Pages — Studio Foley Slicer & Pedalboard Mastering Tool
================================================================================
Takes any raw CC0 or mic-recorded foley audio file (WAV/OGG/FLAC) from
Tools/Audio/raw_foley/, trims silence, creates 4 anti-repetition pitch/EQ
variation takes via Spotify's C++ Pedalboard engine, and masters them to
game-ready LUFS (-19.5 LUFS, True Peak <= -1.0 dBTP) via dsp_core.py.

Usage:
    python Tools/Audio/layer_foley_pack.py --input Tools/Audio/raw_foley/paper_rip.wav --name SFX_Foley_PaperRip --out Assets/Audio/SFX/Shared
"""

import argparse
import os
import sys
import numpy as np
import soundfile as sf
from pedalboard import (
    Pedalboard,
    HighpassFilter,
    LowShelfFilter,
    PeakFilter,
    Compressor,
    Reverb,
    Limiter,
    PitchShift,
)

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dsp_core import SR, master_and_save, smooth_fade


def trim_silence(audio: np.ndarray, thresh_db: float = -48.0, pad_ms: float = 12.0, sr: int = SR) -> np.ndarray:
    mono = np.mean(np.abs(audio), axis=1) if audio.ndim == 2 else np.abs(audio)
    thresh = 10.0 ** (thresh_db / 20.0)
    idx = np.where(mono >= thresh)[0]
    if len(idx) == 0:
        return audio
    pad = int(round(pad_ms * 0.001 * sr))
    start = max(0, int(idx[0]) - pad)
    end = min(len(mono), int(idx[-1]) + pad * 2)
    return audio[start:end]


def process_takes(input_path: str, out_dir: str, base_name: str, takes: int = 4, target_lufs: float = -19.5) -> None:
    data, sr = sf.read(input_path, always_2d=True)
    if sr != SR:
        from scipy.signal import resample_poly
        from math import gcd
        g = gcd(SR, sr)
        data = resample_poly(data, SR // g, sr // g, axis=0)
        sr = SR

    data = trim_silence(data.astype(np.float32), sr=sr)
    if len(data) < 256:
        raise RuntimeError(f"Audio too short after trimming: {input_path}")

    semitone_offsets = np.linspace(-1.2, 1.2, takes) if takes > 1 else [0.0]
    os.makedirs(out_dir, exist_ok=True)

    for i, st in enumerate(semitone_offsets):
        board = Pedalboard([
            HighpassFilter(cutoff_frequency_hz=45.0),
            PitchShift(semitones=float(st)),
            PeakFilter(cutoff_frequency_hz=2600.0 + i * 180.0, gain_db=1.8, q=1.1),
            LowShelfFilter(cutoff_frequency_hz=180.0, gain_db=1.2),
            Compressor(threshold_db=-16.0, ratio=2.8, attack_ms=4.0, release_ms=70.0),
            Reverb(room_size=0.18, damping=0.65, wet_level=0.08, dry_level=0.92),
            Limiter(threshold_db=-1.5, release_ms=60.0),
        ])
        # Pedalboard expects (channels, samples)
        processed = board(data.T, sr).T.astype(np.float64)
        processed = smooth_fade(processed, fade_in_ms=2.0, fade_out_ms=14.0, sr=sr)
        out_path = os.path.join(out_dir, f"{base_name}_{i + 1:02d}.wav")
        info = master_and_save(out_path, processed, target_lufs=target_lufs, stereo=True)
        print(f"  [OK] {os.path.basename(out_path)} -> LUFS={info.get('lufs', target_lufs):.1f}")


def main():
    parser = argparse.ArgumentParser(description="Slice, pitch-vary, and Pedalboard-master raw CC0 foley into 4 takes.")
    parser.add_argument("--input", required=True, help="Input raw foley audio file")
    parser.add_argument("--name", required=True, help="Output base name (e.g. SFX_Foley_PaperRip)")
    parser.add_argument("--out", required=True, help="Destination directory")
    parser.add_argument("--takes", type=int, default=4, help="Number of variation takes (default 4)")
    parser.add_argument("--lufs", type=float, default=-19.5, help="Target LUFS")
    args = parser.parse_args()
    process_takes(args.input, args.out, args.name, args.takes, args.lufs)


if __name__ == "__main__":
    main()
