"""Generate Ch.1 (Tropical Roots) & Ch.2 (Snow) organic/cracked portal models in Blender 4.5.

Usage:
    F:\blender\4.5\blender.exe --background --python Tools\Blender\gen_ch1_ch2_portal_biomes.py
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

OUT_BLEND = os.path.abspath("Tools/Blender/Ch1_Ch2_Portal_Biomes.blend")
PREVIEW_IMG = (
    r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"
    r"\ch1_ch2_ch3_portals_blender_preview.png"
)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def ensure_collection(name, parent=None):
    col = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(col)
    else:
        parent.children.link(col)
    return col


def link_obj(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def make_solid_mat(name, rgba, roughness=0.78, emission=None, emission_strength=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = roughness
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.15
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = emission
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def create_empty_root(name, col, location=(0.0, 0.0, 0.0)):
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_type = "PLAIN_AXES"
    empty.empty_display_size = 0.5
    empty.location = location
    link_obj(empty, col)
    return empty


def build_cracked_stone_block(
    name,
    col,
    parent,
    loc,
    rot_euler,
    size_xyz,
    mat,
    seed=0,
    tilt_jitter=0.04,
    notch_crack=False,
    edge_wear=0.035,
):
    rng = random.Random(seed)
    sx, sy, sz = size_xyz
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)

    # Organic vertex displacement + optional chipped crack seam across front face (-Y)
    crack_dir = rng.choice([-1.0, 1.0])
    for v in bm.verts:
        # Scale base first
        v.co.x *= sx
        v.co.y *= sz  # Blender Y = depth (Unity Z)
        v.co.z *= sy  # Blender Z = height (Unity Y)

        is_outer = abs(v.co.x) > sx * 0.42 or abs(v.co.y) > sz * 0.42 or abs(v.co.z) > sy * 0.42
        if is_outer:
            v.co.x += rng.uniform(-edge_wear, edge_wear) * sx * 1.4
            v.co.y += rng.uniform(-edge_wear, edge_wear) * sz * 1.2
            v.co.z += rng.uniform(-edge_wear, edge_wear) * sy * 1.4

        if notch_crack:
            # Diagonal V-notch indent near front face
            if v.co.y < 0.0 and abs(v.co.x - crack_dir * sx * 0.12) < sx * 0.18:
                v.co.y += sz * 0.24
                v.co.z += rng.uniform(-0.03, 0.03)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()

    # Keep flat-shaded low-poly faceted look
    for p in mesh.polygons:
        p.use_smooth = False

    obj = bpy.data.objects.new(name, mesh)
    obj.parent = parent
    obj.location = loc
    obj.rotation_euler = (
        rot_euler[0] + rng.uniform(-tilt_jitter, tilt_jitter),
        rot_euler[1] + rng.uniform(-tilt_jitter, tilt_jitter),
        rot_euler[2] + rng.uniform(-tilt_jitter, tilt_jitter),
    )
    obj.data.materials.append(mat)
    link_obj(obj, col)
    return obj


def build_tapered_tube(name, col, parent, points, radii, mat, segments=7, seed=0):
    """Build an organic faceted low-poly tube (root / vine / branch) along 3D points."""
    rng = random.Random(seed)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()

    rings = []
    n_pts = len(points)
    prev_up = Vector((0.0, 0.0, 1.0))

    for i in range(n_pts):
        p = Vector(points[i])
        if i == 0:
            tangent = (Vector(points[1]) - p).normalized()
        elif i == n_pts - 1:
            tangent = (p - Vector(points[i - 1])).normalized()
        else:
            tangent = (Vector(points[i + 1]) - Vector(points[i - 1])).normalized()

        if tangent.length < 1e-5:
            tangent = Vector((0.0, 0.0, 1.0))
        if abs(tangent.dot(prev_up)) > 0.94:
            prev_up = Vector((1.0, 0.0, 0.0))
        side = tangent.cross(prev_up).normalized()
        up = side.cross(tangent).normalized()
        prev_up = up

        r = radii[i]
        ring = []
        for s in range(segments):
            ang = (s / segments) * math.tau
            wobble = 1.0 + rng.uniform(-0.14, 0.14)
            offset = (side * math.cos(ang) + up * math.sin(ang)) * (r * wobble)
            ring.append(bm.verts.new(p + offset))
        rings.append(ring)

    for i in range(n_pts - 1):
        r0 = rings[i]
        r1 = rings[i + 1]
        for s in range(segments):
            s_next = (s + 1) % segments
            bm.faces.new((r0[s], r0[s_next], r1[s_next], r1[s]))

    # Cap start and end
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = False

    obj = bpy.data.objects.new(name, mesh)
    obj.parent = parent
    obj.data.materials.append(mat)
    link_obj(obj, col)
    return obj


def build_leaf_tuft(name, col, parent, loc, rot_euler, scale, mat, seed=0):
    rng = random.Random(seed)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()

    leaf_count = 3
    for i in range(leaf_count):
        ang = (i / leaf_count) * math.tau + rng.uniform(-0.25, 0.25)
        pitch = rng.uniform(0.32, 0.65)
        length = scale * rng.uniform(0.85, 1.25)
        width = length * 0.42
        thickness = 0.025

        rot = Euler((pitch, 0.0, ang), "XYZ").to_matrix()
        v_base = bm.verts.new(rot @ Vector((0.0, 0.0, 0.0)))
        v_l = bm.verts.new(rot @ Vector((-width * 0.5, length * 0.45, thickness)))
        v_r = bm.verts.new(rot @ Vector((width * 0.5, length * 0.45, thickness)))
        v_mid = bm.verts.new(rot @ Vector((0.0, length * 0.45, -thickness * 0.7)))
        v_tip = bm.verts.new(rot @ Vector((0.0, length, -length * 0.08)))

        bm.faces.new((v_base, v_l, v_mid))
        bm.faces.new((v_base, v_mid, v_r))
        bm.faces.new((v_l, v_tip, v_mid))
        bm.faces.new((v_mid, v_tip, v_r))
        bm.faces.new((v_base, v_r, v_l))
        bm.faces.new((v_l, v_r, v_tip))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = False

    obj = bpy.data.objects.new(name, mesh)
    obj.parent = parent
    obj.location = loc
    obj.rotation_euler = rot_euler
    obj.data.materials.append(mat)
    link_obj(obj, col)
    return obj


def build_snow_mound(name, col, parent, loc, radii_xyz, mat, seed=0, flatten_bottom=True):
    rng = random.Random(seed)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)

    rx, ry, rz = radii_xyz
    for v in bm.verts:
        v.co.x *= rx
        v.co.y *= ry
        v.co.z *= rz
        if flatten_bottom and v.co.z < 0.0:
            v.co.z *= 0.22
        v.co.x += rng.uniform(-0.04, 0.04) * rx
        v.co.y += rng.uniform(-0.04, 0.04) * ry
        v.co.z += rng.uniform(-0.03, 0.05) * rz

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = False

    obj = bpy.data.objects.new(name, mesh)
    obj.parent = parent
    obj.location = loc
    obj.data.materials.append(mat)
    link_obj(obj, col)
    return obj


def build_snow_arch_cap(name, col, parent, mat_snow, seed=10):
    """Layered folded snow ribbon draping over the upper curve of the Ch2 arch."""
    rng = random.Random(seed)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()

    inner_half_w = 1.15
    spring_h = 1.50
    arch_r = inner_half_w + 0.44
    steps = 12
    rings = []

    for i in range(steps + 1):
        t = i / steps
        ang = math.radians(14) + t * math.radians(152)  # drape over upper arch shoulders to crown
        cx = math.cos(ang) * arch_r
        cz = spring_h + math.sin(ang) * arch_r
        rad_dir = Vector((math.cos(ang), 0.0, math.sin(ang)))
        thick = 0.17 + 0.10 * math.sin(t * math.pi) + rng.uniform(-0.015, 0.025)
        depth_half = 0.31 + 0.06 * math.sin(t * math.pi)

        c = Vector((cx, -0.09, cz))
        # Cross section quad around the stone top
        p0 = c + Vector((0.0, -depth_half, 0.0)) - rad_dir * 0.05
        p1 = c + Vector((0.0, depth_half, 0.0)) - rad_dir * 0.05
        p2 = c + Vector((0.0, depth_half * 0.88, 0.0)) + rad_dir * thick
        p3 = c + Vector((0.0, -depth_half * 0.88, 0.0)) + rad_dir * thick
        # Slight scalloped lip droop on front edge
        if i % 2 == 1:
            p0.z -= 0.05
            p3.z -= 0.03
        rings.append([bm.verts.new(p0), bm.verts.new(p1), bm.verts.new(p2), bm.verts.new(p3)])

    for i in range(steps):
        r0 = rings[i]
        r1 = rings[i + 1]
        for s in range(4):
            s_next = (s + 1) % 4
            bm.faces.new((r0[s], r0[s_next], r1[s_next], r1[s]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = False

    obj = bpy.data.objects.new(name, mesh)
    obj.parent = parent
    obj.data.materials.append(mat_snow)
    link_obj(obj, col)
    return obj


def build_icicle(name, col, parent, loc, length, radius, mat, seed=0):
    rng = random.Random(seed)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()
    segs = 5
    top = []
    for s in range(segs):
        a = (s / segs) * math.tau
        r = radius * rng.uniform(0.85, 1.15)
        top.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, 0.0)))
    tip = bm.verts.new((rng.uniform(-0.015, 0.015), rng.uniform(-0.015, 0.015), -length))
    bm.faces.new(top)
    for s in range(segs):
        bm.faces.new((top[(s + 1) % segs], top[s], tip))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = False

    obj = bpy.data.objects.new(name, mesh)
    obj.parent = parent
    obj.location = loc
    obj.data.materials.append(mat)
    link_obj(obj, col)
    return obj


def build_ice_crystal(name, col, parent, loc, rot_euler, height, radius, mat, seed=0):
    rng = random.Random(seed)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()
    segs = 6
    base = []
    mid = []
    for s in range(segs):
        a = (s / segs) * math.tau
        r0 = radius * rng.uniform(0.85, 1.15)
        r1 = r0 * 0.78
        base.append(bm.verts.new((math.cos(a) * r0, math.sin(a) * r0, 0.0)))
        mid.append(bm.verts.new((math.cos(a) * r1, math.sin(a) * r1, height * 0.72)))
    tip = bm.verts.new((0.0, 0.0, height))
    bm.faces.new(list(reversed(base)))
    for s in range(segs):
        sn = (s + 1) % segs
        bm.faces.new((base[s], base[sn], mid[sn], mid[s]))
        bm.faces.new((mid[s], mid[sn], tip))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = False

    obj = bpy.data.objects.new(name, mesh)
    obj.parent = parent
    obj.location = loc
    obj.rotation_euler = rot_euler
    obj.data.materials.append(mat)
    link_obj(obj, col)
    return obj


def build_arch_doorway_meshes(name_prefix, col, parent, mat_void, mat_vortex, mat_mortar):
    """Build exact doorway backdrop + arch mortar backing matching PF_PortalGate_* dimensions."""
    inner_half_w = 1.15
    spring_h = 1.50
    arc_segs = 14

    def make_arch_fill(obj_name, r_w, h_spring, y_pos, mat, thickness=0.04):
        mesh = bpy.data.meshes.new(obj_name + "_Mesh")
        bm = bmesh.new()
        pts_front = [
            Vector((-r_w, y_pos, 0.0)),
            Vector((r_w, y_pos, 0.0)),
            Vector((r_w, y_pos, h_spring)),
        ]
        for i in range(1, arc_segs):
            ang = (i / arc_segs) * math.pi
            pts_front.append(Vector((math.cos(ang) * r_w, y_pos, h_spring + math.sin(ang) * r_w)))
        pts_front.append(Vector((-r_w, y_pos, h_spring)))

        front_verts = [bm.verts.new(p) for p in pts_front]
        back_verts = [bm.verts.new(p + Vector((0.0, thickness, 0.0))) for p in pts_front]
        bm.faces.new(front_verts)
        bm.faces.new(list(reversed(back_verts)))
        n = len(front_verts)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((front_verts[i], back_verts[i], back_verts[j], front_verts[j]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(obj_name, mesh)
        obj.parent = parent
        obj.data.materials.append(mat)
        link_obj(obj, col)
        return obj

    # Arch mortar outer ring backing (matches Mesh_CastleArchMortarBacking)
    make_arch_fill(f"{name_prefix}_MortarBacking", 1.49, spring_h, 0.04, mat_mortar, thickness=0.05)
    # Inner dark void backdrop
    make_arch_fill(f"{name_prefix}_ArchBackdrop", inner_half_w, spring_h, -0.02, mat_void, thickness=0.03)

    # Preview portal vortex circle (visual reference only; Unity uses Portal_Vortex_Disc spinner)
    mesh = bpy.data.meshes.new(f"{name_prefix}_VortexPreview_Mesh")
    bm = bmesh.new()
    v_verts = []
    segs = 20
    for s in range(segs):
        a = (s / segs) * math.tau
        v_verts.append(bm.verts.new((math.cos(a) * 1.06, -0.06, 1.38 + math.sin(a) * 1.06)))
    bm.faces.new(v_verts)
    bm.to_mesh(mesh)
    bm.free()
    v_obj = bpy.data.objects.new(f"{name_prefix}_VortexPreview", mesh)
    v_obj.parent = parent
    v_obj.data.materials.append(mat_vortex)
    link_obj(v_obj, col)


def build_organic_stone_frame(name_prefix, col, parent, mat_stone_a, mat_stone_b, seed_base=100):
    """Build organic, slightly tilted & cracked stone jambs + 9-block stone arch matching PF_PortalGate."""
    inner_half_w = 1.15
    spring_h = 1.50
    jamb_rows = 4
    row_h = spring_h / jamb_rows
    stones = []

    for side in (-1, 1):
        side_lbl = "L" if side < 0 else "R"
        for r in range(jamb_rows):
            alt = ((r + (1 if side > 0 else 0)) % 2) == 0
            w = 0.52 if alt else 0.45
            d = 0.46 if alt else 0.40
            x = side * (inner_half_w + w * 0.44)
            z = (r + 0.5) * row_h
            mat = mat_stone_a if alt else mat_stone_b
            notch = (r in (1, 2))
            stones.append(
                build_cracked_stone_block(
                    f"{name_prefix}_Jamb_{side_lbl}_{r}",
                    col,
                    parent,
                    (x, -0.08, z),
                    (0.0, 0.0, 0.0),
                    (w, row_h * 0.94, d),
                    mat,
                    seed=seed_base + r * 7 + (50 if side > 0 else 0),
                    tilt_jitter=0.055,
                    notch_crack=notch,
                    edge_wear=0.04,
                )
            )

    arch_count = 9
    arch_mid_r = inner_half_w + 0.24
    arch_thick = 0.48
    arc_len = (math.pi * arch_mid_r) / arch_count
    for i in range(arch_count):
        t = (i + 0.5) / arch_count
        ang = t * math.pi
        is_key = (i == arch_count // 2)
        rc = arch_mid_r + (0.05 if is_key else 0.0)
        x = math.cos(ang) * rc
        z = spring_h + math.sin(ang) * rc
        y = -0.11 if is_key else -0.08
        rot_y = -(ang - math.pi * 0.5)  # rotate around Blender Y-axis (depth)
        mat = mat_stone_a if (i % 2 == 0) else mat_stone_b
        stones.append(
            build_cracked_stone_block(
                f"{name_prefix}_Keystone" if is_key else f"{name_prefix}_ArchStone_{i}",
                col,
                parent,
                (x, y, z),
                (0.0, rot_y, 0.0),
                (arc_len * (1.08 if is_key else 0.97), arch_thick * (1.20 if is_key else 1.0), 0.52 if is_key else 0.43),
                mat,
                seed=seed_base + 200 + i * 11,
                tilt_jitter=0.05,
                notch_crack=is_key or (i in (1, 6)),
                edge_wear=0.045,
            )
        )
    return stones


def build_ch1_jungle_portal(col, origin):
    root = create_empty_root("Ch1_Portal_JungleRoots", col, origin)
    arch_root = create_empty_root("Ch1_PortalStone_Organic", col, (0.0, 0.0, 0.0))
    arch_root.parent = root
    roots_root = create_empty_root("Ch1_Portal_TropicalRoots", col, (0.0, 0.0, 0.0))
    roots_root.parent = root

    mat_stone_a = make_solid_mat("Mat_Ch1_PortalStoneA", (0.28, 0.34, 0.27, 1.0), roughness=0.88)
    mat_stone_b = make_solid_mat("Mat_Ch1_PortalStoneB", (0.20, 0.26, 0.20, 1.0), roughness=0.90)
    mat_mortar = make_solid_mat("Mat_Ch1_PortalMortar", (0.12, 0.16, 0.12, 1.0), roughness=0.92)
    mat_void = make_solid_mat("Mat_Ch1_PortalVoid", (0.02, 0.08, 0.06, 1.0), roughness=0.95)
    mat_vortex = make_solid_mat(
        "Mat_Ch1_PortalVortexPreview",
        (0.22, 0.85, 0.66, 1.0),
        roughness=0.25,
        emission=(0.22, 0.90, 0.68, 1.0),
        emission_strength=1.4,
    )
    mat_wood = make_solid_mat("Mat_Ch1_PortalRootWood", (0.34, 0.21, 0.11, 1.0), roughness=0.86)
    mat_bark_dark = make_solid_mat("Mat_Ch1_PortalRootDark", (0.23, 0.14, 0.07, 1.0), roughness=0.90)
    mat_leaf_bright = make_solid_mat("Mat_Ch1_PortalLeafBright", (0.26, 0.62, 0.22, 1.0), roughness=0.72)
    mat_leaf_mid = make_solid_mat("Mat_Ch1_PortalLeafMid", (0.18, 0.47, 0.17, 1.0), roughness=0.76)

    build_arch_doorway_meshes("Ch1_Door", col, arch_root, mat_void, mat_vortex, mat_mortar)
    build_organic_stone_frame("Ch1_Stone", col, arch_root, mat_stone_a, mat_stone_b, seed_base=101)

    # Moss pillows hugging stone shoulders & keystone
    build_snow_mound("Ch1_MossPatch_Keystone", col, roots_root, (-0.18, -0.10, 3.16), (0.38, 0.22, 0.10), mat_leaf_mid, seed=31)
    build_snow_mound("Ch1_MossPatch_BaseL", col, roots_root, (-1.45, -0.08, 0.05), (0.48, 0.38, 0.14), mat_leaf_mid, seed=32)
    build_snow_mound("Ch1_MossPatch_BaseR", col, roots_root, (1.45, -0.08, 0.05), (0.48, 0.38, 0.14), mat_leaf_mid, seed=33)

    # Major Tropical Roots gripping & wrapping left pillar along stone surface (clear of inner doorway!)
    build_tapered_tube(
        "Ch1_Root_LeftMain",
        col,
        roots_root,
        [
            (-2.12, -0.38, 0.0),
            (-1.76, -0.34, 0.28),
            (-1.54, -0.34, 0.86),
            (-1.40, -0.32, 1.48),
            (-1.32, -0.30, 2.08),
            (-0.92, -0.30, 2.66),
            (-0.34, -0.28, 2.98),
        ],
        [0.17, 0.15, 0.125, 0.105, 0.088, 0.065, 0.032],
        mat_wood,
        seed=11,
    )
    build_tapered_tube(
        "Ch1_Root_LeftSpreadFront",
        col,
        roots_root,
        [
            (-1.74, -0.30, 0.30),
            (-1.82, -0.62, 0.14),
            (-1.98, -0.92, 0.03),
            (-2.12, -1.16, 0.0),
        ],
        [0.13, 0.095, 0.060, 0.024],
        mat_bark_dark,
        seed=12,
    )
    build_tapered_tube(
        "Ch1_Root_LeftSpreadSide",
        col,
        roots_root,
        [
            (-1.68, 0.02, 0.36),
            (-1.95, 0.20, 0.16),
            (-2.22, 0.42, 0.03),
            (-2.42, 0.56, 0.0),
        ],
        [0.12, 0.088, 0.052, 0.022],
        mat_wood,
        seed=13,
    )

    # Major Tropical Roots gripping & wrapping right pillar along stone surface
    build_tapered_tube(
        "Ch1_Root_RightMain",
        col,
        roots_root,
        [
            (2.08, 0.28, 0.0),
            (1.76, 0.06, 0.26),
            (1.62, -0.28, 0.84),
            (1.46, -0.32, 1.46),
            (1.30, -0.30, 2.12),
            (0.84, -0.30, 2.68),
            (0.22, -0.30, 3.00),
        ],
        [0.17, 0.145, 0.12, 0.10, 0.084, 0.06, 0.03],
        mat_wood,
        seed=21,
    )
    build_tapered_tube(
        "Ch1_Root_RightSpreadFront",
        col,
        roots_root,
        [
            (1.66, -0.22, 0.34),
            (1.78, -0.58, 0.15),
            (1.92, -0.94, 0.04),
            (2.06, -1.20, 0.0),
        ],
        [0.13, 0.095, 0.06, 0.024],
        mat_bark_dark,
        seed=22,
    )
    build_tapered_tube(
        "Ch1_Root_RightBackAnchor",
        col,
        roots_root,
        [
            (1.62, 0.16, 0.44),
            (1.92, 0.48, 0.16),
            (2.22, 0.78, 0.03),
            (2.44, 0.98, 0.0),
        ],
        [0.12, 0.088, 0.052, 0.022],
        mat_wood,
        seed=23,
    )

    # Hanging tropical vine across upper arch
    build_tapered_tube(
        "Ch1_Vine_CrownDrape",
        col,
        roots_root,
        [
            (-1.38, -0.30, 2.08),
            (-0.98, -0.34, 2.52),
            (-0.46, -0.32, 2.80),
            (0.02, -0.36, 2.98),
            (0.58, -0.32, 2.74),
            (1.08, -0.30, 2.34),
        ],
        [0.036, 0.044, 0.042, 0.048, 0.040, 0.028],
        mat_leaf_mid,
        seed=29,
    )

    # Tropical foliage tufts around pillars, crown & bases
    leaf_spots = [
        ((-1.62, -0.36, 1.18), (0.2, 0.4, 0.7), 0.38, mat_leaf_bright, 41),
        ((-1.26, -0.34, 2.38), (0.3, -0.2, 0.4), 0.36, mat_leaf_mid, 42),
        ((0.20, -0.34, 3.12), (-0.1, 0.2, -0.3), 0.42, mat_leaf_bright, 43),
        ((1.34, -0.34, 2.08), (0.2, -0.3, -0.8), 0.36, mat_leaf_bright, 44),
        ((1.68, -0.36, 0.72), (0.1, 0.2, -1.1), 0.38, mat_leaf_mid, 45),
        ((-1.86, -0.60, 0.16), (0.0, 0.1, 0.9), 0.34, mat_leaf_bright, 46),
        ((1.84, -0.56, 0.16), (0.0, -0.1, -0.7), 0.34, mat_leaf_mid, 47),
    ]
    for idx, (lpos, lrot, lscale, lmat, lseed) in enumerate(leaf_spots):
        build_leaf_tuft(f"Ch1_LeafTuft_{idx}", col, roots_root, lpos, lrot, lscale, lmat, seed=lseed)


def build_ch2_snow_portal(col, origin):
    root = create_empty_root("Ch2_Portal_Snow", col, origin)
    arch_root = create_empty_root("Ch2_PortalStone_Organic", col, (0.0, 0.0, 0.0))
    arch_root.parent = root
    snow_root = create_empty_root("Ch2_Portal_SnowDecor", col, (0.0, 0.0, 0.0))
    snow_root.parent = root

    mat_stone_a = make_solid_mat("Mat_Ch2_PortalStoneA", (0.37, 0.36, 0.52, 1.0), roughness=0.84)
    mat_stone_b = make_solid_mat("Mat_Ch2_PortalStoneB", (0.27, 0.26, 0.41, 1.0), roughness=0.88)
    mat_mortar = make_solid_mat("Mat_Ch2_PortalMortar", (0.18, 0.18, 0.29, 1.0), roughness=0.90)
    mat_void = make_solid_mat("Mat_Ch2_PortalVoid", (0.05, 0.08, 0.18, 1.0), roughness=0.95)
    mat_vortex = make_solid_mat(
        "Mat_Ch2_PortalVortexPreview",
        (0.50, 0.90, 1.00, 1.0),
        roughness=0.22,
        emission=(0.50, 0.90, 1.00, 1.0),
        emission_strength=1.5,
    )
    mat_snow = make_solid_mat("Mat_Ch2_PortalSnow", (0.94, 0.97, 1.00, 1.0), roughness=0.68)
    mat_snow_shade = make_solid_mat("Mat_Ch2_PortalSnowSoft", (0.83, 0.90, 0.98, 1.0), roughness=0.72)
    mat_ice = make_solid_mat("Mat_Ch2_PortalIce", (0.48, 0.88, 0.98, 1.0), roughness=0.25)

    build_arch_doorway_meshes("Ch2_Door", col, arch_root, mat_void, mat_vortex, mat_mortar)
    build_organic_stone_frame("Ch2_Stone", col, arch_root, mat_stone_a, mat_stone_b, seed_base=501)

    # Crown snow blanket over top arch + layered drifts on bases
    build_snow_arch_cap("Ch2_SnowCap_Crown", col, snow_root, mat_snow, seed=61)
    build_snow_mound("Ch2_SnowCap_KeystoneTop", col, snow_root, (0.0, -0.12, 3.28), (0.56, 0.32, 0.20), mat_snow, seed=62)
    build_snow_mound("Ch2_SnowLedge_L", col, snow_root, (-1.42, -0.10, 1.54), (0.36, 0.28, 0.13), mat_snow_shade, seed=63)
    build_snow_mound("Ch2_SnowLedge_R", col, snow_root, (1.42, -0.10, 1.54), (0.36, 0.28, 0.13), mat_snow_shade, seed=64)

    # Heavy snow drifts piling around left & right bases
    build_snow_mound("Ch2_SnowDrift_BaseL1", col, snow_root, (-1.62, -0.18, 0.02), (0.68, 0.56, 0.32), mat_snow, seed=65)
    build_snow_mound("Ch2_SnowDrift_BaseL2", col, snow_root, (-1.98, 0.08, 0.0), (0.42, 0.44, 0.20), mat_snow_shade, seed=66)
    build_snow_mound("Ch2_SnowDrift_BaseR1", col, snow_root, (1.62, -0.18, 0.02), (0.68, 0.56, 0.32), mat_snow, seed=67)
    build_snow_mound("Ch2_SnowDrift_BaseR2", col, snow_root, (1.98, 0.08, 0.0), (0.42, 0.44, 0.20), mat_snow_shade, seed=68)

    # Faceted icicles hanging from keystone & arch overhang
    icicles = [
        ((-0.26, -0.32, 2.74), 0.32, 0.055, 71),
        ((0.02, -0.36, 2.78), 0.42, 0.065, 72),
        ((0.28, -0.32, 2.72), 0.28, 0.050, 73),
        ((-0.92, -0.30, 2.40), 0.26, 0.048, 74),
        ((0.94, -0.30, 2.38), 0.28, 0.050, 75),
    ]
    for idx, (ipos, ilen, irad, iseed) in enumerate(icicles):
        build_icicle(f"Ch2_Icicle_{idx}", col, snow_root, ipos, ilen, irad, mat_ice, seed=iseed)

    # Faceted ice crystals around pillar bases
    crystals = [
        ((-1.78, -0.42, 0.14), (0.18, -0.25, 0.2), 0.52, 0.13, 81),
        ((-1.95, -0.26, 0.08), (-0.12, -0.45, -0.3), 0.36, 0.10, 82),
        ((1.80, -0.40, 0.14), (0.16, 0.28, -0.2), 0.54, 0.13, 83),
        ((1.96, -0.22, 0.08), (-0.10, 0.42, 0.4), 0.35, 0.10, 84),
    ]
    for idx, (cpos, crot, ch, crad, cseed) in enumerate(crystals):
        build_ice_crystal(f"Ch2_IceCrystal_{idx}", col, snow_root, cpos, crot, ch, crad, mat_ice, seed=cseed)


def build_ch3_arid_canyon_portal(col, origin):
    root = create_empty_root("Ch3_Portal_AridCanyon", col, origin)
    arch_root = create_empty_root("Ch3_PortalStone_Organic", col, (0.0, 0.0, 0.0))
    arch_root.parent = root
    canyon_root = create_empty_root("Ch3_Portal_DesertDecor", col, (0.0, 0.0, 0.0))
    canyon_root.parent = root

    mat_stone_a = make_solid_mat("Mat_Ch3_PortalSandstoneLight", (0.87, 0.61, 0.34, 1.0), roughness=0.84)
    mat_stone_b = make_solid_mat("Mat_Ch3_PortalTerracotta", (0.68, 0.31, 0.20, 1.0), roughness=0.86)
    mat_mortar = make_solid_mat("Mat_Ch3_PortalMortar", (0.35, 0.23, 0.28, 1.0), roughness=0.90)
    mat_void = make_solid_mat("Mat_Ch3_PortalVoid", (0.11, 0.06, 0.05, 1.0), roughness=0.95)
    mat_vortex = make_solid_mat(
        "Mat_Ch3_PortalVortexPreview",
        (0.14, 0.84, 0.80, 1.0),
        roughness=0.22,
        emission=(0.14, 0.84, 0.80, 1.0),
        emission_strength=1.45,
    )
    mat_sand_flap = make_solid_mat("Mat_Ch3_PortalSandFlap", (0.93, 0.72, 0.44, 1.0), roughness=0.80)
    mat_gold = make_solid_mat("Mat_Ch3_PortalChevronGold", (0.98, 0.75, 0.22, 1.0), roughness=0.45)
    mat_dry_wood = make_solid_mat("Mat_Ch3_PortalDryWood", (0.48, 0.26, 0.16, 1.0), roughness=0.86)
    mat_cactus = make_solid_mat("Mat_Ch3_PortalCactusGreen", (0.30, 0.56, 0.24, 1.0), roughness=0.74)
    mat_cactus_dark = make_solid_mat("Mat_Ch3_PortalCactusDark", (0.22, 0.43, 0.19, 1.0), roughness=0.78)
    mat_amber = make_solid_mat(
        "Mat_Ch3_PortalAmberCrystal",
        (1.00, 0.68, 0.18, 1.0),
        roughness=0.25,
        emission=(1.00, 0.60, 0.14, 1.0),
        emission_strength=1.35,
    )

    build_arch_doorway_meshes("Ch3_Door", col, arch_root, mat_void, mat_vortex, mat_mortar)
    build_organic_stone_frame("Ch3_Stone", col, arch_root, mat_stone_a, mat_stone_b, seed_base=901)

    # Golden sun diamond medallion on keystone & sculpted desert sandstone caps hugging shoulders & bases
    build_cracked_stone_block(
        "Ch3_Keystone_SunGem", col, canyon_root,
        (0.0, -0.34, 2.94), (0.0, math.radians(45), 0.0), (0.34, 0.34, 0.12),
        mat_gold, seed=910, tilt_jitter=0.0, notch_crack=False, edge_wear=0.015,
    )
    build_cracked_stone_block(
        "Ch3_Keystone_CyanCore", col, canyon_root,
        (0.0, -0.39, 2.94), (0.0, math.radians(45), 0.0), (0.17, 0.17, 0.08),
        mat_vortex, seed=911, tilt_jitter=0.0, notch_crack=False, edge_wear=0.01,
    )

    # Warm sandy wind-drifted dunes & sandstone rocks flanking portal bases (matching Ch2 snow drift weight!)
    build_snow_mound("Ch3_SandDrift_BaseL1", col, canyon_root, (-1.65, -0.18, 0.02), (0.68, 0.56, 0.30), mat_sand_flap, seed=921)
    build_snow_mound("Ch3_SandDrift_BaseL2", col, canyon_root, (-2.04, 0.08, 0.0), (0.44, 0.42, 0.20), mat_stone_a, seed=922)
    build_snow_mound("Ch3_SandDrift_BaseR1", col, canyon_root, (1.65, -0.18, 0.02), (0.68, 0.56, 0.30), mat_sand_flap, seed=923)
    build_snow_mound("Ch3_SandDrift_BaseR2", col, canyon_root, (2.04, 0.08, 0.0), (0.44, 0.42, 0.20), mat_stone_a, seed=924)
    build_snow_mound("Ch3_SandLedge_L", col, canyon_root, (-1.42, -0.10, 1.54), (0.35, 0.26, 0.11), mat_sand_flap, seed=925)
    build_snow_mound("Ch3_SandLedge_R", col, canyon_root, (1.42, -0.10, 1.54), (0.35, 0.26, 0.11), mat_sand_flap, seed=926)

    # Weathered desert canyon roots / vines winding organically up left & right stonework
    build_tapered_tube(
        "Ch3_DryVine_Left",
        col,
        canyon_root,
        [
            (-2.06, -0.34, 0.0),
            (-1.72, -0.32, 0.32),
            (-1.54, -0.32, 0.92),
            (-1.38, -0.30, 1.52),
            (-1.28, -0.28, 2.08),
            (-0.84, -0.28, 2.62),
        ],
        [0.14, 0.12, 0.10, 0.08, 0.065, 0.04],
        mat_dry_wood,
        seed=931,
    )
    build_tapered_tube(
        "Ch3_DryVine_Right",
        col,
        canyon_root,
        [
            (2.04, 0.20, 0.0),
            (1.74, -0.02, 0.30),
            (1.58, -0.30, 0.88),
            (1.42, -0.32, 1.50),
            (1.26, -0.28, 2.12),
            (0.82, -0.28, 2.64),
        ],
        [0.14, 0.12, 0.10, 0.08, 0.065, 0.04],
        mat_dry_wood,
        seed=932,
    )

    # Stylized Origami Saguaro Cacti flanking left & right bases
    build_tapered_tube(
        "Ch3_Saguaro_LeftTrunk", col, canyon_root,
        [(-1.92, -0.44, 0.05), (-1.92, -0.44, 0.55), (-1.90, -0.44, 1.15), (-1.90, -0.44, 1.48)],
        [0.14, 0.15, 0.135, 0.09], mat_cactus, segments=6, seed=941,
    )
    build_tapered_tube(
        "Ch3_Saguaro_LeftArm", col, canyon_root,
        [(-1.92, -0.44, 0.72), (-2.24, -0.44, 0.74), (-2.30, -0.44, 1.06), (-2.30, -0.44, 1.24)],
        [0.09, 0.095, 0.09, 0.06], mat_cactus_dark, segments=6, seed=942,
    )
    build_tapered_tube(
        "Ch3_Saguaro_RightTrunk", col, canyon_root,
        [(1.94, -0.42, 0.05), (1.94, -0.42, 0.48), (1.92, -0.42, 1.02), (1.92, -0.42, 1.32)],
        [0.135, 0.145, 0.13, 0.085], mat_cactus, segments=6, seed=943,
    )
    build_tapered_tube(
        "Ch3_Saguaro_RightArm", col, canyon_root,
        [(1.94, -0.42, 0.64), (2.22, -0.42, 0.66), (2.28, -0.42, 0.96), (2.28, -0.42, 1.12)],
        [0.085, 0.09, 0.085, 0.055], mat_cactus_dark, segments=6, seed=944,
    )

    # Desert Agave / Succulent tufts + Glowing Amber Desert Crystals at base & crown
    agave_spots = [
        ((-1.62, -0.48, 0.18), (0.15, 0.25, 0.5), 0.34, mat_cactus, 951),
        ((1.62, -0.48, 0.18), (0.15, -0.25, -0.5), 0.34, mat_cactus_dark, 952),
        ((-0.26, -0.32, 3.16), (-0.1, 0.2, 0.3), 0.30, mat_cactus, 953),
    ]
    for idx, (pos, rot, sc, mat_a, aseed) in enumerate(agave_spots):
        build_leaf_tuft(f"Ch3_AgaveTuft_{idx}", col, canyon_root, pos, rot, sc, mat_a, seed=aseed)

    crystals = [
        ((-1.72, -0.48, 0.14), (0.18, -0.25, 0.2), 0.44, 0.11, mat_amber, 961),
        ((1.72, -0.46, 0.14), (0.16, 0.28, -0.2), 0.46, 0.11, mat_amber, 962),
        ((-1.34, -0.36, 1.56), (0.2, -0.3, 0.2), 0.28, 0.075, mat_amber, 963),
        ((1.34, -0.36, 1.56), (0.2, 0.3, -0.2), 0.28, 0.075, mat_amber, 964),
    ]
    for idx, (cpos, crot, ch, crad, cmat, cseed) in enumerate(crystals):
        build_ice_crystal(f"Ch3_DesertCrystal_{idx}", col, canyon_root, cpos, crot, ch, crad, cmat, seed=cseed)


def setup_lighting_and_camera():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"

    world = bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.14, 0.16, 0.22, 1.0)
        bg.inputs["Strength"].default_value = 0.8

    sun_data = bpy.data.lights.new("KeySun", type="SUN")
    sun_data.energy = 2.6
    sun_obj = bpy.data.objects.new("KeySun", sun_data)
    sun_obj.location = (4.0, -6.0, 8.0)
    sun_obj.rotation_euler = (math.radians(52), math.radians(18), math.radians(-26))
    scene.collection.objects.link(sun_obj)

    fill_data = bpy.data.lights.new("FillSun", type="SUN")
    fill_data.energy = 1.0
    fill_obj = bpy.data.objects.new("FillSun", fill_data)
    fill_obj.rotation_euler = (math.radians(65), math.radians(-25), math.radians(150))
    scene.collection.objects.link(fill_obj)

    cam_data = bpy.data.cameras.new("PreviewCamera")
    cam_data.lens = 36
    cam_obj = bpy.data.objects.new("PreviewCamera", cam_data)
    cam_obj.location = (0.0, -15.6, 2.85)
    direction = Vector((0.0, 0.0, 1.55)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    # Configure viewport shading for Material Preview in all open screens
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        space.clip_end = 500.0


def render_preview():
    scene = bpy.context.scene
    os.makedirs(os.path.dirname(PREVIEW_IMG), exist_ok=True)
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.filepath = PREVIEW_IMG
    bpy.ops.render.render(write_still=True)


def main():
    clear_scene()
    col_ch1 = ensure_collection("01_Portal_Ch1_TropicalRoots")
    col_ch2 = ensure_collection("02_Portal_Ch2_Snow")
    col_ch3 = ensure_collection("03_Portal_Ch3_AridCanyon")

    build_ch1_jungle_portal(col_ch1, (-5.2, 0.0, 0.0))
    build_ch2_snow_portal(col_ch2, (0.0, 0.0, 0.0))
    build_ch3_arid_canyon_portal(col_ch3, (5.2, 0.0, 0.0))

    setup_lighting_and_camera()

    os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    render_preview()
    print(f"[gen_ch1_ch2_portal_biomes] Saved {OUT_BLEND} & preview {PREVIEW_IMG}")


if __name__ == "__main__":
    main()
