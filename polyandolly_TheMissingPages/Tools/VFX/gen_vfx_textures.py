"""
Poly & Olly: The Missing Pages — Procedural Papercraft VFX Sprite & Noise Generator
===================================================================================
Uses Pillow, NumPy, OpenSimplex, OpenCV, and ImageIO to generate crisp,
anti-halo (alpha-dilated) 512x512 VFX textures tailored to the Tearaway /
Mario / Biped / It Takes Two / DK Bananza aesthetic:
  - Tex_VFX_PaperTriangle.png    (sharp origami triangle cutout)
  - Tex_VFX_PaperStrip.png       (confetti ribbon cutout)
  - Tex_VFX_SparkleStar4.png     (crisp 4-point Mario sparkle star)
  - Tex_VFX_CartoonPuff.png      (stylized multi-lobe cartoon dust puff)
  - Tex_VFX_ShockRing.png        (jagged origami radial shockwave ring)
  - Tex_VFX_SpeedStreak.png      (tapered motion/slam speed line)
  - Tex_VFX_WaterRipple.png      (double concentric stylized water ring)
  - Tex_VFX_DropShadowRing.png   (crisp Biped/Mario airborne landing ring)
  - Tex_VFX_TileableNoise.png    (seamless 512x512 OpenSimplex FBM noise for shaders)

Usage:
    python Tools/VFX/gen_vfx_textures.py [--out Tools/VFX/GeneratedTextures]
"""

import argparse
import math
import os
import numpy as np
import cv2
import imageio.v3 as iio
import opensimplex
from PIL import Image, ImageDraw, ImageFilter

DEFAULT_OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "GeneratedTextures")


def dilate_rgb_into_transparent(rgba: np.ndarray, iters: int = 4) -> np.ndarray:
    """Prevents dark bilinear halo fringes in Unity particle shaders by dilating RGB into alpha=0 pixels."""
    out = rgba.copy()
    mask = out[:, :, 3] > 8
    rgb = out[:, :, :3].copy()
    kernel = np.ones((3, 3), np.uint8)
    for _ in range(iters):
        dilated = cv2.dilate(rgb, kernel, iterations=1)
        rgb[~mask] = dilated[~mask]
        mask = cv2.dilate(mask.astype(np.uint8), kernel, iterations=1) > 0
    out[:, :, :3] = rgb
    return out


def save_rgba(path: str, img_pil: Image.Image) -> None:
    arr = np.array(img_pil.convert("RGBA"), dtype=np.uint8)
    arr = dilate_rgb_into_transparent(arr)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    iio.imwrite(path, arr)
    print(f"  [OK] {os.path.basename(path)} ({arr.shape[1]}x{arr.shape[0]})")


def gen_paper_triangle(sz=512) -> Image.Image:
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    pts = [(sz * 0.50, sz * 0.08), (sz * 0.12, sz * 0.88), (sz * 0.88, sz * 0.88)]
    d.polygon(pts, fill=(255, 255, 255, 255))
    # Subtle fold shade on right half for Tearaway origami pop
    d.polygon([pts[0], (sz * 0.50, sz * 0.88), pts[2]], fill=(235, 235, 235, 255))
    return im


def gen_paper_strip(sz=512) -> Image.Image:
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([sz * 0.34, sz * 0.06, sz * 0.66, sz * 0.94], radius=18, fill=(255, 255, 255, 255))
    return im


def gen_sparkle_star4(sz=512) -> Image.Image:
    yy, xx = np.mgrid[0:sz, 0:sz].astype(np.float32)
    x = (xx / (sz - 1) - 0.5) * 2.0
    y = (yy / (sz - 1) - 0.5) * 2.0
    # Astroid-like crisp 4-point star SDF
    d = (np.abs(x) ** 0.55 + np.abs(y) ** 0.55)
    alpha = np.clip((0.92 - d) * 14.0, 0.0, 1.0)
    core = np.clip((0.45 - np.hypot(x, y)) * 4.0, 0.0, 1.0)
    alpha = np.maximum(alpha, core * 0.85)
    rgb = np.full((sz, sz, 3), 255, dtype=np.uint8)
    a = (alpha * 255).astype(np.uint8)
    return Image.fromarray(np.dstack([rgb, a]), mode="RGBA")


def gen_cartoon_puff(sz=512) -> Image.Image:
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    lobes = [
        (0.50, 0.50, 0.28),
        (0.32, 0.54, 0.21),
        (0.68, 0.54, 0.21),
        (0.42, 0.36, 0.19),
        (0.60, 0.38, 0.18),
        (0.50, 0.65, 0.19),
    ]
    for cx, cy, r in lobes:
        d.ellipse([(cx - r) * sz, (cy - r) * sz, (cx + r) * sz, (cy + r) * sz], fill=(255, 255, 255, 255))
    # Crisp soft antialias edge (1.5px), NOT blurry smoke
    im = im.filter(ImageFilter.GaussianBlur(radius=2.0))
    arr = np.array(im, dtype=np.float32)
    arr[:, :, 3] = np.clip((arr[:, :, 3] - 90.0) * 2.8, 0, 255)
    return Image.fromarray(arr.astype(np.uint8), mode="RGBA")


def gen_shock_ring(sz=512) -> Image.Image:
    yy, xx = np.mgrid[0:sz, 0:sz].astype(np.float32)
    x = (xx / (sz - 1) - 0.5) * 2.0
    y = (yy / (sz - 1) - 0.5) * 2.0
    r = np.hypot(x, y)
    ang = np.arctan2(y, x)
    # Origami zigzag edge modulation
    jag = 0.045 * np.abs(((ang / math.pi * 12.0) % 2.0) - 1.0)
    r_mod = r - jag
    outer = np.clip((0.90 - r_mod) * 18.0, 0.0, 1.0)
    inner = np.clip((r_mod - 0.58) * 14.0, 0.0, 1.0)
    alpha = outer * inner
    rgb = np.full((sz, sz, 3), 255, dtype=np.uint8)
    return Image.fromarray(np.dstack([rgb, (alpha * 255).astype(np.uint8)]), mode="RGBA")


def gen_speed_streak(sz=512) -> Image.Image:
    yy, xx = np.mgrid[0:sz, 0:sz].astype(np.float32)
    x = np.abs(xx / (sz - 1) - 0.5) * 2.0
    y = yy / (sz - 1)
    # Sharp diamond-tapered wind streak
    s = np.maximum(0.0, np.sin(y * math.pi))
    width = (s ** 1.3) * 0.24
    alpha = np.clip((width - x) * 24.0, 0.0, 1.0) * np.clip(s * 2.0, 0.0, 1.0)
    rgb = np.full((sz, sz, 3), 255, dtype=np.uint8)
    return Image.fromarray(np.dstack([rgb, (alpha * 255).astype(np.uint8)]), mode="RGBA")


def gen_wind_ribbon(w=512, h=128) -> Image.Image:
    """Horizontal S-curved tapered Tearaway wind ribbon aligned to U axis for StretchedBillboard."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / (w - 1)
    v = yy / (h - 1)

    taper = np.maximum(0.0, np.sin(np.clip((u - 0.02) / 0.96, 0.0, 1.0) * math.pi))
    # Main sweeping cartoon airflow ribbon
    center1 = 0.44 + 0.11 * np.sin(u * 2.0 * math.pi)
    half1 = 0.095 * (taper ** 1.15)
    ribbon1 = np.clip((half1 - np.abs(v - center1)) * 28.0, 0.0, 1.0) * np.clip(taper * 2.4, 0.0, 1.0)

    # Secondary delicate companion whisper line
    taper2 = np.maximum(0.0, np.sin(np.clip((u - 0.14) / 0.72, 0.0, 1.0) * math.pi))
    center2 = 0.72 - 0.07 * np.cos(u * 2.1 * math.pi)
    half2 = 0.045 * (taper2 ** 1.2)
    ribbon2 = np.clip((half2 - np.abs(v - center2)) * 28.0, 0.0, 1.0) * np.clip(taper2 * 2.4, 0.0, 1.0) * 0.58

    alpha = np.clip(np.maximum(ribbon1, ribbon2), 0.0, 1.0)
    # Softly fade top/bottom 2px borders cleanly
    border_mask = np.clip(np.minimum(v, 1.0 - v) * 28.0, 0.0, 1.0)
    alpha *= border_mask
    rgb = np.full((h, w, 3), 255, dtype=np.uint8)
    return Image.fromarray(np.dstack([rgb, (alpha * 255).astype(np.uint8)]), mode="RGBA")


def gen_water_ripple(sz=512) -> Image.Image:
    yy, xx = np.mgrid[0:sz, 0:sz].astype(np.float32)
    x = (xx / (sz - 1) - 0.5) * 2.0
    y = (yy / (sz - 1) - 0.5) * 2.0
    r = np.hypot(x, y)
    ring1 = np.exp(-((r - 0.80) / 0.055) ** 2)
    ring2 = np.exp(-((r - 0.52) / 0.045) ** 2) * 0.65
    alpha = np.clip(ring1 + ring2, 0.0, 1.0)
    rgb = np.full((sz, sz, 3), 255, dtype=np.uint8)
    return Image.fromarray(np.dstack([rgb, (alpha * 255).astype(np.uint8)]), mode="RGBA")


def gen_drop_shadow_ring(sz=512) -> Image.Image:
    yy, xx = np.mgrid[0:sz, 0:sz].astype(np.float32)
    x = (xx / (sz - 1) - 0.5) * 2.0
    y = (yy / (sz - 1) - 0.5) * 2.0
    r = np.hypot(x, y)
    # Soft inner blob shadow + crisp outer Mario/Biped target ring
    blob = np.clip((0.76 - r) * 2.8, 0.0, 1.0) * 0.55
    ring = np.clip((0.92 - r) * 22.0, 0.0, 1.0) * np.clip((r - 0.78) * 22.0, 0.0, 1.0) * 0.95
    alpha = np.clip(np.maximum(blob, ring), 0.0, 1.0)
    rgb = np.full((sz, sz, 3), 255, dtype=np.uint8)
    return Image.fromarray(np.dstack([rgb, (alpha * 255).astype(np.uint8)]), mode="RGBA")


def gen_tileable_noise(sz=256) -> Image.Image:
    """Seamless 4D-torus-mapped OpenSimplex FBM noise for scrolling VFX beams & distortion shaders."""
    opensimplex.seed(2026)
    out = np.zeros((sz, sz), dtype=np.float32)
    freqs = [(2.0, 0.55), (4.0, 0.30), (8.0, 0.15)]
    coords = np.linspace(0, 2.0 * math.pi, sz, endpoint=False)
    for freq, amp in freqs:
        r = freq / (2.0 * math.pi)
        for j, ty in enumerate(coords):
            cz, cw = r * math.cos(ty), r * math.sin(ty)
            for i, tx in enumerate(coords):
                cx, cy = r * math.cos(tx), r * math.sin(tx)
                out[j, i] += amp * opensimplex.noise4(cx, cy, cz, cw)
    out = (out - out.min()) / max(1e-6, (out.max() - out.min()))
    img_u8 = (out * 255).astype(np.uint8)
    return Image.fromarray(np.dstack([img_u8, img_u8, img_u8, np.full_like(img_u8, 255)]), mode="RGBA")


def main():
    parser = argparse.ArgumentParser(description="Generate procedural papercraft VFX textures.")
    parser.add_argument("--out", default=DEFAULT_OUT, help="Output folder")
    args = parser.parse_args()

    print(f"Generating Papercraft VFX Textures -> {args.out}")
    save_rgba(os.path.join(args.out, "Tex_VFX_PaperTriangle.png"), gen_paper_triangle())
    save_rgba(os.path.join(args.out, "Tex_VFX_PaperStrip.png"), gen_paper_strip())
    save_rgba(os.path.join(args.out, "Tex_VFX_SparkleStar4.png"), gen_sparkle_star4())
    save_rgba(os.path.join(args.out, "Tex_VFX_CartoonPuff.png"), gen_cartoon_puff())
    save_rgba(os.path.join(args.out, "Tex_VFX_ShockRing.png"), gen_shock_ring())
    save_rgba(os.path.join(args.out, "Tex_VFX_SpeedStreak.png"), gen_speed_streak())
    save_rgba(os.path.join(args.out, "Tex_VFX_WindRibbon.png"), gen_wind_ribbon())
    save_rgba(os.path.join(args.out, "Tex_VFX_WaterRipple.png"), gen_water_ripple())
    save_rgba(os.path.join(args.out, "Tex_VFX_DropShadowRing.png"), gen_drop_shadow_ring())
    save_rgba(os.path.join(args.out, "Tex_VFX_TileableNoise.png"), gen_tileable_noise())
    print("Done!")


if __name__ == "__main__":
    main()
