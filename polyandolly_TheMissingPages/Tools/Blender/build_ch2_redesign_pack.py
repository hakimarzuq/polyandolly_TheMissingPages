"""Build Chapter 2 Redesign Pack (.blend) — 100% Solid Color Papercraft aesthetic:

Collections:
  01_Ch2_GoaEs_Parts:
    - Ch2_GoaEs_VaultShell: Cobblestone cavern road + sculpted open-side stone arch bays (X=420..524, Z=296, Y=4.0->3.0)
    - Ch2_GoaEs_ArchRib_01..09: 9 thick faceted stone arch ribs with flared rock piers + base boulders
  02_GoaEs_Cave_Props:
    - Ch2_GoaEs_EntryArch (standalone faceted stone cavern mouth arch)
    - Ch2_GoaEs_SpireCluster (purple faceted stalagmite spire cluster)
    - Ch2_GoaEs_BoulderCluster (faceted purple rock boulders)
    - Ch2_GoaEs_CrystalCyan (emissive cyan crystal cluster)
    - Ch2_GoaEs_CrystalPurple (emissive magenta-purple crystal cluster)
    - Ch2_GoaEs_IceSpike (pale ice crystal peak)
    - Ch2_GoaEs_WallTorch (wooden bracket + glowing paper flame)
  03_Station_Platform_Floor_And_Edges:
    - Ch2_CobblePlatform_Floor_24x24, 30x32, 30x22 (cobblestone tiled floors + stone trim frame)
    - Ch2_Station_CliffOutcrop_12m (snow-topped rocky cliff shelf for station perimeter framing)
  04_Coaster_Gate2_Frame_And_Door:
    - Ch2_Coaster_GateRow_Frame (3-bay timber portal frame + 4 bolted posts + knee braces + 2 lanterns)
    - Ch2_Coaster_GateDoor_Panel (slatted wooden door hinged at top Y=0 for 90-deg backward swing)
  05_Preview_Showcase:
    - Clean exploded showcase copies near origin (0,0,0) framed for easy inspection in Blender GUI.

Usage:
    F:\\blender\\4.5\\blender.exe --background --python Tools\\Blender\\build_ch2_redesign_pack.py
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch2_redesign_pack.blend")
RENDER_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(bpy.data.collections):
        bpy.data.collections.remove(col)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)


def get_col(name, parent=None):
    c = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(c)
    else:
        parent.children.link(c)
    return c


def make_mat(name, rgb, rough=0.84, metal=0.0, emit_rgb=None, emit_str=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.08
    if emit_rgb is not None and emit_str > 0.0:
        if "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (emit_rgb[0], emit_rgb[1], emit_rgb[2], 1.0)
        if "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = emit_str
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def build_palette():
    return {
        "snow_white":     make_mat("Mat_Ch2_Solid_SnowWhite",      (0.93, 0.95, 0.97), rough=0.82),
        "snow_soft":      make_mat("Mat_Ch2_Solid_SnowSoft",       (0.81, 0.85, 0.94), rough=0.84),
        "indigo_cliff":   make_mat("Mat_Ch2_Solid_IndigoCliff",    (0.35, 0.30, 0.48), rough=0.88),
        "plum_mid":       make_mat("Mat_Ch2_Solid_PlumMid",        (0.46, 0.41, 0.62), rough=0.86),
        "plum_stone":     make_mat("Mat_Ch2_Solid_PlumStone",      (0.55, 0.50, 0.66), rough=0.85),
        "deep_indigo":    make_mat("Mat_Ch2_Solid_DeepIndigo",     (0.24, 0.20, 0.36), rough=0.90),
        "stone_grey":     make_mat("Mat_Ch2_Solid_StoneGrey",      (0.62, 0.58, 0.61), rough=0.86),
        "cobble_tan":     make_mat("Mat_Ch2_Solid_CanvasKraft",    (0.82, 0.72, 0.58), rough=0.84),
        "cobble_cream":   make_mat("Mat_Ch2_Solid_ClothCream",     (0.90, 0.83, 0.70), rough=0.84),
        "cobble_dark":    make_mat("Mat_Ch2_Solid_SandstoneLight", (0.74, 0.62, 0.46), rough=0.86),
        "timber":         make_mat("Mat_Ch2_Solid_CoasterTimber",  (0.56, 0.39, 0.25), rough=0.84),
        "timber_dark":    make_mat("Mat_Ch2_Solid_CoasterTimberDark", (0.36, 0.24, 0.16), rough=0.86),
        "deck_light":     make_mat("Mat_Ch2_Solid_CoasterDeckLight",  (0.78, 0.58, 0.30), rough=0.82),
        "deck_dark":      make_mat("Mat_Ch2_Solid_CoasterDeckDark",   (0.64, 0.45, 0.22), rough=0.84),
        "cart_iron":      make_mat("Mat_Ch2_Solid_CartIron",       (0.27, 0.28, 0.33), rough=0.55, metal=0.25),
        "lantern_amber":  make_mat("Mat_Ch2_Solid_LanternAmber",   (0.98, 0.77, 0.26), rough=0.35, emit_rgb=(1.0, 0.70, 0.18), emit_str=2.2),
        "ice_mid":        make_mat("Mat_Ch2_Solid_IceFacetMid",    (0.42, 0.80, 0.92), rough=0.45, emit_rgb=(0.24, 0.76, 0.95), emit_str=0.85),
        "ice_light":      make_mat("Mat_Ch2_Solid_IceFacetLight",  (0.70, 0.92, 0.98), rough=0.40),
        "coral_cyan":     make_mat("Mat_Ch2_CoralCyan",            (0.20, 0.92, 0.98), rough=0.30, emit_rgb=(0.18, 0.90, 0.98), emit_str=1.6),
        "violet_glow":    make_mat("Mat_Ch2_VioletGlow",           (0.78, 0.42, 0.98), rough=0.32, emit_rgb=(0.76, 0.36, 0.98), emit_str=1.6),
        "flame_orange":   make_mat("Mat_Ch2_Solid_FlameOrange",    (0.96, 0.42, 0.14), rough=0.35, emit_rgb=(0.98, 0.40, 0.12), emit_str=2.0),
        "flame_yellow":   make_mat("Mat_Ch2_Solid_FlameYellow",    (1.00, 0.88, 0.34), rough=0.30, emit_rgb=(1.00, 0.86, 0.28), emit_str=2.4),
    }


def add_box(bm, center, size, mat_idx=0, taper_top=1.0, rot_euler=None, jitter=0.0, seed=0):
    sx, sy, sz = size
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    raw = [
        (-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
        (-hx * taper_top, -hy * taper_top, hz), (hx * taper_top, -hy * taper_top, hz),
        (hx * taper_top, hy * taper_top, hz), (-hx * taper_top, hy * taper_top, hz),
    ]
    rng = random.Random(seed)
    verts = []
    cx, cy, cz = center
    rot_m = Euler(rot_euler, 'XYZ').to_matrix() if rot_euler else Matrix.Identity(3)
    for vx, vy, vz in raw:
        if jitter > 0.0:
            vx += rng.uniform(-jitter, jitter)
            vy += rng.uniform(-jitter, jitter)
            vz += rng.uniform(-jitter * 0.6, jitter * 0.6)
        p = rot_m @ Vector((vx, vy, vz)) + Vector((cx, cy, cz))
        verts.append(bm.verts.new(p))
    for face_idx in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        f = bm.faces.new([verts[i] for i in face_idx])
        f.material_index = mat_idx
        f.smooth = False
    return verts


def add_tapered_prism(bm, center, r_top, r_bot, height, segs=6, mat_idx=0, rot_euler=None, jitter=0.0, seed=0):
    hz = height * 0.5
    rng = random.Random(seed)
    rot_m = Euler(rot_euler, 'XYZ').to_matrix() if rot_euler else Matrix.Identity(3)
    cx, cy, cz = center
    bot_v, top_v = [], []
    for i in range(segs):
        a = (i / segs) * math.tau
        rb = r_bot * (1.0 + rng.uniform(-jitter, jitter)) if jitter > 0.0 else r_bot
        rt = r_top * (1.0 + rng.uniform(-jitter, jitter)) if jitter > 0.0 else r_top
        pb = rot_m @ Vector((math.cos(a) * rb, math.sin(a) * rb, -hz)) + Vector((cx, cy, cz))
        pt = rot_m @ Vector((math.cos(a) * rt, math.sin(a) * rt, +hz)) + Vector((cx, cy, cz))
        bot_v.append(bm.verts.new(pb))
        top_v.append(bm.verts.new(pt))
    # Cap as triangles from center vertex so ZERO N-gons ever exist!
    c_bot = bm.verts.new(rot_m @ Vector((0, 0, -hz)) + Vector((cx, cy, cz)))
    c_top = bm.verts.new(rot_m @ Vector((0, 0, +hz)) + Vector((cx, cy, cz)))
    for i in range(segs):
        j = (i + 1) % segs
        f_side = bm.faces.new((bot_v[i], bot_v[j], top_v[j], top_v[i]))
        f_side.material_index = mat_idx
        f_side.smooth = False
        f_b = bm.faces.new((c_bot, bot_v[j], bot_v[i]))
        f_b.material_index = mat_idx
        f_b.smooth = False
        f_t = bm.faces.new((c_top, top_v[i], top_v[j]))
        f_t.material_index = mat_idx
        f_t.smooth = False


def add_stone_arch_ring(bm, x_center, y_center, floor_z, inner_r=5.2, outer_r=7.0, thickness_x=2.6, tilt=0.0,
                        n_blocks=9, mat_arch=0, mat_accent=1, jitter=0.14, seed=10):
    """Build one faceted stone arch voussoir ring (half-arch + flared rock piers on left/right sides).
    Spans Y in [y_center - outer_r .. y_center + outer_r], arch crown at floor_z + 1.4 + outer_r."""
    rng = random.Random(seed)
    pier_h = 2.6
    # Flared faceted rock piers on North (+Y) & South (-Y) legs
    for sy in (-1.0, 1.0):
        leg_y = y_center + sy * ((inner_r + outer_r) * 0.5)
        add_box(bm, (x_center, leg_y, floor_z + pier_h * 0.5),
                (thickness_x * 1.18, outer_r - inner_r + 0.55, pier_h + 0.4),
                mat_idx=mat_arch, taper_top=0.86, rot_euler=(0, tilt, 0), jitter=0.10, seed=seed + (1 if sy > 0 else 2))
        # Outer rocky buttress boulders hugging pier base (matching media_1797649843758_e1593ca1.png!)
        add_box(bm, (x_center + rng.uniform(-0.35, 0.35), y_center + sy * (outer_r + 0.42), floor_z + 0.95),
                (thickness_x * 0.95, 1.45, 2.05),
                mat_idx=mat_accent, taper_top=0.62, rot_euler=(0, tilt, rng.uniform(-0.15, 0.15)), jitter=0.12, seed=seed + (3 if sy > 0 else 4))

    # Voussoir faceted stone blocks around semicircle [0 .. pi]
    spring_z = floor_z + pier_h
    for k in range(n_blocks):
        a0 = (k / n_blocks) * math.pi
        a1 = ((k + 1) / n_blocks) * math.pi
        r_in = inner_r + rng.uniform(-jitter * 0.35, jitter * 0.35)
        r_out = outer_r + rng.uniform(-jitter * 0.5, jitter * 0.9)
        hx = thickness_x * (0.5 + rng.uniform(-0.04, 0.04))

        pts_2d = [
            (math.cos(a0) * r_in,  math.sin(a0) * r_in),
            (math.cos(a0) * r_out, math.sin(a0) * r_out),
            (math.cos(a1) * r_out, math.sin(a1) * r_out),
            (math.cos(a1) * r_in,  math.sin(a1) * r_in),
        ]
        # Construct front (-x) and back (+x) quad faces of this voussoir wedge
        rot_m = Euler((0.0, tilt, 0.0), 'XYZ').to_matrix()
        v_back, v_front = [], []
        for py, pz in pts_2d:
            # Blender Y is sideways across corridor; a=0 is +Y (right), a=pi is -Y (left)
            p_b = rot_m @ Vector((-hx, py, pz)) + Vector((x_center, y_center, spring_z))
            p_f = rot_m @ Vector((+hx, py, pz)) + Vector((x_center, y_center, spring_z))
            v_back.append(bm.verts.new(p_b))
            v_front.append(bm.verts.new(p_f))
        m_v = mat_arch if k % 2 == 0 else mat_accent
        faces = [
            (v_back[0], v_back[1], v_back[2], v_back[3]),
            (v_front[3], v_front[2], v_front[1], v_front[0]),
            (v_back[0], v_front[0], v_front[1], v_back[1]),
            (v_back[1], v_front[1], v_front[2], v_back[2]),
            (v_back[2], v_front[2], v_front[3], v_back[3]),
            (v_back[3], v_front[3], v_front[0], v_back[0]),
        ]
        for fverts in faces:
            f = bm.faces.new(fverts)
            f.material_index = m_v
            f.smooth = False


def finalize_mesh(bm, name, mat_list, col, center_pivot=None, loc=None):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = False
    if center_pivot is not None:
        px, py, pz = center_pivot
        for v in mesh.vertices:
            v.co.x -= px
            v.co.y -= py
            v.co.z -= pz
        obj = bpy.data.objects.new(name, mesh)
        obj.location = (px, py, pz)
    else:
        obj = bpy.data.objects.new(name, mesh)
        if loc is not None:
            obj.location = loc
    for m in mat_list:
        obj.data.materials.append(m)
    col.objects.link(obj)
    return obj


# =============================================================================
# 1. CH2_GOAES_PARTS REDESIGN (Open-Side Stone Arch Cavern + Cobble Path)
# =============================================================================

def build_goa_es_redesign(mats, col_goa):
    """Exact X=420..524, Z(Blender Y)=296, floor Z=4.0->3.0m with cobblestone base & arched stone tunnel ribs."""
    mat_list = [mats["plum_stone"], mats["plum_mid"], mats["indigo_cliff"], mats["cobble_tan"], mats["cobble_cream"]]
    span_len = 108.0
    cx_mid = 472.0
    cy_mid = 296.0
    cz_mid = 3.5
    tilt = math.atan2(1.0, 104.0)  # Blender +X goes 420->524 while Z rises 3.0->4.0! Notice +tilt lifts +X!

    # A. Ch2_GoaEs_VaultShell: Cobblestone cavern roadbed + stone side-arch parapet + continuous faceted stone spine overhead
    bm = bmesh.new()
    # Solid rock foundation under walkable floor down to Z=-18m so zero gaps along chasm
    add_box(bm, (cx_mid, cy_mid, cz_mid - 11.2), (span_len, 12.6, 22.0), mat_idx=2, rot_euler=(0, -tilt, 0))
    # Walkable flat mortar base slightly below pavers (top at cz_mid - 0.03)
    add_box(bm, (cx_mid, cy_mid, cz_mid - 0.20), (span_len, 12.2, 0.34), mat_idx=2, rot_euler=(0, -tilt, 0))

    # Individual raised bevel cobblestone tiles along the 108m corridor (X=419..525)
    n_rows = 46
    n_cols = 5
    tile_x = span_len / n_rows
    tile_y = 9.2 / n_cols
    rng = random.Random(2026)
    for ix in range(n_rows):
        tx = 418.0 + (ix + 0.5) * tile_x
        base_z = 3.0 + ((tx - 420.0) / 104.0) * 1.0
        stagger = (tile_y * 0.35) if (ix % 2 == 1) else 0.0
        for iy in range(n_cols):
            ty = cy_mid - 4.6 + (iy + 0.5) * tile_y + (stagger * 0.25 if iy < n_cols - 1 else -stagger * 0.25)
            tz_off = rng.uniform(0.004, 0.028)
            add_box(bm, (tx, ty, base_z + tz_off), (tile_x * 0.90, tile_y * 0.88, 0.10),
                    mat_idx=(4 if (ix + iy) % 3 == 0 else 3), taper_top=0.92, rot_euler=(0, -tilt, 0))

    # Full-length ENCLOSED stone arch cavern along 108m (no open side windows, zero outside daylight entry!)
    # Vault arcs 0..180 deg + solid faceted rock walls flush down to floor plinths + continuous overlap into ArchRibs.
    bay_centers = [516.0, 504.0, 492.0, 480.0, 468.0, 456.0, 444.0, 432.0]
    bay_len_x = 12.1
    inner_r = 5.05
    outer_r = 6.75
    for b_idx, bx in enumerate(bay_centers):
        bz = 3.0 + ((bx - 420.0) / 104.0) * 1.0
        spring_z = bz + 2.6
        rot_m = Euler((0.0, -tilt, 0.0), 'XYZ').to_matrix()

        # Full 180-deg barrel arch enclosing top & shoulders cleanly down to spring line
        n_arc = 10
        a_start = 0.0
        a_end = math.pi
        for k in range(n_arc):
            a0 = a_start + (k / n_arc) * (a_end - a_start)
            a1 = a_start + ((k + 1) / n_arc) * (a_end - a_start)
            r_in = inner_r + rng.uniform(-0.08, 0.08)
            r_out = outer_r + rng.uniform(-0.10, 0.18)
            hx = bay_len_x * 0.505
            pts_2d = [
                (math.cos(a0) * r_in,  math.sin(a0) * r_in),
                (math.cos(a0) * r_out, math.sin(a0) * r_out),
                (math.cos(a1) * r_out, math.sin(a1) * r_out),
                (math.cos(a1) * r_in,  math.sin(a1) * r_in),
            ]
            vb, vf = [], []
            for py, pz in pts_2d:
                vb.append(bm.verts.new(rot_m @ Vector((-hx, py, pz)) + Vector((bx, cy_mid, spring_z))))
                vf.append(bm.verts.new(rot_m @ Vector((+hx, py, pz)) + Vector((bx, cy_mid, spring_z))))
            m_v = 0 if (b_idx + k) % 2 == 0 else 1
            for fv in (
                (vb[0], vb[1], vb[2], vb[3]),
                (vf[3], vf[2], vf[1], vf[0]),
                (vb[0], vf[0], vf[1], vb[1]),
                (vb[1], vf[1], vf[2], vb[2]),
                (vb[2], vf[2], vf[3], vb[3]),
                (vb[3], vf[3], vf[0], vb[0]),
            ):
                f = bm.faces.new(fv)
                f.material_index = m_v
                f.smooth = False

        # Solid lower side rock walls sealing from spring_z (bz+2.6) cleanly down into floor bedrock (bz-0.6) -> zero light gaps!
        for sy in (-1.0, 1.0):
            add_box(bm, (bx, cy_mid + sy * 5.85, bz + 1.15), (bay_len_x, 1.95, 3.65), mat_idx=2,
                    taper_top=0.92, rot_euler=(0, -tilt, 0), jitter=0.10, seed=700 + b_idx * 2 + (1 if sy > 0 else 0))
            add_box(bm, (bx, cy_mid + sy * 7.05, bz + 0.90), (bay_len_x * 0.96, 1.25, 2.25), mat_idx=1,
                    taper_top=0.68, rot_euler=(0, -tilt, 0), jitter=0.14, seed=740 + b_idx)

    finalize_mesh(bm, "Ch2_GoaEs_VaultShell", mat_list, col_goa, center_pivot=(cx_mid, cy_mid, cz_mid))

    # B. 9 Standalone Thick Stone Arch Ribs with Flared Piers (Ch2_GoaEs_ArchRib_01..09)
    for idx, bx in enumerate((522.0, 510.0, 498.0, 486.0, 474.0, 462.0, 450.0, 438.0, 426.0)):
        bm_r = bmesh.new()
        zf = 3.0 + ((bx - 420.0) / 104.0) * 1.0
        add_stone_arch_ring(bm_r, bx, cy_mid, zf, inner_r=4.95, outer_r=6.85, thickness_x=3.1,
                            tilt=-tilt, n_blocks=9, mat_arch=0, mat_accent=1, jitter=0.16, seed=100 + idx * 17)
        finalize_mesh(bm_r, f"Ch2_GoaEs_ArchRib_{idx + 1:02d}", mat_list, col_goa, center_pivot=(bx, cy_mid, zf))


def build_goa_es_props(mats, col_props):
    """Build the cave props from media_1797649843758_e1593ca1.png centered at origin for flexible Unity placement."""
    # 1. Ch2_GoaEs_EntryArch (standalone faceted stone cavern mouth arch)
    bm = bmesh.new()
    add_stone_arch_ring(bm, 0.0, 0.0, 0.0, inner_r=4.2, outer_r=6.4, thickness_x=5.6,
                        tilt=0.0, n_blocks=11, mat_arch=0, mat_accent=1, jitter=0.22, seed=311)
    # Extra inner rings for deep cavern look
    add_stone_arch_ring(bm, -2.1, 0.0, 0.0, inner_r=4.0, outer_r=6.1, thickness_x=2.2,
                        tilt=0.0, n_blocks=9, mat_arch=1, mat_accent=2, jitter=0.18, seed=312)
    finalize_mesh(bm, "Ch2_GoaEs_EntryArch", [mats["plum_stone"], mats["plum_mid"], mats["indigo_cliff"]], col_props, loc=(0, 0, 0))

    # 2. Ch2_GoaEs_SpireCluster (purple faceted stalagmite peak cluster)
    bm = bmesh.new()
    add_tapered_prism(bm, (0, 0, 0.14), 1.85, 2.15, 0.28, segs=7, mat_idx=1, jitter=0.08, seed=401)
    add_tapered_prism(bm, (0, 0, 1.85), 0.08, 0.72, 3.60, segs=5, mat_idx=0, jitter=0.12, seed=402)
    for k in range(6):
        a = k * (math.tau / 6.0) + 0.25
        dist = 0.85 if k % 2 == 0 else 1.25
        h = 1.85 if k % 2 == 0 else 1.25
        add_tapered_prism(bm, (math.cos(a) * dist, math.sin(a) * dist, h * 0.5),
                          0.05, 0.42, h, segs=5, mat_idx=(0 if k % 2 == 0 else 1),
                          rot_euler=(math.sin(a) * 0.08, -math.cos(a) * 0.08, a), seed=405 + k)
    finalize_mesh(bm, "Ch2_GoaEs_SpireCluster", [mats["plum_stone"], mats["indigo_cliff"]], col_props, loc=(0, 0, 0))

    # 3. Ch2_GoaEs_BoulderCluster (low-poly faceted stone boulders + pebbles)
    bm = bmesh.new()
    for b_idx, (bx, by, bz, br, bh) in enumerate([
        (0.0, 0.0, 0.95, 1.05, 1.90),
        (-1.15, -0.35, 0.62, 0.68, 1.25),
        (1.05, 0.28, 0.55, 0.62, 1.12),
        (0.35, -1.05, 0.28, 0.34, 0.58),
        (-0.55, -1.12, 0.22, 0.26, 0.44),
    ]):
        add_tapered_prism(bm, (bx, by, bz), br * 0.58, br * 0.92, bh, segs=6, mat_idx=(0 if b_idx % 2 == 0 else 1),
                          rot_euler=(0.18 * (b_idx % 3 - 1), -0.14 * (b_idx % 2), b_idx * 0.7), jitter=0.14, seed=430 + b_idx)
    finalize_mesh(bm, "Ch2_GoaEs_BoulderCluster", [mats["plum_stone"], mats["plum_mid"]], col_props, loc=(0, 0, 0))

    # 4 & 5. Glowing Cyan & Purple Crystal Clusters (matching media_1797649843758_e1593ca1.png)
    for cname, m_main, m_sec, c_seed in (
        ("Ch2_GoaEs_CrystalCyan",   mats["coral_cyan"],  mats["ice_mid"],   460),
        ("Ch2_GoaEs_CrystalPurple", mats["violet_glow"], mats["plum_mid"],  480),
    ):
        bm = bmesh.new()
        add_tapered_prism(bm, (0, 0, 1.25), 0.14, 0.48, 2.50, segs=6, mat_idx=0, seed=c_seed)
        add_tapered_prism(bm, (0, 0, 2.65), 0.01, 0.14, 0.36, segs=6, mat_idx=0, seed=c_seed + 1)
        for k in range(5):
            a = k * (math.tau / 5.0) + 0.3
            tilt_r = 0.32 if k % 2 == 0 else 0.48
            dist = 0.46 if k % 2 == 0 else 0.62
            h = 1.55 if k % 2 == 0 else 1.05
            add_tapered_prism(bm, (math.cos(a) * dist, math.sin(a) * dist, h * 0.5),
                              0.02, 0.28, h, segs=5, mat_idx=(0 if k % 2 == 0 else 1),
                              rot_euler=(-math.sin(a) * tilt_r, math.cos(a) * tilt_r, a), seed=c_seed + 5 + k)
        finalize_mesh(bm, cname, [m_main, m_sec], col_props, loc=(0, 0, 0))

    # 6. Ch2_GoaEs_IceSpike (faceted icy blue-white stalagmite)
    bm = bmesh.new()
    add_tapered_prism(bm, (0, 0, 1.55), 0.08, 0.92, 3.10, segs=7, mat_idx=0, jitter=0.16, seed=510)
    for k in range(4):
        a = k * (math.tau / 4.0) + 0.4
        add_tapered_prism(bm, (math.cos(a) * 0.62, math.sin(a) * 0.62, 0.92),
                          0.05, 0.52, 1.85, segs=5, mat_idx=(1 if k % 2 == 0 else 0),
                          rot_euler=(0.08, -0.08, a), jitter=0.12, seed=515 + k)
    finalize_mesh(bm, "Ch2_GoaEs_IceSpike", [mats["ice_light"], mats["ice_mid"]], col_props, loc=(0, 0, 0))

    # 7. Ch2_GoaEs_WallTorch (wooden bracket + slanted handle + layered origami flame)
    bm = bmesh.new()
    add_box(bm, (0.0, 0.0, 0.0), (0.18, 0.14, 0.56), mat_idx=1)  # Wall mount plate
    add_box(bm, (0.0, 0.14, -0.04), (0.14, 0.26, 0.14), mat_idx=1)  # Clamp ring
    add_tapered_prism(bm, (0.0, 0.22, 0.24), 0.09, 0.05, 0.92, segs=6, mat_idx=0, rot_euler=(-0.38, 0, 0))  # Slanted torch handle
    add_box(bm, (0.0, 0.38, 0.66), (0.22, 0.22, 0.12), mat_idx=1, rot_euler=(-0.38, 0, 0))  # Iron sconce cup
    add_tapered_prism(bm, (0.0, 0.42, 0.92), 0.02, 0.16, 0.48, segs=5, mat_idx=2, rot_euler=(-0.15, 0, 0))  # Outer flame
    add_tapered_prism(bm, (0.0, 0.42, 0.86), 0.02, 0.10, 0.32, segs=4, mat_idx=3, rot_euler=(-0.10, 0, 0.4))  # Inner hot flame
    finalize_mesh(bm, "Ch2_GoaEs_WallTorch", [mats["timber"], mats["timber_dark"], mats["flame_orange"], mats["flame_yellow"]], col_props, loc=(0, 0, 0))


# =============================================================================
# 2. STATION COBBLESTONE PLATFORM FLOOR & CLIFF OUTCROPS (media_1797649896973_753d50e2.jpg)
# =============================================================================

def build_cobble_platform(bm, width_x, len_y, thickness=0.28, m_base=0, m_cream=1, m_tan=2, m_dark=3, seed=800):
    """Build cobblestone tile deck framed by raised stone curb blocks matching media_1797649896973_753d50e2.jpg.
    Top surface sits at local Z = 0.0..+0.04 so it replaces cube Platform_Floor without shifting triggers/buttons!"""
    # Base core slab slightly below top surface
    add_box(bm, (0, 0, -thickness * 0.5 - 0.02), (width_x, len_y, thickness), mat_idx=m_base)

    # Outer stone border frame
    curb_w = 0.55
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * (width_x * 0.5 - curb_w * 0.5), 0.0, 0.01), (curb_w, len_y, 0.12), mat_idx=m_base, taper_top=0.92)
    for sy in (-1.0, 1.0):
        add_box(bm, (0.0, sy * (len_y * 0.5 - curb_w * 0.5), 0.01), (width_x - curb_w * 2.0, curb_w, 0.12), mat_idx=m_base, taper_top=0.92)

    # Inner staggered stone block pavers (each block ~1.95 x 1.95m, crispy beveled low-poly gaps)
    inner_w = width_x - curb_w * 2.0
    inner_l = len_y - curb_w * 2.0
    nx = max(6, round(inner_w / 1.95))
    ny = max(6, round(inner_l / 1.95))
    dx = inner_w / nx
    dy = inner_l / ny
    rng = random.Random(seed)

    for ix in range(nx):
        for iy in range(ny):
            px = -inner_w * 0.5 + (ix + 0.5) * dx
            py = -inner_l * 0.5 + (iy + 0.5) * dy
            m_idx = (m_cream, m_tan, m_dark)[rng.randrange(0, 3)]
            pz = rng.uniform(-0.010, 0.016)
            yaw = rng.uniform(-0.025, 0.025)
            add_box(bm, (px, py, pz), (dx * 0.91, dy * 0.91, 0.09), mat_idx=m_idx, taper_top=0.94, rot_euler=(0, 0, yaw))


def build_station_floors_and_edges(mats, col_plat):
    plat_mats = [mats["stone_grey"], mats["cobble_cream"], mats["cobble_tan"], mats["cobble_dark"]]

    for name, wx, ly, sd in (
        ("Ch2_CobblePlatform_Floor_24x24", 24.0, 24.0, 810),
        ("Ch2_CobblePlatform_Floor_30x32", 30.0, 32.0, 820),
        ("Ch2_CobblePlatform_Floor_30x22", 30.0, 22.0, 830),
    ):
        bm = bmesh.new()
        build_cobble_platform(bm, wx, ly, thickness=0.28, seed=sd)
        finalize_mesh(bm, name, plat_mats, col_plat, loc=(0, 0, 0))

    # Multi-tiered organic faceted rocky cliff outcrop shelf with stepped snow crust (around station edges)
    bm_c = bmesh.new()
    # Center rock core plunging down -22m
    add_box(bm_c, (0.0, 0.0, -11.0), (10.4, 5.4, 22.0), mat_idx=1, taper_top=0.84, jitter=0.35, seed=850)
    add_box(bm_c, (-3.8, 0.4, -7.5), (5.2, 4.6, 15.0), mat_idx=2, taper_top=0.78, rot_euler=(0.06, -0.04, 0.25), jitter=0.32, seed=851)
    add_box(bm_c, ( 4.0, -0.3, -8.2), (4.8, 4.2, 16.4), mat_idx=1, taper_top=0.76, rot_euler=(-0.05, 0.05, -0.22), jitter=0.30, seed=852)
    # Multi-faceted upper stone boulders & snow-topped crest
    add_tapered_prism(bm_c, (-3.2, 0.2, -1.2), 2.3, 3.0, 3.2, segs=7, mat_idx=2, jitter=0.16, seed=853)
    add_tapered_prism(bm_c, ( 3.0, -0.1, -1.4), 2.1, 2.8, 3.4, segs=6, mat_idx=1, jitter=0.16, seed=854)
    # Snow top crust pads for perimeter Pine/Birch trees & fences
    add_box(bm_c, (0.0, 0.0, 0.22), (8.6, 4.8, 0.55), mat_idx=0, taper_top=0.86, jitter=0.16, seed=855)
    add_tapered_prism(bm_c, (-3.2, 0.2, 0.36), 1.9, 2.45, 0.46, segs=7, mat_idx=0, jitter=0.14, seed=856)
    add_tapered_prism(bm_c, ( 3.0, -0.1, 0.26), 1.8, 2.25, 0.42, segs=6, mat_idx=0, jitter=0.14, seed=857)
    finalize_mesh(bm_c, "Ch2_Station_CliffOutcrop_12m", [mats["snow_white"], mats["indigo_cliff"], mats["plum_mid"]], col_plat, loc=(0, 0, 0))


# =============================================================================
# 3. COASTER GATE2 3-BAY FRAME & HINGED WOODEN DOOR (media_1797652726405_fd884fcf.jpg)
# =============================================================================

def build_gate2_frame_and_door(mats, col_gate):
    """Build exact 3-bay timber portal frame + top-hinged slatted door panel matching media_1797652726405_fd884fcf.jpg."""
    # A. Ch2_Coaster_GateRow_Frame (origin at middle lane track surface Y_unity=0, facing +Y_unity=up, +Z_unity=track forward)
    # In Blender: X = lane lateral (-2.5, 0, +2.5), Y = track forward, Z = up!
    bm_f = bmesh.new()
    frame_mats = [mats["timber"], mats["timber_dark"], mats["cart_iron"], mats["lantern_amber"], mats["snow_white"]]

    post_xs = (-3.85, -1.26, 1.26, 3.85)
    post_h = 3.85
    for px in post_xs:
        # Stout vertical wooden post
        add_box(bm_f, (px, 0.0, post_h * 0.5 - 0.12), (0.34, 0.34, post_h), mat_idx=0)
        # Flared iron shoe base plate on deck
        add_box(bm_f, (px, 0.0, 0.08), (0.50, 0.50, 0.24), mat_idx=2, taper_top=0.82)
        # Iron reinforcement collar at top lintel joint (slightly thicker Y=0.47 so zero Z-fighting with beam Y=0.42)
        add_box(bm_f, (px, 0.0, 3.60), (0.42, 0.47, 0.52), mat_idx=2)

    # Top horizontal timber lintel beam spanning full 3-lane width (8.4m wide)
    add_box(bm_f, (0.0, 0.0, 3.60), (8.45, 0.42, 0.48), mat_idx=0)
    # Secondary inner cap beam
    add_box(bm_f, (0.0, 0.0, 3.28), (7.80, 0.30, 0.18), mat_idx=1)
    # Subtle snow patches atop the horizontal lintel corners
    add_box(bm_f, (-3.45, 0.0, 3.87), (1.35, 0.44, 0.09), mat_idx=4, taper_top=0.85)
    add_box(bm_f, ( 3.45, 0.0, 3.87), (1.35, 0.44, 0.09), mat_idx=4, taper_top=0.85)

    # Diagonal knee braces under lintel corners of every bay
    for px, side in ((-3.85, 1), (-1.26, -1), (-1.26, 1), (1.26, -1), (1.26, 1), (3.85, -1)):
        add_box(bm_f, (px + side * 0.36, 0.0, 2.98), (0.16, 0.20, 0.88), mat_idx=1,
                rot_euler=(0.0, side * 0.72, 0.0))

    # Two warm hanging lanterns mounted on the middle divider posts (facing oncoming -Y cart!)
    for lx in (-1.26, 1.26):
        add_box(bm_f, (lx, -0.30, 2.74), (0.10, 0.34, 0.10), mat_idx=2)  # Iron hook arm
        add_box(bm_f, (lx, -0.44, 2.60), (0.06, 0.06, 0.16), mat_idx=2)  # Chain link
        add_box(bm_f, (lx, -0.44, 2.50), (0.28, 0.28, 0.08), mat_idx=2, taper_top=0.55)  # Lantern hood
        add_box(bm_f, (lx, -0.44, 2.32), (0.20, 0.20, 0.28), mat_idx=3)  # Amber glass glow
        add_box(bm_f, (lx, -0.44, 2.16), (0.24, 0.24, 0.06), mat_idx=2)  # Lantern bottom cup

    finalize_mesh(bm_f, "Ch2_Coaster_GateRow_Frame", frame_mats, col_gate, loc=(0, 0, 0))

    # B. Ch2_Coaster_GateDoor_Panel (origin STRICTLY at top hinge Z=0 in Blender -> Y=0 in Unity!)
    # Hangs downward in -Z (Blender) / -Y (Unity) down to -2.75m so rotating -90 deg X swings door UP & BACKWARD along +Y/+Z_unity!
    bm_d = bmesh.new()
    door_mats = [mats["deck_light"], mats["deck_dark"], mats["timber"], mats["cart_iron"]]

    door_w = 2.16
    door_h = 2.68
    # Two vertical outer timber stiles
    for sx in (-1.0, 1.0):
        add_box(bm_d, (sx * (door_w * 0.5 - 0.10), 0.0, -door_h * 0.5 - 0.08), (0.18, 0.16, door_h), mat_idx=2)
    # 7 horizontal wooden slatted planks with subtle alternating wood tones
    n_slats = 7
    slat_step = (door_h - 0.16) / n_slats
    for s_idx in range(n_slats):
        sz = -0.22 - s_idx * slat_step
        add_box(bm_d, (0.0, 0.0, sz), (door_w - 0.14, 0.11, slat_step * 0.84), mat_idx=(0 if s_idx % 2 == 0 else 1))
    # Iron corner straps & top hinge barrels cleanly at Z=0
    for sx in (-0.78, 0.78):
        add_box(bm_d, (sx, 0.0, -0.04), (0.18, 0.22, 0.22), mat_idx=3)
        add_box(bm_d, (sx, 0.0, -door_h + 0.12), (0.18, 0.18, 0.18), mat_idx=3)

    finalize_mesh(bm_d, "Ch2_Coaster_GateDoor_Panel", door_mats, col_gate, loc=(0, 0, 0))


# =============================================================================
# 4. SHOWCASE PREVIEW & BLENDER VIEWPORT SETUP
# =============================================================================

def build_showcase_copies(cols_src, col_preview):
    """Place clean non-overlapping preview copies near (0,0,0) ONLY in 05_Preview_Showcase."""
    offsets = {
        "Ch2_GoaEs_EntryArch":         (  0.0,   0.0,  0.0),
        "Ch2_GoaEs_SpireCluster":      ( -9.5, -10.5,  0.0),
        "Ch2_GoaEs_BoulderCluster":    ( -5.0, -10.5,  0.0),
        "Ch2_GoaEs_CrystalCyan":       (  0.0, -10.5,  0.0),
        "Ch2_GoaEs_CrystalPurple":     (  4.0, -10.5,  0.0),
        "Ch2_GoaEs_IceSpike":          (  8.5, -10.5,  0.0),
        "Ch2_GoaEs_WallTorch":         ( 12.5, -10.5,  1.2),
        "Ch2_CobblePlatform_Floor_24x24": ( 0.0,  26.0,  0.0),
        "Ch2_Station_CliffOutcrop_12m":   ( 0.0,  42.0,  0.0),
        "Ch2_Coaster_GateRow_Frame":      (24.0,   0.0,  0.0),
    }
    for obj in list(bpy.data.objects):
        if obj.name in offsets:
            cp = obj.copy()
            cp.data = obj.data
            cp.name = f"Preview_{obj.name}"
            cp.location = offsets[obj.name]
            col_preview.objects.link(cp)

    door_src = bpy.data.objects.get("Ch2_Coaster_GateDoor_Panel")
    if door_src is not None:
        for idx, lx in enumerate((-2.56, 0.0, 2.56)):
            dc = door_src.copy()
            dc.data = door_src.data
            dc.name = f"Preview_GateDoor_Lane{idx}"
            dc.location = (24.0 + lx, 0.0, 3.22)
            if idx == 1:
                dc.rotation_euler = (1.22, 0.0, 0.0)  # Swings backward away from oncoming cart!
            col_preview.objects.link(dc)

    rib_src = bpy.data.objects.get("Ch2_GoaEs_ArchRib_01")
    if rib_src is not None:
        for k in range(3):
            rc = rib_src.copy()
            rc.data = rib_src.data
            rc.name = f"Preview_GoaEs_Rib_{k}"
            rc.location = (-28.0 + k * 9.0, 0.0, 0.0)
            col_preview.objects.link(rc)


def configure_viewport_and_lights():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items else 'CYCLES'
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.76, 0.78, 0.88, 1.0)
        bg.inputs["Strength"].default_value = 0.9

    ldata = bpy.data.lights.new("PreviewSun", 'SUN')
    ldata.energy = 2.6
    lobj = bpy.data.objects.new("PreviewSun", ldata)
    lobj.rotation_euler = Euler((0.68, 0.25, -0.78), 'XYZ')
    bpy.context.scene.collection.objects.link(lobj)

    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == 'VIEW_3D':
                for space in area.spaces:
                    if space.type == 'VIEW_3D':
                        space.shading.type = 'MATERIAL'
                        space.clip_end = 5000.0


def render_previews():
    scene = bpy.context.scene
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.clip_end = 5000.0
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def look_at(cam_pos, target):
        cam.location = cam_pos
        d = Vector(target) - Vector(cam_pos)
        cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()

    c_prev = bpy.data.collections.get("05_Preview_Showcase")
    c_props = bpy.data.collections.get("02_GoaEs_Cave_Props")
    c_plat = bpy.data.collections.get("03_Station_Platform_Floor_And_Edges")
    c_gate = bpy.data.collections.get("04_Coaster_Gate2_Frame_And_Door")
    c_goa = bpy.data.collections.get("01_Ch2_GoaEs_Parts")

    # Shot 1: Goa Es full-length enclosed rock tunnel exterior & interior view
    for c in (c_props, c_plat, c_gate, c_prev):
        if c: c.hide_render = True
    look_at((452.0, 268.0, 16.5), (474.0, 296.0, 6.0))
    scene.render.filepath = os.path.join(RENDER_DIR, "ch2_goaes_redesign_preview.png")
    bpy.ops.render.render(write_still=True)

    # Now isolate 05_Preview_Showcase so origin source meshes (02..04) don't pile at (0,0,0)
    if c_goa: c_goa.hide_render = True
    if c_prev: c_prev.hide_render = False

    # Shot 2: Gate 2 3-Bay Frame + 3 Slatted Wooden Doors (with middle door pushed 65 deg!) + EntryArch & Crystals
    look_at((17.0, -14.0, 6.0), (24.0, 0.0, 1.8))
    scene.render.filepath = os.path.join(RENDER_DIR, "ch2_gate2_props_redesign_preview.png")
    bpy.ops.render.render(write_still=True)

    # Shot 3: Station Cobble Platform Floor + Multi-tiered Rocky Cliff Outcrop
    look_at((16.0, -4.0, 16.0), (0.0, 28.0, 1.0))
    scene.render.filepath = os.path.join(RENDER_DIR, "ch2_cobble_station_preview.png")
    bpy.ops.render.render(write_still=True)

    # Shot 4: Goa Es EntryArch (from +X diagonal) + Spires + Boulders + Cyan/Purple Crystals + IceSpike + WallTorch
    look_at((21.0, -25.0, 9.0), (1.0, -6.5, 2.0))
    scene.render.filepath = os.path.join(RENDER_DIR, "ch2_goaes_cave_props_preview.png")
    bpy.ops.render.render(write_still=True)

    # Restore render visibility for all collections before saving .blend
    for c in (c_goa, c_props, c_plat, c_gate, c_prev):
        if c: c.hide_render = False

    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.cameras.remove(cam_data)


def run_audit():
    loose = 0
    smooth = 0
    ngons = 0
    missing_mats = 0
    meshes = 0
    for obj in bpy.data.objects:
        if obj.type != 'MESH' or obj.name.startswith("Preview_"):
            continue
        meshes += 1
        me = obj.data
        bm = bmesh.new()
        bm.from_mesh(me)
        for v in bm.verts:
            if len(v.link_edges) == 0:
                loose += 1
        for f in bm.faces:
            if f.smooth:
                smooth += 1
            if len(f.verts) > 4:
                ngons += 1
        bm.free()
        if len(obj.material_slots) == 0 or any(s.material is None for s in obj.material_slots):
            missing_mats += 1
    print(f"[CH2 REDESIGN AUDIT] meshes={meshes} | looseVerts={loose} | smoothFaces={smooth} | ngons={ngons} | missingMats={missing_mats}")


def main():
    clear_scene()
    mats = build_palette()
    c_goa = get_col("01_Ch2_GoaEs_Parts")
    c_props = get_col("02_GoaEs_Cave_Props")
    c_plat = get_col("03_Station_Platform_Floor_And_Edges")
    c_gate = get_col("04_Coaster_Gate2_Frame_And_Door")
    c_prev = get_col("05_Preview_Showcase")

    build_goa_es_redesign(mats, c_goa)
    build_goa_es_props(mats, c_props)
    build_station_floors_and_edges(mats, c_plat)
    build_gate2_frame_and_door(mats, c_gate)
    build_showcase_copies((c_goa, c_props, c_plat, c_gate), c_prev)

    configure_viewport_and_lights()
    run_audit()
    render_previews()

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[CH2 REDESIGN SAVED] {BLEND_PATH}")


if __name__ == "__main__":
    main()
