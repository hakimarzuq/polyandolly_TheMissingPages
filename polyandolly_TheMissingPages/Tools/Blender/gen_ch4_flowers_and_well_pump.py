"""Generate redesigned Ch.4 Fase 1 Cardboard Sunflowers (Bud & Bloom) + Fase 1 Well Pump-Hose System.

Usage:
    F:\blender\4.5\blender.exe --background --python Tools\Blender\gen_ch4_flowers_and_well_pump.py
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_BLEND = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Ch4_GardenFlowers_And_WellPump.blend")
PREVIEW_IMG = (
    r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"
    r"\ch4_flowers_wellpump_preview.png"
)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def srgb_to_lin(hex_str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def make_mat(name, hex_col, roughness=0.78, metallic=0.0, emission=None, em_strength=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    rgba = srgb_to_lin(hex_col)
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.16
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = srgb_to_lin(emission)
            bsdf.inputs["Emission Strength"].default_value = em_strength
    mat.diffuse_color = rgba
    return mat


def add_box(bm, center, size_xyz, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    sx, sy, sz = size_xyz
    for v in verts:
        v.co = xf @ Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
            f.smooth = False
    return verts


def add_cyl(bm, center, r_bot, height, segs=12, mat_idx=0, rot_euler=(0.0, 0.0, 0.0), r_top=None):
    rt = r_bot if r_top is None else r_top
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r_bot, radius2=rt, depth=height, matrix=xf
    )
    vset = set(res["verts"])
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
            f.smooth = False
    return res["verts"]


def add_folded_petal_or_leaf(bm, origin, direction_vec, length, width, thickness, fold_drop, mat_idx=0, up_hint=(0, 0, 1), tip_curl_z=0.0):
    """Create a solid watertight papercraft folded leaf/petal pointing along direction_vec."""
    d = Vector(direction_vec).normalized()
    up = Vector(up_hint).normalized()
    if abs(d.dot(up)) > 0.96:
        up = Vector((0.0, 1.0, 0.0))
    right = d.cross(up).normalized()
    normal = right.cross(d).normalized()

    p0 = Vector(origin)
    p_mid = p0 + d * (length * 0.45) + normal * (fold_drop * 0.35)
    p_tip = p0 + d * length + normal * tip_curl_z
    p_l = p0 + d * (length * 0.44) - right * (width * 0.52) - normal * fold_drop
    p_r = p0 + d * (length * 0.44) + right * (width * 0.52) - normal * fold_drop
    p_bl = p0 + d * (length * 0.14) - right * (width * 0.28)
    p_br = p0 + d * (length * 0.14) + right * (width * 0.28)

    top_pts = [p0, p_bl, p_l, p_tip, p_r, p_br, p_mid]
    bot_pts = [pt - normal * thickness for pt in top_pts]

    tv = [bm.verts.new(pt) for pt in top_pts]
    bv = [bm.verts.new(pt) for pt in bot_pts]

    top_tris = [
        (tv[0], tv[1], tv[6]),
        (tv[1], tv[2], tv[6]),
        (tv[2], tv[3], tv[6]),
        (tv[6], tv[3], tv[4]),
        (tv[6], tv[4], tv[5]),
        (tv[6], tv[5], tv[0]),
    ]
    bot_tris = [(b, a, c) for (a, b, c) in [(bv[0], bv[1], bv[6]), (bv[1], bv[2], bv[6]), (bv[2], bv[3], bv[6]), (bv[6], bv[3], bv[4]), (bv[6], bv[4], bv[5]), (bv[6], bv[5], bv[0])]]

    rim = [0, 1, 2, 3, 4, 5]
    side_quads = []
    for k in range(len(rim)):
        i0 = rim[k]
        i1 = rim[(k + 1) % len(rim)]
        side_quads.append((tv[i0], bv[i0], bv[i1], tv[i1]))

    for fverts in top_tris + bot_tris + side_quads:
        f = bm.faces.new(fverts)
        f.material_index = mat_idx
        f.smooth = False


def add_soil_mound(bm, center=(0, 0, 0), radius=0.60, height=0.18, mat_idx=0, seed=7):
    rng = random.Random(seed)
    c = Vector(center)
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=12, radius1=radius, radius2=radius * 0.42, depth=height,
        matrix=Matrix.Translation(c + Vector((0, 0, height * 0.5)))
    )
    for v in res["verts"]:
        if v.co.z > c.z + 0.02:
            v.co.x += rng.uniform(-0.04, 0.04)
            v.co.y += rng.uniform(-0.04, 0.04)
        if v.co.z > c.z + height * 0.8:
            v.co.z += rng.uniform(-0.02, 0.03)
    vset = set(res["verts"])
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
            f.smooth = False
    # Tiny clod pebbles on soil mound
    for p_i in range(5):
        a = (p_i / 5.0) * math.tau + 0.4
        rr = rng.uniform(radius * 0.35, radius * 0.72)
        add_box(bm, (c.x + math.cos(a) * rr, c.y + math.sin(a) * rr, c.z + height * 0.65), (0.06, 0.05, 0.04), mat_idx,
                rot_euler=(0.2, -0.2, a))


def finalize_mesh(bm, name, mats, col, parent=None, loc=(0.0, 0.0, 0.0)):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_MeshData")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    for m in mats:
        obj.data.materials.append(m)
    col.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    obj.location = loc
    return obj


def build_sunflower_assets(col, mats):
    mat_list = [
        mats["soil_brown"],   # 0
        mats["stem_green"],   # 1
        mats["leaf_green"],   # 2
        mats["petal_gold"],   # 3
        mats["petal_amber"],  # 4
        mats["seed_brown"],   # 5
        mats["kraft_edge"],   # 6
    ]

    # 1. BELUM MEKAR: Ch4_Sunflower_Bud (Closed Cardboard Bud)
    bm_bud = bmesh.new()
    add_soil_mound(bm_bud, (0, 0, 0), radius=0.58, height=0.18, mat_idx=0, seed=11)
    # Stem curving slightly upright to Z=1.30
    stem_segs = [(0.0, 0.0, 0.14, 0.075), (-0.02, 0.01, 0.50, 0.068), (-0.03, 0.0, 0.88, 0.062), (0.0, -0.02, 1.24, 0.058)]
    for i in range(len(stem_segs) - 1):
        p0 = Vector(stem_segs[i][:3])
        p1 = Vector(stem_segs[i + 1][:3])
        mid = 0.5 * (p0 + p1)
        rot = (p1 - p0).normalized().to_track_quat("Z", "Y").to_euler()
        add_cyl(bm_bud, mid, stem_segs[i][3], (p1 - p0).length * 1.08, segs=7, mat_idx=1, rot_euler=rot, r_top=stem_segs[i + 1][3])

    # 4 Folded Cardboard Leaves on stem
    leaf_specs = [
        ((0.0, 0.0, 0.42), (-0.9, -0.25, 0.25), 0.58, 0.34, 0.05),
        ((0.0, 0.0, 0.62), (0.88, 0.20, 0.22), 0.55, 0.32, 0.05),
        ((-0.02, 0.0, 0.84), (0.78, -0.35, 0.28), 0.48, 0.28, 0.045),
        ((-0.02, 0.0, 0.96), (-0.82, 0.28, 0.32), 0.52, 0.30, 0.045),
    ]
    for orig, dvec, llen, lwid, drop in leaf_specs:
        add_folded_petal_or_leaf(bm_bud, orig, dvec, llen, lwid, 0.028, drop, mat_idx=2, tip_curl_z=-0.08)

    # Bud core peeking yellow inside closed green bracts (Z = 1.44)
    bud_c = Vector((0.0, -0.02, 1.42))
    res_core = bmesh.ops.create_icosphere(bm_bud, subdivisions=2, radius=0.23, matrix=Matrix.Translation(bud_c))
    for v in res_core["verts"]:
        v.co.z += (v.co.z - bud_c.z) * 0.28
    vset_c = set(res_core["verts"])
    for f in bm_bud.faces:
        if all(v in vset_c for v in f.verts):
            f.material_index = 3
            f.smooth = False

    # Outer & inner overlapping green cardboard bud sepals curving inward
    for ring_idx, count, z_off, rad_off, p_len, tilt in (
        (0, 8, -0.16, 0.20, 0.48, 0.55),
        (1, 7, -0.04, 0.22, 0.42, 0.85),
    ):
        for i in range(count):
            a = (i / count) * math.tau + ring_idx * 0.35
            out_dir = Vector((math.cos(a) * math.cos(tilt), math.sin(a) * math.cos(tilt), math.sin(tilt)))
            # Curve tips inward near top
            in_dir = (out_dir + Vector((-math.cos(a) * 0.35, -math.sin(a) * 0.35, 0.38))).normalized()
            orig = bud_c + Vector((math.cos(a) * rad_off, math.sin(a) * rad_off, z_off))
            add_folded_petal_or_leaf(bm_bud, orig, in_dir, p_len, 0.22, 0.026, 0.035, mat_idx=1 if ring_idx == 1 else 2, tip_curl_z=-0.04)

    bud_obj = finalize_mesh(bm_bud, "Ch4_Sunflower_Bud", mat_list, col, loc=(-1.6, 0.0, 0.0))

    # 2. SUDAH MEKAR: Ch4_Sunflower_Bloom (Full Golden Cardboard Sunflower)
    bm_blm = bmesh.new()
    add_soil_mound(bm_blm, (0, 0, 0), radius=0.60, height=0.18, mat_idx=0, seed=23)
    stem_pts_b = [(0.0, 0.0, 0.14, 0.080), (0.01, 0.0, 0.58, 0.072), (0.0, -0.02, 1.05, 0.068), (0.0, -0.04, 1.46, 0.064)]
    for i in range(len(stem_pts_b) - 1):
        p0 = Vector(stem_pts_b[i][:3])
        p1 = Vector(stem_pts_b[i + 1][:3])
        mid = 0.5 * (p0 + p1)
        rot = (p1 - p0).normalized().to_track_quat("Z", "Y").to_euler()
        add_cyl(bm_blm, mid, stem_pts_b[i][3], (p1 - p0).length * 1.08, segs=7, mat_idx=1, rot_euler=rot, r_top=stem_pts_b[i + 1][3])

    for orig, dvec, llen, lwid, drop in (
        ((0.0, 0.0, 0.44), (-0.92, -0.20, 0.24), 0.62, 0.36, 0.055),
        ((0.0, 0.0, 0.64), (0.90, 0.25, 0.20), 0.60, 0.34, 0.055),
        ((0.0, -0.02, 0.88), (-0.85, 0.22, 0.30), 0.54, 0.30, 0.05),
        ((0.0, -0.02, 1.04), (0.86, -0.18, 0.28), 0.56, 0.32, 0.05),
    ):
        add_folded_petal_or_leaf(bm_blm, orig, dvec, llen, lwid, 0.028, drop, mat_idx=2, tip_curl_z=-0.08)

    # Head tilted forward slightly toward -Y (so Poly & Olly see face clearly!)
    head_c = Vector((0.0, -0.10, 1.56))
    head_rot = Euler((math.radians(72), 0.0, 0.0), "XYZ").to_matrix()

    # Low-poly faceted seed disk center (dark brown sphere flattened)
    res_disk = bmesh.ops.create_icosphere(bm_blm, subdivisions=2, radius=0.33)
    for v in res_disk["verts"]:
        local_p = Vector((v.co.x, v.co.y, v.co.z * 0.42))
        v.co = head_c + (head_rot @ local_p)
    vset_d = set(res_disk["verts"])
    for f in bm_blm.faces:
        if all(v in vset_d for v in f.verts):
            f.material_index = 5
            f.smooth = False

    # Corrugated inner yellow floret collar ring
    collar_segs = 18
    for i in range(collar_segs):
        a = (i / collar_segs) * math.tau
        lp = Vector((math.cos(a) * 0.34, math.sin(a) * 0.34, 0.02))
        p_w = head_c + (head_rot @ lp)
        out_r = (head_rot @ Vector((math.cos(a), math.sin(a), 0.18))).normalized()
        add_box(bm_blm, p_w, (0.08, 0.09, 0.08), mat_idx=4, rot_euler=out_r.to_track_quat("Z", "Y").to_euler())

    # Outer green calyx bracts behind petals
    for i in range(12):
        a = (i / 12.0) * math.tau + 0.14
        orig = head_c + (head_rot @ Vector((math.cos(a) * 0.30, math.sin(a) * 0.30, -0.07)))
        d_vec = (head_rot @ Vector((math.cos(a), math.sin(a), -0.15))).normalized()
        up_h = (head_rot @ Vector((0, 0, 1))).normalized()
        add_folded_petal_or_leaf(bm_blm, orig, d_vec, 0.44, 0.22, 0.024, 0.03, mat_idx=2, up_hint=up_h, tip_curl_z=-0.04)

    # Dual staggered layers of golden folded sunflower petals (16 front + 16 back)
    for layer, count, z_off, p_len, p_wid, mat_p, phase in (
        (0, 16, -0.03, 0.48, 0.20, 4, 0.19),
        (1, 16, 0.01, 0.45, 0.19, 3, 0.0),
    ):
        for i in range(count):
            a = (i / count) * math.tau + phase
            orig = head_c + (head_rot @ Vector((math.cos(a) * 0.32, math.sin(a) * 0.32, z_off)))
            d_vec = (head_rot @ Vector((math.cos(a), math.sin(a), -0.04 + layer * 0.05))).normalized()
            up_h = (head_rot @ Vector((0, 0, 1))).normalized()
            add_folded_petal_or_leaf(bm_blm, orig, d_vec, p_len, p_wid, 0.022, 0.032, mat_idx=mat_p, up_hint=up_h, tip_curl_z=-0.02)

    bloom_obj = finalize_mesh(bm_blm, "Ch4_Sunflower_Bloom", mat_list, col, loc=(1.6, 0.0, 0.0))
    return bud_obj, bloom_obj


def add_curved_hose(bm, ctrl_pts, steps=14, r_main=0.13, r_rib=0.16, mat_idx=0):
    p0, p1, p2, p3 = [Vector(p) for p in ctrl_pts]
    for i in range(steps):
        t0 = i / steps
        t1 = (i + 1) / steps
        u0, u1 = 1.0 - t0, 1.0 - t1
        pt0 = (u0**3) * p0 + 3 * (u0**2) * t0 * p1 + 3 * u0 * (t0**2) * p2 + (t0**3) * p3
        pt1 = (u1**3) * p0 + 3 * (u1**2) * t1 * p1 + 3 * u1 * (t1**2) * p2 + (t1**3) * p3
        delta = pt1 - pt0
        mid = 0.5 * (pt0 + pt1)
        rot = delta.normalized().to_track_quat("Z", "Y").to_euler()
        add_cyl(bm, mid, r_main if i % 2 == 0 else r_rib, delta.length * 1.14, segs=10, mat_idx=mat_idx, rot_euler=rot)


def build_well_pump_station(col, mats):
    """Build Well_WaterPumpStation styled after Fase 3 Pneumatics:
    Sumur (at local 0,0) -> Intake Hoses -> Twin Blue Pumps (L/R) -> Delivery Pipe & Brass Manifold -> Garden Plot (West -X)!
    """
    root = bpy.data.objects.new("Well_WaterPumpStation_Root", None)
    root.empty_display_type = "PLAIN_AXES"
    col.objects.link(root)
    root.location = (0.0, 8.0, 0.0)

    # 1. Twin Blue Pneumatic Pumps matching Fase 3 style at L(-2.65, -3.05) and R(+2.65, -3.05)
    for tag, px in (("L", -2.65), ("R", 2.65)):
        p_root = bpy.data.objects.new(f"Well_Pump_{tag}", None)
        p_root.location = (px, -3.05, 0.0)
        col.objects.link(p_root)
        p_root.parent = root

        bm_base = bmesh.new()
        add_cyl(bm_base, (0.0, 0.0, 0.12), 1.00, 0.24, segs=16, mat_idx=0)
        add_cyl(bm_base, (0.0, 0.0, 0.42), 0.70, 0.46, segs=14, mat_idx=1)
        add_cyl(bm_base, (0.0, 0.0, 0.25), 0.80, 0.10, segs=14, mat_idx=2)
        finalize_mesh(bm_base, f"PumpBase_{tag}", [mats["metal_dark"], mats["hose_blue"], mats["metal_brass"]], col, parent=p_root)

        bm_cap = bmesh.new()
        add_cyl(bm_cap, (0.0, 0.0, 0.78), 0.94, 0.28, segs=16, mat_idx=0)
        add_cyl(bm_cap, (0.0, 0.0, 0.94), 0.72, 0.06, segs=16, mat_idx=1)
        finalize_mesh(bm_cap, f"PumpCap_{tag}", [mats["pump_blue"], mats["pump_cyan"]], col, parent=p_root)

        # Curved Intake Hose: From Well wall side ((±1.55, -1.55, 0.28)) -> Pump Base ((px, -3.05, 0.28))
        bm_in = bmesh.new()
        add_curved_hose(
            bm_in,
            [
                (px * 0.58, -1.45, 0.30),
                (px * 0.75, -1.85, 0.24),
                (px * 0.92, -2.35, 0.22),
                (px, -2.95, 0.28),
            ],
            steps=10,
            r_main=0.13,
            r_rib=0.16,
            mat_idx=0,
        )
        # Brass hose collar coupling at Well intake end
        add_cyl(bm_in, (px * 0.58, -1.45, 0.30), 0.20, 0.18, segs=10, mat_idx=1, rot_euler=(math.radians(90), 0, 0))
        finalize_mesh(bm_in, f"Well_Hose_Intake_{tag}", [mats["hose_blue"], mats["metal_brass"]], col, parent=root)

        # Curved Delivery Hose: From Pump Base -> Brass Center Manifold ((0, -3.05, 0.34))
        bm_out = bmesh.new()
        add_curved_hose(
            bm_out,
            [
                (px, -3.05, 0.28),
                (px * 0.65, -3.45, 0.24),
                (px * 0.30, -3.35, 0.26),
                (0.0, -3.05, 0.32),
            ],
            steps=10,
            r_main=0.13,
            r_rib=0.16,
            mat_idx=0,
        )
        finalize_mesh(bm_out, f"Well_Hose_Delivery_{tag}", [mats["hose_blue"]], col, parent=root)

    # 2. Central Brass Manifold + Stone Trough + Westward Garden Irrigation Pipe -> to GardenPlot edge!
    bm_man = bmesh.new()
    # Marble trough housing (around Y=-3.05)
    add_box(bm_man, (0.0, -3.05, 0.24), (2.55, 1.35, 0.48), mat_idx=0)
    add_box(bm_man, (0.0, -3.05, 0.50), (2.70, 1.50, 0.08), mat_idx=1)
    # Central Brass T-Junction valve rising next to trough + vertical valve wheel
    add_cyl(bm_man, (0.0, -1.95, 0.48), 0.30, 0.85, segs=12, mat_idx=2)
    add_cyl(bm_man, (0.0, -1.95, 0.94), 0.38, 0.12, segs=12, mat_idx=3)
    # Spout into trough
    add_cyl(bm_man, (0.0, -2.35, 0.82), 0.16, 0.72, segs=10, mat_idx=2, rot_euler=(math.radians(90), 0, 0))
    # Long Westward Garden Hose curving out toward GardenPlot (-X = -11.5m!)
    add_curved_hose(
        bm_man,
        [
            (-0.25, -1.95, 0.32),
            (-2.60, -1.60, 0.18),
            (-6.20, -1.35, 0.18),
            (-11.20, -1.65, 0.22),
        ],
        steps=18,
        r_main=0.14,
        r_rib=0.17,
        mat_idx=4,
    )
    # Garden Sprinkler Brass Nozzle Header at Garden edge (-11.20, -1.65)
    add_cyl(bm_man, (-11.20, -1.65, 0.26), 0.24, 0.36, segs=12, mat_idx=2)
    add_cyl(bm_man, (-11.20, -1.65, 0.52), 0.34, 0.14, segs=12, mat_idx=5)
    finalize_mesh(
        bm_man,
        "Well_Manifold_Trough_GardenPipe",
        [mats["marble_light"], mats["marble_slate"], mats["metal_brass"], mats["lever_red"], mats["hose_blue"], mats["pump_cyan"]],
        col,
        parent=root,
    )


def setup_scene_preview(cam_loc, cam_target):
    scene = bpy.context.scene
    scene.render.engine = (
        "BLENDER_EEVEE_NEXT"
        if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
        else "BLENDER_EEVEE"
    )
    world = bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.86, 0.90, 0.94, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    sun = bpy.data.objects.new("KeySun", bpy.data.lights.new("KeySun", type="SUN"))
    sun.data.energy = 2.8
    sun.rotation_euler = (math.radians(48), math.radians(15), math.radians(-30))
    scene.collection.objects.link(sun)

    fill = bpy.data.objects.new("FillSun", bpy.data.lights.new("FillSun", type="SUN"))
    fill.data.energy = 1.1
    fill.rotation_euler = (math.radians(65), math.radians(-20), math.radians(140))
    scene.collection.objects.link(fill)

    cam_d = bpy.data.cameras.new("PreviewCamera")
    cam_d.lens = 35
    cam = bpy.data.objects.new("PreviewCamera", cam_d)
    cam.location = cam_loc
    cam.rotation_euler = (Vector(cam_target) - Vector(cam_loc)).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam)
    scene.camera = cam

    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        space.clip_end = 500.0

    os.makedirs(os.path.dirname(PREVIEW_IMG), exist_ok=True)
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.filepath = PREVIEW_IMG
    bpy.ops.render.render(write_still=True)


def main():
    clear_scene()
    mats = {
        "soil_brown": make_mat("Mat_Ch4_FlowerSoil", "#6A4732", 0.88),
        "stem_green": make_mat("Mat_Ch4_StemGreen", "#497A36", 0.78),
        "leaf_green": make_mat("Mat_Ch4_LeafGreen", "#74A64E", 0.76),
        "petal_gold": make_mat("Mat_Ch4_PetalGold", "#F4BF32", 0.68),
        "petal_amber": make_mat("Mat_Ch4_PetalAmber", "#DC9A22", 0.70),
        "seed_brown": make_mat("Mat_Ch4_SeedCenterBrown", "#543524", 0.84),
        "kraft_edge": make_mat("Mat_Ch4_KraftTrim", "#B38A5B", 0.82),
        "metal_dark": make_mat("Mat_Ch4_IronDark", "#3B4048", 0.45, metallic=0.55),
        "metal_brass": make_mat("Mat_Ch4_BrassGold", "#D6A83B", 0.38, metallic=0.45),
        "pump_blue": make_mat("Mat_Ch4_PumpBlue", "#2E90D8", 0.65),
        "pump_cyan": make_mat("Mat_Ch4_PumpCyan", "#56CBEB", 0.50),
        "hose_blue": make_mat("Mat_Ch4_HoseBlue", "#2B7CBE", 0.70),
        "marble_light": make_mat("Mat_Ch4_MarbleLight", "#ECE7DC", 0.72),
        "marble_slate": make_mat("Mat_Ch4_MarbleSlate", "#5A6578", 0.76),
        "lever_red": make_mat("Mat_Ch4_ValveRed", "#D8392E", 0.52),
    }

    col1 = bpy.data.collections.new("01_Sunflower_Redesign")
    col2 = bpy.data.collections.new("02_Well_PumpStation")
    bpy.context.scene.collection.children.link(col1)
    bpy.context.scene.collection.children.link(col2)

    build_sunflower_assets(col1, mats)
    build_well_pump_station(col2, mats)
    setup_scene_preview((-2.5, -13.5, 6.2), (-2.0, 2.5, 1.2))

    # Move preview camera closer for main user file on flowers + pump showcase? Actually let's frame whole view cleanly:
    os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[gen_ch4_flowers_and_well_pump] Saved {OUT_BLEND} -> {PREVIEW_IMG}")


if __name__ == "__main__":
    main()
