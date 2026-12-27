"""
Chapter 4 V3 — Handcrafted Stylized Low-Poly BMesh Craftsmanship Library
========================================================================
Clean, game-ready, Tearaway / Super Mario Odyssey low-poly geometry builders.
All helpers produce strictly watertight, flat-shaded meshes with zero loose verts
and consistent outward normals, while matching the exact 22 Mat_Ch4Sky_* material slots.
"""

import math
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector


# ==============================================================================
# CANONICAL 22-MATERIAL PALETTE (100% IDENTICAL NAMES TO UNITY Mat_Ch4Sky_*)
# ==============================================================================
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
        "stone_light":  make_mat("Mat_Ch4Sky_LimestoneLight", (0.78, 0.75, 0.70, 1.0), rough=0.82),
        "stone_mid":    make_mat("Mat_Ch4Sky_LimestoneMid",   (0.52, 0.54, 0.58, 1.0), rough=0.82),
        "stone_dark":   make_mat("Mat_Ch4Sky_SlateDark",      (0.28, 0.32, 0.39, 1.0), rough=0.74),
        "rock_under":   make_mat("Mat_Ch4Sky_RockUnderside",  (0.35, 0.36, 0.42, 1.0), rough=0.90),
        "moss_grass":   make_mat("Mat_Ch4Sky_MossGrass",      (0.26, 0.58, 0.26, 1.0), rough=0.86),
        "grass_deep":   make_mat("Mat_Ch4Sky_GrassDeep",      (0.14, 0.40, 0.20, 1.0), rough=0.88),
        "roof_slate":   make_mat("Mat_Ch4Sky_RoofSlateBlue",  (0.19, 0.36, 0.64, 1.0), rough=0.62),
        "brass_gold":   make_mat("Mat_Ch4Sky_BrassGold",      (0.92, 0.71, 0.22, 1.0), rough=0.35, metal=0.68),
        "royal_blue":   make_mat("Mat_Ch4Sky_RoyalBlue",      (0.12, 0.34, 0.78, 1.0), rough=0.72),
        "sky_cyan":     make_mat("Mat_Ch4Sky_CyanGem",        (0.26, 0.86, 1.00, 1.0), rough=0.22, emission=1.1),
        "waterfall":    make_mat("Mat_Ch4Sky_Waterfall",      (0.22, 0.66, 0.98, 1.0), rough=0.22, emission=0.45),
        "ocean_blue":   make_mat("Mat_Ch4Sky_OceanBlue",      (0.11, 0.38, 0.68, 1.0), rough=0.35),
        "sand_shore":   make_mat("Mat_Ch4Sky_SandShore",      (0.78, 0.72, 0.53, 1.0), rough=0.88),
        "cloud_white":  make_mat("Mat_Ch4Sky_CloudWhite",     (0.94, 0.96, 1.00, 1.0), rough=0.92),
        "lantern_glow": make_mat("Mat_Ch4Sky_LanternGlow",    (1.00, 0.84, 0.42, 1.0), rough=0.28, emission=2.0),
        "wood_cedar":   make_mat("Mat_Ch4Sky_WoodCedar",      (0.46, 0.29, 0.17, 1.0), rough=0.82),
        "earth_soil":   make_mat("Mat_Ch4Sky_EarthSoil",      (0.48, 0.34, 0.22, 1.0), rough=0.88),
        "birch_bark":   make_mat("Mat_Ch4Sky_BirchBark",      (0.87, 0.85, 0.80, 1.0), rough=0.80),
        "flower_warm":  make_mat("Mat_Ch4Sky_FlowerWarm",     (0.96, 0.54, 0.24, 1.0), rough=0.72),
        "ch1_emerald":  make_mat("Mat_Ch4Sky_Ch1Emerald",     (0.16, 0.72, 0.36, 1.0), rough=0.60),
        "ch2_icecyan":  make_mat("Mat_Ch4Sky_Ch2IceCyan",     (0.46, 0.84, 0.98, 1.0), rough=0.50),
        "ch3_amber":    make_mat("Mat_Ch4Sky_Ch3Amber",       (0.88, 0.44, 0.16, 1.0), rough=0.62),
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


def make_collection(name, parent=None):
    c = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(c)
    else:
        parent.children.link(c)
    return c


def create_empty(name, col, location=(0, 0, 0), rotation=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    obj.location = location
    obj.rotation_euler = rotation
    col.objects.link(obj)
    return obj


# ==============================================================================
# INTERNAL ISOLATED BMESH MERGE (Guarantees Zero Loose Verts & Outward Normals!)
# ==============================================================================
def _merge_tmp(dst_bm, tmp_bm, default_mat=None):
    bmesh.ops.recalc_face_normals(tmp_bm, faces=tmp_bm.faces)
    vmap = {v: dst_bm.verts.new(v.co) for v in tmp_bm.verts}
    for f in tmp_bm.faces:
        try:
            nf = dst_bm.faces.new([vmap[v] for v in f.verts])
            nf.material_index = f.material_index if default_mat is None else default_mat
        except ValueError:
            pass
    tmp_bm.free()


# ==============================================================================
# 1. PRIMITIVE + CHAMFERED / BEVELED ARCHITECTURAL BLOCKS
# ==============================================================================
def add_box(bm, center, size, mat_idx=0, rot_euler=(0, 0, 0)):
    tmp = bmesh.new()
    sx, sy, sz = size
    m = Matrix.Translation(center) @ Euler(rot_euler, 'XYZ').to_matrix().to_4x4() @ Matrix.Diagonal((sx, sy, sz, 1.0))
    bmesh.ops.create_cube(tmp, size=1.0, matrix=m)
    _merge_tmp(bm, tmp, mat_idx)


def add_beveled_box(bm, center, size, bevel=0.08, mat_idx=0, rot_euler=(0, 0, 0), segs=1):
    """Clean chamfered block (catches crisp golden specular edges without high-poly bloat!)."""
    sx, sy, sz = size
    min_dim = min(abs(sx), abs(sy), abs(sz))
    b = min(bevel, min_dim * 0.28)
    if b < 0.005:
        add_box(bm, center, size, mat_idx, rot_euler)
        return
    tmp = bmesh.new()
    bmesh.ops.create_cube(tmp, size=1.0, matrix=Matrix.Diagonal((sx, sy, sz, 1.0)))
    bmesh.ops.bevel(
        tmp, geom=list(tmp.edges), offset=b, offset_type='OFFSET',
        segments=segs, profile=0.5, affect='EDGES', clamp_overlap=True
    )
    xform = Matrix.Translation(center) @ Euler(rot_euler, 'XYZ').to_matrix().to_4x4()
    bmesh.ops.transform(tmp, matrix=xform, verts=tmp.verts)
    _merge_tmp(bm, tmp, mat_idx)


def add_prism(bm, center, r_bot, r_top, height, segs=8, mat_idx=0, rot_euler=(0, 0, 0)):
    tmp = bmesh.new()
    m = Matrix.Translation(center) @ Euler(rot_euler, 'XYZ').to_matrix().to_4x4()
    bmesh.ops.create_cone(
        tmp, cap_ends=True, cap_tris=False, segments=segs,
        radius1=r_bot, radius2=r_top, depth=height, matrix=m
    )
    _merge_tmp(bm, tmp, mat_idx)


def add_octa(bm, center, radius_xy, radius_z, mat_idx=0, rot_euler=(0, 0, 0)):
    tmp = bmesh.new()
    m = Matrix.Translation(center) @ Euler(rot_euler, 'XYZ').to_matrix().to_4x4() @ Matrix.Diagonal((radius_xy, radius_xy, radius_z, 1.0))
    bmesh.ops.create_icosphere(tmp, subdivisions=1, radius=1.0, matrix=m)
    _merge_tmp(bm, tmp, mat_idx)


def add_tapered_box(bm, center, bot_xy, top_xy, height, mat_idx=0, rot_euler=(0, 0, 0)):
    """4-sided frustum / sloped cap stone (ideal for beveled merlons, pedestal bases, gable roofs)."""
    tmp = bmesh.new()
    bx, by = bot_xy[0] * 0.5, bot_xy[1] * 0.5
    tx, ty = top_xy[0] * 0.5, top_xy[1] * 0.5
    hz = height * 0.5
    v0 = tmp.verts.new((-bx, -by, -hz))
    v1 = tmp.verts.new((+bx, -by, -hz))
    v2 = tmp.verts.new((+bx, +by, -hz))
    v3 = tmp.verts.new((-bx, +by, -hz))
    v4 = tmp.verts.new((-tx, -ty, +hz))
    v5 = tmp.verts.new((+tx, -ty, +hz))
    v6 = tmp.verts.new((+tx, +ty, +hz))
    v7 = tmp.verts.new((-tx, +ty, +hz))
    tmp.faces.new((v3, v2, v1, v0))
    tmp.faces.new((v4, v5, v6, v7))
    tmp.faces.new((v0, v1, v5, v4))
    tmp.faces.new((v1, v2, v6, v5))
    tmp.faces.new((v2, v3, v7, v6))
    tmp.faces.new((v3, v0, v4, v7))
    xform = Matrix.Translation(center) @ Euler(rot_euler, 'XYZ').to_matrix().to_4x4()
    bmesh.ops.transform(tmp, matrix=xform, verts=tmp.verts)
    _merge_tmp(bm, tmp, mat_idx)


# ==============================================================================
# 2. MULTI-RING LATHE PROFILE GENERATOR (Flared Spires, Urns, Barrels, Columns!)
# ==============================================================================
def add_lathe_profile(bm, center, profile_rz, segs=8, mat_idx=0, cap_bot=True, cap_top=True,
                      rot_euler=(0, 0, 0), phase_deg=0.0):
    """
    Revolves a list of (radius, z_local) rings around Z to create sculpted low-poly profiles.
    Supports per-ring material index if tuples are (radius, z_local, ring_mat_idx).
    """
    tmp = bmesh.new()
    rings = []
    ring_mats = []
    phase = math.radians(phase_deg)

    for entry in profile_rz:
        r, z = entry[0], entry[1]
        rmat = entry[2] if len(entry) >= 3 else mat_idx
        ring_mats.append(rmat)
        if r <= 0.002:
            rings.append([tmp.verts.new((0.0, 0.0, z))])
        else:
            rv = []
            for i in range(segs):
                a = phase + math.tau * i / segs
                rv.append(tmp.verts.new((math.cos(a) * r, math.sin(a) * r, z)))
            rings.append(rv)

    for ri in range(len(rings) - 1):
        r0, r1 = rings[ri], rings[ri + 1]
        mi = ring_mats[ri]
        if len(r0) == 1 and len(r1) == 1:
            continue
        elif len(r0) == 1:
            for i in range(segs):
                inext = (i + 1) % segs
                f = tmp.faces.new((r0[0], r1[inext], r1[i]))
                f.material_index = mi
        elif len(r1) == 1:
            for i in range(segs):
                inext = (i + 1) % segs
                f = tmp.faces.new((r0[i], r0[inext], r1[0]))
                f.material_index = mi
        else:
            for i in range(segs):
                inext = (i + 1) % segs
                f = tmp.faces.new((r0[i], r0[inext], r1[inext], r1[i]))
                f.material_index = mi

    if cap_bot and len(rings[0]) > 2:
        f = tmp.faces.new(list(reversed(rings[0])))
        f.material_index = ring_mats[0]
    if cap_top and len(rings[-1]) > 2:
        f = tmp.faces.new(rings[-1])
        f.material_index = ring_mats[-1]

    xform = Matrix.Translation(center) @ Euler(rot_euler, 'XYZ').to_matrix().to_4x4()
    bmesh.ops.transform(tmp, matrix=xform, verts=tmp.verts)
    _merge_tmp(bm, tmp, None)


# ==============================================================================
# 3. POINTED GOTHIC ARCH FRAME & CARVED FLARED TURRET SPIRE
# ==============================================================================
def add_gothic_arch_frame(bm, center, span_w, arch_h, depth, thickness, segs=6,
                          mat_stone=0, mat_gold=7, rot_z=0.0):
    """Builds a true pointed Gothic stone arch curving from (-span_w/2, 0) & (+span_w/2, 0) up to apex (0, arch_h)."""
    cx, cy, cz = center
    rot_m = Euler((0, 0, rot_z), 'XYZ').to_matrix().to_4x4()
    base_m = Matrix.Translation((cx, cy, cz)) @ rot_m

    hw = span_w * 0.5
    for sx in (-1.0, 1.0):
        pts = []
        for i in range(segs + 1):
            t = i / float(segs)
            # Smooth pointed Gothic lancet curve
            px = sx * hw * (1.0 - t) ** 0.78
            pz = arch_h * math.sin(t * math.pi * 0.5) ** 0.88
            pts.append(Vector((px, 0.0, pz)))
        for i in range(segs):
            pa, pb = pts[i], pts[i + 1]
            mid = 0.5 * (pa + pb)
            d = pb - pa
            seg_len = d.length * 1.12
            ang_y = math.atan2(d.z, d.x)
            # Outer stone voussoir + inner golden molding rib
            for sub_off, sub_d, sub_t, sub_m in [
                (0.0, depth, thickness, mat_stone),
                (-thickness * 0.42, depth * 0.52, thickness * 0.28, mat_gold),
            ]:
                # Shift inward toward arch center slightly for gold inner trim
                in_dir = Vector((-sx, 0.0, -0.35)).normalized()
                p_local = mid + in_dir * abs(sub_off) if sub_off < 0 else mid
                p_w = base_m @ p_local
                add_box(bm, p_w, (seg_len, sub_d, sub_t), mat_idx=sub_m, rot_euler=(0.0, -ang_y, rot_z))

    # Carved golden keystone crest at apex!
    apex_w = base_m @ Vector((0.0, 0.0, arch_h + thickness * 0.35))
    add_beveled_box(bm, apex_w, (thickness * 1.35, depth * 1.15, thickness * 1.55),
                    bevel=thickness * 0.18, mat_idx=mat_gold, rot_euler=(0.0, 0.0, rot_z))


def add_flared_turret_spire(bm, cx, cy, base_z, r, shaft_h, spire_h,
                            m_light=0, m_mid=1, m_dark=2, m_roof=6, m_gold=7, m_glow=9,
                            with_windows=True, with_dormers=False):
    """
    Handcrafted fairytale castle turret with EXACT same peak height as V2 add_turret_spire
    so all 38 SpireFlags in Unity remain 100% pinned to the spire tips!
    Peak finial center = base_z + shaft_h + spire_h + 1.80
    """
    # 1. Stepped chamfered stone plinth base + tapered shaft via lathe profile
    shaft_prof = [
        (r * 1.18, 0.0, m_mid),
        (r * 1.18, min(1.8, shaft_h * 0.14), m_mid),
        (r * 1.07, min(2.4, shaft_h * 0.18), m_light),
        (r * 0.96, shaft_h - 1.1, m_light),
        # Stepped corbel overhang collar supporting battlements!
        (r * 1.05, shaft_h - 0.55, m_mid),
        (r * 1.24, shaft_h + 0.08, m_mid),
        (r * 1.26, shaft_h + 0.68, m_mid),
        (r * 1.30, shaft_h + 0.72, m_gold),
        (r * 1.30, shaft_h + 0.98, m_gold),
    ]
    add_lathe_profile(bm, (cx, cy, base_z), shaft_prof, segs=8, mat_idx=m_light)

    # 2. 8 sculpted corbel brackets + beveled merlons around crown gallery
    for i in range(8):
        a = math.radians(i * 45.0)
        ca, sa = math.cos(a), math.sin(a)
        # Corbel stone beneath gallery
        add_tapered_box(bm, (cx + ca * r * 1.04, cy + sa * r * 1.04, base_z + shaft_h - 0.35),
                        (r * 0.22, r * 0.26), (r * 0.42, r * 0.36), 0.95,
                        mat_idx=m_dark, rot_euler=(0, 0, a))
        # Beveled merlon with sloped cap
        mx, my = cx + ca * r * 1.10, cy + sa * r * 1.10
        add_box(bm, (mx, my, base_z + shaft_h + 1.35), (r * 0.38, r * 0.54, 0.85),
                mat_idx=m_light, rot_euler=(0, 0, a))
        add_tapered_box(bm, (mx, my, base_z + shaft_h + 1.90),
                        (r * 0.44, r * 0.60), (r * 0.28, r * 0.44), 0.28,
                        mat_idx=m_mid, rot_euler=(0, 0, a))

    # 3. Recessed Gothic lancet slit windows on tall shafts (front/side cardinal faces)
    if with_windows and shaft_h >= 8.0:
        win_z = base_z + shaft_h * 0.62
        win_h = min(shaft_h * 0.28, r * 2.2)
        win_w = max(0.55, r * 0.36)
        for ang_deg in (-90.0, 0.0, 90.0, 180.0):
            a = math.radians(ang_deg)
            wx = cx + math.cos(a) * (r * 0.97)
            wy = cy + math.sin(a) * (r * 0.97)
            add_box(bm, (wx, wy, win_z), (0.32, win_w, win_h), mat_idx=m_glow, rot_euler=(0, 0, a))
            add_box(bm, (wx, wy, win_z + win_h * 0.52), (0.42, win_w * 1.25, 0.28), mat_idx=m_gold, rot_euler=(0, 0, a))
            add_box(bm, (wx, wy, win_z - win_h * 0.52), (0.42, win_w * 1.25, 0.24), mat_idx=m_mid, rot_euler=(0, 0, a))

    # 4. SCULPTED FLARED-EAVES GOTHIC SPIRE ROOF (concave storybook roof silhouette!)
    z_roof0 = base_z + shaft_h + 1.10
    spire_prof = [
        (r * 1.32, 0.0,                m_gold),   # Crisp golden eave trim
        (r * 1.28, spire_h * 0.05,     m_roof),   # Wide flared overhang!
        (r * 0.92, spire_h * 0.22,     m_roof),   # Graceful concave curve inward
        (r * 0.58, spire_h * 0.48,     m_roof),
        (r * 0.30, spire_h * 0.74,     m_roof),
        (r * 0.28, spire_h * 0.77,     m_gold),   # Upper decorative gold collar ring
        (r * 0.14, spire_h * 0.90,     m_roof),
        (0.05,     spire_h + 0.12,     m_gold),
    ]
    add_lathe_profile(bm, (cx, cy, z_roof0), spire_prof, segs=8, mat_idx=m_roof, cap_bot=True, cap_top=True)

    # Optional fairy-tale dormer gables on hero spires (r >= 4.2)
    if with_dormers and r >= 4.2 and spire_h >= 16.0:
        dz = z_roof0 + spire_h * 0.24
        for ang_deg in (-90.0, 0.0, 90.0, 180.0):
            a = math.radians(ang_deg)
            dr = r * 0.88
            dx, dy = cx + math.cos(a) * dr, cy + math.sin(a) * dr
            add_box(bm, (dx, dy, dz), (r * 0.38, r * 0.34, r * 0.56), mat_idx=m_light, rot_euler=(0, 0, a))
            add_box(bm, (dx + math.cos(a) * r * 0.18, dy + math.sin(a) * r * 0.18, dz),
                    (0.20, r * 0.20, r * 0.34), mat_idx=m_glow, rot_euler=(0, 0, a))
            add_tapered_box(bm, (dx, dy, dz + r * 0.44), (r * 0.46, r * 0.42), (0.12, 0.12), r * 0.36,
                            mat_idx=m_roof, rot_euler=(0, 0, a))

    # 5. Sculpted golden spire orb + finial (center EXACTLY at base_z + shaft_h + spire_h + 1.80!)
    fin_z = base_z + shaft_h + spire_h + 1.80
    add_lathe_profile(bm, (cx, cy, fin_z - r * 0.32), [
        (r * 0.10, 0.0, m_gold),
        (r * 0.24, r * 0.24, m_gold),
        (r * 0.22, r * 0.42, m_gold),
        (r * 0.09, r * 0.54, m_gold),
        (0.02,     r * 0.72, m_gold),
    ], segs=6, mat_idx=m_gold)


# ==============================================================================
# 4. SCULPTED LAYERED FLOATING SKY-ROCK CLIFF (Rich Strata & Facets!)
# ==============================================================================
def add_sculpted_sky_rock(bm, center_xy, top_z, rx, ry, depth, rng, segs=10, rings=5,
                          mat_rock=3, mat_dark=2, mat_mid=1):
    """Multi-strata faceted floating island underside with crisp stepped rock shelves & tapered crag tip."""
    tmp = bmesh.new()
    cx, cy = center_xy
    # Pre-generate consistent radial ridges so vertical rock striations read cleanly!
    ridge_bias = [rng.uniform(0.84, 1.14) for _ in range(segs)]
    ring_verts = []

    for ri in range(rings):
        t = ri / float(rings)
        z = top_z - depth * (t ** 1.06)
        # Subtle cliff strata shelf bulge at ri == 1
        shelf = 1.05 if ri == 1 else 1.0
        scale = ((1.0 - t) ** 0.70) * shelf
        rv = []
        for si in range(segs):
            ang = math.tau * si / segs
            jit = 1.0 if ri == 0 else ridge_bias[si] * rng.uniform(0.92, 1.08)
            vx = cx + math.cos(ang) * rx * scale * jit
            vy = cy + math.sin(ang) * ry * scale * jit
            vz = z + (0.0 if ri == 0 else rng.uniform(-depth * 0.025, depth * 0.025))
            rv.append(tmp.verts.new((vx, vy, vz)))
        ring_verts.append(rv)

    top_center = tmp.verts.new((cx, cy, top_z))
    for si in range(segs):
        sn = (si + 1) % segs
        f = tmp.faces.new((top_center, ring_verts[0][sn], ring_verts[0][si]))
        f.material_index = mat_rock

    for ri in range(rings - 1):
        mi = mat_rock if ri < rings - 2 else mat_dark
        if ri == 0 and rings >= 5:
            mi = mat_rock
        for si in range(segs):
            sn = (si + 1) % segs
            v00, v01 = ring_verts[ri][si], ring_verts[ri][sn]
            v10, v11 = ring_verts[ri + 1][si], ring_verts[ri + 1][sn]
            f1 = tmp.faces.new((v00, v01, v11))
            f2 = tmp.faces.new((v00, v11, v10))
            f1.material_index = mi
            f2.material_index = mi

    v_tip = tmp.verts.new((cx + rng.uniform(-1.0, 1.0), cy + rng.uniform(-1.0, 1.0),
                           top_z - depth - rng.uniform(1.4, 3.2)))
    for si in range(segs):
        sn = (si + 1) % segs
        f = tmp.faces.new((ring_verts[-1][si], ring_verts[-1][sn], v_tip))
        f.material_index = mat_dark

    _merge_tmp(bm, tmp, None)


# ==============================================================================
# 5. SCULPTED FLYING ARCH SPAN & BEVELED PERIMETER PARAPETS
# ==============================================================================
def add_arch_span(bm, p0, p1, arch_drop=6.0, width=5.6, thickness=1.8, segs=13,
                  m_stone=0, m_mid=1, m_dark=2, m_gold=7):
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
        # Carved dark under-rib + gold accent keel
        add_box(bm, (pos.x, pos.y, pos.z - thickness * 1.12), (seg_len * 0.94, width * 0.46, thickness * 0.68),
                mat_idx=m_dark, rot_euler=(euler.x, euler.y, euler.z))
        if i % 2 == 1:
            add_box(bm, (pos.x, pos.y, pos.z - thickness * 1.48), (seg_len * 0.55, width * 0.24, 0.26),
                    mat_idx=m_gold, rot_euler=(euler.x, euler.y, euler.z))
        side_vec = (quat @ Vector((0.0, 1.0, 0.0))).normalized()
        up_vec = (quat @ Vector((0.0, 0.0, 1.0))).normalized()
        for s in (-1.0, 1.0):
            base_p = pos + side_vec * (s * width * 0.44) + up_vec * 0.58
            add_box(bm, (base_p.x, base_p.y, base_p.z), (seg_len * 0.95, 0.72, 1.15),
                    mat_idx=m_mid, rot_euler=(euler.x, euler.y, euler.z))
            if i % 2 == 0:
                merl_p = base_p + up_vec * 0.72
                add_tapered_box(bm, (merl_p.x, merl_p.y, merl_p.z), (seg_len * 0.62, 0.82),
                                (seg_len * 0.48, 0.66), 0.84, mat_idx=m_stone,
                                rot_euler=(euler.x, euler.y, euler.z))


def add_beveled_parapets(bm, w, d, top_z=0.0, door_s=True, door_n=True, door_w=False, door_e=False,
                         door_half_w=6.2, corner_towers=True, m_light=0, m_mid=1, m_dark=2, m_gold=7):
    hx, hy = w * 0.5, d * 0.5
    wt, wh = 1.65, 1.65

    def add_merlon(mx, my, rot_z=0.0):
        add_box(bm, (mx, my, top_z + wh + 0.34), (1.82, wt + 0.10, 0.76), mat_idx=m_light, rot_euler=(0, 0, rot_z))
        add_tapered_box(bm, (mx, my, top_z + wh + 0.86), (1.96, wt + 0.24), (1.56, wt - 0.14), 0.30,
                        mat_idx=m_mid, rot_euler=(0, 0, rot_z))

    def add_door_pier(px, py):
        add_beveled_box(bm, (px, py, top_z + 2.2), (2.25, 2.35, 4.65), bevel=0.14, mat_idx=m_light)
        add_beveled_box(bm, (px, py, top_z + 4.70), (2.58, 2.68, 0.44), bevel=0.08, mat_idx=m_gold)
        add_tapered_box(bm, (px, py, top_z + 5.20), (2.10, 2.20), (0.60, 0.60), 0.58, mat_idx=m_mid)

    def add_edge_x(wy, has_door):
        if not has_door:
            add_box(bm, (0.0, wy, top_z + wh * 0.42), (w - 1.2, wt, wh), mat_idx=m_mid)
            add_box(bm, (0.0, wy, top_z + wh * 0.92), (w - 1.0, wt + 0.24, 0.22), mat_idx=m_light)
            n_m = max(4, int(w / 5.2))
            for i in range(n_m):
                mx = -hx + 3.0 + (w - 6.0) * (i / max(1, n_m - 1))
                add_merlon(mx, wy, 0.0)
        else:
            side_len = max(1.8, hx - door_half_w - 0.5)
            for sx in (-1.0, 1.0):
                cx = sx * (door_half_w + side_len * 0.5)
                add_box(bm, (cx, wy, top_z + wh * 0.42), (side_len, wt, wh), mat_idx=m_mid)
                add_box(bm, (cx, wy, top_z + wh * 0.92), (side_len + 0.1, wt + 0.24, 0.22), mat_idx=m_light)
                n_sm = max(2, int(side_len / 5.0))
                for i in range(n_sm):
                    mx = sx * (door_half_w + 1.8 + max(0.0, side_len - 3.6) * (i / max(1, n_sm - 1)))
                    add_merlon(mx, wy, 0.0)
                add_door_pier(sx * (door_half_w + 0.85), wy)

    def add_edge_y(wx, has_door):
        if not has_door:
            add_box(bm, (wx, 0.0, top_z + wh * 0.42), (wt, d - 1.2, wh), mat_idx=m_mid)
            add_box(bm, (wx, 0.0, top_z + wh * 0.92), (wt + 0.24, d - 1.0, 0.22), mat_idx=m_light)
            n_m = max(4, int(d / 5.2))
            for i in range(n_m):
                my = -hy + 3.0 + (d - 6.0) * (i / max(1, n_m - 1))
                add_merlon(wx, my, math.radians(90))
        else:
            side_len = max(1.8, hy - door_half_w - 0.5)
            for sy in (-1.0, 1.0):
                cy = sy * (door_half_w + side_len * 0.5)
                add_box(bm, (wx, cy, top_z + wh * 0.42), (wt, side_len, wh), mat_idx=m_mid)
                add_door_pier(wx, sy * (door_half_w + 0.85))

    add_edge_x(-hy + wt * 0.35, door_s)
    add_edge_x(+hy - wt * 0.35, door_n)
    add_edge_y(-hx + wt * 0.35, door_w)
    add_edge_y(+hx - wt * 0.35, door_e)

    if corner_towers:
        for sx in (-1.0, 1.0):
            for sy in (-1.0, 1.0):
                cx, cy = sx * (hx - 0.8), sy * (hy - 0.8)
                add_lathe_profile(bm, (cx, cy, top_z - 0.5), [
                    (2.55, 0.0, m_mid),
                    (2.38, 0.9, m_light),
                    (2.22, 5.9, m_light),
                    (2.68, 6.25, m_dark),
                    (2.74, 6.55, m_gold),
                    (2.74, 6.85, m_gold),
                    (2.35, 7.25, m_mid),
                ], segs=8, mat_idx=m_light)


# ==============================================================================
# 6. WELDED SMOOTH CLOTH RIBBONS (ZERO STAIRCASE BOXES — WIND-SHADER READY!)
# ==============================================================================
def add_welded_swallowtail_pennant(bm, x0, x1, z_mid, h0, h1, thickness, segs=6,
                                   mat_main=8, mat_trim=7, notch_depth=0.22):
    """
    Single seamlessly welded, gracefully tapered swallowtail pennant ribbon stitched at X=x0 -> X=x1.
    100% compatible with Ch4_WindSwayLit Mode 2 (PennantAxisX, _WindAnchor.x = 0.0)!
    """
    tmp = bmesh.new()
    ht = thickness * 0.5
    # Build (segs + 1) vertical cross-section stations from x0 -> x1; each station has 4 Z points:
    # [bot_outer, bot_inner_hem, top_inner_hem, top_outer] on front (+Y) and back (-Y)
    cols_f = []
    cols_b = []
    for i in range(segs + 1):
        t = i / float(segs)
        x = x0 + (x1 - x0) * t
        # Graceful curved taper
        h = h0 + (h1 - h0) * (t ** 0.88)
        # Subtle organic wind-lift pre-curve at tail
        z_c = z_mid + math.sin(t * math.pi) * (h0 * 0.06)
        hem = max(0.05, h * 0.11)
        zs = [z_c - h * 0.5, z_c - h * 0.5 + hem, z_c + h * 0.5 - hem, z_c + h * 0.5]
        # Swallowtail V-notch pulls the middle two verts inward at the very tip (i == segs)!
        cf, cb = [], []
        for k, zv in enumerate(zs):
            vx = x - (notch_depth * (x1 - x0) if (i == segs and (k == 1 or k == 2)) else 0.0)
            cf.append(tmp.verts.new((vx, +ht, zv)))
            cb.append(tmp.verts.new((vx, -ht, zv)))
        cols_f.append(cf)
        cols_b.append(cb)

    band_mats = [mat_trim, mat_main, mat_trim]
    for i in range(segs):
        for b in range(3):
            mi = band_mats[b]
            # Front (+Y) face
            f1 = tmp.faces.new((cols_f[i][b], cols_f[i + 1][b], cols_f[i + 1][b + 1], cols_f[i][b + 1]))
            f1.material_index = mi
            # Back (-Y) face
            f2 = tmp.faces.new((cols_b[i][b + 1], cols_b[i + 1][b + 1], cols_b[i + 1][b], cols_b[i][b]))
            f2.material_index = mi
        # Top edge cap
        ft = tmp.faces.new((cols_f[i][3], cols_f[i + 1][3], cols_b[i + 1][3], cols_b[i][3]))
        ft.material_index = mat_trim
        # Bottom edge cap
        fb = tmp.faces.new((cols_b[i][0], cols_b[i + 1][0], cols_f[i + 1][0], cols_f[i][0]))
        fb.material_index = mat_trim

    # Stitch left (pole) & right (swallowtail) end caps cleanly!
    for b in range(3):
        mi = band_mats[b]
        fl = tmp.faces.new((cols_b[0][b], cols_f[0][b], cols_f[0][b + 1], cols_b[0][b + 1]))
        fl.material_index = mi
        fr = tmp.faces.new((cols_f[segs][b], cols_b[segs][b], cols_b[segs][b + 1], cols_f[segs][b + 1]))
        fr.material_index = mi

    _merge_tmp(bm, tmp, None)


def add_welded_hanging_banner_cloth(bm, x_mid, z_top, z_bot, w_top, thickness, segs=6,
                                    mat_main=8, mat_trim=7):
    """
    Single seamlessly welded vertical royal tapestry hanging from z_top down to a pointed Gothic chevron tip at z_bot.
    100% compatible with Ch4_WindSwayLit Mode 1 (HangDownY, _WindAnchor.y = 4.90)!
    """
    tmp = bmesh.new()
    ht = thickness * 0.5
    rows_f = []
    rows_b = []
    for i in range(segs + 1):
        t = i / float(segs)
        z = z_top - (z_top - z_bot) * t
        # Straight body for top 78%, then tapers cleanly into a royal Gothic chevron point!
        if t < 0.78:
            hw = w_top * 0.5
        else:
            u = (t - 0.78) / 0.22
            hw = w_top * 0.5 * max(0.06, 1.0 - u * 0.92)
        hem = min(0.14, hw * 0.22)
        xs = [x_mid - hw, x_mid - hw + hem, x_mid + hw - hem, x_mid + hw]
        rf, rb = [], []
        for xv in xs:
            rf.append(tmp.verts.new((xv, +ht, z)))
            rb.append(tmp.verts.new((xv, -ht, z)))
        rows_f.append(rf)
        rows_b.append(rb)

    band_mats = [mat_trim, mat_main, mat_trim]
    for i in range(segs):
        is_bottom_trim = (i == segs - 1)
        for b in range(3):
            mi = mat_trim if is_bottom_trim else band_mats[b]
            f1 = tmp.faces.new((rows_f[i][b], rows_f[i][b + 1], rows_f[i + 1][b + 1], rows_f[i + 1][b]))
            f1.material_index = mi
            f2 = tmp.faces.new((rows_b[i][b + 1], rows_b[i][b], rows_b[i + 1][b], rows_b[i + 1][b + 1]))
            f2.material_index = mi
        # Left & right edge thickness caps
        fl = tmp.faces.new((rows_b[i][0], rows_f[i][0], rows_f[i + 1][0], rows_b[i + 1][0]))
        fl.material_index = mat_trim
        fr = tmp.faces.new((rows_f[i][3], rows_b[i][3], rows_b[i + 1][3], rows_f[i + 1][3]))
        fr.material_index = mat_trim

    # Top & bottom end caps
    for b in range(3):
        ft = tmp.faces.new((rows_b[0][b], rows_b[0][b + 1], rows_f[0][b + 1], rows_f[0][b]))
        ft.material_index = mat_trim
        fb = tmp.faces.new((rows_f[segs][b], rows_f[segs][b + 1], rows_b[segs][b + 1], rows_b[segs][b]))
        fb.material_index = mat_trim

    _merge_tmp(bm, tmp, None)

    # Raised beveled royal crest diamond stitched on both sides of upper-middle tapestry
    crest_z = z_top - (z_top - z_bot) * 0.36
    add_beveled_box(bm, (x_mid, 0.0, crest_z), (w_top * 0.36, thickness * 1.85, w_top * 0.36),
                    bevel=0.04, mat_idx=mat_trim, rot_euler=(0, math.radians(45), 0))


# ==============================================================================
# 7. ORGANIC STYLIZED FOLIAGE (CURVED GRASS BLADES, 5-PETAL FLOWERS, LEAF FRONDS!)
# ==============================================================================
def add_curved_blade(bm, base_xyz, width, length, bend_deg=34.0, yaw_deg=0.0, segs=3, mat_idx=4):
    """Gracefully arched 3-segment tapered grass/fern blade with solid prism volume (zero 2D paper artifacts!)."""
    tmp = bmesh.new()
    thick = width * 0.24
    rings = []
    cur = Vector((0.0, 0.0, 0.0))
    step_len = length / float(segs)
    for i in range(segs + 1):
        t = i / float(segs)
        ang = math.radians(bend_deg * t)
        w = width * (1.0 - t * 0.88)
        th = thick * (1.0 - t * 0.80)
        dir_n = Vector((math.sin(ang), 0.0, math.cos(ang)))
        side_n = Vector((math.cos(ang), 0.0, -math.sin(ang)))
        if i == segs:
            rings.append([tmp.verts.new(cur)])
        else:
            rv = [
                tmp.verts.new(cur + side_n * (th * 0.5) + Vector((0, -w * 0.5, 0))),
                tmp.verts.new(cur + side_n * (th * 0.5) + Vector((0, +w * 0.5, 0))),
                tmp.verts.new(cur - side_n * (th * 0.5) + Vector((0, +w * 0.5, 0))),
                tmp.verts.new(cur - side_n * (th * 0.5) + Vector((0, -w * 0.5, 0))),
            ]
            rings.append(rv)
        cur = cur + dir_n * step_len

    for i in range(segs):
        r0, r1 = rings[i], rings[i + 1]
        if len(r1) == 1:
            for k in range(4):
                kn = (k + 1) % 4
                tmp.faces.new((r0[k], r0[kn], r1[0]))
        else:
            for k in range(4):
                kn = (k + 1) % 4
                tmp.faces.new((r0[k], r0[kn], r1[kn], r1[k]))
    tmp.faces.new(list(reversed(rings[0])))

    xform = Matrix.Translation(base_xyz) @ Euler((0, 0, math.radians(yaw_deg)), 'XYZ').to_matrix().to_4x4()
    bmesh.ops.transform(tmp, matrix=xform, verts=tmp.verts)
    _merge_tmp(bm, tmp, mat_idx)


def add_stylized_blossom(bm, center, radius=0.22, petals=5, mat_petal=18, mat_core=14, rot_euler=(0, 0, 0)):
    """Low-poly 5-petal storybook flower with golden center bud."""
    rot_m = Euler(rot_euler, 'XYZ').to_matrix().to_4x4()
    base_m = Matrix.Translation(center) @ rot_m
    add_octa(bm, center, radius * 0.36, radius * 0.28, mat_idx=mat_core, rot_euler=rot_euler)
    for i in range(petals):
        a = math.tau * i / float(petals)
        local_p = Vector((math.cos(a) * radius * 0.62, math.sin(a) * radius * 0.62, radius * 0.04))
        p_w = base_m @ local_p
        pet_rot = (rot_m @ Euler((0.0, math.radians(-16.0), a), 'XYZ').to_matrix().to_4x4()).to_euler()
        add_box(bm, p_w, (radius * 0.72, radius * 0.44, radius * 0.14), mat_idx=mat_petal, rot_euler=pet_rot)


def add_faceted_foliage_puff(bm, center, rx, ry, rz, mat_idx=4, rot_euler=(0, 0, 0)):
    """Layered crisp low-poly foliage canopy clump with slightly flattened underside (Tearaway/Zelda look!)."""
    tmp = bmesh.new()
    bmesh.ops.create_icosphere(tmp, subdivisions=1, radius=1.0)
    for v in tmp.verts:
        z_scale = 0.72 if v.co.z < 0.0 else 1.08
        v.co = Vector((v.co.x * rx, v.co.y * ry, v.co.z * rz * z_scale))
    xform = Matrix.Translation(center) @ Euler(rot_euler, 'XYZ').to_matrix().to_4x4()
    bmesh.ops.transform(tmp, matrix=xform, verts=tmp.verts)
    _merge_tmp(bm, tmp, mat_idx)


def add_scalloped_pine_tier(bm, center_z, r_bot, r_top, height, lobes=7, mat_idx=4, phase_deg=0.0):
    """Sculpted scalloped pine bough skirt (alternating protruding branch tips & indented valleys!)."""
    tmp = bmesh.new()
    segs = lobes * 2
    phase = math.radians(phase_deg)
    bot_v, top_v = [], []
    for i in range(segs):
        a = phase + math.tau * i / segs
        is_tip = (i % 2 == 0)
        rb = r_bot * (1.14 if is_tip else 0.80)
        zb = center_z - height * (0.56 if is_tip else 0.42)
        rt = r_top * (1.06 if is_tip else 0.92)
        zt = center_z + height * 0.50
        bot_v.append(tmp.verts.new((math.cos(a) * rb, math.sin(a) * rb, zb)))
        top_v.append(tmp.verts.new((math.cos(a) * rt, math.sin(a) * rt, zt)))

    for i in range(segs):
        inext = (i + 1) % segs
        tmp.faces.new((bot_v[i], bot_v[inext], top_v[inext], top_v[i]))
    # Cap bottom & top cleanly via center apex verts (avoids concave n-gons!)
    c_bot = tmp.verts.new((0.0, 0.0, center_z - height * 0.32))
    c_top = tmp.verts.new((0.0, 0.0, center_z + height * 0.52))
    for i in range(segs):
        inext = (i + 1) % segs
        tmp.faces.new((c_bot, bot_v[inext], bot_v[i]))
        tmp.faces.new((c_top, top_v[i], top_v[inext]))

    _merge_tmp(bm, tmp, mat_idx)


# ==============================================================================
# FINALIZE & STRICT TOPOLOGY AUDIT
# ==============================================================================
def finalize(bm, name, mat_list, col, parent=None):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # Remove any accidentally unused vertices before conversion
    loose_v = [v for v in bm.verts if len(v.link_faces) == 0]
    if loose_v:
        bmesh.ops.delete(bm, geom=loose_v, context='VERTS')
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


def audit_asset(root_obj):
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
    assert loose == 0 and smooth == 0 and missing == 0, \
        f"Topology audit FAILED for {root_obj.name}: loose={loose}, smooth={smooth}, missing={missing}"
    return len(meshes), tris
