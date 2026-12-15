"""Modular Tearaway Unfolded papercraft props for Chapter 3: Arid Canyon & Desert Ruins.

10 Mechanical Props (matching 4 Adventure Zones x 2 mechanics + NetBuild reskin + BorderGate):
1. Ch3_CanyonDrawbridge_Deck
2. Ch3_SlidingMonolith
3. Ch3_PatternTile_Pad
4. Ch3_ObeliskPendulum
5. Ch3_SandWindEmitter
6. Ch3_SunRelic_Orb
7. Ch3_SandRelic_Pedestal
8. Ch3_ThermalSandGeyser_Pad
9. Ch3_CanyonSeesaw
10. Ch3_RuinsSunkenPlatform
+ Ch3_BorderGate_ToCh4

Dressing & Landmarks:
- Ch3_SaguaroCactus_Paper, Ch3_AcaciaTree_Paper, Ch3_DesertShrub_Tuft,
- Ch3_SandstoneBoulder, Ch3_RuinedArch_Pillar, Ch3_BrassLantern_Post,
- Ch3_PennantBanner_Red, Ch3_DryPine_Transition, Ch3_OrigamiHawk_Landmark
"""

import math
import bmesh
from mathutils import Vector, Matrix, Euler


def _add_octa(bm, center, rxy, rz, mat_idx=0, rot_z=0.0):
    cx, cy, cz = center
    c, s = math.cos(rot_z), math.sin(rot_z)
    pts = [
        (0, 0, rz), (0, 0, -rz),
        (rxy, 0, 0), (0, rxy, 0), (-rxy, 0, 0), (0, -rxy, 0),
    ]
    vs = [bm.verts.new((cx + px * c - py * s, cy + px * s + py * c, cz + pz)) for px, py, pz in pts]
    for a, b, d in [(0,2,3),(0,3,4),(0,4,5),(0,5,2),(1,3,2),(1,4,3),(1,5,4),(1,2,5)]:
        f = bm.faces.new((vs[a], vs[b], vs[d]))
        f.material_index = mat_idx


def _add_prism(bm, center, r_bot, r_top, height, segs=6, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    cx, cy, cz = center
    xf = Matrix.Translation((cx, cy, cz)) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segs,
        radius1=r_bot, radius2=r_top, depth=height, matrix=xf
    )
    vset = set(res["verts"])
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx


def build_canyon_drawbridge_deck(col, mats, helpers, name="Ch3_CanyonDrawbridge_Deck", location=(0, 0, 0), width=8.4, length=12.0, thickness=0.46):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    # Top sits at Z = 0; hinged cleanly at rear edge (Y = 0 or centered for Unity pivot!)
    add_box(bm, (0, 0, -thickness * 0.5), (width, length, thickness), mat_idx=0, taper_top=1.0)
    # Stratified timber edge beams
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * (width * 0.48), 0, -thickness * 0.45), (0.46, length + 0.16, thickness * 1.18), mat_idx=1)
        # Short beveled curb blocks along bridge edges
        n_curbs = max(3, int(round(length / 2.6)))
        for i in range(n_curbs):
            py = -length * 0.42 + (length * 0.84) * (i / max(1, n_curbs - 1))
            add_box(bm, (sx * (width * 0.47), py, 0.24), (0.34, 1.10, 0.48), mat_idx=2, taper_top=0.78)
    # Center chevron golden paper inlay stripes
    for i in range(3):
        py = -length * 0.30 + i * (length * 0.30)
        add_box(bm, (0, py, 0.025), (width * 0.55, 0.45, 0.05), mat_idx=3)
    # Cross underside stone ribs
    for py in (-length * 0.35, 0.0, length * 0.35):
        add_box(bm, (0, py, -thickness - 0.18), (width * 0.92, 0.65, 0.36), mat_idx=2)
    finalize(bm, f"{name}_Mesh", [mats["sandstone_light"], mats["cedar_wood"], mats["terracotta"], mats["chevron_gold"]], col, parent=root)
    return root


def build_sliding_monolith(col, mats, helpers, name="Ch3_SlidingMonolith", location=(0, 0, 0), width=6.2, height=4.8, depth=1.5):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    # Base plinth at Z=0
    add_box(bm, (0, 0, 0.28), (width + 0.35, depth + 0.35, 0.56), mat_idx=1, taper_top=0.92)
    add_box(bm, (0, 0, height * 0.5 + 0.12), (width, depth, height - 0.24), mat_idx=0, taper_top=0.88)
    # Strata horizontal accent bands
    add_box(bm, (0, 0, height * 0.35), (width + 0.12, depth + 0.12, 0.42), mat_idx=1)
    add_box(bm, (0, 0, height * 0.68), (width + 0.08, depth + 0.14, 0.32), mat_idx=2)
    # Top cornice cap
    add_box(bm, (0, 0, height + 0.14), (width * 0.94, depth * 1.08, 0.34), mat_idx=1, taper_top=0.82)
    # Vertical warning chevron ribs front & back
    for sy in (-1.0, 1.0):
        for sx in (-width * 0.28, 0.0, width * 0.28):
            add_box(bm, (sx, sy * (depth * 0.52), height * 0.5), (0.34, 0.12, height * 0.52), mat_idx=2)
    finalize(bm, f"{name}_Mesh", [mats["sandstone_mid"], mats["terracotta_dark"], mats["chevron_gold"]], col, parent=root)
    return root


def build_pattern_tile_pad(col, mats, helpers, name="Ch3_PatternTile_Pad", location=(0, 0, 0), size=3.4, thickness=0.44):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    # Flat walkable top at Z=0
    add_box(bm, (0, 0, -thickness * 0.5), (size, size, thickness), mat_idx=0, taper_top=1.0)
    add_box(bm, (0, 0, -thickness - 0.14), (size * 0.80, size * 0.80, 0.28), mat_idx=1, taper_top=0.72)
    # Recessed glyph frame border
    add_box(bm, (0, 0, 0.015), (size * 0.72, size * 0.72, 0.03), mat_idx=2)
    add_box(bm, (0, 0, 0.025), (size * 0.50, size * 0.50, 0.03), mat_idx=0)
    finalize(bm, f"{name}_Mesh", [mats["sandstone_light"], mats["terracotta_dark"], mats["oasis_cyan"]], col, parent=root)
    return root


def build_obelisk_pendulum(col, mats, helpers, name="Ch3_ObeliskPendulum", location=(0, 0, 0), span_half_w=4.6, arch_h=8.2):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)

    # Frame (twin sandstone pillars + lintel beam)
    bm_frame = bmesh.new()
    for sx in (-1.0, 1.0):
        add_box(bm_frame, (sx * span_half_w, 0, 0.4), (2.2, 2.2, 0.8), mat_idx=1, taper_top=0.9)
        add_box(bm_frame, (sx * span_half_w, 0, arch_h * 0.5), (1.55, 1.55, arch_h), mat_idx=0, taper_top=0.78)
        add_box(bm_frame, (sx * span_half_w, 0, arch_h + 0.55), (2.0, 2.0, 1.1), mat_idx=1, taper_top=0.65)
    add_box(bm_frame, (0, 0, arch_h), (span_half_w * 2.0 + 1.8, 1.35, 1.15), mat_idx=1, taper_top=0.92)
    add_box(bm_frame, (0, 0, arch_h + 0.72), (span_half_w * 1.4, 0.9, 0.35), mat_idx=2)
    finalize(bm_frame, f"{name}_Arch", [mats["sandstone_mid"], mats["terracotta_dark"], mats["chevron_gold"]], col, parent=root)

    # Swinging Arm Pivot child (origin at lintel hinge)
    pivot = create_empty("PendulumArm_Pivot", col, location=(0, 0, arch_h - 0.15))
    pivot.parent = root
    bm_arm = bmesh.new()
    arm_len = arch_h - 2.0
    add_box(bm_arm, (0, 0, -arm_len * 0.5), (0.34, 0.34, arm_len), mat_idx=0)
    # Faceted sandstone sun-blade bob at bottom
    add_box(bm_arm, (0, 0, -arm_len), (2.5, 0.72, 1.65), mat_idx=1, taper_top=0.75)
    _add_octa(bm_arm, (0, 0, -arm_len), 0.78, 0.95, mat_idx=2)
    add_box(bm_arm, (0, 0, -arm_len - 0.92), (1.8, 0.45, 0.42), mat_idx=2, taper_top=0.4)
    finalize(bm_arm, f"{name}_Bob", [mats["cedar_wood"], mats["crimson_cloth"], mats["chevron_gold"]], col, parent=pivot)
    return root


def build_sand_wind_emitter(col, mats, helpers, name="Ch3_SandWindEmitter", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    # Grounded tapered desert stone tower
    add_box(bm, (0, 0, 0.45), (3.4, 3.4, 0.9), mat_idx=1, taper_top=0.9)
    add_box(bm, (0, 0, 2.75), (2.6, 2.6, 4.2), mat_idx=0, taper_top=0.78)
    add_box(bm, (0, 0, 5.10), (3.1, 3.1, 0.65), mat_idx=1, taper_top=0.92)
    # Circular nozzle duct pointing +Y in Blender (+Z forward in Unity!)
    _add_prism(bm, (0, 0.45, 3.35), 1.45, 1.32, 2.1, segs=8, mat_idx=2, rot_euler=(math.pi * 0.5, 0, 0))
    _add_prism(bm, (0, 1.40, 3.35), 1.55, 1.55, 0.25, segs=8, mat_idx=3, rot_euler=(math.pi * 0.5, 0, 0))
    finalize(bm, f"{name}_Housing", [mats["sandstone_mid"], mats["terracotta_dark"], mats["cedar_wood"], mats["saffron_wind"]], col, parent=root)

    rotor = create_empty("WindTurbine_Rotor", col, location=(0, 1.18, 3.35))
    rotor.parent = root
    bm_r = bmesh.new()
    _add_prism(bm_r, (0, 0, 0), 0.34, 0.24, 0.48, segs=6, mat_idx=1, rot_euler=(math.pi * 0.5, 0, 0))
    for i in range(4):
        ang = i * math.pi * 0.5
        xf_blade = Matrix.Rotation(ang, 4, "Y") @ Matrix.Translation((0.72, 0.0, 0.0)) @ Matrix.Rotation(0.28, 4, "X")
        res = bmesh.ops.create_cube(bm_r, size=1.0, matrix=xf_blade @ Matrix.Diagonal((1.15, 0.08, 0.34, 1.0)))
        vset = set(res["verts"])
        for f in bm_r.faces:
            if all(v in vset for v in f.verts):
                f.material_index = 0
    finalize(bm_r, f"{name}_Rotor", [mats["cloth_cream"], mats["chevron_gold"]], col, parent=rotor)
    return root


def build_sun_relic_orb(col, mats, helpers, name="Ch3_SunRelic_Orb", location=(0, 0, 0)):
    finalize, create_empty = helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    _add_octa(bm, (0, 0, 0.85), 0.72, 0.85, mat_idx=0)
    _add_octa(bm, (0, 0, 0.85), 0.92, 0.22, mat_idx=1, rot_z=math.pi * 0.25)
    finalize(bm, f"{name}_Mesh", [mats["amber_glow"], mats["chevron_gold"]], col, parent=root)
    return root


def build_sand_relic_pedestal(col, mats, helpers, name="Ch3_SandRelic_Pedestal", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    _add_prism(bm, (0, 0, 0.25), 1.65, 1.45, 0.50, segs=8, mat_idx=1)
    _add_prism(bm, (0, 0, 0.85), 1.15, 0.95, 0.80, segs=8, mat_idx=0)
    _add_prism(bm, (0, 0, 1.32), 1.38, 1.38, 0.22, segs=8, mat_idx=1)
    _add_prism(bm, (0, 0, 1.45), 0.88, 0.88, 0.10, segs=8, mat_idx=2)
    finalize(bm, f"{name}_Mesh", [mats["sandstone_mid"], mats["terracotta_dark"], mats["oasis_cyan"]], col, parent=root)
    return root


def build_thermal_sand_geyser_pad(col, mats, helpers, name="Ch3_ThermalSandGeyser_Pad", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm_base = bmesh.new()
    _add_prism(bm_base, (0, 0, 0.30), 2.35, 1.95, 0.60, segs=8, mat_idx=0)
    _add_prism(bm_base, (0, 0, 0.68), 2.05, 1.80, 0.24, segs=8, mat_idx=1)
    for i in range(6):
        ang = i * (math.tau / 6.0)
        fx, fy = math.cos(ang) * 1.78, math.sin(ang) * 1.78
        add_box(bm_base, (fx, fy, 0.78), (0.48, 0.32, 0.62), mat_idx=2, taper_top=0.35, rot_euler=(0.35, 0, ang))
    finalize(bm_base, "GeyserCrater_Base", [mats["terracotta_dark"], mats["sandstone_light"], mats["crimson_cloth"]], col, parent=root)

    cap = create_empty("GeyserPad_Cap", col, location=(0, 0, 0.80))
    cap.parent = root
    bm_cap = bmesh.new()
    _add_prism(bm_cap, (0, 0, 0.08), 1.48, 1.38, 0.20, segs=8, mat_idx=0)
    finalize(bm_cap, "GeyserPad_Cap_Mesh", [mats["amber_glow"]], col, parent=cap)
    return root


def build_canyon_seesaw(col, mats, helpers, name="Ch3_CanyonSeesaw", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm_base = bmesh.new()
    add_box(bm_base, (0, 0, 0.22), (3.4, 2.2, 0.44), mat_idx=1, taper_top=0.9)
    _add_prism(bm_base, (0, 0, 0.78), 0.78, 0.62, 2.4, segs=6, mat_idx=0, rot_euler=(0, math.pi * 0.5, 0))
    finalize(bm_base, f"{name}_Fulcrum", [mats["terracotta_dark"], mats["sandstone_mid"]], col, parent=root)

    plank = create_empty("Seesaw_Plank", col, location=(0, 0, 1.24))
    plank.parent = root
    bm_p = bmesh.new()
    add_box(bm_p, (0, 0, 0), (3.2, 10.6, 0.36), mat_idx=0)
    for sy in (-4.1, 4.1):
        _add_prism(bm_p, (0, sy, 0.23), 1.25, 1.15, 0.14, segs=8, mat_idx=(1 if sy < 0 else 2))
    finalize(bm_p, f"{name}_PlankMesh", [mats["cedar_wood"], mats["oasis_cyan"], mats["chevron_gold"]], col, parent=plank)
    return root


def build_ruins_sunken_platform(col, mats, helpers, name="Ch3_RuinsSunkenPlatform", location=(0, 0, 0), outer_r=3.8):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    segs = 12
    rim_r = outer_r - 0.35
    seg_w = (math.tau * rim_r / segs) * 1.14
    for i in range(segs):
        ang = i * (math.tau / segs)
        px, py = math.sin(ang) * rim_r, math.cos(ang) * rim_r
        add_box(bm, (px, py, 0.28), (seg_w, 0.85, 0.60), mat_idx=(0 if i % 2 == 0 else 1), taper_top=0.88, rot_euler=(0, 0, -ang))
    _add_prism(bm, (0, 0, -0.05), outer_r + 0.18, outer_r + 0.18, 0.22, segs=12, mat_idx=2)
    finalize(bm, f"{name}_Mesh", [mats["sandstone_light"], mats["terracotta"], mats["terracotta_dark"]], col, parent=root)
    return root


def build_border_gate_to_ch4(col, mats, helpers, name="Ch3_BorderGate_ToCh4", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    for sx in (-5.6, 5.6):
        add_box(bm, (sx, 0, 2.2), (2.8, 2.8, 4.4), mat_idx=0, taper_top=0.85)
        add_box(bm, (sx, 0, 6.2), (2.3, 2.3, 4.0), mat_idx=1, taper_top=0.76)
        add_box(bm, (sx, 0, 8.6), (2.7, 2.7, 0.8), mat_idx=2, taper_top=0.9)
    add_box(bm, (0, 0, 8.6), (14.8, 2.9, 1.9), mat_idx=1, taper_top=0.9)
    add_box(bm, (0, 0, 9.7), (13.6, 2.6, 0.55), mat_idx=2)
    # Open monumental arch (no solid orange center slab so Portal_To_SC_Chapter4-Revisi shines cleanly inside!)
    finalize(bm, f"{name}_Mesh", [mats["terracotta_dark"], mats["moss_stone"], mats["pine_green"]], col, parent=root)
    return root


def build_saguaro_cactus(col, mats, helpers, name="Ch3_SaguaroCactus_Paper", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    _add_prism(bm, (0, 0, 1.8), 0.42, 0.34, 3.6, segs=6, mat_idx=0)
    add_box(bm, (0.72, 0, 1.9), (1.05, 0.42, 0.42), mat_idx=0)
    _add_prism(bm, (1.12, 0, 2.75), 0.28, 0.22, 1.75, segs=6, mat_idx=0)
    add_box(bm, (-0.65, 0, 1.45), (0.95, 0.38, 0.38), mat_idx=0)
    _add_prism(bm, (-1.02, 0, 2.15), 0.25, 0.20, 1.45, segs=6, mat_idx=0)
    _add_octa(bm, (0, 0, 3.72), 0.22, 0.18, mat_idx=1)
    finalize(bm, f"{name}_Mesh", [mats["cactus_green"], mats["crimson_cloth"]], col, parent=root)
    return root


def build_acacia_tree(col, mats, helpers, name="Ch3_AcaciaTree_Paper", location=(0, 0, 0)):
    finalize, create_empty = helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    _add_prism(bm, (0, 0, 2.8), 0.48, 0.26, 5.6, segs=5, mat_idx=0, rot_euler=(0.06, -0.05, 0))
    _add_prism(bm, (1.1, 0.2, 4.9), 0.22, 0.14, 2.6, segs=5, mat_idx=0, rot_euler=(0.1, 0.8, 0.2))
    _add_prism(bm, (-1.0, -0.3, 4.6), 0.20, 0.13, 2.3, segs=5, mat_idx=0, rot_euler=(-0.1, -0.75, -0.15))
    # Layered flat Tearaway canopies
    _add_prism(bm, (0.2, 0.1, 5.95), 3.6, 2.9, 0.48, segs=7, mat_idx=1)
    _add_prism(bm, (2.2, 0.4, 5.45), 2.1, 1.65, 0.40, segs=6, mat_idx=2)
    _add_prism(bm, (-1.9, -0.5, 5.15), 1.9, 1.45, 0.38, segs=6, mat_idx=2)
    finalize(bm, f"{name}_Mesh", [mats["cedar_wood"], mats["acacia_olive"], mats["desert_gold_leaf"]], col, parent=root)
    return root


def build_desert_shrub(col, mats, helpers, name="Ch3_DesertShrub_Tuft", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    for i in range(6):
        ang = i * (math.tau / 6.0)
        h = 0.55 + (i % 2) * 0.32
        add_box(bm, (math.cos(ang) * 0.35, math.sin(ang) * 0.35, h * 0.5), (0.38, 0.08, h), mat_idx=(0 if i % 2 == 0 else 1), taper_top=0.2, rot_euler=(0.25, 0, ang))
    finalize(bm, f"{name}_Mesh", [mats["desert_gold_leaf"], mats["acacia_olive"]], col, parent=root)
    return root


def build_sandstone_boulder(col, mats, helpers, name="Ch3_SandstoneBoulder", location=(0, 0, 0)):
    finalize, create_empty = helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.8)
    for v in bm.verts:
        v.co.x *= 1.35
        v.co.z = max(-0.08, v.co.z * 0.65 + 0.92)
    for f in bm.faces:
        f.material_index = 1 if f.normal.z > 0.45 else 0
    finalize(bm, f"{name}_Mesh", [mats["terracotta_dark"], mats["sandstone_mid"]], col, parent=root)
    return root


def build_ruined_arch_pillar(col, mats, helpers, name="Ch3_RuinedArch_Pillar", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.38), (1.9, 1.9, 0.76), mat_idx=1, taper_top=0.92)
    add_box(bm, (0, 0, 2.55), (1.28, 1.28, 3.8), mat_idx=0, taper_top=0.84)
    add_box(bm, (0, 0, 4.65), (1.65, 1.65, 0.55), mat_idx=1, taper_top=0.86)
    finalize(bm, f"{name}_Mesh", [mats["sandstone_light"], mats["terracotta"]], col, parent=root)
    return root


def build_brass_lantern_post(col, mats, helpers, name="Ch3_BrassLantern_Post", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.18), (0.72, 0.72, 0.36), mat_idx=1, taper_top=0.85)
    add_box(bm, (0, 0, 1.85), (0.20, 0.20, 3.3), mat_idx=0)
    add_box(bm, (0.35, 0, 3.35), (0.95, 0.16, 0.16), mat_idx=0)
    add_box(bm, (0.72, 0, 2.85), (0.58, 0.58, 0.72), mat_idx=2, taper_top=0.82)
    add_box(bm, (0.72, 0, 3.28), (0.76, 0.76, 0.18), mat_idx=1, taper_top=0.5)
    finalize(bm, f"{name}_Mesh", [mats["cedar_wood"], mats["terracotta_dark"], mats["amber_glow"]], col, parent=root)
    return root


def build_pennant_banner(col, mats, helpers, name="Ch3_PennantBanner_Red", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    _add_prism(bm, (0, 0, 2.5), 0.12, 0.08, 5.0, segs=5, mat_idx=0)
    add_box(bm, (0.95, 0, 4.15), (1.85, 0.08, 1.15), mat_idx=1, taper_top=0.92)
    add_box(bm, (1.15, 0, 4.15), (0.70, 0.10, 0.32), mat_idx=2)
    finalize(bm, f"{name}_Mesh", [mats["cedar_wood"], mats["crimson_cloth"], mats["chevron_gold"]], col, parent=root)
    return root


def build_dry_pine_transition(col, mats, helpers, name="Ch3_DryPine_Transition", location=(0, 0, 0)):
    finalize, create_empty = helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    _add_prism(bm, (0, 0, 2.2), 0.42, 0.24, 4.4, segs=5, mat_idx=0)
    for tier, (z, r, h) in enumerate([(3.6, 2.8, 2.4), (5.3, 2.15, 2.2), (6.8, 1.45, 2.0)]):
        _add_prism(bm, (0, 0, z), r, 0.18, h, segs=6, mat_idx=(1 if tier < 2 else 2))
    finalize(bm, f"{name}_Mesh", [mats["cedar_wood"], mats["pine_green"], mats["acacia_olive"]], col, parent=root)
    return root


def build_origami_hawk(col, mats, helpers, name="Ch3_OrigamiHawk_Landmark", location=(0, 0, 0)):
    add_box, finalize, create_empty = helpers["add_box"], helpers["finalize"], helpers["create_empty"]
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.6), (1.1, 3.2, 0.6), mat_idx=0, taper_top=0.55)
    add_box(bm, (2.6, -0.2, 0.85), (4.4, 1.45, 0.18), mat_idx=1, rot_euler=(0.08, -0.18, -0.18))
    add_box(bm, (-2.6, -0.2, 0.85), (4.4, 1.45, 0.18), mat_idx=1, rot_euler=(0.08, 0.18, 0.18))
    add_box(bm, (0, -2.0, 0.65), (1.55, 1.2, 0.15), mat_idx=2, rot_euler=(-0.15, 0, 0))
    add_box(bm, (0, 1.85, 0.72), (0.55, 0.75, 0.45), mat_idx=2, taper_top=0.3)
    finalize(bm, f"{name}_Mesh", [mats["sandstone_light"], mats["terracotta"], mats["chevron_gold"]], col, parent=root)
    return root


def build_all_showcase_props(col_kit, mats, helpers):
    builders = [
        ("Ch3_CanyonDrawbridge_Deck", lambda loc: build_canyon_drawbridge_deck(col_kit, mats, helpers, location=loc)),
        ("Ch3_SlidingMonolith", lambda loc: build_sliding_monolith(col_kit, mats, helpers, location=loc)),
        ("Ch3_PatternTile_Pad", lambda loc: build_pattern_tile_pad(col_kit, mats, helpers, location=loc)),
        ("Ch3_ObeliskPendulum", lambda loc: build_obelisk_pendulum(col_kit, mats, helpers, location=loc)),
        ("Ch3_SandWindEmitter", lambda loc: build_sand_wind_emitter(col_kit, mats, helpers, location=loc)),
        ("Ch3_SunRelic_Orb", lambda loc: build_sun_relic_orb(col_kit, mats, helpers, location=loc)),
        ("Ch3_SandRelic_Pedestal", lambda loc: build_sand_relic_pedestal(col_kit, mats, helpers, location=loc)),
        ("Ch3_ThermalSandGeyser_Pad", lambda loc: build_thermal_sand_geyser_pad(col_kit, mats, helpers, location=loc)),
        ("Ch3_CanyonSeesaw", lambda loc: build_canyon_seesaw(col_kit, mats, helpers, location=loc)),
        ("Ch3_RuinsSunkenPlatform", lambda loc: build_ruins_sunken_platform(col_kit, mats, helpers, location=loc)),
        ("Ch3_BorderGate_ToCh4", lambda loc: build_border_gate_to_ch4(col_kit, mats, helpers, location=loc)),
        ("Ch3_SaguaroCactus_Paper", lambda loc: build_saguaro_cactus(col_kit, mats, helpers, location=loc)),
        ("Ch3_AcaciaTree_Paper", lambda loc: build_acacia_tree(col_kit, mats, helpers, location=loc)),
        ("Ch3_DesertShrub_Tuft", lambda loc: build_desert_shrub(col_kit, mats, helpers, location=loc)),
        ("Ch3_SandstoneBoulder", lambda loc: build_sandstone_boulder(col_kit, mats, helpers, location=loc)),
        ("Ch3_RuinedArch_Pillar", lambda loc: build_ruined_arch_pillar(col_kit, mats, helpers, location=loc)),
        ("Ch3_BrassLantern_Post", lambda loc: build_brass_lantern_post(col_kit, mats, helpers, location=loc)),
        ("Ch3_PennantBanner_Red", lambda loc: build_pennant_banner(col_kit, mats, helpers, location=loc)),
        ("Ch3_DryPine_Transition", lambda loc: build_dry_pine_transition(col_kit, mats, helpers, location=loc)),
        ("Ch3_OrigamiHawk_Landmark", lambda loc: build_origami_hawk(col_kit, mats, helpers, location=loc)),
    ]
    roots = []
    for idx, (label, fn) in enumerate(builders):
        col_i = idx % 5
        row_i = idx // 5
        loc = (col_i * 14.0 - 28.0, row_i * 16.0 - 260.0, 0.0)
        roots.append(fn(loc))
    return roots
