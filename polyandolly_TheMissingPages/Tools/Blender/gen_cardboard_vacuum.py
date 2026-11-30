"""Generator model 3D Blender untuk Klimaks Fase 3 Chapter 5 Revisi:
Mesin Vacuum Kardus Co-op (CardboardVacuum_Machine.blend) dengan Selang Fleksibel Ber-Armature:
- 01_Vacuum_Body        : Kotak kardus bergelombang + tutup fluted + kolase kertas warna-warni +
                          daun hijau sudut + plakat wajah (mata googly & moncong depan) +
                          pita merah-kuning berkancing + soket kabel daya sisi kanan.
- 02_Side_Gears         : 6 roda gigi kardus bergelombang (3 kiri, 3 kanan) berporos lokal X
                          agar dapat berputar in-plane saat vacuum menyala.
- 03_P1_Slider_Rail     : Rel geser bergelombang depan + panah oranye/biru + balok geser 'P1'
                          terpisah untuk kontrol Pitch naik/turun oleh Player 1.
- 04_Articulated_Hose   : Flensa belakang bawah + 1 mesh tabung korugasi kontinu utuh tanpa rongga
                          (Vacuum_Hose_FlexibleMesh) yang di-rig ke Armature 16 tulang
                          (Vacuum_Hose_Armature: HoseBone_00..15) dalam pose tidur menempel tanah
                          + corong berpita biru + pegangan P2 + Empty P2_RideSeat terpasang di HoseBone_15.
- 05_Power_SlamButton   : Tombol Daya ON/OFF kardus besar (SlamButton_Cap berikon daya) untuk
                          mekanik Dash Kebawah (PlayerSlam).

Aturan Approval Gate (.agents/rules/blender-approval-gate.md):
- Script ini HANYA menyimpan Tools/Blender/CardboardVacuum_Machine.blend dan 4 render PNG pratinjau.
- DILARANG mengekspor .fbx ke Assets/ sebelum user membalas "oke" / "approve".
"""

import math
import os
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "CardboardVacuum_Machine.blend")
TEX_DIR = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Textures")
ARTIFACT_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"


def srgb_hex_to_linear(hex_str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def hex_rgb_np(hx):
    hx = hx.lstrip("#")
    return np.array([int(hx[i : i + 2], 16) / 255.0 for i in (0, 2, 4)], dtype=np.float32)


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


def save_rgba_png(tex_dir, filename, rgba_arr):
    os.makedirs(tex_dir, exist_ok=True)
    h, w, _ = rgba_arr.shape
    path = os.path.join(tex_dir, filename)
    img = bpy.data.images.new(filename, width=w, height=h, alpha=True)
    img.pixels.foreach_set(np.clip(rgba_arr, 0.0, 1.0).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    img.filepath = path
    img.source = "FILE"
    img.colorspace_settings.name = "sRGB"
    return img


def draw_rect_np(arr, x0, y0, x1, y1, color):
    h, w, _ = arr.shape
    ix0, ix1 = max(0, int(x0 * w)), min(w, int(x1 * w))
    iy0, iy1 = max(0, int(y0 * h)), min(h, int(y1 * h))
    arr[iy0:iy1, ix0:ix1, :3] = color


def load_or_generate_textures():
    kraft_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_Kraft.png")
    flute_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_CorrugatedEdge.png")
    chevron_path = os.path.join(TEX_DIR, "Tex_Ch5_Tent_Chevron.png")
    spiral_o_path = os.path.join(TEX_DIR, "Tex_Ch5_Mill_SpiralOrange.png")
    spiral_g_path = os.path.join(TEX_DIR, "Tex_Ch5_Mill_SpiralGreen.png")

    tex_kraft = bpy.data.images.load(kraft_path) if os.path.exists(kraft_path) else None
    tex_flute = bpy.data.images.load(flute_path) if os.path.exists(flute_path) else None
    tex_chevron = bpy.data.images.load(chevron_path) if os.path.exists(chevron_path) else None
    tex_spiral_o = bpy.data.images.load(spiral_o_path) if os.path.exists(spiral_o_path) else None
    tex_spiral_g = bpy.data.images.load(spiral_g_path) if os.path.exists(spiral_g_path) else None

    size = 512
    p1_rgba = np.ones((size, size, 4), dtype=np.float32)
    bg_kraft = hex_rgb_np("#C8A377")
    rng = np.random.default_rng(51)
    grain = (rng.normal(0.0, 0.018, (size, size, 1))).astype(np.float32)
    p1_rgba[:, :, :3] = np.clip(bg_kraft[None, None, :] + grain, 0.0, 1.0)
    border = hex_rgb_np("#98724B")
    draw_rect_np(p1_rgba, 0.0, 0.0, 1.0, 0.05, border)
    draw_rect_np(p1_rgba, 0.0, 0.95, 1.0, 1.0, border)
    draw_rect_np(p1_rgba, 0.0, 0.0, 0.05, 1.0, border)
    draw_rect_np(p1_rgba, 0.95, 0.0, 1.0, 1.0, border)

    ink = hex_rgb_np("#262220")
    draw_rect_np(p1_rgba, 0.18, 0.22, 0.28, 0.78, ink)
    draw_rect_np(p1_rgba, 0.18, 0.68, 0.45, 0.78, ink)
    draw_rect_np(p1_rgba, 0.18, 0.46, 0.45, 0.56, ink)
    draw_rect_np(p1_rgba, 0.38, 0.48, 0.48, 0.76, ink)
    draw_rect_np(p1_rgba, 0.66, 0.22, 0.76, 0.78, ink)
    draw_rect_np(p1_rgba, 0.57, 0.66, 0.70, 0.75, ink)
    draw_rect_np(p1_rgba, 0.58, 0.22, 0.83, 0.31, ink)
    tex_p1 = save_rgba_png(TEX_DIR, "Tex_Ch5_Vac_P1Label.png", p1_rgba)

    u = np.linspace(-1.0, 1.0, size, dtype=np.float32)[None, :]
    v = np.linspace(-1.0, 1.0, size, dtype=np.float32)[:, None]
    rad = np.sqrt((u * 1.15) ** 2 + ((v + 0.28) * 1.35) ** 2)
    ang = np.arctan2(v + 0.28, u)
    swirl = (np.sin(rad * 16.0 - ang) > 0.10) & (rad < 0.72)
    sw_rgba = np.ones((size, size, 4), dtype=np.float32)
    sw_rgba[:, :, :3] = hex_rgb_np("#6DB889")
    sw_rgba[:, :, :3] = np.where(swirl[:, :, None], hex_rgb_np("#266AA6"), sw_rgba[:, :, :3])
    su, sv = u, v - 0.52
    s_ang = np.arctan2(sv, su)
    s_rad = np.sqrt(su * su + sv * sv)
    star_r = 0.24 + 0.11 * np.cos(5.0 * s_ang)
    sw_rgba[:, :, :3] = np.where((s_rad < star_r)[:, :, None], hex_rgb_np("#2468A8"), sw_rgba[:, :, :3])
    tex_swirl_panel = save_rgba_png(TEX_DIR, "Tex_Ch5_Vac_BlueSwirlPanel.png", sw_rgba)

    return {
        "kraft": tex_kraft,
        "flute": tex_flute,
        "chevron": tex_chevron,
        "spiral_o": tex_spiral_o,
        "spiral_g": tex_spiral_g,
        "p1_label": tex_p1,
        "swirl_panel": tex_swirl_panel,
    }


def make_solid_mat(name, hex_color, roughness=0.88, emission_strength=0.0):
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
            bsdf.inputs["Specular IOR Level"].default_value = 0.08
        if emission_strength > 0.0 and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = lin
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def make_tex_mat(name, image, tint_hex="#FFFFFF", roughness=0.90, uv_scale=(1.0, 1.0)):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    lin = srgb_hex_to_linear(tint_hex)
    mat.diffuse_color = lin
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Roughness"].default_value = roughness
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.06
        if image is not None:
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.image = image
            mapping = nt.nodes.new("ShaderNodeMapping")
            mapping.inputs["Scale"].default_value = (uv_scale[0], uv_scale[1], 1.0)
            uv_coord = nt.nodes.new("ShaderNodeTexCoord")
            nt.links.new(uv_coord.outputs["UV"], mapping.inputs["Vector"])
            nt.links.new(mapping.outputs["Vector"], tex_node.inputs["Vector"])
            if tint_hex.upper() != "#FFFFFF":
                mix = nt.nodes.new("ShaderNodeMix")
                mix.data_type = "RGBA"
                mix.blend_type = "MULTIPLY"
                mix.inputs["Factor"].default_value = 1.0
                mix.inputs["B"].default_value = lin
                nt.links.new(tex_node.outputs["Color"], mix.inputs["A"])
                nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
            else:
                nt.links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])
        else:
            bsdf.inputs["Base Color"].default_value = lin
    return mat


def apply_box_uv(mesh, scale=1.0):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    uv_layer = bm.loops.layers.uv.verify()
    for face in bm.faces:
        n = face.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in face.loops:
            co = loop.vert.co
            if az >= ax and az >= ay:
                u, v = co.x * scale, co.y * scale
            elif ax >= ay and ax >= az:
                u, v = co.y * scale, co.z * scale
            else:
                u, v = co.x * scale, co.z * scale
            loop[uv_layer].uv = (u, v)
    bm.to_mesh(mesh)
    bm.free()


def apply_planar_front_uv(mesh):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    uv_layer = bm.loops.layers.uv.verify()
    xs = [v.co.x for v in bm.verts]
    zs = [v.co.z for v in bm.verts]
    min_x, max_x = min(xs), max(xs)
    min_z, max_z = min(zs), max(zs)
    dx = max(max_x - min_x, 1e-4)
    dz = max(max_z - min_z, 1e-4)
    for face in bm.faces:
        for loop in face.loops:
            u = (loop.vert.co.x - min_x) / dx
            v = (loop.vert.co.z - min_z) / dz
            loop[uv_layer].uv = (u, v)
    bm.to_mesh(mesh)
    bm.free()


def set_flat_shading(mesh):
    for poly in mesh.polygons:
        poly.use_smooth = False


def set_smooth_shading(mesh):
    for poly in mesh.polygons:
        poly.use_smooth = True


def create_empty(name, location, parent=None, col=None, display_size=0.35):
    obj = bpy.data.objects.new(name, None)
    obj.empty_display_type = "PLAIN_AXES"
    obj.empty_display_size = display_size
    obj.location = location
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def create_box(name, size, location, mat, parent=None, col=None, bevel=0.02, rot_euler=(0, 0, 0), uv_scale=0.6):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect="EDGES", clamp_overlap=True)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    apply_box_uv(mesh, scale=uv_scale)
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rot_euler
    obj.data.materials.append(mat)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def create_cylinder(name, radius, depth, segments, location, mat, parent=None, col=None, rot_euler=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segments,
        radius1=radius,
        radius2=radius,
        depth=depth,
    )
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    apply_box_uv(mesh, scale=0.8)
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rot_euler
    obj.data.materials.append(mat)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def create_hollow_tube_y(name, r_outer_0, r_inner_0, r_outer_1, r_inner_1, length, segments, location, mat_outer, mat_rim, mat_inner, parent=None, col=None, rot_euler=(0, 0, 0)):
    """Hollow cylindrical/flared cardboard tube along local +Y (-length/2 .. +length/2), matching bone +Y axis!"""
    bm = bmesh.new()
    y0, y1 = -length * 0.5, length * 0.5
    o0, i0, o1, i1 = [], [], [], []
    for k in range(segments):
        a = (k / segments) * math.tau
        ca, sa = math.cos(a), math.sin(a)
        o0.append(bm.verts.new((ca * r_outer_0, y0, sa * r_outer_0)))
        i0.append(bm.verts.new((ca * r_inner_0, y0, sa * r_inner_0)))
        o1.append(bm.verts.new((ca * r_outer_1, y1, sa * r_outer_1)))
        i1.append(bm.verts.new((ca * r_inner_1, y1, sa * r_inner_1)))
    bm.verts.ensure_lookup_table()
    for k in range(segments):
        kn = (k + 1) % segments
        f_out = bm.faces.new((o0[k], o1[k], o1[kn], o0[kn]))
        f_out.material_index = 0
        f_in = bm.faces.new((i0[kn], i1[kn], i1[k], i0[k]))
        f_in.material_index = 2
        f_bot = bm.faces.new((o0[k], o0[kn], i0[kn], i0[k]))
        f_bot.material_index = 1
        f_top = bm.faces.new((o1[kn], o1[k], i1[k], i1[kn]))
        f_top.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    apply_box_uv(mesh, scale=1.2)
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rot_euler
    obj.data.materials.append(mat_outer)
    obj.data.materials.append(mat_rim)
    obj.data.materials.append(mat_inner)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def create_hollow_tube_z(name, r_outer_0, r_inner_0, r_outer_1, r_inner_1, length, segments, location, mat_outer, mat_rim, mat_inner, parent=None, col=None, rot_euler=(0, 0, 0)):
    """Hollow cylindrical cardboard tube along local Z."""
    bm = bmesh.new()
    z0, z1 = -length * 0.5, length * 0.5
    o0, i0, o1, i1 = [], [], [], []
    for k in range(segments):
        a = (k / segments) * math.tau
        ca, sa = math.cos(a), math.sin(a)
        o0.append(bm.verts.new((ca * r_outer_0, sa * r_outer_0, z0)))
        i0.append(bm.verts.new((ca * r_inner_0, sa * r_inner_0, z0)))
        o1.append(bm.verts.new((ca * r_outer_1, sa * r_outer_1, z1)))
        i1.append(bm.verts.new((ca * r_inner_1, sa * r_inner_1, z1)))
    bm.verts.ensure_lookup_table()
    for k in range(segments):
        kn = (k + 1) % segments
        f_out = bm.faces.new((o0[k], o0[kn], o1[kn], o1[k]))
        f_out.material_index = 0
        f_in = bm.faces.new((i0[kn], i0[k], i1[k], i1[kn]))
        f_in.material_index = 2
        f_bot = bm.faces.new((o0[kn], o0[k], i0[k], i0[kn]))
        f_bot.material_index = 1
        f_top = bm.faces.new((o1[k], o1[kn], i1[kn], i1[k]))
        f_top.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    apply_box_uv(mesh, scale=1.2)
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rot_euler
    obj.data.materials.append(mat_outer)
    obj.data.materials.append(mat_rim)
    obj.data.materials.append(mat_inner)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def create_polygon_patch(name, pts_2d, thickness, location, rot_euler, mat, parent=None, col=None, planar_uv=False):
    bm = bmesh.new()
    bot = [bm.verts.new((p[0], p[1], 0.0)) for p in pts_2d]
    top = [bm.verts.new((p[0], p[1], thickness)) for p in pts_2d]
    bm.verts.ensure_lookup_table()
    n = len(pts_2d)
    bm.faces.new(list(reversed(bot)))
    bm.faces.new(top)
    for k in range(n):
        kn = (k + 1) % n
        bm.faces.new((bot[k], bot[kn], top[kn], top[k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    if planar_uv:
        bm2 = bmesh.new()
        bm2.from_mesh(mesh)
        uv_layer = bm2.loops.layers.uv.verify()
        xs = [v.co.x for v in bm2.verts]
        ys = [v.co.y for v in bm2.verts]
        min_x, max_x = min(xs), max(xs)
        min_y, max_y = min(ys), max(ys)
        dx, dy = max(max_x - min_x, 1e-4), max(max_y - min_y, 1e-4)
        for face in bm2.faces:
            for loop in face.loops:
                loop[uv_layer].uv = ((loop.vert.co.x - min_x) / dx, (loop.vert.co.y - min_y) / dy)
        bm2.to_mesh(mesh)
        bm2.free()
    else:
        apply_box_uv(mesh, scale=1.0)
    set_flat_shading(mesh)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rot_euler
    obj.data.materials.append(mat)
    link_obj(obj, col)
    if parent is not None:
        obj.parent = parent
    return obj


def create_star_2d(outer_r, inner_r, points=5):
    pts = []
    for i in range(points * 2):
        r = outer_r if i % 2 == 0 else inner_r
        a = (i / (points * 2)) * math.tau + math.pi * 0.5
        pts.append((math.cos(a) * r, math.sin(a) * r))
    return pts


def create_leaf_2d(length, width):
    return [
        (0.0, 0.0),
        (-width * 0.42, length * 0.25),
        (-width * 0.50, length * 0.56),
        (-width * 0.28, length * 0.82),
        (0.0, length),
        (width * 0.28, length * 0.82),
        (width * 0.50, length * 0.56),
        (width * 0.42, length * 0.25),
    ]


def create_arrow_2d(length, shaft_h, head_w, head_h, point_right=True):
    s = 1.0 if point_right else -1.0
    hl = length * 0.5
    sh = shaft_h * 0.5
    hh = head_h * 0.5
    neck = hl - head_w
    pts = [
        (-hl * s, -sh),
        (neck * s, -sh),
        (neck * s, -hh),
        (hl * s, 0.0),
        (neck * s, hh),
        (neck * s, sh),
        (-hl * s, sh),
    ]
    return pts if point_right else list(reversed(pts))


def create_corrugated_gear_x(name, outer_r, tooth_depth, num_teeth, thickness, location, mat_face, mat_edge, mat_btn, parent=None, col=None):
    bm = bmesh.new()
    pts_yz = []
    steps = num_teeth * 4
    inner_r = outer_r - tooth_depth
    for i in range(steps):
        a = (i / steps) * math.tau
        phase = i % 4
        r = outer_r if phase in (1, 2) else inner_r
        pts_yz.append((math.cos(a) * r, math.sin(a) * r))

    hx = thickness * 0.5
    v_neg = [bm.verts.new((-hx, p[0], p[1])) for p in pts_yz]
    v_pos = [bm.verts.new((hx, p[0], p[1])) for p in pts_yz]
    bm.verts.ensure_lookup_table()
    f0 = bm.faces.new(list(reversed(v_neg)))
    f0.material_index = 0
    f1 = bm.faces.new(v_pos)
    f1.material_index = 0
    for i in range(steps):
        inext = (i + 1) % steps
        fs = bm.faces.new((v_neg[i], v_neg[inext], v_pos[inext], v_pos[i]))
        fs.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    apply_box_uv(mesh, scale=1.4)
    set_flat_shading(mesh)
    gear_obj = bpy.data.objects.new(name, mesh)
    gear_obj.location = location
    gear_obj.data.materials.append(mat_face)
    gear_obj.data.materials.append(mat_edge)
    link_obj(gear_obj, col)
    if parent is not None:
        gear_obj.parent = parent

    btn_r = inner_r * 0.42
    create_cylinder(
        name + "_ButtonHub",
        btn_r,
        thickness + 0.045,
        16,
        (0.0, 0.0, 0.0),
        mat_btn,
        parent=gear_obj,
        col=col,
        rot_euler=(0.0, math.pi * 0.5, 0.0),
    )
    return gear_obj


def cubic_bezier(p0, p1, p2, p3, t):
    u = 1.0 - t
    return (u ** 3) * p0 + 3.0 * (u ** 2) * t * p1 + 3.0 * u * (t ** 2) * p2 + (t ** 3) * p3


def build_ground_hose_centerline(by_back):
    """Build exact arc-length parameterized ground-resting centerline (z = 0.41m, bottom ridges touching z = 0.0!).
    Emerges from lower back port (0, by_back+0.10, 0.46), settles flat on floor (z = 0.41m) around left side (-X = -2.18),
    lies straight forward along the ground (-Y), and gently lifts its final 0.90m tip via smoothstep to z = 0.525m
    so the flared nozzle lip (r=0.515m) rests flush on top of z = 0.0 without ever clipping through the floor!
    """
    z_floor = 0.41
    p0 = Vector((0.0, by_back + 0.10, 0.46))
    p1 = Vector((0.0, by_back + 1.28, 0.42))
    p2 = Vector((-2.18, by_back + 1.28, z_floor))
    p3 = Vector((-2.18, 0.35, z_floor))
    p4 = Vector((-2.18, -3.65, z_floor))

    raw_pts = []
    # 120 dense samples along Bezier curve
    for i in range(120):
        t = i / 120.0
        raw_pts.append(cubic_bezier(p0, p1, p2, p3, t))
    # 120 dense samples along straight floor extension with smoothstep lip clearance on final 0.90m
    y_lift_start = -2.75
    y_end = p4.y
    for i in range(121):
        t = i / 120.0
        pt = p3.lerp(p4, t)
        if pt.y < y_lift_start:
            u = max(0.0, min(1.0, (y_lift_start - pt.y) / (y_lift_start - y_end)))
            smooth = u * u * (3.0 - 2.0 * u)
            pt.z = z_floor + 0.115 * smooth
        raw_pts.append(pt)

    cum_s = [0.0]
    for i in range(1, len(raw_pts)):
        cum_s.append(cum_s[-1] + (raw_pts[i] - raw_pts[i - 1]).length)
    total_len = cum_s[-1]

    def sample_at_s(target_s):
        target_s = max(0.0, min(total_len, target_s))
        lo, hi = 0, len(cum_s) - 1
        while lo + 1 < hi:
            mid = (lo + hi) // 2
            if cum_s[mid] <= target_s:
                lo = mid
            else:
                hi = mid
        seg_len = max(cum_s[hi] - cum_s[lo], 1e-6)
        frac = (target_s - cum_s[lo]) / seg_len
        pos = raw_pts[lo].lerp(raw_pts[hi], frac)
        # Central-difference tangent for smooth continuity
        eps = 0.02
        p_prev = raw_pts[max(0, lo - 1)] if target_s < eps else raw_pts[lo].lerp(raw_pts[hi], max(0.0, frac - 0.15))
        p_next = raw_pts[min(len(raw_pts) - 1, hi + 1)] if target_s > total_len - eps else raw_pts[lo].lerp(raw_pts[hi], min(1.0, frac + 0.15))
        tang = (p_next - p_prev).normalized()
        return pos, tang

    return sample_at_s, total_len


def create_continuous_corrugated_hose_with_armature(
    hose_root,
    col_hose,
    by_back,
    mats,
):
    """Creates ONE continuous watertight flexible corrugated cardboard tube (Vacuum_Hose_FlexibleMesh)
    rigged to a 16-bone Armature skeleton (Vacuum_Hose_Armature: HoseBone_00..15) lying flat on the ground,
    plus NozzleAssembly & P2 Handle Arch parented to HoseBone_15!
    """
    sample_at_s, total_len = build_ground_hose_centerline(by_back)

    # 1. Build 16-bone connected Armature (HoseBone_00 .. HoseBone_15) along exact centerline
    num_bones = 16
    arm_data = bpy.data.armatures.new("Vacuum_Hose_Armature_Data")
    arm_data.display_type = "STICK"
    arm_obj = bpy.data.objects.new("Vacuum_Hose_Armature", arm_data)
    arm_obj.location = (0.0, 0.0, 0.0)
    arm_obj.show_in_front = True
    link_obj(arm_obj, col_hose)
    arm_obj.parent = hose_root

    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")
    edit_bones = arm_data.edit_bones
    bone_names = []
    prev_eb = None
    for bi in range(num_bones):
        s0 = (bi / num_bones) * total_len
        s1 = ((bi + 1) / num_bones) * total_len
        head_pt, _ = sample_at_s(s0)
        tail_pt, _ = sample_at_s(s1)
        bname = f"HoseBone_{bi:02d}"
        eb = edit_bones.new(bname)
        eb.head = head_pt
        eb.tail = tail_pt
        eb.align_roll(Vector((0.0, 0.0, 1.0)))  # +Z = World UP -> Local X = Pitch, Local Z = Yaw!
        if prev_eb is not None:
            eb.parent = prev_eb
            eb.use_connect = True
        prev_eb = eb
        bone_names.append(bname)
    bpy.ops.object.mode_set(mode="OBJECT")

    # 2. Build ONE continuous watertight corrugated accordion tube mesh (32 full waves = 128 rings x 24 radial segs)
    num_waves = 32
    rings_per_wave = 4
    num_rings = num_waves * rings_per_wave + 1  # 129 cross-section rings
    radial_segs = 24
    r_valley = 0.345
    r_ridge = 0.410
    r_inner = 0.315

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()

    ring_verts = []
    ring_u_params = []  # normalized [0..1] along hose length for smooth multi-bone skinning
    ring_mat_is_ridge = []

    world_up = Vector((0.0, 0.0, 1.0))

    for ri in range(num_rings):
        u_param = ri / (num_rings - 1)
        s = u_param * total_len
        pos, tang = sample_at_s(s)

        # Clean horizontal/vertical frame along flat ground curve (zero gimbal twist!)
        right = tang.cross(world_up)
        if right.length < 1e-4:
            right = Vector((1.0, 0.0, 0.0))
        else:
            right.normalize()
        up = right.cross(tang).normalized()

        phase = ri % rings_per_wave
        # Rounded accordion profile: smooth continuous ridge/valley transitions with ZERO gaps!
        if ri == 0 or ri == num_rings - 1:
            rad = r_valley + 0.025
            is_ridge = True
        elif phase == 0:
            rad = r_valley
            is_ridge = False
        elif phase == 1:
            rad = r_ridge
            is_ridge = True
        elif phase == 2:
            rad = r_ridge
            is_ridge = True
        else:
            rad = r_valley + 0.030
            is_ridge = False

        ring = []
        for k in range(radial_segs):
            ang = (k / radial_segs) * math.tau
            offset = (right * math.cos(ang) + up * math.sin(ang)) * rad
            ring.append(bm.verts.new(pos + offset))
        ring_verts.append(ring)
        ring_u_params.append(u_param)
        ring_mat_is_ridge.append(is_ridge)

    bm.verts.ensure_lookup_table()

    # Connect every consecutive ring continuously -> 100% watertight outer flexible tube!
    for ri in range(num_rings - 1):
        mat_idx = 0 if (ring_mat_is_ridge[ri] and ring_mat_is_ridge[ri + 1]) else 1
        v0 = (ri / (num_rings - 1)) * (total_len * 0.85)
        v1 = ((ri + 1) / (num_rings - 1)) * (total_len * 0.85)
        for k in range(radial_segs):
            kn = (k + 1) % radial_segs
            u0 = (k / radial_segs) * 2.0
            u1 = ((k + 1) / radial_segs) * 2.0
            f = bm.faces.new((ring_verts[ri][k], ring_verts[ri][kn], ring_verts[ri + 1][kn], ring_verts[ri + 1][k]))
            f.material_index = mat_idx
            f.loops[0][uv_layer].uv = (u0, v0)
            f.loops[1][uv_layer].uv = (u1, v0)
            f.loops[2][uv_layer].uv = (u1, v1)
            f.loops[3][uv_layer].uv = (u0, v1)

    # Cap back start cleanly inside flange and close front rim into inner dark throat so tube is 100% solid manifold
    f_back_cap = bm.faces.new(list(reversed(ring_verts[0])))
    f_back_cap.material_index = 2

    # Inner dark throat recess at front end (last ring -> inner rim -> inner cap)
    end_pos, end_tang = sample_at_s(total_len)
    end_right = end_tang.cross(world_up).normalized()
    end_up = end_right.cross(end_tang).normalized()
    inner_front = []
    inner_deep = []
    for k in range(radial_segs):
        ang = (k / radial_segs) * math.tau
        d = end_right * math.cos(ang) + end_up * math.sin(ang)
        inner_front.append(bm.verts.new(end_pos + d * r_inner))
        inner_deep.append(bm.verts.new(end_pos - end_tang * 0.25 + d * (r_inner * 0.92)))
    for k in range(radial_segs):
        kn = (k + 1) % radial_segs
        frim = bm.faces.new((ring_verts[-1][k], ring_verts[-1][kn], inner_front[kn], inner_front[k]))
        frim.material_index = 1
        fin = bm.faces.new((inner_front[k], inner_front[kn], inner_deep[kn], inner_deep[k]))
        fin.material_index = 2
    bm.faces.new(inner_deep).material_index = 2

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

    # Sanity check: count open boundary edges on the entire flexible tube mesh (must be 0!)
    open_edges = sum(1 for e in bm.edges if e.is_boundary)
    assert open_edges == 0, f"Flexible hose mesh has {open_edges} open boundary edges!"

    hose_mesh = bpy.data.meshes.new("Vacuum_Hose_FlexibleMesh_Data")
    bm.to_mesh(hose_mesh)
    bm.free()
    set_smooth_shading(hose_mesh)

    hose_obj = bpy.data.objects.new("Vacuum_Hose_FlexibleMesh", hose_mesh)
    hose_obj.location = (0.0, 0.0, 0.0)
    hose_obj.data.materials.append(mats["kraft"])
    hose_obj.data.materials.append(mats["crease"])
    hose_obj.data.materials.append(mats["interior"])
    link_obj(hose_obj, col_hose)
    hose_obj.parent = arm_obj

    # 3. Assign Smooth Multi-Bone Vertex Weights (Gaussian kernel across nearest 3 bones, sum = 1.0)
    vgroups = [hose_obj.vertex_groups.new(name=bn) for bn in bone_names]
    sigma = 0.72  # smooth blending span across adjacent bones for realistic accordion compression/stretch

    def assign_smooth_weights(vert_idx, u_val):
        b_float = u_val * num_bones - 0.5
        raw_w = []
        for bi in range(num_bones):
            dist = abs(b_float - bi)
            if dist < 2.2:
                w = math.exp(-0.5 * (dist / sigma) ** 2)
                if w > 0.005:
                    raw_w.append((bi, w))
        if not raw_w:
            nearest = max(0, min(num_bones - 1, int(round(b_float))))
            raw_w = [(nearest, 1.0)]
        w_sum = sum(w for _, w in raw_w)
        for bi, w in raw_w:
            vgroups[bi].add([vert_idx], w / w_sum, "REPLACE")

    # Outer rings are vertices 0 .. num_rings*radial_segs - 1
    for ri in range(num_rings):
        u_val = ring_u_params[ri]
        base_idx = ri * radial_segs
        for k in range(radial_segs):
            assign_smooth_weights(base_idx + k, u_val)

    # Inner front throat vertices belong cleanly to the tip bone (u = 1.0)
    throat_start = num_rings * radial_segs
    for vi in range(throat_start, len(hose_mesh.vertices)):
        assign_smooth_weights(vi, 1.0)

    # Verify every single vertex has normalized weights == 1.0
    for v in hose_mesh.vertices:
        wsum = sum(g.weight for g in v.groups)
        assert abs(wsum - 1.0) < 1e-3, f"Vertex {v.index} weight sum {wsum} != 1.0"

    arm_mod = hose_obj.modifiers.new(name="HoseArmature", type="ARMATURE")
    arm_mod.object = arm_obj
    arm_mod.use_vertex_groups = True
    arm_mod.use_deform_preserve_volume = True

    # 4. Nozzle Assembly + Top P2 Handle Arch + P2_RideSeat parented directly to tip bone HoseBone_15!
    # In Blender parent_type='BONE', child local origin is at tail of HoseBone_15, +Y = forward, +Z = UP!
    nozzle_root = create_empty("Vacuum_Hose_NozzleAssembly", (0.0, 0.0, 0.0), parent=None, col=col_hose, display_size=0.35)
    nozzle_root.parent = arm_obj
    nozzle_root.parent_type = "BONE"
    nozzle_root.parent_bone = bone_names[-1]
    nozzle_root.location = (0.0, 0.0, 0.0)
    nozzle_root.rotation_euler = (0.0, 0.0, 0.0)
    nozzle_root.matrix_parent_inverse = Matrix.Identity(4)

    # Blue taped neck collar + flared hollow cardboard funnel cone along local +Y
    create_hollow_tube_y(
        "Nozzle_BlueTapeCollar",
        r_outer_0=0.415,
        r_inner_0=0.335,
        r_outer_1=0.435,
        r_inner_1=0.345,
        length=0.22,
        segments=24,
        location=(0.0, 0.08, 0.0),
        mat_outer=mats["nozzle_blue"],
        mat_rim=mats["nozzle_blue"],
        mat_inner=mats["interior"],
        parent=nozzle_root,
        col=col_hose,
    )
    create_hollow_tube_y(
        "Nozzle_FlaredFunnel",
        r_outer_0=0.425,
        r_inner_0=0.340,
        r_outer_1=0.515,
        r_inner_1=0.425,
        length=0.46,
        segments=24,
        location=(0.0, 0.39, 0.0),
        mat_outer=mats["kraft"],
        mat_rim=mats["flute"],
        mat_inner=mats["interior"],
        parent=nozzle_root,
        col=col_hose,
    )
    create_empty("Nozzle_SuctionOrigin", (0.0, 0.65, 0.0), parent=nozzle_root, col=col_hose, display_size=0.32)

    # Top Cardboard Arch Handle for Player 2 (+Z is UP, +Y is forward along nozzle!)
    handle_root = create_empty("Vacuum_Hose_P2HandleArch", (0.0, -0.22, 0.0), parent=nozzle_root, col=col_hose, display_size=0.25)
    create_hollow_tube_y("Handle_ClampCollar", 0.455, 0.365, 0.455, 0.365, 0.16, 24, (0.0, 0.12, 0.0), mats["kraft_dark"], mats["flute"], mats["interior"], parent=handle_root, col=col_hose)
    create_box("Handle_FrontStrut", (0.14, 0.14, 0.34), (0.0, 0.12, 0.45), mats["kraft_dark"], parent=handle_root, col=col_hose, bevel=0.015, rot_euler=(math.radians(12), 0.0, 0.0))
    create_box("Handle_RearStrut", (0.14, 0.14, 0.35), (0.0, -0.40, 0.44), mats["kraft_dark"], parent=handle_root, col=col_hose, bevel=0.015, rot_euler=(math.radians(-14), 0.0, 0.0))
    create_box("Handle_TopGripBar", (0.15, 0.64, 0.13), (0.0, -0.14, 0.61), mats["kraft"], parent=handle_root, col=col_hose, bevel=0.018)
    create_box("Handle_GripTape_Red", (0.17, 0.18, 0.145), (0.0, -0.28, 0.61), mats["red"], parent=handle_root, col=col_hose, bevel=0.012)
    create_box("Handle_GripTape_Yellow", (0.17, 0.17, 0.145), (0.0, -0.12, 0.61), mats["yellow"], parent=handle_root, col=col_hose, bevel=0.012)
    create_box("Handle_GripTape_Blue", (0.17, 0.16, 0.145), (0.0, 0.03, 0.61), mats["nozzle_blue"], parent=handle_root, col=col_hose, bevel=0.012)

    # P2 Ride Seat right behind the arch handle on top of the flexible hose!
    create_empty("P2_RideSeat", (0.0, -0.78, 0.46), parent=nozzle_root, col=col_hose, display_size=0.35)

    print(
        f"[gen_cardboard_vacuum] Verified flexible hose: 1 watertight mesh ({len(hose_mesh.vertices)} verts, "
        f"{len(hose_mesh.polygons)} polys, 0 open edges) rigged to {num_bones} Armature bones ({bone_names[0]}..{bone_names[-1]}), "
        f"total length={total_len:.2f}m resting on ground z=0.41m."
    )
    return arm_obj, bone_names


def build_cardboard_vacuum():
    clear_scene()
    textures = load_or_generate_textures()

    mats = {
        "kraft": make_tex_mat("Mat_Vac_Cardboard", textures["kraft"], "#EBD8BE", roughness=0.92, uv_scale=(1.2, 1.2)),
        "kraft_dark": make_tex_mat("Mat_Vac_CardboardDark", textures["kraft"], "#BA9B76", roughness=0.93, uv_scale=(1.2, 1.2)),
        "flute": make_tex_mat("Mat_Vac_CorrugatedEdge", textures["flute"], "#D4B38A", roughness=0.94, uv_scale=(2.4, 1.0)),
        "crease": make_solid_mat("Mat_Vac_CreaseDark", "#876542", roughness=0.94),
        "interior": make_solid_mat("Mat_Vac_InteriorDark", "#1F1812", roughness=0.96),
        "chevron": make_tex_mat("Mat_Vac_Chevron", textures["chevron"], "#FFFFFF", roughness=0.88),
        "swirl_panel": make_tex_mat("Mat_Vac_BlueSwirlPanel", textures["swirl_panel"], "#FFFFFF", roughness=0.88),
        "spiral_o": make_tex_mat("Mat_Vac_SpiralOrange", textures["spiral_o"], "#FFFFFF", roughness=0.88),
        "spiral_g": make_tex_mat("Mat_Vac_SpiralGreen", textures["spiral_g"], "#FFFFFF", roughness=0.88),
        "p1_label": make_tex_mat("Mat_Vac_P1Label", textures["p1_label"], "#FFFFFF", roughness=0.86),
        "red": make_solid_mat("Mat_Vac_PatchRed", "#C93B33"),
        "blue": make_solid_mat("Mat_Vac_PatchBlue", "#2E74B5"),
        "yellow": make_solid_mat("Mat_Vac_PatchYellow", "#EBC137"),
        "orange": make_solid_mat("Mat_Vac_ArrowOrange", "#E2782A"),
        "nozzle_blue": make_solid_mat("Mat_Vac_NozzleBlueTape", "#3484C6"),
        "white": make_solid_mat("Mat_Vac_PaperWhite", "#F4F1EA"),
        "eye_pupil": make_solid_mat("Mat_Vac_EyePupil", "#1C1A19", roughness=0.55),
        "leaf_dark": make_solid_mat("Mat_Vac_LeafDark", "#3E6E38"),
        "leaf_mid": make_solid_mat("Mat_Vac_LeafMid", "#5F9447"),
        "leaf_light": make_solid_mat("Mat_Vac_LeafLight", "#87B659"),
        "btn_brown": make_solid_mat("Mat_Vac_ButtonBrown", "#A67E4D"),
        "btn_blue": make_solid_mat("Mat_Vac_ButtonBlue", "#6898BA"),
        "copper": make_solid_mat("Mat_Vac_PowerPlugCopper", "#B86E34", roughness=0.55),
        "slam_red": make_solid_mat("Mat_Vac_SlamCapRed", "#D63B2F", roughness=0.65),
        "slam_base": make_solid_mat("Mat_Vac_SlamHousing", "#4A3A2B", roughness=0.88),
    }

    col_body = ensure_collection("01_Vacuum_Body")
    col_gears = ensure_collection("02_Side_Gears")
    col_slider = ensure_collection("03_P1_Slider_Rail")
    col_hose = ensure_collection("04_Articulated_Hose")
    col_slam = ensure_collection("05_Power_SlamButton")

    root = create_empty("CardboardVacuum_Root", (0.0, 0.0, 0.0), parent=None, col=col_body, display_size=0.6)

    # =========================================================================
    # 1. BODY BOX, CORRUGATED CORNERS, LID, FACE PLAQUE, COLLAGE PATCHES & LEAVES
    # =========================================================================
    body_root = create_empty("Vacuum_Body_Root", (0.0, 0.0, 0.0), parent=root, col=col_body)
    bx, by, bz = 2.90, 1.92, 1.46
    fy = -by * 0.5
    by_back = by * 0.5

    create_box("Vacuum_MainBox", (bx, by, bz), (0.0, 0.0, bz * 0.5), mats["kraft"], parent=body_root, col=col_body, bevel=0.025)
    create_box("Vacuum_TopLid_Rim", (bx + 0.12, by + 0.12, 0.12), (0.0, 0.0, bz + 0.02), mats["flute"], parent=body_root, col=col_body, bevel=0.015, uv_scale=1.6)
    create_box("Vacuum_TopLid_Cap", (bx + 0.06, by + 0.06, 0.045), (0.0, 0.0, bz + 0.09), mats["kraft"], parent=body_root, col=col_body, bevel=0.01)

    for sx in (-1, 1):
        for sy in (-1, 1):
            create_box(
                f"Vacuum_CornerFlute_{sx}_{sy}",
                (0.08, 0.08, bz - 0.06),
                (sx * (bx * 0.5 - 0.01), sy * (by * 0.5 - 0.01), bz * 0.5),
                mats["flute"],
                parent=body_root,
                col=col_body,
                bevel=0.008,
                uv_scale=2.2,
            )

    # Front Face Plaque
    create_box("Vacuum_FacePlaque_Rim", (1.82, 0.075, 0.58), (-0.02, fy - 0.032, 0.94), mats["flute"], parent=body_root, col=col_body, bevel=0.012, uv_scale=2.0)
    create_box("Vacuum_FacePlaque_Base", (1.74, 0.05, 0.52), (-0.02, fy - 0.052, 0.94), mats["kraft"], parent=body_root, col=col_body, bevel=0.008)

    create_polygon_patch("Face_ChevronStrip", [(-0.18, -0.25), (0.16, -0.24), (0.19, 0.05), (0.14, 0.25), (-0.18, 0.24)], 0.022, (-0.67, fy - 0.080, 0.94), (math.pi * 0.5, 0.0, 0.0), mats["chevron"], parent=body_root, col=col_body, planar_uv=True)
    create_polygon_patch("Face_RedStripe", [(-0.13, -0.25), (0.13, -0.25), (0.16, 0.02), (0.10, 0.25), (-0.12, 0.24)], 0.022, (0.38, fy - 0.080, 0.94), (math.pi * 0.5, 0.0, 0.0), mats["red"], parent=body_root, col=col_body)
    create_polygon_patch("Face_BlueSwirlPanel", [(-0.19, -0.25), (0.19, -0.24), (0.19, 0.25), (-0.16, 0.25)], 0.024, (0.66, fy - 0.082, 0.94), (math.pi * 0.5, 0.0, 0.0), mats["swirl_panel"], parent=body_root, col=col_body, planar_uv=True)

    for side_name, ex in (("L", -0.34), ("R", 0.08)):
        eye_root = create_empty(f"Vacuum_Eye_{side_name}", (ex, fy - 0.085, 1.03), parent=body_root, col=col_body, display_size=0.14)
        create_cylinder(f"EyeWhite_{side_name}", 0.135, 0.028, 20, (0.0, 0.0, 0.0), mats["white"], parent=eye_root, col=col_body, rot_euler=(math.pi * 0.5, 0.0, 0.0))
        create_cylinder(f"EyePupil_{side_name}", 0.068, 0.020, 16, (0.015, -0.015, -0.012), mats["eye_pupil"], parent=eye_root, col=col_body, rot_euler=(math.pi * 0.5, 0.0, 0.0))
        create_cylinder(f"EyeGlint_{side_name}", 0.020, 0.012, 10, (-0.018, -0.024, 0.022), mats["white"], parent=eye_root, col=col_body, rot_euler=(math.pi * 0.5, 0.0, 0.0))

    snout = create_hollow_tube_z(
        "Vacuum_FrontSnout",
        0.175,
        0.125,
        0.165,
        0.120,
        0.28,
        20,
        (-0.13, fy - 0.17, 0.80),
        mats["kraft_dark"],
        mats["flute"],
        mats["interior"],
        parent=body_root,
        col=col_body,
        rot_euler=(math.pi * 0.5, 0.0, 0.0),
    )
    create_empty("FrontSnout_EjectPoint", (0.0, 0.0, -0.22), parent=snout, col=col_body, display_size=0.22)

    create_box("Vacuum_FrontRibbon_Red", (0.18, 0.06, 0.56), (1.02, fy - 0.02, 1.18), mats["red"], parent=body_root, col=col_body, bevel=0.008)
    create_box("Vacuum_FrontRibbon_Yellow", (0.14, 0.055, 0.52), (1.16, fy - 0.022, 1.22), mats["yellow"], parent=body_root, col=col_body, bevel=0.008)
    create_box("Vacuum_TopRibbon_Red", (0.18, 0.42, 0.04), (1.02, fy + 0.22, bz + 0.12), mats["red"], parent=body_root, col=col_body, bevel=0.006)
    create_box("Vacuum_TopRibbon_Yellow", (0.14, 0.38, 0.04), (1.16, fy + 0.20, bz + 0.125), mats["yellow"], parent=body_root, col=col_body, bevel=0.006)
    create_cylinder("Vacuum_FrontButton", 0.115, 0.05, 18, (1.10, fy - 0.06, 1.00), mats["btn_brown"], parent=body_root, col=col_body, rot_euler=(math.pi * 0.5, 0.0, 0.0))

    # Front Corner Collage Patches & Stars
    create_polygon_patch("Patch_FrontTL_Yellow", [(-0.34, -0.24), (0.18, -0.18), (0.28, 0.24), (-0.34, 0.26)], 0.02, (-1.12, fy - 0.018, 1.16), (math.pi * 0.5, 0.0, 0.0), mats["yellow"], parent=body_root, col=col_body)
    create_polygon_patch("Patch_FrontML_Blue", [(-0.34, -0.36), (0.20, -0.28), (0.14, 0.34), (-0.34, 0.38)], 0.022, (-1.12, fy - 0.020, 0.72), (math.pi * 0.5, 0.0, 0.0), mats["blue"], parent=body_root, col=col_body)
    create_polygon_patch("Star_FrontL_Blue", create_star_2d(0.14, 0.06), 0.025, (-1.16, fy - 0.030, 1.24), (math.pi * 0.5, 0.0, 0.15), mats["blue"], parent=body_root, col=col_body)
    create_polygon_patch("Star_FrontL_Red", create_star_2d(0.11, 0.048), 0.025, (-1.24, fy - 0.032, 0.88), (math.pi * 0.5, 0.0, -0.2), mats["red"], parent=body_root, col=col_body)
    create_polygon_patch("Patch_FrontMR_Blue", [(-0.22, -0.34), (0.26, -0.32), (0.26, 0.28), (-0.16, 0.32)], 0.02, (1.20, fy - 0.018, 0.72), (math.pi * 0.5, 0.0, 0.0), mats["blue"], parent=body_root, col=col_body)
    create_polygon_patch("Star_FrontR_Red", create_star_2d(0.10, 0.045), 0.025, (1.16, fy - 0.030, 0.68), (math.pi * 0.5, 0.0, 0.25), mats["red"], parent=body_root, col=col_body)

    # Back Face Collage Patchwork
    create_polygon_patch("Patch_Back_RedLeft", [(-0.56, -0.50), (0.38, -0.44), (0.48, 0.42), (-0.54, 0.54)], 0.02, (0.86, by_back + 0.018, 0.84), (-math.pi * 0.5, 0.0, 0.0), mats["red"], parent=body_root, col=col_body)
    create_polygon_patch("Patch_Back_YellowMid", [(-0.42, -0.58), (0.34, -0.52), (0.46, 0.46), (-0.36, 0.52)], 0.022, (0.30, by_back + 0.022, 0.62), (-math.pi * 0.5, 0.0, 0.0), mats["yellow"], parent=body_root, col=col_body)
    create_polygon_patch("Patch_Back_BlueCenter", [(-0.52, -0.44), (0.50, -0.38), (0.46, 0.48), (-0.48, 0.50)], 0.018, (-0.18, by_back + 0.016, 0.92), (-math.pi * 0.5, 0.0, 0.0), mats["blue"], parent=body_root, col=col_body)
    create_polygon_patch("Patch_Back_BlueRight", [(-0.36, -0.48), (0.42, -0.44), (0.40, 0.46), (-0.32, 0.44)], 0.02, (-1.04, by_back + 0.018, 0.92), (-math.pi * 0.5, 0.0, 0.0), mats["blue"], parent=body_root, col=col_body)
    create_polygon_patch("Patch_Back_RedRightLow", [(-0.32, -0.36), (0.38, -0.38), (0.36, 0.28), (-0.28, 0.34)], 0.024, (-1.06, by_back + 0.022, 0.42), (-math.pi * 0.5, 0.0, 0.0), mats["red"], parent=body_root, col=col_body)

    # Top Lid Clean Collage Patchwork
    tz = bz + 0.115
    create_polygon_patch("Patch_Top_RedL", [(-0.55, -0.42), (0.45, -0.35), (0.52, 0.38), (-0.52, 0.44)], 0.018, (-0.86, -0.36, tz), (0.0, 0.0, 0.05), mats["red"], parent=body_root, col=col_body)
    create_polygon_patch("Patch_Top_BlueR", [(-0.56, -0.46), (0.54, -0.40), (0.50, 0.44), (-0.52, 0.46)], 0.018, (0.78, -0.30, tz), (0.0, 0.0, -0.06), mats["blue"], parent=body_root, col=col_body)
    create_polygon_patch("Patch_Top_YellowBL", [(-0.52, -0.38), (0.50, -0.34), (0.48, 0.36), (-0.50, 0.38)], 0.018, (-0.55, 0.48, tz), (0.0, 0.0, -0.04), mats["yellow"], parent=body_root, col=col_body)
    create_polygon_patch("Patch_Top_SpiralO", [(-0.26, -0.26), (0.26, -0.26), (0.26, 0.26), (-0.26, 0.26)], 0.022, (0.58, -0.42, tz + 0.004), (0.0, 0.0, 0.2), mats["spiral_o"], parent=body_root, col=col_body, planar_uv=True)
    create_polygon_patch("Patch_Top_SpiralG", [(-0.24, -0.24), (0.24, -0.24), (0.24, 0.24), (-0.24, 0.24)], 0.022, (-0.12, 0.06, tz + 0.004), (0.0, 0.0, -0.15), mats["spiral_g"], parent=body_root, col=col_body, planar_uv=True)

    # Side Collage Accents
    for sx, side_rot in ((1.0, (math.pi * 0.5, 0.0, math.pi * 0.5)), (-1.0, (math.pi * 0.5, 0.0, -math.pi * 0.5))):
        px = sx * (bx * 0.5 + 0.018)
        create_polygon_patch(f"Patch_Side_{int(sx)}_SpiralO", [(-0.22, -0.22), (0.22, -0.22), (0.22, 0.22), (-0.22, 0.22)], 0.018, (px, -0.52, 1.04), side_rot, mats["spiral_o"], parent=body_root, col=col_body, planar_uv=True)
        create_polygon_patch(f"Patch_Side_{int(sx)}_RedLow", [(-0.36, -0.26), (0.34, -0.24), (0.26, 0.28), (-0.34, 0.32)], 0.018, (px, -0.54, 0.28), side_rot, mats["red"], parent=body_root, col=col_body)
        create_polygon_patch(f"Patch_Side_{int(sx)}_BlueTop", [(-0.28, -0.20), (0.28, -0.22), (0.24, 0.22), (-0.26, 0.20)], 0.018, (px, 0.58, 1.18), side_rot, mats["blue"], parent=body_root, col=col_body)

    # Corner Green Leaves (all pointing UP +Z)
    leaf_clusters = [
        ("FrontR", (1.22, fy - 0.03, 0.08), (math.pi * 0.5, 0.0, 0.0), [(-0.45, 0.44, "leaf_dark"), (-0.12, 0.54, "leaf_mid"), (0.26, 0.46, "leaf_light")]),
        ("BackL", (0.98, by_back + 0.04, 0.08), (math.pi * 0.5, 0.0, math.pi), [(-0.42, 0.54, "leaf_dark"), (0.0, 0.64, "leaf_mid"), (0.38, 0.50, "leaf_light")]),
        ("BackR", (-1.05, by_back + 0.04, 0.08), (math.pi * 0.5, 0.0, math.pi), [(-0.36, 0.50, "leaf_mid"), (0.05, 0.60, "leaf_dark"), (0.40, 0.48, "leaf_light")]),
    ]
    for cname, base_loc, base_rot, leaves in leaf_clusters:
        for li, (tilt, llen, lmat) in enumerate(leaves):
            lrot = (base_rot[0], tilt, base_rot[2])
            off = Vector((math.sin(tilt) * 0.14, 0.0, 0.0))
            create_polygon_patch(
                f"Vacuum_Leaf_{cname}_{li}",
                create_leaf_2d(llen, llen * 0.46),
                0.025,
                Vector(base_loc) + off + Vector((0.0, (-0.012 if base_loc[1] < 0 else 0.012) * li, 0.0)),
                lrot,
                mats[lmat],
                parent=body_root,
                col=col_body,
            )

    # Power Cable Plug Socket on right-rear face (+X/+Y corner)
    plug_socket = create_hollow_tube_z(
        "Vacuum_PowerPlug_Socket",
        0.22,
        0.14,
        0.20,
        0.13,
        0.26,
        16,
        (bx * 0.5 + 0.10, 0.72, 0.28),
        mats["copper"],
        mats["flute"],
        mats["interior"],
        parent=body_root,
        col=col_body,
        rot_euler=(0.0, math.pi * 0.5, 0.0),
    )
    create_empty("PowerCable_AttachPoint", (0.0, 0.0, 0.14), parent=plug_socket, col=col_body, display_size=0.25)

    # =========================================================================
    # 2. SIDE CARDBOARD GEARS (3 Right + 3 Left raised slightly above ground hose)
    # =========================================================================
    gears_root = create_empty("Vacuum_SideGears_Root", (0.0, 0.0, 0.0), parent=root, col=col_gears)
    gear_specs_r = [
        ("Big", 0.34, 0.075, 12, -0.02, 0.62, mats["kraft"], mats["btn_blue"]),
        ("Mid", 0.25, 0.060, 10, 0.44, 0.86, mats["kraft_dark"], mats["btn_brown"]),
        ("Small", 0.19, 0.050, 9, 0.38, 0.38, mats["yellow"], mats["red"]),
    ]
    gear_specs_l = [
        ("Big", 0.32, 0.070, 12, 0.05, 0.96, mats["kraft"], mats["btn_blue"]),
        ("Mid", 0.23, 0.055, 10, 0.46, 1.12, mats["kraft_dark"], mats["btn_brown"]),
        ("Small", 0.18, 0.048, 9, 0.44, 0.72, mats["yellow"], mats["red"]),
    ]
    for side_tag, sx, gspecs in (("R", 1.0, gear_specs_r), ("L", -1.0, gear_specs_l)):
        gx = sx * (bx * 0.5 + 0.065)
        for gname, r_out, t_dep, n_teeth, gy, gz, gmat, bmat in gspecs:
            create_corrugated_gear_x(
                f"VacGear_{side_tag}_{gname}",
                r_out,
                t_dep,
                n_teeth,
                0.095,
                (gx, gy, gz),
                gmat,
                mats["flute"],
                bmat,
                parent=gears_root,
                col=col_gears,
            )

    # =========================================================================
    # 3. FRONT P1 SLIDER RAIL & MOVABLE P1 KNOB
    # =========================================================================
    slider_root = create_empty("Vacuum_P1_SliderRoot", (0.0, fy - 0.06, 0.36), parent=root, col=col_slider)
    create_box("Vacuum_P1_SliderBackTrack", (2.14, 0.10, 0.30), (0.0, 0.0, 0.0), mats["flute"], parent=slider_root, col=col_slider, bevel=0.008, uv_scale=2.5)
    create_box("Vacuum_P1_RailTopLip", (2.22, 0.18, 0.065), (0.0, -0.04, 0.165), mats["kraft"], parent=slider_root, col=col_slider, bevel=0.01)
    create_box("Vacuum_P1_RailBotLip", (2.22, 0.18, 0.065), (0.0, -0.04, -0.165), mats["kraft"], parent=slider_root, col=col_slider, bevel=0.01)
    create_box("Vacuum_P1_RailEndL", (0.07, 0.18, 0.39), (-1.08, -0.04, 0.0), mats["kraft_dark"], parent=slider_root, col=col_slider, bevel=0.01)
    create_box("Vacuum_P1_RailEndR", (0.07, 0.18, 0.39), (1.08, -0.04, 0.0), mats["kraft_dark"], parent=slider_root, col=col_slider, bevel=0.01)

    create_polygon_patch("Slider_Arrow_Left", create_arrow_2d(0.42, 0.09, 0.15, 0.21, point_right=False), 0.03, (-0.52, -0.065, 0.0), (math.pi * 0.5, 0.0, 0.0), mats["orange"], parent=slider_root, col=col_slider)
    create_polygon_patch("Slider_Arrow_Right", create_arrow_2d(0.42, 0.09, 0.15, 0.21, point_right=True), 0.03, (0.52, -0.065, 0.0), (math.pi * 0.5, 0.0, 0.0), mats["blue"], parent=slider_root, col=col_slider)

    p1_knob = create_empty("Vacuum_P1_SliderKnob", (0.0, -0.10, 0.0), parent=slider_root, col=col_slider, display_size=0.25)
    create_box("P1_Knob_Body", (0.48, 0.22, 0.45), (0.0, 0.0, 0.0), mats["kraft"], parent=p1_knob, col=col_slider, bevel=0.015)
    create_box("P1_Knob_FluteEdge", (0.50, 0.16, 0.41), (0.0, 0.02, 0.0), mats["flute"], parent=p1_knob, col=col_slider, bevel=0.01, uv_scale=2.2)
    create_box("P1_Knob_TopGripTab", (0.16, 0.12, 0.11), (0.0, 0.01, 0.26), mats["kraft_dark"], parent=p1_knob, col=col_slider, bevel=0.015)
    bm_p1 = bmesh.new()
    bmesh.ops.create_cube(bm_p1, size=1.0)
    bmesh.ops.scale(bm_p1, vec=(0.44, 0.02, 0.41), verts=bm_p1.verts)
    m_p1 = bpy.data.meshes.new("P1_Knob_FrontLabel_Mesh")
    bm_p1.to_mesh(m_p1)
    bm_p1.free()
    apply_planar_front_uv(m_p1)
    set_flat_shading(m_p1)
    p1_plate = bpy.data.objects.new("P1_Knob_FrontLabel", m_p1)
    p1_plate.location = (0.0, -0.116, 0.0)
    p1_plate.data.materials.append(mats["p1_label"])
    link_obj(p1_plate, col_slider)
    p1_plate.parent = p1_knob

    # =========================================================================
    # 4. GROUND-RESTING CONTINUOUS FLEXIBLE HOSE + 16-BONE ARMATURE SKELETON
    # =========================================================================
    hose_root = create_empty("Vacuum_Hose_Root", (0.0, 0.0, 0.0), parent=root, col=col_hose)

    # Lower back circular flange aligned with ground-resting hose (z = 0.46m, zero floor clipping!)
    create_cylinder("Vacuum_BackPort_FlangeOuter", 0.455, 0.14, 24, (0.0, by_back + 0.06, 0.46), mats["kraft_dark"], parent=hose_root, col=col_hose, rot_euler=(math.pi * 0.5, 0.0, 0.0))
    create_cylinder("Vacuum_BackPort_FlangeRing", 0.415, 0.18, 24, (0.0, by_back + 0.10, 0.46), mats["flute"], parent=hose_root, col=col_hose, rot_euler=(math.pi * 0.5, 0.0, 0.0))

    arm_obj, bone_names = create_continuous_corrugated_hose_with_armature(hose_root, col_hose, by_back, mats)

    # =========================================================================
    # 5. POWER ON/OFF SLAM BUTTON (Dash Kebawah / PlayerSlam Target!)
    # =========================================================================
    slam_root = create_empty("Vacuum_PowerSlamButton_Root", (2.45, -0.35, 0.0), parent=root, col=col_slam, display_size=0.35)
    create_cylinder("SlamButton_BasePad", 0.92, 0.24, 8, (0.0, 0.0, 0.12), mats["slam_base"], parent=slam_root, col=col_slam)
    create_cylinder("SlamButton_CardboardCollar", 0.80, 0.14, 16, (0.0, 0.0, 0.25), mats["flute"], parent=slam_root, col=col_slam)

    cap_root = create_empty("SlamButton_Cap", (0.0, 0.0, 0.34), parent=slam_root, col=col_slam, display_size=0.25)
    create_cylinder("SlamButton_CapDisc", 0.68, 0.20, 20, (0.0, 0.0, 0.0), mats["slam_red"], parent=cap_root, col=col_slam)
    for seg_i in range(12):
        ang0 = math.radians(40 + seg_i * (280.0 / 12.0))
        ang1 = math.radians(40 + (seg_i + 1) * (280.0 / 12.0))
        am = 0.5 * (ang0 + ang1)
        r_ic = 0.30
        create_box(
            f"PowerIcon_Arc_{seg_i:02d}",
            (0.085, 0.085, 0.045),
            (math.sin(am) * r_ic, math.cos(am) * r_ic, 0.115),
            mats["white"],
            parent=cap_root,
            col=col_slam,
            bevel=0.005,
            rot_euler=(0.0, 0.0, -am),
        )
    create_box("PowerIcon_Bar", (0.09, 0.30, 0.05), (0.0, 0.18, 0.115), mats["white"], parent=cap_root, col=col_slam, bevel=0.008)

    # =========================================================================
    # STUDIO LIGHTING, 4 PREVIEW RENDERS (INCL. CLOSE-UP & POSE FLEX TEST), & SAVE .BLEND
    # =========================================================================
    render_vacuum_previews(arm_obj, bone_names)

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[gen_cardboard_vacuum] Saved editable .blend with Armature (NO FBX exported!) -> {BLEND_PATH}")


def render_vacuum_previews(arm_obj, bone_names):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 1024
    scene.render.resolution_y = 768
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = -0.05

    world = bpy.data.worlds.new("VacStudio_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.97, 0.97, 0.97, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    bm_floor = bmesh.new()
    bmesh.ops.create_grid(bm_floor, x_segments=1, y_segments=1, size=28.0)
    floor_mesh = bpy.data.meshes.new("Studio_Floor_Mesh")
    bm_floor.to_mesh(floor_mesh)
    bm_floor.free()
    floor_obj = bpy.data.objects.new("Studio_Floor", floor_mesh)
    floor_obj.location = (0.0, 0.0, -0.002)
    floor_obj.data.materials.append(make_solid_mat("Mat_StudioFloor", "#FAFAFA", roughness=0.96))
    bpy.context.scene.collection.objects.link(floor_obj)

    sun_data = bpy.data.lights.new("Vac_KeySun", type="SUN")
    sun_data.energy = 2.6
    sun_data.angle = math.radians(14.0)
    sun_obj = bpy.data.objects.new("Vac_KeySun", sun_data)
    bpy.context.scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(42), math.radians(20), math.radians(-30))

    fill_data = bpy.data.lights.new("Vac_FillFront", type="AREA")
    fill_data.energy = 220.0
    fill_data.size = 7.0
    fill_obj = bpy.data.objects.new("Vac_FillFront", fill_data)
    bpy.context.scene.collection.objects.link(fill_obj)
    fill_obj.location = (-4.5, -7.5, 4.8)
    fill_obj.rotation_euler = (Vector((-0.4, -1.0, 0.8)) - fill_obj.location).to_track_quat("-Z", "Y").to_euler()

    rim_data = bpy.data.lights.new("Vac_BackRim", type="AREA")
    rim_data.energy = 220.0
    rim_data.size = 7.0
    rim_obj = bpy.data.objects.new("Vac_BackRim", rim_data)
    bpy.context.scene.collection.objects.link(rim_obj)
    rim_obj.location = (4.5, 6.8, 4.8)
    rim_obj.rotation_euler = (Vector((-0.5, 0.5, 0.9)) - rim_obj.location).to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new("Preview_Cam")
    cam_data.lens = 36.0
    cam_obj = bpy.data.objects.new("Preview_Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    os.makedirs(ARTIFACT_DIR, exist_ok=True)

    # 1. Ground-Resting Front 3/4 Hero View (Vacuum + Ground Hose + Nozzle + Slam Button)
    cam_obj.location = (3.4, -8.2, 3.85)
    cam_obj.rotation_euler = (Vector((-0.35, -1.15, 0.72)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "vacuum_preview_ground_front.png")
    bpy.ops.render.render(write_still=True)

    # 2. Close-Up on Continuous Watertight Corrugated Hose Curve (Proving ZERO Gaps!)
    cam_obj.location = (-4.25, -2.55, 1.35)
    cam_obj.rotation_euler = (Vector((-2.15, -1.35, 0.42)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "vacuum_preview_hose_closeup.png")
    bpy.ops.render.render(write_still=True)

    # 3. Back 3/4 View showing Lower Back Flange + Floor Sweeping Loop + Collage + Leaves
    cam_obj.location = (-4.8, 6.6, 3.65)
    cam_obj.rotation_euler = (Vector((-0.55, 0.25, 0.78)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "vacuum_preview_ground_back.png")
    bpy.ops.render.render(write_still=True)

    # 4. Pose Mode Deformation Test (Bend HoseBone_07..15 smoothly UP + RIGHT toward front center!)
    for bi in range(7, len(bone_names)):
        pb = arm_obj.pose.bones[bone_names[bi]]
        pb.rotation_mode = "XYZ"
        # Local +X = Pitch UP, Local +Z = Yaw RIGHT (gradual curve across 9 flexible bones!)
        pb.rotation_euler = (math.radians(5.8), 0.0, math.radians(4.2))
    bpy.context.view_layer.update()

    cam_obj.location = (3.4, -8.4, 4.10)
    cam_obj.rotation_euler = (Vector((-0.30, -1.25, 1.15)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "vacuum_preview_pose_bent.png")
    bpy.ops.render.render(write_still=True)

    # Reset ALL pose bones cleanly back to Rest Pose (tidur nempel tanah!) before saving .blend!
    for bn in bone_names:
        pb = arm_obj.pose.bones[bn]
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()

    # Restore hero front-3/4 camera in saved .blend
    cam_obj.location = (3.4, -8.2, 3.85)
    cam_obj.rotation_euler = (Vector((-0.35, -1.15, 0.72)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()

    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        if space.region_3d is not None:
                            space.region_3d.view_perspective = "CAMERA"


if __name__ == "__main__":
    build_cardboard_vacuum()
