"""Build Chapter 3: Arid Canyon & Desert Ruins — Bespoke Desert Mechanics Kit (.blend).

Replaces all remaining Unity CreatePrimitive placeholders & borrowed Ch1 props in SC_Chapter3-Revisi.unity
with 13 handcrafted Tearaway Unfolded papercraft desert assets (1 unit = 1 meter, flat-shaded, zero N-gons):
  1. Ch3_SunAltar_Switch         (Base + Cap child pivot)
  2. Ch3_VictorySeal_Plate       (Rim + Cap child pivot)
  3. Ch3_RuinedRecallBridge      (6 modular fractured chunks, per-chunk center pivot, stone/cedar/gold)
  4. Ch3_Quicksand_Slab          (Stepped swirling sand funnel + crimson corner tabs)
  5. Ch3_Mirage_RestIsland       (Stratified floating cliff outcrop)
  6. Ch3_CitadelExitGate_Door    (Monumental stone double-door + X cedar braces + sunburst seal)
  7. Ch3_Gateway_Lintel          (Tiered carved lintel + hanging crimson/gold pennants)
  8. Ch3_DesertSignBoard         (Wood/stone frame signboard, flat front face for TextMeshPro)
  9. Ch3_StarCoin_Desert         (Embossed 8-point desert sun medallion, origin centered)
 10. Ch3_WindFloor_Chevron       (Flat chevron directional runner, desert wind warning)
 11. Ch3_WindTower_SupportPillar (Stratified rock buttress extending down -24m)
 12. Ch3_ShockwavePillar_Desert  (Base obelisk-anvil + floating Orb crystal child pivot)
 13. Ch3_Checkpoint_Banner       (Stone cairn + cedar staff + cyan/gold swallow-tail flag)

Usage:
    D:\\Tools\\Blender\\blender.exe --background --python Tools/Blender/build_ch3_desert_mechanics.py
"""

import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

_BLENDER_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch3_desert_mechanics_kit.blend")
RENDER_DIR = r"C:\Users\T\.gemini\antigravity\brain\d0f784cc-f5c5-44f0-afa5-2595eac1f67e"


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(bpy.data.collections):
        bpy.data.collections.remove(col)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)
    for cam in list(bpy.data.cameras):
        bpy.data.cameras.remove(cam)
    for lt in list(bpy.data.lights):
        bpy.data.lights.remove(lt)


def get_col(name, parent=None):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name)
        (bpy.context.scene.collection if parent is None else parent).children.link(c)
    return c


def create_empty(name, col, location=(0, 0, 0)):
    o = bpy.data.objects.new(name, None)
    o.location = location
    col.objects.link(o)
    return o


def make_mat(name, rgba, roughness=0.80, metallic=0.0, emission=None, emission_strength=0.0, alpha=1.0):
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
    # Exact 1:1 names with Chapter3CanyonAtmosphereBuilder.cs for zero-friction Unity material remap!
    return {
        "sandstone_light": make_mat("Mat_Ch3_SandstoneLight", (0.87, 0.61, 0.34, 1.0), 0.84),
        "sandstone_mid":   make_mat("Mat_Ch3_SandstoneMid",   (0.79, 0.43, 0.27, 1.0), 0.86),
        "terracotta":      make_mat("Mat_Ch3_Terracotta",     (0.68, 0.31, 0.20, 1.0), 0.86),
        "terracotta_dark": make_mat("Mat_Ch3_TerracottaDark", (0.35, 0.23, 0.28, 1.0), 0.88),
        "sand_flap":       make_mat("Mat_Ch3_SandFlap",       (0.93, 0.72, 0.44, 1.0), 0.82),
        "moss_stone":      make_mat("Mat_Ch3_MossStone",      (0.38, 0.48, 0.40, 1.0), 0.86),
        "cedar_wood":      make_mat("Mat_Ch3_CedarWood",      (0.48, 0.26, 0.16, 1.0), 0.84),
        "crimson_cloth":   make_mat("Mat_Ch3_CrimsonCloth",   (0.86, 0.22, 0.19, 1.0), 0.74),
        "chevron_gold":    make_mat("Mat_Ch3_ChevronGold",    (0.98, 0.75, 0.22, 1.0), 0.62, emission=(0.35, 0.24, 0.04), emission_strength=0.6),
        "cloth_cream":     make_mat("Mat_Ch3_ClothCream",     (0.94, 0.89, 0.78, 1.0), 0.82),
        "oasis_cyan":      make_mat("Mat_Ch3_OasisCyan",      (0.14, 0.71, 0.69, 1.0), 0.22, alpha=0.84),
        "amber_glow":      make_mat("Mat_Ch3_AmberGlow",      (1.00, 0.68, 0.18, 1.0), 0.45, emission=(1.0, 0.65, 0.16), emission_strength=1.4),
        "saffron_wind":    make_mat("Mat_Ch3_SaffronWind",    (0.98, 0.64, 0.24, 1.0), 0.58, emission=(0.95, 0.52, 0.16), emission_strength=0.9),
        "coin_gold":       make_mat("Mat_Ch3_CoinGold",       (1.00, 0.84, 0.24, 1.0), 0.35, metallic=0.70, emission=(0.65, 0.48, 0.08), emission_strength=0.7),
    }


def _tag_faces(bm, vset, mat_idx):
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx


def add_box(bm, center, size, mat_idx=0, taper_top=1.0, rot_euler=(0.0, 0.0, 0.0)):
    sx, sy, sz = size
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        x = v.co.x * sx
        y = v.co.y * sy
        z = v.co.z * sz
        if v.co.z > 0.0 and abs(taper_top - 1.0) > 1e-4:
            x *= taper_top
            y *= taper_top
        v.co = Vector((x, y, z))
    if any(abs(a) > 1e-5 for a in rot_euler):
        rot_m = Euler(rot_euler, "XYZ").to_matrix().to_4x4()
        bmesh.ops.transform(bm, matrix=rot_m, verts=verts)
    bmesh.ops.translate(bm, vec=Vector(center), verts=verts)
    _tag_faces(bm, set(verts), mat_idx)


def add_prism(bm, center, r_bot, r_top, height, segs=8, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=True, segments=segs,
        radius1=r_bot, radius2=r_top, depth=height, matrix=xf
    )
    _tag_faces(bm, set(res["verts"]), mat_idx)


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


def add_chevron_arrow(bm, center, width, length, thickness, mat_idx=0, rot_z=0.0):
    """Add a crisp flat V-chevron pointing +Y in Blender (+Z forward in Unity) with seamless center apex."""
    cx, cy, cz = center
    arm_w = max(0.32, length * 0.34)
    # Overlap slightly past center so the two diagonal arms fuse into one razor-sharp apex
    dx = width * 0.50
    dy = length * 0.72
    arm_len = math.hypot(dx, dy) + arm_w * 0.52
    yaw = math.atan2(dy, dx)
    ca, sa = math.cos(rot_z), math.sin(rot_z)
    for side in (-1.0, 1.0):
        lx = side * width * 0.24
        ly = -arm_w * 0.08
        wx = cx + lx * ca - ly * sa
        wy = cy + lx * sa + ly * ca
        add_box(bm, (wx, wy, cz), (arm_len, arm_w, thickness), mat_idx=mat_idx,
                rot_euler=(0.0, 0.0, rot_z - side * yaw))


def finalize(bm, name, materials, col, parent=None, location=(0, 0, 0)):
    # Enforce zero N-gons, recalculate outward normals, flat-shaded crisp Tearaway papercraft look!
    ngons = [f for f in bm.faces if len(f.verts) > 4]
    if ngons:
        bmesh.ops.triangulate(bm, faces=ngons)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = False
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for mat in materials:
        mesh.materials.append(mat)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    col.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    return obj


# =============================================================================
# 13 BESPOKE DESERT MECHANICS ASSETS
# =============================================================================

def build_sun_altar_switch(col, mats, loc):
    """Tombol Sun Altar untuk MirageRelayBridge (bottom-center Z=0, Base + Cap terpisah)."""
    root = create_empty("Ch3_SunAltar_Switch", col, loc)
    bm_b = bmesh.new()
    # Stepped octagonal base + 8 carved sun-ray corner spurs
    add_prism(bm_b, (0, 0, 0.11), 1.62, 1.50, 0.22, segs=8, mat_idx=0)
    add_prism(bm_b, (0, 0, 0.25), 1.38, 1.28, 0.10, segs=8, mat_idx=1)
    for i in range(8):
        ang = i * (math.tau / 8.0)
        rx, ry = math.cos(ang) * 1.44, math.sin(ang) * 1.44
        add_box(bm_b, (rx, ry, 0.20), (0.34, 0.20, 0.22), mat_idx=(2 if i % 2 == 0 else 3),
                taper_top=0.55, rot_euler=(0.0, 0.0, ang))
    finalize(bm_b, "SunAltar_Base", [mats["terracotta_dark"], mats["sandstone_mid"], mats["terracotta"], mats["cedar_wood"]], col, root)

    cap = create_empty("SunAltar_Cap", col, (0, 0, 0.28))
    cap.parent = root
    bm_c = bmesh.new()
    add_prism(bm_c, (0, 0, 0.07), 1.12, 1.04, 0.14, segs=8, mat_idx=0)
    add_prism(bm_c, (0, 0, 0.145), 0.78, 0.74, 0.03, segs=8, mat_idx=1)
    add_prism(bm_c, (0, 0, 0.165), 0.42, 0.36, 0.04, segs=8, mat_idx=0)
    for i in range(4):
        ang = i * (math.pi * 0.25)
        add_box(bm_c, (0, 0, 0.16), (1.18, 0.16, 0.03), mat_idx=0, rot_euler=(0.0, 0.0, ang))
    finalize(bm_c, "SunAltar_Cap_Mesh", [mats["chevron_gold"], mats["oasis_cyan"]], col, cap)
    return root


def build_victory_seal_plate(col, mats, loc):
    """Pelat Twin Victory Seals (● + ■) bergaya batu reruntuhan gurun (Rim + Cap terpisah)."""
    root = create_empty("Ch3_VictorySeal_Plate", col, loc)
    bm_r = bmesh.new()
    add_box(bm_r, (0, 0, 0.10), (2.60, 2.60, 0.20), mat_idx=0, taper_top=0.94)
    add_box(bm_r, (0, 0, 0.21), (2.28, 2.28, 0.08), mat_idx=1)
    # 4 corner bastions & gold inlay brackets
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_box(bm_r, (sx * 1.14, sy * 1.14, 0.24), (0.46, 0.46, 0.28), mat_idx=2, taper_top=0.78)
            add_box(bm_r, (sx * 0.92, sy * 0.92, 0.255), (0.28, 0.28, 0.04), mat_idx=3, rot_euler=(0.0, 0.0, math.pi * 0.25))
    # Cedar clamping straps on edges
    for side in (-1.0, 1.0):
        add_box(bm_r, (0, side * 1.24, 0.18), (0.95, 0.16, 0.18), mat_idx=4)
        add_box(bm_r, (side * 1.24, 0, 0.18), (0.16, 0.95, 0.18), mat_idx=4)
    finalize(bm_r, "VictorySeal_Rim", [mats["terracotta_dark"], mats["sandstone_mid"], mats["terracotta"], mats["chevron_gold"], mats["cedar_wood"]], col, root)

    cap = create_empty("VictorySeal_Cap", col, (0, 0, 0.22))
    cap.parent = root
    bm_c = bmesh.new()
    add_box(bm_c, (0, 0, 0.07), (1.92, 1.92, 0.14), mat_idx=0, taper_top=0.94)
    add_box(bm_c, (0, 0, 0.145), (1.64, 1.64, 0.025), mat_idx=1)
    add_box(bm_c, (0, 0, 0.155), (1.42, 1.42, 0.025), mat_idx=0)
    finalize(bm_c, "VictorySeal_Cap_Mesh", [mats["chevron_gold"], mats["cloth_cream"]], col, cap)
    return root


def build_ruined_recall_bridge(col, mats, loc, width=6.6, length=10.0, thickness=0.56, num_chunks=6):
    """Jembatan batu-kayu gurun rusak (top-center Z=0) terpecah jadi 6 keping modular (pivot per keping!).
    Saat default di Unity, tiap keping jatuh miring ke bawah; saat Sun Altar ditekan, tersusun kembali!
    """
    root = create_empty("Ch3_RuinedRecallBridge", col, loc)
    seg_len = length / float(num_chunks)
    # Deterministic minor stone seam wobble for authentic ancient fractured look while staying flush when assembled
    seam_patterns = [
        ( 0.14, -0.10), (-0.12,  0.14), ( 0.10, -0.14),
        (-0.14,  0.10), ( 0.12, -0.08), (-0.10,  0.12),
    ]
    mat_list = [
        mats["sandstone_light"], mats["sandstone_mid"], mats["cedar_wood"],
        mats["terracotta"], mats["terracotta_dark"], mats["chevron_gold"]
    ]

    for i in range(num_chunks):
        cy = -length * 0.5 + (i + 0.5) * seg_len
        chunk_name = f"BridgeChunk_{i}"
        chunk_obj_bm = bmesh.new()
        w_l, w_r = seam_patterns[i % len(seam_patterns)]
        # Slight overlap notch so assembled chunks interlock seamlessly with visible crisp stone bevel seams
        c_len = seg_len - 0.05
        main_mat = 0 if i % 2 == 0 else 1
        alt_mat = 1 if i % 2 == 0 else 0

        # Core thick sandstone slab (top exactly at Z=0!)
        res = bmesh.ops.create_cube(chunk_obj_bm, size=1.0)
        for v in res["verts"]:
            vx = v.co.x * width
            vy = v.co.y * c_len
            vz = v.co.z * thickness - thickness * 0.5
            # Slight interlocking diagonal fracture offset on front/back edges
            if v.co.y > 0:
                vy += (w_r if v.co.x > 0 else w_l) * 0.55
            else:
                vy += (-w_l if v.co.x > 0 else -w_r) * 0.55
            # Slight taper inward at bottom so undersides look like chunky hand-cut masonry blocks
            if v.co.z < 0:
                vx *= 0.94
                vy *= 0.90
            v.co = Vector((vx, vy, vz))
        _tag_faces(chunk_obj_bm, set(res["verts"]), main_mat)

        # Clean alternating stone flagstones on top surface (tanpa tanda panah chevron!)
        for side_idx, sx in enumerate((-1.0, 1.0)):
            fx = sx * (width * 0.21)
            fy = (0.10 if (i + side_idx) % 2 == 0 else -0.10)
            add_box(chunk_obj_bm, (fx, fy, -0.008), (width * 0.34, c_len * 0.72, 0.036),
                    mat_idx=alt_mat, taper_top=0.96)

        # Subtle flat golden rune strip in center seam
        if i % 2 == 1:
            add_box(chunk_obj_bm, (0, 0, 0.014), (0.58, c_len * 0.50, 0.028), mat_idx=5)

        # Broken cedar side timber beams & staggered terracotta ruin curb blocks
        for sx in (-1.0, 1.0):
            beam_len = c_len * (0.94 if (i + (1 if sx > 0 else 0)) % 2 == 0 else 0.78)
            add_box(chunk_obj_bm, (sx * (width * 0.47), 0, -thickness * 0.42),
                    (0.46, beam_len, thickness * 1.12), mat_idx=2)
            # Short cracked curb stone on one/both sides (alternating silhouette per chunk!)
            if (i + (0 if sx < 0 else 1)) % 3 != 0:
                ch = 0.26 + 0.08 * ((i + 1) % 2)
                add_box(chunk_obj_bm, (sx * (width * 0.46), (0.12 if sx > 0 else -0.10), ch * 0.5),
                        (0.36, c_len * 0.56, ch), mat_idx=3, taper_top=0.74)

        # Jagged underside stone keel / rib hanging beneath chunk (makes tumbling chunks look awesome!)
        rib_depth = 0.34 + 0.14 * ((i * 2) % 3)
        add_box(chunk_obj_bm, (0, 0, -thickness - rib_depth * 0.5),
                (width * 0.84, c_len * 0.62, rib_depth), mat_idx=4, taper_top=1.18)

        # Pivot placed right at (0, cy, 0) in root local space!
        finalize(chunk_obj_bm, chunk_name, mat_list, col, parent=root, location=(0.0, cy, 0.0))

    return root


def build_quicksand_slab(col, mats, loc, size=5.0, thickness=0.58):
    """Lempeng pasir hisap khusus Ch3 (top-center Z=0) — cekungan pasir berlapis + tab merah bahaya."""
    root = create_empty("Ch3_Quicksand_Slab", col, loc)
    bm = bmesh.new()
    # Outer cracked sandstone frame
    add_box(bm, (0, 0, -thickness * 0.5), (size, size, thickness), mat_idx=0, taper_top=0.96)
    # Heavy tapered keel plunging underneath so sinking looks grounded & weighty
    add_box(bm, (0, 0, -thickness - 0.32), (size * 0.80, size * 0.80, 0.64), mat_idx=1, taper_top=0.66)
    add_box(bm, (0, 0, -thickness - 0.72), (size * 0.44, size * 0.44, 0.26), mat_idx=1, taper_top=0.52)
    # Raised outer stone lip (4 notched edge bars)
    lip_h = 0.14
    half = size * 0.44
    for s in (-1.0, 1.0):
        add_box(bm, (0, s * half, lip_h * 0.4), (size * 0.92, 0.54, lip_h), mat_idx=2, taper_top=0.88)
        add_box(bm, (s * half, 0, lip_h * 0.4), (0.54, size * 0.78, lip_h), mat_idx=2, taper_top=0.88)
    # Stepped swirling sand funnel layers right at top center (unmistakable quicksand!)
    add_prism(bm, (0, 0, 0.01), size * 0.38, size * 0.34, 0.04, segs=8, mat_idx=3)
    add_prism(bm, (0, 0, 0.025), size * 0.26, size * 0.21, 0.03, segs=8, mat_idx=0, rot_euler=(0, 0, 0.39))
    add_prism(bm, (0, 0, 0.03), size * 0.13, size * 0.09, 0.02, segs=8, mat_idx=2)
    # 4 Crimson warning corner tabs (visual cue: sinks under weight!)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_box(bm, (sx * size * 0.42, sy * size * 0.42, 0.09), (0.56, 0.56, 0.14), mat_idx=4, taper_top=0.72)
    finalize(bm, "Quicksand_Slab_Mesh", [mats["sandstone_mid"], mats["terracotta_dark"], mats["terracotta"], mats["sand_flap"], mats["crimson_cloth"]], col, root)
    return root


def build_mirage_rest_island(col, mats, loc, width=6.8, length=4.4):
    """Pulau transit tengah jurang Mirage Adv 1 (top-center Z=0) — tebing batu berlapis meruncing."""
    root = create_empty("Ch3_Mirage_RestIsland", col, loc)
    bm = bmesh.new()
    # Flat walkable top deck at Z=0
    add_box(bm, (0, 0, -0.35), (width, length, 0.70), mat_idx=0, taper_top=1.0)
    # Subtle golden trim border around top
    add_box(bm, (0, 0, 0.01), (width * 0.90, length * 0.84, 0.04), mat_idx=3)
    add_box(bm, (0, 0, 0.02), (width * 0.80, length * 0.70, 0.03), mat_idx=0)
    # Stratified rock cliff layers tapering downward
    add_box(bm, (0, 0, -1.05), (width * 0.88, length * 0.86, 0.90), mat_idx=1, taper_top=1.12)
    add_box(bm, (0, 0, -1.95), (width * 0.62, length * 0.62, 1.10), mat_idx=2, taper_top=1.28)
    add_box(bm, (0, 0, -2.75), (width * 0.34, length * 0.34, 0.85), mat_idx=2, taper_top=1.42)
    # 4 cedar corner bollards
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_box(bm, (sx * (width * 0.45), sy * (length * 0.42), 0.28), (0.38, 0.38, 0.56), mat_idx=4, taper_top=0.80)
    finalize(bm, "Mirage_RestIsland_Mesh", [mats["sandstone_light"], mats["sandstone_mid"], mats["terracotta_dark"], mats["chevron_gold"], mats["cedar_wood"]], col, root)
    return root


def build_citadel_exit_gate(col, mats, loc, width=15.6, height=6.4, depth=1.5):
    """Gerbang keluar Istana Fase 3 menuju Adv 3 (bottom-center Z=0) — setara M_Ch1_AncientStoneGateDoor."""
    root = create_empty("Ch3_CitadelExitGate_Door", col, loc)
    bm = bmesh.new()
    # Heavy stone double-door slab
    add_box(bm, (0, 0, height * 0.5), (width - 2.4, depth * 0.72, height - 0.8), mat_idx=0)
    # Twin buttress jamb pillars flanking the door
    for sx in (-1.0, 1.0):
        px = sx * (width * 0.46)
        add_box(bm, (px, 0, 0.5), (2.4, depth + 0.5, 1.0), mat_idx=1, taper_top=0.92)
        add_box(bm, (px, 0, height * 0.5 + 0.2), (1.85, depth + 0.25, height - 0.4), mat_idx=2, taper_top=0.88)
        add_box(bm, (px, 0, height + 0.4), (2.25, depth + 0.5, 0.85), mat_idx=1, taper_top=0.72)
        add_octa(bm, (px, 0, height + 1.25), 0.48, 0.56, mat_idx=5)
    # Top stepped architrave lintel
    add_box(bm, (0, 0, height - 0.35), (width + 0.4, depth + 0.2, 0.95), mat_idx=1, taper_top=0.94)
    add_box(bm, (0, 0, height + 0.25), (width * 0.82, depth * 0.9, 0.42), mat_idx=4)
    # Clean vertical center seam & central sunburst medallion on front & back faces (tanpa palang X!)
    for sy in (-1.0, 1.0):
        fy = sy * (depth * 0.40)
        add_box(bm, (0, fy, height * 0.48), (0.45, 0.22, height * 0.82), mat_idx=3)
        # Sunburst central medallion emblem
        add_prism(bm, (0, fy * 1.12, height * 0.48), 1.65, 1.48, 0.26, segs=8, mat_idx=4, rot_euler=(math.pi * 0.5, 0, 0))
        add_prism(bm, (0, fy * 1.28, height * 0.48), 0.92, 0.82, 0.18, segs=8, mat_idx=6, rot_euler=(math.pi * 0.5, 0, 0))
    finalize(bm, "CitadelExitGate_Door_Mesh",
             [mats["sandstone_mid"], mats["terracotta_dark"], mats["sandstone_light"], mats["cedar_wood"],
              mats["chevron_gold"], mats["amber_glow"], mats["oasis_cyan"]], col, root)
    return root


def build_gateway_lintel(col, mats, loc, span=13.2):
    """Balok lintel ukiran gurun di atas pasangan Ch3_RuinedArch_Pillar (bottom-center Z=0)."""
    root = create_empty("Ch3_Gateway_Lintel", col, loc)
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.34), (span, 1.18, 0.68), mat_idx=0, taper_top=0.94)
    add_box(bm, (0, 0, 0.82), (span + 0.8, 1.42, 0.34), mat_idx=1, taper_top=0.92)
    add_box(bm, (0, 0, 1.08), (span * 0.72, 1.05, 0.22), mat_idx=2)
    # Carved end corbels seating on pillars
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * (span * 0.44), 0, 0.20), (1.75, 1.55, 0.46), mat_idx=2, taper_top=0.88)
    # Center keystone crest + gold diamond inlay
    add_box(bm, (0, 0, 0.72), (1.95, 1.52, 1.18), mat_idx=2, taper_top=0.78)
    for sy in (-1.0, 1.0):
        add_octa(bm, (0, sy * 0.80, 0.72), 0.42, 0.46, mat_idx=3)
    # Hanging crimson & gold triangular Tearaway pennants
    for sx in (-2.4, 2.4):
        add_box(bm, (sx, -0.52, -0.55), (0.95, 0.08, 1.15), mat_idx=4, taper_top=1.0)
        add_box(bm, (sx, -0.52, -1.25), (0.62, 0.08, 0.55), mat_idx=3, taper_top=0.08, rot_euler=(math.pi, 0, 0))
    finalize(bm, "Gateway_Lintel_Mesh",
             [mats["sandstone_light"], mats["terracotta_dark"], mats["terracotta"], mats["chevron_gold"], mats["crimson_cloth"]], col, root)
    return root


def build_desert_sign_board(col, mats, loc, board_w=4.6, board_h=1.78, board_z=2.1):
    """Papan petunjuk kayu-batu Tearaway (bottom-center Z=0, muka depan -Y rata untuk TextMeshPro)."""
    root = create_empty("Ch3_DesertSignBoard", col, loc)
    bm = bmesh.new()
    post_x = board_w * 0.34
    for sx in (-post_x, post_x):
        # Grounded stone anchor plinths
        add_box(bm, (sx, 0.06, 0.18), (0.72, 0.72, 0.36), mat_idx=1, taper_top=0.80)
        # Tapered cedar posts
        add_box(bm, (sx, 0.06, board_z * 0.52), (0.28, 0.24, board_z + 0.16), mat_idx=0, taper_top=0.88)
    # Horizontal rear crossbar
    add_box(bm, (0, 0.16, board_z - 0.32), (board_w * 0.80, 0.14, 0.22), mat_idx=0)
    # Clean flat front signboard plank (front face sits cleanly at Y = -0.10 for TextMeshPro!)
    add_box(bm, (0, 0.0, board_z), (board_w, 0.20, board_h), mat_idx=0)
    # Outer stone/sandstone corner brackets & top crest cap
    add_box(bm, (0, 0.02, board_z + board_h * 0.52), (board_w + 0.28, 0.28, 0.18), mat_idx=2, taper_top=0.85)
    add_box(bm, (0, 0.02, board_z - board_h * 0.52), (board_w + 0.20, 0.24, 0.14), mat_idx=1)
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            add_box(bm, (sx * (board_w * 0.48), -0.02, board_z + sz * (board_h * 0.42)), (0.28, 0.24, 0.28), mat_idx=3)
    # Cute crimson swallow-tail pennant flag tucked on top-right post
    add_box(bm, (board_w * 0.5 + 0.36, 0.04, board_z + board_h * 0.38), (0.68, 0.06, 0.42), mat_idx=4, taper_top=0.92)
    finalize(bm, "DesertSignBoard_Mesh",
             [mats["cedar_wood"], mats["terracotta_dark"], mats["sandstone_mid"], mats["chevron_gold"], mats["crimson_cloth"]], col, root)
    return root


def build_star_coin_desert(col, mats, loc):
    """Koin medali bintang-matahari gurun (center (0,0,0), menghadap ±Y agar mudah berputar)."""
    root = create_empty("Ch3_StarCoin_Desert", col, loc)
    bm = bmesh.new()
    # Thick octagonal coin rim
    add_prism(bm, (0, 0, 0), 0.46, 0.46, 0.12, segs=8, mat_idx=0, rot_euler=(math.pi * 0.5, 0, math.pi / 8.0))
    # Slightly raised inner glow band
    add_prism(bm, (0, 0, 0), 0.34, 0.34, 0.145, segs=8, mat_idx=1, rot_euler=(math.pi * 0.5, 0, math.pi / 8.0))
    # Raised 8-point embossed sunburst star on both faces
    for ang in (0.0, math.pi * 0.25):
        add_box(bm, (0, 0, 0), (0.44, 0.18, 0.14), mat_idx=2, rot_euler=(0.0, ang, 0.0))
    finalize(bm, "StarCoin_Desert_Mesh", [mats["coin_gold"], mats["amber_glow"], mats["chevron_gold"]], col, root)
    return root


def build_wind_floor_chevron(col, mats, loc, width=9.6, length=18.0):
    """Strip lantai peringatan zona angin (bottom-center Z=0, bersih tanpa tanda panah)."""
    root = create_empty("Ch3_WindFloor_Chevron", col, loc)
    bm = bmesh.new()
    # Thin recessed runner bed
    add_box(bm, (0, 0, 0.03), (width, length, 0.06), mat_idx=0)
    # Border stone rails
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * (width * 0.48), 0, 0.065), (0.42, length, 0.13), mat_idx=1)
        # Subtle inner saffron warning edge trim
        add_box(bm, (sx * (width * 0.41), 0, 0.064), (0.36, length - 0.8, 0.024), mat_idx=2)
    for sy in (-1.0, 1.0):
        add_box(bm, (0, sy * (length * 0.47), 0.064), (width * 0.82, 0.38, 0.024), mat_idx=3)
    finalize(bm, "WindFloor_Chevron_Mesh", [mats["sandstone_mid"], mats["terracotta_dark"], mats["saffron_wind"], mats["chevron_gold"]], col, root)
    return root


def build_wind_tower_support_pillar(col, mats, loc, depth=24.0):
    """Pilar fondasi batu berlapis di bawah menara angin bibir tebing (top-center Z=0 -> Z=-24m)."""
    root = create_empty("Ch3_WindTower_SupportPillar", col, loc)
    bm = bmesh.new()
    # Broad flanged capital seating right underneath Ch3_SandWindEmitter base
    add_box(bm, (0, 0, -0.55), (3.65, 3.65, 1.10), mat_idx=0, taper_top=1.06)
    tiers = [(-3.6, 3.15, 5.2, 1), (-9.0, 2.75, 5.8, 2), (-14.8, 2.35, 6.2, 0), (-20.8, 1.95, 6.4, 2)]
    for cz, w, h, m_idx in tiers:
        add_box(bm, (0, 0, cz), (w, w, h), mat_idx=m_idx, taper_top=1.10)
    # Diagonal buttress ribs near top collar
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 1.55, 0, -2.4), (0.65, 1.4, 3.4), mat_idx=0, taper_top=0.80)
    finalize(bm, "WindTower_SupportPillar_Mesh", [mats["terracotta_dark"], mats["sandstone_mid"], mats["terracotta"]], col, root)
    return root


def build_shockwave_pillar_desert(col, mats, loc):
    """Pilar Gelombang Pasir eksklusif Ch3 (bottom-center Z=0, Base obelisk-anvil + Orb kristal child pivot)."""
    root = create_empty("Ch3_ShockwavePillar_Desert", col, loc)
    bm_b = bmesh.new()
    # Broad octagonal stepped foundation
    add_prism(bm_b, (0, 0, 0.22), 1.65, 1.48, 0.44, segs=8, mat_idx=0)
    # Tapered danger-striped anvil waist
    add_prism(bm_b, (0, 0, 0.78), 1.22, 0.96, 0.72, segs=8, mat_idx=1)
    add_prism(bm_b, (0, 0, 1.18), 1.06, 1.16, 0.16, segs=8, mat_idx=2)
    add_prism(bm_b, (0, 0, 1.46), 1.38, 1.42, 0.42, segs=8, mat_idx=0)
    add_prism(bm_b, (0, 0, 1.70), 0.96, 0.96, 0.08, segs=8, mat_idx=3)
    # 4 curved-feel angular horn prongs cradling the floating crystal
    for i in range(4):
        ang = i * (math.pi * 0.5) + math.pi * 0.25
        px, py = math.cos(ang) * 1.12, math.sin(ang) * 1.12
        add_box(bm_b, (px, py, 2.02), (0.34, 0.28, 0.74), mat_idx=4, taper_top=0.45,
                rot_euler=(0.0, 0.0, ang))
    finalize(bm_b, "ShockwavePillar_Base",
             [mats["terracotta_dark"], mats["sandstone_mid"], mats["crimson_cloth"], mats["oasis_cyan"], mats["chevron_gold"]], col, root)

    orb = create_empty("ShockwavePillar_Orb", col, (0, 0, 2.74))
    orb.parent = root
    bm_o = bmesh.new()
    add_octa(bm_o, (0, 0, 0), 0.62, 0.86, mat_idx=0)
    add_octa(bm_o, (0, 0, 0), 0.86, 0.18, mat_idx=1, rot_z=math.pi * 0.25)
    finalize(bm_o, "ShockwavePillar_Orb_Mesh", [mats["amber_glow"], mats["chevron_gold"]], col, orb)
    return root


def build_checkpoint_banner(col, mats, loc):
    """Tonggak penanda SimpleCheckpoint gurun (bottom-center Z=0, tinggi ~3.8m)."""
    root = create_empty("Ch3_Checkpoint_Banner", col, loc)
    bm = bmesh.new()
    # Weighted stone cairn base
    add_prism(bm, (0, 0, 0.18), 0.68, 0.56, 0.36, segs=6, mat_idx=0)
    add_prism(bm, (0, 0, 0.44), 0.48, 0.38, 0.20, segs=6, mat_idx=1)
    # Cedar flagstaff + horizontal hanging arm
    add_prism(bm, (0, 0, 1.95), 0.11, 0.08, 3.25, segs=6, mat_idx=2)
    add_box(bm, (0.58, 0, 3.32), (1.28, 0.10, 0.10), mat_idx=2)
    # Swallow-tail cyan & gold desert banner
    add_box(bm, (0.64, 0, 2.66), (1.02, 0.06, 1.24), mat_idx=3)
    add_box(bm, (0.64, 0, 2.66), (0.68, 0.08, 0.22), mat_idx=4)
    add_box(bm, (0.38, 0, 1.88), (0.42, 0.06, 0.42), mat_idx=3, taper_top=0.10, rot_euler=(math.pi, 0, 0))
    add_box(bm, (0.90, 0, 1.88), (0.42, 0.06, 0.42), mat_idx=3, taper_top=0.10, rot_euler=(math.pi, 0, 0))
    # Cream tassel finial & glowing top beacon gem
    add_octa(bm, (0, 0, 3.74), 0.22, 0.28, mat_idx=5)
    add_box(bm, (1.16, 0, 3.32), (0.14, 0.14, 0.18), mat_idx=6)
    finalize(bm, "Checkpoint_Banner_Mesh",
             [mats["terracotta_dark"], mats["sandstone_light"], mats["cedar_wood"],
              mats["oasis_cyan"], mats["chevron_gold"], mats["amber_glow"], mats["cloth_cream"]], col, root)
    return root


def run_audit(col):
    meshes = [o for o in col.all_objects if o.type == "MESH"]
    loose_verts = smooth_faces = ngons = missing_mats = 0
    for o in meshes:
        m = o.data
        if len(m.materials) == 0 or any(mat is None for mat in m.materials):
            missing_mats += 1
        used = set()
        for p in m.polygons:
            if p.use_smooth:
                smooth_faces += 1
            if len(p.vertices) > 4:
                ngons += 1
            for vi in p.vertices:
                used.add(vi)
        loose_verts += max(0, len(m.vertices) - len(used))
    roots = [o for o in col.objects if o.parent is None]
    print(f"[CH3 MECH AUDIT] assets={len(roots)} | meshes={len(meshes)} | looseVerts={loose_verts} | smoothFaces={smooth_faces} | ngons={ngons} | missingMats={missing_mats}")


def render_previews(col_assets):
    os.makedirs(RENDER_DIR, exist_ok=True)
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720

    # Warm dusk-violet backdrop so sandstone/gold/cyan silhouettes pop dramatically!
    world = bpy.data.worlds.new("Ch3MechPreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.16, 0.13, 0.21, 1.0)
        bg.inputs["Strength"].default_value = 0.90

    # Subtle ground studio plane (in separate Preview collection so export never picks it up!)
    col_prev = get_col("99_Preview_Studio")
    bm_g = bmesh.new()
    add_box(bm_g, (0, 0, -0.06), (140, 120, 0.1), mat_idx=0)
    floor_mat = make_mat("_PreviewFloor", (0.24, 0.19, 0.26, 1.0), 0.92)
    finalize(bm_g, "_PreviewStudioFloor", [floor_mat], col_prev)

    sun = bpy.data.objects.new("KeySun", bpy.data.lights.new("KeySun", "SUN"))
    sun.data.energy = 3.6
    sun.data.color = (1.0, 0.84, 0.62)
    sun.rotation_euler = (math.radians(52), 0, math.radians(-38))
    col_prev.objects.link(sun)

    rim = bpy.data.objects.new("RimSun", bpy.data.lights.new("RimSun", "SUN"))
    rim.data.energy = 1.4
    rim.data.color = (0.58, 0.62, 1.0)
    rim.rotation_euler = (math.radians(32), 0, math.radians(142))
    col_prev.objects.link(rim)

    cam_d = bpy.data.cameras.new("PreviewCam")
    cam_d.clip_end = 500.0
    cam_d.lens = 36.0
    cam = bpy.data.objects.new("PreviewCam", cam_d)
    col_prev.objects.link(cam)
    scene.camera = cam

    def shoot(fname, loc, target):
        cam.location = loc
        direction = Vector(target) - Vector(loc)
        cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, fname)
        bpy.ops.render.render(write_still=True)
        print(f"[RENDER] Saved {fname}")

    # Also create a preview-ONLY collapsed copy right next to the assembled bridge inside 99_Preview_Studio (never exported!)
    src_bridge = bpy.data.objects.get("Ch3_RuinedRecallBridge")
    if src_bridge is not None:
        broken_root = create_empty("_Preview_BrokenBridge_Demo", col_prev, (-21.0, 1.5, 4.2))
        ruined_offsets = [
            (-0.35, -0.18, -1.65, ( 0.32, -0.28,  0.14)),
            ( 0.42,  0.10, -2.65, (-0.42,  0.34, -0.22)),
            (-0.28, -0.14, -3.20, ( 0.48,  0.20,  0.30)),
            ( 0.38,  0.16, -2.90, (-0.36, -0.38, -0.18)),
            (-0.44, -0.08, -2.35, ( 0.28,  0.42,  0.24)),
            ( 0.30,  0.14, -1.45, (-0.30, -0.24, -0.16)),
        ]
        for idx, ch in enumerate(sorted(src_bridge.children, key=lambda o: o.name)):
            dup = ch.copy()
            dup.data = ch.data
            dup.name = f"_DemoBroken_{ch.name}"
            dx, dy, dz, rot = ruined_offsets[idx % len(ruined_offsets)]
            dup.location = (ch.location.x + dx, ch.location.y + dy, ch.location.z + dz)
            dup.rotation_euler = rot
            col_prev.objects.link(dup)
            dup.parent = broken_root
        # Also nudge assembled preview view slightly by rendering both together!

    # Overview of all 13 assets (row 0 = switches/props, row 1 = bridges/slabs, row 2 = gates/sign/pillar)
    shoot("ch3_mech_showcase.png", (-2.0, -46.0, 22.0), (-2.0, 1.5, 2.5))
    shoot("ch3_mech_closeup_switches.png", (-2.0, -19.5, 4.4), (-2.0, -10.5, 1.2))
    shoot("ch3_mech_closeup_bridges.png", (0.5, -13.5, 9.2), (0.5, 1.5, -0.2))
    shoot("ch3_mech_closeup_gates.png", (3.5, -9.0, 7.2), (3.5, 15.0, 3.2))
    # Side-by-side proof render: LEFT = RUNTUH (6 keping jatuh miring), RIGHT = UTUH (tersusun kembali!)
    shoot("ch3_mech_bridge_recall.png", (-16.5, -15.5, 8.8), (-16.5, 1.5, 2.4))
    # Re-save so live Blender window opens directly with Studio Preview + BOTH bridge states side by side!
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)


def main():
    clear_scene()
    mats = build_materials()
    col_assets = get_col("01_Ch3_Desert_Mechanics")

    # Arranged cleanly in 3 showcase rows (export script resets root.location=(0,0,0) so every FBX pivot stays exact!)
    # Row 0 (Y = -10.5): Switches, Shockwave, Coin, Checkpoint Banner
    build_sun_altar_switch(col_assets, mats,        (-10.0, -10.5, 0.0))
    build_victory_seal_plate(col_assets, mats,      ( -5.0, -10.5, 0.0))
    build_shockwave_pillar_desert(col_assets, mats, (  0.0, -10.5, 0.0))
    build_star_coin_desert(col_assets, mats,        (  4.5, -10.5, 1.35))
    build_checkpoint_banner(col_assets, mats,       (  8.5, -10.5, 0.0))

    # Row 1 (Y = +1.5): Ruined Recall Bridge (6 chunks), Quicksand Slab, RestIsland, WindFloor
    build_ruined_recall_bridge(col_assets, mats,    (-12.0,   1.5, 4.2))
    build_quicksand_slab(col_assets, mats,          ( -4.0,   1.5, 1.2))
    build_mirage_rest_island(col_assets, mats,      (  4.0,   1.5, 3.0))
    build_wind_floor_chevron(col_assets, mats,      ( 13.5,   1.5, 0.02))

    # Row 2 (Y = +15.0): Gates, Sign, WindTower Support Pillar (lifted +24m in showcase only; FBX pivot remains top-center!)
    build_citadel_exit_gate(col_assets, mats,       (-11.5,  15.0, 0.0))
    build_gateway_lintel(col_assets, mats,          (  5.0,  15.0, 1.6))
    build_desert_sign_board(col_assets, mats,       ( 16.0,  15.0, 0.0))
    build_wind_tower_support_pillar(col_assets, mats, (22.5, 15.0, 24.0))

    # Apply transforms cleanly before audit/save
    run_audit(col_assets)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[SAVE] Saved {BLEND_PATH}")

    if os.environ.get("CH3_SKIP_RENDER", "0") != "1":
        render_previews(col_assets)


if __name__ == "__main__":
    main()
