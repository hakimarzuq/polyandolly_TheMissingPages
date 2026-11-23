"""Generator model 3D Blender untuk Fase 1 Chapter 5 Revisi:
Rumah Merpati Pos Berbentuk Kubus Papercraft (Kardus Lipat, Sekat 3x3, Sarang Jerami Emas, & Merpati Origami).

Aturan Approval Gate:
- Script ini HANYA menyimpan file editan .blend di Tools/Blender/PigeonHouse_Cube.blend
  dan TIDAK mengekspor .fbx ke Assets/ sebelum user memberi persetujuan eksplisit ("oke" / "approve").
- Setiap dinding kubus memiliki origin/pivot tepat di rusuk engsel (hinge edge) agar dapat dilipat 90 derajat di Unity.
"""

import math
import os
import random
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Euler, Matrix

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "PigeonHouse_Cube.blend")
TEX_DIR = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Textures")


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def ensure_collection(name, parent_col=None):
    if name in bpy.data.collections:
        col = bpy.data.collections[name]
    else:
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


def generate_papercraft_textures(tex_dir):
    """Generate clean procedural kraft cardboard, corrugated edge, wire-screen & straw textures."""
    os.makedirs(tex_dir, exist_ok=True)
    size = 512

    def periodic_noise(seed, fx, fy, octaves=4):
        rng = np.random.default_rng(seed)
        acc = np.zeros((size, size), dtype=np.float32)
        amp = 1.0
        amp_sum = 0.0
        for o in range(octaves):
            gx = int(fx * (2 ** o))
            gy = int(fy * (2 ** o))
            grid = rng.random((gy, gx), dtype=np.float32)
            ys = (np.arange(size, dtype=np.float32) * gy) / size
            xs = (np.arange(size, dtype=np.float32) * gx) / size
            y0 = np.floor(ys).astype(int) % gy
            x0 = np.floor(xs).astype(int) % gx
            y1 = (y0 + 1) % gy
            x1 = (x0 + 1) % gx
            wy = (ys - np.floor(ys))[:, None]
            wx = (xs - np.floor(xs))[None, :]
            wy = wy * wy * (3.0 - 2.0 * wy)
            wx = wx * wx * (3.0 - 2.0 * wx)
            top = grid[y0[:, None], x0[None, :]] * (1.0 - wx) + grid[y0[:, None], x1[None, :]] * wx
            bot = grid[y1[:, None], x0[None, :]] * (1.0 - wx) + grid[y1[:, None], x1[None, :]] * wx
            acc += (top * (1.0 - wy) + bot * wy) * amp
            amp_sum += amp
            amp *= 0.5
        return acc / max(1e-6, amp_sum)

    def save_rgba_png(filename, rgba_arr):
        path = os.path.join(tex_dir, filename)
        img = bpy.data.images.new(filename, width=size, height=size, alpha=True)
        # Flip vertically if needed not required for procedural UV, keep consistent
        img.pixels.foreach_set(np.clip(rgba_arr, 0.0, 1.0).ravel())
        img.filepath_raw = path
        img.file_format = "PNG"
        img.save()
        img.filepath = path
        img.source = "FILE"
        img.colorspace_settings.name = "sRGB"
        return img

    # 1. Warm Kraft Cardboard Fiber
    n1 = periodic_noise(11, 8, 22, 4)
    n2 = periodic_noise(12, 32, 32, 3)
    specks = np.where(n2 > 0.78, -0.09, np.where(n2 < 0.20, 0.06, 0.0))
    val = 0.78 + (n1 - 0.5) * 0.12 + specks
    cardboard_rgba = np.ones((size, size, 4), dtype=np.float32)
    cardboard_rgba[:, :, 0] = val * 1.00
    cardboard_rgba[:, :, 1] = val * 0.72
    cardboard_rgba[:, :, 2] = val * 0.42
    tex_cardboard = save_rgba_png("Tex_Ch5_Cardboard_Kraft.png", cardboard_rgba)

    # 2. Corrugated Cardboard Cut-Edge Flutes (sandwich liner + wavy hollow flute core)
    xs = np.linspace(0.0, 28.0 * math.pi, size, dtype=np.float32)[None, :]
    ys = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]
    liner_band = (ys < 0.16) | (ys > 0.84)
    wave_center = 0.5 + 0.25 * np.sin(xs)
    in_wave_wall = np.abs(ys - wave_center) < 0.085
    fiber = periodic_noise(21, 16, 16, 3) * 0.08
    flute_shade = np.where(liner_band, 0.86, np.where(in_wave_wall, 0.78, 0.30)) + (fiber - 0.04)
    flute_rgba = np.ones((size, size, 4), dtype=np.float32)
    flute_rgba[:, :, 0] = flute_shade * 0.96
    flute_rgba[:, :, 1] = flute_shade * 0.68
    flute_rgba[:, :, 2] = flute_shade * 0.38
    tex_flute = save_rgba_png("Tex_Ch5_Cardboard_CorrugatedEdge.png", flute_rgba)

    # 3. Crystal-Clear Acrylic / Fine Wire-Screen Glass (super clear so 3x3 nests & pigeons shine through!)
    gx = (np.arange(size) % 48) < 1
    gy = (np.arange(size) % 48) < 1
    wire_grid = gx[None, :] | gy[:, None]
    glass_rgba = np.ones((size, size, 4), dtype=np.float32)
    glass_rgba[:, :, 0] = np.where(wire_grid, 0.90, 0.88)
    glass_rgba[:, :, 1] = np.where(wire_grid, 0.95, 0.94)
    glass_rgba[:, :, 2] = np.where(wire_grid, 0.98, 0.98)
    glass_rgba[:, :, 3] = np.where(wire_grid, 0.12, 0.03)
    tex_glass = save_rgba_png("Tex_Ch5_FrontScreenGlass.png", glass_rgba)

    # 4. Golden Straw Fiber
    sn1 = periodic_noise(41, 4, 40, 4)
    sn2 = periodic_noise(42, 24, 8, 3)
    s_val = 0.86 + (sn1 - 0.5) * 0.22 + (sn2 - 0.5) * 0.10
    straw_rgba = np.ones((size, size, 4), dtype=np.float32)
    straw_rgba[:, :, 0] = s_val * 1.00
    straw_rgba[:, :, 1] = s_val * 0.78
    straw_rgba[:, :, 2] = s_val * 0.16
    tex_straw = save_rgba_png("Tex_Ch5_StrawGold.png", straw_rgba)

    return {
        "cardboard": tex_cardboard,
        "flute": tex_flute,
        "glass": tex_glass,
        "straw": tex_straw,
    }


def make_material(
    name,
    base_color,
    roughness=0.78,
    metallic=0.0,
    tex_image=None,
    tex_tint=None,
    tex_scale=(1.0, 1.0),
    alpha=1.0,
    use_tex_alpha=False,
    emission=0.0,
):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nodes = nt.nodes
    links = nt.links
    nodes.clear()

    out = nodes.new("ShaderNodeOutputMaterial")
    out.location = (420, 0)
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (120, 0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = alpha
    if "Emission Strength" in bsdf.inputs and emission > 0.0:
        bsdf.inputs["Emission Strength"].default_value = emission
        bsdf.inputs["Emission Color"].default_value = (base_color[0], base_color[1], base_color[2], 1.0)
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    if alpha < 0.99 or use_tex_alpha:
        if hasattr(mat, "blend_method"):
            mat.blend_method = "BLEND"
        if hasattr(mat, "surface_render_method"):
            mat.surface_render_method = "BLENDED"

    if tex_image is not None:
        coord = nodes.new("ShaderNodeTexCoord")
        coord.location = (-540, 0)
        mapping = nodes.new("ShaderNodeMapping")
        mapping.location = (-360, 0)
        mapping.inputs["Scale"].default_value = (tex_scale[0], tex_scale[1], 1.0)
        tex = nodes.new("ShaderNodeTexImage")
        tex.location = (-160, 0)
        tex.image = tex_image
        links.new(coord.outputs["UV"], mapping.inputs["Vector"])
        links.new(mapping.outputs["Vector"], tex.inputs["Vector"])

        if tex_tint is not None:
            mix = nodes.new("ShaderNodeMix")
            mix.data_type = "RGBA"
            mix.blend_type = "MULTIPLY"
            mix.location = (-10, 80)
            mix.inputs["Factor"].default_value = 1.0
            mix.inputs["B"].default_value = (tex_tint[0], tex_tint[1], tex_tint[2], 1.0)
            links.new(tex.outputs["Color"], mix.inputs["A"])
            links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
        else:
            links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])

        if use_tex_alpha and "Alpha" in bsdf.inputs:
            links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
    else:
        bsdf.inputs["Base Color"].default_value = (base_color[0], base_color[1], base_color[2], 1.0)

    return mat


def create_materials(textures):
    return {
        "cardboard": make_material(
            "Mat_Pigeon_Cardboard",
            (0.76, 0.56, 0.34),
            roughness=0.86,
            tex_image=textures["cardboard"],
            tex_tint=(1.0, 0.98, 0.94),
            tex_scale=(1.5, 1.5),
        ),
        "cardboard_dark": make_material(
            "Mat_Pigeon_CardboardDark",
            (0.54, 0.37, 0.20),
            roughness=0.90,
            tex_image=textures["cardboard"],
            tex_tint=(0.74, 0.68, 0.60),
            tex_scale=(1.5, 1.5),
        ),
        "cardboard_crease": make_material(
            "Mat_Pigeon_CardboardCrease",
            (0.36, 0.23, 0.11),
            roughness=0.94,
        ),
        "corrugated_edge": make_material(
            "Mat_Pigeon_CorrugatedEdge",
            (0.68, 0.48, 0.28),
            roughness=0.92,
            tex_image=textures["flute"],
            tex_scale=(3.5, 1.0),
        ),
        "screen_glass": make_material(
            "Mat_Pigeon_FrontScreenGlass",
            (0.88, 0.94, 0.98),
            roughness=0.22,
            tex_image=textures["glass"],
            tex_scale=(1.5, 2.2),
            alpha=0.10,
            use_tex_alpha=True,
        ),
        "straw_gold": make_material(
            "Mat_Pigeon_StrawGold",
            (0.92, 0.74, 0.22),
            roughness=0.82,
            tex_image=textures["straw"],
            tex_scale=(2.0, 2.0),
        ),
        "straw_warm": make_material(
            "Mat_Pigeon_StrawWarm",
            (0.80, 0.58, 0.16),
            roughness=0.88,
            tex_image=textures["straw"],
            tex_tint=(0.86, 0.80, 0.72),
            tex_scale=(2.0, 2.0),
        ),
        "pigeon_white": make_material("Mat_Origami_PigeonWhite", (0.89, 0.90, 0.92), roughness=0.68),
        "pigeon_wing": make_material("Mat_Origami_PigeonWingGrey", (0.56, 0.60, 0.68), roughness=0.72),
        "pigeon_neck": make_material("Mat_Origami_PigeonNeck", (0.68, 0.65, 0.78), roughness=0.65),
        "pigeon_beak": make_material("Mat_Origami_PigeonBeak", (0.94, 0.52, 0.16), roughness=0.55),
        "pigeon_eye": make_material("Mat_Origami_PigeonEye", (0.06, 0.06, 0.08), roughness=0.25),
        "wire_yellow": make_material("Mat_Pigeon_WireGuideYellow", (1.0, 0.86, 0.18), roughness=0.35, emission=0.45),
    }


def apply_box_uv(bm, scale=0.45):
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            v = loop.vert.co
            if az >= ax and az >= ay:
                loop[uv_layer].uv = (v.x * scale, v.y * scale)
            elif ax >= ay:
                loop[uv_layer].uv = (v.y * scale, v.z * scale)
            else:
                loop[uv_layer].uv = (v.x * scale, v.z * scale)


def assign_box_uv_by_thickness(bm, flat_scale=0.35, flute_len_scale=1.6):
    """Put corrugated flute UVs on thin cut-edge faces (mat_index 1) and kraft fiber UVs on wide faces (mat_index 0)."""
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        if f.material_index == 1:
            # Map face local width along U and thickness along V (0..1) so flute strips follow cut edge
            pts = [loop.vert.co for loop in f.loops]
            zs = [p.z for p in pts]
            xs = [p.x for p in pts]
            ys = [p.y for p in pts]
            z_span = max(zs) - min(zs)
            x_span = max(xs) - min(xs)
            y_span = max(ys) - min(ys)
            min_z, max_z = min(zs), max(zs)
            min_x, max_x = min(xs), max(xs)
            min_y, max_y = min(ys), max(ys)
            for loop in f.loops:
                v = loop.vert.co
                if az > 0.7:
                    if x_span < y_span:
                        u = v.y * flute_len_scale
                        vv = (v.x - min_x) / max(1e-4, x_span)
                    else:
                        u = v.x * flute_len_scale
                        vv = (v.y - min_y) / max(1e-4, y_span)
                else:
                    horiz = v.x if ay > ax else v.y
                    if z_span <= min(x_span, y_span) + 0.08 or z_span < 0.25:
                        u = horiz * flute_len_scale
                        vv = (v.z - min_z) / max(1e-4, z_span)
                    else:
                        u = v.z * flute_len_scale
                        vv = ((v.x - min_x) / max(1e-4, x_span)) if ax > ay else ((v.y - min_y) / max(1e-4, y_span))
                loop[uv_layer].uv = (u, vv)
        else:
            for loop in f.loops:
                v = loop.vert.co
                if az >= ax and az >= ay:
                    loop[uv_layer].uv = (v.x * flat_scale, v.y * flat_scale)
                elif ax >= ay:
                    loop[uv_layer].uv = (v.y * flat_scale, v.z * flat_scale)
                else:
                    loop[uv_layer].uv = (v.x * flat_scale, v.z * flat_scale)


def add_beveled_cardboard_slab(bm, x0, x1, y0, y1, z0, z1, bevel=0.012, edge_mat_on_thin=True):
    """Create a slightly beveled cardboard slab with thin cut edges assigned to corrugated_edge mat index 1."""
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    cx, cy, cz = 0.5 * (x0 + x1), 0.5 * (y0 + y1), 0.5 * (z0 + z1)
    sx, sy, sz = (x1 - x0), (y1 - y0), (z1 - z0)
    for v in verts:
        v.co.x = cx + v.co.x * sx
        v.co.y = cy + v.co.y * sy
        v.co.z = cz + v.co.z * sz

    geom = list({e for v in verts for e in v.link_edges})
    faces = list({f for v in verts for f in v.link_faces})

    dims = sorted([sx, sy, sz])
    thin_thresh = dims[0] + 0.02
    for f in faces:
        n = f.normal
        # Identify which axis this face points along
        span_u = sy if abs(n.x) > 0.5 else sx
        span_v = sy if abs(n.z) > 0.5 else sz
        is_thin_edge = min(span_u, span_v) <= thin_thresh and max(sx, sy, sz) > dims[0] * 1.5
        f.material_index = 1 if (edge_mat_on_thin and is_thin_edge) else 0

    if bevel > 0.0:
        bmesh.ops.bevel(
            bm,
            geom=geom,
            offset=min(bevel, dims[0] * 0.22),
            segments=1,
            affect="EDGES",
            clamp_overlap=True,
        )
    return verts


def create_mesh_object(name, bm, mats_list, parent=None, col=None, location=(0, 0, 0), rotation=(0, 0, 0), smooth=False):
    mesh = bpy.data.meshes.new(f"{name}_Mesh")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    for m in mats_list:
        mesh.materials.append(m)

    if smooth:
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    else:
        mesh.polygons.foreach_set("use_smooth", [False] * len(mesh.polygons))

    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rotation
    if parent is not None:
        obj.parent = parent
    link_obj(obj, col)
    return obj


def build_creased_cardboard_wall_mesh(name, width, height, thick, facing_axis, mats, parent, col, location):
    """Build a side cardboard panel whose outer face has the signature 8-triangle origami star/cross crease lines."""
    bm = bmesh.new()
    # Main inner structural slab slightly recessed on exterior so 8 outer creased triangular facets sit cleanly
    add_beveled_cardboard_slab(
        bm,
        x0=-thick * 0.65 if facing_axis == "+X" else (-thick * 0.35 if facing_axis == "-X" else -width * 0.5),
        x1=thick * 0.35 if facing_axis == "+X" else (thick * 0.65 if facing_axis == "-X" else width * 0.5),
        y0=-width * 0.5 if facing_axis in ("+X", "-X") else -thick,
        y1=width * 0.5 if facing_axis in ("+X", "-X") else 0.0,
        z0=0.0,
        z1=height,
        bevel=0.010,
        edge_mat_on_thin=True,
    )

    # Outer star-crease beveled cardboard facets (like right side of cube in reference image)
    if facing_axis in ("+X", "-X"):
        sign = 1.0 if facing_axis == "+X" else -1.0
        base_x = thick * 0.35 if sign > 0 else -thick * 0.35
        outer_x = base_x + sign * (thick * 0.65)
        hw = width * 0.5 - 0.06
        cz = height * 0.5
        margin_z = 0.06
        perimeter_pts = [
            (-hw, margin_z),
            (0.0, margin_z),
            (hw, margin_z),
            (hw, cz),
            (hw, height - margin_z),
            (0.0, height - margin_z),
            (-hw, height - margin_z),
            (-hw, cz),
        ]
        # 8 triangular facets separated slightly around center hub (0, cz) for crisp crease shadows
        c2d = Vector((0.0, cz))
        for i in range(8):
            p1 = Vector(perimeter_pts[i])
            p2 = Vector(perimeter_pts[(i + 1) % 8])
            # Shrink triangle slightly toward its centroid to create deep crisp fold crease grooves
            tri_center = (c2d + p1 + p2) / 3.0
            a = c2d.lerp(tri_center, 0.055)
            b = p1.lerp(tri_center, 0.035)
            c = p2.lerp(tri_center, 0.035)

            vb0 = bm.verts.new((base_x, a.x, a.y))
            vb1 = bm.verts.new((base_x, b.x, b.y))
            vb2 = bm.verts.new((base_x, c.x, c.y))
            vt0 = bm.verts.new((outer_x, a.x, a.y))
            vt1 = bm.verts.new((outer_x, b.x, b.y))
            vt2 = bm.verts.new((outer_x, c.x, c.y))

            bm.faces.new((vt0, vt1, vt2) if sign > 0 else (vt0, vt2, vt1)).material_index = 0
            bm.faces.new((vb0, vb2, vb1) if sign > 0 else (vb0, vb1, vb2)).material_index = 2
            for s0, s1 in ((0, 1), (1, 2), (2, 0)):
                vb_l = (vb0, vb1, vb2)
                vt_l = (vt0, vt1, vt2)
                bm.faces.new((vb_l[s0], vb_l[s1], vt_l[s1], vt_l[s0])).material_index = 2

    assign_box_uv_by_thickness(bm)
    return create_mesh_object(
        name,
        bm,
        [mats["cardboard"], mats["corrugated_edge"], mats["cardboard_crease"]],
        parent=parent,
        col=col,
        location=location,
        smooth=False,
    )


def build_straw_nest(name, radius, mats, parent, col, location, seed=1):
    """Build a lush papercraft golden straw nest with woven torus cup + crisscrossing straw blades."""
    rng = random.Random(seed)
    bm = bmesh.new()

    # Low-poly cupped straw nest base
    rings = 4
    segs = 12
    ring_radii = [radius * 0.35, radius * 0.72, radius * 0.96, radius * 0.80]
    ring_z = [0.02, 0.04, 0.14, 0.11]
    vert_rings = []
    for r_i, (rad, zz) in enumerate(zip(ring_radii, ring_z)):
        loop = []
        for s in range(segs):
            ang = (2.0 * math.pi * s) / segs + r_i * 0.14
            jitter_r = rad * (1.0 + rng.uniform(-0.08, 0.08))
            jitter_z = zz + rng.uniform(-0.015, 0.018)
            loop.append(bm.verts.new((math.cos(ang) * jitter_r, math.sin(ang) * jitter_r, jitter_z)))
        vert_rings.append(loop)

    bm.faces.new(vert_rings[0]).material_index = 1
    for r_i in range(rings - 1):
        for s in range(segs):
            ns = (s + 1) % segs
            f = bm.faces.new((vert_rings[r_i][s], vert_rings[r_i][ns], vert_rings[r_i + 1][ns], vert_rings[r_i + 1][s]))
            f.material_index = 0 if r_i >= 1 else 1

    # Crisscrossing straw blades around the rim for unmistakable golden straw nest silhouette
    num_blades = 20
    for b_i in range(num_blades):
        ang = (2.0 * math.pi * b_i) / num_blades + rng.uniform(-0.18, 0.18)
        tang = ang + math.pi * 0.5 + rng.uniform(-0.35, 0.35)
        r_mid = radius * rng.uniform(0.76, 1.02)
        z_mid = rng.uniform(0.08, 0.16)
        blade_len = radius * rng.uniform(0.48, 0.74)
        blade_w = 0.028
        blade_h = 0.018

        mat_rot = Euler((rng.uniform(-0.22, 0.25), rng.uniform(-0.18, 0.18), tang), "XYZ").to_matrix().to_4x4()
        mat_trans = Matrix.Translation((math.cos(ang) * r_mid, math.sin(ang) * r_mid, z_mid))
        xform = mat_trans @ mat_rot

        res = bmesh.ops.create_cube(bm, size=1.0)
        for v in res["verts"]:
            v.co = xform @ Vector((v.co.x * blade_len, v.co.y * blade_w, v.co.z * blade_h))
        b_faces = {f for v in res["verts"] for f in v.link_faces}
        m_idx = 0 if (b_i % 3 != 0) else 1
        for f in b_faces:
            f.material_index = m_idx

    apply_box_uv(bm, scale=0.9)
    return create_mesh_object(
        name,
        bm,
        [mats["straw_gold"], mats["straw_warm"]],
        parent=parent,
        col=col,
        location=location,
        smooth=False,
    )


def build_origami_pigeon(name, scale, flying, mats, parent, col, location, rotation=(0, 0, 0)):
    """Craft an authentic faceted low-poly origami paper pigeon (resting or flying pose)."""
    bm = bmesh.new()

    def add_faceted_wedge(pts_and_faces, mat_idx, xform=None):
        bm_verts = []
        for p in pts_and_faces[0]:
            v_co = Vector(p) * scale
            if xform is not None:
                v_co = xform @ v_co
            bm_verts.append(bm.verts.new(v_co))
        for f_idx in pts_and_faces[1]:
            face_verts = [bm_verts[k] for k in f_idx]
            try:
                f = bm.faces.new(face_verts)
                f.material_index = mat_idx
            except ValueError:
                pass

    # Material indices: 0 = white/light grey, 1 = slate grey wing/tail, 2 = neck lavender/grey, 3 = beak orange, 4 = eye black
    # 1. Plump folded paper body (nose toward -Y, tail toward +Y)
    body_verts = [
        (0.00, -0.30, 0.24),   # 0 chest front top
        (0.00, -0.24, 0.04),   # 1 chest front bottom
        (-0.15, -0.02, 0.18),  # 2 mid left
        (0.15, -0.02, 0.18),   # 3 mid right
        (0.00, -0.02, 0.02),   # 4 belly bottom
        (0.00, 0.04, 0.26),    # 5 back ridge
        (-0.09, 0.26, 0.16),   # 6 rear left
        (0.09, 0.26, 0.16),    # 7 rear right
        (0.00, 0.30, 0.09),    # 8 tail base
    ]
    body_faces = [
        (0, 2, 1), (0, 1, 3),
        (0, 5, 2), (0, 3, 5),
        (1, 2, 4), (1, 4, 3),
        (2, 5, 6), (3, 7, 5),
        (2, 6, 4), (3, 4, 7),
        (5, 7, 6), (6, 7, 8), (6, 8, 4), (7, 4, 8),
    ]
    add_faceted_wedge((body_verts, body_faces), 0)

    # 2. Angled folded tail fan
    tail_verts = [
        (-0.07, 0.24, 0.14),
        (0.07, 0.24, 0.14),
        (0.00, 0.26, 0.10),
        (-0.12, 0.50, 0.27),
        (0.12, 0.50, 0.27),
        (0.00, 0.52, 0.23),
    ]
    tail_faces = [
        (0, 1, 4, 3), (0, 3, 5, 2), (1, 2, 5, 4), (3, 4, 5), (0, 2, 1),
    ]
    add_faceted_wedge((tail_verts, tail_faces), 1)

    # 3. Neck & Angled Origami Head
    neck_verts = [
        (-0.08, -0.22, 0.20),
        (0.08, -0.22, 0.20),
        (0.00, -0.10, 0.24),
        (-0.07, -0.24, 0.34),
        (0.07, -0.24, 0.34),
        (0.00, -0.13, 0.35),
    ]
    neck_faces = [
        (0, 1, 4, 3), (0, 3, 5, 2), (1, 2, 5, 4), (3, 4, 5), (0, 2, 1),
    ]
    add_faceted_wedge((neck_verts, neck_faces), 2)

    head_verts = [
        (-0.075, -0.25, 0.33),
        (0.075, -0.25, 0.33),
        (0.00, -0.13, 0.34),
        (0.00, -0.32, 0.41),  # forehead top
        (-0.05, -0.20, 0.44),
        (0.05, -0.20, 0.44),
        (0.00, -0.33, 0.35),  # beak root
    ]
    head_faces = [
        (0, 6, 3), (1, 3, 6), (0, 3, 4), (1, 5, 3), (3, 5, 4),
        (0, 4, 2), (1, 2, 5), (4, 5, 2), (0, 2, 1), (0, 1, 6),
    ]
    add_faceted_wedge((head_verts, head_faces), 0)

    # 4. Crisp Orange Beak pointing forward (-Y)
    beak_verts = [
        (-0.025, -0.32, 0.365),
        (0.025, -0.32, 0.365),
        (0.00, -0.32, 0.335),
        (0.00, -0.43, 0.345),
    ]
    beak_faces = [(0, 1, 3), (0, 3, 2), (1, 2, 3), (0, 2, 1)]
    add_faceted_wedge((beak_verts, beak_faces), 3)

    # 5. Tiny Black Origami Eyes on left/right cheeks
    for side in (-1.0, 1.0):
        res_eye = bmesh.ops.create_cube(bm, size=0.026 * scale)
        for v in res_eye["verts"]:
            v.co += Vector((side * 0.062, -0.245, 0.385)) * scale
        for f in {f for v in res_eye["verts"] for f in v.link_faces}:
            f.material_index = 4

    # 6. Wings: either tucked at sides (resting) or dramatic spread origami wings (flying)
    for side in (-1.0, 1.0):
        if flying:
            wing_verts = [
                (side * 0.08, -0.10, 0.24),
                (side * 0.08, 0.16, 0.22),
                (side * 0.36, -0.02, 0.48),
                (side * 0.62, 0.14, 0.56),
                (side * 0.44, 0.22, 0.38),
                (side * 0.08, 0.02, 0.18),
            ]
            wing_faces = [
                (0, 2, 4, 1) if side > 0 else (0, 1, 4, 2),
                (2, 3, 4) if side > 0 else (2, 4, 3),
                (0, 5, 2) if side > 0 else (0, 2, 5),
                (1, 4, 5) if side > 0 else (1, 5, 4),
            ]
            add_faceted_wedge((wing_verts, wing_faces), 1)
        else:
            wing_verts = [
                (side * 0.12, -0.10, 0.23),
                (side * 0.17, -0.04, 0.11),
                (side * 0.11, 0.28, 0.20),
                (side * 0.05, 0.34, 0.14),
                (side * 0.09, 0.06, 0.26),
            ]
            wing_faces = [
                (0, 1, 3, 2) if side > 0 else (0, 2, 3, 1),
                (0, 2, 4) if side > 0 else (0, 4, 2),
                (2, 3, 4) if side > 0 else (2, 4, 3),
            ]
            add_faceted_wedge((wing_verts, wing_faces), 1)

    apply_box_uv(bm, scale=1.2)
    return create_mesh_object(
        name,
        bm,
        [
            mats["pigeon_white"],
            mats["pigeon_wing"],
            mats["pigeon_neck"],
            mats["pigeon_beak"],
            mats["pigeon_eye"],
        ],
        parent=parent,
        col=col,
        location=location,
        rotation=rotation,
        smooth=False,
    )


def build_pigeon_house_cube():
    clear_scene()
    textures = generate_papercraft_textures(TEX_DIR)
    mats = create_materials(textures)

    col_wire = ensure_collection("00_Wireframe_Initial")
    col_base = ensure_collection("01_Base_Platform")
    col_shell = ensure_collection("02_Outer_Folding_Shell")
    col_interior = ensure_collection("03_Interior_Cubbies_Straw")
    col_pigeons = ensure_collection("04_Origami_Pigeons")

    root = bpy.data.objects.new("PigeonHouse_Cube_Root", None)
    link_obj(root, col_base)

    # Cube geometry constants (matches clean 3.2m scale for Unity split-screen visibility)
    cube_size = 3.20
    half = cube_size * 0.5        # 1.60
    plat_top_z = 0.18              # Platform top height
    thick = 0.11                   # Cardboard wall thickness

    # =========================================================================
    # 1. PLATFORM ALAS KARDUS BERLAPIS (Layered Corrugated Deck Platform)
    # =========================================================================
    bm_plat = bmesh.new()
    add_beveled_cardboard_slab(bm_plat, -2.05, 2.05, -2.05, 2.05, 0.0, plat_top_z, bevel=0.015, edge_mat_on_thin=True)
    # Lower layered trim skirt for authentic thick double-corrugated craft base
    add_beveled_cardboard_slab(bm_plat, -2.09, 2.09, -2.09, 2.09, 0.0, 0.08, bevel=0.010, edge_mat_on_thin=True)
    assign_box_uv_by_thickness(bm_plat, flat_scale=0.35, flute_len_scale=1.5)
    create_mesh_object(
        "Base_Platform_Cardboard",
        bm_plat,
        [mats["cardboard_dark"], mats["corrugated_edge"]],
        parent=root,
        col=col_base,
        location=(0, 0, 0),
    )

    # =========================================================================
    # 0. WIREFRAME GARIS PUTUS-PUTUS AWAL (Dashed Footprint Guide)
    # =========================================================================
    bm_wire = bmesh.new()
    y_bot = plat_top_z + 0.01
    y_top = plat_top_z + cube_size
    edges = [
        ((-half, -half, y_bot), (half, -half, y_bot)),
        ((half, -half, y_bot), (half, half, y_bot)),
        ((half, half, y_bot), (-half, half, y_bot)),
        ((-half, half, y_bot), (-half, -half, y_bot)),
        ((-half, -half, y_top), (half, -half, y_top)),
        ((half, -half, y_top), (half, half, y_top)),
        ((half, half, y_top), (-half, half, y_top)),
        ((-half, half, y_top), (-half, -half, y_top)),
        ((-half, -half, y_bot), (-half, -half, y_top)),
        ((half, -half, y_bot), (half, -half, y_top)),
        ((half, half, y_bot), (half, half, y_top)),
        ((-half, half, y_bot), (-half, half, y_top)),
    ]
    for p0, p1 in edges:
        v0 = Vector(p0)
        v1 = Vector(p1)
        direction = (v1 - v0).normalized()
        rot_q = direction.to_track_quat("Z", "Y").to_matrix().to_4x4()
        for k in range(5):
            center = v0.lerp(v1, (k + 0.5) / 5.0)
            res = bmesh.ops.create_cube(bm_wire, size=1.0)
            xform = Matrix.Translation(center) @ rot_q
            for v in res["verts"]:
                v.co = xform @ Vector((v.co.x * 0.055, v.co.y * 0.055, v.co.z * (cube_size / 5.0 * 0.55)))
    apply_box_uv(bm_wire)
    create_mesh_object(
        "Wireframe_DashedOutline",
        bm_wire,
        [mats["wire_yellow"]],
        parent=root,
        col=col_wire,
    )

    # =========================================================================
    # 2. KEENAM SISI PAPAN KARDUS DENGAN PIVOT LIPATAN 90 DERAJAT
    # =========================================================================
    # Wall height leaves clean headroom for the top flaps so total assembled height = cube_size (zero Z-fighting)
    wall_h = cube_size - thick

    # 2a. Alas Bawah Kubus (Wall_Bottom)
    bm_bot = bmesh.new()
    add_beveled_cardboard_slab(bm_bot, -half, half, -half, half, 0.0, thick, bevel=0.010, edge_mat_on_thin=True)
    assign_box_uv_by_thickness(bm_bot)
    create_mesh_object(
        "Pivot_Wall_Bottom",
        bm_bot,
        [mats["cardboard"], mats["corrugated_edge"]],
        parent=root,
        col=col_shell,
        location=(0, 0, plat_top_z),
    )

    # 2b. Dinding Belakang (Pivot di rusuk belakang y=+half, z=plat_top_z)
    bm_back = bmesh.new()
    add_beveled_cardboard_slab(bm_back, -half, half, -thick, 0.0, 0.0, wall_h, bevel=0.010, edge_mat_on_thin=True)
    assign_box_uv_by_thickness(bm_back)
    create_mesh_object(
        "Pivot_Wall_Back",
        bm_back,
        [mats["cardboard"], mats["corrugated_edge"]],
        parent=root,
        col=col_shell,
        location=(0.0, half, plat_top_z),
    )

    # 2c. Dinding Kiri & Kanan dengan pola lipatan X/Bintang Papercraft (seperti foto referensi)
    build_creased_cardboard_wall_mesh(
        "Pivot_Wall_Left",
        width=cube_size,
        height=wall_h,
        thick=thick,
        facing_axis="-X",
        mats=mats,
        parent=root,
        col=col_shell,
        location=(-half, 0.0, plat_top_z),
    )
    build_creased_cardboard_wall_mesh(
        "Pivot_Wall_Right",
        width=cube_size,
        height=wall_h,
        thick=thick,
        facing_axis="+X",
        mats=mats,
        parent=root,
        col=col_shell,
        location=(half, 0.0, plat_top_z),
    )

    # 2d. Dinding Depan (Pivot di rusuk depan y=-half, z=plat_top_z)
    # Terdiri dari bingkai kardus depan + tiang tengah + 2 kaca/kasa semi-transparan!
    front_pivot = bpy.data.objects.new("Pivot_Wall_Front", None)
    front_pivot.location = (0.0, -half, plat_top_z)
    front_pivot.parent = root
    link_obj(front_pivot, col_shell)

    bm_fframe = bmesh.new()
    frame_w = 0.22
    center_bar_w = 0.14
    # Bingkai kiri, kanan, bawah, atas, & palang tengah (semua lokal thdp Pivot_Wall_Front)
    add_beveled_cardboard_slab(bm_fframe, -half, -half + frame_w, 0.0, thick, 0.0, wall_h, bevel=0.010)
    add_beveled_cardboard_slab(bm_fframe, half - frame_w, half, 0.0, thick, 0.0, wall_h, bevel=0.010)
    add_beveled_cardboard_slab(bm_fframe, -half + frame_w, half - frame_w, 0.0, thick, 0.0, frame_w, bevel=0.010)
    add_beveled_cardboard_slab(bm_fframe, -half + frame_w, half - frame_w, 0.0, thick, wall_h - frame_w, wall_h, bevel=0.010)
    add_beveled_cardboard_slab(bm_fframe, -center_bar_w * 0.5, center_bar_w * 0.5, 0.0, thick, frame_w, wall_h - frame_w, bevel=0.008)
    assign_box_uv_by_thickness(bm_fframe)
    create_mesh_object(
        "Wall_Front_CardboardFrame",
        bm_fframe,
        [mats["cardboard"], mats["corrugated_edge"]],
        parent=front_pivot,
        col=col_shell,
    )

    # 2 Panel Kaca/Kasa Semi-Transparan di bukaan kiri & kanan bingkai depan
    bm_fglass = bmesh.new()
    # Left pane
    add_beveled_cardboard_slab(bm_fglass, -half + frame_w, -center_bar_w * 0.5, thick * 0.35, thick * 0.62, frame_w, wall_h - frame_w, bevel=0.0, edge_mat_on_thin=False)
    # Right pane
    add_beveled_cardboard_slab(bm_fglass, center_bar_w * 0.5, half - frame_w, thick * 0.35, thick * 0.62, frame_w, wall_h - frame_w, bevel=0.0, edge_mat_on_thin=False)
    apply_box_uv(bm_fglass, scale=0.65)
    create_mesh_object(
        "Wall_Front_ScreenGlass",
        bm_fglass,
        [mats["screen_glass"]],
        parent=front_pivot,
        col=col_shell,
    )

    # 2e. Tutup Atas Kardus 2 Daun (duduk rapi di atas wall_h dengan tepi corrugated simetris)
    for is_left in (True, False):
        flap_name = "Pivot_Top_Flap_Left" if is_left else "Pivot_Top_Flap_Right"
        px = -half if is_left else half
        bm_top = bmesh.new()
        x_start = 0.0 if is_left else -(half - 0.012)
        x_end = (half - 0.012) if is_left else 0.0
        # Two half-panels front & back with small cross-crease gap in middle Y=0
        add_beveled_cardboard_slab(bm_top, x_start, x_end, -half, -0.010, 0.0, thick, bevel=0.010)
        add_beveled_cardboard_slab(bm_top, x_start, x_end, 0.010, half, 0.0, thick, bevel=0.010)
        assign_box_uv_by_thickness(bm_top)
        create_mesh_object(
            flap_name,
            bm_top,
            [mats["cardboard"], mats["corrugated_edge"]],
            parent=root,
            col=col_shell,
            location=(px, 0.0, plat_top_z + wall_h),
        )

    # =========================================================================
    # 3. INTERIOR TAHAP 2: RAK SEKAT 3x3 & 9 SARANG JERAMI EMAS
    # =========================================================================
    interior_root = bpy.data.objects.new("Interior_CubbyGrid_3x3", None)
    interior_root.location = (0.0, 0.0, plat_top_z)
    interior_root.parent = root
    link_obj(interior_root, col_interior)

    inner_half_x = half - thick - 0.02   # 1.47
    inner_y_front = -half + thick + 0.06 # recessed behind glass frame
    inner_y_back = half - thick - 0.02
    inner_z_bot = thick
    inner_z_top = wall_h - 0.01
    shelf_thick = 0.065

    col_xs = [-inner_half_x / 3.0, inner_half_x / 3.0]     # 2 vertical dividers -> 3 columns
    row_zs = [
        inner_z_bot + (inner_z_top - inner_z_bot) / 3.0,
        inner_z_bot + 2.0 * (inner_z_top - inner_z_bot) / 3.0,
    ]

    bm_grid = bmesh.new()
    for cx in col_xs:
        add_beveled_cardboard_slab(
            bm_grid,
            cx - shelf_thick * 0.5, cx + shelf_thick * 0.5,
            inner_y_front, inner_y_back,
            inner_z_bot, inner_z_top,
            bevel=0.006,
        )
    for rz in row_zs:
        add_beveled_cardboard_slab(
            bm_grid,
            -inner_half_x, inner_half_x,
            inner_y_front, inner_y_back,
            rz - shelf_thick * 0.5, rz + shelf_thick * 0.5,
            bevel=0.006,
        )
    assign_box_uv_by_thickness(bm_grid, flat_scale=0.45, flute_len_scale=2.0)
    create_mesh_object(
        "Cubby_Shelves_3x3",
        bm_grid,
        [mats["cardboard_dark"], mats["corrugated_edge"]],
        parent=interior_root,
        col=col_interior,
    )

    # Compute center positions for each of the 3x3 = 9 cubby compartments (world/root space relative to plat_top_z)
    cubby_col_centers = [-inner_half_x * 2.0 / 3.0, 0.0, inner_half_x * 2.0 / 3.0]
    cubby_floor_zs = [
        inner_z_bot,
        row_zs[0] + shelf_thick * 0.5,
        row_zs[1] + shelf_thick * 0.5,
    ]

    nests_root = bpy.data.objects.new("StrawNests_Group", None)
    nests_root.location = (0.0, 0.0, plat_top_z)
    nests_root.parent = root
    link_obj(nests_root, col_interior)

    nest_positions = {}
    nest_idx = 1
    for r_i, fz in enumerate(cubby_floor_zs):
        for c_i, cx in enumerate(cubby_col_centers):
            ny = -0.68 + ((r_i + c_i) % 2) * 0.12
            pos = (cx, ny, fz)
            build_straw_nest(
                f"StrawNest_{nest_idx:02d}",
                radius=0.41,
                mats=mats,
                parent=nests_root,
                col=col_interior,
                location=pos,
                seed=100 + nest_idx * 7,
            )
            nest_positions[(r_i, c_i)] = (cx, ny, plat_top_z + fz + 0.08)
            nest_idx += 1

    # =========================================================================
    # 4. KAWANAN MERPATI KERTAS ORIGAMI (SARANG, ATAP, & TERBANG KELUAR)
    # =========================================================================
    pigeons_nest_root = bpy.data.objects.new("OrigamiPigeons_Nest", None)
    pigeons_nest_root.parent = root
    link_obj(pigeons_nest_root, col_pigeons)

    # 5 nesting origami pigeons placed in cubbies (bottom-left, mid-left, mid-center, top-center, bottom-right)
    nest_slots = [
        ((0, 0), 0.72, math.radians(-18)),
        ((1, 0), 0.74, math.radians(14)),
        ((1, 1), 0.76, math.radians(-10)),
        ((2, 1), 0.72, math.radians(25)),
        ((0, 2), 0.72, math.radians(16)),
    ]
    for idx, (slot, sc, yaw) in enumerate(nest_slots, start=1):
        nx, ny, nz = nest_positions[slot]
        build_origami_pigeon(
            f"Pigeon_Nest_{idx:02d}",
            scale=sc,
            flying=False,
            mats=mats,
            parent=pigeons_nest_root,
            col=col_pigeons,
            location=(nx, ny, nz),
            rotation=(0.0, 0.0, yaw),
        )

    pigeons_roof_root = bpy.data.objects.new("OrigamiPigeons_Roof", None)
    pigeons_roof_root.parent = root
    link_obj(pigeons_roof_root, col_pigeons)

    roof_z = plat_top_z + cube_size + 0.005
    roof_specs = [
        ((-1.05, 0.55, roof_z), 0.78, -0.55),
        ((0.45, -0.82, roof_z), 0.80, 0.40),
        ((-0.25, 0.92, roof_z), 0.76, -0.20),
    ]
    for idx, (loc, sc, yaw) in enumerate(roof_specs, start=1):
        build_origami_pigeon(
            f"Pigeon_Roof_{idx:02d}",
            scale=sc,
            flying=False,
            mats=mats,
            parent=pigeons_roof_root,
            col=col_pigeons,
            location=loc,
            rotation=(0.0, 0.0, yaw),
        )

    pigeons_fly_root = bpy.data.objects.new("OrigamiPigeons_Flying", None)
    pigeons_fly_root.parent = root
    link_obj(pigeons_fly_root, col_pigeons)

    # Ascending curved flock flying up and outward from roof toward the village below/side
    fly_specs = [
        ((0.55, -0.20, roof_z + 0.75), 0.78, (0.28, -0.18, -0.75)),
        ((1.15, 0.45, roof_z + 1.38), 0.80, (0.22, -0.20, -1.05)),
        ((0.25, 0.65, roof_z + 1.85), 0.76, (0.18, 0.14, -1.25)),
        ((1.65, 1.05, roof_z + 2.25), 0.82, (0.20, -0.10, -1.35)),
    ]
    for idx, (loc, sc, rot) in enumerate(fly_specs, start=1):
        build_origami_pigeon(
            f"Pigeon_Flying_{idx:02d}",
            scale=sc,
            flying=True,
            mats=mats,
            parent=pigeons_fly_root,
            col=col_pigeons,
            location=loc,
            rotation=rot,
        )

    # Keep wireframe collection hidden by default in viewport so assembled papercraft house is crystal clear;
    # Unity can activate Wireframe_DashedOutline individually when Stage 1 is incomplete.
    col_wire.hide_viewport = True
    col_wire.hide_render = True

    setup_preview_scene()

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[gen_pigeon_house_cube] Saved editable .blend (NO FBX exported yet) -> {BLEND_PATH}")


def setup_preview_scene():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if hasattr(bpy.types, "ShaderNode") else "BLENDER_EEVEE"

    world = bpy.data.worlds.new("Preview_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.72, 0.86, 0.96, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    sun_data = bpy.data.lights.new(name="Preview_Sun", type="SUN")
    sun_data.energy = 3.2
    sun_obj = bpy.data.objects.new(name="Preview_Sun", object_data=sun_data)
    bpy.context.scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(48), math.radians(14), math.radians(-38))

    fill_data = bpy.data.lights.new(name="Preview_FillLight", type="AREA")
    fill_data.energy = 320.0
    fill_data.size = 4.5
    fill_obj = bpy.data.objects.new(name="Preview_FillLight", object_data=fill_data)
    bpy.context.scene.collection.objects.link(fill_obj)
    fill_obj.location = (0.2, -6.2, 2.2)
    fill_dir = Vector((0.0, 0.0, 1.8)) - fill_obj.location
    fill_obj.rotation_euler = fill_dir.to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new(name="Preview_Cam")
    cam_obj = bpy.data.objects.new(name="Preview_Cam", object_data=cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    cam_obj.location = (7.2, -10.8, 6.4)
    direction = Vector((0.35, 0.15, 2.75)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam_obj

    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        if space.region_3d is not None:
                            space.region_3d.view_perspective = "CAMERA"


if globals().get("__name__", "__main__") == "__main__":
    build_pigeon_house_cube()
