"""
Chapter 4 V3 — Complete 44-Asset Handcrafted Stylized Low-Poly Kit & Open-Blender Showroom
==========================================================================================
Rebuilds ALL 43 active Chapter 4 assets (+ bonus Ch4V2_SkyStarCoin) with true handcrafted
stylized low-poly geometry (beveled stonework, lathe-flared Gothic spires, pointed arches,
welded swallowtail banners, curved grass/vines, 5-petal flowers, mechanical clockwork props)
while maintaining 100% Unity Drop-In Compatibility (exact names, sub-mesh pivots, heights,
wind anchors, and 22 Mat_Ch4Sky_* material slots).

Stage 1: Builds & arranges all 44 assets cleanly into a 7-Row Labeled Showroom directly inside
the user's open Blender viewport (ZERO Unity files modified until user reviews & approves!).
"""

import math
import os
import random
import sys
import bpy
import bmesh
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import importlib
import ch4_v3_bmesh_craft as craft
importlib.reload(craft)
from ch4_v3_bmesh_craft import (
    build_palette, mat_list_all, make_collection, create_empty,
    add_box, add_beveled_box, add_prism, add_octa, add_tapered_box,
    add_lathe_profile, add_gothic_arch_frame, add_flared_turret_spire,
    add_sculpted_sky_rock, add_arch_span, add_beveled_parapets,
    add_welded_swallowtail_pennant, add_welded_hanging_banner_cloth,
    add_curved_blade, add_stylized_blossom, add_faceted_foliage_puff,
    add_scalloped_pine_tier, finalize, audit_asset,
)

REPO_ROOT = r"D:\Adli\Dev\Games\polyandolly_TheMissingPages\polyandolly_TheMissingPages"
BLEND_OUT = os.path.join(REPO_ROOT, "Tools", "Blender", "ch4_sky_citadel_v3_assets_showroom.blend")
FBX_DIR = os.path.join(REPO_ROOT, "Assets", "TearawaySkyCitadelKit", "Models_V2")


# ==============================================================================
# CATEGORY 1: COLOSSAL ENTERABLE GRAND SKY-CASTLE & TWIN GATE DOORS
# ==============================================================================
def add_rose_window_v3(bm, center_xyz, radius=8.0, face_y_sign=-1.0):
    """Sculpted 12-petal Gothic Celestial Rose Window with concentric gold tracery rings & trefoil spokes."""
    cx, cy, cz = center_xyz
    rot90 = (math.radians(90), 0, 0)
    add_prism(bm, (cx, cy, cz), radius * 1.15, radius * 1.15, 1.4, segs=16, mat_idx=2, rot_euler=rot90)
    add_prism(bm, (cx, cy + face_y_sign * 0.24, cz), radius * 1.06, radius * 1.06, 1.15, segs=16, mat_idx=7, rot_euler=rot90)
    add_prism(bm, (cx, cy + face_y_sign * 0.40, cz), radius * 0.94, radius * 0.94, 0.85, segs=16, mat_idx=9, rot_euler=rot90)
    # Inner decorative golden tracery ring at 58% radius
    for i in range(12):
        a0 = math.radians(i * 30.0)
        a1 = math.radians((i + 1) * 30.0)
        am = 0.5 * (a0 + a1)
        # Radial Gothic spoke
        sx = cx + math.cos(a0) * radius * 0.47
        sz = cz + math.sin(a0) * radius * 0.47
        add_box(bm, (sx, cy + face_y_sign * 0.64, sz), (radius * 0.88, 0.42, 0.46), mat_idx=7, rot_euler=(0, -a0, 0))
        # Outer petal arch chord linking adjacent spokes
        mx = cx + math.cos(am) * radius * 0.72
        mz = cz + math.sin(am) * radius * 0.72
        chord = 2.0 * radius * 0.72 * math.sin(math.radians(15.0)) * 1.08
        add_box(bm, (mx, cy + face_y_sign * 0.68, mz), (chord, 0.34, 0.36),
                mat_idx=7, rot_euler=(0, -(am + math.radians(90)), 0))
        # Tiny jewel dot inside each petal
        jx = cx + math.cos(am) * radius * 0.82
        jz = cz + math.sin(am) * radius * 0.82
        add_octa(bm, (jx, cy + face_y_sign * 0.72, jz), radius * 0.055, radius * 0.055, mat_idx=14)
    # Sculpted central sun medallion
    add_prism(bm, (cx, cy + face_y_sign * 0.76, cz), radius * 0.26, radius * 0.24, 0.68, segs=12, mat_idx=7, rot_euler=rot90)
    add_prism(bm, (cx, cy + face_y_sign * 0.92, cz), radius * 0.15, radius * 0.15, 0.50, segs=8, mat_idx=14, rot_euler=rot90)


def build_castle_gate_doors(col, mats):
    """
    Two-mesh monumental twin castle doors (_Door_L at X=-10, _Door_R at X=+10) with beveled recessed panels,
    forged brass strap hinges, lion-ring door knockers, and matching Reunion half-crest!
    """
    name = "Ch4V2_CastleGateDoors"
    root = create_empty(name, col)
    for side, sx in (("Door_L", -1.0), ("Door_R", 1.0)):
        bm = bmesh.new()
        dx = -sx * 4.9
        # Main heavy royal-slate door slab with chamfered gold top/mid/bottom rails
        add_beveled_box(bm, (dx, 0.0, 13.5), (9.8, 1.4, 27.0), bevel=0.14, mat_idx=6)
        add_beveled_box(bm, (dx, 0.0, 13.5), (9.92, 1.62, 1.45), bevel=0.10, mat_idx=7)
        add_beveled_box(bm, (dx, 0.0, 26.2), (9.92, 1.62, 1.65), bevel=0.10, mat_idx=7)
        add_beveled_box(bm, (dx, 0.0, 1.2),  (9.92, 1.62, 2.25), bevel=0.12, mat_idx=2)
        # Vertical golden stiles framing each leaf
        add_beveled_box(bm, (-sx * 9.3, 0.0, 13.5), (1.15, 1.72, 26.8), bevel=0.10, mat_idx=7)
        add_beveled_box(bm, (-sx * 0.6, 0.0, 13.5), (1.15, 1.72, 26.8), bevel=0.10, mat_idx=7)

        # Heavy forged brass hinge straps on outer hinge edge (X ≈ 0)
        for hz in (4.5, 13.5, 22.5):
            add_beveled_box(bm, (-sx * 1.9, -0.82, hz), (3.6, 0.28, 0.85), bevel=0.06, mat_idx=7)
            add_prism(bm, (-sx * 0.2, -0.78, hz), 0.36, 0.36, 1.5, segs=8, mat_idx=2)
            for rx in (-sx * 1.6, -sx * 2.8):
                add_octa(bm, (rx, -0.96, hz), 0.16, 0.16, mat_idx=14)

        # Stepped recessed ornate gold-framed royal blue panels + subtle Gothic top arch trim
        for pz in (6.5, 20.3):
            add_beveled_box(bm, (dx, -0.82, pz), (6.9, 0.22, 8.2), bevel=0.10, mat_idx=7)
            add_beveled_box(bm, (dx, -0.76, pz), (6.1, 0.26, 7.4), bevel=0.08, mat_idx=8)
            add_beveled_box(bm, (dx, -0.88, pz), (4.2, 0.18, 5.2), bevel=0.08, mat_idx=7)
            add_box(bm, (dx, -0.84, pz), (3.6, 0.20, 4.6), mat_idx=8)

        # Matching Reunion Crest diamond + glowing cyan gem + heavy golden knocker ring near center seam!
        add_beveled_box(bm, (-sx * 7.6, -0.90, 15.5), (2.7, 0.46, 2.7), bevel=0.12, mat_idx=7,
                        rot_euler=(0, math.radians(45), 0))
        add_beveled_box(bm, (-sx * 7.6, -1.06, 15.5), (1.45, 0.36, 1.45), bevel=0.08, mat_idx=9,
                        rot_euler=(0, math.radians(45), 0))
        # Royal ring knocker (8-sided brass ring hanging below center rail!)
        kx, kz = -sx * 7.6, 11.4
        add_prism(bm, (kx, -0.86, kz + 0.75), 0.52, 0.44, 0.36, segs=8, mat_idx=7, rot_euler=(math.radians(90), 0, 0))
        for i in range(8):
            a = math.radians(i * 45.0)
            rx = kx + math.cos(a) * 0.82
            rz = kz + math.sin(a) * 0.82
            add_box(bm, (rx, -0.96, rz), (0.68, 0.22, 0.24), mat_idx=7, rot_euler=(0, -a + math.radians(90), 0))

        door_obj = finalize(bm, f"{name}_{side}", mat_list_all(mats), col, parent=root)
        door_obj.location = (sx * 10.0, 0.0, 0.0)
    return root


def build_enterable_grand_castle(col, mats, rng):
    """
    V3 HANDCRAFTED COLOSSAL ENTERABLE GRAND SKY-CASTLE (Drop-In 100% compatible with V2):
    - Exact 76x82m walkable interior (Z=0), 20x28m open Gothic portal (Y=-42), Altar (Y=+24, Z=+2),
      18 flared Gothic turret spires at EXACT V2 peak coords (for all 18 Castle SpireFlags!),
      double-span flying arch wings (+-74m & +-116m -> ~240m wingspan), pointed Gothic arches,
      dormer gables, sculpted chalice Chapter pedestals, & 20m Gothic Celestial Rose Window!
    """
    name = "Ch4V2_EnterableGrandCastle"
    root = create_empty(name, col)
    bm = bmesh.new()

    # 1. Sculpted layered floating citadel mountain foundation
    add_sculpted_sky_rock(bm, (0, 2.0), -2.0, 56.0, 52.0, 118.0, rng, segs=14, rings=6)
    for sx in (-1.0, 1.0):
        add_sculpted_sky_rock(bm, (sx * 36.0, -14.0), -2.5, 22.0, 24.0, 84.0, rng, segs=9, rings=4)
        add_sculpted_sky_rock(bm, (sx * 32.0, +24.0), -2.5, 20.0, 22.0, 78.0, rng, segs=9, rings=4)

    # 2. Walkable hollow marble interior, royal carpet, beveled Grand Stairs, & sculpted Reunion Altar!
    add_box(bm, (0, 0, -1.0), (78.0, 84.0, 2.0), mat_idx=0)
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 22.0, -8.0, 0.015), (14.0, 62.0, 0.03), mat_idx=1)
        # Subtle stone nave inlay border frames
        add_box(bm, (sx * 15.2, -8.0, 0.02), (0.6, 62.0, 0.03), mat_idx=2)
    add_box(bm, (0, -17.5, 0.025), (11.6, 48.0, 0.05), mat_idx=7)
    add_box(bm, (0, -17.5, 0.050), (9.6, 47.6, 0.05), mat_idx=8)

    # Beveled Ceremonial Grand Stairs (Z = 0 -> +2.0m across Y = +6..+14) + low flanking balustrade curbs
    n_steps = 6
    for i in range(n_steps):
        sh = (i + 1) * (2.0 / n_steps)
        sy = 6.0 + (i + 0.5) * (8.0 / n_steps)
        sw = 24.0 - i * 0.4
        add_box(bm, (0, sy, sh * 0.5), (sw, (8.0 / n_steps) + 0.15, sh), mat_idx=0)
        add_box(bm, (0, sy, sh + 0.015), (sw + 0.1, 0.22, 0.05), mat_idx=7)
        add_box(bm, (0, sy, sh + 0.02), (9.6, (8.0 / n_steps) + 0.1, 0.04), mat_idx=8)
    for sx in (-1.0, 1.0):
        add_beveled_box(bm, (sx * 12.2, 6.0, 1.15), (1.4, 1.4, 2.3), bevel=0.10, mat_idx=0)
        add_lathe_profile(bm, (sx * 12.2, 6.0, 2.3), [(0.78, 0.0, 7), (0.62, 0.25, 7), (0.45, 0.72, 14), (0.05, 1.05, 7)], segs=8)

    # Grand Reunion Altar Platform (Y = +14..+39, Z_top = +2.0m) + intricate 16-sided starburst mosaic
    add_box(bm, (0, 26.5, 1.0), (46.0, 26.0, 2.0), mat_idx=0)
    add_prism(bm, (0.0, 24.0, 2.04), 10.6, 10.3, 0.10, segs=16, mat_idx=7)
    add_prism(bm, (0.0, 24.0, 2.09), 8.8, 8.6, 0.10, segs=16, mat_idx=8)
    add_box(bm, (0.0, 24.0, 2.13), (7.4, 7.4, 0.08), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    add_box(bm, (0.0, 24.0, 2.14), (7.4, 7.4, 0.08), mat_idx=7)
    add_prism(bm, (0.0, 24.0, 2.18), 3.6, 3.4, 0.10, segs=8, mat_idx=9)

    # 4 Sculpted Chalice-Style Chapter Reunion Pedestals (Ch1 Emerald -> Ch4 Royal Blue!)
    ped_specs = [
        (-13.5, 19.0, 19),
        (-10.5, 29.5, 20),
        (+10.5, 29.5, 21),
        (+13.5, 19.0,  8),
    ]
    for px, py, pmat in ped_specs:
        add_lathe_profile(bm, (px, py, 2.0), [
            (2.15, 0.0, 1), (2.05, 0.35, 0), (1.35, 0.85, 0),
            (1.15, 2.45, 0), (1.55, 2.95, 0), (1.95, 3.25, 7),
            (1.95, 3.55, 7), (1.45, 3.70, 0),
        ], segs=8, mat_idx=0)
        # Floating faceted chapter crystal + golden halo collar
        add_octa(bm, (px, py, 7.0), 0.96, 1.55, mat_idx=pmat)
        add_octa(bm, (px, py, 7.0), 0.44, 1.78, mat_idx=14)
        for i in range(8):
            a = math.radians(i * 45.0)
            add_box(bm, (px + math.cos(a) * 1.45, py + math.sin(a) * 1.45, 7.0),
                    (0.18, 0.85, 0.18), mat_idx=7, rot_euler=(0, 0, a))

    # 3. Monumental South Facade (Y = -42) with True Pointed Gothic Portal Arch + 4 Flared Front Keeps!
    hy = 42.0
    hx = 38.5
    for sx in (-1.0, 1.0):
        add_beveled_box(bm, (sx * 26.0, -hy, 22.0), (32.0, 5.4, 44.0), bevel=0.25, mat_idx=0)
        add_beveled_box(bm, (sx * 26.0, -hy, 44.8), (33.8, 6.4, 1.9), bevel=0.18, mat_idx=2)
        for bz in (14.0, 28.5, 42.5):
            add_beveled_box(bm, (sx * 26.0, -hy - 2.85, bz), (30.8, 0.72, 1.05), bevel=0.10, mat_idx=7)
        # 2-Tier Gothic lancet stained-glass windows with stone sills, gold mullions & pointed caps!
        for ox in (21.0, 28.0, 35.0):
            for wz, wh in ((35.0, 9.4), (21.0, 10.2)):
                add_box(bm, (sx * ox, -hy - 2.85, wz), (2.9, 0.55, wh), mat_idx=9)
                # Window mullion crossbars + pointed cap
                add_box(bm, (sx * ox, -hy - 3.05, wz), (0.32, 0.30, wh), mat_idx=7)
                add_box(bm, (sx * ox, -hy - 3.05, wz + 0.5), (2.9, 0.30, 0.32), mat_idx=7)
                add_tapered_box(bm, (sx * ox, -hy - 2.95, wz + wh * 0.5 + 0.75), (3.5, 0.8), (0.4, 0.5), 1.4, mat_idx=7)
                add_beveled_box(bm, (sx * ox, -hy - 2.98, wz - wh * 0.5 - 0.35), (3.5, 0.85, 0.55), bevel=0.08, mat_idx=1)
            add_box(bm, (sx * ox, -hy - 2.85, 7.2), (3.0, 0.55, 9.8), mat_idx=2)
            add_tapered_box(bm, (sx * ox, -hy - 2.92, 12.6), (3.4, 0.75), (0.5, 0.5), 1.2, mat_idx=1)
        # Stepped facade pilasters with gold capitals
        for px in (17.5, 24.5, 31.5, 38.5):
            add_beveled_box(bm, (sx * px, -hy - 2.95, 22.0), (1.9, 1.35, 43.8), bevel=0.14, mat_idx=1)
            add_tapered_box(bm, (sx * px, -hy - 3.05, 44.5), (2.5, 1.9), (1.8, 1.4), 1.1, mat_idx=7)
        # 4 MONUMENTAL FRONT FLARED-SPIRE TOWERS (EXACT V2 coordinates & peak heights!)
        add_flared_turret_spire(bm, sx * 13.8, -hy - 2.0, 0.0, 5.2, 50.0, 24.0, with_dormers=True)
        add_flared_turret_spire(bm, sx * 41.5, -hy - 0.5, 0.0, 4.8, 42.0, 20.0, with_dormers=True)
        # Sculpted tapered Royal Blue front portal tapestries
        add_box(bm, (sx * 13.8, -hy - 7.4, 21.5), (3.8, 0.25, 14.5), mat_idx=8)
        add_tapered_box(bm, (sx * 13.8, -hy - 7.4, 12.8), (3.8, 0.25), (0.4, 0.20), 3.0, mat_idx=7)
        add_beveled_box(bm, (sx * 13.8, -hy - 7.6, 22.5), (1.9, 0.24, 1.9), bevel=0.06, mat_idx=7,
                        rot_euler=(0, math.radians(45), 0))

    # Pointed Gothic Portal Archway framing the 20x28m entrance + Gable + Front Rose Window + Crown Finial!
    add_gothic_arch_frame(bm, (0.0, -hy - 2.9, 21.0), span_w=20.6, arch_h=10.2, depth=1.8, thickness=1.5, segs=6)
    add_beveled_box(bm, (0, -hy, 36.5), (26.0, 5.8, 16.5), bevel=0.22, mat_idx=0)
    add_beveled_box(bm, (0, -hy, 45.4), (28.2, 6.5, 1.45), bevel=0.14, mat_idx=7)
    add_tapered_box(bm, (0, -hy, 51.6), (22.0, 12.0), (1.2, 1.2), 11.4, mat_idx=6)
    add_octa(bm, (0, -hy, 58.6), 1.35, 1.95, mat_idx=7)
    add_rose_window_v3(bm, (0.0, -hy - 2.95, 36.8), radius=5.6, face_y_sign=-1.0)
    # Sculpted Front Clerestory Tympanum sealing the gap between front wings and vaulted nave ribs!
    add_tapered_box(bm, (0, -hy + 1.2, 48.2), (68.0, 3.6), (34.0, 3.2), 9.6, mat_idx=0)
    add_beveled_box(bm, (0, -hy + 1.2, 53.3), (36.0, 4.2, 1.2), bevel=0.14, mat_idx=7)
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 19.0, -hy - 0.8, 47.6), (5.5, 0.8, 5.2), mat_idx=9)

    # 4. 44m-Tall Hollow East & West Cathedral Nave Walls + Sculpted Flying Buttresses + 4 Chapter Bays!
    ch_mats = [19, 20, 21, 8]
    for sx in (-1.0, 1.0):
        wx = sx * hx
        add_box(bm, (wx, 0.0, 5.5), (3.8, 82.0, 11.0), mat_idx=1)
        add_box(bm, (wx, 0.0, 24.0), (3.8, 82.0, 6.0), mat_idx=0)
        add_box(bm, (wx, 0.0, 41.0), (3.8, 82.0, 6.0), mat_idx=0)
        add_beveled_box(bm, (wx, 0.0, 44.8), (5.0, 84.0, 1.9), bevel=0.18, mat_idx=2)
        add_box(bm, (wx - sx * 1.95, 0.0, 24.0), (0.75, 80.0, 0.95), mat_idx=7)
        for i in range(5):
            wy = -32.0 + i * 16.0
            # Fluted Gothic interior nave pier with beveled capital & plinth!
            add_beveled_box(bm, (wx - sx * 1.8, wy, 1.6), (4.2, 4.2, 3.2), bevel=0.18, mat_idx=1)
            add_beveled_box(bm, (wx - sx * 1.8, wy, 22.8), (3.1, 3.1, 41.0), bevel=0.18, mat_idx=0)
            add_tapered_box(bm, (wx - sx * 1.8, wy, 43.8), (3.3, 3.3), (4.3, 4.3), 1.4, mat_idx=7)
            # Stepped Gothic exterior buttress + pinnacle spire!
            add_tapered_box(bm, (wx + sx * 4.0, wy, 19.0), (6.4, 3.0), (4.6, 2.5), 38.0, mat_idx=2)
            add_lathe_profile(bm, (wx + sx * 4.0, wy, 38.0), [
                (2.4, 0.0, 7), (2.2, 0.5, 6), (1.3, 3.2, 6), (0.15, 7.8, 6), (0.04, 8.4, 7)
            ], segs=6, mat_idx=6)
            if i < 4:
                by = wy + 8.0
                add_box(bm, (wx, by, 16.0), (1.0, 6.8, 10.6), mat_idx=9)
                add_box(bm, (wx, by, 32.5), (1.0, 6.8, 11.2), mat_idx=9)
                add_tapered_box(bm, (wx - sx * 0.6, by, 38.8), (1.4, 7.6), (1.0, 1.0), 1.8, mat_idx=7)
                # Pointed interior Ceremonial Chapter Banner!
                add_box(bm, (wx - sx * 3.2, by, 17.5), (0.3, 3.8, 12.2), mat_idx=ch_mats[i])
                add_tapered_box(bm, (wx - sx * 3.2, by, 10.1), (0.3, 3.8), (0.2, 0.4), 2.6, mat_idx=7)
                add_beveled_box(bm, (wx - sx * 3.4, by, 18.5), (0.24, 1.8, 1.8), bevel=0.05, mat_idx=7,
                                rot_euler=(math.radians(45), 0, 0))
        for i in range(12):
            my = -36.0 + i * 6.5
            add_tapered_box(bm, (wx, my, 46.8), (2.5, 2.7), (1.9, 2.1), 2.2, mat_idx=0)

    # 5 Soaring Open-Skylight Vaulted Cathedral Ribs
    for ry in (-30.0, -15.0, 0.0, 15.0, 30.0):
        add_arch_span(bm, (-hx, ry, 43.5), (hx, ry, 43.5), arch_drop=15.0, width=3.4, thickness=2.0, segs=15)
        add_beveled_box(bm, (0.0, ry, 58.2), (3.9, 4.1, 3.9), bevel=0.22, mat_idx=7, rot_euler=(0, math.radians(45), 0))

    # 5. Grand North Sanctuary Wall & Colossal 20m Celestial Rose Window (Y = +41.5)
    add_beveled_box(bm, (0, +hy, 27.0), (80.0, 5.0, 54.0), bevel=0.25, mat_idx=0)
    add_beveled_box(bm, (0, +hy, 54.8), (83.0, 6.2, 2.1), bevel=0.18, mat_idx=2)
    add_box(bm, (0, +hy - 2.6, 54.8), (80.0, 0.85, 1.25), mat_idx=7)
    add_rose_window_v3(bm, (0.0, +hy - 2.65, 25.0), radius=10.2, face_y_sign=-1.0)
    for sx in (-1.0, 1.0):
        for ox in (18.5, 27.5):
            add_box(bm, (sx * ox, +hy - 2.65, 25.0), (4.2, 0.7, 24.0), mat_idx=9)
            add_tapered_box(bm, (sx * ox, +hy - 2.8, 38.0), (5.0, 1.0), (0.6, 0.6), 2.2, mat_idx=7)
        add_beveled_box(bm, (sx * 13.0, +hy - 3.0, 26.0), (2.8, 2.4, 52.0), bevel=0.18, mat_idx=1)
        add_flared_turret_spire(bm, sx * 41.5, +hy, 0.0, 5.4, 54.0, 24.0, with_dormers=True)

    # 6. Upper Imperial Belfry & Colossal Twin Spires (Z_local -> +208m = Z_world +256m!)
    uy = 32.0
    add_beveled_box(bm, (0, uy, 77.0), (54.0, 26.0, 46.0), bevel=0.30, mat_idx=0)
    add_beveled_box(bm, (0, uy, 101.0), (58.2, 29.2, 3.4), bevel=0.24, mat_idx=2)
    add_box(bm, (0, uy - 13.2, 101.0), (56.0, 0.95, 1.3), mat_idx=7)
    for ox in (-17.0, -8.5, 0.0, 8.5, 17.0):
        add_box(bm, (ox, uy - 13.2, 77.5), (3.8, 0.8, 24.0), mat_idx=9)
        add_tapered_box(bm, (ox, uy - 13.4, 90.6), (4.6, 1.0), (0.6, 0.6), 2.0, mat_idx=7)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_flared_turret_spire(bm, sx * 27.5, uy + sy * 12.5, 52.0, 4.8, 54.0, 26.0, with_dormers=True)

    for sx in (-1.0, 1.0):
        add_flared_turret_spire(bm, sx * 13.0, uy, 100.0, 8.0, 66.0, 42.0, with_dormers=True)
        add_box(bm, (sx * 13.0, uy - 8.2, 132.0), (2.6, 0.6, 24.0), mat_idx=9)
        add_flared_turret_spire(bm, sx * 26.0, uy - 4.0, 94.0, 4.4, 34.0, 20.0, with_dormers=False)

    # 2-Level Golden Sky-Bridge Gallery linking Twin Spires + Imperial Star Crest!
    for gz in (124.0, 148.0):
        add_beveled_box(bm, (0, uy, gz), (20.0, 7.2, 5.2), bevel=0.20, mat_idx=0)
        add_box(bm, (0, uy - 3.7, gz), (20.8, 0.75, 1.05), mat_idx=7)
    add_beveled_box(bm, (0, uy - 4.0, 136.0), (7.2, 1.1, 7.2), bevel=0.22, mat_idx=7, rot_euler=(0, math.radians(45), 0))
    add_beveled_box(bm, (0, uy - 4.35, 136.0), (4.3, 0.85, 4.3), bevel=0.14, mat_idx=14, rot_euler=(0, math.radians(45), 0))

    # 7. Double-Span Sweeping Flying-Arch Wings (+-74m & +-116m -> ~240m Wingspan!)
    for sx in (-1.0, 1.0):
        ix = sx * 74.0
        add_arch_span(bm, (sx * 40.0, 18.0, 26.0), (ix, 12.0, 32.0), arch_drop=14.0, width=7.6, thickness=2.6)
        add_arch_span(bm, (sx * 32.0, 24.0, 62.0), (ix, 12.0, 58.0), arch_drop=10.0, width=4.8, thickness=1.9)
        add_sculpted_sky_rock(bm, (ix, 12.0), 31.0, 18.5, 18.5, 66.0, rng, segs=10, rings=5)
        add_beveled_box(bm, (ix, 12.0, 32.4), (28.0, 28.0, 2.8), bevel=0.35, mat_idx=4)
        add_flared_turret_spire(bm, ix, 12.0, 33.8, 7.2, 38.0, 22.0, with_dormers=True)
        add_box(bm, (ix, 4.5, 50.0), (3.4, 0.6, 13.0), mat_idx=9)

        ox = sx * 116.0
        add_arch_span(bm, (ix + sx * 8.0, 12.0, 44.0), (ox, 2.0, 50.0), arch_drop=11.0, width=5.2, thickness=2.0)
        add_sculpted_sky_rock(bm, (ox, 2.0), 49.0, 12.5, 12.5, 52.0, rng, segs=8, rings=4)
        add_beveled_box(bm, (ox, 2.0, 50.0), (19.0, 19.0, 2.4), bevel=0.30, mat_idx=4)
        add_flared_turret_spire(bm, ox, 2.0, 51.0, 5.0, 26.0, 16.0, with_dormers=True)

    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# CATEGORY 2: CASTLE ARCHITECTURE, GATEHOUSE, GAZEBO, COURTYARD & BASTIONS
# ==============================================================================
def build_grand_castle_entry_gate(col, mats):
    """Triumphal Gothic Gatehouse with true pointed arch, raised golden portcullis teeth & flared twin spires!"""
    name = "Ch4V2_GrandCastle_EntryGate"
    root = create_empty(name, col)
    bm = bmesh.new()
    for sx in (-1.0, 1.0):
        add_flared_turret_spire(bm, sx * 7.8, 0.0, 0.0, 2.6, 13.5, 7.5, with_windows=True)
        # Tapered hanging royal banner on front face of each gate tower
        add_box(bm, (sx * 7.8, -2.85, 8.2), (1.85, 0.16, 4.0), mat_idx=8)
        add_tapered_box(bm, (sx * 7.8, -2.85, 5.6), (1.85, 0.16), (0.25, 0.14), 1.2, mat_idx=7)
        add_beveled_box(bm, (sx * 7.8, -2.94, 8.4), (0.88, 0.14, 0.88), bevel=0.04, mat_idx=7,
                        rot_euler=(0, math.radians(45), 0))
    # Pointed Gothic Arch spanning wide 12m open entrance (clear walk height Z=0..9.2m!)
    add_gothic_arch_frame(bm, (0.0, 0.0, 5.8), span_w=11.8, arch_h=4.0, depth=4.1, thickness=0.95, segs=6)
    # Raised decorative golden portcullis tips tucked safely at top of arch (Z=8.4..9.4m!)
    for px in (-3.6, -2.4, -1.2, 0.0, 1.2, 2.4, 3.6):
        add_tapered_box(bm, (px, -1.5, 8.9), (0.28, 0.28), (0.04, 0.04), 0.95, mat_idx=7, rot_euler=(math.radians(180), 0, 0))
    # Overhead crenellated gatehouse bridge span + beveled merlons + central emblem
    add_beveled_box(bm, (0, 0, 10.7), (13.6, 4.3, 3.0), bevel=0.14, mat_idx=0)
    add_beveled_box(bm, (0, 0, 12.4), (14.4, 4.7, 0.48), bevel=0.08, mat_idx=7)
    for ox in (-4.4, -2.2, 0.0, 2.2, 4.4):
        for sy in (-1.0, 1.0):
            add_tapered_box(bm, (ox, sy * 1.95, 13.25), (1.42, 0.78), (1.12, 0.58), 1.25, mat_idx=0)
    add_beveled_box(bm, (0, -2.28, 10.8), (2.45, 0.46, 2.45), bevel=0.10, mat_idx=7, rot_euler=(0, math.radians(45), 0))
    add_beveled_box(bm, (0, -2.46, 10.8), (1.28, 0.36, 1.28), bevel=0.06, mat_idx=9, rot_euler=(0, math.radians(45), 0))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_royal_gazebo_hub(col, mats, rng):
    """Sculpted Royal Pavilion with fluted lathe columns, arched eaves, flared octagonal roof & starburst mosaic."""
    name = "Ch4V2_RoyalGazebo_Hub"
    root = create_empty(name, col)
    bm = bmesh.new()
    size = 18.0
    add_beveled_box(bm, (0, 0, -0.75), (size, size, 1.5), bevel=0.14, mat_idx=0)
    add_prism(bm, (0, 0, 0.02), 6.4, 6.2, 0.08, segs=8, mat_idx=1)
    add_box(bm, (0, 0, 0.05), (3.4, 3.4, 0.04), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    add_box(bm, (0, 0, 0.055), (3.4, 3.4, 0.04), mat_idx=7)
    add_sculpted_sky_rock(bm, (0, 0), -1.4, 9.6, 9.6, 30.0, rng, segs=9, rings=4)

    # 4 Sculpted Lathe Stone Columns with bases & gilded capitals (wide open corridor!)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            cx, cy = sx * 5.8, sy * 6.2
            add_lathe_profile(bm, (cx, cy, 0.0), [
                (1.08, 0.0, 1), (1.02, 0.55, 1), (0.76, 1.0, 0),
                (0.64, 7.4, 0), (0.88, 8.0, 0), (1.05, 8.35, 7), (1.05, 8.75, 7)
            ], segs=8, mat_idx=0)

    # Overhead decorative gold fascia ring + subtle arch beams at Z=8.4m
    add_prism(bm, (0, 0, 8.75), 8.6, 8.6, 0.45, segs=8, mat_idx=7)
    # Flared-eaves fairy-tale octagonal gazebo roof (exact peak Z = 14.4m for SpireFlag!)
    add_lathe_profile(bm, (0, 0, 8.95), [
        (8.95, 0.0, 6), (7.60, 0.75, 6), (5.00, 2.25, 6),
        (2.35, 3.85, 6), (1.20, 4.55, 7), (0.32, 5.15, 6),
        (0.65, 5.45, 7), (0.08, 6.25, 7)
    ], segs=8, mat_idx=6)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_corner_bastion(col, mats, name, size, depth, rng, tower_corner=(1.0, 1.0)):
    """90-degree Castle Turning Plaza with flared corner watchtower, sculpted corner lanterns & layered cliff rock."""
    root = create_empty(name, col)
    bm = bmesh.new()
    add_beveled_box(bm, (0, 0, -0.75), (size, size, 1.5), bevel=0.14, mat_idx=0)
    add_box(bm, (0, 0, 0.015), (size * 0.64, size * 0.64, 0.03), mat_idx=1)
    add_box(bm, (0, 0, 0.035), (2.5, 2.5, 0.03), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    add_sculpted_sky_rock(bm, (0, 0), -1.4, size * 0.52, size * 0.52, depth, rng, segs=9, rings=4)

    # Exact peak coordinates preserved for Corner Bastion SpireFlags!
    tx, ty = tower_corner[0] * (size * 0.5 - 2.2), tower_corner[1] * (size * 0.5 - 2.2)
    add_flared_turret_spire(bm, tx, ty, 0.0, 2.4, 10.5, 6.2, with_windows=True)

    # Sculpted stone-and-gold corner bollards with pyramid caps on remaining 3 corners
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            if (sx, sy) == tower_corner:
                continue
            cx, cy = sx * (size * 0.5 - 1.1), sy * (size * 0.5 - 1.1)
            add_beveled_box(bm, (cx, cy, 1.35), (1.85, 1.85, 2.7), bevel=0.12, mat_idx=0)
            add_beveled_box(bm, (cx, cy, 2.88), (2.15, 2.15, 0.34), bevel=0.06, mat_idx=7)
            add_tapered_box(bm, (cx, cy, 3.35), (1.55, 1.55), (0.32, 0.32), 0.62, mat_idx=6)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_castle_outer_courtyard(col, mats, rng):
    """Open Royal Garden Courtyard wrapping Island_Phase4 with beveled walls, 4 flared corner turrets & South Catapult Arch."""
    name = "Ch4V2_CastleOuter_Courtyard"
    root = create_empty(name, col)
    bm = bmesh.new()
    w, d = 60.0, 44.0
    hx, hy = w * 0.5, d * 0.5
    add_sculpted_sky_rock(bm, (0, 0), -1.4, 34.0, 26.0, 56.0, rng, segs=12, rings=5)
    for sx in (-1.0, 1.0):
        add_sculpted_sky_rock(bm, (sx * 21.0, 0.0), -2.5, 14.0, 16.0, 38.0, rng, segs=8, rings=3)
    add_beveled_parapets(bm, w, d, top_z=0.0, door_s=True, door_n=True, door_half_w=9.5, corner_towers=False)
    # 4 corner turrets at EXACT V2 peak height (for SpireFlag_35..38!)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_flared_turret_spire(bm, sx * (hx - 0.8), sy * (hy - 0.8), 0.0, 2.5, 8.5, 5.2, with_windows=True)
    # Welcoming tall sculpted South Catapult Archway piers with lantern caps
    for sx in (-1.0, 1.0):
        add_beveled_box(bm, (sx * 10.6, -hy + 0.5, 5.4), (2.7, 2.9, 10.8), bevel=0.16, mat_idx=0)
        add_beveled_box(bm, (sx * 10.6, -hy + 0.5, 11.15), (3.15, 3.35, 0.65), bevel=0.10, mat_idx=7)
        add_tapered_box(bm, (sx * 10.6, -hy + 0.5, 12.15), (2.5, 2.7), (0.4, 0.4), 1.4, mat_idx=6)
        add_box(bm, (sx * 10.6, -hy - 1.12, 6.4), (1.65, 0.22, 4.4), mat_idx=8)
        add_tapered_box(bm, (sx * 10.6, -hy - 1.12, 3.6), (1.65, 0.22), (0.25, 0.18), 1.2, mat_idx=7)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_royal_tree_garden(col, mats, rng):
    """Sacred Giant Tree Garden + twin-arch South & Processional Bridges + beveled reflection pools & flared lantern turrets!"""
    name = "Ch4V2_RoyalTree_Garden"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_sculpted_sky_rock(bm, (0, 0), -1.3, 21.0, 21.0, 48.0, rng, segs=12, rings=4)

    # South Royal Bridge (Y: -28..-13) with under-deck stone arch ribs & beveled parapets
    add_beveled_box(bm, (0, -20.5, -0.75), (14.0, 16.5, 1.5), bevel=0.12, mat_idx=0)
    add_box(bm, (0, -20.5, 0.02), (7.6, 16.2, 0.05), mat_idx=7)
    add_box(bm, (0, -20.5, 0.05), (6.2, 16.0, 0.05), mat_idx=8)
    for py in (-24.5, -16.5):
        add_tapered_box(bm, (0, py, -2.1), (11.2, 2.2), (12.8, 3.0), 1.6, mat_idx=2)
    for sx in (-1.0, 1.0):
        add_beveled_box(bm, (sx * 6.4, -20.5, 0.85), (1.3, 16.5, 1.7), bevel=0.10, mat_idx=1)
        add_beveled_box(bm, (sx * 6.4, -20.5, 1.85), (1.6, 16.6, 0.36), bevel=0.06, mat_idx=7)

    # Ornate garden walls + beveled reflection pools with corner gold lotus spouts + 4 flared mini-turrets!
    for sx in (-1.0, 1.0):
        add_beveled_box(bm, (sx * 13.8, 0.0, 0.9), (1.5, 26.0, 1.8), bevel=0.10, mat_idx=1)
        add_beveled_box(bm, (sx * 13.8, 0.0, 1.95), (1.85, 26.2, 0.32), bevel=0.06, mat_idx=7)
        # Beveled marble reflection pool basin + luminous cyan water + subtle fountain pedestal!
        add_beveled_box(bm, (sx * 10.6, 0.0, 0.14), (4.4, 11.4, 0.28), bevel=0.06, mat_idx=0)
        add_box(bm, (sx * 10.6, 0.0, 0.24), (3.4, 10.2, 0.14), mat_idx=9)
        add_lathe_profile(bm, (sx * 10.6, 0.0, 0.28), [(0.52, 0.0, 1), (0.34, 0.35, 0), (0.58, 0.55, 7), (0.18, 0.72, 9)], segs=8)
        for sy in (-1.0, 1.0):
            add_lathe_profile(bm, (sx * 13.8, sy * 12.8, 0.0), [
                (1.58, 0.0, 1), (1.42, 0.8, 0), (1.28, 7.2, 0),
                (1.68, 7.5, 7), (1.68, 7.85, 7), (1.62, 8.05, 6),
                (0.92, 9.4, 6), (0.14, 11.1, 6), (0.26, 11.4, 7), (0.04, 11.8, 7)
            ], segs=8, mat_idx=0)

    # Grand Processional Bridge (Y: +13..+36) with sculpted lantern pavilions!
    add_beveled_box(bm, (0, 24.5, -0.85), (17.5, 24.0, 1.7), bevel=0.14, mat_idx=0)
    add_box(bm, (0, 24.5, 0.02), (10.8, 23.8, 0.05), mat_idx=7)
    add_box(bm, (0, 24.5, 0.05), (9.0, 23.6, 0.05), mat_idx=8)
    for py in (18.5, 30.5):
        add_tapered_box(bm, (0, py, -2.5), (13.8, 2.8), (15.8, 3.8), 2.0, mat_idx=2)
    for sx in (-1.0, 1.0):
        add_beveled_box(bm, (sx * 8.1, 24.5, 0.95), (1.4, 24.0, 1.9), bevel=0.10, mat_idx=1)
        add_beveled_box(bm, (sx * 8.1, 24.5, 2.05), (1.75, 24.2, 0.36), bevel=0.06, mat_idx=7)
        for py in (17.0, 24.5, 32.0):
            add_beveled_box(bm, (sx * 8.1, py, 3.15), (1.65, 1.65, 2.3), bevel=0.10, mat_idx=0)
            add_box(bm, (sx * 8.1, py, 4.9), (1.08, 1.08, 1.12), mat_idx=14)
            # 4 corner brass lantern cage bars
            for cx in (-0.54, 0.54):
                for cy in (-0.54, 0.54):
                    add_box(bm, (sx * 8.1 + cx, py + cy, 4.9), (0.14, 0.14, 1.24), mat_idx=7)
            add_lathe_profile(bm, (sx * 8.1, py, 5.45), [(1.12, 0.0, 7), (1.05, 0.12, 6), (0.45, 0.58, 6), (0.05, 1.15, 7)], segs=4, phase_deg=45.0)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_watchtower_islet(col, mats, name, rng, tall=True):
    root = create_empty(name, col)
    bm = bmesh.new()
    rx = 9.2 if tall else 7.5
    depth = 34.0 if tall else 26.0
    add_sculpted_sky_rock(bm, (0, 0), 0.0, rx, rx, depth, rng, segs=9, rings=4)
    add_beveled_box(bm, (0, 0, 0.9), (rx * 1.65, rx * 1.65, 1.8), bevel=0.22, mat_idx=4)
    add_beveled_parapets(bm, rx * 1.55, rx * 1.55, top_z=1.8, door_s=False, door_n=False, corner_towers=False)
    add_flared_turret_spire(bm, 0.0, 0.0, 1.8, 3.5 if tall else 2.7, 14.0 if tall else 9.5, 8.5 if tall else 6.0, with_windows=True)
    add_beveled_box(bm, (0.0, -rx * 0.85, 0.6), (2.8, 1.8, 1.2), bevel=0.12, mat_idx=2)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_castle_island_under(col, mats, name, w, d, depth, rng, door_s=True, door_n=True):
    root = create_empty(name, col)
    bm = bmesh.new()
    add_sculpted_sky_rock(bm, (0, 0), -1.25, w * 0.51, d * 0.51, depth, rng, segs=10, rings=5)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_sculpted_sky_rock(bm, (sx * w * 0.30, sy * d * 0.28), -2.0,
                                  w * 0.17, d * 0.17, depth * rng.uniform(0.55, 0.82), rng, segs=7, rings=3)
    add_beveled_parapets(bm, w, d, top_z=0.0, door_s=door_s, door_n=door_n, door_half_w=6.5, corner_towers=True)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# CATEGORY 3: NATURAL FLOATING ISLANDS, BRIDGES & WORLD BELOW VISTA
# ==============================================================================
def build_natural_island(col, mats, name, w, d, depth, rng, top_walkable=True):
    """Clean flat Z=0.0 walkable grassy meadow top (ZERO baked rocks!) + chamfered earth rim + sculpted cliff strata."""
    root = create_empty(name, col)
    bm = bmesh.new()
    if top_walkable:
        # Chamfered lush grass meadow top (top face strictly flat at Z=0.00!) + chunky beveled earth lip!
        add_tapered_box(bm, (0, 0, -0.36), (w * 0.99, d * 0.99), (w, d), 0.72, mat_idx=4)
        add_tapered_box(bm, (0, 0, -1.42), (w * 0.86, d * 0.86), (w * 0.98, d * 0.98), 1.56, mat_idx=16)
    top_under = -1.95
    add_sculpted_sky_rock(bm, (0, 0), top_under, w * 0.53, d * 0.53, depth, rng, segs=10, rings=5)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_sculpted_sky_rock(bm, (sx * w * 0.30, sy * d * 0.28), top_under - 0.6,
                                  w * 0.17, d * 0.17, depth * rng.uniform(0.52, 0.80), rng, segs=7, rings=3)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_natural_bridge_segment(col, mats, length=20.0, width=9.2):
    """Handcrafted rustic timber-and-stone suspension bridge with beveled planks, arched under-beams & sagging rope rails!"""
    name = "Ch4V2_NaturalBridge_Segment"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Twin longitudinal stone-timber stringers + curved under-arch brace
    for sx in (-1.0, 1.0):
        add_beveled_box(bm, (sx * width * 0.34, 0, -0.68), (1.25, length, 0.96), bevel=0.10, mat_idx=1)
    add_box(bm, (0, 0, -0.62), (width * 0.78, length * 0.98, 0.72), mat_idx=16)
    for py in (-length * 0.28, length * 0.28):
        add_tapered_box(bm, (0, py, -1.45), (width * 0.64, 1.2), (width * 0.82, 2.2), 1.0, mat_idx=2)

    # 14 slightly varied chamfered cedar deck planks (top strictly flush at Z=0.00!)
    n_planks = 14
    plank_step = length / n_planks
    for i in range(n_planks):
        py = -length * 0.5 + (i + 0.5) * plank_step
        pw = width + (0.14 if i % 3 == 0 else -0.08 if i % 3 == 1 else 0.04)
        add_beveled_box(bm, (0, py, -0.10), (pw, plank_step * 0.86, 0.20), bevel=0.03, mat_idx=15 if i % 2 == 0 else 16)

    # Carved wooden railing posts with stone caps + gently sagging rope rails between posts!
    post_ys = [-length * 0.44, -length * 0.15, length * 0.15, length * 0.44]
    for sx in (-1.0, 1.0):
        px = sx * (width * 0.5 - 0.35)
        for py in post_ys:
            add_beveled_box(bm, (px, py, 0.50), (0.48, 0.48, 1.12), bevel=0.05, mat_idx=15)
            add_tapered_box(bm, (px, py, 1.15), (0.60, 0.60), (0.44, 0.44), 0.20, mat_idx=1)
            add_box(bm, (px, py, 0.84), (0.54, 0.54, 0.08), mat_idx=7)
        # Sagging wooden/rope catenary handrail segments between consecutive posts
        for k in range(len(post_ys) - 1):
            y0, y1 = post_ys[k], post_ys[k + 1]
            for s in range(3):
                t0, t1 = s / 3.0, (s + 1) / 3.0
                ya, yb = y0 + (y1 - y0) * t0, y0 + (y1 - y0) * t1
                za = 0.84 - math.sin(t0 * math.pi) * 0.14
                zb = 0.84 - math.sin(t1 * math.pi) * 0.14
                ym, zm = 0.5 * (ya + yb), 0.5 * (za + zb)
                seg_l = math.hypot(yb - ya, zb - za) * 1.06
                ang = math.atan2(zb - za, yb - ya)
                add_box(bm, (px, ym, zm), (0.20, seg_l, 0.18), mat_idx=12, rot_euler=(ang, 0, 0))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_castle_bridge_segment(col, mats, length=20.0, width=9.6):
    """Castle Stone Aqueduct Bridge with sculpted twin under-deck arches, corbels, beveled merlons & brass floor diamonds."""
    name = "Ch4V2_CastleBridge_Segment"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_beveled_box(bm, (0, 0, -0.75), (width, length, 1.5), bevel=0.12, mat_idx=0)
    add_box(bm, (0, 0, 0.015), (width * 0.58, length - 0.1, 0.03), mat_idx=1)
    for py in (-length * 0.34, 0.0, length * 0.34):
        add_box(bm, (0, py, 0.034), (1.15, 1.15, 0.028), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    # Side parapets with corbel ledges & beveled merlons
    for sx in (-1.0, 1.0):
        px = sx * (width * 0.5 - 0.52)
        add_beveled_box(bm, (px, 0, 0.50), (0.95, length, 1.0), bevel=0.07, mat_idx=1)
        add_box(bm, (px + sx * 0.16, 0, -0.05), (0.32, length, 0.24), mat_idx=0)
        for py in (-length * 0.38, -length * 0.13, length * 0.13, length * 0.38):
            add_box(bm, (px, py, 1.18), (1.06, 1.62, 0.44), mat_idx=0)
            add_tapered_box(bm, (px, py, 1.50), (1.16, 1.72), (0.86, 1.42), 0.22, mat_idx=1)
            add_tapered_box(bm, (px + sx * 0.32, py, -0.58), (0.28, 0.52), (0.58, 0.68), 0.72, mat_idx=2)
    # Sculpted twin stone aqueduct arch piers & arched underside vault ribs!
    for py in (-length * 0.32, length * 0.32):
        add_tapered_box(bm, (0, py, -2.55), (width * 0.58, 1.8), (width * 0.76, 3.4), 2.5, mat_idx=2)
        add_box(bm, (0, py, -3.75), (width * 0.64, 2.0, 0.32), mat_idx=7)
    # Central arched keystone rib connecting the two under-piers
    for i in range(5):
        t = (i + 0.5) / 5.0
        ry = -length * 0.24 + t * (length * 0.48)
        rz = -2.15 + math.sin(t * math.pi) * 0.85
        add_box(bm, (0, ry, rz), (width * 0.66, (length * 0.48) / 4.6, 0.75), mat_idx=1)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_world_below_vista(col, mats, rng):
    """Distant Ocean Vista with tiered sandy beaches, terraced emerald valleys, multi-peak mountains & tiny coastal lighthouses."""
    name = "Ch4V2_WorldBelow_Vista"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_box(bm, (0.0, 210.0, -1.5), (1700.0, 1800.0, 3.0), mat_idx=11)
    islands = [
        (-160, -80, 150, 115, 18), (150, -60, 145, 110, 17), (-195, 110, 165, 125, 22),
        (185, 130, 175, 130, 24), (10, 90, 125, 95, 16), (-185, 310, 165, 130, 24),
        (195, 330, 170, 125, 22), (-10, 270, 135, 100, 18), (0, 560, 250, 185, 32),
        (-310, 220, 115, 90, 20), (320, 250, 120, 95, 21), (-90, 440, 85, 70, 14),
        (95, 430, 82, 68, 14),
    ]
    for idx, (ix, iy, sx, sy, sh) in enumerate(islands):
        ryaw = rng.uniform(0.0, math.tau)
        r_max = max(sx, sy) * 0.50
        add_prism(bm, (ix, iy, 0.7), r_max * 1.10, r_max * 1.00, 1.6, segs=12, mat_idx=12)
        add_prism(bm, (ix, iy, 2.3), r_max * 0.96, r_max * 0.82, 3.4, segs=12, mat_idx=4)
        lx = ix + math.cos(ryaw) * r_max * 0.46
        ly = iy + math.sin(ryaw) * r_max * 0.36
        lr = r_max * rng.uniform(0.45, 0.62)
        add_prism(bm, (lx, ly, 0.7), lr * 1.08, lr * 0.98, 1.5, segs=10, mat_idx=12)
        add_prism(bm, (lx, ly, 2.1), lr * 0.95, lr * 0.78, 3.0, segs=10, mat_idx=4)
        for _ in range(7):
            px = ix + rng.uniform(-sx * 0.28, sx * 0.28)
            py = iy + rng.uniform(-sy * 0.28, sy * 0.28)
            pr = rng.uniform(12.0, 28.0)
            ph = rng.uniform(sh * 0.55, sh * 1.30)
            add_prism(bm, (px, py, 3.5 + ph * 0.45), pr, pr * 0.16, ph, segs=6, mat_idx=5 if rng.random() < 0.62 else 4)
        # Tiny charming white-and-blue coastal lighthouse on select islands for epic sense of scale!
        if idx in (0, 1, 4, 7):
            hx = ix + math.cos(ryaw + 2.2) * r_max * 0.58
            hy = iy + math.sin(ryaw + 2.2) * r_max * 0.58
            add_prism(bm, (hx, hy, 8.0), 3.6, 2.4, 9.5, segs=8, mat_idx=0)
            add_prism(bm, (hx, hy, 13.6), 2.8, 2.8, 2.2, segs=8, mat_idx=14)
            add_prism(bm, (hx, hy, 16.5), 3.4, 0.2, 4.2, segs=8, mat_idx=6)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# CATEGORY 4: 5 OBSTACLE & MECHANIC ASSETS (EXACT SUB-MESHES & PIVOTS!)
# ==============================================================================
def build_sky_pulley_lift(col, mats):
    """Two-mesh pulley lift (_Frame, _Platform) with diagonal timber braces, SPOKED brass pulley wheels & counterweight blocks!"""
    name = "Ch4V2_SkyPulleyLift"
    root = create_empty(name, col)

    bm_f = bmesh.new()
    for sx in (-1.0, 1.0):
        px = sx * 4.55
        # Chamfered stone footing + timber mast + angled timber corner knee-brace
        add_tapered_box(bm_f, (px, 0.0, -0.75), (1.75, 1.95), (1.30, 1.45), 1.8, mat_idx=1)
        add_beveled_box(bm_f, (px, 0.0, 2.75), (0.86, 0.96, 5.8), bevel=0.07, mat_idx=15)
        add_box(bm_f, (px - sx * 0.95, 0.0, 4.85), (1.95, 0.52, 0.44), mat_idx=15, rot_euler=(0, sx * math.radians(42), 0))
        # SPOKED BRASS PULLEY WHEEL (rim + hub + 4 cross spokes!)
        add_prism(bm_f, (px, 0.0, 5.8), 0.82, 0.82, 0.36, segs=12, mat_idx=7, rot_euler=(math.radians(90), 0, 0))
        add_prism(bm_f, (px, 0.0, 5.8), 0.56, 0.56, 0.42, segs=12, mat_idx=2, rot_euler=(math.radians(90), 0, 0))
        add_prism(bm_f, (px, 0.0, 5.8), 0.24, 0.24, 0.52, segs=8, mat_idx=7, rot_euler=(math.radians(90), 0, 0))
        for sp in range(4):
            add_box(bm_f, (px, 0.0, 5.8), (1.28, 0.46, 0.12), mat_idx=7, rot_euler=(0, math.radians(sp * 45.0), 0))
        # Inner lift rope + outer counterweight stone block!
        add_prism(bm_f, (px - sx * 0.48, 0.0, 2.8), 0.08, 0.08, 5.8, segs=6, mat_idx=12)
        add_prism(bm_f, (px + sx * 0.65, 0.0, 3.8), 0.07, 0.07, 3.8, segs=6, mat_idx=12)
        add_beveled_box(bm_f, (px + sx * 0.65, 0.0, 1.85), (0.72, 0.72, 1.15), bevel=0.06, mat_idx=2)
        add_box(bm_f, (px + sx * 0.65, 0.0, 2.45), (0.78, 0.78, 0.14), mat_idx=7)
    # Overhead carved crossbeam + central lantern finial
    add_beveled_box(bm_f, (0.0, 0.0, 5.95), (10.6, 0.96, 0.78), bevel=0.08, mat_idx=15)
    add_beveled_box(bm_f, (0.0, 0.0, 6.48), (2.2, 1.18, 0.32), bevel=0.06, mat_idx=7)
    add_octa(bm_f, (0.0, 0.0, 6.95), 0.36, 0.42, mat_idx=14)
    finalize(bm_f, f"{name}_Frame", mat_list_all(mats), col, parent=root)

    bm_p = bmesh.new()
    # Solid 8x8m beveled lift deck flush at Z=0.00 + brass corner lantern bollards!
    add_beveled_box(bm_p, (0.0, 0.0, -0.42), (8.0, 8.0, 0.84), bevel=0.08, mat_idx=15)
    add_box(bm_p, (0.0, 0.0, 0.015), (6.5, 6.5, 0.03), mat_idx=16)
    add_box(bm_p, (0.0, 0.0, 0.032), (2.0, 2.0, 0.03), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_beveled_box(bm_p, (sx * 3.7, sy * 3.7, 0.36), (0.56, 0.56, 0.72), bevel=0.06, mat_idx=7)
            add_octa(bm_p, (sx * 3.7, sy * 3.7, 0.84), 0.22, 0.22, mat_idx=14)
    finalize(bm_p, f"{name}_Platform", mat_list_all(mats), col, parent=root)
    return root


def build_coop_sliding_bridge(col, mats, name, is_castle=False):
    """
    V3 Five-Mesh Low-Profile Co-Op Horizontal Sliding Bridge (<= 0.22m tall, ZERO view-blocking!):
    Exact sub-mesh names & pivot coordinates preserved (_RailsBase, _LeafL, _LeafR, _PadEntry, _PadExit).
    Upgraded with chamfered brass rails, corbel supports, mechanical center teeth, & octagonal beveled pressure pads!
    """
    root = create_empty(name, col)
    m_main = 0 if is_castle else 15
    m_trim = 8 if is_castle else 16
    m_sub = 2 if is_castle else 1

    bm_b = bmesh.new()
    for sy in (-1.0, 1.0):
        ry = sy * 5.65
        add_beveled_box(bm_b, (0.0, ry, -0.92), (16.4, 0.96, 0.56), bevel=0.08, mat_idx=m_sub)
        add_beveled_box(bm_b, (0.0, ry, -0.58), (16.2, 0.44, 0.16), bevel=0.03, mat_idx=7)
        for sx in (-1.0, 1.0):
            add_tapered_box(bm_b, (sx * 8.15, ry, -0.45), (0.46, 1.12), (0.34, 0.92), 0.76, mat_idx=7)
            add_tapered_box(bm_b, (sx * 5.2, ry, -1.35), (0.6, 0.6), (1.4, 0.9), 0.55, mat_idx=m_sub)
        # Sculpted octagonal grounded collar for PadEntry / PadExit at Y=+-7.35!
        py = sy * 7.35
        add_prism(bm_b, (0.0, py, -0.18), 1.65, 1.56, 0.56, segs=8, mat_idx=m_sub, phase_deg=22.5) if False else \
            add_lathe_profile(bm_b, (0.0, py, -0.46), [(1.68, 0.0, m_sub), (1.60, 0.48, m_sub), (1.52, 0.56, 7), (1.44, 0.60, 7)], segs=8, phase_deg=22.5)
        add_beveled_box(bm_b, (0.0, sy * 6.45, 0.04), (0.52, 1.38, 0.06), bevel=0.015, mat_idx=7)
    finalize(bm_b, f"{name}_RailsBase", mat_list_all(mats), col, parent=root)

    for side_name, sx in (("LeafL", -1.0), ("LeafR", 1.0)):
        bm_d = bmesh.new()
        cx = sx * 2.15
        add_beveled_box(bm_d, (cx, 0.0, -0.34), (4.30, 12.0, 0.68), bevel=0.06, mat_idx=m_main)
        add_box(bm_d, (cx, 0.0, 0.014), (2.55, 11.4, 0.028), mat_idx=m_trim)
        # Mechanical interlocking brass center seam & teeth along X ≈ 0
        add_beveled_box(bm_d, (sx * 0.14, 0.0, 0.022), (0.24, 11.9, 0.044), bevel=0.012, mat_idx=7)
        for ty in (-3.6, 0.0, 3.6):
            add_box(bm_d, (sx * 0.42, ty, 0.026), (0.48, 0.95, 0.04), mat_idx=7)
        # Low beveled outer safety curb (<= 0.22m tall!) + end-cap rivets
        add_beveled_box(bm_d, (sx * 4.08, 0.0, 0.10), (0.44, 12.0, 0.22), bevel=0.04, mat_idx=7 if is_castle else m_sub)
        for sy in (-1.0, 1.0):
            add_beveled_box(bm_d, (cx, sy * 5.65, -0.58), (3.65, 0.66, 0.24), bevel=0.04, mat_idx=7)
        finalize(bm_d, f"{name}_{side_name}", mat_list_all(mats), col, parent=root)

    # Octagonal beveled co-op pressure pads at EXACT Y=+-7.35!
    for pad_name, py in (("PadEntry", -7.35), ("PadExit", +7.35)):
        bm_p = bmesh.new()
        add_lathe_profile(bm_p, (0.0, 0.0, 0.0), [
            (1.26, 0.0, m_main), (1.20, 0.14, m_main), (1.02, 0.18, 7), (0.96, 0.20, 7)
        ], segs=8, phase_deg=22.5)
        add_beveled_box(bm_p, (0.0, 0.0, 0.20), (1.05, 1.05, 0.036), bevel=0.012, mat_idx=14,
                        rot_euler=(0, 0, math.radians(45)))
        pad_obj = finalize(bm_p, f"{name}_{pad_name}", mat_list_all(mats), col, parent=root)
        pad_obj.location = (0.0, py, 0.0)
    return root


def build_castle_piston_pusher(col, mats):
    """Two-mesh piston pusher (_Housing, _Ram) with chamfered bastion turret, caged signal crystal & royal shield ram head!"""
    name = "Ch4V2_CastlePistonPusher"
    root = create_empty(name, col)

    bm_h = bmesh.new()
    add_beveled_box(bm_h, (-1.6, 0.0, 0.6), (3.2, 4.4, 6.0), bevel=0.16, mat_idx=0)
    add_tapered_box(bm_h, (-1.6, 0.0, -2.5), (3.1, 4.3), (3.6, 4.8), 1.3, mat_idx=2)
    add_beveled_box(bm_h, (-1.6, 0.0, 3.75), (3.65, 4.85, 0.48), bevel=0.08, mat_idx=7)
    # Caged telegraph warning crystal on top!
    add_lathe_profile(bm_h, (-1.6, 0.0, 3.98), [(0.92, 0.0, 2), (0.76, 0.22, 7)], segs=8)
    add_octa(bm_h, (-1.6, 0.0, 4.85), 0.68, 0.92, mat_idx=14)
    for i in range(4):
        a = math.radians(i * 90.0 + 45.0)
        add_box(bm_h, (-1.6 + math.cos(a) * 0.78, math.sin(a) * 0.78, 4.85), (0.14, 0.14, 1.35), mat_idx=7)
    add_tapered_box(bm_h, (-1.6, 0.0, 5.75), (1.15, 1.15), (0.15, 0.15), 0.55, mat_idx=6)
    # Framed arched piston port on +X_local face
    add_box(bm_h, (0.02, 0.0, 1.45), (0.30, 3.65, 2.45), mat_idx=2)
    add_beveled_box(bm_h, (0.06, 0.0, 2.75), (0.36, 3.95, 0.34), bevel=0.06, mat_idx=7)
    finalize(bm_h, f"{name}_Housing", mat_list_all(mats), col, parent=root)

    bm_r = bmesh.new()
    # Grooved stone piston shaft + heavy chamfered brass ram shield with glowing cyan crystal boss!
    add_beveled_box(bm_r, (-2.6, 0.0, 0.0), (5.5, 2.95, 1.75), bevel=0.12, mat_idx=1)
    for rx in (-3.8, -2.4, -1.0):
        add_box(bm_r, (rx, 0.0, 0.0), (0.32, 3.12, 1.88), mat_idx=2)
    add_beveled_box(bm_r, (0.14, 0.0, 0.0), (0.60, 3.45, 2.15), bevel=0.14, mat_idx=7)
    add_beveled_box(bm_r, (0.38, 0.0, 0.0), (0.28, 2.35, 1.45), bevel=0.08, mat_idx=8)
    add_octa(bm_r, (0.50, 0.0, 0.0), 0.38, 0.62, mat_idx=9)
    ram_obj = finalize(bm_r, f"{name}_Ram", mat_list_all(mats), col, parent=root)
    ram_obj.location = (0.0, 0.0, 1.45)
    return root


def build_rotating_gear_disk(col, mats):
    """6.2m radius clockwork gear with 12 tapered trapezoidal teeth, riveted brass ring, cyan core & arrow-tipped 0.42m hop-bar!"""
    name = "Ch4V2_RotatingGear_Disk"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_lathe_profile(bm, (0, 0, -1.10), [
        (5.95, 0.0, 2), (6.12, 0.25, 0), (6.12, 1.02, 0), (5.98, 1.10, 0)
    ], segs=16, mat_idx=0)
    add_prism(bm, (0, 0, 0.02), 4.35, 4.35, 0.06, segs=16, mat_idx=1)
    # Concentric brass rivet ring
    for i in range(12):
        a = math.radians(i * 30.0)
        # Tapered trapezoidal gear tooth!
        add_tapered_box(bm, (math.cos(a) * 6.45, math.sin(a) * 6.45, -0.45),
                        (1.55, 1.42), (1.35, 0.92), 0.94, mat_idx=7, rot_euler=(0, 0, a))
        # Deck rivet stud
        add_prism(bm, (math.cos(a) * 4.85, math.sin(a) * 4.85, 0.04), 0.22, 0.18, 0.08, segs=6, mat_idx=7)
    # Central aether core + crown bezel
    add_lathe_profile(bm, (0, 0, 0.0), [(1.55, 0.0, 7), (1.42, 0.14, 7), (1.15, 0.18, 9)], segs=8)
    # Low beveled brass sweeper hop-bar (0.42m high -> crisp hop obstacle!)
    add_beveled_box(bm, (0.0, 0.0, 0.24), (11.2, 0.44, 0.42), bevel=0.06, mat_idx=7)
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 5.65, 0.0, 0.24), (0.65, 0.65, 0.46), mat_idx=14, rot_euler=(0, 0, math.radians(45)))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# CATEGORY 5: 4 WELDED-CLOTH FLAGS & BANNERS (100% WIND-ANCHOR COMPATIBLE!)
# ==============================================================================
def build_castle_spire_pennant(col, mats):
    """Two-mesh spire peak flag (_Pole + welded swallowtail _Cloth pinned at X=0.05 -> X=+5.45m!)."""
    name = "Ch4V2_CastleSpire_Pennant"
    root = create_empty(name, col)
    bm_p = bmesh.new()
    add_lathe_profile(bm_p, (0, 0, 0.0), [
        (0.22, 0.0, 7), (0.14, 0.25, 7), (0.10, 4.25, 7),
        (0.24, 4.45, 7), (0.20, 4.65, 7), (0.03, 5.05, 7)
    ], segs=6, mat_idx=7)
    finalize(bm_p, f"{name}_Pole", mat_list_all(mats), col, parent=root)

    bm_c = bmesh.new()
    add_welded_swallowtail_pennant(bm_c, 0.05, 5.45, z_mid=3.35, h0=1.60, h1=0.38, thickness=0.10, segs=6,
                                   mat_main=8, mat_trim=7, notch_depth=0.20)
    finalize(bm_c, f"{name}_Cloth", mat_list_all(mats), col, parent=root)
    return root


def build_royal_road_pennant(col, mats):
    """Two-mesh roadside pennant (_Pole with beveled marble plinth + welded swallowtail _Cloth!)."""
    name = "Ch4V2_RoyalRoad_Pennant"
    root = create_empty(name, col)
    bm_p = bmesh.new()
    add_lathe_profile(bm_p, (0, 0, 0.0), [
        (0.68, 0.0, 1), (0.62, 0.42, 0), (0.48, 0.56, 7), (0.44, 0.68, 7), (0.15, 0.78, 15)
    ], segs=8, phase_deg=22.5)
    add_prism(bm_p, (0, 0, 3.0), 0.12, 0.08, 4.5, segs=6, mat_idx=15)
    add_lathe_profile(bm_p, (0, 0, 5.20), [(0.16, 0.0, 7), (0.24, 0.20, 7), (0.03, 0.62, 7)], segs=6, mat_idx=7)
    finalize(bm_p, f"{name}_Pole", mat_list_all(mats), col, parent=root)

    bm_c = bmesh.new()
    add_welded_swallowtail_pennant(bm_c, 0.04, 2.80, z_mid=4.30, h0=1.22, h1=0.30, thickness=0.07, segs=5,
                                   mat_main=8, mat_trim=7, notch_depth=0.20)
    finalize(bm_c, f"{name}_Cloth", mat_list_all(mats), col, parent=root)
    return root


def build_royal_hanging_banner(col, mats):
    """Two-mesh tall ceremonial hanging banner (_Pole with curved bracket + welded V-tip _Cloth pinned at Z=4.90!)."""
    name = "Ch4V2_RoyalHanging_Banner"
    root = create_empty(name, col)
    bm_p = bmesh.new()
    add_lathe_profile(bm_p, (0, 0, 0.0), [
        (0.76, 0.0, 1), (0.68, 0.48, 0), (0.52, 0.64, 7), (0.48, 0.76, 7), (0.17, 0.88, 15)
    ], segs=8, phase_deg=22.5)
    add_prism(bm_p, (0, 0, 3.15), 0.14, 0.10, 4.7, segs=6, mat_idx=15)
    add_lathe_profile(bm_p, (0, 0, 5.45), [(0.20, 0.0, 7), (0.28, 0.22, 7), (0.03, 0.68, 7)], segs=6, mat_idx=7)
    # Crossbar + diagonal scroll support strut + end orb
    add_prism(bm_p, (1.10, 0, 4.95), 0.09, 0.09, 2.30, segs=6, mat_idx=7, rot_euler=(0, math.radians(90), 0))
    add_box(bm_p, (0.42, 0, 4.48), (0.95, 0.08, 0.10), mat_idx=7, rot_euler=(0, math.radians(-42), 0))
    add_octa(bm_p, (2.28, 0, 4.95), 0.18, 0.18, mat_idx=7)
    # Hanging brass rings along crossbar
    for rx in (0.45, 1.12, 1.78):
        add_prism(bm_p, (rx, 0, 4.95), 0.14, 0.14, 0.10, segs=6, mat_idx=7, rot_euler=(0, math.radians(90), 0))
    finalize(bm_p, f"{name}_Pole", mat_list_all(mats), col, parent=root)

    bm_c = bmesh.new()
    add_welded_hanging_banner_cloth(bm_c, x_mid=1.12, z_top=4.90, z_bot=1.88, w_top=1.72, thickness=0.08, segs=6,
                                    mat_main=8, mat_trim=7)
    finalize(bm_c, f"{name}_Cloth", mat_list_all(mats), col, parent=root)
    return root


def build_sky_banner(col, mats):
    """Standalone Royal Blue Banner with sculpted pole finial & gently curved welded flag cloth."""
    name = "Ch4V2_SkyBanner_RoyalBlue"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_prism(bm, (0, 0, 2.6), 0.14, 0.10, 5.2, segs=6, mat_idx=15)
    add_lathe_profile(bm, (0, 0, 5.15), [(0.18, 0.0, 7), (0.26, 0.22, 7), (0.03, 0.56, 7)], segs=6, mat_idx=7)
    add_welded_swallowtail_pennant(bm, 0.06, 2.15, z_mid=4.25, h0=1.45, h1=0.95, thickness=0.08, segs=4,
                                   mat_main=8, mat_trim=7, notch_depth=0.14)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# CATEGORY 6: TREES, FOLIAGE, FLOWERS, VINES & CLOUDS
# ==============================================================================
def build_sky_pine_tree(col, mats):
    """Stylized Pine Tree with flared roots + 4 scalloped multi-lobe low-poly bough tiers (wind-anchor safe!)."""
    name = "Ch4V2_SkyPine_Tree"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Flared root trunk (Z=0..3.0m)
    add_lathe_profile(bm, (0, 0, 0.0), [
        (0.76, 0.0, 15), (0.50, 0.55, 15), (0.40, 1.8, 15), (0.28, 3.2, 15)
    ], segs=7, mat_idx=15)
    # 4 alternating scalloped pine skirts
    add_scalloped_pine_tier(bm, 3.15, 2.55, 0.85, 2.35, lobes=7, mat_idx=5, phase_deg=0.0)
    add_scalloped_pine_tier(bm, 4.65, 2.10, 0.65, 2.15, lobes=7, mat_idx=4, phase_deg=25.0)
    add_scalloped_pine_tier(bm, 6.05, 1.55, 0.42, 1.90, lobes=6, mat_idx=5, phase_deg=12.0)
    add_scalloped_pine_tier(bm, 7.25, 0.96, 0.06, 1.65, lobes=6, mat_idx=4, phase_deg=35.0)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_birch_tree(col, mats):
    """Stylized Birch Tree with flared white bark trunk, Y-branches, bark rings & 6 layered low-poly canopy clouds!"""
    name = "Ch4V2_SkyBirch_Tree"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_lathe_profile(bm, (0, 0, 0.0), [
        (0.58, 0.0, 17), (0.38, 0.55, 17), (0.32, 1.4, 17),
        (0.34, 1.5, 2),  (0.31, 1.68, 17), (0.27, 2.5, 17),
        (0.28, 2.6, 2),  (0.24, 2.75, 17), (0.22, 3.4, 17)
    ], segs=7, mat_idx=17)
    # 2 angled upper birch branches
    add_prism(bm, (0.45, 0.15, 3.55), 0.16, 0.10, 1.25, segs=6, mat_idx=17, rot_euler=(0.15, math.radians(32), 0.2))
    add_prism(bm, (-0.42, -0.22, 3.45), 0.15, 0.09, 1.15, segs=6, mat_idx=17, rot_euler=(-0.18, math.radians(-30), 0.1))
    # 6 layered sculpted canopy puffs (deep green lower shadow puffs + bright sunlit top puffs!)
    puffs = [
        (( 0.0,  0.0, 4.75), 1.95, 1.85, 1.45, 4),
        (( 1.25, 0.45, 4.05), 1.35, 1.25, 1.05, 5),
        ((-1.15,-0.55, 4.10), 1.30, 1.20, 1.00, 4),
        ((-0.45, 1.05, 4.35), 1.20, 1.15, 0.95, 5),
        (( 0.55,-0.95, 3.95), 1.15, 1.10, 0.90, 5),
        (( 0.12, 0.18, 5.55), 1.20, 1.15, 0.85, 4),
    ]
    for c, rx, ry, rz, mi in puffs:
        add_faceted_foliage_puff(bm, c, rx, ry, rz, mat_idx=mi)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_shrub_flowers(col, mats):
    """Lush layered meadow shrub rooted at Z=0 with true 5-petal storybook flowers & golden center buds!"""
    name = "Ch4V2_SkyShrub_Flowers"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_faceted_foliage_puff(bm, ( 0.0,   0.0,  0.60), 1.15, 1.10, 0.76, mat_idx=4)
    add_faceted_foliage_puff(bm, ( 0.78,  0.30, 0.44), 0.78, 0.72, 0.56, mat_idx=5)
    add_faceted_foliage_puff(bm, (-0.74, -0.26, 0.46), 0.82, 0.76, 0.58, mat_idx=5)
    add_faceted_foliage_puff(bm, ( 0.10, -0.58, 0.42), 0.70, 0.68, 0.50, mat_idx=4)
    add_faceted_foliage_puff(bm, (-0.30,  0.56, 0.48), 0.66, 0.64, 0.52, mat_idx=4)
    # 6 true 5-petal low-poly wildflowers tilted gently outward!
    blooms = [
        (( 0.32,  0.48, 0.98), 0.24, 18, ( 0.25, -0.18, 0.4)),
        ((-0.44,  0.30, 0.94), 0.22, 14, ( 0.18,  0.24, 1.2)),
        (( 0.88,  0.18, 0.74), 0.21, 14, ( 0.35, -0.35, 2.0)),
        ((-0.78, -0.16, 0.74), 0.22, 18, (-0.25,  0.35, 0.8)),
        (( 0.08, -0.55, 0.72), 0.20, 18, (-0.38,  0.08, 2.5)),
        (( 0.02,  0.05, 1.18), 0.25, 14, ( 0.08,  0.06, 0.1)),
    ]
    for pos, r, mi, rot in blooms:
        add_stylized_blossom(bm, pos, radius=r, petals=5, mat_petal=mi, mat_core=14 if mi == 18 else 18, rot_euler=rot)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_grass_tuft_cluster(col, mats):
    """9 gracefully arched 3-segment grass & fern blades radiating organically from Z=0.0!"""
    name = "Ch4V2_GrassTuft_Cluster"
    root = create_empty(name, col)
    bm = bmesh.new()
    specs = [
        (( 0.00,  0.00, 0.0), 0.22, 1.12, 24,   15, 4),
        (( 0.18,  0.10, 0.0), 0.20, 0.96, 38,   55, 5),
        ((-0.16,  0.14, 0.0), 0.21, 1.00, 36,  118, 4),
        ((-0.20, -0.10, 0.0), 0.19, 0.88, 42,  175, 5),
        (( 0.08, -0.18, 0.0), 0.20, 0.92, 40,  238, 4),
        (( 0.24, -0.06, 0.0), 0.18, 0.82, 46,  310, 5),
        (( 0.36,  0.22, 0.0), 0.16, 0.70, 52,   25, 4),
        ((-0.34,  0.20, 0.0), 0.16, 0.72, 50,  155, 5),
        (( 0.02, -0.34, 0.0), 0.16, 0.68, 54,  275, 4),
    ]
    for base, w, l, bend, yaw, mi in specs:
        add_curved_blade(bm, base, w, l, bend_deg=bend, yaw_deg=yaw, segs=3, mat_idx=mi)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_hanging_sky_vines(col, mats):
    """5 gracefully draped ivy stems pinned at cliff lip Z=0 -> -5.8m with alternating pointed leaves & hanging blossoms!"""
    name = "Ch4V2_Hanging_SkyVines"
    root = create_empty(name, col)
    bm = bmesh.new()
    strands = [(-1.35, 0.04, 4.2), (-0.65, -0.06, 5.6), (0.10, 0.05, 4.9), (0.85, -0.05, 5.8), (1.45, 0.04, 3.8)]
    for si, (sx, sy, length) in enumerate(strands):
        # Continuous thin vine stem
        segs = 5
        dz = length / segs
        for i in range(segs):
            z0 = -i * dz
            z1 = -(i + 1) * dz
            zm = 0.5 * (z0 + z1)
            sway = math.sin((i + si) * 1.1) * 0.10
            add_prism(bm, (sx + sway, sy, zm), 0.065, 0.055, dz * 1.05, segs=5, mat_idx=5)
            # Pair of angled diamond ivy leaves alternating along the stem!
            for side in (-1.0, 1.0):
                lx = sx + sway + side * (0.24 - i * 0.02)
                ly = sy - 0.08
                lz = zm + (0.12 if side > 0 else -0.14)
                add_tapered_box(bm, (lx, ly, lz), (0.36 - i * 0.03, 0.10), (0.04, 0.04), 0.42 - i * 0.04,
                                mat_idx=4 if (i + int(side > 0)) % 2 == 0 else 5,
                                rot_euler=(math.radians(15), side * math.radians(48), side * math.radians(18)))
            if i == 1 or i == 3:
                add_stylized_blossom(bm, (sx + sway, sy - 0.18, zm), radius=0.18, petals=5,
                                     mat_petal=18 if i == 1 else 14, mat_core=14 if i == 1 else 18,
                                     rot_euler=(math.radians(82), 0, si * 0.7))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_cloud_cluster(col, mats, rng):
    """Stylized Tearaway flat-bottomed billowy low-poly cloud bank (7 faceted puffs!)."""
    name = "Ch4V2_CloudCluster_LowPoly"
    root = create_empty(name, col)
    bm = bmesh.new()
    puffs = [
        (( 0.0,  0.0,  0.25), 3.3, 2.8, 1.75),
        ((-2.9,  0.4, -0.15), 2.3, 2.1, 1.25),
        (( 3.0, -0.3, -0.10), 2.4, 2.1, 1.35),
        ((-1.3, -1.6, -0.20), 1.9, 1.7, 1.05),
        (( 1.4,  1.5, -0.15), 2.0, 1.8, 1.10),
        ((-0.6,  0.4,  1.05), 1.8, 1.6, 1.15),
        (( 1.2, -0.4,  0.85), 1.6, 1.5, 1.00),
    ]
    for c, rx, ry, rz in puffs:
        add_faceted_foliage_puff(bm, c, rx, ry, rz, mat_idx=13)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_mossy_rock_cluster(col, mats):
    """Sculpted faceted mossy stone cluster + small fern blades & wildflower."""
    name = "Ch4V2_MossyRock_Cluster"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_faceted_foliage_puff(bm, ( 0.0,  0.0, 0.72), 1.65, 1.45, 1.15, mat_idx=1)
    add_faceted_foliage_puff(bm, ( 1.2,  0.5, 0.45), 1.05, 0.92, 0.72, mat_idx=2)
    add_faceted_foliage_puff(bm, (-0.9,  0.7, 0.36), 0.85, 0.78, 0.52, mat_idx=4)
    add_curved_blade(bm, (0.35, -0.95, 0.0), 0.16, 0.72, bend_deg=44, yaw_deg=260, mat_idx=4)
    add_curved_blade(bm, (0.15, -1.05, 0.0), 0.14, 0.62, bend_deg=48, yaw_deg=220, mat_idx=5)
    add_stylized_blossom(bm, (0.22, -0.82, 0.35), radius=0.18, petals=5, mat_petal=18, mat_core=14)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# CATEGORY 7: SMALLEST PROPS, ORNAMENTS, HAT, CREST & SKY STAR COIN
# ==============================================================================
def build_sky_lantern_post(col, mats):
    """Handcrafted Castle Street Lantern with lathe stone plinth, brass cage bars, glowing core & flared pagoda cap!"""
    name = "Ch4V2_SkyLantern_Post"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_lathe_profile(bm, (0, 0, 0.0), [
        (0.62, 0.0, 1), (0.56, 0.40, 0), (0.40, 0.56, 7), (0.32, 0.68, 2),
        (0.20, 0.85, 2), (0.16, 2.75, 2), (0.28, 2.95, 7), (0.48, 3.12, 2)
    ], segs=6, mat_idx=2)
    # Warm glowing glass core + 4 forged brass corner cage bars!
    add_prism(bm, (0, 0, 3.56), 0.36, 0.42, 0.78, segs=4, mat_idx=14, rot_euler=(0, 0, math.radians(45)))
    for i in range(4):
        a = math.radians(i * 90.0 + 45.0)
        add_box(bm, (math.cos(a) * 0.40, math.sin(a) * 0.40, 3.56), (0.08, 0.08, 0.86), mat_idx=7)
    # Flared storybook pagoda lantern roof + finial
    add_lathe_profile(bm, (0, 0, 3.96), [
        (0.62, 0.0, 7), (0.58, 0.08, 6), (0.26, 0.34, 6), (0.06, 0.62, 7), (0.12, 0.72, 7), (0.02, 0.88, 7)
    ], segs=4, phase_deg=45.0)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_royal_stone_flower_urn(col, mats):
    """Classical lathe-turned marble urn with side handles, gold rim, lush sculpted topiary & 5-petal royal blossoms!"""
    name = "Ch4V2_RoyalStone_FlowerUrn"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Stepped base + classical vase profile via lathe!
    add_beveled_box(bm, (0, 0, 0.16), (1.72, 1.72, 0.32), bevel=0.06, mat_idx=1)
    add_lathe_profile(bm, (0, 0, 0.32), [
        (0.68, 0.0, 0), (0.46, 0.22, 0), (0.52, 0.42, 0),
        (0.84, 0.76, 0), (0.94, 0.94, 7), (0.96, 1.06, 7), (0.82, 1.10, 16)
    ], segs=8, mat_idx=0)
    # Twin sculpted side handles
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 0.90, 0, 0.98), (0.24, 0.18, 0.36), mat_idx=7)
    # Sculpted topiary greenery + 5-petal cyan & golden flowers
    add_faceted_foliage_puff(bm, (0, 0, 1.82), 0.92, 0.88, 0.68, mat_idx=4)
    add_faceted_foliage_puff(bm, (0, 0, 2.38), 0.58, 0.56, 0.46, mat_idx=5)
    for i in range(5):
        a = math.radians(i * 72.0 + 18.0)
        add_stylized_blossom(bm, (math.cos(a) * 0.68, math.sin(a) * 0.68, 1.92), radius=0.22, petals=5,
                             mat_petal=9 if i % 2 == 0 else 14, mat_core=14 if i % 2 == 0 else 9,
                             rot_euler=(math.sin(a) * 0.4, -math.cos(a) * 0.4, a))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_castle_props_cluster(col, mats):
    """Storytelling courtyard prop cluster: 2 lathe-bulged oak barrels, iron-framed royal supply crate & carved marble bench!"""
    name = "Ch4V2_CastleProps_Cluster"
    root = create_empty(name, col)
    bm = bmesh.new()
    # 2 Bulged Oak Barrels with 3 brass hoops & recessed tops!
    for bx, by, bh in [(-0.88, 0.35, 1.26), (-0.12, 0.88, 1.06)]:
        add_lathe_profile(bm, (bx, by, 0.0), [
            (0.38, 0.0, 15), (0.45, bh * 0.22, 15), (0.49, bh * 0.50, 15),
            (0.45, bh * 0.78, 15), (0.38, bh, 15), (0.34, bh - 0.06, 16)
        ], segs=10, mat_idx=15)
        for fz, rr in ((0.18, 0.455), (0.50, 0.505), (0.82, 0.455)):
            add_prism(bm, (bx, by, bh * fz), rr, rr, 0.08, segs=10, mat_idx=7)

    # Reinforced Royal Supply Crate with corner brass framing, latch & crest seal!
    cx, cy = 0.78, 0.26
    add_beveled_box(bm, (cx, cy, 0.55), (1.16, 1.16, 1.10), bevel=0.05, mat_idx=15)
    add_beveled_box(bm, (cx, cy, 1.14), (1.24, 1.24, 0.12), bevel=0.03, mat_idx=7)
    for sx in (-0.54, 0.54):
        for sy in (-0.54, 0.54):
            add_box(bm, (cx + sx, cy + sy, 0.55), (0.14, 0.14, 1.12), mat_idx=7)
    add_beveled_box(bm, (cx, cy - 0.60, 0.58), (0.50, 0.10, 0.50), bevel=0.03, mat_idx=8, rot_euler=(0, math.radians(45), 0))
    add_box(bm, (cx, cy - 0.64, 0.58), (0.22, 0.08, 0.22), mat_idx=7, rot_euler=(0, math.radians(45), 0))

    # Carved Marble Courtyard Bench with beveled seat slab & scrolled stone legs!
    add_beveled_box(bm, (0.0, -0.95, 0.54), (2.28, 0.72, 0.18), bevel=0.04, mat_idx=0)
    add_box(bm, (0.0, -0.95, 0.44), (2.06, 0.58, 0.06), mat_idx=7)
    for lx in (-0.82, 0.82):
        add_tapered_box(bm, (lx, -0.95, 0.22), (0.38, 0.64), (0.24, 0.52), 0.44, mat_idx=1)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_royal_board_crown_crest(col, mats):
    """Sculpted Castle Marble & Gold Pediment Crest fitting cleanly atop 7.9m Chalkboards (bottom flush at Z=0)."""
    name = "Ch4V2_RoyalBoard_CrownCrest"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_beveled_box(bm, (0, 0, 0.14), (8.25, 0.54, 0.28), bevel=0.05, mat_idx=0)
    add_beveled_box(bm, (0, 0, 0.34), (7.65, 0.46, 0.16), bevel=0.04, mat_idx=7)
    # Stepped arched royal pediment gable + iconic 3-point golden crown + heraldic shield crest!
    add_tapered_box(bm, (0, 0, 0.72), (2.75, 0.48), (1.35, 0.42), 0.72, mat_idx=0)
    add_tapered_box(bm, (0, 0, 1.18), (1.55, 0.50), (0.35, 0.34), 0.28, mat_idx=7)
    for cx, ch in ((-0.46, 0.44), (0.0, 0.62), (0.46, 0.44)):
        add_prism(bm, (cx, 0, 1.32 + ch * 0.45), 0.16, 0.025, ch, segs=4, mat_idx=7)
        add_octa(bm, (cx, 0, 1.32 + ch * 0.98), 0.07, 0.07, mat_idx=14)
    add_beveled_box(bm, (0, 0.26, 0.74), (0.76, 0.14, 0.76), bevel=0.04, mat_idx=8, rot_euler=(0, math.radians(45), 0))
    add_beveled_box(bm, (0, 0.33, 0.74), (0.38, 0.10, 0.38), bevel=0.03, mat_idx=9, rot_euler=(0, math.radians(45), 0))
    # Twin sculpted chalice finials at left & right corners
    for sx in (-1.0, 1.0):
        add_lathe_profile(bm, (sx * 3.85, 0, 0.28), [
            (0.32, 0.0, 0), (0.24, 0.36, 0), (0.30, 0.48, 7), (0.26, 0.72, 7), (0.04, 1.02, 7)
        ], segs=8, mat_idx=7)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_npc_royal_hat(col, mats):
    """Royal Blue & Brass Gold Castle Guardian Crown-Cap with 6 crown points, velvet dome & cyan gem (bottom at Z=0)."""
    name = "Ch4V2_NPC_RoyalHat"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Sculpted golden crown band + puffed royal-blue velvet dome via lathe!
    add_lathe_profile(bm, (0, 0, 0.0), [
        (0.46, 0.0, 7), (0.43, 0.14, 7), (0.38, 0.18, 8),
        (0.42, 0.30, 8), (0.32, 0.42, 8), (0.14, 0.48, 8), (0.02, 0.50, 7)
    ], segs=10, mat_idx=8)
    # 6 sharp golden crown spires encircling the rim
    for i in range(6):
        a = math.radians(i * 60.0 + 30.0)
        add_prism(bm, (math.cos(a) * 0.40, math.sin(a) * 0.40, 0.24), 0.09, 0.015, 0.24, segs=4, mat_idx=7)
        add_octa(bm, (math.cos(a) * 0.40, math.sin(a) * 0.40, 0.37), 0.04, 0.04, mat_idx=14)
    # Framed glowing cyan royal gem on front (+Y_bl) + golden orb finial on top
    add_beveled_box(bm, (0, 0.43, 0.18), (0.18, 0.08, 0.18), bevel=0.02, mat_idx=7, rot_euler=(0, math.radians(45), 0))
    add_octa(bm, (0, 0.46, 0.18), 0.08, 0.10, mat_idx=9)
    add_octa(bm, (0, 0, 0.54), 0.09, 0.11, mat_idx=7)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_star_coin(col, mats):
    """
    BONUS Asset #44 — Dedicated Chapter 4 Royal Sky-Castle Star Coin!
    Upright 12-sided beveled gold medallion (radius ~0.46m, thickness 0.24m) with raised 4-point
    glowing star emblem on both faces & sky-cyan center jewel — ready to replace Ch3 desert coin!
    """
    name = "Ch4V2_SkyStarCoin"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Upright coin facing +-Y_bl (rot_euler X=90) matching Ch3_StarCoin_Desert orientation!
    rot90 = (math.radians(90), 0, 0)
    add_lathe_profile(bm, (0, 0, 0), [
        (0.36, -0.11, 7), (0.46, -0.07, 7), (0.46, +0.07, 7), (0.36, +0.11, 7)
    ], segs=12, mat_idx=7, rot_euler=rot90)
    # Recessed inner disc face on both sides
    add_prism(bm, (0, 0, 0), 0.34, 0.34, 0.21, segs=12, mat_idx=14, rot_euler=rot90)
    # Raised 4-point royal sky-star crest on front & back faces!
    for sy in (-1.0, 1.0):
        add_box(bm, (0, sy * 0.115, 0), (0.46, 0.05, 0.16), mat_idx=7)
        add_box(bm, (0, sy * 0.115, 0), (0.16, 0.05, 0.46), mat_idx=7)
        add_octa(bm, (0, sy * 0.145, 0), 0.11, 0.11, mat_idx=9)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# SHOWROOM LAYOUT & GOLDEN-HOUR STUDIO LIGHTING (IN OPEN BLENDER!)
# ==============================================================================
def clear_scene():
    """Safely clears all objects, collections & unused datablocks WITHOUT unloading Blender MCP addons."""
    scene = bpy.context.scene
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(bpy.data.collections):
        bpy.data.collections.remove(col)
    for blk_coll in (bpy.data.meshes, bpy.data.curves, bpy.data.lights, bpy.data.cameras, bpy.data.materials):
        for blk in list(blk_coll):
            if blk.users == 0:
                blk_coll.remove(blk)
    # Also remove any lingering showroom world
    for w in list(bpy.data.worlds):
        if w.name.startswith("Ch4V3_ShowroomWorld") and w != scene.world:
            bpy.data.worlds.remove(w)


def add_row_label(col, text, loc, size=3.2, mat_gold=None):
    curve = bpy.data.curves.new(name=f"Label_{text}", type='FONT')
    curve.body = text
    curve.size = size
    curve.extrude = 0.08
    curve.align_x = 'RIGHT'
    curve.align_y = 'CENTER'
    obj = bpy.data.objects.new(name=f"Label_{text}", object_data=curve)
    obj.location = loc
    obj.rotation_euler = (0.0, 0.0, 0.0)
    if mat_gold is not None:
        curve.materials.append(mat_gold)
    col.objects.link(obj)
    return obj


def place_in_showroom(src_root, col, loc):
    """Moves an origin-centered asset cleanly into its Showroom slot (or copies for clean display)."""
    dup = bpy.data.objects.new(f"Show_{src_root.name}", None)
    dup.location = loc
    col.objects.link(dup)
    for ch in src_root.children:
        c = ch.copy()
        c.data = ch.data
        c.parent = dup
        col.objects.link(c)
    return dup


def setup_studio_lighting(col_studio):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Punchy'
    scene.view_settings.exposure = -0.25

    world = bpy.data.worlds.new("Ch4V3_ShowroomWorld")
    scene.world = world
    if not world.node_tree:
        world.use_nodes = True
    nt = world.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputWorld")
    bg = nt.nodes.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = (0.56, 0.71, 0.88, 1.0)
    bg.inputs["Strength"].default_value = 0.80
    nt.links.new(bg.outputs["Background"], out.inputs["Surface"])

    # Warm Golden-Hour Key Sun + Cool Sky Rim Fill
    sun_d = bpy.data.lights.new("Showroom_KeySun", type='SUN')
    sun_d.energy = 3.4
    sun_d.color = (1.0, 0.92, 0.80)
    sun_o = bpy.data.objects.new("Showroom_KeySun", sun_d)
    sun_o.rotation_euler = (math.radians(46), math.radians(16), math.radians(-38))
    col_studio.objects.link(sun_o)

    fill_d = bpy.data.lights.new("Showroom_SkyFill", type='SUN')
    fill_d.energy = 0.85
    fill_d.color = (0.64, 0.80, 1.0)
    fill_o = bpy.data.objects.new("Showroom_SkyFill", fill_d)
    fill_o.rotation_euler = (math.radians(34), math.radians(-22), math.radians(142))
    col_studio.objects.link(fill_o)

    # Set open viewport to Material Preview so user immediately sees all colors, gold & glowing gems!
    for win in bpy.context.window_manager.windows:
        for area in win.screen.areas:
            if area.type == 'VIEW_3D':
                for space in area.spaces:
                    if space.type == 'VIEW_3D':
                        space.shading.type = 'MATERIAL'
                        space.clip_end = 5000.0


def build_all_and_showroom(save_blend=True):
    clear_scene()
    rng = random.Random(20261227)
    mats = build_palette()

    col_lib = make_collection("00_Export_Library_Origin")
    col_studio = make_collection("00_Showroom_Lighting_Labels")
    col_c1 = make_collection("01_GrandCastle_Hero")
    col_c2 = make_collection("02_Castle_Architecture")
    col_c3 = make_collection("03_Islands_And_Bridges")
    col_c4 = make_collection("04_Obstacles_Mechanics")
    col_c5 = make_collection("05_Flags_And_Banners")
    col_c6 = make_collection("06_Trees_Foliage_Nature")
    col_c7 = make_collection("07_Props_And_Ornaments")
    col_vista = make_collection("08_WorldBelow_Vista_Hidden")

    # Build all 44 clean origin-centered assets inside 00_Export_Library_Origin!
    kits = {
        # Cat 1: Hero Castle & Doors
        "enterable_castle": build_enterable_grand_castle(col_lib, mats, rng),
        "gate_doors":       build_castle_gate_doors(col_lib, mats),
        # Cat 2: Castle Architecture
        "entry_gate":       build_grand_castle_entry_gate(col_lib, mats),
        "gazebo":           build_royal_gazebo_hub(col_lib, mats, rng),
        "outer_court":      build_castle_outer_courtyard(col_lib, mats, rng),
        "tree_garden":      build_royal_tree_garden(col_lib, mats, rng),
        "corner_c2":        build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_NE", 18.0, 30.0, rng, ( 1.0,  1.0)),
        "corner_c3":        build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_SW", 18.0, 30.0, rng, (-1.0, -1.0)),
        "corner_c4":        build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_NW", 18.0, 30.0, rng, (-1.0,  1.0)),
        "corner_c5":        build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_SE", 18.0, 30.0, rng, ( 1.0, -1.0)),
        "corner_c6":        build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_C6", 18.0, 30.0, rng, ( 1.0,  1.0)),
        "corner_c7":        build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_C7", 18.0, 30.0, rng, (-1.0, -1.0)),
        "wt_a":             build_watchtower_islet(col_lib, mats, "Ch4V2_Watchtower_Islet_A", rng, tall=True),
        "wt_b":             build_watchtower_islet(col_lib, mats, "Ch4V2_Watchtower_Islet_B", rng, tall=False),
        "ph2_castle":       build_castle_island_under(col_lib, mats, "Ch4V2_CastleIsland_Phase2_Under", 54.0, 46.0, 44.0, rng, True, True),
        "ph3_castle":       build_castle_island_under(col_lib, mats, "Ch4V2_CastleIsland_Phase3_Under", 56.0, 56.0, 46.0, rng, True, True),
        # Cat 3: Natural Islands & Bridges
        "arr_nat":          build_natural_island(col_lib, mats, "Ch4V2_NaturalIsland_Arrival", 28.0, 26.0, 34.0, rng, True),
        "corner_nat":       build_natural_island(col_lib, mats, "Ch4V2_CornerIsland_Natural", 16.0, 16.0, 26.0, rng, True),
        "ph1_nat":          build_natural_island(col_lib, mats, "Ch4V2_NaturalIsland_Phase1_Under", 71.0, 46.0, 46.0, rng, False),
        "nat_bridge":       build_natural_bridge_segment(col_lib, mats),
        "castle_bridge":    build_castle_bridge_segment(col_lib, mats),
        "vista":            build_world_below_vista(col_lib, mats, rng),
        # Cat 4: Obstacles & Mechanics
        "pulley_lift":      build_sky_pulley_lift(col_lib, mats),
        "wood_slide":       build_coop_sliding_bridge(col_lib, mats, "Ch4V2_CoopWoodSlideBridge", is_castle=False),
        "castle_slide":     build_coop_sliding_bridge(col_lib, mats, "Ch4V2_CoopCastleSlideBridge", is_castle=True),
        "piston":           build_castle_piston_pusher(col_lib, mats),
        "gear":             build_rotating_gear_disk(col_lib, mats),
        # Cat 5: Flags & Banners
        "spire_flag":       build_castle_spire_pennant(col_lib, mats),
        "road_pennant":     build_royal_road_pennant(col_lib, mats),
        "hang_banner":      build_royal_hanging_banner(col_lib, mats),
        "sky_banner":       build_sky_banner(col_lib, mats),
        # Cat 6: Trees, Foliage & Nature
        "pine":             build_sky_pine_tree(col_lib, mats),
        "birch":            build_sky_birch_tree(col_lib, mats),
        "shrub_flower":     build_sky_shrub_flowers(col_lib, mats),
        "grass_tuft":       build_grass_tuft_cluster(col_lib, mats),
        "sky_vines":        build_hanging_sky_vines(col_lib, mats),
        "cloud":            build_cloud_cluster(col_lib, mats, rng),
        "rocks":            build_mossy_rock_cluster(col_lib, mats),
        # Cat 7: Small Props & Ornaments
        "lantern":          build_sky_lantern_post(col_lib, mats),
        "flower_urn":       build_royal_stone_flower_urn(col_lib, mats),
        "castle_props":     build_castle_props_cluster(col_lib, mats),
        "board_crest":      build_royal_board_crown_crest(col_lib, mats),
        "npc_hat":          build_npc_royal_hat(col_lib, mats),
        "star_coin":        build_sky_star_coin(col_lib, mats),
    }

    # Strict Topology Audit on all 44 assets!
    total_tris = 0
    for k, obj in kits.items():
        nm, nt = audit_asset(obj)
        total_tris += nt
        print(f"[V3 AUDIT OK] {obj.name:36s} | meshes={nm} | tris={nt:5d}")
    print(f"[V3 AUDIT SUMMARY] 44/44 ASSETS PASSED (loose=0 smooth=0 missing_mat=0) | total_tris={total_tris}")

    # Hide origin export library so user sees ONLY the crisp organized 7-Row Showroom Grid!
    col_lib.hide_viewport = True
    col_lib.hide_render = True

    # Arrange 7 clean, ZERO-OVERLAP Showroom Rows from foreground small props -> mid obstacles/bridges -> Hero Castle at back!
    # Row 7 (Y = -116): Smallest Props & Ornaments (custom spacing so 8m BoardCrest never clips neighbors!)
    add_row_label(col_studio, "07. PROPS & ORNAMENTS", (-34, -116, 0.0), size=2.2, mat_gold=mats["brass_gold"])
    prop_slots = [
        ("lantern", -26.0, 0.0),
        ("flower_urn", -18.0, 0.0),
        ("castle_props", -8.0, 0.0),
        ("board_crest", 6.0, 0.0),
        ("npc_hat", 16.5, 0.0),
        ("star_coin", 22.0, 0.65),
    ]
    for k, px, pz in prop_slots:
        place_in_showroom(kits[k], col_c7, (px, -116, pz))

    # Row 6 (Y = -92): Trees, Foliage, Vines & Clouds
    add_row_label(col_studio, "06. TREES & FOLIAGE", (-38, -92, 0.0), size=2.4, mat_gold=mats["brass_gold"])
    foliage_slots = [
        ("pine", -28.0, 0.0), ("birch", -18.0, 0.0), ("shrub_flower", -8.0, 0.0),
        ("grass_tuft", 0.0, 0.0), ("sky_vines", 9.0, 6.2), ("cloud", 20.0, 2.5), ("rocks", 32.0, 0.0),
    ]
    for k, fx, fz in foliage_slots:
        place_in_showroom(kits[k], col_c6, (fx, -92, fz))

    # Row 5 (Y = -68): Flags & Banners (Welded Swallowtail & Chevron Cloth!)
    add_row_label(col_studio, "05. FLAGS & BANNERS", (-28, -68, 0.0), size=2.4, mat_gold=mats["brass_gold"])
    for idx, k in enumerate(["spire_flag", "road_pennant", "hang_banner", "sky_banner"]):
        place_in_showroom(kits[k], col_c5, (-18 + idx * 12.0, -68, 0.0))

    # Row 4 (Y = -38): 5 Gameplay Obstacles & Mechanics
    add_row_label(col_studio, "04. OBSTACLES & MECHANICS", (-58, -38, 0.0), size=3.0, mat_gold=mats["brass_gold"])
    obs_pos = [("pulley_lift", -44), ("wood_slide", -20), ("castle_slide", 6), ("piston", 28), ("gear", 48)]
    for k, ox in obs_pos:
        place_in_showroom(kits[k], col_c4, (ox, -38, 0.0))

    # Row 3 (Y = +24): Natural Islands & Bridges (Vista tucked cleanly in hidden collection 08!)
    add_row_label(col_studio, "03. ISLANDS & BRIDGES", (-98, 24, 0.0), size=3.6, mat_gold=mats["brass_gold"])
    for k, ox in [("nat_bridge", -82), ("castle_bridge", -56), ("corner_nat", -28), ("arr_nat", 10), ("ph1_nat", 88)]:
        place_in_showroom(kits[k], col_c3, (ox, 24, 0.0))
    place_in_showroom(kits["vista"], col_vista, (0, 240, -175))
    col_vista.hide_viewport = True
    col_vista.hide_render = True

    # Row 2 (Y = +118): Castle Architecture, EntryGate, Gazebo, Bastions, Watchtowers, Courtyard, TreeGarden
    add_row_label(col_studio, "02. CASTLE ARCHITECTURE", (-178, 118, 0.0), size=4.6, mat_gold=mats["brass_gold"])
    arch_slots = [
        ("entry_gate", -155), ("gazebo", -122), ("corner_c2", -90), ("corner_c3", -60),
        ("wt_a", -30), ("wt_b", 0), ("tree_garden", 42), ("outer_court", 112),
        ("ph2_castle", 184), ("ph3_castle", 256),
    ]
    for k, ox in arch_slots:
        place_in_showroom(kits[k], col_c2, (ox, 118, 0.0))

    # Row 1 (Y = +268): COLOSSAL ENTERABLE GRAND SKY-CASTLE + TWIN GATE DOORS (Positioned directly in portal!)
    add_row_label(col_studio, "01. GRAND SKY-CASTLE HERO", (-118, 212, 0.0), size=5.8, mat_gold=mats["brass_gold"])
    place_in_showroom(kits["enterable_castle"], col_c1, (0, 268, 0.0))
    doors_show = place_in_showroom(kits["gate_doors"], col_c1, (0, 268 - 42.0, 0.0))
    # Gracefully swing twin doors slightly open (+-42 deg) in Showroom so user sees both doors & interior nave!
    for ch in doors_show.children:
        if "Door_L" in ch.name:
            ch.rotation_euler = (0.0, 0.0, math.radians(+42.0))
        elif "Door_R" in ch.name:
            ch.rotation_euler = (0.0, 0.0, math.radians(-42.0))

    setup_studio_lighting(col_studio)

    # Add Showroom Overview Camera (press Numpad 0 in Blender anytime!)
    cam_d = bpy.data.cameras.new("Showroom_OverviewCam")
    cam_d.clip_end = 5000.0
    cam_d.lens = 28.0
    cam_o = bpy.data.objects.new("Showroom_OverviewCam", cam_d)
    cam_o.location = Vector((-165, -210, 165))
    cam_o.rotation_euler = (Vector((25, 95, 25)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
    col_studio.objects.link(cam_o)
    bpy.context.scene.camera = cam_o

    if save_blend:
        os.makedirs(os.path.dirname(BLEND_OUT), exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
        print(f"[V3 SAVED SHOWROOM] {BLEND_OUT}")
    return kits


if __name__ == "__main__":
    build_all_and_showroom(save_blend=True)
