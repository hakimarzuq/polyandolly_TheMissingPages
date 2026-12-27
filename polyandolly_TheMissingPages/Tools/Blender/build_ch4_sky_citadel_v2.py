"""
Chapter 4 V2: "Winding Sky-Islands into the Grand Sky-Castle" — Master Blender Kit & Full Staging
=================================================================================================
Builds the complete ~950m Ch1-style 90-degree S-Curve floating world with 3-Act visual evolution:
  - Act 1 (Arrival -> Adv 0 -> Phase 1): Natural mossy floating sky-islands (zero castle walls!)
  - Act 2 (Adv 1 -> Phase 2 -> Adv 2):   Grand Castle Entry Gate -> Outer Castle Precinct & Clockwork Promenade
  - Act 3 (Phase 3 -> Phase 4 + Apse):   Grand Forecourt -> Catapult flight INTO Open-Air Gothic Castle Cloister & Sacred Apse

Exports clean, flat-shaded, Tearaway low-poly FBXs (loose=0, smooth=0, missing=0) to:
  Assets/TearawaySkyCitadelKit/Models_V2/
Saves master .blend to:
  Tools/Blender/ch4_sky_citadel_v2_winding.blend
Renders 6 preview PNGs for visual inspection before Unity integration!
"""

import argparse
import math
import os
import random
import sys
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

REPO_ROOT = r"D:\Adli\Dev\Games\polyandolly_TheMissingPages\polyandolly_TheMissingPages"
BLEND_OUT = os.path.join(REPO_ROOT, "Tools", "Blender", "ch4_sky_citadel_v2_winding.blend")
FBX_DIR = os.path.join(REPO_ROOT, "Assets", "TearawaySkyCitadelKit", "Models_V2")
DEFAULT_RENDER_DIR = r"C:\Users\T\.gemini\antigravity\brain\d0f784cc-f5c5-44f0-afa5-2595eac1f67e"


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--render-dir", default=DEFAULT_RENDER_DIR)
    p.add_argument("--no-render", action="store_true")
    p.add_argument("--only-natural-islands", action="store_true")
    return p.parse_args(argv)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_collection(name, parent=None):
    c = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(c)
    else:
        parent.children.link(c)
    return c


def make_mat(name, rgba, rough=0.78, metal=0.0, emission=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emission > 0.0:
        bsdf.inputs["Emission Color"].default_value = rgba
        bsdf.inputs["Emission Strength"].default_value = emission
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m


def build_palette():
    return {
        "stone_light":  make_mat("Mat_Ch4Sky_LimestoneLight", (0.76, 0.74, 0.70, 1.0), rough=0.84),
        "stone_mid":    make_mat("Mat_Ch4Sky_LimestoneMid",   (0.50, 0.52, 0.56, 1.0), rough=0.84),
        "stone_dark":   make_mat("Mat_Ch4Sky_SlateDark",      (0.28, 0.32, 0.39, 1.0), rough=0.76),
        "rock_under":   make_mat("Mat_Ch4Sky_RockUnderside",  (0.36, 0.37, 0.42, 1.0), rough=0.90),
        "moss_grass":   make_mat("Mat_Ch4Sky_MossGrass",      (0.26, 0.58, 0.26, 1.0), rough=0.88),
        "grass_deep":   make_mat("Mat_Ch4Sky_GrassDeep",      (0.14, 0.40, 0.20, 1.0), rough=0.90),
        "roof_slate":   make_mat("Mat_Ch4Sky_RoofSlateBlue",  (0.20, 0.37, 0.62, 1.0), rough=0.68),
        "brass_gold":   make_mat("Mat_Ch4Sky_BrassGold",      (0.90, 0.69, 0.22, 1.0), rough=0.38, metal=0.65),
        "royal_blue":   make_mat("Mat_Ch4Sky_RoyalBlue",      (0.12, 0.34, 0.76, 1.0), rough=0.76),
        "sky_cyan":     make_mat("Mat_Ch4Sky_CyanGem",        (0.26, 0.86, 1.00, 1.0), rough=0.25, emission=1.1),
        "waterfall":    make_mat("Mat_Ch4Sky_Waterfall",      (0.22, 0.66, 0.98, 1.0), rough=0.22, emission=0.45),
        "ocean_blue":   make_mat("Mat_Ch4Sky_OceanBlue",      (0.11, 0.38, 0.68, 1.0), rough=0.35),
        "sand_shore":   make_mat("Mat_Ch4Sky_SandShore",      (0.78, 0.72, 0.53, 1.0), rough=0.88),
        "cloud_white":  make_mat("Mat_Ch4Sky_CloudWhite",     (0.92, 0.95, 0.99, 1.0), rough=0.92),
        "lantern_glow": make_mat("Mat_Ch4Sky_LanternGlow",    (1.00, 0.84, 0.42, 1.0), rough=0.30, emission=1.8),
        "wood_cedar":   make_mat("Mat_Ch4Sky_WoodCedar",      (0.46, 0.29, 0.17, 1.0), rough=0.84),
        "earth_soil":   make_mat("Mat_Ch4Sky_EarthSoil",      (0.48, 0.34, 0.22, 1.0), rough=0.90),
        "birch_bark":   make_mat("Mat_Ch4Sky_BirchBark",      (0.86, 0.84, 0.79, 1.0), rough=0.82),
        "flower_warm":  make_mat("Mat_Ch4Sky_FlowerWarm",     (0.95, 0.56, 0.28, 1.0), rough=0.75),
        "ch1_emerald":  make_mat("Mat_Ch4Sky_Ch1Emerald",     (0.16, 0.72, 0.36, 1.0), rough=0.62),
        "ch2_icecyan":  make_mat("Mat_Ch4Sky_Ch2IceCyan",     (0.46, 0.84, 0.98, 1.0), rough=0.52),
        "ch3_amber":    make_mat("Mat_Ch4Sky_Ch3Amber",       (0.88, 0.44, 0.16, 1.0), rough=0.65),
    }


def mat_list_all(mats):
    return [
        mats["stone_light"],  # 0
        mats["stone_mid"],    # 1
        mats["stone_dark"],   # 2
        mats["rock_under"],   # 3
        mats["moss_grass"],   # 4
        mats["grass_deep"],   # 5
        mats["roof_slate"],   # 6
        mats["brass_gold"],   # 7
        mats["royal_blue"],   # 8
        mats["sky_cyan"],     # 9
        mats["waterfall"],    # 10
        mats["ocean_blue"],   # 11
        mats["sand_shore"],   # 12
        mats["cloud_white"],  # 13
        mats["lantern_glow"], # 14
        mats["wood_cedar"],   # 15
        mats["earth_soil"],   # 16
        mats["birch_bark"],   # 17
        mats["flower_warm"],  # 18
        mats["ch1_emerald"],  # 19
        mats["ch2_icecyan"],  # 20
        mats["ch3_amber"],    # 21
    ]


# ==============================================================================
# LOW-POLY GEOMETRY HELPERS (Isolated BMesh -> Zero Loose Verts, Crisp Facets!)
# ==============================================================================
def create_empty(name, col, location=(0, 0, 0), rotation=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    obj.location = location
    obj.rotation_euler = rotation
    col.objects.link(obj)
    return obj


def add_box(bm, center, size, mat_idx=0, rot_euler=(0, 0, 0)):
    sx, sy, sz = size
    m = Matrix.Translation(center) @ Euler(rot_euler, 'XYZ').to_matrix().to_4x4() @ Matrix.Diagonal((sx, sy, sz, 1.0))
    res = bmesh.ops.create_cube(bm, size=1.0, matrix=m)
    verts_set = set(res["verts"])
    for f in bm.faces:
        if all(v in verts_set for v in f.verts):
            f.material_index = mat_idx


def add_prism(bm, center, r_bot, r_top, height, segs=8, mat_idx=0, rot_euler=(0, 0, 0)):
    m = Matrix.Translation(center) @ Euler(rot_euler, 'XYZ').to_matrix().to_4x4()
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segs,
        radius1=r_bot, radius2=r_top, depth=height, matrix=m
    )
    verts_set = set(res["verts"])
    for f in bm.faces:
        if all(v in verts_set for v in f.verts):
            f.material_index = mat_idx


def add_octa(bm, center, radius_xy, radius_z, mat_idx=0):
    m = Matrix.Translation(center) @ Matrix.Diagonal((radius_xy, radius_xy, radius_z, 1.0))
    res = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0, matrix=m)
    verts_set = set(res["verts"])
    for f in bm.faces:
        if all(v in verts_set for v in f.verts):
            f.material_index = mat_idx


def add_stalactite_cone(bm, center_xy, top_z, rx, ry, depth, rng, segs=10, rings=4, mat_rock=3, mat_dark=2):
    tmp = bmesh.new()
    cx, cy = center_xy
    ring_verts = []
    for ri in range(rings):
        t = ri / float(rings)
        z = top_z - depth * (t ** 1.08)
        scale = (1.0 - t) ** 0.72
        rv = []
        for si in range(segs):
            ang = math.tau * si / segs
            jit = 1.0 if ri == 0 else rng.uniform(0.80, 1.18)
            vx = cx + math.cos(ang) * rx * scale * jit
            vy = cy + math.sin(ang) * ry * scale * jit
            vz = z + (0.0 if ri == 0 else rng.uniform(-depth * 0.04, depth * 0.04))
            rv.append(tmp.verts.new((vx, vy, vz)))
        ring_verts.append(rv)

    top_center = tmp.verts.new((cx, cy, top_z))
    for si in range(segs):
        sn = (si + 1) % segs
        f = tmp.faces.new((top_center, ring_verts[0][sn], ring_verts[0][si]))
        f.material_index = mat_rock

    for ri in range(rings - 1):
        mi = mat_rock if ri < rings - 2 else mat_dark
        for si in range(segs):
            sn = (si + 1) % segs
            v00, v01 = ring_verts[ri][si], ring_verts[ri][sn]
            v10, v11 = ring_verts[ri + 1][si], ring_verts[ri + 1][sn]
            f1 = tmp.faces.new((v00, v01, v11))
            f2 = tmp.faces.new((v00, v11, v10))
            f1.material_index = mi
            f2.material_index = mi

    v_tip = tmp.verts.new((cx + rng.uniform(-1.5, 1.5), cy + rng.uniform(-1.5, 1.5), top_z - depth - rng.uniform(1.5, 4.0)))
    for si in range(segs):
        sn = (si + 1) % segs
        f = tmp.faces.new((ring_verts[-1][si], ring_verts[-1][sn], v_tip))
        f.material_index = mat_dark

    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
    vmap = {v: bm.verts.new(v.co) for v in tmp.verts}
    for f in tmp.faces:
        nf = bm.faces.new([vmap[v] for v in f.verts])
        nf.material_index = f.material_index
    tmp.free()


def add_turret_spire(bm, cx, cy, base_z, r, shaft_h, spire_h, m_light=0, m_mid=1, m_dark=2, m_roof=6, m_gold=7):
    add_prism(bm, (cx, cy, base_z + shaft_h * 0.5), r * 1.06, r * 0.96, shaft_h, segs=8, mat_idx=m_light)
    add_prism(bm, (cx, cy, base_z + shaft_h + 0.35), r * 1.24, r * 1.24, 0.72, segs=8, mat_idx=m_mid)
    add_prism(bm, (cx, cy, base_z + shaft_h + 0.85), r * 1.28, r * 1.28, 0.24, segs=8, mat_idx=m_gold)
    for i in range(8):
        a = math.radians(i * 45.0)
        mx = cx + math.cos(a) * r * 1.08
        my = cy + math.sin(a) * r * 1.08
        add_box(bm, (mx, my, base_z + shaft_h + 1.45), (r * 0.42, r * 0.56, 1.05), mat_idx=m_light, rot_euler=(0, 0, a))
    add_prism(bm, (cx, cy, base_z + shaft_h + 1.1 + spire_h * 0.5), r * 1.16, 0.10, spire_h, segs=8, mat_idx=m_roof)
    add_octa(bm, (cx, cy, base_z + shaft_h + 1.2 + spire_h + 0.6), r * 0.22, r * 0.36, mat_idx=m_gold)


def add_arch_span(bm, p0, p1, arch_drop=6.0, width=5.6, thickness=1.8, segs=13, m_stone=0, m_mid=1, m_dark=2):
    a, b = Vector(p0), Vector(p1)

    def eval_pt(t):
        p = a.lerp(b, t)
        p.z += 4.0 * t * (1.0 - t) * arch_drop
        return p

    for i in range(segs):
        t0, t1 = i / segs, (i + 1) / segs
        pa, pb = eval_pt(t0), eval_pt(t1)
        pos = 0.5 * (pa + pb)
        tangent = pb - pa
        seg_len = tangent.length * 1.16
        quat = tangent.normalized().to_track_quat('X', 'Z')
        euler = quat.to_euler()
        add_box(bm, (pos.x, pos.y, pos.z - thickness * 0.5), (seg_len, width, thickness),
                mat_idx=m_stone, rot_euler=(euler.x, euler.y, euler.z))
        add_box(bm, (pos.x, pos.y, pos.z - thickness * 1.15), (seg_len * 0.92, width * 0.48, thickness * 0.72),
                mat_idx=m_dark, rot_euler=(euler.x, euler.y, euler.z))
        side_vec = (quat @ Vector((0.0, 1.0, 0.0))).normalized()
        up_vec = (quat @ Vector((0.0, 0.0, 1.0))).normalized()
        for s in (-1.0, 1.0):
            base_p = pos + side_vec * (s * width * 0.44) + up_vec * 0.58
            add_box(bm, (base_p.x, base_p.y, base_p.z), (seg_len * 0.95, 0.72, 1.15),
                    mat_idx=m_mid, rot_euler=(euler.x, euler.y, euler.z))
            if i % 2 == 0:
                merl_p = base_p + up_vec * 0.72
                add_box(bm, (merl_p.x, merl_p.y, merl_p.z), (seg_len * 0.58, 0.80, 0.82),
                        mat_idx=m_stone, rot_euler=(euler.x, euler.y, euler.z))


def add_perimeter_parapets(bm, w, d, top_z=0.0, door_s=True, door_n=True, door_w=False, door_e=False,
                           door_half_w=6.2, corner_towers=True, m_light=0, m_mid=1, m_dark=2, m_gold=7):
    hx, hy = w * 0.5, d * 0.5
    wt, wh = 1.65, 1.65

    def add_edge_x(wy, has_door):
        if not has_door:
            add_box(bm, (0.0, wy, top_z + wh * 0.42), (w - 1.2, wt, wh), mat_idx=m_mid)
            n_m = max(4, int(w / 5.2))
            for i in range(n_m):
                mx = -hx + 3.0 + (w - 6.0) * (i / max(1, n_m - 1))
                add_box(bm, (mx, wy, top_z + wh + 0.42), (1.9, wt + 0.14, 1.05), mat_idx=m_light)
        else:
            side_len = max(1.8, hx - door_half_w - 0.5)
            for sx in (-1.0, 1.0):
                cx = sx * (door_half_w + side_len * 0.5)
                add_box(bm, (cx, wy, top_z + wh * 0.42), (side_len, wt, wh), mat_idx=m_mid)
                n_sm = max(2, int(side_len / 5.0))
                for i in range(n_sm):
                    mx = sx * (door_half_w + 1.8 + max(0.0, side_len - 3.6) * (i / max(1, n_sm - 1)))
                    add_box(bm, (mx, wy, top_z + wh + 0.42), (1.9, wt + 0.14, 1.05), mat_idx=m_light)
                px = sx * (door_half_w + 0.85)
                add_box(bm, (px, wy, top_z + 2.2), (2.2, 2.3, 4.8), mat_idx=m_light)
                add_box(bm, (px, wy, top_z + 4.75), (2.45, 2.55, 0.42), mat_idx=m_gold)

    def add_edge_y(wx, has_door):
        if not has_door:
            add_box(bm, (wx, 0.0, top_z + wh * 0.42), (wt, d - 1.2, wh), mat_idx=m_mid)
            n_m = max(4, int(d / 5.2))
            for i in range(n_m):
                my = -hy + 3.0 + (d - 6.0) * (i / max(1, n_m - 1))
                add_box(bm, (wx, my, top_z + wh + 0.42), (wt + 0.14, 1.9, 1.05), mat_idx=m_light)
        else:
            side_len = max(1.8, hy - door_half_w - 0.5)
            for sy in (-1.0, 1.0):
                cy = sy * (door_half_w + side_len * 0.5)
                add_box(bm, (wx, cy, top_z + wh * 0.42), (wt, side_len, wh), mat_idx=m_mid)
                py = sy * (door_half_w + 0.85)
                add_box(bm, (wx, py, top_z + 2.2), (2.3, 2.2, 4.8), mat_idx=m_light)
                add_box(bm, (wx, py, top_z + 4.75), (2.55, 2.45, 0.42), mat_idx=m_gold)

    add_edge_x(-hy + wt * 0.35, door_s)
    add_edge_x(+hy - wt * 0.35, door_n)
    add_edge_y(-hx + wt * 0.35, door_w)
    add_edge_y(+hx - wt * 0.35, door_e)

    if corner_towers:
        for sx in (-1.0, 1.0):
            for sy in (-1.0, 1.0):
                cx, cy = sx * (hx - 0.8), sy * (hy - 0.8)
                add_prism(bm, (cx, cy, top_z + 2.6), 2.35, 2.20, 6.2, segs=8, mat_idx=m_light)
                add_prism(bm, (cx, cy, top_z + 5.8), 2.65, 2.65, 0.55, segs=8, mat_idx=m_dark)
                add_prism(bm, (cx, cy, top_z + 6.2), 2.72, 2.72, 0.25, segs=8, mat_idx=m_gold)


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


# ==============================================================================
# ACT 1 ASSETS: NATURAL FLOATING SKY-HIGHLANDS (ZERO CASTLE WALLS!)
# ==============================================================================
def build_natural_island(col, mats, name, w, d, depth, rng, top_walkable=True, with_pond=False):
    root = create_empty(name, col)
    bm = bmesh.new()
    if top_walkable:
        # Lush grassy floating meadow slab + warm earth rim (top flush at Z=0.0, 100% clean surface!)
        add_box(bm, (0, 0, -0.35), (w, d, 0.70), mat_idx=4)
        add_box(bm, (0, 0, -1.10), (w * 0.96, d * 0.96, 0.95), mat_idx=16)
    top_under = -1.35
    add_stalactite_cone(bm, (0, 0), top_under, w * 0.51, d * 0.51, depth, rng, segs=10, rings=4)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_stalactite_cone(bm, (sx * w * 0.30, sy * d * 0.28), top_under - 0.6,
                                w * 0.17, d * 0.17, depth * rng.uniform(0.52, 0.80), rng, segs=7, rings=3)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_natural_bridge_segment(col, mats, length=20.0, width=9.2):
    name = "Ch4V2_NaturalBridge_Segment"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Warm timber planks over natural stone beams (top flush at Z=0.0!)
    add_box(bm, (0, 0, -0.75), (width * 0.92, length, 1.15), mat_idx=1)
    n_planks = 12
    for i in range(n_planks):
        py = -length * 0.5 + (i + 0.5) * (length / n_planks)
        add_box(bm, (0, py, -0.10), (width, (length / n_planks) * 0.88, 0.20), mat_idx=15 if i % 2 == 0 else 16)
    # Rustic wooden side railing posts + low rope-beam
    for sx in (-1.0, 1.0):
        px = sx * (width * 0.5 - 0.35)
        add_box(bm, (px, 0, 0.68), (0.28, length, 0.22), mat_idx=15)
        for py in (-length * 0.42, -length * 0.14, length * 0.14, length * 0.42):
            add_box(bm, (px, py, 0.52), (0.48, 0.48, 1.08), mat_idx=15)
            add_box(bm, (px, py, 1.12), (0.58, 0.58, 0.16), mat_idx=1)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_pine_tree(col, mats):
    name = "Ch4V2_SkyPine_Tree"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_prism(bm, (0, 0, 1.5), 0.52, 0.32, 3.0, segs=6, mat_idx=15)
    add_prism(bm, (0, 0, 3.5), 2.55, 0.50, 3.0, segs=7, mat_idx=5)
    add_prism(bm, (0, 0, 5.4), 2.05, 0.35, 2.7, segs=7, mat_idx=4)
    add_prism(bm, (0, 0, 7.0), 1.35, 0.08, 2.2, segs=7, mat_idx=4)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_birch_tree(col, mats):
    name = "Ch4V2_SkyBirch_Tree"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_prism(bm, (0, 0, 1.8), 0.38, 0.26, 3.6, segs=6, mat_idx=17)
    add_octa(bm, (0.0, 0.0, 4.4), 2.2, 1.85, mat_idx=4)
    add_octa(bm, (1.1, 0.5, 3.8), 1.35, 1.15, mat_idx=5)
    add_octa(bm, (-0.9, -0.6, 4.0), 1.25, 1.10, mat_idx=4)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_mossy_rock_cluster(col, mats):
    name = "Ch4V2_MossyRock_Cluster"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_octa(bm, (0.0, 0.0, 0.72), 1.65, 1.10, mat_idx=1)
    add_octa(bm, (1.25, 0.55, 0.45), 1.05, 0.72, mat_idx=2)
    add_octa(bm, (-0.95, 0.75, 0.36), 0.85, 0.55, mat_idx=4)
    add_octa(bm, (0.2, -1.1, 0.24), 0.42, 0.32, mat_idx=18)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# ACT 2 ASSETS: CASTLE ENTRY GATE, AQUEDUCTS, CORNER BASTIONS & GAZEBO HUB
# ==============================================================================
def build_grand_castle_entry_gate(col, mats):
    """Hero midpoint landmark at Corner C2 (+42, +68): marks entering the Castle Precinct!"""
    name = "Ch4V2_GrandCastle_EntryGate"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Twin tall octagonal gatehouse towers framing a wide 12m open entrance!
    for sx in (-1.0, 1.0):
        add_turret_spire(bm, sx * 7.8, 0.0, 0.0, 2.6, 13.5, 7.5)
        # Royal blue tapestry banners hanging on front face
        add_box(bm, (sx * 7.8, -2.85, 8.0), (1.8, 0.16, 4.6), mat_idx=8)
        add_box(bm, (sx * 7.8, -2.92, 8.3), (0.85, 0.12, 0.85), mat_idx=7, rot_euler=(0, math.radians(45), 0))
    # Overhead crenellated gate bridge span (high clearance Z=9.2..12.8m!)
    add_box(bm, (0, 0, 10.6), (13.6, 4.2, 3.2), mat_idx=0)
    add_box(bm, (0, 0, 12.4), (14.2, 4.6, 0.48), mat_idx=7)
    for ox in (-4.4, -2.2, 0.0, 2.2, 4.4):
        add_box(bm, (ox, -1.9, 13.2), (1.35, 0.72, 1.25), mat_idx=0)
        add_box(bm, (ox, +1.9, 13.2), (1.35, 0.72, 1.25), mat_idx=0)
    # Glowing sky-crest emblem above archway
    add_box(bm, (0, -2.25, 10.6), (2.4, 0.45, 2.4), mat_idx=7, rot_euler=(0, math.radians(45), 0))
    add_box(bm, (0, -2.42, 10.6), (1.25, 0.35, 1.25), mat_idx=9, rot_euler=(0, math.radians(45), 0))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_castle_bridge_segment(col, mats, length=20.0, width=9.6):
    name = "Ch4V2_CastleBridge_Segment"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_box(bm, (0, 0, -0.75), (width, length, 1.5), mat_idx=0)
    add_box(bm, (0, 0, 0.015), (width * 0.58, length - 0.1, 0.03), mat_idx=1)
    for py in (-length * 0.32, 0.0, length * 0.32):
        add_box(bm, (0, py, 0.034), (1.1, 1.1, 0.028), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    for sx in (-1.0, 1.0):
        px = sx * (width * 0.5 - 0.52)
        add_box(bm, (px, 0, 0.50), (0.95, length, 1.0), mat_idx=1)
        for py in (-length * 0.38, -length * 0.13, length * 0.13, length * 0.38):
            add_box(bm, (px, py, 1.25), (1.08, 1.65, 0.62), mat_idx=0)
    # Stone aqueduct arch underside ribs
    for py in (-length * 0.25, length * 0.25):
        add_box(bm, (0, py, -2.6), (width * 0.72, 2.4, 2.6), mat_idx=2)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_corner_bastion(col, mats, name, size, depth, rng, tower_corner=(1.0, 1.0)):
    """Square 18x18m 90-degree castle turning plaza with outer corner watchtower & stalactites."""
    root = create_empty(name, col)
    bm = bmesh.new()
    add_box(bm, (0, 0, -0.75), (size, size, 1.5), mat_idx=0)
    add_box(bm, (0, 0, 0.015), (size * 0.64, size * 0.64, 0.03), mat_idx=1)
    add_box(bm, (0, 0, 0.035), (2.4, 2.4, 0.03), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    add_stalactite_cone(bm, (0, 0), -1.4, size * 0.52, size * 0.52, depth, rng, segs=9, rings=4)
    # Outer corner watchtower turret (does NOT block the two inner turning doorways!)
    tx, ty = tower_corner[0] * (size * 0.5 - 2.2), tower_corner[1] * (size * 0.5 - 2.2)
    add_turret_spire(bm, tx, ty, 0.0, 2.4, 10.5, 6.2)
    # Subtle corner brass bollards on the remaining 3 corners
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            if (sx, sy) == tower_corner:
                continue
            cx, cy = sx * (size * 0.5 - 1.1), sy * (size * 0.5 - 1.1)
            add_box(bm, (cx, cy, 1.4), (1.8, 1.8, 2.8), mat_idx=0)
            add_box(bm, (cx, cy, 2.95), (2.05, 2.05, 0.32), mat_idx=7)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_royal_gazebo_hub(col, mats, rng):
    """Rest plaza with open-sided royal stone pavilion along long East-West promenades."""
    name = "Ch4V2_RoyalGazebo_Hub"
    root = create_empty(name, col)
    bm = bmesh.new()
    size = 18.0
    add_box(bm, (0, 0, -0.75), (size, size, 1.5), mat_idx=0)
    add_prism(bm, (0, 0, 0.02), 6.2, 6.0, 0.08, segs=8, mat_idx=1)
    add_stalactite_cone(bm, (0, 0), -1.4, 9.6, 9.6, 30.0, rng, segs=9, rings=4)
    # 4 corner stone columns on the North/South edges (wide open East-West walking corridor!)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_prism(bm, (sx * 5.8, sy * 6.2, 4.2), 0.72, 0.62, 8.4, segs=6, mat_idx=0)
            add_box(bm, (sx * 5.8, sy * 6.2, 8.6), (1.7, 1.7, 0.45), mat_idx=7)
    # High floating slate-blue octagonal gazebo roof (clearance Z=8.8m so camera stays crystal clear!)
    add_prism(bm, (0, 0, 11.4), 8.2, 0.25, 5.2, segs=8, mat_idx=6)
    add_octa(bm, (0, 0, 14.4), 0.65, 1.0, mat_idx=7)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_castle_island_under(col, mats, name, w, d, depth, rng, door_s=True, door_n=True):
    root = create_empty(name, col)
    bm = bmesh.new()
    add_stalactite_cone(bm, (0, 0), -1.25, w * 0.51, d * 0.51, depth, rng, segs=10, rings=4)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_stalactite_cone(bm, (sx * w * 0.30, sy * d * 0.28), -2.0,
                                w * 0.17, d * 0.17, depth * rng.uniform(0.55, 0.82), rng, segs=7, rings=3)
    add_perimeter_parapets(bm, w, d, top_z=0.0, door_s=door_s, door_n=door_n, door_half_w=6.5, corner_towers=True)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# ACT 3 ASSETS: COLOSSAL ENTERABLE GRAND SKY-CASTLE (SANCTUARY OF MISSING PAGES!)
# ==============================================================================
def add_rose_window(bm, center_xyz, radius=8.0, face_y_sign=-1.0):
    """Builds a monumental 12-petal Gothic Celestial Rose Window with golden filigree & glowing sky-cyan glass."""
    cx, cy, cz = center_xyz
    # Outer dark stone & gold ring frames (cylinder oriented along Y)
    add_prism(bm, (cx, cy, cz), radius * 1.12, radius * 1.12, 1.3, segs=16, mat_idx=2, rot_euler=(math.radians(90), 0, 0))
    add_prism(bm, (cx, cy + face_y_sign * 0.22, cz), radius * 1.04, radius * 1.04, 1.1, segs=16, mat_idx=7, rot_euler=(math.radians(90), 0, 0))
    add_prism(bm, (cx, cy + face_y_sign * 0.38, cz), radius * 0.92, radius * 0.92, 0.85, segs=16, mat_idx=9, rot_euler=(math.radians(90), 0, 0))
    # 12 golden radial Gothic spokes & inner hub medallion
    for i in range(12):
        a = math.radians(i * 30.0)
        sx = cx + math.cos(a) * radius * 0.48
        sz = cz + math.sin(a) * radius * 0.48
        add_box(bm, (sx, cy + face_y_sign * 0.62, sz), (radius * 0.90, 0.42, 0.52), mat_idx=7, rot_euler=(0, -a, 0))
    add_prism(bm, (cx, cy + face_y_sign * 0.72, cz), radius * 0.24, radius * 0.24, 0.65, segs=8, mat_idx=7, rot_euler=(math.radians(90), 0, 0))
    add_prism(bm, (cx, cy + face_y_sign * 0.88, cz), radius * 0.14, radius * 0.14, 0.50, segs=8, mat_idx=14, rot_euler=(math.radians(90), 0, 0))


def build_castle_outer_courtyard(col, mats, rng):
    """
    Open Royal Garden Courtyard wrapping Island_Phase4 (58x42m at Y=+456):
    Low ornate crenellated garden walls & welcoming South Catapult Archway so the
    COLOSSAL 240m x 256m Enterable Grand Castle directly ahead is 100% UNOBSTRUCTED!
    """
    name = "Ch4V2_CastleOuter_Courtyard"
    root = create_empty(name, col)
    bm = bmesh.new()

    w, d = 60.0, 44.0
    hx, hy = w * 0.5, d * 0.5
    add_stalactite_cone(bm, (0, 0), -1.4, 34.0, 26.0, 56.0, rng, segs=12, rings=5)
    for sx in (-1.0, 1.0):
        add_stalactite_cone(bm, (sx * 21.0, 0.0), -2.5, 14.0, 16.0, 38.0, rng, segs=8, rings=3)

    # Low crenellated perimeter garden walls with wide open South (Catapult) & North (Giant Tree) doorways!
    add_perimeter_parapets(bm, w, d, top_z=0.0, door_s=True, door_n=True, door_half_w=9.5, corner_towers=False)
    # 4 tasteful medium corner garden turrets (H=13m — frames courtyard without blocking the Colossal Castle!)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_turret_spire(bm, sx * (hx - 0.8), sy * (hy - 0.8), 0.0, 2.5, 8.5, 5.2)
    # Welcoming tall gold-crested South Catapult Archway piers
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 10.6, -hy + 0.5, 5.5), (2.6, 2.8, 11.0), mat_idx=0)
        add_box(bm, (sx * 10.6, -hy + 0.5, 11.3), (3.0, 3.2, 0.6), mat_idx=7)
        add_box(bm, (sx * 10.6, -hy - 1.1, 6.2), (1.6, 0.2, 4.8), mat_idx=8)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_royal_tree_garden(col, mats, rng):
    """
    Sacred Giant Tree Garden (at Y=+505) + Royal Carpet Bridge from Phase 4 (Y: -28..-13)
    + 16m-wide Grand Processional Bridge (Y: +13..+35) leading straight up to the Colossal Castle Doors (Y=+540)!
    """
    name = "Ch4V2_RoyalTree_Garden"
    root = create_empty(name, col)
    bm = bmesh.new()

    add_stalactite_cone(bm, (0, 0), -1.3, 21.0, 21.0, 48.0, rng, segs=12, rings=4)
    # South Royal Bridge (Phase 4 -> Giant Tree, Y: -28..-13)
    add_box(bm, (0, -20.5, -0.75), (14.0, 16.5, 1.5), mat_idx=0)
    add_box(bm, (0, -20.5, 0.02), (7.6, 16.2, 0.05), mat_idx=7)
    add_box(bm, (0, -20.5, 0.05), (6.2, 16.0, 0.05), mat_idx=8)
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 6.4, -20.5, 0.85), (1.3, 16.5, 1.7), mat_idx=1)
        add_box(bm, (sx * 6.4, -20.5, 1.85), (1.55, 16.6, 0.35), mat_idx=7)

    # Ornate low garden walls & twin glowing reflection pools around Giant Tree
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 13.8, 0.0, 0.9), (1.5, 26.0, 1.8), mat_idx=1)
        add_box(bm, (sx * 13.8, 0.0, 1.95), (1.8, 26.2, 0.3), mat_idx=7)
        add_box(bm, (sx * 10.6, 0.0, 0.12), (4.2, 11.0, 0.24), mat_idx=0)
        add_box(bm, (sx * 10.6, 0.0, 0.22), (3.2, 9.8, 0.14), mat_idx=9)
        for sy in (-1.0, 1.0):
            add_prism(bm, (sx * 13.8, sy * 12.8, 3.6), 1.4, 1.25, 7.2, segs=8, mat_idx=0)
            add_prism(bm, (sx * 13.8, sy * 12.8, 7.5), 1.65, 1.65, 0.45, segs=8, mat_idx=7)
            add_prism(bm, (sx * 13.8, sy * 12.8, 9.4), 1.45, 0.1, 3.4, segs=8, mat_idx=6)

    # GRAND PROCESSIONAL BRIDGE (16m wide, Y: +13..+36 -> connects right into the Colossal Castle Doors!)
    add_box(bm, (0, 24.5, -0.85), (17.5, 24.0, 1.7), mat_idx=0)
    add_box(bm, (0, 24.5, 0.02), (10.8, 23.8, 0.05), mat_idx=7)
    add_box(bm, (0, 24.5, 0.05), (9.0, 23.6, 0.05), mat_idx=8)
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 8.1, 24.5, 0.95), (1.4, 24.0, 1.9), mat_idx=1)
        add_box(bm, (sx * 8.1, 24.5, 2.05), (1.7, 24.2, 0.35), mat_idx=7)
        # 3 Pairs of ceremonial golden lantern pedestals flanking the approach to the Castle Doors!
        for py in (17.0, 24.5, 32.0):
            add_box(bm, (sx * 8.1, py, 3.2), (1.6, 1.6, 2.4), mat_idx=0)
            add_box(bm, (sx * 8.1, py, 4.9), (1.1, 1.1, 1.1), mat_idx=14)
            add_prism(bm, (sx * 8.1, py, 5.9), 0.95, 0.1, 1.0, segs=4, mat_idx=6)

    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_castle_gate_doors(col, mats):
    """
    Separate twin colossal golden-studded castle doors (Door_L pivoted at X=-10, Door_R pivoted at X=+10)
    so Unity can smoothly swing them WIDE OPEN (+-105 deg) when the final Missing Page is collected!
    """
    name = "Ch4V2_CastleGateDoors"
    root = create_empty(name, col)
    for side, sx in (("Door_L", -1.0), ("Door_R", +1.0)):
        bm = bmesh.new()
        # Local X extends INWARD from hinge X=0 toward center (-sx * 9.8m)!
        dx = -sx * 4.9
        add_box(bm, (dx, 0.0, 13.5), (9.8, 1.4, 27.0), mat_idx=6)
        add_box(bm, (dx, 0.0, 13.5), (9.9, 1.55, 1.4), mat_idx=7)
        add_box(bm, (dx, 0.0, 26.2), (9.9, 1.55, 1.6), mat_idx=7)
        add_box(bm, (dx, 0.0, 1.2), (9.9, 1.55, 2.2), mat_idx=2)
        # Vertical golden door framing & glowing cyan reunion half-crest near center seam!
        add_box(bm, (-sx * 9.3, 0.0, 13.5), (1.1, 1.65, 26.8), mat_idx=7)
        add_box(bm, (-sx * 0.6, 0.0, 13.5), (1.1, 1.65, 26.8), mat_idx=7)
        add_box(bm, (-sx * 7.6, -0.85, 15.5), (2.6, 0.45, 2.6), mat_idx=7, rot_euler=(0, math.radians(45), 0))
        add_box(bm, (-sx * 7.6, -1.0, 15.5), (1.4, 0.35, 1.4), mat_idx=9, rot_euler=(0, math.radians(45), 0))
        # Ornate recessed gold door panels
        for pz in (6.5, 20.5):
            add_box(bm, (dx, -0.78, pz), (6.4, 0.25, 7.6), mat_idx=8)
            add_box(bm, (dx, -0.82, pz), (6.9, 0.18, 8.1), mat_idx=7)
        door_obj = finalize(bm, f"{name}_{side}", mat_list_all(mats), col, parent=root)
        door_obj.location = (sx * 10.0, 0.0, 0.0)
    return root


def build_enterable_grand_castle(col, mats, rng):
    """
    COLOSSAL FULLY-ENTERABLE HOLLOW GRAND SKY-CASTLE (centered at Y_world=+582, Z_world=+48):
    - Total wingspan: ~240m (X: -120..+120) | Imperial Twin Spires: Z_local=+208m -> Z_world=+256m!!
    - HOLLOW WALKABLE INTERIOR (76m x 82m, Z_local=0.00):
        * Polished marble hall + 10m royal blue-gold carpet aisle
        * Wide 20m Ceremonial Stairs (Y: +6..+14, Z: 0 -> +2.0m) -> Octagonal Reunion Altar (Y=+24, Ø28m)
        * 4 Chapter Reunion Pedestals (Ch1 Emerald, Ch2 IceCyan, Ch3 Desert Amber, Ch4 Royal Blue)
        * 44m-tall 2-Tier Cathedral Nave Walls with 4 Chapter Memorial Banners & stained glass
        * 5 High Open-Skylight Vaulted Stone Ribs (Z=44..60m -> open sky spine for split-screen cameras!)
        * GIANT 20m Celestial Rose Window directly behind the Reunion Altar (Y=+41.5)!
    - Monumental South Facade (Y=-42) with 20m x 28m OPEN Gothic entrance archway & 4 towering front keeps!
    - Double-Span Sweeping Flying-Arch Wings (+-74m Wing Cathedrals & +-116m Outer Celestial Belfries)!
    """
    name = "Ch4V2_EnterableGrandCastle"
    root = create_empty(name, col)
    bm = bmesh.new()

    # =========================================================================
    # 1. COLOSSAL FLOATING CITADEL MOUNTAIN FOUNDATION (Depth 118m below floor!)
    # =========================================================================
    add_stalactite_cone(bm, (0, 2.0), -2.0, 56.0, 52.0, 118.0, rng, segs=14, rings=6)
    for sx in (-1.0, 1.0):
        add_stalactite_cone(bm, (sx * 36.0, -14.0), -2.5, 22.0, 24.0, 84.0, rng, segs=9, rings=4)
        add_stalactite_cone(bm, (sx * 32.0, +24.0), -2.5, 20.0, 22.0, 78.0, rng, segs=9, rings=4)

    # =========================================================================
    # 2. WALKABLE HOLLOW INTERIOR FLOOR, ROYAL CARPET, GRAND STAIRS & ALTAR!
    # =========================================================================
    # Solid marble hall floor (78 x 84m, top flush at Z = 0.00!)
    add_box(bm, (0, 0, -1.0), (78.0, 84.0, 2.0), mat_idx=0)
    # Decorative marble checkerboard inlay strips along nave flanks
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 22.0, -8.0, 0.015), (14.0, 62.0, 0.03), mat_idx=1)
    # 10m-wide Royal Blue & Gold Processional Carpet from South Doors (-41) -> Stairs (+6)
    add_box(bm, (0, -17.5, 0.025), (11.6, 48.0, 0.05), mat_idx=7)
    add_box(bm, (0, -17.5, 0.050), (9.6, 47.6, 0.05), mat_idx=8)

    # Wide 22m Ceremonial Grand Stairs (6 gentle steps rising Z = 0.00 -> +2.00m across Y = +6..+14!)
    n_steps = 6
    for i in range(n_steps):
        sh = (i + 1) * (2.0 / n_steps)
        sy = 6.0 + (i + 0.5) * (8.0 / n_steps)
        sw = 24.0 - i * 0.4
        add_box(bm, (0, sy, sh * 0.5), (sw, (8.0 / n_steps) + 0.15, sh), mat_idx=0)
        add_box(bm, (0, sy, sh + 0.02), (9.6, (8.0 / n_steps) + 0.1, 0.04), mat_idx=8)

    # GRAND REUNION ALTAR PLATFORM (Y = +14..+39, Z_top = +2.00m!)
    add_box(bm, (0, 26.5, 1.0), (46.0, 26.0, 2.0), mat_idx=0)
    # Giant Golden-Star Ceremonial Reunion Mosaic right at Altar center (Y_local = +24 -> Y_world = +606!)
    add_prism(bm, (0.0, 24.0, 2.04), 10.5, 10.2, 0.10, segs=16, mat_idx=7)
    add_prism(bm, (0.0, 24.0, 2.09), 8.6, 8.4, 0.10, segs=12, mat_idx=8)
    add_box(bm, (0.0, 24.0, 2.13), (7.2, 7.2, 0.08), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    add_box(bm, (0.0, 24.0, 2.14), (7.2, 7.2, 0.08), mat_idx=7)
    add_prism(bm, (0.0, 24.0, 2.18), 3.4, 3.2, 0.10, segs=8, mat_idx=9)

    # 4 CEREMONIAL CHAPTER REUNION PEDESTALS encircling the Altar (Ch1 -> Ch4!)
    ped_specs = [
        (-13.5, 19.0, 19),  # Ch1 Jungle Emerald
        (-10.5, 29.5, 20),  # Ch2 Snow Ice-Cyan
        (+10.5, 29.5, 21),  # Ch3 Desert Amber-Gold
        (+13.5, 19.0,  8),  # Ch4 Sky Royal Blue
    ]
    for px, py, pmat in ped_specs:
        add_prism(bm, (px, py, 3.6), 1.65, 1.35, 3.2, segs=8, mat_idx=0)
        add_prism(bm, (px, py, 5.3), 1.85, 1.85, 0.35, segs=8, mat_idx=7)
        add_octa(bm, (px, py, 6.8), 0.95, 1.45, mat_idx=pmat)
        add_octa(bm, (px, py, 6.8), 0.45, 1.65, mat_idx=14)

    # =========================================================================
    # 3. MONUMENTAL SOUTH FACADE & OPEN 20x28m ENTRANCE PORTAL (Y = -42)
    # =========================================================================
    hy = 42.0
    hx = 38.5
    for sx in (-1.0, 1.0):
        # Broad 32m-wide x 44m-tall front bastion wings leaving X: -10..+10 WIDE OPEN!
        add_box(bm, (sx * 26.0, -hy, 22.0), (32.0, 5.4, 44.0), mat_idx=0)
        add_box(bm, (sx * 26.0, -hy, 44.8), (33.6, 6.2, 1.8), mat_idx=2)
        for bz in (14.0, 28.5, 42.5):
            add_box(bm, (sx * 26.0, -hy - 2.8, bz), (30.5, 0.65, 0.95), mat_idx=7)
        # 2-Tier tall glowing stained-glass windows across the massive front facade
        for ox in (21.0, 28.0, 35.0):
            add_box(bm, (sx * ox, -hy - 2.85, 35.2), (2.9, 0.55, 9.6), mat_idx=9)
            add_box(bm, (sx * ox, -hy - 2.95, 40.3), (3.4, 0.65, 0.7), mat_idx=7)
            add_box(bm, (sx * ox, -hy - 2.85, 21.0), (2.9, 0.55, 10.4), mat_idx=9)
            add_box(bm, (sx * ox, -hy - 2.85, 7.2), (3.0, 0.55, 9.8), mat_idx=2)
        for px in (17.5, 24.5, 31.5, 38.5):
            add_box(bm, (sx * px, -hy - 2.9, 22.0), (1.8, 1.2, 43.8), mat_idx=1)
        # 4 MONUMENTAL FRONT TOWERS: Inner Gate Keeps (H=74m!) + Outer Corner Keeps (H=62m!)
        add_turret_spire(bm, sx * 13.8, -hy - 2.0, 0.0, 5.2, 50.0, 24.0)
        add_turret_spire(bm, sx * 41.5, -hy - 0.5, 0.0, 4.8, 42.0, 20.0)
        # Colossal hanging Royal Blue tapestries framing the open 20x28m Castle Portal!
        add_box(bm, (sx * 13.8, -hy - 7.4, 21.0), (3.8, 0.25, 16.0), mat_idx=8)
        add_box(bm, (sx * 13.8, -hy - 7.6, 22.5), (1.8, 0.2, 1.8), mat_idx=7, rot_euler=(0, math.radians(45), 0))
    # Colossal Open Gothic Portal Lintel at Z = 28..45m (20m wide x 28m high CLEAR walk-in portal!)
    add_box(bm, (0, -hy, 36.5), (26.0, 5.8, 16.5), mat_idx=0)
    add_box(bm, (0, -hy, 45.4), (28.0, 6.4, 1.4), mat_idx=7)
    add_prism(bm, (0, -hy, 51.5), 13.0, 0.8, 11.5, segs=4, mat_idx=6, rot_euler=(0, 0, math.radians(45)))
    add_rose_window(bm, (0.0, -hy - 2.9, 36.5), radius=5.6, face_y_sign=-1.0)

    # =========================================================================
    # 4. 44m-TALL HOLLOW EAST & WEST CATHEDRAL NAVE WALLS + 4 CHAPTER BAYS!
    # =========================================================================
    ch_mats = [19, 20, 21, 8]  # Ch1 Jungle Emerald -> Ch2 Snow Cyan -> Ch3 Desert Amber -> Ch4 Sky Royal Blue!
    for sx in (-1.0, 1.0):
        wx = sx * hx
        add_box(bm, (wx, 0.0, 5.5), (3.8, 82.0, 11.0), mat_idx=1)
        add_box(bm, (wx, 0.0, 24.0), (3.8, 82.0, 6.0), mat_idx=0)
        add_box(bm, (wx, 0.0, 41.0), (3.8, 82.0, 6.0), mat_idx=0)
        add_box(bm, (wx, 0.0, 44.8), (4.8, 84.0, 1.8), mat_idx=2)
        add_box(bm, (wx - sx * 1.9, 0.0, 24.0), (0.7, 80.0, 0.9), mat_idx=7)
        for i in range(5):
            wy = -32.0 + i * 16.0
            # Colossal interior Gothic nave pillar (42m tall!) + exterior stepped flying buttress!
            add_box(bm, (wx - sx * 1.8, wy, 22.0), (3.2, 3.2, 44.0), mat_idx=0)
            add_box(bm, (wx - sx * 1.8, wy, 43.8), (3.8, 3.8, 0.85), mat_idx=7)
            add_box(bm, (wx + sx * 3.8, wy, 19.0), (5.6, 2.8, 38.0), mat_idx=2)
            add_prism(bm, (wx + sx * 4.0, wy, 41.5), 2.1, 0.15, 7.6, segs=6, mat_idx=6)
            if i < 4:
                by = wy + 8.0
                # Lower & Upper Cathedral Stained-Glass Windows (visible brightly from INSIDE the hall!)
                add_box(bm, (wx, by, 16.0), (1.0, 6.8, 10.6), mat_idx=9)
                add_box(bm, (wx, by, 32.5), (1.0, 6.8, 11.2), mat_idx=9)
                add_box(bm, (wx - sx * 0.6, by, 38.4), (1.2, 7.4, 0.8), mat_idx=7)
                # Giant 14m Ceremonial Chapter 1..4 Banner hanging INSIDE the Cathedral Nave!
                add_box(bm, (wx - sx * 3.2, by, 16.5), (0.3, 3.8, 14.0), mat_idx=ch_mats[i])
                add_box(bm, (wx - sx * 3.4, by, 18.0), (0.2, 1.7, 1.7), mat_idx=7, rot_euler=(math.radians(45), 0, 0))
        # Side outer battlement spires
        for i in range(12):
            my = -36.0 + i * 6.5
            add_box(bm, (wx, my, 46.8), (2.4, 2.6, 2.2), mat_idx=0)

    # 5 SOARING OPEN-SKYLIGHT VAULTED CATHEDRAL RIBS (Z = 44..60m — open sky spine above!)
    for ry in (-30.0, -15.0, 0.0, 15.0, 30.0):
        add_arch_span(bm, (-hx, ry, 43.5), (hx, ry, 43.5), arch_drop=15.0, width=3.4, thickness=2.0, segs=15)
        add_box(bm, (0.0, ry, 58.2), (3.8, 4.0, 3.8), mat_idx=7, rot_euler=(0, math.radians(45), 0))

    # =========================================================================
    # 5. GRAND NORTH SANCTUARY WALL & COLOSSAL 20m CELESTIAL ROSE WINDOW (Y = +41.5)
    # =========================================================================
    add_box(bm, (0, +hy, 27.0), (80.0, 5.0, 54.0), mat_idx=0)
    add_box(bm, (0, +hy, 54.8), (83.0, 6.0, 2.0), mat_idx=2)
    add_box(bm, (0, +hy - 2.6, 54.8), (80.0, 0.8, 1.2), mat_idx=7)
    # GIANT 20m CELESTIAL ROSE WINDOW shining INSIDE directly behind the Reunion Altar!!
    add_rose_window(bm, (0.0, +hy - 2.6, 25.0), radius=10.2, face_y_sign=-1.0)
    # Tall glowing sanctuary lancets & gilded pilasters flanking the giant Rose Window
    for sx in (-1.0, 1.0):
        for ox in (18.5, 27.5):
            add_box(bm, (sx * ox, +hy - 2.65, 25.0), (4.2, 0.7, 24.0), mat_idx=9)
            add_box(bm, (sx * ox, +hy - 2.8, 37.5), (4.8, 0.9, 0.9), mat_idx=7)
        add_box(bm, (sx * 13.0, +hy - 3.0, 26.0), (2.8, 2.4, 52.0), mat_idx=1)
        add_turret_spire(bm, sx * 41.5, +hy, 0.0, 5.4, 54.0, 24.0)

    # =========================================================================
    # 6. UPPER IMPERIAL BELFRY & TWIN SPIRES (Rising above North Sanctuary to Z = +208m -> Z_world = +256m!!)
    # =========================================================================
    uy = 32.0  # Positioned over North Sanctuary so the main Grand Hall skylight stays 100% OPEN!
    add_box(bm, (0, uy, 77.0), (54.0, 26.0, 46.0), mat_idx=0)
    add_box(bm, (0, uy, 101.0), (58.0, 29.0, 3.2), mat_idx=2)
    add_box(bm, (0, uy - 13.2, 101.0), (56.0, 0.9, 1.2), mat_idx=7)
    for ox in (-17.0, -8.5, 0.0, 8.5, 17.0):
        add_box(bm, (ox, uy - 13.2, 77.5), (3.8, 0.8, 24.0), mat_idx=9)
        add_box(bm, (ox, uy - 13.4, 90.0), (4.4, 0.9, 0.9), mat_idx=7)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_turret_spire(bm, sx * 27.5, uy + sy * 12.5, 52.0, 4.8, 54.0, 26.0)

    # COLOSSAL IMPERIAL TWIN SPIRES (Z_local = 100..208m -> Z_world = +256m!!)
    for sx in (-1.0, 1.0):
        add_turret_spire(bm, sx * 13.0, uy, 100.0, 8.0, 66.0, 42.0)
        add_box(bm, (sx * 13.0, uy - 8.2, 132.0), (2.6, 0.6, 24.0), mat_idx=9)
        add_turret_spire(bm, sx * 26.0, uy - 4.0, 94.0, 4.4, 34.0, 20.0)
    # 2-Level Golden Sky-Bridge Gallery linking the Imperial Twin Spires!
    for gz in (124.0, 148.0):
        add_box(bm, (0, uy, gz), (20.0, 7.2, 5.2), mat_idx=0)
        add_box(bm, (0, uy - 3.7, gz), (20.8, 0.7, 1.0), mat_idx=7)
    add_box(bm, (0, uy - 4.0, 136.0), (7.0, 1.0, 7.0), mat_idx=7, rot_euler=(0, math.radians(45), 0))
    add_box(bm, (0, uy - 4.3, 136.0), (4.2, 0.8, 4.2), mat_idx=14, rot_euler=(0, math.radians(45), 0))

    # =========================================================================
    # 7. DOUBLE-SPAN SWEEPING FLYING-ARCH WINGS (+-74m & +-116m -> ~240m WINGSPAN!!)
    # =========================================================================
    for sx in (-1.0, 1.0):
        ix = sx * 74.0
        add_arch_span(bm, (sx * 40.0, 18.0, 26.0), (ix, 12.0, 32.0), arch_drop=14.0, width=7.6, thickness=2.6)
        add_arch_span(bm, (sx * 32.0, 24.0, 62.0), (ix, 12.0, 58.0), arch_drop=10.0, width=4.8, thickness=1.9)
        add_stalactite_cone(bm, (ix, 12.0), 31.0, 18.5, 18.5, 66.0, rng, segs=10, rings=5)
        add_box(bm, (ix, 12.0, 32.4), (28.0, 28.0, 2.8), mat_idx=4)
        add_turret_spire(bm, ix, 12.0, 33.8, 7.2, 38.0, 22.0)
        add_box(bm, (ix, 4.5, 50.0), (3.4, 0.6, 13.0), mat_idx=9)

        ox = sx * 116.0
        add_arch_span(bm, (ix + sx * 8.0, 12.0, 44.0), (ox, 2.0, 50.0), arch_drop=11.0, width=5.2, thickness=2.0)
        add_stalactite_cone(bm, (ox, 2.0), 49.0, 12.5, 12.5, 52.0, rng, segs=8, rings=4)
        add_box(bm, (ox, 2.0, 50.0), (19.0, 19.0, 2.4), mat_idx=4)
        add_turret_spire(bm, ox, 2.0, 51.0, 5.0, 26.0, 16.0)

    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# OBSTACLE & WORLD VISTA ASSETS (CENTERED PIVOTS, ZERO FLOATING!)
# ==============================================================================
def build_sky_pulley_lift(col, mats):
    """
    Two-mesh vertical pulley lift (Frame + Platform) with top flush at Z_bl=0.00!
    Logically grounded timber-and-stone pulley towers + brass wheels + ropes for Act 1 elevation climbs.
    """
    name = "Ch4V2_SkyPulleyLift"
    root = create_empty(name, col)

    bm_f = bmesh.new()
    for sx in (-1.0, 1.0):
        px = sx * 4.55
        # Sturdy stone footing & tall cedar pulley mast
        add_box(bm_f, (px, 0.0, -0.8), (1.35, 1.55, 1.8), mat_idx=1)
        add_box(bm_f, (px, 0.0, 2.7), (0.85, 0.95, 5.8), mat_idx=15)
        # Brass pulley wheel at top of each mast
        add_prism(bm_f, (px, 0.0, 5.8), 0.72, 0.72, 0.35, segs=10, mat_idx=7, rot_euler=(math.radians(90), 0, 0))
        # Vertical guide rope from crossbeam down to platform track
        add_prism(bm_f, (px - sx * 0.45, 0.0, 2.8), 0.08, 0.08, 5.8, segs=6, mat_idx=12)
    # Overhead pulley crossbeam + lantern crest
    add_box(bm_f, (0.0, 0.0, 5.9), (10.4, 0.9, 0.75), mat_idx=15)
    add_box(bm_f, (0.0, 0.0, 6.45), (1.4, 1.1, 0.45), mat_idx=7)
    finalize(bm_f, f"{name}_Frame", mat_list_all(mats), col, parent=root)

    bm_p = bmesh.new()
    # Solid 8x8m timber-brass lift deck with top flush at Z_bl=0.00!
    add_box(bm_p, (0.0, 0.0, -0.42), (8.0, 8.0, 0.84), mat_idx=15)
    add_box(bm_p, (0.0, 0.0, 0.015), (6.4, 6.4, 0.03), mat_idx=16)
    add_box(bm_p, (0.0, 0.0, 0.032), (1.8, 1.8, 0.03), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_box(bm_p, (sx * 3.7, sy * 3.7, 0.38), (0.55, 0.55, 0.76), mat_idx=7)
    finalize(bm_p, f"{name}_Platform", mat_list_all(mats), col, parent=root)
    return root


def build_coop_sliding_bridge(col, mats, name, is_castle=False):
    """
    Five-mesh low-profile Co-Op Horizontal Twin-Leaf Sliding Bridge (ZERO tall pillars / ZERO view-blocking!):
    - _RailsBase: Grounded under-deck transverse brass slide rails (X: -8.2..+8.2) + symmetric pad collars at Y=±7.35m.
    - _LeafL / _LeafR: Twin 4.3x12.0m half-decks flush at Z_bl=0.00 that glide smoothly outward ±3.65m along brass rails!
    - _PadEntry / _PadExit: Symmetric beveled brass-and-glow co-op pressure pads at Y=±7.35m (max height +0.18m!).
    """
    root = create_empty(name, col)
    m_main = 0 if is_castle else 15
    m_trim = 8 if is_castle else 16
    m_sub  = 2 if is_castle else 1

    # 1. Grounded transverse brass guide rails underneath leaves + symmetric pad collars at Y=±7.35
    bm_b = bmesh.new()
    for sy in (-1.0, 1.0):
        ry = sy * 5.65
        # Wide under-deck stone/timber rail housing + gleaming brass slide track spanning X=-8.2..+8.2!
        add_box(bm_b, (0.0, ry, -0.92), (16.4, 0.92, 0.56), mat_idx=m_sub)
        add_box(bm_b, (0.0, ry, -0.58), (16.2, 0.42, 0.16), mat_idx=7)
        for sx in (-1.0, 1.0):
            # Brass end-stop bumpers at outer ends of slide rails
            add_box(bm_b, (sx * 8.15, ry, -0.45), (0.36, 1.05, 0.72), mat_idx=7)
        # Grounded pressure pad collar at Y=±7.35 (sunk to Z=-0.45 so it NEVER floats on sloped spans!)
        py = sy * 7.35
        add_box(bm_b, (0.0, py, -0.18), (2.75, 2.75, 0.54), mat_idx=m_sub)
        add_box(bm_b, (0.0, py, 0.08),  (2.55, 2.55, 0.08), mat_idx=7)
        # Brass energy conduit connecting pad collar to rail beam (visualizes cause & effect!)
        add_box(bm_b, (0.0, sy * 6.45, 0.04), (0.48, 1.35, 0.06), mat_idx=7)
    finalize(bm_b, f"{name}_RailsBase", mat_list_all(mats), col, parent=root)

    # 2 & 3. Mirror-symmetric Left & Right Sliding Half-Decks (each 4.3m wide x 12.0m long, top flush at Z=0.00!)
    for side_name, sx in (("LeafL", -1.0), ("LeafR", 1.0)):
        bm_d = bmesh.new()
        cx = sx * 2.15
        # Solid main slab flush at Z_bl=0.00
        add_box(bm_d, (cx, 0.0, -0.34), (4.30, 12.0, 0.68), mat_idx=m_main)
        # Decorative inlay stripe
        add_box(bm_d, (cx, 0.0, 0.014), (2.50, 11.4, 0.028), mat_idx=m_trim)
        # Crisp low brass center-seam trim along inner locking edge (X ≈ 0)
        add_box(bm_d, (sx * 0.12, 0.0, 0.022), (0.22, 11.9, 0.044), mat_idx=7)
        # Low outer safety curb (only 0.22m tall -> ZERO sightline obstruction!)
        add_box(bm_d, (sx * 4.08, 0.0, 0.10), (0.44, 12.0, 0.24), mat_idx=7 if is_castle else m_sub)
        # Under-deck brass slide shoes riding cleanly on the transverse rails at Y=±5.65!
        for sy in (-1.0, 1.0):
            add_box(bm_d, (cx, sy * 5.65, -0.58), (3.6, 0.62, 0.22), mat_idx=7)
        finalize(bm_d, f"{name}_{side_name}", mat_list_all(mats), col, parent=root)

    # 4 & 5. Symmetric Entry & Exit Co-Op Pressure Pads (top at Z=+0.17m, depresses cleanly -0.08m!)
    for pad_name, py in (("PadEntry", -7.35), ("PadExit", +7.35)):
        bm_p = bmesh.new()
        add_box(bm_p, (0.0, 0.0, 0.08), (2.15, 2.15, 0.16), mat_idx=m_main)
        add_box(bm_p, (0.0, 0.0, 0.165), (1.72, 1.72, 0.04), mat_idx=7)
        add_box(bm_p, (0.0, 0.0, 0.185), (1.05, 1.05, 0.03), mat_idx=14, rot_euler=(0, 0, math.radians(45)))
        pad_obj = finalize(bm_p, f"{name}_{pad_name}", mat_list_all(mats), col, parent=root)
        pad_obj.location = (0.0, py, 0.0)

    return root


def build_castle_piston_pusher(col, mats):
    """
    Two-mesh castle wall piston pusher (Housing grounded along bridge edge + Ram sliding cleanly along +X_local)!
    Housing is seated down to Z=-2.4m so it NEVER floats on sloped castle viaducts!
    """
    name = "Ch4V2_CastlePistonPusher"
    root = create_empty(name, col)

    bm_h = bmesh.new()
    # Solid stone bastion housing sitting flush outside bridge parapet (X_local <= 0)
    add_box(bm_h, (-1.6, 0.0, 0.6), (3.2, 4.4, 6.0), mat_idx=0)
    add_box(bm_h, (-1.6, 0.0, -2.5), (3.5, 4.7, 1.2), mat_idx=2)
    add_box(bm_h, (-1.6, 0.0, 3.75), (3.6, 4.8, 0.48), mat_idx=7)
    # Warning signal crystal on top of bastion housing
    add_octa(bm_h, (-1.6, 0.0, 4.65), 0.75, 0.95, mat_idx=14)
    # Recessed brass mouth opening facing +X_local (into bridge lane)
    add_box(bm_h, (0.02, 0.0, 1.45), (0.28, 3.6, 2.4), mat_idx=2)
    finalize(bm_h, f"{name}_Housing", mat_list_all(mats), col, parent=root)

    bm_r = bmesh.new()
    # Ram block retracted inside housing (front face at X_local=0.25, slides out +5.8m along +X_local!)
    add_box(bm_r, (-2.6, 0.0, 0.0), (5.6, 3.1, 1.85), mat_idx=1)
    add_box(bm_r, (0.12, 0.0, 0.0), (0.55, 3.35, 2.05), mat_idx=7)
    add_box(bm_r, (0.42, 0.0, 0.0), (0.22, 1.25, 1.25), mat_idx=9, rot_euler=(math.radians(45), 0, 0))
    ram_obj = finalize(bm_r, f"{name}_Ram", mat_list_all(mats), col, parent=root)
    ram_obj.location = (0.0, 0.0, 1.45)
    return root


def build_rotating_gear_disk(col, mats):
    """6.2m radius interlocking clockwork gear disk with 1 low brass hop-bar (0.42m high) across top!"""
    name = "Ch4V2_RotatingGear_Disk"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_prism(bm, (0, 0, -0.55), 6.1, 6.1, 1.1, segs=16, mat_idx=0)
    add_prism(bm, (0, 0, 0.02), 4.2, 4.2, 0.06, segs=16, mat_idx=1)
    add_prism(bm, (0, 0, 0.06), 1.35, 1.35, 0.14, segs=8, mat_idx=9)
    for i in range(12):
        a = math.radians(i * 30.0)
        add_box(bm, (math.cos(a) * 6.45, math.sin(a) * 6.45, -0.45), (1.5, 1.3, 0.92), mat_idx=7, rot_euler=(0, 0, a))
    # Low brass clockwork sweeper rib (height 0.42m -> easy, fun hop for Olly & Poly!)
    add_box(bm, (0.0, 0.0, 0.24), (11.2, 0.42, 0.42), mat_idx=7)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_watchtower_islet(col, mats, name, rng, tall=True):
    root = create_empty(name, col)
    bm = bmesh.new()
    rx = 9.2 if tall else 7.5
    depth = 34.0 if tall else 26.0
    add_stalactite_cone(bm, (0, 0), 0.0, rx, rx, depth, rng, segs=9, rings=4)
    add_box(bm, (0, 0, 0.9), (rx * 1.65, rx * 1.65, 1.8), mat_idx=4)
    add_perimeter_parapets(bm, rx * 1.55, rx * 1.55, top_z=1.8, door_s=False, door_n=False, corner_towers=False)
    add_turret_spire(bm, 0.0, 0.0, 1.8, 3.5 if tall else 2.7, 14.0 if tall else 9.5, 8.5 if tall else 6.0)
    add_box(bm, (0.0, -rx * 0.85, 0.6), (2.8, 1.8, 1.2), mat_idx=2)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_cloud_cluster(col, mats, rng):
    name = "Ch4V2_CloudCluster_LowPoly"
    root = create_empty(name, col)
    bm = bmesh.new()
    puffs = [(0, 0, 0, 3.4, 1.6), (-3.0, 0.6, -0.3, 2.4, 1.2), (3.1, -0.4, -0.2, 2.5, 1.3),
             (-1.2, -1.7, -0.4, 1.9, 1.0), (1.4, 1.6, -0.3, 2.0, 1.0)]
    for x, y, z, rxy, rz in puffs:
        add_octa(bm, (x, y, z), rxy, rz, mat_idx=13)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_lantern_post(col, mats):
    name = "Ch4V2_SkyLantern_Post"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.28), (0.85, 0.85, 0.56), mat_idx=1)
    add_prism(bm, (0, 0, 1.9), 0.22, 0.18, 2.8, segs=6, mat_idx=2)
    add_box(bm, (0, 0, 3.45), (0.62, 0.62, 0.78), mat_idx=14)
    add_prism(bm, (0, 0, 4.08), 0.52, 0.05, 0.52, segs=4, mat_idx=6)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_banner(col, mats):
    name = "Ch4V2_SkyBanner_RoyalBlue"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_prism(bm, (0, 0, 2.6), 0.14, 0.10, 5.2, segs=6, mat_idx=15)
    add_octa(bm, (0, 0, 5.35), 0.26, 0.34, mat_idx=7)
    add_box(bm, (0.95, 0, 4.25), (1.85, 0.08, 1.45), mat_idx=8)
    add_box(bm, (0.95, 0, 4.25), (0.58, 0.12, 0.58), mat_idx=7, rot_euler=(0, math.radians(45), 0))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_npc_royal_hat(col, mats):
    """Royal Blue & Brass Gold Castle Guardian/Architect Crown-Cap (bottom flush at Z_bl=0.0)."""
    name = "Ch4V2_NPC_RoyalHat"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Brass crown band + brim ring
    add_prism(bm, (0, 0, 0.08), 0.44, 0.42, 0.16, segs=8, mat_idx=7)
    # Royal blue velvet cap crown
    add_prism(bm, (0, 0, 0.28), 0.38, 0.30, 0.28, segs=8, mat_idx=8)
    # Four small golden crown spires around rim
    for i in range(4):
        a = math.radians(i * 90.0)
        add_prism(bm, (math.cos(a) * 0.36, math.sin(a) * 0.36, 0.28), 0.09, 0.02, 0.24, segs=4, mat_idx=7)
    # Glowing cyan royal gem on front (-Y_bl maps to +Z_unity after 180° Y)
    add_octa(bm, (0, 0.41, 0.20), 0.11, 0.13, mat_idx=9)
    # Top brass finial
    add_octa(bm, (0, 0, 0.48), 0.10, 0.12, mat_idx=7)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_royal_board_crown_crest(col, mats):
    """Castle Marble & Brass Pediment Crest fitting cleanly atop 7.9m Chalkboard frames (bottom at Z_bl=0.0)."""
    name = "Ch4V2_RoyalBoard_CrownCrest"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Wide marble cornice molding across top of frame
    add_box(bm, (0, 0, 0.14), (8.2, 0.52, 0.28), mat_idx=0)
    add_box(bm, (0, 0, 0.34), (7.6, 0.44, 0.16), mat_idx=7)
    # Central raised royal pediment & shield emblem
    add_box(bm, (0, 0, 0.68), (2.4, 0.46, 0.65), mat_idx=0)
    add_box(bm, (0, 0, 1.08), (1.7, 0.48, 0.24), mat_idx=7)
    add_box(bm, (0, 0.24, 0.72), (0.68, 0.12, 0.68), mat_idx=8, rot_euler=(0, math.radians(45), 0))
    add_box(bm, (0, 0.30, 0.72), (0.34, 0.10, 0.34), mat_idx=9, rot_euler=(0, math.radians(45), 0))
    # Twin golden corner finials at left/right ends
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 3.85, 0, 0.56), (0.48, 0.48, 0.56), mat_idx=0)
        add_octa(bm, (sx * 3.85, 0, 1.04), 0.28, 0.36, mat_idx=7)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_royal_stone_flower_urn(col, mats):
    """Castle Marble Planter Urn with brass rim, lush faceted greenery & royal blue/gold blossoms (base at Z_bl=0.0)."""
    name = "Ch4V2_RoyalStone_FlowerUrn"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Stepped marble base & octagonal stone urn
    add_box(bm, (0, 0, 0.16), (1.75, 1.75, 0.32), mat_idx=1)
    add_prism(bm, (0, 0, 0.76), 0.62, 0.88, 0.92, segs=8, mat_idx=0)
    add_prism(bm, (0, 0, 1.28), 0.94, 0.94, 0.16, segs=8, mat_idx=7)
    # Lush topiary bush & blossoms
    add_octa(bm, (0, 0, 1.85), 0.88, 0.72, mat_idx=4)
    add_octa(bm, (0, 0, 2.38), 0.56, 0.46, mat_idx=5)
    for i in range(5):
        a = math.radians(i * 72.0 + 18.0)
        add_octa(bm, (math.cos(a) * 0.55, math.sin(a) * 0.55, 1.92), 0.18, 0.18, mat_idx=9 if i % 2 == 0 else 14)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def _add_segmented_pennant_cloth(bm, x0, x1, z_mid, h0, h1, thickness, segs, mat_main, mat_trim=7):
    """Builds a smooth multi-segment tapered cloth banner stitched cleanly at X=x0 -> X=x1 so wind waves smoothly!"""
    dx = (x1 - x0) / segs
    for i in range(segs):
        t0 = i / segs
        t1 = (i + 1) / segs
        tm = 0.5 * (t0 + t1)
        cx = x0 + (i + 0.5) * dx
        h = h0 + (h1 - h0) * tm
        # Slight organic wave pre-curve only near free tip
        add_box(bm, (cx, 0.0, z_mid), (dx * 1.02, thickness, h), mat_idx=mat_main)
        if i < segs - 1:
            # Thin golden hem stripe along top & bottom edges
            add_box(bm, (cx, 0.0, z_mid + h * 0.46), (dx * 1.02, thickness * 1.25, h * 0.10), mat_idx=mat_trim)
            add_box(bm, (cx, 0.0, z_mid - h * 0.46), (dx * 1.02, thickness * 1.25, h * 0.10), mat_idx=mat_trim)


def build_castle_spire_pennant(col, mats):
    """Two-mesh spire peak flag: rigid brass mast (_Pole) + 5-segment fluttering swallowtail pennant (_Cloth) pinned at X=0!"""
    name = "Ch4V2_CastleSpire_Pennant"
    root = create_empty(name, col)

    bm_p = bmesh.new()
    add_prism(bm_p, (0, 0, 2.2), 0.14, 0.08, 4.4, segs=6, mat_idx=7)
    add_octa(bm_p, (0, 0, 4.55), 0.24, 0.36, mat_idx=7)
    finalize(bm_p, f"{name}_Pole", mat_list_all(mats), col, parent=root)

    bm_c = bmesh.new()
    # 5-segment royal pennant stitched right onto the mast at X=0.0 -> streams to X=+5.4m!
    _add_segmented_pennant_cloth(bm_c, 0.05, 5.45, z_mid=3.35, h0=1.55, h1=0.34, thickness=0.10, segs=5, mat_main=8, mat_trim=7)
    finalize(bm_c, f"{name}_Cloth", mat_list_all(mats), col, parent=root)
    return root


def build_royal_road_pennant(col, mats):
    """Two-mesh Ch3-inspired roadside castle pennant: marble plinth & lance pole (_Pole) + 4-segment fluttering cloth (_Cloth)."""
    name = "Ch4V2_RoyalRoad_Pennant"
    root = create_empty(name, col)

    bm_p = bmesh.new()
    add_box(bm_p, (0, 0, 0.25), (0.95, 0.95, 0.50), mat_idx=0)
    add_box(bm_p, (0, 0, 0.56), (0.76, 0.76, 0.16), mat_idx=7)
    add_prism(bm_p, (0, 0, 2.9), 0.12, 0.08, 4.7, segs=6, mat_idx=15)
    add_octa(bm_p, (0, 0, 5.42), 0.22, 0.34, mat_idx=7)
    finalize(bm_p, f"{name}_Pole", mat_list_all(mats), col, parent=root)

    bm_c = bmesh.new()
    _add_segmented_pennant_cloth(bm_c, 0.04, 2.75, z_mid=4.30, h0=1.18, h1=0.26, thickness=0.07, segs=4, mat_main=8, mat_trim=7)
    finalize(bm_c, f"{name}_Cloth", mat_list_all(mats), col, parent=root)
    return root


def build_royal_hanging_banner(col, mats):
    """Two-mesh tall ceremonial hanging banner: rigid post+crossbar (_Pole) + 4-segment vertical hanging tapestry (_Cloth) pinned at Z=4.85!"""
    name = "Ch4V2_RoyalHanging_Banner"
    root = create_empty(name, col)

    bm_p = bmesh.new()
    add_box(bm_p, (0, 0, 0.30), (1.05, 1.05, 0.60), mat_idx=0)
    add_box(bm_p, (0, 0, 0.66), (0.85, 0.85, 0.16), mat_idx=7)
    add_prism(bm_p, (0, 0, 3.05), 0.14, 0.11, 4.9, segs=6, mat_idx=15)
    add_octa(bm_p, (0, 0, 5.68), 0.26, 0.36, mat_idx=7)
    # Horizontal brass crossbar projecting along +X_bl from X=0..2.15 at Z=4.95
    add_prism(bm_p, (1.08, 0, 4.95), 0.09, 0.09, 2.25, segs=6, mat_idx=7, rot_euler=(0, math.radians(90), 0))
    add_octa(bm_p, (2.25, 0, 4.95), 0.16, 0.16, mat_idx=7)
    finalize(bm_p, f"{name}_Pole", mat_list_all(mats), col, parent=root)

    bm_c = bmesh.new()
    # 4 vertical cloth segments hanging down from crossbar Z=4.90 -> Z=1.85 (pinned cleanly at top Z=4.90!)
    z_top, z_bot, segs = 4.90, 1.95, 4
    dz = (z_top - z_bot) / segs
    for i in range(segs):
        cz = z_top - (i + 0.5) * dz
        w = 1.68 if i < segs - 1 else 1.25
        add_box(bm_c, (1.12, 0.0, cz), (w, 0.08, dz * 1.02), mat_idx=8)
        if i == 1:
            # Central golden crest diamond stitched on cloth
            add_box(bm_c, (1.12, 0.0, cz), (0.58, 0.12, 0.58), mat_idx=7, rot_euler=(0, math.radians(45), 0))
        if i == segs - 1:
            add_box(bm_c, (1.12, 0.0, z_bot + 0.08), (1.30, 0.10, 0.14), mat_idx=7)
    finalize(bm_c, f"{name}_Cloth", mat_list_all(mats), col, parent=root)
    return root


def build_hanging_sky_vines(col, mats):
    """Cascading multi-strand cliff ivy & golden blossoms pinned at cliff lip Z_bl=0.0 hanging down to -5.8m."""
    name = "Ch4V2_Hanging_SkyVines"
    root = create_empty(name, col)
    bm = bmesh.new()
    strands = [(-1.35, 0.05, 4.2), (-0.65, -0.08, 5.6), (0.10, 0.06, 4.8), (0.85, -0.05, 5.8), (1.45, 0.04, 3.8)]
    for sx, sy, length in strands:
        segs = 4
        dz = length / segs
        for i in range(segs):
            cz = -(i + 0.5) * dz
            w = 0.44 - i * 0.06
            add_octa(bm, (sx + (i % 2) * 0.08, sy, cz), w, dz * 0.58, mat_idx=4 if i % 2 == 0 else 5)
            if i == 1 or i == 2:
                add_octa(bm, (sx + 0.12, sy - 0.18, cz), 0.14, 0.14, mat_idx=18 if i == 1 else 14)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_shrub_flowers(col, mats):
    """Lush low-poly flowering meadow bush rooted at Z_bl=0.0 with golden & warm-orange wildflower blooms."""
    name = "Ch4V2_SkyShrub_Flowers"
    root = create_empty(name, col)
    bm = bmesh.new()
    add_octa(bm, (0.0, 0.0, 0.62), 1.15, 0.72, mat_idx=4)
    add_octa(bm, (0.78, 0.32, 0.46), 0.78, 0.54, mat_idx=5)
    add_octa(bm, (-0.72, -0.28, 0.48), 0.82, 0.56, mat_idx=5)
    add_octa(bm, (0.12, -0.58, 0.42), 0.68, 0.48, mat_idx=4)
    blooms = [(0.35, 0.52, 0.92, 18), (-0.42, 0.35, 0.88, 14), (0.85, 0.18, 0.72, 14),
              (-0.75, -0.15, 0.70, 18), (0.08, -0.52, 0.68, 18)]
    for bx, by, bz, mi in blooms:
        add_octa(bm, (bx, by, bz), 0.17, 0.15, mat_idx=mi)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_grass_tuft_cluster(col, mats):
    """Stylized low-poly wild grass & fern blades cluster rooted cleanly at Z_bl=0.0."""
    name = "Ch4V2_GrassTuft_Cluster"
    root = create_empty(name, col)
    bm = bmesh.new()
    blades = [
        (0.0, 0.0, 0.55, 0.24, 1.05, 8, 12),
        (0.38, 0.22, 0.46, 0.22, 0.88, -18, 22),
        (-0.36, 0.25, 0.48, 0.22, 0.92, 20, -18),
        (0.28, -0.35, 0.44, 0.20, 0.84, -22, -16),
        (-0.32, -0.30, 0.42, 0.20, 0.80, 16, 20),
        (0.62, -0.05, 0.36, 0.18, 0.70, -26, 8),
        (-0.58, 0.02, 0.38, 0.18, 0.74, 24, -10),
    ]
    for i, (bx, by, bz, bw, bh, rx, ry) in enumerate(blades):
        add_prism(bm, (bx, by, bz), bw, 0.03, bh, segs=4, mat_idx=4 if i % 2 == 0 else 5,
                  rot_euler=(math.radians(rx), math.radians(ry), math.radians(i * 51)))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_castle_props_cluster(col, mats):
    """Storytelling castle courtyard prop group: oak barrels with brass bands + royal scroll crate + marble bench."""
    name = "Ch4V2_CastleProps_Cluster"
    root = create_empty(name, col)
    bm = bmesh.new()
    # Two oak supply barrels with brass bands
    for bx, by, bh in [(-0.85, 0.35, 1.25), (-0.15, 0.85, 1.05)]:
        add_prism(bm, (bx, by, bh * 0.5), 0.44, 0.42, bh, segs=8, mat_idx=15)
        add_prism(bm, (bx, by, bh * 0.25), 0.46, 0.46, 0.10, segs=8, mat_idx=7)
        add_prism(bm, (bx, by, bh * 0.75), 0.46, 0.46, 0.10, segs=8, mat_idx=7)
    # Royal supply crate with blue-gold crest seal
    add_box(bm, (0.75, 0.25, 0.55), (1.15, 1.15, 1.10), mat_idx=15)
    add_box(bm, (0.75, 0.25, 1.14), (1.22, 1.22, 0.10), mat_idx=7)
    add_box(bm, (0.75, -0.34, 0.58), (0.48, 0.08, 0.48), mat_idx=8, rot_euler=(0, math.radians(45), 0))
    # Low sculpted marble courtyard bench beside barrels
    add_box(bm, (0.0, -0.95, 0.52), (2.2, 0.68, 0.18), mat_idx=0)
    add_box(bm, (-0.82, -0.95, 0.24), (0.28, 0.56, 0.48), mat_idx=1)
    add_box(bm, ( 0.82, -0.95, 0.24), (0.28, 0.56, 0.48), mat_idx=1)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_world_below_vista(col, mats, rng):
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
    for ix, iy, sx, sy, sh in islands:
        ryaw = rng.uniform(0.0, math.tau)
        r_max = max(sx, sy) * 0.50
        add_prism(bm, (ix, iy, 0.8), r_max * 1.07, r_max * 0.99, 1.8, segs=11, mat_idx=12)
        add_prism(bm, (ix, iy, 2.3), r_max * 0.97, r_max * 0.84, 3.6, segs=11, mat_idx=4)
        lx = ix + math.cos(ryaw) * r_max * 0.48
        ly = iy + math.sin(ryaw) * r_max * 0.36
        lr = r_max * rng.uniform(0.45, 0.62)
        add_prism(bm, (lx, ly, 0.8), lr * 1.06, lr * 0.98, 1.7, segs=9, mat_idx=12)
        add_prism(bm, (lx, ly, 2.1), lr * 0.96, lr * 0.80, 3.1, segs=9, mat_idx=4)
        for _ in range(6):
            px = ix + rng.uniform(-sx * 0.28, sx * 0.28)
            py = iy + rng.uniform(-sy * 0.28, sy * 0.28)
            pr = rng.uniform(12.0, 28.0)
            ph = rng.uniform(sh * 0.5, sh * 1.25)
            add_prism(bm, (px, py, 3.5 + ph * 0.45), pr, pr * 0.22, ph, segs=7, mat_idx=5 if rng.random() < 0.65 else 4)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# AUDIT & FBX EXPORT
# ==============================================================================
def audit_and_export(root_obj, export_dir):
    os.makedirs(export_dir, exist_ok=True)
    meshes = [o for o in root_obj.children_recursive if o.type == 'MESH']
    tris = loose = smooth = missing = 0
    for mo in meshes:
        me = mo.data
        me.calc_loop_triangles()
        tris += len(me.loop_triangles)
        used = {vi for p in me.polygons for vi in p.vertices}
        loose += max(0, len(me.vertices) - len(used))
        smooth += sum(1 for p in me.polygons if p.use_smooth)
        if len(me.materials) == 0:
            missing += 1
    print(f"[V2 AUDIT] {root_obj.name}: meshes={len(meshes)} tris={tris} loose={loose} smooth={smooth} missing={missing}")
    assert loose == 0 and smooth == 0 and missing == 0, f"Audit failed for {root_obj.name}!"

    bpy.ops.object.select_all(action='DESELECT')
    root_obj.select_set(True)
    for c in root_obj.children_recursive:
        c.select_set(True)
    bpy.context.view_layer.objects.active = root_obj

    fbx_path = os.path.join(export_dir, f"{root_obj.name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,
        object_types={'EMPTY', 'MESH'},
        mesh_smooth_type='FACE',
        path_mode='AUTO',
        embed_textures=False,
    )
    return fbx_path


# ==============================================================================
# FULL STAGING ASSEMBLER (IN BLENDER FOR COMPLETE VISUAL REVIEW!)
# ==============================================================================
def instance_copy(src_root, col, name, loc=(0, 0, 0), rot_deg=(0, 0, 0), scale=(1, 1, 1)):
    dup = bpy.data.objects.new(name, None)
    dup.location = loc
    dup.rotation_euler = tuple(math.radians(a) for a in rot_deg)
    dup.scale = scale
    col.objects.link(dup)
    for ch in src_root.children:
        c = ch.copy()
        c.data = ch.data
        c.parent = dup
        col.objects.link(c)
    return dup


def place_bridge_between(src_bridge, col, name, p0, p1, width_scale=1.0):
    v0, v1 = Vector(p0), Vector(p1)
    mid = 0.5 * (v0 + v1)
    d = v1 - v0
    horiz = math.hypot(d.x, d.y)
    length = d.length
    # Bridge asset runs along +Y locally!
    yaw = math.atan2(-d.x, d.y)
    pitch = math.atan2(d.z, max(0.01, horiz))
    return instance_copy(
        src_bridge, col, name,
        loc=(mid.x, mid.y, mid.z),
        rot_deg=(math.degrees(pitch), 0.0, math.degrees(yaw)),
        scale=(width_scale, length / 20.0, 1.0)
    )


def add_staging_waterfall(col, mats, name, top_xyz, width=3.8, yaw_deg=0.0):
    h = max(20.0, top_xyz[2] - (-125.0))
    bm = bmesh.new()
    add_box(bm, (0, 0, 0), (width, 0.25, h), mat_idx=10)
    obj = finalize(bm, name, mat_list_all(mats), col)
    obj.location = (top_xyz[0], top_xyz[1], top_xyz[2] - h * 0.5)
    obj.rotation_euler = (0.0, 0.0, math.radians(yaw_deg))


def add_staging_placeholder(col, mats, name, loc, size, mat_idx):
    bm = bmesh.new()
    add_box(bm, (0, 0, 0), size, mat_idx=mat_idx)
    obj = finalize(bm, name, mat_list_all(mats), col)
    obj.location = loc


def assemble_full_staging(col, kits, mats, rng):
    """Builds the ENTIRE ~950m winding world inside Blender so every single turn, prop, and sightline can be audited!"""
    # 0. World Below Vista at Z=-125
    instance_copy(kits["vista"], col, "Stage_WorldBelow", loc=(0, 0, -125))

    # =========================================================================
    # ACT 1: NATURAL FLOATING SKY-HIGHLANDS (Arrival -> Adv 0 -> Phase 1)
    # =========================================================================
    instance_copy(kits["arr_nat"], col, "Stage_Arrival", loc=(-38, -130, 0))
    # Natural trees & rocks framing Arrival Meadow
    for tx, ty, sc, is_pine in [(-49, -138, 1.2, True), (-27, -139, 1.1, False), (-49, -122, 1.0, False), (-27, -122, 1.15, True)]:
        instance_copy(kits["pine" if is_pine else "birch"], col, f"ArrTree_{tx}_{ty}", loc=(tx, ty, 0), scale=(sc, sc, sc))
    instance_copy(kits["rocks"], col, "ArrRocks_1", loc=(-46, -132, 0))

    # Adv 0: L-Turn (+Y -> +X -> +Y) with SkyPulleyLift (x2) + Wooden DrawbridgeFlap (x2)
    place_bridge_between(kits["nat_bridge"], col, "Adv0_Br_A", (-38, -117, 0.0), (-38, -93, 0.5))
    instance_copy(kits["wood_flap"], col, "Adv0_WoodDrawbridge_1", loc=(-38, -87, 0.5))
    place_bridge_between(kits["nat_bridge"], col, "Adv0_Br_B", (-38, -81, 0.5), (-38, -64, 1.0))

    # Corner C0 (-38, -56, 1.0)
    instance_copy(kits["corner_nat"], col, "Adv0_Corner_C0", loc=(-38, -56, 1.0))
    instance_copy(kits["birch"], col, "C0_Tree", loc=(-44, -50, 1.0), scale=(1.2, 1.2, 1.2))
    instance_copy(kits["rocks"], col, "C0_Rock", loc=(-44, -61, 1.0))

    # East Leg (+X): SkyPulleyLift #1 (Y: 1.0 -> 4.5, gap 0m!) -> Mid Hub -> Wood Drawbridge #2 -> Corner C1
    instance_copy(kits["pulley_lift"], col, "Adv0_PulleyLift_1", loc=(-26, -56, 1.0), rot_deg=(0, 0, -90))
    place_bridge_between(kits["nat_bridge"], col, "Adv0_Br_East1", (-22, -56, 4.5), (-6, -56, 4.5))
    instance_copy(kits["corner_nat"], col, "Adv0_MidHub", loc=(2, -56, 4.5))
    instance_copy(kits["pine"], col, "MidHub_Pine", loc=(2, -62, 4.5), scale=(1.25, 1.25, 1.25))
    instance_copy(kits["wood_flap"], col, "Adv0_WoodDrawbridge_2", loc=(16, -56, 4.5), rot_deg=(0, 0, -90))
    place_bridge_between(kits["nat_bridge"], col, "Adv0_Br_East2", (22, -56, 4.5), (34, -56, 4.5))

    # Corner C1 (+42, -56, 4.5) -> North Leg -> SkyPulleyLift #2 (Y: 4.5 -> 8.0) -> Phase 1!
    instance_copy(kits["corner_nat"], col, "Adv0_Corner_C1", loc=(42, -56, 4.5))
    instance_copy(kits["pine"], col, "C1_Pine", loc=(48, -61, 4.5), scale=(1.15, 1.15, 1.15))
    place_bridge_between(kits["nat_bridge"], col, "Adv0_Br_North1", (42, -48, 4.5), (42, -29, 4.5))
    instance_copy(kits["pulley_lift"], col, "Adv0_PulleyLift_2", loc=(42, -25, 4.5))
    place_bridge_between(kits["nat_bridge"], col, "Adv0_Br_North2", (42, -21, 8.0), (42, -11, 8.0))

    # Phase 1: Natural Floating Sky-Farm (+47.5, +12, +8.0; entry/exit at X=+42!)
    instance_copy(kits["ph1_nat"], col, "Stage_Phase1_Under", loc=(47.5, 12, 8.0))
    add_staging_placeholder(col, mats, "Stage_Phase1_MeadowTop", (47.5, 12, 7.5), (71.0, 46.0, 1.0), 4)
    for tx, ty in [(18, -6), (18, 28), (78, -6), (78, 28), (64, 30)]:
        instance_copy(kits["pine" if (tx + ty) % 3 == 0 else "birch"], col, f"P1_Tree_{tx}_{ty}", loc=(tx, ty, 8.0), scale=(1.2, 1.2, 1.2))

    # =========================================================================
    # ACT 2: TRANSITION INTO OUTER CASTLE PRECINCT (Adv 1 -> Phase 2 -> Adv 2)
    # =========================================================================
    place_bridge_between(kits["castle_bridge"], col, "Adv1_Br_Entry", (42, 35, 8.0), (42, 59, 10.0))
    instance_copy(kits["corner_c2"], col, "Adv1_Corner_C2", loc=(42, 68, 10.0))
    instance_copy(kits["entry_gate"], col, "Adv1_GRAND_CASTLE_GATE", loc=(42, 60.5, 10.0))

    # West Aqueduct Leg (-X: +33 -> -39 at Y=+68) with 2x CastlePistonPusher + Gazebo H1 + Castle Drawbridge #1!
    place_bridge_between(kits["castle_bridge"], col, "Adv1_Aq_1", (33, 68, 10.0), (6, 68, 12.5), width_scale=1.06)
    instance_copy(kits["piston"], col, "Adv1_Piston_1", loc=(24, 72.8, 10.8), rot_deg=(0, 0, -90))
    instance_copy(kits["piston"], col, "Adv1_Piston_2", loc=(14, 63.2, 11.7), rot_deg=(0, 0, 90))
    instance_copy(kits["gazebo"], col, "Adv1_RoyalHub_H1", loc=(-3, 68, 12.5))
    instance_copy(kits["castle_flap"], col, "Adv1_CastleDrawbridge_1", loc=(-18, 68, 12.5), rot_deg=(0, 0, 90))
    place_bridge_between(kits["castle_bridge"], col, "Adv1_Aq_2", (-24, 68, 12.5), (-39, 68, 15.0), width_scale=1.06)

    # Corner Bastion C3 (-48, +68, +15.0) -> North Castle Viaduct with 2x CastlePistonPusher + Castle Drawbridge #2!
    instance_copy(kits["corner_c3"], col, "Adv1_Corner_C3", loc=(-48, 68, 15.0))
    place_bridge_between(kits["castle_bridge"], col, "Adv1_Viaduct_N1", (-48, 77, 15.0), (-48, 106, 18.0), width_scale=1.06)
    instance_copy(kits["piston"], col, "Adv1_Piston_3", loc=(-43.2, 87, 16.0), rot_deg=(0, 0, 180))
    instance_copy(kits["piston"], col, "Adv1_Piston_4", loc=(-52.8, 97, 17.0), rot_deg=(0, 0, 0))
    instance_copy(kits["castle_flap"], col, "Adv1_CastleDrawbridge_2", loc=(-48, 112, 18.0))
    place_bridge_between(kits["castle_bridge"], col, "Adv1_Viaduct_N2", (-48, 118, 18.0), (-48, 155, 22.0), width_scale=1.06)

    # Phase 2: Outer Castle Courtyard (-48, +178, +22.0) + CoveredBridge (-48, +201..+214)
    instance_copy(kits["ph2_castle"], col, "Stage_Phase2_Under", loc=(-48, 178, 22.0))
    add_staging_placeholder(col, mats, "Stage_Phase2_Floor", (-48, 178, 21.5), (54.0, 46.0, 1.0), 4)
    add_staging_placeholder(col, mats, "Stage_Phase2_CoveredBridge", (-48, 207.5, 22.2), (9.0, 13.0, 2.2), 15)

    # Adv 2: Smooth Sloped Approach -> FLAT Y=28m 4x Interlocking Clockwork Gears (gap <= 1.8m!) -> Curtain Wall!
    place_bridge_between(kits["castle_bridge"], col, "Adv2_Br_Start", (-48, 214, 22.0), (-48, 243, 28.0))
    instance_copy(kits["corner_c4"], col, "Adv2_Corner_C4", loc=(-48, 252, 28.0))

    # Flat East Clockwork Promenade (ALL at Z=28.0m, ZERO impossible gaps!)
    instance_copy(kits["gear"], col, "Adv2_Gear_1", loc=(-31.2, 252, 28.0))
    instance_copy(kits["gear"], col, "Adv2_Gear_2", loc=(-17.0, 252, 28.0))
    instance_copy(kits["gazebo"], col, "Adv2_RoyalGazebo_H2", loc=(0, 252, 28.0))
    instance_copy(kits["gear"], col, "Adv2_Gear_3", loc=(16.4, 252, 28.0))
    instance_copy(kits["gear"], col, "Adv2_Gear_4", loc=(30.0, 252, 28.0))
    instance_copy(kits["corner_c5"], col, "Adv2_Corner_C5", loc=(46, 252, 28.0))

    # Curtain Wall North -> C6 -> West Curtain Wall -> C7 -> Phase 3 (with 2x CastlePistonPusher!)
    place_bridge_between(kits["castle_bridge"], col, "Adv2_Curtain_N", (46, 261, 28.0), (46, 297, 33.0))
    instance_copy(kits["piston"], col, "Adv2_Piston_5", loc=(50.8, 279, 30.5), rot_deg=(0, 0, 180))
    instance_copy(kits["corner_c6"], col, "Adv2_Corner_C6", loc=(46, 306, 33.0))
    place_bridge_between(kits["castle_bridge"], col, "Adv2_Curtain_W", (37, 306, 33.0), (9, 306, 36.5))
    instance_copy(kits["piston"], col, "Adv2_Piston_6", loc=(23, 310.8, 34.7), rot_deg=(0, 0, -90))
    instance_copy(kits["corner_c7"], col, "Adv2_TurnPlaza_C7", loc=(0, 306, 36.5))
    place_bridge_between(kits["castle_bridge"], col, "Adv2_FinalApproach", (0, 315, 36.5), (0, 330, 38.0))

    # =========================================================================
    # ACT 3: GRAND FORECOURT -> ENTERING INSIDE THE SKY-CASTLE!
    # =========================================================================
    instance_copy(kits["ph3_castle"], col, "Stage_Phase3_Under", loc=(0, 358, 38.0))
    add_staging_placeholder(col, mats, "Stage_Phase3_Floor", (0, 358, 37.5), (56.0, 56.0, 1.0), 4)
    # Catapult silhouette at (3.5, 366, 38.0) aiming straight North through Gatehouse!
    add_staging_placeholder(col, mats, "Stage_Catapult_Proxy", (3.5, 366, 39.8), (4.5, 11.0, 3.6), 7)

    # PHASE 4: ROYAL GARDEN COURTYARD (X=0, Y=+456, Z=+48.0) -> GIANT TREE GARDEN (Y=+505) -> ENTERABLE MASSIVE CASTLE (Y=+582)!
    instance_copy(kits["outer_court"], col, "Stage_Phase4_RoyalGardenCourtyard", loc=(0, 456, 48.0))
    add_staging_placeholder(col, mats, "Stage_Phase4_Floor", (0, 456, 47.5), (58.0, 42.0, 1.0), 4)
    add_staging_placeholder(col, mats, "Stage_Silo_Proxy", (0.5, 458, 50.5), (5.0, 5.0, 5.0), 15)
    add_staging_placeholder(col, mats, "Stage_Vacuum_Proxy", (0.0, 468, 50.0), (4.0, 4.0, 4.0), 7)

    instance_copy(kits["tree_garden"], col, "Stage_Phase4_TreeGarden_And_Bridge", loc=(0, 505, 48.0))
    add_staging_placeholder(col, mats, "Stage_GiantTree_Floor", (0, 505, 47.5), (26.0, 26.0, 1.0), 4)
    add_staging_placeholder(col, mats, "Stage_GiantTree_Trunk", (0, 505, 51.5), (2.8, 2.8, 7.0), 15)
    add_staging_placeholder(col, mats, "Stage_GiantTree_Canopy", (0, 505, 57.0), (11.5, 11.5, 6.0), 4)

    # COLOSSAL FULLY-ENTERABLE GRAND SKY-CASTLE (Y=+540..+624, interior 76x80m, wingspan ~240m, spires Z=+256m!)
    instance_copy(kits["enterable_castle"], col, "Stage_ENTERABLE_GRAND_CASTLE", loc=(0, 582, 48.0))
    doors_inst = instance_copy(kits["gate_doors"], col, "Stage_Castle_GateDoors", loc=(0, 540, 48.0))
    # Pose twin doors gracefully SWUNG OPEN (+-64 deg) in Blender preview so you can see right into the Grand Hall!
    for ch in doors_inst.children:
        if "Door_L" in ch.name:
            ch.rotation_euler = (0.0, 0.0, math.radians(+64.0))
        elif "Door_R" in ch.name:
            ch.rotation_euler = (0.0, 0.0, math.radians(-64.0))
    # Giant Storybook proxy glowing on the Reunion Altar INSIDE the Castle (Y=+606, Z=+53.2)!
    add_staging_placeholder(col, mats, "Stage_GiantStorybook_AltarProxy", (0, 606, 53.4), (5.8, 1.6, 4.2), 14)

    # Flanking Satellite Watchtowers (ONLY from Act 2 Castle Precinct onward!)
    wt_specs = [
        (-86, 95, 22, True), (92, 110, 24, False),
        (-96, 215, 34, False), (96, 240, 38, True),
        (-74, 348, 48, True), (74, 355, 46, False),
    ]
    for i, (wx, wy, wz, tall) in enumerate(wt_specs):
        instance_copy(kits["wt_a" if tall else "wt_b"], col, f"Stage_WT_{i+1}", loc=(wx, wy, wz))
        add_staging_waterfall(col, mats, f"WF_WT_{i+1}", (wx, wy - 8.0, wz), width=2.8)

    # Vertical Sky Waterfalls across islands & 10 COLOSSAL Enterable Castle Waterfalls!
    wf_spots = [
        (-52, -130, -1, 2.8, 90), (-24, -130, -1, 2.8, 90),
        (14, 12, 7, 3.8, 90), (82, 12, 7, 3.8, 90),
        (-75, 178, 21, 3.8, 90), (-21, 178, 21, 3.8, 90),
        (-28, 358, 37, 4.0, 90), (28, 358, 37, 4.0, 90),
        (-116, 575, 98, 4.6, 0), (116, 575, 98, 4.6, 0),
        (-74, 581, 80, 5.4, 0), (74, 581, 80, 5.4, 0),
        (-42, 558, 47, 5.0, 90), (42, 558, 47, 5.0, 90),
        (-42, 604, 47, 5.0, 90), (42, 604, 47, 5.0, 90),
    ]
    for i, (wx, wy, wz, ww, wyaw) in enumerate(wf_spots):
        add_staging_waterfall(col, mats, f"WF_Main_{i+1}", (wx, wy, wz), width=ww, yaw_deg=wyaw)

    # Airy Low-Poly Clouds framing valleys (kept clear of paths!)
    cloud_spots = [
        (-12, -88, -4, 1.4), (16, -24, 2, 1.6), (-76, 20, -12, 2.8),
        (96, 30, -10, 3.0), (-92, 150, -6, 3.0), (84, 185, 6, 2.8),
        (-95, 295, 14, 3.2), (98, 315, 18, 3.0), (-115, 560, 48, 3.2), (118, 565, 52, 3.4),
    ]
    for i, (cx, cy, cz, sc) in enumerate(cloud_spots):
        instance_copy(kits["cloud"], col, f"Stage_Cloud_{i+1}", loc=(cx, cy, cz), rot_deg=(0, 0, i * 43), scale=(sc, sc, sc))


# ==============================================================================
# LIGHTING & 6 CAMERA RENDERS (CRISP SUNLIT SKY LOOK!)
# ==============================================================================
def setup_lighting_and_render(render_dir):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Punchy'
    scene.view_settings.exposure = -0.35

    world = bpy.data.worlds.new("SkyCitadelWorld")
    scene.world = world
    world.use_nodes = True
    nt = world.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputWorld")
    bg = nt.nodes.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = (0.38, 0.66, 0.94, 1.0)
    bg.inputs["Strength"].default_value = 0.85
    nt.links.new(bg.outputs["Background"], out.inputs["Surface"])

    # Golden crisp sun light
    sun_d = bpy.data.lights.new("KeySun", type='SUN')
    sun_d.energy = 3.2
    sun_d.color = (1.0, 0.95, 0.86)
    sun_o = bpy.data.objects.new("KeySun", sun_d)
    sun_o.rotation_euler = (math.radians(48), math.radians(18), math.radians(-35))
    scene.collection.objects.link(sun_o)

    # Cool sky fill light
    fill_d = bpy.data.lights.new("SkyFill", type='SUN')
    fill_d.energy = 0.75
    fill_d.color = (0.58, 0.78, 1.0)
    fill_o = bpy.data.objects.new("SkyFill", fill_d)
    fill_o.rotation_euler = (math.radians(32), math.radians(-20), math.radians(145))
    scene.collection.objects.link(fill_o)

    cam_d = bpy.data.cameras.new("PreviewCam")
    cam_d.clip_end = 3500.0
    cam_o = bpy.data.objects.new("PreviewCam", cam_d)
    scene.collection.objects.link(cam_o)
    scene.camera = cam_o

    def shoot(fname, loc, target, lens=28.0, ortho=False, ortho_scale=800.0):
        cam_o.location = loc
        direction = Vector(target) - Vector(loc)
        cam_o.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
        cam_d.type = 'ORTHO' if ortho else 'PERSP'
        if ortho:
            cam_d.ortho_scale = ortho_scale
        else:
            cam_d.lens = lens
        scene.render.filepath = os.path.join(render_dir, fname)
        bpy.ops.render.render(write_still=True)
        print(f"[V2 RENDER] {fname}")

    # 1. Top-Down Full S-Curve Blueprint (Full Arrival -> Hollow Enterable 240m Palace!)
    shoot("ch4_v2_bl_topdown_blueprint.png", (0, 260, 1080), (0, 260, 0), ortho=True, ortho_scale=1640.0)
    # 2. Act 1: Natural Floating Sky-Highlands staring at Massive 240m Castle on the Horizon!
    shoot("ch4_v2_bl_act1_natural_arrival.png", (-58, -155, 28), (6, 95, 42), lens=23.0)
    # 3. Act 3 EXTERIOR HERO: Standing in Royal Garden facing the MASSIVE 240m x 256m Enterable Castle!
    shoot("ch4_v2_bl_enterable_exterior_hero.png", (-42, 446, 68), (0, 582, 126), lens=20.0)
    # 4. Act 3 OPEN PORTAL: Standing right on the Processional Bridge peering THROUGH the open golden doors into the Grand Hall!
    shoot("ch4_v2_bl_enterable_door_open.png", (0, 518, 56), (0, 610, 64), lens=21.0)
    # 5. Act 3 INSIDE THE MASSIVE CASTLE: Grand Cathedral Nave (76x80m, 44m walls, 4 Chapter banners, vaulted skylight, stairs & Altar!)
    shoot("ch4_v2_bl_enterable_interior_nave.png", (-24, 548, 66), (4, 612, 66), lens=19.0)
    # 6. Act 3 CUTSCENE ALTAR VIEW: Standing at the foot of the Grand Altar facing Giant Storybook + 4 Chapter Pedestals + 20m Rose Window!
    shoot("ch4_v2_bl_enterable_altar_cutscene.png", (0, 588, 55), (0, 622, 69), lens=21.0)


def main():
    args = parse_args()
    clear_scene()
    rng = random.Random(20261226)
    mats = build_palette()

    col_lib = make_collection("01_Kit_Exports")
    col_stage = make_collection("02_Full_Winding_Staging")

    # Build ALL clean origin-centered modular assets
    kits = {
        # Act 1 (Natural)
        "arr_nat":      build_natural_island(col_lib, mats, "Ch4V2_NaturalIsland_Arrival", 28.0, 26.0, 34.0, rng, top_walkable=True),
        "ph1_nat":      build_natural_island(col_lib, mats, "Ch4V2_NaturalIsland_Phase1_Under", 71.0, 46.0, 46.0, rng, top_walkable=False),
        "corner_nat":   build_natural_island(col_lib, mats, "Ch4V2_CornerIsland_Natural", 16.0, 16.0, 26.0, rng, top_walkable=True, with_pond=True),
        "nat_bridge":   build_natural_bridge_segment(col_lib, mats),
        "pine":         build_sky_pine_tree(col_lib, mats),
        "birch":        build_sky_birch_tree(col_lib, mats),
        "rocks":        build_mossy_rock_cluster(col_lib, mats),
        # Act 2 (Castle Precinct)
        "entry_gate":   build_grand_castle_entry_gate(col_lib, mats),
        "castle_bridge": build_castle_bridge_segment(col_lib, mats),
        "corner_c2":    build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_NE", 18.0, 30.0, rng, tower_corner=(1.0, 1.0)),
        "corner_c3":    build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_SW", 18.0, 30.0, rng, tower_corner=(-1.0, -1.0)),
        "corner_c4":    build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_NW", 18.0, 30.0, rng, tower_corner=(-1.0, 1.0)),
        "corner_c5":    build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_SE", 18.0, 30.0, rng, tower_corner=(1.0, -1.0)),
        "corner_c6":    build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_C6", 18.0, 30.0, rng, tower_corner=(1.0, 1.0)),
        "corner_c7":    build_corner_bastion(col_lib, mats, "Ch4V2_CornerBastion_C7", 18.0, 30.0, rng, tower_corner=(-1.0, -1.0)),
        "gazebo":       build_royal_gazebo_hub(col_lib, mats, rng),
        "ph2_castle":   build_castle_island_under(col_lib, mats, "Ch4V2_CastleIsland_Phase2_Under", 54.0, 46.0, 44.0, rng, door_s=True, door_n=True),
        "ph3_castle":   build_castle_island_under(col_lib, mats, "Ch4V2_CastleIsland_Phase3_Under", 56.0, 56.0, 46.0, rng, door_s=True, door_n=True),
        # Act 3 (Massive Enterable Grand Sky-Castle!)
        "outer_court":      build_castle_outer_courtyard(col_lib, mats, rng),
        "tree_garden":      build_royal_tree_garden(col_lib, mats, rng),
        "gate_doors":       build_castle_gate_doors(col_lib, mats),
        "enterable_castle": build_enterable_grand_castle(col_lib, mats, rng),
        # Clean New Obstacles & Atmosphere
        "pulley_lift":  build_sky_pulley_lift(col_lib, mats),
        "wood_flap":    build_coop_sliding_bridge(col_lib, mats, "Ch4V2_CoopWoodSlideBridge", is_castle=False),
        "castle_flap":  build_coop_sliding_bridge(col_lib, mats, "Ch4V2_CoopCastleSlideBridge", is_castle=True),
        "piston":       build_castle_piston_pusher(col_lib, mats),
        "gear":         build_rotating_gear_disk(col_lib, mats),
        "wt_a":         build_watchtower_islet(col_lib, mats, "Ch4V2_Watchtower_Islet_A", rng, tall=True),
        "wt_b":         build_watchtower_islet(col_lib, mats, "Ch4V2_Watchtower_Islet_B", rng, tall=False),
        "cloud":        build_cloud_cluster(col_lib, mats, rng),
        "lantern":      build_sky_lantern_post(col_lib, mats),
        "banner":       build_sky_banner(col_lib, mats),
        "npc_hat":      build_npc_royal_hat(col_lib, mats),
        "board_crest":  build_royal_board_crown_crest(col_lib, mats),
        "flower_urn":   build_royal_stone_flower_urn(col_lib, mats),
        "spire_flag":   build_castle_spire_pennant(col_lib, mats),
        "road_pennant": build_royal_road_pennant(col_lib, mats),
        "hang_banner":  build_royal_hanging_banner(col_lib, mats),
        "sky_vines":    build_hanging_sky_vines(col_lib, mats),
        "shrub_flower": build_sky_shrub_flowers(col_lib, mats),
        "grass_tuft":   build_grass_tuft_cluster(col_lib, mats),
        "castle_props": build_castle_props_cluster(col_lib, mats),
        "vista":        build_world_below_vista(col_lib, mats, rng),
    }

    # Audit & Export EVERY clean modular asset at origin (0,0,0)!
    if args.only_natural_islands:
        for k in ("arr_nat", "ph1_nat", "corner_nat"):
            audit_and_export(kits[k], FBX_DIR)
        print(f"[V2 SUMMARY] Surgical export: 3 clean natural island FBXs updated in {FBX_DIR}")
        return

    exported = 0
    for k, obj in kits.items():
        audit_and_export(obj, FBX_DIR)
        exported += 1
    print(f"[V2 SUMMARY] Exported {exported} clean modular FBXs to {FBX_DIR}")

    # Hide origin library collection from render, show full assembled winding staging!
    col_lib.hide_render = True
    col_lib.hide_viewport = True
    assemble_full_staging(col_stage, kits, mats, rng)

    os.makedirs(os.path.dirname(BLEND_OUT), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
    print(f"[V2 SAVE] {BLEND_OUT}")

    if not args.no_render:
        setup_lighting_and_render(args.render_dir)


if __name__ == "__main__":
    main()
