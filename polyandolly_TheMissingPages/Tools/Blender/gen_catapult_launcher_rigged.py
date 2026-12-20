"""Generator model 3D Blender untuk Fase 3 Chapter 4 Revisi:
Katapel / Jungkat-Jungkit Pelontar Bola Kardus Co-op (CatapultLauncher_Rigged.blend):
- 01_Base_And_FulcrumStand    : Rangka penyangga tengah A-frame (poros jungkat-jungkit murni, tanpa selang).
                                + Wireframe garis putus-putus untuk 3 komponen yang dirakit.
- 02_SeesawArm_Pivot          : Lengan jungkat-jungkit berporos X di (0, 0, 3.2m):
    * Balok_Arm_Shell         : Tongkat/Lengan Pelontar balok panjang (Soal 2: Lp = 2(pl + pt + lt)).
    * Cube_WeightBox          : Kotak Pemberat Kubus terbuka di atas + 3 karung pemberat (Soal 1: V = s^3).
    * Ball_Capsule_Cradle     : Mangkuk dudukan bola di ujung depan.
    * Ball_Capsule_Rig        : Kapsul Bola Kardus berpintu bundar engsel (Soal 3: Lp = 4 pi r^2).
- 03_Pneumatics_Pump_Bellows  : Komponen tenaga udara di ujung belakang bawah kotak pemberat:
    * Pump_L & Pump_R         : Dua Pompa Biru lompat bergantian (Cap atas terpisah).
    * BlueHose_L & BlueHose_R : Dua Selang Biru langsung ke dasar Dongkrak Akordeon.
    * Accordion_Bellows_Rig   : Dongkrak Akordeon ber-Armature (Bellows_Base -> Bellows_Top) mengembang & kempis!
    * Pressure_Manometer      : Manometer pengukur tekanan + jarum Manometer_Needle di zona SIAP.
    * Exhaust_RedValve        : Tuas Merah quick-release di sisi kiri dasar dongkrak + nozzle pembuangan.
    * Trigger_ReleaseRope     : Tali tipis penghubung pintu bola -> tuas merah.

Aturan Approval Gate (.agents/rules/blender-approval-gate.md):
- Script ini HANYA menyimpan Tools/Blender/CatapultLauncher_Rigged.blend dan render pratinjau PNG.
- DILARANG mengekspor .fbx ke Assets/ sebelum user membalas "oke" / "approve".
"""

import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "CatapultLauncher_Rigged.blend")
TEX_DIR = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Textures")
ARTIFACT_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"


def srgb_hex_to_linear(hex_str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def ensure_collection(name, parent_col=None):
    if name in bpy.data.collections:
        return bpy.data.collections[name]
    col = bpy.data.collections.new(name)
    target = parent_col if parent_col is not None else bpy.context.scene.collection
    target.children.link(col)
    return col


def make_mat(name, hex_col, roughness=0.80, metallic=0.0, tex_img=None, tex_mix=0.0, emission=None, em_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic

    rgba = srgb_hex_to_linear(hex_col)
    if tex_img is not None and tex_mix > 0.0:
        tex_node = nodes.new("ShaderNodeTexImage")
        tex_node.image = tex_img
        mix = nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs["Factor"].default_value = tex_mix
        mix.inputs["A"].default_value = rgba
        links.new(tex_node.outputs["Color"], mix.inputs["B"])
        links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = rgba

    if emission is not None and em_strength > 0:
        bsdf.inputs["Emission Color"].default_value = srgb_hex_to_linear(emission)
        bsdf.inputs["Emission Strength"].default_value = em_strength

    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def build_materials():
    kraft_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_Kraft.png")
    flute_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_CorrugatedEdge.png")
    tex_kraft = bpy.data.images.load(kraft_path) if os.path.exists(kraft_path) else None
    tex_flute = bpy.data.images.load(flute_path) if os.path.exists(flute_path) else None

    return {
        "kraft": make_mat("Mat_Cat_CardboardKraft", "#BD956A", 0.85, tex_img=tex_kraft, tex_mix=0.35),
        "kraft_dark": make_mat("Mat_Cat_CardboardDark", "#8D6644", 0.88, tex_img=tex_kraft, tex_mix=0.35),
        "corrugated": make_mat("Mat_Cat_Corrugated", "#A17750", 0.88, tex_img=tex_flute, tex_mix=0.50),
        "wood_warm": make_mat("Mat_Cat_WoodWarm", "#9E6C42", 0.80),
        "wood_dark": make_mat("Mat_Cat_WoodDark", "#5D3A22", 0.85),
        "metal_brass": make_mat("Mat_Cat_Brass", "#D6A83B", 0.40, metallic=0.45),
        "metal_dark": make_mat("Mat_Cat_IronDark", "#3B4048", 0.45, metallic=0.55),
        "pump_blue": make_mat("Mat_Cat_PumpBlue", "#2E90D8", 0.65),
        "pump_cyan": make_mat("Mat_Cat_PumpCyan", "#56CBEB", 0.55),
        "hose_blue": make_mat("Mat_Cat_HoseBlue", "#2B7CBE", 0.72),
        "bellows_cyan": make_mat("Mat_Cat_BellowsTeal", "#3EAAB8", 0.75),
        "lever_red": make_mat("Mat_Cat_LeverRed", "#DC382E", 0.52),
        "gauge_face": make_mat("Mat_Cat_GaugeFace", "#FAF5E8", 0.45),
        "gauge_green": make_mat("Mat_Cat_GaugeGreen", "#3BD15B", 0.40, emission="#34C759", em_strength=0.9),
        "gauge_yellow": make_mat("Mat_Cat_GaugeYellow", "#F5C431", 0.45),
        "sack_tan": make_mat("Mat_Cat_WeightSack", "#D4B88A", 0.88),
        "sphere_teal": make_mat("Mat_Cat_CapsuleTeal", "#56A5AE", 0.74),
        "sphere_gold": make_mat("Mat_Cat_CapsuleGold", "#E2B246", 0.68),
        "rope": make_mat("Mat_Cat_RopeThin", "#DCC79C", 0.88),
        "wire": make_mat("Mat_Cat_WireGuideYellow", "#FFD438", 0.35, emission="#FFC424", em_strength=1.5),
    }


def add_box(bm, center, size, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    sx, sy, sz = size
    for v in verts:
        v.co = xf @ Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
    return verts


def add_cyl(bm, center, radius, height, segs=16, mat_idx=0, rot_euler=(0.0, 0.0, 0.0), r_top=None):
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    rt = radius if r_top is None else r_top
    res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=radius, radius2=rt, depth=height, matrix=xf)
    vset = set(res["verts"])
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
    return res["verts"]


def finalize_mesh(bm, name, mats, col, parent=None, loc=(0.0, 0.0, 0.0), recalc_normals=True):
    mesh = bpy.data.meshes.new(name + "_MeshData")
    if recalc_normals:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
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


def build_fulcrum_stand(col, mats, root):
    bm = bmesh.new()
    ml = [mats["wood_dark"], mats["wood_warm"], mats["kraft"], mats["metal_brass"], mats["metal_dark"]]

    # Wide timber skids left & right (no hoses attached here!)
    for sx in (-1.0, 1.0):
        px = sx * 1.45
        add_box(bm, (px, 0.0, 0.16), (0.48, 5.40, 0.32), 0)
        # Angled A-frame legs rising cleanly to Z = 3.20m fulcrum axle
        for sy in (-1.0, 1.0):
            leg_ang = sy * math.radians(32)
            add_box(bm, (px, sy * 1.05, 1.68), (0.34, 0.34, 3.65), 1, rot_euler=(leg_ang, 0.0, 0.0))
        # Mid horizontal bracing bar & triangular kraft gusset plate
        add_box(bm, (px, 0.0, 1.55), (0.28, 2.30, 0.24), 0)
        add_box(bm, (px, 0.0, 3.15), (0.44, 0.85, 0.65), 2)
        add_box(bm, (px, 0.0, 3.20), (0.50, 0.56, 0.56), 3)

    # Bottom cross-ties keeping stand open in center (arm clearance!)
    for sy in (-2.20, 2.20):
        add_box(bm, (0.0, sy, 0.16), (3.30, 0.42, 0.28), 0)

    # Heavy horizontal fulcrum pivot axle spanning L <-> R at (0, 0, 3.20)
    add_cyl(bm, (0.0, 0.0, 3.20), 0.20, 3.60, segs=14, mat_idx=4, rot_euler=(0.0, math.radians(90), 0.0))
    return finalize_mesh(bm, "Catapult_FulcrumStand_Base", ml, col, parent=root)


def build_wireframe_guide(col, mats, root):
    bm = bmesh.new()
    # Outline back Cube (center y=-4.6, z=3.45..5.65), beam (y=-5..+5, z=3.2), front Sphere octagons (center y=+4.8, z=4.6)
    def dash_box(c, sz):
        cx, cy, cz = c
        hx, hy, hz = sz[0] * 0.5, sz[1] * 0.5, sz[2] * 0.5
        t = 0.07
        for sx in (-1, 1):
            for sz_s in (-1, 1):
                add_box(bm, (cx + sx * hx, cy, cz + sz_s * hz), (t, sz[1], t), 0)
        for sx in (-1, 1):
            for sy in (-1, 1):
                add_box(bm, (cx + sx * hx, cy + sy * hy, cz), (t, t, sz[2]), 0)
        for sy in (-1, 1):
            for sz_s in (-1, 1):
                add_box(bm, (cx, cy + sy * hy, cz + sz_s * hz), (sz[0], t, t), 0)

    dash_box((0.0, -4.6, 4.55), (2.2, 2.2, 2.2))
    dash_box((0.0, 0.0, 3.20), (0.95, 10.6, 0.72))
    # Front ball wireframe equator & meridians
    for rot in ((0, 0, 0), (math.radians(90), 0, 0), (0, math.radians(90), 0)):
        xf = Matrix.Translation((0.0, 4.8, 4.75)) @ Euler(rot, "XYZ").to_matrix().to_4x4()
        for i in range(8):
            a0 = (i / 8.0) * math.pi * 2.0
            a1 = ((i + 0.65) / 8.0) * math.pi * 2.0
            am = 0.5 * (a0 + a1)
            r = 1.55
            p = xf @ Vector((math.cos(am) * r, math.sin(am) * r, 0.0))
            e = (xf.to_3x3() @ Euler((0, 0, am), "XYZ").to_matrix()).to_euler()
            add_box(bm, p, (0.07, 0.75, 0.07), 0, rot_euler=e)

    return finalize_mesh(bm, "Catapult_Wireframe_Guide", [mats["wire"]], col, parent=root)


def build_arm_cube_and_capsule(col_arm, mats, root):
    pivot = bpy.data.objects.new("Catapult_SeesawArm_Pivot", None)
    pivot.location = (0.0, 0.0, 3.20)
    col_arm.objects.link(pivot)
    pivot.parent = root

    # --- Komponen 2: Tongkat/Lengan Pelontar Balok Panjang (Soal 2: Lp Balok = 2(pl+pt+lt)) ---
    # 1) Core inner spar (visible slightly even before reinforcement, or wrapped by Arm_Shell!)
    bm_core = bmesh.new()
    add_box(bm_core, (0.0, 0.0, 0.0), (0.42, 10.20, 0.34), 0)
    add_cyl(bm_core, (0.0, 0.0, 0.0), 0.30, 0.90, segs=12, mat_idx=1, rot_euler=(0.0, math.radians(90), 0.0))
    finalize_mesh(bm_core, "Catapult_Arm_InnerCore", [mats["wood_dark"], mats["metal_brass"]], col_arm, parent=pivot)

    # 2) Reinforced Corrugated Cardboard Balok Beam Shell (wraps entire beam + brass reinforcement straps)
    bm_beam = bmesh.new()
    add_box(bm_beam, (0.0, 0.0, 0.0), (0.86, 10.60, 0.64), 0)
    add_box(bm_beam, (0.0, 0.0, 0.34), (0.90, 10.40, 0.08), 1)
    for y_str in (-3.2, -1.6, 0.0, 1.6, 3.2):
        add_box(bm_beam, (0.0, y_str, 0.0), (0.94, 0.24, 0.72), 2)
    finalize_mesh(bm_beam, "Catapult_Arm_BalokShell", [mats["kraft"], mats["corrugated"], mats["metal_brass"]], col_arm, parent=pivot)

    # --- Komponen 1: Kotak Pemberat Kubus Ujung Belakang (Terbuka di Atas + Karung Pemberat, V = s^3) ---
    cube_anchor = bpy.data.objects.new("Catapult_CubeWeight_Anchor", None)
    cube_anchor.location = (0.0, -4.60, 0.32)
    col_arm.objects.link(cube_anchor)
    cube_anchor.parent = pivot

    s = 2.20
    wt = 0.14
    bm_cube = bmesh.new()
    # Floor & 4 open walls
    add_box(bm_cube, (0.0, 0.0, wt * 0.5), (s, s, wt), 0)
    add_box(bm_cube, (0.0, -s * 0.5 + wt * 0.5, s * 0.5), (s, wt, s), 0)
    add_box(bm_cube, (0.0, s * 0.5 - wt * 0.5, s * 0.5), (s, wt, s), 0)
    add_box(bm_cube, (-s * 0.5 + wt * 0.5, 0.0, s * 0.5), (wt, s - 2 * wt, s), 1)
    add_box(bm_cube, (s * 0.5 - wt * 0.5, 0.0, s * 0.5), (wt, s - 2 * wt, s), 1)
    # 4 Outward-folded open top cardboard flaps (wide flare clearly showing the interior!)
    for sy in (-1.0, 1.0):
        add_box(bm_cube, (0.0, sy * (s * 0.5 + 0.42), s + 0.14), (s * 0.92, 0.85, 0.08), 2, rot_euler=(sy * math.radians(-50), 0.0, 0.0))
    for sx in (-1.0, 1.0):
        add_box(bm_cube, (sx * (s * 0.5 + 0.36), 0.0, s + 0.18), (0.76, s * 0.88, 0.08), 2, rot_euler=(0.0, sx * math.radians(52), 0.0))
    # Brass corner reinforcement angles
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_box(bm_cube, (sx * s * 0.49, sy * s * 0.49, s * 0.5), (0.16, 0.16, s * 0.98), 3)
    finalize_mesh(bm_cube, "Catapult_CubeWeightBox_Shell", [mats["kraft"], mats["kraft_dark"], mats["corrugated"], mats["metal_brass"]], col_arm, parent=cube_anchor)

    # Inner weight cargo sacks clearly peeking neatly inside/above open top of cube box!
    bm_sacks = bmesh.new()
    for px, py, pz, rx, ry in [
        (-0.42, -0.35, 0.72, 0.1, 0.2),
        (0.42, -0.25, 0.78, -0.1, 0.4),
        (0.0, 0.35, 0.92, 0.2, -0.2),
        (-0.32, 0.05, 1.78, -0.15, 0.3),
        (0.32, -0.10, 1.85, 0.12, -0.25),
    ]:
        add_box(bm_sacks, (px, py, pz), (0.95, 0.92, 0.78), 0, rot_euler=(rx, ry, 0.15))
        # Tied neck/knot on sack
        add_cyl(bm_sacks, (px, py, pz + 0.44), 0.20, 0.24, segs=8, mat_idx=1)
    finalize_mesh(bm_sacks, "Catapult_CubeWeight_Sacks", [mats["sack_tan"], mats["rope"]], col_arm, parent=cube_anchor)

    # --- Front Cradle Dish holding the Ball Capsule ---
    bm_cradle = bmesh.new()
    add_cyl(bm_cradle, (0.0, 4.80, 0.42), 1.35, 0.30, segs=16, mat_idx=0, r_top=1.55)
    add_cyl(bm_cradle, (0.0, 4.80, 0.56), 1.48, 0.14, segs=16, mat_idx=1)
    finalize_mesh(bm_cradle, "Catapult_BallCradle_Ring", [mats["wood_dark"], mats["metal_brass"]], col_arm, parent=pivot)

    # --- Komponen 3: Kapsul Bola Kardus Berpintu Bundar (Ujung Depan, Soal 3: Lp Bola = 4 pi r^2) ---
    capsule_root = bpy.data.objects.new("Catapult_BallCapsule_Root", None)
    capsule_root.location = (0.0, 4.80, 1.85)
    col_arm.objects.link(capsule_root)
    capsule_root.parent = pivot

    # Hollow faceted papercraft sphere shell with REAL circular doorway + manifold watertight walls (zero see-through!)
    bm_ball = bmesh.new()
    rad = 1.55
    lat_rings = 10
    lon_segs = 18
    # Point round doorway South-Left toward players on Island 3 (with parent rot 0 Y: Blender +Y = South)
    door_dir = Vector((-0.52, 0.82, -0.18)).normalized()
    door_cos_cutoff = math.cos(math.radians(36.0))

    outer_grid = {}
    inner_grid = {}
    thick = 0.14
    for i in range(lat_rings + 1):
        # Clamp tiny polar offset so pole vertices never collapse to degenerate zero-area faces
        t_lat = i / lat_rings
        phi = -math.pi * 0.485 + math.pi * 0.97 * t_lat
        for j in range(lon_segs):
            theta = (j / lon_segs) * math.pi * 2.0
            n = Vector((math.cos(phi) * math.sin(theta), math.cos(phi) * math.cos(theta), math.sin(phi)))
            outer_grid[(i, j)] = bm_ball.verts.new(n * rad)
            inner_grid[(i, j)] = bm_ball.verts.new(n * (rad - thick))

    outer_faces = []
    inner_faces = []
    included = set()
    for i in range(lat_rings):
        for j in range(lon_segs):
            jn = (j + 1) % lon_segs
            phi_m = -math.pi * 0.485 + math.pi * 0.97 * ((i + 0.5) / lat_rings)
            theta_m = ((j + 0.5) / lon_segs) * math.pi * 2.0
            nm = Vector((math.cos(phi_m) * math.sin(theta_m), math.cos(phi_m) * math.cos(theta_m), math.sin(phi_m)))
            if nm.dot(door_dir) > door_cos_cutoff:
                continue  # Leave round doorway completely open!

            included.add((i, j))
            m_idx = 0 if (i + j) % 3 != 0 else 1
            if i == 5:
                m_idx = 2  # Gold equator band
            fo = bm_ball.faces.new((outer_grid[(i, j)], outer_grid[(i + 1, j)], outer_grid[(i + 1, jn)], outer_grid[(i, jn)]))
            fo.material_index = m_idx
            outer_faces.append(fo)

            fi = bm_ball.faces.new((inner_grid[(i, j)], inner_grid[(i, jn)], inner_grid[(i + 1, jn)], inner_grid[(i + 1, j)]))
            fi.material_index = 3
            inner_faces.append(fi)

    # Cap top and bottom poles so sphere is 100% solid watertight
    bm_ball.faces.new([outer_grid[(0, j)] for j in reversed(range(lon_segs))]).material_index = 0
    bm_ball.faces.new([outer_grid[(lat_rings, j)] for j in range(lon_segs)]).material_index = 0
    bm_ball.faces.new([inner_grid[(0, j)] for j in range(lon_segs)]).material_index = 3
    bm_ball.faces.new([inner_grid[(lat_rings, j)] for j in reversed(range(lon_segs))]).material_index = 3

    # Stitch outer <-> inner doorway thickness walls cleanly around the cutout perimeter!
    for i, j in included:
        jn = (j + 1) % lon_segs
        if (i - 1, j) not in included and i > 0:
            f = bm_ball.faces.new((outer_grid[(i, j)], outer_grid[(i, jn)], inner_grid[(i, jn)], inner_grid[(i, j)]))
            f.material_index = 2
        if (i + 1, j) not in included and i < lat_rings - 1:
            f = bm_ball.faces.new((outer_grid[(i + 1, jn)], outer_grid[(i + 1, j)], inner_grid[(i + 1, j)], inner_grid[(i + 1, jn)]))
            f.material_index = 2
        if (i, (j - 1) % lon_segs) not in included:
            f = bm_ball.faces.new((outer_grid[(i + 1, j)], outer_grid[(i, j)], inner_grid[(i, j)], inner_grid[(i + 1, j)]))
            f.material_index = 2
        if (i, jn) not in included:
            f = bm_ball.faces.new((outer_grid[(i, jn)], outer_grid[(i + 1, jn)], inner_grid[(i + 1, jn)], inner_grid[(i, jn)]))
            f.material_index = 2

    # Explicitly orient outer normals outward & inner normals inward (zero inverted backfaces!)
    bm_ball.normal_update()
    for fo in outer_faces:
        if fo.normal.dot(fo.calc_center_median()) < 0:
            fo.normal_flip()
    for fi in inner_faces:
        if fi.normal.dot(fi.calc_center_median()) > 0:
            fi.normal_flip()

    # Circular doorway porthole collar ring framing the opening cleanly
    ring_segs = 14
    r_hole = rad * math.sin(math.radians(36.0))
    dist_c = rad * math.cos(math.radians(36.0))
    door_rot = door_dir.to_track_quat("Z", "Y").to_euler()
    for k in range(ring_segs):
        ang = (k / ring_segs) * math.pi * 2.0
        p_local = Vector((math.cos(ang) * r_hole, math.sin(ang) * r_hole, dist_c))
        p_world = Euler(door_rot, "XYZ").to_matrix() @ p_local
        add_box(bm_ball, p_world, (0.28, 0.28, 0.22), 2, rot_euler=door_rot)

    # Flat cushioned interior floor disc inside the ball capsule
    add_cyl(bm_ball, (0.0, 0.0, -0.78), 1.22, 0.16, segs=14, mat_idx=3)
    finalize_mesh(bm_ball, "Catapult_BallCapsule_Shell", [mats["kraft"], mats["sphere_teal"], mats["sphere_gold"], mats["kraft_dark"]], col_arm, parent=capsule_root, recalc_normals=False)

    # Hinged Circular Hatch Door (hinged cleanly at bottom rim; local +X = hinge axis, local +Z = outward normal)
    rot_m = Euler(door_rot, "XYZ").to_matrix()
    hinge_pos = rot_m @ Vector((0.0, -r_hole, dist_c + 0.04))
    door_pivot = bpy.data.objects.new("BallDoor_HingePivot", None)
    door_pivot.location = hinge_pos
    door_pivot.rotation_euler = door_rot
    col_arm.objects.link(door_pivot)
    door_pivot.parent = capsule_root

    bm_door = bmesh.new()
    # Center circular hatch sits +r_hole above hinge in local door space (+Y = up in door local space, +Z = outward!)
    add_cyl(bm_door, (0.0, r_hole, 0.0), r_hole * 0.95, 0.12, segs=16, mat_idx=0)
    add_cyl(bm_door, (0.0, r_hole, 0.08), r_hole * 0.50, 0.06, segs=12, mat_idx=1)
    finalize_mesh(bm_door, "Catapult_BallDoor_Hatch", [mats["sphere_gold"], mats["pump_blue"]], col_arm, parent=door_pivot)

    return pivot, capsule_root, door_pivot


def build_pneumatics_bellows_and_valve(col_pneu, mats, root, arm_pivot):
    # 1. Twin Blue Pumps (L & R behind the fulcrum, ready for Poly & Olly alternating jumps!)
    for tag, px in (("L", -3.4), ("R", 3.4)):
        p_root = bpy.data.objects.new(f"Catapult_Pump_{tag}", None)
        p_root.location = (px, -5.8, 0.0)
        col_pneu.objects.link(p_root)
        p_root.parent = root

        bm_base = bmesh.new()
        add_cyl(bm_base, (0.0, 0.0, 0.12), 1.05, 0.24, segs=16, mat_idx=0)
        add_cyl(bm_base, (0.0, 0.0, 0.42), 0.72, 0.46, segs=14, mat_idx=1)
        finalize_mesh(bm_base, f"PumpBase_{tag}", [mats["metal_dark"], mats["hose_blue"]], col_pneu, parent=p_root)

        bm_cap = bmesh.new()
        add_cyl(bm_cap, (0.0, 0.0, 0.78), 0.96, 0.28, segs=16, mat_idx=0)
        add_cyl(bm_cap, (0.0, 0.0, 0.94), 0.74, 0.06, segs=16, mat_idx=1)
        finalize_mesh(bm_cap, f"PumpCap_{tag}", [mats["pump_blue"], mats["pump_cyan"]], col_pneu, parent=p_root)

        # Smooth blue pneumatic hose running directly from Pump base straight to Accordion Bellows base manifold!
        bm_hose = bmesh.new()
        p0 = Vector((px, -5.8, 0.30))
        p1 = Vector((px * 0.55, -5.5, 0.26))
        p2 = Vector((px * 0.22, -5.0, 0.24))
        p3 = Vector((0.0, -4.6, 0.24))
        steps = 12
        for i in range(steps):
            t0 = i / steps
            t1 = (i + 1) / steps
            u0, u1 = 1.0 - t0, 1.0 - t1
            pt0 = (u0**3) * p0 + 3 * (u0**2) * t0 * p1 + 3 * u0 * (t0**2) * p2 + (t0**3) * p3
            pt1 = (u1**3) * p0 + 3 * (u1**2) * t1 * p1 + 3 * u1 * (t1**2) * p2 + (t1**3) * p3
            delta = pt1 - pt0
            mid = 0.5 * (pt0 + pt1)
            rot = delta.normalized().to_track_quat("Z", "Y").to_euler()
            add_cyl(bm_hose, mid, 0.14 if i % 2 == 0 else 0.17, delta.length * 1.12, segs=10, mat_idx=0, rot_euler=rot)
        finalize_mesh(bm_hose, f"Catapult_BlueHose_{tag}", [mats["hose_blue"]], col_pneu, parent=root)

    # 2. Rigged Accordion Bellows under the Cube Weight Box (y = -4.60, base on ground Z=0..3.0!)
    bellows_root = bpy.data.objects.new("Catapult_AccordionBellows_Root", None)
    bellows_root.location = (0.0, -4.60, 0.0)
    col_pneu.objects.link(bellows_root)
    bellows_root.parent = root

    # Heavy ground manifold base plate
    bm_bbase = bmesh.new()
    add_box(bm_bbase, (0.0, 0.0, 0.16), (2.40, 2.40, 0.32), 0)
    add_cyl(bm_bbase, (0.0, 0.0, 0.34), 1.05, 0.10, segs=16, mat_idx=1)
    finalize_mesh(bm_bbase, "Bellows_BasePlate", [mats["metal_dark"], mats["metal_brass"]], col_pneu, parent=bellows_root)

    # 6 Stacked Accordion Pleats rigged via 2-bone Armature (Bellows_RootBone + Bellows_TopPlunger)
    arm_data = bpy.data.armatures.new("Bellows_ArmatureData")
    arm_obj = bpy.data.objects.new("Bellows_Armature", arm_data)
    col_pneu.objects.link(arm_obj)
    arm_obj.parent = bellows_root
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")
    b0 = arm_data.edit_bones.new("Bellows_BaseBone")
    b0.head = (0.0, 0.0, 0.36)
    b0.tail = (0.0, 0.0, 1.30)
    b1 = arm_data.edit_bones.new("Bellows_TopPlungerBone")
    b1.head = (0.0, 0.0, 1.30)
    b1.tail = (0.0, 0.0, 2.60)
    b1.parent = b0
    bpy.ops.object.mode_set(mode="OBJECT")

    bm_bel = bmesh.new()
    rings = 13  # 6 full accordion folds spanning z = 0.36 .. 2.76m in neutral rest
    z_min, z_max = 0.36, 2.76
    ring_verts = []
    segs = 14
    for r in range(rings):
        t = r / (rings - 1)
        zr = z_min + (z_max - z_min) * t
        rad = 0.98 if r % 2 == 0 else 0.68
        vs = []
        for s in range(segs):
            ang = (s / segs) * math.pi * 2.0
            vs.append(bm_bel.verts.new((math.cos(ang) * rad, math.sin(ang) * rad, zr)))
        ring_verts.append((vs, t))

    for r in range(rings - 1):
        vs0, _ = ring_verts[r]
        vs1, _ = ring_verts[r + 1]
        m_i = 0 if r % 2 == 0 else 1
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm_bel.faces.new((vs0[s], vs0[sn], vs1[sn], vs1[s]))
            f.material_index = m_i
    # Top brass plunger cap
    add_cyl(bm_bel, (0.0, 0.0, z_max + 0.12), 1.05, 0.24, segs=16, mat_idx=2)

    bel_obj = finalize_mesh(bm_bel, "Catapult_Bellows_SkinnedMesh", [mats["bellows_cyan"], mats["pump_blue"], mats["metal_brass"]], col_pneu, parent=arm_obj)
    vg_bot = bel_obj.vertex_groups.new(name="Bellows_BaseBone")
    vg_top = bel_obj.vertex_groups.new(name="Bellows_TopPlungerBone")
    for v in bel_obj.data.vertices:
        t = max(0.0, min(1.0, (v.co.z - z_min) / (z_max - z_min)))
        vg_bot.add([v.index], 1.0 - t, "REPLACE")
        vg_top.add([v.index], t, "REPLACE")
    mod = bel_obj.modifiers.new(name="Armature", type="ARMATURE")
    mod.object = arm_obj

    # 3. Pressure Manometer Dial (+X side near bellows, dial faces +Y South toward players at 0 Y parent!)
    mano_root = bpy.data.objects.new("Catapult_PressureManometer", None)
    mano_root.location = (2.25, -4.60, 0.0)
    col_pneu.objects.link(mano_root)
    mano_root.parent = root

    bm_m = bmesh.new()
    add_cyl(bm_m, (0.0, 0.0, 0.90), 0.12, 1.80, segs=10, mat_idx=0)
    # Dial casing facing +Y (South toward player camera!)
    add_cyl(bm_m, (0.0, 0.0, 1.95), 0.72, 0.24, segs=18, mat_idx=1, rot_euler=(math.radians(90), 0.0, 0.0))
    add_cyl(bm_m, (0.0, 0.06, 1.95), 0.60, 0.16, segs=18, mat_idx=2, rot_euler=(math.radians(90), 0.0, 0.0))
    # Yellow mid zone & Bright Green READY ("SIAP") arc segments on gauge face
    for k in range(6):
        ang = math.radians(-20 + k * 22)
        m_z = 3 if k < 3 else 4
        add_box(bm_m, (math.sin(ang) * 0.42, 0.15, 1.95 + math.cos(ang) * 0.42), (0.14, 0.04, 0.14), m_z, rot_euler=(0.0, ang, 0.0))
    finalize_mesh(bm_m, "Manometer_StandAndDial", [mats["wood_dark"], mats["metal_brass"], mats["gauge_face"], mats["gauge_yellow"], mats["gauge_green"]], col_pneu, parent=mano_root)

    needle_piv = bpy.data.objects.new("Manometer_NeedlePivot", None)
    needle_piv.location = (0.0, 0.18, 1.95)
    col_pneu.objects.link(needle_piv)
    needle_piv.parent = mano_root
    bm_n = bmesh.new()
    add_box(bm_n, (0.0, 0.0, 0.20), (0.06, 0.04, 0.46), 0)
    add_cyl(bm_n, (0.0, 0.0, 0.0), 0.10, 0.08, segs=10, mat_idx=1, rot_euler=(math.radians(90), 0.0, 0.0))
    finalize_mesh(bm_n, "Manometer_Needle", [mats["lever_red"], mats["metal_dark"]], col_pneu, parent=needle_piv)

    # 4. Tuas Merah Quick-Release Exhaust Valve (to the LEFT of bellows base!)
    valve_root = bpy.data.objects.new("Catapult_ExhaustRedValve", None)
    valve_root.location = (-2.05, -4.60, 0.0)
    col_pneu.objects.link(valve_root)
    valve_root.parent = root

    bm_v = bmesh.new()
    add_box(bm_v, (0.0, 0.0, 0.35), (0.70, 0.70, 0.70), 0)
    # Pipe connecting into bellows base + exhaust horn pointing -X left for PSSHHH steam burst!
    add_cyl(bm_v, (0.65, 0.0, 0.28), 0.16, 1.10, segs=10, mat_idx=1, rot_euler=(0.0, math.radians(90), 0.0))
    add_cyl(bm_v, (-0.52, 0.0, 0.42), 0.18, 0.45, segs=12, mat_idx=1, rot_euler=(0.0, math.radians(90), 0.0), r_top=0.28)
    finalize_mesh(bm_v, "ExhaustValve_Housing", [mats["metal_dark"], mats["metal_brass"]], col_pneu, parent=valve_root)

    lever_piv = bpy.data.objects.new("Exhaust_RedLeverPivot", None)
    lever_piv.location = (0.0, 0.0, 0.70)
    col_pneu.objects.link(lever_piv)
    lever_piv.parent = valve_root
    bm_lv = bmesh.new()
    add_box(bm_lv, (0.0, 0.0, 0.48), (0.14, 0.14, 0.96), 0)
    add_cyl(bm_lv, (0.0, 0.0, 0.98), 0.15, 0.28, segs=10, mat_idx=1, rot_euler=(0.0, math.radians(90), 0.0))
    finalize_mesh(bm_lv, "Exhaust_RedLeverHandle", [mats["lever_red"], mats["lever_red"]], col_pneu, parent=lever_piv)

    return arm_obj


def setup_preview_render(col_wire, root, arm_pivot):
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except Exception:
        scene.render.engine = "CYCLES"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720

    world = bpy.data.worlds.new("CatapultPreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.64, 0.82, 0.95, 1.0)
        bg.inputs["Strength"].default_value = 0.95

    sun_data = bpy.data.lights.new("PreviewSun", type="SUN")
    sun_data.energy = 3.2
    sun = bpy.data.objects.new("PreviewSun", sun_data)
    scene.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(48), math.radians(-24), math.radians(36))

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    d = (Vector((0.0, -0.5, 2.7)) - Vector((-15.5, 16.5, 10.6))).normalized()
    cam.location = (-15.5, 16.5, 10.6)
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

    col_wire.hide_render = True
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "ch4_catapult_launcher_preview.png")
    bpy.ops.render.render(write_still=True)

    col_wire.hide_render = False
    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.objects.remove(sun, do_unlink=True)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                sp = area.spaces.active
                if sp and hasattr(sp, "shading"):
                    sp.shading.type = "MATERIAL"


def main():
    clear_scene()
    mats = build_materials()

    col_root = ensure_collection("CatapultLauncher_Rigged")
    col_base = ensure_collection("01_Base_And_FulcrumStand", col_root)
    col_wire = ensure_collection("01b_Wireframe_Guide", col_root)
    col_arm = ensure_collection("02_SeesawArm_And_Components", col_root)
    col_pneu = ensure_collection("03_Pneumatics_Pump_Bellows_Valve", col_root)

    root = bpy.data.objects.new("CatapultLauncher_Root", None)
    col_root.objects.link(root)

    build_fulcrum_stand(col_base, mats, root)
    build_wireframe_guide(col_wire, mats, root)
    arm_pivot, _, _ = build_arm_cube_and_capsule(col_arm, mats, root)
    build_pneumatics_bellows_and_valve(col_pneu, mats, root, arm_pivot)

    setup_preview_render(col_wire, root, arm_pivot)

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[OK] Saved {BLEND_PATH}")


if __name__ == "__main__":
    main()
