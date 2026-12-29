"""Generate original Poly & Olly Storybook Papercraft UI prompt/button PNGs
and simplified Materi-style Blueprint Chalkboard PNGs for Chapter 4 & Chapter 5.

Uses 2x supersampling with LANCZOS downsampling so paper edges, geometric diagrams,
crumpled facets, dashed stitching, and masking tape look crisp at @2x / 1024px.
"""

import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter, ImageFont

REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
UI_HUD_DIR = os.path.join(REPO_ROOT, "Assets", "Resources", "UI", "TearawayUI", "InGameHUD")
UI_DIALOG_DIR = os.path.join(REPO_ROOT, "Assets", "Resources", "UI", "TearawayUI", "TutorialDialog")
CH4_BOARD_DIR = os.path.join(REPO_ROOT, "Assets", "Assets", "Textures", "Chapter4", "Chalkboard")
CH5_BOARD_DIR = os.path.join(REPO_ROOT, "Assets", "Assets", "Textures", "Chapter5")

FONT_BOLD = r"C:\Windows\Fonts\trebucbd.ttf"
FONT_REG = r"C:\Windows\Fonts\trebuc.ttf"
FONT_SEGOE_BOLD = r"C:\Windows\Fonts\segoeuib.ttf"


def load_font(size, bold=True, fallback_segoe=False):
    path = (FONT_SEGOE_BOLD if fallback_segoe else (FONT_BOLD if bold else FONT_REG))
    if not os.path.exists(path):
        path = FONT_BOLD if os.path.exists(FONT_BOLD) else r"C:\Windows\Fonts\arialbd.ttf"
    return ImageFont.truetype(path, size)


def ensure_dirs():
    for d in (UI_HUD_DIR, UI_DIALOG_DIR, CH4_BOARD_DIR, CH5_BOARD_DIR):
        os.makedirs(d, exist_ok=True)


def blend_color(c1, c2, t):
    return tuple(int(c1[i] + (c2[i] - c1[i]) * t) for i in range(len(c1)))


def add_paper_facets(img, seed=42, intensity=12, cell_step=90):
    """Overlay subtle low-poly crumpled papercraft facets onto an RGBA or RGB image."""
    w, h = img.size
    rng = random.Random(seed)
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    odraw = ImageDraw.Draw(overlay)

    cols = max(3, w // cell_step + 2)
    rows = max(3, h // cell_step + 2)
    pts = []
    for r in range(rows):
        row_pts = []
        for c in range(cols):
            jx = rng.randint(-cell_step // 3, cell_step // 3) if 0 < c < cols - 1 else 0
            jy = rng.randint(-cell_step // 3, cell_step // 3) if 0 < r < rows - 1 else 0
            px = int(c * w / (cols - 1)) + jx
            py = int(r * h / (rows - 1)) + jy
            row_pts.append((px, py))
        pts.append(row_pts)

    for r in range(rows - 1):
        for c in range(cols - 1):
            p00 = pts[r][c]
            p10 = pts[r][c + 1]
            p01 = pts[r + 1][c]
            p11 = pts[r + 1][c + 1]
            for tri in ((p00, p10, p11), (p00, p11, p01)):
                d = rng.randint(-intensity, intensity)
                col = (255, 255, 255, d) if d > 0 else (10, 15, 25, -d)
                odraw.polygon(tri, fill=col)

    base = img.convert("RGBA")
    out = Image.alpha_composite(base, overlay)
    return out if img.mode == "RGBA" else out.convert("RGB")


def draw_rounded_shadow(canvas, bbox, radius, blur=10, offset=(0, 6), shadow_col=(28, 18, 10, 75)):
    w, h = canvas.size
    sh = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    x0, y0, x1, y1 = bbox
    ox, oy = offset
    sd.rounded_rectangle((x0 + ox, y0 + oy, x1 + ox, y1 + oy), radius=radius, fill=shadow_col)
    sh = sh.filter(ImageFilter.GaussianBlur(blur))
    return Image.alpha_composite(canvas, sh)


def draw_masking_tape(canvas, cx, cy, length=110, width=32, angle_deg=-16):
    """Draw semi-transparent cream paper masking tape with notched ends."""
    tw, th = length + 20, width + 20
    tape = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    td = ImageDraw.Draw(tape)
    x0, y0, x1, y1 = 10, 10, 10 + length, 10 + width
    td.polygon(
        [
            (x0 + 4, y0),
            (x1 - 3, y0 + 2),
            (x1, y0 + width // 2),
            (x1 - 4, y1),
            (x0 + 2, y1 - 1),
            (x0, y0 + width // 2),
        ],
        fill=(242, 234, 208, 210),
        outline=(210, 198, 168, 180),
    )
    rot = tape.rotate(angle_deg, resample=Image.Resampling.BICUBIC, expand=True)
    rw, rh = rot.size
    canvas.alpha_composite(rot, (int(cx - rw // 2), int(cy - rh // 2)))


def draw_dashed_rounded_rect(draw, bbox, radius, color, width=3, dash=14, gap=10):
    x0, y0, x1, y1 = [int(v) for v in bbox]
    # Top and bottom edges
    for y in (y0, y1):
        x = x0 + radius
        while x < x1 - radius:
            ex = min(x + dash, x1 - radius)
            draw.line([(x, y), (ex, y)], fill=color, width=width)
            x += dash + gap
    # Left and right edges
    for x in (x0, x1):
        y = y0 + radius
        while y < y1 - radius:
            ey = min(y + dash, y1 - radius)
            draw.line([(x, y), (x, ey)], fill=color, width=width)
            y += dash + gap


# =====================================================================
# 1. ORIGINAL STORYBOOK KEYCAP + BOOKMARK TAG + CRAFT BUTTON PNGS (@2x)
# =====================================================================

def make_keycap_stamp(filename, base_rgb, lip_rgb, top_hi_rgb, seed=10):
    """128x128 (from 256x256 SSAA): rounded-square Origami Keycap Stamp with crisp die-cut rim."""
    S = 256
    canvas = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    canvas = draw_rounded_shadow(canvas, (22, 20, S - 22, S - 24), radius=46, blur=12, offset=(0, 8), shadow_col=(24, 16, 10, 90))
    d = ImageDraw.Draw(canvas)

    # Thick die-cut white cream sticker backing
    d.rounded_rectangle((18, 16, S - 18, S - 18), radius=48, fill=(250, 246, 238, 255), outline=(218, 206, 186, 255), width=4)

    # Bottom 3D folded lip
    d.rounded_rectangle((30, 34, S - 30, S - 30), radius=36, fill=lip_rgb + (255,))

    # Textured paper face
    face = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    fd = ImageDraw.Draw(face)
    fd.rounded_rectangle((30, 28, S - 30, S - 42), radius=36, fill=base_rgb + (255,))
    face = add_paper_facets(face, seed=seed, intensity=10, cell_step=64)
    # Clip facets inside rounded face mask
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle((30, 28, S - 30, S - 42), radius=36, fill=255)
    face_clipped = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    face_clipped.paste(face, (0, 0), mask)
    canvas = Image.alpha_composite(canvas, face_clipped)

    d = ImageDraw.Draw(canvas)
    # Top subtle sheen bevel line
    d.rounded_rectangle((46, 36, S - 46, 44), radius=4, fill=top_hi_rgb + (130,))
    # Fine inner stitch edge
    d.rounded_rectangle((36, 34, S - 36, S - 48), radius=30, outline=(255, 255, 255, 85), width=3)

    out = canvas.resize((128, 128), Image.Resampling.LANCZOS)
    out.save(os.path.join(UI_HUD_DIR, filename))


def make_action_tag_strip(filename, out_dir, bg_rgb, back_rgb, stitch_rgb, has_tape=True, size=(480, 128), seed=21):
    """Original Storybook Stitched Bookmark Tag strip (no hexagon, no jagged Tearaway aura)."""
    W, H = size[0] * 2, size[1] * 2
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    # Kraft cardboard drop backing offset slightly down-right
    canvas = draw_rounded_shadow(canvas, (20, 24, W - 24, H - 22), radius=42, blur=12, offset=(4, 10), shadow_col=(24, 16, 10, 80))
    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle((22, 26, W - 16, H - 14), radius=42, fill=back_rgb + (255,))

    # Textured front card strip
    front = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(front).rounded_rectangle((16, 18, W - 26, H - 24), radius=42, fill=bg_rgb + (255,))
    front = add_paper_facets(front, seed=seed, intensity=8, cell_step=76)
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle((16, 18, W - 26, H - 24), radius=42, fill=255)
    front_clipped = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    front_clipped.paste(front, (0, 0), mask)
    canvas = Image.alpha_composite(canvas, front_clipped)

    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle((16, 18, W - 26, H - 24), radius=42, outline=back_rgb + (210,), width=4)
    draw_dashed_rounded_rect(d, (32, 32, W - 42, H - 38), radius=28, color=stitch_rgb + (165,), width=3, dash=16, gap=12)

    if has_tape:
        draw_masking_tape(canvas, W - 92, 30, length=88, width=26, angle_deg=-24)

    out = canvas.resize(size, Image.Resampling.LANCZOS)
    out.save(os.path.join(out_dir, filename))


def make_craft_push_button(filename, base_rgb, lip_rgb, seed=31):
    """440x128 Rounded Cardstock Push Button matching Settings & PauseMenu Craft family."""
    W, H = 880, 256
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    canvas = draw_rounded_shadow(canvas, (24, 24, W - 24, H - 28), radius=46, blur=14, offset=(0, 10), shadow_col=(24, 16, 10, 88))
    d = ImageDraw.Draw(canvas)

    # Cream white cut-paper outline sticker card
    d.rounded_rectangle((18, 18, W - 18, H - 20), radius=48, fill=(250, 246, 238, 255), outline=(224, 212, 194, 255), width=4)
    # 3D folded lower lip
    d.rounded_rectangle((32, 42, W - 32, H - 34), radius=36, fill=lip_rgb + (255,))

    # Paper textured body
    body = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(body).rounded_rectangle((32, 32, W - 32, H - 48), radius=36, fill=base_rgb + (255,))
    body = add_paper_facets(body, seed=seed, intensity=9, cell_step=80)
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle((32, 32, W - 32, H - 48), radius=36, fill=255)
    body_clipped = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    body_clipped.paste(body, (0, 0), mask)
    canvas = Image.alpha_composite(canvas, body_clipped)

    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle((56, 44, W - 56, 52), radius=4, fill=(255, 255, 255, 110))
    draw_dashed_rounded_rect(d, (44, 42, W - 44, H - 58), radius=26, color=(255, 255, 255, 115), width=3, dash=18, gap=14)

    out = canvas.resize((440, 128), Image.Resampling.LANCZOS)
    out.save(os.path.join(UI_HUD_DIR, filename))


# =====================================================================
# 2. CHAPTER 4 & 5 CHALKBOARD COMMON ASSETS + BLUEPRINT DIAGRAMS
# =====================================================================

def make_board_kraft_backing():
    """512x512 Warm Kraft Hardcover backing with vertical corrugated paper ribs."""
    S = 512
    img = Image.new("RGBA", (S, S), (168, 126, 86, 255))
    d = ImageDraw.Draw(img)
    for x in range(0, S, 16):
        d.line([(x, 0), (x, S)], fill=(154, 112, 74, 255), width=3)
        d.line([(x + 4, 0), (x + 4, S)], fill=(180, 138, 98, 255), width=2)
    img = add_paper_facets(img, seed=105, intensity=7, cell_step=70)
    img.convert("RGB").save(os.path.join(CH4_BOARD_DIR, "Tex_Board_KraftBacking.png"))


def make_board_right_note_card():
    """768x1024 Cream crumpled note card pinned with tape for right-column Q&A on chalkboards."""
    W, H = 768, 1024
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    canvas = draw_rounded_shadow(canvas, (30, 38, W - 30, H - 30), radius=34, blur=14, offset=(6, 12), shadow_col=(36, 22, 12, 115))

    # Cream card background
    card = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(card).rounded_rectangle((28, 36, W - 28, H - 28), radius=34, fill=(250, 245, 234, 255))
    card = add_paper_facets(card, seed=204, intensity=6, cell_step=90)
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle((28, 36, W - 28, H - 28), radius=34, fill=255)
    card_clipped = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    card_clipped.paste(card, (0, 0), mask)
    canvas = Image.alpha_composite(canvas, card_clipped)

    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle((28, 36, W - 28, H - 28), radius=34, outline=(206, 188, 158, 255), width=4)

    # Top header ribbon band (Warm Amber / Ochre bookmark)
    d.rounded_rectangle((56, 74, W - 56, 224), radius=24, fill=(246, 228, 182, 255), outline=(218, 186, 116, 255), width=3)
    draw_dashed_rounded_rect(d, (46, 248, W - 46, H - 54), radius=22, color=(188, 166, 136, 145), width=3, dash=14, gap=10)

    # Dog-ear fold effect at bottom-right
    d.polygon([(W - 88, H - 28), (W - 28, H - 88), (W - 28, H - 28)], fill=(214, 198, 172, 255))
    d.polygon([(W - 88, H - 28), (W - 88, H - 88), (W - 28, H - 88)], fill=(230, 218, 194, 255))

    # Top masking tape strips holding the note sheet
    draw_masking_tape(canvas, 132, 46, length=128, width=34, angle_deg=-26)
    draw_masking_tape(canvas, W - 132, 46, length=128, width=34, angle_deg=26)

    canvas.save(os.path.join(CH4_BOARD_DIR, "Tex_Board_RightNoteCard.png"))


def make_ch4_right_note_card():
    """768x1024 Cream right-side card for Chapter 4: Header + DIKETAHUI section + bottom JAWABAN KAMU box."""
    W, H = 768, 1024
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    canvas = draw_rounded_shadow(canvas, (30, 38, W - 30, H - 30), radius=34, blur=14, offset=(6, 12), shadow_col=(36, 22, 12, 115))

    card = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(card).rounded_rectangle((28, 36, W - 28, H - 28), radius=34, fill=(250, 245, 234, 255))
    card = add_paper_facets(card, seed=214, intensity=6, cell_step=90)
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle((28, 36, W - 28, H - 28), radius=34, fill=255)
    card_clipped = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    card_clipped.paste(card, (0, 0), mask)
    canvas = Image.alpha_composite(canvas, card_clipped)

    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle((28, 36, W - 28, H - 28), radius=34, outline=(206, 188, 158, 255), width=4)

    # Top header ribbon band (Warm Amber / Ochre bookmark)
    d.rounded_rectangle((56, 74, W - 56, 224), radius=24, fill=(246, 228, 182, 255), outline=(218, 186, 116, 255), width=3)

    # Upper-Middle Section: DIKETAHUI dashed card
    draw_dashed_rounded_rect(d, (50, 258, W - 50, 578), radius=22, color=(188, 166, 136, 165), width=3, dash=14, gap=10)
    d.polygon([(66, 238), (272, 238), (294, 263), (272, 288), (66, 288)],
              fill=(218, 114, 24, 255), outline=(170, 80, 10, 255))
    f_tag = load_font(26, bold=True)
    bb_d = d.textbbox((0, 0), "DIKETAHUI", font=f_tag)
    d.text((88, 263 - (bb_d[3] - bb_d[1]) // 2 - bb_d[1]), "DIKETAHUI", font=f_tag, fill=(255, 252, 245, 255))

    # Lower Section: JAWABAN KAMU (moved from under Blueprint to Right Panel!)
    ax0, ay0, ax1, ay1 = 50, 616, W - 50, 964
    d.rounded_rectangle((ax0 + 4, ay0 + 6, ax1 + 4, ay1 + 6), radius=24, fill=(36, 22, 12, 50))
    d.rounded_rectangle((ax0, ay0, ax1, ay1), radius=24, fill=(235, 244, 254, 255), outline=(140, 182, 224, 255), width=4)

    # Cobalt JAWABAN KAMU bookmark header
    d.polygon([(ax0 + 22, ay0 - 24), (ax0 + 344, ay0 - 24), (ax0 + 368, ay0 + 3), (ax0 + 344, ay0 + 30), (ax0 + 22, ay0 + 30)],
              fill=(24, 96, 174, 255), outline=(14, 62, 122, 255))
    f_ans_lbl = load_font(28, bold=True)
    bb_a = d.textbbox((0, 0), "JAWABAN KAMU", font=f_ans_lbl)
    d.text((ax0 + 40, ay0 + 3 - (bb_a[3] - bb_a[1]) // 2 - bb_a[1]), "JAWABAN KAMU", font=f_ans_lbl, fill=(255, 252, 245, 255))

    # White centered input box (digits go at center (282, 762) in 768x1024; unit goes beside at (596, 762))
    bx0, by0, bx1, by1 = 76, 694, 488, 830
    d.rounded_rectangle((bx0, by0, bx1, by1), radius=18, fill=(255, 255, 255, 255), outline=(42, 118, 200, 255), width=5)

    f_sub = load_font(24, bold=False)
    hint_s = "Isi lewat Keypad lantai"
    bb_h = d.textbbox((0, 0), hint_s, font=f_sub)
    d.text(((ax0 + ax1) // 2 - (bb_h[2] - bb_h[0]) // 2 - bb_h[0], 878), hint_s, font=f_sub, fill=(68, 92, 126, 255))

    # Dog-ear fold effect at bottom-right
    d.polygon([(W - 88, H - 28), (W - 28, H - 88), (W - 28, H - 28)], fill=(214, 198, 172, 255))
    d.polygon([(W - 88, H - 28), (W - 88, H - 88), (W - 28, H - 88)], fill=(230, 218, 194, 255))

    # Top masking tape strips
    draw_masking_tape(canvas, 132, 46, length=128, width=34, angle_deg=-26)
    draw_masking_tape(canvas, W - 132, 46, length=128, width=34, angle_deg=26)

    canvas.save(os.path.join(CH4_BOARD_DIR, "Tex_Ch4_RightNoteCard.png"))


# =====================================================================
# 3. SIMPLIFIED MATERI BLUEPRINT GENERATOR (2048x2048 -> 1024x1024)
# =====================================================================

def draw_label_pill(draw, cx, cy, text, font, bg=(12, 42, 88), border=(245, 206, 70), txt_col=(255, 252, 244), pad_x=28, pad_y=14):
    bbox = draw.textbbox((0, 0), text, font=font)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    w, h = tw + pad_x * 2, th + pad_y * 2 + 4
    r = (cx - w // 2, cy - h // 2, cx + w // 2, cy + h // 2)
    # Soft drop shadow
    draw.rounded_rectangle((r[0] + 4, r[1] + 6, r[2] + 4, r[3] + 6), radius=18, fill=(8, 22, 46, 150))
    draw.rounded_rectangle(r, radius=18, fill=bg + (255,), outline=border + (255,), width=4)
    tx = cx - tw // 2 - bbox[0]
    ty = cy - th // 2 - bbox[1]
    draw.text((tx, ty), text, font=font, fill=txt_col + (255,))


def draw_dashed_line(draw, p0, p1, color, width=6, dash=26, gap=18):
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    dist = math.hypot(dx, dy)
    if dist < 1:
        return
    ux, uy = dx / dist, dy / dist
    cur = 0.0
    while cur < dist:
        nxt = min(cur + dash, dist)
        draw.line(
            [(p0[0] + ux * cur, p0[1] + uy * cur), (p0[0] + ux * nxt, p0[1] + uy * nxt)],
            fill=color,
            width=width,
        )
        cur += dash + gap


def draw_right_angle_mark(draw, corner, dir_x, dir_y, size=54, color=(245, 206, 70, 255), width=7):
    cx, cy = corner
    p1 = (cx + dir_x * size, cy)
    p2 = (cx + dir_x * size, cy + dir_y * size)
    p3 = (cx, cy + dir_y * size)
    draw.line([p1, p2, p3], fill=color, width=width)


def create_materi_blueprint_base(title_text, diagram_fn, formula_tag, formula_text, has_answer_box=True, unit_label="m", side_chip_text=None, seed=500):
    """Build a crisp 2048x2048 -> 1024x1024 Materi-style Polaroid Blueprint card.
    Coordinates match Unity BlueprintQuad + BlueprintAnswerText offset (0.228, -0.281) -> (1491, 1599) in 2048px!
    """
    S = 2048
    canvas = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    canvas = draw_rounded_shadow(canvas, (36, 40, S - 36, S - 34), radius=48, blur=20, offset=(8, 16), shadow_col=(28, 18, 10, 115))

    # White-Cream Polaroid Paper Mat
    mat = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(mat).rounded_rectangle((32, 34, S - 32, S - 32), radius=44, fill=(250, 246, 238, 255))
    mat = add_paper_facets(mat, seed=seed, intensity=5, cell_step=180)
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle((32, 34, S - 32, S - 32), radius=44, fill=255)
    mat_clipped = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    mat_clipped.paste(mat, (0, 0), mask)
    canvas = Image.alpha_composite(canvas, mat_clipped)

    d = ImageDraw.Draw(canvas)
    d.rounded_rectangle((32, 34, S - 32, S - 32), radius=44, outline=(214, 200, 176, 255), width=6)

    # Blueprint Blue Inner Panel (Cobalt Grid #155BB5)
    bp_box = (96, 178, S - 96, 1430)
    bp_w = bp_box[2] - bp_box[0]
    bp_h = bp_box[3] - bp_box[1]
    bp = Image.new("RGBA", (bp_w, bp_h), (21, 91, 181, 255))
    bp = add_paper_facets(bp, seed=seed + 7, intensity=13, cell_step=160)

    # Composite subtle translucent blueprint grid onto an overlay so alpha=255 stays intact on bp
    grid_layer = Image.new("RGBA", (bp_w, bp_h), (0, 0, 0, 0))
    gld = ImageDraw.Draw(grid_layer)
    grid_step = 136
    for gx in range(grid_step // 2, bp_w, grid_step):
        gld.line([(gx, 0), (gx, bp_h)], fill=(125, 182, 242, 68), width=5)
    for gy in range(grid_step // 2, bp_h, grid_step):
        gld.line([(0, gy), (bp_w, gy)], fill=(125, 182, 242, 68), width=5)
    # Inner margin hairline & corner grommets
    gld.rectangle((24, 24, bp_w - 24, bp_h - 24), outline=(148, 200, 248, 115), width=4)
    for cx, cy in ((50, 50), (bp_w - 50, 50), (50, bp_h - 50), (bp_w - 50, bp_h - 50)):
        gld.ellipse((cx - 10, cy - 10, cx + 10, cy + 10), outline=(185, 225, 255, 175), width=4)
    bp = Image.alpha_composite(bp, grid_layer)
    bpd = ImageDraw.Draw(bp)

    # Draw geometric diagram cleanly on bp
    diagram_fn(bp, bpd, bp_w, bp_h)
    canvas.alpha_composite(bp, (bp_box[0], bp_box[1]))

    # Masking tape corners on blueprint frame
    draw_masking_tape(canvas, 170, 1410, length=180, width=48, angle_deg=-8)
    draw_masking_tape(canvas, S - 170, 1410, length=180, width=48, angle_deg=8)

    # Top Taped Title Label
    f_title = load_font(62, bold=True)
    tb = d.textbbox((0, 0), title_text, font=f_title)
    tw, th = tb[2] - tb[0], tb[3] - tb[1]
    pad_t = 90
    tx0, tx1 = S // 2 - tw // 2 - pad_t, S // 2 + tw // 2 + pad_t
    ty0, ty1 = 56, 174
    d.rounded_rectangle((tx0 + 6, ty0 + 8, tx1 + 6, ty1 + 8), radius=24, fill=(36, 22, 12, 65))
    d.rounded_rectangle((tx0, ty0, tx1, ty1), radius=24, fill=(247, 238, 215, 255), outline=(212, 195, 162, 255), width=5)
    d.text((S // 2 - tw // 2 - tb[0], (ty0 + ty1) // 2 - th // 2 - tb[1]), title_text, font=f_title, fill=(36, 25, 18, 255))
    draw_masking_tape(canvas, S // 2, 54, length=170, width=46, angle_deg=-4)

    # Bottom Section: Formula Card (+ Answer Box or Full-Width Enlarged Formula for Ch4 Redesign)
    f_tag = load_font(44, bold=True)
    f_formula = load_font(92, bold=True)
    f_ans_lbl = load_font(40, bold=True)
    f_unit = load_font(46, bold=True)

    if has_answer_box:
        # Ch4 Redesigned Full-Width Enlarged Formula Card (Answer Box moved to Right Panel!)
        fx0, fy0, fx1, fy1 = 96, 1492, S - 96, 1952
        d.rounded_rectangle((fx0 + 6, fy0 + 8, fx1 + 6, fy1 + 8), radius=28, fill=(40, 26, 14, 55))
        d.rounded_rectangle((fx0, fy0, fx1, fy1), radius=28, fill=(250, 238, 200, 255), outline=(224, 198, 140, 255), width=5)

        tb_tag = d.textbbox((0, 0), formula_tag, font=f_tag)
        tag_right = max(fx0 + 480, fx0 + (tb_tag[2] - tb_tag[0]) + 130)
        d.polygon([(fx0 + 28, fy0 - 24), (tag_right, fy0 - 24), (tag_right + 34, fy0 + 22), (tag_right, fy0 + 68), (fx0 + 28, fy0 + 68)],
                  fill=(218, 114, 24, 255), outline=(170, 80, 10, 255))
        d.text((fx0 + 58, fy0 + 22 - (tb_tag[3] - tb_tag[1]) // 2 - tb_tag[1]), formula_tag, font=f_tag, fill=(255, 252, 245, 255))

        ix0, iy0, ix1, iy1 = fx0 + 36, fy0 + 94, fx1 - 36, fy1 - 40
        d.rounded_rectangle((ix0, iy0, ix1, iy1), radius=22, fill=(255, 253, 248, 255), outline=(228, 214, 180, 255), width=5)

        lines = [ln.strip() for ln in formula_text.split("\n") if ln.strip()]
        if len(lines) == 1:
            line = lines[0]
            f_used = f_formula
            for sz in (92, 82, 72, 62, 54):
                f_test = load_font(sz, bold=True)
                bb = d.textbbox((0, 0), line, font=f_test)
                if (bb[2] - bb[0]) <= (ix1 - ix0 - 80):
                    f_used = f_test
                    break
            bb = d.textbbox((0, 0), line, font=f_used)
            d.text(((ix0 + ix1) // 2 - (bb[2] - bb[0]) // 2 - bb[0], (iy0 + iy1) // 2 - (bb[3] - bb[1]) // 2 - bb[1]),
                   line, font=f_used, fill=(18, 44, 92, 255))
        else:
            f_main = load_font(68, bold=True)
            for sz in (68, 60, 52):
                f_test = load_font(sz, bold=True)
                bb = d.textbbox((0, 0), lines[0], font=f_test)
                if (bb[2] - bb[0]) <= (ix1 - ix0 - 80):
                    f_main = f_test
                    break
            f_sub_f = load_font(48, bold=True)
            for sz in (48, 42, 38):
                f_test = load_font(sz, bold=True)
                bb = d.textbbox((0, 0), lines[1], font=f_test)
                if (bb[2] - bb[0]) <= (ix1 - ix0 - 80):
                    f_sub_f = f_test
                    break
            bb1 = d.textbbox((0, 0), lines[0], font=f_main)
            bb2 = d.textbbox((0, 0), lines[1], font=f_sub_f)
            h1, h2 = bb1[3] - bb1[1], bb2[3] - bb2[1]
            gap = 28
            top_y = (iy0 + iy1) // 2 - (h1 + gap + h2) // 2
            d.text(((ix0 + ix1) // 2 - (bb1[2] - bb1[0]) // 2 - bb1[0], top_y - bb1[1]),
                   lines[0], font=f_main, fill=(18, 44, 92, 255))
            d.text(((ix0 + ix1) // 2 - (bb2[2] - bb2[0]) // 2 - bb2[0], top_y + h1 + gap - bb2[1]),
                   lines[1], font=f_sub_f, fill=(52, 76, 118, 255))
    else:
        # Ch 5 Mode: Wide Formula Card (left 62%) + Side Symbol Chip Card (right 35%)
        fx0, fy0, fx1, fy1 = 96, 1498, 1290, 1950
        d.rounded_rectangle((fx0 + 6, fy0 + 8, fx1 + 6, fy1 + 8), radius=28, fill=(40, 26, 14, 55))
        d.rounded_rectangle((fx0, fy0, fx1, fy1), radius=28, fill=(250, 238, 200, 255), outline=(224, 198, 140, 255), width=5)
        d.polygon([(fx0 + 28, fy0 - 24), (fx0 + 470, fy0 - 24), (fx0 + 502, fy0 + 20), (fx0 + 470, fy0 + 64), (fx0 + 28, fy0 + 64)],
                  fill=(218, 114, 24, 255), outline=(170, 80, 10, 255))
        tb_tag = d.textbbox((0, 0), formula_tag, font=f_tag)
        d.text((fx0 + 56, fy0 + 20 - (tb_tag[3] - tb_tag[1]) // 2 - tb_tag[1]), formula_tag, font=f_tag, fill=(255, 252, 245, 255))

        d.rounded_rectangle((fx0 + 36, fy0 + 96, fx1 - 36, fy1 - 44), radius=20, fill=(255, 253, 248, 255), outline=(228, 214, 180, 255), width=4)
        f_used = f_formula
        for sz in (62, 54, 46, 40):
            f_test = load_font(sz, bold=True)
            bb = d.textbbox((0, 0), formula_text, font=f_test)
            if (bb[2] - bb[0]) <= (fx1 - fx0 - 100):
                f_used = f_test
                break
        bb = d.textbbox((0, 0), formula_text, font=f_used)
        d.text(((fx0 + fx1) // 2 - (bb[2] - bb[0]) // 2 - bb[0], (fy0 + 96 + fy1 - 44) // 2 - (bb[3] - bb[1]) // 2 - bb[1]),
               formula_text, font=f_used, fill=(22, 48, 96, 255))

        # Kraft Side Key Card (right)
        sx0, sy0, sx1, sy1 = 1326, 1498, S - 96, 1950
        d.rounded_rectangle((sx0 + 6, sy0 + 8, sx1 + 6, sy1 + 8), radius=28, fill=(40, 26, 14, 55))
        d.rounded_rectangle((sx0, sy0, sx1, sy1), radius=28, fill=(214, 182, 142, 255), outline=(178, 140, 98, 255), width=5)
        d.polygon([(sx0 + 24, sy0 - 24), (sx0 + 340, sy0 - 24), (sx0 + 368, sy0 + 20), (sx0 + 340, sy0 + 64), (sx0 + 24, sy0 + 64)],
                  fill=(24, 96, 174, 255), outline=(14, 62, 122, 255))
        lbl_unsur = "KETERANGAN SISI"
        bb_u = d.textbbox((0, 0), lbl_unsur, font=load_font(34, bold=True))
        d.text((sx0 + 42, sy0 + 20 - (bb_u[3] - bb_u[1]) // 2 - bb_u[1]), lbl_unsur, font=load_font(34, bold=True), fill=(255, 252, 245, 255))

        if side_chip_text:
            f_chip = load_font(40, bold=True)
            lines = side_chip_text.split("\n")
            total_h = len(lines) * 68
            start_y = sy0 + 100 + max(0, (sy1 - sy0 - 120 - total_h) // 2)
            for idx, ln in enumerate(lines):
                bb_l = d.textbbox((0, 0), ln, font=f_chip)
                d.text((sx0 + 42, start_y + idx * 68), ln, font=f_chip, fill=(40, 26, 16, 255))

    return canvas.resize((1024, 1024), Image.Resampling.LANCZOS)


# --- Chapter 4 Diagram Drawers (inside 1856x1252 cobalt blueprint canvas) ---

def diag_persegi_k(bp, d, w, h):
    cx, cy = w // 2, h // 2
    side = 620
    x0, y0, x1, y1 = cx - side // 2, cy - side // 2, cx + side // 2, cy + side // 2
    d.rectangle((x0, y0, x1, y1), fill=(44, 128, 224, 115), outline=(255, 255, 255, 255), width=14)
    # Gold perimeter highlight to emphasize Keliling
    d.rectangle((x0 - 8, y0 - 8, x1 + 8, y1 + 8), outline=(245, 206, 70, 230), width=10)
    draw_right_angle_mark(d, (x0, y1), 1, -1, size=62)
    f = load_font(42, bold=True)
    draw_label_pill(d, cx, y0 - 62, "Sisi (s)", f)
    draw_label_pill(d, cx, y1 + 62, "Sisi (s)", f)
    draw_label_pill(d, x0 - 135, cy, "Sisi (s)", f)
    draw_label_pill(d, x1 + 135, cy, "Sisi (s)", f)


def diag_persegi_panjang_l(bp, d, w, h):
    cx, cy = w // 2, h // 2
    rw, rh = 860, 520
    x0, y0, x1, y1 = cx - rw // 2, cy - rh // 2, cx + rw // 2, cy + rh // 2
    d.rectangle((x0, y0, x1, y1), fill=(96, 186, 255, 130), outline=(255, 255, 255, 255), width=14)
    # Subtle diagonal fill stripes clipped cleanly inside rectangle
    hatch = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    hd = ImageDraw.Draw(hatch)
    for offset in range(-rh, rw + rh, 58):
        hd.line([(x0 + offset, y1), (x0 + offset + rh, y0)], fill=(255, 255, 255, 36), width=6)
    rect_mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(rect_mask).rectangle((x0, y0, x1, y1), fill=255)
    hatch_clipped = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    hatch_clipped.paste(hatch, (0, 0), rect_mask)
    bp.alpha_composite(hatch_clipped)
    d.rectangle((x0, y0, x1, y1), outline=(255, 255, 255, 255), width=14)
    draw_right_angle_mark(d, (x0, y1), 1, -1, size=62)
    f = load_font(42, bold=True)
    draw_label_pill(d, cx, y0 - 62, "Panjang (p)", f)
    draw_label_pill(d, cx, y1 + 62, "Panjang (p)", f)
    draw_label_pill(d, x0 - 150, cy, "Lebar (l)", f)
    draw_label_pill(d, x1 + 150, cy, "Lebar (l)", f)


def diag_lingkaran(bp, d, w, h, fill_area=False):
    cx, cy = w // 2, h // 2 - 20
    r = 390
    if fill_area:
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(96, 186, 255, 135), outline=(255, 255, 255, 255), width=14)
    else:
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(36, 114, 206, 80), outline=(245, 206, 70, 255), width=16)

    # Diameter horizontal dashed across center + edge guides
    draw_dashed_line(d, (cx - r, cy + 165), (cx + r, cy + 165), (255, 255, 255, 230), width=7, dash=20, gap=14)
    draw_dashed_line(d, (cx - r, cy), (cx - r, cy + 190), (255, 255, 255, 170), width=5, dash=14, gap=12)
    draw_dashed_line(d, (cx + r, cy), (cx + r, cy + 190), (255, 255, 255, 170), width=5, dash=14, gap=12)

    # Gold Radius line from center to left
    d.line([(cx, cy), (cx - r, cy)], fill=(245, 206, 70, 255), width=14)
    d.ellipse((cx - 18, cy - 18, cx + 18, cy + 18), fill=(255, 255, 255, 255))

    f = load_font(40, bold=True)
    draw_label_pill(d, cx - r // 2, cy - 72, "Jari-jari (r)", f)
    draw_label_pill(d, cx + 125, cy - 8, "Pusat (O)", f)
    draw_label_pill(d, cx, cy + 230, "Diameter (d = 2r)", f)


def diag_selimut_tabung_sumur(bp, d, w, h):
    """3D cylinder lateral wall unrolling into a 2*pi*r x t rectangle (symbols r, t only)."""
    cy = h // 2 + 16
    # Left: 3D cylinder well wall (lateral surface highlighted, caps translucent)
    lcx = 390
    rx, ry = 205, 72
    cyl_h = 440
    top_y = cy - cyl_h // 2
    bot_y = cy + cyl_h // 2

    # Warm sandstone lateral body + curved front bottom arc
    d.rectangle((lcx - rx, top_y, lcx + rx, bot_y), fill=(236, 152, 64, 232))
    d.ellipse((lcx - rx, bot_y - ry, lcx + rx, bot_y + ry), fill=(236, 152, 64, 235))
    d.rectangle((lcx - rx + 42, top_y, lcx - rx + 118, bot_y), fill=(252, 206, 130, 120))
    for frac in (0.25, 0.50, 0.75):
        my = int(top_y + cyl_h * frac)
        d.arc((lcx - rx, my - ry // 2, lcx + rx, my + ry // 2), start=0, end=180, fill=(255, 255, 255, 85), width=6)

    d.arc((lcx - rx, bot_y - ry, lcx + rx, bot_y + ry), start=180, end=360, fill=(255, 255, 255, 95), width=5)
    d.arc((lcx - rx, bot_y - ry, lcx + rx, bot_y + ry), start=0, end=180, fill=(255, 255, 255, 255), width=12)
    d.line([(lcx - rx, top_y), (lcx - rx, bot_y)], fill=(255, 255, 255, 255), width=12)
    d.line([(lcx + rx, top_y), (lcx + rx, bot_y)], fill=(255, 255, 255, 255), width=12)

    # Top open ring translucent so focus stays on lateral wall
    d.ellipse((lcx - rx, top_y - ry, lcx + rx, top_y + ry), fill=(40, 120, 210, 115), outline=(255, 255, 255, 255), width=12)
    d.line([(lcx, top_y), (lcx + rx, top_y)], fill=(245, 206, 70, 255), width=12)
    d.ellipse((lcx - 13, top_y - 13, lcx + 13, top_y + 13), fill=(255, 255, 255, 255))

    # Height gauge bar beside cylinder
    hx = lcx + rx + 34
    d.line([(hx, top_y), (hx, bot_y)], fill=(245, 206, 70, 255), width=10)
    d.line([(hx - 14, top_y), (hx + 14, top_y)], fill=(245, 206, 70, 255), width=8)
    d.line([(hx - 14, bot_y), (hx + 14, bot_y)], fill=(245, 206, 70, 255), width=8)

    # Unroll arrow
    ax0, ax1 = 720, 845
    d.line([(ax0, cy), (ax1 - 24, cy)], fill=(255, 255, 255, 255), width=14)
    d.polygon([(ax1, cy), (ax1 - 44, cy - 26), (ax1 - 44, cy + 26)], fill=(245, 206, 70, 255), outline=(255, 255, 255, 255))

    # Right: Unrolled rectangular sheet (2*pi*r x t) with blueprint hatch
    x0, x1 = 910, 1580
    ry0, ry1 = top_y, bot_y
    d.rectangle((x0, ry0, x1, ry1), fill=(236, 152, 64, 215))
    hatch = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    hd = ImageDraw.Draw(hatch)
    rw, rh = x1 - x0, ry1 - ry0
    for offset in range(-rh, rw + rh, 62):
        hd.line([(x0 + offset, ry1), (x0 + offset + rh, ry0)], fill=(255, 255, 255, 42), width=6)
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rectangle((x0, ry0, x1, ry1), fill=255)
    clipped = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    clipped.paste(hatch, (0, 0), mask)
    bp.alpha_composite(clipped)
    d.rectangle((x0, ry0, x1, ry1), outline=(255, 255, 255, 255), width=14)
    draw_right_angle_mark(d, (x0, ry1), 1, -1, size=50)

    f_lbl = load_font(36, bold=True)
    f_mid = load_font(40, bold=True)
    f_sm = load_font(34, bold=True)
    draw_label_pill(d, lcx + 20, top_y - 118, "Jari-jari (r)", f_lbl)
    draw_label_pill(d, hx + 40, cy, "t", f_mid)
    draw_label_pill(d, lcx, bot_y + ry + 58, "Tabung Sumur", f_sm)
    draw_label_pill(d, (x0 + x1) // 2, ry0 - 64, "Keliling Alas = 2 × π × r", f_lbl)
    draw_label_pill(d, (x0 + x1) // 2, cy, "Selimut Tabung", f_mid)
    draw_label_pill(d, x1 + 115, cy, "Tinggi (t)", f_sm)


def diag_segitiga_siku(bp, d, w, h, fill_area=False):
    cx, cy = w // 2, h // 2
    p_top = (cx - 260, cy - 310)
    p_bl = (cx - 260, cy + 300)
    p_br = (cx + 420, cy + 300)
    pts = [p_top, p_bl, p_br]
    fill_c = (96, 186, 255, 140) if fill_area else (40, 122, 214, 95)
    d.polygon(pts, fill=fill_c)
    # Draw perimeter
    d.line([p_top, p_bl, p_br, p_top], fill=(255, 255, 255, 255), width=14, joint="curve")
    if not fill_area:
        d.line([p_top, p_bl], fill=(245, 206, 70, 255), width=12)
        d.line([p_bl, p_br], fill=(245, 206, 70, 255), width=12)
    draw_right_angle_mark(d, p_bl, 1, -1, size=62)
    f = load_font(44, bold=True)
    draw_label_pill(d, (p_bl[0] + p_br[0]) // 2, p_bl[1] + 74, "a₁", f)
    draw_label_pill(d, p_bl[0] - 110, (p_top[1] + p_bl[1]) // 2, "b₁", f)
    draw_label_pill(d, (p_top[0] + p_br[0]) // 2 + 125, (p_top[1] + p_br[1]) // 2 - 36, "c₁", f)


def diag_segitiga_siku_deck(bp, d, w, h):
    """Hollow right-triangle wooden deck around triangular pond (Luas Segitiga Luar - Luas Segitiga Dalam)."""
    cx, cy = w // 2 + 30, h // 2 - 10
    w_tri, h_tri = 880, 740
    out_top = (cx - w_tri // 2 + 40, cy - h_tri // 2)
    out_bl = (out_top[0], cy + h_tri // 2)
    out_br = (out_top[0] + w_tri, out_bl[1])

    # Parallel inward inset d = 128 px for uniform boardwalk thickness on all 3 edges
    d_in = 128
    hyp = math.hypot(w_tri, h_tri)
    in_bl = (out_bl[0] + d_in, out_bl[1] - d_in)
    in_top = (in_bl[0], int(round(out_top[1] + d_in * (hyp + h_tri) / w_tri)))
    in_br = (int(round(out_br[0] - d_in * (hyp + w_tri) / h_tri)), in_bl[1])

    # Outer warm wooden deck ring (solid stylized wood brown matching Blender WoodenDeck)
    d.polygon([out_top, out_bl, out_br], fill=(178, 122, 70, 240))
    d.line([out_top, out_bl, out_br, out_top], fill=(255, 255, 255, 255), width=12, joint="curve")

    # Inner hollow pond basin triangle cutout (blueprint cobalt / pond void)
    d.polygon([in_top, in_bl, in_br], fill=(32, 108, 198, 250))
    d.line([in_top, in_bl, in_br, in_top], fill=(245, 206, 70, 255), width=10, joint="curve")

    draw_right_angle_mark(d, out_bl, 1, -1, size=54)
    draw_right_angle_mark(d, in_bl, 1, -1, size=38)

    f_out = load_font(40, bold=True)
    f_in = load_font(34, bold=True)
    # Outer triangle labels cleanly outside border (a₂, b₂, c₂)
    draw_label_pill(d, (out_bl[0] + out_br[0]) // 2, out_bl[1] + 68, "a₂", f_out)
    draw_label_pill(d, out_bl[0] - 108, (out_top[1] + out_bl[1]) // 2, "b₂", f_out)
    draw_label_pill(d, (out_top[0] + out_br[0]) // 2 + 122, (out_top[1] + out_br[1]) // 2 - 38, "c₂", f_out)

    # Inner triangle labels clearly contrasting inside pond cutout (a₁, b₁, c₁)
    draw_label_pill(d, (in_bl[0] + in_br[0]) // 2 + 20, in_bl[1] - 46, "a₁", f_in)
    draw_label_pill(d, in_bl[0] + 78, (in_top[1] + in_bl[1]) // 2 - 10, "b₁", f_in)
    draw_label_pill(d, (in_top[0] + in_br[0]) // 2 - 42, (in_top[1] + in_br[1]) // 2 + 28, "c₁", f_in)


def diag_balok_bata_kolam(bp, d, w, h):
    """Isometric single grey/cream stone brick + 2-layer stacked brick wall along perimeter K (symbols p, lapis, K only)."""
    cy = h // 2 + 12

    # Left: 3D Isometric sample brick block (1 balok bata batu abu-abu / krem)
    bx, by = 290, cy + 20
    bw, bh, dx, dy = 260, 120, 115, -72
    front = [(bx, by), (bx + bw, by), (bx + bw, by + bh), (bx, by + bh)]
    top = [(bx, by), (bx + dx, by + dy), (bx + bw + dx, by + dy), (bx + bw, by)]
    side = [(bx + bw, by), (bx + bw + dx, by + dy), (bx + bw + dx, by + bh + dy), (bx + bw, by + bh)]

    d.polygon(front, fill=(176, 184, 196, 242), outline=(255, 255, 255, 255))
    d.polygon(side, fill=(142, 149, 160, 242), outline=(255, 255, 255, 255))
    d.polygon(top, fill=(228, 218, 200, 246), outline=(255, 255, 255, 255))
    for poly in (front, top, side):
        d.line(poly + [poly[0]], fill=(255, 255, 255, 255), width=9, joint="curve")

    # Gold bracket below sample brick showing Panjang Bata (p)
    py_dim = by + bh + 34
    d.line([(bx, py_dim), (bx + bw, py_dim)], fill=(245, 206, 70, 255), width=10)
    d.line([(bx, py_dim - 14), (bx, py_dim + 14)], fill=(245, 206, 70, 255), width=8)
    d.line([(bx + bw, py_dim - 14), (bx + bw, py_dim + 14)], fill=(245, 206, 70, 255), width=8)

    # Center arrow ->
    ax0, ax1 = 720, 845
    d.line([(ax0, cy), (ax1 - 24, cy)], fill=(255, 255, 255, 255), width=14)
    d.polygon([(ax1, cy), (ax1 - 44, cy - 26), (ax1 - 44, cy + 26)], fill=(245, 206, 70, 255), outline=(255, 255, 255, 255))

    # Right: Coursed 2-layer stacked brick wall along perimeter K (running bond)
    wx0, wx1 = 920, 1620
    row_h = 135
    gap = 10
    wy_bot = cy + 145
    wy_top = wy_bot - 2 * row_h - gap

    cols_grey_cream = [(168, 178, 192, 240), (222, 210, 188, 240), (206, 198, 186, 240)]
    total_w = wx1 - wx0

    # Layer 1 (Bottom): 4 full bricks
    n_b = 4
    step = total_w // n_b
    for i in range(n_b):
        rx0 = wx0 + i * step + (gap // 2 if i > 0 else 0)
        rx1 = wx0 + (i + 1) * step - (gap // 2 if i < n_b - 1 else 0)
        ry0 = wy_bot - row_h
        ry1 = wy_bot
        d.rectangle((rx0, ry0, rx1, ry1), fill=cols_grey_cream[i % 3], outline=(255, 255, 255, 255), width=9)

    # Layer 2 (Top): running bond offset half-brick
    half = step // 2
    spans = [(wx0, wx0 + half - gap // 2)]
    for i in range(n_b - 1):
        s0 = wx0 + half + i * step + gap // 2
        s1 = wx0 + half + (i + 1) * step - gap // 2
        spans.append((s0, s1))
    spans.append((wx1 - half + gap // 2, wx1))
    for idx, (rx0, rx1) in enumerate(spans):
        ry0 = wy_top
        ry1 = wy_bot - row_h - gap
        d.rectangle((rx0, ry0, rx1, ry1), fill=cols_grey_cream[(idx + 1) % 3], outline=(255, 255, 255, 255), width=9)

    # Gold height bracket right of wall -> Jumlah Lapis
    hx = wx1 + 32
    d.line([(hx, wy_top), (hx, wy_bot)], fill=(245, 206, 70, 255), width=10)
    d.line([(hx - 14, wy_top), (hx + 14, wy_top)], fill=(245, 206, 70, 255), width=8)
    d.line([(hx - 14, wy_bot), (hx + 14, wy_bot)], fill=(245, 206, 70, 255), width=8)

    # Gold baseline below wall -> Keliling Kolam (K)
    ky = wy_bot + 34
    d.line([(wx0, ky), (wx1, ky)], fill=(245, 206, 70, 255), width=10)
    d.line([(wx0, ky - 14), (wx0, ky + 14)], fill=(245, 206, 70, 255), width=8)
    d.line([(wx1, ky - 14), (wx1, ky + 14)], fill=(245, 206, 70, 255), width=8)

    f_lbl = load_font(36, bold=True)
    f_sm = load_font(33, bold=True)
    draw_label_pill(d, (bx + bx + bw + dx) // 2, by + dy - 64, "1 Balok Bata", f_lbl)
    draw_label_pill(d, bx + bw // 2, py_dim + 56, "Panjang Bata (p)", f_sm)
    draw_label_pill(d, (wx0 + wx1) // 2, wy_top - 64, "Dinding Balok Bata Kolam", f_lbl)
    draw_label_pill(d, (wx0 + wx1) // 2, ky + 56, "Keliling Kolam (K)", f_lbl)
    draw_label_pill(d, hx + 86, (wy_top + wy_bot) // 2, "Lapis", f_sm)


def diag_balok_cor_lp(bp, d, w, h):
    """Isometric single precast concrete block (Balok Cor) with p, l, t dimension lines only (no numbers)."""
    cx, cy = w // 2 - 40, h // 2 + 42

    # Isometric rectangular prism (balok cor beton abu-abu terang)
    bx, by = cx - 250, cy - 35
    bw, bh, dx, dy = 380, 165, 165, -108
    front = [(bx, by), (bx + bw, by), (bx + bw, by + bh), (bx, by + bh)]
    top = [(bx, by), (bx + dx, by + dy), (bx + bw + dx, by + dy), (bx + bw, by)]
    side = [(bx + bw, by), (bx + bw + dx, by + dy), (bx + bw + dx, by + bh + dy), (bx + bw, by + bh)]

    d.polygon(front, fill=(176, 186, 198, 244), outline=(255, 255, 255, 255))
    d.polygon(side, fill=(142, 152, 166, 244), outline=(255, 255, 255, 255))
    d.polygon(top, fill=(214, 220, 226, 246), outline=(255, 255, 255, 255))
    for poly in (front, top, side):
        d.line(poly + [poly[0]], fill=(255, 255, 255, 255), width=10, joint="curve")

    # Subtle concrete speckles
    for sx, sy, sr in [(bx + 70, by + 50, 7), (bx + 210, by + 95, 6), (bx + 310, by + 40, 8), (bx + 190, by - 48, 6)]:
        d.ellipse((sx - sr, sy - sr, sx + sr, sy + sr), fill=(120, 130, 142, 145))

    gold = (245, 206, 70, 255)
    # Panjang (p) bracket below front face
    py_dim = by + bh + 44
    d.line([(bx, py_dim), (bx + bw, py_dim)], fill=gold, width=10)
    d.line([(bx, py_dim - 14), (bx, py_dim + 14)], fill=gold, width=8)
    d.line([(bx + bw, py_dim - 14), (bx + bw, py_dim + 14)], fill=gold, width=8)

    # Lebar (l) bracket along right slanted edge
    lx0, ly0 = bx + bw + 32, by + bh + 16
    lx1, ly1 = bx + bw + dx + 32, by + bh + dy + 16
    d.line([(lx0, ly0), (lx1, ly1)], fill=gold, width=10)
    d.line([(lx0 - 12, ly0 - 10), (lx0 + 12, ly0 + 10)], fill=gold, width=8)
    d.line([(lx1 - 12, ly1 - 10), (lx1 + 12, ly1 + 10)], fill=gold, width=8)

    # Tinggi (t) vertical bracket left of front face
    tx = bx - 44
    d.line([(tx, by), (tx, by + bh)], fill=gold, width=10)
    d.line([(tx - 14, by), (tx + 14, by)], fill=gold, width=8)
    d.line([(tx - 14, by + bh), (tx + 14, by + bh)], fill=gold, width=8)

    f = load_font(44, bold=True)
    draw_label_pill(d, bx + bw // 2, py_dim + 54, "p", f)
    draw_label_pill(d, (lx0 + lx1) // 2 + 64, (ly0 + ly1) // 2 + 28, "l", f)
    draw_label_pill(d, tx - 56, by + bh // 2, "t", f)


def diag_segitiga_kaki(bp, d, w, h, fill_area=False):
    cx, cy = w // 2, h // 2
    p_top = (cx, cy - 320)
    p_bl = (cx - 380, cy + 300)
    p_br = (cx + 380, cy + 300)
    p_mid = (cx, cy + 300)
    fill_c = (96, 186, 255, 140) if fill_area else (40, 122, 214, 95)
    d.polygon([p_top, p_bl, p_br], fill=fill_c)
    d.line([p_top, p_bl, p_br, p_top], fill=(255, 255, 255, 255), width=14, joint="curve")
    # Dashed altitude t inside center
    draw_dashed_line(d, p_top, p_mid, (245, 206, 70, 255), width=11, dash=26, gap=16)
    draw_right_angle_mark(d, p_mid, 1, -1, size=56)
    # Equal leg tick marks
    for mid_pt in (((p_top[0] + p_bl[0]) // 2, (p_top[1] + p_bl[1]) // 2),
                   ((p_top[0] + p_br[0]) // 2, (p_top[1] + p_br[1]) // 2)):
        d.line([(mid_pt[0] - 24, mid_pt[1] - 12), (mid_pt[0] + 24, mid_pt[1] + 12)], fill=(245, 206, 70, 255), width=10)
    f = load_font(40, bold=True)
    draw_label_pill(d, cx, p_bl[1] + 74, "Alas (a)", f)
    draw_label_pill(d, p_bl[0] - 40, cy - 20, "Sisi (s)", f)
    draw_label_pill(d, p_br[0] + 40, cy - 20, "Sisi (s)", f)
    draw_label_pill(d, cx + 145, cy + 40, "Tinggi (t)", f)


# --- Chapter 5 Diagram Drawers (Isometric Papercraft Solids & Nets) ---

def draw_iso_cube(d, cx, cy, size, front_col, top_col, side_col, edge_col=(255, 255, 255, 255), width=10):
    hs = size // 2
    dx, dy = int(size * 0.34), int(size * 0.24)
    # Front face
    f0 = (cx - hs, cy - hs)
    f1 = (cx + hs, cy - hs)
    f2 = (cx + hs, cy + hs)
    f3 = (cx - hs, cy + hs)
    # Back top/right shifted by (+dx, -dy)
    b0 = (f0[0] + dx, f0[1] - dy)
    b1 = (f1[0] + dx, f1[1] - dy)
    b2 = (f2[0] + dx, f2[1] - dy)
    d.polygon([f0, b0, b1, f1], fill=top_col, outline=edge_col)
    d.polygon([f1, b1, b2, f2], fill=side_col, outline=edge_col)
    d.polygon([f0, f1, f2, f3], fill=front_col, outline=edge_col)
    for e in ([f0, f1, f2, f3, f0], [f0, b0, b1, f1], [b1, b2, f2]):
        d.line(e, fill=edge_col, width=width, joint="curve")
    return f0, f1, f2, f3, b0, b1, b2


def diag_kubus_lp(bp, d, w, h):
    # Left: unfolded 6-square net; Right: mini 3D isometric cube
    s = 175
    ox, oy = 210, h // 2 - s // 2
    squares = [
        (ox, oy),         # 1
        (ox + s, oy),     # 2 (center)
        (ox + 2 * s, oy), # 3
        (ox + 3 * s, oy), # 4
        (ox + s, oy - s), # top
        (ox + s, oy + s), # bottom
    ]
    for sx, sy in squares:
        d.rectangle((sx, sy, sx + s, sy + s), fill=(242, 128, 96, 235), outline=(255, 255, 255, 255), width=10)
    # Right mini 3D cube shifted comfortably inward so right label never clips
    f0, f1, f2, f3, b0, b1, b2 = draw_iso_cube(
        d, 1310, h // 2 + 25, 320,
        (236, 98, 92, 255), (248, 134, 120, 255), (198, 70, 68, 255), width=10
    )
    f = load_font(38, bold=True)
    draw_label_pill(d, ox + s + s // 2, oy + 2 * s + 64, "6 Sisi Persegi (s × s)", f)
    draw_label_pill(d, 1310, f3[1] + 68, "Rusuk (s)", f)
    draw_label_pill(d, (b0[0] + b1[0]) // 2, b0[1] - 64, "Rusuk (s)", f)


def diag_kubus_v(bp, d, w, h):
    cx, cy = w // 2 - 60, h // 2 + 40
    f0, f1, f2, f3, b0, b1, b2 = draw_iso_cube(
        d, cx, cy, 480,
        (246, 176, 66, 245), (252, 212, 108, 245), (218, 136, 34, 245), width=12
    )
    f = load_font(42, bold=True)
    draw_label_pill(d, (f2[0] + f3[0]) // 2, f2[1] + 68, "Rusuk (s)", f)
    draw_label_pill(d, f3[0] - 135, (f0[1] + f3[1]) // 2, "Rusuk (s)", f)
    draw_label_pill(d, (f2[0] + b2[0]) // 2 + 165, (f2[1] + b2[1]) // 2 + 28, "Rusuk (s)", f)


def diag_prisma_v(bp, d, w, h):
    cx, cy = w // 2 - 40, h // 2 + 40
    # Front triangle vertices
    f_bl = (cx - 320, cy + 240)
    f_br = (cx + 120, cy + 240)
    f_top = (cx - 100, cy - 220)
    f_mid = ((f_bl[0] + f_br[0]) // 2, f_bl[1])
    dx, dy = 260, -170
    b_bl = (f_bl[0] + dx, f_bl[1] + dy)
    b_br = (f_br[0] + dx, f_br[1] + dy)
    b_top = (f_top[0] + dx, f_top[1] + dy)

    # Back hidden dashed lines
    draw_dashed_line(d, f_bl, b_bl, (255, 255, 255, 175), width=7)
    draw_dashed_line(d, b_bl, b_br, (255, 255, 255, 175), width=7)
    draw_dashed_line(d, b_bl, b_top, (255, 255, 255, 175), width=7)

    # Shaded slant face & front triangle
    d.polygon([f_top, b_top, b_br, f_br], fill=(238, 132, 42, 235), outline=(255, 255, 255, 255))
    d.polygon([f_top, f_bl, f_br], fill=(248, 168, 64, 245), outline=(255, 255, 255, 255))
    d.line([f_top, f_bl, f_br, f_top], fill=(255, 255, 255, 255), width=12, joint="curve")
    d.line([f_top, b_top, b_br, f_br], fill=(255, 255, 255, 255), width=12, joint="curve")

    # Gold triangle altitude t△
    draw_dashed_line(d, f_top, f_mid, (252, 230, 120, 255), width=10, dash=22, gap=14)
    draw_right_angle_mark(d, f_mid, 1, -1, size=48)

    f = load_font(38, bold=True)
    draw_label_pill(d, f_mid[0] - 20, f_bl[1] + 68, "Alas (a)", f)
    draw_label_pill(d, f_bl[0] - 115, cy - 20, "Tinggi Alas (ta)", f)
    draw_label_pill(d, (f_br[0] + b_br[0]) // 2 + 195, (f_br[1] + b_br[1]) // 2 + 10, "Tinggi Prisma (tp)", f)


def diag_prisma_lp(bp, d, w, h, use_t1_t2=False):
    cx, cy = w // 2, h // 2
    rw, rh = 310, 420
    # 3 unfolded side rectangles
    x0 = cx - (3 * rw) // 2
    y0 = cy - rh // 2 + 20
    cols = [(236, 146, 56, 235), (248, 172, 74, 240), (236, 146, 56, 235)]
    for i in range(3):
        rx = x0 + i * rw
        d.rectangle((rx, y0, rx + rw, y0 + rh), fill=cols[i], outline=(255, 255, 255, 255), width=10)
    # Center base/top triangles attached to middle rectangle
    mx0, mx1 = x0 + rw, x0 + 2 * rw
    mcx = (mx0 + mx1) // 2
    t_h = 220
    d.polygon([(mx0, y0), (mx1, y0), (mcx, y0 - t_h)], fill=(96, 186, 255, 225), outline=(255, 255, 255, 255))
    d.line([(mx0, y0), (mcx, y0 - t_h), (mx1, y0)], fill=(255, 255, 255, 255), width=10)
    d.polygon([(mx0, y0 + rh), (mx1, y0 + rh), (mcx, y0 + rh + t_h)], fill=(96, 186, 255, 225), outline=(255, 255, 255, 255))
    d.line([(mx0, y0 + rh), (mcx, y0 + rh + t_h), (mx1, y0 + rh)], fill=(255, 255, 255, 255), width=10)
    draw_dashed_line(d, (mcx, y0 - t_h), (mcx, y0), (245, 206, 70, 255), width=8)

    f = load_font(38, bold=True)
    if use_t1_t2:
        draw_label_pill(d, mcx + 150, y0 - t_h // 2 - 36, "Tinggi Alas (t1)", f)
        draw_label_pill(d, mcx - 210, y0 - 20, "Alas (a)", f)
        draw_label_pill(d, x0 + rw // 2, y0 + rh + 66, "Kaki (b)", f)
        draw_label_pill(d, x0 + 3 * rw + 145, cy + 20, "Panjang (t2)", f)
    else:
        draw_label_pill(d, mcx + 150, y0 - t_h // 2 - 36, "Tinggi Alas (ta)", f)
        draw_label_pill(d, mcx - 210, y0 - 20, "Alas (a)", f)
        draw_label_pill(d, x0 + rw // 2, y0 + rh + 66, "Kaki (s)", f)
        draw_label_pill(d, x0 + 3 * rw + 165, cy + 20, "Tinggi Prisma (tp)", f)


def diag_ch4_prisma_v(bp, d, w, h):
    cx, cy = w // 2 - 40, h // 2 + 40
    f_bl = (cx - 320, cy + 240)
    f_br = (cx + 120, cy + 240)
    f_top = (cx - 100, cy - 220)
    f_mid = ((f_bl[0] + f_br[0]) // 2, f_bl[1])
    dx, dy = 260, -170
    b_bl = (f_bl[0] + dx, f_bl[1] + dy)
    b_br = (f_br[0] + dx, f_br[1] + dy)
    b_top = (f_top[0] + dx, f_top[1] + dy)

    draw_dashed_line(d, f_bl, b_bl, (255, 255, 255, 175), width=7)
    draw_dashed_line(d, b_bl, b_br, (255, 255, 255, 175), width=7)
    draw_dashed_line(d, b_bl, b_top, (255, 255, 255, 175), width=7)

    d.polygon([f_top, b_top, b_br, f_br], fill=(238, 132, 42, 235), outline=(255, 255, 255, 255))
    d.polygon([f_top, f_bl, f_br], fill=(248, 168, 64, 245), outline=(255, 255, 255, 255))
    d.line([f_top, f_bl, f_br, f_top], fill=(255, 255, 255, 255), width=12, joint="curve")
    d.line([f_top, b_top, b_br, f_br], fill=(255, 255, 255, 255), width=12, joint="curve")

    draw_dashed_line(d, f_top, f_mid, (252, 230, 120, 255), width=10, dash=22, gap=14)
    draw_right_angle_mark(d, f_mid, 1, -1, size=48)

    f = load_font(38, bold=True)
    draw_label_pill(d, f_mid[0] - 20, f_bl[1] + 68, "Alas (a)", f)
    draw_label_pill(d, f_bl[0] - 115, cy - 20, "Tinggi Alas (t1)", f)
    draw_label_pill(d, (f_br[0] + b_br[0]) // 2 + 195, (f_br[1] + b_br[1]) // 2 + 10, "Panjang Prisma (t2)", f)


def diag_tabung_lp(bp, d, w, h):
    cx, cy = w // 2, h // 2
    rw, rh = 860, 380
    rx0, ry0 = cx - rw // 2, cy - rh // 2
    # Rectangular curved lateral sheet (2*pi*r x t)
    d.rectangle((rx0, ry0, rx0 + rw, ry0 + rh), fill=(52, 166, 232, 235), outline=(255, 255, 255, 255), width=12)
    # Top and bottom circles
    rad = 158
    for cyc in (ry0 - rad, ry0 + rh + rad):
        d.ellipse((cx - rad, cyc - rad, cx + rad, cyc + rad), fill=(86, 198, 250, 240), outline=(255, 255, 255, 255), width=12)
    # Radius line on top circle
    d.line([(cx, ry0 - rad), (cx + rad, ry0 - rad)], fill=(245, 206, 70, 255), width=12)
    d.ellipse((cx - 12, ry0 - rad - 12, cx + 12, ry0 - rad + 12), fill=(255, 255, 255, 255))

    f = load_font(38, bold=True)
    draw_label_pill(d, cx + rad + 170, ry0 - rad, "Jari-jari (r)", f)
    draw_label_pill(d, cx, cy, "Selimut = 2 × π × r × t", f)
    draw_label_pill(d, rx0 + rw + 145, cy, "Tinggi (t)", f)


def diag_tabung_v(bp, d, w, h):
    cx, cy = w // 2, h // 2 + 20
    rx, ry = 320, 108
    cyl_h = 520
    top_y = cy - cyl_h // 2
    bot_y = cy + cyl_h // 2

    # Body cylinder shading
    d.rectangle((cx - rx, top_y, cx + rx, bot_y), fill=(46, 152, 224, 240))
    # Highlight vertical band
    d.rectangle((cx - rx + 70, top_y, cx - rx + 190, bot_y), fill=(114, 204, 252, 140))
    # Bottom cap ellipse fill (front arc solid crisp white, back arc soft translucent)
    d.ellipse((cx - rx, bot_y - ry, cx + rx, bot_y + ry), fill=(46, 152, 224, 245))
    d.arc((cx - rx, bot_y - ry, cx + rx, bot_y + ry), start=180, end=360, fill=(255, 255, 255, 95), width=5)
    d.arc((cx - rx, bot_y - ry, cx + rx, bot_y + ry), start=0, end=180, fill=(255, 255, 255, 255), width=12)
    d.line([(cx - rx, top_y), (cx - rx, bot_y)], fill=(255, 255, 255, 255), width=12)
    d.line([(cx + rx, top_y), (cx + rx, bot_y)], fill=(255, 255, 255, 255), width=12)
    # Top cap ellipse
    d.ellipse((cx - rx, top_y - ry, cx + rx, top_y + ry), fill=(116, 212, 255, 250), outline=(255, 255, 255, 255), width=12)
    # Gold radius line on top cap
    d.line([(cx, top_y), (cx + rx, top_y)], fill=(245, 206, 70, 255), width=14)
    d.ellipse((cx - 14, top_y - 14, cx + 14, top_y + 14), fill=(255, 255, 255, 255))

    f = load_font(40, bold=True)
    draw_label_pill(d, cx + rx // 2 + 120, top_y - 130, "Jari-jari (r)", f)
    draw_label_pill(d, cx + rx + 150, cy, "Tinggi (t)", f)
    draw_label_pill(d, cx, bot_y + ry + 58, "Luas Alas = π × r²", f)


def diag_baling_kincir(bp, d, w, h):
    cx, cy = w // 2 + 45, h // 2
    rw, rh = 880, 360
    x0, y0, x1, y1 = cx - rw // 2, cy - rh // 2, cx + rw // 2, cy + rh // 2

    # Rotor hub indicator at left side to illustrate 1 mounted rectangular blade
    hub_cx = x0 - 115
    hub_r = 74
    d.line([(hub_cx, cy), (x0, cy)], fill=(232, 198, 128, 255), width=28)
    d.ellipse((hub_cx - hub_r, cy - hub_r, hub_cx + hub_r, cy + hub_r),
              fill=(214, 174, 118, 235), outline=(255, 255, 255, 255), width=10)
    d.ellipse((hub_cx - 26, cy - 26, hub_cx + 26, cy + 26),
              fill=(178, 134, 82, 255), outline=(255, 255, 255, 255), width=6)

    # Rectangular blade sail with diagonal blueprint hatch & papercraft ribs
    d.rectangle((x0, y0, x1, y1), fill=(236, 178, 92, 210), outline=(255, 255, 255, 255), width=14)
    hatch = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    hd = ImageDraw.Draw(hatch)
    for offset in range(-rh, rw + rh, 62):
        hd.line([(x0 + offset, y1), (x0 + offset + rh, y0)], fill=(255, 255, 255, 38), width=6)
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rectangle((x0, y0, x1, y1), fill=255)
    clipped = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    clipped.paste(hatch, (0, 0), mask)
    bp.alpha_composite(clipped)

    # Spine rib + 3 transverse battens matching Blender papercraft blade
    d.rectangle((x0, cy - 16, x1, cy + 16), fill=(182, 132, 76, 225))
    for bx in (x0 + 44, (x0 + x1) // 2, x1 - 44):
        d.rectangle((bx - 12, y0 + 4, bx + 12, y1 - 4), fill=(182, 132, 76, 225))
    d.rectangle((x0, y0, x1, y1), outline=(255, 255, 255, 255), width=14)
    draw_right_angle_mark(d, (x0, y1), 1, -1, size=56)

    f = load_font(40, bold=True)
    draw_label_pill(d, cx, y0 - 66, "Panjang (p)", f)
    draw_label_pill(d, cx, y1 + 66, "1 Bilah Persegi Panjang", f)
    draw_label_pill(d, x1 + 150, cy, "Lebar (l)", f)


def diag_balok_lp_or_v(bp, d, w, h, is_net=False):
    cx, cy = w // 2, h // 2
    if is_net:
        pw, lh, th = 260, 170, 170
        x0, y0 = cx - (2 * pw + lh) // 2, cy - lh // 2
        d.rectangle((x0, y0, x0 + pw, y0 + lh), fill=(242, 152, 74, 235), outline=(255, 255, 255, 255), width=10)
        d.rectangle((x0 + pw, y0, x0 + pw + lh, y0 + lh), fill=(228, 124, 52, 235), outline=(255, 255, 255, 255), width=10)
        d.rectangle((x0 + pw + lh, y0, x0 + 2 * pw + lh, y0 + lh), fill=(242, 152, 74, 235), outline=(255, 255, 255, 255), width=10)
        d.rectangle((x0, y0 - th, x0 + pw, y0), fill=(96, 186, 255, 225), outline=(255, 255, 255, 255), width=10)
        d.rectangle((x0, y0 + lh, x0 + pw, y0 + lh + th), fill=(96, 186, 255, 225), outline=(255, 255, 255, 255), width=10)
        f = load_font(38, bold=True)
        draw_label_pill(d, x0 + pw // 2, y0 - th - 58, "Panjang (p)", f)
        draw_label_pill(d, x0 - 135, y0 + lh // 2, "Tinggi (t)", f)
        draw_label_pill(d, x0 + pw + lh // 2, y0 + lh + 64, "Lebar (l)", f)
    else:
        bx, by, bw, bh = cx - 340, cy - 120, 560, 340
        dx, dy = 210, -145
        p0, p1, p2, p3 = (bx, by), (bx + bw, by), (bx + bw, by + bh), (bx, by + bh)
        q0, q1, q2 = (p0[0] + dx, p0[1] + dy), (p1[0] + dx, p1[1] + dy), (p2[0] + dx, p2[1] + dy)
        d.polygon([p0, q0, q1, p1], fill=(252, 206, 100, 245), outline=(255, 255, 255, 255))
        d.polygon([p1, q1, q2, p2], fill=(214, 134, 42, 245), outline=(255, 255, 255, 255))
        d.polygon([p0, p1, p2, p3], fill=(242, 166, 62, 245), outline=(255, 255, 255, 255))
        d.line([p0, p1, p2, p3, p0], fill=(255, 255, 255, 255), width=12)
        d.line([p0, q0, q1, p1], fill=(255, 255, 255, 255), width=12)
        d.line([q1, q2, p2], fill=(255, 255, 255, 255), width=12)
        f = load_font(40, bold=True)
        draw_label_pill(d, (p2[0] + p3[0]) // 2, p2[1] + 68, "Panjang (p)", f)
        draw_label_pill(d, (p2[0] + q2[0]) // 2 + 135, (p2[1] + q2[1]) // 2 + 24, "Lebar (l)", f)
        draw_label_pill(d, p3[0] - 135, (p0[1] + p3[1]) // 2, "Tinggi (t)", f)


def main():
    ensure_dirs()
    print("Generating Poly & Olly Storybook Prompt & Button PNGs...")

    # Original Keycaps (Cobalt, Orange, Green, Crimson) - Rounded Square Origami Stamps
    make_keycap_stamp("hud_keycap_cobalt.png", (44, 126, 202), (24, 82, 142), (168, 218, 255), seed=11)
    make_keycap_stamp("hud_keycap_orange.png", (234, 130, 24), (176, 86, 10), (255, 212, 148), seed=12)
    make_keycap_stamp("hud_keycap_green.png", (70, 158, 64), (42, 108, 38), (186, 238, 178), seed=13)
    make_keycap_stamp("hud_keycap_crimson.png", (216, 53, 76), (154, 28, 46), (255, 178, 190), seed=14)

    # Stitched Bookmark Action Tags (replace old flat cream pill & Tearaway hexagon dialog pill)
    make_action_tag_strip("hud_action_tag_cream.png", UI_HUD_DIR, (250, 246, 236), (146, 108, 72), (162, 122, 82), has_tape=True, size=(480, 128), seed=21)
    make_action_tag_strip("hud_action_tag_kraft.png", UI_HUD_DIR, (226, 198, 160), (122, 80, 46), (250, 244, 232), has_tape=True, size=(480, 128), seed=22)
    make_action_tag_strip("dialog_prompt_pill.png", UI_DIALOG_DIR, (250, 246, 236), (146, 108, 72), (162, 122, 82), has_tape=True, size=(480, 136), seed=23)

    # Unified Craft Push Buttons (for UfoPrinterUI, BatteryTerminalUI, StudyGuide, HUDs)
    make_craft_push_button("hud_craft_btn_cobalt.png", (46, 130, 208), (26, 84, 142), seed=31)
    make_craft_push_button("hud_craft_btn_green.png", (68, 158, 62), (40, 108, 36), seed=32)
    make_craft_push_button("hud_craft_btn_amber.png", (236, 142, 32), (176, 94, 12), seed=33)
    make_craft_push_button("hud_craft_btn_crimson.png", (216, 53, 76), (150, 26, 44), seed=34)

    print("Generating Chalkboard Kraft Backing & Right Note Cards...")
    make_board_kraft_backing()
    make_board_right_note_card()
    make_ch4_right_note_card()

    print("Generating Chapter 4 Simplified Materi Blueprints (1024x1024, Enlarged Rumus)...")
    ch4_specs = [
        ("Tex_Ch4_Mat_Persegi_K.png", "PERSEGI", diag_persegi_k, "RUMUS KELILING", "K = 4 × s", True, "m", 401),
        ("Tex_Ch4_Mat_PersegiPanjang_L.png", "PERSEGI PANJANG", diag_persegi_panjang_l, "RUMUS LUAS", "L = p × l", True, "m²", 402),
        ("Tex_Ch4_Mat_Lingkaran_K.png", "LINGKARAN", lambda bp, d, w, h: diag_lingkaran(bp, d, w, h, False), "RUMUS KELILING", "K = 2 × π × r  |  π × d", True, "cm", 403),
        ("Tex_Ch4_Mat_SelimutTabung.png", "SELIMUT TABUNG (DINDING SUMUR)", diag_selimut_tabung_sumur, "RUMUS SELIMUT", "L = 2 × π × r × t", True, "cm²", 409),
        ("Tex_Ch4_Mat_Lingkaran_L.png", "LINGKARAN", lambda bp, d, w, h: diag_lingkaran(bp, d, w, h, True), "RUMUS LUAS", "L = π × r²", True, "cm²", 404),
        ("Tex_Ch4_Mat_LuasPermukaanBalokCor.png", "LUAS PERMUKAAN BALOK COR", diag_balok_cor_lp, "RUMUS BALOK COR", "Lp = 2 × (p·l + p·t + l·t)", True, "cm²", 411),
        ("Tex_Ch4_Mat_SegitigaSiku_K.png", "SEGITIGA SIKU-SIKU", lambda bp, d, w, h: diag_segitiga_siku(bp, d, w, h, False), "RUMUS KELILING", "K = a₁ + b₁ + c₁", True, "m", 405),
        ("Tex_Ch4_Mat_BalokBataKolam.png", "BALOK BATA DINDING KOLAM", diag_balok_bata_kolam, "RUMUS BATA", "Bata = (K ÷ p) × lapis", True, "bata", 410),
        ("Tex_Ch4_Mat_SegitigaSiku_L.png", "LANTAI KAYU KOLAM", diag_segitiga_siku_deck, "RUMUS LUAS LANTAI", "L = (½×a₂×b₂) − (½×a₁×b₁)", True, "m²", 406),
        ("Tex_Ch4_Mat_SegitigaKaki_K.png", "SEGITIGA SAMA KAKI", lambda bp, d, w, h: diag_segitiga_kaki(bp, d, w, h, False), "RUMUS KELILING", "K = a + s + s", True, "m", 407),
        ("Tex_Ch4_Mat_SegitigaKaki_L.png", "SEGITIGA SAMA KAKI", lambda bp, d, w, h: diag_segitiga_kaki(bp, d, w, h, True), "RUMUS LUAS", "L = ½ × a × t", True, "m²", 408),
        # Dedicated Chapter 4 Fase 2 (Prisma t1/t2) & Fase 4 (Tabung + Baling) redesigned blueprints:
        ("Tex_Ch4_Bp_Prism_1.png", "PRISMA SEGITIGA", diag_ch4_prisma_v, "RUMUS VOLUME", "V = (½ × a × t1) × t2", True, "m³", 421),
        ("Tex_Ch4_Bp_Prism_2.png", "PRISMA SEGITIGA (JARING)", lambda bp, d, w, h: diag_prisma_lp(bp, d, w, h, True), "RUMUS LUAS PERMUKAAN", "Lp = (2 × La) + (Ka × t2)\nLa = ½ × a × t1   •   Ka = a + b + b", True, "m²", 422),
        ("Tex_Ch4_Bp_Cylinder_1.png", "TABUNG (JARING-JARING)", diag_tabung_lp, "RUMUS LUAS PERMUKAAN", "Lp = 2 × π × r × (r + t)", True, "m²", 423),
        ("Tex_Ch4_Bp_Cylinder_2.png", "TABUNG (BANGUN 3D)", diag_tabung_v, "RUMUS VOLUME", "V = π × r² × t", True, "m³", 424),
        ("Tex_Ch4_Bp_Cylinder_3.png", "BALING KINCIR (1 BILAH)", diag_baling_kincir, "RUMUS LUAS", "L = p × l", True, "m²", 425),
    ]
    for fname, title, diag, rtag, rtxt, has_ans, unit, seed in ch4_specs:
        im = create_materi_blueprint_base(title, diag, rtag, rtxt, has_answer_box=has_ans, unit_label=unit, seed=seed)
        im.save(os.path.join(CH4_BOARD_DIR, fname))

    print("Generating Chapter 5 Simplified Materi Blueprints (1024x1024)...")
    ch5_specs = [
        ("Tex_Ch5_Bp_Cube_1.png", "KUBUS (JARING-JARING)", diag_kubus_lp, "LUAS PERMUKAAN", "Lp = 6 × s²", "s = Rusuk kubus\n6 sisi persegi", 501),
        ("Tex_Ch5_Bp_Cube_2.png", "KUBUS (BANGUN 3D)", diag_kubus_v, "RUMUS VOLUME", "V = s × s × s  (s³)", "s = Panjang rusuk\ns = Lebar = Tinggi", 502),
        ("Tex_Ch5_Bp_Prism_1.png", "PRISMA SEGITIGA", diag_prisma_v, "RUMUS VOLUME", "V = (½ × a × ta) × tp", "a = Alas segitiga\nta = Tinggi segitiga\ntp = Tinggi prisma", 503),
        ("Tex_Ch5_Bp_Prism_2.png", "PRISMA SEGITIGA (JARING)", diag_prisma_lp, "LUAS PERMUKAAN", "Lp = (2×La) + (Ka×tp)", "La = ½ × a × ta\nKa = a + s + s\ntp = Tinggi prisma", 504),
        ("Tex_Ch5_Bp_Cylinder_1.png", "TABUNG (JARING-JARING)", diag_tabung_lp, "LUAS PERMUKAAN", "Lp = 2 × π × r × (r + t)", "r = Jari-jari alas\nt = Tinggi tabung\nπ = 22/7 atau 3,14", 505),
        ("Tex_Ch5_Bp_Cylinder_2.png", "TABUNG (BANGUN 3D)", diag_tabung_v, "RUMUS VOLUME", "V = π × r² × t", "r = Jari-jari alas\nt = Tinggi tabung\nLa = π × r²", 506),
        ("Tex_Ch5_Bp_Cylinder_3.png", "BALING KINCIR (1 BILAH)", diag_baling_kincir, "LUAS BALING-BALING", "L = p × l", "1 bilah persegi panjang\np = Panjang bilah\nl = Lebar bilah\nPasang 4 bilah identik", 509),
        ("Tex_Ch5_Bp_Cuboid_1.png", "BALOK (JARING-JARING)", lambda bp, d, w, h: diag_balok_lp_or_v(bp, d, w, h, True), "LUAS PERMUKAAN", "Lp = 2×(pl + pt + lt)", "p = Panjang\nl = Lebar\nt = Tinggi", 507),
        ("Tex_Ch5_Bp_Cuboid_2.png", "BALOK (BANGUN 3D)", lambda bp, d, w, h: diag_balok_lp_or_v(bp, d, w, h, False), "RUMUS VOLUME", "V = p × l × t", "p = Panjang\nl = Lebar\nt = Tinggi", 508),
    ]
    for fname, title, diag, rtag, rtxt, chip_txt, seed in ch5_specs:
        im = create_materi_blueprint_base(title, diag, rtag, rtxt, has_answer_box=False, side_chip_text=chip_txt, seed=seed)
        im.save(os.path.join(CH5_BOARD_DIR, fname))

    print("All PNGs generated successfully!")


if __name__ == "__main__":
    main()
