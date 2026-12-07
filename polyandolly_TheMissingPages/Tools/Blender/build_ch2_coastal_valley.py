"""Build Chapter 2: Lush Valley & Coastal Plains (.blend master kit & Tearaway mainland v4).

Tearaway Papercraft Overhaul (v4):
1. Zero Terrain Clipping & Carved Turquoise Waterways:
   - Valley basin floor sits strictly at Z = -1.35m..-1.10m (or carved riverbeds at -4.2m),
     while playable Tearaway GrassDecks sit elevated at +1.4m..+8.5m with multi-tier
     cardboard-layered CliffSkirts (-6.8m anchored).
   - Carved cove lagoons & rivers flow right under Adv1 Buoy/WaterwheelSeesaw,
     Adv2 CoopRiverRaft/Rapids, and Fase 2 River Skimmer Coaster.
2. Chunky Sculpted Tearaway Terraces + Unmistakable Cream Path Ribbons & Docks:
   - Smooth Catmull-Rom S-curve terraces with rounded obstacle plazas, cream-paper
     center trails framed by sandstone curbs, wooden pier boardwalks & rope railings.
   - Zero floating obstacles: Adv1 WaterwheelSeesaw docks flush onto entry/exit timber
     piers across a flowing emerald river; Adv2 PearlBridge & Adv3 PendulumArch sit flush
     on sculpted canyon decks.
3. True Tearaway Multi-Layer Modular Props (`02_Modular_Kit_Showcase`) + Origami Clouds
   + Waterfalls + Coastal Sailboats + Layered Paper Foliage.
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch2_coastal_valley_kit.blend")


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
        "grass_bright": make_mat("Mat_Ch2_ValleyGrass", (0.20, 0.72, 0.26, 1.0), roughness=0.82),
        "grass_mid": make_mat("Mat_Ch2_MeadowMoss", (0.11, 0.42, 0.16, 1.0), roughness=0.88),
        "grass_deep": make_mat("Mat_Ch2_ValleyBasin", (0.07, 0.28, 0.13, 1.0), roughness=0.90),
        "path_cream": make_mat("Mat_Ch2_PathCream", (0.96, 0.90, 0.72, 1.0), roughness=0.78),
        "path_curb": make_mat("Mat_Ch2_PathCurb", (0.76, 0.50, 0.30, 1.0), roughness=0.84),
        "kraft_tan": make_mat("Mat_Ch2_KraftCardboard", (0.72, 0.49, 0.28, 1.0), roughness=0.84),
        "sand": make_mat("Mat_Ch2_BeachSand", (0.94, 0.81, 0.48, 1.0), roughness=0.86),
        "wet_sand": make_mat("Mat_Ch2_WetSand", (0.64, 0.49, 0.28, 1.0), roughness=0.76),
        "limestone": make_mat("Mat_Ch2_Limestone", (0.85, 0.78, 0.66, 1.0), roughness=0.82),
        "cliff_slate": make_mat("Mat_Ch2_CliffSlate", (0.39, 0.44, 0.50, 1.0), roughness=0.86),
        "water": make_mat("Mat_Ch2_CoastalWater", (0.05, 0.64, 0.82, 1.0), roughness=0.14, alpha=0.86),
        "foam": make_mat("Mat_Ch2_WaterFoam", (0.96, 0.99, 1.00, 1.0), roughness=0.45),
        "pier_wood": make_mat("Mat_Ch2_PierWood", (0.60, 0.34, 0.16, 1.0), roughness=0.78),
        "dark_timber": make_mat("Mat_Ch2_DarkTimber", (0.30, 0.17, 0.09, 1.0), roughness=0.84),
        "rope": make_mat("Mat_Ch2_Rope", (0.86, 0.72, 0.44, 1.0), roughness=0.90),
        "beacon_red": make_mat("Mat_Ch2_BeaconRed", (0.92, 0.19, 0.15, 1.0), roughness=0.60),
        "beacon_white": make_mat("Mat_Ch2_BeaconWhite", (0.98, 0.95, 0.89, 1.0), roughness=0.72),
        "gold_glow": make_mat("Mat_Ch2_PearlGold", (1.0, 0.78, 0.16, 1.0), roughness=0.35, emission=(1.0, 0.74, 0.16, 1.0), emission_strength=2.2),
        "cyan_glow": make_mat("Mat_Ch2_CoralCyan", (0.08, 0.88, 0.95, 1.0), roughness=0.35, emission=(0.12, 0.88, 0.98, 1.0), emission_strength=1.8),
        "coral_pink": make_mat("Mat_Ch2_CoralPink", (0.96, 0.31, 0.48, 1.0), roughness=0.68),
        "palm_leaf": make_mat("Mat_Ch2_PalmLeaf", (0.24, 0.74, 0.20, 1.0), roughness=0.76),
        "dry_grass": make_mat("Mat_Ch2_DryGrass", (0.76, 0.61, 0.22, 1.0), roughness=0.86),
        "arid_earth": make_mat("Mat_Ch2_AridEarth", (0.80, 0.45, 0.21, 1.0), roughness=0.86),
        "canyon_rock": make_mat("Mat_Ch2_CanyonRock", (0.58, 0.26, 0.15, 1.0), roughness=0.84),
        "track_ref": make_mat("Mat_Ch2_TrackRef", (0.10, 0.76, 0.96, 1.0), roughness=0.45, alpha=0.76),
        "cloud_paper": make_mat("Mat_Ch2_PaperCloud", (0.99, 0.98, 0.95, 1.0), roughness=0.90),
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
    faces_idx = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    for fi in faces_idx:
        f = bm.faces.new([bvs[i] for i in fi])
        f.material_index = mat_idx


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
        f = bm.faces.new((bot_v[i], bot_v[ni], top_v[ni], top_v[i]))
        f.material_index = mat_idx
    if radius_bot > 0.001:
        fb = bm.faces.new(list(reversed(bot_v)))
        fb.material_index = mat_idx
    if radius_top > 0.001:
        ft = bm.faces.new(top_v)
        ft.material_index = mat_idx


def add_wooden_pier(bm_wood, p0_xyz, p1_xyz, half_w=2.4, add_rails=True, post_spacing=4.2, mat_plank=0, mat_timber=1, mat_rope=2):
    """Builds a grounded Tearaway timber dock/bridge with plank slats, pilings down to -6.5m, & rope posts."""
    p0 = Vector(p0_xyz)
    p1 = Vector(p1_xyz)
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
    # Longitudinal stringer beams under deck
    for sgn in (-0.72, 0.72):
        beam_c = mid + right_xy * (half_w * sgn) + Vector((0, 0, -0.20))
        add_box(bm_wood, beam_c, (length + 0.35, 0.34, 0.34), mat_idx=mat_timber, rot_euler=rot)

    # Individual timber cross-planks (tactile papercraft relief)
    n_planks = max(2, int(round(length / 0.85)))
    for i in range(n_planks):
        t = (i + 0.5) / n_planks
        c = p0.lerp(p1, t)
        add_box(bm_wood, c + Vector((0, 0, -0.02)), (0.72, half_w * 2.0, 0.16), mat_idx=mat_plank, rot_euler=rot)

    # Grounded pilings & handrail posts down to seabed/riverbed (-6.5m)
    n_posts = max(2, int(round(length / post_spacing)) + 1)
    rail_pts_l, rail_pts_r = [], []
    for i in range(n_posts):
        t = i / float(n_posts - 1)
        c = p0.lerp(p1, t)
        for side, lst in ((-1.0, rail_pts_l), (1.0, rail_pts_r)):
            px = c + right_xy * (side * (half_w - 0.12))
            piling_h = max(1.0, px.z - (-6.5))
            add_cylinder(bm_wood, (px.x, px.y, -6.5 + piling_h * 0.5 - 0.1), 0.24, 0.20, piling_h, segs=6, mat_idx=mat_timber)
            if add_rails:
                add_box(bm_wood, (px.x, px.y, px.z + 0.55), (0.24, 0.24, 1.15), mat_idx=mat_timber)
                add_box(bm_wood, (px.x, px.y, px.z + 1.16), (0.30, 0.30, 0.12), mat_idx=mat_rope)
                lst.append(Vector((px.x, px.y, px.z + 0.92)))

    if add_rails and len(rail_pts_l) >= 2:
        for lst in (rail_pts_l, rail_pts_r):
            for i in range(len(lst) - 1):
                a, b = lst[i], lst[i + 1]
                d = b - a
                if d.length > 0.1:
                    r_yaw = math.atan2(d.y, d.x)
                    r_pitch = -math.asin(max(-0.98, min(0.98, d.z / d.length)))
                    add_box(bm_wood, (a + b) * 0.5, (d.length, 0.12, 0.12), mat_idx=mat_rope, rot_euler=(0.0, r_pitch, r_yaw))


# ==============================================================================
# CARVED MAINLAND TERRAIN HEIGHTFIELD (STRICTLY BELOW PLAYABLE DECKS)
# ==============================================================================

SPINE_POINTS = [
    (-160.0, 0.0),
    (0.0, 0.0),
    (55.0, -24.0),
    (115.0, 26.0),
    (215.0, 18.0),
    (615.0, 20.0),
    (715.0, 46.0),
    (775.0, 12.0),
    (860.0, 58.0),
    (1270.0, 60.0),
    (1360.0, 48.0),
    (1440.0, 96.0),
    (1510.0, 92.0),
    (2070.0, 92.0),
    (2150.0, 114.0),
    (2230.0, 82.0),
    (2320.0, 92.0),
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


def sample_valley_height(x, y):
    """Keeps playable corridor basin strictly at -1.25m or carved riverbed (-4.2m), NEVER intersecting decks (+1.4..+8.5m)."""
    cx = valley_spine_x(y)
    dx = x - cx
    adx = abs(dx)

    wave_hi = (
        math.sin(x * 0.048 + y * 0.029) * 2.4
        + math.cos(x * 0.024 - y * 0.041) * 1.9
        + math.sin((x + y) * 0.098) * 0.65
    )

    # Wide corridor floor strictly below playable terraces (play decks >= +1.2m; Zona0 beach decks >= +0.8m)
    corridor_half_w = 64.0
    coast_mask = smoothstep(-105.0, 28.0, y)
    dry_rise = smoothstep(1950.0, 2290.0, y) * 0.90

    # Baseline basin height: seabed -3.8m at twin coves, -1.25m in emerald valley, -0.35m in dry delta
    basin_floor = -3.8 * (1.0 - coast_mask) - 1.25 * coast_mask + dry_rise

    # Carve Adventure 1 cove lagoon under Buoy jump (Y: 44..72) & flowing river under Waterwheel Seesaw (Y: 132..172)
    adv1_lagoon = smoothstep(40.0, 52.0, y) * (1.0 - smoothstep(68.0, 80.0, y))
    adv1_river = smoothstep(132.0, 144.0, y) * (1.0 - smoothstep(166.0, 178.0, y))
    basin_floor -= (1.0 - smoothstep(12.0, 62.0, adx)) * 2.8 * adv1_lagoon
    basin_floor -= (1.0 - smoothstep(14.0, 66.0, adx)) * 2.9 * adv1_river

    # Carve Adventure 2 deep river gorge (Y: 615..860) + Fase 2 River Skimmer bay (Y: 865..1260)
    rapids_mask = smoothstep(608.0, 645.0, y) * (1.0 - smoothstep(835.0, 868.0, y))
    skimmer_bay = smoothstep(880.0, 935.0, y) * (1.0 - smoothstep(1210.0, 1265.0, y))
    basin_floor -= (1.0 - smoothstep(14.0, 64.0, adx)) * 3.1 * rapids_mask
    basin_floor -= (1.0 - smoothstep(14.0, 60.0, adx)) * 2.9 * skimmer_bay

    # Carve Twin Cove bay opening (Y < -14)
    if y < -14.0:
        bay_open = smoothstep(-14.0, -95.0, y)
        basin_floor = basin_floor * (1.0 - bay_open) + (-3.8) * bay_open

    # Stepped outer Tearaway valley hills strictly outside corridor_half_w (adx > 64m)
    hill_t = clamp01((adx - corridor_half_w) / 108.0)
    raw_hill = (hill_t ** 1.32) * (30.0 + 24.0 * smoothstep(200.0, 2050.0, y))
    # Subtle stepped papercraft hill terraces (step ~ 4.5m blended smoothly)
    stepped_hill = raw_hill * 0.72 + math.floor(raw_hill / 4.5) * 4.5 * 0.28
    flank_coast_fade = smoothstep(-125.0, 35.0, y)
    hills = stepped_hill * (0.20 + 0.80 * flank_coast_fade) + hill_t * wave_hi

    end_canyon = smoothstep(2210.0, 2330.0, y) * clamp01((adx - 36.0) / 52.0) * 22.0
    z = basin_floor + hills + end_canyon
    return z


def pick_terrain_mat(xc, yc, zc, slope):
    dry_mix = smoothstep(1820.0, 2100.0, yc)
    full_arid = yc > 2060.0
    n = organic_noise(xc, yc)

    if zc < -1.85:
        return 3 if not full_arid else 7  # wet_sand riverbed / seabed
    # Restrict sandy shoreline cleanly near water edges (zc < -1.35) or initial coastal coves (yc < 15)
    is_beach = (yc < 15.0 and zc < -0.5) or (zc < -1.38)
    if is_beach:
        return 2 if dry_mix < 0.55 else 7  # beach sand
    if slope > 0.42 or zc > 16.5 + n * 1.5:
        if full_arid or dry_mix > 0.55:
            return 8  # canyon rock
        return 4 if zc < 24.0 else 5  # limestone / cliff slate
    if zc > 10.5 + n * 1.2:
        if dry_mix > 0.5:
            return 8 if zc > 14.0 else 7
        return 4 if zc > 13.5 else 1  # limestone / grass_mid
    if dry_mix > 0.68:
        return 7 if n > 0.05 else 6  # arid earth / dry grass
    if dry_mix > 0.25:
        return 6 if n > -0.10 else 1
    # Cohesive rich valley meadow so light emerald GrassDecks pop brightly above!
    return 1 if zc > 2.2 else 9  # grass_mid hills / grass_deep basin


def build_continuous_valley_terrain(col_land, mats):
    mat_list = [
        mats["grass_bright"],  # 0
        mats["grass_mid"],     # 1
        mats["sand"],          # 2
        mats["wet_sand"],      # 3
        mats["limestone"],     # 4
        mats["cliff_slate"],   # 5
        mats["dry_grass"],     # 6
        mats["arid_earth"],    # 7
        mats["canyon_rock"],   # 8
        mats["grass_deep"],    # 9
    ]

    x_min, x_max, dx = -175.0, 285.0, 10.0
    y_min, y_max, dy = -170.0, 2340.0, 10.0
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
            tris = [(v00, v10, v11), (v00, v11, v01)] if (ix + iy) % 2 == 0 else [(v00, v10, v01), (v10, v11, v01)]
            slope = max(abs(v10.co.z - v00.co.z) / dx, abs(v01.co.z - v00.co.z) / dy)
            for tv in tris:
                f = bm.faces.new(tv)
                xc = (tv[0].co.x + tv[1].co.x + tv[2].co.x) / 3.0
                yc = (tv[0].co.y + tv[1].co.y + tv[2].co.y) / 3.0
                zc = (tv[0].co.z + tv[1].co.z + tv[2].co.z) / 3.0
                f.material_index = pick_terrain_mat(xc, yc, zc, slope)

    skirt_z = -9.5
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
        fs = bm.faces.new((perim[i], bot_perim[i], bot_perim[ni], perim[ni]))
        fs.material_index = 5

    return finalize_mesh(bm, "Ch2_Mainland_ValleyTerrain", mat_list, col_land)


# ==============================================================================
# TEARAWAY MULTI-LAYER TERRACE & ROAD RIBBON BUILDERS
# ==============================================================================

def catmull_rom(p0, p1, p2, p3, t):
    return 0.5 * (
        (2 * p1)
        + (-p0 + p2) * t
        + (2 * p0 - 5 * p1 + 4 * p2 - p3) * (t * t)
        + (-p0 + 3 * p1 - 3 * p2 + p3) * (t * t * t)
    )


def sample_smooth_spline(pts_xyz_w, substeps=6):
    """Samples Catmull-Rom spline with (x, y, z, half_width)."""
    if len(pts_xyz_w) < 2:
        return [Vector(pts_xyz_w[0][:3])], [pts_xyz_w[0][3]]
    vecs = [Vector((p[0], p[1], p[2])) for p in pts_xyz_w]
    ws = [p[3] for p in pts_xyz_w]
    out_p, out_w = [], []
    n = len(vecs)
    for i in range(n - 1):
        p0, p1, p2, p3 = vecs[max(0, i - 1)], vecs[i], vecs[i + 1], vecs[min(n - 1, i + 2)]
        w0, w1, w2, w3 = ws[max(0, i - 1)], ws[i], ws[i + 1], ws[min(n - 1, i + 2)]
        for s in range(substeps):
            t = s / float(substeps)
            out_p.append(catmull_rom(p0, p1, p2, p3, t))
            out_w.append(max(4.0, w1 + (w2 - w1) * (t * t * (3.0 - 2.0 * t))))
    out_p.append(vecs[-1])
    out_w.append(ws[-1])
    return out_p, out_w


def add_tearaway_terrace_ribbon(
    bm_deck, bm_skirt, bm_road,
    pts_xyz_w, bottom_z=-6.8,
    top_mat=0, lip_mat=1, tier_mat=2, base_mat=3,
    road_mat=0, curb_mat=1, road_half_w=2.45,
    substeps=6, draw_road=True, cap_ends=True
):
    """Creates a chunky Tearaway terrace with GrassDeck + overhanging Grass/Kraft lip + tiered CliffSkirt + raised Cream Road."""
    samples, widths = sample_smooth_spline(pts_xyz_w, substeps=substeps)
    n = len(samples)

    l_top, r_top = [], []
    l_lip_in, r_lip_in, l_lip_out, r_lip_out = [], [], [], []
    l_t1, r_t1, l_t2, r_t2, l_bot, r_bot = [], [], [], [], [], []
    rd_l, rd_r, cb_lo, cb_ro, cb_li, cb_ri = [], [], [], [], [], []

    for i, (p, hw) in enumerate(zip(samples, widths)):
        fwd = (samples[1] - samples[0]) if i == 0 else ((samples[-1] - samples[-2]) if i == n - 1 else (samples[i + 1] - samples[i - 1]))
        fwd_xy = Vector((fwd.x, fwd.y, 0.0))
        if fwd_xy.length < 1e-4:
            fwd_xy = Vector((0.0, 1.0, 0.0))
        fwd_xy.normalize()
        right_xy = Vector((fwd_xy.y, -fwd_xy.x, 0.0))

        # Scalloped organic Tearaway deck width wobble
        wob = math.sin(i * 0.95) * 0.35 if (0 < i < n - 1) else 0.0
        w_eff = hw + wob

        # 1. Playable Top GrassDeck
        vt_l = bm_deck.verts.new(p - right_xy * w_eff)
        vt_r = bm_deck.verts.new(p + right_xy * w_eff)
        l_top.append(vt_l)
        r_top.append(vt_r)

        # 2. Tearaway CliffSkirt (grass/kraft overhang lip + sandstone collar + cliff base)
        lip_o = w_eff + 0.38
        t1_w = w_eff + 0.95
        t2_w = w_eff + 1.85
        bot_w = w_eff + 3.15

        l_lip_in.append(bm_skirt.verts.new(p - right_xy * w_eff))
        r_lip_in.append(bm_skirt.verts.new(p + right_xy * w_eff))
        l_lip_out.append(bm_skirt.verts.new(p - right_xy * lip_o + Vector((0, 0, -0.34))))
        r_lip_out.append(bm_skirt.verts.new(p + right_xy * lip_o + Vector((0, 0, -0.34))))
        l_t1.append(bm_skirt.verts.new(p - right_xy * t1_w + Vector((0, 0, -1.25))))
        r_t1.append(bm_skirt.verts.new(p + right_xy * t1_w + Vector((0, 0, -1.25))))
        l_t2.append(bm_skirt.verts.new(p - right_xy * t2_w + Vector((0, 0, -2.55))))
        r_t2.append(bm_skirt.verts.new(p + right_xy * t2_w + Vector((0, 0, -2.55))))
        l_bot.append(bm_skirt.verts.new((p.x - right_xy.x * bot_w, p.y - right_xy.y * bot_w, bottom_z)))
        r_bot.append(bm_skirt.verts.new((p.x + right_xy.x * bot_w, p.y + right_xy.y * bot_w, bottom_z)))

        # 3. Cream Paper Road Ribbon + Sandstone Bevel Curbs (+0.04m / +0.12m cleanly above GrassDeck!)
        if draw_road and bm_road is not None:
            rw = min(road_half_w, w_eff * 0.55)
            cw = rw + 0.48
            rd_l.append(bm_road.verts.new(p - right_xy * rw + Vector((0, 0, 0.045))))
            rd_r.append(bm_road.verts.new(p + right_xy * rw + Vector((0, 0, 0.045))))
            cb_li.append(bm_road.verts.new(p - right_xy * rw + Vector((0, 0, 0.125))))
            cb_ri.append(bm_road.verts.new(p + right_xy * rw + Vector((0, 0, 0.125))))
            cb_lo.append(bm_road.verts.new(p - right_xy * cw + Vector((0, 0, 0.015))))
            cb_ro.append(bm_road.verts.new(p + right_xy * cw + Vector((0, 0, 0.015))))

    for i in range(n - 1):
        bm_deck.faces.new((l_top[i], r_top[i], r_top[i + 1], l_top[i + 1])).material_index = top_mat

        # Skirt layers
        bm_skirt.faces.new((l_lip_out[i], l_lip_in[i], l_lip_in[i + 1], l_lip_out[i + 1])).material_index = top_mat
        bm_skirt.faces.new((l_t1[i], l_lip_out[i], l_lip_out[i + 1], l_t1[i + 1])).material_index = lip_mat
        bm_skirt.faces.new((l_t2[i], l_t1[i], l_t1[i + 1], l_t2[i + 1])).material_index = tier_mat
        bm_skirt.faces.new((l_bot[i], l_t2[i], l_t2[i + 1], l_bot[i + 1])).material_index = base_mat

        bm_skirt.faces.new((r_lip_in[i], r_lip_out[i], r_lip_out[i + 1], r_lip_in[i + 1])).material_index = top_mat
        bm_skirt.faces.new((r_lip_out[i], r_t1[i], r_t1[i + 1], r_lip_out[i + 1])).material_index = lip_mat
        bm_skirt.faces.new((r_t1[i], r_t2[i], r_t2[i + 1], r_t1[i + 1])).material_index = tier_mat
        bm_skirt.faces.new((r_t2[i], r_bot[i], r_bot[i + 1], r_t2[i + 1])).material_index = base_mat

        if draw_road and bm_road is not None:
            bm_road.faces.new((rd_l[i], rd_r[i], rd_r[i + 1], rd_l[i + 1])).material_index = road_mat
            bm_road.faces.new((cb_lo[i], cb_li[i], cb_li[i + 1], cb_lo[i + 1])).material_index = curb_mat
            bm_road.faces.new((cb_li[i], rd_l[i], rd_l[i + 1], cb_li[i + 1])).material_index = curb_mat
            bm_road.faces.new((rd_r[i], cb_ri[i], cb_ri[i + 1], rd_r[i + 1])).material_index = curb_mat
            bm_road.faces.new((cb_ri[i], cb_ro[i], cb_ro[i + 1], cb_ri[i + 1])).material_index = curb_mat

    if cap_ends:
        # Clean rounded-looking end caps closing cliff skirt completely
        for end_idx, rev in ((0, False), (-1, True)):
            rings = [
                (l_lip_in[end_idx], r_lip_in[end_idx], r_lip_out[end_idx], l_lip_out[end_idx], top_mat),
                (l_lip_out[end_idx], r_lip_out[end_idx], r_t1[end_idx], l_t1[end_idx], lip_mat),
                (l_t1[end_idx], r_t1[end_idx], r_t2[end_idx], l_t2[end_idx], tier_mat),
                (l_t2[end_idx], r_t2[end_idx], r_bot[end_idx], l_bot[end_idx], base_mat),
            ]
            for a, b, c, d, m in rings:
                verts_f = (d, c, b, a) if rev else (a, b, c, d)
                bm_skirt.faces.new(verts_f).material_index = m


def add_tearaway_plaza(
    bm_deck, bm_skirt, center_xyz, radius_x=11.5, radius_y=11.5, bottom_z=-6.8,
    segs=16, top_mat=0, lip_mat=1, tier_mat=2, base_mat=3, seed=1
):
    """Creates a multi-tiered circular/oval Tearaway plaza with scalloped paper cliff skirt."""
    rng = random.Random(seed)
    cx, cy, cz = center_xyz
    ring_top, ring_lip_in, ring_lip_out, ring_t1, ring_t2, ring_bot = [], [], [], [], [], []
    ctr_top = bm_deck.verts.new((cx, cy, cz))

    for i in range(segs):
        a = (2.0 * math.pi * i) / segs
        wob = 1.0 + rng.uniform(-0.04, 0.04)
        ca, sa = math.cos(a) * wob, math.sin(a) * wob
        rx, ry = radius_x * ca, radius_y * sa
        ring_top.append(bm_deck.verts.new((cx + rx, cy + ry, cz)))
        ring_lip_in.append(bm_skirt.verts.new((cx + rx, cy + ry, cz)))
        ring_lip_out.append(bm_skirt.verts.new((cx + rx * 1.05, cy + ry * 1.05, cz - 0.34)))
        ring_t1.append(bm_skirt.verts.new((cx + rx * 1.11, cy + ry * 1.11, cz - 1.25)))
        ring_t2.append(bm_skirt.verts.new((cx + rx * 1.18, cy + ry * 1.18, cz - 2.55)))
        ring_bot.append(bm_skirt.verts.new((cx + rx * 1.28, cy + ry * 1.28, bottom_z)))

    for i in range(segs):
        ni = (i + 1) % segs
        bm_deck.faces.new((ctr_top, ring_top[i], ring_top[ni])).material_index = top_mat
        bm_skirt.faces.new((ring_lip_in[i], ring_lip_out[i], ring_lip_out[ni], ring_lip_in[ni])).material_index = top_mat
        bm_skirt.faces.new((ring_lip_out[i], ring_t1[i], ring_t1[ni], ring_lip_out[ni])).material_index = lip_mat
        bm_skirt.faces.new((ring_t1[i], ring_t2[i], ring_t2[ni], ring_t1[ni])).material_index = tier_mat
        bm_skirt.faces.new((ring_t2[i], ring_bot[i], ring_bot[ni], ring_t2[ni])).material_index = base_mat


def add_coaster_track_mesh(col_land, col_props, mats, name, pts_xyz, half_w=4.4, mat_rail=None, add_pylons=True):
    bm = bmesh.new()
    vec_pts = [Vector(p) for p in pts_xyz]
    samples = []
    steps_per_seg = 12
    n_segs = len(vec_pts) - 1
    for idx in range(n_segs):
        p0, p1, p2, p3 = vec_pts[max(0, idx - 1)], vec_pts[idx], vec_pts[idx + 1], vec_pts[min(len(vec_pts) - 1, idx + 2)]
        for s in range(steps_per_seg):
            samples.append(catmull_rom(p0, p1, p2, p3, s / float(steps_per_seg)))
    samples.append(vec_pts[-1])

    left_top, right_top, left_bot, right_bot = [], [], [], []
    for i, p in enumerate(samples):
        fwd = (samples[1] - samples[0]) if i == 0 else ((samples[-1] - samples[-2]) if i == len(samples) - 1 else (samples[i + 1] - samples[i - 1]))
        if fwd.length < 1e-4:
            fwd = Vector((0, 1, 0))
        fwd.normalize()
        right = fwd.cross(Vector((0, 0, 1)))
        if right.length < 1e-4:
            right = Vector((1, 0, 0))
        right.normalize()

        lt, rt = p - right * half_w, p + right * half_w
        lb, rb = lt + Vector((0, 0, -0.35)), rt + Vector((0, 0, -0.35))
        left_top.append(bm.verts.new(lt))
        right_top.append(bm.verts.new(rt))
        left_bot.append(bm.verts.new(lb))
        right_bot.append(bm.verts.new(rb))

    for i in range(len(samples) - 1):
        bm.faces.new((left_top[i], right_top[i], right_top[i + 1], left_top[i + 1])).material_index = 0
        bm.faces.new((left_bot[i], left_top[i], left_top[i + 1], left_bot[i + 1])).material_index = 1
        bm.faces.new((right_top[i], right_bot[i], right_bot[i + 1], right_top[i + 1])).material_index = 1
        bm.faces.new((right_bot[i], left_bot[i], left_bot[i + 1], right_bot[i + 1])).material_index = 1

    obj = finalize_mesh(bm, name, [mat_rail or mats["track_ref"], mats["dark_timber"]], col_land)

    if add_pylons:
        bm_py = bmesh.new()
        for i in range(4, len(samples) - 4, 7):
            p = samples[i]
            if p.z > 0.6:
                h = p.z - (-7.0)
                add_cylinder(bm_py, (p.x, p.y, -7.0 + h * 0.5 - 0.15), 0.92, 0.58, h - 0.30, segs=6, mat_idx=0)
                add_box(bm_py, (p.x, p.y, p.z - 0.80), (half_w * 2.05, 1.05, 0.44), mat_idx=1)
        if len(bm_py.verts) > 0:
            finalize_mesh(bm_py, f"{name}_Pylons", [mats["limestone"], mats["pier_wood"]], col_props)
    return obj


# ==============================================================================
# MODULAR KIT BUILDERS (TEARAWAY MULTI-PART PAPERCRAFT)
# ==============================================================================

def build_buoy_trampoline(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_Buoy_Trampoline", col, location=location)
    bm_rim = bmesh.new()
    add_cylinder(bm_rim, (0, 0, 0.15), 2.0, 1.85, 0.30, segs=12, mat_idx=0)
    add_cylinder(bm_rim, (0, 0, 0.32), 1.68, 1.68, 0.10, segs=12, mat_idx=1)
    for dx, dy in [(-1.35, -1.35), (1.35, -1.35), (1.35, 1.35), (-1.35, 1.35)]:
        add_box(bm_rim, (dx, dy, 0.44), (0.30, 0.30, 0.88), mat_idx=1)
    finalize_mesh(bm_rim, "Ch2_Buoy_Trampoline_BaseRim", [mats["pier_wood"], mats["dark_timber"]], col, parent=root)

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
    finalize_mesh(bm_drum, "Ch2_Buoy_Trampoline_Drum", [mats["beacon_red"], mats["beacon_white"], mats["rope"]], col, parent=root)
    return root


def build_coral_wind_geyser(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_Coral_WindGeyser", col, location=location)
    bm_base = bmesh.new()
    add_cylinder(bm_base, (0, 0, 0.48), 2.35, 1.65, 0.96, segs=10, mat_idx=0)
    add_cylinder(bm_base, (0, 0, 0.76), 1.25, 1.02, 0.56, segs=10, mat_idx=1)
    for i in range(6):
        a = (2.0 * math.pi * i) / 6.0
        add_cylinder(bm_base, (math.cos(a) * 1.52, math.sin(a) * 1.52, 0.98), 0.38, 0.14, 1.25, segs=6, mat_idx=2 if i % 2 == 0 else 1, rot_euler=(math.sin(a) * 0.25, -math.cos(a) * 0.25, 0))
    finalize_mesh(bm_base, "Ch2_Coral_WindGeyser_Well", [mats["limestone"], mats["cyan_glow"], mats["coral_pink"]], col, parent=root)
    bm_ring = bmesh.new()
    for iz in range(2):
        add_cylinder(bm_ring, (0, 0, 1.48 + iz * 1.15), 1.20 + iz * 0.26, (1.20 + iz * 0.26) * 0.92, 0.16, segs=12, mat_idx=0)
    finalize_mesh(bm_ring, "Ch2_Coral_WindGeyser_AirRings", [mats["foam"]], col, parent=root)
    return root


def build_waterwheel_seesaw(col, mats, location=(0, 0, 0), rotation=(0, 0, 0)):
    """Grounded Seesaw with stone/kraft river abutment pillars anchored down to riverbed (-6.5m) + twin paddles."""
    root = create_empty("Ch2_Waterwheel_Seesaw", col, location=location, rotation=rotation)
    bm_pil = bmesh.new()
    # Grounded stone/kraft piers reaching straight down into the carved river channel (-6.5m below pivot!)
    for sy in (-1.95, 1.95):
        add_box(bm_pil, (0, sy, -2.55), (1.15, 0.85, 7.20), mat_idx=0, taper_top=0.78)
        add_box(bm_pil, (0, sy, 1.12), (0.95, 0.72, 0.28), mat_idx=1)
    add_cylinder(bm_pil, (0, 0, 1.25), 0.24, 0.24, 5.2, segs=8, mat_idx=1, rot_euler=(math.pi * 0.5, 0, 0))
    finalize_mesh(bm_pil, "Ch2_Waterwheel_Seesaw_Pillar", [mats["limestone"], mats["dark_timber"]], col, parent=root)

    bm_plank = bmesh.new()
    add_box(bm_plank, (0, 0, 1.48), (12.0, 3.1, 0.34), mat_idx=0)
    for x in [-5.0, -3.2, -1.6, 0.0, 1.6, 3.2, 5.0]:
        add_box(bm_plank, (x, 0, 1.68), (0.30, 3.16, 0.10), mat_idx=1)
    # Side wheel dipping visibly into the carved turquoise river underneath!
    add_cylinder(bm_plank, (0, 2.55, 0.65), 2.35, 2.35, 0.26, segs=12, mat_idx=1, rot_euler=(math.pi * 0.5, 0, 0))
    for i in range(10):
        a = (2.0 * math.pi * i) / 10.0
        add_box(bm_plank, (math.cos(a) * 2.35, 2.55, 0.65 + math.sin(a) * 2.35), (0.20, 0.78, 0.68), mat_idx=2, rot_euler=(0, -a, 0))
    finalize_mesh(bm_plank, "Ch2_Waterwheel_Seesaw_Deck", [mats["pier_wood"], mats["dark_timber"], mats["rope"]], col, parent=root)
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
    add_box(bm, (-1.6, 2.2, 2.15), (0.42, 0.42, 0.46), mat_idx=3)
    finalize_mesh(bm, "Ch2_River_Raft_Mesh", [mats["pier_wood"], mats["dark_timber"], mats["rope"], mats["gold_glow"]], col, parent=root)
    return root


def build_pearl_orb_and_socket(col, mats, orb_loc=(0, 0, 0), sock_loc=(6, 0, 0)):
    orb_root = create_empty("Ch2_Pearl_Orb", col, location=orb_loc)
    bm_o = bmesh.new()
    bmesh.ops.create_icosphere(bm_o, subdivisions=2, radius=0.95, matrix=Matrix.Translation((0, 0, 0.95)))
    for f in bm_o.faces:
        f.material_index = 0
    add_cylinder(bm_o, (0, 0, 0.95), 1.08, 1.08, 0.16, segs=12, mat_idx=1)
    finalize_mesh(bm_o, "Ch2_Pearl_Orb_Mesh", [mats["gold_glow"], mats["rope"]], col, parent=orb_root)

    sock_root = create_empty("Ch2_Coral_Socket", col, location=sock_loc)
    bm_s = bmesh.new()
    add_cylinder(bm_s, (0, 0, 0.35), 2.0, 1.62, 0.70, segs=10, mat_idx=0)
    for i in range(6):
        a = (2.0 * math.pi * i) / 6.0
        add_cylinder(bm_s, (math.cos(a) * 1.42, math.sin(a) * 1.42, 0.88), 0.36, 0.18, 0.95, segs=6, mat_idx=1)
    add_cylinder(bm_s, (0, 0, 0.72), 1.08, 1.08, 0.08, segs=10, mat_idx=2)
    finalize_mesh(bm_s, "Ch2_Coral_Socket_Mesh", [mats["limestone"], mats["coral_pink"], mats["cyan_glow"]], col, parent=sock_root)
    return orb_root, sock_root


def build_reunion_lighthouse(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_Reunion_Lighthouse", col, location=location)
    bm = bmesh.new()
    for sx in [-5.0, 5.0]:
        add_box(bm, (sx, 0, 2.8), (1.9, 1.9, 5.6), mat_idx=0, taper_top=0.82)
        add_box(bm, (sx, 0, 0.5), (2.4, 2.4, 1.0), mat_idx=1)
    add_box(bm, (0, 0, 5.9), (12.8, 2.3, 1.2), mat_idx=2)
    add_cylinder(bm, (0, 0, 7.6), 1.72, 1.40, 2.4, segs=8, mat_idx=3)
    add_cylinder(bm, (0, 0, 9.8), 1.40, 1.12, 2.0, segs=8, mat_idx=4)
    add_cylinder(bm, (0, 0, 11.4), 1.00, 1.00, 1.2, segs=8, mat_idx=5)
    add_cylinder(bm, (0, 0, 12.7), 1.42, 0.05, 1.5, segs=8, mat_idx=3)
    finalize_mesh(bm, "Ch2_Reunion_Lighthouse_Mesh", [mats["beacon_white"], mats["limestone"], mats["pier_wood"], mats["beacon_red"], mats["beacon_white"], mats["gold_glow"]], col, parent=root)
    return root


def build_coastal_station_arch(col, mats, name="Ch2_Coastal_StationDeck", location=(0, 0, 0)):
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    for sx in [-7.8, 7.8]:
        add_box(bm, (sx, 0, 3.0), (1.4, 1.4, 6.0), mat_idx=0)
        add_box(bm, (sx, 0, 0.5), (2.0, 2.0, 1.0), mat_idx=1)
    add_box(bm, (0, 0, 6.2), (17.8, 1.9, 1.15), mat_idx=2)
    add_box(bm, (0, 0, 7.15), (15.0, 1.45, 0.72), mat_idx=3)
    for sx in [-4.5, 4.5]:
        add_box(bm, (sx, 0, 5.3), (0.60, 0.60, 0.70), mat_idx=4)
    finalize_mesh(bm, f"{name}_Mesh", [mats["pier_wood"], mats["limestone"], mats["beacon_red"], mats["beacon_white"], mats["gold_glow"]], col, parent=root)
    return root


def build_skydrop_parachute_prop(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_SkyDrop_ParachuteProp", col, location=location)
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.65), (2.2, 1.6, 1.3), mat_idx=0)
    add_box(bm, (0, 0, 1.35), (2.4, 1.8, 0.18), mat_idx=1)
    add_box(bm, (2.2, 0.2, 0.35), (2.6, 2.2, 0.55), mat_idx=2, taper_top=0.65, rot_euler=(0.15, -0.22, 0.4))
    add_box(bm, (2.8, 0.3, 0.55), (1.6, 1.4, 0.45), mat_idx=3, taper_top=0.55, rot_euler=(0.10, -0.18, 0.4))
    finalize_mesh(bm, "Ch2_SkyDrop_Parachute_Mesh", [mats["pier_wood"], mats["dark_timber"], mats["beacon_white"], mats["beacon_red"]], col, parent=root)
    return root


def build_driftwood_hazard(col, mats, location=(0, 0, 0), rotation=(0, 0, 0)):
    root = create_empty("Ch2_Driftwood_Hazard", col, location=location, rotation=rotation)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 0.68), 0.68, 0.60, 6.6, segs=8, mat_idx=0, rot_euler=(0, math.pi * 0.5, 0))
    for x in [-2.2, -0.8, 0.8, 2.2]:
        for ang in [0.4, 1.9, 3.5, 5.0]:
            ny, nz = math.cos(ang), math.sin(ang)
            add_cylinder(bm, (x, ny * 0.74, 0.68 + nz * 0.74), 0.19, 0.04, 0.68, segs=5, mat_idx=1, rot_euler=(ang - math.pi * 0.5, 0, 0))
    finalize_mesh(bm, "Ch2_Driftwood_Hazard_Mesh", [mats["dark_timber"], mats["beacon_red"]], col, parent=root)
    return root


def build_pendulum_arch(col, mats, location=(0, 0, 0), rotation=(0, 0, 0)):
    root = create_empty("Ch2_Pendulum_Arch", col, location=location, rotation=rotation)
    bm_frame = bmesh.new()
    for sx in [-4.5, 4.5]:
        add_box(bm_frame, (sx, 0, 3.5), (1.2, 1.2, 7.0), mat_idx=0, taper_top=0.8)
    add_box(bm_frame, (0, 0, 7.2), (10.8, 1.3, 0.95), mat_idx=1)
    finalize_mesh(bm_frame, "Ch2_Pendulum_Frame", [mats["limestone"], mats["pier_wood"]], col, parent=root)

    bm_bob = bmesh.new()
    add_cylinder(bm_bob, (0, 0, 4.5), 0.14, 0.14, 5.0, segs=6, mat_idx=0)
    add_cylinder(bm_bob, (0, 0, 1.8), 1.0, 1.0, 1.8, segs=10, mat_idx=1, rot_euler=(math.pi * 0.5, 0, 0))
    finalize_mesh(bm_bob, "Ch2_Pendulum_SwingArm", [mats["rope"], mats["beacon_red"]], col, parent=root)
    return root


def build_dual_wind_beacon(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_DualWind_Beacon", col, location=location)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 0.6), 3.4, 2.8, 1.2, segs=10, mat_idx=0)
    add_cylinder(bm, (0, 0, 1.25), 2.3, 2.1, 0.25, segs=10, mat_idx=1)
    for k in range(4):
        a = k * math.pi * 0.5
        add_box(bm, (math.cos(a) * 2.1, math.sin(a) * 2.1, 1.2), (0.6, 0.6, 1.8), mat_idx=2)
    finalize_mesh(bm, "Ch2_DualWind_Beacon_Well", [mats["limestone"], mats["cyan_glow"], mats["pier_wood"]], col, parent=root)

    bm_blades = bmesh.new()
    for k in range(4):
        a = k * math.pi * 0.5 + 0.35
        add_box(bm_blades, (math.cos(a) * 1.15, math.sin(a) * 1.15, 1.3), (1.7, 0.45, 0.12), mat_idx=0, rot_euler=(0.35, 0, a))
    finalize_mesh(bm_blades, "Ch2_DualWind_Beacon_Blades", [mats["beacon_white"]], col, parent=root)
    return root


def build_coaster_support_pylon(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_Coaster_SupportPylon", col, location=location)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 3.0), 0.9, 0.6, 6.0, segs=8, mat_idx=0)
    add_box(bm, (0, 0, 6.1), (8.2, 1.2, 0.55), mat_idx=1)
    finalize_mesh(bm, "Ch2_Coaster_SupportPylon_Mesh", [mats["limestone"], mats["pier_wood"]], col, parent=root)
    return root


def build_slam_button(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_SlamButton", col, location=location)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 0.16), 1.15, 0.95, 0.32, segs=8, mat_idx=0)
    add_cylinder(bm, (0, 0, 0.38), 0.78, 0.72, 0.22, segs=8, mat_idx=1)
    finalize_mesh(bm, "Ch2_SlamButton_Mesh", [mats["limestone"], mats["beacon_red"]], col, parent=root)
    return root


def build_border_gate_ch3(col, mats, location=(0, 0, 0)):
    root = create_empty("Ch2_BorderGate_ToCh3", col, location=location)
    bm = bmesh.new()
    for sx in [-5.5, 5.5]:
        add_box(bm, (sx, 0, 3.8), (2.4, 2.4, 7.6), mat_idx=0, taper_top=0.72)
    add_box(bm, (0, 0, 7.8), (14.5, 2.6, 1.8), mat_idx=1, taper_top=0.88)
    add_box(bm, (0, 0, 3.6), (8.2, 0.45, 6.8), mat_idx=2)
    finalize_mesh(bm, "Ch2_BorderGate_ToCh3_Mesh", [mats["canyon_rock"], mats["arid_earth"], mats["gold_glow"]], col, parent=root)
    return root


def build_palm_tree(col, mats, name="Ch2_PalmTree", location=(0, 0, 0), height=7.4):
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    segs = 6
    seg_h = height / segs
    x_off = 0.0
    for i in range(segs):
        tilt = i * 0.10
        x_next = x_off + math.sin(tilt) * 0.42
        add_cylinder(bm, ((x_off + x_next) * 0.5, 0, (i + 0.5) * seg_h), 0.44 - i * 0.04, 0.36 - i * 0.04, seg_h + 0.08, segs=7, mat_idx=0, rot_euler=(0, tilt, 0))
        x_off = x_next
    crown = Vector((x_off, 0, height))
    for k in range(7):
        ang = (2.0 * math.pi * k) / 7.0
        dir_xy = Vector((math.cos(ang), math.sin(ang), 0))
        add_box(bm, crown + dir_xy * 1.65 + Vector((0, 0, 0.40)), (3.4, 0.92, 0.14), mat_idx=1, taper_top=0.42, rot_euler=(0, 0.24, ang))
    finalize_mesh(bm, f"{name}_Mesh", [mats["pier_wood"], mats["palm_leaf"]], col, parent=root)
    return root


def build_valley_oak_tree(col, mats, name="Ch2_ValleyOakTree", location=(0, 0, 0)):
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 2.0), 0.56, 0.36, 4.0, segs=7, mat_idx=0)
    for pos, rad in [((0, 0, 4.8), 2.3), ((-1.2, 0.7, 4.1), 1.55), ((1.2, -0.6, 4.2), 1.60), ((0.2, 1.1, 4.5), 1.45)]:
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=rad, matrix=Matrix.Translation(pos))
    for f in bm.faces:
        if f.calc_center_median().z > 3.0:
            f.material_index = 1 if (f.index % 3 != 0) else 2
    finalize_mesh(bm, f"{name}_Mesh", [mats["dark_timber"], mats["grass_bright"], mats["grass_mid"]], col, parent=root)
    return root


def build_limestone_boulder(col, mats, name="Ch2_LimestoneBoulder", location=(0, 0, 0), radius=2.2, arid=False):
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=radius, matrix=Matrix.Translation((0, 0, radius * 0.45)))
    for v in bm.verts:
        v.co.x *= 1.25
        v.co.z *= 0.72
    finalize_mesh(bm, f"{name}_Mesh", [mats["canyon_rock"] if arid else mats["limestone"]], col, parent=root)
    return root


def build_origami_sailboat(col, mats, name="Ch2_Origami_Sailboat", location=(0, 0, -1.6), yaw=0.0):
    root = create_empty(name, col, location=location, rotation=(0, 0, yaw))
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.25), (3.8, 1.5, 0.65), mat_idx=0, taper_top=1.18)
    add_cylinder(bm, (0, 0, 2.1), 0.08, 0.06, 3.6, segs=6, mat_idx=1)
    add_box(bm, (0.05, 0, 2.4), (0.10, 2.2, 2.6), mat_idx=2, taper_top=0.18)
    finalize_mesh(bm, f"{name}_Mesh", [mats["pier_wood"], mats["dark_timber"], mats["beacon_white"]], col, parent=root)
    return root


def build_origami_cloud(col, mats, name="Ch2_Origami_Cloud", location=(0, 0, 32), scale=1.0):
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    for pos, r in [((0, 0, 0), 3.4 * scale), ((-2.8 * scale, 0.4 * scale, -0.4 * scale), 2.4 * scale), ((2.9 * scale, -0.3 * scale, -0.3 * scale), 2.6 * scale)]:
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r, matrix=Matrix.Translation(pos))
    for v in bm.verts:
        v.co.z *= 0.56
    finalize_mesh(bm, f"{name}_Mesh", [mats["cloud_paper"]], col, parent=root)
    return root


# ==============================================================================
# LEVEL WAYPOINTS (SINGLE SOURCE OF TRUTH FOR WINDING ZONES + 3D COASTERS)
# ==============================================================================

FASE1_COASTER_WAYPOINTS = [
    (18.0, 215.0, 0.4), (18.0, 234.0, 0.4),
    (46.0, 285.0, 9.5), (-8.0, 345.0, 2.0), (38.0, 415.0, 14.5),
    (6.0, 485.0, 3.0), (30.0, 545.0, 10.0),
    (20.0, 598.0, 0.4), (20.0, 615.0, 0.4),
]

FASE2_COASTER_WAYPOINTS = [
    (58.0, 860.0, 0.4), (58.0, 880.0, 0.4),
    (88.0, 932.0, 15.5), (26.0, 995.0, -0.6), (82.0, 1062.0, 13.0),
    (34.0, 1130.0, 2.5), (74.0, 1195.0, 11.5),
    (60.0, 1250.0, 0.4), (60.0, 1270.0, 0.4),
]

FASE3_CENTERLINE = [
    (92.0, 1510.0, 0.4), (92.0, 1530.0, 0.4),
    (58.0, 1595.0, 11.5), (122.0, 1665.0, 2.5), (64.0, 1740.0, 19.5),
    (116.0, 1820.0, 4.0), (74.0, 1900.0, 15.0), (110.0, 1975.0, 5.5),
    (92.0, 2048.0, 1.4), (92.0, 2070.0, 1.4),
]


def _make_zone_shell(zone_name, col_land, mats, build_fn):
    """Creates a clean parent Empty with GrassDeck, CliffSkirt, RoadAndCurbs, & WoodenDocks child meshes."""
    zone_root = create_empty(zone_name, col_land, location=(0, 0, 0))
    bm_deck = bmesh.new()
    bm_skirt = bmesh.new()
    bm_road = bmesh.new()
    bm_dock = bmesh.new()

    build_fn(bm_deck, bm_skirt, bm_road, bm_dock)

    deck_mats = [mats["grass_bright"], mats["sand"], mats["dry_grass"], mats["arid_earth"], mats["limestone"]]
    skirt_mats = [mats["grass_bright"], mats["kraft_tan"], mats["limestone"], mats["cliff_slate"], mats["canyon_rock"]]
    road_mats = [mats["path_cream"], mats["path_curb"]]
    dock_mats = [mats["pier_wood"], mats["dark_timber"], mats["rope"]]

    if len(bm_deck.faces) > 0:
        finalize_mesh(bm_deck, f"{zone_name}_GrassDeck", deck_mats, col_land, parent=zone_root)
    else:
        bm_deck.free()
    if len(bm_skirt.faces) > 0:
        finalize_mesh(bm_skirt, f"{zone_name}_CliffSkirt", skirt_mats, col_land, parent=zone_root)
    else:
        bm_skirt.free()
    if len(bm_road.faces) > 0:
        finalize_mesh(bm_road, f"{zone_name}_RoadRibbon", road_mats, col_land, parent=zone_root)
    else:
        bm_road.free()
    if len(bm_dock.faces) > 0:
        finalize_mesh(bm_dock, f"{zone_name}_WoodenDocks", dock_mats, col_land, parent=zone_root)
    else:
        bm_dock.free()
    return zone_root


def build_mainland_zones(col_land, col_props, mats):
    # 1. Carved Mainland Terrain & Hills
    build_continuous_valley_terrain(col_land, mats)

    # 2. Turquoise Ocean & Flowing River Sheet at Z = -1.6m (under all water docks & coaster dips)
    bm_water = bmesh.new()
    add_box(bm_water, (55, 962.5, -1.6), (460, 2275, 0.35), mat_idx=0)
    finalize_mesh(bm_water, "Ch2_CoastalOcean_And_River", [mats["water"]], col_land)

    # 3. Zona 0: Twin Sandy Coves -> Wooden Reunion Plaza -> Lighthouse (Y: -145 .. -6m)
    def _build_z0(bm_deck, bm_skirt, bm_road, bm_dock):
        # West & East sandy beaches (Z = +0.8m..+1.1m well above Z = -1.6m water & -3.8m seabed!)
        add_tearaway_plaza(bm_deck, bm_skirt, (-28, -135, 0.8), 11.5, 11.5, top_mat=1, lip_mat=1, tier_mat=2, base_mat=3, seed=11)
        add_tearaway_plaza(bm_deck, bm_skirt, (28, -135, 0.8), 11.5, 11.5, top_mat=1, lip_mat=1, tier_mat=2, base_mat=3, seed=12)
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(-28, -132, 0.8, 7.6), (-36, -100, 1.0, 7.6), (-24, -64, 1.1, 8.2), (-14, -32, 1.1, 7.8), (-6, -16, 1.1, 8.2)],
            top_mat=1, lip_mat=1, tier_mat=2, base_mat=3
        )
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(28, -132, 0.8, 7.6), (36, -100, 1.0, 7.6), (24, -64, 1.1, 8.2), (14, -32, 1.1, 7.8), (6, -16, 1.1, 8.2)],
            top_mat=1, lip_mat=1, tier_mat=2, base_mat=3
        )
        # Reunion emerald terrace plaza in front of Lighthouse
        add_tearaway_plaza(bm_deck, bm_skirt, (0, -16, 1.1), 22.0, 15.0, top_mat=0, lip_mat=1, tier_mat=2, base_mat=3, seed=13)
        # Center sandstone divider ridge between coves
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, None,
            [(0, -112, 3.4, 4.2), (0, -80, 3.6, 4.4), (0, -48, 3.4, 4.2)],
            top_mat=4, lip_mat=1, tier_mat=2, base_mat=3, draw_road=False
        )
        # Wooden boardwalk leading through Lighthouse doors
        add_wooden_pier(bm_dock, (0, -24, 1.12), (0, -4, 1.18), half_w=3.8, add_rails=False)

    _make_zone_shell("Ch2_Zona0_LandingCoveSplit", col_land, mats, _build_z0)

    build_skydrop_parachute_prop(col_props, mats, location=(-28, -134, 0.8))
    build_skydrop_parachute_prop(col_props, mats, location=(28, -134, 0.8))
    build_slam_button(col_props, mats, location=(-24, -62, 1.1))
    build_slam_button(col_props, mats, location=(24, -62, 1.1))
    build_reunion_lighthouse(col_props, mats, location=(0, -10, 1.1))
    build_origami_sailboat(col_props, mats, "Ch2_Sailboat_West", location=(-44, -85, -1.6), yaw=0.35)
    build_origami_sailboat(col_props, mats, "Ch2_Sailboat_East", location=(45, -72, -1.6), yaw=-0.55)

    # 4. Adventure 1: Elevated Winding Peninsula + Connected Waterwheel Dock Bridge (Y: -6 .. +215m)
    def _build_a1(bm_deck, bm_skirt, bm_road, bm_dock):
        # Seg 1A: Smooth S-curve out of Reunion Lighthouse -> West Buoy Launch Cove
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(0, -6, 1.1, 8.2), (-16, 18, 1.4, 8.4), (-38, 44, 1.6, 8.8)],
            top_mat=0, lip_mat=1, tier_mat=2, base_mat=3
        )
        add_tearaway_plaza(bm_deck, bm_skirt, (-40, 48, 1.6), 9.5, 9.5, top_mat=0, lip_mat=1, tier_mat=2, base_mat=3, seed=21)
        # Framed Timber Jump Pier holding Buoy Trampoline over the lagoon
        add_wooden_pier(bm_dock, (-36, 48, 1.6), (-29, 60, 1.75), half_w=2.8, add_rails=True)

        # Seg 1B: Elevated East Wind Corridor -> Right to Waterwheel Seesaw Approach!
        add_tearaway_plaza(bm_deck, bm_skirt, (-22, 74, 2.0), 10.5, 9.5, top_mat=0, lip_mat=1, tier_mat=2, base_mat=3, seed=22)
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(-22, 74, 2.0, 8.2), (8, 86, 2.0, 8.2), (42, 98, 2.2, 8.6), (40, 138, 2.4, 8.6)],
            top_mat=0, lip_mat=1, tier_mat=2, base_mat=3
        )
        # Entry pier flush to southern tip of Adv1_WaterwheelSeesaw ((38.09, 148.82), rot -32 deg)
        add_wooden_pier(bm_dock, (40, 138, 2.4), (38.3, 148.5, 2.68), half_w=2.5, add_rails=True)

        # Seg 1C: Exit dock flush to northern tip of seesaw ((27.91, 155.18)) -> Coral Geyser terrace -> Station A
        add_wooden_pier(bm_dock, (27.7, 155.4, 2.68), (24.0, 166.0, 3.0), half_w=2.5, add_rails=True)
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(24, 166, 3.0, 8.4), (12, 186, 3.2, 9.0), (14, 198, 2.2, 8.4), (18, 214, 0.4, 9.5)],
            top_mat=0, lip_mat=1, tier_mat=2, base_mat=3
        )
        add_tearaway_plaza(bm_deck, bm_skirt, (18, 215, 0.4), 13.0, 12.0, top_mat=4, lip_mat=1, tier_mat=2, base_mat=3, seed=23)
        add_wooden_pier(bm_dock, (18, 206, 0.45), (18, 218, 0.45), half_w=4.2, add_rails=False)

    _make_zone_shell("Ch2_Adventure1_WindingPeninsula", col_land, mats, _build_a1)

    build_buoy_trampoline(col_props, mats, location=(-33, 53, 1.65))
    build_waterwheel_seesaw(col_props, mats, location=(33, 152, 1.25), rotation=(0, 0, math.radians(-32)))
    build_coral_wind_geyser(col_props, mats, location=(14, 188, 3.2))
    build_coastal_station_arch(col_props, mats, "Ch2_StationA_Arch", location=(18, 215, 0.4))

    # 5. Capsule Ride Fase 1
    add_coaster_track_mesh(col_land, col_props, mats, "Ch2_Coaster_Fase1", FASE1_COASTER_WAYPOINTS, mat_rail=mats["track_ref"])

    # 6. Adventure 2: Winding River Rapids Gorge & Raft Bend (Y: 615 .. 860m)
    def _build_a2(bm_deck, bm_skirt, bm_road, bm_dock):
        add_tearaway_plaza(bm_deck, bm_skirt, (20, 616, 0.4), 12.5, 11.5, top_mat=4, lip_mat=1, tier_mat=2, base_mat=3, seed=50)
        add_wooden_pier(bm_dock, (20, 614, 0.45), (26, 634, -0.2), half_w=3.2, add_rails=True)
        # Post-raft canyon terraces -> Pearl Bridge -> Buoy -> Station B2
        add_tearaway_plaza(bm_deck, bm_skirt, (68, 686, 1.4), 10.5, 10.0, top_mat=0, lip_mat=1, tier_mat=2, base_mat=3, seed=51)
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(68, 686, 1.4, 8.2), (54, 720, 1.8, 8.2), (18, 742, 2.0, 8.4), (-6, 762, 2.0, 9.2)],
            top_mat=0, lip_mat=1, tier_mat=2, base_mat=3
        )
        # Pearl bridge wooden bridge cleanly past the Pearl-Socket side pier so socket never blocks bridge
        add_wooden_pier(bm_dock, (1.5, 766, 2.02), (18, 794, 2.15), half_w=2.4, add_rails=True)
        add_tearaway_plaza(bm_deck, bm_skirt, (-4, 773, 2.0), 5.5, 5.2, top_mat=4, lip_mat=1, tier_mat=2, base_mat=3, seed=52)
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(18, 795, 2.2, 8.4), (42, 822, 2.2, 8.4), (48, 836, 2.0, 8.8)],
            top_mat=0, lip_mat=1, tier_mat=2, base_mat=3
        )
        add_tearaway_plaza(bm_deck, bm_skirt, (58, 858, 0.4), 13.0, 12.0, top_mat=4, lip_mat=1, tier_mat=2, base_mat=3, seed=54)
        add_wooden_pier(bm_dock, (50, 842, 1.4), (58, 858, 0.45), half_w=3.0, add_rails=True)

    _make_zone_shell("Ch2_Adventure2_WindingRapids", col_land, mats, _build_a2)

    build_coastal_station_arch(col_props, mats, "Ch2_StationB1_Arch", location=(20, 615, 0.4))
    build_river_raft(col_props, mats, location=(36, 652, -1.6), rotation=(0, 0, math.radians(-42)))
    build_driftwood_hazard(col_props, mats, location=(61, 704, 1.6), rotation=(0, 0, math.radians(24)))
    build_pearl_orb_and_socket(col_props, mats, orb_loc=(-6, 758, 2.0), sock_loc=(-4, 773, 2.0))
    build_buoy_trampoline(col_props, mats, location=(47, 836, 2.0))
    build_coastal_station_arch(col_props, mats, "Ch2_StationB2_Arch", location=(58, 860, 0.4))

    # 7. Capsule Ride Fase 2
    add_coaster_track_mesh(col_land, col_props, mats, "Ch2_Coaster_Fase2", FASE2_COASTER_WAYPOINTS, mat_rail=mats["gold_glow"])

    # 8. Adventure 3: Winding Limestone Cliffs & Dual-Slam Gorge (Y: 1270 .. 1510m)
    def _build_a3(bm_deck, bm_skirt, bm_road, bm_dock):
        add_tearaway_plaza(bm_deck, bm_skirt, (60, 1272, 0.4), 12.5, 11.5, top_mat=4, lip_mat=1, tier_mat=2, base_mat=3, seed=80)
        add_tearaway_plaza(bm_deck, bm_skirt, (44, 1294, 1.4), 9.5, 9.5, top_mat=4, lip_mat=1, tier_mat=2, base_mat=3, seed=81)
        add_wooden_pier(bm_dock, (54, 1278, 0.5), (46, 1290, 1.4), half_w=2.8, add_rails=True)
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(18, 1320, 4.8, 8.6), (60, 1360, 5.6, 9.2), (104, 1395, 6.0, 9.4), (104, 1420, 6.0, 9.6)],
            top_mat=0, lip_mat=1, tier_mat=2, base_mat=3
        )
        # Wind-launch timber ledge narrowing DualWindBeacon jump gap to ~12m
        add_wooden_pier(bm_dock, (103, 1422, 6.05), (98, 1432, 6.25), half_w=2.8, add_rails=True)
        add_tearaway_plaza(bm_deck, bm_skirt, (92, 1444, 7.6), 9.5, 9.0, top_mat=0, lip_mat=1, tier_mat=2, base_mat=3, seed=82)
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(92, 1444, 7.6, 8.6), (92, 1480, 4.2, 8.6), (92, 1506, 0.4, 9.6)],
            top_mat=0, lip_mat=1, tier_mat=2, base_mat=3
        )
        add_tearaway_plaza(bm_deck, bm_skirt, (92, 1510, 0.4), 13.5, 12.0, top_mat=4, lip_mat=1, tier_mat=2, base_mat=3, seed=84)

    _make_zone_shell("Ch2_Adventure3_WindingCliffs", col_land, mats, _build_a3)

    build_coastal_station_arch(col_props, mats, "Ch2_StationC1_Arch", location=(60, 1270, 0.4))
    build_coral_wind_geyser(col_props, mats, location=(44, 1294, 1.4))
    build_pendulum_arch(col_props, mats, location=(60, 1360, 5.6), rotation=(0, 0, math.radians(-48)))
    build_dual_wind_beacon(col_props, mats, location=(104, 1418, 6.0))
    build_coastal_station_arch(col_props, mats, "Ch2_StationC2_Arch", location=(92, 1510, 0.4))

    # 9. Capsule Ride Fase 3 Twin Roller-Coaster Tracks
    track_a_pts = [(x - 5.5, y, z) for (x, y, z) in FASE3_CENTERLINE]
    track_b_pts = [(x + 5.5, y, z) for (x, y, z) in FASE3_CENTERLINE]
    add_coaster_track_mesh(col_land, col_props, mats, "Ch2_Coaster_Fase3_A", track_a_pts, half_w=3.8, mat_rail=mats["track_ref"])
    add_coaster_track_mesh(col_land, col_props, mats, "Ch2_Coaster_Fase3_B", track_b_pts, half_w=3.8, mat_rail=mats["gold_glow"])

    # 10. Adventure 4: Winding Terracotta Delta -> Ch.3 Border Gate (Y: 2070 .. 2292m)
    def _build_a4(bm_deck, bm_skirt, bm_road, bm_dock):
        add_tearaway_plaza(bm_deck, bm_skirt, (92, 2072, 1.4), 13.5, 12.0, top_mat=3, lip_mat=1, tier_mat=4, base_mat=4, seed=110)
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(92, 2088, 1.4, 8.6), (134, 2135, 2.0, 8.6), (134, 2154, 2.0, 8.8)],
            top_mat=2, lip_mat=1, tier_mat=4, base_mat=4
        )
        # Buoy canyon jump pier closing gap from 49m -> ~14m readable leap!
        add_wooden_pier(bm_dock, (132, 2153, 2.02), (120, 2161, 2.15), half_w=2.6, add_rails=True)
        add_tearaway_plaza(bm_deck, bm_skirt, (105, 2171, 2.5), 9.5, 9.0, top_mat=3, lip_mat=1, tier_mat=4, base_mat=4, seed=111)
        add_tearaway_terrace_ribbon(
            bm_deck, bm_skirt, bm_road,
            [(105, 2171, 2.5, 8.8), (92, 2180, 2.6, 8.8), (66, 2218, 2.8, 8.8), (92, 2260, 2.4, 9.2), (92, 2292, 2.4, 11.0)],
            top_mat=3, lip_mat=1, tier_mat=4, base_mat=4
        )
        add_tearaway_plaza(bm_deck, bm_skirt, (92, 2292, 2.4), 15.0, 14.0, top_mat=3, lip_mat=1, tier_mat=4, base_mat=4, seed=112)

    _make_zone_shell("Ch2_Adventure4_WindingDelta", col_land, mats, _build_a4)

    build_coastal_station_arch(col_props, mats, "Ch2_StationD_Arch", location=(92, 2070, 1.4))
    build_driftwood_hazard(col_props, mats, location=(114, 2112, 1.7), rotation=(0, 0, math.radians(-42)))
    build_buoy_trampoline(col_props, mats, location=(124, 2158, 2.1))
    build_border_gate_ch3(col_props, mats, location=(92, 2292, 2.4))

    # 11. Rich Tearaway Trees, Roadside Boulders & Origami Sky Clouds
    palm_spots = [
        (-42, -96, 1.0), (42, -96, 1.0), (-22, -26, 1.1), (22, -26, 1.1),
        (-45, 42, 1.6), (-18, 82, 2.0), (48, 108, 2.2), (34, 134, 2.4),
        (62, 694, 1.5), (14, 750, 2.0), (44, 826, 2.2),
    ]
    for i, loc in enumerate(palm_spots):
        build_palm_tree(col_props, mats, f"Ch2_Palm_Scene_{i + 1}", location=loc)

    oak_spots = [
        (-16, 12, 1.25), (8, 8, 1.2), (-8, 80, 2.0), (46, 120, 2.3),
        (16, 180, 3.1), (-76, 300, sample_valley_height(-76, 300)), (96, 440, sample_valley_height(96, 440)),
        (72, 692, 1.5), (12, 748, 2.0), (22, 804, 2.2),
        (24, 1326, 4.9), (66, 1372, 5.7), (98, 1388, 6.0), (98, 1482, 4.0),
        (-20, 960, sample_valley_height(-20, 960)), (144, 1140, sample_valley_height(144, 1140)), (8, 1650, sample_valley_height(8, 1650)),
    ]
    for i, loc in enumerate(oak_spots):
        build_valley_oak_tree(col_props, mats, f"Ch2_ValleyOak_Scene_{i + 1}", location=loc)

    boulder_spots = [
        (-24, -18, 1.1, 2.4, False), (24, -18, 1.1, 2.2, False),
        (-34, 34, 1.5, 1.7, False), (48, 96, 2.2, 1.9, False),
        (20, 174, 3.0, 1.6, False), (58, 718, 1.8, 1.8, False),
        (72, 2140, sample_valley_height(72, 2140), 3.6, True),
        (156, 2220, sample_valley_height(156, 2220), 4.2, True),
        (78, 2282, 2.4, 1.9, True), (104, 2282, 2.4, 2.0, True),
    ]
    for i, (bx, by, bz, br, arid) in enumerate(boulder_spots):
        build_limestone_boulder(col_props, mats, f"Ch2_ValleyBoulder_{i + 1}", location=(bx, by, bz), radius=br, arid=arid)

    cloud_spots = [(-58, 120, 34, 1.5), (72, 310, 42, 1.8), (-42, 720, 38, 1.6), (118, 1080, 44, 2.0), (42, 1620, 48, 1.9), (140, 2120, 40, 1.7)]
    for i, (cx, cy, cz, sc) in enumerate(cloud_spots):
        build_origami_cloud(col_props, mats, f"Ch2_OrigamiCloud_{i + 1}", location=(cx, cy, cz), scale=sc)


def build_kit_showcase(col_kit, mats):
    """Dry exhibition courtyard at X=-380m with every modular asset rooted at clean local (0,0,0)."""
    x = -380.0
    bm_d, bm_s = bmesh.new(), bmesh.new()
    add_tearaway_terrace_ribbon(bm_d, bm_s, None, [(x, -60, 0.0, 24.0), (x, 200, 0.0, 24.0)], bottom_z=-4.0, top_mat=1, lip_mat=1, tier_mat=2, base_mat=3, draw_road=False)
    finalize_mesh(bm_d, "Showcase_Dry_Ground_Base", [mats["grass_bright"], mats["sand"]], col_kit)
    finalize_mesh(bm_s, "Showcase_Dry_Ground_Skirt", [mats["grass_bright"], mats["kraft_tan"], mats["limestone"], mats["cliff_slate"]], col_kit)

    build_reunion_lighthouse(col_kit, mats, location=(x, -45, 0))
    build_coastal_station_arch(col_kit, mats, "Kit_Station_Arch", location=(x, -25, 0))
    build_skydrop_parachute_prop(col_kit, mats, location=(x, -5, 0))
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
    build_palm_tree(col_kit, mats, "Kit_PalmTree", location=(x, 152, 0))
    build_valley_oak_tree(col_kit, mats, "Kit_ValleyOakTree", location=(x, 164, 0))
    build_limestone_boulder(col_kit, mats, "Kit_LimestoneBoulder", location=(x, 174, 0))


def setup_bright_coastal_lighting(col_env):
    world = bpy.data.worlds.get("CoastalWorld") or bpy.data.worlds.new("CoastalWorld")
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
    ramp.color_ramp.elements[0].color = (0.78, 0.92, 0.98, 1.0)
    mid = ramp.color_ramp.elements.new(0.28)
    mid.color = (0.42, 0.78, 0.98, 1.0)
    ramp.color_ramp.elements[-1].position = 0.78
    ramp.color_ramp.elements[-1].color = (0.16, 0.52, 0.88, 1.0)
    bg.inputs["Strength"].default_value = 0.95
    wlinks.new(tex_coord.outputs["Generated"], sep_xyz.inputs["Vector"])
    wlinks.new(sep_xyz.outputs["Z"], ramp.inputs["Fac"])
    wlinks.new(ramp.outputs["Color"], bg.inputs["Color"])
    wlinks.new(bg.outputs["Background"], wout.inputs["Surface"])

    sun_data = bpy.data.lights.new(name="CoastalMorningSun", type='SUN')
    sun_data.energy = 3.6
    sun_data.color = (1.0, 0.95, 0.87)
    sun_obj = bpy.data.objects.new(name="CoastalMorningSun", object_data=sun_data)
    sun_obj.rotation_euler = (math.radians(46.0), math.radians(16.0), math.radians(135.0))
    link_to_collection(sun_obj, col_env)

    cam_data = bpy.data.cameras.new(name="PreviewCam")
    cam_data.clip_start = 0.5
    cam_data.clip_end = 4500.0
    cam_obj = bpy.data.objects.new(name="PreviewCam", object_data=cam_data)
    cam_obj.location = (-75.0, -165.0, 52.0)
    cam_obj.rotation_euler = (math.radians(70.0), 0.0, math.radians(-20.0))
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
        if obj.name.endswith("_CliffSkirt") or obj.name == "Ch2_Mainland_ValleyTerrain":
            min_z = min((obj.matrix_world @ v.co).z for v in mesh.vertices)
            if min_z > -3.0:
                floating.append((obj.name, round(min_z, 2)))
        used = set()
        for p in mesh.polygons:
            for vi in p.vertices:
                used.add(vi)
        if len(used) < len(mesh.vertices):
            loose_verts.append((obj.name, len(mesh.vertices) - len(used)))

    # Verify zero valley floor clipping against sample_valley_height along Adv 1-4 decks
    clip_violations = 0
    for obj in bpy.data.objects:
        if obj.type == 'MESH' and obj.name.endswith("_GrassDeck"):
            for v in obj.data.vertices:
                w = obj.matrix_world @ v.co
                vh = sample_valley_height(w.x, w.y)
                if vh >= w.z - 0.15:
                    clip_violations += 1

    print(
        f"[CH2 TEARAWAY V4 AUDIT] meshes={sum(1 for o in bpy.data.objects if o.type=='MESH')} "
        f"floatingTerrain={len(floating)} {floating} | "
        f"terrainClipsDeck={clip_violations} | "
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
    setup_bright_coastal_lighting(col_env)
    run_strict_audit()

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[CH2 BLEND V4] Saved -> {BLEND_PATH}")


if __name__ == "__main__":
    build_all()
