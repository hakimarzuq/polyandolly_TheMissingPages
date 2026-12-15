"""Generate procedural swirling brown desert wind-ring RGBA texture (512x512).

Output: Assets/TearawayCanyonKit/Textures/Tex_Ch3_WindRingStreak.png
Pure numpy + zlib/struct PNG writer (zero external dependency requirements).
"""
import os
import struct
import zlib
import numpy as np

OUT_PATH = r"D:\Adli\Dev\Games\polyandolly_TheMissingPages\polyandolly_TheMissingPages\Assets\TearawayCanyonKit\Textures\Tex_Ch3_WindRingStreak.png"
SIZE = 512


def write_png_rgba(path: str, rgba: np.ndarray) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    h, w, _ = rgba.shape
    raw = b"".join(b"\x00" + rgba[y].tobytes() for y in range(h))

    def chunk(ctype: bytes, data: bytes) -> bytes:
        return struct.pack(">I", len(data)) + ctype + data + struct.pack(">I", zlib.crc32(ctype + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)
    print(f"WROTE {os.path.basename(path)} ({w}x{h}, {len(png)}B)")


def main() -> None:
    yy, xx = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
    nx = (xx / (SIZE - 1)) * 2.0 - 1.0
    ny = (yy / (SIZE - 1)) * 2.0 - 1.0
    r = np.sqrt(nx * nx + ny * ny)
    theta = np.arctan2(ny, nx)  # -pi..pi

    # Swirling radial band (r = 0.62 .. 0.98) with feathery inner/outer wind edges
    outer_env = np.clip((0.99 - r) / 0.14, 0.0, 1.0)
    outer_env = outer_env * outer_env * (3.0 - 2.0 * outer_env)
    inner_env = np.clip((r - 0.56) / 0.22, 0.0, 1.0)
    inner_env = inner_env * inner_env * (3.0 - 2.0 * inner_env)
    ring_env = outer_env * inner_env

    # Layered spiral wind ribbons (integer angular frequencies -> seamless 360 deg!)
    swirl1 = 0.5 + 0.5 * np.sin(theta * 5.0 + r * 14.0)
    swirl2 = 0.5 + 0.5 * np.sin(theta * 9.0 - r * 22.0 + 1.4)
    swirl3 = 0.5 + 0.5 * np.cos(theta * 3.0 + r * 9.0 - 0.8)
    bands = 0.45 * (swirl1 ** 1.4) + 0.35 * (swirl2 ** 1.8) + 0.20 * swirl3

    # Leading gust ridge right near r=0.88 for unmistakable "WUSHH!" shock front
    front = np.exp(-((r - 0.86) / 0.065) ** 2) * (0.68 + 0.32 * np.sin(theta * 7.0 + r * 10.0))

    # Subtle sand grain speckle
    rng = np.random.default_rng(3031)
    grain = rng.uniform(0.88, 1.12, (SIZE, SIZE)).astype(np.float32)

    alpha = np.clip((ring_env * (0.28 + 0.85 * bands) + front * 0.62) * grain, 0.0, 0.96)
    alpha[r > 0.99] = 0.0
    alpha[r < 0.54] = 0.0

    # Rich earthy desert brown -> warm sand-ochre highlights on leading streaks
    dark_brown = np.array([0.41, 0.24, 0.13], dtype=np.float32)
    mid_brown = np.array([0.62, 0.39, 0.22], dtype=np.float32)
    sand_hi = np.array([0.84, 0.60, 0.35], dtype=np.float32)

    t_mid = np.clip(bands * 1.15, 0.0, 1.0)[..., None]
    t_hi = np.clip(front * 0.95 + (bands ** 2) * 0.35, 0.0, 1.0)[..., None]
    rgb = dark_brown * (1.0 - t_mid) + mid_brown * t_mid
    rgb = rgb * (1.0 - t_hi * 0.65) + sand_hi * (t_hi * 0.65)
    rgb = np.clip(rgb * grain[..., None], 0.0, 1.0)

    rgba = np.zeros((SIZE, SIZE, 4), dtype=np.uint8)
    rgba[..., :3] = (rgb * 255.0).astype(np.uint8)
    rgba[..., 3] = (alpha * 255.0).astype(np.uint8)
    write_png_rgba(OUT_PATH, rgba)


if __name__ == "__main__":
    main()
