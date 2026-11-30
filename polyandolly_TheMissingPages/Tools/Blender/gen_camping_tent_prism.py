"""Generator model 3D Blender untuk Fase 2 Chapter 5 Revisi (Pulau 2 — Lereng Berangin):
Tenda Kemah Penjelajah Berbentuk Prisma Segitiga Sama Kaki Papercraft:
- 01_Wireframe_Guide          : Garis putus-putus tapak awal prisma segitiga.
- 02_Stage1_Frame_Skeleton    : Jawaban Tahap 1 (Volume) -> Kerangka kayu kardus bergelombang 4 A-frame + bubungan berlekuk + bingkai dek.
- 03_Stage1_Interior_Supplies : Jawaban Tahap 1 (Volume) -> Karpet zig-zag, matras gulung hijau & oranye, lentera kuning, tumpukan peta, 3 peti perbekalan.
- 04_Stage2_Canvas_And_Flags  : Jawaban Tahap 2 (Luas Permukaan) -> Terpal kain kanvas papercraft + celah pintu depan + tambalan grafis warna-warni + 4 pasak sudut + 2 bendera merah.

Aturan Approval Gate (.agents/rules/blender-approval-gate.md):
- Script ini HANYA menyimpan Tools/Blender/CampingTent_Prism.blend dan render pratinjau PNG.
- DILARANG mengekspor .fbx ke Assets/ sebelum user membalas "oke" / "approve".
"""

import math
import os
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "CampingTent_Prism.blend")
TEX_DIR = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Textures")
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


def generate_tent_textures():
    """Generate clean papercraft canvas, chevron rug/chest, and graphic patch textures."""
    size = 512

    def hex_rgb(hx):
        hx = hx.lstrip("#")
        return np.array([int(hx[i : i + 2], 16) / 255.0 for i in (0, 2, 4)], dtype=np.float32)

    # Load existing kraft & corrugated textures if present
    kraft_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_Kraft.png")
    flute_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_CorrugatedEdge.png")
    tex_kraft = bpy.data.images.load(kraft_path) if os.path.exists(kraft_path) else None
    tex_flute = bpy.data.images.load(flute_path) if os.path.exists(flute_path) else None

    # 1. Warm Matte Papercraft Tent Canvas (soft sandy beige kraft, ultra-subtle paper fiber)
    rng = np.random.default_rng(701)
    fine_grain = (rng.random((size, size), dtype=np.float32) - 0.5) * 0.025
    canvas_rgb = np.zeros((size, size, 4), dtype=np.float32)
    base_canvas = hex_rgb("#CFA87A")
    for c in range(3):
        canvas_rgb[:, :, c] = base_canvas[c] + fine_grain
    canvas_rgb[:, :, 3] = 1.0
    tex_canvas = save_rgba_png(TEX_DIR, "Tex_Ch5_Tent_Canvas.png", canvas_rgb)

    # 2. Colorful Zigzag Chevron Pattern (Rug & Patterned Chest: Red, Yellow, Teal, Cream, Coral)
    xs = np.linspace(0.0, 1.0, size, dtype=np.float32)[None, :]
    ys = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]
    tri_wave = np.abs((xs * 6.0) % 2.0 - 1.0) * 0.14
    band_val = ((ys * 7.0 + tri_wave * 7.0) % 5.0).astype(int)
    palette = np.array(
        [
            hex_rgb("#C9443A"),  # Coral Red
            hex_rgb("#ECC546"),  # Warm Yellow
            hex_rgb("#2C789E"),  # Teal Blue
            hex_rgb("#EFE6D2"),  # Warm Cream
            hex_rgb("#D87248"),  # Terracotta Orange
        ],
        dtype=np.float32,
    )
    chev_rgba = np.ones((size, size, 4), dtype=np.float32)
    chev_rgba[:, :, :3] = palette[band_val]
    tex_chevron = save_rgba_png(TEX_DIR, "Tex_Ch5_Tent_Chevron.png", chev_rgba)

    # 3. Yellow Patch with Blue Spiral Motif (bottom-right canvas patch in reference photo)
    u = (np.linspace(-1.0, 1.0, size, dtype=np.float32))[None, :]
    v = (np.linspace(-1.0, 1.0, size, dtype=np.float32))[:, None]
    rad = np.sqrt(u * u + v * v)
    ang = np.arctan2(v, u)
    spiral_arm = np.sin(rad * 17.5 - ang)
    in_spiral = (spiral_arm > 0.18) & (rad < 0.78) & (rad > 0.06)
    spiral_rgba = np.ones((size, size, 4), dtype=np.float32)
    spiral_rgba[:, :, :3] = np.where(in_spiral[:, :, None], hex_rgb("#2B6CB0"), hex_rgb("#E8C038"))
    tex_spiral = save_rgba_png(TEX_DIR, "Tex_Ch5_Tent_PatchSpiral.png", spiral_rgba)

    # 4. Yellow & Blue Geometric Triangle Patch (upper-right roof small square patch)
    diag_a = u > v
    diag_b = u > -v
    geo_rgba = np.ones((size, size, 4), dtype=np.float32)
    col_geo = np.where(
        (diag_a & diag_b)[:, :, None],
        hex_rgb("#2F79B5"),
        np.where((~diag_a & ~diag_b)[:, :, None], hex_rgb("#48A2C9"), hex_rgb("#EAC13B")),
    )
    geo_rgba[:, :, :3] = col_geo
    tex_geo = save_rgba_png(TEX_DIR, "Tex_Ch5_Tent_PatchGeo.png", geo_rgba)

    return {
        "kraft": tex_kraft,
        "flute": tex_flute,
        "canvas": tex_canvas,
        "chevron": tex_chevron,
        "spiral": tex_spiral,
        "geo": tex_geo,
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
            tex_node.location = (-360, 260)
            nt.links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])
        else:
            bsdf.inputs["Base Color"].default_value = lin
    return mat


def create_materials(texs):
    return {
        "kraft": make_tex_mat("Mat_Tent_Cardboard", texs["kraft"], "#C69562", roughness=0.92),
        "kraft_dark": make_solid_mat("Mat_Tent_CardboardDark", "#8B6037", roughness=0.92),
        "flute": make_tex_mat("Mat_Tent_CorrugatedEdge", texs["flute"], "#B88652", roughness=0.94),
        "canvas": make_tex_mat("Mat_Tent_CanvasKraft", texs["canvas"], "#D2AC7E", roughness=0.90),
        "canvas_inner": make_solid_mat("Mat_Tent_CanvasInner", "#A87C4F", roughness=0.94),
        "door_shadow": make_solid_mat("Mat_Tent_InteriorShadow", "#1E1915", roughness=0.96),
        "chevron": make_tex_mat("Mat_Tent_Chevron", texs["chevron"], "#FFFFFF", roughness=0.90),
        "green_mat": make_solid_mat("Mat_Tent_SleepingMatGreen", "#2E6A4C", roughness=0.88),
        "orange_mat": make_solid_mat("Mat_Tent_SleepingMatOrange", "#E07834", roughness=0.88),
        "lantern_yellow": make_solid_mat("Mat_Tent_LanternYellow", "#F4C22B", roughness=0.72, emission_strength=0.45),
        "lantern_trim": make_solid_mat("Mat_Tent_LanternTrim", "#A87620", roughness=0.85),
        "chest_brown": make_solid_mat("Mat_Tent_ChestBrown", "#8B5C3A", roughness=0.88),
        "chest_dark": make_solid_mat("Mat_Tent_ChestDark", "#5D3B23", roughness=0.90),
        "map_tan": make_solid_mat("Mat_Tent_MapPaperTan", "#AE8C5E", roughness=0.92),
        "flag_red": make_solid_mat("Mat_Tent_FlagRed", "#C83B33", roughness=0.86),
        "patch_red": make_solid_mat("Mat_Tent_PatchRed", "#CE4038", roughness=0.88),
        "patch_blue": make_solid_mat("Mat_Tent_PatchBlue", "#2E75B6", roughness=0.88),
        "patch_spiral": make_tex_mat("Mat_Tent_PatchSpiral", texs["spiral"], "#FFFFFF", roughness=0.88),
        "patch_geo": make_tex_mat("Mat_Tent_PatchGeo", texs["geo"], "#FFFFFF", roughness=0.88),
        "wire_yellow": make_solid_mat("Mat_Tent_WireGuideYellow", "#F4D03F", roughness=0.60, emission_strength=0.55),
    }


def apply_box_uv_and_recalc(bm, uv_scale=1.0, local_uv=False):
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


def assign_planar_uv(bm, axis="XY", u_range=(0, 1), v_range=(0, 1)):
    uv_layer = bm.loops.layers.uv.verify()
    u0, u1 = u_range
    v0, v1 = v_range
    du = max(1e-5, u1 - u0)
    dv = max(1e-5, v1 - v0)
    for f in bm.faces:
        for loop in f.loops:
            co = loop.vert.co
            if axis == "XY":
                u, v = (co.x - u0) / du, (co.y - v0) / dv
            elif axis == "XZ":
                u, v = (co.x - u0) / du, (co.z - v0) / dv
            else:
                u, v = (co.y - u0) / du, (co.z - v0) / dv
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


def add_corrugated_beam(name, p0, p1, thick_in_plane, depth_along_y, mat_flat, mat_flute, parent, col, along_y=False):
    """Create a cardboard plank between p0 and p1 with clean beam-aligned corrugated flute cut-edges."""
    bm = bmesh.new()
    v0 = Vector(p0)
    v1 = Vector(p1)
    dv = v1 - v0
    L = dv.length
    mid = (v0 + v1) * 0.5

    bmesh.ops.create_cube(bm, size=1.0)
    uv_layer = bm.loops.layers.uv.verify()

    if along_y:
        bmesh.ops.scale(bm, vec=(thick_in_plane, L, depth_along_y), verts=bm.verts)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        for f in bm.faces:
            is_cut = abs(f.normal.x) > 0.7 or abs(f.normal.y) > 0.7
            f.material_index = 1 if is_cut else 0
            for loop in f.loops:
                co = loop.vert.co
                if is_cut:
                    # Flute waves along beam length (co.y) and liner across thickness (co.z)
                    loop[uv_layer].uv = (co.y * 1.4 + 0.5, (co.z / max(0.05, depth_along_y)) + 0.5)
                else:
                    loop[uv_layer].uv = (co.x * 0.6 + 0.5, co.y * 0.6 + 0.5)
        bmesh.ops.translate(bm, vec=mid, verts=bm.verts)
    else:
        ang = math.atan2(dv.z, dv.x)
        bmesh.ops.scale(bm, vec=(L, depth_along_y, thick_in_plane), verts=bm.verts)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        for f in bm.faces:
            is_cut = abs(f.normal.y) > 0.65
            f.material_index = 1 if is_cut else 0
            for loop in f.loops:
                co = loop.vert.co
                if is_cut:
                    # Map beam length (co.x) -> U, beam thickness (co.z) -> V so flute zigzags stay clean!
                    loop[uv_layer].uv = (co.x * 1.4 + 0.5, (co.z / max(0.05, thick_in_plane)) + 0.5)
                else:
                    loop[uv_layer].uv = (co.x * 0.6 + 0.5, co.y * 0.6 + 0.5)
        bmesh.ops.rotate(bm, matrix=Matrix.Rotation(-ang, 3, "Y"), verts=bm.verts)
        bmesh.ops.translate(bm, vec=mid, verts=bm.verts)

    return make_obj(name, bm, [mat_flat, mat_flute], parent, col, preserve_uv=True)


def add_box(name, size, loc, mat, parent, col, rot=(0, 0, 0), bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
    return make_obj(name, bm, [mat], parent, col, loc=loc, rot=rot, uv_scale=0.8)


def build_sleeping_roll(name, length, radius, mat_outer, mat_core, parent, col, loc, rot=(0, 0, 0)):
    """Hollow-ended rolled foam sleeping mat lying along Y axis."""
    bm = bmesh.new()
    outer_r = radius
    inner_r = radius * 0.42
    segs = 20
    hy = length * 0.5

    # Outer shell + inner hollow tunnel
    o_front = [bm.verts.new((math.cos(2 * math.pi * i / segs) * outer_r, -hy, math.sin(2 * math.pi * i / segs) * outer_r)) for i in range(segs)]
    o_back = [bm.verts.new((math.cos(2 * math.pi * i / segs) * outer_r, hy, math.sin(2 * math.pi * i / segs) * outer_r)) for i in range(segs)]
    i_front = [bm.verts.new((math.cos(2 * math.pi * i / segs) * inner_r, -hy, math.sin(2 * math.pi * i / segs) * inner_r)) for i in range(segs)]
    i_back = [bm.verts.new((math.cos(2 * math.pi * i / segs) * inner_r, hy, math.sin(2 * math.pi * i / segs) * inner_r)) for i in range(segs)]

    for i in range(segs):
        j = (i + 1) % segs
        f_out = bm.faces.new([o_front[i], o_front[j], o_back[j], o_back[i]])
        f_out.material_index = 0
        f_in = bm.faces.new([i_back[i], i_back[j], i_front[j], i_front[i]])
        f_in.material_index = 1
        f_cap1 = bm.faces.new([o_front[i], i_front[i], i_front[j], o_front[j]])
        f_cap1.material_index = 0
        f_cap2 = bm.faces.new([o_back[j], i_back[j], i_back[i], o_back[i]])
        f_cap2.material_index = 0

    return make_obj(name, bm, [mat_outer, mat_core], parent, col, loc=loc, rot=rot, uv_scale=1.0)


def build_paper_lantern(name, mats, parent, col, loc):
    """Faceted octagonal glowing yellow camping lantern standing upright."""
    root = bpy.data.objects.new(name, None)
    root.parent = parent
    root.location = loc
    link_obj(root, col)

    # Dark base pedestal + lower collar
    bm_base = bmesh.new()
    bmesh.ops.create_cone(bm_base, cap_ends=True, cap_tris=False, segments=8, radius1=0.23, radius2=0.21, depth=0.10)
    make_obj(name + "_Base", bm_base, [mats["lantern_trim"]], root, col, loc=(0, 0, 0.05))

    # Glowing ribbed yellow octagonal lantern body (bulged middle)
    bm_body = bmesh.new()
    rings = [
        (0.10, 0.19),
        (0.28, 0.25),
        (0.56, 0.26),
        (0.76, 0.21),
    ]
    segs = 8
    ring_verts = []
    for rz, rr in rings:
        rv = [bm_body.verts.new((math.cos(2 * math.pi * i / segs) * rr, math.sin(2 * math.pi * i / segs) * rr, rz)) for i in range(segs)]
        ring_verts.append(rv)
    bm_body.faces.new(list(reversed(ring_verts[0])))
    bm_body.faces.new(ring_verts[-1])
    for r in range(len(ring_verts) - 1):
        for i in range(segs):
            j = (i + 1) % segs
            bm_body.faces.new([ring_verts[r][i], ring_verts[r][j], ring_verts[r + 1][j], ring_verts[r + 1][i]])
    make_obj(name + "_Body", bm_body, [mats["lantern_yellow"]], root, col)

    # Horizontal decorative rim ribs + top cap + handle loop
    for hz, hr in [(0.12, 0.21), (0.42, 0.265), (0.75, 0.225)]:
        bm_ring = bmesh.new()
        bmesh.ops.create_cone(bm_ring, cap_ends=True, cap_tris=False, segments=8, radius1=hr, radius2=hr, depth=0.03)
        make_obj(f"{name}_Rim_{hz:.2f}", bm_ring, [mats["lantern_trim"]], root, col, loc=(0, 0, hz))

    bm_cap = bmesh.new()
    bmesh.ops.create_cone(bm_cap, cap_ends=True, cap_tris=False, segments=8, radius1=0.22, radius2=0.10, depth=0.12)
    make_obj(name + "_Cap", bm_cap, [mats["lantern_trim"]], root, col, loc=(0, 0, 0.82))

    add_box(name + "_HandleTop", (0.16, 0.03, 0.03), (0, 0, 0.96), mats["lantern_trim"], root, col)
    add_box(name + "_HandleL", (0.025, 0.03, 0.11), (-0.075, 0, 0.90), mats["lantern_trim"], root, col)
    add_box(name + "_HandleR", (0.025, 0.03, 0.11), (0.075, 0, 0.90), mats["lantern_trim"], root, col)
    return root


def build_supply_chest(name, size, mat_body, mat_trim, parent, col, loc, rot=(0, 0, 0), is_patterned=False):
    """Papercraft supply crate/chest with overhanging lid & front latch straps."""
    root = bpy.data.objects.new(name, None)
    root.parent = parent
    root.location = loc
    root.rotation_euler = rot
    link_obj(root, col)

    w, d, h = size
    lower_h = h * 0.68
    lid_h = h * 0.34

    bm_box = bmesh.new()
    bmesh.ops.create_cube(bm_box, size=1.0)
    bmesh.ops.scale(bm_box, vec=(w, d, lower_h), verts=bm_box.verts)
    if is_patterned:
        # Clean UV wrap for zigzag pattern
        obj_lower = make_obj(name + "_Lower", bm_box, [mat_body], root, col, loc=(0, 0, lower_h * 0.5), uv_scale=1.15)
    else:
        obj_lower = make_obj(name + "_Lower", bm_box, [mat_body], root, col, loc=(0, 0, lower_h * 0.5))

    add_box(name + "_Lid", (w + 0.05, d + 0.05, lid_h), (0, 0, lower_h + lid_h * 0.48), mat_body if is_patterned else mat_body, root, col)
    # Trim straps across lid & front latch
    add_box(name + "_StrapL", (0.08, d + 0.08, lid_h + 0.03), (-w * 0.32, 0, lower_h + lid_h * 0.48), mat_trim, root, col)
    add_box(name + "_StrapR", (0.08, d + 0.08, lid_h + 0.03), (w * 0.32, 0, lower_h + lid_h * 0.48), mat_trim, root, col)
    add_box(name + "_CenterLatch", (0.14, 0.06, 0.16), (0, -d * 0.5 - 0.02, lower_h), mat_trim, root, col)
    return root


def build_canvas_tent_shell(half_w, half_d, apex_z, base_top_z, mats, parent, col):
    """Build folded low-poly papercraft canvas tent body wrapping COMPLETELY over the skeleton (zero clipping)."""
    root = bpy.data.objects.new("Tent_Canvas_MeshRoot", None)
    root.parent = parent
    link_obj(root, col)

    # Outer envelope clearance over wooden A-frame, ridge beams & base rim so skeleton stays neatly wrapped inside!
    cw = half_w + 0.16
    cd = half_d + 0.12
    capex = apex_z + 0.31
    c_bot_z = 0.005

    bm = bmesh.new()
    y_vals = [-cd, -cd * 0.34, cd * 0.34, cd]
    outer_pts = []
    for yi, y in enumerate(y_vals):
        sag_mid = -0.04 if yi in (1, 2) else 0.0
        sag_ridge = -0.02 if yi in (1, 2) else 0.0
        flare_bot = 0.06 if yi in (0, 3) else 0.02
        p_br = Vector((cw + flare_bot, y, c_bot_z))
        p_mr = Vector((cw * 0.52 + sag_mid * 0.3, y, base_top_z + capex * 0.52 + sag_mid))
        p_top = Vector((0.0, y, base_top_z + capex + sag_ridge))
        p_ml = Vector((-cw * 0.52 - sag_mid * 0.3, y, base_top_z + capex * 0.52 + sag_mid))
        p_bl = Vector((-cw - flare_bot, y, c_bot_z))
        outer_pts.append([bm.verts.new(p_br), bm.verts.new(p_mr), bm.verts.new(p_top), bm.verts.new(p_ml), bm.verts.new(p_bl)])

    for r in range(len(y_vals) - 1):
        for c in range(4):
            bm.faces.new([outer_pts[r][c], outer_pts[r + 1][c], outer_pts[r + 1][c + 1], outer_pts[r][c + 1]])

    # Back gable solid face (y = +cd)
    bm.faces.new([outer_pts[-1][0], outer_pts[-1][1], outer_pts[-1][2], outer_pts[-1][3], outer_pts[-1][4]])

    # Front gable left & right wall flaps leaving a parted triangular tent entrance slit in center!
    v_top = outer_pts[0][2]
    v_br = outer_pts[0][0]
    v_mr = outer_pts[0][1]
    v_ml = outer_pts[0][3]
    v_bl = outer_pts[0][4]
    v_slit_top = bm.verts.new((0.0, -cd - 0.04, base_top_z + capex * 0.72))
    v_slit_r = bm.verts.new((0.32, -cd - 0.14, c_bot_z))
    v_slit_l = bm.verts.new((-0.26, -cd - 0.14, c_bot_z))

    bm.faces.new([v_br, v_slit_r, v_slit_top, v_top, v_mr])
    bm.faces.new([v_bl, v_ml, v_top, v_slit_top, v_slit_l])

    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.045)
    make_obj("Tent_Canvas_Shell", bm, [mats["canvas"]], root, col, uv_scale=0.35)

    # 2. Recessed dark tent entrance backing (just inside the parted front flaps)
    bm_door = bmesh.new()
    d_top = bm_door.verts.new((0.0, -cd + 0.03, base_top_z + capex * 0.72))
    d_l = bm_door.verts.new((-0.34, -cd + 0.03, c_bot_z + 0.01))
    d_r = bm_door.verts.new((0.38, -cd + 0.03, c_bot_z + 0.01))
    bm_door.faces.new([d_l, d_r, d_top])
    make_obj("Tent_DoorOpening_Dark", bm_door, [mats["door_shadow"]], root, col)

    # 3. Colorful Papercraft Patches seated cleanly outside the outer tent surface
    slope_ang = math.atan2(base_top_z + capex - c_bot_z, cw)

    def add_roof_patch(pname, u_along_y, t_down_slope, size_uv, mat, rot_z=0.0, lift=0.06):
        x = t_down_slope * cw + lift * math.sin(slope_ang)
        z = (1.0 - t_down_slope) * (base_top_z + capex) + t_down_slope * c_bot_z + lift * math.cos(slope_ang)
        bm_p = bmesh.new()
        bmesh.ops.create_cube(bm_p, size=1.0)
        bmesh.ops.scale(bm_p, vec=(size_uv[0], size_uv[1], 0.025), verts=bm_p.verts)
        bmesh.ops.recalc_face_normals(bm_p, faces=bm_p.faces)
        assign_planar_uv(bm_p, "XY", (-size_uv[0] * 0.5, size_uv[0] * 0.5), (-size_uv[1] * 0.5, size_uv[1] * 0.5))
        mesh = bpy.data.meshes.new(pname + "_Mesh")
        bm_p.to_mesh(mesh)
        bm_p.free()
        obj = bpy.data.objects.new(pname, mesh)
        obj.location = (x, u_along_y, z)
        obj.rotation_euler = (0.0, slope_ang, rot_z)
        obj.data.materials.append(mat)
        obj.parent = root
        link_obj(obj, col)
        return obj

    add_roof_patch("Tent_Patch_RedUpper", u_along_y=-1.05, t_down_slope=0.38, size_uv=(0.68, 0.84), mat=mats["patch_red"], rot_z=math.radians(8))
    add_roof_patch("Tent_Patch_GeoSmall", u_along_y=-0.62, t_down_slope=0.28, size_uv=(0.44, 0.44), mat=mats["patch_geo"], rot_z=math.radians(-6), lift=0.08)
    add_roof_patch("Tent_Patch_ChevronStrip", u_along_y=0.72, t_down_slope=0.48, size_uv=(0.98, 0.46), mat=mats["chevron"], rot_z=math.radians(4))
    add_roof_patch("Tent_Patch_BlueCorner", u_along_y=0.98, t_down_slope=0.64, size_uv=(0.38, 0.36), mat=mats["patch_blue"], rot_z=math.radians(-4), lift=0.08)
    add_roof_patch("Tent_Patch_SpiralLower", u_along_y=-0.65, t_down_slope=0.78, size_uv=(0.64, 0.78), mat=mats["patch_spiral"], rot_z=math.radians(-5), lift=0.07)

    # Front-left flap chevron patch
    bm_fp = bmesh.new()
    bmesh.ops.create_cube(bm_fp, size=1.0)
    bmesh.ops.scale(bm_fp, vec=(0.56, 0.025, 0.56), verts=bm_fp.verts)
    bmesh.ops.recalc_face_normals(bm_fp, faces=bm_fp.faces)
    assign_planar_uv(bm_fp, "XZ", (-0.28, 0.28), (-0.28, 0.28))
    m_fp = bpy.data.meshes.new("Tent_Patch_FrontFlap_Mesh")
    bm_fp.to_mesh(m_fp)
    bm_fp.free()
    o_fp = bpy.data.objects.new("Tent_Patch_FrontFlap", m_fp)
    o_fp.location = (-1.02, -cd - 0.05, c_bot_z + 0.68)
    o_fp.rotation_euler = (0.0, math.radians(-18), 0.0)
    o_fp.data.materials.append(mats["chevron"])
    o_fp.parent = root
    link_obj(o_fp, col)

    return root


def build_corner_peg(name, mats, parent, col, loc, rot_y=0.0):
    """Rolled kraft cardboard ground stake peg at each tent corner."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.11, radius2=0.115, depth=0.46)
    for f in bm.faces:
        f.material_index = 1 if abs(f.normal.z) > 0.7 else 0
    return make_obj(name, bm, [mats["kraft"], mats["flute"]], parent, col, loc=(loc[0], loc[1], 0.22), rot=(0.0, rot_y, 0.0), uv_scale=1.2)


def build_tent_flag(name, mats, parent, col, loc):
    """Pole + fluttering red paper flag mounted on the tent ridge."""
    flag_root = bpy.data.objects.new(name, None)
    flag_root.parent = parent
    flag_root.location = loc
    link_obj(flag_root, col)

    # Vertical pole
    bm_pole = bmesh.new()
    bmesh.ops.create_cone(bm_pole, cap_ends=True, cap_tris=False, segments=10, radius1=0.036, radius2=0.032, depth=0.68)
    make_obj(name + "_Pole", bm_pole, [mats["kraft_dark"]], flag_root, col, loc=(0, 0, 0.28))

    # Wavy swallowtail red banner extending toward +Y (wind direction) with pivot at pole for easy animation
    bm_flag = bmesh.new()
    slices = 8
    flag_len = 0.72
    flag_h = 0.42
    top_row = []
    bot_row = []
    for i in range(slices + 1):
        t = i / slices
        y = t * flag_len
        wave_x = math.sin(t * math.pi * 2.0) * 0.045 * t
        wave_z = math.sin(t * math.pi * 1.4) * 0.035
        indent_z = -0.10 if i == slices else 0.0
        v_top = bm_flag.verts.new((wave_x, y, 0.56 + wave_z))
        v_bot = bm_flag.verts.new((wave_x, y, 0.56 - flag_h + wave_z))
        top_row.append(v_top)
        bot_row.append(v_bot)
    # Swallowtail notch at tip
    mid_tip = bm_flag.verts.new((0.0, flag_len * 0.84, 0.56 - flag_h * 0.5))
    for i in range(slices - 1):
        bm_flag.faces.new([bot_row[i], bot_row[i + 1], top_row[i + 1], top_row[i]])
    # Last notched segment
    bm_flag.faces.new([bot_row[-2], mid_tip, top_row[-1], top_row[-2]])
    bm_flag.faces.new([bot_row[-2], bot_row[-1], mid_tip])

    bmesh.ops.solidify(bm_flag, geom=list(bm_flag.faces), thickness=0.025)
    make_obj(name + "_Banner", bm_flag, [mats["flag_red"]], flag_root, col)
    return flag_root


def build_camping_tent_prism():
    clear_scene()
    texs = generate_tent_textures()
    mats = create_materials(texs)

    col_wire = ensure_collection("01_Wireframe_Guide")
    col_frame = ensure_collection("02_Stage1_Frame_Skeleton")
    col_items = ensure_collection("03_Stage1_Interior_Supplies")
    col_canvas = ensure_collection("04_Stage2_Canvas_And_Flags")

    root = bpy.data.objects.new("CampingTent_Root", None)
    root.empty_display_type = "PLAIN_AXES"
    root.empty_display_size = 1.0
    link_obj(root, bpy.context.scene.collection)

    # Proportions matching the 3-4-5 isosceles triangular prism in the reference image
    half_w = 1.80   # total width = 3.60 m
    half_d = 2.20   # total depth = 4.40 m
    deck_h = 0.14   # base deck top height
    apex_z = 2.70   # ridge height above deck_top (world Z = 2.84 m)

    # =========================================================================
    # 1. WIREFRAME GUIDE (Initial State before Stage 1 Volume)
    # =========================================================================
    wire_root = bpy.data.objects.new("Wireframe_DashedOutline", None)
    wire_root.parent = root
    link_obj(wire_root, col_wire)

    def add_dashed_edge(name, p0, p1, dashes=7):
        v0, v1 = Vector(p0), Vector(p1)
        dv = v1 - v0
        L = dv.length
        if L < 0.05:
            return
        d_dir = dv.normalized()
        rot = d_dir.to_track_quat("X", "Z").to_euler()
        step = L / dashes
        dash_len = step * 0.56
        for i in range(dashes):
            center = v0 + d_dir * ((i + 0.5) * step)
            add_box(f"{name}_D{i}", (dash_len, 0.055, 0.055), center, mats["wire_yellow"], wire_root, col_wire, rot=rot)

    z0 = 0.08
    z_top = deck_h + apex_z
    add_dashed_edge("Wire_BotL", (-half_w, -half_d, z0), (-half_w, half_d, z0))
    add_dashed_edge("Wire_BotR", (half_w, -half_d, z0), (half_w, half_d, z0))
    add_dashed_edge("Wire_BotF", (-half_w, -half_d, z0), (half_w, -half_d, z0), dashes=6)
    add_dashed_edge("Wire_BotB", (-half_w, half_d, z0), (half_w, half_d, z0), dashes=6)
    add_dashed_edge("Wire_FrontL", (-half_w, -half_d, z0), (0, -half_d, z_top), dashes=6)
    add_dashed_edge("Wire_FrontR", (half_w, -half_d, z0), (0, -half_d, z_top), dashes=6)
    add_dashed_edge("Wire_BackL", (-half_w, half_d, z0), (0, half_d, z_top), dashes=6)
    add_dashed_edge("Wire_BackR", (half_w, half_d, z0), (0, half_d, z_top), dashes=6)
    add_dashed_edge("Wire_Ridge", (0, -half_d, z_top), (0, half_d, z_top), dashes=7)

    # =========================================================================
    # 2. STAGE 1 (VOLUME): WOODEN/CARDBOARD A-FRAME SKELETON
    # =========================================================================
    frame_root = bpy.data.objects.new("Tent_FrameSkeleton_Root", None)
    frame_root.parent = root
    link_obj(frame_root, col_frame)

    # Base floor deck + raised perimeter frame border with corrugated edges
    add_box("Tent_FloorDeck", (half_w * 2.0 - 0.08, half_d * 2.0 - 0.08, 0.08), (0, 0, 0.05), mats["kraft"], frame_root, col_frame)
    add_corrugated_beam("BaseRim_Front", (-half_w - 0.04, -half_d, 0.09), (half_w + 0.04, -half_d, 0.09), 0.16, 0.12, mats["kraft"], mats["flute"], frame_root, col_frame)
    add_corrugated_beam("BaseRim_Back", (-half_w - 0.04, half_d, 0.09), (half_w + 0.04, half_d, 0.09), 0.16, 0.12, mats["kraft"], mats["flute"], frame_root, col_frame)
    add_corrugated_beam("BaseRim_Left", (-half_w, -half_d, 0.09), (-half_w, half_d, 0.09), 0.12, 0.16, mats["kraft"], mats["flute"], frame_root, col_frame, along_y=True)
    add_corrugated_beam("BaseRim_Right", (half_w, -half_d, 0.09), (half_w, half_d, 0.09), 0.12, 0.16, mats["kraft"], mats["flute"], frame_root, col_frame, along_y=True)
    # Cross floor battens
    for by in (-0.70, 0.70):
        add_box(f"Base_CrossBatten_{by:.1f}", (half_w * 1.92, 0.10, 0.03), (0, by, 0.105), mats["kraft_dark"], frame_root, col_frame)

    # 4 Triangular A-Frame Ribs along Y (exactly like left side of reference photo!)
    rib_y_coords = [-2.06, -0.68, 0.68, 2.06]
    for idx, ry in enumerate(rib_y_coords):
        # Slanted left & right rafters
        add_corrugated_beam(
            f"Rib_{idx:02d}_RafterL",
            (-half_w + 0.04, ry, deck_h),
            (0.0, ry, deck_h + apex_z),
            0.14,
            0.12,
            mats["kraft"],
            mats["flute"],
            frame_root,
            col_frame,
        )
        add_corrugated_beam(
            f"Rib_{idx:02d}_RafterR",
            (half_w - 0.04, ry, deck_h),
            (0.0, ry, deck_h + apex_z),
            0.14,
            0.12,
            mats["kraft"],
            mats["flute"],
            frame_root,
            col_frame,
        )
        # Notched interlocking cardboard joint collar at the apex of each rib
        add_box(
            f"Rib_{idx:02d}_ApexJoint",
            (0.24, 0.18, 0.18),
            (0.0, ry, deck_h + apex_z + 0.01),
            mats["kraft"],
            frame_root,
            col_frame,
        )
        # Front & back end ribs have the central vertical post seen in the reference photo!
        if idx in (0, 3):
            add_corrugated_beam(
                f"Rib_{idx:02d}_CenterPost",
                (0.0, ry, deck_h),
                (0.0, ry, deck_h + apex_z - 0.06),
                0.11,
                0.10,
                mats["kraft"],
                mats["flute"],
                frame_root,
                col_frame,
            )

    # Double cardboard top ridge beam with fluted cut side running along the apex
    add_corrugated_beam(
        "Ridge_Beam_L",
        (-0.075, -half_d + 0.05, deck_h + apex_z + 0.02),
        (-0.075, half_d - 0.05, deck_h + apex_z + 0.02),
        0.07,
        0.16,
        mats["kraft"],
        mats["flute"],
        frame_root,
        col_frame,
        along_y=True,
    )
    add_corrugated_beam(
        "Ridge_Beam_R",
        (0.075, -half_d + 0.05, deck_h + apex_z + 0.02),
        (0.075, half_d - 0.05, deck_h + apex_z + 0.02),
        0.07,
        0.16,
        mats["kraft"],
        mats["flute"],
        frame_root,
        col_frame,
        along_y=True,
    )

    # =========================================================================
    # 3. STAGE 1 (VOLUME): INTERIOR CAMPING SUPPLIES (RUG, MATS, LANTERN, CHESTS)
    # =========================================================================
    items_root = bpy.data.objects.new("Tent_Interior_Supplies", None)
    items_root.parent = root
    link_obj(items_root, col_items)

    floor_z = 0.095
    # Colorful chevron woven camping rug on the left floor half
    bm_rug = bmesh.new()
    bmesh.ops.create_cube(bm_rug, size=1.0)
    bmesh.ops.scale(bm_rug, vec=(1.32, 2.25, 0.025), verts=bm_rug.verts)
    bmesh.ops.recalc_face_normals(bm_rug, faces=bm_rug.faces)
    assign_planar_uv(bm_rug, "XY", (-0.66, 0.66), (-1.12, 1.12))
    m_rug = bpy.data.meshes.new("Rug_Chevron_Mesh")
    bm_rug.to_mesh(m_rug)
    bm_rug.free()
    o_rug = bpy.data.objects.new("Supply_Rug_Chevron", m_rug)
    o_rug.location = (-0.58, -0.35, floor_z + 0.012)
    o_rug.data.materials.append(mats["chevron"])
    o_rug.parent = items_root
    link_obj(o_rug, col_items)

    # Dark Green & Orange rolled sleeping mats side by side on the left (matching photo!)
    build_sleeping_roll(
        "Supply_SleepingMat_Green",
        length=1.82,
        radius=0.28,
        mat_outer=mats["green_mat"],
        mat_core=mats["kraft_dark"],
        parent=items_root,
        col=col_items,
        loc=(-1.05, -0.15, floor_z + 0.29),
    )
    build_sleeping_roll(
        "Supply_SleepingMat_Orange",
        length=1.74,
        radius=0.19,
        mat_outer=mats["orange_mat"],
        mat_core=mats["kraft_dark"],
        parent=items_root,
        col=col_items,
        loc=(-0.60, -0.32, floor_z + 0.21),
    )

    # Bright Yellow octagonal paper camping lantern (center-back)
    build_paper_lantern(
        "Supply_Lantern_Yellow",
        mats=mats,
        parent=items_root,
        col=col_items,
        loc=(-0.38, 0.85, floor_z),
    )

    # Stacked folded kraft maps/papers (front-center)
    for m_idx in range(4):
        add_box(
            f"Supply_MapStack_{m_idx}",
            (0.62, 0.72, 0.065),
            (0.28 + (m_idx % 2) * 0.02, -0.68, floor_z + 0.035 + m_idx * 0.068),
            mats["map_tan"] if m_idx % 2 == 0 else mats["kraft"],
            items_root,
            col_items,
            rot=(0.0, 0.0, math.radians((m_idx - 1.5) * 3.5)),
        )

    # Colorful zigzag patterned chest at back-right
    build_supply_chest(
        "Supply_Chest_Patterned",
        size=(0.88, 0.72, 0.56),
        mat_body=mats["chevron"],
        mat_trim=mats["kraft"],
        parent=items_root,
        col=col_items,
        loc=(0.45, 1.25, floor_z),
        rot=(0.0, 0.0, math.radians(-4)),
        is_patterned=True,
    )

    # Medium dark-brown clasped chest on mid-right
    build_supply_chest(
        "Supply_Chest_DarkBrown",
        size=(0.86, 0.96, 0.58),
        mat_body=mats["chest_brown"],
        mat_trim=mats["chest_dark"],
        parent=items_root,
        col=col_items,
        loc=(0.95, 0.28, floor_z),
        rot=(0.0, 0.0, math.radians(-12)),
        is_patterned=False,
    )

    # Small brown parcel chest near front-right corner
    build_supply_chest(
        "Supply_Chest_SmallFront",
        size=(0.64, 0.68, 0.44),
        mat_body=mats["chest_brown"],
        mat_trim=mats["chest_dark"],
        parent=items_root,
        col=col_items,
        loc=(0.76, -1.36, floor_z),
        rot=(0.0, 0.0, math.radians(6)),
        is_patterned=False,
    )

    # =========================================================================
    # 4. STAGE 2 (LUAS PERMUKAAN): FOLDED CANVAS SHELL + PATCHES + PEGS + FLAGS
    # =========================================================================
    canvas_root = bpy.data.objects.new("Tent_CanvasShell_Root", None)
    canvas_root.parent = root
    link_obj(canvas_root, col_canvas)

    build_canvas_tent_shell(half_w, half_d, apex_z, deck_h, mats, canvas_root, col_canvas)

    # 4 Corner ground pegs outside the 4 corners
    peg_dx, peg_dy = half_w + 0.42, half_d + 0.30
    build_corner_peg("Tent_CornerPeg_FL", mats, canvas_root, col_canvas, (-peg_dx, -peg_dy, 0.0), rot_y=math.radians(4))
    build_corner_peg("Tent_CornerPeg_FR", mats, canvas_root, col_canvas, (peg_dx, -peg_dy, 0.0), rot_y=math.radians(-4))
    build_corner_peg("Tent_CornerPeg_BL", mats, canvas_root, col_canvas, (-peg_dx, peg_dy, 0.0), rot_y=math.radians(4))
    build_corner_peg("Tent_CornerPeg_BR", mats, canvas_root, col_canvas, (peg_dx, peg_dy, 0.0), rot_y=math.radians(-4))

    # 2 Red fluttering flags rising cleanly above the wrapped ridge apex
    build_tent_flag("Tent_Flag_Front", mats, canvas_root, col_canvas, (0.0, -half_d - 0.03, deck_h + apex_z + 0.33))
    build_tent_flag("Tent_Flag_Back", mats, canvas_root, col_canvas, (0.0, half_d + 0.03, deck_h + apex_z + 0.33))

    # =========================================================================
    # 5. STUDIO LIGHTING & RENDER PREVIEWS (STAGE 1 FRAME vs STAGE 2 CANVAS)
    # =========================================================================
    render_stage_previews(col_wire, col_frame, col_items, col_canvas)

    # Restore clean viewport defaults for user inspection in Blender Desktop:
    # Hide wireframe guide; show frame, supplies, and canvas (user can toggle canvas eye icon to inspect inside!)
    col_wire.hide_viewport = True
    col_wire.hide_render = True
    col_frame.hide_viewport = False
    col_frame.hide_render = False
    col_items.hide_viewport = False
    col_items.hide_render = False
    col_canvas.hide_viewport = False
    col_canvas.hide_render = False

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[gen_camping_tent_prism] Saved editable .blend (NO FBX exported!) -> {BLEND_PATH}")


def render_stage_previews(col_wire, col_frame, col_items, col_canvas):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 1024
    scene.render.resolution_y = 768
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = -0.05

    world = bpy.data.worlds.new("TentStudio_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.96, 0.96, 0.96, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    # Studio shadow-catcher floor (unparented from CampingTent_Root so FBX export ignores it!)
    bm_floor = bmesh.new()
    bmesh.ops.create_grid(bm_floor, x_segments=1, y_segments=1, size=24.0)
    floor_mesh = bpy.data.meshes.new("Studio_Floor_Mesh")
    bm_floor.to_mesh(floor_mesh)
    bm_floor.free()
    floor_obj = bpy.data.objects.new("Studio_Floor", floor_mesh)
    floor_obj.location = (0.0, 0.0, -0.005)
    floor_mat = make_solid_mat("Mat_StudioFloor", "#FAFAFA", roughness=0.96)
    floor_obj.data.materials.append(floor_mat)
    bpy.context.scene.collection.objects.link(floor_obj)

    sun_data = bpy.data.lights.new("Tent_KeySun", type="SUN")
    sun_data.energy = 2.6
    sun_data.angle = math.radians(14.0)
    sun_obj = bpy.data.objects.new("Tent_KeySun", sun_data)
    bpy.context.scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(44), math.radians(18), math.radians(-35))

    fill_data = bpy.data.lights.new("Tent_FillFront", type="AREA")
    fill_data.energy = 190.0
    fill_data.size = 6.5
    fill_obj = bpy.data.objects.new("Tent_FillFront", fill_data)
    bpy.context.scene.collection.objects.link(fill_obj)
    fill_obj.location = (5.2, -6.5, 4.2)
    fill_obj.rotation_euler = (Vector((0, 0, 1.2)) - fill_obj.location).to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new("Preview_Cam")
    cam_data.lens = 40.0
    cam_obj = bpy.data.objects.new("Preview_Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    cam_obj.location = (6.6, -7.2, 4.6)
    cam_obj.rotation_euler = (Vector((0.0, 0.1, 1.35)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam_obj

    os.makedirs(ARTIFACT_DIR, exist_ok=True)

    # Render 1: Stage 1 (Volume) -> Frame Skeleton + Interior Supplies ONLY
    col_wire.hide_render = True
    col_frame.hide_render = False
    col_items.hide_render = False
    col_canvas.hide_render = True
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "tent_preview_stage1_frame.png")
    bpy.ops.render.render(write_still=True)

    # Render 2: Stage 2 (Surface Area) -> Canvas Tent + Patches + Pegs + Red Flags
    col_canvas.hide_render = False
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "tent_preview_stage2_canvas.png")
    bpy.ops.render.render(write_still=True)

    # Render 3: Front-Low angle of Stage 2 so door flap opening + flags show cleanly
    cam_obj.location = (2.4, -7.8, 2.3)
    cam_obj.rotation_euler = (Vector((0.0, 0.0, 1.45)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "tent_preview_stage2_front.png")
    bpy.ops.render.render(write_still=True)

    # Restore nice 3/4 hero camera for .blend viewport
    cam_obj.location = (6.6, -7.2, 4.6)
    cam_obj.rotation_euler = (Vector((0.0, 0.1, 1.35)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()

    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        if space.region_3d is not None:
                            space.region_3d.view_perspective = "CAMERA"


if __name__ == "__main__":
    build_camping_tent_prism()
