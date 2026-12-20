"""Build 3 handcrafted Tearaway Desert-Ruins Real Monuments for Chapter 3 NetBuild Puzzles:
1. Ch3_Puzzle_CanyonRampStairs  (Phase 1: 13.6m ramp-stairs bridging Z=91..103, Y=6.00 -> 10.20m)
2. Ch3_Puzzle_CanyonBridge      (Phase 2: 31.6m 3-arch stone aqueduct bridge spanning Z=512..542, Y=22.00m)
3. Ch3_Puzzle_CitadelCastle     (Phase 3: 18.4x18.4m walk-through royal desert sun citadel, 7.2m clear corridor)

Coordinate convention (exported with axis_forward="Z", axis_up="Y", bake_space_transform=True):
- Blender X -> Unity X (East)
- Blender Y -> Unity Z (North)
- Blender Z -> Unity Y (Up)

Outputs:
- Tools/Blender/ch3_puzzle_monuments.blend
- Assets/TearawayCanyonKit/Models/Monuments/*.fbx
- 4 preview PNGs in artifacts dir
"""

import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

_BLENDER_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch3_puzzle_monuments.blend")
EXPORT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Monuments")
RENDER_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(bpy.data.collections):
        bpy.data.collections.remove(col)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)
    for cam in list(bpy.data.cameras):
        bpy.data.cameras.remove(cam)
    for light in list(bpy.data.lights):
        bpy.data.lights.remove(light)


def get_or_create_collection(name, parent=None):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        target = bpy.context.scene.collection if parent is None else parent
        target.children.link(col)
    return col


def create_empty(name, col, location=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    obj.location = location
    col.objects.link(obj)
    return obj


def make_mat(name, rgba, roughness=0.82, metallic=0.0, emission=None, emission_strength=0.0, alpha=1.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emission is not None and emission_strength > 0:
        bsdf.inputs["Emission Color"].default_value = (*emission[:3], 1.0)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    if alpha < 0.999:
        bsdf.inputs["Alpha"].default_value = alpha
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def build_materials():
    # Matches Mat_Ch3_* names 1:1 with Chapter3CanyonAtmosphereBuilder.cs
    return {
        "sandstone_light": make_mat("Mat_Ch3_SandstoneLight", (0.87, 0.61, 0.34, 1.0), 0.84),
        "sandstone_mid": make_mat("Mat_Ch3_SandstoneMid", (0.79, 0.43, 0.27, 1.0), 0.86),
        "terracotta": make_mat("Mat_Ch3_Terracotta", (0.68, 0.31, 0.20, 1.0), 0.86),
        "terracotta_dark": make_mat("Mat_Ch3_TerracottaDark", (0.35, 0.23, 0.28, 1.0), 0.88),
        "sand_flap": make_mat("Mat_Ch3_SandFlap", (0.93, 0.72, 0.44, 1.0), 0.82),
        "cedar_wood": make_mat("Mat_Ch3_CedarWood", (0.48, 0.26, 0.16, 1.0), 0.82),
        "crimson_cloth": make_mat("Mat_Ch3_CrimsonCloth", (0.86, 0.22, 0.19, 1.0), 0.68),
        "chevron_gold": make_mat("Mat_Ch3_ChevronGold", (0.98, 0.75, 0.22, 1.0), 0.45, metallic=0.25),
        "cloth_cream": make_mat("Mat_Ch3_ClothCream", (0.94, 0.89, 0.78, 1.0), 0.78),
        "oasis_cyan": make_mat("Mat_Ch3_OasisCyan", (0.14, 0.71, 0.69, 1.0), 0.22, alpha=0.92),
        "amber_glow": make_mat("Mat_Ch3_AmberGlow", (1.00, 0.68, 0.18, 1.0), 0.28, emission=(1.0, 0.62, 0.14), emission_strength=2.6),
    }


def add_box(bm, center, size, mat_idx=0, taper_top=1.0, rot_euler=(0.0, 0.0, 0.0)):
    cx, cy, cz = center
    sx, sy, sz = size
    xf = Matrix.Translation((cx, cy, cz)) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        t = taper_top if v.co.z > 0 else 1.0
        v.co = xf @ Vector((v.co.x * sx * t, v.co.y * sy * t, v.co.z * sz))
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx


def add_prism(bm, center, r_bot, r_top, height, segs=10, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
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


def add_octa(bm, center, rxy, rz, mat_idx=0, rot_z=0.0):
    cx, cy, cz = center
    c, s = math.cos(rot_z), math.sin(rot_z)
    pts = [
        (0, 0, rz), (0, 0, -rz),
        (rxy, 0, 0), (0, rxy, 0), (-rxy, 0, 0), (0, -rxy, 0),
    ]
    vs = [bm.verts.new((cx + px * c - py * s, cy + px * s + py * c, cz + pz)) for px, py, pz in pts]
    for a, b, d in [(0, 2, 3), (0, 3, 4), (0, 4, 5), (0, 5, 2), (1, 3, 2), (1, 4, 3), (1, 5, 4), (1, 2, 5)]:
        f = bm.faces.new((vs[a], vs[b], vs[d]))
        f.material_index = mat_idx


def add_brazier_on_pylon(bm, base_xyz, scale=1.0, m_dark=3, m_gold=6, m_flame=9):
    bx, by, bz = base_xyz
    add_box(bm, (bx, by, bz + 0.18 * scale), (1.05 * scale, 1.05 * scale, 0.36 * scale), mat_idx=m_dark, taper_top=0.86)
    add_box(bm, (bx, by, bz + 0.48 * scale), (1.28 * scale, 1.28 * scale, 0.24 * scale), mat_idx=m_gold, taper_top=1.08)
    add_octa(bm, (bx, by, bz + 0.96 * scale), 0.44 * scale, 0.62 * scale, mat_idx=m_flame, rot_z=math.radians(22))


def add_arch_voussoirs(bm, center_xyz, radius, depth, thickness, segs, mat_stone, mat_gold, axis="X"):
    """Build a crisp segmented Tearaway stone arch.
    axis='X': arch lies in Y-Z plane (side view of a bridge running along Y).
    axis='Y': arch lies in X-Z plane (front/back gate facade along X).
    """
    cx, cy, cz = center_xyz
    for i in range(segs):
        t0 = math.pi * (i / segs)
        t1 = math.pi * ((i + 1) / segs)
        tm = 0.5 * (t0 + t1)
        chord = 2.0 * radius * math.sin(math.pi / (2.0 * segs)) * 1.12
        is_key = (i == segs // 2)
        th = thickness * (1.26 if is_key else 1.0)
        dp = depth + (0.28 if is_key else 0.04)
        mi = mat_gold if is_key else mat_stone
        if axis == "X":
            py = cy + math.cos(tm) * (radius + thickness * 0.48)
            pz = cz + math.sin(tm) * (radius + thickness * 0.48)
            # Slight alternating radial jitter prevents flat Z-fighting between adjacent voussoirs
            add_box(bm, (cx, py, pz), (dp, chord, th), mat_idx=mi, rot_euler=(tm - math.pi * 0.5, 0.0, 0.0))
        else:
            px = cx + math.cos(tm) * (radius + thickness * 0.48)
            pz = cz + math.sin(tm) * (radius + thickness * 0.48)
            add_box(bm, (px, cy, pz), (chord, dp, th), mat_idx=mi, rot_euler=(0.0, -(tm - math.pi * 0.5), 0.0))


def add_banner_panel(bm, center_xyz, width, height, thickness=0.14, rot_z=0.0, m_cloth=0, m_gold=1):
    """Vertical hanging cloth banner with diamond gold emblem & swallowtail notch."""
    cx, cy, cz = center_xyz
    # Main hanging cloth centered vertically
    add_box(bm, (cx, cy, cz), (width, thickness, height * 0.78), mat_idx=m_cloth, rot_euler=(0.0, 0.0, rot_z))
    # Swallowtail twin tips below
    dx = math.cos(rot_z) * (width * 0.27)
    dy = math.sin(rot_z) * (width * 0.27)
    add_box(bm, (cx - dx, cy - dy, cz - height * 0.44), (width * 0.42, thickness * 0.92, height * 0.22), mat_idx=m_cloth, taper_top=0.45, rot_euler=(math.pi, 0.0, rot_z))
    add_box(bm, (cx + dx, cy + dy, cz - height * 0.44), (width * 0.42, thickness * 0.92, height * 0.22), mat_idx=m_cloth, taper_top=0.45, rot_euler=(math.pi, 0.0, rot_z))
    # Gold border emblem proud on both front & back faces
    nx = -math.sin(rot_z) * (thickness * 0.62)
    ny = math.cos(rot_z) * (thickness * 0.62)
    for sgn in (-1.0, 1.0):
        add_box(bm, (cx + nx * sgn, cy + ny * sgn, cz + height * 0.08),
                (width * 0.46, 0.06, width * 0.46), mat_idx=m_gold, rot_euler=(0.0, math.radians(45), rot_z))


def finalize(bm, name, mat_list, col, parent=None):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = False
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for m in mat_list:
        mesh.materials.append(m)
    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    return obj


def standard_mat_list(mats):
    return [
        mats["sandstone_light"],  # 0
        mats["sandstone_mid"],    # 1
        mats["terracotta"],       # 2
        mats["terracotta_dark"],  # 3
        mats["sand_flap"],        # 4
        mats["cedar_wood"],       # 5
        mats["chevron_gold"],     # 6
        mats["oasis_cyan"],       # 7
        mats["crimson_cloth"],    # 8
        mats["amber_glow"],       # 9
        mats["cloth_cream"],      # 10
    ]


# ==============================================================================
# 1. PHASE 1 MONUMENT: GRAND DESERT ASCENT RAMP & STAIRS
#    Unity anchor: (54.0, 6.0, 97.0)
#    Spans Y_bl = -6.8 .. +6.8 (Z_unity = 90.2 .. 103.8), Z_bl = 0.00 -> +4.20m
# ==============================================================================
def build_canyon_ramp_stairs(col, mats, location=(0, 0, 0)):
    name = "Ch3_Puzzle_CanyonRampStairs"
    root = create_empty(name, col, location=location)
    ml = standard_mat_list(mats)
    bm = bmesh.new()

    y_bot, y_top = -6.0, 6.0
    z_bot, z_top = 0.0, 4.20
    run = y_top - y_bot      # 12.0m
    rise = z_top - z_bot     # 4.20m
    slope_len = math.hypot(run, rise)  # 12.714m
    pitch = math.atan2(rise, run)      # +19.29 deg rising along +Y

    deck_w = 7.2
    outer_w = 9.0

    # A. Flat entry & exit cliff aprons (overlap +0.8m on both ledges for ZERO seam!)
    add_box(bm, (0.0, -6.40, -0.58), (deck_w + 1.8, 0.90, 1.16), mat_idx=0)
    add_box(bm, (0.0,  6.40, z_top - 0.58), (deck_w + 1.8, 0.90, 1.16), mat_idx=0)

    # B. Smooth sloped ramp core + timber inlay + non-blocking thin decorative stair treads
    mid_y = 0.5 * (y_bot + y_top)
    mid_z = 0.5 * (z_bot + z_top)
    ramp_thick = 1.18
    # Structural stone slab rotated cleanly along +Y slope (normal points up & slightly -Y)
    add_box(bm, (0.0, mid_y, mid_z - ramp_thick * 0.52), (deck_w + 0.6, slope_len + 0.35, ramp_thick),
            mat_idx=1, rot_euler=(pitch, 0.0, 0.0))
    # Flush cedar timber runner deck along center
    add_box(bm, (0.0, mid_y, mid_z - 0.045), (deck_w * 0.78, slope_len + 0.15, 0.12),
            mat_idx=5, rot_euler=(pitch, 0.0, 0.0))

    # 14 subtle low-relief carved stone treads & golden chevron guide slats along the slope
    n_treads = 14
    for i in range(n_treads):
        t = (i + 0.5) / n_treads
        ty = y_bot + run * t
        tz = z_bot + rise * t
        add_box(bm, (0.0, ty, tz + 0.018), (deck_w * 0.74, 0.58, 0.065),
                mat_idx=4 if i % 2 == 0 else 0, rot_euler=(pitch, 0.0, 0.0))
        if i % 3 == 1:
            add_box(bm, (0.0, ty, tz + 0.056), (1.85, 0.24, 0.032),
                    mat_idx=6, rot_euler=(pitch, 0.0, 0.0))

    # C. Stepped sandstone side balustrades / parapets + rhythmic cap blocks
    for sx in (-1.0, 1.0):
        px = sx * (deck_w * 0.5 + 0.52)
        add_box(bm, (px, mid_y, mid_z + 0.02), (0.96, slope_len + 0.55, 1.62),
                mat_idx=0, rot_euler=(pitch, 0.0, 0.0))
        add_box(bm, (px, mid_y, mid_z + 0.86), (1.14, slope_len + 0.65, 0.28),
                mat_idx=2, rot_euler=(pitch, 0.0, 0.0))
        # Subtle gold edge trim band along outside of parapet
        add_box(bm, (px + sx * 0.51, mid_y, mid_z + 0.22), (0.10, slope_len + 0.30, 0.24),
                mat_idx=6, rot_euler=(pitch, 0.0, 0.0))
        # Rhythmic intermediate carved stone studs along parapet top
        for f_stud in (0.28, 0.50, 0.72):
            sy = y_bot + run * f_stud
            sz = z_bot + rise * f_stud + 1.12
            add_box(bm, (px, sy, sz), (0.86, 0.90, 0.34), mat_idx=3, taper_top=0.82)

    # D. Solid cliff-hugging underside abutments & stepped spandrel support (strictly BELOW sloped deck — ZERO poke-through!)
    # South abutment top sits at Z=-1.10 (below ramp bottom 0.00); North abutment top sits at Z=+2.95 (below ramp top 4.20)
    add_box(bm, (0.0, -5.85, -5.65), (outer_w + 0.4, 2.3, 9.1), mat_idx=3, taper_top=0.92)
    add_box(bm, (0.0,  5.85, -2.15), (outer_w + 0.4, 2.3, 10.2), mat_idx=3, taper_top=0.92)
    # Stepped spandrel stone piers neatly hugging the underside slope (always >=0.85m beneath deck surface!)
    for f_sp in (0.18, 0.38, 0.58, 0.78):
        sy_sp = y_bot + run * f_sp
        top_sp = z_bot + rise * f_sp - 0.92
        bot_sp = -5.2
        h_sp = max(1.2, top_sp - bot_sp)
        for sx in (-1.0, 1.0):
            px = sx * (deck_w * 0.5 + 0.25)
            add_box(bm, (px, sy_sp, bot_sp + h_sp * 0.5), (1.35, 2.55, h_sp), mat_idx=2)
    # Deep decorative arch vault visible from below / side angle
    add_arch_voussoirs(bm, (-deck_w * 0.5 - 0.14, 0.2, -3.65), 3.65, 0.85, 0.88, 9, 0, 6, axis="X")
    add_arch_voussoirs(bm, ( deck_w * 0.5 + 0.14, 0.2, -3.65), 3.65, 0.85, 0.88, 9, 0, 6, axis="X")
    # Dark underside cross-tie beams strictly below sloped deck
    for f_tie in (0.25, 0.50, 0.75):
        ty = y_bot + run * f_tie
        tz = z_bot + rise * f_tie - 1.38
        add_box(bm, (0.0, ty, tz), (deck_w + 0.1, 0.70, 0.62), mat_idx=3)

    # E. 4 Ornamental Entry/Exit Brazier Pylons (South low pair + North proud arch portal!)
    for sx in (-1.0, 1.0):
        bx = sx * (deck_w * 0.5 + 0.62)
        # South lower brazier pylon
        add_box(bm, (bx, -6.30, 0.92), (1.38, 1.38, 1.84), mat_idx=0, taper_top=0.92)
        add_box(bm, (bx, -6.30, 0.18), (1.62, 1.62, 0.56), mat_idx=3)
        add_box(bm, (bx, -6.30, 1.86), (1.52, 1.52, 0.22), mat_idx=6)
        add_brazier_on_pylon(bm, (bx, -6.30, 1.98), scale=0.82)

        # North upper tall gate-arch pylon framing entry to Adventure 1 (6.4m clear overhead!)
        add_box(bm, (bx, 6.22, z_top + 0.35), (1.76, 1.76, 0.78), mat_idx=3)
        add_box(bm, (bx, 6.22, z_top + 3.45), (1.42, 1.42, 5.80), mat_idx=0, taper_top=0.88)
        # Turquoise vertical rune inlay on front (South) face of upper pylons
        add_box(bm, (bx, 5.48, z_top + 3.25), (0.34, 0.16, 3.30), mat_idx=7)
        add_box(bm, (bx, 6.22, z_top + 6.42), (1.66, 1.66, 0.36), mat_idx=6)
        add_brazier_on_pylon(bm, (bx, 6.22, z_top + 6.60), scale=0.88)

    # Overhead decorative sandstone crest beam across North exit (high clearance >= 6.4m!)
    add_box(bm, (0.0, 6.22, z_top + 6.95), (outer_w + 0.9, 1.48, 0.96), mat_idx=2)
    add_box(bm, (0.0, 6.22, z_top + 7.58), (outer_w * 0.68, 1.18, 0.42), mat_idx=0)
    add_box(bm, (0.0, 5.38, z_top + 6.95), (1.48, 0.24, 1.48), mat_idx=6, rot_euler=(0.0, math.radians(45), 0.0))
    add_box(bm, (0.0, 5.20, z_top + 6.95), (0.76, 0.18, 0.76), mat_idx=7, rot_euler=(0.0, math.radians(45), 0.0))

    finalize(bm, f"{name}_Mesh", ml, col, parent=root)

    # Separate hanging banners child mesh (for live wind-sway shader in Unity!)
    bm_b = bmesh.new()
    for sx in (-1.0, 1.0):
        bx = sx * (deck_w * 0.5 + 0.62)
        add_banner_panel(bm_b, (bx, 5.28, z_top + 4.45), 0.96, 2.55, thickness=0.12, m_cloth=0, m_gold=1)
    finalize_banner = finalize(bm_b, f"{name}_Banners", [mats["crimson_cloth"], mats["chevron_gold"]], col, parent=root)

    # Articulated Hinged Drawbridge Doors (Entrance South & Exit North) — bottom hinge @ y = +/-8.6m, z = 0m!
    # Vertical plank door height = 10.2m so when lowered (-90/+90 deg) it spans the 8.4m canyon gap with 1.8m overlap!
    door_mats = [mats["cedar_wood"], mats["terracotta_dark"], mats["chevron_gold"]]
    for door_tag, hy, sy in (("Entrance", -8.6, -1.0), ("Exit", 8.6, 1.0)):
        bm_d = bmesh.new()
        dw = 7.0
        dh = 10.2
        dt = 0.46
        # Main vertical oak planks
        num_planks = 8
        pw = dw / num_planks
        for pi in range(num_planks):
            px = -dw * 0.5 + (pi + 0.5) * pw
            add_box(bm_d, (px, 0.0, dh * 0.5), (pw * 0.94, dt, dh), mat_idx=0)
        # Horizontal iron strap bars & rivets
        for bz in (0.45, dh * 0.5, dh - 0.55):
            add_box(bm_d, (0.0, sy * (dt * 0.5 + 0.04), bz), (dw + 0.16, 0.12, 0.34), mat_idx=1)
        # Diagonal cedar X-brace on exterior face
        brace_len = math.sqrt((dw * 0.72) ** 2 + (dh * 0.66) ** 2)
        brace_ang = math.atan2(dh * 0.66, dw * 0.72)
        for sign_b in (-1.0, 1.0):
            add_box(bm_d, (0.0, sy * (dt * 0.5 + 0.06), dh * 0.5), (brace_len, 0.14, 0.36), mat_idx=0, rot_euler=(0.0, sign_b * brace_ang, 0.0))
        # Bottom hinge barrels & upper iron rings for chains
        for sx in (-1.0, 1.0):
            add_prism(bm_d, (sx * 2.8, 0.0, 0.0), 0.38, 0.38, 0.95, segs=10, mat_idx=1, rot_euler=(0.0, math.radians(90), 0.0))
            add_box(bm_d, (sx * 2.85, sy * (dt * 0.5 + 0.12), dh - 0.55), (0.34, 0.28, 0.42), mat_idx=2)
            # Decorative chain segments running from upper door ring partway toward hinge
            for ci in range(8):
                t_c = ci / 7.0
                cz_c = dh - 0.65 - t_c * 3.8
                add_box(bm_d, (sx * 2.85, sy * (dt * 0.5 + 0.22), cz_c), (0.16, 0.16, 0.32), mat_idx=1)
        door_obj = finalize(bm_d, f"Ch3_Citadel_Door_{door_tag}", door_mats, col, parent=root)
        door_obj.location = (0.0, hy, 0.0)
        # Showcase Entrance door partially lowered (~42 deg) in Blender GUI preview so drawbridge chains/bridge pose is clear; reset 0 before export!
        if door_tag == "Entrance" and os.environ.get("CH3_DO_EXPORT", "0") != "1":
            door_obj.rotation_euler = (math.radians(-42.0), 0.0, 0.0)

    return root


# ==============================================================================
# 2. PHASE 2 MONUMENT: ROYAL OASIS 3-ARCH STONE AQUEDUCT BRIDGE (NO ROPES!)
#    Unity anchor: (-58.0, 22.0, 527.0)
#    Spans Y_bl = -15.8 .. +15.8 (Z_unity = 511.2 .. 542.8), flush top Z_bl = 0.00
# ==============================================================================
def build_canyon_bridge(col, mats, location=(0, 0, 0)):
    name = "Ch3_Puzzle_CanyonBridge"
    root = create_empty(name, col, location=location)
    ml = standard_mat_list(mats)
    bm = bmesh.new()

    half_len = 15.8   # 31.6m total (overlaps 0.8m onto both South & North ledges!)
    deck_w = 7.6      # clear walkable road
    outer_w = 9.8
    pier_depth_z = -84.0  # local -84m -> Unity Y = -62m (deeply embedded in canyon floor dunes!)

    # A. Road deck slab (top flush at Z_bl = 0.00) + decorative gold/flagstone center inlay
    add_box(bm, (0.0, 0.0, -0.78), (outer_w, half_len * 2.0, 1.56), mat_idx=0)
    add_box(bm, (0.0, 0.0, -1.62), (outer_w - 0.5, half_len * 2.0 - 0.4, 0.52), mat_idx=2)
    # Recessed lighter sand_flap central runner + alternating golden medallions (+0.025m proud)
    add_box(bm, (0.0, 0.0, 0.014), (deck_w * 0.58, half_len * 2.0 - 0.6, 0.028), mat_idx=4)
    for py in (-12.0, -6.0, 0.0, 6.0, 12.0):
        add_box(bm, (0.0, py, 0.032), (1.35, 1.35, 0.028), mat_idx=6, rot_euler=(0.0, 0.0, math.radians(45)))
        add_box(bm, (0.0, py, 0.048), (0.68, 0.68, 0.024), mat_idx=7, rot_euler=(0.0, 0.0, math.radians(45)))

    # B. Carved sandstone side parapets / curbs (no hanging ropes!)
    for sx in (-1.0, 1.0):
        px = sx * (deck_w * 0.5 + 0.62)
        add_box(bm, (px, 0.0, 0.48), (0.98, half_len * 2.0 - 0.2, 0.96), mat_idx=0)
        add_box(bm, (px, 0.0, 1.02), (1.16, half_len * 2.0 - 0.1, 0.22), mat_idx=2)
        # Outer decorative cornice & turquoise rune accents along bridge flanks
        add_box(bm, (px + sx * 0.58, 0.0, -0.35), (0.28, half_len * 2.0 - 0.2, 0.42), mat_idx=6)
        # Rhythmic parapet pilasters & glowing oasis-cyan gems
        for py in (-14.8, -9.6, -4.8, 0.0, 4.8, 9.6, 14.8):
            is_end = abs(py) > 14.0
            is_pier = abs(abs(py) - 4.8) < 0.2
            ph = 1.95 if is_end else (2.45 if is_pier else 1.42)
            pw = 1.42 if (is_end or is_pier) else 1.12
            add_box(bm, (px, py, ph * 0.5), (pw, pw, ph), mat_idx=0, taper_top=0.92)
            add_box(bm, (px, py, ph + 0.10), (pw + 0.18, pw + 0.18, 0.22), mat_idx=2)
            if is_end:
                add_brazier_on_pylon(bm, (px, py, ph + 0.21), scale=0.88)
            elif is_pier:
                # Ornate oasis obelisk spire crowning the twin mid piers
                add_box(bm, (px, py, ph + 1.45), (0.96, 0.96, 2.50), mat_idx=0, taper_top=0.72)
                add_box(bm, (px + sx * 0.46, py, ph + 1.35), (0.14, 0.34, 1.45), mat_idx=7)
                add_octa(bm, (px, py, ph + 3.05), 0.58, 0.78, mat_idx=6, rot_z=math.radians(45))
            else:
                add_box(bm, (px, py, ph + 0.34), (0.58, 0.58, 0.32), mat_idx=7, rot_euler=(0.0, 0.0, math.radians(45)))

    # C. 3 Monumental Vaulted Stone Arches across the 30m chasm!
    for bay_y in (-9.6, 0.0, 9.6):
        # Outer voussoir rings on East & West faces
        add_arch_voussoirs(bm, (-outer_w * 0.45, bay_y, -5.8), 4.05, 1.15, 1.12, 11, 0, 6, axis="X")
        add_arch_voussoirs(bm, ( outer_w * 0.45, bay_y, -5.8), 4.05, 1.15, 1.12, 11, 0, 6, axis="X")
        # Inner solid vaulted ceiling segments spanning width cleanly
        for k in range(7):
            tm = math.pi * ((k + 0.5) / 7.0)
            vy = bay_y + math.cos(tm) * 4.25
            vz = -5.8 + math.sin(tm) * 4.25
            add_box(bm, (0.0, vy, vz), (outer_w - 0.85, 2.05, 0.92), mat_idx=1, rot_euler=(tm - math.pi * 0.5, 0.0, 0.0))
        # Spandrel masonry blocks neatly tucked over pier haunches (keeps arches crisp & hollow!)
        for sy in (-1.0, 1.0):
            add_box(bm, (0.0, bay_y + sy * 4.05, -2.28), (outer_w - 0.55, 1.75, 1.45), mat_idx=1)

    # D. 2 Massive Terraced Stone Piers descending deep into the canyon floor (-84m!)
    pier_h = -1.6 - pier_depth_z  # 82.4m tall monumental desert piers!
    pier_mid_z = 0.5 * (-1.6 + pier_depth_z)
    for py in (-4.8, 4.8):
        # Upper carved pier collar
        add_box(bm, (0.0, py, -3.4), (outer_w + 0.85, 3.0, 4.0), mat_idx=0)
        add_box(bm, (0.0, py, -5.7), (outer_w + 1.35, 3.45, 1.15), mat_idx=6)
        # Main monolithic pier shaft plunging down to canyon dunes
        add_box(bm, (0.0, py, pier_mid_z - 2.0), (outer_w + 0.5, 2.65, pier_h - 4.0), mat_idx=1, taper_top=0.92)
        # Horizontal terracotta strata bands for rich Tearaway canyon depth read
        for band_z in (-14.0, -28.0, -44.0, -60.0):
            add_box(bm, (0.0, py, band_z), (outer_w + 1.25, 3.25, 2.20), mat_idx=2)
        # Grounded flared footing at bottom
        add_box(bm, (0.0, py, pier_depth_z + 6.0), (outer_w + 3.2, 5.2, 12.0), mat_idx=3, taper_top=0.80)

    # E. Heavy Cliff-Hugging End Abutments (rooting strictly below deck underside -1.88!)
    for sy in (-1.0, 1.0):
        ay = sy * 14.95
        add_box(bm, (0.0, ay, -32.94), (outer_w + 0.9, 3.2, 62.12), mat_idx=3, taper_top=0.92)
        add_box(bm, (0.0, ay, -3.70), (outer_w + 1.2, 3.5, 3.64), mat_idx=2)

    finalize(bm, f"{name}_Mesh", ml, col, parent=root)

    # Separate hanging banners proud clear outside the gold cornice (wind-sway enabled in Unity!)
    bm_b = bmesh.new()
    for py in (-4.8, 4.8):
        for sx in (-1.0, 1.0):
            add_banner_panel(bm_b, (sx * (outer_w * 0.5 + 0.90), py, -0.85), 1.05, 3.10, thickness=0.14, rot_z=math.radians(90), m_cloth=0, m_gold=1)
    finalize_banner = finalize(bm_b, f"{name}_Banners", [mats["crimson_cloth"], mats["chevron_gold"]], col, parent=root)

    # Articulated Hinged Drawbridge Doors (Entrance South & Exit North) — bottom hinge @ y = +/-8.6m, z = 0m!
    # Vertical plank door height = 10.2m so when lowered (-90/+90 deg) it spans the 8.4m canyon gap with 1.8m overlap!
    door_mats = [mats["cedar_wood"], mats["terracotta_dark"], mats["chevron_gold"]]
    for door_tag, hy, sy in (("Entrance", -8.6, -1.0), ("Exit", 8.6, 1.0)):
        bm_d = bmesh.new()
        dw = 7.0
        dh = 10.2
        dt = 0.46
        # Main vertical oak planks
        num_planks = 8
        pw = dw / num_planks
        for pi in range(num_planks):
            px = -dw * 0.5 + (pi + 0.5) * pw
            add_box(bm_d, (px, 0.0, dh * 0.5), (pw * 0.94, dt, dh), mat_idx=0)
        # Horizontal iron strap bars & rivets
        for bz in (0.45, dh * 0.5, dh - 0.55):
            add_box(bm_d, (0.0, sy * (dt * 0.5 + 0.04), bz), (dw + 0.16, 0.12, 0.34), mat_idx=1)
        # Diagonal cedar X-brace on exterior face
        brace_len = math.sqrt((dw * 0.72) ** 2 + (dh * 0.66) ** 2)
        brace_ang = math.atan2(dh * 0.66, dw * 0.72)
        for sign_b in (-1.0, 1.0):
            add_box(bm_d, (0.0, sy * (dt * 0.5 + 0.06), dh * 0.5), (brace_len, 0.14, 0.36), mat_idx=0, rot_euler=(0.0, sign_b * brace_ang, 0.0))
        # Bottom hinge barrels & upper iron rings for chains
        for sx in (-1.0, 1.0):
            add_prism(bm_d, (sx * 2.8, 0.0, 0.0), 0.38, 0.38, 0.95, segs=10, mat_idx=1, rot_euler=(0.0, math.radians(90), 0.0))
            add_box(bm_d, (sx * 2.85, sy * (dt * 0.5 + 0.12), dh - 0.55), (0.34, 0.28, 0.42), mat_idx=2)
            # Decorative chain segments running from upper door ring partway toward hinge
            for ci in range(8):
                t_c = ci / 7.0
                cz_c = dh - 0.65 - t_c * 3.8
                add_box(bm_d, (sx * 2.85, sy * (dt * 0.5 + 0.22), cz_c), (0.16, 0.16, 0.32), mat_idx=1)
        door_obj = finalize(bm_d, f"Ch3_Citadel_Door_{door_tag}", door_mats, col, parent=root)
        door_obj.location = (0.0, hy, 0.0)
        # Showcase Entrance door partially lowered (~42 deg) in Blender GUI preview so drawbridge chains/bridge pose is clear; reset 0 before export!
        if door_tag == "Entrance" and os.environ.get("CH3_DO_EXPORT", "0") != "1":
            door_obj.rotation_euler = (math.radians(-42.0), 0.0, 0.0)

    return root


# ==============================================================================
# 3. PHASE 3 MONUMENT: DESERT SUN CITADEL (WALK-THROUGH ROYAL CASTLE)
#    Unity anchor: (66.0, 42.0, 996.71)
#    Footprint: 18.4m x 18.4m, open South->North tunnel X=-3.6..+3.6, Z=0..7.8m!
# ==============================================================================
def build_citadel_castle(col, mats, location=(0, 0, 0)):
    name = "Ch3_Puzzle_CitadelCastle"
    root = create_empty(name, col, location=location)
    ml = standard_mat_list(mats)
    bm = bmesh.new()

    tx = 7.2    # Corner tower X/Y offset
    base_d = -1.2  # slight underground root skirt preventing floating seams

    # A. Central walk-through royal paving runner (flush +0.025m over plateau floor)
    add_box(bm, (0.0, 0.0, 0.015), (7.0, 19.6, 0.03), mat_idx=4)
    for py in (-8.2, -4.1, 0.0, 4.1, 8.2):
        add_box(bm, (0.0, py, 0.034), (1.45, 1.45, 0.028), mat_idx=6, rot_euler=(0.0, 0.0, math.radians(45)))
    for sx in (-2.9, 2.9):
        add_box(bm, (sx, 0.0, 0.030), (0.36, 18.8, 0.026), mat_idx=7)

    # B. 4 Towering Corner Octagonal/10-Sided Desert Turrets
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            cx, cy = sx * tx, sy * tx
            # Foundation plinth rooted -1.2m into ground
            add_prism(bm, (cx, cy, 0.65 + base_d * 0.5), 3.05, 2.82, 2.50, segs=10, mat_idx=3)
            # Main tall tower shaft (rising to Z_bl = 10.6m)
            add_prism(bm, (cx, cy, 6.20), 2.52, 2.34, 8.80, segs=10, mat_idx=0)
            # Mid strata & gold trim rings
            add_prism(bm, (cx, cy, 5.20), 2.62, 2.62, 0.72, segs=10, mat_idx=2)
            add_prism(bm, (cx, cy, 8.65), 2.58, 2.58, 0.36, segs=10, mat_idx=6)
            # Recessed turquoise lancet window slits on outer diagonal faces
            for ang_deg in (45, 135, 225, 315):
                ar = math.radians(ang_deg)
                wx = cx + math.cos(ar) * 2.40
                wy = cy + math.sin(ar) * 2.40
                add_box(bm, (wx, wy, 7.15), (0.24, 0.52, 1.85), mat_idx=7, rot_euler=(0.0, 0.0, ar))
                add_box(bm, (wx, wy, 7.15), (0.18, 0.72, 0.16), mat_idx=6, rot_euler=(0.0, 0.0, ar))
            # Corbelled parapet crown & 8 crenellated merlons
            add_prism(bm, (cx, cy, 10.60), 2.36, 2.95, 0.85, segs=10, mat_idx=2)
            add_prism(bm, (cx, cy, 11.20), 2.98, 2.98, 0.38, segs=10, mat_idx=6)
            for mi in range(8):
                ma = math.radians(mi * 45.0)
                mx = cx + math.cos(ma) * 2.65
                my = cy + math.sin(ma) * 2.65
                add_box(bm, (mx, my, 11.82), (0.68, 0.92, 0.95), mat_idx=0, rot_euler=(0.0, 0.0, ma))
            # Soaring fairy-tale teal/oasis-cyan conical spire roof!
            add_prism(bm, (cx, cy, 12.10), 2.58, 1.72, 1.55, segs=10, mat_idx=7)
            add_prism(bm, (cx, cy, 13.05), 1.86, 1.86, 0.24, segs=10, mat_idx=6)
            add_prism(bm, (cx, cy, 14.70), 1.74, 0.12, 3.25, segs=10, mat_idx=7)
            # Golden finial orb & spire tip
            add_octa(bm, (cx, cy, 16.65), 0.56, 0.82, mat_idx=6, rot_z=math.radians(45))

    # C. East & West Thick Fortress Curtain Walls (solid flanks enclosing the courtyard!)
    for sx in (-1.0, 1.0):
        wx = sx * tx
        add_box(bm, (wx, 0.0, 0.55 + base_d * 0.5), (3.15, 10.8, 2.30), mat_idx=3)
        add_box(bm, (wx, 0.0, 4.40), (2.55, 10.6, 6.20), mat_idx=1)
        add_box(bm, (wx, 0.0, 6.85), (2.82, 10.8, 0.65), mat_idx=2)
        add_box(bm, (wx, 0.0, 5.75), (2.78, 10.8, 0.28), mat_idx=6)
        add_box(bm, (wx, 0.0, 7.65), (2.92, 10.8, 0.42), mat_idx=0)
        # 5 crenellated merlons crowning each curtain wall
        for i in range(5):
            my = -4.0 + i * 2.0
            add_box(bm, (wx, my, 8.45), (2.68, 1.10, 1.25), mat_idx=0)
        # Outer decorative turquoise recessed niches on curtain wall exterior
        for my in (-2.4, 2.4):
            add_box(bm, (wx + sx * 1.32, my, 3.85), (0.22, 1.05, 2.30), mat_idx=7)

    # D. South & North Grand Arched Gatehouse Facades + Pulley Brackets (for Hinged Drawbridge Gates!)
    for sy in (-1.0, 1.0):
        gy = sy * 7.8
        # Twin inner flanking piers cleanly clear of X=-3.6..+3.6!
        for sx in (-1.0, 1.0):
            px = sx * 4.55
            add_box(bm, (px, gy, 0.60 + base_d * 0.5), (2.40, 3.60, 2.40), mat_idx=3)
            add_box(bm, (px, gy, 4.90), (2.05, 3.10, 7.40), mat_idx=0)
            add_box(bm, (px, gy + sy * 1.56, 4.85), (0.38, 0.22, 3.80), mat_idx=7)
            add_box(bm, (px, gy, 8.65), (2.30, 3.30, 0.36), mat_idx=6)
            # Pulley bracket + grooved wheel overlooking canyon chasm (matching drawbridge ref!)
            pux = sx * 2.85
            puy = gy + sy * 1.95
            add_box(bm, (pux, puy - sy * 0.45, 9.65), (0.44, 1.20, 0.55), mat_idx=5)
            add_prism(bm, (pux, puy + sy * 0.10, 9.65), 0.46, 0.46, 0.24, segs=12, mat_idx=3, rot_euler=(0.0, math.radians(90), 0.0))
            # Grounded guardian brazier flanking both entrances (South & North!)
            bx = sx * 5.05
            by = gy + sy * 2.35
            add_box(bm, (bx, by, 0.72), (1.36, 1.36, 1.44), mat_idx=3, taper_top=0.90)
            add_brazier_on_pylon(bm, (bx, by, 1.44), scale=0.88)

        # Monumental segmented voussoir arch overhead
        add_arch_voussoirs(bm, (0.0, gy, 4.40), 3.72, 3.15, 0.96, 11, 0, 6, axis="Y")
        # Raised upper gatehouse lintel wall so 10.2m drawbridge doors seat cleanly when closed!
        add_box(bm, (0.0, gy, 9.45), (11.4, 3.25, 2.20), mat_idx=2)
        add_box(bm, (0.0, gy + sy * 1.66, 8.70), (9.8, 0.30, 0.36), mat_idx=6)
        add_box(bm, (0.0, gy, 10.75), (11.8, 3.45, 0.56), mat_idx=0)
        # Royal sun medallion proud clear ahead of South & North lintel gold trims
        add_box(bm, (0.0, gy + sy * 1.84, 9.65), (1.72, 0.30, 1.72), mat_idx=6, rot_euler=(0.0, math.radians(45), 0.0))
        add_box(bm, (0.0, gy + sy * 2.04, 9.65), (0.88, 0.22, 0.88), mat_idx=7, rot_euler=(0.0, math.radians(45), 0.0))

    # E. Vaulted Walk-Through Corridor Ceiling Slab (supports Central Keep safely at Z_bl = 8.2m!)
    add_box(bm, (0.0, 0.0, 8.30), (12.2, 13.6, 1.05), mat_idx=1)
    # Interior warm amber ceiling lanterns inside the royal tunnel
    for ly in (-3.2, 3.2):
        add_box(bm, (0.0, ly, 7.66), (0.72, 0.72, 0.24), mat_idx=6)
        add_octa(bm, (0.0, ly, 7.22), 0.34, 0.42, mat_idx=9)

    # F. Soaring Central Royal Keep (sits cleanly over the Z_bl = 8.8m upper terrace!)
    # Lower palace chamber
    add_box(bm, (0.0, 0.0, 11.20), (8.8, 8.8, 4.90), mat_idx=0)
    add_box(bm, (0.0, 0.0, 9.25), (9.4, 9.4, 0.80), mat_idx=2)
    add_box(bm, (0.0, 0.0, 13.75), (9.4, 9.4, 0.56), mat_idx=6)
    add_box(bm, (0.0, 0.0, 14.28), (9.7, 9.7, 0.58), mat_idx=0)
    # Colonaded arched turquoise gallery windows on all 4 Keep faces
    for side in (-1.0, 1.0):
        for off in (-2.2, 0.0, 2.2):
            add_box(bm, (off, side * 4.46, 11.45), (1.05, 0.24, 2.25), mat_idx=7)
            add_box(bm, (side * 4.46, off, 11.45), (0.24, 1.05, 2.25), mat_idx=7)
    # Corner Keep mini-turrets
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_prism(bm, (sx * 4.35, sy * 4.35, 13.55), 1.18, 1.18, 3.30, segs=8, mat_idx=2)
            add_prism(bm, (sx * 4.35, sy * 4.35, 15.85), 1.28, 0.10, 1.85, segs=8, mat_idx=7)
            add_octa(bm, (sx * 4.35, sy * 4.35, 16.95), 0.30, 0.42, mat_idx=6)

    # Grand Stepped Prisma / Dome Keep Spire rising to Z_bl = 19.6m!
    add_prism(bm, (0.0, 0.0, 15.35), 4.65, 3.55, 1.85, segs=8, mat_idx=2)
    add_prism(bm, (0.0, 0.0, 16.38), 3.72, 3.72, 0.28, segs=8, mat_idx=6)
    add_prism(bm, (0.0, 0.0, 17.85), 3.45, 0.25, 2.85, segs=8, mat_idx=7)
    add_octa(bm, (0.0, 0.0, 19.75), 0.88, 1.22, mat_idx=6, rot_z=math.radians(45))

    # G. Flagpole Mast crowning Central Keep (rigid!)
    add_box(bm, (0.0, 0.0, 21.45), (0.18, 0.18, 2.40), mat_idx=5)

    finalize(bm, f"{name}_Mesh", ml, col, parent=root)

    # Separate hanging banners & crest flag mesh (wind-sway enabled in Unity!)
    bm_b = bmesh.new()
    for sx in (-1.0, 1.0):
        add_banner_panel(bm_b, (sx * (tx + 1.54), 0.0, 4.35), 1.55, 4.40, thickness=0.16, rot_z=math.radians(90), m_cloth=0, m_gold=1)
    # Central spire flying royal pennant flag
    add_box(bm_b, (1.15, 0.0, 22.05), (2.20, 0.12, 1.12), mat_idx=0)
    add_box(bm_b, (0.95, 0.08, 22.05), (0.62, 0.06, 0.62), mat_idx=1, rot_euler=(0.0, math.radians(45), 0.0))
    add_box(bm_b, (0.95, -0.08, 22.05), (0.62, 0.06, 0.62), mat_idx=1, rot_euler=(0.0, math.radians(45), 0.0))
    finalize_banner = finalize(bm_b, f"{name}_Banners", [mats["crimson_cloth"], mats["chevron_gold"]], col, parent=root)

    # Articulated Hinged Drawbridge Doors (Entrance South & Exit North) — bottom hinge @ y = +/-8.6m, z = 0m!
    # Vertical plank door height = 10.2m so when lowered (-90/+90 deg) it spans the 8.4m canyon gap with 1.8m overlap!
    door_mats = [mats["cedar_wood"], mats["terracotta_dark"], mats["chevron_gold"]]
    for door_tag, hy, sy in (("Entrance", -8.6, -1.0), ("Exit", 8.6, 1.0)):
        bm_d = bmesh.new()
        dw = 7.0
        dh = 10.2
        dt = 0.46
        # Main vertical oak planks
        num_planks = 8
        pw = dw / num_planks
        for pi in range(num_planks):
            px = -dw * 0.5 + (pi + 0.5) * pw
            add_box(bm_d, (px, 0.0, dh * 0.5), (pw * 0.94, dt, dh), mat_idx=0)
        # Horizontal iron strap bars & rivets
        for bz in (0.45, dh * 0.5, dh - 0.55):
            add_box(bm_d, (0.0, sy * (dt * 0.5 + 0.04), bz), (dw + 0.16, 0.12, 0.34), mat_idx=1)
        # Diagonal cedar X-brace on exterior face
        brace_len = math.sqrt((dw * 0.72) ** 2 + (dh * 0.66) ** 2)
        brace_ang = math.atan2(dh * 0.66, dw * 0.72)
        for sign_b in (-1.0, 1.0):
            add_box(bm_d, (0.0, sy * (dt * 0.5 + 0.06), dh * 0.5), (brace_len, 0.14, 0.36), mat_idx=0, rot_euler=(0.0, sign_b * brace_ang, 0.0))
        # Bottom hinge barrels & upper iron rings for chains
        for sx in (-1.0, 1.0):
            add_prism(bm_d, (sx * 2.8, 0.0, 0.0), 0.38, 0.38, 0.95, segs=10, mat_idx=1, rot_euler=(0.0, math.radians(90), 0.0))
            add_box(bm_d, (sx * 2.85, sy * (dt * 0.5 + 0.12), dh - 0.55), (0.34, 0.28, 0.42), mat_idx=2)
            # Decorative chain segments running from upper door ring partway toward hinge
            for ci in range(8):
                t_c = ci / 7.0
                cz_c = dh - 0.65 - t_c * 3.8
                add_box(bm_d, (sx * 2.85, sy * (dt * 0.5 + 0.22), cz_c), (0.16, 0.16, 0.32), mat_idx=1)
        door_obj = finalize(bm_d, f"Ch3_Citadel_Door_{door_tag}", door_mats, col, parent=root)
        door_obj.location = (0.0, hy, 0.0)
        # Showcase Entrance door partially lowered (~42 deg) in Blender GUI preview so drawbridge chains/bridge pose is clear; reset 0 before export!
        if door_tag == "Entrance" and os.environ.get("CH3_DO_EXPORT", "0") != "1":
            door_obj.rotation_euler = (math.radians(-42.0), 0.0, 0.0)

    return root


def audit_monument(root):
    meshes = [o for o in root.children_recursive if o.type == "MESH"]
    loose, smooth, missing = 0, 0, 0
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    total_tris = 0
    for o in meshes:
        m = o.data
        if not m.materials or any(mat is None for mat in m.materials):
            missing += 1
        used = set()
        for p in m.polygons:
            if p.use_smooth:
                smooth += 1
            total_tris += max(1, len(p.vertices) - 2)
            for vi in p.vertices:
                used.add(vi)
        loose += max(0, len(m.vertices) - len(used))
        for v in m.vertices:
            wv = o.matrix_world @ v.co - root.location
            mn.x, mn.y, mn.z = min(mn.x, wv.x), min(mn.y, wv.y), min(mn.z, wv.z)
            mx.x, mx.y, mx.z = max(mx.x, wv.x), max(mx.y, wv.y), max(mx.z, wv.z)
    sz = mx - mn
    print(f"[MONUMENT AUDIT] {root.name}: meshes={len(meshes)} tris={total_tris} size=({sz.x:.2f}, {sz.y:.2f}, {sz.z:.2f}) minZ={mn.z:.2f} maxZ={mx.z:.2f} loose={loose} smooth={smooth} missing={missing}")
    if loose > 0 or smooth > 0 or missing > 0:
        raise RuntimeError(f"Audit failed for {root.name}")


def export_monument_fbx(root):
    os.makedirs(EXPORT_DIR, exist_ok=True)
    saved_loc = root.location.copy()
    root.location = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()

    for x in bpy.context.scene.objects:
        x.select_set(False)
    root.select_set(True)
    for ch in root.children_recursive:
        ch.select_set(True)
    bpy.context.view_layer.objects.active = root

    out = os.path.join(EXPORT_DIR, f"{root.name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="Z", axis_up="Y",
        bake_space_transform=True, use_mesh_modifiers=True, add_leaf_bones=False,
        armature_nodetype="NULL", use_armature_deform_only=True,
        path_mode="COPY", embed_textures=False
    )
    root.location = saved_loc
    bpy.context.view_layer.update()
    print(f"[EXPORT] {root.name}.fbx ({os.path.getsize(out)} bytes)")


def render_previews():
    os.makedirs(RENDER_DIR, exist_ok=True)
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720

    world = bpy.data.worlds.new("DesertPreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.88, 0.68, 0.50, 1.0)
        bg.inputs["Strength"].default_value = 0.95

    sun_data = bpy.data.lights.new("Sun_Key", type="SUN")
    sun_data.energy = 3.2
    sun_data.color = (1.0, 0.88, 0.68)
    sun = bpy.data.objects.new("Sun_Key", sun_data)
    sun.rotation_euler = (math.radians(52), 0, math.radians(-38))
    scene.collection.objects.link(sun)

    fill_data = bpy.data.lights.new("Sun_Fill", type="SUN")
    fill_data.energy = 1.05
    fill_data.color = (0.74, 0.72, 0.94)
    fill = bpy.data.objects.new("Sun_Fill", fill_data)
    fill.rotation_euler = (math.radians(64), 0, math.radians(142))
    scene.collection.objects.link(fill)

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.clip_end = 1000.0
    cam_data.lens = 28.0
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def shoot(filename, loc, target):
        cam.location = loc
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, filename)
        bpy.ops.render.render(write_still=True)
        print(f"[RENDER] {filename}")

    # Arranged side-by-side at X = -34 (Ramp), 0 (Bridge), +42 (Castle)
    shoot("blender_monument_ramp.png", (-52.5, -21.0, 9.5), (-34.0, 0.5, 2.8))
    shoot("blender_monument_bridge.png", (30.5, -28.0, 6.5), (0.0, 0.0, -5.5))
    shoot("blender_monument_castle.png", (65.5, -34.0, 15.0), (42.0, 0.0, 8.8))
    shoot("ch3_citadel_drawbridge_preview.png", (52.5, -26.0, 10.5), (42.0, -7.5, 4.5))
    shoot("blender_monuments_lineup.png", (4.0, -88.0, 26.0), (4.0, 0.0, 3.5))


def main():
    clear_scene()
    mats = build_materials()
    col = get_or_create_collection("Ch3_Puzzle_Monuments")

    # Space cleanly for Blender visual showcase; each exports centered at (0,0,0)!
    ramp = build_canyon_ramp_stairs(col, mats, location=(-34.0, 0.0, 0.0))
    bridge = build_canyon_bridge(col, mats, location=(0.0, 0.0, 0.0))
    castle = build_citadel_castle(col, mats, location=(42.0, 0.0, 0.0))

    # Neutral desert showcase ground strip under Castle & Ramp base for visual readability (NOT exported!)
    bm_g = bmesh.new()
    add_box(bm_g, (42.0, 0.0, -0.25), (28.0, 28.0, 0.5), mat_idx=0)
    col_ref = get_or_create_collection("Showcase_Ground_Only")
    finalize(bm_g, "RefGround_Castle", [mats["sand_flap"]], col_ref)

    if os.environ.get("CH3_DO_EXPORT", "0") == "1":
        for m in (ramp, bridge, castle):
            audit_monument(m)
            export_monument_fbx(m)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[SAVE] {BLEND_PATH}")

    if os.environ.get("CH3_SKIP_RENDER", "0") != "1":
        render_previews()


if __name__ == "__main__":
    main()
