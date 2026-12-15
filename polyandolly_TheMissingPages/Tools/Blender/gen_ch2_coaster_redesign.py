"""Generate Tools/Blender/Ch2_Coaster_Redesign.blend for user inspection & approval:
1. Ch2_IceAnswerBarrier (7.6m x 2.6m x 1.1m centered at (0,0,0)):
   Low-poly faceted solid-color ice wall with snow cap, jagged hanging corner icicles,
   and bottom snow tufts (clear middle face for AnswerText_TMP).
2. Ch2_IceAnswerBarrier_Fractured_Root (16 convex 3D Voronoi shards sliced from Ch2_IceAnswerBarrier).
3. Ch2_CapsuleMinecart (0.90m rail gauge wooden/cardboard + iron strapped minecart with
   4 spoked octagonal wheels and front hanging lantern, solid color).

Usage:
    F:\\blender\\4.5\\blender.exe --background --python Tools\\Blender\\gen_ch2_coaster_redesign.py
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Euler, Matrix

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_BLEND = os.path.join(SCRIPT_DIR, "Ch2_Coaster_Redesign.blend")

MAT_SPECS = {
    # Solid Ice Answer Barrier palette (matches Mat_Ch2_Solid_* / Mat_Ch2_IceCyan)
    "Mat_Ch2_IceCyan": ((0.44, 0.80, 0.91, 1.0), 0.25, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_IceFacetMid": ((0.35, 0.72, 0.85, 1.0), 0.28, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_IceFacetLight": ((0.64, 0.89, 0.96, 1.0), 0.22, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_SnowWhite": ((0.93, 0.95, 0.98, 1.0), 0.45, 0.0, (0.0, 0.0, 0.0)),
    # Solid Minecart & Cardboard Edge palette (matches Ch2_Coaster solid materials)
    "Mat_Ch2_Solid_CoasterDeckLight": ((0.72, 0.50, 0.28, 1.0), 0.65, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_CoasterTimber": ((0.56, 0.39, 0.25, 1.0), 0.72, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_CoasterTimberDark": ((0.38, 0.25, 0.16, 1.0), 0.78, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_CartIron": ((0.27, 0.28, 0.33, 1.0), 0.48, 0.25, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_CartIronLight": ((0.40, 0.41, 0.46, 1.0), 0.42, 0.28, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_LanternAmber": ((1.00, 0.80, 0.30, 1.0), 0.25, 0.0, (1.00, 0.72, 0.20)),
}


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def setup_materials():
    mats = {}
    for name, (base_col, rough, metal, emit_col) in MAT_SPECS.items():
        mat = bpy.data.materials.new(name=name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = base_col
            if "Roughness" in bsdf.inputs:
                bsdf.inputs["Roughness"].default_value = rough
            if "Metallic" in bsdf.inputs:
                bsdf.inputs["Metallic"].default_value = metal
            if "Emission Color" in bsdf.inputs:
                bsdf.inputs["Emission Color"].default_value = (*emit_col, 1.0)
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = 1.8 if any(emit_col) else 0.0
        mats[name] = mat
    return mats


def ensure_collection(name, parent=None):
    col = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(col)
    else:
        parent.children.link(col)
    return col


def add_box(bm, center, size, mat_idx=0, rot_euler=(0.0, 0.0, 0.0), taper_top_x=1.0, taper_top_y=1.0):
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    sx, sy, sz = size
    cx, cy, cz = center
    rot_m = Euler(rot_euler, "XYZ").to_matrix()
    for v in verts:
        x = v.co.x * sx
        y = v.co.y * sy
        z = v.co.z * sz
        if v.co.z > 0.0:
            x *= taper_top_x
            y *= taper_top_y
        p = rot_m @ Vector((x, y, z))
        v.co = Vector((cx + p.x, cy + p.y, cz + p.z))
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
    return verts


def add_cylinder(bm, center, radius, depth, segments, axis="Z", mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segments,
        radius1=radius, radius2=radius, depth=depth
    )
    verts = res["verts"]
    axis_rot = Matrix.Identity(3)
    if axis == "X":
        axis_rot = Euler((0.0, math.pi * 0.5, 0.0), "XYZ").to_matrix()
    elif axis == "Y":
        axis_rot = Euler((math.pi * 0.5, 0.0, 0.0), "XYZ").to_matrix()
    rot_m = Euler(rot_euler, "XYZ").to_matrix() @ axis_rot
    cvec = Vector(center)
    for v in verts:
        v.co = cvec + (rot_m @ v.co)
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
    return verts


def add_icicle_cone(bm, tip_base_center, rx, ry, length_z, mat_idx=3, tilt_y=0.0):
    """Hanging triangular low-poly icicle pointing downward (-Z) from tip_base_center."""
    cx, cy, cz = tip_base_center
    verts = [
        bm.verts.new(Vector((cx - rx, cy - ry * 0.4, cz))),
        bm.verts.new(Vector((cx + rx, cy - ry * 0.4, cz))),
        bm.verts.new(Vector((cx, cy + ry, cz))),
        bm.verts.new(Vector((cx + tilt_y, cy - ry * 0.15, cz - length_z))),
    ]
    tris = [(0, 1, 3), (1, 2, 3), (2, 0, 3), (0, 2, 1)]
    for a, b, c in tris:
        try:
            f = bm.faces.new((verts[a], verts[b], verts[c]))
            f.material_index = mat_idx
        except ValueError:
            pass


def build_ice_barrier_bmesh():
    """Build Ch2_IceAnswerBarrier (7.6m x 2.6m x 1.1m centered around origin) with faceted solid ice triangles,
    top snow crust, hanging corner icicles, and bottom snow tufts.
    Material indices:
      0: Mat_Ch2_IceCyan
      1: Mat_Ch2_Solid_IceFacetMid
      2: Mat_Ch2_Solid_IceFacetLight
      3: Mat_Ch2_Solid_SnowWhite
      4: Mat_Ch2_Solid_CoasterTimberDark (subtle cardboard rim)
    """
    rng = random.Random(2026)
    w, d, h = 7.60, 1.06, 2.52
    nx, nz = 9, 4
    hw, hd, hh = w * 0.5, d * 0.5, h * 0.5

    bm = bmesh.new()

    # Create perturbed front & back grid vertices
    # Keep central horizontal strip (|x| <= 2.3, |z| <= 0.65) gentler in Y so TMP text sits crisp above face!
    front_grid = [[None] * (nz + 1) for _ in range(nx + 1)]
    back_grid = [[None] * (nz + 1) for _ in range(nx + 1)]

    for ix in range(nx + 1):
        u = ix / nx
        x0 = -hw + u * w
        for iz in range(nz + 1):
            v = iz / nz
            z0 = -hh + v * h

            # Taper slightly inward near top and jitter interior facets
            taper_x = 1.0 - 0.045 * (v ** 1.3)
            jx = 0.0 if (ix == 0 or ix == nx) else rng.uniform(-0.14, 0.14)
            jz = 0.0 if (iz == 0 or iz == nz) else rng.uniform(-0.07, 0.07)

            # Organic low-poly faceted relief (slightly wider near lower-mid, recessed at top)
            profile_y = hd * (0.94 + 0.12 * math.sin(v * math.pi) - 0.16 * (v ** 2))
            in_text_zone = (abs(x0) < 2.35 and abs(z0) < 0.72)
            jy_f = rng.uniform(-0.03, 0.04) if in_text_zone else rng.uniform(-0.11, 0.14)
            jy_b = rng.uniform(-0.03, 0.04) if in_text_zone else rng.uniform(-0.11, 0.14)

            px = x0 * taper_x + jx
            pz = z0 + jz
            front_grid[ix][iz] = bm.verts.new(Vector((px, -(profile_y + jy_f), pz)))
            back_grid[ix][iz] = bm.verts.new(Vector((px, +(profile_y + jy_b), pz)))

    # Subtle cardboard core lip along outer left/right/bottom perimeter
    def add_tri(v0, v1, v2, mat_idx):
        try:
            f = bm.faces.new((v0, v1, v2))
            f.material_index = mat_idx
            return f
        except ValueError:
            return None

    for ix in range(nx):
        for iz in range(nz):
            flip = ((ix + iz) % 2 == 0)
            f00, f10 = front_grid[ix][iz], front_grid[ix + 1][iz]
            f01, f11 = front_grid[ix][iz + 1], front_grid[ix + 1][iz + 1]
            b00, b10 = back_grid[ix][iz], back_grid[ix + 1][iz]
            b01, b11 = back_grid[ix][iz + 1], back_grid[ix + 1][iz + 1]

            # Choose solid ice facet tones (prefer lighter/medium cyan in center for text legibility)
            m_choices = (0, 1, 2)
            m1 = rng.choice(m_choices)
            m2 = rng.choice(m_choices)
            if abs(-hw + (ix + 0.5) / nx * w) < 2.2 and abs(-hh + (iz + 0.5) / nz * h) < 0.65:
                m1 = 0 if ((ix + iz) % 2 == 0) else 2
                m2 = 2 if ((ix + iz) % 2 == 0) else 0

            if flip:
                add_tri(f00, f10, f11, m1)
                add_tri(f00, f11, f01, m2)
                add_tri(b00, b11, b10, m1)
                add_tri(b00, b01, b11, m2)
            else:
                add_tri(f00, f10, f01, m1)
                add_tri(f10, f11, f01, m2)
                add_tri(b00, b01, b10, m1)
                add_tri(b10, b01, b11, m2)

    # Close perimeter boundary quads (top, bottom, left, right)
    for ix in range(nx):
        # Top (iz = nz)
        add_tri(front_grid[ix][nz], front_grid[ix + 1][nz], back_grid[ix + 1][nz], 0)
        add_tri(front_grid[ix][nz], back_grid[ix + 1][nz], back_grid[ix][nz], 2)
        # Bottom (iz = 0) - cardboard core rim look
        add_tri(front_grid[ix + 1][0], front_grid[ix][0], back_grid[ix][0], 4)
        add_tri(front_grid[ix + 1][0], back_grid[ix][0], back_grid[ix + 1][0], 4)

    for iz in range(nz):
        # Left edge (ix = 0)
        add_tri(back_grid[0][iz], front_grid[0][iz], front_grid[0][iz + 1], 4)
        add_tri(back_grid[0][iz], front_grid[0][iz + 1], back_grid[0][iz + 1], 1)
        # Right edge (ix = nx)
        add_tri(front_grid[nx][iz], back_grid[nx][iz], back_grid[nx][iz + 1], 4)
        add_tri(front_grid[nx][iz], back_grid[nx][iz + 1], front_grid[nx][iz + 1], 1)

    # Top folded snow caps (left & right upper wings + thin center top crest)
    add_box(bm, (0.0, 0.0, hh + 0.04), (w * 0.91, d * 0.92, 0.14), mat_idx=3, taper_top_x=0.96, taper_top_y=0.90)
    for sgn in (-1.0, 1.0):
        # Corner snow crust slab overlapping upper front/back edges
        add_box(bm, (sgn * 2.55, 0.0, hh - 0.02), (2.25, d * 1.12, 0.24), mat_idx=3, rot_euler=(0.0, sgn * 0.04, 0.0), taper_top_x=0.94, taper_top_y=0.88)
        # Sharp hanging icicles on BOTH front (-Y) and back (+Y) upper corners
        icicle_specs = [
            (sgn * 3.18, 0.14, 0.72),
            (sgn * 2.86, 0.17, 0.92),
            (sgn * 2.52, 0.13, 0.62),
            (sgn * 2.24, 0.10, 0.42),
        ]
        for ix_pos, r_ic, len_ic in icicle_specs:
            for side_y in (-1.0, 1.0):
                add_icicle_cone(
                    bm,
                    (ix_pos, side_y * (hd * 0.96), hh - 0.08),
                    rx=r_ic, ry=0.12, length_z=len_ic, mat_idx=3,
                    tilt_y=sgn * 0.03
                )

    # Bottom white folded snow mounds / tufts (matching reference photo's left & right bottom snow patches)
    for sgn, x_off in ((-1.0, -1.55), (1.0, 1.42)):
        for side_y in (-1.0, 1.0):
            add_box(
                bm,
                (x_off, side_y * (hd * 0.92), -hh + 0.03),
                (1.42, 0.42, 0.20),
                mat_idx=3,
                rot_euler=(side_y * 0.14, 0.0, sgn * 0.08),
                taper_top_x=0.72, taper_top_y=0.68
            )
            add_box(
                bm,
                (x_off + sgn * 0.28, side_y * (hd * 1.06), -hh - 0.02),
                (0.74, 0.34, 0.14),
                mat_idx=3,
                rot_euler=(side_y * 0.18, 0.0, -sgn * 0.12),
                taper_top_x=0.60, taper_top_y=0.60
            )

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def clip_bmesh_to_voronoi_cell(src_bm, seeds, cell_idx, inner_mat_idx):
    bm = src_bm.copy()
    si = seeds[cell_idx]

    for j, sj in enumerate(seeds):
        if j == cell_idx:
            continue
        mid = (si + sj) * 0.5
        normal = sj - si
        if normal.length_squared < 1e-8:
            continue
        normal.normalize()

        if all((v.co - mid).dot(normal) <= 1e-5 for v in bm.verts):
            continue
        if all((v.co - mid).dot(normal) >= -1e-5 for v in bm.verts):
            bm.free()
            return None

        old_faces = set(bm.faces)
        geom = list(bm.verts) + list(bm.edges) + list(bm.faces)
        bmesh.ops.bisect_plane(
            bm, geom=geom, dist=1e-5, plane_co=mid, plane_no=normal,
            clear_outer=True, clear_inner=False
        )
        open_edges = [e for e in bm.edges if e.is_boundary]
        if open_edges:
            res_fill = bmesh.ops.holes_fill(bm, edges=open_edges, sides=0)
            for f in res_fill.get("faces", []):
                f.material_index = inner_mat_idx
        for f in bm.faces:
            if f not in old_faces and f.material_index < 0:
                f.material_index = inner_mat_idx
        if len(bm.verts) < 4 or len(bm.faces) < 4:
            bm.free()
            return None

    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    if len(bm.verts) < 4 or len(bm.faces) < 4:
        bm.free()
        return None
    bm.normal_update()
    return bm


def build_ice_answer_barrier_and_shards(mats, col_intact, col_frac):
    bm_full = build_ice_barrier_bmesh()
    mat_keys = (
        "Mat_Ch2_IceCyan",
        "Mat_Ch2_Solid_IceFacetMid",
        "Mat_Ch2_Solid_IceFacetLight",
        "Mat_Ch2_Solid_SnowWhite",
        "Mat_Ch2_Solid_CoasterTimberDark",
    )

    mesh = bpy.data.meshes.new("Ch2_IceAnswerBarrier_Mesh")
    bm_full.to_mesh(mesh)
    for mk in mat_keys:
        mesh.materials.append(mats[mk])
    for p in mesh.polygons:
        p.use_smooth = False

    obj = bpy.data.objects.new("Ch2_IceAnswerBarrier", mesh)
    obj.location = (0.0, 0.0, 0.0)
    col_intact.objects.link(obj)

    # 16 Voronoi shards parented under Ch2_IceAnswerBarrier_Fractured_Root placed cleanly to the right (+8.6m X)
    frac_root = bpy.data.objects.new("Ch2_IceAnswerBarrier_Fractured_Root", None)
    frac_root.location = (8.8, 0.0, 0.0)
    col_frac.objects.link(frac_root)

    rng = random.Random(42)
    seeds = []
    for ix in range(8):
        for iz in range(2):
            sx = -3.35 + ix * (6.70 / 7.0) + rng.uniform(-0.18, 0.18)
            sy = rng.uniform(-0.18, 0.18)
            sz = -0.58 + iz * 1.16 + rng.uniform(-0.14, 0.14)
            seeds.append(Vector((sx, sy, sz)))

    created = 0
    for idx in range(len(seeds)):
        cell_bm = clip_bmesh_to_voronoi_cell(bm_full, seeds, idx, inner_mat_idx=(idx % 2))
        if cell_bm is None:
            continue
        c_world = sum((v.co for v in cell_bm.verts), Vector((0, 0, 0))) / len(cell_bm.verts)
        for v in cell_bm.verts:
            v.co -= c_world

        sm = bpy.data.meshes.new(f"Ch2_IceAnswerBarrier_Shard_{created:02d}_Mesh")
        cell_bm.to_mesh(sm)
        cell_bm.free()
        for mk in mat_keys:
            sm.materials.append(mats[mk])
        for p in sm.polygons:
            p.use_smooth = False

        so = bpy.data.objects.new(f"Ch2_IceAnswerBarrier_Shard_{created:02d}", sm)
        so.parent = frac_root
        so.location = c_world
        col_frac.objects.link(so)
        created += 1

    bm_full.free()
    print(f"[gen_ch2_coaster_redesign] Built Ch2_IceAnswerBarrier + {created} Voronoi shards.")
    return obj, frac_root


def add_flared_cart_plank_wall(bm, center, span_u, height_z, thickness, mat_idx, along_x=True, flare_out_sign=1.0, flare_angle=0.14):
    """Add a wooden slat angled slightly outward vertically matching flared minecart walls."""
    if along_x:
        rot = (flare_out_sign * flare_angle, 0.0, 0.0)
        size = (span_u, thickness, height_z)
    else:
        rot = (0.0, -flare_out_sign * flare_angle, 0.0)
        size = (thickness, span_u, height_z)
    add_box(bm, center, size, mat_idx=mat_idx, rot_euler=rot)


def add_spoked_wheel(bm, center, mat_rim, mat_hub):
    """Build an 8-spoked octagonal dark iron minecart wheel oriented along X axis."""
    cx, cy, cz = center
    # Outer octagonal tire ring built from 8 rim segments + inner hub + 4 cross spokes
    r_outer = 0.285
    r_inner = 0.185
    wheel_thick = 0.135
    n_seg = 8
    for i in range(n_seg):
        a0 = (i + 0.5) * (2.0 * math.pi / n_seg)
        r_mid = (r_outer + r_inner) * 0.5
        seg_len = 2.0 * r_outer * math.sin(math.pi / n_seg) * 0.96
        seg_thick = r_outer - r_inner
        py = cy + math.cos(a0) * r_mid
        pz = cz + math.sin(a0) * r_mid
        add_box(bm, (cx, py, pz), (wheel_thick, seg_thick, seg_len), mat_idx=mat_rim, rot_euler=(a0, 0.0, 0.0))

    # 4 crossing spokes (diameters)
    for k in range(4):
        ang = k * (math.pi / 4.0)
        add_box(bm, (cx, cy, cz), (wheel_thick * 0.65, 0.055, r_inner * 2.0), mat_idx=mat_hub, rot_euler=(ang, 0.0, 0.0))

    # Central octagonal axle hub + outer hex nut cap
    add_cylinder(bm, (cx, cy, cz), radius=0.095, depth=wheel_thick * 1.18, segments=8, axis="X", mat_idx=mat_hub)
    sgn = 1.0 if cx > 0 else -1.0
    add_cylinder(bm, (cx + sgn * 0.075, cy, cz), radius=0.052, depth=0.05, segments=6, axis="X", mat_idx=mat_rim)


def build_capsule_minecart(mats, col_cart):
    """Build Ch2_CapsuleMinecart oriented +Y forward (= Unity +Z forward via --bake-space).
    Rail gauge = 0.90m (wheels at X = +/-0.45m), wheel bottom Z = +0.04m,
    wooden floor top Z = +0.39m, flared top rim Z = +1.18m.
    Material indices:
      0: Mat_Ch2_Solid_CoasterDeckLight (highlight planks)
      1: Mat_Ch2_Solid_CoasterTimber (main wood planks & posts)
      2: Mat_Ch2_Solid_CoasterTimberDark (chassis beams & dark wood base)
      3: Mat_Ch2_Solid_CartIron (iron straps, rim, wheel rim)
      4: Mat_Ch2_Solid_CartIronLight (bolts, hubs, lantern housing)
      5: Mat_Ch2_Solid_LanternAmber (front lantern glow core)
    """
    bm = bmesh.new()
    w_bot, l_bot = 1.14, 1.98
    z_floor = 0.34
    z_rim = 1.16
    wall_h = z_rim - z_floor
    flare = 0.14  # radians (~8 degrees outward)

    # 1. Bottom wooden bed & longitudinal chassis runners + front hitch bumper
    for ix, sx in enumerate((-0.34, 0.0, 0.34)):
        add_box(bm, (sx, 0.0, z_floor), (0.35, l_bot, 0.08), mat_idx=(0 if ix == 1 else 1))
    # Undercarriage timber frame beams
    for sx in (-0.45, 0.45):
        add_box(bm, (sx, 0.0, 0.25), (0.14, 1.72, 0.14), mat_idx=2)
    for sy in (-0.58, 0.58):
        add_box(bm, (0.0, sy, 0.26), (1.06, 0.18, 0.14), mat_idx=2)
    # Front iron hitch coupler (+Y forward) and rear bumper
    add_box(bm, (0.0, l_bot * 0.5 + 0.06, 0.27), (0.28, 0.22, 0.11), mat_idx=3)
    add_cylinder(bm, (0.0, l_bot * 0.5 + 0.14, 0.27), radius=0.065, depth=0.09, segments=8, axis="Z", mat_idx=4)

    # 2. 4 Spoked Octagonal Minecart Wheels on X = +/-0.45m rail gauge
    for sx in (-0.45, 0.45):
        for sy in (-0.58, 0.58):
            add_spoked_wheel(bm, (sx, sy, 0.285), mat_rim=3, mat_hub=4)

    # 3. 4 Angled Corner Wooden Posts
    for sgn_x in (-1.0, 1.0):
        for sgn_y in (-1.0, 1.0):
            add_box(
                bm,
                (sgn_x * (w_bot * 0.48 + 0.05), sgn_y * (l_bot * 0.48 + 0.04), (z_floor + z_rim) * 0.5),
                (0.14, 0.14, wall_h + 0.06),
                mat_idx=2,
                rot_euler=(sgn_y * flare, -sgn_x * flare, 0.0),
            )

    # 4. Flared Horizontal Plank Slats (3 stacked tiers on Left, Right, Front, Back)
    plank_zs = (0.48, 0.74, 0.99)
    for idx_p, pz in enumerate(plank_zs):
        dz = pz - z_floor
        out_off = dz * math.tan(flare)
        m_plank = 0 if idx_p == 1 else 1
        span_x = w_bot + 2.0 * out_off + 0.04
        span_y = l_bot + 2.0 * out_off + 0.04
        for sgn_x in (-1.0, 1.0):
            add_flared_cart_plank_wall(bm, (sgn_x * (w_bot * 0.5 + out_off), 0.0, pz), span_y, 0.22, 0.075, m_plank, along_x=False, flare_out_sign=sgn_x, flare_angle=flare)
        for sgn_y in (-1.0, 1.0):
            add_flared_cart_plank_wall(bm, (0.0, sgn_y * (l_bot * 0.5 + out_off), pz), span_x, 0.22, 0.075, m_plank, along_x=True, flare_out_sign=sgn_y, flare_angle=flare)

    # 5. Solid Dark Iron Top Collar Trim & Corner L-Brackets + Side Vertical Iron Straps with Hex Bolts
    top_out = wall_h * math.tan(flare)
    top_w = w_bot + 2.0 * top_out + 0.08
    top_l = l_bot + 2.0 * top_out + 0.08
    # Top iron frame rails (front, back, left, right)
    for sgn_y in (-1.0, 1.0):
        add_box(bm, (0.0, sgn_y * (top_l * 0.5 - 0.04), z_rim + 0.02), (top_w, 0.12, 0.14), mat_idx=3)
    for sgn_x in (-1.0, 1.0):
        add_box(bm, (sgn_x * (top_w * 0.5 - 0.04), 0.0, z_rim + 0.02), (0.12, top_l, 0.14), mat_idx=3)

    # Corner iron L-plates & decorative hex bolt heads (sleek flush collar plates matching reference minecart)
    for sgn_x in (-1.0, 1.0):
        for sgn_y in (-1.0, 1.0):
            for zb, off_r, h_p in ((z_rim + 0.02, top_out, 0.155), (z_floor + 0.07, 0.015, 0.15)):
                cx_c = sgn_x * (w_bot * 0.5 + off_r - 0.01)
                cy_c = sgn_y * (l_bot * 0.5 + off_r - 0.01)
                add_box(bm, (cx_c, cy_c, zb), (0.16, 0.16, h_p), mat_idx=4)
                add_cylinder(bm, (cx_c + sgn_x * 0.09, cy_c - sgn_y * 0.02, zb), radius=0.026, depth=0.025, segments=6, axis="X", mat_idx=3)
                add_cylinder(bm, (cx_c - sgn_x * 0.02, cy_c + sgn_y * 0.09, zb), radius=0.026, depth=0.025, segments=6, axis="Y", mat_idx=3)

    # 2 vertical iron straps along left and right sides with bolts
    for sgn_x in (-1.0, 1.0):
        for strap_y in (-0.42, 0.42):
            strap_x = sgn_x * (w_bot * 0.5 + wall_h * 0.5 * math.tan(flare) + 0.03)
            add_box(
                bm,
                (strap_x, strap_y, (z_floor + z_rim) * 0.5),
                (0.055, 0.11, wall_h + 0.04),
                mat_idx=3,
                rot_euler=(0.0, -sgn_x * flare, 0.0),
            )
            for bz in (0.48, 0.74, 0.99):
                bx = sgn_x * (w_bot * 0.5 + (bz - z_floor) * math.tan(flare) + 0.065)
                add_cylinder(bm, (bx, strap_y, bz), radius=0.026, depth=0.028, segments=6, axis="X", mat_idx=4)

    # 6. Front Hanging Iron Lantern on +Y Forward End (for Pod_Headlight!)
    ly_front = top_l * 0.5 + 0.02
    add_box(bm, (0.0, ly_front + 0.09, z_rim - 0.02), (0.12, 0.22, 0.10), mat_idx=3)
    add_box(bm, (0.0, ly_front + 0.18, z_rim - 0.10), (0.06, 0.06, 0.14), mat_idx=4)
    # Lantern tapered cap, amber glow box, bottom cap, corner ribs
    lz_lan = z_rim - 0.30
    ly_lan = ly_front + 0.18
    add_box(bm, (0.0, ly_lan, lz_lan + 0.13), (0.24, 0.24, 0.07), mat_idx=3, taper_top_x=0.48, taper_top_y=0.48)
    add_box(bm, (0.0, ly_lan, lz_lan), (0.16, 0.16, 0.19), mat_idx=5)
    add_box(bm, (0.0, ly_lan, lz_lan - 0.12), (0.22, 0.22, 0.06), mat_idx=3, taper_top_x=0.88, taper_top_y=0.88)
    for kx in (-0.085, 0.085):
        for ky in (-0.085, 0.085):
            add_box(bm, (kx, ly_lan + ky, lz_lan), (0.025, 0.025, 0.21), mat_idx=4)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("Ch2_CapsuleMinecart_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    for mk in (
        "Mat_Ch2_Solid_CoasterDeckLight",
        "Mat_Ch2_Solid_CoasterTimber",
        "Mat_Ch2_Solid_CoasterTimberDark",
        "Mat_Ch2_Solid_CartIron",
        "Mat_Ch2_Solid_CartIronLight",
        "Mat_Ch2_Solid_LanternAmber",
    ):
        mesh.materials.append(mats[mk])
    for p in mesh.polygons:
        p.use_smooth = False

    cart_obj = bpy.data.objects.new("Ch2_CapsuleMinecart", mesh)
    # Place clearly to the left of Ch2_IceAnswerBarrier in .blend GUI (exported centered via --center-root)
    cart_obj.location = (-6.2, -2.0, 0.0)
    col_cart.objects.link(cart_obj)
    print("[gen_ch2_coaster_redesign] Built Ch2_CapsuleMinecart (0.90m gauge).")
    return cart_obj


def setup_camera_and_lighting():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items else "CYCLES"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720

    world = bpy.data.worlds.new("Ch2_Preview_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg is not None:
        bg.inputs["Color"].default_value = (0.30, 0.27, 0.42, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    sun_data = bpy.data.lights.new("Sun", type="SUN")
    sun_data.energy = 2.8
    sun_obj = bpy.data.objects.new("Preview_Sun", sun_data)
    sun_obj.rotation_euler = Euler((0.75, 0.20, -0.65), "XYZ")
    scene.collection.objects.link(sun_obj)

    fill_data = bpy.data.lights.new("Fill", type="AREA")
    fill_data.energy = 250.0
    fill_data.size = 10.0
    fill_obj = bpy.data.objects.new("Preview_Fill", fill_data)
    fill_obj.location = (-6.0, -9.0, 5.5)
    fill_obj.rotation_euler = Euler((1.05, 0.0, -0.55), "XYZ")
    scene.collection.objects.link(fill_obj)

    cam_data = bpy.data.cameras.new("Preview_Camera")
    cam_obj = bpy.data.objects.new("Preview_Camera", cam_data)
    cam_obj.location = (1.8, -23.5, 5.4)
    direction = Vector((2.2, -0.4, 0.5)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    # Configure Material Preview shading inside .blend screens for user GUI inspection
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        space.clip_end = 500.0
                        if space.region_3d is not None:
                            space.region_3d.view_location = Vector((2.2, -0.4, 0.5))
                            space.region_3d.view_rotation = direction.to_track_quat("-Z", "Y")
                            space.region_3d.view_distance = 22.0


def render_previews():
    art_dir = os.path.join(
        os.environ.get("USERPROFILE", ""),
        ".gemini", "antigravity", "brain", "2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"
    )
    if not os.path.isdir(art_dir):
        return
    scene = bpy.context.scene
    cam = scene.camera

    # 1. Combined overview render
    scene.render.filepath = os.path.join(art_dir, "ch2_coaster_redesign_overview_blender.png")
    bpy.ops.render.render(write_still=True)

    # 2. Front-3/4 close-up of Ch2_CapsuleMinecart showing hanging lantern, hitch, spoked wheels, and bolts
    cart_center = Vector((-6.2, -2.0, 0.62))
    cam.location = Vector((-3.3, +1.55, 1.95))
    cam.rotation_euler = (cart_center - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(art_dir, "ch2_minecart_pod_blender.png")
    bpy.ops.render.render(write_still=True)

    # 3. Full front view of Ch2_IceAnswerBarrier (clear full width)
    bar_center = Vector((0.0, 0.0, 0.0))
    cam.location = Vector((0.0, -11.8, 0.45))
    cam.rotation_euler = (bar_center - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(art_dir, "ch2_ice_barrier_redesign_blender.png")
    bpy.ops.render.render(write_still=True)

    # Restore overview camera in saved .blend
    cam.location = Vector((1.8, -23.5, 5.4))
    cam.rotation_euler = (Vector((2.2, -0.4, 0.5)) - cam.location).to_track_quat("-Z", "Y").to_euler()


def main():
    clear_scene()
    mats = setup_materials()
    col_intact = ensure_collection("01_IceAnswerBarrier")
    col_frac = ensure_collection("02_IceAnswerBarrier_Fractured")
    col_cart = ensure_collection("03_CapsuleMinecart")

    build_ice_answer_barrier_and_shards(mats, col_intact, col_frac)
    build_capsule_minecart(mats, col_cart)
    setup_camera_and_lighting()
    render_previews()

    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[gen_ch2_coaster_redesign] Saved -> {OUT_BLEND}")


if __name__ == "__main__":
    main()
