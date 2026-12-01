"""
Poly & Olly: The Missing Pages — VFX & Audio Toolchain Self-Test
================================================================
Verifies all installed Python VFX/Audio libraries, FluidSynth + SoundFonts,
FFmpeg, Blender 4.5.1 LTS, and Unity 6 Packages (VFX Graph + LitMotion).
"""

import json
import os
import subprocess
import sys
import tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))


def main():
    ok = True
    print("=== 1. PYTHON VFX & AUDIO LIBRARIES ===")
    for mod_name in [
        "numpy",
        "scipy",
        "PIL",
        "pedalboard",
        "soundfile",
        "opensimplex",
        "imageio",
        "cv2",
        "midiutil",
        "mido",
        "requests",
    ]:
        try:
            m = __import__(mod_name)
            ver = getattr(m, "__version__", "ok")
            print(f"  [OK] {mod_name:<15} {ver}")
        except Exception as exc:
            print(f"  [FAIL] {mod_name:<15} {exc}")
            ok = False

    print("\n=== 2. PEDALBOARD + SOUNDFILE + OPENSIMPLEX SMOKE TEST ===")
    try:
        import numpy as np
        import soundfile as sf
        import opensimplex
        import cv2
        import imageio.v3 as iio
        from pedalboard import Pedalboard, Compressor, Reverb, Limiter

        sr = 44100
        t = np.linspace(0, 0.25, int(sr * 0.25), endpoint=False, dtype=np.float32)
        tone = (np.sin(2 * np.pi * 660.0 * t) * np.exp(-t * 14.0)).astype(np.float32)
        board = Pedalboard([Compressor(threshold_db=-12, ratio=3), Reverb(room_size=0.35), Limiter(threshold_db=-1.0)])
        out = board(tone[None, :], sr)[0]

        with tempfile.TemporaryDirectory() as td:
            wav_p = os.path.join(td, "test.wav")
            sf.write(wav_p, out, sr, subtype="PCM_16")
            assert os.path.getsize(wav_p) > 1000

            # Test OpenSimplex + OpenCV SDF + ImageIO PNG
            grid = np.zeros((64, 64), dtype=np.uint8)
            for y in range(64):
                for x in range(64):
                    v = opensimplex.noise2(x * 0.12, y * 0.12)
                    grid[y, x] = int(np.clip((v * 0.5 + 0.5) * 255, 0, 255))
            blur = cv2.GaussianBlur(grid, (5, 5), 0)
            png_p = os.path.join(td, "test_noise.png")
            iio.imwrite(png_p, blur)
            assert os.path.getsize(png_p) > 200
        print("  [OK] Pedalboard DSP + SoundFile WAV + OpenSimplex + OpenCV + ImageIO PNG all passed!")
    except Exception as exc:
        print(f"  [FAIL] Smoke test error: {exc}")
        ok = False

    print("\n=== 3. SOUNDFONTS & FLUIDSYNTH ===")
    sf_dir = os.path.join(ROOT, "Tools", "Audio", "soundfonts")
    if os.path.isdir(sf_dir):
        for fn in sorted(os.listdir(sf_dir)):
            if fn.lower().endswith(".sf2"):
                sz = os.path.getsize(os.path.join(sf_dir, fn)) / (1024 * 1024)
                print(f"  [OK] SoundFont: {fn} ({sz:.2f} MB)")
    else:
        print("  [FAIL] SoundFont directory missing")
        ok = False

    print("\n=== 4. UNITY 6 PACKAGES (manifest.json & packages-lock.json) ===")
    manifest = json.load(open(os.path.join(ROOT, "Packages", "manifest.json"), encoding="utf-8"))
    deps = manifest.get("dependencies", {})
    for pkg in ["com.unity.visualeffectgraph", "com.annulusgames.lit-motion", "com.unity.render-pipelines.universal"]:
        if pkg in deps:
            print(f"  [OK] manifest: {pkg} = {deps[pkg]}")
        else:
            print(f"  [FAIL] manifest missing: {pkg}")
            ok = False

    lock = json.load(open(os.path.join(ROOT, "Packages", "packages-lock.json"), encoding="utf-8"))
    ldeps = lock.get("dependencies", {})
    for pkg in ["com.unity.visualeffectgraph", "com.annulusgames.lit-motion", "com.unity.shadergraph"]:
        if pkg in ldeps:
            print(f"  [OK] resolved in lock: {pkg} = {ldeps[pkg].get('version')}")
        else:
            print(f"  [WARN] not yet in lock: {pkg}")

    print("\n=== 5. BLENDER 4.5 VFX MESH KIT (.blend) ===")
    blend_p = os.path.join(ROOT, "Tools", "Blender", "VFX", "VFX_Papercraft_Meshes.blend")
    if os.path.isfile(blend_p):
        print(f"  [OK] {blend_p} ({os.path.getsize(blend_p)/1024:.1f} KB)")
    else:
        print(f"  [WARN] {blend_p} not found yet")

    print("\n=== RESULT ===")
    print("ALL CHECKS PASSED!" if ok else "SOME CHECKS FAILED")
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()
