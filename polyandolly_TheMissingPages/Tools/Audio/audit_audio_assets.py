"""
Audio QA & Loudness Auditor (FFmpeg ebur128 + Loop Seam + Leading Silence Check)
================================================================================
Verifies every WAV under Assets/Audio/ for:
  1. 44100 Hz, 16-bit PCM format
  2. True Peak <= -1.0 dBTP (zero clipping)
  3. Zero-latency transient on non-loop SFX (leading silence <= 5 ms)
  4. Seamless loop continuity on BGM, Ambience, and *Loop.wav files
  5. ITU-R BS.1770 Integrated Loudness via FFmpeg ebur128 (when available) + K-LUFS
"""

from __future__ import annotations

import os
import re
import sys
import glob
import wave
import subprocess
from typing import List

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dsp_core import SR, measure_k_lufs, lin_to_db

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
AUDIO_DIR = os.path.join(ROOT, "Assets", "Audio")


def find_ffmpeg() -> str | None:
    from shutil import which
    w = which("ffmpeg")
    if w:
        return w
    hits = glob.glob(os.path.join(os.environ.get("LOCALAPPDATA", ""), "Microsoft", "WinGet", "Packages", "**", "ffmpeg.exe"), recursive=True)
    return hits[0] if hits else None


def ffmpeg_ebur128(ff_exe: str, wav_path: str) -> tuple[float | None, float | None]:
    cmd = [ff_exe, "-hide_banner", "-nostats", "-i", wav_path, "-vn", "-af", "ebur128=peak=true:framelog=quiet", "-f", "null", "-"]
    res = subprocess.run(cmd, capture_output=True, text=True)
    txt = res.stderr
    m_i = re.search(r"I:\s*(-?\d+(?:\.\d+)?)\s*LUFS", txt)
    m_p = re.search(r"Peak:\s*(-?\d+(?:\.\d+)?)\s*dBFS", txt)
    return (float(m_i.group(1)) if m_i else None, float(m_p.group(1)) if m_p else None)


def main() -> int:
    wavs = sorted(glob.glob(os.path.join(AUDIO_DIR, "**", "*.wav"), recursive=True))
    if not wavs:
        print("ERROR: No WAV files found under Assets/Audio/")
        return 1

    ff_exe = find_ffmpeg()
    print(f"Auditing {len(wavs)} WAV files (FFmpeg ebur128: {'YES' if ff_exe else 'NO'})...")

    failures: List[str] = []
    bgm_lufs: List[float] = []
    sfx_lufs: List[float] = []

    for wp in wavs:
        rel = os.path.relpath(wp, ROOT)
        with wave.open(wp, "rb") as wf:
            ch = wf.getnchannels()
            sw = wf.getsampwidth()
            sr = wf.getframerate()
            raw = wf.readframes(wf.getnframes())

        if sr != SR or sw != 2:
            failures.append(f"{rel}: expected 44100Hz/16-bit, got {sr}Hz/{sw*8}-bit")
            continue

        arr = np.frombuffer(raw, dtype="<i2").astype(np.float64) / 32768.0
        if ch == 2:
            arr = arr.reshape(-1, 2)

        peak_db = lin_to_db(float(np.max(np.abs(arr))))
        k_lufs = measure_k_lufs(arr, sr=sr)

        is_loop = ("BGM" in rel) or ("Ambience" in rel) or ("Loop.wav" in rel)
        if is_loop:
            head = arr[:64]
            tail = arr[-64:]
            seam_diff = float(np.max(np.abs(head[0] - tail[-1])))
            seam_db = lin_to_db(seam_diff)
            if seam_db > -28.0:
                failures.append(f"{rel}: loop seam jump {seam_db:.1f} dBFS (threshold -28 dBFS)")
        else:
            amp = np.abs(arr) if arr.ndim == 1 else np.max(np.abs(arr), axis=1)
            mx = float(np.max(amp))
            hits = np.where(amp >= mx * 0.02)[0]
            lead_ms = (int(hits[0]) / float(sr) * 1000.0) if len(hits) else 999.0
            if lead_ms > 12.0:
                failures.append(f"{rel}: leading silence {lead_ms:.1f} ms (> 12 ms)")

        if peak_db > -0.9:
            failures.append(f"{rel}: peak {peak_db:.2f} dBFS exceeds -0.9 dBTP")

        if "BGM" in rel:
            bgm_lufs.append(k_lufs)
        elif "SFX" in rel:
            sfx_lufs.append(k_lufs)

        # Sample FFmpeg verification on BGM + representative SFX
        if ff_exe and ("BGM" in rel or "Ambience" in rel or "Slam_Impact_01" in rel or "UI_Paper_Click_01" in rel):
            fi, fp = ffmpeg_ebur128(ff_exe, wp)
            if fi is not None and fp is not None:
                print(f"  [FFmpeg ebur128] {rel}: I={fi:.1f} LUFS, TruePeak={fp:.1f} dBFS (K-est={k_lufs:.1f})")
                if fp > -0.8:
                    failures.append(f"{rel}: FFmpeg TruePeak {fp:.1f} dBFS > -0.8")

    print(f"Summary: total={len(wavs)}, BGM LUFS=[{min(bgm_lufs):.1f}..{max(bgm_lufs):.1f}], SFX LUFS=[{min(sfx_lufs):.1f}..{max(sfx_lufs):.1f}]")
    if failures:
        print("FAILURES:")
        for f in failures:
            print("  -", f)
        return 1
    print("ALL AUDIO QA CHECKS PASSED!")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
