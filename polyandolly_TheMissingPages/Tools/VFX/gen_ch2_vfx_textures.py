import math
import os
from PIL import Image, ImageDraw

OUT_DIR = r"f:\unity_ta\polyandolly_TheMissingPages\polyandolly_TheMissingPages\Assets\Textures\VFX"
os.makedirs(OUT_DIR, exist_ok=True)


def draw_thick_tapered_ribbon(draw, pts, widths, outline_col, fill_col, shade_col, scale=2):
    """Draw a cel-shaded cartoon ribbon with crisp dark ink outline, white body, and silver lower band."""
    if len(pts) < 2:
        return
    # Compute smooth normals and offset polygons
    n = len(pts)
    left_pts = []
    right_pts = []
    mid_low_pts = []
    for i in range(n):
        if i == 0:
            dx = pts[1][0] - pts[0][0]
            dy = pts[1][1] - pts[0][1]
        elif i == n - 1:
            dx = pts[-1][0] - pts[-2][0]
            dy = pts[-1][1] - pts[-2][1]
        else:
            dx = pts[i + 1][0] - pts[i - 1][0]
            dy = pts[i + 1][1] - pts[i - 1][1]
        length = math.hypot(dx, dy) or 1.0
        nx, ny = -dy / length, dx / length
        w = widths[i] * scale * 0.5
        px, py = pts[i][0] * scale, pts[i][1] * scale
        left_pts.append((px + nx * w, py + ny * w))
        right_pts.append((px - nx * w, py - ny * w))
        mid_low_pts.append((px - nx * (w * 0.12), py - ny * (w * 0.12)))

    out_poly = left_pts + list(reversed(right_pts))
    # Draw outer dark ink stroke via expanded polygon + circles
    ink_w = max(4.0, 4.2 * scale)
    ink_left = []
    ink_right = []
    for i in range(n):
        if i == 0:
            dx = pts[1][0] - pts[0][0]
            dy = pts[1][1] - pts[0][1]
        elif i == n - 1:
            dx = pts[-1][0] - pts[-2][0]
            dy = pts[-1][1] - pts[-2][1]
        else:
            dx = pts[i + 1][0] - pts[i - 1][0]
            dy = pts[i + 1][1] - pts[i - 1][1]
        length = math.hypot(dx, dy) or 1.0
        nx, ny = -dy / length, dx / length
        w = widths[i] * scale * 0.5 + ink_w
        px, py = pts[i][0] * scale, pts[i][1] * scale
        ink_left.append((px + nx * w, py + ny * w))
        ink_right.append((px - nx * w, py - ny * w))
    draw.polygon(ink_left + list(reversed(ink_right)), fill=outline_col)
    # Round endpoints of ink
    for idx in (0, -1):
        px, py = pts[idx][0] * scale, pts[idx][1] * scale
        r = widths[idx] * scale * 0.5 + ink_w
        draw.ellipse((px - r, py - r, px + r, py + r), fill=outline_col)

    # White main body
    draw.polygon(out_poly, fill=fill_col)
    for idx in (0, -1):
        px, py = pts[idx][0] * scale, pts[idx][1] * scale
        r = widths[idx] * scale * 0.5
        if r > 0.5:
            draw.ellipse((px - r, py - r, px + r, py + r), fill=fill_col)

    # Subtle silver lower half cel shade inside ribbon
    shade_poly = mid_low_pts + list(reversed(right_pts))
    draw.polygon(shade_poly, fill=shade_col)


def sample_cubic_bezier(p0, p1, p2, p3, steps=40):
    res = []
    for i in range(steps + 1):
        t = i / steps
        u = 1.0 - t
        x = (u**3) * p0[0] + 3 * (u**2) * t * p1[0] + 3 * u * (t**2) * p2[0] + (t**3) * p3[0]
        y = (u**3) * p0[1] + 3 * (u**2) * t * p1[1] + 3 * u * (t**2) * p2[1] + (t**3) * p3[1]
        res.append((x, y))
    return res


def sample_poly_spline(ctrl_pts, steps=80):
    """Evaluate Catmull-Rom spline through ctrl_pts."""
    if len(ctrl_pts) < 2:
        return ctrl_pts
    ext = [ctrl_pts[0]] + list(ctrl_pts) + [ctrl_pts[-1]]
    segs = len(ctrl_pts) - 1
    out = []
    for i in range(segs):
        p0, p1, p2, p3 = ext[i], ext[i + 1], ext[i + 2], ext[i + 3]
        sub = max(4, steps // segs)
        for j in range(sub + (1 if i == segs - 1 else 0)):
            t = j / sub
            t2 = t * t
            t3 = t2 * t
            x = 0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3)
            y = 0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)
            out.append((x, y))
    return out


def slice_polyline_and_widths(pts, widths, t_start, t_end):
    """Slice a parameterized ribbon from t_start to t_end (0..1) and taper ends."""
    n = len(pts)
    i0 = max(0, min(n - 2, int(round(t_start * (n - 1)))))
    i1 = max(i0 + 1, min(n - 1, int(round(t_end * (n - 1)))))
    sub_pts = pts[i0:i1 + 1]
    sub_w = []
    m = len(sub_pts)
    for k in range(m):
        local_t = k / max(1, m - 1)
        env = math.sin(math.pi * local_t) ** 0.55
        base_w = widths[i0 + k]
        sub_w.append(max(1.0, base_w * env))
    return sub_pts, sub_w


def build_wind_spell_sheet():
    # 5 cols x 2 rows = 10 frames, each 512x512 -> 2560x1024 RGBA
    frame_w, frame_h = 512, 512
    ss = 2  # 2x supersampling per tile
    cols, rows = 5, 2
    sheet = Image.new("RGBA", (frame_w * cols, frame_h * rows), (0, 0, 0, 0))

    ink = (30, 34, 40, 255)
    body = (244, 247, 252, 255)
    shade = (206, 214, 224, 255)

    # Full wind spell splines matching media_1797000052577_aab68ec7.jpg in 512x512 space:
    # 1. Top ribbon with prominent clockwise loop curl at top-center, sweeping out to top-right
    top_ctrl = [
        (36, 232),
        (110, 206),
        (205, 196),
        (246, 152),
        (218, 102),
        (168, 118),
        (170, 174),
        (238, 198),
        (325, 178),
        (405, 134),
    ]
    top_pts = sample_poly_spline(top_ctrl, 110)
    top_widths = [18.0 * (0.35 + 0.65 * math.sin(math.pi * (i / (len(top_pts) - 1))) ** 0.7) for i in range(len(top_pts))]

    # 2. Long main central sweep ribbon
    mid_ctrl = [
        (38, 256),
        (135, 248),
        (250, 274),
        (365, 286),
        (478, 248),
    ]
    mid_pts = sample_poly_spline(mid_ctrl, 100)
    mid_widths = [24.0 * (0.25 + 0.75 * math.sin(math.pi * (i / (len(mid_pts) - 1))) ** 0.65) for i in range(len(mid_pts))]

    # 3. Bottom downward curl / spiral hook ribbon
    bot_ctrl = [
        (42, 274),
        (125, 288),
        (195, 326),
        (225, 388),
        (206, 434),
        (165, 430),
        (160, 396),
        (188, 388),
    ]
    bot_pts = sample_poly_spline(bot_ctrl, 95)
    bot_widths = [18.5 * (0.28 + 0.72 * math.sin(math.pi * (i / (len(bot_pts) - 1))) ** 0.6) for i in range(len(bot_pts))]

    # 10 animation keyframes (t_start, t_end, x_shift, alpha) mimicking reference animation:
    # Grow left->right frames 0..4, detach & sweep-dissipate frames 5..9
    frame_params = [
        # (top_t0, top_t1, mid_t0, mid_t1, bot_t0, bot_t1, shift_x, fade)
        (0.00, 0.14, 0.00, 0.18, 0.00, 0.10, -18, 0.85),  # Frame 0: starter tips
        (0.00, 0.28, 0.00, 0.42, 0.00, 0.26, -12, 0.95),  # Frame 1: lengthening stems
        (0.04, 0.56, 0.04, 0.68, 0.04, 0.48, -6, 1.00),   # Frame 2: curl starts forming
        (0.02, 0.84, 0.02, 0.88, 0.02, 0.76, -2, 1.00),   # Frame 3: loop + hook developing
        (0.00, 1.00, 0.00, 1.00, 0.00, 1.00, 0, 1.00),    # Frame 4: HERO full wind spell!
        (0.28, 1.00, 0.24, 1.00, 0.28, 1.00, 8, 1.00),    # Frame 5: left stems break away
        (0.56, 1.00, 0.50, 1.00, 0.50, 1.00, 14, 0.96),   # Frame 6: upper sweep + hook travel right
        (0.74, 1.00, 0.68, 1.00, 0.65, 1.00, 18, 0.86),   # Frame 7: trailing wisps
        (0.84, 1.00, 0.80, 1.00, 0.76, 1.00, 22, 0.68),   # Frame 8: small fading flicks
        (0.90, 0.99, 0.88, 0.98, 0.84, 0.97, 24, 0.42),   # Frame 9: final subtle curl dissipate
    ]

    for idx, (t0, t1, m0, m1, b0, b1, sx, fade) in enumerate(frame_params):
        tile = Image.new("RGBA", (frame_w * ss, frame_h * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(tile)

        def shift(pts):
            return [(x + sx, y) for (x, y) in pts]

        # Bottom first, then mid, then top (clean overlap)
        b_p, b_w = slice_polyline_and_widths(shift(bot_pts), bot_widths, b0, b1)
        draw_thick_tapered_ribbon(d, b_p, b_w, ink, body, shade, scale=ss)

        m_p, m_w = slice_polyline_and_widths(shift(mid_pts), mid_widths, m0, m1)
        draw_thick_tapered_ribbon(d, m_p, m_w, ink, body, shade, scale=ss)

        t_p, t_w = slice_polyline_and_widths(shift(top_pts), top_widths, t0, t1)
        draw_thick_tapered_ribbon(d, t_p, t_w, ink, body, shade, scale=ss)

        tile_small = tile.resize((frame_w, frame_h), Image.Resampling.LANCZOS)
        if fade < 0.999:
            r, g, b, a = tile_small.split()
            a = a.point(lambda p: int(p * fade))
            tile_small = Image.merge("RGBA", (r, g, b, a))

        cx = (idx % cols) * frame_w
        cy = (idx // cols) * frame_h
        sheet.paste(tile_small, (cx, cy))

    out_path = os.path.join(OUT_DIR, "Tex_VFX_WindSpellSheet.png")
    sheet.save(out_path)
    print("Saved:", out_path)


def draw_puff_cluster(draw, cx, cy, lobes, shadow_col, main_col, ss=2):
    """Draw shaded outer cartoon cloud cluster matching media_1796999817074_5266dcfc.png."""
    # Bottom-left cel shadow pass
    for lx, ly, lr in lobes:
        x = (cx + lx - 5.5) * ss
        y = (cy + ly + 6.5) * ss
        r = lr * ss
        draw.ellipse((x - r, y - r, x + r, y + r), fill=shadow_col)
    # Bright light-grey pass shifted slightly up-right
    for lx, ly, lr in lobes:
        x = (cx + lx + 1.5) * ss
        y = (cy + ly - 2.0) * ss
        r = lr * ss
        draw.ellipse((x - r, y - r, x + r, y + r), fill=main_col)


def draw_jagged_core(draw, cx, cy, outer_r, inner_r, num_lobes, phase, col, ss=2):
    """Draw multi-lobed charcoal dark smoke core like media_1796999817074_5266dcfc.png."""
    # Core circle
    cr = inner_r * ss
    draw.ellipse((cx * ss - cr, cy * ss - cr, cx * ss + cr, cy * ss + cr), fill=col)
    for i in range(num_lobes):
        ang = phase + (2.0 * math.pi * i) / num_lobes
        dist = inner_r * (0.76 + 0.16 * math.sin(i * 2.7 + phase))
        r = (outer_r - inner_r) * (0.88 + 0.24 * math.cos(i * 1.9))
        lx = (cx + math.cos(ang) * dist) * ss
        ly = (cy + math.sin(ang) * dist) * ss
        draw.ellipse((lx - r * ss, ly - r * ss, lx + r * ss, ly + r * ss), fill=col)


def build_crash_cloud_sheet():
    # 4 cols x 2 rows = 8 frames, each 256x256 -> 1024x512 RGBA
    frame_w, frame_h = 256, 256
    ss = 2
    cols, rows = 4, 2
    sheet = Image.new("RGBA", (frame_w * cols, frame_h * rows), (0, 0, 0, 0))

    light_cloud = (232, 235, 236, 255)   # #E8EBEC
    shade_cloud = (196, 202, 205, 255)   # #C4CACD
    dark_core = (45, 55, 58, 255)        # #2D373A

    # 3 big outer puff groups arranged around center matching media_1796999817074_5266dcfc.png
    for f in range(8):
        tile = Image.new("RGBA", (frame_w * ss, frame_h * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(tile)
        t = f / 7.0  # 0..1

        # Expansion curve: rapid pop-out, hold hero frame around f=2..3, disperse f=4..7
        expand = 0.45 + 0.65 * (1.0 - (1.0 - t) ** 2)
        puff_scale = 0.68 + 0.48 * math.sin(min(1.0, t * 1.35) * math.pi * 0.65)
        if f >= 5:
            puff_scale *= max(0.35, 1.0 - (f - 4) * 0.22)
        fade = 1.0 if f <= 5 else (0.72 if f == 6 else 0.40)

        cx, cy = 128.0, 128.0

        # 3 cluster anchors: Top-Right (-48 deg), Bottom-Right (+72 deg), Mid-Left (174 deg)
        cluster_specs = [
            (-math.radians(48), [(-20, -16, 25), (10, -25, 28), (28, -5, 22)]),
            (math.radians(72),  [(-16, 14, 24), (16, 18, 26), (27, -7, 20)]),
            (math.radians(174), [(-21, -12, 26), (-25, 18, 22), (5, -21, 19)]),
        ]

        for base_ang, sub_lobes in cluster_specs:
            dist = 48.0 * expand
            gx = cx + math.cos(base_ang) * dist
            gy = cy + math.sin(base_ang) * dist
            scaled_lobes = [(lx * puff_scale, ly * puff_scale, lr * puff_scale) for (lx, ly, lr) in sub_lobes]
            draw_puff_cluster(d, gx, gy, scaled_lobes, shade_cloud, light_cloud, ss=ss)

        # 2 small flying satellite cloud droplets between gaps
        for d_ang, d_dist, dr in [(-math.radians(118), 76.0 * expand, 12.5 * puff_scale),
                                  (-math.radians(2), 74.0 * expand, 10.5 * puff_scale)]:
            sx = cx + math.cos(d_ang) * d_dist
            sy = cy + math.sin(d_ang) * d_dist
            draw_puff_cluster(d, sx, sy, [(0, 0, dr)], shade_cloud, light_cloud, ss=ss)

        # Inner dark charcoal core (shrinks & fragments after frame 4)
        if f <= 6:
            core_factor = 1.02 if f in (1, 2, 3) else (0.70 if f == 0 else max(0.25, 1.0 - (f - 3) * 0.28))
            draw_jagged_core(
                d, cx, cy,
                outer_r=43.0 * core_factor,
                inner_r=29.0 * core_factor,
                num_lobes=12,
                phase=f * 0.25,
                col=dark_core,
                ss=ss,
            )

        tile_small = tile.resize((frame_w, frame_h), Image.Resampling.LANCZOS)
        if fade < 0.999:
            r, g, b, a = tile_small.split()
            a = a.point(lambda p: int(p * fade))
            tile_small = Image.merge("RGBA", (r, g, b, a))

        col_idx = f % cols
        row_idx = f // cols
        sheet.paste(tile_small, (col_idx * frame_w, row_idx * frame_h))

    out_path = os.path.join(OUT_DIR, "Tex_VFX_CartoonCrashCloud.png")
    sheet.save(out_path)
    print("Saved:", out_path)


if __name__ == "__main__":
    build_wind_spell_sheet()
    build_crash_cloud_sheet()
