"""Generator model 3D Blender untuk Klimaks Fase 3 Chapter 5 Revisi:
Pohon Raksasa Papercraft (GiantPapercraft_Tree.blend) — v3 Ultra-Lush, 100% Solid Color, Long-Range Visible Paper:
- 01_Tree_Trunk_And_Branches    : Alas piringan bulat solid color (Tree_BasePlate) + batang lebar kokoh
                                  (Tree_MainTrunk) + 12 akar buttress & lipatan kulit solid color
                                  (Tree_BarkButtress_01..12) + 6 dahan tebal melengkung ke atas +
                                  dahan garpu depan penyangga Kertas Ajaib.
- 02_Tree_StaticCanopy          : Kubah bayangan dalam (Tree_CanopyInnerShell) + ratusan helai daun
                                  kertas sisik permanen ultra-rimbun (2 lapis under-skirt + bahu dalam +
                                  sisi belakang & puncak atas).
- 03_Tree_SuckableLeafClusters  : 12 petak daun sisik rimbun lepas-pasang (LeafCluster_01..12) menyatu
                                  mulus pada tajuk depan; 01..05 membingkai & menjepit sudut Kertas Ajaib
                                  tanpa menutupi wajah emasnya agar Kertas Ajaib langsung terlihat jelas
                                  dari jarak jauh (~28 m) sebelum disedot!
- 04_Loose_Petals_And_SnagSocket: Empty Tree_PaperSnagSocket (0, -4.78, 6.45) + pratinjau Kertas Ajaib
                                  besar bercahaya (1.32m x 1.68m) + 4 template daun/kelopak lepas Unity.

Aturan Approval Gate (.agents/rules/blender-approval-gate.md):
- Script ini HANYA menyimpan Tools/Blender/GiantPapercraft_Tree.blend dan 5 render PNG pratinjau.
- DILARANG mengekspor .fbx ke Assets/ sebelum user membalas "oke" / "approve".
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Euler, Matrix

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "GiantPapercraft_Tree.blend")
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


def link_obj(obj, col=None):
    target = col if col is not None else bpy.context.scene.collection
    if obj.name not in target.objects:
        target.objects.link(obj)
    for c in list(obj.users_collection):
        if c != target:
            c.objects.unlink(obj)
    return obj


def make_solid_mat(name, hex_color, roughness=0.90, emission_strength=0.0):
    """Pure clean matte solid-color material (zero bitmap textures!)."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    lin = srgb_hex_to_linear(hex_color)
    mat.diffuse_color = lin
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = lin
        bsdf.inputs["Roughness"].default_value = roughness
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.04
        if emission_strength > 0.0 and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = lin
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def set_flat_shading(mesh):
    for poly in mesh.polygons:
        poly.use_smooth = False


def create_empty(name, location, parent=None, col=None, display_size=0.45):
    obj = bpy.data.objects.new(name, None)
    obj.empty_display_type = "PLAIN_AXES"
    obj.empty_display_size = display_size
    obj.location = location
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def cubic_bezier(p0, p1, p2, p3, t):
    u = 1.0 - t
    return (u ** 3) * p0 + 3.0 * (u ** 2) * t * p1 + 3.0 * u * (t ** 2) * p2 + (t ** 3) * p3


def cubic_bezier_tangent(p0, p1, p2, p3, t):
    u = 1.0 - t
    d = 3.0 * (u ** 2) * (p1 - p0) + 6.0 * u * t * (p2 - p1) + 3.0 * (t ** 2) * (p3 - p2)
    return d.normalized() if d.length > 1e-6 else Vector((0.0, 0.0, 1.0))


# =============================================================================
# 1. SOLID-COLOR BASE DISC, SCULPTED TRUNK, SEAMLESS BUTTRESS ROOTS & BOUGHS
# =============================================================================

def create_solid_base_disc(name, radius, thickness, segments, mat_top, mat_edge, parent=None, col=None):
    """Thin circular solid-color base plate resting cleanly at z = 0.0..thickness."""
    bm = bmesh.new()
    bot_ring = []
    top_ring = []
    for i in range(segments):
        a = (i / segments) * math.tau
        x = math.cos(a) * radius
        y = math.sin(a) * radius
        bot_ring.append(bm.verts.new((x, y, 0.0)))
        top_ring.append(bm.verts.new((x, y, thickness)))
    bm.verts.ensure_lookup_table()

    for i in range(segments):
        inext = (i + 1) % segments
        f = bm.faces.new((bot_ring[i], bot_ring[inext], top_ring[inext], top_ring[i]))
        f.material_index = 1

    bm.faces.new(list(reversed(bot_ring))).material_index = 0
    bm.faces.new(top_ring).material_index = 0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat_top)
    obj.data.materials.append(mat_edge)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def trunk_radius_at_z(z, z_bottom=0.06, z_top=6.05):
    t = max(0.0, min(1.0, (z - z_bottom) / (z_top - z_bottom)))
    if t < 0.42:
        u = t / 0.42
        return 1.54 * ((1.0 - u) ** 1.55) + 0.98 * (1.0 - (1.0 - u) ** 1.55)
    elif t < 0.72:
        u = (t - 0.42) / 0.30
        return 0.98 + 0.08 * math.sin(u * math.pi * 0.5)
    else:
        u = (t - 0.72) / 0.28
        return 1.06 + 0.62 * (u ** 1.25)


def create_sculpted_trunk(name, z_bottom, z_top, mat_bark, mat_edge, parent=None, col=None):
    bm = bmesh.new()
    n_z = 16
    n_ang = 28
    rings = []
    for iz in range(n_z + 1):
        t = iz / n_z
        z = z_bottom + (z_top - z_bottom) * t
        base_r = trunk_radius_at_z(z, z_bottom, z_top)
        twist = 0.24 * math.sin(t * math.pi * 1.15)
        ring = []
        for ia in range(n_ang):
            a = (ia / n_ang) * math.tau + twist
            flute = 0.085 * math.cos(6.0 * a - t * 2.1) + 0.032 * math.cos(14.0 * a + t)
            rf = base_r + flute * (1.18 - 0.30 * t)
            ring.append(bm.verts.new((math.cos(a) * rf, math.sin(a) * rf, z)))
        rings.append(ring)
    bm.verts.ensure_lookup_table()

    for iz in range(n_z):
        for ia in range(n_ang):
            ian = (ia + 1) % n_ang
            f = bm.faces.new((rings[iz][ia], rings[iz][ian], rings[iz + 1][ian], rings[iz + 1][ia]))
            f.material_index = 0
    bm.faces.new(list(reversed(rings[0]))).material_index = 1
    bm.faces.new(rings[-1]).material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat_bark)
    obj.data.materials.append(mat_edge)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def create_organic_buttress_root(
    name,
    p0,
    p1,
    p2,
    p3,
    w_peak,
    h_peak,
    steps,
    mat_face,
    mat_edge,
    parent=None,
    col=None,
):
    """Organic sculpted solid-color buttress root & bark ridge with clean darker solid cut-edge side walls."""
    bm = bmesh.new()
    rings = []
    pts = [cubic_bezier(p0, p1, p2, p3, i / steps) for i in range(steps + 1)]

    for i in range(steps + 1):
        t = i / steps
        pos = pts[i]
        tang = cubic_bezier_tangent(p0, p1, p2, p3, t)
        rad_xy = Vector((pos.x, pos.y, 0.0))
        rad_xy = Vector((1.0, 0.0, 0.0)) if rad_xy.length < 1e-4 else rad_xy.normalized()

        side = tang.cross(rad_xy)
        if side.length < 1e-4:
            side = tang.cross(Vector((0.0, 0.0, 1.0)))
        side.normalize()
        out_n = side.cross(tang).normalized()
        if out_n.dot(rad_xy) + out_n.z * 0.65 < 0.0:
            out_n = -out_n
            side = -side

        w_env = 0.58 + 0.52 * math.sin(min(1.0, t * 1.15) * math.pi * 0.78)
        if t > 0.78:
            w_env *= 1.0 - 0.36 * ((t - 0.78) / 0.22)
        w = w_peak * w_env

        if t < 0.28:
            h_env = 0.22 + 0.78 * (t / 0.28) ** 0.85
        elif t < 0.76:
            h_env = 1.0 + 0.28 * math.sin(((t - 0.28) / 0.48) * math.pi)
        else:
            h_env = 1.0 - 0.68 * ((t - 0.76) / 0.24) ** 1.15
        h = h_peak * h_env

        hw = w * 0.5
        bev = min(0.045, hw * 0.25, h * 0.25)
        inner_depth = max(h * 1.15, 0.42 if t > 0.35 else 0.25)
        prof = [
            (-hw * 1.08, -inner_depth),
            (hw * 1.08, -inner_depth),
            (hw, h * 0.58 - bev),
            (hw - bev, h * 0.58),
            (-hw + bev, h * 0.58),
            (-hw, h * 0.58 - bev),
        ]
        ring = []
        for px, py in prof:
            vpos = pos + side * px + out_n * py
            if vpos.z < 0.068:
                vpos.z = 0.068
            ring.append(bm.verts.new(vpos))
        rings.append(ring)

    bm.verts.ensure_lookup_table()
    side_mats = [0, 1, 0, 0, 0, 1]
    for i in range(steps):
        for k in range(6):
            kn = (k + 1) % 6
            f = bm.faces.new((rings[i][k], rings[i][kn], rings[i + 1][kn], rings[i + 1][k]))
            f.material_index = side_mats[k]

    bm.faces.new(list(reversed(rings[0]))).material_index = 0
    bm.faces.new(rings[-1]).material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat_face)
    obj.data.materials.append(mat_edge)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def create_curved_bough(name, p0, p1, p2, p3, r0, r1, steps, segs, mat_bark, mat_edge, parent=None, col=None):
    """Curved solid-color bough sweeping outward below the lush canopy skirt and curling up."""
    bm = bmesh.new()
    rings = []
    world_up = Vector((0.0, 0.0, 1.0))
    for i in range(steps + 1):
        t = i / steps
        pos = cubic_bezier(p0, p1, p2, p3, t)
        tang = cubic_bezier_tangent(p0, p1, p2, p3, t)
        side = tang.cross(world_up)
        side = Vector((1.0, 0.0, 0.0)) if side.length < 1e-4 else side.normalized()
        up = side.cross(tang).normalized()
        flare = 1.0 + 0.28 * ((1.0 - t) ** 3.2)
        rad = (r0 * ((1.0 - t) ** 0.85) + r1 * (1.0 - (1.0 - t) ** 0.85)) * flare
        ring = []
        for k in range(segs):
            ang = (k / segs) * math.tau
            vpos = pos + side * (math.cos(ang) * rad * 1.05) + up * (math.sin(ang) * rad * 0.92)
            ring.append(bm.verts.new(vpos))
        rings.append(ring)
    bm.verts.ensure_lookup_table()

    for i in range(steps):
        for k in range(segs):
            kn = (k + 1) % segs
            f = bm.faces.new((rings[i][k], rings[i][kn], rings[i + 1][kn], rings[i + 1][k]))
            f.material_index = 1 if (k == segs // 2 + 1) else 0
    bm.faces.new(list(reversed(rings[0]))).material_index = 1
    bm.faces.new(rings[-1]).material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat_bark)
    obj.data.materials.append(mat_edge)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


# =============================================================================
# 2. ULTRA-LUSH MULTI-LAYERED UMBRELLA DOME (~1,180 SOLID-COLOR 3D LEAVES!)
# =============================================================================

PAPER_POS = Vector((0.0, -4.78, 6.42))


def eval_umbrella_dome(theta, u):
    """Wide, thick, lush umbrella dome:
    - Broad horizontal radius r_max = 5.05m (diameter 10.1m!)
    - Rim z_rim = 5.55m (curved boughs clearly visible below!)
    - Lush crown apex z = 8.62m (dome thickness = 3.07m!)
    """
    r_max = 5.05
    z_rim = 5.55
    z_height = 3.07
    undul = 1.0 + 0.024 * math.sin(theta * 5.0 + 0.4) + 0.014 * math.cos(theta * 3.0)
    r = r_max * (math.sin(u * math.pi * 0.5) ** 0.89) * undul
    z = z_rim + z_height * (math.cos(u * math.pi * 0.5) ** 0.72) + 0.055 * math.sin(theta * 4.0) * (u ** 1.5)
    return Vector((math.cos(theta) * r, math.sin(theta) * r, z))


def eval_umbrella_frame(theta, u):
    eps = 0.012
    u0 = max(0.002, u - eps)
    u1 = min(0.998, u + eps)
    p = eval_umbrella_dome(theta, u)
    p_u0 = eval_umbrella_dome(theta, u0)
    p_u1 = eval_umbrella_dome(theta, u1)
    tang_down = (p_u1 - p_u0).normalized()
    side = Vector((-math.sin(theta), math.cos(theta), 0.0))
    out_n = side.cross(tang_down).normalized()
    if out_n.dot((p - Vector((0.0, 0.0, 5.2))).normalized()) < 0.0:
        out_n = -out_n
    return p, tang_down, side, out_n


def create_canopy_inner_shell(name, mat_dark, parent=None, col=None):
    """Dark shadowed inner foliage core hugging beneath the dense leaf dome with a crisp alcove behind PAPER_POS."""
    bm = bmesh.new()
    n_u = 10
    n_th = 32
    rings = []
    apex_v = bm.verts.new((0.0, 0.0, 8.44))
    for iu in range(1, n_u + 1):
        u = iu / n_u
        r_base = 4.48 * (math.sin(u * math.pi * 0.5) ** 0.89)
        z_base = 5.52 + 2.92 * (math.cos(u * math.pi * 0.5) ** 0.72)
        ring = []
        for it in range(n_th):
            th = (it / n_th) * math.tau
            ang_front = math.degrees(math.atan2(math.cos(th), -math.sin(th)))
            pocket = 0.0
            if abs(ang_front) < 28.0 and u > 0.48:
                f_ang = math.cos((abs(ang_front) / 28.0) * math.pi * 0.5) ** 1.5
                f_u = math.sin(min(1.0, (u - 0.48) / 0.52) * math.pi * 0.85)
                pocket = 0.75 * f_ang * f_u
            r = max(1.2, r_base - pocket)
            ring.append(bm.verts.new((math.cos(th) * r, math.sin(th) * r, z_base)))
        rings.append(ring)

    under_mid = [bm.verts.new((math.cos((it / n_th) * math.tau) * 2.65, math.sin((it / n_th) * math.tau) * 2.65, 5.76)) for it in range(n_th)]
    under_in = [bm.verts.new((math.cos((it / n_th) * math.tau) * 1.15, math.sin((it / n_th) * math.tau) * 1.15, 5.50)) for it in range(n_th)]
    bm.verts.ensure_lookup_table()

    for it in range(n_th):
        itn = (it + 1) % n_th
        bm.faces.new((apex_v, rings[0][it], rings[0][itn]))
    for iu in range(len(rings) - 1):
        for it in range(n_th):
            itn = (it + 1) % n_th
            bm.faces.new((rings[iu][it], rings[iu + 1][it], rings[iu + 1][itn], rings[iu][itn]))
    for it in range(n_th):
        itn = (it + 1) % n_th
        bm.faces.new((rings[-1][it], under_mid[it], under_mid[itn], rings[-1][itn]))
        bm.faces.new((under_mid[it], under_in[it], under_in[itn], under_mid[itn]))
    bm.faces.new(list(reversed(under_in)))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat_dark)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def add_shingled_leaf_to_bmesh(bm, base_pos, tang_dir, side_dir, up_dir, length, width, thickness, mat_idx):
    """Plump, crisp 3D V-folded solid-color leaf cutout (broad ovate shoulders + pointed tip)."""
    hw = width * 0.5
    crease_z = width * 0.115
    droop_mid = length * 0.055
    droop_tip = -length * 0.095

    pts_local = [
        Vector((0.0, 0.0, 0.0)),
        Vector((-hw * 0.98, length * 0.28, droop_mid)),
        Vector((0.0, length * 0.30, droop_mid + crease_z)),
        Vector((hw * 0.98, length * 0.28, droop_mid)),
        Vector((-hw * 0.88, length * 0.64, droop_mid * 0.40)),
        Vector((0.0, length * 0.65, droop_mid * 0.40 + crease_z * 0.85)),
        Vector((hw * 0.88, length * 0.64, droop_mid * 0.40)),
        Vector((0.0, length, droop_tip)),
    ]

    rot_m = Matrix((
        (side_dir.x, tang_dir.x, up_dir.x),
        (side_dir.y, tang_dir.y, up_dir.y),
        (side_dir.z, tang_dir.z, up_dir.z),
    ))
    half_t = up_dir * (thickness * 0.5)
    top_v = [bm.verts.new(base_pos + rot_m @ p + half_t) for p in pts_local]
    bot_v = [bm.verts.new(base_pos + rot_m @ p - half_t) for p in pts_local]

    top_tris_quads = [
        (0, 2, 1),
        (0, 3, 2),
        (1, 2, 5, 4),
        (2, 3, 6, 5),
        (4, 5, 7),
        (5, 6, 7),
    ]
    for tup in top_tris_quads:
        ft = bm.faces.new([top_v[idx] for idx in tup])
        ft.material_index = mat_idx
        fb = bm.faces.new([bot_v[idx] for idx in reversed(tup)])
        fb.material_index = mat_idx

    perim = [0, 1, 4, 7, 6, 3]
    for i in range(len(perim)):
        a = perim[i]
        b = perim[(i + 1) % len(perim)]
        fe = bm.faces.new((bot_v[a], bot_v[b], top_v[b], top_v[a]))
        fe.material_index = mat_idx


def add_simple_flat_leaf(bm, center, rot_euler, length, width, thickness, mat_index):
    rot_m = Euler(rot_euler, "XYZ").to_matrix()
    base = Vector(center)
    add_shingled_leaf_to_bmesh(
        bm,
        base,
        (rot_m @ Vector((0.0, 1.0, 0.0))).normalized(),
        (rot_m @ Vector((1.0, 0.0, 0.0))).normalized(),
        (rot_m @ Vector((0.0, 0.0, 1.0))).normalized(),
        length,
        width,
        thickness,
        mat_index,
    )


def add_blossom_to_bmesh(bm, center, rot_euler, petal_len, mat_index):
    base_m = Euler(rot_euler, "XYZ").to_matrix()
    ctr = Vector(center)
    for pi in range(4):
        ang = pi * (math.pi * 0.5) + 0.35
        pet_rot = (base_m @ Euler((0.0, 0.0, ang), "XYZ").to_matrix()).to_euler()
        add_simple_flat_leaf(bm, ctr, pet_rot, petal_len, petal_len * 0.68, 0.022, mat_index)


def create_single_petal_template(name, location, is_blossom, mat, parent=None, col=None):
    bm = bmesh.new()
    if is_blossom:
        add_blossom_to_bmesh(bm, (0, 0, 0), (0, 0, 0), 0.28, 0)
    else:
        add_simple_flat_leaf(bm, (0, -0.22, 0), (0, 0, 0), 0.48, 0.30, 0.024, 0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.data.materials.append(mat)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def create_preview_snagged_paper(name, location, mat_gold, mat_trim, mat_line, parent=None, col=None):
    """Heroic large glowing golden Magic Paper sheet (1.32m x 1.68m) with warm trim & rune lines
    so it reads unmistakably as The Missing Page even from 28 meters away!
    """
    bm = bmesh.new()
    nx, nz = 6, 7
    w, h = 1.32, 1.68
    verts = []
    for iz in range(nz + 1):
        row = []
        v = iz / nz - 0.5
        for ix in range(nx + 1):
            u = ix / nx - 0.5
            curl_y = math.sin(u * math.pi * 1.35) * 0.14 + math.cos(v * math.pi) * 0.07
            row.append(bm.verts.new((u * w, curl_y, v * h)))
        verts.append(row)
    bm.verts.ensure_lookup_table()
    for iz in range(nz):
        for ix in range(nx):
            f = bm.faces.new((verts[iz][ix], verts[iz][ix + 1], verts[iz + 1][ix + 1], verts[iz + 1][ix]))
            is_border = (ix == 0 or ix == nx - 1 or iz == 0 or iz == nz - 1)
            f.material_index = 1 if is_border else 0
    ret = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    extruded_verts = [g for g in ret["geom"] if isinstance(g, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=extruded_verts, vec=(0.0, 0.042, 0.0))

    # Crisp raised golden-amber storybook text/star glyph lines on front face (-Y side) for long-range readability!
    for li, lz in enumerate((0.40, 0.16, -0.08, -0.32)):
        lw = 0.68 if li != 2 else 0.50
        bm_bar = bmesh.new()
        bmesh.ops.create_cube(bm_bar, size=1.0)
        bmesh.ops.scale(bm_bar, vec=(lw, 0.03, 0.075), verts=bm_bar.verts)
        bmesh.ops.translate(bm_bar, vec=(0.0, -0.025, lz), verts=bm_bar.verts)
        for f in bm_bar.faces:
            f.material_index = 2
        m_tmp = bpy.data.meshes.new("_tmp_line")
        bm_bar.to_mesh(m_tmp)
        bm_bar.free()
        bm.from_mesh(m_tmp)
        bpy.data.meshes.remove(m_tmp)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    # Tilted gently downward/outward toward Vacuum & Pulau 3 approach!
    obj.rotation_euler = (math.radians(-10), math.radians(-6), math.radians(5))
    obj.data.materials.append(mat_gold)
    obj.data.materials.append(mat_trim)
    obj.data.materials.append(mat_line)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def build_shingled_umbrella_canopy(back_root, col_back, clusters_root, col_clusters, leaf_mats, mat_inner_dark):
    """Builds an ULTRA-LUSH multi-layered umbrella dome (~1,180 plump solid-color 3D leaves):
    - Double dark under-skirt overhang (158 leaves)
    - Mid-depth lush shoulder filler layer (~230 leaves)
    - 15 tightly shingled exterior dome tiers + apex rosette (~790 leaves)
    - Framed viewing window around PAPER_POS (0, -4.78, 6.42) so ~75% of the giant golden Magic Paper
      shines clearly from far away (~28m), pinned at its corners & edges by LeafCluster_01..05!
    """
    create_canopy_inner_shell("Tree_CanopyInnerShell", mat_inner_dark, parent=back_root, col=col_back)

    rng = random.Random(20261123)

    # 12 front/flank clusters framing the visible golden Magic Paper cleanly!
    # 01..05 hug/pin the edges & corner of PAPER_POS; 06..12 form lush front flanks!
    cluster_defs = [
        ("LeafCluster_01_ShieldCenter", -11.0, 0.90),  # pins bottom-left corner & lower-front edge of paper!
        ("LeafCluster_02_ShieldLeft", -24.0, 0.78),    # frames left edge of paper
        ("LeafCluster_03_ShieldRight", 22.0, 0.78),    # frames right edge of paper
        ("LeafCluster_04_ShieldTop", 0.0, 0.52),       # lush brow framing top edge of paper
        ("LeafCluster_05_ShieldLow", 10.0, 0.95),      # lush rim framing bottom-right edge of paper
        ("LeafCluster_06_OuterLeftMid", -50.0, 0.78),
        ("LeafCluster_07_OuterRightMid", 50.0, 0.78),
        ("LeafCluster_08_UpperLeft", -34.0, 0.42),
        ("LeafCluster_09_UpperRight", 34.0, 0.42),
        ("LeafCluster_10_TopFrontCrown", 0.0, 0.28),
        ("LeafCluster_11_FarLeftRim", -76.0, 0.85),
        ("LeafCluster_12_FarRightRim", 76.0, 0.85),
    ]

    buckets = {"STATIC": []}
    for cname, _, _ in cluster_defs:
        buckets[cname] = []

    def is_blocking_paper_center(leaf_base, leaf_tip):
        """Leaves an organic framed aperture over the central face of PAPER_POS so Kertas Ajaib is
        immediately readable from 28m away, while allowing framing leaves to kiss & pin its edges/corners!
        """
        mid = (leaf_base + leaf_tip) * 0.5
        if mid.y > -4.15:
            return False
        dx = abs(mid.x - PAPER_POS.x)
        dz = abs(mid.z - PAPER_POS.z)
        # Elliptical viewing window (~1.16m wide x 1.48m tall) keeping central ~75% of page clearly visible!
        return (dx / 0.64) ** 2 + (dz / 0.80) ** 2 < 1.0

    def classify_bucket(theta, u, is_static_only):
        if is_static_only:
            return "STATIC"
        ang_deg = math.degrees(math.atan2(math.cos(theta), -math.sin(theta)))
        if abs(ang_deg) > 92.0 or u < 0.20:
            return "STATIC"
        best_name = "STATIC"
        best_d2 = 1e9
        for cname, c_ang, c_u in cluster_defs:
            da = (ang_deg - c_ang) / 21.0
            du = (u - c_u) / 0.19
            d2 = da * da + du * du
            if d2 < best_d2:
                best_d2 = d2
                best_name = cname
        return best_name

    # Palette indices: 0=dark_under, 1=forest, 2=mid_green, 3=bright, 4=olive
    def pick_leaf_mat(u, is_under):
        if is_under:
            return 0 if rng.random() < 0.72 else 1
        r = rng.random()
        if u > 0.90:
            if r < 0.30:
                return 0
            if r < 0.68:
                return 1
            if r < 0.88:
                return 2
            return 4
        elif u > 0.60:
            if r < 0.10:
                return 0
            if r < 0.36:
                return 1
            if r < 0.68:
                return 2
            if r < 0.85:
                return 3
            return 4
        else:
            if r < 0.12:
                return 1
            if r < 0.42:
                return 2
            if r < 0.76:
                return 3
            return 4

    # A. Double Lush Dark Under-Skirt Rings (158 overhanging leaves for deep rich rim thickness!)
    for u_sk, n_sk, inset_sk, z_drop, steep in (
        (0.99, 82, 0.24, 0.10, 0.66),
        (0.93, 76, 0.32, 0.04, 0.56),
    ):
        for i in range(n_sk):
            th = ((i + (0.5 if n_sk == 76 else 0.0)) / n_sk) * math.tau + rng.uniform(-0.025, 0.025)
            ang_front = math.degrees(math.atan2(math.cos(th), -math.sin(th)))
            if abs(ang_front) < 12.0:
                continue
            p, tang, side, out_n = eval_umbrella_frame(th, u_sk)
            base_pos = p - out_n * inset_sk + Vector((0.0, 0.0, z_drop))
            hang_dir = (tang * (1.0 - steep * 0.35) + Vector((0.0, 0.0, -steep)) + side * rng.uniform(-0.14, 0.14)).normalized()
            l_side = Vector((0.0, 0.0, 1.0)).cross(hang_dir)
            l_side = side if l_side.length < 1e-4 else l_side.normalized()
            l_up = hang_dir.cross(l_side).normalized()
            if l_up.dot(out_n) < 0.0:
                l_up = -l_up
                l_side = -l_side
            llen = rng.uniform(0.84, 1.06)
            lw = llen * rng.uniform(0.58, 0.68)
            if is_blocking_paper_center(base_pos, base_pos + hang_dir * llen):
                continue
            buckets["STATIC"].append((base_pos, hang_dir, l_side, l_up, llen, lw, pick_leaf_mat(0.98, True)))

    # B. Mid-Depth Lush Shoulder Filler Layer (~228 leaves tucked -0.14m inside exterior shingles -> massive volume!)
    for u_fill, n_fill in ((0.86, 68), (0.74, 62), (0.60, 54), (0.44, 44)):
        for i in range(n_fill):
            th = ((i + 0.37) / n_fill) * math.tau + rng.uniform(-0.03, 0.03)
            p, tang, side, out_n = eval_umbrella_frame(th, u_fill)
            base_pos = p - out_n * 0.14 + Vector((0.0, 0.0, rng.uniform(-0.06, 0.06)))
            l_dir = (tang + side * rng.uniform(-0.22, 0.22) + out_n * rng.uniform(-0.05, 0.10)).normalized()
            l_up = (out_n - l_dir * out_n.dot(l_dir)).normalized()
            l_side = l_dir.cross(l_up).normalized()
            llen = rng.uniform(0.86, 1.08)
            lw = llen * rng.uniform(0.60, 0.70)
            if is_blocking_paper_center(base_pos, base_pos + l_dir * llen):
                continue
            bkey = classify_bucket(th, u_fill, is_static_only=False)
            # Keep front-paper-adjacent filler leaves in suckable clusters so removing clusters opens the pocket cleanly!
            buckets[bkey].append((base_pos, l_dir, l_side, l_up, llen, lw, pick_leaf_mat(u_fill + 0.15, False)))

    # C. 15 Tightly-Packed Exterior Shingled Tiers (~785 plump overlapping leaves from bottom rim to crown!)
    tiers = [
        (0.99, 86, 0.00, 0.22, (0.82, 1.04)),
        (0.93, 86, 0.03, 0.20, (0.84, 1.06)),
        (0.86, 82, 0.06, 0.17, (0.84, 1.06)),
        (0.79, 78, 0.09, 0.15, (0.84, 1.05)),
        (0.72, 74, 0.12, 0.13, (0.82, 1.04)),
        (0.65, 68, 0.15, 0.11, (0.82, 1.02)),
        (0.58, 62, 0.17, 0.09, (0.80, 1.00)),
        (0.50, 56, 0.19, 0.08, (0.78, 0.98)),
        (0.43, 50, 0.21, 0.06, (0.76, 0.95)),
        (0.36, 44, 0.22, 0.05, (0.74, 0.92)),
        (0.29, 36, 0.23, 0.04, (0.72, 0.88)),
        (0.22, 28, 0.24, 0.03, (0.70, 0.86)),
        (0.15, 22, 0.25, 0.02, (0.68, 0.82)),
        (0.09, 14, 0.26, 0.01, (0.64, 0.78)),
        (0.04, 8, 0.27, 0.00, (0.60, 0.74)),
    ]

    for ti, (u_val, count, lift, droop, (lmin, lmax)) in enumerate(tiers):
        stagger = 0.5 if ti % 2 == 1 else 0.0
        for i in range(count):
            th = ((i + stagger) / count) * math.tau + rng.uniform(-0.030, 0.030)
            u_j = max(0.025, min(0.995, u_val + rng.uniform(-0.012, 0.012)))
            p, tang, side, out_n = eval_umbrella_frame(th, u_j)
            base_pos = p + out_n * (lift + rng.uniform(-0.025, 0.045))

            yaw_jitter = rng.uniform(-0.20, 0.20)
            pitch_pop = rng.uniform(0.08, 0.24) - droop * 0.30
            l_dir = (tang + side * yaw_jitter + out_n * pitch_pop).normalized()
            l_up = (out_n - l_dir * out_n.dot(l_dir)).normalized()
            l_side = l_dir.cross(l_up).normalized()
            roll = rng.uniform(-0.16, 0.16)
            cr, sr = math.cos(roll), math.sin(roll)
            l_side_r = (l_side * cr + l_up * sr).normalized()
            l_up_r = l_side_r.cross(l_dir).normalized()
            if l_up_r.dot(out_n) < 0.0:
                l_up_r = -l_up_r
                l_side_r = -l_side_r

            llen = rng.uniform(lmin, lmax)
            lw = llen * rng.uniform(0.60, 0.72)
            if is_blocking_paper_center(base_pos, base_pos + l_dir * llen):
                continue

            m_idx = pick_leaf_mat(u_j, False)
            bkey = classify_bucket(th, u_j, is_static_only=False)
            buckets[bkey].append((base_pos, l_dir, l_side_r, l_up_r, llen, lw, m_idx))

    # D. 4 Signature Corner-Pinning Leaves tucked across the bottom-left & top-right corners of PAPER_POS
    #    inside LeafCluster_01_ShieldCenter & LeafCluster_04_ShieldTop so Kertas Ajaib looks truly SNAGGED
    #    while >75% of its bright glowing golden face shines unobstructed from 28m away!
    pin_leaves = [
        ("LeafCluster_01_ShieldCenter", Vector((-0.92, -4.92, 5.95)), Vector((0.62, -0.05, -0.25)), Vector((0.0, -1.0, 0.0)), 0.76, 0.46, 3),
        ("LeafCluster_01_ShieldCenter", Vector((-0.82, -4.95, 5.65)), Vector((0.55, -0.04, 0.38)), Vector((0.0, -1.0, 0.0)), 0.72, 0.44, 2),
        ("LeafCluster_04_ShieldTop", Vector((0.76, -4.88, 7.28)), Vector((-0.52, -0.08, -0.58)), Vector((0.0, -1.0, 0.0)), 0.78, 0.48, 4),
        ("LeafCluster_05_ShieldLow", Vector((0.88, -4.94, 5.72)), Vector((-0.58, -0.05, 0.22)), Vector((0.0, -1.0, 0.0)), 0.74, 0.45, 2),
    ]
    for bkey, p_base, dir_raw, up_raw, llen, lw, m_idx in pin_leaves:
        ld = dir_raw.normalized()
        lu = (up_raw - ld * up_raw.dot(ld)).normalized()
        ls = ld.cross(lu).normalized()
        buckets[bkey].append((p_base, ld, ls, lu, llen, lw, m_idx))

    # E. Lush Apex Crown Cap Rosette (9 plump overlapping leaves at very top -> 0% sky leaks!)
    for i in range(9):
        th = (i / 9.0) * math.tau + 0.18
        base_pos = Vector((math.cos(th) * 0.14, math.sin(th) * 0.14, 8.86))
        l_dir = Vector((math.cos(th), math.sin(th), -0.15)).normalized()
        l_side = Vector((-math.sin(th), math.cos(th), 0.0))
        l_up = l_side.cross(l_dir).normalized()
        if l_up.z < 0.0:
            l_up = -l_up
            l_side = -l_side
        buckets["STATIC"].append((base_pos, l_dir, l_side, l_up, 0.78, 0.54, pick_leaf_mat(0.04, False)))

    def build_shingle_mesh_obj(obj_name, leaf_list, center_origin, parent_obj, target_col):
        bm = bmesh.new()
        if center_origin and leaf_list:
            centroid = sum((item[0] for item in leaf_list), Vector((0.0, 0.0, 0.0))) / len(leaf_list)
        else:
            centroid = Vector((0.0, 0.0, 0.0))

        for base_pos, l_dir, l_side, l_up, llen, lw, m_idx in leaf_list:
            add_shingled_leaf_to_bmesh(bm, base_pos - centroid, l_dir, l_side, l_up, llen, lw, 0.025, m_idx)

        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        mesh = bpy.data.meshes.new(obj_name + "_Mesh")
        bm.to_mesh(mesh)
        bm.free()
        set_flat_shading(mesh)
        obj = bpy.data.objects.new(obj_name, mesh)
        obj.location = centroid
        for m in leaf_mats:
            obj.data.materials.append(m)
        link_obj(obj, target_col)
        obj.parent = parent_obj
        return obj

    static_obj = build_shingle_mesh_obj("Tree_StaticCanopy_Shingles", buckets["STATIC"], False, back_root, col_back)
    cluster_objs = []
    for cname, _, _ in cluster_defs:
        c_obj = build_shingle_mesh_obj(cname, buckets[cname], True, clusters_root, col_clusters)
        cluster_objs.append(c_obj)

    total_leaves = sum(len(v) for v in buckets.values())
    cluster_counts = ", ".join(f"{c[0].split('_')[1]}:{len(buckets[c[0]])}" for c in cluster_defs)
    print(f"[gen_giant_papercraft_tree] Ultra-lush solid-color canopy built: {total_leaves} individual 3D folded leaves (STATIC={len(buckets['STATIC'])}, clusters=[{cluster_counts}])")
    return static_obj, cluster_objs


# =============================================================================
# 3. MAIN ASSEMBLY & 5 TURNAROUND + LONG-RANGE VISIBILITY STUDIO RENDERS
# =============================================================================

def build_giant_papercraft_tree():
    clear_scene()

    # 100% CLEAN SOLID-COLOR MATERIALS (Zero bitmap textures!)
    mats = {
        "bark": make_solid_mat("Mat_Tree_Bark", "#BC9266", roughness=0.90),
        "bark_light": make_solid_mat("Mat_Tree_BarkLight", "#CFA77C", roughness=0.89),
        "bark_dark": make_solid_mat("Mat_Tree_BarkDark", "#976F46", roughness=0.91),
        "cut_edge": make_solid_mat("Mat_Tree_CutEdge", "#7D5734", roughness=0.92),
        "inner_dark": make_solid_mat("Mat_Tree_CanopyInnerDark", "#132E15", roughness=0.95),
        # 5 vibrant solid-color matte foliage greens matching turnaround reference
        "leaf_dark_under": make_solid_mat("Mat_Tree_LeafDarkUnder", "#1B421E", roughness=0.87),
        "leaf_forest": make_solid_mat("Mat_Tree_LeafForest", "#2D662F", roughness=0.86),
        "leaf_mid": make_solid_mat("Mat_Tree_LeafMidGreen", "#478B38", roughness=0.85),
        "leaf_bright": make_solid_mat("Mat_Tree_LeafBright", "#6EB345", roughness=0.84),
        "leaf_olive": make_solid_mat("Mat_Tree_LeafOlive", "#8DA648", roughness=0.85),
        # Hidden loose petal/leaf templates for Unity suction particle bursts
        "petal_pink": make_solid_mat("Mat_Tree_PetalPink", "#F49AC1", roughness=0.80),
        "petal_orange": make_solid_mat("Mat_Tree_PetalOrange", "#F2A166", roughness=0.80),
        "petal_magenta": make_solid_mat("Mat_Tree_PetalMagenta", "#E03C82", roughness=0.78),
        # Heroic glowing Magic Paper (high contrast gold + warm amber border & lines!)
        "magic_gold": make_solid_mat("Mat_Tree_PreviewMagicPaper", "#FFE858", roughness=0.32, emission_strength=2.2),
        "magic_trim": make_solid_mat("Mat_Tree_PreviewPaperTrim", "#F5A623", roughness=0.45, emission_strength=0.9),
        "magic_line": make_solid_mat("Mat_Tree_PreviewPaperRune", "#C86D14", roughness=0.65, emission_strength=0.25),
    }

    col_trunk = ensure_collection("01_Tree_Trunk_And_Branches")
    col_back = ensure_collection("02_Tree_StaticCanopy")
    col_clusters = ensure_collection("03_Tree_SuckableLeafClusters")
    col_extras = ensure_collection("04_Loose_Petals_And_SnagSocket")

    root = create_empty("GiantTree_Root", (0.0, 0.0, 0.0), parent=None, col=col_trunk, display_size=0.8)

    # =========================================================================
    # 1. SOLID-COLOR BASE PLATE, SCULPTED TRUNK, 12 BUTTRESS ROOTS & CURVED BOUGHS
    # =========================================================================
    trunk_root = create_empty("Tree_Trunk_And_Branches", (0.0, 0.0, 0.0), parent=root, col=col_trunk)

    create_solid_base_disc(
        "Tree_BasePlate",
        radius=3.35,
        thickness=0.075,
        segments=48,
        mat_top=mats["bark_light"],
        mat_edge=mats["cut_edge"],
        parent=trunk_root,
        col=col_trunk,
    )

    create_sculpted_trunk(
        "Tree_MainTrunk",
        z_bottom=0.06,
        z_top=6.05,
        mat_bark=mats["bark"],
        mat_edge=mats["cut_edge"],
        parent=trunk_root,
        col=col_trunk,
    )

    buttress_specs = [
        (-122, -76, 4.95, 1.56, 2.82, 0.48, 0.34, 0.72, "bark_light"),
        (-102, -108, 3.85, 1.62, 2.95, 0.44, 0.36, 0.85, "bark"),
        (-62, -52, 4.40, 1.65, 2.90, 0.46, 0.35, 0.78, "bark_light"),
        (-136, -144, 4.30, 1.72, 3.04, 0.48, 0.36, 0.82, "bark"),
        (-168, -174, 3.30, 1.80, 2.95, 0.42, 0.32, 0.70, "bark_dark"),
        (-28, -22, 3.45, 1.76, 3.00, 0.44, 0.34, 0.76, "bark_light"),
        (10, 18, 4.55, 1.68, 2.92, 0.46, 0.35, 0.80, "bark"),
        (48, 44, 3.60, 1.74, 2.98, 0.44, 0.34, 0.75, "bark_light"),
        (84, 92, 4.70, 1.64, 2.86, 0.48, 0.36, 0.82, "bark"),
        (118, 124, 3.70, 1.72, 2.96, 0.44, 0.34, 0.74, "bark_light"),
        (152, 158, 4.25, 1.68, 2.92, 0.46, 0.34, 0.78, "bark_dark"),
        (192, 198, 3.40, 1.75, 2.88, 0.42, 0.32, 0.72, "bark"),
    ]
    for bi, (a_top, a_bot, z_st, r_mid, r_end, wp, hp, arch_z, mkey) in enumerate(buttress_specs):
        th0 = math.radians(a_top)
        th_m = math.radians(0.55 * a_top + 0.45 * a_bot)
        th1 = math.radians(a_bot)
        r_start = max(0.75, trunk_radius_at_z(z_st) - 0.16)
        r_m1 = trunk_radius_at_z(z_st * 0.50) + 0.18
        p0 = Vector((math.cos(th0) * r_start, math.sin(th0) * r_start, z_st))
        p1 = Vector((math.cos(th_m) * r_m1, math.sin(th_m) * r_m1, z_st * 0.48))
        p2 = Vector((math.cos(th1) * r_mid, math.sin(th1) * r_mid, arch_z))
        p3 = Vector((math.cos(th1) * r_end, math.sin(th1) * r_end, 0.16))
        create_organic_buttress_root(
            f"Tree_BarkButtress_{bi + 1:02d}",
            p0,
            p1,
            p2,
            p3,
            wp,
            hp,
            steps=16,
            mat_face=mats[mkey],
            mat_edge=mats["cut_edge"],
            parent=trunk_root,
            col=col_trunk,
        )

    bough_specs = [
        ("Tree_Bough_01_Left", 178.0, 4.35, 3.95, 6.00, 0.38, 0.22),
        ("Tree_Bough_02_Right", 2.0, 4.40, 3.95, 6.05, 0.38, 0.22),
        ("Tree_Bough_03_FrontLeft", -134.0, 4.50, 3.70, 6.05, 0.36, 0.20),
        ("Tree_Bough_04_FrontRight", -46.0, 4.55, 3.75, 6.10, 0.36, 0.20),
        ("Tree_Bough_05_BackLeft", 126.0, 4.45, 3.75, 6.05, 0.36, 0.21),
        ("Tree_Bough_06_BackRight", 54.0, 4.45, 3.75, 6.05, 0.36, 0.21),
    ]
    for bname, ang_deg, z_start, r_end, z_end, r0, r1 in bough_specs:
        th = math.radians(ang_deg)
        c, s = math.cos(th), math.sin(th)
        p0 = Vector((c * 0.85, s * 0.85, z_start))
        p1 = Vector((c * 2.40, s * 2.40, z_start - 0.12))
        p2 = Vector((c * (r_end - 0.05), s * (r_end - 0.05), z_start + 0.36))
        p3 = Vector((c * r_end, s * r_end, z_end))
        create_curved_bough(bname, p0, p1, p2, p3, r0, r1, steps=14, segs=8, mat_bark=mats["bark"], mat_edge=mats["cut_edge"], parent=trunk_root, col=col_trunk)

    # Front Snag Bough + Left/Right Fork Twigs cleanly behind & cradling the prominent front Magic Paper!
    create_curved_bough(
        "Tree_Bough_07_FrontSnag",
        Vector((0.0, -0.85, 4.65)),
        Vector((0.0, -2.25, 4.88)),
        Vector((0.0, -3.55, 5.42)),
        Vector((0.0, -4.18, 5.88)),
        0.30,
        0.15,
        steps=10,
        segs=8,
        mat_bark=mats["bark_dark"],
        mat_edge=mats["cut_edge"],
        parent=trunk_root,
        col=col_trunk,
    )
    create_curved_bough(
        "Tree_SnagFork_L",
        Vector((0.0, -4.05, 5.78)),
        Vector((-0.38, -4.32, 6.04)),
        Vector((-0.66, -4.52, 6.36)),
        Vector((-0.78, -4.58, 6.72)),
        0.13,
        0.06,
        steps=6,
        segs=6,
        mat_bark=mats["bark_dark"],
        mat_edge=mats["cut_edge"],
        parent=trunk_root,
        col=col_trunk,
    )
    create_curved_bough(
        "Tree_SnagFork_R",
        Vector((0.0, -4.05, 5.78)),
        Vector((0.38, -4.32, 6.04)),
        Vector((0.66, -4.52, 6.36)),
        Vector((0.78, -4.58, 6.72)),
        0.13,
        0.06,
        steps=6,
        segs=6,
        mat_bark=mats["bark_dark"],
        mat_edge=mats["cut_edge"],
        parent=trunk_root,
        col=col_trunk,
    )

    # =========================================================================
    # 2 & 3. ULTRA-LUSH MULTI-LAYERED SOLID-COLOR CANOPY (STATIC + 12 CLUSTERS)
    # =========================================================================
    back_root = create_empty("Tree_StaticCanopy", (0.0, 0.0, 0.0), parent=root, col=col_back)
    clusters_root = create_empty("Tree_SuckableLeafClusters", (0.0, 0.0, 0.0), parent=root, col=col_clusters)

    leaf_mats = [
        mats["leaf_dark_under"],
        mats["leaf_forest"],
        mats["leaf_mid"],
        mats["leaf_bright"],
        mats["leaf_olive"],
    ]
    build_shingled_umbrella_canopy(back_root, col_back, clusters_root, col_clusters, leaf_mats, mats["inner_dark"])

    # =========================================================================
    # 4. LONG-RANGE VISIBLE MAGIC PAPER SNAG SOCKET + LOOSE PETAL TEMPLATES
    # =========================================================================
    extras_root = create_empty("Tree_SnagAndPetals_Root", (0.0, 0.0, 0.0), parent=root, col=col_extras)
    snag_socket = create_empty("Tree_PaperSnagSocket", tuple(PAPER_POS), parent=extras_root, col=col_extras, display_size=0.75)
    create_preview_snagged_paper(
        "Preview_SnaggedPaper",
        (0.0, 0.0, 0.0),
        mats["magic_gold"],
        mats["magic_trim"],
        mats["magic_line"],
        parent=snag_socket,
        col=col_extras,
    )

    templates_root = create_empty("Tree_LoosePetals_Templates", (0.0, 0.0, 0.0), parent=extras_root, col=col_extras)
    create_single_petal_template("Tree_LoosePetal_Pink", (-1.5, -4.8, 0.25), True, mats["petal_pink"], parent=templates_root, col=col_extras)
    create_single_petal_template("Tree_LoosePetal_Orange", (-0.5, -4.8, 0.25), False, mats["petal_orange"], parent=templates_root, col=col_extras)
    create_single_petal_template("Tree_LoosePetal_Magenta", (0.5, -4.8, 0.25), False, mats["petal_magenta"], parent=templates_root, col=col_extras)
    create_single_petal_template("Tree_LooseLeaf_Green", (1.5, -4.8, 0.25), False, mats["leaf_bright"], parent=templates_root, col=col_extras)

    # Verification assertions: 0 image textures (100% solid color!), check poly count
    assert len(bpy.data.images) == 0, f"Expected 0 bitmap images for pure solid-color tree, found {len(bpy.data.images)}"
    total_polys = sum(len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
    print(f"[gen_giant_papercraft_tree] Verified 100% solid-color materials (0 bitmap images), total mesh polygons: {total_polys}")

    # =========================================================================
    # STUDIO LIGHTING, 5 RENDERS (INCL. 28M LONG-RANGE SHOT), & SAVE .BLEND
    # =========================================================================
    render_tree_previews()

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[gen_giant_papercraft_tree] Saved editable .blend (NO FBX exported!) -> {BLEND_PATH}")


def render_tree_previews():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 1024
    scene.render.resolution_y = 896
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = -0.05

    world = bpy.data.worlds.new("TreeStudio_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.98, 0.98, 0.98, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    bm_floor = bmesh.new()
    bmesh.ops.create_grid(bm_floor, x_segments=1, y_segments=1, size=60.0)
    floor_mesh = bpy.data.meshes.new("Studio_Floor_Mesh")
    bm_floor.to_mesh(floor_mesh)
    bm_floor.free()
    floor_obj = bpy.data.objects.new("Studio_Floor", floor_mesh)
    floor_obj.location = (0.0, 0.0, -0.003)
    floor_obj.data.materials.append(make_solid_mat("Mat_StudioFloor", "#FAFAFA", roughness=0.96))
    bpy.context.scene.collection.objects.link(floor_obj)

    sun_data = bpy.data.lights.new("Tree_KeySun", type="SUN")
    sun_data.energy = 2.6
    sun_data.angle = math.radians(14.0)
    sun_obj = bpy.data.objects.new("Tree_KeySun", sun_data)
    bpy.context.scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(38), math.radians(20), math.radians(-26))

    fill_data = bpy.data.lights.new("Tree_FillFront", type="AREA")
    fill_data.energy = 320.0
    fill_data.size = 10.0
    fill_obj = bpy.data.objects.new("Tree_FillFront", fill_data)
    bpy.context.scene.collection.objects.link(fill_obj)
    fill_obj.location = (-5.5, -14.0, 6.5)
    fill_obj.rotation_euler = (Vector((0.0, 0.0, 4.5)) - fill_obj.location).to_track_quat("-Z", "Y").to_euler()

    rim_data = bpy.data.lights.new("Tree_BackRim", type="AREA")
    rim_data.energy = 260.0
    rim_data.size = 10.0
    rim_obj = bpy.data.objects.new("Tree_BackRim", rim_data)
    bpy.context.scene.collection.objects.link(rim_obj)
    rim_obj.location = (6.0, 14.0, 6.5)
    rim_obj.rotation_euler = (Vector((0.0, 0.0, 4.5)) - rim_obj.location).to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new("Preview_Cam")
    cam_data.lens = 42.0
    cam_obj = bpy.data.objects.new("Preview_Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    os.makedirs(ARTIFACT_DIR, exist_ok=True)

    tpl_root = bpy.data.objects.get("Tree_LoosePetals_Templates")
    tpl_children = list(tpl_root.children) if tpl_root else []
    for ch in tpl_children:
        ch.hide_render = True

    # 1. Full Front View (Ultra-lush canopy + clearly visible glowing Magic Paper framed by leaves!)
    cam_obj.location = (0.0, -18.2, 4.7)
    cam_obj.rotation_euler = (Vector((0.0, 0.0, 4.45)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "giant_tree_preview_front.png")
    bpy.ops.render.render(write_still=True)

    # 2. Long-Range Distance Test (~29m away, simulating Pulau 3 Vacuum / approach viewpoint!)
    cam_data.lens = 35.0
    cam_obj.location = (-7.5, -28.0, 5.8)
    cam_obj.rotation_euler = (Vector((0.0, -1.0, 4.6)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "giant_tree_preview_far.png")
    bpy.ops.render.render(write_still=True)
    cam_data.lens = 42.0

    # 3. Full Back View (Lush solid-color umbrella canopy from behind)
    cam_obj.location = (0.0, 18.2, 4.7)
    cam_obj.rotation_euler = (Vector((0.0, 0.0, 4.45)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "giant_tree_preview_back.png")
    bpy.ops.render.render(write_still=True)

    # 4. Full Side View (Thick foliage rim + curved solid-color boughs)
    cam_obj.location = (18.2, 0.0, 4.7)
    cam_obj.rotation_euler = (Vector((0.0, 0.0, 4.45)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "giant_tree_preview_side.png")
    bpy.ops.render.render(write_still=True)

    # 5. Front Canopy Close-up (showing glowing Magic Paper snagged by corner leaves & twig fork!)
    cam_obj.location = (2.4, -12.0, 6.4)
    cam_obj.rotation_euler = (Vector((0.0, -4.4, 6.35)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "giant_tree_preview_canopy_closeup.png")
    bpy.ops.render.render(write_still=True)

    for ch in tpl_children:
        ch.hide_render = False

    cam_obj.location = (4.2, -17.8, 5.2)
    cam_obj.rotation_euler = (Vector((0.0, 0.0, 4.45)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()

    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        if space.region_3d is not None:
                            space.region_3d.view_perspective = "CAMERA"


if __name__ == "__main__":
    build_giant_papercraft_tree()
