"""Build Chapter 3: Arid Canyon & Desert Ruins (.blend master kit — Tearaway Unfolded Style).

Target Length: 4,960m (Y = -160 .. +4,800 in Blender => Z = -160 .. +4,800 in Unity) = 1.50x Chapter 2 (3,308m).
Design Principles:
- Biped 2 High Cliff Spines over open lethal abyss (thick stratified cliff skirts plunging -24m below each deck).
- Rising Elevation Arc: Y_unity = 4m (Frost-Melt border) -> 12m (Mesa Overlook) -> 6m..10.2m (Puzzle 1) ->
  22m (Puzzle 2 Oasis Chasm) -> 42m (Puzzle 3 Citadel) -> 54m (Victory Altar & BorderGate_ToCh4).
- 4 Focused Adventure Zones x MAX 2 escalating mechanics (Intro -> Twist -> Mastery) + 3 flat NetBuild Puzzle Plazas.
- Biome transition: Frost-Melt snow patches near Y=-160..-110 -> Arid terracotta/ocher -> Mossy Highland stones at Y=3,700..4,800.
"""

import math
import os
import sys
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

_BLENDER_DIR = os.path.dirname(os.path.abspath(__file__))
if _BLENDER_DIR not in sys.path:
    sys.path.insert(0, _BLENDER_DIR)
import build_ch3_canyon_props as canyon_props

PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch3_desert_canyon_kit.blend")
RENDER_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"

WORLD_FLOOR_Z = -68.0
SKIRT_DEPTH = 72.0  # fallback nominal depth (all cliffs now plunge down to WORLD_FLOOR_Z!)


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
    return {
        "sandstone_light": make_mat("Mat_Ch3_SandstoneLight", (0.87, 0.61, 0.34, 1.0), 0.84),
        "sandstone_mid": make_mat("Mat_Ch3_SandstoneMid", (0.79, 0.43, 0.27, 1.0), 0.86),
        "terracotta": make_mat("Mat_Ch3_Terracotta", (0.68, 0.31, 0.20, 1.0), 0.86),
        "terracotta_dark": make_mat("Mat_Ch3_TerracottaDark", (0.35, 0.23, 0.28, 1.0), 0.88),
        "sand_flap": make_mat("Mat_Ch3_SandFlap", (0.93, 0.72, 0.44, 1.0), 0.82),
        "snow_melt": make_mat("Mat_Ch3_SnowMelt", (0.90, 0.93, 0.98, 1.0), 0.80),
        "moss_stone": make_mat("Mat_Ch3_MossStone", (0.38, 0.48, 0.40, 1.0), 0.86),
        "pine_green": make_mat("Mat_Ch3_PineGreen", (0.20, 0.39, 0.30, 1.0), 0.84),
        "cactus_green": make_mat("Mat_Ch3_CactusGreen", (0.26, 0.56, 0.33, 1.0), 0.80),
        "acacia_olive": make_mat("Mat_Ch3_AcaciaOlive", (0.44, 0.52, 0.24, 1.0), 0.85),
        "desert_gold_leaf": make_mat("Mat_Ch3_DesertGoldLeaf", (0.78, 0.60, 0.24, 1.0), 0.84),
        "cedar_wood": make_mat("Mat_Ch3_CedarWood", (0.48, 0.26, 0.16, 1.0), 0.82),
        "crimson_cloth": make_mat("Mat_Ch3_CrimsonCloth", (0.86, 0.22, 0.19, 1.0), 0.68),
        "chevron_gold": make_mat("Mat_Ch3_ChevronGold", (0.98, 0.75, 0.22, 1.0), 0.55),
        "cloth_cream": make_mat("Mat_Ch3_ClothCream", (0.94, 0.89, 0.78, 1.0), 0.78),
        "oasis_cyan": make_mat("Mat_Ch3_OasisCyan", (0.14, 0.71, 0.69, 1.0), 0.18, alpha=0.86),
        "amber_glow": make_mat("Mat_Ch3_AmberGlow", (1.00, 0.68, 0.18, 1.0), 0.32, emission=(1.0, 0.62, 0.14), emission_strength=2.2),
        "saffron_wind": make_mat("Mat_Ch3_SaffronWind", (0.98, 0.64, 0.24, 1.0), 0.42, emission=(0.95, 0.56, 0.18), emission_strength=1.2),
        "mesa_far": make_mat("Mat_Ch3_MesaFar", (0.58, 0.34, 0.38, 1.0), 0.90),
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


def finalize(bm, name, mat_list, col, parent=None, recalc=True):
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
    col.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    return obj


def finalize_centered(bm, name, mat_list, col, origin_world, parent=None, recalc=True):
    ox, oy, oz = origin_world
    for v in bm.verts:
        v.co.x -= ox
        v.co.y -= oy
        v.co.z -= oz
    obj = finalize(bm, name, mat_list, col, parent=parent, recalc=recalc)
    obj.location = (ox, oy, oz)
    return obj


# ==============================================================================
# SCULPTED ROCK TERRAIN SPINE & MULTI-TIER MESA PLAZA BUILDERS
# - Gentle walkable stone humps ("naikan dikit", +0.40..+1.25m, slope <= 16 deg)
# - Flared seamless apron collars joining every ribbon <-> plaza (0.000m seam!)
# - Stepped outer sandstone side shelves, subtle non-blocking rock kerbs, & flagstones
# - 4-strata faceted rock walls plunging down to WORLD_FLOOR_Z (-68.0m)
# - Iconic caprock hoodoo silhouettes for Adv 3 geyser monolith pillars
# ==============================================================================

# Obstacle flat-zone keepouts (x, y, flat_radius_m) — zero humps/stacks right under Shockwaves / Wind floors!
FLAT_OBSTACLE_CENTERS = [
    (  0.0,  -26.0,  5.8),   # Z0_Shockwave_Warmup
    (-22.0,  158.0,  5.8),   # Adv1_Shockwave_1
    (-58.0,  444.0,  5.8),   # Adv1_Shockwave_Exit
    (-58.0,  620.0,  7.0),   # Adv2_Shockwave_Court
    (-20.0,  620.0, 13.0),   # Adv2_Wind_1 corridor
    ( 22.0,  620.0, 13.0),   # Adv2_Wind_2 corridor
    ( 66.0,  672.0,  5.8),   # Adv2_Shockwave_Curve
    ( 66.0,  782.0, 13.0),   # Adv2_Wind_3 corridor
    ( 66.0,  828.0, 13.0),   # Adv2_Wind_4 corridor
    ( 66.0, 1084.0,  5.8),   # Adv3_Shockwave_1
    ( 66.0, 1112.0,  5.8),   # Adv3_Shockwave_2
]

# Track max walkable slope & junction welds during build for automated audit
_SEAM_LOG = {"max_slope_deg": 0.0, "max_slope_at": "", "junctions_checked": 0, "junctions_ok": 0, "max_dz": 0.0, "issues": [], "stacks": 0}


def _mat_pair_for_y(y_pos):
    if y_pos < -112.0:
        return 3, 1  # Frost-Melt snow caps on terracotta cliffs
    if y_pos > 1180.0:
        return 4, 2  # Mossy highland transition approaching Ch. 4
    return 0, 1      # Arid Canyon sandstone top + terracotta strata skirt


def _find_touching_plaza(pt_xyz, all_plazas, tol=0.65):
    px, py, pz = pt_xyz
    for (cx, cy, cz), rx, ry in all_plazas:
        on_x = abs(abs(px - cx) - rx) <= tol and abs(py - cy) <= ry + tol
        on_y = abs(abs(py - cy) - ry) <= tol and abs(px - cx) <= rx + tol
        if on_x or on_y:
            return ((cx, cy, cz), rx, ry)
    return None


def _eval_hump_offset(x, y, s, length_xy, humps):
    if not humps or length_xy < 14.0:
        return 0.0
    # Strictly fade to 0.000m over first & last 6.0m of every ribbon (seamless plaza & gap lips!)
    edge_fade = smoothstep(0.0, 6.0, s) * smoothstep(0.0, 6.0, length_xy - s)
    if edge_fade <= 1e-4:
        return 0.0
    # Keep Shockwave centers & Wind floors completely smooth
    flat_mask = 1.0
    for fx, fy, rf in FLAT_OBSTACLE_CENTERS:
        d = math.hypot(x - fx, y - fy)
        flat_mask = min(flat_mask, smoothstep(rf, rf + 5.0, d))
    if flat_mask <= 1e-4:
        return 0.0

    dz = 0.0
    for s_frac, hw_m, h_m in humps:
        sc = s_frac * length_xy
        d = abs(s - sc)
        if d < hw_m:
            dz += h_m * 0.5 * (1.0 + math.cos(math.pi * d / max(0.5, hw_m)))
    return dz * edge_fade * flat_mask


def _is_near_flat_obstacle(x, y, pad=1.5):
    for fx, fy, rf in FLAT_OBSTACLE_CENTERS:
        if math.hypot(x - fx, y - fy) < (rf + pad):
            return True
    return False


def add_cliff_ribbon(bm, p0, p1, half_w, rng, mat_slots, all_plazas=None, humps=None, stepped_descent=False, seg_tag="", walkable_pads=None):
    """Build a sculpted 4-strata desert canyon ribbon rooted down to WORLD_FLOOR_Z (-68m),
    with gentle playable rock rises, organic width, flared plaza aprons, side shelves, kerbs, flagstones, & neat top stacks."""
    a, b = Vector(p0), Vector(p1)
    delta = b - a
    length_xy = math.hypot(delta.x, delta.y)
    if length_xy < 0.2:
        return

    all_plazas = all_plazas or []
    start_plaza = _find_touching_plaza(p0, all_plazas)
    end_plaza = _find_touching_plaza(p1, all_plazas)

    # Record seam continuity against connected plazas
    for end_name, pt, pl in (("start", p0, start_plaza), ("end", p1, end_plaza)):
        if pl is not None:
            dz = abs(pt[2] - pl[0][2])
            _SEAM_LOG["junctions_checked"] += 1
            _SEAM_LOG["max_dz"] = max(_SEAM_LOG["max_dz"], dz)
            if dz <= 0.002:
                _SEAM_LOG["junctions_ok"] += 1
            else:
                _SEAM_LOG["issues"].append(f"{seg_tag}.{end_name} dz={dz:.3f}m")

    n_steps = max(4, int(round(length_xy / 4.5)))
    fwd_xy = Vector((delta.x / length_xy, delta.y / length_xy, 0.0))
    right_xy = Vector((fwd_xy.y, -fwd_xy.x, 0.0))
    yaw = math.atan2(fwd_xy.y, fwd_xy.x)

    # Compute smooth sculpted centerlines (with gentle playable rock humps / stepped descent!)
    centers = []
    half_ws = []
    seed_ph = rng.uniform(0.0, math.pi * 2.0)
    for i in range(n_steps + 1):
        t = i / n_steps
        s = t * length_xy
        c = a.lerp(b, t)
        if stepped_descent and length_xy >= 18.0:
            # Soft terraced sandstone staircase feel instead of a monotonous straight ramp!
            step_wave = math.sin(t * math.pi * 4.0) * 0.16 * smoothstep(0.0, 6.0, s) * smoothstep(0.0, 6.0, length_xy - s)
            c.z += step_wave
        c.z += _eval_hump_offset(c.x, c.y, s, length_xy, humps)

        # Organic width swell in safe interior, tapering cleanly to EXACT half_w at gap lips & flaring at plazas!
        lip_fade = smoothstep(0.0, 6.5, s) * smoothstep(0.0, 6.5, length_xy - s)
        bulge = (math.sin(s * 0.16 + seed_ph) * 0.95 + math.cos(s * 0.09 - seed_ph * 0.6) * 0.55) * lip_fade
        if _is_near_flat_obstacle(c.x, c.y, pad=0.0):
            bulge *= 0.35

        flare = 0.0
        # Strictly clamp ribbon end half-width INSIDE connected plaza's flat face -> ZERO protruding ears / V-notch seams!
        if start_plaza is not None:
            is_y_seg = abs(fwd_xy.y) >= abs(fwd_xy.x)
            pl_flat = (start_plaza[1] if is_y_seg else start_plaza[2]) * 0.80
            max_fl = max(0.0, (pl_flat - half_w) - 0.12)
            flare = max(flare, min(1.5, max_fl) * (1.0 - smoothstep(0.0, 8.5, s)))
        if end_plaza is not None:
            is_y_seg = abs(fwd_xy.y) >= abs(fwd_xy.x)
            pl_flat = (end_plaza[1] if is_y_seg else end_plaza[2]) * 0.80
            max_fl = max(0.0, (pl_flat - half_w) - 0.12)
            flare = max(flare, min(1.5, max_fl) * (1.0 - smoothstep(0.0, 8.5, length_xy - s)))
        hw = max(3.6, half_w + bulge + flare)
        if i == 0 and start_plaza is not None:
            is_y_seg = abs(fwd_xy.y) >= abs(fwd_xy.x)
            pl_flat = (start_plaza[1] if is_y_seg else start_plaza[2]) * 0.80
            hw = min(hw, pl_flat - 0.08)
        elif i == n_steps and end_plaza is not None:
            is_y_seg = abs(fwd_xy.y) >= abs(fwd_xy.x)
            pl_flat = (end_plaza[1] if is_y_seg else end_plaza[2]) * 0.80
            hw = min(hw, pl_flat - 0.08)
        centers.append(c)
        half_ws.append(hw)

    # Check max walkable slope across all consecutive segments
    for i in range(n_steps):
        ds = math.hypot(centers[i + 1].x - centers[i].x, centers[i + 1].y - centers[i].y)
        dz = abs(centers[i + 1].z - centers[i].z)
        ang = math.degrees(math.atan2(dz, max(1e-4, ds)))
        if ang > _SEAM_LOG["max_slope_deg"]:
            _SEAM_LOG["max_slope_deg"] = ang
            _SEAM_LOG["max_slope_at"] = f"{seg_tag}[{i}]"

    # Build 5-ring faceted rock profile (0 -> -5.5 -> -18 -> -40 -> -68m)
    r_top, r_l1, r_l2, r_l3, r_bot = [], [], [], [], []
    for i in range(n_steps + 1):
        c = centers[i]
        hw = half_ws[i]
        s = (i / n_steps) * length_xy
        near_gap = ((start_plaza is None and s < 6.0) or (end_plaza is None and (length_xy - s) < 6.0))
        # Subtle vertical rock rib crags on lower walls (0..-5.5m stays sheer at gap lips -> zero snag!)
        crag_l = 0.0 if near_gap else (0.45 * math.sin(i * 1.9 + seed_ph) + 0.30 * (1 if i % 2 == 0 else -1))
        crag_r = 0.0 if near_gap else (0.45 * math.cos(i * 1.7 - seed_ph) + 0.30 * (-1 if i % 2 == 0 else 1))
        top_mat, skirt_mat = _mat_pair_for_y(c.y)

        # Slightly cambered outer walkable edge? Keep center flat & level (±half_w strictly at c.z!)
        tl = bm.verts.new(c - right_xy * hw)
        tr = bm.verts.new(c + right_xy * hw)
        r_top.append((tl, tr, top_mat, skirt_mat))

        z1 = max(WORLD_FLOOR_Z + 22.0, c.z - 5.5)
        l1_l = bm.verts.new(Vector((c.x, c.y, z1)) - right_xy * (hw * 1.03 + max(0.0, crag_l * 0.45)))
        l1_r = bm.verts.new(Vector((c.x, c.y, z1)) + right_xy * (hw * 1.03 + max(0.0, crag_r * 0.45)))
        r_l1.append((l1_l, l1_r))

        z2 = max(WORLD_FLOOR_Z + 14.0, c.z - 18.0)
        l2_l = bm.verts.new(Vector((c.x, c.y, z2)) - right_xy * (hw * 1.13 + crag_l * 1.35 + 0.6))
        l2_r = bm.verts.new(Vector((c.x, c.y, z2)) + right_xy * (hw * 1.13 + crag_r * 1.35 + 0.6))
        r_l2.append((l2_l, l2_r))

        z3 = max(WORLD_FLOOR_Z + 6.0, c.z - 40.0)
        l3_l = bm.verts.new(Vector((c.x, c.y, z3)) - right_xy * (hw * 1.24 + crag_l * 1.85 + 1.0))
        l3_r = bm.verts.new(Vector((c.x, c.y, z3)) + right_xy * (hw * 1.24 + crag_r * 1.85 + 1.0))
        r_l3.append((l3_l, l3_r))

        bl = bm.verts.new(Vector((c.x, c.y, WORLD_FLOOR_Z)) - right_xy * (hw * 1.40 + 1.8))
        br = bm.verts.new(Vector((c.x, c.y, WORLD_FLOOR_Z)) + right_xy * (hw * 1.40 + 1.8))
        r_bot.append((bl, br))

    for i in range(n_steps):
        tl0, tr0, top_m, sk_m = r_top[i]
        tl1, tr1, _, _ = r_top[i + 1]
        a0, b0 = r_l1[i]; a1, b1 = r_l1[i + 1]
        c0, d0 = r_l2[i]; c1, d1 = r_l2[i + 1]
        e0, f0 = r_l3[i]; e1, f1 = r_l3[i + 1]
        g0, h0 = r_bot[i]; g1, h1 = r_bot[i + 1]

        # Walkable deck
        bm.faces.new((tl0, tr0, tr1, tl1)).material_index = top_m
        # Upper sheer sandstone strata (0..-5.5m)
        bm.faces.new((tl1, a1, a0, tl0)).material_index = sk_m
        bm.faces.new((tr0, b0, b1, tr1)).material_index = sk_m
        # Mid-upper warm sandstone band (-5.5..-18m)
        bm.faces.new((a1, c1, c0, a0)).material_index = 6
        bm.faces.new((b0, d0, d1, b1)).material_index = 6
        # Mid-lower terracotta rib band (-18..-40m)
        bm.faces.new((c1, e1, e0, c0)).material_index = 1
        bm.faces.new((d0, f0, f1, d1)).material_index = 1
        # Deep grounded shadow rock (-40..-68m)
        bm.faces.new((e1, g1, g0, e0)).material_index = 2
        bm.faces.new((f0, h0, h1, f1)).material_index = 2
        # Bottom cap
        bm.faces.new((g1, h1, h0, g0)).material_index = 2

    # Watertight end caps (all strata)
    for (top_t, l1_t, l2_t, l3_t, bot_t, flip) in (
        (r_top[0], r_l1[0], r_l2[0], r_l3[0], r_bot[0], False),
        (r_top[-1], r_l1[-1], r_l2[-1], r_l3[-1], r_bot[-1], True),
    ):
        tl, tr, _, sk = top_t
        l1l, l1r = l1_t; l2l, l2r = l2_t; l3l, l3r = l3_t; bl, br = bot_t
        if not flip:
            bm.faces.new((tl, l1l, l1r, tr)).material_index = sk
            bm.faces.new((l1l, l2l, l2r, l1r)).material_index = 6
            bm.faces.new((l2l, l3l, l3r, l2r)).material_index = 1
            bm.faces.new((l3l, bl, br, l3r)).material_index = 2
        else:
            bm.faces.new((tr, l1r, l1l, tl)).material_index = sk
            bm.faces.new((l1r, l2r, l2l, l1l)).material_index = 6
            bm.faces.new((l2r, l3r, l3l, l2l)).material_index = 1
            bm.faces.new((l3r, br, bl, l3l)).material_index = 2

    # Decorative rock sculpting (strictly grounded, zero obstruction on playable center!)
    for i in range(1, n_steps):
        c = centers[i]
        hw = half_ws[i]
        s = (i / n_steps) * length_xy
        near_gap_s = (start_plaza is None and s < 7.0)
        near_gap_e = (end_plaza is None and (length_xy - s) < 7.0)
        if near_gap_s or near_gap_e:
            continue

        # 1) Sculpted tapered outer sandstone side shelves (deeply embedded & rooted all the way to -68m — ZERO floating!)
        if i % 2 == 1 and not _is_near_flat_obstacle(c.x, c.y, pad=-0.8):
            for side in (-1.0, 1.0):
                if rng.random() > 0.62:
                    continue
                sw = rng.uniform(3.2, 5.2)
                sl = rng.uniform(7.5, 13.0)
                drop = rng.uniform(1.8, 3.8)
                top_z = c.z - drop
                mid_h = rng.uniform(12.0, 20.0)
                mid_z = max(WORLD_FLOOR_Z + 12.0, top_z - mid_h)
                # Embed 55% inside cliff wall so silhouette looks carved from one solid mesa!
                sx_off = side * (hw + sw * 0.05)
                s_mat = 4 if c.y > 1180.0 else (3 if c.y < -112.0 else rng.choice((6, 1)))
                add_box(bm, Vector((c.x, c.y, (top_z + mid_z) * 0.5)) + right_xy * sx_off,
                        (sl, sw, top_z - mid_z), mat_idx=s_mat, taper_top=0.72, rot_euler=(0, 0, yaw + rng.uniform(-0.10, 0.10)))
                # Continuous deep rock pedestal from shelf base down to WORLD_FLOOR_Z (-68m!)
                bh = max(8.0, mid_z - WORLD_FLOOR_Z + 2.0)
                add_box(bm, Vector((c.x, c.y, WORLD_FLOOR_Z + bh * 0.5)) + right_xy * (side * (hw + sw * 0.12)),
                        (sl * 1.12, sw * 1.28, bh), mat_idx=2, taper_top=0.70, rot_euler=(0, 0, yaw + rng.uniform(-0.08, 0.08)))

        # 2) Subtle non-blocking edge stone kerbs (rooted deep inside lip — skip cairn-stack & pad zones for crisp rhythm!)
        near_pad = bool(walkable_pads and any(abs(s - sf * length_xy) < 9.0 for sf in walkable_pads))
        if not near_pad and not _is_near_flat_obstacle(c.x, c.y, pad=0.8) and (i % 2 == 0) and not (i >= 2 and (i - 2) % 3 == 0) and rng.random() < 0.45:
            side = -1.0 if (i % 4 == 0) else 1.0
            kw = rng.uniform(0.75, 1.15)
            kl = rng.uniform(2.0, 3.4)
            kh = rng.uniform(0.50, 0.72)  # extra depth buried below deck surface
            kp = c + right_xy * (side * (hw - kw * 0.72)) + Vector((0.0, 0.0, -0.02))
            k_mat = 4 if c.y > 1180.0 else (3 if c.y < -112.0 else rng.choice((5, 6, 0)))
            pitch_ang = -math.atan2(centers[i + 1].z - centers[i - 1].z, max(1e-3, math.hypot(centers[i + 1].x - centers[i - 1].x, centers[i + 1].y - centers[i - 1].y)))
            add_box(bm, kp, (kl, kw, kh), mat_idx=k_mat, taper_top=0.62, rot_euler=(0.0, pitch_ang, yaw + rng.uniform(-0.08, 0.08)))

        # 3) Sloped bevel flagstone riser plates hugging humps & stepped descents (strictly clear of pads & cairn bands!)
        if i < n_steps and not near_pad:
            dz_loc = centers[i + 1].z - centers[i - 1].z
            ds_loc = math.hypot(centers[i + 1].x - centers[i - 1].x, centers[i + 1].y - centers[i - 1].y)
            slope_deg = abs(math.degrees(math.atan2(dz_loc, max(1e-3, ds_loc))))
            near_cairn = (i >= 2 and (i - 2) % 3 == 0)
            if not near_cairn and (slope_deg >= 2.5 or (stepped_descent and abs(dz_loc) >= 0.08)) and not _is_near_flat_obstacle(c.x, c.y, pad=1.2) and (i % 2 == 1):
                pitch_ang = -math.atan2(dz_loc, max(1e-3, ds_loc))
                lat_off = rng.uniform(-0.6, 0.6)
                fp = c + right_xy * lat_off + Vector((0.0, 0.0, -0.08))
                f_mat = 3 if c.y < -112.0 else (4 if c.y > 1180.0 else 5)
                add_box(bm, fp, (rng.uniform(2.6, 3.8), rng.uniform(3.4, 4.8), 0.28),
                        mat_idx=f_mat, taper_top=0.90, rot_euler=(0.0, pitch_ang, yaw + rng.uniform(-0.04, 0.04)))

    # 3b) Rhythmic outer cairn-step stacks + wide walkable 2-tier rock pads on safe interiors
    add_deck_step_stack(bm, centers, half_ws, fwd_xy, right_xy, yaw, start_plaza, end_plaza,
                        length_xy, n_steps, rng, seg_tag, walkable_pads=walkable_pads)

    # 4) Seamless lower flared buttress collar straddling every ribbon <-> plaza junction (down to -68m!)
    for end_pt, is_start, pl in ((p0, True, start_plaza), (p1, False, end_plaza)):
        if pl is None:
            continue
        dir_in = fwd_xy if is_start else -fwd_xy
        ap = Vector((end_pt[0], end_pt[1], end_pt[2])) - dir_in * 0.45
        ew = half_ws[0 if is_start else -1]
        # Collar sits -0.60m below walkable top (zero Z-fighting!) and widens continuously down to -68m
        top_z = ap.z - 0.60
        bh = top_z - WORLD_FLOOR_Z
        add_box(bm, Vector((ap.x, ap.y, WORLD_FLOOR_Z + bh * 0.5)), (5.6, ew * 2.02, bh),
                mat_idx=1, taper_top=0.86, rot_euler=(0, 0, yaw))


def add_cliff_plaza(bm, center_xyz, rx, ry, rng=None, is_hoodoo=False, mat_top=None, mat_skirt=1):
    """Sculpted 12-sided multi-tier sandstone mesa plaza rooted down to WORLD_FLOOR_Z (-68m),
    preserving exact flat axis-aligned ±X/±Y junction faces for 0.000m ribbon welds!
    If is_hoodoo=True, sculpts a dramatic caprock overhang & waisted desert spire."""
    cx, cy, cz = center_xyz
    if mat_top is None:
        mat_top, mat_skirt = _mat_pair_for_y(cy)
    rng = rng or random.Random(int(abs(cx * 31 + cy * 17)))

    # 12-sided organic chamfered mesa (flat straight door spans ±0.80 cover 100% of flared ribbons -> ZERO seam ears!)
    ch = min(rx, ry) * (0.19 if not is_hoodoo else 0.34)
    ox = rng.uniform(-0.18, 0.18) if not is_hoodoo else 0.0
    poly = [
        (-rx + ch, -ry), (rx - ch, -ry),
        (rx - ch * 0.30, -ry + ch * 0.36), (rx, -ry + ch),
        (rx, ry - ch), (rx - ch * 0.30, ry - ch * 0.36),
        (rx - ch, ry), (-rx + ch, ry),
        (-rx + ch * 0.30, ry - ch * 0.36), (-rx, ry - ch),
        (-rx, -ry + ch), (-rx + ch * 0.30 + ox * 0.0, -ry + ch * 0.36),
    ]
    n = len(poly)

    if is_hoodoo:
        # Dramatic Monument-Valley / Tearaway caprock hoodoo!
        tiers = [
            (cz,                              1.00, mat_skirt),
            (max(WORLD_FLOOR_Z + 28.0, cz - 2.4),  0.76, 6),
            (max(WORLD_FLOOR_Z + 22.0, cz - 6.8),  1.16, 1),
            (max(WORLD_FLOOR_Z + 14.0, cz - 19.0), 0.88, 6),
            (max(WORLD_FLOOR_Z + 6.0,  cz - 40.0), 1.18, 1),
            (WORLD_FLOOR_Z,                        1.52, 2),
        ]
    else:
        tiers = [
            (cz,                              1.00, mat_skirt),
            (max(WORLD_FLOOR_Z + 22.0, cz - 5.5),  1.01, 6),
            (max(WORLD_FLOOR_Z + 14.0, cz - 18.0), 1.10, 1),
            (max(WORLD_FLOOR_Z + 6.0,  cz - 40.0), 1.24, 2),
            (WORLD_FLOOR_Z,                        1.42, 2),
        ]

    rings = []
    for ti, (tz, sc, _) in enumerate(tiers):
        ring = []
        for vi, (px, py) in enumerate(poly):
            jit = 1.0
            if ti >= 1 and (vi % 3 != 0):
                jit = rng.uniform(0.94, 1.08)
            ring.append(bm.verts.new((cx + px * sc * jit, cy + py * sc * jit, tz)))
        rings.append(ring)

    bm.faces.new(rings[0]).material_index = mat_top
    bm.faces.new(list(reversed(rings[-1]))).material_index = 2
    for ti in range(len(tiers) - 1):
        m_idx = tiers[ti][2]
        r0, r1 = rings[ti], rings[ti + 1]
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((r0[i], r1[i], r1[j], r0[j])).material_index = m_idx

    # Grounded stepped corner rock buttresses tucked deeply into mesa diagonals (all reach -68m!)
    if not is_hoodoo and min(rx, ry) >= 9.5:
        for sx in (-1.0, 1.0):
            for sy in (-1.0, 1.0):
                if rng.random() > 0.72:
                    continue
                drop = rng.uniform(2.8, 5.2)
                lw = rng.uniform(5.2, 8.2)
                ld = rng.uniform(5.2, 8.2)
                lx = cx + sx * (rx * 0.78)
                ly = cy + sy * (ry * 0.78)
                top_z = cz - drop
                bh = max(12.0, top_z - WORLD_FLOOR_Z)
                l_mat = 4 if cy > 1180.0 else (3 if cy < -112.0 else rng.choice((6, 1)))
                add_box(bm, (lx, ly, WORLD_FLOOR_Z + bh * 0.5), (lw, ld, bh),
                        mat_idx=l_mat, taper_top=0.68, rot_euler=(0, 0, rng.uniform(-0.30, 0.30)))


def _stack_mat_triplet(y_pos):
    if y_pos < -112.0:
        return (0, 6, 3)  # Frost-Melt: sandstone base -> mid -> snow cap
    if y_pos > 1180.0:
        return (6, 4, 5)  # Highland border: sandstone mid -> moss stone -> warm cap
    return (6, 0, 5)      # Arid Canyon strata: warm mid -> light sandstone -> bright sand flap


def _sample_ribbon_at_s(centers, half_ws, length_xy, s):
    n_steps = len(centers) - 1
    u = clamp01(s / max(1e-6, length_xy)) * n_steps
    i0 = min(n_steps - 1, int(u))
    t = u - i0
    c = centers[i0].lerp(centers[i0 + 1], t)
    hw = half_ws[i0] + (half_ws[i0 + 1] - half_ws[i0]) * t
    return c, hw


def _add_extruded_pad_tier(bm, centers, half_ws, fwd_xy, right_xy, length_xy, s_center, flat_len, ramp_len, half_w_pad, base_off, h_top, mat_top, mat_side, seg_tag=""):
    """Extrude a clean chamfered rock pad with gentle ramp slopes (<=10 deg) hugging the ribbon centerline."""
    s_list = [
        s_center - flat_len * 0.5 - ramp_len,
        s_center - flat_len * 0.5,
        s_center + flat_len * 0.5,
        s_center + flat_len * 0.5 + ramp_len,
    ]
    z_offsets = [-0.22, h_top, h_top, -0.22]
    taper_ws = [0.96, 1.00, 1.00, 0.96]
    # Check ramp slope against max walkable slope tracker
    ang = math.degrees(math.atan2(h_top, max(0.5, ramp_len)))
    if ang > _SEAM_LOG["max_slope_deg"]:
        _SEAM_LOG["max_slope_deg"] = ang
        _SEAM_LOG["max_slope_at"] = f"{seg_tag}_pad"

    rings = []
    for k, (sk, zoff, tw) in enumerate(zip(s_list, z_offsets, taper_ws)):
        c, _ = _sample_ribbon_at_s(centers, half_ws, length_xy, sk)
        w = half_w_pad * tw
        # Top edge narrower slightly for Tearaway bevel look
        wt = w * (0.93 if k in (1, 2) else 0.97)
        bl = bm.verts.new(Vector((c.x, c.y, c.z + base_off)) - right_xy * (w * 1.04))
        br = bm.verts.new(Vector((c.x, c.y, c.z + base_off)) + right_xy * (w * 1.04))
        tl = bm.verts.new(Vector((c.x, c.y, c.z + zoff)) - right_xy * wt)
        tr = bm.verts.new(Vector((c.x, c.y, c.z + zoff)) + right_xy * wt)
        rings.append((tl, tr, br, bl))

    for k in range(len(rings) - 1):
        tl0, tr0, br0, bl0 = rings[k]
        tl1, tr1, br1, bl1 = rings[k + 1]
        bm.faces.new((tl0, tr0, tr1, tl1)).material_index = mat_top
        bm.faces.new((tr0, br0, br1, tr1)).material_index = mat_side
        bm.faces.new((tl1, bl1, bl0, tl0)).material_index = mat_side
        bm.faces.new((bl0, br0, br1, bl1)).material_index = mat_side

    # Close ends watertight
    tl, tr, br, bl = rings[0]
    bm.faces.new((tl, bl, br, tr)).material_index = mat_side
    tl, tr, br, bl = rings[-1]
    bm.faces.new((tr, br, bl, tl)).material_index = mat_side


def add_corner_rock_stack(bm, center_xyz, rx, ry, rng, is_hoodoo=False):
    """Neat 2-3 tier sandstone rock stacks strictly on the 4 outer diagonal chamfer corners of plazas.
    Keeps center (r >= 6.8m) and all +/-X / +/-Y door openings 100% open & flat."""
    if is_hoodoo or min(rx, ry) < 9.5 or max(rx, ry) >= 15.0:
        return
    cx, cy, cz = center_xyz
    m0, m1, m2 = _stack_mat_triplet(cy)
    # Place neatly on all 4 diagonal corners (symmetric architectural cairns!)
    use_3tier = (min(rx, ry) >= 10.5)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            # Stay well outside +/-X/+/-Y door spans AND inside 12-sided chamfer corner (ZERO overhang!) AND r >= 6.8m
            ox = cx + sx * (rx * 0.76)
            oy = cy + sy * (ry * 0.76)
            if math.hypot(ox - cx, oy - cy) < 6.8:
                continue
            # Clean corner-aligned yaw so stacked slabs terrace neatly on all sides
            yaw = math.atan2(sy, sx) + rng.uniform(-0.03, 0.03)
            # Tier 1: embedded -0.35m -> top +0.36m (h=0.71m)
            add_box(bm, (ox, oy, cz + 0.005), (3.20, 2.60, 0.71), mat_idx=m0, taper_top=0.86, rot_euler=(0, 0, yaw))
            # Tier 2: embedded +0.16m -> top +0.74m (h=0.58m), subtly stepped outward (strictly inside Tier 1!)
            s2x = ox + sx * 0.14
            s2y = oy + sy * 0.14
            add_box(bm, (s2x, s2y, cz + 0.45), (2.22, 1.80, 0.58), mat_idx=m1, taper_top=0.84, rot_euler=(0, 0, yaw + 0.03 * sx * sy))
            if use_3tier:
                # Tier 3: embedded +0.56m -> top +1.12m (h=0.56m)
                s3x = s2x + sx * 0.10
                s3y = s2y + sy * 0.10
                add_box(bm, (s3x, s3y, cz + 0.84), (1.36, 1.14, 0.56), mat_idx=m2, taper_top=0.82, rot_euler=(0, 0, yaw - 0.03 * sx * sy))
            _SEAM_LOG["stacks"] += 1


def add_arena_gallery_rim(bm, center_xyz, rx, ry, rng):
    """Symmetric 2-tier outer sandstone gallery steps along East/West flanks of big arenas
    (Arrival, Fase 1/2/3, Victory Summit). Keeps NetBuild playfields, bridges, & portals completely unobstructed."""
    cx, cy, cz = center_xyz
    m0, m1, m2 = _stack_mat_triplet(cy)

    # Determine bay count & Y offsets cleanly matching each arena's proportions
    if rx >= 26.0 and ry >= 60.0:
        # Grand Citadel (Fase 3: 28x70 -> 7 symmetric East/West gallery bays, leaves +/-23m wide!)
        bay_ys = [cy - 51.0 + k * 17.0 for k in range(7)]
        bay_l1, bay_w1 = 9.2, 3.6
        bay_l2, bay_w2 = 6.0, 2.3
        edge_inset = 0.56
    elif ry >= 20.0:
        # Fase 1 South (17x22), Fase 2 South (19x21), Victory Summit (16x26) -> 3 symmetric bays
        span = ry * 0.56
        bay_ys = [cy - span, cy, cy + span]
        bay_l1, bay_w1 = 7.0, 3.2
        bay_l2, bay_w2 = 4.6, 2.05
        edge_inset = 0.56
    elif ry >= 13.0:
        # Arrival Plaza (14x14), Fase 2 North (16x14) -> 2 symmetric bays
        span = ry * 0.34
        bay_ys = [cy - span, cy + span]
        bay_l1, bay_w1 = 5.4, 2.95
        bay_l2, bay_w2 = 3.5, 1.90
        edge_inset = 0.56
    else:
        # Fase 1 Upper Landing (12x8) -> single compact East/West shoulder terrace pair
        bay_ys = [cy]
        bay_l1, bay_w1 = 4.0, 2.5
        bay_l2, bay_w2 = 2.5, 1.65
        edge_inset = 0.56

    for by in bay_ys:
        for sx in (-1.0, 1.0):
            # Lower gallery tier strictly flush inside cliff rim: embedded -0.35m -> top +0.42m (h=0.77m)
            x1 = cx + sx * (rx - bay_w1 * edge_inset)
            add_box(bm, (x1, by, cz + 0.035), (bay_w1, bay_l1, 0.77), mat_idx=m0, taper_top=0.86)
            # Upper gallery tier shifted outward toward cliff rim (still strictly inside lower slab!): +0.22m -> +0.88m
            x2 = cx + sx * (rx - bay_w2 * 0.60)
            add_box(bm, (x2, by, cz + 0.55), (bay_w2, bay_l2, 0.66), mat_idx=m2 if abs(by - cy) < 1.0 else m1, taper_top=0.82)
            _SEAM_LOG["stacks"] += 1


def add_deck_step_stack(bm, centers, half_ws, fwd_xy, right_xy, yaw, start_plaza, end_plaza,
                        length_xy, n_steps, rng, seg_tag, walkable_pads=None):
    """Add neat rhythmic outer edge cairn-steps + wide walkable 2-tier rock pads (slope <= 10 deg) on safe connector decks."""
    # 1) Rhythmic outer edge flat cairn-step pairs (every 3 steps on safe interiors)
    for i in range(2, n_steps - 1, 3):
        c = centers[i]
        hw = half_ws[i]
        s = (i / n_steps) * length_xy
        if s < 10.5 or (length_xy - s) < 10.5:
            continue
        if _is_near_flat_obstacle(c.x, c.y, pad=2.0):
            continue
        # Don't collide with walkable pads on the same segment
        if walkable_pads and any(abs(s - sf * length_xy) < 9.0 for sf in walkable_pads):
            continue
        dz_loc = centers[i + 1].z - centers[i - 1].z
        ds_loc = math.hypot(centers[i + 1].x - centers[i - 1].x, centers[i + 1].y - centers[i - 1].y)
        pitch_ang = -math.atan2(dz_loc, max(1e-3, ds_loc))
        m0, m1, m2 = _stack_mat_triplet(c.y)
        for side in (-1.0, 1.0):
            # Embedded -0.46m -> top +0.34m (h=0.80m), tucked strictly inside cliff lip (ZERO wall poke!)
            p1 = c + right_xy * (side * (hw - 1.12)) + Vector((0.0, 0.0, -0.06))
            add_box(bm, p1, (2.60, 1.56, 0.80), mat_idx=m0, taper_top=0.86, rot_euler=(0.0, pitch_ang, yaw))
            # Second tier shifted outward toward cliff rim (still strictly inside Tier 1!): +0.16m -> +0.68m (h=0.52m)
            p2 = c + right_xy * (side * (hw - 0.88)) + Vector((0.0, 0.0, 0.42))
            add_box(bm, p2, (1.52, 1.00, 0.52), mat_idx=m2, taper_top=0.82, rot_euler=(0.0, pitch_ang, yaw))
            _SEAM_LOG["stacks"] += 1

    # 2) Wide walkable 2-tier rock pads along safe long connector decks (smooth chamfered ramps <= 10 deg)
    if not walkable_pads or length_xy < 24.0:
        return
    for s_frac in walkable_pads:
        sc = s_frac * length_xy
        if sc < 11.5 or (length_xy - sc) < 11.5:
            continue
        # Verify clear of ALL Shockwaves & Wind floors across full pad footprint (±7.5m)
        blocked = False
        for probe_s in (sc - 7.5, sc, sc + 7.5):
            pc, _ = _sample_ribbon_at_s(centers, half_ws, length_xy, probe_s)
            if _is_near_flat_obstacle(pc.x, pc.y, pad=2.4):
                blocked = True
                break
        if blocked:
            continue
        cc, chw = _sample_ribbon_at_s(centers, half_ws, length_xy, sc)
        m0, m1, m2 = _stack_mat_triplet(cc.y)
        pad_hw = max(3.0, min(3.75, chw * 0.62))
        # Tier 1 wide stepped sandstone slab (+0.30m, 3.0m ramps -> 5.7 deg!)
        _add_extruded_pad_tier(
            bm, centers, half_ws, fwd_xy, right_xy, length_xy,
            s_center=sc, flat_len=7.6, ramp_len=3.0, half_w_pad=pad_hw,
            base_off=-0.35, h_top=0.30, mat_top=m1, mat_side=m0, seg_tag=seg_tag,
        )
        # Tier 2 upper central step (+0.58m above deck = +0.28m above Tier 1, 2.2m ramps -> 7.2 deg!)
        _add_extruded_pad_tier(
            bm, centers, half_ws, fwd_xy, right_xy, length_xy,
            s_center=sc, flat_len=3.4, ramp_len=2.2, half_w_pad=pad_hw * 0.78,
            base_off=0.05, h_top=0.58, mat_top=m2, mat_side=m1, seg_tag=seg_tag,
        )
        _SEAM_LOG["stacks"] += 1


# Orthogonal 90-degree S-Curve layout inspired by Chapter 1 (ZERO diagonal skew, ZERO floating islets!)
# Every segment runs strictly along +Y, +X, or -X with wide sculpted mesa plazas.
LIP_ABUTMENTS = {}


def build_chunk_mesh(name, segments, plazas, mats, col, parent, rng, all_plazas=None, hump_map=None, stepped_set=None, pad_map=None, gallery_indices=None, plaza_names=None):
    chunk_root = create_empty(name, col)
    chunk_root.parent = parent
    mat_list = [
        mats["sandstone_light"],   # 0: arid top
        mats["terracotta"],        # 1: upper cliff strata
        mats["terracotta_dark"],   # 2: deep shadow rock
        mats["snow_melt"],         # 3: frost-melt border
        mats["moss_stone"],        # 4: mossy highland transition
        mats["sand_flap"],         # 5: Tearaway folded sand flap / flagstone
        mats["sandstone_mid"],     # 6: mid canyon strata band
    ]
    hump_map = hump_map or {}
    stepped_set = stepped_set or set()
    pad_map = pad_map or {}
    gallery_indices = gallery_indices or set()
    for idx, (p0, p1, hw) in enumerate(segments):
        seg_bm = bmesh.new()
        tag = f"{name}_Seg{idx}"
        add_cliff_ribbon(
            seg_bm, p0, p1, hw, rng, mat_list,
            all_plazas=all_plazas,
            humps=hump_map.get(idx),
            stepped_descent=(idx in stepped_set),
            seg_tag=tag,
            walkable_pads=pad_map.get(idx),
        )
        cx = 0.5 * (p0[0] + p1[0])
        cy = 0.5 * (p0[1] + p1[1])
        cz = 0.5 * (p0[2] + p1[2])
        finalize_centered(seg_bm, tag, mat_list, col, (cx, cy, cz), parent=chunk_root)

    for pidx, (c_xyz, rx, ry) in enumerate(plazas):
        pl_bm = bmesh.new()
        is_hoodoo = (max(rx, ry) <= 6.2)
        add_cliff_plaza(pl_bm, c_xyz, rx, ry, rng=rng, is_hoodoo=is_hoodoo)
        if pidx in gallery_indices:
            add_arena_gallery_rim(pl_bm, c_xyz, rx, ry, rng)
        else:
            add_corner_rock_stack(pl_bm, c_xyz, rx, ry, rng, is_hoodoo=is_hoodoo)
        p_name = plaza_names[pidx] if (plaza_names and pidx < len(plaza_names)) else f"{name}_Plaza{pidx}"
        finalize_centered(pl_bm, p_name, mat_list, col, c_xyz, parent=chunk_root)
    return chunk_root


# ==============================================================================
# CHAPTER 3 EXTENDED ORTHOGONAL 90-DEG S-CURVE LAYOUT (~1,946m WALK, +~22%)
# X anchors: Start -24 -> Fase1 +54 -> Fase2 -58 -> Fase3 +66 -> Summit 0
# Envelope: 172m x 1,520m (X=-76..+96, Y=-136..+1384)
# Zero floating satellite islands — all mesas, stacks, & skirts anchor solidly!
# ==============================================================================

Z0_SEGMENTS = [
    # Start (-24,-120) -> N Mirage (-80..-72) -> C0 (-24,-26) -> E Shockwave (0,-26) + QS (12..24) -> C1 (+54,-26) -> 62m stepped descent -> Fase 1 (+54,48)
    ((-24, -106, 4.0), (-24, -80, 4.4), 7.4),
    ((-24, -72, 5.2),  (-24, -36, 6.0), 6.8),
    ((-14, -26, 6.0),  (12, -26, 6.8),  7.4),  # Shockwave warmup at (0, -26)
    ((24, -26, 7.6),   (42, -26, 8.2),  6.8),
    ((54, -14, 8.2),   (54, 48, 6.0),   6.6),  # 62m scenic stepped terrace descent
]
Z0_PLAZAS = [
    ((-24, -120, 4.0), 14.0, 14.0),  # Arrival Plaza (gallery rim!)
    ((-24, -26, 6.0),  10.0, 10.0),  # 90-deg Corner Island C0 (turn East!)
    ((54, -26, 8.2),   12.0, 12.0),  # 90-deg Corner Island C1 (turn North / Overlook!)
]
Z0_HUMPS = {
    0: [(0.46, 6.8, 0.85)],                      # gentle rise before MirageIntro
    1: [(0.50, 7.8, 1.05)],                      # rocky crest approaching C0 corner
    4: [(0.30, 9.0, 0.92), (0.70, 8.5, 0.72)],   # 62m scenic stepped descent to Fase 1
}
Z0_STEPPED = {4}
Z0_PADS = {}
Z0_GALLERY = {0}

FASE1_PLAZAS = [
    ((54, 70, 6.0), 17.0, 22.0),     # NetBuild Fase 1 Arena (Y=48..92, +16/+30 shift)
    ((54, 110, 10.2), 12.0, 8.0),    # Upper cliff landing lip after stairs (Y=102..118)
]
FASE1_GALLERY = {0, 1}

ADV1_SEGMENTS = [
    # Exit (+54,118) -> A0 (+54,158) -> W QS (20..2) + Shockwave (-22) -> Hub (-58,158) -> N 76m BoneRib + Mirage (246..272) + 70m Saddle -> Hub B (-58,352) -> QS Long (386..410) + 60m Exit -> Fase 2
    ((54, 118, 10.2),  (54, 148, 11.4),  6.4),
    ((44, 158, 11.4),  (20, 158, 12.0),  6.6),
    ((2, 158, 12.8),   (-46, 158, 14.2), 6.8),  # Adv1_Shockwave_1 at (-22, 158)
    ((-58, 170, 14.2), (-58, 246, 16.6), 6.6),  # 76m BoneRib fossil ridge
    ((-58, 272, 17.4), (-58, 342, 19.0), 6.6),  # 70m mid canyon saddle
    ((-58, 362, 19.0), (-58, 386, 19.8), 6.6),
    ((-58, 410, 20.8), (-58, 470, 22.0), 6.8),  # Adv1_Shockwave_Exit at (-58, 444)
]
ADV1_PLAZAS = [
    ((54, 158, 11.4),  10.0, 10.0),  # 90-deg Corner Island A0 (turn West!)
    ((-58, 158, 14.2), 12.0, 12.0),  # Hub CP_Adv1_A (turn North + Camp!)
    ((-58, 352, 19.0), 11.0, 10.0),  # CP_Adv1_B rest hub
]
ADV1_HUMPS = {
    3: [(0.30, 9.5, 0.95), (0.72, 9.0, 0.78)],  # 76m BoneRib undulating canyon ridge
    4: [(0.48, 9.5, 0.88)],                      # 70m scenic saddle
    6: [(0.26, 6.8, 0.90)],                      # climb rise before flat Adv1_Shockwave_Exit
}
ADV1_PADS = {}

FASE2_PLAZAS = [
    ((-58, 491, 22.0), 19.0, 21.0),  # South arena (Y=470..512, -12/+114 shift)
    # Y=512..542 (30m OPEN OASIS CHASM bridged at X=-58!)
    ((-58, 556, 22.0), 16.0, 14.0),  # North exit terrace (Y=542..570)
]
FASE2_GALLERY = {0, 1}

ADV2_SEGMENTS = [
    # Exit (-58,570) -> Court (-58,620) -> E 100m Wind 1 & 2 (-20,+22) -> Hub (+66,620) -> N 88m Shockwave (672) + Mirage (720..736) + 132m Wind 3 & 4 (782,828) -> Hub B (+66,878) -> Fase 3
    ((-58, 570, 22.0), (-58, 608, 24.4), 6.8),
    ((-46, 620, 24.4), (54, 620, 30.8),  6.6),  # 100m +X Wind Corridor (Wind_1/2!)
    ((66, 632, 30.8),  (66, 720, 34.4),  6.6),  # Adv2_Shockwave_Curve at (66, 672)
    ((66, 736, 35.4),  (66, 868, 40.6),  6.6),  # Adv2_Wind_3/4 at (66, 782 / 828)
    ((66, 888, 40.6),  (66, 916, 42.0),  6.8),
]
ADV2_PLAZAS = [
    ((-58, 620, 24.4), 12.0, 12.0),  # Shockwave Court + turn East!
    ((66, 620, 30.8),  12.0, 12.0),  # Corner Hub CP_Adv2_A + turn North + Camp!
    ((66, 878, 40.6),  11.0, 10.0),  # CP_Adv2_B rest hub
]
ADV2_HUMPS = {
    0: [(0.50, 6.5, 0.85)],  # climb hump into Shockwave Court
    1: [(0.50, 7.2, 0.65)],  # subtle crest between Wind 1 & 2 (auto flat-masked under both!)
    2: [(0.22, 6.5, 0.78), (0.76, 6.5, 0.72)],  # shoulders flanking Shockwave_Curve
}
ADV2_PADS = {}

FASE3_PLAZAS = [
    ((66, 957.0, 42.0), 28.0, 41.0),   # South Workspace Plaza (Y=916..998.0) -> 8.4m Jurang 1 (998.0..1006.4)
    ((66, 1015.0, 42.0), 14.5, 8.6),   # Isolated Castle Island between 2 Chasms (Y=1006.4..1023.6) -> 8.4m Jurang 2 (1023.6..1032.0)
]
FASE3_GALLERY = {0}

ADV3_SEGMENTS = [
    # Castle exit drawbridge lands at Y=1032.0 -> 1146 -> Corner G1 -> ...
    ((66, 1032.0, 42.0),  (66, 1146, 42.5),  6.8),
    ((-2, 1156, 45.2),  (-46, 1156, 46.0), 6.4),
    ((-56, 1182, 47.8), (-56, 1204, 48.0), 6.6),
    ((-29, 1288, 51.2), (-9, 1288, 51.8),  6.6),
]
ADV3_PLAZAS = [
    ((66, 1156, 42.5),  10.0, 10.0),  # Corner G1 launch (+Y -> -X)
    ((44, 1156, 43.4),   5.4, 5.4),   # W1 Geyser Pillar 1 (Hoodoo!)
    ((22, 1156, 44.3),   5.4, 5.4),   # W1 Geyser Pillar 2 (Hoodoo!)
    ((-56, 1156, 46.0), 10.0, 10.0),  # Corner QS launch (-X -> +Y)
    ((-56, 1214, 48.0), 11.0, 10.0),  # CP_Adv3_A + W2 Geyser 0 launch
    ((-42, 1244, 48.8),  5.5, 5.5),   # W2 Zig-Zag Geyser 1 (Hoodoo!)
    ((-66, 1264, 49.6),  5.5, 5.5),   # W2 Zig-Zag Geyser 2 (Hoodoo!)
    ((-56, 1288, 50.4), 11.0, 11.0),  # Hub CP_Adv3_B + Camp + Mirage Summit +X!
    ((4, 1312, 52.8),    5.8, 5.8),   # W3 High Geyser Pillar (Hoodoo!)
    ((0, 1356, 54.0),   16.0, 26.0),  # Victory Summit (Y=1330..1382, gap 12.2m from W3, 0/+272 shift!)
]
ADV3_HUMPS = {
    0: [(0.14, 5.8, 0.72), (0.82, 6.2, 0.75)],  # rises flanking Twin Shockwave 1084/1112
    1: [(0.50, 7.2, 0.78)],                      # 44m narrow rocky ridge west
}
ADV3_PADS = {}
ADV3_GALLERY = {9}


def build_oasis_water_pockets(col, mats, parent):
    bm = bmesh.new()
    # Water surfaces sit nestled INSIDE terraced rock basins built in Ch3_CanyonGorge_Floor!
    # Fase 2 deep oasis river gorge far below bridge (X=-58, Y=527, Z=10m vs bridge Y=22m!)
    add_box(bm, (-58, 527, 10.0), (50.0, 32.0, 0.45), mat_idx=0)
    # Canyon oasis pools below Mirage chasms
    add_box(bm, (-58, 259, -4.0), (44.0, 40.0, 0.45), mat_idx=0)
    add_box(bm, ( 66, 728, 12.0), (38.0, 30.0, 0.45), mat_idx=0)
    return finalize(bm, "Ch3_OasisWater_Pockets", [mats["oasis_cyan"]], col, parent=parent)


def _add_oasis_rock_basin(bm, cx, cy, water_z, w, d, rim_mat=1, dark_mat=2, top_mat=0):
    """Build a solid terraced sandstone gorge shelf / basin cradling an oasis pool down to WORLD_FLOOR_Z."""
    bed_z = water_z - 1.1
    # Solid rock foundation under water all the way down to -68m
    base_h = bed_z - WORLD_FLOOR_Z
    add_box(bm, (cx, cy, WORLD_FLOOR_Z + base_h * 0.5), (w + 6.0, d + 6.0, base_h), mat_idx=dark_mat, taper_top=0.90)
    # Slightly raised stepped sandstone retaining rim on East/West edges (snug flush around pool)
    rim_h = 2.6
    rim_z = water_z - 0.85
    for sx in (-1.0, 1.0):
        add_box(bm, (cx + sx * (w * 0.5 + 1.35), cy, rim_z), (3.8, d + 4.4, rim_h), mat_idx=rim_mat, taper_top=0.92)
    # Subtle stepped sandstone dam buttresses descending on the outer flanks
    for sx in (-1.0, 1.0):
        for sy in (-0.38, 0.38):
            bh = (water_z - WORLD_FLOOR_Z) * 0.85
            add_box(bm, (cx + sx * (w * 0.5 + 3.2), cy + sy * d, WORLD_FLOOR_Z + bh * 0.5),
                    (7.5, 9.0, bh), mat_idx=rim_mat, taper_top=0.78)
    # Dark wet rock floor bed right beneath water surface
    add_box(bm, (cx, cy, bed_z + 0.15), (w + 0.8, d + 0.8, 0.4), mat_idx=dark_mat)


def _route_center_x(y_pos):
    """Keep distant canyon mesas generously clear of the entire X=[-76..+96] extended S-Curve envelope."""
    pts = [
        (-140, -24), (-26, 15), (70, 54), (158, -2), (352, -58), (570, -58),
        (620, 4), (878, 66), (1056, 66), (1156, 5), (1288, -28), (1384, 0),
    ]
    if y_pos <= pts[0][0]:
        return float(pts[0][1])
    for i in range(len(pts) - 1):
        y0, x0 = pts[i]
        y1, x1 = pts[i + 1]
        if y0 <= y_pos <= y1:
            t = (y_pos - y0) / max(1e-6, y1 - y0)
            return x0 + (x1 - x0) * t
    return float(pts[-1][1])


def build_canyon_gorge_floor(col, mats, parent, rng):
    """Continuous deep desert canyon floor + enclosing terraced outer canyon rim walls + oasis stone basins."""
    bm = bmesh.new()
    mat_list = [
        mats["sandstone_mid"],    # 0: mid canyon wall strata
        mats["terracotta"],       # 1: lower canyon wall / basin rim
        mats["terracotta_dark"],  # 2: deep gorge floor & shadow rock
        mats["mesa_far"],         # 3: high outer canyon rim
        mats["sandstone_light"],  # 4: dry warm rim lip / sand drift
        mats["moss_stone"],       # 5: far north mossy transition
    ]

    # Denser faceted desert canyon floor (16x18m triangulated grid with crisp dune crests!)
    xs = [float(x) for x in range(-380, 381, 16)]
    ys = [float(y) for y in range(-320, 1621, 18)]
    nx, ny = len(xs), len(ys)

    def sample_z(x, y):
        cx = _route_center_x(y)
        dx = abs(x - cx)
        dy_end = 0.0
        if y < -170.0:
            dy_end = -170.0 - y
        elif y > 1420.0:
            dy_end = y - 1420.0

        lat_t = smoothstep(92.0, 310.0, dx)
        end_t = smoothstep(10.0, 165.0, dy_end)
        wall_t = max(lat_t, end_t)

        # Crisp sculpted desert dune waves & rocky canyon floor relief (visible under translucent haze!)
        dune_ridge = 5.4 * abs(math.sin(x * 0.042 + y * 0.026 + 0.7 * math.sin(y * 0.015)))
        dune_cross = 3.2 * math.cos(y * 0.036 - x * 0.028)
        crag_noise = (4.8 * math.sin(x * 0.088 + y * 0.052) * math.cos(y * 0.071 - x * 0.063))
        dry_river = -4.2 * math.exp(-((x - (cx + 12.0 * math.sin(y * 0.014))) / 30.0) ** 2)
        floor_z = -64.0 + dune_ridge + dune_cross + dry_river + crag_noise * (0.45 + 1.45 * wall_t)

        wall_h = (wall_t ** 1.25) * 198.0
        strata = math.floor(wall_h / 24.0) * 4.8 if wall_t > 0.10 else 0.0
        ridge_jit = (12.0 * math.sin(y * 0.023 + x * 0.015) + 8.5 * math.cos(x * 0.037 - y * 0.019)) * wall_t
        return floor_z + wall_h + strata + ridge_jit

    verts = []
    for j, y in enumerate(ys):
        row = []
        for i, x in enumerate(xs):
            # Subtle deterministic XY jitter on interior verts produces authentic low-poly angular dunes
            jx = 0.0 if (i == 0 or i == nx - 1) else 5.2 * math.sin(i * 1.9 + j * 2.7)
            jy = 0.0 if (j == 0 or j == ny - 1) else 5.8 * math.cos(j * 2.1 - i * 1.6)
            wx, wy = x + jx, y + jy
            vz = sample_z(wx, wy)
            row.append(bm.verts.new((wx, wy, vz)))
        verts.append(row)

    for j in range(ny - 1):
        for i in range(nx - 1):
            v00 = verts[j][i]
            v10 = verts[j][i + 1]
            v11 = verts[j + 1][i + 1]
            v01 = verts[j + 1][i]
            avg_z = (v00.co.z + v10.co.z + v11.co.z + v01.co.z) * 0.25
            avg_y = (v00.co.y + v11.co.y) * 0.5
            # Alternate diagonal triangulation to accentuate crisp low-poly dune/rock facets!
            if (i + j) % 2 == 0:
                tris = ((v00, v10, v11), (v00, v11, v01))
            else:
                tris = ((v00, v10, v01), (v10, v11, v01))
            for tri in tris:
                f = bm.faces.new(tri)
                tz = (tri[0].co.z + tri[1].co.z + tri[2].co.z) / 3.0
                if tz < -58.5:
                    f.material_index = 2  # dark deep riverbed troughs
                elif tz < -51.5:
                    f.material_index = 4  # warm sunlit sand dune crests in chasm!
                elif tz < -10.0:
                    f.material_index = 1  # terracotta lower gorge walls
                elif tz < 52.0:
                    f.material_index = 0  # warm sandstone mid canyon walls
                elif avg_y > 1300.0 and avg_z > 88.0:
                    f.material_index = 5  # mossy highland border far north
                else:
                    f.material_index = 3  # dusty outer canyon rim

    # Guarantee EVERY gorge floor/wall face normal points UP/INWARD (+Z), never inverted by recalc!
    for f in bm.faces:
        f.normal_update()
        if f.normal.z < 0.0:
            f.normal_flip()

    # Pure dry canyon abyss (oasis rock basins removed per user request: air -> pure jurang down to -68m!)
    # _add_oasis_rock_basin(bm, -58.0, 527.0, 10.0, 50.0, 32.0, rim_mat=1, dark_mat=2, top_mat=4)
    # _add_oasis_rock_basin(bm, -58.0, 259.0, -4.0, 44.0, 40.0, rim_mat=1, dark_mat=2, top_mat=4)
    # _add_oasis_rock_basin(bm,  66.0, 728.0, 12.0, 38.0, 30.0, rim_mat=1, dark_mat=2, top_mat=4)

    # Scattered giant boulders / rock ribs along deep gorge floor (-66..-56m) for depth scale cues
    for y_pos in range(-180, 1460, 62):
        cx = _route_center_x(y_pos)
        for side in (-1.0, 1.0):
            bx = cx + side * rng.uniform(36.0, 92.0)
            by = y_pos + rng.uniform(-22.0, 22.0)
            bz = -64.0
            bw = rng.uniform(10.0, 24.0)
            bd = rng.uniform(10.0, 26.0)
            bh = rng.uniform(10.0, 26.0)
            add_box(bm, (bx, by, bz + bh * 0.45), (bw, bd, bh),
                    mat_idx=rng.choice((1, 2)), taper_top=0.66, rot_euler=(0, 0, rng.uniform(-0.8, 0.8)))

    return finalize(bm, "Ch3_CanyonGorge_Floor", mat_list, col, parent=parent, recalc=False)


def _add_faceted_crag_mesa(bm, center, size, mat_idx, taper_top, yaw, seed_rng, cuts=2, disp_xy=0.14, disp_z=0.05):
    """Build a sculpted low-poly angular rock mesa/crag inside an isolated BMesh so zero vertices remain at origin."""
    sx, sy, sz = size
    tmp = bmesh.new()
    bmesh.ops.create_cube(tmp, size=1.0)
    bmesh.ops.subdivide_edges(tmp, edges=list(tmp.edges), cuts=cuts, use_grid_fill=True)
    rot_m = Euler((0.0, 0.0, yaw), "XYZ").to_matrix().to_4x4()
    cx, cy, cz = center
    center_v = Vector((cx, cy, cz))
    for v in tmp.verts:
        nx, ny, nz = v.co.x, v.co.y, v.co.z
        t_factor = 1.0 - (1.0 - taper_top) * max(0.0, nz + 0.5)
        px = nx * sx * t_factor
        py = ny * sy * t_factor
        pz = nz * sz
        is_bottom = nz < -0.45
        is_top = nz > 0.45
        if not is_bottom:
            w = 0.35 if is_top else 1.0
            rx = seed_rng.uniform(-disp_xy, disp_xy) * sx * w
            ry = seed_rng.uniform(-disp_xy, disp_xy) * sy * w
            rz = seed_rng.uniform(-disp_z, disp_z) * sz * (0.45 if is_top else 0.75)
            strata_step = math.sin(nz * 9.0 + seed_rng.uniform(-0.3, 0.3)) * 0.055 * (1.0 - abs(nz) * 1.4)
            px += rx + nx * sx * strata_step
            py += ry + ny * sy * strata_step
            pz += rz
        v.co = center_v + (rot_m @ Vector((px, py, pz)))
    bmesh.ops.triangulate(tmp, faces=list(tmp.faces), quad_method="SHORT_EDGE")
    vmap = {v: bm.verts.new(v.co) for v in tmp.verts}
    for f in tmp.faces:
        if len(f.verts) < 3:
            continue
        try:
            nf = bm.faces.new([vmap[v] for v in f.verts])
            nf.material_index = mat_idx
        except ValueError:
            pass
    tmp.free()


def build_distant_mesas(col, mats, parent, rng):
    mesas_root = create_empty("Ch3_DistantMesas_Ring", col)
    mesas_root.parent = parent
    mesa_mats = [mats["mesa_far"], mats["terracotta_dark"], mats["moss_stone"]]
    mesa_idx = 1
    for y_pos in range(-170, 1500, 108):
        cx = _route_center_x(y_pos)
        for side in (-1.0, 1.0):
            mw = rng.uniform(36.0, 74.0)
            md = rng.uniform(42.0, 86.0)
            safe_outer = 138.0 if (-60 <= y_pos <= 1320) else 104.0
            dist = rng.uniform(safe_outer + mw * 0.55, safe_outer + mw * 0.55 + 62.0)
            mx = (min(-132.0, cx - dist) if side < 0 else max(144.0, cx + dist))
            mh = rng.uniform(86.0, 184.0)
            yaw = rng.uniform(-0.32, 0.32)
            base_z = -80.0
            m_bm = bmesh.new()
            _add_faceted_crag_mesa(m_bm, (mx, y_pos, base_z + mh * 0.34), (mw * 1.38, md * 1.38, mh * 0.68), 0, 0.86, yaw, rng, cuts=2, disp_xy=0.11, disp_z=0.03)
            crown_mat = 0 if rng.random() < 0.72 else 1
            _add_faceted_crag_mesa(m_bm, (mx + rng.uniform(-2, 2), y_pos, base_z + mh * 0.64), (mw * 0.78, md * 0.78, mh * 0.56), crown_mat, 0.64, yaw * 0.6, rng, cuts=2, disp_xy=0.14, disp_z=0.06)
            if y_pos > 1180:
                _add_faceted_crag_mesa(m_bm, (mx, y_pos, base_z + mh * 0.90 + 0.8), (mw * 0.56, md * 0.56, 3.0), 2, 0.88, yaw * 0.6, rng, cuts=1, disp_xy=0.08, disp_z=0.03)
            finalize_centered(m_bm, f"Ch3_Mesa_{mesa_idx:02d}", mesa_mats, col, (mx, y_pos, base_z + mh * 0.45), parent=mesas_root)
            mesa_idx += 1

            if rng.random() < 0.80:
                bw = rng.uniform(18.0, 28.0)
                bx = (min(-112.0, cx - rng.uniform(96.0, 128.0)) if side < 0 else max(124.0, cx + rng.uniform(96.0, 128.0)))
                bh = rng.uniform(68.0, 102.0)
                bz_y = y_pos + rng.uniform(-34, 34)
                b_bm = bmesh.new()
                _add_faceted_crag_mesa(b_bm, (bx, bz_y, -82.0 + bh * 0.5), (bw, rng.uniform(18, 28), bh), 0, 0.56, rng.uniform(-0.35, 0.35), rng, cuts=2, disp_xy=0.11, disp_z=0.05)
                finalize_centered(b_bm, f"Ch3_MesaSpire_{mesa_idx:02d}", mesa_mats, col, (bx, bz_y, -82.0 + bh * 0.5), parent=mesas_root)
                mesa_idx += 1
    return mesas_root


def run_self_audit(col_land):
    meshes = [o for o in col_land.all_objects if o.type == "MESH"]
    loose_verts = 0
    smooth_faces = 0
    missing_mats = 0
    min_y, max_y = 1e9, -1e9
    for o in meshes:
        m = o.data
        if len(m.materials) == 0 or any(mat is None for mat in m.materials):
            missing_mats += 1
        used = set()
        for p in m.polygons:
            if p.use_smooth:
                smooth_faces += 1
            for vi in p.vertices:
                used.add(vi)
        loose_verts += max(0, len(m.vertices) - len(used))
        if o.name.startswith("Ch3_Terrain_") or o.name.startswith("Ch3_Arena_"):
            for v in m.vertices:
                wv = o.matrix_world @ v.co
                min_y = min(min_y, wv.y)
                max_y = max(max_y, wv.y)
    span = max_y - min_y
    mesa_near_origin = 0
    mesa_in_route = 0
    gorge_core_max_z = -999.0
    for o in meshes:
        if o.name.startswith("Ch3_Mesa_"):
            for v in o.data.vertices:
                wv = o.matrix_world @ v.co
                if wv.length < 30.0:
                    mesa_near_origin += 1
                if -160.0 <= wv.y <= 1420.0 and abs(wv.x - _route_center_x(wv.y)) < 68.0:
                    mesa_in_route += 1
        elif o.name == "Ch3_CanyonGorge_Floor":
            for v in o.data.vertices:
                wv = o.matrix_world @ v.co
                if -150.0 <= wv.y <= 1390.0 and abs(wv.x - _route_center_x(wv.y)) < 85.0:
                    gorge_core_max_z = max(gorge_core_max_z, wv.z)
    print(f"[CH3 AUDIT] meshes={len(meshes)} | spanY={span:.1f}m ({min_y:.1f}..{max_y:.1f}) | looseVerts={loose_verts} | smoothFaces={smooth_faces} | missingMats={missing_mats} | topStacks={_SEAM_LOG['stacks']}")
    print(f"[CH3 SAFETY AUDIT] mesaNearOrigin={mesa_near_origin} | mesaInRoute={mesa_in_route} | gorgeCoreMaxZ={gorge_core_max_z:.2f}m")
    print(f"[CH3 SEAM AUDIT] junctions_ok={_SEAM_LOG['junctions_ok']}/{_SEAM_LOG['junctions_checked']} | max_dz={_SEAM_LOG['max_dz']:.4f}m | max_slope={_SEAM_LOG['max_slope_deg']:.2f}deg @ {_SEAM_LOG['max_slope_at']} | issues={_SEAM_LOG['issues']}")
    if mesa_near_origin > 0 or mesa_in_route > 0:
        raise RuntimeError(f"Mesa safety audit failed: nearOrigin={mesa_near_origin}, inRoute={mesa_in_route}")
    if gorge_core_max_z > -32.0:
        raise RuntimeError(f"Gorge floor safety audit failed: gorgeCoreMaxZ={gorge_core_max_z:.2f}m > -32.0m")


def render_previews():
    os.makedirs(RENDER_DIR, exist_ok=True)
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720

    # Warm desert sunset world background
    world = bpy.data.worlds.new("DesertSunsetWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.48, 0.30, 0.34, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    sun_data = bpy.data.lights.new("Sun_Desert", type="SUN")
    sun_data.energy = 3.8
    sun_data.color = (1.0, 0.80, 0.56)
    sun = bpy.data.objects.new("Sun_Desert", sun_data)
    sun.rotation_euler = (math.radians(48), 0, math.radians(-38))
    scene.collection.objects.link(sun)

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.clip_end = 8000.0
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def shoot(filename, loc, target):
        cam.location = loc
        direction = Vector(target) - Vector(loc)
        cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, filename)
        bpy.ops.render.render(write_still=True)
        print(f"[RENDER] Saved {filename}")

    shoot("ch3_stack_topdown.png", (4, 620, 4250), (4, 620, 0))
    shoot("ch3_stack_z0_c0.png", (2, -64, 24), (-22, -28, 6.2))
    shoot("ch3_stack_z0_to_fase1.png", (88, -32, 32), (52, 26, 7.0))
    shoot("ch3_stack_fase1_gallery.png", (98, 40, 26), (54, 72, 6.2))
    shoot("ch3_stack_adv1_pads.png", (-96, 178, 34), (-56, 214, 15.6))
    shoot("ch3_stack_adv2_wind100m.png", (-68, 548, 66), (26, 620, 28.0))
    shoot("ch3_stack_adv3_victory.png", (-112, 1218, 86), (-8, 1326, 52.0))
    shoot("ch3_fase3_dual_chasm_preview.png", (108, 976, 66), (66, 1015, 42.0))


def main():
    clear_scene()
    rng = random.Random(3030)
    mats = build_materials()

    col_land = get_or_create_collection("01_Canyon_Layout_4960m")
    col_kit = get_or_create_collection("02_Modular_Kit_Showcase")
    helpers = {"add_box": add_box, "finalize": finalize, "create_empty": create_empty}

    _SEAM_LOG.update({"max_slope_deg": 0.0, "max_slope_at": "", "junctions_checked": 0, "junctions_ok": 0, "max_dz": 0.0, "issues": [], "stacks": 0})
    all_plazas = Z0_PLAZAS + FASE1_PLAZAS + ADV1_PLAZAS + FASE2_PLAZAS + ADV2_PLAZAS + FASE3_PLAZAS + ADV3_PLAZAS

    root_env = create_empty("Ch3_AridCanyon_Root", col_land)
    build_chunk_mesh("Ch3_Terrain_Z0", Z0_SEGMENTS, Z0_PLAZAS, mats, col_land, root_env, rng,
                     all_plazas=all_plazas, hump_map=Z0_HUMPS, stepped_set=Z0_STEPPED, pad_map=Z0_PADS, gallery_indices=Z0_GALLERY)
    build_chunk_mesh("Ch3_Arena_Fase1", [], FASE1_PLAZAS, mats, col_land, root_env, rng,
                     all_plazas=all_plazas, gallery_indices=FASE1_GALLERY)
    build_chunk_mesh("Ch3_Terrain_Adv1", ADV1_SEGMENTS, ADV1_PLAZAS, mats, col_land, root_env, rng,
                     all_plazas=all_plazas, hump_map=ADV1_HUMPS, pad_map=ADV1_PADS)
    build_chunk_mesh("Ch3_Arena_Fase2", [], FASE2_PLAZAS, mats, col_land, root_env, rng,
                     all_plazas=all_plazas, gallery_indices=FASE2_GALLERY)
    build_chunk_mesh("Ch3_Terrain_Adv2", ADV2_SEGMENTS, ADV2_PLAZAS, mats, col_land, root_env, rng,
                     all_plazas=all_plazas, hump_map=ADV2_HUMPS, pad_map=ADV2_PADS)
    build_chunk_mesh("Ch3_Arena_Fase3", [], FASE3_PLAZAS, mats, col_land, root_env, rng,
                     all_plazas=all_plazas, gallery_indices=FASE3_GALLERY,
                     plaza_names=["Ch3_Arena_Fase3_SouthPlaza", "Ch3_Arena_Fase3_CastleIsland"])
    build_chunk_mesh("Ch3_Terrain_Adv3", ADV3_SEGMENTS, ADV3_PLAZAS, mats, col_land, root_env, rng,
                     all_plazas=all_plazas, hump_map=ADV3_HUMPS, pad_map=ADV3_PADS, gallery_indices=ADV3_GALLERY)
    build_oasis_water_pockets(col_land, mats, root_env)
    build_canyon_gorge_floor(col_land, mats, root_env, rng)
    build_distant_mesas(col_land, mats, root_env, rng)

    # Showcase kit props
    canyon_props.build_all_showcase_props(col_kit, mats, helpers)

    bpy.context.view_layer.update()
    run_self_audit(col_land)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[SAVE] Saved master kit to {BLEND_PATH}")

    if os.environ.get("CH3_SKIP_RENDER", "0") != "1":
        render_previews()


if __name__ == "__main__":
    main()
