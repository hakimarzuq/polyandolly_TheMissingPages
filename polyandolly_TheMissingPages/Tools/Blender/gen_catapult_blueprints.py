"""Generate matching 1024x1024 Figcraft blueprint cards for Chapter 4 Fase 3 Catapult."""

import os
from PIL import Image, ImageDraw, ImageFont

BASE_TEX = r"Assets\Assets\Textures\Chapter4\Chalkboard\Tex_Ch4_Mat_Lingkaran_L.png"
OUT_DIR = r"Assets\Assets\Textures\Chapter4\Chalkboard"


def load_font(size, bold=True):
    candidates = [
        r"C:\Windows\Fonts\seguisb.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
        r"C:\Windows\Fonts\calibrib.ttf" if bold else r"C:\Windows\Fonts\calibri.ttf",
    ]
    for c in candidates:
        if os.path.exists(c):
            return ImageFont.truetype(c, size)
    return ImageFont.load_default()


def draw_centered_text(draw, xy, text, font, fill):
    bbox = draw.textbbox((0, 0), text, font=font)
    w = bbox[2] - bbox[0]
    h = bbox[3] - bbox[1]
    draw.text((xy[0] - w / 2 - bbox[0], xy[1] - h / 2 - bbox[1]), text, font=font, fill=fill)


def draw_badge(draw, cx, cy, text, font):
    bbox = draw.textbbox((0, 0), text, font=font)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    pad_x, pad_y = 18, 10
    x0, y0 = cx - tw / 2 - pad_x, cy - th / 2 - pad_y
    x1, y1 = cx + tw / 2 + pad_x, cy + th / 2 + pad_y
    draw.rounded_rectangle([x0 + 2, y0 + 3, x1 + 2, y1 + 3], radius=10, fill=(10, 22, 54, 150))
    draw.rounded_rectangle([x0, y0, x1, y1], radius=10, fill=(17, 36, 79, 255), outline=(245, 200, 62, 255), width=3)
    draw_centered_text(draw, (cx, cy), text, font, (255, 255, 255, 255))


def make_clean_template():
    im = Image.open(BASE_TEX).convert("RGBA")
    draw = ImageDraw.Draw(im)
    # 1. Clear top header pill interior cleanly (wide badge to fit long titles!)
    draw.rounded_rectangle([296, 29, 728, 83], radius=12, fill=(242, 232, 208, 255), outline=(200, 185, 155, 255), width=3)
    # Redraw little masking tape strip on top edge of badge from original
    orig = Image.open(BASE_TEX).convert("RGBA")
    tape = orig.crop((450, 10, 574, 46))
    im.alpha_composite(tape, (450, 10))

    # 2. Rebuild clean blue low-poly grid center (clear old circle diagram x=100..924, y=135..645)
    # Tile clean grid patches from top/bottom clean strip (y=130..200) smoothly or draw uniform blueprint blue + faint grid!
    draw.rectangle([92, 130, 932, 650], fill=(22, 92, 174, 255))
    grid_color = (56, 126, 206, 180)
    for gx in range(92, 935, 76):
        draw.line([(gx, 130), (gx, 650)], fill=grid_color, width=2)
    for gy in range(130, 655, 76):
        draw.line([(92, gy), (932, gy)], fill=grid_color, width=2)

    # 3. Clear entire bottom formula + old answer card region and rebuild full-width enlarged RUMUS card
    d = ImageDraw.Draw(im)
    # Match outer cream paper fill (#FAF6EE)
    d.rectangle([42, 718, 982, 986], fill=(250, 246, 238, 255))
    return im


def build_card(out_name, title_txt, ribbon_txt, formula_txt, unit_txt, diagram_fn):
    im = make_clean_template()
    draw = ImageDraw.Draw(im)

    f_title = load_font(26, True)
    f_ribbon = load_font(22, True)
    f_formula = load_font(48, True)
    f_label = load_font(24, True)

    draw_centered_text(draw, (512, 56), title_txt, f_title, (40, 32, 24, 255))

    # Full-width Enlarged Formula Card (no answer box on blueprint)
    fx0, fy0, fx1, fy1 = 48, 746, 976, 976
    draw.rounded_rectangle([fx0 + 3, fy0 + 4, fx1 + 3, fy1 + 4], radius=14, fill=(40, 26, 14, 55))
    draw.rounded_rectangle([fx0, fy0, fx1, fy1], radius=14, fill=(250, 238, 200, 255), outline=(224, 198, 140, 255), width=3)

    rb_bb = draw.textbbox((0, 0), ribbon_txt, font=f_ribbon)
    tag_right = max(fx0 + 240, fx0 + (rb_bb[2] - rb_bb[0]) + 64)
    draw.polygon([(fx0 + 14, fy0 - 12), (tag_right, fy0 - 12), (tag_right + 16, fy0 + 11), (tag_right, fy0 + 34), (fx0 + 14, fy0 + 34)],
                 fill=(218, 114, 24, 255), outline=(170, 80, 10, 255))
    draw.text((fx0 + 28, fy0 + 11 - (rb_bb[3] - rb_bb[1]) // 2 - rb_bb[1]), ribbon_txt, font=f_ribbon, fill=(255, 252, 245, 255))

    ix0, iy0, ix1, iy1 = fx0 + 18, fy0 + 46, fx1 - 18, fy1 - 20
    draw.rounded_rectangle([ix0, iy0, ix1, iy1], radius=11, fill=(255, 253, 248, 255), outline=(228, 214, 180, 255), width=3)

    f_used = f_formula
    for sz in (48, 42, 36, 32):
        f_test = load_font(sz, True)
        bb = draw.textbbox((0, 0), formula_txt, font=f_test)
        if (bb[2] - bb[0]) <= (ix1 - ix0 - 40):
            f_used = f_test
            break
    draw_centered_text(draw, ((ix0 + ix1) // 2, (iy0 + iy1) // 2), formula_txt, f_used, (18, 44, 92, 255))

    diagram_fn(draw, f_label)
    out_path = os.path.join(OUT_DIR, out_name)
    im.save(out_path)
    print(f"[OK] Generated {out_path}")


def draw_cube_diagram(draw, f_label):
    # Isometric open-top kraft cardboard cube centered around (512, 390)
    cx, cy = 512, 415
    dx, dy = 118, 62
    h = 152

    # Back top rim & open cavity
    top_f = [(cx, cy - h), (cx + dx, cy - h - dy), (cx, cy - h - 2 * dy), (cx - dx, cy - h - dy)]
    left_f = [(cx - dx, cy - h - dy), (cx, cy - h), (cx, cy), (cx - dx, cy - dy)]
    right_f = [(cx, cy - h), (cx + dx, cy - h - dy), (cx + dx, cy - dy), (cx, cy)]

    draw.polygon(left_f, fill=(208, 166, 118, 255), outline=(255, 255, 255, 255), width=4)
    draw.polygon(right_f, fill=(170, 128, 86, 255), outline=(255, 255, 255, 255), width=4)
    draw.polygon(top_f, fill=(104, 72, 46, 255), outline=(255, 255, 255, 255), width=4)

    # Weight sacks visible inside open cube!
    draw.ellipse([cx - 58, cy - h - 2 * dy + 24, cx + 2, cy - h - dy + 24], fill=(198, 168, 116, 255), outline=(70, 48, 30, 255), width=2)
    draw.ellipse([cx - 8, cy - h - 2 * dy + 32, cx + 56, cy - h - dy + 32], fill=(214, 182, 128, 255), outline=(70, 48, 30, 255), width=2)

    # Open flared flaps front-left & front-right
    draw.polygon([(cx - dx, cy - h - dy), (cx, cy - h), (cx + 12, cy - h + 38), (cx - dx + 10, cy - h - dy + 36)], fill=(186, 144, 98, 255), outline=(255, 255, 255, 255), width=3)
    draw.polygon([(cx, cy - h), (cx + dx, cy - h - dy), (cx + dx - 10, cy - h - dy + 36), (cx - 12, cy - h + 38)], fill=(154, 112, 74, 255), outline=(255, 255, 255, 255), width=3)

    # Crisp gold dimension callout line along front-right bottom edge (s)
    p0 = (cx + 12, cy + 16)
    p1 = (cx + dx + 10, cy - dy + 16)
    draw.line([p0, p1], fill=(246, 206, 62, 255), width=5)
    draw.line([(cx + dx - 8, cy - h - dy - 2), (cx + dx - 8, cy - dy)], fill=(246, 206, 62, 255), width=4)
    draw_badge(draw, cx + dx * 0.65, cy - dy * 0.35 + 42, "s = rusuk", f_label)
    draw_badge(draw, cx - dx - 68, cy - h * 0.45 - dy, "Terbuka", f_label)


def draw_balok_diagram(draw, f_label):
    # Long horizontal cardboard beam balok centered around (512, 390)
    cx, cy = 490, 430
    px, py = 210, 42
    lx, ly = 115, -62
    h = 96

    # Top face
    top_f = [(cx - px, cy - h), (cx + px, cy - h), (cx + px + lx, cy - h + ly), (cx - px + lx, cy - h + ly)]
    # Front long face
    front_f = [(cx - px, cy - h), (cx + px, cy - h), (cx + px, cy), (cx - px, cy)]
    # Right end face
    right_f = [(cx + px, cy - h), (cx + px + lx, cy - h + ly), (cx + px + lx, cy + ly), (cx + px, cy)]

    draw.polygon(front_f, fill=(208, 166, 118, 255), outline=(255, 255, 255, 255), width=4)
    draw.polygon(top_f, fill=(224, 186, 138, 255), outline=(255, 255, 255, 255), width=4)
    draw.polygon(right_f, fill=(166, 124, 84, 255), outline=(255, 255, 255, 255), width=4)

    # Dimension arrows p, l, t
    draw.line([(cx - px, cy + 20), (cx + px, cy + 20)], fill=(246, 206, 62, 255), width=5)
    draw_badge(draw, cx, cy + 56, "p (panjang)", f_label)

    draw.line([(cx + px + 14, cy + 10), (cx + px + lx + 14, cy + ly + 10)], fill=(246, 206, 62, 255), width=5)
    draw_badge(draw, cx + px + lx * 0.6 + 44, cy + ly * 0.4 + 24, "l", f_label)

    draw.line([(cx - px - 22, cy - h), (cx - px - 22, cy)], fill=(246, 206, 62, 255), width=5)
    draw_badge(draw, cx - px - 56, cy - h * 0.5, "t", f_label)


def draw_ball_diagram(draw, f_label):
    cx, cy = 512, 385
    r = 164
    draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(206, 166, 120, 255), outline=(255, 255, 255, 255), width=5)
    # Teal/gold segmented paper rings matching Blender capsule!
    draw.arc([cx - r, cy - 52, cx + r, cy + 52], start=0, end=180, fill=(246, 206, 62, 255), width=8)
    draw.arc([cx - 64, cy - r, cx + 64, cy + r], start=270, end=90, fill=(92, 174, 186, 255), width=6)
    # Center point & gold radius r
    draw.line([(cx, cy), (cx + r - 8, cy)], fill=(246, 206, 62, 255), width=6)
    draw.ellipse([cx - 8, cy - 8, cx + 8, cy + 8], fill=(255, 255, 255, 255))
    draw_badge(draw, cx + r * 0.5, cy - 38, "Jari-jari (r)", f_label)


def main():
    build_card(
        "Tex_Ch4_Catapult_Cube.png",
        "KOTAK PEMBERAT (KUBUS)",
        "RUMUS VOLUME",
        "V = s × s × s   (s³)",
        "dm³",
        draw_cube_diagram,
    )
    build_card(
        "Tex_Ch4_Catapult_Balok.png",
        "LENGAN PELONTAR (BALOK)",
        "RUMUS LUAS PERMUKAAN",
        "Lp = 2 × (p·l + p·t + l·t)",
        "cm²",
        draw_balok_diagram,
    )
    build_card(
        "Tex_Ch4_Catapult_Ball.png",
        "KAPSUL BOLA PELINDUNG",
        "RUMUS LUAS PERMUKAAN",
        "Lp = 4 × π × r²",
        "dm²",
        draw_ball_diagram,
    )


if __name__ == "__main__":
    main()
