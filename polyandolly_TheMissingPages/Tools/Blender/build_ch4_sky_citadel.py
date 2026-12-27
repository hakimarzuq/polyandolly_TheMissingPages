"""Build Chapter 4: The Floating Sky-Citadel & Cascading Waterfalls (.blend master kit — Tearaway Unfolded Style).

Directly inspired by the user's reference (floating crenellated limestone castle islands,
long cloud-piercing arched causeway, twin-spire sky citadel with sweeping flying bridges,
cascading vertical blue waterfalls, and sunlit emerald archipelago far below).

Coordinate convention (exported with axis_forward="Z", axis_up="Y", bake_space_transform=True):
- Blender X -> Unity X (East)
- Blender Y -> Unity Z (North)
- Blender Z -> Unity Y (Up)

Outputs:
- Tools/Blender/ch4_sky_citadel_kit.blend
- Assets/TearawaySkyCitadelKit/Models/*.fbx
- 5 preview PNGs in artifacts dir
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

_BLENDER_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch4_sky_citadel_kit.blend")
EXPORT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TearawaySkyCitadelKit", "Models")
RENDER_DIR = r"C:\Users\T\.gemini\antigravity\brain\d0f784cc-f5c5-44f0-afa5-2595eac1f67e"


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


def get_or_create_collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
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
    return {
        "stone_light": make_mat("Mat_Ch4Sky_LimestoneLight", (0.82, 0.80, 0.74, 1.0), 0.84),
        "stone_mid":   make_mat("Mat_Ch4Sky_LimestoneMid",   (0.62, 0.62, 0.60, 1.0), 0.86),
        "stone_dark":  make_mat("Mat_Ch4Sky_SlateDark",      (0.38, 0.40, 0.46, 1.0), 0.88),
        "rock_under":  make_mat("Mat_Ch4Sky_RockUnderside",  (0.45, 0.43, 0.42, 1.0), 0.90),
        "moss_grass":  make_mat("Mat_Ch4Sky_MossGrass",      (0.32, 0.64, 0.34, 1.0), 0.82),
        "grass_deep":  make_mat("Mat_Ch4Sky_ForestDeep",     (0.19, 0.44, 0.25, 1.0), 0.86),
        "roof_slate":  make_mat("Mat_Ch4Sky_RoofSlateBlue",  (0.28, 0.42, 0.56, 1.0), 0.68),
        "brass_gold":  make_mat("Mat_Ch4Sky_BrassGold",      (0.95, 0.75, 0.28, 1.0), 0.40, metallic=0.35),
        "royal_blue":  make_mat("Mat_Ch4Sky_RoyalBlue",      (0.18, 0.44, 0.82, 1.0), 0.62),
        "sky_cyan":    make_mat("Mat_Ch4Sky_CyanGem",        (0.24, 0.84, 0.96, 1.0), 0.20, emission=(0.18, 0.76, 0.95), emission_strength=1.1),
        "waterfall":   make_mat("Mat_Ch4Sky_Waterfall",      (0.34, 0.74, 0.98, 1.0), 0.16, alpha=0.82),
        "ocean_blue":  make_mat("Mat_Ch4Sky_OceanBlue",      (0.18, 0.48, 0.78, 1.0), 0.35),
        "sand_shore":  make_mat("Mat_Ch4Sky_SandShore",      (0.88, 0.82, 0.62, 1.0), 0.86),
        "cloud_white": make_mat("Mat_Ch4Sky_CloudWhite",     (0.97, 0.98, 1.00, 1.0), 0.92),
        "lantern_glow": make_mat("Mat_Ch4Sky_LanternGlow",   (1.00, 0.84, 0.42, 1.0), 0.25, emission=(1.0, 0.78, 0.34), emission_strength=2.8),
        "wood_cedar":  make_mat("Mat_Ch4Sky_CedarWood",      (0.46, 0.30, 0.19, 1.0), 0.84),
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


def add_prism(bm, center, r_bot, r_top, height, segs=8, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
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
    pts = [(0, 0, rz), (0, 0, -rz), (rxy, 0, 0), (0, rxy, 0), (-rxy, 0, 0), (0, -rxy, 0)]
    vs = [bm.verts.new((cx + px * c - py * s, cy + px * s + py * c, cz + pz)) for px, py, pz in pts]
    for a, b, d in [(0, 2, 3), (0, 3, 4), (0, 4, 5), (0, 5, 2), (1, 3, 2), (1, 4, 3), (1, 5, 4), (1, 2, 5)]:
        f = bm.faces.new((vs[a], vs[b], vs[d]))
        f.material_index = mat_idx


def add_stalactite_cone(bm, center_xy, top_z, rx, ry, depth, rng, mat_rock=3, mat_dark=2, mat_mid=1, segs=10, rings=4):
    """Build a crisp faceted tapering floating-island underside rock mass (ZERO origin leak, isolated BMesh!)."""
    cx, cy = center_xy
    tmp = bmesh.new()
    ring_verts = []
    for ri in range(rings + 1):
        t = ri / rings  # 0 at top -> 1 at sharp tapering bottom
        scale = max(0.08, (1.0 - t) ** 0.82)
        z = top_z - depth * (t ** 0.92)
        row = []
        for si in range(segs):
            ang = (2.0 * math.pi * si) / segs + ri * 0.14
            jit = 1.0 if ri == 0 else rng.uniform(0.76, 1.18)
            vx = cx + math.cos(ang) * rx * scale * jit
            vy = cy + math.sin(ang) * ry * scale * jit
            vz = z if ri == 0 else z + rng.uniform(-depth * 0.04, depth * 0.04)
            row.append(tmp.verts.new((vx, vy, vz)))
        ring_verts.append(row)

    # Top cap (slightly recessed below GrassTop so zero Z-fighting!)
    v_top_c = tmp.verts.new((cx, cy, top_z))
    for si in range(segs):
        sn = (si + 1) % segs
        f = tmp.faces.new((v_top_c, ring_verts[0][sn], ring_verts[0][si]))
        f.material_index = mat_dark

    for ri in range(rings):
        for si in range(segs):
            sn = (si + 1) % segs
            v00, v10 = ring_verts[ri][si], ring_verts[ri][sn]
            v11, v01 = ring_verts[ri + 1][sn], ring_verts[ri + 1][si]
            mi = mat_mid if ri == 0 else (mat_rock if ri < rings - 1 else mat_dark)
            f1 = tmp.faces.new((v00, v10, v11))
            f2 = tmp.faces.new((v00, v11, v01))
            f1.material_index = mi
            f2.material_index = mi

    v_tip = tmp.verts.new((cx + rng.uniform(-1.5, 1.5), cy + rng.uniform(-1.5, 1.5), top_z - depth - rng.uniform(1.5, 4.5)))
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
    # 8 crenellated parapet merlons
    for i in range(8):
        a = math.radians(i * 45.0)
        mx = cx + math.cos(a) * r * 1.08
        my = cy + math.sin(a) * r * 1.08
        add_box(bm, (mx, my, base_z + shaft_h + 1.45), (r * 0.42, r * 0.56, 1.05), mat_idx=m_light, rot_euler=(0, 0, a))
    # Pointed Gothic slate-blue conical spire roof
    add_prism(bm, (cx, cy, base_z + shaft_h + 1.1 + spire_h * 0.5), r * 1.16, 0.10, spire_h, segs=8, mat_idx=m_roof)
    add_octa(bm, (cx, cy, base_z + shaft_h + 1.2 + spire_h + 0.6), r * 0.22, r * 0.34, mat_idx=m_gold)


def add_arch_span(bm, p0, p1, arch_drop=5.0, width=5.6, thickness=1.8, segs=13, m_stone=0, m_mid=1, m_dark=2):
    """Build a soaring smooth curved flying-buttress sky bridge between two 3D points."""
    a, b = Vector(p0), Vector(p1)

    def eval_pt(t):
        p = a.lerp(b, t)
        p.z += 4.0 * t * (1.0 - t) * arch_drop
        return p

    for i in range(segs):
        t0 = i / segs
        t1 = (i + 1) / segs
        tm = 0.5 * (t0 + t1)
        pa, pb = eval_pt(t0), eval_pt(t1)
        pos = 0.5 * (pa + pb)
        tangent = pb - pa
        seg_len = tangent.length * 1.16
        quat = tangent.normalized().to_track_quat('X', 'Z')
        euler = quat.to_euler()
        add_box(bm, (pos.x, pos.y, pos.z - thickness * 0.5), (seg_len, width, thickness),
                mat_idx=m_stone, rot_euler=(euler.x, euler.y, euler.z))
        # Underside stone arch rib for architectural richness
        add_box(bm, (pos.x, pos.y, pos.z - thickness * 1.15), (seg_len * 0.92, width * 0.48, thickness * 0.72),
                mat_idx=m_dark, rot_euler=(euler.x, euler.y, euler.z))
        # Side crenellated parapets following curve orientation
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


def add_perimeter_parapets(bm, w, d, top_z=0.0, door_south=True, door_north=True, door_half_w=6.2, corner_towers=True, m_light=0, m_mid=1, m_dark=2, m_gold=7):
    hx, hy = w * 0.5, d * 0.5
    wall_t = 1.65
    wall_h = 1.65
    # East & West edges
    for sx in (-1.0, 1.0):
        wx = sx * (hx - wall_t * 0.35)
        add_box(bm, (wx, 0.0, top_z + wall_h * 0.42), (wall_t, d - 1.2, wall_h), mat_idx=m_mid)
        n_m = max(4, int(d / 5.2))
        for i in range(n_m):
            my = -hy + 3.0 + (d - 6.0) * (i / max(1, n_m - 1))
            add_box(bm, (wx, my, top_z + wall_h + 0.42), (wall_t + 0.14, 1.9, 1.05), mat_idx=m_light)
    # South & North edges (leaving clean wide doorways at X = ±door_half_w!)
    for sy, has_door in ((-1.0, door_south), (1.0, door_north)):
        wy = sy * (hy - wall_t * 0.35)
        if not has_door:
            add_box(bm, (0.0, wy, top_z + wall_h * 0.42), (w - 1.2, wall_t, wall_h), mat_idx=m_mid)
        else:
            side_len = max(2.0, hx - door_half_w - 0.5)
            for sx in (-1.0, 1.0):
                cx = sx * (door_half_w + side_len * 0.5)
                add_box(bm, (cx, wy, top_z + wall_h * 0.42), (side_len, wall_t, wall_h), mat_idx=m_mid)
                n_sm = max(2, int(side_len / 5.0))
                for i in range(n_sm):
                    mx = sx * (door_half_w + 1.8 + (side_len - 3.6) * (i / max(1, n_sm - 1)))
                    add_box(bm, (mx, wy, top_z + wall_h + 0.42), (1.9, wall_t + 0.14, 1.05), mat_idx=m_light)
            # Flanking gatehouse piers
            for sx in (-1.0, 1.0):
                px = sx * (door_half_w + 0.85)
                add_box(bm, (px, wy, top_z + 2.2), (2.2, 2.3, 4.8), mat_idx=m_light)
                add_box(bm, (px, wy, top_z + 4.75), (2.45, 2.55, 0.42), mat_idx=m_gold)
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
    ]


# ==============================================================================
# 1. SKY ISLANDS (Arrival + Phase 1..4 + Giant Tree Undersides & Castle Rims)
# ==============================================================================
def build_sky_island_under(col, mats, name, w, d, depth, rng, top_walkable=False, door_s=True, door_n=True, towers=True, loc=(0, 0, 0)):
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    if top_walkable:
        # Solid walkable limestone & mossy courtyard slab with top flush at Z_bl = 0.00!
        add_box(bm, (0, 0, -0.75), (w, d, 1.5), mat_idx=0)
        add_box(bm, (0, 0, 0.015), (w * 0.56, d * 0.72, 0.03), mat_idx=4)
    # Sculpted tapering stalactite rock mass tucked cleanly BELOW existing island GrassTop (-1.2m!)
    top_under = -1.25
    add_stalactite_cone(bm, (0, 0), top_under, w * 0.51, d * 0.51, depth, rng)
    # Add 4 chunky hanging stalactite sub-fangs for dramatic floating-island silhouette!
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_stalactite_cone(bm, (sx * w * 0.30, sy * d * 0.28), top_under - 0.8, w * 0.17, d * 0.17, depth * rng.uniform(0.55, 0.82), rng, segs=7, rings=3)
    add_perimeter_parapets(bm, w, d, top_z=0.0, door_south=door_s, door_north=door_n, door_half_w=6.2, corner_towers=towers)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# 2. HERO LANDMARK: TWIN-SPIRE SKY-CITADEL (Directly Inspired by User Reference!)
# ==============================================================================
def build_twin_spire_citadel(col, mats, rng, loc=(0, 0, 0)):
    name = "Ch4_Landmark_TwinSpireCitadel"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()

    # Colossal tapering floating rock mountain supporting the entire Twin-Spire Citadel!
    add_stalactite_cone(bm, (0, 0), 0.0, 31.0, 26.0, 68.0, rng, segs=12, rings=5)
    for sx in (-1.0, 1.0):
        add_stalactite_cone(bm, (sx * 18.0, rng.uniform(-6, 6)), -2.0, 13.0, 13.0, 46.0, rng, segs=8, rings=3)
    add_box(bm, (0, 0, 1.2), (50.0, 42.0, 3.0), mat_idx=4)

    # Tier 1: Lower Fortress Keep Base (Z=2..20)
    add_box(bm, (0, 0, 11.0), (38.0, 30.0, 18.0), mat_idx=1)
    add_box(bm, (0, 0, 20.5), (40.5, 32.5, 2.2), mat_idx=0)
    add_box(bm, (0, -15.2, 8.5), (10.0, 1.6, 13.0), mat_idx=2)
    add_box(bm, (0, -15.5, 16.5), (4.6, 0.8, 4.6), mat_idx=7, rot_euler=(0, math.radians(45), 0))
    add_box(bm, (0, -15.9, 16.5), (2.4, 0.6, 2.4), mat_idx=9, rot_euler=(0, math.radians(45), 0))
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            add_turret_spire(bm, sx * 19.0, sy * 15.0, 4.0, 4.2, 22.0, 11.0)

    # Tier 2: Upper Sanctuary Hall (Z=21..44)
    add_box(bm, (0, 0, 32.5), (26.0, 22.0, 23.0), mat_idx=0)
    add_box(bm, (0, 0, 44.5), (28.0, 24.0, 2.4), mat_idx=2)
    # Tall stained cyan sky-windows on south face
    for ox in (-7.2, 0.0, 7.2):
        add_box(bm, (ox, -11.2, 33.5), (3.0, 0.6, 10.5), mat_idx=9)
        add_box(bm, (ox, -11.4, 39.2), (3.4, 0.8, 0.8), mat_idx=7)

    # Tier 3: Iconic TWIN SPIRES soaring to Z = +92m!!
    for sx in (-1.0, 1.0):
        add_turret_spire(bm, sx * 7.8, 0.0, 44.0, 4.8, 28.0, 19.0)
        # Smaller flanking pinnacle spires framing the twin towers
        add_turret_spire(bm, sx * 15.0, -4.0, 38.0, 2.6, 16.0, 10.0)
    # Connecting sky-arch between the twin spires
    add_box(bm, (0, 0, 62.0), (11.5, 4.8, 3.6), mat_idx=0)
    add_box(bm, (0, -2.5, 62.0), (2.8, 0.7, 2.8), mat_idx=7, rot_euler=(0, math.radians(45), 0))

    # Sweeping FLYING-BUTTRESS SKY BRIDGES out to twin outer floating watchtower wings (EXACT reference silhouette!)
    for sx in (-1.0, 1.0):
        ox = sx * 58.0
        add_arch_span(bm, (sx * 20.0, 0.0, 18.0), (ox, -4.0, 22.0), arch_drop=10.5, width=6.2, thickness=2.1)
        add_stalactite_cone(bm, (ox, -4.0), 21.0, 12.5, 12.5, 42.0, rng, segs=8, rings=4)
        add_box(bm, (ox, -4.0, 22.2), (20.0, 20.0, 2.4), mat_idx=4)
        add_turret_spire(bm, ox, -4.0, 23.2, 4.8, 17.0, 10.5)

    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_watchtower_islet(col, mats, name, rng, tall=True, loc=(0, 0, 0)):
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    rx = 9.5 if tall else 7.8
    depth = 34.0 if tall else 26.0
    add_stalactite_cone(bm, (0, 0), 0.0, rx, rx, depth, rng, segs=9, rings=4)
    add_box(bm, (0, 0, 0.9), (rx * 1.65, rx * 1.65, 1.8), mat_idx=4)
    add_perimeter_parapets(bm, rx * 1.55, rx * 1.55, top_z=1.8, door_south=False, door_north=False, corner_towers=False)
    add_turret_spire(bm, 0.0, 0.0, 1.8, 3.6 if tall else 2.8, 14.0 if tall else 9.5, 8.5 if tall else 6.0)
    # Stone waterfall spillway notch on front face
    add_box(bm, (0.0, -rx * 0.85, 0.6), (2.8, 1.8, 1.2), mat_idx=2)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# 3. WORLD BELOW VISTA (Vast Green Archipelago & Ocean Far Below at Y=-125m!)
# ==============================================================================
def build_world_below_vista(col, mats, rng, loc=(0, 0, 0)):
    name = "Ch4_WorldBelow_Vista"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    # Expansive turquoise ocean plane
    add_box(bm, (0.0, 190.0, -1.5), (1400.0, 1500.0, 3.0), mat_idx=11)
    # Lush sunlit archipelago islands, subtle sandy rims & organic emerald hills far beneath!
    islands = [
        (-140, 60, 138, 102, 18), (175, 120, 155, 118, 22), (-165, 295, 145, 132, 24),
        (185, 345, 160, 115, 20), (15, 205, 118, 86, 15), (-10, 505, 220, 165, 30),
        (-105, -120, 125, 92, 16), (125, -90, 112, 88, 15),
        (-280, 195, 95, 78, 18), (295, 235, 108, 84, 21),
        (-65, 375, 62, 54, 12), (82, 260, 56, 48, 11), (65, 45, 58, 46, 10),
    ]
    for ix, iy, sx, sy, sh in islands:
        ryaw = rng.uniform(0.0, math.tau)
        # Subtle coastal rim + lush broad emerald interior
        r_max = max(sx, sy) * 0.50
        add_prism(bm, (ix, iy, 0.8), r_max * 1.07, r_max * 0.99, 1.8, segs=11, mat_idx=12)
        add_prism(bm, (ix, iy, 2.3), r_max * 0.97, r_max * 0.84, 3.6, segs=11, mat_idx=4)
        # Asymmetric secondary lobe for organic silhouette
        lx = ix + math.cos(ryaw) * r_max * 0.48
        ly = iy + math.sin(ryaw) * r_max * 0.36
        lr = r_max * rng.uniform(0.45, 0.62)
        add_prism(bm, (lx, ly, 0.8), lr * 1.06, lr * 0.98, 1.7, segs=9, mat_idx=12)
        add_prism(bm, (lx, ly, 2.1), lr * 0.96, lr * 0.80, 3.1, segs=9, mat_idx=4)
        for _ in range(6):
            px = ix + rng.uniform(-sx * 0.28, sx * 0.28)
            py = iy + rng.uniform(-sy * 0.28, sy * 0.28)
            pr = rng.uniform(12.0, 26.0)
            ph = rng.uniform(sh * 0.5, sh * 1.25)
            add_prism(bm, (px, py, 3.5 + ph * 0.45), pr, pr * 0.22, ph, segs=7, mat_idx=5 if rng.random() < 0.65 else 4)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


# ==============================================================================
# 4. CAUSEWAY & 4 NEW OBSTACLE + LIVING SKY PROPS
# ==============================================================================
def build_sky_bridge_segment(col, mats, length=20.0, width=9.6, loc=(0, 0, 0)):
    name = "Ch4_SkyBridge_Segment"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    # Flat walkable top flush at Z_bl = 0.00!
    add_box(bm, (0, 0, -0.75), (width, length, 1.5), mat_idx=0)
    add_box(bm, (0, 0, 0.015), (width * 0.58, length - 0.1, 0.03), mat_idx=1)
    # Center brass diamond paving inlays
    for py in (-length * 0.32, 0.0, length * 0.32):
        add_box(bm, (0, py, 0.034), (1.1, 1.1, 0.028), mat_idx=7, rot_euler=(0, 0, math.radians(45)))
    # Side crenellated stone battlements (low, readable, safe!)
    for sx in (-1.0, 1.0):
        px = sx * (width * 0.5 - 0.52)
        add_box(bm, (px, 0, 0.50), (0.95, length, 1.0), mat_idx=1)
        for py in (-length * 0.38, -length * 0.13, length * 0.13, length * 0.38):
            add_box(bm, (px, py, 1.25), (1.08, 1.65, 0.62), mat_idx=0)
    # Arched vaulted underside masonry rib
    add_box(bm, (0, -length * 0.44, -2.5), (width - 0.6, 2.2, 3.0), mat_idx=2)
    add_box(bm, (0,  length * 0.44, -2.5), (width - 0.6, 2.2, 3.0), mat_idx=2)
    add_box(bm, (0, 0, -1.95), (width - 1.2, length - 4.0, 1.1), mat_idx=2)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_seesaw_plank(col, mats, loc=(0, 0, 0)):
    name = "Ch4_SkySeesaw_Plank"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    # Balanced stone-and-brass seesaw deck (top Z_bl = 0.00, pivots around origin!)
    add_box(bm, (0, 0, -0.36), (6.6, 13.6, 0.72), mat_idx=15)
    add_box(bm, (0, 0, -0.34), (7.1, 13.8, 0.68), mat_idx=0)
    add_box(bm, (0, 0, 0.015), (5.0, 12.6, 0.04), mat_idx=15)
    add_box(bm, (0, 0, 0.04), (1.3, 12.0, 0.03), mat_idx=7)
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 3.32, 0, 0.16), (0.48, 13.4, 0.48), mat_idx=7)
        for sy in (-1.0, 1.0):
            add_box(bm, (sx * 2.95, sy * 5.8, 0.36), (0.72, 0.72, 0.72), mat_idx=9)
    # Central brass fulcrum axle cylinder
    add_prism(bm, (0, 0, -0.58), 0.72, 0.72, 7.8, segs=10, mat_idx=7, rot_euler=(0, math.radians(90), 0))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_cloud_bellows_ring(col, mats, loc=(0, 0, 0)):
    name = "Ch4_CloudBellows_Ring"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    # Ornate octagonal limestone & cyan wind-well emitting rising cloud columns
    for i in range(8):
        a = math.radians(i * 45.0)
        rx, ry = math.cos(a) * 3.1, math.sin(a) * 3.1
        add_box(bm, (rx, ry, 0.38), (1.3, 2.2, 0.76), mat_idx=0 if i % 2 == 0 else 1, rot_euler=(0, 0, a))
        add_box(bm, (rx * 1.03, ry * 1.03, 0.78), (0.55, 0.55, 0.24), mat_idx=9, rot_euler=(0, 0, a))
    add_prism(bm, (0, 0, 0.10), 2.55, 2.35, 0.22, segs=8, mat_idx=10)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_waterfall_sluice_arch(col, mats, loc=(0, 0, 0)):
    name = "Ch4_Waterfall_SluiceArch"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    # High stone aqueduct archway positioned over East flank pouring water across the bridge!
    for sy in (-5.2, 5.2):
        add_box(bm, (6.2, sy, 4.8), (3.4, 2.6, 10.6), mat_idx=0)
        add_box(bm, (6.2, sy, 10.2), (3.8, 3.0, 0.8), mat_idx=2)
    add_box(bm, (6.2, 0.0, 8.8), (4.4, 13.0, 2.8), mat_idx=1)
    add_box(bm, (4.0, 0.0, 8.0), (2.2, 8.6, 0.9), mat_idx=2)
    # Glowing cyan spillway trough lip
    add_box(bm, (3.2, 0.0, 8.2), (0.85, 7.6, 0.55), mat_idx=9)
    # Protective stone alcove pillar bays on West edge so players have clean shelter pockets!
    for sy in (-5.2, 5.2):
        add_box(bm, (-5.4, sy, 1.8), (2.4, 2.4, 3.8), mat_idx=0)
        add_box(bm, (-5.4, sy, 3.9), (2.7, 2.7, 0.45), mat_idx=7)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_pendulum_arch(col, mats, loc=(0, 0, 0)):
    name = "Ch4_SkyPendulum_Arch"
    root = create_empty(name, col, location=loc)
    bm_f = bmesh.new()
    for sx in (-5.6, 5.6):
        add_box(bm_f, (sx, 0, 5.4), (2.1, 2.1, 11.2), mat_idx=0)
        add_box(bm_f, (sx, 0, 0.7), (2.6, 2.6, 1.4), mat_idx=2)
        add_box(bm_f, (sx, 0, 11.2), (2.5, 2.5, 0.8), mat_idx=7)
    add_box(bm_f, (0, 0, 11.6), (13.8, 2.4, 1.6), mat_idx=1)
    add_box(bm_f, (0, -1.25, 11.6), (1.8, 0.35, 1.8), mat_idx=7, rot_euler=(0, math.radians(45), 0))
    add_box(bm_f, (0, -1.42, 11.6), (0.95, 0.25, 0.95), mat_idx=9, rot_euler=(0, math.radians(45), 0))
    finalize(bm_f, f"{name}_Frame", mat_list_all(mats), col, parent=root)

    # Separate swinging censer bob pivoted cleanly at top axle Z_bl = 11.0!
    bm_p = bmesh.new()
    add_box(bm_p, (0, 0, -4.4), (0.36, 0.36, 8.8), mat_idx=2)
    add_prism(bm_p, (0, 0, -8.8), 1.65, 1.15, 2.1, segs=8, mat_idx=7)
    add_octa(bm_p, (0, 0, -8.8), 1.85, 0.95, mat_idx=9)
    p_obj = finalize(bm_p, f"{name}_Pendulum", mat_list_all(mats), col, parent=root)
    p_obj.location = (0, 0, 11.0)
    return root


def build_rotating_gear_disk(col, mats, radius=5.6, loc=(0, 0, 0)):
    name = "Ch4_RotatingGear_Disk"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    # Flat walkable stone-and-brass clockwork gear flush at Z_bl = 0.00!
    add_prism(bm, (0, 0, -0.58), radius * 0.96, radius, 1.16, segs=12, mat_idx=0)
    add_prism(bm, (0, 0, -1.30), radius * 0.72, radius * 0.85, 0.55, segs=12, mat_idx=2)
    add_prism(bm, (0, 0, 0.02), radius * 0.65, radius * 0.65, 0.06, segs=12, mat_idx=1)
    add_prism(bm, (0, 0, 0.05), radius * 0.24, radius * 0.24, 0.08, segs=8, mat_idx=9)
    # 8 chunky protruding walkable gear teeth!
    for i in range(8):
        a = math.radians(i * 45.0)
        tx, ty = math.cos(a) * (radius + 0.82), math.sin(a) * (radius + 0.82)
        add_box(bm, (tx, ty, -0.52), (2.2, 2.0, 1.04), mat_idx=7, rot_euler=(0, 0, a))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_cloud_cluster(col, mats, rng, loc=(0, 0, 0)):
    name = "Ch4_CloudCluster_LowPoly"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    puffs = [(0, 0, 0, 9.0, 6.0, 4.0), (-7.5, 1.2, -0.8, 6.2, 4.6, 3.0), (7.8, -1.0, -0.6, 6.5, 4.8, 3.2), (1.5, 4.0, 1.0, 5.5, 4.2, 2.8)]
    for px, py, pz, sx, sy, sz in puffs:
        xf = Matrix.Translation((px, py, pz)) @ Matrix.Diagonal((sx, sy, sz, 1.0))
        res = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0, matrix=xf)
        vset = set(res["verts"])
        for f in bm.faces:
            if all(v in vset for v in f.verts):
                f.material_index = 13
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_lantern_post(col, mats, loc=(0, 0, 0)):
    name = "Ch4_SkyLantern_Post"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.25), (0.86, 0.86, 0.50), mat_idx=2)
    add_box(bm, (0, 0, 1.75), (0.34, 0.34, 2.60), mat_idx=0)
    add_box(bm, (0.38, 0, 2.95), (0.95, 0.22, 0.22), mat_idx=7)
    add_box(bm, (0.76, 0, 2.55), (0.48, 0.48, 0.62), mat_idx=14)
    add_box(bm, (0.76, 0, 2.92), (0.64, 0.64, 0.16), mat_idx=2)
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def build_sky_banner(col, mats, loc=(0, 0, 0)):
    name = "Ch4_SkyBanner_RoyalBlue"
    root = create_empty(name, col, location=loc)
    bm = bmesh.new()
    add_box(bm, (0, 0, 2.1), (0.20, 0.20, 4.2), mat_idx=15)
    add_octa(bm, (0, 0, 4.35), 0.26, 0.36, mat_idx=7)
    add_box(bm, (0.82, 0, 3.55), (1.50, 0.12, 0.92), mat_idx=8)
    add_box(bm, (0.72, 0.08, 3.55), (0.46, 0.06, 0.46), mat_idx=7, rot_euler=(0, math.radians(45), 0))
    add_box(bm, (0.72, -0.08, 3.55), (0.46, 0.06, 0.46), mat_idx=7, rot_euler=(0, math.radians(45), 0))
    finalize(bm, f"{name}_Mesh", mat_list_all(mats), col, parent=root)
    return root


def audit_and_export(obj):
    meshes = [o for o in obj.children_recursive if o.type == "MESH"]
    loose, smooth, missing, tris = 0, 0, 0, 0
    for o in meshes:
        m = o.data
        if not m.materials or any(mat is None for mat in m.materials):
            missing += 1
        used = set()
        for p in m.polygons:
            if p.use_smooth:
                smooth += 1
            tris += max(1, len(p.vertices) - 2)
            for vi in p.vertices:
                used.add(vi)
        loose += max(0, len(m.vertices) - len(used))
    print(f"[CH4 AUDIT] {obj.name}: meshes={len(meshes)} tris={tris} loose={loose} smooth={smooth} missing={missing}")
    if loose > 0 or smooth > 0 or missing > 0:
        raise RuntimeError(f"Audit failed on {obj.name}!")

    os.makedirs(EXPORT_DIR, exist_ok=True)
    saved = obj.location.copy()
    obj.location = (0, 0, 0)
    bpy.context.view_layer.update()
    for x in bpy.context.scene.objects:
        x.select_set(False)
    obj.select_set(True)
    for ch in obj.children_recursive:
        ch.select_set(True)
    bpy.context.view_layer.objects.active = obj
    out = os.path.join(EXPORT_DIR, f"{obj.name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="Z", axis_up="Y",
        bake_space_transform=True, use_mesh_modifiers=True, add_leaf_bones=False,
        armature_nodetype="NULL", use_armature_deform_only=True,
        path_mode="COPY", embed_textures=False
    )
    obj.location = saved
    bpy.context.view_layer.update()
    print(f"[EXPORT] {obj.name}.fbx ({os.path.getsize(out)}B)")


def render_previews():
    os.makedirs(RENDER_DIR, exist_ok=True)
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720

    world = bpy.data.worlds.new("SkyCitadelWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.48, 0.72, 0.96, 1.0)
        bg.inputs["Strength"].default_value = 1.05

    sun_d = bpy.data.lights.new("Sun_SkyCitadel", type="SUN")
    sun_d.energy = 3.2
    sun_d.color = (1.0, 0.95, 0.84)
    sun = bpy.data.objects.new("Sun_SkyCitadel", sun_d)
    sun.rotation_euler = (math.radians(46), 0, math.radians(-32))
    scene.collection.objects.link(sun)

    fill_d = bpy.data.lights.new("Fill_Sky", type="SUN")
    fill_d.energy = 0.85
    fill_d.color = (0.68, 0.84, 1.0)
    fill = bpy.data.objects.new("Fill_Sky", fill_d)
    fill.rotation_euler = (math.radians(65), 0, math.radians(145))
    scene.collection.objects.link(fill)

    cam_d = bpy.data.cameras.new("PreviewCam")
    cam_d.clip_end = 4000.0
    cam_d.lens = 26.0
    cam = bpy.data.objects.new("PreviewCam", cam_d)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def shoot(fn, loc, target):
        cam.location = loc
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, fn)
        bpy.ops.render.render(write_still=True)
        print(f"[RENDER] {fn}")

    shoot("ch4_bl_hero_reference.png", (0.0, -108.0, 18.0), (0.0, 440.0, 56.0))
    shoot("ch4_bl_twin_citadel.png", (76.0, 355.0, 74.0), (0.0, 476.0, 68.0))
    shoot("ch4_bl_topdown.png", (0.0, 185.0, 820.0), (0.0, 185.0, 0.0))
    shoot("ch4_bl_props_lineup.png", (210.0, -48.0, 18.0), (210.0, 0.0, 4.0))


def main():
    clear_scene()
    rng = random.Random(4040)
    mats = build_materials()
    col_env = get_or_create_collection("01_SkyCitadel_Islands")
    col_props = get_or_create_collection("02_SkyCitadel_Props")

    # Assemble FULL Chapter 4 Sky-Citadel composition at true world coordinates for visual preview & audit!
    items = []
    items.append(build_sky_island_under(col_env, mats, "Ch4_SkyIsland_Arrival", 32.0, 22.0, 36.0, rng, top_walkable=True, door_s=False, door_n=True, towers=True, loc=(0, -86, 0)))
    items.append(build_sky_island_under(col_env, mats, "Ch4_SkyIsland_Phase1_Under", 71.0, 46.0, 46.0, rng, top_walkable=False, door_s=True, door_n=True, towers=True, loc=(5.5, 12, 8)))
    items.append(build_sky_island_under(col_env, mats, "Ch4_SkyIsland_Phase2_Under", 54.0, 46.0, 48.0, rng, top_walkable=False, door_s=True, door_n=True, towers=True, loc=(0, 138, 22)))
    items.append(build_sky_island_under(col_env, mats, "Ch4_SkyIsland_Phase3_Under", 56.0, 56.0, 52.0, rng, top_walkable=False, door_s=True, door_n=False, towers=True, loc=(0, 282, 38)))
    items.append(build_sky_island_under(col_env, mats, "Ch4_SkyIsland_Phase4_Under", 58.0, 42.0, 56.0, rng, top_walkable=False, door_s=False, door_n=True, towers=True, loc=(0, 379, 48)))
    items.append(build_sky_island_under(col_env, mats, "Ch4_SkyIsland_Tree_Under", 26.0, 26.0, 38.0, rng, top_walkable=False, door_s=True, door_n=False, towers=False, loc=(5.5, 428, 48)))

    items.append(build_twin_spire_citadel(col_env, mats, rng, loc=(0, 476, 42)))
    items.append(build_watchtower_islet(col_env, mats, "Ch4_Watchtower_Islet_A", rng, tall=True, loc=(-56, 62, 16)))
    items.append(build_watchtower_islet(col_env, mats, "Ch4_Watchtower_Islet_B", rng, tall=False, loc=(60, 74, 18)))
    items.append(build_world_below_vista(col_env, mats, rng, loc=(0, 0, -125)))

    # Props showcase off to the east (X=+180..+245) for clean lineup render + individual (0,0,0) export!
    items.append(build_sky_bridge_segment(col_props, mats, 20.0, 9.6, loc=(170, 0, 0)))
    items.append(build_sky_seesaw_plank(col_props, mats, loc=(192, 0, 0)))
    items.append(build_cloud_bellows_ring(col_props, mats, loc=(208, 0, 0)))
    items.append(build_waterfall_sluice_arch(col_props, mats, loc=(224, 0, 0)))
    items.append(build_sky_pendulum_arch(col_props, mats, loc=(242, 0, 0)))
    items.append(build_rotating_gear_disk(col_props, mats, 5.6, loc=(260, 0, 0)))
    items.append(build_cloud_cluster(col_props, mats, rng, loc=(278, 0, 0)))
    items.append(build_sky_lantern_post(col_props, mats, loc=(292, 0, 0)))
    items.append(build_sky_banner(col_props, mats, loc=(298, 0, 0)))

    # Visual-only preview causeway & satellite islets & clouds for the hero render (NOT exported!)
    col_prev = get_or_create_collection("99_Preview_Only")
    for k, (py, pz) in enumerate([(-65, 1.2), (-45, 3.8), (-25, 6.4), (50, 11.2), (75, 15.2), (100, 19.2), (190, 26.0), (215, 30.5), (240, 35.0)]):
        build_sky_bridge_segment(col_prev, mats, 22.0, 9.6, loc=(0, py, pz))
    build_watchtower_islet(col_prev, mats, "Prev_Sat_R1", rng, tall=True, loc=(56, -42, 12))
    build_watchtower_islet(col_prev, mats, "Prev_Sat_L1", rng, tall=False, loc=(-54, -28, 10))
    build_watchtower_islet(col_prev, mats, "Prev_Sat_R2", rng, tall=True, loc=(66, 200, 36))
    build_watchtower_islet(col_prev, mats, "Prev_Sat_L2", rng, tall=True, loc=(-62, 225, 38))
    build_cloud_cluster(col_prev, mats, rng, loc=(-8, -42, 4.0))
    build_cloud_cluster(col_prev, mats, rng, loc=(12, -38, 3.5))
    build_cloud_cluster(col_prev, mats, rng, loc=(-36, 175, 18.0))
    build_cloud_cluster(col_prev, mats, rng, loc=(42, 325, 32.0))

    for obj in items:
        audit_and_export(obj)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[SAVE] {BLEND_PATH}")
    if os.environ.get("CH4_SKIP_RENDER", "0") != "1":
        render_previews()


if __name__ == "__main__":
    main()
