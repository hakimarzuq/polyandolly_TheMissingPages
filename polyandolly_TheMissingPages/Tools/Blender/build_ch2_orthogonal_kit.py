"""Build Chapter 2: Orthogonal 90-Degree Snow Valley World + Modular Template Kit (.blend).

100% Solid Color URP/Lit (Opsi A — flat-shaded Tearaway Snow papercraft, ZERO N-gons, ZERO loose verts):
  1. Collection '01_Ch2_Orthogonal_World':
     - Complete orthogonal 90-deg S-Curve (~3,492m effective route: ~2,240m walk + ~1,252m 3-phase coaster, matching Ch.1/Ch.3 play time)
     - Sculpted cliff walls plunging down to WORLD_FLOOR_Z = -68.0m (zero floating islands!)
     - 0.000m flush plaza <-> ribbon seam welds with Keepout flat zones
     - Carved River Pocket & Skating Floors (Adv1 + Adv2)
     - Rolling Snowball Climbing Ramp (Adv3 -X) with 4 pairs of protruding Safe Alcoves
     - Ice Cavern modular cathedral arches along Adv1 -X
     - Frost-Melt terrain transition into warm Chapter 3 sandstone at Zone 4 exit
     - Continuous Ch2_SnowGorge_Floor & Ch2_DistantGlacierPeaks_Ring
  2. Collection '02_Modular_Template_Kit':
     - 10 snap-ready LEGO-style 90-degree architectural template blocks (pivot at centerline Z=0):
       Mod_Ch2_StraightCorridor_12x12m, 12x24m, CornerPlaza_24x24m, RampSlope_12x18m,
       IceSkatingFloor_10x24m, SnowballRamp_12x24m, IceCavern_Module_14m,
       IceGorgePocket_36x60m, CoasterStation_28x24m, FrostMeltEndDeck_32x36m.

Usage:
    F:\\blender\\4.5\\blender.exe --background --python Tools\\Blender\\build_ch2_orthogonal_kit.py
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

_BLENDER_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch2_orthogonal_snow_kit.blend")
RENDER_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"

WORLD_FLOOR_Z = -68.0

_SEAM_LOG = {"max_slope_deg": 0.0, "max_slope_at": "", "junctions_checked": 0, "junctions_ok": 0, "max_dz": 0.0, "issues": [], "stacks": 0}


def clamp01(t):
    return 0.0 if t < 0.0 else (1.0 if t > 1.0 else t)


def smoothstep(a, b, x):
    t = clamp01((x - a) / max(1e-6, b - a))
    return t * t * (3.0 - 2.0 * t)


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
    for lt in list(bpy.data.lights):
        bpy.data.lights.remove(lt)


def get_col(name, parent=None):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name)
        (bpy.context.scene.collection if parent is None else parent).children.link(c)
    return c


def create_empty(name, col, location=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    obj.location = location
    col.objects.link(obj)
    return obj


def make_mat(name, rgba, roughness=0.80, metallic=0.0, emission=None, emission_strength=0.0):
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
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def build_materials():
    # 100% Solid Color URP/Lit Palette (Opsi A — matches redesigned SnowPine, Lantern, Coaster, Gate)
    return {
        "snow_white": make_mat("Mat_Ch2_Solid_SnowWhite", (0.93, 0.95, 0.97, 1.0), 0.78),
        "snow_soft": make_mat("Mat_Ch2_Solid_SnowSoft", (0.81, 0.85, 0.94, 1.0), 0.80),
        "indigo_cliff": make_mat("Mat_Ch2_Solid_IndigoCliff", (0.35, 0.30, 0.48, 1.0), 0.86),
        "plum_mid": make_mat("Mat_Ch2_Solid_PlumMid", (0.46, 0.41, 0.62, 1.0), 0.85),
        "deep_indigo": make_mat("Mat_Ch2_Solid_DeepIndigo", (0.24, 0.20, 0.36, 1.0), 0.88),
        "olive_grass": make_mat("Mat_Ch2_Solid_OliveGrass", (0.56, 0.60, 0.40, 1.0), 0.84),
        "frost_ice": make_mat("Mat_Ch2_FrostWater", (0.44, 0.82, 0.94, 1.0), 0.22),
        "ice_mid": make_mat("Mat_Ch2_Solid_IceFacetMid", (0.35, 0.72, 0.85, 1.0), 0.34),
        "sandstone_light": make_mat("Mat_Ch2_Solid_SandstoneLight", (0.87, 0.61, 0.34, 1.0), 0.84),
        "terracotta": make_mat("Mat_Ch2_Solid_Terracotta", (0.68, 0.31, 0.20, 1.0), 0.86),
        "glacier_far": make_mat("Mat_Ch2_Solid_GlacierFar", (0.62, 0.64, 0.82, 1.0), 0.88),
        "timber": make_mat("Mat_Ch2_Solid_CoasterTimber", (0.56, 0.39, 0.25, 1.0), 0.82),
    }


def add_box(bm, center, size, mat_idx=0, taper_top=1.0, rot_euler=(0.0, 0.0, 0.0)):
    sx, sy, sz = size
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        t = taper_top if v.co.z > 0 else 1.0
        v.co = xf @ Vector((v.co.x * sx * t, v.co.y * sy * t, v.co.z * sz))
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx


def finalize(bm, name, mat_list, col, parent=None, location=(0.0, 0.0, 0.0), recalc=True, center_pivot=None):
    if center_pivot is not None:
        pv = Vector(center_pivot)
        for v in bm.verts:
            v.co -= pv
        location = tuple(center_pivot)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], quad_method="SHORT_EDGE")
    if recalc:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = False
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for m in mat_list:
        mesh.materials.append(m)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    col.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    return obj


# Keepout circles matching Chapter2GridSymmetry.cs v3 (Unity X,Z -> Blender X,Y)
FLAT_KEEPOUT_XYR = [
    (  0.0,    0.0, 12.0),
    (  0.0,   66.0, 11.0),
    ( 88.0,  146.0, 34.0),  # Z0 Downhill Snowball Ramp
    (162.0,  190.0, 14.0),
    (590.0,  244.0, 34.0),
    (472.0,  296.0, 54.0),
    (  4.0,  730.0, 46.0),  # Adv2 Full 88m Downhill Skating Chute
    ( -4.0,  808.0, 60.0),
    (-72.0,  942.0, 15.0),
    ( 96.0,  942.0, 16.0),
    ( 96.0, 1750.0, 16.0),
]


def _is_near_flat_keepout(x, y, pad=1.2):
    for fx, fy, r in FLAT_KEEPOUT_XYR:
        if math.hypot(x - fx, y - fy) < (r + pad):
            return True
    return False


def _mat_pair_for_pos(x, y):
    # Frost-Melt transition at Zone 4 exit (Y > 1682 in Blender == Z > 1682 in Unity)
    if y > 1704.0 and abs(x - 96.0) < 28.0:
        return 7, 8  # sandstone_light top, terracotta cliff skirt!
    if y > 1682.0 and abs(x - 96.0) < 28.0:
        return 1, 7  # melting snow flap + warm rock shoulder
    return 0, 2      # clean snow_white deck + indigo_cliff strata


def _find_touching_plaza(pt_xyz, all_plazas, tol=0.65):
    px, py, pz = pt_xyz
    for (cx, cy, cz), rx, ry in all_plazas:
        on_x = abs(abs(px - cx) - rx) <= tol and abs(py - cy) <= ry + tol
        on_y = abs(abs(py - cy) - ry) <= tol and abs(px - cx) <= rx + tol
        if on_x or on_y:
            return ((cx, cy, cz), rx, ry)
    return None


def add_snow_ribbon(bm, p0, p1, half_w, rng, mat_list, all_plazas=None, humps=None, stepped=False, seg_tag="", alcoves=None):
    """Build orthogonal 90-deg sculpted snow cliff ribbon rooted to WORLD_FLOOR_Z (-68m) with crisp folded snow edges."""
    a, b = Vector(p0), Vector(p1)
    delta = b - a
    length_xy = math.hypot(delta.x, delta.y)
    if length_xy < 0.2:
        return

    all_plazas = all_plazas or []
    start_plaza = _find_touching_plaza(p0, all_plazas)
    end_plaza = _find_touching_plaza(p1, all_plazas)

    for end_name, pt, pl in (("start", p0, start_plaza), ("end", p1, end_plaza)):
        if pl is not None:
            dz = abs(pt[2] - pl[0][2])
            _SEAM_LOG["junctions_checked"] += 1
            _SEAM_LOG["max_dz"] = max(_SEAM_LOG["max_dz"], dz)
            if dz <= 0.002:
                _SEAM_LOG["junctions_ok"] += 1
            else:
                _SEAM_LOG["issues"].append(f"{seg_tag}.{end_name} dz={dz:.3f}m")

    n_steps = max(4, int(round(length_xy / 4.0)))
    fwd_xy = Vector((delta.x / length_xy, delta.y / length_xy, 0.0))
    right_xy = Vector((fwd_xy.y, -fwd_xy.x, 0.0))
    yaw = math.atan2(fwd_xy.y, fwd_xy.x)

    centers, half_ws = [], []
    for i in range(n_steps + 1):
        t = i / n_steps
        s = t * length_xy
        c = a.lerp(b, t)
        if stepped and length_xy >= 18.0:
            c.z += math.sin(t * math.pi * 4.0) * 0.14 * smoothstep(0.0, 6.0, s) * smoothstep(0.0, 6.0, length_xy - s)
        if humps and not _is_near_flat_keepout(c.x, c.y, 1.0):
            ef = smoothstep(0.0, 6.0, s) * smoothstep(0.0, 6.0, length_xy - s)
            for sf, hwm, hm in humps:
                d = abs(s - sf * length_xy)
                if d < hwm:
                    c.z += hm * 0.5 * (1.0 + math.cos(math.pi * d / max(0.5, hwm))) * ef

        hw = half_w
        if start_plaza is not None:
            is_y = abs(fwd_xy.y) >= abs(fwd_xy.x)
            pf = (start_plaza[1] if is_y else start_plaza[2]) * 0.85
            if i == 0:
                hw = min(hw, pf - 0.08)
        if end_plaza is not None:
            is_y = abs(fwd_xy.y) >= abs(fwd_xy.x)
            pf = (end_plaza[1] if is_y else end_plaza[2]) * 0.85
            if i == n_steps:
                hw = min(hw, pf - 0.08)
        centers.append(c)
        half_ws.append(hw)

    for i in range(n_steps):
        ds = math.hypot(centers[i + 1].x - centers[i].x, centers[i + 1].y - centers[i].y)
        dz = abs(centers[i + 1].z - centers[i].z)
        ang = math.degrees(math.atan2(dz, max(1e-4, ds)))
        if ang > _SEAM_LOG["max_slope_deg"]:
            _SEAM_LOG["max_slope_deg"] = ang
            _SEAM_LOG["max_slope_at"] = f"{seg_tag}[{i}]"

    r_top, r_l1, r_l2, r_l3, r_bot = [], [], [], [], []
    for i in range(n_steps + 1):
        c = centers[i]
        hw = half_ws[i]
        s = (i / n_steps) * length_xy
        near_gap = ((start_plaza is None and s < 5.0) or (end_plaza is None and (length_xy - s) < 5.0))
        crag_l = 0.0 if near_gap else (0.36 * math.sin(i * 1.9) + 0.24 * (1 if i % 2 == 0 else -1))
        crag_r = 0.0 if near_gap else (0.36 * math.cos(i * 1.7) + 0.24 * (-1 if i % 2 == 0 else 1))
        top_m, sk_m = _mat_pair_for_pos(c.x, c.y)

        tl = bm.verts.new(c - right_xy * hw)
        tr = bm.verts.new(c + right_xy * hw)
        r_top.append((tl, tr, top_m, sk_m))

        z1 = max(WORLD_FLOOR_Z + 22.0, c.z - 5.5)
        r_l1.append((
            bm.verts.new(Vector((c.x, c.y, z1)) - right_xy * (hw * 1.03 + max(0.0, crag_l * 0.4))),
            bm.verts.new(Vector((c.x, c.y, z1)) + right_xy * (hw * 1.03 + max(0.0, crag_r * 0.4))),
        ))
        z2 = max(WORLD_FLOOR_Z + 14.0, c.z - 18.0)
        r_l2.append((
            bm.verts.new(Vector((c.x, c.y, z2)) - right_xy * (hw * 1.14 + crag_l * 1.1 + 0.6)),
            bm.verts.new(Vector((c.x, c.y, z2)) + right_xy * (hw * 1.14 + crag_r * 1.1 + 0.6)),
        ))
        z3 = max(WORLD_FLOOR_Z + 6.0, c.z - 40.0)
        r_l3.append((
            bm.verts.new(Vector((c.x, c.y, z3)) - right_xy * (hw * 1.26 + crag_l * 1.6 + 1.0)),
            bm.verts.new(Vector((c.x, c.y, z3)) + right_xy * (hw * 1.26 + crag_r * 1.6 + 1.0)),
        ))
        r_bot.append((
            bm.verts.new(Vector((c.x, c.y, WORLD_FLOOR_Z)) - right_xy * (hw * 1.42 + 1.8)),
            bm.verts.new(Vector((c.x, c.y, WORLD_FLOOR_Z)) + right_xy * (hw * 1.42 + 1.8)),
        ))

    for i in range(n_steps):
        tl0, tr0, tm, sk = r_top[i]
        tl1, tr1, _, _ = r_top[i + 1]
        a0, b0 = r_l1[i]; a1, b1 = r_l1[i + 1]
        c0, d0 = r_l2[i]; c1, d1 = r_l2[i + 1]
        e0, f0 = r_l3[i]; e1, f1 = r_l3[i + 1]
        g0, h0 = r_bot[i]; g1, h1 = r_bot[i + 1]

        bm.faces.new((tl0, tr0, tr1, tl1)).material_index = tm
        bm.faces.new((tl1, a1, a0, tl0)).material_index = sk
        bm.faces.new((tr0, b0, b1, tr1)).material_index = sk
        bm.faces.new((a1, c1, c0, a0)).material_index = 3  # plum_mid
        bm.faces.new((b0, d0, d1, b1)).material_index = 3
        bm.faces.new((c1, e1, e0, c0)).material_index = 2  # indigo
        bm.faces.new((d0, f0, f1, d1)).material_index = 2
        bm.faces.new((e1, g1, g0, e0)).material_index = 4  # deep_indigo
        bm.faces.new((f0, h0, h1, f1)).material_index = 4
        bm.faces.new((g1, h1, h0, g0)).material_index = 4

    for (top_t, l1_t, l2_t, l3_t, bot_t, flip) in (
        (r_top[0], r_l1[0], r_l2[0], r_l3[0], r_bot[0], False),
        (r_top[-1], r_l1[-1], r_l2[-1], r_l3[-1], r_bot[-1], True),
    ):
        tl, tr, _, sk = top_t
        l1l, l1r = l1_t; l2l, l2r = l2_t; l3l, l3r = l3_t; bl, br = bot_t
        if not flip:
            bm.faces.new((tl, l1l, l1r, tr)).material_index = sk
            bm.faces.new((l1l, l2l, l2r, l1r)).material_index = 3
            bm.faces.new((l2l, l3l, l3r, l2r)).material_index = 2
            bm.faces.new((l3l, bl, br, l3r)).material_index = 4
        else:
            bm.faces.new((tr, l1r, l1l, tl)).material_index = sk
            bm.faces.new((l1r, l2r, l2l, l1l)).material_index = 3
            bm.faces.new((l2r, l3r, l3l, l2l)).material_index = 2
            bm.faces.new((l3r, br, bl, l3l)).material_index = 4

    # Folded paper snow edge flaps + olive moss steps along safe shoulders (no obstruction!)
    for i in range(1, n_steps):
        c = centers[i]
        hw = half_ws[i]
        s = (i / n_steps) * length_xy
        if _is_near_flat_keepout(c.x, c.y, pad=0.6):
            continue
        if (i % 2 == 0) and not (start_plaza is None and s < 6.0) and not (end_plaza is None and (length_xy - s) < 6.0):
            side = -1.0 if (i % 4 == 0) else 1.0
            kw, kl, kh = rng.uniform(0.8, 1.25), rng.uniform(2.2, 3.2), rng.uniform(0.45, 0.65)
            kp = c + right_xy * (side * (hw - kw * 0.65)) + Vector((0, 0, -0.02))
            dz_loc = centers[i + 1].z - centers[i - 1].z
            ds_loc = math.hypot(centers[i + 1].x - centers[i - 1].x, centers[i + 1].y - centers[i - 1].y)
            pitch = -math.atan2(dz_loc, max(1e-3, ds_loc))
            k_mat = 7 if c.y > 1704.0 else rng.choice((1, 5))
            add_box(bm, kp, (kl, kw, kh), mat_idx=k_mat, taper_top=0.72, rot_euler=(0.0, pitch, yaw))
            _SEAM_LOG["stacks"] += 1

    # Protruding Safe Alcoves along Snowball Ramp (tilted cleanly to match ramp pitch, rooted to -68m!)
    if alcoves:
        slope_pitch = -math.atan2(centers[-1].z - centers[0].z, max(1e-3, length_xy))
        for t_alc in alcoves:
            idx_a = min(n_steps - 1, max(1, int(round(t_alc * n_steps))))
            ca = centers[idx_a]
            hwa = half_ws[idx_a]
            for side in (-1.0, 1.0):
                bay_w, bay_l = 4.4, 6.2
                bc = ca + right_xy * (side * (hwa + bay_w * 0.44))
                # Solid vertical cliff pillar to -68m buried 0.35m under deck so sloped cap sits cleanly
                bh = max(6.0, ca.z - 0.35 - WORLD_FLOOR_Z)
                add_box(bm, Vector((bc.x, bc.y, WORLD_FLOOR_Z + bh * 0.5)), (bay_l * 0.94, bay_w * 0.94, bh), mat_idx=2, taper_top=0.92, rot_euler=(0, 0, yaw))
                # Walkable pitched snow pad hugging exact ramp slope (0 protruding step edges!)
                add_box(bm, Vector((bc.x, bc.y, ca.z - 0.14)), (bay_l, bay_w, 0.30), mat_idx=1, rot_euler=(0.0, slope_pitch, yaw))
                # Protective outer back wall hugging ramp slope
                back = ca + right_xy * (side * (hwa + bay_w * 0.88))
                add_box(bm, Vector((back.x, back.y, ca.z + 0.52)), (bay_l * 0.96, 0.55, 1.15), mat_idx=5, taper_top=0.80, rot_euler=(0.0, slope_pitch, yaw))
                _SEAM_LOG["stacks"] += 1


def add_snow_plaza(bm, center_xyz, rx, ry, rng, has_gallery=False, has_cairns=True):
    """Orthogonal 12-sided chamfered snow plaza rooted to -68m with flat axis-aligned +/-X/+/-Y seams."""
    cx, cy, cz = center_xyz
    top_m, sk_m = _mat_pair_for_pos(cx, cy)
    ch = min(rx, ry) * 0.16
    poly = [
        (-rx + ch, -ry), (rx - ch, -ry), (rx - ch * 0.25, -ry + ch * 0.32), (rx, -ry + ch),
        (rx, ry - ch), (rx - ch * 0.25, ry - ch * 0.32), (rx - ch, ry), (-rx + ch, ry),
        (-rx + ch * 0.25, ry - ch * 0.32), (-rx, ry - ch), (-rx, -ry + ch), (-rx + ch * 0.25, -ry + ch * 0.32),
    ]
    n = len(poly)
    tiers = [
        (cz, 1.00, sk_m),
        (max(WORLD_FLOOR_Z + 22.0, cz - 5.5), 1.02, 3),
        (max(WORLD_FLOOR_Z + 14.0, cz - 18.0), 1.12, 2),
        (max(WORLD_FLOOR_Z + 6.0, cz - 40.0), 1.24, 4),
        (WORLD_FLOOR_Z, 1.40, 4),
    ]
    rings = []
    for ti, (tz, sc, _) in enumerate(tiers):
        ring = []
        for vi, (px, py) in enumerate(poly):
            jit = rng.uniform(0.95, 1.06) if (ti >= 1 and vi % 3 != 0) else 1.0
            ring.append(bm.verts.new((cx + px * sc * jit, cy + py * sc * jit, tz)))
        rings.append(ring)

    bm.faces.new(rings[0]).material_index = top_m
    bm.faces.new(list(reversed(rings[-1]))).material_index = 4
    for ti in range(len(tiers) - 1):
        mi = tiers[ti][2]
        r0, r1 = rings[ti], rings[ti + 1]
        for i in range(n):
            jn = (i + 1) % n
            bm.faces.new((r0[i], r1[i], r1[jn], r0[jn])).material_index = mi

    if has_cairns and not has_gallery and min(rx, ry) >= 9.5:
        for sx in (-1.0, 1.0):
            for sy in (-1.0, 1.0):
                ox = cx + sx * (rx * 0.78)
                oy = cy + sy * (ry * 0.78)
                yaw = math.atan2(sy, sx)
                m_c1 = 7 if cy > 1704.0 else 1
                m_c2 = 8 if cy > 1704.0 else 5
                add_box(bm, (ox, oy, cz + 0.02), (3.0, 2.4, 0.65), mat_idx=m_c1, taper_top=0.84, rot_euler=(0, 0, yaw))
                add_box(bm, (ox + sx * 0.14, oy + sy * 0.14, cz + 0.42), (1.9, 1.5, 0.50), mat_idx=m_c2, taper_top=0.80, rot_euler=(0, 0, yaw))
                _SEAM_LOG["stacks"] += 1

    if has_gallery:
        span_y = ry * 0.52
        for by in (cy - span_y, cy + span_y):
            for sx in (-1.0, 1.0):
                gx = cx + sx * (rx - 1.8)
                add_box(bm, (gx, by, cz + 0.02), (3.0, 5.4, 0.72), mat_idx=1, taper_top=0.86)
                add_box(bm, (cx + sx * (rx - 1.2), by, cz + 0.48), (1.8, 3.6, 0.56), mat_idx=5, taper_top=0.80)
                _SEAM_LOG["stacks"] += 1


# ==============================================================================
# SYNCHRONIZED ORTHOGONAL WORLD DATA (Blender X, Y, Z == Unity X, Z, Y)
# ==============================================================================

ALL_PLAZAS = [
    ("P0_Arrival",           (  0.0,    0.0, 14.0), 12.0, 12.0, True),
    ("P0_Summit",            (  0.0,   66.0, 16.0), 11.0, 10.0, False),
    ("P0_Overlook",          (  0.0,  102.0, 20.0), 12.0, 10.0, False),
    ("P0_Corner",            ( 88.0,  102.0, 20.0), 12.0, 12.0, False),
    ("P0_BendE",             ( 88.0,  190.0,  8.0), 12.0, 12.0, False),
    ("P_F1_Start",           (162.0,  190.0,  4.0), 14.0, 14.0, True),
    ("P_F1_End",             (590.0,  190.0,  4.0), 14.0, 14.0, True),
    ("P_Adv1_C1",            (590.0,  296.0,  4.0), 12.0, 12.0, False),
    ("P_Adv1_CavernExit",    (376.0,  296.0,  2.0), 12.0, 12.0, False),
    ("P_Adv1_SeesawNorth",   (376.0,  378.0,  4.0), 10.0,  8.0, False),
    ("P_Adv1_GeyserTop",     (376.0,  442.0, 10.0), 10.0,  8.0, False),
    ("P_F2_Start",           (376.0,  502.0,  2.0), 14.0, 14.0, True),
    ("P_F2_End",             (-52.0,  502.0, 12.0), 14.0, 14.0, True),
    ("P_Adv2_RiverSouth",    (-52.0,  540.0, 12.0), 10.0,  8.0, False),
    ("P_Adv2_RiverNorth",    (-52.0,  626.0, 12.0), 11.0, 10.0, False),
    ("P_Adv2_LogHub1",       (-52.0,  660.0, 12.0),  8.0,  8.0, False),
    ("P_Adv2_LogHub2",       (-52.0,  692.0, 12.0),  8.0,  8.0, False),
    ("P_Adv2_C1",            (-52.0,  730.0, 12.0), 12.0, 12.0, False),
    ("P_Adv2_Socket",        ( 58.0,  730.0,  2.5), 10.0, 10.0, False),
    ("P_Adv2_C2",            (168.0,  730.0, 12.0), 12.0, 12.0, False),
    ("P_Adv3_C1",            (168.0,  808.0, 12.0), 12.0, 12.0, False),
    ("P_Adv3_PreSnowball",   ( 64.0,  808.0, 14.0), 12.0, 12.0, False),
    ("P_Adv3_C2",            (-72.0,  808.0, 26.0), 12.0, 12.0, False),
    ("P_Adv3_Turbin",        (-72.0,  942.0, 26.0), 14.0, 14.0, True),
    ("P_Adv3_CliffApproach", ( -4.0,  942.0, 28.0), 12.0, 12.0, False),
    ("P_F3_Start",           ( 96.0,  942.0, 24.0), 16.0, 18.0, True),
    ("P_F3_End",             ( 96.0, 1432.0, 18.0), 16.0, 12.0, True),
    ("P_Adv4_ForkStart",     ( 96.0, 1488.0, 16.0), 16.0, 12.0, False),
    ("P_Adv4_Merge",         ( 96.0, 1660.0,  8.0), 16.0, 12.0, False),
    ("P_Final_Portal",       ( 96.0, 1750.0,  4.0), 16.0, 18.0, True),
]
PLAZA_BOUNDS = [(p[1], p[2], p[3]) for p in ALL_PLAZAS]


def _terrain_mat_list(mats):
    return [
        mats["snow_white"],       # 0
        mats["snow_soft"],        # 1
        mats["indigo_cliff"],     # 2
        mats["plum_mid"],         # 3
        mats["deep_indigo"],      # 4
        mats["olive_grass"],      # 5
        mats["ice_mid"],          # 6
        mats["sandstone_light"],  # 7 (Frost-Melt top)
        mats["terracotta"],       # 8 (Frost-Melt skirt)
    ]


def build_split_zone(zone_prefix, segs, plaza_indices, mats, col, parent, rng, alcoves_map=None, stepped_set=None):
    """Build EVERY corridor segment & EVERY plaza as its OWN cleanly separated Blender/Unity editable object centered on its own pivot!"""
    mat_list = _terrain_mat_list(mats)
    alcoves_map = alcoves_map or {}
    stepped_set = stepped_set or set()

    for idx, (p0, p1, hw) in enumerate(segs):
        bm = bmesh.new()
        seg_name = f"{zone_prefix}_Seg{idx}"
        add_snow_ribbon(
            bm, p0, p1, hw, rng, mat_list,
            all_plazas=PLAZA_BOUNDS,
            stepped=(idx in stepped_set),
            seg_tag=seg_name,
            alcoves=alcoves_map.get(idx),
        )
        mid = ((p0[0] + p1[0]) * 0.5, (p0[1] + p1[1]) * 0.5, (p0[2] + p1[2]) * 0.5)
        finalize(bm, seg_name, mat_list, col, parent=parent, center_pivot=mid)

    for pi in plaza_indices:
        pname, cxyz, rx, ry, has_gal = ALL_PLAZAS[pi]
        bm = bmesh.new()
        add_snow_plaza(bm, cxyz, rx, ry, rng, has_gallery=has_gal, has_cairns=True)
        finalize(bm, f"{zone_prefix}_{pname}", mat_list, col, parent=parent, center_pivot=cxyz)


def build_ice_cavern_tunnel(mats, col, parent):
    """Vaulted Ice Cavern broken into Ch2_GoaEs_VaultShell + 9 individual Ch2_GoaEs_ArchRib_01..09 objects."""
    mat_list = [mats["indigo_cliff"], mats["ice_mid"], mats["snow_white"], mats["plum_mid"]]
    span_len = 108.0
    cx_mid = 472.0
    tilt = math.atan2(-1.0, 104.0)

    bm_shell = bmesh.new()
    add_box(bm_shell, (cx_mid, 296.0 - 6.2, 5.5), (span_len, 1.8, 7.6), mat_idx=0, rot_euler=(0, tilt, 0))
    add_box(bm_shell, (cx_mid, 296.0 + 6.2, 5.5), (span_len, 1.8, 7.6), mat_idx=0, rot_euler=(0, tilt, 0))
    add_box(bm_shell, (cx_mid, 296.0 - 3.3, 9.7), (span_len, 7.2, 0.9), mat_idx=3, rot_euler=(math.radians(24), tilt, 0))
    add_box(bm_shell, (cx_mid, 296.0 + 3.3, 9.7), (span_len, 7.2, 0.9), mat_idx=3, rot_euler=(math.radians(-24), tilt, 0))
    add_box(bm_shell, (cx_mid, 296.0, 11.2), (span_len, 4.4, 0.65), mat_idx=2, rot_euler=(0, tilt, 0))
    finalize(bm_shell, "Ch2_GoaEs_VaultShell", mat_list, col, parent=parent, center_pivot=(cx_mid, 296.0, 3.5))

    for idx, bx in enumerate((522.0, 510.0, 498.0, 486.0, 474.0, 462.0, 450.0, 438.0, 426.0)):
        bm_rib = bmesh.new()
        zf = 4.0 - ((524.0 - bx) / 104.0) * 1.0
        for sy in (-6.0, 6.0):
            add_box(bm_rib, (bx, 296.0 + sy, zf + 2.4), (3.4, 2.2, 7.8), mat_idx=0, taper_top=0.84)
            add_box(bm_rib, (bx, 296.0 + sy, zf + 6.5), (3.6, 2.4, 0.50), mat_idx=2, taper_top=0.86)
        add_box(bm_rib, (bx, 296.0 - 3.0, zf + 7.4), (3.5, 6.8, 0.95), mat_idx=1, rot_euler=(math.radians(24), 0, 0))
        add_box(bm_rib, (bx, 296.0 + 3.0, zf + 7.4), (3.5, 6.8, 0.95), mat_idx=1, rot_euler=(math.radians(-24), 0, 0))
        add_box(bm_rib, (bx, 296.0, zf + 8.7), (3.8, 3.4, 0.55), mat_idx=2, taper_top=0.85)
        for sy in (-4.4, 4.4):
            add_box(bm_rib, (bx, 296.0 + sy, zf + 6.1), (0.55, 0.55, 1.35), mat_idx=1, taper_top=1.8)
        finalize(bm_rib, f"Ch2_GoaEs_ArchRib_{idx + 1:02d}", mat_list, col, parent=parent, center_pivot=(bx, 296.0, zf))


def build_skating_surfaces_and_river(mats, col, parent):
    # 1. Adv1 Ice Skating surface (+Z corridor X=590, Y=212..276, Z=4.02)
    bm1 = bmesh.new()
    add_box(bm1, (590.0, 244.0, 4.02), (9.8, 64.0, 0.08), mat_idx=0)
    for sx in (-5.15, 5.15):
        add_box(bm1, (590.0 + sx, 244.0, 4.30), (0.65, 64.0, 0.56), mat_idx=1, taper_top=0.78)
    finalize(bm1, "Ch2_IceSkating_Z1", [mats["frost_ice"], mats["ice_mid"]], col, parent=parent, center_pivot=(590.0, 244.0, 4.0))

    # 2. Adv2 Downhill Ice Skating Chute (-X -> +X: X=-38..+46, Y=730, descending Z=11.78 -> 2.72)
    bm2 = bmesh.new()
    n_seg = 21
    x0, x1 = -38.0, 46.0
    for i in range(n_seg):
        sx0 = x0 + (x1 - x0) * (i / n_seg)
        sx1 = x0 + (x1 - x0) * ((i + 1) / n_seg)
        xm = 0.5 * (sx0 + sx1)
        dx = sx1 - sx0
        z0 = 12.0 - ((sx0 - (-40.0)) / 88.0) * 9.5 + 0.05
        z1 = 12.0 - ((sx1 - (-40.0)) / 88.0) * 9.5 + 0.05
        zm = 0.5 * (z0 + z1)
        dz = z1 - z0
        pitch = -math.atan2(dz, dx)
        seg_len = math.hypot(dx, dz) + 0.08
        add_box(bm2, (xm, 730.0, zm), (seg_len, 10.6, 0.12), mat_idx=0, rot_euler=(0, pitch, 0))
        for sy in (-5.55, 5.55):
            add_box(bm2, (xm, 730.0 + sy, zm + 0.28), (seg_len, 0.65, 0.58), mat_idx=1, taper_top=0.78, rot_euler=(0, pitch, 0))
    finalize(bm2, "Ch2_IceSkating_Z2", [mats["frost_ice"], mats["ice_mid"]], col, parent=parent, center_pivot=(4.0, 730.0, 7.25))

    # 5 Individual staggered narrow canyon cliff squeeze walls along downhill Z2 chute!
    for idx, wx in enumerate((-24.0, -8.0, 8.0, 24.0, 38.0)):
        bm_w = bmesh.new()
        wz = 12.0 - ((wx - (-40.0)) / 88.0) * 9.5
        side = -1.0 if idx % 2 == 0 else 1.0
        wall_len_y = 5.4
        wy = 730.0 + side * (6.2 - wall_len_y * 0.5)
        add_box(bm_w, (wx, wy, wz + 2.1), (6.4, wall_len_y, 4.6), mat_idx=0, taper_top=0.84)
        add_box(bm_w, (wx, wy, wz + 4.5), (6.7, wall_len_y + 0.2, 0.45), mat_idx=1, taper_top=0.86)
        add_box(bm_w, (wx, wy - side * (wall_len_y * 0.46), wz + 1.4), (3.8, 0.85, 2.8), mat_idx=2, taper_top=0.78)
        finalize(bm_w, f"Ch2_IceChute_NarrowWall_{idx + 1:02d}", [mats["indigo_cliff"], mats["snow_white"], mats["ice_mid"]], col, parent=parent, center_pivot=(wx, wy, wz))

    # 3. Adv2 Elevated Frozen River Pocket + Separate West & East River Cliffs
    bm_r = bmesh.new()
    add_box(bm_r, (-52.0, 582.0, 10.60), (44.0, 68.0, 0.35), mat_idx=0)
    finalize(bm_r, "Ch2_FrostWater_RiverPocket", [mats["frost_ice"]], col, parent=parent, center_pivot=(-52.0, 582.0, 10.60))

    for cname, sx in (("Ch2_FrostRiver_Cliff_W", -1.0), ("Ch2_FrostRiver_Cliff_E", 1.0)):
        bm_c = bmesh.new()
        bx = -52.0 + sx * 23.5
        bh = 13.8 - WORLD_FLOOR_Z
        add_box(bm_c, (bx, 582.0, WORLD_FLOOR_Z + bh * 0.5), (6.8, 74.0, bh), mat_idx=0, taper_top=0.86)
        add_box(bm_c, (bx, 582.0, 13.65), (7.2, 74.0, 0.65), mat_idx=1, taper_top=0.86)
        finalize(bm_c, cname, [mats["indigo_cliff"], mats["snow_white"]], col, parent=parent, center_pivot=(bx, 582.0, 12.0))


def _add_organic_mountain(bm, cx, cy, rx, ry, top_z, seed, has_side_shoulder=True):
    """Build asymmetric irregular 9-sided faceted alpine mountain massif (NOT boxy bricks!), rooted at WORLD_FLOOR_Z."""
    rgen = random.Random(seed)
    n_sides = 9
    angles = [((i / float(n_sides)) * math.pi * 2.0 + rgen.uniform(-0.18, 0.18)) for i in range(n_sides)]
    spokes = [rgen.uniform(0.72, 1.32) for _ in range(n_sides)]
    rot_yaw = rgen.uniform(0.0, math.pi * 2.0)
    cy_shift = rgen.uniform(-rx * 0.18, rx * 0.18)
    cx_shift = rgen.uniform(-rx * 0.18, rx * 0.18)

    # Tier heights from -68m seabed up to jagged snow ridge crest
    tiers = [
        (WORLD_FLOOR_Z,       1.08, 0),
        (-16.0,               0.92, 1),
        (top_z * 0.34,        0.74, 2),
        (top_z * 0.72,        0.48, 3),
        (top_z * 0.92,        0.24, 4),
    ]
    rings = []
    for ti, (tz, sc, _) in enumerate(tiers):
        ring = []
        shx = cx_shift * (ti / 4.0)
        shy = cy_shift * (ti / 4.0)
        for i in range(n_sides):
            ang = angles[i] + rot_yaw
            sp = spokes[i] * (0.94 + 0.12 * math.sin(i * 2.3 + ti))
            px = cx + shx + math.cos(ang) * rx * sc * sp
            py = cy + shy + math.sin(ang) * ry * sc * sp
            pjz = tz + (rgen.uniform(-3.5, 4.5) if ti in (2, 3, 4) else 0.0)
            ring.append(bm.verts.new((px, py, pjz)))
        rings.append(ring)

    # Faceted asymmetrical summit ridge peak
    peak_v = bm.verts.new((cx + cx_shift * 1.15, cy + cy_shift * 1.15, top_z + rgen.uniform(8.0, 22.0)))
    bm.faces.new(list(reversed(rings[0]))).material_index = 0
    for ti in range(len(tiers) - 1):
        mi = tiers[ti][2]
        r0, r1 = rings[ti], rings[ti + 1]
        for i in range(n_sides):
            jn = (i + 1) % n_sides
            bm.faces.new((r0[i], r0[jn], r1[jn], r1[i])).material_index = mi
    top_ring = rings[-1]
    for i in range(n_sides):
        jn = (i + 1) % n_sides
        bm.faces.new((top_ring[i], top_ring[jn], peak_v)).material_index = 4

    # Optional asymmetrical lower rock shoulder / buttress spur for organic compound silhouettes
    if has_side_shoulder:
        sa = rot_yaw + rgen.uniform(0.4, 1.8)
        scx = cx + math.cos(sa) * rx * 0.62
        scy = cy + math.sin(sa) * ry * 0.62
        _add_organic_mountain(bm, scx, scy, rx * 0.62, ry * 0.56, top_z * rgen.uniform(0.54, 0.72), seed + 77, has_side_shoulder=False)


def build_gorge_floor_and_peaks(mats, col, parent, rng):
    bm_f = bmesh.new()
    xs = [float(x) for x in range(-400, 941, 40)]
    ys = [float(y) for y in range(-280, 2121, 40)]
    grid = []
    for gx in xs:
        row = []
        for gy in ys:
            cr = math.sin(gx * 0.024) * math.cos(gy * 0.020) * 3.8 + math.cos((gx + gy) * 0.015) * 2.4
            gz = WORLD_FLOOR_Z + cr
            if gx < -150 or gx > 670 or gy < -65 or gy > 1845:
                d_out = max(max(-150 - gx, gx - 670), max(-65 - gy, gy - 1845))
                gz += min(130.0, d_out * 0.45 + rng.uniform(-2.0, 3.0))
            row.append(bm_f.verts.new((gx, gy, gz)))
        grid.append(row)

    for xi in range(len(xs) - 1):
        for yi in range(len(ys) - 1):
            v00, v10 = grid[xi][yi], grid[xi + 1][yi]
            v01, v11 = grid[xi][yi + 1], grid[xi + 1][yi + 1]
            avg_z = (v00.co.z + v10.co.z + v11.co.z + v01.co.z) * 0.25
            mi = 0 if avg_z > -40.0 else (1 if avg_z > -54.0 else 2)
            bm_f.faces.new((v00, v10, v11)).material_index = mi
            bm_f.faces.new((v00, v11, v01)).material_index = mi

    finalize(bm_f, "Ch2_SnowGorge_Floor", [mats["glacier_far"], mats["indigo_cliff"], mats["deep_indigo"]], col, parent=parent, recalc=False)

    # Organic sinuous 360-degree mountain ranges (each mountain massif = separate editable Blender/Unity object!)
    mtn_mats = [mats["deep_indigo"], mats["indigo_cliff"], mats["plum_mid"], mats["glacier_far"], mats["snow_white"]]
    seed_counter = 500
    idx = 0

    def emit_mtn(name_prefix, cx, cy, rx, ry, top_z, has_shoulder=True):
        nonlocal seed_counter, idx
        idx += 1
        seed_counter += 13
        bm = bmesh.new()
        _add_organic_mountain(bm, cx, cy, rx, ry, top_z, seed_counter, has_side_shoulder=has_shoulder)
        finalize(bm, f"{name_prefix}_{idx:02d}", mtn_mats, col, parent=parent, center_pivot=(cx, cy, 0.0))

    # Undulating sinuous perimeter mountains enclosing East, West, North, and South organically (no square rows!)
    for t_step in range(18):
        u = -120.0 + t_step * 120.0
        wave_w = math.sin(t_step * 0.75) * 44.0
        wave_e = math.cos(t_step * 0.68) * 46.0
        emit_mtn("Ch2_Mtn_WestInner", -185.0 + wave_w, u, rng.uniform(72, 108), rng.uniform(82, 120), rng.uniform(78, 125))
        emit_mtn("Ch2_Mtn_WestOuter", -290.0 + wave_w * 0.6, u + 55.0, rng.uniform(105, 145), rng.uniform(110, 155), rng.uniform(145, 225))
        emit_mtn("Ch2_Mtn_EastInner",  705.0 + wave_e, u + 20.0, rng.uniform(74, 110), rng.uniform(85, 125), rng.uniform(82, 132))
        emit_mtn("Ch2_Mtn_EastOuter",  815.0 + wave_e * 0.6, u - 35.0, rng.uniform(108, 150), rng.uniform(115, 160), rng.uniform(150, 235))

    for t_step in range(9):
        x = -120.0 + t_step * 110.0
        ws = math.sin(t_step * 0.9) * 32.0
        wn = math.cos(t_step * 0.85) * 36.0
        emit_mtn("Ch2_Mtn_SouthInner", x, -115.0 + ws, rng.uniform(75, 108), rng.uniform(70, 98), rng.uniform(72, 118))
        emit_mtn("Ch2_Mtn_SouthOuter", x + 50.0, -210.0 + ws * 0.7, rng.uniform(105, 145), rng.uniform(98, 138), rng.uniform(135, 210))
        emit_mtn("Ch2_Mtn_NorthInner", x, 1875.0 + wn, rng.uniform(78, 115), rng.uniform(72, 102), rng.uniform(86, 138))
        emit_mtn("Ch2_Mtn_NorthOuter", x - 45.0, 1985.0 + wn * 0.7, rng.uniform(110, 150), rng.uniform(105, 145), rng.uniform(155, 240))

    # Sculpted Interior Mountain Mesas inside open basin pockets (clear >= 34m of all routes)
    interior_islands = [
        (260.0,  55.0, 44.0, 38.0, 36.0),
        (465.0,  75.0, 48.0, 42.0, 44.0),
        (225.0, 385.0, 42.0, 38.0, 34.0),
        (485.0, 415.0, 40.0, 36.0, 38.0),
        (165.0, 610.0, 38.0, 34.0, 32.0),
        (320.0, 635.0, 48.0, 40.0, 44.0),
        (-95.0, 1160.0, 52.0, 58.0, 48.0),
        (245.0, 1120.0, 50.0, 55.0, 46.0),
        (450.0, 1260.0, 62.0, 68.0, 58.0),
        (-75.0, 1520.0, 48.0, 58.0, 44.0),
        (255.0, 1540.0, 52.0, 60.0, 50.0),
        (460.0, 1600.0, 58.0, 64.0, 56.0),
    ]
    for cx, cy, rx, ry, top_z in interior_islands:
        emit_mtn("Ch2_Interior_Mesa", cx, cy, rx, ry, top_z, has_shoulder=True)


def build_modular_template_kit(mats, col_mod):
    """Build 10 standalone snap-together LEGO-style 90-degree template blocks in showcase grid."""
    kit_mats = [mats["snow_white"], mats["snow_soft"], mats["indigo_cliff"], mats["plum_mid"], mats["olive_grass"], mats["frost_ice"], mats["ice_mid"], mats["sandstone_light"], mats["terracotta"]]

    def add_skirt_block(bm, cx, cy, sx, sy, top_z=0.0, bot_z=-18.0, m_top=0, m_skirt=2):
        h = top_z - bot_z
        add_box(bm, (cx, cy, bot_z + h * 0.5), (sx, sy, h), mat_idx=m_skirt, taper_top=0.90)
        add_box(bm, (cx, cy, top_z - 0.15), (sx * 0.98, sy * 0.98, 0.30), mat_idx=m_top)

    row1_y = -155.0
    row2_y = -225.0
    # 1. Straight Corridor 12x12m
    bm = bmesh.new()
    add_skirt_block(bm, 0, 0, 12, 12)
    add_box(bm, (-5.1, 0, 0.08), (1.3, 4.2, 0.34), mat_idx=1, taper_top=0.75)
    add_box(bm, ( 5.1, 0, 0.08), (1.3, 4.2, 0.34), mat_idx=4, taper_top=0.75)
    finalize(bm, "Mod_Ch2_StraightCorridor_12x12m", kit_mats, col_mod, location=(-76, row1_y, 0))

    # 2. Straight Corridor 12x24m
    bm = bmesh.new()
    add_skirt_block(bm, 0, 0, 12, 24)
    for y in (-7.0, 0.0, 7.0):
        add_box(bm, (-5.1, y, 0.08), (1.3, 3.6, 0.34), mat_idx=1, taper_top=0.75)
        add_box(bm, ( 5.1, y, 0.08), (1.3, 3.6, 0.34), mat_idx=4, taper_top=0.75)
    finalize(bm, "Mod_Ch2_StraightCorridor_12x24m", kit_mats, col_mod, location=(-38, row1_y, 0))

    # 3. Corner Plaza 24x24m
    bm = bmesh.new()
    add_snow_plaza(bm, (0, 0, 0), 12.0, 12.0, random.Random(10), has_gallery=False, has_cairns=True)
    finalize(bm, "Mod_Ch2_CornerPlaza_24x24m", kit_mats, col_mod, location=(0, row1_y, 0))

    # 4. Ramp Slope 12x18m (rises +4m smoothly)
    bm = bmesh.new()
    add_snow_ribbon(bm, (0, -9, 0), (0, 9, 4.0), 6.0, random.Random(11), kit_mats)
    finalize(bm, "Mod_Ch2_RampSlope_12x18m", kit_mats, col_mod, location=(38, row1_y, 0))

    # 5. Ice Skating Floor 10x24m
    bm = bmesh.new()
    add_skirt_block(bm, 0, 0, 12, 24, top_z=-0.05)
    add_box(bm, (0, 0, 0.02), (9.6, 24.0, 0.08), mat_idx=5)
    for sx in (-5.1, 5.1):
        add_box(bm, (sx, 0, 0.28), (0.65, 24.0, 0.56), mat_idx=6, taper_top=0.78)
    finalize(bm, "Mod_Ch2_IceSkatingFloor_10x24m", kit_mats, col_mod, location=(76, row1_y, 0))

    # 6. Snowball Ramp 12x24m + 2 side alcoves
    bm = bmesh.new()
    add_snow_ribbon(bm, (0, -12, 0), (0, 12, 4.0), 6.0, random.Random(12), kit_mats, alcoves=[0.50])
    finalize(bm, "Mod_Ch2_SnowballRamp_12x24m", kit_mats, col_mod, location=(-82, row2_y, 0))

    # 7. Ice Cavern Module 14m (pitched UPWARD cathedral arch!)
    bm = bmesh.new()
    add_skirt_block(bm, 0, 0, 12, 14)
    for sy in (-6.1, 6.1):
        add_box(bm, (sy, 0, 3.8), (1.8, 3.6, 7.6), mat_idx=2, taper_top=0.82)
        add_box(bm, (sy, 0, 7.8), (2.0, 3.8, 0.45), mat_idx=0)
    add_box(bm, (-2.9, 0, 8.7), (6.8, 3.6, 0.9), mat_idx=6, rot_euler=(0, math.radians(-22), 0))
    add_box(bm, ( 2.9, 0, 8.7), (6.8, 3.6, 0.9), mat_idx=6, rot_euler=(0, math.radians( 22), 0))
    add_box(bm, (0, 0, 10.0), (3.2, 3.8, 0.5), mat_idx=0)
    finalize(bm, "Mod_Ch2_IceCavern_Module_14m", kit_mats, col_mod, location=(-52, row2_y, 0))

    # 8. Ice Gorge Pocket 36x36m (enclosed rock basin on all flanks, water seated inside!)
    bm = bmesh.new()
    add_box(bm, (0, 0, -1.4), (34, 34, 0.35), mat_idx=5)
    for sx in (-19.5, 19.5):
        add_skirt_block(bm, sx, 0, 6.0, 40.0, top_z=1.8, bot_z=-18.0, m_top=0, m_skirt=2)
    for sy in (-19.5, 19.5):
        add_skirt_block(bm, 0, sy, 33.0, 6.0, top_z=0.5, bot_z=-18.0, m_top=1, m_skirt=2)
    finalize(bm, "Mod_Ch2_IceGorgePocket_36x60m", kit_mats, col_mod, location=(-10, row2_y, 0))

    # 9. Coaster Station 28x24m
    bm = bmesh.new()
    add_snow_plaza(bm, (0, 0, 0), 14.0, 12.0, random.Random(13), has_gallery=True, has_cairns=True)
    finalize(bm, "Mod_Ch2_CoasterStation_28x24m", kit_mats, col_mod, location=(35, row2_y, 0))

    # 10. FrostMelt End Deck 32x36m
    bm = bmesh.new()
    add_snow_plaza(bm, (96, 1750, 0), 16.0, 18.0, random.Random(14), has_gallery=True, has_cairns=True)
    for v in bm.verts:
        v.co.x -= 96.0
        v.co.y -= 1750.0
    finalize(bm, "Mod_Ch2_FrostMeltEndDeck_32x36m", kit_mats, col_mod, location=(76, row2_y, 0))


def run_audit(col_world, col_mod):
    loose = 0
    smooth = 0
    ngons = 0
    missing = 0
    meshes = [o for o in list(col_world.all_objects) + list(col_mod.all_objects) if o.type == "MESH"]
    for o in meshes:
        m = o.data
        if not m.materials or any(mat is None for mat in m.materials):
            missing += 1
        used = set()
        for p in m.polygons:
            if p.use_smooth:
                smooth += 1
            if len(p.vertices) > 4:
                ngons += 1
            for vi in p.vertices:
                used.add(vi)
        loose += max(0, len(m.vertices) - len(used))
    print(f"[CH2 KIT AUDIT] meshes={len(meshes)} | looseVerts={loose} | smoothFaces={smooth} | ngons={ngons} | missingMats={missing}")
    print(f"[CH2 SEAM AUDIT] junctions_ok={_SEAM_LOG['junctions_ok']}/{_SEAM_LOG['junctions_checked']} | max_dz={_SEAM_LOG['max_dz']:.4f}m | max_slope={_SEAM_LOG['max_slope_deg']:.2f}deg @ {_SEAM_LOG['max_slope_at']} | issues={_SEAM_LOG['issues']}")
    if loose > 0 or smooth > 0 or ngons > 0 or missing > 0 or _SEAM_LOG["issues"]:
        raise RuntimeError(f"Audit failed! issues={_SEAM_LOG['issues']}")


def render_previews():
    os.makedirs(RENDER_DIR, exist_ok=True)
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    world = bpy.data.worlds.new("SnowPreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.44, 0.42, 0.66, 1.0)
        bg.inputs["Strength"].default_value = 0.95

    sun = bpy.data.lights.new("Sun_Snow", type="SUN")
    sun.energy = 3.2
    sun.color = (0.96, 0.94, 1.0)
    so = bpy.data.objects.new("Sun_Snow", sun)
    so.rotation_euler = (math.radians(44), 0, math.radians(-38))
    scene.collection.objects.link(so)

    cam_d = bpy.data.cameras.new("SnowCam")
    cam_d.clip_end = 5000.0
    cam = bpy.data.objects.new("SnowCam", cam_d)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def shoot(fname, loc, tgt, lens=35.0):
        cam_d.lens = lens
        cam.location = loc
        cam.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, fname)
        bpy.ops.render.render(write_still=True)
        print(f"[RENDER] Saved {fname}")

    # Move modular LEGO blocks temporarily offscreen if needed, shoot previews, and verify framing
    shoot("ch2_kit_topdown_preview.png", (255, 880, 2650), (255, 880, 0), lens=28.0)
    shoot("ch2_kit_z0_coaster_preview.png", (-48, -32, 68), (88, 140, 14))
    shoot("ch2_kit_cavern_river_preview.png", (555, 220, 58), (445, 296, 8))
    shoot("ch2_kit_snowball_conduit_preview.png", (-95, 650, 75), (25, 760, 12))
    # Hide mountain objects during South LEGO grid render so camera isn't occluded
    mtn_col = bpy.data.collections.get("07_Environment_Mountains")
    hidden_mtns = []
    if mtn_col:
        for obj in mtn_col.all_objects:
            hidden_mtns.append((obj, obj.hide_render))
            obj.hide_render = True
    shoot("ch2_kit_modular_lego_preview.png", (2, -395, 145), (2, -188, 0), lens=26.0)
    for obj, prev_h in hidden_mtns:
        obj.hide_render = prev_h


def main():
    clear_scene()
    rng = random.Random(2026)
    mats = build_materials()
    _SEAM_LOG.update({"max_slope_deg": 0.0, "max_slope_at": "", "junctions_checked": 0, "junctions_ok": 0, "max_dz": 0.0, "issues": [], "stacks": 0})

    col_world = get_col("01_Ch2_Orthogonal_World")
    col_z0 = get_col("01_Zone0_Arrival", col_world)
    col_z1 = get_col("02_Zone1_Adv1", col_world)
    col_goa = get_col("03_GoaEs_Cavern", col_world)
    col_z2 = get_col("04_Zone2_Adv2", col_world)
    col_z3 = get_col("05_Zone3_Adv3", col_world)
    col_z4 = get_col("06_Zone4_Adv4", col_world)
    col_mtn = get_col("07_Environment_Mountains", col_world)
    col_mod = get_col("02_Modular_Template_Kit")
    root = create_empty("Ch2_OrthogonalSnow_Root", col_world)

    # Every terrain segment & plaza separated cleanly into its own object with centered pivot!
    build_split_zone("Ch2_Z0", [
        ((0.0, 12.0, 14.0), (0.0, 48.0, 16.0), 6.2),
        ((12.0, 102.0, 20.0), (76.0, 102.0, 20.0), 6.2),
        ((88.0, 114.0, 20.0), (88.0, 178.0, 8.0), 6.2),
        ((100.0, 190.0, 8.0), (148.0, 190.0, 4.0), 6.2),
    ], [0, 1, 2, 3, 4], mats, col_z0, root, rng, alcoves_map={2: [0.30, 0.70]})

    build_split_zone("Ch2_F1Start", [], [5], mats, col_z1, root, rng)
    build_split_zone("Ch2_F1End", [], [6], mats, col_z1, root, rng)

    build_split_zone("Ch2_Adv1", [
        ((590.0, 204.0, 4.0), (590.0, 284.0, 4.0), 6.2),
        ((578.0, 296.0, 4.0), (524.0, 296.0, 4.0), 6.2),
        ((524.0, 296.0, 4.0), (420.0, 296.0, 3.0), 6.2),
        ((376.0, 308.0, 2.0), (376.0, 352.0, 2.0), 6.2),
        ((376.0, 386.0, 4.0), (376.0, 414.0, 4.0), 6.2),
        ((376.0, 450.0, 10.0), (376.0, 488.0, 2.0), 6.2),
    ], [7, 8, 9, 10], mats, col_z1, root, rng, stepped_set={5})
    build_ice_cavern_tunnel(mats, col_goa, root)

    build_split_zone("Ch2_F2Start", [], [11], mats, col_z2, root, rng)
    build_split_zone("Ch2_F2End", [], [12], mats, col_z2, root, rng)

    build_split_zone("Ch2_Adv2", [
        ((-52.0, 516.0, 12.0), (-52.0, 532.0, 12.0), 6.2),
        ((-40.0, 730.0, 12.0), ( 48.0, 730.0,  2.5), 6.2),
        (( 86.0, 730.0,  2.5), (156.0, 730.0, 12.0), 6.2),
        ((168.0, 742.0, 12.0), (168.0, 796.0, 12.0), 6.2),
    ], [13, 14, 15, 16, 17, 18, 19], mats, col_z2, root, rng)
    build_skating_surfaces_and_river(mats, col_z2, root)

    build_split_zone("Ch2_Adv3", [
        ((156.0, 808.0, 12.0), (122.0, 808.0, 12.0), 6.2),
        ((106.0, 808.0, 12.0), ( 76.0, 808.0, 14.0), 6.2),
        (( 52.0, 808.0, 14.0), (-60.0, 808.0, 26.0), 6.2),
        ((-80.0, 820.0, 26.0), (-80.0, 878.0, 26.0), 3.4),
        ((-80.0, 892.0, 26.0), (-80.0, 928.0, 26.0), 3.4),
        ((-64.0, 820.0, 26.0), (-64.0, 928.0, 26.0), 3.4),
        ((  8.0, 942.0, 28.0), ( 80.0, 942.0, 24.0), 6.2),
    ], [20, 21, 22, 23, 24], mats, col_z3, root, rng, alcoves_map={2: [0.18, 0.40, 0.62, 0.84]})

    build_split_zone("Ch2_F3Start", [], [25], mats, col_z4, root, rng)
    build_split_zone("Ch2_F3End", [], [26], mats, col_z4, root, rng)

    build_split_zone("Ch2_Adv4", [
        (( 96.0, 1444.0, 18.0), ( 96.0, 1476.0, 16.0), 7.0),
        (( 85.0, 1500.0, 16.0), ( 85.0, 1530.0, 14.2), 3.8),
        (( 85.0, 1588.0, 11.2), ( 85.0, 1612.0, 10.0), 3.8),
        (( 85.0, 1630.0,  9.0), ( 85.0, 1648.0,  8.0), 3.8),
        ((107.0, 1500.0, 16.0), (107.0, 1524.0, 14.6), 3.8),
        ((107.0, 1550.0, 13.2), (107.0, 1606.0, 10.2), 3.8),
        ((107.0, 1632.0,  8.8), (107.0, 1648.0,  8.0), 3.8),
        (( 96.0, 1672.0,  8.0), ( 96.0, 1732.0,  4.0), 7.0),
    ], [27, 28, 29], mats, col_z4, root, rng, stepped_set={7})

    build_gorge_floor_and_peaks(mats, col_mtn, root, rng)
    build_modular_template_kit(mats, col_mod)

    run_audit(col_world, col_mod)
    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for sp in area.spaces:
                    if sp.type == "VIEW_3D":
                        sp.shading.type = "MATERIAL"
                        sp.clip_end = 5000.0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[SAVE] {BLEND_PATH}")
    render_previews()


if __name__ == "__main__":
    main()
