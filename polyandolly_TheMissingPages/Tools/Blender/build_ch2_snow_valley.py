"""Build Chapter 2: Natural Snowy Paper Forest Canyon (.blend master kit — Tearaway Unfolded Style).

True Environmental Depth & Forest Immersion:
1. NO Isolated Floating Platforms / No Rigid Highway Curbs:
   - Continuous terrain valley hugs every winding S-curve clearing closely, immediately framed
     on both sides (+/- 5.5m .. +/- 24m) by overlapping asymmetric beveled purple-indigo rock
     wedges (+0.8m .. +6.5m) with scalloped white snow caps.
   - Water sections (Adv1 Buoy/Seesaw, Adv2 Raft/Rapids, Fase2 Skimmer) sit in narrow carved
     icy canyon gorges rather than huge flat empty lakes.
2. 3-Layer Tactile Ground Composition:
   - Cool slate-indigo stone base + Scalloped Organic White Snow Blankets & Folded Snow Flaps +
     Olive-Moss Earth Islands bristling with clusters of vertical paper grass reeds!
3. Dense Multi-Tiered Verticality Close to the Player:
   - Towering pale Birch trunks (14-20m), layered Snow Pines mounted atop flanking stone ledges,
     dark indigo silhouette branch trees, Giant Curled Paper Snow Waves, Origami Stags,
     Woven-Branch Amber Lanterns on moss pockets, Crystal Star Flowers, & distant Misty
     Mountain Monoliths with jagged snow mantles fading into cool lavender mist.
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
import build_ch2_snow_props as snow_props

PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch2_snow_valley_kit.blend")

# Synchronized +Z Zone Extensions (dipanjangkan tanpa melebarkan X; Fase 1-3 bergeser rapi)
DZ_ADV1 = 80.0
DZ_FASE1 = 210.0
DZ_FASE2 = 340.0
DZ_FASE3 = 480.0
DZ_ADV4_END = 570.0


# ==============================================================================
# SCENE & MATERIAL UTILITIES
# ==============================================================================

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
        if parent is None:
            bpy.context.scene.collection.children.link(col)
        else:
            parent.children.link(col)
    return col


def link_to_collection(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def make_mat(name, rgba, roughness=0.78, metallic=0.0, emission=None, emission_strength=0.0, alpha=1.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    out.location = (340, 0)
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (80, 0)
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = alpha
    if emission is not None and "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = emission
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    if alpha < 0.99:
        if hasattr(mat, "blend_method"):
            mat.blend_method = 'BLEND'
        if hasattr(mat, "surface_render_method"):
            mat.surface_render_method = 'BLENDED'
    return mat


def build_palette():
    return {
        # Snow, Ice & Slate Base
        "snow_white": make_mat("Mat_Ch2_SnowWhite", (0.94, 0.96, 1.00, 1.0), roughness=0.82),
        "snow_soft": make_mat("Mat_Ch2_SnowSoft", (0.83, 0.87, 0.96, 1.0), roughness=0.80),
        "ice_cyan": make_mat("Mat_Ch2_IceCyan", (0.56, 0.88, 0.94, 1.0), roughness=0.24),

        # Forest Moss & Vertical Reeds (Crucial 3-Layer Ground Detail!)
        "olive_moss": make_mat("Mat_Ch2_OliveMoss", (0.42, 0.44, 0.26, 1.0), roughness=0.90),
        "reed_tan": make_mat("Mat_Ch2_ReedTan", (0.62, 0.60, 0.48, 1.0), roughness=0.86),

        # Indigo-Plum Twilight Rock & Cliffs
        "lavender_mist": make_mat("Mat_Ch2_LavenderMist", (0.48, 0.45, 0.68, 1.0), roughness=0.86),
        "indigo_cliff": make_mat("Mat_Ch2_IndigoCliff", (0.31, 0.27, 0.49, 1.0), roughness=0.86),
        "deep_indigo": make_mat("Mat_Ch2_DeepIndigo", (0.20, 0.16, 0.34, 1.0), roughness=0.88),
        "silhouette_bark": make_mat("Mat_Ch2_SilhouetteBark", (0.14, 0.11, 0.24, 1.0), roughness=0.90),
        "birch_bark": make_mat("Mat_Ch2_BirchBark", (0.82, 0.84, 0.94, 1.0), roughness=0.82),

        # Glacial Creek Water
        "frost_water": make_mat("Mat_Ch2_FrostWater", (0.14, 0.64, 0.84, 1.0), roughness=0.14, alpha=0.86),
        "ice_foam": make_mat("Mat_Ch2_IceFoam", (0.95, 0.98, 1.00, 1.0), roughness=0.45),

        # Warm Wood, Stag Plum, & Accent Colors
        "winter_wood": make_mat("Mat_Ch2_WinterWood", (0.54, 0.24, 0.19, 1.0), roughness=0.78),
        "dark_branch": make_mat("Mat_Ch2_DarkBranch", (0.22, 0.13, 0.12, 1.0), roughness=0.86),
        "rope": make_mat("Mat_Ch2_Rope", (0.82, 0.71, 0.52, 1.0), roughness=0.88),
        "crimson_cloth": make_mat("Mat_Ch2_CrimsonCloth", (0.86, 0.19, 0.22, 1.0), roughness=0.66),
        "chevron_gold": make_mat("Mat_Ch2_ChevronGold", (0.98, 0.76, 0.22, 1.0), roughness=0.55),
        "plum_banner": make_mat("Mat_Ch2_PlumBanner", (0.44, 0.22, 0.56, 1.0), roughness=0.74),

        # Emissive Focal Guides (Woven Lanterns, Violet Star Flower, Wind Ribbons, Cyan Geyser)
        "lantern_amber": make_mat("Mat_Ch2_LanternAmber", (1.0, 0.68, 0.16, 1.0), roughness=0.35, emission=(1.0, 0.62, 0.14, 1.0), emission_strength=4.5),
        "cyan_glow": make_mat("Mat_Ch2_CoralCyan", (0.14, 0.90, 0.98, 1.0), roughness=0.35, emission=(0.14, 0.90, 0.98, 1.0), emission_strength=2.2),
        "violet_glow": make_mat("Mat_Ch2_VioletGlow", (0.76, 0.42, 1.00, 1.0), roughness=0.35, emission=(0.74, 0.38, 1.00, 1.0), emission_strength=2.6),
        "violet_wind": make_mat("Mat_Ch2_VioletWind", (0.74, 0.48, 0.98, 1.0), roughness=0.40, emission=(0.68, 0.42, 0.96, 1.0), emission_strength=1.4, alpha=0.72),

        # Pine Needles & Frost-Melt Transition Stones (Adv 4 -> Ch3)
        "pine_needle": make_mat("Mat_Ch2_PineNeedle", (0.28, 0.24, 0.44, 1.0), roughness=0.84),
        "frost_sand": make_mat("Mat_Ch2_FrostSand", (0.64, 0.66, 0.78, 1.0), roughness=0.86),
        "dry_rock": make_mat("Mat_Ch2_DryRock", (0.66, 0.42, 0.26, 1.0), roughness=0.86),
        "canyon_rock": make_mat("Mat_Ch2_CanyonRock", (0.54, 0.26, 0.18, 1.0), roughness=0.84),
        "track_ref": make_mat("Mat_Ch2_TrackRef", (0.20, 0.80, 0.98, 1.0), roughness=0.40, alpha=0.76),
        "scroll_cloud": make_mat("Mat_Ch2_ScrollCloud", (0.97, 0.98, 1.00, 1.0), roughness=0.84),
        "cloud_core": make_mat("Mat_Ch2_CloudCore", (0.46, 0.44, 0.66, 1.0), roughness=0.88),
    }


def finalize_mesh(bm, name, mats, col, parent=None, location=(0, 0, 0), rotation=(0, 0, 0)):
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    for f in bm.faces:
        f.smooth = False
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    obj = bpy.data.objects.new(name, mesh)
    for m in mats:
        mesh.materials.append(m)
    obj.location = location
    obj.rotation_euler = rotation
    if parent is not None:
        obj.parent = parent
    link_to_collection(obj, col)
    return obj


def create_empty(name, col, parent=None, location=(0, 0, 0), rotation=(0, 0, 0)):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = 'PLAIN_AXES'
    e.empty_display_size = 1.2
    e.location = location
    e.rotation_euler = rotation
    if parent is not None:
        e.parent = parent
    link_to_collection(e, col)
    return e


def add_box(bm, center, size, mat_idx=0, taper_top=1.0, rot_euler=None):
    sx, sy, sz = size
    verts = [
        Vector((-0.5 * sx, -0.5 * sy, -0.5 * sz)),
        Vector((0.5 * sx, -0.5 * sy, -0.5 * sz)),
        Vector((0.5 * sx, 0.5 * sy, -0.5 * sz)),
        Vector((-0.5 * sx, 0.5 * sy, -0.5 * sz)),
        Vector((-0.5 * sx * taper_top, -0.5 * sy * taper_top, 0.5 * sz)),
        Vector((0.5 * sx * taper_top, -0.5 * sy * taper_top, 0.5 * sz)),
        Vector((0.5 * sx * taper_top, 0.5 * sy * taper_top, 0.5 * sz)),
        Vector((-0.5 * sx * taper_top, 0.5 * sy * taper_top, 0.5 * sz)),
    ]
    mat_rot = Euler(rot_euler).to_matrix().to_4x4() if rot_euler else Matrix.Identity(4)
    c = Vector(center)
    bvs = [bm.verts.new(c + (mat_rot @ v)) for v in verts]
    for fi in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
        bm.faces.new([bvs[i] for i in fi]).material_index = mat_idx


def add_cylinder(bm, center, radius_bot, radius_top, height, segs=10, mat_idx=0, rot_euler=None):
    mat_rot = Euler(rot_euler).to_matrix().to_4x4() if rot_euler else Matrix.Identity(4)
    c = Vector(center)
    hz = 0.5 * height
    bot_v, top_v = [], []
    for i in range(segs):
        a = (2.0 * math.pi * i) / segs
        ca, sa = math.cos(a), math.sin(a)
        bot_v.append(bm.verts.new(c + (mat_rot @ Vector((ca * radius_bot, sa * radius_bot, -hz)))))
        top_v.append(bm.verts.new(c + (mat_rot @ Vector((ca * radius_top, sa * radius_top, hz)))))
    for i in range(segs):
        ni = (i + 1) % segs
        bm.faces.new((bot_v[i], bot_v[ni], top_v[ni], top_v[i])).material_index = mat_idx
    if radius_bot > 0.001:
        bm.faces.new(list(reversed(bot_v))).material_index = mat_idx
    if radius_top > 0.001:
        bm.faces.new(top_v).material_index = mat_idx


def add_folded_snow_flap(bm, pos_xyz, scale=1.0, yaw=0.0, mat_snow=0, mat_under=1):
    rot = Euler((0, 0, yaw)).to_matrix()
    p = Vector(pos_xyz)
    w, h, d = 0.52 * scale, 0.34 * scale, 0.45 * scale
    v0 = bm.verts.new(p + rot @ Vector((-w, -0.05, 0.0)))
    v1 = bm.verts.new(p + rot @ Vector((w, -0.05, 0.0)))
    v2 = bm.verts.new(p + rot @ Vector((0.0, d, 0.02)))
    v_tip = bm.verts.new(p + rot @ Vector((0.0, d * 0.45, h)))
    bm.faces.new((v0, v1, v_tip)).material_index = mat_snow
    bm.faces.new((v1, v2, v_tip)).material_index = mat_under
    bm.faces.new((v2, v0, v_tip)).material_index = mat_snow


def add_asymmetric_rock_ledge(bm_rock, center_xyz, size_xyz, yaw=0.0, tilt=(0.0, 0.0), snow_cap=True, seed=1, mat_side=0, mat_base=1, mat_snow=2):
    """Builds an angled polygonal purple-indigo forest rock wedge capped with a wavy white paper snow layer."""
    rng = random.Random(seed)
    cx, cy, cz = center_xyz
    sx, sy, sz = size_xyz
    rot = Euler((tilt[0], tilt[1], yaw)).to_matrix()
    segs = 7
    top_v, bot_v = [], []
    # Top face sits cleanly at Z = 0 relative to center_xyz, skirt plunges to -sz
    for i in range(segs):
        a = (2.0 * math.pi * i) / segs + rng.uniform(-0.12, 0.12)
        r_var = rng.uniform(0.80, 1.15)
        rx = math.cos(a) * sx * 0.5 * r_var
        ry = math.sin(a) * sy * 0.5 * r_var
        top_v.append(bm_rock.verts.new(Vector((cx, cy, cz)) + rot @ Vector((rx, ry, 0.0))))
        bot_v.append(bm_rock.verts.new(Vector((cx, cy, cz)) + rot @ Vector((rx * 1.18, ry * 1.18, -sz))))

    t_ctr = bm_rock.verts.new(Vector((cx, cy, cz)) + rot @ Vector((0, 0, rng.uniform(0.02, 0.14))))
    for i in range(segs):
        ni = (i + 1) % segs
        bm_rock.faces.new((t_ctr, top_v[i], top_v[ni])).material_index = mat_side
        bm_rock.faces.new((bot_v[i], top_v[i], top_v[ni], bot_v[ni])).material_index = mat_side if i % 2 == 0 else mat_base

    if snow_cap:
        cap_top, cap_rim = [], []
        for i in range(segs):
            a = (2.0 * math.pi * i) / segs + rng.uniform(-0.08, 0.08)
            r_var = rng.uniform(0.76, 1.02)
            rx = math.cos(a) * sx * 0.44 * r_var
            ry = math.sin(a) * sy * 0.44 * r_var
            cap_top.append(bm_rock.verts.new(Vector((cx, cy, cz)) + rot @ Vector((rx, ry, 0.24))))
            cap_rim.append(bm_rock.verts.new(Vector((cx, cy, cz)) + rot @ Vector((rx * 1.06, ry * 1.06, 0.04))))
        c_ctr = bm_rock.verts.new(Vector((cx, cy, cz)) + rot @ Vector((0, 0, 0.26)))
        for i in range(segs):
            ni = (i + 1) % segs
            bm_rock.faces.new((c_ctr, cap_top[i], cap_top[ni])).material_index = mat_snow
            bm_rock.faces.new((cap_rim[i], cap_top[i], cap_top[ni], cap_rim[ni])).material_index = mat_snow


def add_moss_reed_island(bm_moss, center_xyz, rx=3.6, ry=2.4, yaw=0.0, reed_count=20, seed=1, mat_moss=0, mat_reed_a=1, mat_reed_b=2):
    """Builds a signature Tearaway olive-moss clearing pocket bristling with vertical paper grass stalks!"""
    rng = random.Random(seed)
    cx, cy, cz = center_xyz
    rot = Euler((0, 0, yaw)).to_matrix()
    segs = 12
    ring_top, ring_bot = [], []
    ctr = bm_moss.verts.new((cx, cy, cz + 0.035))
    for i in range(segs):
        a = (2.0 * math.pi * i) / segs
        wob = 1.0 + 0.22 * math.sin(a * 3.0 + seed) + rng.uniform(-0.08, 0.08)
        lx, ly = math.cos(a) * rx * wob, math.sin(a) * ry * wob
        ring_top.append(bm_moss.verts.new(Vector((cx, cy, cz)) + rot @ Vector((lx, ly, 0.035))))
        ring_bot.append(bm_moss.verts.new(Vector((cx, cy, cz)) + rot @ Vector((lx * 1.06, ly * 1.06, -0.18))))
    for i in range(segs):
        ni = (i + 1) % segs
        bm_moss.faces.new((ctr, ring_top[i], ring_top[ni])).material_index = mat_moss
        bm_moss.faces.new((ring_bot[i], ring_top[i], ring_top[ni], ring_bot[ni])).material_index = mat_moss

    for r_i in range(reed_count):
        ang = rng.uniform(0, math.tau)
        dist = math.sqrt(rng.random()) * 0.78
        lx = math.cos(ang) * rx * dist
        ly = math.sin(ang) * ry * dist
        pos = Vector((cx, cy, cz)) + rot @ Vector((lx, ly, 0.03))
        h = rng.uniform(0.45, 1.15)
        w = rng.uniform(0.11, 0.18)
        ryaw = rng.uniform(0, math.tau)
        tilt_x = rng.uniform(-0.10, 0.10)
        add_box(bm_moss, pos + Vector((0, 0, h * 0.5)), (w, 0.04, h), mat_idx=(mat_reed_a if r_i % 3 != 0 else mat_reed_b), taper_top=0.65, rot_euler=(tilt_x, 0, ryaw))


def add_wooden_pier(bm_wood, p0_xyz, p1_xyz, half_w=2.4, add_rails=True, post_spacing=4.2, mat_plank=0, mat_timber=1, snow_cap_mat=2):
    p0, p1 = Vector(p0_xyz), Vector(p1_xyz)
    delta = p1 - p0
    length = delta.length
    if length < 0.2:
        return
    fwd = delta.normalized()
    yaw = math.atan2(fwd.y, fwd.x)
    pitch = -math.asin(max(-0.98, min(0.98, fwd.z)))
    rot = (0.0, pitch, yaw)

    right_xy = Vector((fwd.y, -fwd.x, 0.0))
    if right_xy.length < 1e-4:
        right_xy = Vector((1.0, 0.0, 0.0))
    right_xy.normalize()

    mid = (p0 + p1) * 0.5
    for sgn in (-0.72, 0.72):
        add_box(bm_wood, mid + right_xy * (half_w * sgn) + Vector((0, 0, -0.20)), (length + 0.35, 0.34, 0.34), mat_idx=mat_timber, rot_euler=rot)

    n_planks = max(2, int(round(length / 0.85)))
    for i in range(n_planks):
        t = (i + 0.5) / n_planks
        c = p0.lerp(p1, t)
        add_box(bm_wood, c + Vector((0, 0, -0.02)), (0.72, half_w * 2.0, 0.16), mat_idx=mat_plank, rot_euler=rot)
        if i % 3 == 0:
            side = 1.0 if (i % 2 == 0) else -1.0
            add_box(bm_wood, c + right_xy * (side * (half_w - 0.38)) + Vector((0, 0, 0.08)), (0.55, 0.62, 0.06), mat_idx=snow_cap_mat, rot_euler=rot)

    n_posts = max(2, int(round(length / post_spacing)) + 1)
    rail_l, rail_r = [], []
    for i in range(n_posts):
        c = p0.lerp(p1, i / float(n_posts - 1))
        for side, lst in ((-1.0, rail_l), (1.0, rail_r)):
            px = c + right_xy * (side * (half_w - 0.12))
            piling_h = max(1.0, px.z - (-26.0))
            add_cylinder(bm_wood, (px.x, px.y, -26.0 + piling_h * 0.5 - 0.1), 0.24, 0.20, piling_h, segs=6, mat_idx=mat_timber)
            if add_rails:
                add_box(bm_wood, (px.x, px.y, px.z + 0.55), (0.24, 0.24, 1.15), mat_idx=mat_plank)
                add_box(bm_wood, (px.x, px.y, px.z + 1.16), (0.34, 0.34, 0.10), mat_idx=snow_cap_mat)
                lst.append(Vector((px.x, px.y, px.z + 0.92)))

    if add_rails and len(rail_l) >= 2:
        for lst in (rail_l, rail_r):
            for i in range(len(lst) - 1):
                a, b = lst[i], lst[i + 1]
                d = b - a
                if d.length > 0.1:
                    add_box(bm_wood, (a + b) * 0.5, (d.length, 0.14, 0.14), mat_idx=mat_plank, rot_euler=(0.0, -math.asin(max(-0.98, min(0.98, d.z / d.length))), math.atan2(d.y, d.x)))


# ==============================================================================
# CONTINUOUS NATURAL FOREST CANYON HEIGHTFIELD (NO EMPTY VOID AROUND PATH!)
# ==============================================================================

SPINE_POINTS = [
    (-180.0, 0.0), (-38.0, -8.0), (70.0, 0.0), (126.0, 12.0), (185.0, 52.0), (295.0, 10.0),
    (360.0, -16.0), (490.0, 18.0),
    (900.0, 20.0), (1005.0, 68.0), (1094.0, 22.0), (1200.0, -12.0), (1290.0, 34.0), (1350.0, 58.0),
    (1770.0, 60.0), (1816.0, 24.0), (1860.0, 64.0), (1950.0, 52.0), (2138.0, 52.0), (2240.0, 92.0),
    (2810.0, 92.0), (2940.0, 92.0), (3085.0, 92.0), (3220.0, 92.0),
]


def valley_spine_x(y):
    if y <= SPINE_POINTS[0][0]:
        return SPINE_POINTS[0][1]
    for i in range(len(SPINE_POINTS) - 1):
        y0, x0 = SPINE_POINTS[i]
        y1, x1 = SPINE_POINTS[i + 1]
        if y <= y1:
            t = (y - y0) / (y1 - y0)
            s = t * t * (3.0 - 2.0 * t)
            return x0 + (x1 - x0) * s
    return SPINE_POINTS[-1][1]


def clamp01(v):
    return 0.0 if v < 0.0 else (1.0 if v > 1.0 else v)


def smoothstep(edge0, edge1, x):
    t = clamp01((x - edge0) / (edge1 - edge0))
    return t * t * (3.0 - 2.0 * t)


def organic_noise(x, y):
    return (
        math.sin(x * 0.037 + y * 0.023) * 0.45
        + math.cos(x * 0.019 - y * 0.031) * 0.35
        + math.sin(x * 0.083 - y * 0.067) * 0.20
    )


def expected_deck_floor_z(y):
    """Approximate playable clearing floor elevation along Y for smooth canyon enclosure."""
    if y < 70.0:
        # Climb upward naturally (-142 -> -10: 0.85m -> 10.6m summit), then swoop downhill (+2 -> +70: 10.6m -> 1.15m)
        climb = smoothstep(-142.0, -16.0, y)
        descend = smoothstep(2.0, 62.0, y)
        return 0.85 + 9.75 * climb * (1.0 - 0.97 * descend)
    if y < 490.0:
        return 1.2 + 2.6 * smoothstep(105.0, 365.0, y) * (1.0 - 0.85 * smoothstep(435.0, 490.0, y))
    if y < 900.0:
        return 0.4
    if y < 1350.0:
        return 1.4 + 9.5 * smoothstep(1120.0, 1228.0, y) * (1.0 - 0.92 * smoothstep(1270.0, 1350.0, y))
    if y < 1770.0:
        return 0.4
    if y < 2240.0:
        return 0.4 + 7.6 * smoothstep(1785.0, 1945.0, y) * (1.0 - 0.92 * smoothstep(2180.0, 2240.0, y))
    if y < 2810.0:
        return 0.8
    return 1.6 + 0.9 * smoothstep(2820.0, 3060.0, y)


# Each entry: ((x0, y0, z0), (x1, y1, z1), half_w) -> narrows tightly around obstacle chokes!
WALKWAY_SPINES_3D = [
    # Zona 0 (240m: Natural Mountain Climb 0.85 -> 10.6m via Rising Bridge & Geyser -> Pine Summit -> Smooth Snow Slide Descent 10.6 -> 1.15m to SnowKeep)
    ((0, -142, 0.85), (-10, -116, 2.1), 8.2), ((-10, -116, 2.1), (4, -104, 3.2), 7.6),
    ((4, -104, 3.2), (0, -96, 3.8), 6.8), ((0, -96, 3.8), (0, -92, 3.8), 6.4),
    # Alpine Rising Bridge Chasm Gap Z = -92..-80 (rising 3.8 -> 5.4m!)
    ((0, -80, 5.4), (0, -68, 5.6), 5.6), ((0, -68, 5.6), (-6, -46, 7.2), 4.6),
    ((-6, -46, 7.2), (-4, -38, 7.4), 5.4),
    # Geyser Cliff Step Z = -38..-24 (launching 7.4 -> 10.4m onto Pine Summit Overlook!)
    ((-4, -24, 10.4), (-2, -16, 10.6), 8.2), ((-2, -16, 10.6), (0, 2, 10.4), 7.6),
    # Sweeping Natural Snow Slide Descent (+2 -> +38: 10.4 -> 3.6m) -> Alpine Timber Bridge (+38 -> +58: 3.6 -> 1.35m) -> SnowKeep Z=70
    ((0, 2, 10.4), (4, 20, 7.0), 5.0), ((4, 20, 7.0), (0, 38, 3.6), 4.8),
    ((0, 38, 3.6), (0, 58, 1.35), 2.8),
    ((0, 58, 1.35), (0, 74, 1.10), 8.5),

    # Adventure 1 (420m: Goa Es Plaza -> Extended Crystal Cavern w/ Tight Chokes -> Seesaw + Assist Ramp -> Pendulum -> Geyser -> Station A Z=490)
    ((0, 74, 1.1), (-10, 101, 1.4), 9.2), ((-10, 101, 1.4), (-4.6, 118.6, 1.6), 6.2),
    ((-4.6, 118.6, 1.6), (11.5, 126.5, 1.6), 7.8),
    # Floating Ice Blocks span crystal lake (11.5, 126.5) -> (32, 132)
    ((32, 132, 1.6), (50, 154, 1.8), 5.2), ((50, 154, 1.8), (52, 176, 1.8), 4.8),
    ((52, 176, 1.8), (50, 198, 2.0), 4.8), ((50, 198, 2.0), (46, 218, 2.0), 5.0),
    ((46, 218, 2.0), (34, 240, 3.8), 5.0), ((34, 240, 3.8), (24, 256, 4.2), 5.0),
    ((24, 256, 4.2), (15, 276, 2.2), 5.0), ((15, 276, 2.2), (10, 294, 2.0), 6.2),
    ((10, 294, 2.0), (-16, 336, 2.2), 7.0), ((-16, 336, 2.2), (-15, 353, 2.4), 5.4),
    # Seesaw Gorge Z=353..376
    ((-6, 376, 5.4), (0, 412, 3.8), 4.8), ((0, 412, 3.8), (8, 444, 2.1), 5.2),
    ((8, 444, 2.1), (12, 454, 2.1), 4.6),
    # Geyser Gorge Z=454..474
    ((18, 474, 0.45), (20, 492, 0.4), 9.5),

    # Adventure 2 (450m: Extended Sled Raft Gorge -> 3 Narrow Pine Log Chasm Bridges -> Varied Ascent -> Moving Cryo Core Maze -> Station B2 Z=1350)
    ((20, 900, 0.4), (27, 916, -0.2), 5.5),
    # River Raft Canyon Z=916..1006
    ((68, 1004, 1.4), (68, 1020, 1.4), 8.2),
    ((56, 1026, 2.0), (54, 1034, 2.0), 5.2),
    ((44, 1050, 2.2), (42, 1058, 2.2), 5.2),
    ((30, 1076, 2.4), (28, 1084, 2.4), 5.2),
    ((16, 1106, 2.2), (12, 1130, 2.3), 6.8),
    ((4, 1144, 5.8), (4, 1152, 5.8), 6.2),
    # Mid Terrace Z=1152..1168 (Geyser 2 + Hinged Cryo Relic Drawbridge Z=1168..1182 -> Ledge 1182..1206)
    ((-2, 1162, 7.6), (-2, 1170, 7.6), 6.0),
    ((-8, 1182, 8.8), (-12, 1210, 8.8), 6.5), ((-12, 1210, 8.8), (-14, 1234, 12.2), 6.5),
    # Folding Bridge Chasm Z=1234..1266
    ((20, 1266, 10.0), (32, 1292, 4.0), 5.6),
    ((32, 1292, 4.0), (36, 1312, 2.4), 5.0), ((36, 1312, 2.4), (46, 1328, 2.4), 5.8),
    ((46, 1328, 2.4), (58, 1350, 0.4), 7.8),

    # Adventure 3 (470m: 90° Crosswind Switchbacks -> Sequence Drawbridge -> Tight Slammer Corridor -> Parallel Conduit Unlock -> Blizzard Turbin -> Station C2 Z=2240)
    ((60, 1770, 0.4), (48, 1790, 1.4), 7.0), ((24, 1814, 4.8), (28, 1822, 4.85), 6.8),
    ((28, 1822, 4.85), (64, 1854, 5.2), 2.8), ((64, 1854, 5.2), (66, 1862, 5.25), 6.5),
    ((62, 1862, 5.25), (36, 1898, 6.4), 2.8), ((34, 1900, 6.4), (46, 1916, 7.2), 7.2),
    ((46, 1916, 7.2), (48, 1932, 7.6), 6.8),
    # Sequence Drawbridge Z=1932..1948
    ((52, 1948, 8.0), (52, 2016, 8.0), 5.0),
    # Parallel Cliffside Conduit Unlock (two separate narrow ridges over central rift!)
    ((52, 2014, 8.0), (41, 2030, 8.0), 4.6), ((41, 2030, 8.0), (41, 2052, 8.0), 4.3),
    ((41, 2068, 8.0), (41, 2124, 8.0), 4.3), ((41, 2124, 8.0), (56, 2138, 8.0), 4.8),
    ((52, 2014, 8.0), (63, 2030, 8.0), 4.6), ((63, 2030, 8.0), (63, 2088, 8.0), 4.3),
    ((63, 2106, 8.0), (63, 2124, 8.0), 4.3), ((63, 2124, 8.0), (56, 2138, 8.0), 4.8),
    ((56, 2138, 8.0), (58, 2158, 8.0), 8.2),
    # Blizzard Turbin Sky Rings Z=2158..2210
    ((72, 2210, 4.2), (92, 2240, 0.4), 8.2),

    # Adventure 4 (360m: Mutual-Dependency Y-Fork Finale -> Twin Victory Seals -> BorderGate Z=3158)
    ((92, 2810, 1.4), (92, 2874, 2.2), 8.5),
    # West Fork (Poly)
    ((92, 2874, 2.2), (62, 2920, 2.4), 5.2),
    ((62, 2954, 2.4), (62, 3024, 2.4), 4.8),
    ((66, 3046, 2.4), (92, 3082, 2.4), 5.0),
    # East Fork (Olly)
    ((92, 2874, 2.2), (116, 2912, 2.4), 5.2),
    ((122, 2942, 2.4), (122, 2994, 2.4), 4.8),
    ((114, 3024, 2.4), (92, 3082, 2.4), 5.4),
    # Reunion & BorderGate
    ((92, 3082, 2.4), (92, 3166, 2.4), 9.2),
]


def _seg_dist_and_z(px, py, a, b):
    vx, vy = b[0] - a[0], b[1] - a[1]
    wx, wy = px - a[0], py - a[1]
    l2 = vx * vx + vy * vy
    t = clamp01((wx * vx + wy * vy) / l2) if l2 > 1e-6 else 0.0
    d = math.hypot(px - (a[0] + t * vx), py - (a[1] + t * vy))
    z = a[2] + t * (b[2] - a[2])
    return d, z


def dist_and_z_to_walkway(px, py):
    best_d = 9999.0
    best_excess = 9999.0
    min_near_z = 9999.0
    for a, b, hw in WALKWAY_SPINES_3D:
        if min(a[1], b[1]) - 35.0 <= py <= max(a[1], b[1]) + 35.0:
            d, z = _seg_dist_and_z(px, py, a, b)
            if d < best_d:
                best_d = d
            excess = d - hw
            if excess < best_excess:
                best_excess = excess
            if excess < 10.0 and z < min_near_z:
                min_near_z = z
    return best_d, (min_near_z if min_near_z < 9000.0 else 0.4), best_excess


def dist_to_any_walkway(px, py):
    return dist_and_z_to_walkway(px, py)[0]


def excess_to_any_walkway(px, py):
    return dist_and_z_to_walkway(px, py)[2]


def sample_valley_height(x, y):
    """High-cliff ridge geography: playable decks sit atop sheer -34m cliff drops tightly hugging narrow obstacle chokes!"""
    cx = valley_spine_x(y)
    dx = x - cx
    adx = abs(dx)
    walk_d, near_z, walk_excess = dist_and_z_to_walkway(x, y)
    deck_z = near_z if walk_excess < 14.0 else expected_deck_floor_z(y)
    if math.hypot(x - 92.0, y - 2240.0) < 18.0:
        deck_z = min(deck_z, 0.4)

    # Keep plaza pads & Zona 0 crash clearing + button brink + pine summit flatly supported underneath
    if math.hypot(x, y + 142.0) < 15.5:
        walk_excess = min(walk_excess, -2.0)
    if math.hypot(x, y + 95.5) < 7.8:
        walk_excess = min(walk_excess, -2.0)
    if math.hypot(x + 2.0, y + 16.0) < 10.5:
        walk_excess = min(walk_excess, -2.0)
    if abs(x) < 14.0 and 56.0 <= y <= 82.0:
        walk_excess = min(walk_excess, -2.0)
    if ((x + 10.0) / 18.0) ** 2 + ((y - 101.5) / 8.8) ** 2 <= 1.05:
        walk_excess = min(walk_excess, -2.0)
    if ((x - 22.5) / 19.5) ** 2 + ((y - 489.0) / 14.5) ** 2 <= 1.05:
        walk_excess = min(walk_excess, -2.0)
    if ((x - 24.0) / 19.5) ** 2 + ((y - 901.0) / 14.0) ** 2 <= 1.05:
        walk_excess = min(walk_excess, -2.0)
    if abs(x - 92.0) < 15.0 and 3145.0 <= y <= 3172.0:
        walk_excess = min(walk_excess, -2.0)

    # Active chasm & glacial river pockets so narrow bridges/obstacles CANNOT be bypassed via valley floor
    z0_climb_gorge = smoothstep(-92.0, -89.0, y) * (1.0 - smoothstep(-83.0, -80.0, y))
    z0_geyser_gorge = smoothstep(-38.0, -35.0, y) * (1.0 - smoothstep(-27.0, -24.0, y))
    adv1_cave_abyss = smoothstep(118.0, 124.0, y) * (1.0 - smoothstep(138.0, 144.0, y)) * smoothstep(2.0, 10.0, x) * (1.0 - smoothstep(32.0, 40.0, x))
    adv1_seesaw_gorge = smoothstep(353.0, 359.0, y) * (1.0 - smoothstep(371.0, 377.0, y))
    adv1_buoy_gorge = smoothstep(453.0, 459.0, y) * (1.0 - smoothstep(470.0, 476.0, y))
    adv2_raft_gorge = smoothstep(910.0, 922.0, y) * (1.0 - smoothstep(996.0, 1008.0, y))
    adv2_log_gorge1 = smoothstep(1033.0, 1037.0, y) * (1.0 - smoothstep(1047.0, 1051.0, y))
    adv2_log_gorge2 = smoothstep(1057.0, 1061.0, y) * (1.0 - smoothstep(1073.0, 1077.0, y))
    adv2_log_gorge3 = smoothstep(1083.0, 1087.0, y) * (1.0 - smoothstep(1101.0, 1105.0, y))
    adv2_pingpong_gorge = smoothstep(1168.0, 1172.0, y) * (1.0 - smoothstep(1180.0, 1184.0, y))
    adv2_fold_gorge = smoothstep(1234.0, 1242.0, y) * (1.0 - smoothstep(1258.0, 1266.0, y))
    adv2_pearl_creek = smoothstep(1326.0, 1331.0, y) * (1.0 - smoothstep(1339.0, 1344.0, y))
    adv3_conduit_rift = smoothstep(2024.0, 2032.0, y) * (1.0 - smoothstep(2122.0, 2130.0, y)) * smoothstep(46.0, 50.0, x) * (1.0 - smoothstep(58.0, 54.0, x))
    adv4_west_tiles_gap = smoothstep(2920.0, 2925.0, y) * (1.0 - smoothstep(2951.0, 2956.0, y)) * (1.0 - smoothstep(78.0, 88.0, x))
    adv4_center_rift = smoothstep(2884.0, 2896.0, y) * (1.0 - smoothstep(3068.0, 3078.0, y)) * smoothstep(72.0, 82.0, x) * (1.0 - smoothstep(104.0, 112.0, x))
    gorge_drop = max(
        z0_climb_gorge, z0_geyser_gorge, adv1_cave_abyss, adv1_seesaw_gorge, adv1_buoy_gorge,
        adv2_raft_gorge, adv2_log_gorge1, adv2_log_gorge2, adv2_log_gorge3,
        adv2_pingpong_gorge, adv2_fold_gorge, adv2_pearl_creek,
        adv3_conduit_rift, adv4_west_tiles_gap, adv4_center_rift
    )

    ridge_support = (deck_z - 1.15) * (1.0 - gorge_drop) + (-5.5) * gorge_drop

    # Deep -34m chasm floor directly outside the playable ridge shoulder
    in_coaster = (500.0 <= y <= 890.0) or (1360.0 <= y <= 1760.0) or (2250.0 <= y <= 2800.0)
    is_fase2_river = 1360.0 <= y <= 1760.0

    chasm_noise = (
        math.sin(x * 0.041 + y * 0.029) * 3.2
        + math.cos(x * 0.023 - y * 0.037) * 2.6
        + math.sin((x - y) * 0.09) * 1.05
    )
    mid_spur = (
        smoothstep(38.0, 56.0, adx)
        * (1.0 - smoothstep(68.0, 86.0, adx))
        * (9.0 + 8.0 * max(0.0, math.sin(y * 0.032 + (0.9 if dx > 0 else -0.7))))
    )
    chasm_base = -39.5 + chasm_noise + mid_spur

    if is_fase2_river:
        canal_mask = smoothstep(32.0, 48.0, adx)
        base_corridor = (-4.4) * (1.0 - canal_mask) + chasm_base * canal_mask
    elif in_coaster:
        station_blend = max(
            1.0 - smoothstep(490.0, 525.0, y),
            smoothstep(865.0, 900.0, y) * (1.0 - smoothstep(900.0, 930.0, y)),
            (1.0 - smoothstep(2240.0, 2275.0, y)) * smoothstep(2210.0, 2240.0, y),
            smoothstep(2775.0, 2810.0, y),
        )
        base_corridor = chasm_base * (1.0 - station_blend) + ridge_support * station_blend
    else:
        # Terrain drops steeply right outside per-segment half_w so narrow chokes are un-bypassable!
        edge_drop = smoothstep(0.6, 10.5, walk_excess)
        base_corridor = ridge_support * (1.0 - edge_drop) + chasm_base * edge_drop

    # Enclosed rocky mountain cradle ONLY around Goa Es cavern vault (X >= 0, Y = 118..296)
    if 114.0 <= y <= 300.0 and x > -2.0:
        cave_mtn_mask = (
            smoothstep(114.0, 126.0, y)
            * (1.0 - smoothstep(286.0, 300.0, y))
            * smoothstep(5.0, 15.0, walk_excess)
            * smoothstep(-2.0, 12.0, x)
        )
        base_corridor = max(base_corridor, -39.5 + 58.0 * cave_mtn_mask + chasm_noise * cave_mtn_mask)

    mtn_t = smoothstep(88.0, 152.0, adx)
    if in_coaster:
        mtn_t = smoothstep(96.0, 160.0, adx)

    wave_hi = (
        math.sin(x * 0.045 + y * 0.028) * 3.8
        + math.cos(x * 0.021 - y * 0.039) * 3.2
        + math.sin((x + y) * 0.095) * 1.2
    )
    peak_mod = 0.72 + 0.38 * math.sin(y * 0.012 + (1.1 if dx > 0 else -0.9))
    raw_mtn = (mtn_t ** 1.15) * (94.0 * peak_mod + 16.0 * smoothstep(500.0, 2900.0, y))
    stepped_mtn = raw_mtn * 0.72 + math.floor(raw_mtn / 8.5) * 8.5 * 0.28
    outer_mountains = stepped_mtn + mtn_t * wave_hi

    back_mtn_t = smoothstep(-172.0, -206.0, y)
    back_mountains = (back_mtn_t ** 1.1) * (66.0 + 10.0 * math.sin(x * 0.05))

    return base_corridor + outer_mountains + back_mountains


def pick_terrain_mat(xc, yc, zc, slope):
    dry_mix = smoothstep(2740.0, 2960.0, yc)
    full_arid = yc > 2920.0
    n = organic_noise(xc, yc)

    if full_arid or dry_mix > 0.65:
        if zc < -12.0:
            return 2
        if slope > 0.36 or zc > 12.0:
            return 7
        return 6 if n > 0.0 else 5
    if zc < -12.0:
        return 2 if slope < 0.55 else 3
    if zc > 22.0 + n * 2.5:
        return 0 if slope < 0.78 else 3
    if zc > 6.0 + n * 1.5:
        return 1 if slope < 0.42 else 3
    return 3 if slope > 0.32 else 4


def build_continuous_valley_terrain(col_land, mats):
    mat_list = [
        mats["snow_white"], mats["snow_soft"], mats["deep_indigo"], mats["indigo_cliff"],
        mats["lavender_mist"], mats["frost_sand"], mats["dry_rock"], mats["canyon_rock"],
    ]
    x_min, x_max, dx = -260.0, 380.0, 8.0
    y_min, y_max, dy = -210.0, 3240.0, 8.0
    nx = int(round((x_max - x_min) / dx))
    ny = int(round((y_max - y_min) / dy))

    bm = bmesh.new()
    grid = []
    for iy in range(ny + 1):
        y = y_min + iy * dy
        row = [bm.verts.new((x_min + ix * dx, y, sample_valley_height(x_min + ix * dx, y))) for ix in range(nx + 1)]
        grid.append(row)

    for iy in range(ny):
        for ix in range(nx):
            v00, v10, v11, v01 = grid[iy][ix], grid[iy][ix + 1], grid[iy + 1][ix + 1], grid[iy + 1][ix]
            # Consistent quad-diagonal orientation eliminates alternating sawtooth material teeth along slopes
            tris = [(v00, v10, v11), (v00, v11, v01)]
            slope = max(abs(v10.co.z - v00.co.z) / dx, abs(v01.co.z - v00.co.z) / dy)
            for tv in tris:
                f = bm.faces.new(tv)
                xc = (tv[0].co.x + tv[1].co.x + tv[2].co.x) / 3.0
                yc = (tv[0].co.y + tv[1].co.y + tv[2].co.y) / 3.0
                zc = (tv[0].co.z + tv[1].co.z + tv[2].co.z) / 3.0
                f.material_index = pick_terrain_mat(xc, yc, zc, slope)

    skirt_z = -44.0
    perim = (
        [grid[0][ix] for ix in range(nx)]
        + [grid[iy][nx] for iy in range(ny)]
        + [grid[ny][ix] for ix in range(nx, 0, -1)]
        + [grid[iy][0] for iy in range(ny, 0, -1)]
    )
    bot_perim = [bm.verts.new((v.co.x, v.co.y, skirt_z)) for v in perim]
    np = len(perim)
    for i in range(np):
        ni = (i + 1) % np
        bm.faces.new((perim[i], bot_perim[i], bot_perim[ni], perim[ni])).material_index = 2

    return finalize_mesh(bm, "Ch2_Mainland_ValleyTerrain", mat_list, col_land)


# ==============================================================================
# ORGANIC FOREST CLEARING DECKS + ASYMMETRIC FLANKING ROCK WEDGES + MOSS REEDS
# ==============================================================================

def catmull_rom(p0, p1, p2, p3, t):
    return 0.5 * (
        (2 * p1)
        + (-p0 + p2) * t
        + (2 * p0 - 5 * p1 + 4 * p2 - p3) * (t * t)
        + (-p0 + 3 * p1 - 3 * p2 + p3) * (t * t * t)
    )


def sample_smooth_spline(pts_xyz_w, substeps=6):
    if len(pts_xyz_w) < 2:
        return [Vector(pts_xyz_w[0][:3])], [pts_xyz_w[0][3]]
    vecs = [Vector((p[0], p[1], p[2])) for p in pts_xyz_w]
    ws = [p[3] for p in pts_xyz_w]
    out_p, out_w = [], []
    n = len(vecs)
    for i in range(n - 1):
        p0, p1, p2, p3 = vecs[max(0, i - 1)], vecs[i], vecs[i + 1], vecs[min(n - 1, i + 2)]
        w1, w2 = ws[i], ws[i + 1]
        for s in range(substeps):
            t = s / float(substeps)
            out_p.append(catmull_rom(p0, p1, p2, p3, t))
            out_w.append(max(5.0, w1 + (w2 - w1) * (t * t * (3.0 - 2.0 * t))))
    out_p.append(vecs[-1])
    out_w.append(ws[-1])
    return out_p, out_w


def add_forest_clearing_ribbon(
    bm_deck, bm_rocks, bm_snow_mat, bm_flaps, bm_moss,
    pts_xyz_w, bottom_z=-38.0,
    base_mat=3, snow_mat_idx=0, substeps=6, seed=7,
    flank_rocks=True, add_moss_pockets=True, arid=False
):
    """Creates a Gibbet-Hill style stepped cliff ridge: muted slate deck + organic white SnowBlanket drifts + 2-tier slanted faceted cliff slopes."""
    samples, widths = sample_smooth_spline(pts_xyz_w, substeps=substeps)
    n = len(samples)
    rng = random.Random(seed)

    l_top, r_top, l_mid, r_mid, l_bot, r_bot = [], [], [], [], [], []
    s_l, s_r = [], []

    for i, (p, hw) in enumerate(zip(samples, widths)):
        fwd = (samples[1] - samples[0]) if i == 0 else ((samples[-1] - samples[-2]) if i == n - 1 else (samples[i + 1] - samples[i - 1]))
        fwd_xy = Vector((fwd.x, fwd.y, 0.0))
        if fwd_xy.length < 1e-4:
            fwd_xy = Vector((0.0, 1.0, 0.0))
        fwd_xy.normalize()
        right_xy = Vector((fwd_xy.y, -fwd_xy.x, 0.0))

        # Keep narrow choke spans crisp (no wide bulging outside obstacle spans)
        jit_scale = clamp01((hw - 3.6) / 6.0)
        w_eff = hw + (math.sin(i * 0.72 + seed) * 1.35 + rng.uniform(-0.35, 0.35)) * jit_scale
        l_top.append(bm_deck.verts.new(p - right_xy * w_eff))
        r_top.append(bm_deck.verts.new(p + right_xy * w_eff))
        # Upper beveled cliff shoulder (-6.5m, battered outward +6.5m..8.5m)
        w_mid_l = w_eff + 6.4 + rng.uniform(0.0, 2.2)
        w_mid_r = w_eff + 6.4 + rng.uniform(0.0, 2.2)
        l_mid.append(bm_deck.verts.new((p.x - right_xy.x * w_mid_l, p.y - right_xy.y * w_mid_l, p.z - 6.5)))
        r_mid.append(bm_deck.verts.new((p.x + right_xy.x * w_mid_r, p.y + right_xy.y * w_mid_r, p.z - 6.5)))
        # Lower slanted mountain cliff base (-38m, wide flare +21m..25m)
        w_bot_l = w_eff + 22.0 + rng.uniform(-1.5, 3.0)
        w_bot_r = w_eff + 22.0 + rng.uniform(-1.5, 3.0)
        l_bot.append(bm_deck.verts.new((p.x - right_xy.x * w_bot_l, p.y - right_xy.y * w_bot_l, bottom_z)))
        r_bot.append(bm_deck.verts.new((p.x + right_xy.x * w_bot_r, p.y + right_xy.y * w_bot_r, bottom_z)))

        # Crisp scalloped white snow blanket weaving organically over the slate-lavender floor
        if bm_snow_mat is not None and not arid:
            drift_off = math.sin(i * 0.62 + seed) * (1.85 * jit_scale)
            sw_l = max(2.2, w_eff * (0.58 + 0.14 * math.sin(i * 0.8 + seed)))
            sw_r = max(2.2, w_eff * (0.58 + 0.14 * math.cos(i * 0.7 - seed)))
            s_l.append(bm_snow_mat.verts.new(p + right_xy * (drift_off - sw_l) + Vector((0, 0, 0.026))))
            s_r.append(bm_snow_mat.verts.new(p + right_xy * (drift_off + sw_r) + Vector((0, 0, 0.026))))

        # Folded Snow Flaps scattered naturally across clearing
        if bm_flaps is not None and not arid and (i % 2 == 0) and (0 < i < n - 1):
            for _ in range(2):
                if rng.random() < 0.75:
                    off_r = rng.uniform(-w_eff * 0.72, w_eff * 0.72)
                    fp = p + right_xy * off_r + Vector((0, 0, 0.028))
                    add_folded_snow_flap(bm_flaps, fp, scale=rng.uniform(0.75, 1.3), yaw=rng.uniform(0, math.tau))

        # Wide slanted faceted rock slabs + deep buttress ledges along cliff rim (hug even narrow chokes!)
        if flank_rocks and bm_rocks is not None and (i % 3 == 1) and (0 < i < n - 1):
            yaw_base = math.atan2(fwd_xy.y, fwd_xy.x)
            for sgn in (-1.0, 1.0):
                dist_1 = w_eff + rng.uniform(0.6, 2.2)
                pos_1 = p + right_xy * (sgn * dist_1) + Vector((0, 0, rng.uniform(0.35, 1.35)))
                if excess_to_any_walkway(pos_1.x, pos_1.y) >= 0.4:
                    add_asymmetric_rock_ledge(
                        bm_rocks, pos_1,
                        (rng.uniform(5.2, 8.8), rng.uniform(5.6, 9.4), rng.uniform(10.0, 16.0)),
                        yaw=yaw_base + rng.uniform(-0.5, 0.5),
                        tilt=(rng.uniform(-0.14, 0.14), rng.uniform(-0.14, 0.14)),
                        snow_cap=(not arid), seed=seed * 31 + i * 7 + int(sgn + 2)
                    )
                if i % 6 == 1:
                    dist_2 = w_eff + rng.uniform(3.4, 5.8)
                    pos_2 = p + right_xy * (sgn * dist_2) + Vector((0, 0, rng.uniform(-4.5, -2.0)))
                    if excess_to_any_walkway(pos_2.x, pos_2.y) >= 2.2:
                        add_asymmetric_rock_ledge(
                            bm_rocks, pos_2,
                            (rng.uniform(8.5, 12.5), rng.uniform(8.5, 12.5), rng.uniform(22.0, 30.0)),
                            yaw=yaw_base + rng.uniform(-0.6, 0.6),
                            tilt=(rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12)),
                            snow_cap=(not arid), seed=seed * 53 + i * 11 + int(sgn + 3)
                        )

        # Signature Olive-Moss Reed Pockets tucked along clearing edges (never over Reunion SnowKeep carpet at Z=70!)
        if add_moss_pockets and bm_moss is not None and not arid and (i % 4 == 2) and (1 < i < n - 2):
            sgn = 1.0 if ((i + seed) % 2 == 0) else -1.0
            m_pos = p + right_xy * (sgn * rng.uniform(w_eff * 0.36, w_eff * 0.62))
            if not (abs(m_pos.x) < 6.0 and 54.0 <= m_pos.y <= 74.0):
                add_moss_reed_island(
                    bm_moss, m_pos,
                    rx=rng.uniform(2.6, 4.2), ry=rng.uniform(1.8, 2.8),
                    yaw=rng.uniform(0, math.tau), reed_count=rng.randint(18, 26),
                    seed=seed * 19 + i
                )

    for i in range(n - 1):
        bm_deck.faces.new((l_top[i], r_top[i], r_top[i + 1], l_top[i + 1])).material_index = snow_mat_idx if not arid else base_mat
        bm_deck.faces.new((l_mid[i], l_top[i], l_top[i + 1], l_mid[i + 1])).material_index = base_mat
        bm_deck.faces.new((l_bot[i], l_mid[i], l_mid[i + 1], l_bot[i + 1])).material_index = 4 if not arid else base_mat
        bm_deck.faces.new((r_top[i], r_mid[i], r_mid[i + 1], r_top[i + 1])).material_index = base_mat
        bm_deck.faces.new((r_mid[i], r_bot[i], r_bot[i + 1], r_mid[i + 1])).material_index = 4 if not arid else base_mat
        if bm_snow_mat is not None and not arid:
            bm_snow_mat.faces.new((s_l[i], s_r[i], s_r[i + 1], s_l[i + 1])).material_index = 0

    for end_idx, rev in ((0, False), (-1, True)):
        v1 = (l_mid[end_idx], l_top[end_idx], r_top[end_idx], r_mid[end_idx])
        v2 = (l_bot[end_idx], l_mid[end_idx], r_mid[end_idx], r_bot[end_idx])
        bm_deck.faces.new(tuple(reversed(v1)) if rev else v1).material_index = base_mat
        bm_deck.faces.new(tuple(reversed(v2)) if rev else v2).material_index = 4 if not arid else base_mat


def add_forest_plaza(bm_deck, bm_rocks, bm_moss, center_xyz, rx=12.0, ry=11.0, bottom_z=-38.0, segs=16, top_mat=0, side_mat=3, seed=1, bm_ice=None, add_ice=False, add_moss=False):
    rng = random.Random(seed)
    cx, cy, cz = center_xyz
    ring_t, ring_m, ring_b = [], [], []
    ctr = bm_deck.verts.new((cx, cy, cz))
    for i in range(segs):
        a = (2.0 * math.pi * i) / segs
        wob = 1.0 + rng.uniform(-0.08, 0.08)
        px, py = math.cos(a) * rx * wob, math.sin(a) * ry * wob
        ring_t.append(bm_deck.verts.new((cx + px, cy + py, cz)))
        ring_m.append(bm_deck.verts.new((cx + px * 1.32, cy + py * 1.32, cz - 6.0)))
        ring_b.append(bm_deck.verts.new((cx + px * 2.10, cy + py * 2.10, bottom_z)))
    for i in range(segs):
        ni = (i + 1) % segs
        bm_deck.faces.new((ctr, ring_t[i], ring_t[ni])).material_index = top_mat
        bm_deck.faces.new((ring_m[i], ring_t[i], ring_t[ni], ring_m[ni])).material_index = side_mat
        bm_deck.faces.new((ring_b[i], ring_m[i], ring_m[ni], ring_b[ni])).material_index = 4 if side_mat == 3 else side_mat

    if add_ice and bm_ice is not None:
        ictr = bm_ice.verts.new((cx, cy, cz + 0.025))
        ir = [bm_ice.verts.new((cx + math.cos(2 * math.pi * k / 10) * (rx * 0.42), cy + math.sin(2 * math.pi * k / 10) * (ry * 0.42), cz + 0.025)) for k in range(10)]
        for k in range(10):
            bm_ice.faces.new((ictr, ir[k], ir[(k + 1) % 10])).material_index = 0

    if add_moss and bm_moss is not None:
        add_moss_reed_island(bm_moss, (cx + rx * 0.48, cy - ry * 0.25, cz), rx=3.2, ry=2.2, yaw=0.4, reed_count=20, seed=seed + 9)


def add_coaster_track_mesh(col_land, col_props, mats, name, pts_xyz, half_w=4.4, mat_rail=None, add_pylons=True):
    bm = bmesh.new()
    vec_pts = [Vector(p) for p in pts_xyz]
    samples = []
    for idx in range(len(vec_pts) - 1):
        p0, p1, p2, p3 = vec_pts[max(0, idx - 1)], vec_pts[idx], vec_pts[idx + 1], vec_pts[min(len(vec_pts) - 1, idx + 2)]
        for s in range(12):
            samples.append(catmull_rom(p0, p1, p2, p3, s / 12.0))
    samples.append(vec_pts[-1])

    lt_v, rt_v, lb_v, rb_v = [], [], [], []
    for i, p in enumerate(samples):
        fwd = (samples[1] - samples[0]) if i == 0 else ((samples[-1] - samples[-2]) if i == len(samples) - 1 else (samples[i + 1] - samples[i - 1]))
        fwd = fwd.normalized() if fwd.length > 1e-4 else Vector((0, 1, 0))
        right = fwd.cross(Vector((0, 0, 1)))
        right = right.normalized() if right.length > 1e-4 else Vector((1, 0, 0))
        lt, rt = p - right * half_w, p + right * half_w
        lt_v.append(bm.verts.new(lt))
        rt_v.append(bm.verts.new(rt))
        lb_v.append(bm.verts.new(lt + Vector((0, 0, -0.35))))
        rb_v.append(bm.verts.new(rt + Vector((0, 0, -0.35))))

    for i in range(len(samples) - 1):
        bm.faces.new((lt_v[i], rt_v[i], rt_v[i + 1], lt_v[i + 1])).material_index = 0
        bm.faces.new((lb_v[i], lt_v[i], lt_v[i + 1], lb_v[i + 1])).material_index = 1
        bm.faces.new((rt_v[i], rb_v[i], rb_v[i + 1], rt_v[i + 1])).material_index = 1
        bm.faces.new((rb_v[i], lb_v[i], lb_v[i + 1], rb_v[i + 1])).material_index = 1
    obj = finalize_mesh(bm, name, [mat_rail or mats["track_ref"], mats["indigo_cliff"]], col_land)

    if add_pylons:
        bm_py = bmesh.new()
        for i in range(4, len(samples) - 4, 7):
            p = samples[i]
            if p.z > -30.0:
                h = p.z - (-34.0)
                add_cylinder(bm_py, (p.x, p.y, -34.0 + h * 0.5 - 0.15), 1.35, 0.65, h - 0.30, segs=6, mat_idx=0)
                add_box(bm_py, (p.x, p.y, p.z - 0.80), (half_w * 2.05, 1.05, 0.44), mat_idx=1)
        if len(bm_py.verts) > 0:
            finalize_mesh(bm_py, f"{name}_Pylons", [mats["indigo_cliff"], mats["winter_wood"]], col_props)
    return obj


# ==============================================================================
# SIGNATURE TEARAWAY FOREST ASSETS (MATCHING 5 GAMEPLAY SCREENSHOTS)
# ==============================================================================

def build_tall_birch_tree(col, mats, name="Ch2_TallBirch_Tree", location=(0, 0, 0), height=17.5, yaw=0.0):
    """Tearaway Image #5 towering pale birch paper trunk stretching high above gameplay framing."""
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, height * 0.5), 0.46, 0.22, height, segs=7, mat_idx=0)
    # Dark bark slit notches & high snowy side branches
    for bz, ang in ((height * 0.28, 0.2), (height * 0.48, 2.4), (height * 0.68, -1.2)):
        add_box(bm, (math.cos(ang) * 0.32, math.sin(ang) * 0.32, bz), (0.36, 0.18, 0.24), mat_idx=1, rot_euler=(0, 0, ang))
    for bz, rot in ((height * 0.72, (0.35, -0.6, 0.2)), (height * 0.84, (-0.30, 0.65, -0.4))):
        add_box(bm, (0, 0, bz), (3.2, 0.20, 0.24), mat_idx=0, taper_top=0.5, rot_euler=rot)
    finalize_mesh(bm, f"{name}_Mesh", [mats["birch_bark"], mats["indigo_cliff"]], col, parent=root)
    return root


def build_snow_pine_tree(col, mats, name="Ch2_SnowPine_Tree", location=(0, 0, 0), height=9.6):
    """Layered paper fan pine tree capped in crisp white snow (Images #1, #3, #4, #5)."""
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, height * 0.42), 0.44, 0.22, height * 0.84, segs=7, mat_idx=0)
    tiers = [
        (height * 0.38, 2.9, 2.1),
        (height * 0.56, 2.4, 1.9),
        (height * 0.73, 1.8, 1.7),
        (height * 0.89, 1.1, 1.4),
    ]
    for tz, r, th in tiers:
        add_cylinder(bm, (0, 0, tz), r, 0.18, th, segs=8, mat_idx=1)
        add_cylinder(bm, (0, 0, tz + 0.18), r * 0.95, 0.08, th * 0.92, segs=8, mat_idx=2)
    finalize_mesh(bm, f"{name}_Mesh", [mats["dark_branch"], mats["pine_needle"], mats["snow_white"]], col, parent=root)
    return root


def build_bare_silhouette_tree(col, mats, name="Ch2_BareSilhouette_Tree", location=(0, 0, 0), height=9.0, yaw=0.0):
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    add_box(bm, (0, 0, height * 0.46), (0.62, 0.30, height * 0.92), mat_idx=0, taper_top=0.45)
    for pos, sz, rot in [
        ((0.92, 0.0, height * 0.56), (2.2, 0.22, 0.32), (0, -0.52, 0)),
        ((-0.98, 0.0, height * 0.64), (2.4, 0.22, 0.32), (0, 0.48, 0)),
        ((0.55, 0.38, height * 0.78), (1.7, 0.20, 0.24), (0.25, -0.70, 0.35)),
        ((-0.55, -0.32, height * 0.82), (1.6, 0.20, 0.24), (-0.20, 0.68, -0.30)),
    ]:
        add_box(bm, pos, sz, mat_idx=0, taper_top=0.55, rot_euler=rot)
    finalize_mesh(bm, f"{name}_Mesh", [mats["silhouette_bark"]], col, parent=root)
    return root


def build_giant_scroll_wave(col, mats, name="Ch2_GiantScrollWave", location=(0, 0, 0), yaw=0.0, scale=1.0):
    """Tearaway Image #3 right: Dramatic curled white snowdrift crest with spiral interior & cutout slots!"""
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    # Grounded indigo backing base wedge + dramatic sweeping paper curl overhead
    add_box(bm, (-1.8 * scale, 0, 1.4 * scale), (5.2 * scale, 4.4 * scale, 2.8 * scale), mat_idx=0, taper_top=0.65, rot_euler=(0, -0.22, 0))
    add_box(bm, (-0.4 * scale, 0, 2.8 * scale), (4.6 * scale, 4.2 * scale, 0.42 * scale), mat_idx=1, rot_euler=(0, 0.32, 0))
    add_cylinder(bm, (1.9 * scale, 0, 2.5 * scale), 1.95 * scale, 1.95 * scale, 4.2 * scale, segs=14, mat_idx=1, rot_euler=(math.pi * 0.5, 0, 0))
    add_cylinder(bm, (1.9 * scale, 0, 2.5 * scale), 1.25 * scale, 1.25 * scale, 4.35 * scale, segs=12, mat_idx=0, rot_euler=(math.pi * 0.5, 0, 0))
    finalize_mesh(bm, f"{name}_Mesh", [mats["indigo_cliff"], mats["snow_white"]], col, parent=root)
    return root


def build_origami_stag(col, mats, name="Ch2_OrigamiStag", location=(0, 0, 0), yaw=0.0, scale=1.15):
    """Tearaway Image #5 iconic patterned origami reindeer/stag standing in olive-moss forest clearings!"""
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    s = scale
    # Geometric plum body + chevron stripe
    add_box(bm, (0, 0, 1.55 * s), (2.1 * s, 0.85 * s, 1.05 * s), mat_idx=0, taper_top=0.88)
    add_box(bm, (0, 0, 2.12 * s), (1.8 * s, 0.72 * s, 0.14 * s), mat_idx=1)  # White snow saddle accent
    # 4 legs
    for lx, ly in ((-0.75, -0.28), (-0.75, 0.28), (0.75, -0.28), (0.75, 0.28)):
        add_box(bm, (lx * s, ly * s, 0.62 * s), (0.20 * s, 0.20 * s, 1.25 * s), mat_idx=2)
    # Neck + angular head + antlers
    add_box(bm, (0.95 * s, 0, 2.35 * s), (0.55 * s, 0.48 * s, 1.15 * s), mat_idx=0, rot_euler=(0, 0.35, 0))
    add_box(bm, (1.35 * s, 0, 2.85 * s), (0.95 * s, 0.52 * s, 0.52 * s), mat_idx=0, taper_top=0.65)
    for ay in (-0.28, 0.28):
        add_box(bm, (1.05 * s, ay * s, 3.45 * s), (0.14 * s, 0.12 * s, 1.05 * s), mat_idx=3, rot_euler=(ay * 0.6, -0.32, 0))
        add_box(bm, (0.85 * s, ay * s * 1.4, 3.72 * s), (0.55 * s, 0.10 * s, 0.12 * s), mat_idx=3, rot_euler=(0, 0.35, 0))
    finalize_mesh(bm, f"{name}_Mesh", [mats["plum_banner"], mats["snow_white"], mats["deep_indigo"], mats["reed_tan"]], col, parent=root)
    return root


def build_crystal_star_flower(col, mats, name="Ch2_CrystalStarFlower", location=(0, 0, 0), rot=(1.35, 0.0, 0.2), scale=1.0):
    """Tearaway Image #3 glowing 5-petal origami violet flower mounted on rocky forest walls."""
    root = create_empty(name, col, location=location, rotation=rot)
    bm = bmesh.new()
    for k in range(5):
        ang = (2.0 * math.pi * k) / 5.0
        px, py = math.cos(ang) * 0.95 * scale, math.sin(ang) * 0.95 * scale
        add_box(bm, (px, py, 0), (1.35 * scale, 0.62 * scale, 0.18 * scale), mat_idx=0, taper_top=0.55, rot_euler=(0, 0, ang))
        add_box(bm, (px * 1.05, py * 1.05, 0.10 * scale), (0.90 * scale, 0.36 * scale, 0.08 * scale), mat_idx=1, rot_euler=(0, 0, ang))
    add_cylinder(bm, (0, 0, 0.06 * scale), 0.38 * scale, 0.38 * scale, 0.22 * scale, segs=6, mat_idx=1)
    finalize_mesh(bm, f"{name}_Mesh", [mats["plum_banner"], mats["violet_glow"]], col, parent=root)
    return root


def build_mountain_monolith(col, mats, name="Ch2_MountainMonolith", location=(0, 0, 0), height=32.0, radius=7.5, yaw=0.0):
    """Tearaway Image #4/#5 towering faceted angular rock mountain wearing a stepped white paper snow mantle!"""
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    # Stacked tapered octagonal mountain tiers instead of cylinder+whiskers
    add_cylinder(bm, (0, 0, height * 0.35), radius, radius * 0.62, height * 0.70, segs=6, mat_idx=0)
    add_cylinder(bm, (radius * 0.12, -radius * 0.08, height * 0.68), radius * 0.66, radius * 0.25, height * 0.42, segs=5, mat_idx=0)
    # Jagged folded white snow cap resting naturally atop peak
    add_cylinder(bm, (radius * 0.12, -radius * 0.08, height * 0.84), radius * 0.44, 0.25, height * 0.18, segs=5, mat_idx=1)
    add_box(bm, (radius * 0.25, 0.1, height * 0.52), (radius * 0.75, radius * 0.55, height * 0.22), mat_idx=1, taper_top=0.65, rot_euler=(0.15, 0.22, 0.4))
    finalize_mesh(bm, f"{name}_Mesh", [mats["indigo_cliff"], mats["snow_white"], mats["silhouette_bark"]], col, parent=root)
    return root


def build_star_checkpoint_pad(col, mats, name="Ch2_StarCheckpointPad", location=(0, 0, 0)):
    """Tearaway Image #1 perforated paper stamp pad with central crimson star."""
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.02), (4.6, 4.6, 0.06), mat_idx=0)
    add_box(bm, (0, 0, 0.05), (3.6, 3.6, 0.04), mat_idx=1)
    for k in range(5):
        ang = (2.0 * math.pi * k) / 5.0
        add_box(bm, (math.cos(ang) * 0.55, math.sin(ang) * 0.55, 0.08), (1.35, 0.52, 0.04), mat_idx=2, rot_euler=(0, 0, ang))
    finalize_mesh(bm, f"{name}_Mesh", [mats["snow_white"], mats["chevron_gold"], mats["crimson_cloth"]], col, parent=root)
    return root


def build_reunion_snow_keep(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_Reunion_SnowKeep", col, location=location)
    bm = bmesh.new()
    for sx in (-6.2, 6.2):
        add_box(bm, (sx, 0, 3.2), (3.6, 3.2, 6.4), mat_idx=0, taper_top=0.86)
        add_box(bm, (sx, 0, 6.55), (3.4, 3.0, 0.42), mat_idx=1)
        add_box(bm, (sx, -1.56, 3.6), (1.3, 0.14, 2.8), mat_idx=2)
        add_box(bm, (sx, -1.62, 4.1), (0.85, 0.10, 0.85), mat_idx=3, rot_euler=(0, math.radians(45), 0))
    add_box(bm, (0, 0, 6.9), (15.6, 3.2, 1.8), mat_idx=4, taper_top=0.92)
    add_box(bm, (0, 0, 7.95), (15.2, 3.0, 0.45), mat_idx=1)
    for tx, tz in ((-3.2, 7.0), (0.0, 6.6), (3.2, 7.0), (-1.6, 5.8), (1.6, 5.8)):
        add_cylinder(bm, (tx, -1.66, tz), 0.72, 0.05, 0.16, segs=3, mat_idx=1, rot_euler=(-math.pi * 0.5, 0, math.pi))
    add_box(bm, (0, -5.8, 0.05), (4.6, 11.4, 0.08), mat_idx=5)
    for k in range(4):
        add_box(bm, (0, -2.2 - k * 2.4, 0.10), (3.4, 1.1, 0.06), mat_idx=3)
    add_cylinder(bm, (0, -11.5, 0.34), 0.36, 0.36, 4.6, segs=10, mat_idx=5, rot_euler=(0, math.pi * 0.5, 0))
    finalize_mesh(bm, "Ch2_Reunion_SnowKeep_Mesh", [mats["indigo_cliff"], mats["snow_white"], mats["plum_banner"], mats["chevron_gold"], mats["lavender_mist"], mats["crimson_cloth"]], col, parent=root)
    return root


def build_woven_lantern(col, mats, name="Ch2_WovenLantern", location=(0, 0, 0), spawn_light=False):
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    # Grounded inside a cozy olive-moss pocket just like Reference Image #2!
    add_cylinder(bm, (0, 0, 0.04), 1.65, 1.55, 0.08, segs=9, mat_idx=4)
    add_cylinder(bm, (0, 0, 0.25), 0.85, 0.65, 0.50, segs=7, mat_idx=0)
    add_cylinder(bm, (0, 0, 1.85), 0.42, 0.38, 2.40, segs=8, mat_idx=1)
    for i in range(5):
        ang = (2.0 * math.pi * i) / 5.0
        bx, by = math.cos(ang) * 0.62, math.sin(ang) * 0.62
        add_box(bm, (bx, by, 1.95), (0.16, 0.16, 3.2), mat_idx=2, rot_euler=(0.18 * math.cos(ang), 0.18 * math.sin(ang), ang + 0.35))
        add_box(bm, (bx * 1.15, by * 1.15, 3.55), (0.14, 0.55, 0.14), mat_idx=2, rot_euler=(0.35, 0, ang))
    add_box(bm, (0, 0, 3.65), (0.72, 0.72, 0.14), mat_idx=3)
    finalize_mesh(bm, f"{name}_Mesh", [mats["indigo_cliff"], mats["lantern_amber"], mats["dark_branch"], mats["snow_white"], mats["olive_moss"]], col, parent=root)

    if spawn_light:
        ld = bpy.data.lights.new(name=f"{name}_WarmGlow", type='POINT')
        ld.energy = 280.0
        ld.color = (1.0, 0.65, 0.24)
        ld.shadow_soft_size = 1.2
        ld.use_shadow = False
        lo = bpy.data.objects.new(name=f"{name}_WarmGlow", object_data=ld)
        lo.location = (location[0], location[1], location[2] + 2.1)
        link_to_collection(lo, col)
    return root


def build_scroll_cloud(col, mats, name="Ch2_ScrollCloud", location=(0, 0, 34), scale=1.0, yaw=0.0):
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.6 * scale), (9.5 * scale, 1.4 * scale, 3.2 * scale), mat_idx=0, taper_top=0.72)
    add_box(bm, (-2.2 * scale, 0.2 * scale, 1.9 * scale), (4.6 * scale, 1.2 * scale, 2.2 * scale), mat_idx=0, taper_top=0.60)
    add_box(bm, (2.4 * scale, -0.2 * scale, 1.6 * scale), (4.0 * scale, 1.2 * scale, 1.8 * scale), mat_idx=0, taper_top=0.62)
    for sx, r in ((-4.6, 1.75), (4.6, 1.55), (-1.4, 1.25)):
        add_cylinder(bm, (sx * scale, 0, -0.3 * scale), r * scale, r * scale, 2.4 * scale, segs=12, mat_idx=0, rot_euler=(math.pi * 0.5, 0, 0))
        add_cylinder(bm, (sx * scale, 0, -0.3 * scale), r * 0.58 * scale, r * 0.58 * scale, 2.52 * scale, segs=10, mat_idx=1, rot_euler=(math.pi * 0.5, 0, 0))
    finalize_mesh(bm, f"{name}_Mesh", [mats["scroll_cloud"], mats["cloud_core"]], col, parent=root)
    return root


def build_cutout_snowflake(col, mats, name="Ch2_CutoutSnowflake", location=(0, 0, 10), scale=1.0, rot=(1.1, 0.2, 0.4)):
    root = create_empty(name, col, location=location, rotation=rot)
    bm = bmesh.new()
    for k in range(4):
        ang = k * (math.pi * 0.25)
        add_box(bm, (0, 0, 0), (3.8 * scale, 0.42 * scale, 0.12 * scale), mat_idx=0, rot_euler=(0, 0, ang))
        ca, sa = math.cos(ang), math.sin(ang)
        add_box(bm, (ca * 1.1 * scale, sa * 1.1 * scale, 0), (0.30 * scale, 0.92 * scale, 0.12 * scale), mat_idx=0, rot_euler=(0, 0, ang))
    add_cylinder(bm, (0, 0, 0), 0.55 * scale, 0.55 * scale, 0.14 * scale, segs=8, mat_idx=0)
    finalize_mesh(bm, f"{name}_Mesh", [mats["snow_white"]], col, parent=root)
    return root


def build_accordion_ramp(col, mats, name="Ch2_AccordionRamp", location=(0, 0, 0), yaw=0.0, length=8.5, height=2.2):
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    folds = 9
    for i in range(folds):
        t0, t1 = i / float(folds), (i + 1) / float(folds)
        x0, x1 = (t0 - 0.5) * length, (t1 - 0.5) * length
        z0, z1 = t0 * height, t1 * height
        xm, zm = (x0 + x1) * 0.5, (z0 + z1) * 0.5
        seg_len = math.hypot(x1 - x0, z1 - z0)
        pitch = -math.atan2(z1 - z0, x1 - x0)
        add_box(bm, (xm, 0, zm), (seg_len + 0.12, 4.4, 0.22), mat_idx=0 if i % 2 == 0 else 1, rot_euler=(0, pitch, 0))
    add_box(bm, (0, -2.25, height * 0.35), (length, 0.22, height + 0.9), mat_idx=2)
    add_box(bm, (0, 2.25, height * 0.35), (length, 0.22, height + 0.9), mat_idx=2)
    finalize_mesh(bm, f"{name}_Mesh", [mats["snow_white"], mats["snow_soft"], mats["indigo_cliff"]], col, parent=root)
    return root


def build_wind_ribbon_arch(col, mats, name="Ch2_WindRibbon", location=(0, 0, 0), yaw=0.0, span=14.0):
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    segs = 14
    for i in range(segs):
        t = i / float(segs)
        x = (t - 0.5) * span
        y = math.sin(t * math.pi * 2.0) * 1.4
        z = math.sin(t * math.pi) * 2.8 + 1.2
        add_box(bm, (x, y, z), (span / segs * 1.15, 0.55, 0.10), mat_idx=0, rot_euler=(0.35 * math.cos(t * math.pi * 2.0), -0.3 * math.cos(t * math.pi), 0.25))
    finalize_mesh(bm, f"{name}_Mesh", [mats["violet_wind"]], col, parent=root)
    return root


def build_winter_fence(col, mats, name="Ch2_WinterFence", location=(0, 0, 0), yaw=0.0):
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    for sx in (-1.8, 0.0, 1.8):
        add_box(bm, (sx, 0, 0.65), (0.24, 0.24, 1.30), mat_idx=0)
        add_box(bm, (sx, 0, 1.34), (0.30, 0.30, 0.10), mat_idx=1)
    add_box(bm, (0, 0, 0.92), (4.2, 0.14, 0.22), mat_idx=0)
    add_box(bm, (0, 0, 0.52), (4.2, 0.14, 0.22), mat_idx=0)
    add_box(bm, (0, 0, 1.06), (4.0, 0.16, 0.07), mat_idx=1)
    finalize_mesh(bm, f"{name}_Mesh", [mats["winter_wood"], mats["snow_white"]], col, parent=root)
    return root


def build_buoy_trampoline(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_Buoy_Trampoline", col, location=location)
    bm_rim = bmesh.new()
    add_cylinder(bm_rim, (0, 0, 0.15), 2.0, 1.85, 0.30, segs=12, mat_idx=0)
    add_cylinder(bm_rim, (0, 0, 0.32), 1.68, 1.68, 0.10, segs=12, mat_idx=1)
    for dx, dy in [(-1.35, -1.35), (1.35, -1.35), (1.35, 1.35), (-1.35, 1.35)]:
        add_box(bm_rim, (dx, dy, 0.44), (0.30, 0.30, 0.88), mat_idx=1)
    finalize_mesh(bm_rim, "Ch2_Buoy_Trampoline_BaseRim", [mats["winter_wood"], mats["indigo_cliff"]], col, parent=root)

    bm_spr = bmesh.new()
    for iz, r in enumerate([0.96, 0.80, 0.96]):
        add_cylinder(bm_spr, (0, 0, 0.36 + iz * 0.19), r, r * 0.94, 0.15, segs=10, mat_idx=0)
    finalize_mesh(bm_spr, "Ch2_Buoy_Trampoline_AccordionSpring", [mats["rope"]], col, parent=root)

    bm_drum = bmesh.new()
    segs = 14
    outer_r, inner_r = 1.72, 1.10
    ring_bot, ring_mid_in, ring_mid_out, ring_top = [], [], [], []
    for i in range(segs):
        a = 2.0 * math.pi * i / segs
        ca, sa = math.cos(a), math.sin(a)
        ring_bot.append(bm_drum.verts.new((ca * (outer_r - 0.18), sa * (outer_r - 0.18), 0.78)))
        ring_mid_out.append(bm_drum.verts.new((ca * outer_r, sa * outer_r, 0.98)))
        ring_top.append(bm_drum.verts.new((ca * (outer_r - 0.18), sa * (outer_r - 0.18), 1.18)))
        ring_mid_in.append(bm_drum.verts.new((ca * inner_r, sa * inner_r, 0.98)))
    for i in range(segs):
        ni = (i + 1) % segs
        m = 0 if (i % 2 == 0) else 1
        for quad in [
            (ring_bot[i], ring_mid_out[i], ring_mid_out[ni], ring_bot[ni]),
            (ring_mid_out[i], ring_top[i], ring_top[ni], ring_mid_out[ni]),
            (ring_top[i], ring_mid_in[i], ring_mid_in[ni], ring_top[ni]),
            (ring_mid_in[i], ring_bot[i], ring_bot[ni], ring_mid_in[ni]),
        ]:
            bm_drum.faces.new(quad).material_index = m
    add_cylinder(bm_drum, (0, 0, 0.98), inner_r + 0.06, inner_r + 0.06, 0.14, segs=12, mat_idx=2)
    finalize_mesh(bm_drum, "Ch2_Buoy_Trampoline_Drum", [mats["crimson_cloth"], mats["snow_white"], mats["ice_cyan"]], col, parent=root)
    return root


def build_coral_wind_geyser(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_Coral_WindGeyser", col, location=location)
    bm_base = bmesh.new()
    add_cylinder(bm_base, (0, 0, 0.48), 2.35, 1.65, 0.96, segs=10, mat_idx=0)
    add_cylinder(bm_base, (0, 0, 0.76), 1.25, 1.02, 0.56, segs=10, mat_idx=1)
    for i in range(6):
        a = (2.0 * math.pi * i) / 6.0
        add_cylinder(bm_base, (math.cos(a) * 1.52, math.sin(a) * 1.52, 0.98), 0.38, 0.14, 1.25, segs=6, mat_idx=2 if i % 2 == 0 else 1, rot_euler=(math.sin(a) * 0.25, -math.cos(a) * 0.25, 0))
    finalize_mesh(bm_base, "Ch2_Coral_WindGeyser_Well", [mats["indigo_cliff"], mats["cyan_glow"], mats["snow_white"]], col, parent=root)
    bm_ring = bmesh.new()
    for iz in range(2):
        add_cylinder(bm_ring, (0, 0, 1.48 + iz * 1.15), 1.20 + iz * 0.26, (1.20 + iz * 0.26) * 0.92, 0.16, segs=12, mat_idx=0)
    finalize_mesh(bm_ring, "Ch2_Coral_WindGeyser_AirRings", [mats["violet_wind"]], col, parent=root)
    return root


def build_waterwheel_seesaw(col, mats, location=(0, 0, 0), rotation=(0, 0, 0)):
    root = create_empty("Ch2_Waterwheel_Seesaw", col, location=location, rotation=rotation)
    bm_pil = bmesh.new()
    for sy in (-1.95, 1.95):
        add_box(bm_pil, (0, sy, -2.55), (1.15, 0.85, 7.20), mat_idx=0, taper_top=0.78)
        add_box(bm_pil, (0, sy, 1.12), (0.95, 0.72, 0.28), mat_idx=1)
    add_cylinder(bm_pil, (0, 0, 1.25), 0.24, 0.24, 5.2, segs=8, mat_idx=1, rot_euler=(math.pi * 0.5, 0, 0))
    finalize_mesh(bm_pil, "Ch2_Waterwheel_Seesaw_Pillar", [mats["indigo_cliff"], mats["dark_branch"]], col, parent=root)

    bm_plank = bmesh.new()
    add_box(bm_plank, (0, 0, 1.48), (12.0, 3.1, 0.34), mat_idx=0)
    for x in [-5.0, -3.2, -1.6, 0.0, 1.6, 3.2, 5.0]:
        add_box(bm_plank, (x, 0, 1.68), (0.30, 3.16, 0.10), mat_idx=1)
    add_cylinder(bm_plank, (0, 2.55, 0.65), 2.35, 2.35, 0.26, segs=12, mat_idx=2, rot_euler=(math.pi * 0.5, 0, 0))
    for i in range(10):
        a = (2.0 * math.pi * i) / 10.0
        add_box(bm_plank, (math.cos(a) * 2.35, 2.55, 0.65 + math.sin(a) * 2.35), (0.20, 0.78, 0.68), mat_idx=3, rot_euler=(0, -a, 0))
    finalize_mesh(bm_plank, "Ch2_Waterwheel_Seesaw_Deck", [mats["winter_wood"], mats["snow_white"], mats["dark_branch"], mats["rope"]], col, parent=root)
    return root


def build_river_raft(col, mats, location=(0, 0, 0), rotation=(0, 0, 0)):
    root = create_empty("Ch2_River_Raft", col, location=location, rotation=rotation)
    bm = bmesh.new()
    for i in range(-2, 3):
        add_cylinder(bm, (i * 0.78, 0, 0.28), 0.34, 0.34, 5.6, segs=8, mat_idx=0, rot_euler=(math.pi * 0.5, 0, 0))
    for y in [-2.0, 2.0]:
        add_box(bm, (0, y, 0.50), (4.2, 0.34, 0.24), mat_idx=1)
        add_box(bm, (0, y, 0.66), (4.3, 0.16, 0.12), mat_idx=2)
    add_box(bm, (-1.6, 2.2, 1.25), (0.24, 0.24, 1.7), mat_idx=1)
    add_box(bm, (-1.6, 2.2, 2.15), (0.44, 0.44, 0.50), mat_idx=3)
    finalize_mesh(bm, "Ch2_River_Raft_Mesh", [mats["winter_wood"], mats["dark_branch"], mats["snow_white"], mats["lantern_amber"]], col, parent=root)
    return root


def build_pearl_orb_and_socket(col, mats, orb_loc=(0, 0, 0), sock_loc=(6, 0, 0)):
    orb_root = create_empty("Ch2_Pearl_Orb", col, location=orb_loc)
    bm_o = bmesh.new()
    bmesh.ops.create_icosphere(bm_o, subdivisions=2, radius=0.95, matrix=Matrix.Translation((0, 0, 0.95)))
    for f in bm_o.faces:
        f.material_index = 0
    add_cylinder(bm_o, (0, 0, 0.95), 1.08, 1.08, 0.16, segs=12, mat_idx=1)
    finalize_mesh(bm_o, "Ch2_Pearl_Orb_Mesh", [mats["lantern_amber"], mats["dark_branch"]], col, parent=orb_root)

    sock_root = create_empty("Ch2_Coral_Socket", col, location=sock_loc)
    bm_s = bmesh.new()
    add_cylinder(bm_s, (0, 0, 0.35), 2.0, 1.62, 0.70, segs=10, mat_idx=0)
    for i in range(6):
        a = (2.0 * math.pi * i) / 6.0
        add_cylinder(bm_s, (math.cos(a) * 1.42, math.sin(a) * 1.42, 0.88), 0.36, 0.18, 0.95, segs=6, mat_idx=1)
    add_cylinder(bm_s, (0, 0, 0.72), 1.08, 1.08, 0.08, segs=10, mat_idx=2)
    finalize_mesh(bm_s, "Ch2_Coral_Socket_Mesh", [mats["indigo_cliff"], mats["snow_white"], mats["cyan_glow"]], col, parent=sock_root)
    return orb_root, sock_root


def build_coastal_station_arch(col, mats, name="Ch2_Coastal_StationDeck", location=(0, 0, 0)):
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    for sx in [-7.8, 7.8]:
        add_box(bm, (sx, 0, 3.0), (1.5, 1.5, 6.0), mat_idx=0)
        add_box(bm, (sx, 0, 0.5), (2.1, 2.1, 1.0), mat_idx=1)
    add_box(bm, (0, 0, 6.2), (17.8, 2.0, 1.20), mat_idx=2)
    add_box(bm, (0, 0, 7.05), (17.4, 2.1, 0.42), mat_idx=3)
    for sx in [-4.5, 4.5]:
        add_box(bm, (sx, 0, 5.2), (0.65, 0.65, 0.72), mat_idx=4)
    finalize_mesh(bm, f"{name}_Mesh", [mats["winter_wood"], mats["indigo_cliff"], mats["plum_banner"], mats["snow_white"], mats["lantern_amber"]], col, parent=root)
    return root


def build_skydrop_parachute_prop(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_SkyDrop_ParachuteProp", col, location=location)
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.65), (2.2, 1.6, 1.3), mat_idx=0)
    add_box(bm, (0, 0, 1.35), (2.4, 1.8, 0.18), mat_idx=1)
    add_box(bm, (2.2, 0.2, 0.35), (2.6, 2.2, 0.55), mat_idx=2, taper_top=0.65, rot_euler=(0.15, -0.22, 0.4))
    add_box(bm, (2.8, 0.3, 0.55), (1.6, 1.4, 0.45), mat_idx=3, taper_top=0.55, rot_euler=(0.10, -0.18, 0.4))
    finalize_mesh(bm, "Ch2_SkyDrop_Parachute_Mesh", [mats["winter_wood"], mats["dark_branch"], mats["snow_white"], mats["crimson_cloth"]], col, parent=root)
    return root


def build_wooden_glider_prop(col, mats, name="Ch2_WoodenGlider", location=(0, 0, 0), rotation=(0, 0, 0)):
    """Builds a Tearaway papercraft-timber tandem glider facing +Y with pivot grounded at bottom of snow skids."""
    root = create_empty(name, col, location=location, rotation=rotation)
    bm = bmesh.new()
    # Materials: 0=winter_wood, 1=dark_branch, 2=snow_white, 3=crimson_cloth, 4=chevron_gold, 5=rope

    # 1. Dual wooden snow skids + landing struts resting at Z=0
    for sx in (-0.72, 0.72):
        add_box(bm, (sx, 0.2, 0.08), (0.20, 3.3, 0.14), mat_idx=1)
        add_box(bm, (sx, 2.02, 0.22), (0.20, 0.70, 0.14), mat_idx=1, rot_euler=(math.radians(24), 0, 0))
        add_box(bm, (sx * 0.85, 0.95, 0.36), (0.12, 0.16, 0.56), mat_idx=1, rot_euler=(0, math.radians(-sx * 14), 0))
        add_box(bm, (sx * 0.85, -0.65, 0.36), (0.12, 0.16, 0.56), mat_idx=1, rot_euler=(0, math.radians(-sx * 14), 0))

    # 2. Tapered papercraft fuselage belly, clean tapered nose & tail (size swapped cleanly for +-90 deg X rot)
    add_box(bm, (0, 0.15, 0.72), (1.38, 3.40, 0.54), mat_idx=2, taper_top=1.06)
    add_box(bm, (0, 0.15, 0.44), (1.06, 3.10, 0.20), mat_idx=0)
    # Tapered nose pointing toward +Y (local +Z rotated -90 deg X -> +Y)
    add_box(bm, (0, 2.38, 0.74), (1.16, 0.52, 1.15), mat_idx=2, taper_top=0.45, rot_euler=(math.radians(-90), 0, 0))
    # Tapered tail cone pointing toward -Y (local +Z rotated +90 deg X -> -Y)
    add_box(bm, (0, -2.18, 0.78), (0.98, 0.46, 1.45), mat_idx=2, taper_top=0.42, rot_euler=(math.radians(90), 0, 0))

    # Hollow 2-seat cockpit rim (left/right/front/back wooden rails + dark floorboard + twin seats)
    add_box(bm, (0, 0.15, 0.99), (1.18, 2.35, 0.08), mat_idx=1)
    add_box(bm, (-0.68, 0.15, 1.10), (0.16, 2.55, 0.20), mat_idx=0)
    add_box(bm, (0.68, 0.15, 1.10), (0.16, 2.55, 0.20), mat_idx=0)
    add_box(bm, (0, 1.38, 1.16), (1.50, 0.28, 0.26), mat_idx=1)
    add_box(bm, (0, -1.04, 1.14), (1.42, 0.24, 0.22), mat_idx=1)
    # Two tandem seat cushions (Poly left-front / Olly right-back feel)
    add_box(bm, (-0.28, 0.55, 1.08), (0.48, 0.58, 0.12), mat_idx=3)
    add_box(bm, (0.28, -0.35, 1.08), (0.48, 0.58, 0.12), mat_idx=3)

    # Gold crest & crimson nose band + wooden nose spinner
    add_box(bm, (0, 2.15, 1.02), (0.62, 0.48, 0.08), mat_idx=4)
    add_box(bm, (0, 1.68, 0.80), (1.44, 0.36, 0.38), mat_idx=3)
    add_cylinder(bm, (0, 2.98, 0.74), 0.16, 0.06, 0.22, segs=8, mat_idx=0, rot_euler=(math.radians(-90), 0, 0))

    # 3. Wide wooden main wings connected over a continuous center spar (slight upward dihedral + paper tips)
    add_box(bm, (0, 0.45, 1.32), (1.70, 1.65, 0.16), mat_idx=0)
    add_box(bm, (0, 0.45, 1.42), (1.45, 0.42, 0.07), mat_idx=2)
    for sgn in (-1.0, 1.0):
        dihedral = math.radians(sgn * 5.5)
        add_box(bm, (sgn * 2.55, 0.38, 1.48), (3.55, 1.78, 0.15), mat_idx=0, rot_euler=(0, -dihedral, math.radians(-sgn * 6)))
        add_box(bm, (sgn * 4.38, 0.16, 1.66), (0.72, 1.44, 0.13), mat_idx=2, rot_euler=(0, -dihedral, math.radians(-sgn * 10)))
        add_box(bm, (sgn * 2.40, 0.39, 1.58), (2.50, 0.44, 0.07), mat_idx=2, rot_euler=(0, -dihedral, math.radians(-sgn * 6)))
        add_box(bm, (sgn * 2.45, 0.38, 1.39), (3.30, 0.20, 0.18), mat_idx=1, rot_euler=(0, -dihedral, math.radians(-sgn * 6)))
        # Diagonal wing brace struts & rope tension cables
        add_box(bm, (sgn * 1.48, 0.38, 1.12), (1.75, 0.11, 0.11), mat_idx=1, rot_euler=(0, math.radians(-sgn * 28), 0))
        add_box(bm, (sgn * 1.18, -0.22, 1.12), (1.45, 0.06, 0.06), mat_idx=5, rot_euler=(0, math.radians(-sgn * 22), 0))

    # 4. Horizontal tail stabilizer + crimson vertical rudder fin
    add_box(bm, (0, -2.58, 0.94), (3.10, 0.96, 0.13), mat_idx=0)
    add_box(bm, (0, -2.58, 1.02), (2.40, 0.30, 0.06), mat_idx=2)
    add_box(bm, (0, -2.55, 1.52), (0.14, 1.02, 1.06), mat_idx=3, taper_top=0.68)
    add_box(bm, (0, -2.28, 1.48), (0.18, 0.22, 1.02), mat_idx=1)

    finalize_mesh(
        bm,
        f"{name}_Mesh",
        [mats["winter_wood"], mats["dark_branch"], mats["snow_white"], mats["crimson_cloth"], mats["chevron_gold"], mats["rope"]],
        col,
        parent=root,
    )
    return root


def build_driftwood_hazard(col, mats, location=(0, 0, 0), rotation=(0, 0, 0)):
    root = create_empty("Ch2_Driftwood_Hazard", col, location=location, rotation=rotation)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 0.68), 0.68, 0.60, 6.6, segs=8, mat_idx=0, rot_euler=(0, math.pi * 0.5, 0))
    for x in [-2.2, -0.8, 0.8, 2.2]:
        for ang in [0.4, 1.9, 3.5, 5.0]:
            ny, nz = math.cos(ang), math.sin(ang)
            add_cylinder(bm, (x, ny * 0.74, 0.68 + nz * 0.74), 0.19, 0.04, 0.68, segs=5, mat_idx=1, rot_euler=(ang - math.pi * 0.5, 0, 0))
    finalize_mesh(bm, "Ch2_Driftwood_Hazard_Mesh", [mats["dark_branch"], mats["crimson_cloth"]], col, parent=root)
    return root


def build_pendulum_arch(col, mats, location=(0, 0, 0), rotation=(0, 0, 0)):
    root = create_empty("Ch2_Pendulum_Arch", col, location=location, rotation=rotation)
    bm_frame = bmesh.new()
    for sx in [-4.5, 4.5]:
        add_box(bm_frame, (sx, 0, 3.5), (1.3, 1.3, 7.0), mat_idx=0, taper_top=0.8)
    add_box(bm_frame, (0, 0, 7.2), (10.8, 1.4, 0.95), mat_idx=1)
    add_box(bm_frame, (0, 0, 7.82), (10.6, 1.5, 0.30), mat_idx=2)
    finalize_mesh(bm_frame, "Ch2_Pendulum_Frame", [mats["indigo_cliff"], mats["winter_wood"], mats["snow_white"]], col, parent=root)

    bm_bob = bmesh.new()
    add_cylinder(bm_bob, (0, 0, 4.5), 0.14, 0.14, 5.0, segs=6, mat_idx=0)
    add_cylinder(bm_bob, (0, 0, 1.8), 1.0, 1.0, 1.8, segs=10, mat_idx=1, rot_euler=(math.pi * 0.5, 0, 0))
    finalize_mesh(bm_bob, "Ch2_Pendulum_SwingArm", [mats["rope"], mats["crimson_cloth"]], col, parent=root)
    return root


def build_dual_wind_beacon(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_DualWind_Beacon", col, location=location)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 0.6), 3.4, 2.8, 1.2, segs=10, mat_idx=0)
    add_cylinder(bm, (0, 0, 1.25), 2.3, 2.1, 0.25, segs=10, mat_idx=1)
    for k in range(4):
        a = k * math.pi * 0.5
        add_box(bm, (math.cos(a) * 2.1, math.sin(a) * 2.1, 1.2), (0.6, 0.6, 1.8), mat_idx=2)
    finalize_mesh(bm, "Ch2_DualWind_Beacon_Well", [mats["indigo_cliff"], mats["cyan_glow"], mats["winter_wood"]], col, parent=root)

    bm_blades = bmesh.new()
    for k in range(4):
        a = k * math.pi * 0.5 + 0.35
        add_box(bm_blades, (math.cos(a) * 1.15, math.sin(a) * 1.15, 1.3), (1.7, 0.45, 0.12), mat_idx=0, rot_euler=(0.35, 0, a))
    finalize_mesh(bm_blades, "Ch2_DualWind_Beacon_Blades", [mats["snow_white"]], col, parent=root)
    return root


def build_coaster_support_pylon(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_Coaster_SupportPylon", col, location=location)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 3.0), 0.9, 0.6, 6.0, segs=8, mat_idx=0)
    add_box(bm, (0, 0, 6.1), (8.2, 1.2, 0.55), mat_idx=1)
    finalize_mesh(bm, "Ch2_Coaster_SupportPylon_Mesh", [mats["indigo_cliff"], mats["winter_wood"]], col, parent=root)
    return root


def build_floating_ice_block_prop(col, mats, name="Ch2_FloatingIceBlock", location=(0, 0, 0), rotation=(0, 0, 0), scale=1.0, seed=71):
    """Tearaway faceted floating ice block with natural jagged icicles growing downward underneath (local Z=0 = walkable top)."""
    root = create_empty(name, col, location=location, rotation=rotation)
    bm = bmesh.new()
    rng = random.Random(seed)
    s = scale

    # Asymmetric 8-sided chiseled ice plateau (~3.3m walkable footprint, top flat at Z=0, beveled crystal belly to Z=-0.62m)
    segs = 8
    top_v, rim_v, mid_v, bot_v = [], [], [], []
    for k in range(segs):
        ang = (2.0 * math.pi * k) / segs + rng.uniform(-0.10, 0.10)
        rad = (1.68 + rng.uniform(-0.14, 0.16)) * s
        cx, cy = math.cos(ang), math.sin(ang)
        top_v.append(bm.verts.new((cx * rad * 0.88, cy * rad * 0.88, 0.0)))
        rim_v.append(bm.verts.new((cx * rad, cy * rad, -0.14 * s)))
        mid_v.append(bm.verts.new((cx * rad * 0.94, cy * rad * 0.94, -0.46 * s)))
        bot_v.append(bm.verts.new((cx * rad * 0.72, cy * rad * 0.72, -0.82 * s)))

    t_ctr = bm.verts.new((0.0, 0.0, 0.02 * s))
    b_ctr = bm.verts.new((0.0, 0.0, -1.02 * s))
    # mats: 0=ice_cyan, 1=snow_white, 2=deep_indigo, 3=indigo_cliff, 4=cyan_glow
    for k in range(segs):
        kn = (k + 1) % segs
        bm.faces.new((t_ctr, top_v[k], top_v[kn])).material_index = 0 if k % 3 != 0 else 1
        bm.faces.new((top_v[kn], top_v[k], rim_v[k], rim_v[kn])).material_index = 1 if k % 2 == 0 else 0
        bm.faces.new((rim_v[kn], rim_v[k], mid_v[k], mid_v[kn])).material_index = 0 if k % 2 == 0 else 3
        bm.faces.new((mid_v[kn], mid_v[k], bot_v[k], bot_v[kn])).material_index = 3 if k % 2 == 0 else 2
        bm.faces.new((b_ctr, bot_v[kn], bot_v[k])).material_index = 2

    # Natural jagged downward icicles rooted deeply inside the glacier belly (zero visible top seams!)
    icicle_specs = [
        (0.08, -0.06, -0.34, 0.74, 3.15, 6, 0, (0.03, -0.02, -1.0)),   # Primary central deep fang
        (-0.46, 0.34, -0.32, 0.50, 2.45, 5, 0, (-0.07, 0.05, -1.0)),  # Secondary icicle NW
        (0.50, 0.28, -0.32, 0.46, 2.25, 5, 4, (0.08, 0.04, -1.0)),    # Glowing crystal fang NE
        (-0.28, -0.52, -0.32, 0.44, 2.10, 5, 3, (-0.04, -0.08, -1.0)),# Indigo-tinted shard SW
        (0.38, -0.46, -0.32, 0.42, 1.95, 5, 0, (0.06, -0.07, -1.0)),  # Secondary shard SE
        (-0.72, -0.08, -0.28, 0.32, 1.55, 5, 0, (-0.11, 0.02, -1.0)), # Outer rim icicle W
        (0.04, 0.68, -0.28, 0.30, 1.45, 5, 4, (0.02, 0.10, -1.0)),    # Outer rim glow shard N
    ]
    for idx_i, (ix, iy, iz, ir, ilen, isegs, imat, idir) in enumerate(icicle_specs):
        _add_tapered_prism(
            bm, (ix * s, iy * s, iz * s), idir,
            ir * s, 0.0, ilen * s, segs=isegs, mat_idx=imat, twist=idx_i * 0.7
        )

    finalize_mesh(bm, f"{name}_Mesh", [mats["ice_cyan"], mats["snow_white"], mats["deep_indigo"], mats["indigo_cliff"], mats["cyan_glow"]], col, parent=root)
    return root


def build_slam_button(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_SlamButton", col, location=location)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 0.16), 1.15, 0.95, 0.32, segs=8, mat_idx=0)
    add_cylinder(bm, (0, 0, 0.38), 0.78, 0.72, 0.22, segs=8, mat_idx=1)
    finalize_mesh(bm, "Ch2_SlamButton_Mesh", [mats["indigo_cliff"], mats["crimson_cloth"]], col, parent=root)
    return root


def build_border_gate_ch3(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_BorderGate_ToCh3", col, location=location)
    bm = bmesh.new()
    for sx in [-5.5, 5.5]:
        add_box(bm, (sx, 0, 3.8), (2.4, 2.4, 7.6), mat_idx=0, taper_top=0.72)
    add_box(bm, (0, 0, 7.8), (14.5, 2.6, 1.8), mat_idx=1, taper_top=0.88)
    add_box(bm, (0, 0, 8.85), (13.4, 2.4, 0.38), mat_idx=2)
    add_box(bm, (0, 0, 3.6), (8.2, 0.45, 6.8), mat_idx=3)
    finalize_mesh(bm, "Ch2_BorderGate_ToCh3_Mesh", [mats["canyon_rock"], mats["dry_rock"], mats["snow_white"], mats["lantern_amber"]], col, parent=root)
    return root


def build_indigo_boulder(col, mats, name="Ch2_IndigoBoulder", location=(0, 0, 0), radius=2.2, arid=False):
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=radius, matrix=Matrix.Translation((0, 0, radius * 0.45)))
    for v in bm.verts:
        v.co.x *= 1.25
        v.co.z *= 0.72
    if not arid:
        for f in bm.faces:
            if f.normal.z > 0.48:
                f.material_index = 1
    finalize_mesh(bm, f"{name}_Mesh", [mats["canyon_rock"] if arid else mats["indigo_cliff"], mats["snow_white"]], col, parent=root)
    return root


# ==============================================================================
# LEVEL WAYPOINTS (SHARED WITH UNITY CAPSULE RIDE COASTERS)
# ==============================================================================

FASE1_COASTER_WAYPOINTS = [
    (18.0, 280.0 + DZ_FASE1, 0.4), (18.0, 300.0 + DZ_FASE1, 0.4),
    (48.0, 355.0 + DZ_FASE1, 10.5), (-10.0, 420.0 + DZ_FASE1, 1.8), (40.0, 490.0 + DZ_FASE1, 16.5),
    (4.0, 560.0 + DZ_FASE1, 2.8), (32.0, 622.0 + DZ_FASE1, 11.0),
    (20.0, 672.0 + DZ_FASE1, 0.4), (20.0, 690.0 + DZ_FASE1, 0.4),
]

FASE2_COASTER_WAYPOINTS = [
    (58.0, 1010.0 + DZ_FASE2, 0.4), (58.0, 1030.0 + DZ_FASE2, 0.4),
    (90.0, 1085.0 + DZ_FASE2, 17.5), (24.0, 1150.0 + DZ_FASE2, -0.6), (84.0, 1218.0 + DZ_FASE2, 14.0),
    (32.0, 1290.0 + DZ_FASE2, 2.5), (76.0, 1358.0 + DZ_FASE2, 12.0),
    (60.0, 1410.0 + DZ_FASE2, 0.4), (60.0, 1430.0 + DZ_FASE2, 0.4),
]

FASE3_CENTERLINE = [
    (92.0, 1760.0 + DZ_FASE3, 0.4), (92.0, 1780.0 + DZ_FASE3, 0.4),
    (56.0, 1848.0 + DZ_FASE3, 12.5), (124.0, 1922.0 + DZ_FASE3, 2.5), (62.0, 2000.0 + DZ_FASE3, 21.5),
    (118.0, 2080.0 + DZ_FASE3, 4.0), (72.0, 2162.0 + DZ_FASE3, 16.0), (112.0, 2238.0 + DZ_FASE3, 5.5),
    (92.0, 2308.0 + DZ_FASE3, 1.4), (92.0, 2330.0 + DZ_FASE3, 1.4),
]


def _make_zone_shell(zone_name, col_land, mats, build_fn):
    zone_root = create_empty(zone_name, col_land, location=(0, 0, 0))
    bm_deck = bmesh.new()
    bm_rocks = bmesh.new()
    bm_snow_mat = bmesh.new()
    bm_dock = bmesh.new()
    bm_flaps = bmesh.new()
    bm_moss = bmesh.new()
    bm_ice = bmesh.new()

    build_fn(bm_deck, bm_rocks, bm_snow_mat, bm_dock, bm_flaps, bm_moss, bm_ice)

    deck_mats = [mats["lavender_mist"], mats["frost_sand"], mats["dry_rock"], mats["indigo_cliff"], mats["deep_indigo"]]
    rock_mats = [mats["indigo_cliff"], mats["deep_indigo"], mats["snow_white"], mats["canyon_rock"]]
    dock_mats = [mats["winter_wood"], mats["dark_branch"], mats["snow_white"]]
    moss_mats = [mats["olive_moss"], mats["reed_tan"], mats["lavender_mist"]]

    for suffix, bm_x, mlist in (
        ("SnowDeck", bm_deck, deck_mats),
        ("FlankingRockWedges", bm_rocks, rock_mats),
        ("SnowBlanket", bm_snow_mat, [mats["snow_white"]]),
        ("WoodenDocks", bm_dock, dock_mats),
        ("FoldedSnowFlaps", bm_flaps, [mats["snow_white"], mats["lavender_mist"]]),
        ("MossAndReeds", bm_moss, moss_mats),
        ("IcePatches", bm_ice, [mats["ice_cyan"]]),
    ):
        if len(bm_x.faces) > 0:
            finalize_mesh(bm_x, f"{zone_name}_{suffix}", mlist, col_land, parent=zone_root)
        else:
            bm_x.free()
    return zone_root


def _add_tapered_prism(bm, base_pos, dir_vec, r_base, r_tip, length, segs=5, mat_idx=0, twist=0.0):
    """Add an oriented angular crystal spire, peak crag, or hanging stalactite along dir_vec."""
    d = Vector(dir_vec).normalized()
    up_ref = Vector((0.0, 1.0, 0.0)) if abs(d.z) > 0.9 else Vector((0.0, 0.0, 1.0))
    u = d.cross(up_ref).normalized()
    v = d.cross(u).normalized()
    base_c = Vector(base_pos)
    tip_c = base_c + d * length
    ring_b, ring_t = [], []
    for s in range(segs):
        ang = twist + (2.0 * math.pi * s) / segs
        rad_b = r_base * (0.82 + 0.28 * math.sin(s * 2.1 + twist))
        off_b = (u * math.cos(ang) + v * math.sin(ang)) * rad_b
        ring_b.append(bm.verts.new(base_c + off_b))
        if r_tip > 0.06:
            ang_t = ang + 0.18
            off_t = (u * math.cos(ang_t) + v * math.sin(ang_t)) * r_tip
            ring_t.append(bm.verts.new(tip_c + off_t))
    bm.faces.new(tuple(reversed(ring_b))).material_index = mat_idx
    if r_tip > 0.06:
        bm.faces.new(tuple(ring_t)).material_index = mat_idx
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((ring_b[s], ring_b[sn], ring_t[sn], ring_t[s])).material_index = mat_idx
    else:
        apex_v = bm.verts.new(tip_c)
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((ring_b[s], ring_b[sn], apex_v)).material_index = mat_idx


def _build_faceted_ice_cavern(
    cavern_name, col_land, mats, samples,
    base_half_w=13.8, shld_h=8.4, vault_h=13.8, apex_h=16.4,
    mount_boost_mid=10.5, abs_in_bot_z=None, abs_ext_bot_z=None,
    skylight_segs=None, fit_portal_door_start=False,
    central_core_crags=None, roof_ridge_spires=None, seed_offset=0,
    half_widths=None
):
    """Shared sculpted Tearaway Crystal Ice Mountain Cavern builder for both walking Goa Es and Coaster Goa Es."""
    cave_root = create_empty(cavern_name, col_land, location=(0, 0, 0))
    bm_walls = bmesh.new()
    bm_ceil = bmesh.new()
    n = len(samples)
    skylight_segs = skylight_segs or set()

    in_wall_rings, in_ceil_rings = [], []
    ext_wall_rings, ext_ceil_rings = [], []
    frames = []

    for i, p in enumerate(samples):
        fwd = (samples[1] - samples[0]) if i == 0 else ((samples[-1] - samples[-2]) if i == n - 1 else (samples[i + 1] - samples[i - 1]))
        fwd_xy = Vector((fwd.x, fwd.y, 0.0))
        if fwd_xy.length < 1e-4:
            fwd_xy = Vector((0.0, 1.0, 0.0))
        fwd_xy.normalize()
        right_xy = Vector((fwd_xy.y, -fwd_xy.x, 0.0))
        frames.append((p, fwd_xy, right_xy))

        t = i / max(1, n - 1)
        portal_flare = 2.0 * max(0.0, 1.0 - i / 3.0) + 1.8 * max(0.0, 1.0 - (n - 1 - i) / 3.0)
        end_mask = smoothstep(0.0, 0.16, t) * (1.0 - smoothstep(0.84, 1.0, t))

        jit_w_l = 1.15 * math.sin(i * 0.78 + 0.4) + 0.65 * math.cos(i * 1.65)
        jit_w_r = 1.15 * math.cos(i * 0.72 - 0.3) + 0.65 * math.sin(i * 1.55)
        jit_h = 1.05 * math.sin(i * 0.68 + 0.9) + 0.55 * math.cos(i * 1.48)
        apex_lat = 1.35 * math.sin(i * 0.52)

        brow_push = 0.0
        if i <= 1:
            brow_push = -(1.0 - i * 0.5)
        elif i >= n - 2:
            brow_push = +(1.0 - (n - 1 - i) * 0.5)

        hw_base = half_widths[i] if half_widths is not None else base_half_w
        jit_cav = 0.55 if hw_base < 8.0 else 1.0
        hw_l = hw_base + portal_flare + jit_w_l * jit_cav
        hw_r = hw_base + portal_flare + jit_w_r * jit_cav
        s_h = shld_h + 0.45 * math.sin(i * 0.85)
        v_h = vault_h + 1.1 * end_mask + jit_h * 0.7
        a_h = apex_h + 2.2 * end_mask + jit_h

        def _pt(lat, dz, axial=0.0):
            return p + right_xy * lat + fwd_xy * axial + Vector((0.0, 0.0, dz))

        in_bot_dz = (abs_in_bot_z - p.z) if abs_in_bot_z is not None else -8.5
        ext_bot_dz = (abs_ext_bot_z - p.z) if abs_ext_bot_z is not None else -16.0

        in_coords = [
            _pt(-(hw_l + 1.6), in_bot_dz, brow_push * 0.8),
            _pt(-(hw_l + 0.8 + 0.5 * math.sin(i)), 3.2 + 0.5 * math.cos(i * 1.3), brow_push * 1.4),
            _pt(-(hw_l * 0.84), s_h, brow_push * 2.2),
            _pt(-(hw_l * 0.44 - 0.5 * math.sin(i * 1.2)), v_h + 0.3 * math.sin(i), brow_push * 3.2),
            _pt(apex_lat, a_h, brow_push * 4.2),
            _pt(+(hw_r * 0.44 + 0.5 * math.cos(i * 1.2)), v_h - 0.3 * math.cos(i), brow_push * 2.8),
            _pt(+(hw_r * 0.84), s_h, brow_push * 1.8),
            _pt(+(hw_r + 0.8 + 0.5 * math.cos(i)), 3.2 + 0.5 * math.sin(i * 1.3), brow_push * 1.1),
            _pt(+(hw_r + 1.6), in_bot_dz, brow_push * 0.6),
        ]

        mount_boost = 3.2 + mount_boost_mid * end_mask + 2.2 * math.sin(i * 0.58)
        outer_flare = 3.5 + 4.8 * end_mask
        peak_jit = 2.4 * math.sin(i * 0.64 + 0.5) + 1.4 * math.cos(i * 1.37)

        ext_coords = [
            _pt(-(hw_l + 5.2 + outer_flare), ext_bot_dz, brow_push * 0.4),
            _pt(-(hw_l + 2.4 + outer_flare * 0.55 + 0.9 * math.sin(i * 0.9)), s_h + 0.8 * math.cos(i), brow_push * 1.4),
            _pt(-(hw_l * 0.56 + 1.4 * math.cos(i * 0.8)), (vault_h + 3.8) + mount_boost * 0.72 + 1.4 * math.sin(i * 1.1), brow_push * 2.6),
            _pt(apex_lat + 1.6 * math.cos(i * 0.7), (apex_h + 6.4) + mount_boost * 1.12 + peak_jit, brow_push * 3.4),
            _pt(+(hw_r * 0.56 + 1.4 * math.sin(i * 0.8)), (vault_h + 3.4) + mount_boost * 0.72 + 1.4 * math.cos(i * 1.1), brow_push * 2.3),
            _pt(+(hw_r + 2.8 + outer_flare * 0.60 + 0.9 * math.cos(i * 0.9)), s_h + 0.2 + 0.8 * math.sin(i), brow_push * 1.2),
            _pt(+(hw_r + 6.0 + outer_flare), ext_bot_dz, brow_push * 0.3),
        ]

        in_wall_rings.append((
            [bm_walls.verts.new(in_coords[0]), bm_walls.verts.new(in_coords[1]), bm_walls.verts.new(in_coords[2])],
            [bm_walls.verts.new(in_coords[6]), bm_walls.verts.new(in_coords[7]), bm_walls.verts.new(in_coords[8])],
        ))
        in_ceil_rings.append([bm_ceil.verts.new(in_coords[k]) for k in (2, 3, 4, 5, 6)])

        ext_wall_rings.append((
            [bm_walls.verts.new(ext_coords[0]), bm_walls.verts.new(ext_coords[1])],
            [bm_walls.verts.new(ext_coords[5]), bm_walls.verts.new(ext_coords[6])],
        ))
        ext_ceil_rings.append([bm_ceil.verts.new(ext_coords[k]) for k in (1, 2, 3, 4, 5)])

    for i in range(n - 1):
        lw0, rw0 = in_wall_rings[i]
        lw1, rw1 = in_wall_rings[i + 1]
        for k in range(2):
            f_l = bm_walls.faces.new((lw0[k], lw1[k], lw1[k + 1], lw0[k + 1]))
            f_l.material_index = 1 if (k == 0 or (i + k) % 3 == 0) else 0
            f_r = bm_walls.faces.new((rw0[k], rw1[k], rw1[k + 1], rw0[k + 1]))
            f_r.material_index = 0 if (i + k) % 2 == 0 else 1

        elw0, erw0 = ext_wall_rings[i]
        elw1, erw1 = ext_wall_rings[i + 1]
        bm_walls.faces.new((elw0[0], elw0[1], elw1[1], elw1[0])).material_index = 0 if i % 2 == 0 else 1
        bm_walls.faces.new((erw0[0], erw0[1], erw1[1], erw1[0])).material_index = 1 if i % 2 == 0 else 0

        ic0, ic1 = in_ceil_rings[i], in_ceil_rings[i + 1]
        ec0, ec1 = ext_ceil_rings[i], ext_ceil_rings[i + 1]
        is_sky = (i in skylight_segs)

        for k in (0, 3):
            fi = bm_ceil.faces.new((ic0[k], ic1[k], ic1[k + 1], ic0[k + 1]))
            fi.material_index = 3 if (i + k) % 4 == 0 else 1
            fe = bm_ceil.faces.new((ec0[k], ec0[k + 1], ec1[k + 1], ec1[k]))
            fe.normal_update()
            fe.material_index = 2 if fe.normal.z > 0.36 else (0 if i % 2 == 0 else 1)

        if not is_sky:
            for k in (1, 2):
                fi = bm_ceil.faces.new((ic0[k], ic1[k], ic1[k + 1], ic0[k + 1]))
                fi.material_index = 3 if (i % 3 == 0) else (1 if (i + k) % 2 == 0 else 0)
                fe = bm_ceil.faces.new((ec0[k], ec0[k + 1], ec1[k + 1], ec1[k]))
                fe.normal_update()
                if fe.normal.z > 0.44:
                    fe.material_index = 2 if (i + k) % 3 != 0 else 5
                else:
                    fe.material_index = 5 if fe.normal.z > 0.25 else 0
        else:
            bm_ceil.faces.new((ic0[1], ic1[1], ec1[1], ec0[1])).material_index = 3
            bm_ceil.faces.new((ec0[3], ec1[3], ic1[3], ic0[3])).material_index = 3
            if (i - 1) not in skylight_segs:
                bm_ceil.faces.new((ic0[1], ec0[1], ec0[2], ic0[2])).material_index = 2
                bm_ceil.faces.new((ic0[2], ec0[2], ec0[3], ic0[3])).material_index = 2
            if (i + 1) not in skylight_segs:
                bm_ceil.faces.new((ic1[2], ec1[2], ec1[1], ic1[1])).material_index = 2
                bm_ceil.faces.new((ic1[3], ec1[3], ec1[2], ic1[2])).material_index = 2

    # Thick Portal Collars
    for idx, flip_cap in ((0, False), (n - 1, True)):
        lw, rw = in_wall_rings[idx]
        elw, erw = ext_wall_rings[idx]
        ic, ec = in_ceil_rings[idx], ext_ceil_rings[idx]
        for q in ((elw[0], elw[1], lw[2], lw[0]), (rw[2], rw[0], erw[0], erw[1])):
            bm_walls.faces.new(tuple(reversed(q)) if flip_cap else q).material_index = 0
        for q in (
            (ec[0], ec[1], ic[1], ic[0]),
            (ec[1], ec[2], ic[2], ic[1]),
            (ec[2], ec[3], ic[3], ic[2]),
            (ec[3], ec[4], ic[4], ic[3]),
        ):
            quad = tuple(reversed(q)) if flip_cap else q
            f = bm_ceil.faces.new(quad)
            f.material_index = 2 if ec[2] in quad else 0

    # Portal Jaws, Fitted Doorframe (only if fit_portal_door_start), Icicles & Crystals
    for idx, sign_fwd in ((0, -1.0), (n - 1, 1.0)):
        p, fwd_xy, right_xy = frames[idx]
        out_dir = fwd_xy * sign_fwd
        portal_yaw = math.atan2(right_xy.y, right_xy.x)

        if fit_portal_door_start and idx == 0:
            thr = p + fwd_xy * 0.8
            door_yaw_deg = math.degrees(math.atan2(fwd_xy.x, fwd_xy.y))
            print(f"[GOA_ES_DOOR_SYNC] hinge_unity=({thr.x:.3f}, {p.z:.3f}, {thr.y:.3f}) yaw_deg={door_yaw_deg:.2f}")
            for side_s in (-1.0, 1.0):
                add_box(bm_walls, thr + right_xy * (side_s * 10.75) + Vector((0, 0, 1.8)), (11.8, 3.8, 17.6), mat_idx=0, taper_top=0.90, rot_euler=(0, 0, portal_yaw))
                add_box(bm_walls, thr + right_xy * (side_s * 5.25) - fwd_xy * 0.35 + Vector((0, 0, 6.4)), (1.5, 2.6, 13.6), mat_idx=1, taper_top=0.92, rot_euler=(0, 0, portal_yaw))
                add_box(bm_ceil, thr + right_xy * (side_s * 10.2) + Vector((0, 0, 13.2)), (11.0, 3.6, 5.4), mat_idx=0, taper_top=0.84, rot_euler=(0, 0, portal_yaw))
            add_box(bm_ceil, thr + Vector((0, 0, 14.9)), (12.8, 3.8, 3.8), mat_idx=1, taper_top=0.88, rot_euler=(0, 0, portal_yaw))
            add_box(bm_ceil, thr + Vector((0, 0, 16.9)), (14.4, 4.1, 1.1), mat_idx=2, taper_top=0.82, rot_euler=(0, 0, portal_yaw))
            add_box(bm_walls, thr + Vector((0, 0, -2.4)), (11.0, 3.8, 4.8), mat_idx=1, rot_euler=(0, 0, portal_yaw))

        lat_jaw = (base_half_w + 1.8) if (fit_portal_door_start and idx == 0) else (base_half_w + 2.4)
        jaw_depth = abs(abs_ext_bot_z - p.z) if abs_ext_bot_z is not None else 11.0
        for side_s, top_h in ((-1.0, 9.5), (1.0, 11.0)):
            jaw_c = p + right_xy * (side_s * lat_jaw) + out_dir * (1.2 if (fit_portal_door_start and idx == 0) else 2.2) + Vector((0, 0, top_h))
            add_asymmetric_rock_ledge(bm_walls, jaw_c, (8.2, 8.8, top_h + jaw_depth), yaw=portal_yaw + side_s * 0.35, tilt=(0.14 * sign_fwd, -side_s * 0.16), snow_cap=False, seed=200 + seed_offset + idx, mat_side=0, mat_base=1, mat_snow=0)
            add_asymmetric_rock_ledge(bm_ceil, jaw_c + Vector((0, 0, 0.25)), (7.6, 8.2, 1.6), yaw=portal_yaw + side_s * 0.35, tilt=(0.14 * sign_fwd, -side_s * 0.16), snow_cap=True, seed=220 + seed_offset + idx, mat_side=2, mat_base=0, mat_snow=2)

        ic_lats = (-4.0, -1.6, 1.4, 4.0) if (fit_portal_door_start and idx == 0) else (-8.8, -5.2, -1.8, 2.2, 5.8, 9.2)
        for k_s, lat in enumerate(ic_lats):
            ic_len = (2.1 if (fit_portal_door_start and idx == 0) else 3.2) + (k_s % 3) * 0.65
            base_z = p.z + ((apex_h - 0.8 if (fit_portal_door_start and idx == 0) else apex_h - 0.6) - abs(lat) * 0.28)
            base_pos = p + right_xy * lat + out_dir * (1.0 if (fit_portal_door_start and idx == 0) else 3.0) + Vector((0, 0, base_z - p.z))
            _add_tapered_prism(bm_ceil, base_pos, (0.05 * out_dir.x, 0.05 * out_dir.y, -1.0), 0.68 + (k_s % 2) * 0.2, 0.0, ic_len, segs=5, mat_idx=3 if k_s % 2 == 0 else 4, twist=k_s * 0.6)

        c_lat_base = 6.2 if (fit_portal_door_start and idx == 0) else (base_half_w - 0.4)
        for side_s in (-1.0, 1.0):
            for c_i, tilt_s in enumerate((0.28, -0.18, 0.42)):
                cb = p + right_xy * (side_s * (c_lat_base + c_i * 0.55)) + out_dir * (1.8 - c_i * 0.9) + Vector((0, 0, -1.8))
                c_dir = (right_xy * (-side_s * 0.28) + Vector((0, 0, 1.0 + tilt_s * 0.2))).normalized()
                _add_tapered_prism(bm_ceil, cb, c_dir, 0.95 - c_i * 0.18, 0.0, 4.8 + c_i * 0.7, segs=5, mat_idx=4 if c_i == 0 else 3, twist=c_i * 0.7)

    # Interior Rock Buttresses, Ceiling Stalactites & Glowing Wall Crystal Clusters
    for i in range(2, n - 2):
        p, fwd_xy, right_xy = frames[i]
        if i % 3 == 0:
            rib_yaw = math.atan2(right_xy.y, right_xy.x)
            rib_depth = abs(abs_in_bot_z - (p.z + shld_h)) if abs_in_bot_z is not None else 14.0
            for sgn in (-1.0, 1.0):
                rib_pos = p + right_xy * (sgn * (base_half_w + 1.0)) + Vector((0, 0, shld_h - 0.8))
                add_asymmetric_rock_ledge(
                    bm_walls, rib_pos, (4.8, 5.2, rib_depth),
                    yaw=rib_yaw + sgn * 0.3, tilt=(0.0, -sgn * 0.12),
                    snow_cap=False, seed=300 + seed_offset + i * 7 + (0 if sgn < 0 else 1),
                    mat_side=0, mat_base=1, mat_snow=0
                )
        if i % 2 == 1 and i not in skylight_segs and (i - 1) not in skylight_segs:
            for k_lat, mat_c, r_b, ln in ((-6.8, 3, 0.72, 3.6), (-1.4, 3, 0.62, 3.1), (4.6, 4, 0.80, 4.0), (8.2, 3, 0.65, 3.2)):
                lat_j = k_lat + math.sin(i * 1.3 + k_lat) * 1.1
                hang_z = p.z + ((apex_h - 0.6) - abs(lat_j) * 0.38)
                b_pos = p + right_xy * lat_j + Vector((0, 0, hang_z - p.z))
                _add_tapered_prism(bm_ceil, b_pos, (0.04 * math.sin(i), 0.04 * math.cos(i), -1.0), r_b, 0.0, ln, segs=5, mat_idx=mat_c, twist=i * 0.5)

        if i % 4 == 2:
            for sgn in (-1.0, 1.0):
                for j_c in range(2):
                    c_pos = p + right_xy * (sgn * (base_half_w - 0.4 + j_c * 0.6)) + fwd_xy * (j_c * 1.4 - 0.7) + Vector((0, 0, -2.0 + j_c * 0.5))
                    c_dir = (right_xy * (-sgn * 0.42) + Vector((0, 0, 0.95))).normalized()
                    _add_tapered_prism(bm_ceil, c_pos, c_dir, 0.95 - j_c * 0.2, 0.0, 5.2 - j_c * 0.5, segs=5, mat_idx=4 if j_c == 0 else 3, twist=i + j_c)
                if abs_in_bot_z is not None:
                    abyss_c = p + right_xy * (sgn * (base_half_w - 1.5)) + Vector((0, 0, -18.0))
                    _add_tapered_prism(bm_ceil, abyss_c, (right_xy * (-sgn * 0.3) + Vector((0, 0, 1.0))).normalized(), 1.35, 0.0, 9.5, segs=5, mat_idx=4, twist=i * 0.7)

    # Central Massifs (only outside tunnel walls) & Roof Peak Spires (strictly seated above roof ridge)
    for cx, cy, cz, sx, sy, sz, sp_h, seed_c in (central_core_crags or ()):
        add_asymmetric_rock_ledge(bm_ceil, (cx, cy, cz), (sx, sy, sz), yaw=0.4, tilt=(0.06, -0.05), snow_cap=True, seed=seed_c, mat_side=0, mat_base=1, mat_snow=2)
        _add_tapered_prism(bm_ceil, (cx, cy, cz - 4.0), (0.05, -0.04, 1.0), sx * 0.46, 0.35, sp_h, segs=6, mat_idx=2, twist=0.3)

    for pk_x, pk_y, pk_base_z, pk_r, pk_h, pk_s in (roof_ridge_spires or ()):
        _add_tapered_prism(bm_ceil, (pk_x, pk_y, pk_base_z), (0.04, 0.03, 1.0), pk_r, 0.35, pk_h, segs=6, mat_idx=0, twist=pk_s * 0.3)
        _add_tapered_prism(bm_ceil, (pk_x, pk_y, pk_base_z + pk_h * 0.48), (0.04, 0.03, 1.0), pk_r * 0.68, 0.25, pk_h * 0.58, segs=6, mat_idx=2, twist=pk_s * 0.3 + 0.2)

    for bm_check in (bm_walls, bm_ceil):
        orphan = [v for v in bm_check.verts if not v.link_faces]
        for v in orphan:
            bm_check.verts.remove(v)

    finalize_mesh(bm_walls, f"{cavern_name}_Walls", [mats["indigo_cliff"], mats["deep_indigo"], mats["ice_cyan"]], col_land, parent=cave_root)
    finalize_mesh(bm_ceil, f"{cavern_name}_Ceiling", [mats["indigo_cliff"], mats["deep_indigo"], mats["snow_white"], mats["ice_cyan"], mats["cyan_glow"], mats["snow_soft"]], col_land, parent=cave_root)
    return cave_root


def build_crystal_ice_cavern(col_land, mats):
    """Sculpted Tearaway Crystal Ice Mountain Cavern ('Goa Es') enclosing extended Adv 1 (Z=118.6..294), narrowing along Pendulum/Lock corridor."""
    cave_spine_w = [
        (-4.6, 118.6, 1.6, 10.5), (-0.8, 124.5, 1.6, 11.5), (11.5, 126.5, 1.6, 13.5),
        (32.0, 132.0, 1.6, 12.8), (50.0, 154.0, 1.8, 6.2), (52.0, 176.0, 1.8, 5.8),
        (50.0, 198.0, 2.0, 5.8), (46.0, 218.0, 2.0, 6.0), (34.0, 240.0, 3.8, 6.0),
        (24.0, 256.0, 4.2, 6.0), (15.0, 276.0, 2.2, 6.2), (10.0, 294.0, 2.0, 7.6),
    ]
    samples, widths = sample_smooth_spline(cave_spine_w, substeps=4)
    return _build_faceted_ice_cavern(
        "Ch2_IceCavern_GoaEs", col_land, mats, samples,
        base_half_w=7.8, shld_h=8.4, vault_h=13.8, apex_h=16.4, mount_boost_mid=10.5,
        skylight_segs={7, 8, 22, 23}, fit_portal_door_start=True,
        central_core_crags=((28.0, 198.0, 34.0, 15.0, 18.0, 32.0, 16.0, 401),),
        roof_ridge_spires=((50.0, 172.0, 23.0, 5.8, 14.5, 402), (34.0, 244.0, 23.5, 6.2, 15.0, 403)),
        seed_offset=0,
        half_widths=widths,
    )


def build_coaster1_ice_cavern(col_land, mats):
    """Giant Crystal Ice Mountain Coaster Cavern enclosing Stage Puzzle 1 (Z=500..888)."""
    all_samples, _ = sample_smooth_spline([(x, y, z, 11.5) for x, y, z in FASE1_COASTER_WAYPOINTS], substeps=6)
    cavern_samples = all_samples[3:46]
    return _build_faceted_ice_cavern(
        "Ch2_IceCavern_Coaster1", col_land, mats, cavern_samples,
        base_half_w=17.5, shld_h=10.5, vault_h=17.4, apex_h=21.2, mount_boost_mid=13.5,
        abs_in_bot_z=-36.0, abs_ext_bot_z=-42.0,
        skylight_segs={7, 8, 15, 16, 24, 25, 32, 33}, fit_portal_door_start=False,
        roof_ridge_spires=(
            (46.0, 355.0 + DZ_FASE1, 44.0, 9.5, 22.0, 501),
            (-8.0, 422.0 + DZ_FASE1, 36.0, 9.0, 21.0, 502),
            (38.0, 490.0 + DZ_FASE1, 50.0, 10.5, 24.0, 503),
            (6.0, 560.0 + DZ_FASE1, 37.0, 9.2, 21.0, 504),
            (30.0, 622.0 + DZ_FASE1, 44.0, 9.5, 22.0, 505),
        ),
        seed_offset=500,
    )


def build_mainland_zones(col_land, col_props, mats):
    prop_helpers = (create_empty, finalize_mesh, add_box, add_cylinder)
    build_continuous_valley_terrain(col_land, mats)

    # Focused Glacial River Water Pockets synced with lengthened chasms
    bm_water = bmesh.new()
    for wc, ws in [
        ((20.0, 130.0, -2.0), (42.0, 32.0, 0.35)),        # Goa Es crystal chasm
        ((-11.5, 364.5, -1.6), (14.5, 19.0, 0.35)),       # Adv 1 thermal geyser gorge (pas di cekungan tebing, tidak mencuat ke batu!)
        ((14.0, 464.0, -1.6), (32.0, 26.0, 0.35)),        # Adv 1 geyser gorge
        ((46.0, 960.0, -1.6), (72.0, 104.0, 0.35)),       # Adv 2 extended raft canyon river
        ((2.0, 1250.0, -1.6), (48.0, 42.0, 0.35)),        # Adv 2 folding bridge chasm pool
        ((42.0, 1334.0, -1.6), (46.0, 28.0, 0.35)),       # Adv 2 cryo creek
        ((58.0, 1555.0, -1.6), (72.0, 410.0, 0.35)),      # Fase 2 glacial river skimmer canal
    ]:
        add_box(bm_water, wc, ws, mat_idx=0)
    finalize_mesh(bm_water, "Ch2_FrostWater_River", [mats["frost_water"]], col_land)

    # 3. Zona 0 (240m: Climb 0.85 -> 10.6m Pine Summit -> Sweeping Natural Descent 10.6 -> 1.15m to Snow Keep Z=70)
    def _build_z0(bm_deck, bm_rocks, bm_snow, bm_dock, bm_flaps, bm_moss, bm_ice):
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (0, -142, 0.85), 16.5, 15.5, top_mat=0, side_mat=3, seed=11, bm_ice=bm_ice, add_ice=True, add_moss=True)
        # Climb 1 (-142..-92: 0.85 -> 3.8m) + Wide Flat Snow Brink Plaza (-95.5) so plates & sign never hang off cliff!
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss,
            [(0, -142, 0.85, 8.6), (-10, -116, 2.1, 8.2), (4, -104, 3.2, 7.6)],
            seed=10
        )
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, bm_flaps, None,
            [(4, -104, 3.2, 7.6), (0, -96, 3.8, 6.8), (0, -92, 3.8, 6.4)],
            seed=18, add_moss_pockets=False
        )
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (0, -95.5, 3.8), 7.6, 5.2, top_mat=0, side_mat=3, seed=16)
        # Rising Bridge Gorge Z = -92..-80 -> Receiving Threshold Plaza + Climb 2 (-80..-38: 5.4 -> 7.4m)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (0, -79.0, 5.4), 6.8, 4.6, top_mat=0, side_mat=3, seed=17)
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss,
            [(0, -80, 5.4, 5.4), (0, -68, 5.6, 5.4), (-6, -46, 7.2, 4.6), (-4, -38, 7.4, 5.4)],
            seed=12
        )
        # Geyser Cliff Step Z = -38..-24 -> Scenic Pine Summit Overlook (-24..+2: 10.4 -> 10.6m)!
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (-2, -16, 10.6), 11.5, 10.0, top_mat=0, side_mat=3, seed=13, bm_ice=None, add_ice=False, add_moss=True)
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss,
            [(-4, -24, 10.4, 7.2), (-2, -16, 10.6, 8.2), (0, 2, 10.4, 6.2), (4, 20, 7.0, 5.0), (0, 38, 3.6, 4.8)],
            seed=14
        )
        # Sweeping Downhill Timber Bridge (+38 -> +58: 3.6 -> 1.35m) -> SnowKeep Z=70
        add_wooden_pier(bm_dock, (0, 38, 3.6), (0, 58, 1.35), half_w=2.6, add_rails=True)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (0, 66, 1.15), 14.0, 12.5, top_mat=0, side_mat=3, seed=15, bm_ice=bm_ice, add_ice=False, add_moss=True)
        for rx, ry, rz, sx, sy, sz, yaw, sd in [
            (-16, -152, 0.9, 6.2, 6.0, 14.0, 0.3, 210),
            (16, -150, 1.0, 6.4, 6.2, 14.0, -0.4, 211),
        ]:
            if excess_to_any_walkway(rx, ry) >= 2.0:
                add_asymmetric_rock_ledge(bm_rocks, (rx, ry, rz), (sx, sy, sz), yaw=yaw, seed=sd)
        add_wooden_pier(bm_dock, (0, 58, 1.35), (0, 74, 1.18), half_w=3.8, add_rails=False)

    _make_zone_shell("Ch2_Zona0_SnowLanding", col_land, mats, _build_z0)

    # 4. Adventure 1 (420m): Goa Es Plaza (Z=101) -> Extended Goa Es (Z=118..294) -> Seesaw+Assist -> Exit Pendulum -> Geyser -> Station A (Z=490)
    def _build_a1(bm_deck, bm_rocks, bm_snow, bm_dock, bm_flaps, bm_moss, bm_ice):
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss,
            [(0, 74, 1.1, 9.0), (-10, 101, 1.4, 10.2)],
            seed=20
        )
        add_forest_plaza(
            bm_deck, bm_rocks, bm_moss, (-10.0, 101.5, 1.4),
            rx=18.0, ry=8.8, bottom_z=-38.0, segs=18, top_mat=0, side_mat=3,
            seed=21, bm_ice=bm_ice, add_ice=True, add_moss=True
        )
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, None, None,
            [(-4.6, 118.6, 1.6, 6.0), (-0.8, 124.5, 1.6, 8.6), (8.5, 125.8, 1.6, 9.2)],
            seed=21, flank_rocks=False, add_moss_pockets=False
        )
        # Extended Goa Es interior narrowed to half_w=4.8..5.0m so Pendulums, Wall & Slabs CANNOT be bypassed!
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss,
            [(32, 132, 1.6, 5.6), (50, 154, 1.8, 4.8), (52, 176, 1.8, 4.8), (50, 198, 2.0, 4.8), (46, 218, 2.0, 5.0),
             (34, 240, 3.8, 5.0), (24, 256, 4.2, 5.0), (15, 276, 2.2, 5.0), (10, 294, 2.0, 6.4)],
            seed=22, flank_rocks=False
        )
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss,
            [(10, 294, 2.0, 7.2), (-16, 336, 2.2, 6.8)],
            seed=23
        )
        # Exit Seesaw Gorge (Z=342..376) -> Assist Bridge
        add_wooden_pier(bm_dock, (-16, 340, 2.22), (-15, 353, 2.45), half_w=2.6, add_rails=True)
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss,
            [(-6, 376, 5.4, 6.5), (0, 412, 3.8, 4.8), (8, 444, 2.1, 5.2)],
            seed=24
        )
        add_wooden_pier(bm_dock, (8, 444, 2.08), (12, 454, 2.12), half_w=2.6, add_rails=True)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (22.5, 489.0, 0.4), 19.0, 14.0, top_mat=0, side_mat=3, seed=25, bm_ice=bm_ice, add_ice=True)
        add_wooden_pier(bm_dock, (18, 474, 0.45), (18, 492, 0.45), half_w=4.2, add_rails=False)

    _make_zone_shell("Ch2_Adventure1_WindingPeninsula", col_land, mats, _build_a1)
    build_crystal_ice_cavern(col_land, mats)

    # 5. Capsule Ride Fase 1 (Z=490..900) inside Crystal Coaster Ice Cavern
    add_coaster_track_mesh(col_land, col_props, mats, "Ch2_Coaster_Fase1", FASE1_COASTER_WAYPOINTS, mat_rail=mats["track_ref"])
    build_coaster1_ice_cavern(col_land, mats)

    # 6. Adventure 2 (450m): Action Raft -> 3 Narrow Pine Log Bridges -> Geyser + PingPong + Accordion + FoldBridge -> Moving Cryo Core Maze -> Station B2 (Z=1350)
    def _build_a2(bm_deck, bm_rocks, bm_snow, bm_dock, bm_flaps, bm_moss, bm_ice):
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (24.0, 901.0, 0.4), 19.0, 13.5, top_mat=0, side_mat=3, seed=50, bm_ice=bm_ice, add_ice=True)
        add_wooden_pier(bm_dock, (20, 898, 0.45), (27, 916, -0.2), half_w=3.0, add_rails=True)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (68, 1014, 1.4), 9.5, 9.0, top_mat=0, side_mat=3, seed=51, bm_ice=bm_ice, add_ice=True)
        # Stepping island hubs between 3 narrow Pine Log Chasm Bridges (no floor underneath logs!)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (55, 1030, 2.0), 6.2, 5.5, top_mat=0, side_mat=3, seed=52)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (43, 1054, 2.2), 6.2, 5.5, top_mat=0, side_mat=3, seed=53)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (29, 1080, 2.4), 6.2, 5.5, top_mat=0, side_mat=3, seed=54)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss, [(16, 1106, 2.2, 7.0), (12, 1130, 2.3, 6.4)], seed=55)
        # Varied Ascent Cliffs: Geyser 1 -> Mid Ledge (-2, 1166, 7.6) + Cryo Relic Drawbridge -> Upper Accordion Cliff
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (4, 1148, 5.8), 6.8, 6.2, top_mat=0, side_mat=3, seed=56)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (-2, 1166, 7.6), 6.8, 5.8, top_mat=0, side_mat=3, seed=57)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (-10, 1196, 8.8), 7.2, 11.0, top_mat=0, side_mat=3, seed=61)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (-14, 1228, 12.2), 8.2, 7.4, top_mat=0, side_mat=3, seed=58, bm_ice=bm_ice, add_ice=True)
        # Folding Ice Bridge chasm Z=1234..1266 -> Descending Cryo Core Maze (narrow 5m ridge!)
        add_forest_clearing_ribbon(
            bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss,
            [(20, 1266, 10.0, 6.2), (32, 1292, 4.0, 5.2), (36, 1312, 2.4, 5.0), (46, 1326, 2.4, 5.8)],
            seed=59
        )
        add_wooden_pier(bm_dock, (46, 1327, 1.8), (58, 1348, 0.45), half_w=2.8, add_rails=True)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (58, 1350, 0.4), 14.0, 12.5, top_mat=0, side_mat=3, seed=60, bm_ice=bm_ice, add_ice=True)

    _make_zone_shell("Ch2_Adventure2_WindingRapids", col_land, mats, _build_a2)

    # 7. Capsule Ride Fase 2 (Z=1350..1770)
    add_coaster_track_mesh(col_land, col_props, mats, "Ch2_Coaster_Fase2", FASE2_COASTER_WAYPOINTS, mat_rail=mats["lantern_amber"])

    # 8. Adventure 3 (470m): Crosswind Switchbacks -> Guarded Sequence -> Slammer Corridor -> Parallel Conduit Unlock -> Blizzard Turbin -> Station C2 (Z=2240)
    def _build_a3(bm_deck, bm_rocks, bm_snow, bm_dock, bm_flaps, bm_moss, bm_ice):
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (60, 1770, 0.4), 13.0, 12.0, top_mat=0, side_mat=3, seed=80, bm_ice=bm_ice, add_ice=True)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (48, 1790, 1.4), 7.5, 7.2, top_mat=0, side_mat=3, seed=81)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (26, 1818, 4.8), 7.5, 7.2, top_mat=0, side_mat=3, seed=82)
        add_wooden_pier(bm_dock, (28, 1822, 4.85), (64, 1854, 5.2), half_w=2.6, add_rails=True)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (66, 1858, 5.2), 7.5, 7.2, top_mat=0, side_mat=3, seed=83)
        add_wooden_pier(bm_dock, (62, 1862, 5.25), (36, 1898, 6.4), half_w=2.6, add_rails=True)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss, [(34, 1900, 6.4, 7.2), (48, 1924, 7.6, 6.8)], seed=84)
        # Gap Z=1932..1948 Sequence Drawbridge -> Tight 5.0m Slammer Corridor
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss, [(52, 1948, 8.0, 5.0), (52, 2014, 8.0, 5.0)], seed=85)
        # Parallel Cliffside Conduit Unlock (two 4.3m wide ledges across open central rift — clear co-op sightline!)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss, [(52, 2014, 8.0, 4.6), (41, 2030, 8.0, 4.3), (41, 2052, 8.0, 4.3)], flank_rocks=False, seed=86)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss, [(41, 2068, 8.0, 4.3), (41, 2124, 8.0, 4.3), (56, 2138, 8.0, 4.8)], flank_rocks=False, seed=87)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss, [(52, 2014, 8.0, 4.6), (63, 2030, 8.0, 4.3), (63, 2088, 8.0, 4.3)], flank_rocks=False, seed=88)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss, [(63, 2106, 8.0, 4.3), (63, 2124, 8.0, 4.3), (56, 2138, 8.0, 4.8)], flank_rocks=False, seed=89)
        # Blizzard Turbin Summit & Ring Landing
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (58, 2150, 8.0), 9.5, 9.0, top_mat=0, side_mat=3, seed=90)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss, [(72, 2210, 4.2, 7.6), (92, 2240, 0.4, 9.2)], seed=91)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (92, 2240, 0.4), 14.0, 12.5, top_mat=0, side_mat=3, seed=92, bm_ice=bm_ice, add_ice=True)

    _make_zone_shell("Ch2_Adventure3_WindingCliffs", col_land, mats, _build_a3)

    # 9. Capsule Ride Fase 3 Dual Track (Z=2240..2810)
    track_a_pts = [(x - 5.5, y, z) for (x, y, z) in FASE3_CENTERLINE]
    track_b_pts = [(x + 5.5, y, z) for (x, y, z) in FASE3_CENTERLINE]
    add_coaster_track_mesh(col_land, col_props, mats, "Ch2_Coaster_Fase3_A", track_a_pts, half_w=3.8, mat_rail=mats["track_ref"])
    add_coaster_track_mesh(col_land, col_props, mats, "Ch2_Coaster_Fase3_B", track_b_pts, half_w=3.8, mat_rail=mats["lantern_amber"])

    # 10. Adventure 4 (360m): Mutual-Dependency Y-Fork Melt Canyon -> Merge -> Twin Victory Seals -> Border Gate Ch.3 (Z=3158)
    def _build_a4(bm_deck, bm_rocks, bm_snow, bm_dock, bm_flaps, bm_moss, bm_ice):
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (92, 2812, 1.4), 13.0, 11.5, top_mat=1, side_mat=3, seed=110)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, bm_flaps, bm_moss, [(92, 2824, 1.4, 8.0), (92, 2874, 2.2, 8.6)], base_mat=2, snow_mat_idx=1, seed=111)
        # West Fork (Poly: Geyser -> 6-row Floating Pattern Ice Gap Z=2920..2954 -> Crawl -> Olly Telekinesis Drawbridge Z=3024..3046)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, None, None, [(92, 2874, 2.2, 5.2), (62, 2920, 2.4, 5.2)], base_mat=2, arid=True, seed=112)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, None, None, [(62, 2954, 2.4, 4.8), (62, 3024, 2.4, 4.8)], base_mat=2, arid=True, seed=113)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, None, None, [(66, 3046, 2.4, 5.0), (92, 3082, 2.4, 5.4)], base_mat=2, arid=True, seed=114)
        # East Fork (Olly: ChasmPineLog1 Z=2914..2942 -> DualSlideSlabs -> ChasmPineLog2 Z=2994..3024 -> Dock -> Merge)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, None, None, [(92, 2874, 2.2, 5.2), (116, 2912, 2.4, 5.2)], base_mat=2, arid=True, seed=115)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, None, None, [(122, 2942, 2.4, 4.8), (122, 2994, 2.4, 4.8)], base_mat=2, arid=True, seed=116)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, None, None, [(114, 3024, 2.4, 5.4), (92, 3082, 2.4, 5.4)], base_mat=2, arid=True, seed=117)
        add_forest_plaza(bm_deck, bm_rocks, bm_moss, (92, 3158, 2.4), 15.0, 14.0, top_mat=2, side_mat=3, seed=118)
        add_forest_clearing_ribbon(bm_deck, bm_rocks, bm_snow, None, None, [(92, 3082, 2.4, 8.8), (92, 3158, 2.4, 10.0)], base_mat=2, arid=True, seed=119)

    _make_zone_shell("Ch2_Adventure4_WindingDelta", col_land, mats, _build_a4)

    # Modular Landmark & Obstacle Prop Previews placed accurately along the lengthened Valley!
    snow_props.build_glacial_pendulum(col_props, mats, prop_helpers, "Ch2_GlacialPendulum_Preview1", location=(52, 166, 1.8), rotation=(0, 0, math.radians(-10)), span_half_w=5.0)
    snow_props.build_glacial_pendulum(col_props, mats, prop_helpers, "Ch2_GlacialPendulum_Preview2", location=(51, 186, 1.9), rotation=(0, 0, math.radians(6)), span_half_w=5.0)
    snow_props.build_cracked_ice_boulder(col_props, mats, prop_helpers, "Ch2_CrackedIceBoulder_Z0Preview", location=(-2, -58, 6.2))
    snow_props.build_frost_drawbridge_deck(col_props, mats, prop_helpers, "Ch2_FrostDrawbridge_Z0Preview", location=(0, -86, 4.6))
    snow_props.build_snow_wind_emitter(col_props, mats, prop_helpers, "Ch2_SnowWindEmitter_Z3Preview", location=(46, 1838, 5.0))
    snow_props.build_frost_arch_beam(col_props, mats, prop_helpers, "Ch2_FrostArchBeam_RiverPreview", location=(42, 944, -0.4), rotation=(0, 0, math.radians(-42)), span_w=13.5, clearance_h=1.95)
    snow_props.build_ice_geyser_pad(col_props, mats, prop_helpers, "Ch2_IceGeyser_Z0Preview", location=(-4, -38, 7.4))
    snow_props.build_frost_pine_log(col_props, mats, prop_helpers, "Ch2_FrostPineLog_Preview", location=(49, 1042, 2.2), rotation=(math.pi * 0.5, 0, math.radians(-26)))
    snow_props.build_cryo_core_orb(col_props, mats, prop_helpers, "Ch2_CryoCore_Preview", location=(26, 1304, 2.4))
    snow_props.build_frozen_relic_pedestal(col_props, mats, prop_helpers, "Ch2_FrozenRelic_Preview", location=(44, 1326, 2.4))
    snow_props.build_blizzard_wind_turbin(col_props, mats, prop_helpers, "Ch2_BlizzardWindTurbin_Preview", location=(58, 2150, 8.0))

    build_wooden_glider_prop(col_props, mats, "Ch2_WoodenGlider_Z0", location=(0, -141, 0.88), rotation=(math.radians(-6), math.radians(5), math.radians(-14)))
    build_star_checkpoint_pad(col_props, mats, "Ch2_StarCheckpoint_Z0", location=(0, -135, 0.86))
    build_reunion_snow_keep(col_props, mats, location=(0, 70, 1.1))
    build_coastal_station_arch(col_props, mats, "Ch2_StationA_Arch", location=(18, 490, 0.4))
    build_coastal_station_arch(col_props, mats, "Ch2_StationB1_Arch", location=(20, 889, 0.4))
    build_coastal_station_arch(col_props, mats, "Ch2_StationB2_Arch", location=(58, 1350, 0.4))
    build_coastal_station_arch(col_props, mats, "Ch2_StationC1_Arch", location=(60, 1770, 0.4))
    build_coastal_station_arch(col_props, mats, "Ch2_StationC2_Arch", location=(92, 2240, 0.4))
    build_coastal_station_arch(col_props, mats, "Ch2_StationD_Arch", location=(92, 2810, 1.4))
    build_border_gate_ch3(col_props, mats, location=(92, 3158, 2.4))
    build_waterwheel_seesaw(col_props, mats, location=(-14, 356, 2.2), rotation=(0, 0, math.radians(-15)))
    build_river_raft(col_props, mats, location=(42, 956, -1.6), rotation=(0, 0, math.radians(-42)))
    build_winter_fence(col_props, mats, "Ch2_WinterFence_Z0Overlook", location=(-11.0, -16, 10.6), yaw=math.radians(82))
    build_winter_fence(col_props, mats, "Ch2_WinterFence_Adv1", location=(-16, 334, 2.2), yaw=0)
    build_giant_scroll_wave(col_props, mats, "Ch2_GiantScrollWave_Z0", location=(19.5, -104, 3.2), yaw=0.45, scale=1.05)
    build_origami_stag(col_props, mats, "Ch2_OrigamiStag_Z0", location=(-7.0, -14, 10.6), yaw=1.05, scale=1.1)
    build_crystal_star_flower(col_props, mats, "Ch2_StarFlower_Cave", location=(42, 188, 4.0), rot=(1.35, 0.0, 0.5), scale=1.2)
    step_d = Vector((0.95, 0.30, 0.0)).normalized()
    side_d = Vector((-step_d.y, step_d.x, 0.0))
    for r_i in range(5):
        row_c = Vector((11.5, 126.5, 1.6)) + step_d * (r_i * 4.5)
        for lane_s in (-1.0, 1.0):
            blk_pos = row_c + side_d * (lane_s * 2.1)
            build_floating_ice_block_prop(
                col_props, mats, f"Ch2_FloatingIceBlock_Preview_{r_i}_{'L' if lane_s < 0 else 'R'}",
                location=(blk_pos.x, blk_pos.y, blk_pos.z),
                rotation=(0.0, 0.0, math.radians((r_i * 90) + (180 if lane_s > 0 else 90))),
                scale=1.0, seed=71 + r_i * 3 + (0 if lane_s < 0 else 1)
            )

    monolith_spots = [
        (-112, -90, 58.0, 14.0, 0.3), (118, -60, 62.0, 15.0, -0.5),
        (-118, 200, 66.0, 14.5, 0.4), (128, 220, 64.0, 15.0, -0.4),
        (-102, 670, 68.0, 14.5, 0.6), (144, 730, 66.0, 14.5, -0.5),
        (-90, 1120, 64.0, 14.0, 0.5), (168, 1240, 68.0, 15.0, -0.6),
        (-74, 1980, 68.0, 15.0, 0.2), (186, 2110, 70.0, 15.0, -0.7), (218, 2560, 72.0, 16.0, 0.4),
    ]
    for i, (mx, my, mh, mr, myaw) in enumerate(monolith_spots):
        mz = sample_valley_height(mx, my) - 9.0
        build_mountain_monolith(col_props, mats, f"Ch2_MountainMonolith_{i + 1}", location=(mx, my, mz), height=mh, radius=mr, yaw=myaw)

    snow_pine_spots = [
        (-14, -128, 1.3), (11, -126, 1.3), (17, -72, 5.2), (-13, -18, 10.6),
        (-102, -105, sample_valley_height(-102, -105)), (106, -95, sample_valley_height(106, -95)),
        (-110, 340, sample_valley_height(-110, 340)), (118, 380, sample_valley_height(118, 380)),
    ]
    for i, loc in enumerate(snow_pine_spots):
        if dist_to_any_walkway(loc[0], loc[1]) >= 6.8:
            build_snow_pine_tree(col_props, mats, f"Ch2_SnowPine_{i + 1}", location=loc, height=8.8)

    build_tall_birch_tree(col_props, mats, "Ch2_TallBirch_1", location=(-11.5, -12, 10.6), height=16.0)
    build_bare_silhouette_tree(col_props, mats, "Ch2_BareSilhouette_1", location=(-15, 102, 1.4), height=8.5)
    build_woven_lantern(col_props, mats, "Ch2_WovenLantern_1", location=(-10, -20, 10.6), spawn_light=True)
    build_cutout_snowflake(col_props, mats, "Ch2_CutoutSnowflake_1", location=(-12, -16, 16.5), scale=1.3, rot=(1.1, 0.2, 0.0))
    build_scroll_cloud(col_props, mats, "Ch2_ScrollCloud_1", location=(-52, 165, 36), scale=1.8, yaw=0.2)
    for ci, (cx_m, cy_m, cz_m, cs_m, cyaw_m) in enumerate([
        (-52, -95, -16.0, 2.4, 0.3), (54, -75, -18.0, 2.6, -0.4),
        (-56, 360, -17.0, 2.5, 0.2), (76, 690, -19.0, 2.8, -0.3),
        (-42, 1180, -17.0, 2.5, 0.5), (112, 1560, -18.0, 2.8, -0.2),
    ]):
        build_scroll_cloud(col_props, mats, f"Ch2_ChasmMist_{ci + 1}", location=(cx_m, cy_m, cz_m), scale=cs_m, yaw=cyaw_m)


def build_kit_showcase(col_kit, mats):
    """Dry exhibition courtyard at X=-380m with every Natural Snow Forest & New Snow Prop zeroed for export."""
    x = -380.0
    prop_helpers = (create_empty, finalize_mesh, add_box, add_cylinder)
    bm_d, bm_r = bmesh.new(), bmesh.new()
    add_forest_clearing_ribbon(bm_d, bm_r, None, None, None, [(x, -60, 0.0, 24.0), (x, 360, 0.0, 24.0)], bottom_z=-4.0, flank_rocks=False, add_moss_pockets=False)
    finalize_mesh(bm_d, "Showcase_Dry_Ground_Base", [mats["snow_soft"], mats["frost_sand"], mats["dry_rock"], mats["indigo_cliff"]], col_kit)
    bm_r.free()

    build_reunion_snow_keep(col_kit, mats, location=(x, -45, 0))
    build_coastal_station_arch(col_kit, mats, "Kit_Station_Arch", location=(x, -25, 0))
    build_skydrop_parachute_prop(col_kit, mats, location=(x - 10, -5, 0))
    build_wooden_glider_prop(col_kit, mats, "Ch2_WoodenGlider", location=(x, -5, 0))
    build_buoy_trampoline(col_kit, mats, location=(x, 8, 0))
    build_coral_wind_geyser(col_kit, mats, location=(x, 18, 0))
    build_waterwheel_seesaw(col_kit, mats, location=(x, 30, 0))
    build_river_raft(col_kit, mats, location=(x, 44, 0))
    build_pearl_orb_and_socket(col_kit, mats, orb_loc=(x, 54, 0), sock_loc=(x, 62, 0))
    build_driftwood_hazard(col_kit, mats, location=(x, 74, 0))
    build_pendulum_arch(col_kit, mats, location=(x, 86, 0))
    build_dual_wind_beacon(col_kit, mats, location=(x, 98, 0))
    build_coaster_support_pylon(col_kit, mats, location=(x, 110, 0))
    build_slam_button(col_kit, mats, location=(x, 122, 0))
    build_border_gate_ch3(col_kit, mats, location=(x, 136, 0))
    build_snow_pine_tree(col_kit, mats, "Kit_SnowPine_Tree", location=(x, 152, 0))
    build_tall_birch_tree(col_kit, mats, "Kit_TallBirch_Tree", location=(x, 164, 0))
    build_bare_silhouette_tree(col_kit, mats, "Kit_BareSilhouette_Tree", location=(x, 174, 0))
    build_indigo_boulder(col_kit, mats, "Kit_IndigoBoulder", location=(x, 184, 0))
    build_woven_lantern(col_kit, mats, "Kit_WovenLantern", location=(x, 194, 0))
    build_winter_fence(col_kit, mats, "Kit_WinterFence", location=(x, 202, 0))
    build_accordion_ramp(col_kit, mats, "Kit_AccordionRamp", location=(x, 212, 0))
    build_giant_scroll_wave(col_kit, mats, "Kit_GiantScrollWave", location=(x, 224, 0))
    build_origami_stag(col_kit, mats, "Kit_OrigamiStag", location=(x, 236, 0))
    build_crystal_star_flower(col_kit, mats, "Kit_CrystalStarFlower", location=(x, 244, 1.5))
    build_floating_ice_block_prop(col_kit, mats, "Ch2_FloatingIceBlock", location=(x, 254, 3.6))
    build_star_checkpoint_pad(col_kit, mats, "Kit_StarCheckpointPad", location=(x, 252, 0))
    build_scroll_cloud(col_kit, mats, "Kit_ScrollCloud", location=(x, 264, 2.0), scale=0.6)
    build_cutout_snowflake(col_kit, mats, "Kit_CutoutSnowflake", location=(x, 274, 2.0), scale=0.8)
    # 7 New Authentic Snow-Themed Obstacles Row (Y = 286 .. 354):
    snow_props.build_glacial_pendulum(col_kit, mats, prop_helpers, "Ch2_GlacialPendulum", location=(x, 288, 0), span_half_w=5.1)
    snow_props.build_cryo_core_orb(col_kit, mats, prop_helpers, "Ch2_CryoCore_Orb", location=(x, 300, 0))
    snow_props.build_frozen_relic_pedestal(col_kit, mats, prop_helpers, "Ch2_FrozenRelic_Pedestal", location=(x, 308, 0))
    snow_props.build_ice_geyser_pad(col_kit, mats, prop_helpers, "Ch2_IceGeyser_Pad", location=(x, 318, 0))
    snow_props.build_frost_pine_log(col_kit, mats, prop_helpers, "Ch2_FrostPineLog", location=(x, 328, 1.5))
    snow_props.build_frost_arch_beam(col_kit, mats, prop_helpers, "Ch2_FrostArchBeam", location=(x, 338, 0), span_w=10.6, clearance_h=1.22)
    snow_props.build_frost_arch_beam(col_kit, mats, prop_helpers, "Ch2_FrostArchBeam_River", location=(x, 346, 0), span_w=13.8, clearance_h=1.95)
    snow_props.build_blizzard_wind_turbin(col_kit, mats, prop_helpers, "Ch2_BlizzardWindTurbin", location=(x, 355, 0))
    snow_props.build_snow_wind_emitter(col_kit, mats, prop_helpers, "Ch2_SnowWindEmitter", location=(x, 365, 0))
    snow_props.build_frost_drawbridge_deck(col_kit, mats, prop_helpers, "Ch2_FrostDrawbridge_Deck", location=(x, 378, 0.5))
    snow_props.build_cracked_ice_boulder(col_kit, mats, prop_helpers, "Ch2_CrackedIceBoulder", location=(x, 392, 0))


def setup_snow_twilight_lighting(col_env):
    """Periwinkle-Lavender Twilight Sky + Soft Cool Distance Volume Haze for deep Tearaway forest layering."""
    world = bpy.data.worlds.get("SnowTwilightWorld") or bpy.data.worlds.new("SnowTwilightWorld")
    bpy.context.scene.world = world
    world.use_nodes = True
    wnodes = world.node_tree.nodes
    wlinks = world.node_tree.links
    wnodes.clear()
    wout = wnodes.new("ShaderNodeOutputWorld")
    bg = wnodes.new("ShaderNodeBackground")
    tex_coord = wnodes.new("ShaderNodeTexCoord")
    sep_xyz = wnodes.new("ShaderNodeSeparateXYZ")
    ramp = wnodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.0
    ramp.color_ramp.elements[0].color = (0.78, 0.76, 0.90, 1.0)
    mid = ramp.color_ramp.elements.new(0.28)
    mid.color = (0.50, 0.47, 0.74, 1.0)
    ramp.color_ramp.elements[-1].position = 0.78
    ramp.color_ramp.elements[-1].color = (0.28, 0.25, 0.48, 1.0)
    bg.inputs["Strength"].default_value = 0.88
    wlinks.new(tex_coord.outputs["Generated"], sep_xyz.inputs["Vector"])
    wlinks.new(sep_xyz.outputs["Z"], ramp.inputs["Fac"])
    wlinks.new(ramp.outputs["Color"], bg.inputs["Color"])
    wlinks.new(bg.outputs["Background"], wout.inputs["Surface"])

    # Enable subtle distance mist in EEVEE if World mist/fog is supported cleanly
    if hasattr(bpy.context.scene.world, "mist_settings"):
        bpy.context.scene.world.mist_settings.start = 28.0
        bpy.context.scene.world.mist_settings.depth = 140.0

    sun_data = bpy.data.lights.new(name="SnowTwilightSun", type='SUN')
    sun_data.energy = 2.6
    sun_data.color = (0.94, 0.92, 1.0)
    sun_obj = bpy.data.objects.new(name="SnowTwilightSun", object_data=sun_data)
    sun_obj.rotation_euler = (math.radians(44.0), math.radians(18.0), math.radians(135.0))
    link_to_collection(sun_obj, col_env)

    cam_data = bpy.data.cameras.new(name="PreviewCam")
    cam_data.clip_start = 0.5
    cam_data.clip_end = 4500.0
    cam_obj = bpy.data.objects.new(name="PreviewCam", object_data=cam_data)
    cam_obj.location = (-4.0, -34.0, 9.5)
    cam_obj.rotation_euler = (math.radians(74.0), 0.0, math.radians(-12.0))
    link_to_collection(cam_obj, col_env)
    bpy.context.scene.camera = cam_obj


def run_strict_audit():
    floating = []
    loose_verts = []
    missing_mats = []
    smooth_faces = 0
    for obj in bpy.data.objects:
        if obj.type != 'MESH':
            continue
        mesh = obj.data
        if len(mesh.materials) == 0:
            missing_mats.append(obj.name)
        for p in mesh.polygons:
            if p.use_smooth:
                smooth_faces += 1
        if obj.name.endswith("_SnowDeck") or obj.name == "Ch2_Mainland_ValleyTerrain":
            min_z = min((obj.matrix_world @ v.co).z for v in mesh.vertices)
            if min_z > -3.0:
                floating.append((obj.name, round(min_z, 2)))
        used = set()
        for p in mesh.polygons:
            for vi in p.vertices:
                used.add(vi)
        if len(used) < len(mesh.vertices):
            loose_verts.append((obj.name, len(mesh.vertices) - len(used)))

    clip_violations = 0
    for obj in bpy.data.objects:
        if obj.type == 'MESH' and obj.name.endswith("_SnowDeck"):
            # Only audit actual playable deck top polygons (material_index 0,1,2), excluding cliff-slope skirts (3,4)
            top_vert_indices = {vi for p in obj.data.polygons if p.material_index in (0, 1, 2) and p.normal.z > 0.45 for vi in p.vertices}
            for vi in top_vert_indices:
                w = obj.matrix_world @ obj.data.vertices[vi].co
                if w.z >= 0.0:
                    vh = sample_valley_height(w.x, w.y)
                    if vh >= w.z - 0.15:
                        clip_violations += 1

    path_blockers = []
    for obj in bpy.data.objects:
        if obj.parent is not None and obj.name.startswith(("Ch2_SnowPine_", "Ch2_TallBirch_", "Ch2_BareSilhouette_", "Ch2_WovenLantern_", "Ch2_GiantScrollWave_")) and obj.parent.name.startswith(("Ch2_SnowPine_", "Ch2_TallBirch_", "Ch2_BareSilhouette_", "Ch2_WovenLantern_", "Ch2_GiantScrollWave_")) is False:
            continue
        if obj.type == 'EMPTY' and obj.name.startswith(("Ch2_SnowPine_", "Ch2_TallBirch_", "Ch2_BareSilhouette_", "Ch2_WovenLantern_", "Ch2_GiantScrollWave_")):
            d = dist_to_any_walkway(obj.location.x, obj.location.y)
            if d < 5.0:
                path_blockers.append((obj.name, round(d, 2)))

    print(
        f"[CH2 TEARAWAY FOREST CANYON AUDIT] meshes={sum(1 for o in bpy.data.objects if o.type=='MESH')} "
        f"floatingTerrain={len(floating)} {floating} | "
        f"terrainClipsDeck={clip_violations} | pathBlockers={len(path_blockers)} {path_blockers} | "
        f"looseVerts={len(loose_verts)} {loose_verts} | "
        f"smoothFaces={smooth_faces} | missingMats={len(missing_mats)} {missing_mats}"
    )


def build_all():
    clear_scene()
    col_land = get_or_create_collection("01_Mainland_Adventure_Layout")
    col_props = get_or_create_collection("01B_Scene_Props_Placement", col_land)
    col_kit = get_or_create_collection("02_Modular_Kit_Showcase")
    col_env = get_or_create_collection("03_Lighting_And_Camera")

    mats = build_palette()
    build_mainland_zones(col_land, col_props, mats)
    build_kit_showcase(col_kit, mats)
    setup_snow_twilight_lighting(col_env)
    run_strict_audit()

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[CH2 SNOW CANYON BLEND] Saved -> {BLEND_PATH}")


if __name__ == "__main__":
    build_all()
