"""Update Prisma Segitiga blueprints (ta/tp -> t1/t2) and prepare matching TearawayMateri spreads for Fase 3 (no answers, exact same Tearaway art style)."""

import os
import shutil
from PIL import Image, ImageDraw, ImageFont

KUBUS_SRC = r"Assets\Assets\UI\TearawayMateri\Ch5\Ch5_02_Volume_Kubus.png"
BALOK_SRC = r"Assets\Assets\UI\TearawayMateri\Ch2\Ch2_02_Balok.png"
BOLA_SRC = r"Assets\Assets\UI\TearawayMateri\Ch2\Ch2_04_Bola.png"
CH4_MATERI_DIR = r"Assets\Assets\UI\TearawayMateri\Ch4"
PRISM_1_PATH = r"Assets\Assets\Textures\Chapter5\Tex_Ch5_Bp_Prism_1.png"
PRISM_2_PATH = r"Assets\Assets\Textures\Chapter5\Tex_Ch5_Bp_Prism_2.png"


def load_font(size, bold=True):
    for p in ([
        r"C:\Windows\Fonts\trebucbd.ttf" if bold else r"C:\Windows\Fonts\trebuc.ttf",
        r"C:\Windows\Fonts\seguisb.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
    ]):
        if os.path.exists(p):
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def draw_centered(draw, xy, text, font, fill):
    bb = draw.textbbox((0, 0), text, font=font)
    w, h = bb[2] - bb[0], bb[3] - bb[1]
    draw.text((xy[0] - w / 2 - bb[0], xy[1] - h / 2 - bb[1]), text, font=font, fill=fill)


def draw_badge(draw, cx, cy, text, font):
    bb = draw.textbbox((0, 0), text, font=font)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    px, py = 16, 9
    x0, y0, x1, y1 = cx - tw / 2 - px, cy - th / 2 - py, cx + tw / 2 + px, cy + th / 2 + py
    draw.rounded_rectangle([x0 + 2, y0 + 2, x1 + 2, y1 + 2], radius=10, fill=(10, 22, 54, 150))
    draw.rounded_rectangle([x0, y0, x1, y1], radius=10, fill=(17, 36, 79, 255), outline=(245, 200, 62, 255), width=3)
    draw_centered(draw, (cx, cy), text, font, (255, 255, 255, 255))


def patch_prism_blueprints_t1_t2():
    f_badge = load_font(22, True)
    f_formula = load_font(34, True)
    f_note = load_font(23, True)

    im1 = Image.open(PRISM_1_PATH).convert("RGBA")
    d1 = ImageDraw.Draw(im1)
    d1.rectangle([170, 368, 375, 432], fill=(24, 96, 178, 255))
    d1.rectangle([590, 464, 835, 526], fill=(24, 96, 178, 255))
    d1.rounded_rectangle([72, 795, 574, 936], radius=10, fill=(252, 250, 245, 255))
    d1.rounded_rectangle([670, 770, 956, 946], radius=10, fill=(197, 170, 134, 255))
    draw_badge(d1, 268, 400, "Tinggi Alas (t1)", f_badge)
    draw_badge(d1, 705, 495, "Panjang Prisma (t2)", f_badge)
    draw_centered(d1, (323, 865), "V = (½ × a × t1) × t2", f_formula, (22, 42, 78, 255))
    d1.text((685, 795), "a = Alas segitiga", font=f_note, fill=(38, 26, 16, 255))
    d1.text((685, 840), "t1 = Tinggi segitiga", font=f_note, fill=(38, 26, 16, 255))
    d1.text((685, 885), "t2 = Panjang prisma", font=f_note, fill=(38, 26, 16, 255))
    im1.save(PRISM_1_PATH)
    print(f"[OK] Patched {PRISM_1_PATH} -> t1 / t2")

    im2 = Image.open(PRISM_2_PATH).convert("RGBA")
    d2 = ImageDraw.Draw(im2)
    d2.rectangle([482, 195, 675, 258], fill=(24, 96, 178, 255))
    d2.rectangle([700, 368, 912, 434], fill=(24, 96, 178, 255))
    d2.rounded_rectangle([72, 795, 574, 936], radius=10, fill=(252, 250, 245, 255))
    d2.rounded_rectangle([670, 770, 956, 946], radius=10, fill=(197, 170, 134, 255))
    draw_badge(d2, 575, 228, "Tinggi Alas (t1)", f_badge)
    draw_badge(d2, 805, 400, "Panjang Prisma (t2)", f_badge)
    draw_centered(d2, (323, 865), "Lp = (2×La) + (Ka×t2)", f_formula, (22, 42, 78, 255))
    d2.text((685, 795), "La = ½ × a × t1", font=f_note, fill=(38, 26, 16, 255))
    d2.text((685, 840), "Ka = a + b + b", font=f_note, fill=(38, 26, 16, 255))
    d2.text((685, 885), "t2 = Panjang prisma", font=f_note, fill=(38, 26, 16, 255))
    im2.save(PRISM_2_PATH)
    print(f"[OK] Patched {PRISM_2_PATH} -> t1 / t2")


def build_authentic_tab_strip_patches(tab_img_path, labels):
    """Clone the clean 3-tab strip + book corners from authentic Tearaway spreads, rewriting ONLY the 3 tab titles cleanly."""
    # All 3 spreads are 1600x960!
    im_src = Image.open(tab_img_path).convert("RGBA")
    return im_src


def generate_phase3_materi_matching_style():
    os.makedirs(CH4_MATERI_DIR, exist_ok=True)
    im_kubus_base = Image.open(KUBUS_SRC).convert("RGBA")
    im_balok = Image.open(BALOK_SRC).convert("RGBA")
    im_bola = Image.open(BOLA_SRC).convert("RGBA")

    f_tab = load_font(17, True)

    # 1. Ch4_07_Catapult_Kubus.png:
    # Keep im_kubus_base transparent margins & artwork intact; copy ONLY inner book corners + tab strip (interior regions!)
    im1 = im_kubus_base.copy()
    # Tab strip between outer wooden cover & page top (y=46..94, x=150..660) — copy brown wooden cover + tabs from im_balok (which shares identical outer alpha & wood!)
    im1.paste(im_balok.crop((145, 44, 650, 94)), (145, 44))
    # Clear baked red X on right page edge (x=1425..1544, y=122..212) from im_balok
    im1.paste(im_balok.crop((1425, 122, 1544, 212)), (1425, 122))
    # Clear baked bottom-left arrow completely (x=54..156, y=785..895) from im_balok
    im1.paste(im_balok.crop((54, 785, 156, 895)), (54, 785))
    # Clear baked bottom-right arrow & 2/6 counter (x=1318..1554, y=785..895) from im_balok
    im1.paste(im_balok.crop((1318, 785, 1554, 895)), (1318, 785))

    # Draw active yellow on tab 0, inactive light-blue on tab 1 & green on tab 2 cleanly!
    # First paste clean tab 0 active yellow from im_bola, tab 1 blue from im_bola, tab 2 green from im_balok
    im1.paste(im_bola.crop((152, 46, 302, 94)), (152, 46))
    im1.paste(im_bola.crop((302, 48, 452, 94)), (302, 48))
    im1.paste(im_balok.crop((454, 48, 606, 94)), (454, 48))
    d1 = ImageDraw.Draw(im1)
    d1.rectangle([176, 58, 282, 84], fill=(241, 228, 146, 255))
    d1.rectangle([326, 62, 424, 88], fill=(166, 206, 232, 255))
    d1.rectangle([476, 62, 576, 88], fill=(179, 224, 167, 255))
    draw_centered(d1, (229, 71), "Kubus", f_tab, (42, 30, 18, 255))
    draw_centered(d1, (375, 74), "Balok", f_tab, (42, 30, 18, 255))
    draw_centered(d1, (526, 74), "Bola", f_tab, (42, 30, 18, 255))
    out1 = os.path.join(CH4_MATERI_DIR, "Ch4_07_Catapult_Kubus.png")
    im1.save(out1)
    print(f"[OK] Generated Tearaway-matched {out1}")

    # 2. Ch4_08_Catapult_Balok.png:
    # Base from im_balok (Tab 1 already active yellow, ZERO baked buttons/answers!) -> just rename Tab 2 ("Tabung") to "Bola"!
    im2 = im_balok.copy()
    d2 = ImageDraw.Draw(im2)
    d2.rectangle([476, 62, 576, 88], fill=(179, 224, 167, 255))
    draw_centered(d2, (526, 74), "Bola", f_tab, (42, 30, 18, 255))
    out2 = os.path.join(CH4_MATERI_DIR, "Ch4_08_Catapult_Balok.png")
    im2.save(out2)
    print(f"[OK] Generated Tearaway-matched {out2}")

    # 3. Ch4_09_Catapult_Bola.png:
    # Base from im_bola (ZERO baked buttons/answers!), copy clean wooden cover + 3-tab strip from im_balok, then make Tab 2 active yellow ("Bola")
    im3 = im_bola.copy()
    im3.paste(im_balok.crop((145, 44, 665, 94)), (145, 44))
    im3.paste(im_balok.crop((152, 48, 302, 94)), (152, 48))   # Inactive blue tab shape at slot 0
    im3.paste(im_bola.crop((302, 48, 452, 94)), (302, 48))    # Inactive blue tab shape at slot 1
    im3.paste(im_balok.crop((302, 46, 452, 94)), (456, 46))   # Active yellow tab shape at slot 2
    d3 = ImageDraw.Draw(im3)
    d3.rectangle([176, 62, 276, 88], fill=(166, 206, 232, 255))
    d3.rectangle([326, 62, 424, 88], fill=(166, 206, 232, 255))
    d3.rectangle([480, 58, 582, 84], fill=(241, 228, 146, 255))
    draw_centered(d3, (226, 74), "Kubus", f_tab, (42, 30, 18, 255))
    draw_centered(d3, (375, 74), "Balok", f_tab, (42, 30, 18, 255))
    draw_centered(d3, (531, 71), "Bola", f_tab, (42, 30, 18, 255))
    out3 = os.path.join(CH4_MATERI_DIR, "Ch4_09_Catapult_Bola.png")
    im3.save(out3)
    print(f"[OK] Generated Tearaway-matched {out3}")


def main():
    patch_prism_blueprints_t1_t2()
    generate_phase3_materi_matching_style()


if __name__ == "__main__":
    main()
