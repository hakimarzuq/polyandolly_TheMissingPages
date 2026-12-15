"""
Extract the 8-frame (4x2) Tearaway papercraft wind gust spritesheet from the user-uploaded
reference sheet, strip the '01..08' numeric labels, align each frame cleanly inside a
1024x512 (256x256 per cell) RGBA sprite sheet with RGB edge dilation for halo-free URP rendering.
"""

import os
import sys
import cv2
import numpy as np
from PIL import Image

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DEFAULT_SRC = r"C:/Users/kurai/.gemini/antigravity/brain/2a9dd26e-9974-48ca-b0c4-8231d80a455b/.user_uploaded/media_1797146079448_d08e4ac5.png"
DEFAULT_DST = os.path.join(PROJECT_ROOT, "Assets", "Textures", "VFX", "Tex_VFX_WindSpellSheet.png")


def dilate_rgb_into_transparent(rgba: np.ndarray, iters: int = 6) -> np.ndarray:
    out = rgba.copy()
    mask = out[:, :, 3] > 6
    rgb = out[:, :, :3].copy()
    kernel = np.ones((3, 3), np.uint8)
    for _ in range(iters):
        dilated = cv2.dilate(rgb, kernel, iterations=1)
        rgb[~mask] = dilated[~mask]
        mask = cv2.dilate(mask.astype(np.uint8), kernel, iterations=1) > 0
    out[:, :, :3] = rgb
    return out


def extract_sheet(src_path: str = DEFAULT_SRC, dst_path: str = DEFAULT_DST) -> None:
    src = Image.open(src_path).convert("RGBA")
    arr = np.array(src, dtype=np.uint8)
    if arr.shape[0] != 576 or arr.shape[1] != 1024:
        raise RuntimeError(f"Expected 1024x576 source spritesheet, got {arr.shape[1]}x{arr.shape[0]}")

    cell_w, cell_h = 256, 256
    out = np.zeros((cell_h * 2, cell_w * 4, 4), dtype=np.uint8)

    # Ribbons live cleanly in local y=[60..210] (height 150px); numeric labels live in y=[240..275]
    crop_y_start = 60
    crop_y_end = 210
    crop_h = crop_y_end - crop_y_start
    dest_y_start = (cell_h - crop_h) // 2  # 53px padding top & bottom for safe rotation

    for r in range(2):
        src_row_y0 = r * 288
        dst_row_y0 = r * cell_h
        for c in range(4):
            src_x0 = c * 256
            dst_x0 = c * cell_w
            tile = arr[src_row_y0 + crop_y_start : src_row_y0 + crop_y_end, src_x0 : src_x0 + 256].copy()

            # Zero out negligible alpha noise at edges
            tile[tile[:, :, 3] <= 3] = 0
            out[dst_row_y0 + dest_y_start : dst_row_y0 + dest_y_start + crop_h, dst_x0 : dst_x0 + 256] = tile

    out = dilate_rgb_into_transparent(out, iters=6)
    os.makedirs(os.path.dirname(dst_path), exist_ok=True)
    Image.fromarray(out, mode="RGBA").save(dst_path)
    print(f"[extract_wind_spritesheet] Saved clean 4x2 sheet ({out.shape[1]}x{out.shape[0]}) -> {dst_path}")


if __name__ == "__main__":
    src = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_SRC
    dst = sys.argv[2] if len(sys.argv) > 2 else DEFAULT_DST
    extract_sheet(src, dst)
