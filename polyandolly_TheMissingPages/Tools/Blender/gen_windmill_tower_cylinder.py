"""Generator model 3D Blender untuk Fase 3 Chapter 5 Revisi (Puncak Bukit Kincir Angin Utama):
Menara Kincir Angin Utama Berbentuk Tabung Papercraft:
- 01_Foundation_And_Wireframe     : Fondasi lingkaran + garis jari-jari (r) + wireframe putus-putus awal.
- 02_Scaffolding_And_Crates       : Perancah kayu tinggi bertingkat + peti kardus samping (untuk baca tinggi t).
- 03_Stage1_TowerShell            : Menara tabung kardus bergelombang (drum bawah ber-pintu lengkung, poros berjendela mika transparan 2 panel, mahkota atap + kupola Tahap 1).
- 04_Stage2_GearsMechanism        : Roda gigi mekanis kardus bergelombang bertingkat (5 roda horizontal + 3 vertikal + rangka sangkar & as putar).
- 05_Stage2_Rotor_Pulleys_And_Decor : Rumah rotor atas + baling-baling 4 bilah + katrol & rantai sisi kiri/kanan + kolase kertas warna-warni & daun botani.

Aturan Approval Gate (.agents/rules/blender-approval-gate.md):
- Script ini HANYA menyimpan Tools/Blender/WindmillTower_Cylinder.blend dan 5 render PNG pratinjau.
- DILARANG mengekspor .fbx ke Assets/ sebelum user membalas "oke" / "approve".
"""

import math
import os
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "WindmillTower_Cylinder.blend")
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


def load_or_generate_textures():
    kraft_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_Kraft.png")
    flute_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_CorrugatedEdge.png")
    chevron_path = os.path.join(TEX_DIR, "Tex_Ch5_Tent_Chevron.png")

    tex_kraft = bpy.data.images.load(kraft_path) if os.path.exists(kraft_path) else None
    tex_flute = bpy.data.images.load(flute_path) if os.path.exists(flute_path) else None
    tex_chevron = bpy.data.images.load(chevron_path) if os.path.exists(chevron_path) else None

    size = 512
    xs = np.linspace(0.0, 1.0, size, dtype=np.float32)[None, :]
    ys = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]

    # 1. Red Botanical Motif Ribbon (deep red with cream/gold leaf shapes)
    red_bg = hex_rgb_np("#B8352C")
    cream = hex_rgb_np("#EFE2C2")
    gold = hex_rgb_np("#E5B53B")
    wave_u = (xs * 6.0) % 1.0 - 0.5
    wave_v = (ys * 2.0) % 1.0 - 0.5
    leaf1 = ((wave_u * 1.4 + wave_v * 0.9) ** 2 + (wave_v * 1.6 - 0.2 * np.sin(xs * 18.0)) ** 2) < 0.09
    leaf2 = ((wave_u * 1.2 - wave_v * 1.1) ** 2 + (wave_v * 1.5 + 0.15) ** 2) < 0.06
    bot_rgba = np.ones((size, size, 4), dtype=np.float32)
    bot_rgba[:, :, :3] = np.where(leaf1[:, :, None], cream, np.where(leaf2[:, :, None], gold, red_bg))
    tex_red_bot = save_rgba_png(TEX_DIR, "Tex_Ch5_Mill_RedBotanical.png", bot_rgba)

    # 2. Terracotta Orange Spiral Disc Texture
    u = np.linspace(-1.0, 1.0, size, dtype=np.float32)[None, :]
    v = np.linspace(-1.0, 1.0, size, dtype=np.float32)[:, None]
    rad = np.sqrt(u * u + v * v)
    ang = np.arctan2(v, u)
    spiral_arm = np.sin(rad * 18.0 - ang) > 0.12
    sp_o = np.ones((size, size, 4), dtype=np.float32)
    sp_o[:, :, :3] = np.where((spiral_arm & (rad < 0.85))[:, :, None], hex_rgb_np("#D26434"), hex_rgb_np("#F1E9D8"))
    tex_spiral_orange = save_rgba_png(TEX_DIR, "Tex_Ch5_Mill_SpiralOrange.png", sp_o)

    # 3. Sage Green Spiral Disc Texture
    sp_g = np.ones((size, size, 4), dtype=np.float32)
    sp_g[:, :, :3] = np.where((spiral_arm & (rad < 0.85))[:, :, None], hex_rgb_np("#5C8750"), hex_rgb_np("#EFE7D4"))
    tex_spiral_green = save_rgba_png(TEX_DIR, "Tex_Ch5_Mill_SpiralGreen.png", sp_g)

    return {
        "kraft": tex_kraft,
        "flute": tex_flute,
        "chevron": tex_chevron,
        "red_bot": tex_red_bot,
        "spiral_orange": tex_spiral_orange,
        "spiral_green": tex_spiral_green,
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


def make_tex_mat(name, image, tint_hex="#FFFFFF", roughness=0.90):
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
            bsdf.inputs["Specular IOR Level"].default_value = 0.08
        if image is not None:
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.image = image
            tex_node.location = (-380, 260)
            if tint_hex.upper() != "#FFFFFF":
                mix_node = nt.nodes.new("ShaderNodeMix")
                mix_node.data_type = "RGBA"
                mix_node.blend_type = "MULTIPLY"
                mix_node.inputs[0].default_value = 1.0
                mix_node.inputs[7].default_value = lin
                mix_node.location = (-160, 260)
                nt.links.new(tex_node.outputs["Color"], mix_node.inputs[6])
                nt.links.new(mix_node.outputs[2], bsdf.inputs["Base Color"])
            else:
                nt.links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])
        else:
            bsdf.inputs["Base Color"].default_value = lin
    return mat


def make_acrylic_glass_mat(name):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    # Neutral smoky-clear acrylic tint so dark specular reflections appear at edges while interior stays vivid & sharp
    col = srgb_hex_to_linear("#3A464D")
    mat.diffuse_color = (col[0], col[1], col[2], 0.09)
    if hasattr(mat, "surface_render_method"):
        mat.surface_render_method = "BLENDED"
    mat.use_backface_culling = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = col
        bsdf.inputs["Roughness"].default_value = 0.10
        bsdf.inputs["Alpha"].default_value = 0.09
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.30
    return mat


def create_materials(texs):
    return {
        "cardboard": make_tex_mat("Mat_Mill_Cardboard", texs["kraft"], "#F5E7D6", roughness=0.90),
        "cardboard_dark": make_tex_mat("Mat_Mill_CardboardDark", texs["kraft"], "#C4A684", roughness=0.92),
        "flute": make_tex_mat("Mat_Mill_CorrugatedEdge", texs["flute"], "#EAD6BE", roughness=0.92),
        "wood_scaffold": make_tex_mat("Mat_Mill_WoodScaffold", texs["kraft"], "#BC9A74", roughness=0.92),
        "glass": make_acrylic_glass_mat("Mat_Mill_AcrylicGlass"),
        "chain_metal": make_solid_mat("Mat_Mill_ChainMetal", "#4D3B2C", roughness=0.65),
        "chevron": make_tex_mat("Mat_Mill_Chevron", texs["chevron"], "#FFFFFF", roughness=0.88),
        "red_bot": make_tex_mat("Mat_Mill_RedBotanical", texs["red_bot"], "#FFFFFF", roughness=0.88),
        "spiral_orange": make_tex_mat("Mat_Mill_SpiralOrange", texs["spiral_orange"], "#FFFFFF", roughness=0.88),
        "spiral_green": make_tex_mat("Mat_Mill_SpiralGreen", texs["spiral_green"], "#FFFFFF", roughness=0.88),
        "leaf_olive": make_solid_mat("Mat_Mill_LeafOlive", "#557A3E", roughness=0.88),
        "leaf_sage": make_solid_mat("Mat_Mill_LeafSage", "#7AA154", roughness=0.88),
        "leaf_yellow": make_solid_mat("Mat_Mill_LeafYellow", "#DEB03D", roughness=0.88),
        "leaf_orange": make_solid_mat("Mat_Mill_LeafOrange", "#C86432", roughness=0.88),
        "star_yellow": make_solid_mat("Mat_Mill_StarYellow", "#EAC138", roughness=0.86),
        "star_blue": make_solid_mat("Mat_Mill_StarBlue", "#2E72B2", roughness=0.86),
        "patch_red": make_solid_mat("Mat_Mill_PatchRed", "#C83F36", roughness=0.88),
        "patch_blue": make_solid_mat("Mat_Mill_PatchBlue", "#2C6EB0", roughness=0.88),
        "patch_yellow": make_solid_mat("Mat_Mill_PatchYellow", "#E6BD3B", roughness=0.88),
        "wire_yellow": make_solid_mat("Mat_Mill_WireGuideYellow", "#F4D03F", roughness=0.60, emission_strength=0.55),
    }


def apply_box_uv_and_recalc(bm, uv_scale=0.65):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            co = loop.vert.co
            if az >= ax and az >= ay:
                u, v = co.x * uv_scale + 0.5, co.y * uv_scale + 0.5
            elif ay >= ax:
                u, v = co.x * uv_scale + 0.5, co.z * uv_scale + 0.5
            else:
                u, v = co.y * uv_scale + 0.5, co.z * uv_scale + 0.5
            loop[uv_layer].uv = (u, v)


def make_obj(name, bm, mats_list, parent, col, loc=(0, 0, 0), rot=(0, 0, 0), uv_scale=0.65, preserve_uv=False):
    if preserve_uv:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    else:
        apply_box_uv_and_recalc(bm, uv_scale=uv_scale)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    for m in mats_list:
        obj.data.materials.append(m)
    obj.parent = parent
    link_obj(obj, col)
    return obj


def add_box(name, size, loc, mat, parent, col, rot=(0, 0, 0), bevel=0.0, uv_scale=0.65):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
    return make_obj(name, bm, [mat], parent, col, loc=loc, rot=rot, uv_scale=uv_scale)


def add_cylinder_disc(name, radius, height, loc, mat_side, mat_cap, parent, col, segs=48):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=radius, radius2=radius, depth=height)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        if abs(f.normal.z) > 0.7:
            f.material_index = 1 if mat_cap is not None else 0
            for l in f.loops:
                l[uv_layer].uv = (l.vert.co.x * 0.4 + 0.5, l.vert.co.y * 0.4 + 0.5)
        else:
            f.material_index = 0
            for l in f.loops:
                ang = math.atan2(l.vert.co.y, l.vert.co.x)
                l[uv_layer].uv = ((ang / (2 * math.pi)) * 4.0, (l.vert.co.z / max(0.05, height)) + 0.5)
    mats = [mat_side] + ([mat_cap] if mat_cap is not None else [])
    return make_obj(name, bm, mats, parent, col, loc=loc, preserve_uv=True)


def build_fluted_arc_shell(
    name,
    r_out,
    r_in,
    z0,
    z1,
    theta_start,
    theta_end,
    n_flutes_full_circle,
    flute_amp,
    mat_wall,
    mat_flute_cap,
    parent,
    col,
    include_inner_wall=True,
):
    """Build sculpted vertically fluted corrugated cardboard cylinder wall (full 360 deg or open arc)."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()

    span = theta_end - theta_start
    is_full = abs(span - 2.0 * math.pi) < 1e-3
    steps = max(24, int(round((span / (2.0 * math.pi)) * n_flutes_full_circle * 4)))

    outer_bot, outer_top, inner_bot, inner_top = [], [], [], []
    pt_count = steps if is_full else (steps + 1)

    for i in range(pt_count):
        t = i / steps
        ang = theta_start + t * span
        flute_wave = math.cos(ang * n_flutes_full_circle) * flute_amp
        ro = r_out + flute_wave
        ri = r_in
        cx, cy = math.cos(ang), math.sin(ang)
        outer_bot.append(bm.verts.new((cx * ro, cy * ro, z0)))
        outer_top.append(bm.verts.new((cx * ro, cy * ro, z1)))
        inner_bot.append(bm.verts.new((cx * ri, cy * ri, z0)))
        inner_top.append(bm.verts.new((cx * ri, cy * ri, z1)))

    seg_count = steps
    for i in range(seg_count):
        j = (i + 1) % pt_count if is_full else (i + 1)
        # Exterior fluted vertical panel
        f_ext = bm.faces.new([outer_bot[i], outer_bot[j], outer_top[j], outer_top[i]])
        f_ext.material_index = 0
        # Top cap rim (corrugated cut edge!)
        f_top = bm.faces.new([outer_top[i], outer_top[j], inner_top[j], inner_top[i]])
        f_top.material_index = 1
        # Bottom cap rim
        f_bot = bm.faces.new([inner_bot[i], inner_bot[j], outer_bot[j], outer_bot[i]])
        f_bot.material_index = 1
        if include_inner_wall:
            f_int = bm.faces.new([inner_top[i], inner_top[j], inner_bot[j], inner_bot[i]])
            f_int.material_index = 0

    if not is_full:
        # Left & right vertical cut end-caps
        f_c0 = bm.faces.new([inner_bot[0], outer_bot[0], outer_top[0], inner_top[0]])
        f_c0.material_index = 1
        f_c1 = bm.faces.new([outer_bot[-1], inner_bot[-1], inner_top[-1], outer_top[-1]])
        f_c1.material_index = 1

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        for l in f.loops:
            co = l.vert.co
            ang = math.atan2(co.y, co.x)
            if f.material_index == 1:
                if abs(f.normal.z) > 0.6:
                    # Top circular corrugated rim: angular arc around U, radial thickness across V
                    radial = (math.hypot(co.x, co.y) - r_in) / max(0.05, r_out - r_in)
                    l[uv_layer].uv = (ang * r_out * 1.15, radial)
                else:
                    # Vertical cut edge
                    l[uv_layer].uv = (co.z * 1.4, (math.hypot(co.x, co.y) - r_in) / max(0.05, r_out - r_in))
            else:
                l[uv_layer].uv = ((ang / (2.0 * math.pi)) * 5.0, (co.z - z0) * 0.45)

    return make_obj(name, bm, [mat_wall, mat_flute_cap], parent, col, preserve_uv=True)


def build_beam_between(name, p0, p1, width, thickness, mat, parent, col):
    bm = bmesh.new()
    v0, v1 = Vector(p0), Vector(p1)
    dv = v1 - v0
    L = dv.length
    if L < 1e-4:
        return None
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(L, width, thickness), verts=bm.verts)
    rot = dv.normalized().to_track_quat("X", "Z").to_euler()
    return make_obj(name, bm, [mat], parent, col, loc=(v0 + v1) * 0.5, rot=rot, uv_scale=0.8)


def create_corrugated_gear(name, radius, thickness, num_teeth, tooth_depth, mats, parent, col, loc=(0, 0, 0), rot=(0, 0, 0), double_layer=False):
    """Build a crisp real-toothed papercraft gear centered at its exact local origin (0,0,0)."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()

    r_root = radius - tooth_depth * 0.5
    r_tip = radius + tooth_depth * 0.5
    r_hole = min(0.11, radius * 0.24)
    hz = thickness * 0.5

    pts = []
    for t in range(num_teeth):
        a0 = (2.0 * math.pi * t) / num_teeth
        step = (2.0 * math.pi) / num_teeth
        # Root -> rise -> tooth tip plateau -> fall
        pts.append((math.cos(a0 + step * 0.08) * r_root, math.sin(a0 + step * 0.08) * r_root))
        pts.append((math.cos(a0 + step * 0.24) * r_tip, math.sin(a0 + step * 0.24) * r_tip))
        pts.append((math.cos(a0 + step * 0.52) * r_tip, math.sin(a0 + step * 0.52) * r_tip))
        pts.append((math.cos(a0 + step * 0.68) * r_root, math.sin(a0 + step * 0.68) * r_root))

    n = len(pts)
    bot_v = [bm.verts.new((x, y, -hz)) for (x, y) in pts]
    top_v = [bm.verts.new((x, y, hz)) for (x, y) in pts]
    hole_b = [bm.verts.new((math.cos(2 * math.pi * i / 16) * r_hole, math.sin(2 * math.pi * i / 16) * r_hole, -hz)) for i in range(16)]
    hole_t = [bm.verts.new((math.cos(2 * math.pi * i / 16) * r_hole, math.sin(2 * math.pi * i / 16) * r_hole, hz)) for i in range(16)]

    # Top & bottom faces (craft cardboard surface)
    # Use clean triangle fan from inner hole to outer ring? Easier: build solid full caps with small raised hub disc!
    bm.faces.new(list(reversed(bot_v))).material_index = 0
    bm.faces.new(top_v).material_index = 0
    # Outer toothed rim faces (corrugated flute texture!)
    for i in range(n):
        j = (i + 1) % n
        f_rim = bm.faces.new([bot_v[i], bot_v[j], top_v[j], top_v[i]])
        f_rim.material_index = 1

    # Remove unused hole verts so mesh stays super clean
    for v in hole_b + hole_t:
        bm.verts.remove(v)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    arc_accum = 0.0
    for f in bm.faces:
        if f.material_index == 1:
            for l in f.loops:
                ang = math.atan2(l.vert.co.y, l.vert.co.x)
                v_coord = (l.vert.co.z + hz) / max(0.05, thickness)
                if double_layer:
                    v_coord *= 2.0
                l[uv_layer].uv = (ang * radius * 1.4, v_coord)
        else:
            for l in f.loops:
                l[uv_layer].uv = (l.vert.co.x * 0.5 + 0.5, l.vert.co.y * 0.5 + 0.5)

    gear_obj = make_obj(name, bm, [mats["cardboard"], mats["flute"]], parent, col, loc=loc, rot=rot, preserve_uv=True)

    # Small raised center cardboard collar ring on gear face
    collar_r = min(0.24, radius * 0.42)
    collar = add_cylinder_disc(name + "_HubCollar", collar_r, thickness + 0.04, (0, 0, 0), mats["flute"], mats["cardboard_dark"], gear_obj, col, segs=20)
    return gear_obj


def build_craft_star(name, outer_r, inner_r, thick, mat, parent, col, loc, rot):
    bm = bmesh.new()
    pts = []
    for i in range(10):
        ang = (math.pi * 0.5) + i * (math.pi / 5.0)
        r = outer_r if i % 2 == 0 else inner_r
        pts.append((math.cos(ang) * r, math.sin(ang) * r))
    hy = thick * 0.5
    f_v = [bm.verts.new((x, -hy, z)) for (x, z) in pts]
    b_v = [bm.verts.new((x, hy, z)) for (x, z) in pts]
    bm.faces.new(f_v)
    bm.faces.new(list(reversed(b_v)))
    for i in range(10):
        j = (i + 1) % 10
        bm.faces.new([f_v[i], b_v[i], b_v[j], f_v[j]])
    return make_obj(name, bm, [mat], parent, col, loc=loc, rot=rot, uv_scale=1.2)


def build_craft_leaf(name, length, width, thick, mat, parent, col, loc, rot):
    bm = bmesh.new()
    profile = [
        (0.0, 0.0),
        (width * 0.45, length * 0.30),
        (width * 0.50, length * 0.62),
        (width * 0.22, length * 0.86),
        (0.0, length),
        (-width * 0.22, length * 0.86),
        (-width * 0.50, length * 0.62),
        (-width * 0.45, length * 0.30),
    ]
    hy = thick * 0.5
    fv = [bm.verts.new((x, -hy, z)) for (x, z) in profile]
    bv = [bm.verts.new((x, hy, z)) for (x, z) in profile]
    bm.faces.new(fv)
    bm.faces.new(list(reversed(bv)))
    n = len(profile)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([fv[i], bv[i], bv[j], fv[j]])
    return make_obj(name, bm, [mat], parent, col, loc=loc, rot=rot, uv_scale=1.2)


def build_curved_patch_strip(name, radius, z0, z1, a0, a1, thickness, mat, parent, col):
    """Curved craft-paper banner/collage patch hugging outer cylindrical wall cleanly."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()
    segs = max(8, int(abs(a1 - a0) * 10))
    ro = radius + thickness
    ri = radius

    ob, ot, ib, it = [], [], [], []
    for i in range(segs + 1):
        t = i / segs
        ang = a0 + t * (a1 - a0)
        # Subtle torn wavy edge at top/bottom for genuine collage craft look!
        wav_t = math.sin(t * math.pi * 5.0) * 0.018
        wav_b = math.cos(t * math.pi * 4.0) * 0.015
        cx, cy = math.cos(ang), math.sin(ang)
        ob.append(bm.verts.new((cx * ro, cy * ro, z0 + wav_b)))
        ot.append(bm.verts.new((cx * ro, cy * ro, z1 + wav_t)))
        ib.append(bm.verts.new((cx * ri, cy * ri, z0 + wav_b)))
        it.append(bm.verts.new((cx * ri, cy * ri, z1 + wav_t)))

    for i in range(segs):
        j = i + 1
        f_ext = bm.faces.new([ob[i], ob[j], ot[j], ot[i]])
        bm.faces.new([ot[i], ot[j], it[j], it[i]])
        bm.faces.new([ib[i], ib[j], ob[j], ob[i]])
        bm.faces.new([it[i], it[j], ib[j], ib[i]])
    bm.faces.new([ib[0], ob[0], ot[0], it[0]])
    bm.faces.new([ob[-1], ib[-1], it[-1], ot[-1]])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        for l in f.loops:
            co = l.vert.co
            ang = math.atan2(co.y, co.x)
            u = (ang - a0) / max(1e-4, a1 - a0)
            v = (co.z - z0) / max(1e-4, z1 - z0)
            l[uv_layer].uv = (u, v)

    return make_obj(name, bm, [mat], parent, col, preserve_uv=True)


def build_oval_chain_link(name, link_len, link_w, wire_r, mat, parent, col, loc, rot=(0, 0, 0)):
    """Tiny extruded oval link for pulley side chains."""
    bm = bmesh.new()
    segs = 10
    ring = []
    for i in range(segs):
        t = (2.0 * math.pi * i) / segs
        px = math.cos(t) * (link_w * 0.5)
        pz = math.sin(t) * (link_len * 0.5)
        ring.append(Vector((px, 0.0, pz)))

    prev_pts = None
    tube_rings = []
    for i in range(segs):
        p_curr = ring[i]
        p_next = ring[(i + 1) % segs]
        tang = (p_next - ring[i - 1]).normalized()
        normal = tang.cross(Vector((0, 1, 0))).normalized()
        binorm = Vector((0, 1, 0))
        sub = []
        for s in range(6):
            sa = (2.0 * math.pi * s) / 6
            sub.append(bm.verts.new(p_curr + normal * (math.cos(sa) * wire_r) + binorm * (math.sin(sa) * wire_r)))
        tube_rings.append(sub)

    for i in range(segs):
        j = (i + 1) % segs
        for s in range(6):
            ns = (s + 1) % 6
            bm.faces.new([tube_rings[i][s], tube_rings[j][s], tube_rings[j][ns], tube_rings[i][ns]])

    return make_obj(name, bm, [mat], parent, col, loc=loc, rot=rot, uv_scale=2.0)


def build_windmill_tower():
    clear_scene()
    texs = load_or_generate_textures()
    mats = create_materials(texs)

    col_wire = ensure_collection("01_Wireframe_Guide")
    col_found = ensure_collection("01b_Foundation_Deck")
    col_scaf = ensure_collection("02_Scaffolding_And_Crates")
    col_shell = ensure_collection("03_Stage1_TowerShell")
    col_gears = ensure_collection("04_Stage2_GearsMechanism")
    col_stage2 = ensure_collection("05_Stage2_Rotor_Pulleys_And_Decor")

    root = bpy.data.objects.new("WindmillTower_Root", None)
    root.empty_display_type = "PLAIN_AXES"
    root.empty_display_size = 1.0
    link_obj(root, bpy.context.scene.collection)

    # =========================================================================
    # CORE DIMENSIONS
    # =========================================================================
    r_base = 1.65
    r_mid_out = 1.48
    r_mid_in = 1.30
    r_crown_out = 1.68
    r_crown_in = 1.46
    z_floor = 0.12
    z_base_top = 1.42
    z_shaft_top = 4.38
    z_crown_top = 5.20
    z_roof_deck = 4.84
    n_flutes = 40
    flute_amp = 0.040

    # Cutout angle centered at Front (-Y = -90 deg): from -152.5 deg to -27.5 deg
    ang_cut_left = math.radians(-152.5)
    ang_cut_right = math.radians(-27.5)
    ang_wall_start = ang_cut_right
    ang_wall_end = ang_cut_left + 2.0 * math.pi  # ~207.5 deg

    # =========================================================================
    # 1. FOUNDATION & DASHED CYLINDER WIREFRAME
    # =========================================================================
    add_cylinder_disc(
        "Tower_Foundation_Deck",
        radius=2.05,
        height=z_floor,
        loc=(0.0, 0.0, z_floor * 0.5),
        mat_side=mats["flute"],
        mat_cap=mats["cardboard"],
        parent=root,
        col=col_found,
        segs=48,
    )
    # Blueprint Radius Marker line r on the foundation (kept strictly inside lower drum R=1.65 so Stage 1 covers it cleanly)
    add_box(
        "Foundation_RadiusLine",
        (r_base - 0.14, 0.12, 0.025),
        ((r_base - 0.14) * 0.5, -0.35, z_floor + 0.015),
        mats["wire_yellow"],
        root,
        col_found,
        rot=(0.0, 0.0, math.radians(-18)),
    )

    wire_root = bpy.data.objects.new("Wireframe_DashedOutline", None)
    wire_root.parent = root
    link_obj(wire_root, col_wire)

    wire_segs = 20
    for z_ring, tag in [(z_floor + 0.04, "Bot"), (z_crown_top, "Top")]:
        for i in range(wire_segs):
            if i % 2 != 0:
                continue
            a0 = (2.0 * math.pi * i) / wire_segs
            a1 = (2.0 * math.pi * (i + 1)) / wire_segs
            p0 = (math.cos(a0) * r_base, math.sin(a0) * r_base, z_ring)
            p1 = (math.cos(a1) * r_base, math.sin(a1) * r_base, z_ring)
            build_beam_between(f"Wire_Ring_{tag}_{i}", p0, p1, 0.055, 0.055, mats["wire_yellow"], wire_root, col_wire)

    for v_i in range(6):
        va = (2.0 * math.pi * v_i) / 6.0
        px, py = math.cos(va) * r_base, math.sin(va) * r_base
        for d in range(7):
            z_a = z_floor + 0.15 + d * 0.72
            z_b = min(z_crown_top, z_a + 0.42)
            build_beam_between(f"Wire_Vert_{v_i}_{d}", (px, py, z_a), (px, py, z_b), 0.055, 0.055, mats["wire_yellow"], wire_root, col_wire)

    # =========================================================================
    # 2. WOODEN SCAFFOLDING & CRATES (Rear-Right, Clear of Pulleys!)
    # =========================================================================
    scaf_root = bpy.data.objects.new("Tower_Scaffolding_Root", None)
    scaf_root.parent = root
    link_obj(scaf_root, col_scaf)

    # Polygonal corrugated cardboard work pad next to base drum (matches Image 1 & 2, cleanly clear of right pulley at Y=-0.34!)
    bm_pad = bmesh.new()
    pad_pts = [
        (1.65, 0.25),
        (2.55, 0.18),
        (4.75, 0.42),
        (4.75, 1.85),
        (1.90, 1.98),
        (1.45, 1.15),
    ]
    pb = [bm_pad.verts.new((x, y, 0.0)) for (x, y) in pad_pts]
    pt = [bm_pad.verts.new((x, y, z_floor)) for (x, y) in pad_pts]
    bm_pad.faces.new(list(reversed(pb))).material_index = 0
    bm_pad.faces.new(pt).material_index = 0
    for i in range(len(pad_pts)):
        j = (i + 1) % len(pad_pts)
        bm_pad.faces.new([pb[i], pb[j], pt[j], pt[i]]).material_index = 1
    make_obj("Scaffold_GroundPad", bm_pad, [mats["cardboard"], mats["flute"]], scaf_root, col_scaf, uv_scale=0.55)

    # Scaffolding frame footprint: X in [2.25 .. 3.35], Y in [0.58 .. 1.64], Z in [0.10 .. 4.15] (clean gap from pulley at X=1.98, Y=-0.34!)
    sx0, sx1 = 2.25, 3.35
    sy0, sy1 = 0.58, 1.64
    sz0, sz_top = z_floor, 4.12
    post_h = sz_top - sz0
    corners_xy = [(sx0, sy0), (sx1, sy0), (sx1, sy1), (sx0, sy1)]

    for ci, (cx, cy) in enumerate(corners_xy):
        add_box(f"Scaffold_Post_{ci}", (0.10, 0.10, post_h), (cx, cy, sz0 + post_h * 0.5), mats["wood_scaffold"], scaf_root, col_scaf)

    tier_z = [sz0 + 0.15, 1.42, 2.75, sz_top - 0.08]
    for tz_i, tz in enumerate(tier_z):
        for ci in range(4):
            cj = (ci + 1) % 4
            p0 = (corners_xy[ci][0], corners_xy[ci][1], tz)
            p1 = (corners_xy[cj][0], corners_xy[cj][1], tz)
            build_beam_between(f"Scaffold_Rail_T{tz_i}_S{ci}", p0, p1, 0.08, 0.08, mats["wood_scaffold"], scaf_root, col_scaf)

    # Diagonal X cross-braces on every tier and every face
    for t_i in range(len(tier_z) - 1):
        za, zb = tier_z[t_i], tier_z[t_i + 1]
        for ci in range(4):
            cj = (ci + 1) % 4
            ax, ay = corners_xy[ci]
            bx, by = corners_xy[cj]
            build_beam_between(f"Scaffold_X1_T{t_i}_S{ci}", (ax, ay, za), (bx, by, zb), 0.06, 0.06, mats["wood_scaffold"], scaf_root, col_scaf)
            if t_i > 0 or ci != 1:
                build_beam_between(f"Scaffold_X2_T{t_i}_S{ci}", (bx, by, za), (ax, ay, zb), 0.06, 0.06, mats["wood_scaffold"], scaf_root, col_scaf)

    # Slatted wooden top deck on scaffolding
    for p_i in range(5):
        px = sx0 + 0.08 + p_i * ((sx1 - sx0 - 0.16) / 4.0)
        add_box(f"Scaffold_TopPlank_{p_i}", (0.17, (sy1 - sy0) + 0.14, 0.055), (px, (sy0 + sy1) * 0.5, sz_top), mats["cardboard"], scaf_root, col_scaf)

    # 2 Cardboard crates on extended ground pad beside scaffolding (Images 1 & 2)
    def add_scaffold_crate(cname, loc, sz, rot_z=0.0):
        cr = bpy.data.objects.new(cname, None)
        cr.parent = scaf_root
        cr.location = loc
        cr.rotation_euler = (0.0, 0.0, rot_z)
        link_obj(cr, col_scaf)
        w, d, h = sz
        add_box(cname + "_Body", (w, d, h * 0.80), (0, 0, h * 0.40), mats["cardboard_dark"], cr, col_scaf)
        add_box(cname + "_Lid", (w + 0.06, d + 0.06, h * 0.22), (0, 0, h * 0.89), mats["cardboard"], cr, col_scaf)
        add_box(cname + "_TagFront", (w * 0.24, 0.04, h * 0.22), (0, -d * 0.5 - 0.02, h * 0.62), mats["cardboard"], cr, col_scaf)
        return cr

    add_scaffold_crate("Scaffold_Crate_01", (3.72, 1.32, z_floor), (0.76, 0.72, 0.68), rot_z=math.radians(6))
    add_scaffold_crate("Scaffold_Crate_02", (4.18, 0.68, z_floor), (0.68, 0.64, 0.52), rot_z=math.radians(-4))

    # =========================================================================
    # 3. STAGE 1 (LUAS PERMUKAAN): FLUTED CYLINDER SHELL + CLEAR WINDOW + DOOR
    # =========================================================================
    shell_root = bpy.data.objects.new("Tower_Stage1_ShellRoot", None)
    shell_root.parent = root
    link_obj(shell_root, col_shell)

    # Lower Fluted Base Drum (Z: 0.12 .. 1.42 m)
    build_fluted_arc_shell(
        "Tower_Shell_LowerBase",
        r_out=r_base,
        r_in=r_mid_in,
        z0=z_floor,
        z1=z_base_top,
        theta_start=0.0,
        theta_end=2.0 * math.pi,
        n_flutes_full_circle=n_flutes,
        flute_amp=flute_amp,
        mat_wall=mats["cardboard"],
        mat_flute_cap=mats["flute"],
        parent=shell_root,
        col=col_shell,
    )
    # Interior tower floor disc at bottom of window opening (Z = 1.40 .. 1.44)
    add_cylinder_disc(
        "Tower_InteriorFloorDisc",
        radius=r_mid_in + 0.06,
        height=0.06,
        loc=(0.0, 0.0, z_base_top - 0.01),
        mat_side=mats["flute"],
        mat_cap=mats["cardboard_dark"],
        parent=shell_root,
        col=col_shell,
        segs=48,
    )

    # Arched Front-Left Papercraft Door at ~-118 deg (Images 1-4)
    door_ang = math.radians(-118.0)
    door_pivot = bpy.data.objects.new("Tower_FrontDoor", None)
    door_pivot.parent = shell_root
    door_pivot.location = (math.cos(door_ang) * (r_base - 0.04), math.sin(door_ang) * (r_base - 0.04), z_floor)
    door_pivot.rotation_euler = (0.0, 0.0, door_ang + math.pi * 0.5)
    link_obj(door_pivot, col_shell)

    # Build arched doorway frame + vertical-plank recessed leaf in door_pivot local coords (-Y points outward!)
    bm_arch = bmesh.new()
    dw = 0.68
    dh_straight = 0.56
    arch_r = dw * 0.5
    inner_arch_r = arch_r - 0.11
    door_depth = 0.34
    arch_segs = 12
    out_pts, in_pts = [(-arch_r, 0.0)], [(-inner_arch_r, 0.0)]
    for i in range(arch_segs + 1):
        a = math.pi - (math.pi * i / arch_segs)
        out_pts.append((math.cos(a) * arch_r, dh_straight + math.sin(a) * arch_r))
        in_pts.append((math.cos(a) * inner_arch_r, dh_straight + math.sin(a) * inner_arch_r))
    out_pts.append((arch_r, 0.0))
    in_pts.append((inner_arch_r, 0.0))

    f_ov = [bm_arch.verts.new((x, -door_depth, z)) for (x, z) in out_pts]
    f_iv = [bm_arch.verts.new((x, -door_depth, z)) for (x, z) in in_pts]
    b_ov = [bm_arch.verts.new((x, 0.08, z)) for (x, z) in out_pts]
    b_iv = [bm_arch.verts.new((x, 0.08, z)) for (x, z) in in_pts]
    for i in range(len(out_pts) - 1):
        bm_arch.faces.new([f_iv[i], f_ov[i], f_ov[i + 1], f_iv[i + 1]]).material_index = 1
        bm_arch.faces.new([f_ov[i], b_ov[i], b_ov[i + 1], f_ov[i + 1]]).material_index = 0
        bm_arch.faces.new([b_iv[i], f_iv[i], f_iv[i + 1], b_iv[i + 1]]).material_index = 0
    make_obj("Tower_FrontDoor_ArchFrame", bm_arch, [mats["cardboard"], mats["flute"]], door_pivot, col_shell)

    # Arched inner wooden door panel with vertical plank grooves
    bm_leaf = bmesh.new()
    lf_pts = [(-inner_arch_r + 0.01, 0.0)]
    for i in range(arch_segs + 1):
        a = math.pi - (math.pi * i / arch_segs)
        lf_pts.append((math.cos(a) * (inner_arch_r + 0.01), dh_straight + math.sin(a) * (inner_arch_r + 0.01)))
    lf_pts.append((inner_arch_r - 0.01, 0.0))
    lf_f = [bm_leaf.verts.new((x, -door_depth + 0.14, z)) for (x, z) in lf_pts]
    lf_b = [bm_leaf.verts.new((x, 0.04, z)) for (x, z) in lf_pts]
    bm_leaf.faces.new(lf_f)
    bm_leaf.faces.new(list(reversed(lf_b)))
    for i in range(len(lf_pts)):
        j = (i + 1) % len(lf_pts)
        bm_leaf.faces.new([lf_f[i], lf_b[i], lf_b[j], lf_f[j]])
    make_obj("Tower_FrontDoor_Leaf", bm_leaf, [mats["cardboard_dark"]], door_pivot, col_shell)

    # Vertical plank battens on front of door leaf
    for sx in (-0.13, 0.0, 0.13):
        add_box(f"Tower_FrontDoor_Groove_{sx:.2f}", (0.025, 0.03, dh_straight + 0.10), (sx, -door_depth + 0.13, (dh_straight + 0.10) * 0.5), mats["flute"], door_pivot, col_shell)

    # Middle Fluted Shaft with 125 deg Panoramic Front Window Cutout (Z: 1.42 .. 4.38 m)
    build_fluted_arc_shell(
        "Tower_Shell_MidShaft",
        r_out=r_mid_out,
        r_in=r_mid_in,
        z0=z_base_top,
        z1=z_shaft_top,
        theta_start=ang_wall_start,
        theta_end=ang_wall_end,
        n_flutes_full_circle=n_flutes,
        flute_amp=flute_amp,
        mat_wall=mats["cardboard"],
        mat_flute_cap=mats["flute"],
        parent=shell_root,
        col=col_shell,
    )

    # Curved Double-Pane Cardboard Window Frame (Left stile, Off-center mullion at -122.5 deg, Right stile, Bottom/Top sill)
    win_mullion_ang = math.radians(-122.5)
    for tag, fang in [("LeftStile", ang_cut_left + 0.042), ("Mullion", win_mullion_ang), ("RightStile", ang_cut_right - 0.042)]:
        fx = math.cos(fang) * (r_mid_out - 0.065)
        fy = math.sin(fang) * (r_mid_out - 0.065)
        add_box(
            f"Tower_Window_{tag}",
            (0.08, 0.14, z_shaft_top - z_base_top - 0.08),
            (fx, fy, (z_base_top + z_shaft_top) * 0.5),
            mats["flute"] if tag == "Mullion" else mats["cardboard_dark"],
            shell_root,
            col_shell,
            rot=(0.0, 0.0, fang + math.pi * 0.5),
        )
    # Curved bottom sill & top header across window cutout
    for z_w, tag in [(z_base_top + 0.04, "BotSill"), (z_shaft_top - 0.04, "TopHeader")]:
        build_fluted_arc_shell(
            f"Tower_Window_{tag}",
            r_out=r_mid_out - 0.01,
            r_in=r_mid_in + 0.04,
            z0=z_w - 0.05,
            z1=z_w + 0.05,
            theta_start=ang_cut_left - 0.02,
            theta_end=ang_cut_right + 0.02,
            n_flutes_full_circle=n_flutes,
            flute_amp=0.0,
            mat_wall=mats["cardboard_dark"],
            mat_flute_cap=mats["flute"],
            parent=shell_root,
            col=col_shell,
        )

    # Crystal-clear Curved Acrylic Glass Window Panel (Z: 1.48 .. 4.30 m)
    build_fluted_arc_shell(
        "Tower_Shell_AcrylicWindow",
        r_out=1.425,
        r_in=1.402,
        z0=z_base_top + 0.06,
        z1=z_shaft_top - 0.06,
        theta_start=ang_cut_left + 0.015,
        theta_end=ang_cut_right - 0.015,
        n_flutes_full_circle=60,
        flute_amp=0.0,
        mat_wall=mats["glass"],
        mat_flute_cap=mats["glass"],
        parent=shell_root,
        col=col_shell,
    )

    # Upper Overhanging Fluted Parapet Crown (Z: 4.38 .. 5.20 m) & Recessed Roof Deck (Z = 4.84 m)
    build_fluted_arc_shell(
        "Tower_Shell_UpperCrown",
        r_out=r_crown_out,
        r_in=r_crown_in,
        z0=z_shaft_top,
        z1=z_crown_top,
        theta_start=0.0,
        theta_end=2.0 * math.pi,
        n_flutes_full_circle=n_flutes,
        flute_amp=flute_amp,
        mat_wall=mats["cardboard"],
        mat_flute_cap=mats["flute"],
        parent=shell_root,
        col=col_shell,
    )
    add_cylinder_disc(
        "Tower_RoofDeck_Slab",
        radius=r_crown_in + 0.04,
        height=0.08,
        loc=(0.0, 0.0, z_roof_deck - 0.04),
        mat_side=mats["flute"],
        mat_cap=mats["cardboard"],
        parent=shell_root,
        col=col_shell,
        segs=48,
    )

    # Small Stage-1 Central Cupola Housing on Roof Deck (Images 1 & 2 before rotor mounts!)
    cupola = bpy.data.objects.new("Tower_RoofCupola_Stage1", None)
    cupola.parent = shell_root
    cupola.location = (0.0, 0.0, z_roof_deck)
    link_obj(cupola, col_shell)
    add_cylinder_disc("Cupola_Plinth", 0.56, 0.08, (0, 0, 0.04), mats["flute"], mats["cardboard_dark"], cupola, col_shell, segs=24)
    add_box("Cupola_Body", (0.48, 0.64, 0.52), (0, 0, 0.34), mats["cardboard"], cupola, col_shell)
    bm_ctop = bmesh.new()
    bmesh.ops.create_cone(bm_ctop, cap_ends=True, cap_tris=False, segments=16, radius1=0.24, radius2=0.24, depth=0.64)
    bmesh.ops.rotate(bm_ctop, matrix=Matrix.Rotation(math.pi * 0.5, 3, "X"), verts=bm_ctop.verts)
    make_obj("Cupola_ArchTop", bm_ctop, [mats["cardboard"]], cupola, col_shell, loc=(0, 0, 0.60))
    add_box("Cupola_SlotWindow", (0.14, 0.05, 0.24), (0, -0.32, 0.42), mats["wood_scaffold"], cupola, col_shell)

    # =========================================================================
    # 4. STAGE 2 (VOLUME): INTERNAL CORRUGATED GEARS MECHANISM (IMAGE 5)
    # =========================================================================
    gears_root = bpy.data.objects.new("Tower_Gears_Root", None)
    gears_root.parent = root
    link_obj(gears_root, col_gears)

    # Square layered pedestal pad at bottom + central main vertical axle shaft + rear cage frame
    add_box("Gears_BasePedestal_Lower", (1.35, 1.35, 0.08), (0, 0, z_base_top + 0.06), mats["flute"], gears_root, col_gears)
    add_box("Gears_BasePedestal_Upper", (1.22, 1.22, 0.05), (0, 0, z_base_top + 0.12), mats["cardboard"], gears_root, col_gears)
    add_cylinder_disc("Gears_MainCenterAxle", 0.085, 3.25, (0.0, 0.0, z_base_top + 1.66), mats["cardboard_dark"], mats["cardboard"], gears_root, col_gears, segs=18)

    # Rear & side gear-support cage posts & horizontal frame plates (Image 5 Side/Back view)
    for px in (-0.64, 0.64):
        for py in (0.18, 0.86):
            add_cylinder_disc(f"Gears_CagePost_{px:.1f}_{py:.1f}", 0.065, 2.55, (px, py, z_base_top + 1.32), mats["cardboard_dark"], mats["cardboard"], gears_root, col_gears, segs=14)
    add_box("Gears_CageBracket_Bot", (1.42, 0.82, 0.07), (0.0, 0.52, z_base_top + 0.45), mats["flute"], gears_root, col_gears)
    add_box("Gears_CageBracket_Top", (1.42, 0.82, 0.07), (0.0, 0.52, z_base_top + 2.45), mats["flute"], gears_root, col_gears)

    # 5 Horizontal Stacked Corrugated Gears along Center Axle (each pivoted at its hub!)
    create_corrugated_gear("Gear_Horiz_01_Bottom", radius=1.08, thickness=0.22, num_teeth=24, tooth_depth=0.14, mats=mats, parent=gears_root, col=col_gears, loc=(0.0, 0.0, 1.72), double_layer=True)
    create_corrugated_gear("Gear_Horiz_02_MidLow", radius=0.52, thickness=0.14, num_teeth=14, tooth_depth=0.11, mats=mats, parent=gears_root, col=col_gears, loc=(0.0, 0.0, 2.22))
    create_corrugated_gear("Gear_Horiz_03_MidHigh", radius=0.60, thickness=0.15, num_teeth=16, tooth_depth=0.11, mats=mats, parent=gears_root, col=col_gears, loc=(0.0, 0.0, 2.74))
    create_corrugated_gear("Gear_Horiz_04_Upper", radius=0.98, thickness=0.20, num_teeth=22, tooth_depth=0.13, mats=mats, parent=gears_root, col=col_gears, loc=(0.0, 0.0, 3.34), double_layer=True)
    create_corrugated_gear("Gear_Horiz_05_Top", radius=0.86, thickness=0.18, num_teeth=20, tooth_depth=0.12, mats=mats, parent=gears_root, col=col_gears, loc=(0.0, 0.0, 3.92), double_layer=True)

    # 3 Vertical Interlocking Spur Gears mounted inside cage/pedestal (matching Image 5)
    create_corrugated_gear("Gear_Vert_01_BigBack", radius=0.78, thickness=0.18, num_teeth=18, tooth_depth=0.12, mats=mats, parent=gears_root, col=col_gears, loc=(0.0, 0.54, 2.68), rot=(math.pi * 0.5, 0.0, 0.0))
    create_corrugated_gear("Gear_Vert_02_SmallFrontL", radius=0.36, thickness=0.11, num_teeth=12, tooth_depth=0.09, mats=mats, parent=gears_root, col=col_gears, loc=(-0.58, -0.34, 2.16), rot=(0.0, math.pi * 0.5, 0.0))
    create_corrugated_gear("Gear_Vert_03_SmallFrontR", radius=0.32, thickness=0.11, num_teeth=10, tooth_depth=0.09, mats=mats, parent=gears_root, col=col_gears, loc=(0.56, -0.30, 2.08), rot=(0.0, math.pi * 0.5, 0.0))
    # Pedestal brackets under vertical front gears
    add_box("Gear_Mount_FrontL", (0.14, 0.14, 0.62), (-0.58, -0.34, 1.82), mats["cardboard_dark"], gears_root, col_gears)
    add_box("Gear_Mount_FrontR", (0.14, 0.14, 0.54), (0.56, -0.30, 1.78), mats["cardboard_dark"], gears_root, col_gears)

    # =========================================================================
    # 5. STAGE 2 CLIMAX: NACELLE, 4-BLADE ROTOR, SIDE PULLEYS & FESTIVE DECOR
    # =========================================================================
    stage2_root = bpy.data.objects.new("Tower_Stage2_ActivatedRoot", None)
    stage2_root.parent = root
    link_obj(stage2_root, col_stage2)

    # 5A. Chamfered Octagonal Gearbox Nacelle on Roof Deck (Images 3 & 4)
    nacelle = bpy.data.objects.new("Tower_RotorNacelle", None)
    nacelle.parent = stage2_root
    nacelle.location = (0.0, -0.42, z_roof_deck)
    link_obj(nacelle, col_stage2)

    bm_nac = bmesh.new()
    # Chamfered house-like octagonal gearbox profile in XZ, extruded from rear (+0.85) to front (-1.08)
    nw, nh = 0.52, 0.92
    n_prof = [(-nw, 0.0), (nw, 0.0), (nw, 0.62), (0.28, nh), (-0.28, nh), (-nw, 0.62)]
    nf = [bm_nac.verts.new((x, -1.08, z)) for (x, z) in n_prof]
    nb = [bm_nac.verts.new((x, 0.88, z)) for (x, z) in n_prof]
    bm_nac.faces.new(nf).material_index = 1
    bm_nac.faces.new(list(reversed(nb))).material_index = 1
    for i in range(len(n_prof)):
        j = (i + 1) % len(n_prof)
        bm_nac.faces.new([nf[i], nb[i], nb[j], nf[j]]).material_index = 0
    make_obj("Nacelle_Body", bm_nac, [mats["cardboard"], mats["flute"]], nacelle, col_stage2, uv_scale=0.65)
    add_box("Nacelle_FrontCollar", (0.86, 0.14, 0.78), (0.0, -1.14, 0.44), mats["flute"], nacelle, col_stage2)

    # 5B. 4-Blade Windmill Rotor Hub (Origin EXACTLY at front horizontal shaft (0, -1.78, 5.28)!)
    rotor_hub = bpy.data.objects.new("Tower_WindmillRotor_Hub", None)
    rotor_hub.parent = stage2_root
    rotor_hub.location = (0.0, -1.78, z_roof_deck + 0.44)
    link_obj(rotor_hub, col_stage2)

    # Horizontal axle into nacelle + stepped corrugated hub discs + pin
    bm_ax = bmesh.new()
    bmesh.ops.create_cone(bm_ax, cap_ends=True, cap_tris=False, segments=20, radius1=0.14, radius2=0.14, depth=0.65)
    bmesh.ops.rotate(bm_ax, matrix=Matrix.Rotation(math.pi * 0.5, 3, "X"), verts=bm_ax.verts)
    make_obj("Rotor_AxleShaft", bm_ax, [mats["flute"]], rotor_hub, col_stage2, loc=(0, 0.25, 0))

    for h_i, (hr, hy, hm) in enumerate([(0.32, -0.02, mats["flute"]), (0.24, -0.09, mats["cardboard"]), (0.14, -0.15, mats["cardboard_dark"])]):
        bm_hd = bmesh.new()
        bmesh.ops.create_cone(bm_hd, cap_ends=True, cap_tris=False, segments=24, radius1=hr, radius2=hr, depth=0.07)
        bmesh.ops.rotate(bm_hd, matrix=Matrix.Rotation(math.pi * 0.5, 3, "X"), verts=bm_hd.verts)
        make_obj(f"Rotor_HubDisc_{h_i}", bm_hd, [hm], rotor_hub, col_stage2, loc=(0, hy, 0))

    # 4 Rectangular Papercraft Propeller Blades at 45, 135, 225, 315 deg
    for b_idx in range(4):
        ang = math.radians(45.0 + b_idx * 90.0)
        blade_pivot = bpy.data.objects.new(f"Rotor_Blade_{b_idx}", None)
        blade_pivot.parent = rotor_hub
        blade_pivot.location = (0.0, -0.06, 0.0)
        blade_pivot.rotation_euler = (0.0, ang, 0.0)
        link_obj(blade_pivot, col_stage2)

        # Pure rectangular sail blade along local +Z (uniform width 2 * w_rect from r0 to r1)
        bm_bl = bmesh.new()
        r0, r1 = 0.38, 2.06
        w_rect = 0.32
        bt = 0.032
        b_pts = [(-w_rect, r0), (w_rect, r0), (w_rect, r1), (-w_rect, r1)]
        bf = [bm_bl.verts.new((x, -bt, z)) for (x, z) in b_pts]
        bb = [bm_bl.verts.new((x, bt, z)) for (x, z) in b_pts]
        bm_bl.faces.new(bf).material_index = 0
        bm_bl.faces.new(list(reversed(bb))).material_index = 0
        for i in range(4):
            j = (i + 1) % 4
            bm_bl.faces.new([bf[i], bb[i], bb[j], bf[j]]).material_index = 1
        make_obj(f"Rotor_BladePanel_{b_idx}", bm_bl, [mats["cardboard"], mats["flute"]], blade_pivot, col_stage2, uv_scale=0.75)

        # Connecting spar from hub center + full spine rib + 2 rectangular frame battens
        add_box(f"Rotor_BladeRib_{b_idx}", (0.075, 0.088, r1 - 0.12), (0.0, 0.0, 0.14 + (r1 - 0.12) * 0.5), mats["cardboard_dark"], blade_pivot, col_stage2)
        for bat_i, bz in enumerate((r0 + 0.04, 0.5 * (r0 + r1), r1 - 0.04)):
            add_box(f"Rotor_BladeBatten_{b_idx}_{bat_i}", (w_rect * 2.0 + 0.03, 0.082, 0.055), (0.0, 0.0, bz), mats["cardboard_dark"], blade_pivot, col_stage2)

    # 5C. Left & Right Hanging Pulleys & Interlocking Chains (Images 3 & 4)
    pulleys_root = bpy.data.objects.new("Tower_SidePulleys_Root", None)
    pulleys_root.parent = stage2_root
    link_obj(pulleys_root, col_stage2)

    for tag, side in [("L", -1.0), ("R", 1.0)]:
        py = -0.34
        # Upper cantilevered arm bracket at Z = 3.94 m
        add_box(f"Pulley_ArmTop_{tag}", (0.76, 0.11, 0.11), (side * 1.78, py, 3.96), mats["flute"], pulleys_root, col_stage2)
        add_box(f"Pulley_ArmBrace_{tag}", (0.58, 0.09, 0.09), (side * 1.62, py, 3.74), mats["cardboard_dark"], pulleys_root, col_stage2, rot=(0.0, side * math.radians(-38), 0.0))

        # Top grooved pulley wheel + hanging hook
        bm_pt = bmesh.new()
        bmesh.ops.create_cone(bm_pt, cap_ends=True, cap_tris=False, segments=20, radius1=0.22, radius2=0.22, depth=0.14)
        bmesh.ops.rotate(bm_pt, matrix=Matrix.Rotation(math.pi * 0.5, 3, "X"), verts=bm_pt.verts)
        make_obj(f"Pulley_WheelTop_{tag}", bm_pt, [mats["cardboard"]], pulleys_root, col_stage2, loc=(side * 1.98, py, 3.70))

        # Lower peg axle from drum + bottom pulley wheel + counterweight tear tab at Z = 1.60 m
        add_box(f"Pulley_ArmBot_{tag}", (0.56, 0.11, 0.12), (side * 1.76, py, 1.62), mats["cardboard_dark"], pulleys_root, col_stage2)
        bm_pb = bmesh.new()
        bmesh.ops.create_cone(bm_pb, cap_ends=True, cap_tris=False, segments=20, radius1=0.20, radius2=0.20, depth=0.14)
        bmesh.ops.rotate(bm_pb, matrix=Matrix.Rotation(math.pi * 0.5, 3, "X"), verts=bm_pb.verts)
        make_obj(f"Pulley_WheelBot_{tag}", bm_pb, [mats["cardboard"]], pulleys_root, col_stage2, loc=(side * 1.98, py, 1.62))
        add_box(f"Pulley_BotAnchor_{tag}", (0.09, 0.10, 0.28), (side * 1.98, py, 1.38), mats["cardboard_dark"], pulleys_root, col_stage2)

        # Two vertical chains of alternating metal links between Z=1.78 and Z=3.54
        z_start, z_end = 1.76, 3.56
        n_links = 17
        for col_off_x in (-0.13, 0.13):
            for l_i in range(n_links):
                lz = z_start + (l_i + 0.5) * ((z_end - z_start) / n_links)
                lrot = (0.0, 0.0, math.pi * 0.5 if l_i % 2 == 1 else 0.0)
                build_oval_chain_link(
                    f"Chain_{tag}_{col_off_x:+.2f}_{l_i:02d}",
                    link_len=0.135,
                    link_w=0.068,
                    wire_r=0.014,
                    mat=mats["chain_metal"],
                    parent=pulleys_root,
                    col=col_stage2,
                    loc=(side * 1.98 + col_off_x, py, lz),
                    rot=lrot,
                )

    # 5D. Festive Papercraft Collage Patches & Base Botanical Leaves (Images 3 & 4)
    decor_root = bpy.data.objects.new("Tower_FestiveDecor_Root", None)
    decor_root.parent = stage2_root
    link_obj(decor_root, col_stage2)

    # Torn Collage Strips hugging Upper Crown (R = 1.715, Z: 4.55 .. 5.05)
    crown_strips = [
        ("Crown_BlueL", 4.55, 5.02, math.radians(-148), math.radians(-105), mats["patch_blue"]),
        ("Crown_ChevronFront", 4.44, 4.78, math.radians(-102), math.radians(-58), mats["chevron"]),
        ("Crown_RedBotFrontR", 4.52, 5.00, math.radians(-48), math.radians(-5), mats["red_bot"]),
        ("Crown_BlueRight", 4.58, 5.00, math.radians(5), math.radians(48), mats["patch_blue"]),
        ("Crown_ChevronBack", 4.50, 4.92, math.radians(58), math.radians(128), mats["chevron"]),
        ("Crown_RedBotBackL", 4.54, 4.98, math.radians(136), math.radians(196), mats["red_bot"]),
    ]
    for cname, z0, z1, a0, a1, cmat in crown_strips:
        build_curved_patch_strip(cname, r_crown_out + 0.032, z0, z1, a0, a1, 0.03, cmat, decor_root, col_stage2)

    # Decorative strips under window sill & back lower collar
    build_curved_patch_strip("MidSill_RedZigzag", r_base + 0.035, 1.30, 1.56, math.radians(-88), math.radians(-38), 0.03, mats["red_bot"], decor_root, col_stage2)
    build_curved_patch_strip("Base_ChevronBand", r_base + 0.035, 0.88, 1.15, math.radians(-42), math.radians(-8), 0.025, mats["chevron"], decor_root, col_stage2)

    # Mid-Shaft Playful Stars, Spiral Discs & Colored Patches (R = 1.515, tangential cleanly to shaft wall!)
    def place_wall_ornament(ang_deg, z_pos, r_wall, build_fn):
        rad = math.radians(ang_deg)
        loc = (math.cos(rad) * r_wall, math.sin(rad) * r_wall, z_pos)
        rot = (0.0, 0.0, rad + math.pi * 0.5)
        build_fn(loc, rot)

    r_dec = r_mid_out + 0.042
    # Front upper stars & orange spiral above window (Image 3)
    place_wall_ornament(-106, 4.18, r_dec, lambda l, r: build_craft_star("Decor_StarBlue_Top", 0.14, 0.06, 0.03, mats["star_blue"], decor_root, col_stage2, l, r))
    place_wall_ornament(-92, 4.14, r_dec, lambda l, r: build_craft_star("Decor_StarYellow_Top", 0.16, 0.07, 0.03, mats["star_yellow"], decor_root, col_stage2, l, r))
    place_wall_ornament(-72, 4.12, r_dec, lambda l, r: add_cylinder_disc("Decor_SpiralFrontTop", 0.21, 0.035, l, mats["spiral_orange"], mats["spiral_orange"], decor_root, col_stage2, segs=20) if False else build_curved_patch_strip("Decor_SpiralFrontTop", r_mid_out + 0.03, 3.92, 4.30, math.radians(-80), math.radians(-62), 0.028, mats["spiral_orange"], decor_root, col_stage2))

    # Side & back playful patches, stars, spirals, chevron (Images 3 & 4)
    build_curved_patch_strip("Decor_SideYellowPatch", r_mid_out + 0.032, 3.25, 3.85, math.radians(-18), math.radians(8), 0.028, mats["patch_yellow"], decor_root, col_stage2)
    build_curved_patch_strip("Decor_SideBlueWave", r_mid_out + 0.034, 2.85, 3.38, math.radians(-20), math.radians(4), 0.030, mats["patch_blue"], decor_root, col_stage2)
    place_wall_ornament(-12, 2.45, r_dec, lambda l, r: build_craft_star("Decor_StarRed_Side", 0.13, 0.055, 0.03, mats["patch_red"], decor_root, col_stage2, l, r))

    # Back wall colorful collage patches & spirals (Image 4 Back & Left)
    build_curved_patch_strip("Decor_BackChevron", r_mid_out + 0.032, 3.45, 3.78, math.radians(45), math.radians(108), 0.028, mats["chevron"], decor_root, col_stage2)
    build_curved_patch_strip("Decor_BackSpiralG", r_mid_out + 0.032, 2.78, 3.25, math.radians(60), math.radians(85), 0.028, mats["spiral_green"], decor_root, col_stage2)
    build_curved_patch_strip("Decor_BackSpiralO", r_mid_out + 0.032, 2.40, 2.88, math.radians(92), math.radians(118), 0.028, mats["spiral_orange"], decor_root, col_stage2)
    build_curved_patch_strip("Decor_BackRedCollage", r_mid_out + 0.032, 1.50, 2.25, math.radians(52), math.radians(94), 0.028, mats["red_bot"], decor_root, col_stage2)
    build_curved_patch_strip("Decor_LeftYellowTall", r_mid_out + 0.032, 3.10, 4.10, math.radians(142), math.radians(172), 0.028, mats["patch_yellow"], decor_root, col_stage2)
    build_curved_patch_strip("Decor_LeftSpiralG", r_mid_out + 0.032, 2.55, 3.00, math.radians(176), math.radians(202), 0.028, mats["spiral_green"], decor_root, col_stage2)

    # Botanical Cut-Paper Leaves around Lower Base Drum (R = 1.69, Z: 0.16 .. 1.32)
    leaf_clusters = [
        (-86, 0.22, 0.56, 0.24, -18, mats["leaf_olive"]),
        (-74, 0.20, 0.64, 0.26, 12, mats["leaf_sage"]),
        (-62, 0.18, 0.54, 0.24, 24, mats["leaf_olive"]),
        (-48, 0.24, 0.60, 0.25, -12, mats["leaf_sage"]),
        (-34, 0.18, 0.52, 0.22, 18, mats["leaf_olive"]),
        (25, 0.22, 0.66, 0.28, -14, mats["leaf_olive"]),
        (42, 0.26, 0.72, 0.30, 10, mats["leaf_orange"]),
        (60, 0.20, 0.64, 0.26, 22, mats["leaf_yellow"]),
        (78, 0.22, 0.68, 0.28, -16, mats["leaf_sage"]),
        (98, 0.24, 0.60, 0.26, 14, mats["leaf_olive"]),
        (120, 0.18, 0.58, 0.24, -18, mats["leaf_yellow"]),
        (145, 0.22, 0.62, 0.26, 16, mats["leaf_sage"]),
        (170, 0.20, 0.54, 0.24, -12, mats["leaf_olive"]),
        (-168, 0.18, 0.50, 0.22, 20, mats["leaf_sage"]),
    ]
    for l_idx, (ang_deg, z_l, llen, lw, tilt_deg, lmat) in enumerate(leaf_clusters):
        rad = math.radians(ang_deg)
        lx = math.cos(rad) * (r_base + 0.048)
        ly = math.sin(rad) * (r_base + 0.048)
        lrot = (math.radians(tilt_deg) * 0.3, math.radians(tilt_deg), rad + math.pi * 0.5)
        build_craft_leaf(f"Decor_BaseLeaf_{l_idx:02d}", llen, lw, 0.032, lmat, decor_root, col_stage2, (lx, ly, z_l), lrot)

    # =========================================================================
    # 6. STUDIO LIGHTING & RENDER 5 VERIFICATION PREVIEWS
    # =========================================================================
    render_verification_previews(col_wire, col_found, col_scaf, col_shell, col_gears, col_stage2, cupola)

    # Restore clean default viewport visibility for Blender Desktop user inspection:
    # Hide dashed wireframe overlay & Stage 1 cupola; show foundation, tower shell, gears, scaffolding, & hero windmill!
    col_wire.hide_viewport = True
    col_wire.hide_render = True
    col_found.hide_viewport = False
    col_found.hide_render = False
    col_scaf.hide_viewport = False
    col_scaf.hide_render = False
    col_shell.hide_viewport = False
    col_shell.hide_render = False
    col_gears.hide_viewport = False
    col_gears.hide_render = False
    col_stage2.hide_viewport = False
    col_stage2.hide_render = False
    cupola.hide_viewport = True
    cupola.hide_render = True

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[gen_windmill_tower_cylinder] Saved editable .blend (NO FBX exported!) -> {BLEND_PATH}")


def render_verification_previews(col_wire, col_found, col_scaf, col_shell, col_gears, col_stage2, cupola):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 1024
    scene.render.resolution_y = 896
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = -0.05

    world = bpy.data.worlds.new("MillStudio_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.97, 0.97, 0.97, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    # Studio shadow floor (unparented from WindmillTower_Root!)
    bm_floor = bmesh.new()
    bmesh.ops.create_grid(bm_floor, x_segments=1, y_segments=1, size=32.0)
    floor_mesh = bpy.data.meshes.new("Studio_Floor_Mesh")
    bm_floor.to_mesh(floor_mesh)
    bm_floor.free()
    floor_obj = bpy.data.objects.new("Studio_Floor", floor_mesh)
    floor_obj.location = (0.0, 0.0, -0.005)
    floor_obj.data.materials.append(make_solid_mat("Mat_StudioFloor", "#FAFAFA", roughness=0.96))
    bpy.context.scene.collection.objects.link(floor_obj)

    sun_data = bpy.data.lights.new("Mill_KeySun", type="SUN")
    sun_data.energy = 2.6
    sun_data.angle = math.radians(14.0)
    sun_obj = bpy.data.objects.new("Mill_KeySun", sun_data)
    bpy.context.scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(44), math.radians(18), math.radians(-35))

    fill_data = bpy.data.lights.new("Mill_FillFront", type="AREA")
    fill_data.energy = 220.0
    fill_data.size = 7.5
    fill_obj = bpy.data.objects.new("Mill_FillFront", fill_data)
    bpy.context.scene.collection.objects.link(fill_obj)
    fill_obj.location = (-3.8, -8.5, 4.5)
    fill_obj.rotation_euler = (Vector((0, 0, 2.5)) - fill_obj.location).to_track_quat("-Z", "Y").to_euler()

    back_data = bpy.data.lights.new("Mill_BackRim", type="AREA")
    back_data.energy = 260.0
    back_data.size = 6.0
    back_obj = bpy.data.objects.new("Mill_BackRim", back_data)
    bpy.context.scene.collection.objects.link(back_obj)
    back_obj.location = (6.8, 7.8, 5.2)
    back_obj.rotation_euler = (Vector((0, 0, 2.6)) - back_obj.location).to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new("Preview_Cam")
    cam_data.lens = 42.0
    cam_obj = bpy.data.objects.new("Preview_Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    os.makedirs(ARTIFACT_DIR, exist_ok=True)
    # Hide wireframe collection during Stage 1/2 beauty renders!
    col_wire.hide_render = True

    # 1. Stage 1 Front-Right 3/4 (Empty tower + clear window + cupola + scaffolding & crates)
    col_found.hide_render = False
    col_scaf.hide_render = False
    col_shell.hide_render = False
    col_gears.hide_render = True
    col_stage2.hide_render = True
    cupola.hide_render = False
    cam_obj.location = (6.8, -9.8, 5.4)
    cam_obj.rotation_euler = (Vector((0.8, 0.2, 2.5)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "windmill_preview_stage1_tower.png")
    bpy.ops.render.render(write_still=True)

    # 2. Stage 1 Back-Right 3/4 (Scaffolding & crates & back fluted tower)
    cam_obj.location = (7.4, 8.2, 5.2)
    cam_obj.rotation_euler = (Vector((0.8, 0.2, 2.5)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "windmill_preview_stage1_back.png")
    bpy.ops.render.render(write_still=True)

    # 3. Gears Mechanism Isolated Closeup
    col_found.hide_render = True
    col_scaf.hide_render = True
    col_shell.hide_render = True
    col_gears.hide_render = False
    col_stage2.hide_render = True
    cam_obj.location = (3.8, -4.6, 3.6)
    cam_obj.rotation_euler = (Vector((0.0, 0.1, 2.7)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "windmill_preview_gears_closeup.png")
    bpy.ops.render.render(write_still=True)

    # 4. Stage 2 Full Activated Front 3/4 (Rotor + Gears inside Window + Pulleys/Chains + Decor!)
    col_found.hide_render = False
    col_scaf.hide_render = False
    col_shell.hide_render = False
    col_gears.hide_render = False
    col_stage2.hide_render = False
    cupola.hide_render = True
    cam_obj.location = (-4.8, -11.2, 5.8)
    cam_obj.rotation_euler = (Vector((0.2, 0.0, 3.2)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "windmill_preview_stage2_full.png")
    bpy.ops.render.render(write_still=True)

    # 5. Stage 2 Full Back 3/4 (Collage patches, base leaves, scaffolding, nacelle back)
    cam_obj.location = (6.6, 10.6, 5.8)
    cam_obj.rotation_euler = (Vector((0.4, 0.0, 3.0)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "windmill_preview_stage2_back.png")
    bpy.ops.render.render(write_still=True)

    # 6. Rectangular Rotor Blades Closeup (Front-Left 3/4 aimed directly at rotor hub Z=5.28)
    cam_obj.location = (-2.6, -6.8, 6.2)
    cam_obj.rotation_euler = (Vector((0.0, -1.78, 5.28)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "windmill_preview_blades_closeup.png")
    bpy.ops.render.render(write_still=True)

    # Restore hero front camera in saved .blend
    cam_obj.location = (-5.2, -11.4, 5.8)
    cam_obj.rotation_euler = (Vector((0.3, 0.0, 3.1)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()

    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        if space.region_3d is not None:
                            space.region_3d.view_perspective = "CAMERA"


if __name__ == "__main__":
    build_windmill_tower()
