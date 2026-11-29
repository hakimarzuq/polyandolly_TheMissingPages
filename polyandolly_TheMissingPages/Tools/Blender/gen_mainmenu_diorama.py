"""Generator model 3D Blender 4.5 untuk Background Diorama Main Menu & Press Any Key:
Poly & Olly: The Missing Pages — Tearaway Tactile Papercraft Castle, Winding S-Curve Kraft Road,
Origami Pine Trees, Scalloped Paper Bushes, Concentric Sun & Fluffy 3D Paper Clouds.

Aturan Approval Gate (.agents/rules/blender-approval-gate.md):
- Script ini HANYA menyimpan file .blend editable di Tools/Blender/MainMenu_Diorama.blend
  dan TIDAK mengekspor .fbx ke Assets/ sebelum user memberi persetujuan eksplisit ("oke" / "approve").
- Setiap kelompok objek (Col_Castle, Col_Landscape, Col_Foliage, Col_Sky_Sun_Clouds, Col_Markers)
  terorganisir rapi agar mudah diinspeksi & diedit manual oleh user di Blender 4.5.
"""

import argparse
import math
import os
import sys
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Euler, Matrix

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "MainMenu_Diorama.blend")
TEX_DIR = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Textures", "MainMenu")


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(description="Generate MainMenu_Diorama.blend in Blender 4.5")
    parser.add_argument("--preview-render", default="", help="Optional path to render a 16:9 preview PNG")
    return parser.parse_args(argv)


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


def srgb_to_linear(rgb):
    def ch(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (ch(rgb[0]), ch(rgb[1]), ch(rgb[2]))


def hex_to_linear(hex_str):
    h = hex_str.lstrip("#")
    return srgb_to_linear((int(h[0:2], 16) / 255.0, int(h[2:4], 16) / 255.0, int(h[4:6], 16) / 255.0))


def set_flat_shading(obj):
    if obj.type != "MESH" or obj.data is None:
        return
    for poly in obj.data.polygons:
        poly.use_smooth = False


def set_smooth_shading(obj):
    if obj.type != "MESH" or obj.data is None:
        return
    for poly in obj.data.polygons:
        poly.use_smooth = True


# =============================================================================
# PROCEDURAL TEARAWAY PAPERCRAFT TEXTURES (Voronoi Crumpled Paper + Kraft Grain)
# =============================================================================

def generate_papercraft_textures(tex_dir):
    os.makedirs(tex_dir, exist_ok=True)
    size = 512

    def voronoi_crumpled(seed, cells=10, crease_strength=0.35):
        rng = np.random.default_rng(seed)
        pts_x = (np.arange(cells)[None, :] + rng.uniform(0.15, 0.85, (cells, cells))) / cells
        pts_y = (np.arange(cells)[:, None] + rng.uniform(0.15, 0.85, (cells, cells))) / cells
        tilts = rng.uniform(-1.0, 1.0, (cells, cells)).astype(np.float32)

        ys = np.linspace(0.0, 1.0, size, endpoint=False, dtype=np.float32)[:, None]
        xs = np.linspace(0.0, 1.0, size, endpoint=False, dtype=np.float32)[None, :]
        gx = (xs * cells).astype(np.int32)
        gy = (ys * cells).astype(np.int32)

        d1 = np.full((size, size), 1e9, dtype=np.float32)
        d2 = np.full((size, size), 1e9, dtype=np.float32)
        t1 = np.zeros((size, size), dtype=np.float32)
        t2 = np.zeros((size, size), dtype=np.float32)

        for dy in (-1, 0, 1):
            ny = (gy + dy) % cells
            for dx in (-1, 0, 1):
                nx = (gx + dx) % cells
                px = pts_x[ny, nx]
                py = pts_y[ny, nx]
                # Periodic wrap difference
                ddx = xs - px
                ddx = ddx - np.round(ddx)
                ddy = ys - py
                ddy = ddy - np.round(ddy)
                dist = np.sqrt(ddx * ddx + ddy * ddy)
                tilt = tilts[ny, nx]

                closer1 = dist < d1
                closer2 = (~closer1) & (dist < d2)

                d2 = np.where(closer1, d1, np.where(closer2, dist, d2))
                t2 = np.where(closer1, t1, np.where(closer2, tilt, t2))
                d1 = np.where(closer1, dist, d1)
                t1 = np.where(closer1, tilt, t1)

        edge = d2 - d1
        crease = np.exp(-edge * cells * 6.0)
        sign = np.where(t1 > t2, 1.0, -0.85)
        return t1 * 0.65 + crease * crease_strength * sign

    def save_rgba_png(filename, rgba_arr):
        path = os.path.join(tex_dir, filename)
        img = bpy.data.images.new(filename, width=size, height=size, alpha=True)
        img.pixels.foreach_set(np.clip(rgba_arr, 0.0, 1.0).ravel())
        img.filepath_raw = path
        img.file_format = "PNG"
        img.save()
        img.filepath = path
        img.source = "FILE"
        img.colorspace_settings.name = "sRGB"
        return img

    rng = np.random.default_rng(701)
    grain = rng.uniform(-0.02, 0.02, (size, size)).astype(np.float32)

    # 1. Crumpled Sky Blue Paper (rich storybook Tearaway cerulean)
    c_sky = voronoi_crumpled(101, cells=8, crease_strength=0.42) * 0.7 + voronoi_crumpled(102, cells=16, crease_strength=0.28) * 0.3
    ys_grad = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]
    sky_rgba = np.ones((size, size, 4), dtype=np.float32)
    sky_rgba[:, :, 0] = 0.38 + (1.0 - ys_grad) * 0.16 + c_sky * 0.065 + grain
    sky_rgba[:, :, 1] = 0.65 + (1.0 - ys_grad) * 0.14 + c_sky * 0.060 + grain
    sky_rgba[:, :, 2] = 0.87 + (1.0 - ys_grad) * 0.07 + c_sky * 0.045 + grain
    tex_sky = save_rgba_png("Tex_MM_CrumpledSky.png", sky_rgba)

    # 2. Crumpled Meadow Green Paper (vibrant forest/meadow craft paper)
    c_grn = voronoi_crumpled(201, cells=8, crease_strength=0.45) * 0.7 + voronoi_crumpled(202, cells=18, crease_strength=0.30) * 0.3
    grn_rgba = np.ones((size, size, 4), dtype=np.float32)
    grn_rgba[:, :, 0] = 0.21 + c_grn * 0.060 + grain
    grn_rgba[:, :, 1] = 0.46 + c_grn * 0.075 + grain
    grn_rgba[:, :, 2] = 0.19 + c_grn * 0.045 + grain
    tex_green = save_rgba_png("Tex_MM_CrumpledGreen.png", grn_rgba)

    # 3. Crumpled Kraft Cardboard (Warm earthy brown castle walls & road)
    c_krf = voronoi_crumpled(301, cells=10, crease_strength=0.34) * 0.55 + voronoi_crumpled(302, cells=22, crease_strength=0.22) * 0.25
    specks = np.where(rng.random((size, size)) < 0.020, -0.075, 0.0).astype(np.float32)
    krf_rgba = np.ones((size, size, 4), dtype=np.float32)
    krf_rgba[:, :, 0] = 0.63 + c_krf * 0.065 + grain + specks
    krf_rgba[:, :, 1] = 0.44 + c_krf * 0.052 + grain + specks * 0.8
    krf_rgba[:, :, 2] = 0.29 + c_krf * 0.040 + grain + specks * 0.6
    tex_kraft = save_rgba_png("Tex_MM_KraftCardboard.png", krf_rgba)

    # 4. Dark Hardcover Roof Cardboard (Castle Conical Roofs & Trunks)
    xs_rib = np.sin(np.linspace(0.0, 96.0 * math.pi, size, dtype=np.float32))[None, :] * 0.028
    rf_rgba = np.ones((size, size, 4), dtype=np.float32)
    rf_rgba[:, :, 0] = 0.40 + c_krf * 0.042 + xs_rib + grain + specks * 0.6
    rf_rgba[:, :, 1] = 0.24 + c_krf * 0.032 + xs_rib * 0.8 + grain
    rf_rgba[:, :, 2] = 0.14 + c_krf * 0.024 + xs_rib * 0.6 + grain
    tex_roof = save_rgba_png("Tex_MM_HardcoverRoof.png", rf_rgba)

    return {
        "sky": tex_sky,
        "green": tex_green,
        "kraft": tex_kraft,
        "roof": tex_roof,
    }


def make_paper_material(name, base_color, roughness=0.86, tex_img=None, tex_scale=(1.0, 1.0), emission_strength=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()

    out = nodes.new("ShaderNodeOutputMaterial")
    out.location = (520, 0)

    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (220, 0)
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.15

    if tex_img is not None:
        tex_coord = nodes.new("ShaderNodeTexCoord")
        tex_coord.location = (-560, 0)
        mapping = nodes.new("ShaderNodeMapping")
        mapping.location = (-360, 0)
        mapping.inputs["Scale"].default_value = (tex_scale[0], tex_scale[1], 1.0)
        tex_node = nodes.new("ShaderNodeTexImage")
        tex_node.location = (-140, 120)
        tex_node.image = tex_img

        mix = nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.location = (60, 120)
        mix.inputs["Factor"].default_value = 0.35 if base_color != (1.0, 1.0, 1.0) else 0.0
        mix.inputs["B"].default_value = (base_color[0], base_color[1], base_color[2], 1.0)

        links.new(tex_coord.outputs["UV"], mapping.inputs["Vector"])
        links.new(mapping.outputs["Vector"], tex_node.inputs["Vector"])
        links.new(tex_node.outputs["Color"], mix.inputs["A"])
        links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
        if emission_strength > 0.0:
            links.new(mix.outputs["Result"], bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    else:
        bsdf.inputs["Base Color"].default_value = (base_color[0], base_color[1], base_color[2], 1.0)
        if emission_strength > 0.0:
            bsdf.inputs["Emission Color"].default_value = (base_color[0], base_color[1], base_color[2], 1.0)
            bsdf.inputs["Emission Strength"].default_value = emission_strength

    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def create_box(name, size, location, rotation=(0, 0, 0), mat=None, parent=None, col=None, bevel=0.0):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES")
    # Clean box UV projection
    uv_layer = bm.loops.layers.uv.new("UVMap")
    for face in bm.faces:
        n = face.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in face.loops:
            v = loop.vert.co
            if az >= ax and az >= ay:
                loop[uv_layer].uv = (v.x * 0.25 + 0.5, v.y * 0.25 + 0.5)
            elif ax >= ay:
                loop[uv_layer].uv = (v.y * 0.25 + 0.5, v.z * 0.25 + 0.5)
            else:
                loop[uv_layer].uv = (v.x * 0.25 + 0.5, v.z * 0.25 + 0.5)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rotation
    if mat is not None:
        obj.data.materials.append(mat)
    if parent is not None:
        obj.parent = parent
    set_flat_shading(obj)
    return link_obj(obj, col)


def create_cylinder(name, radius1, radius2, depth, segments, location, rotation=(0, 0, 0), mat=None, parent=None, col=None, flat=True):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segments,
        radius1=radius1,
        radius2=radius2,
        depth=depth,
    )
    uv_layer = bm.loops.layers.uv.new("UVMap")
    for face in bm.faces:
        for loop in face.loops:
            v = loop.vert.co
            ang = (math.atan2(v.y, v.x) / (2.0 * math.pi)) + 0.5
            vz = (v.z / max(0.01, depth)) + 0.5
            loop[uv_layer].uv = (ang * 2.0, vz)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rotation
    if mat is not None:
        obj.data.materials.append(mat)
    if parent is not None:
        obj.parent = parent
    if flat:
        set_flat_shading(obj)
    else:
        set_smooth_shading(obj)
    return link_obj(obj, col)


# =============================================================================
# 1. CASTLE (Col_Castle)
# =============================================================================

def build_castle(root, col, mats):
    castle_root = bpy.data.objects.new("Castle_Group", None)
    castle_root.parent = root
    castle_root.location = (4.65, 8.6, 0.15)
    castle_root.scale = (0.92, 0.92, 0.92)
    link_obj(castle_root, col)

    flags_root = bpy.data.objects.new("Castle_FlagsGroup", None)
    flags_root.parent = castle_root
    link_obj(flags_root, col)

    def add_flag(name, tip_pos, flag_mat, pole_h=0.95):
        f_piv = bpy.data.objects.new(name, None)
        f_piv.parent = flags_root
        f_piv.location = tip_pos
        link_obj(f_piv, col)

        create_cylinder(f"{name}_Pole", 0.035, 0.03, pole_h, 8, (0, 0, pole_h * 0.5), mat=mats["dark_wood"], parent=f_piv, col=col)
        # Triangular waving paper pennant
        mesh = bpy.data.meshes.new(f"{name}_BannerMesh")
        bm = bmesh.new()
        v0 = bm.verts.new((0.03, 0.0, pole_h - 0.04))
        v1 = bm.verts.new((0.03, 0.0, pole_h - 0.42))
        v2 = bm.verts.new((0.46, -0.05, pole_h - 0.14))
        v3 = bm.verts.new((0.84, 0.04, pole_h - 0.24))
        bm.faces.new((v0, v1, v2))
        bm.faces.new((v1, v3, v2))
        bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.025)
        bm.to_mesh(mesh)
        bm.free()
        b_obj = bpy.data.objects.new(f"{name}_Banner", mesh)
        b_obj.data.materials.append(flag_mat)
        b_obj.parent = f_piv
        set_flat_shading(b_obj)
        link_obj(b_obj, col)

    def add_tower(name, xy, radius, height, roof_h, flag_mat, win_z_ratio=0.65):
        tx, ty = xy
        # Cylindrical faceted cardboard tower
        create_cylinder(f"{name}_Body", radius * 1.03, radius, height, 12, (tx, ty, height * 0.5), mat=mats["kraft"], parent=castle_root, col=col, flat=True)
        # Cardboard collar trim beneath conical roof
        create_cylinder(f"{name}_Collar", radius * 1.09, radius * 1.09, 0.24, 12, (tx, ty, height - 0.08), mat=mats["kraft_dark"], parent=castle_root, col=col, flat=True)
        # Faceted conical paper roof
        create_cylinder(f"{name}_Roof", radius * 1.32, 0.02, roof_h, 12, (tx, ty, height + roof_h * 0.5 - 0.04), mat=mats["roof"], parent=castle_root, col=col, flat=True)
        # Dark arched paper window facing camera (-Y)
        wz = height * win_z_ratio
        create_box(f"{name}_Win", (radius * 0.44, 0.12, 0.62), (tx, ty - radius * 0.96, wz), mat=mats["ink"], parent=castle_root, col=col, bevel=0.04)
        # Flag on spire tip
        add_flag(f"{name}_Flag", (tx, ty, height + roof_h - 0.08), flag_mat)

    # Tall Central Keep + Crimson Flag
    create_box("Castle_CentralKeep", (2.35, 1.95, 4.95), (0.0, 0.45, 2.475), mat=mats["kraft"], parent=castle_root, col=col, bevel=0.04)
    create_cylinder("Castle_KeepRoof", 1.72, 0.03, 2.35, 8, (0.0, 0.45, 4.95 + 1.15), rotation=(0, 0, math.radians(22.5)), mat=mats["roof"], parent=castle_root, col=col, flat=True)
    create_box("Castle_KeepWin", (0.42, 0.12, 0.68), (0.0, -0.52, 3.85), mat=mats["ink"], parent=castle_root, col=col, bevel=0.05)
    add_flag("Castle_KeepFlag", (0.0, 0.45, 7.22), mats["flag_red"], pole_h=1.15)

    # Connecting Crenellated Curtain Wall
    create_box("Castle_MainWall", (5.10, 1.50, 3.15), (0.0, 0.0, 1.575), mat=mats["kraft"], parent=castle_root, col=col, bevel=0.03)
    for bi in range(9):
        bx = -2.20 + bi * 0.55
        create_box(f"Castle_Battlement_{bi:02d}", (0.32, 1.56, 0.34), (bx, 0.0, 3.30), mat=mats["kraft_dark"], parent=castle_root, col=col)

    # 4 Flanking Towers matching the redesigned mockup
    add_tower("Tower_InnerLeft",  (-1.35, -0.35), 0.72, 4.15, 1.65, mats["flag_gold"],  0.66)
    add_tower("Tower_OuterLeft",  (-2.65, -0.75), 0.86, 3.60, 1.80, mats["flag_olive"], 0.62)
    add_tower("Tower_InnerRight", (1.65,  -0.30), 0.78, 4.25, 1.72, mats["flag_green"], 0.66)
    add_tower("Tower_OuterRight", (2.80,  -0.80), 0.88, 3.45, 1.78, mats["flag_olive"], 0.62)

    # Front Gatehouse + Dark Archway + Cardboard Drawbridge + Side Staircase
    create_box("Castle_Gatehouse", (2.15, 1.20, 2.35), (0.0, -0.95, 1.175), mat=mats["kraft_lit"], parent=castle_root, col=col, bevel=0.03)
    # Dark arched gate recess
    create_box("Castle_GateArchBox", (0.96, 0.35, 1.12), (0.0, -1.46, 0.56), mat=mats["ink"], parent=castle_root, col=col)
    create_cylinder("Castle_GateArchTop", 0.48, 0.48, 0.35, 16, (0.0, -1.46, 1.12), rotation=(math.radians(90), 0, 0), mat=mats["ink"], parent=castle_root, col=col, flat=False)

    # Angled Cardboard Drawbridge meeting the S-curve road
    create_box("Castle_Drawbridge", (1.18, 1.38, 0.12), (0.0, -2.02, 0.08), rotation=(math.radians(4.5), 0, 0), mat=mats["kraft_lit"], parent=castle_root, col=col, bevel=0.015)
    # Drawbridge plank grooves + side ropes
    for pi in range(5):
        create_box(f"Castle_BridgePlank_{pi}", (1.14, 0.04, 0.03), (0.0, -1.52 - pi * 0.24, 0.145), mat=mats["dark_wood"], parent=castle_root, col=col)
    for side_tag, sx in (("L", -0.54), ("R", 0.54)):
        create_cylinder(f"Castle_BridgeRope_{side_tag}", 0.024, 0.024, 1.55, 6, (sx, -1.96, 0.62), rotation=(math.radians(46), 0, 0), mat=mats["dark_wood"], parent=castle_root, col=col)

    # Right Outer Stepped Cardboard Staircase
    for si in range(5):
        sw = 0.34
        sh = 1.50 - si * 0.28
        create_box(f"Castle_StairStep_{si:02d}", (sw, 0.72, sh), (2.25 + si * 0.32, -1.48, sh * 0.5), mat=mats["kraft_dark"], parent=castle_root, col=col)


# =============================================================================
# 2. LANDSCAPE: FOLDED HILLS, MEADOW & WINDING S-CURVE KRAFT ROAD (Col_Landscape)
# =============================================================================

def road_center_x(y):
    """Graceful S-curve center X from castle drawbridge (y=6.4 -> x=4.65) sweeping right then wide to foreground-center (y=-15 -> x=0.9)."""
    t = max(0.0, min(1.0, (6.4 - y) / 21.4))  # 0 at castle, 1 at foreground
    # Noticeable Tearaway S-bend: dips left out of drawbridge, swings right mid-road, then sweeps wide bottom-center
    return 4.65 - 1.75 * math.sin(t * 4.8) * (1.0 - t * 0.35) - 3.45 * (t ** 1.35)


def road_half_width(y):
    t = max(0.0, min(1.0, (6.4 - y) / 21.4))
    return 0.78 + 2.45 * (t ** 1.32)


def build_landscape_and_road(root, col, mats):
    land_root = bpy.data.objects.new("Landscape_Group", None)
    land_root.parent = root
    link_obj(land_root, col)

    # 1. Foreground Crumpled-Green Faceted Meadow Plane
    mesh = bpy.data.meshes.new("Meadow_Ground_Mesh")
    bm = bmesh.new()
    nx, ny = 28, 22
    x_min, x_max = -22.0, 22.0
    y_min, y_max = -15.5, 10.5
    rng = np.random.default_rng(404)
    grid_v = []
    for iy in range(ny + 1):
        row = []
        ty = iy / float(ny)
        y = y_min + ty * (y_max - y_min)
        rcx = road_center_x(y)
        rhw = road_half_width(y)
        for ix in range(nx + 1):
            tx = ix / float(nx)
            x = x_min + tx * (x_max - x_min)
            # Keep road corridor flat (z=0.0), gentle origami rolls on flanks!
            dist_road = max(0.0, abs(x - rcx) - (rhw + 0.65))
            roll = min(1.0, dist_road / 4.5) * (
                0.45 * math.sin(x * 0.28 + 0.4) + 0.35 * math.cos(y * 0.25) + float(rng.uniform(-0.12, 0.18))
            )
            # Slight rise toward left & right edges like paper diorama slopes
            edge_rise = max(0.0, (abs(x) - 8.0) * 0.12)
            z = max(-0.08, roll + edge_rise) if dist_road > 0.0 else 0.0
            row.append(bm.verts.new((x, y, z)))
        grid_v.append(row)

    uv_layer = bm.loops.layers.uv.new("UVMap")
    for iy in range(ny):
        for ix in range(nx):
            v00 = grid_v[iy][ix]
            v10 = grid_v[iy][ix + 1]
            v11 = grid_v[iy + 1][ix + 1]
            v01 = grid_v[iy + 1][ix]
            # Triangulate for crisp Tearaway paper facet folds!
            f1 = bm.faces.new((v00, v10, v11))
            f2 = bm.faces.new((v00, v11, v01))
            for f in (f1, f2):
                for lp in f.loops:
                    lp[uv_layer].uv = (lp.vert.co.x * 0.14 + 0.5, lp.vert.co.y * 0.14 + 0.5)

    bm.to_mesh(mesh)
    bm.free()
    meadow_obj = bpy.data.objects.new("Meadow_CrumpledGround", mesh)
    meadow_obj.data.materials.append(mats["meadow_green"])
    meadow_obj.parent = land_root
    set_flat_shading(meadow_obj)
    link_obj(meadow_obj, col)

    # 2. Layered Folded-Paper Horizon Hills (Left Dark Forest, Mid Peaked, Right Tall)
    def build_folded_hill(name, pts_2d, y_pos, depth, peak_z, mat):
        hm = bpy.data.meshes.new(name + "_Mesh")
        hbm = bmesh.new()
        front_vs = [hbm.verts.new((px, y_pos, pz)) for (px, pz) in pts_2d]
        back_vs = [hbm.verts.new((px, y_pos + depth, pz * 0.92)) for (px, pz) in pts_2d]
        # Central ridge vertex on front face for authentic origami 2-tone crease!
        mid_x = sum(p[0] for p in pts_2d) / len(pts_2d)
        apex = hbm.verts.new((mid_x, y_pos - 0.55, peak_z * 0.42))
        n_pts = len(pts_2d)
        for i in range(n_pts):
            j = (i + 1) % n_pts
            hbm.faces.new((front_vs[i], front_vs[j], apex))
            hbm.faces.new((front_vs[j], front_vs[i], back_vs[i], back_vs[j]))
        hbm.faces.new(list(reversed(back_vs)))
        uv_l = hbm.loops.layers.uv.new("UVMap")
        for fc in hbm.faces:
            for lp in fc.loops:
                lp[uv_l].uv = (lp.vert.co.x * 0.12 + 0.5, lp.vert.co.z * 0.15)
        hbm.to_mesh(hm)
        hbm.free()
        ho = bpy.data.objects.new(name, hm)
        ho.data.materials.append(mat)
        ho.parent = land_root
        set_flat_shading(ho)
        return link_obj(ho, col)

    build_folded_hill(
        "Hill_Horizon_LeftDark",
        [(-20.0, -0.5), (-12.5, 5.2), (-4.8, 3.8), (-0.5, -0.5)],
        y_pos=10.6, depth=1.8, peak_z=5.2, mat=mats["hill_dark"],
    )
    build_folded_hill(
        "Hill_Horizon_MidPeak",
        [(-5.6, -0.3), (-0.6, 4.7), (3.8, -0.3)],
        y_pos=9.0, depth=1.4, peak_z=4.7, mat=mats["hill_mid"],
    )
    build_folded_hill(
        "Hill_Horizon_RightTall",
        [(5.2, -0.5), (10.8, 6.4), (20.0, 2.4), (20.0, -0.5)],
        y_pos=11.0, depth=2.0, peak_z=6.4, mat=mats["hill_right"],
    )

    # 3. Winding S-Curve 3D Kraft Paper Road + Central Fold + White Torn-Paper Banks
    road_mesh = bpy.data.meshes.new("Road_SCurve_Mesh")
    rbm = bmesh.new()
    rim_mesh = bpy.data.meshes.new("Road_WhiteDeckleRim_Mesh")
    rim_bm = bmesh.new()

    steps = 48
    y_start, y_end = 6.4, -15.0
    road_rows = []
    rim_l_rows = []
    rim_r_rows = []
    rng_r = np.random.default_rng(606)

    for i in range(steps + 1):
        t = i / float(steps)
        y = y_start + t * (y_end - y_start)
        cx = road_center_x(y)
        hw = road_half_width(y)
        jl = float(rng_r.uniform(-0.07, 0.07))
        jr = float(rng_r.uniform(-0.07, 0.07))
        xl = cx - hw + jl
        xr = cx + hw + jr

        # Slight paper arch along center spine (0.11m vs 0.07m edges)
        vl = rbm.verts.new((xl, y, 0.075))
        vm = rbm.verts.new((cx, y, 0.115))
        vr = rbm.verts.new((xr, y, 0.075))
        road_rows.append((vl, vm, vr))

        # Fibrous torn-white paper deckle border strips flanking both sides of the kraft road
        rim_w = 0.11 + 0.05 * t
        rim_l_rows.append((
            rim_bm.verts.new((xl - rim_w, y, 0.052)),
            rim_bm.verts.new((xl + 0.04, y, 0.068)),
        ))
        rim_r_rows.append((
            rim_bm.verts.new((xr - 0.04, y, 0.068)),
            rim_bm.verts.new((xr + rim_w, y, 0.052)),
        ))

    ruv = rbm.loops.layers.uv.new("UVMap")
    for i in range(steps):
        a0, a1, a2 = road_rows[i]
        b0, b1, b2 = road_rows[i + 1]
        for fc in (rbm.faces.new((a0, b0, b1, a1)), rbm.faces.new((a1, b1, b2, a2))):
            for lp in fc.loops:
                lp[ruv].uv = (lp.vert.co.x * 0.22 + 0.5, lp.vert.co.y * 0.18 + 0.5)
    bmesh.ops.solidify(rbm, geom=list(rbm.faces), thickness=0.06)
    rbm.to_mesh(road_mesh)
    rbm.free()

    road_obj = bpy.data.objects.new("Road_SCurve_Kraft", road_mesh)
    road_obj.data.materials.append(mats["kraft"])
    road_obj.parent = land_root
    set_flat_shading(road_obj)
    link_obj(road_obj, col)

    for i in range(steps):
        rim_bm.faces.new((rim_l_rows[i][0], rim_l_rows[i + 1][0], rim_l_rows[i + 1][1], rim_l_rows[i][1]))
        rim_bm.faces.new((rim_r_rows[i][0], rim_r_rows[i + 1][0], rim_r_rows[i + 1][1], rim_r_rows[i][1]))
    bmesh.ops.solidify(rim_bm, geom=list(rim_bm.faces), thickness=0.03)
    rim_bm.to_mesh(rim_mesh)
    rim_bm.free()

    rim_obj = bpy.data.objects.new("Road_WhiteDeckleRim", rim_mesh)
    rim_obj.data.materials.append(mats["paper_white"])
    rim_obj.parent = land_root
    set_flat_shading(rim_obj)
    link_obj(rim_obj, col)


# =============================================================================
# 3. FOLIAGE: ORIGAMI CONICAL PINE TREES & SCALLOPED PAPER BUSHES (Col_Foliage)
# =============================================================================

def build_foliage(root, col, mats):
    fol_root = bpy.data.objects.new("Foliage_Group", None)
    fol_root.parent = root
    link_obj(fol_root, col)

    def add_pine_tree(name, loc, scale=1.0):
        t_piv = bpy.data.objects.new(name, None)
        t_piv.parent = fol_root
        t_piv.location = loc
        t_piv.scale = (scale, scale, scale)
        link_obj(t_piv, col)

        create_cylinder(f"{name}_Trunk", 0.22, 0.18, 1.15, 8, (0, 0, 0.55), mat=mats["dark_wood"], parent=t_piv, col=col)
        # 3 stacked faceted origami pine tiers
        tiers = [
            (1.18, 1.45, 1.55),
            (0.94, 1.25, 2.38),
            (0.68, 1.10, 3.16),
        ]
        for ti, (rad, h, cz) in enumerate(tiers):
            create_cylinder(
                f"{name}_Cone{ti}", rad, 0.03, h, 8, (0, 0, cz),
                rotation=(0, 0, math.radians(22.5 * ti)),
                mat=mats["pine_green"] if ti % 2 == 0 else mats["pine_green_lit"],
                parent=t_piv, col=col, flat=True,
            )

    pine_specs = [
        ("Pine_HorizonLeft",    (-3.3, 6.8, 0.05), 0.96),
        ("Pine_HorizonLeftSm",  (-2.1, 6.0, 0.05), 0.62),
        ("Pine_MidBack",        (1.05, 4.0, 0.05), 0.76),
        ("Pine_MidCenter",      (-0.65, 1.5, 0.05), 1.15),
        ("Pine_ForegroundHero", (-2.25, -2.8, 0.08), 1.38),
        ("Pine_ForegroundLeft", (-4.15, -4.6, 0.08), 1.15),
        ("Pine_RightHero",      (9.8, 4.4, 0.15),  1.25),
        ("Pine_FarRight",       (12.6, 6.8, 0.35), 1.00),
    ]
    for pname, ploc, psc in pine_specs:
        add_pine_tree(pname, ploc, scale=psc)

    # Layered Scalloped Paper Bushes (with white torn paper backing silhouette)
    def add_paper_bush(name, loc, scale=1.0, yaw=0.0):
        b_piv = bpy.data.objects.new(name, None)
        b_piv.parent = fol_root
        b_piv.location = loc
        b_piv.rotation_euler = (0, 0, yaw)
        b_piv.scale = (scale, scale, scale)
        link_obj(b_piv, col)

        puffs = [(-0.75, 0.0, 0.42, 0.56), (-0.22, -0.05, 0.65, 0.74), (0.38, -0.04, 0.60, 0.68), (0.85, 0.02, 0.38, 0.50)]
        for pi, (px, py, pz, pr) in enumerate(puffs):
            # White deckle paper silhouette slightly behind
            create_cylinder(f"{name}_Rim{pi}", pr * 1.10, pr * 1.10, 0.12, 14, (px, py + 0.10, pz), rotation=(math.radians(90), 0, 0), mat=mats["paper_white"], parent=b_piv, col=col, flat=True)
            # Emerald cut-paper front puff
            create_cylinder(f"{name}_Leaf{pi}", pr, pr, 0.14, 14, (px, py, pz), rotation=(math.radians(90), 0, 0), mat=mats["bush_green"], parent=b_piv, col=col, flat=True)

    add_paper_bush("Bush_MidTreeBase", (-0.50, 0.70, 0.02), scale=0.95, yaw=math.radians(6))
    add_paper_bush("Bush_ForegroundLeft", (-2.95, -9.2, 0.02), scale=1.55, yaw=math.radians(12))
    add_paper_bush("Bush_ForegroundRight", (6.95, -8.8, 0.05), scale=1.42, yaw=math.radians(-14))


# =============================================================================
# 4. SKY BACKDROP, CONCENTRIC SUN & FLUFFY 3D PAPER CLOUDS (Col_Sky_Sun_Clouds)
# =============================================================================

def build_sky_sun_clouds(root, col, mats):
    sky_root = bpy.data.objects.new("SkySunClouds_Group", None)
    sky_root.parent = root
    link_obj(sky_root, col)

    # 1. Curved Crumpled-Sky Paper Cyclorama Wall behind the entire diorama
    sky_mesh = bpy.data.meshes.new("Sky_CrumpledBackdrop_Mesh")
    sbm = bmesh.new()
    segs_x, segs_z = 24, 8
    radius = 28.0
    z_min, z_max = -2.0, 22.0
    sky_rows = []
    for iz in range(segs_z + 1):
        z = z_min + (iz / float(segs_z)) * (z_max - z_min)
        row = []
        for ix in range(segs_x + 1):
            ang = math.radians(-68.0 + (ix / float(segs_x)) * 136.0)
            x = math.sin(ang) * radius
            y = math.cos(ang) * radius - 5.5
            row.append(sbm.verts.new((x, y, z)))
        sky_rows.append(row)
    suv = sbm.loops.layers.uv.new("UVMap")
    for iz in range(segs_z):
        for ix in range(segs_x):
            fc = sbm.faces.new((sky_rows[iz][ix], sky_rows[iz][ix + 1], sky_rows[iz + 1][ix + 1], sky_rows[iz + 1][ix]))
            for lp in fc.loops:
                lp[suv].uv = (lp.vert.co.x * 0.04 + 0.5, (lp.vert.co.z + 2.0) / 24.0)
    sbm.to_mesh(sky_mesh)
    sbm.free()
    sky_obj = bpy.data.objects.new("Sky_CrumpledPaperWall", sky_mesh)
    sky_obj.data.materials.append(mats["sky_blue"])
    sky_obj.parent = sky_root
    set_smooth_shading(sky_obj)
    link_obj(sky_obj, col)

    # 2. Concentric 3-Layer Cut-Paper Golden Sun behind Castle
    sun_piv = bpy.data.objects.new("Sun_ConcentricGroup", None)
    sun_piv.parent = sky_root
    sun_piv.location = (4.15, 16.0, 5.25)
    link_obj(sun_piv, col)

    sun_layers = [
        ("Sun_RingOuter", 4.35, 0.24, mats["sun_outer"]),
        ("Sun_RingMid",   3.50, 0.00, mats["sun_mid"]),
        ("Sun_CoreInner", 2.65, -0.24, mats["sun_inner"]),
    ]
    for sname, srad, sy_off, smat in sun_layers:
        create_cylinder(sname, srad, srad, 0.16, 36, (0.0, sy_off, 0.0), rotation=(math.radians(90), 0, 0), mat=smat, parent=sun_piv, col=col, flat=False)

    # 3. Fluffy 3D Paper Cloud Bank + Cute Floating Upper-Left Cloud
    clouds_root = bpy.data.objects.new("Clouds_FloatingGroup", None)
    clouds_root.parent = sky_root
    link_obj(clouds_root, col)

    def add_cloud_cluster(name, loc, puffs, scale=1.0):
        c_piv = bpy.data.objects.new(name, None)
        c_piv.parent = clouds_root
        c_piv.location = loc
        c_piv.scale = (scale, scale, scale)
        link_obj(c_piv, col)
        for pi, (px, py, pz, pr) in enumerate(puffs):
            # Flat-shaded coplanar paper cutout puffs merge seamlessly into one crisp cloud silhouette
            create_cylinder(f"{name}_Puff{pi}", pr, pr, 0.22, 24, (px, 0.0, pz), rotation=(math.radians(90), 0, 0), mat=mats["cloud_white"], parent=c_piv, col=col, flat=True)

    add_cloud_cluster("CloudBank_Left", (-5.8, 14.2, 3.6), [(-2.4, 0.0, 0.0, 2.0), (0.0, 0.0, 0.7, 2.4), (2.4, 0.0, 0.1, 2.0)])
    add_cloud_cluster("CloudBank_Center", (-0.2, 14.7, 4.1), [(-1.9, 0.0, 0.1, 2.1), (0.2, 0.0, 0.85, 2.4), (2.4, 0.0, 0.2, 2.0)])
    add_cloud_cluster("CloudBank_Right", (11.8, 14.2, 4.0), [(-1.8, 0.0, 0.0, 2.0), (0.4, 0.0, 0.6, 2.3), (2.6, 0.0, 0.2, 1.9)])
    add_cloud_cluster("Cloud_FloatingTopLeft", (-3.1, 13.0, 8.6), [(-0.72, 0.0, -0.04, 0.54), (0.0, 0.0, 0.22, 0.68), (0.74, 0.0, 0.0, 0.55)], scale=1.0)


# =============================================================================
# 5. POLY & OLLY SPAWN MARKERS ON THE ROAD (Col_Markers)
# =============================================================================

def build_spawn_markers(root, col):
    poly_y = -4.8
    olly_y = -4.6
    poly_x = road_center_x(poly_y) - 0.85
    olly_x = road_center_x(olly_y) + 0.85
    markers = [
        ("Poly_SpawnMarker", (poly_x, poly_y, 0.12), (0.0, 0.0, math.radians(170))),
        ("Olly_SpawnMarker", (olly_x, olly_y, 0.12), (0.0, 0.0, math.radians(190))),
    ]
    for mname, mloc, mrot in markers:
        emp = bpy.data.objects.new(mname, None)
        emp.empty_display_type = "ARROWS"
        emp.empty_display_size = 0.85
        emp.location = mloc
        emp.rotation_euler = mrot
        emp.parent = root
        link_obj(emp, col)


# =============================================================================
# PREVIEW CAMERA, STUDIO LIGHTING & VIEWPORT SETUP
# =============================================================================

def setup_preview_scene(preview_render_path=""):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys() else "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "Standard"

    world = bpy.data.worlds.new("MainMenu_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (*hex_to_linear("#9BD0EE"), 1.0)
        bg.inputs["Strength"].default_value = 0.45

    # Warm storybook key sunlight
    sun_data = bpy.data.lights.new(name="MainMenu_SunLight", type="SUN")
    sun_data.energy = 2.4
    sun_data.color = (1.0, 0.95, 0.86)
    sun_obj = bpy.data.objects.new(name="MainMenu_SunLight", object_data=sun_data)
    scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(48), math.radians(14), math.radians(-30))

    # Soft studio fill light facing diorama
    fill_data = bpy.data.lights.new(name="MainMenu_FillLight", type="AREA")
    fill_data.energy = 190.0
    fill_data.size = 11.0
    fill_data.color = (0.94, 0.97, 1.0)
    fill_obj = bpy.data.objects.new(name="MainMenu_FillLight", object_data=fill_data)
    scene.collection.objects.link(fill_obj)
    fill_obj.location = (-3.5, -13.0, 6.2)
    fill_dir = Vector((2.5, 4.0, 2.0)) - fill_obj.location
    fill_obj.rotation_euler = fill_dir.to_track_quat("-Z", "Y").to_euler()

    # Main Menu 16:9 Framing Camera (matches Unity SC_MainMenu_Backdrop3D camera!)
    cam_data = bpy.data.cameras.new(name="MainMenu_PreviewCam")
    cam_data.lens = 32.0
    cam_data.clip_end = 150.0
    cam_obj = bpy.data.objects.new(name="MainMenu_PreviewCam", object_data=cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, -16.8, 4.45)
    target = Vector((0.55, 3.0, 3.15))
    cam_obj.rotation_euler = (target - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam_obj

    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        if space.region_3d is not None:
                            space.region_3d.view_perspective = "CAMERA"

    if preview_render_path:
        os.makedirs(os.path.dirname(preview_render_path), exist_ok=True)
        scene.render.filepath = preview_render_path
        bpy.ops.render.render(write_still=True)
        print(f"[gen_mainmenu_diorama] Rendered preview PNG -> {preview_render_path}")


def build_mainmenu_diorama():
    args = parse_args()
    clear_scene()

    col_castle = ensure_collection("Col_Castle")
    col_land = ensure_collection("Col_Landscape")
    col_foliage = ensure_collection("Col_Foliage")
    col_sky = ensure_collection("Col_Sky_Sun_Clouds")
    col_markers = ensure_collection("Col_Markers")

    tex = generate_papercraft_textures(TEX_DIR)

    mats = {
        "sky_blue":       make_paper_material("Mat_MM_CrumpledSky",    (1.0, 1.0, 1.0),             roughness=0.95, tex_img=tex["sky"],   tex_scale=(2.2, 1.2), emission_strength=0.14),
        "meadow_green":   make_paper_material("Mat_MM_CrumpledGreen",  (1.0, 1.0, 1.0),             roughness=0.88, tex_img=tex["green"], tex_scale=(1.4, 1.4)),
        "hill_dark":      make_paper_material("Mat_MM_HillDarkGreen",  hex_to_linear("#1E5225"),    roughness=0.90, tex_img=tex["green"], tex_scale=(1.0, 1.0)),
        "hill_mid":       make_paper_material("Mat_MM_HillMidGreen",   hex_to_linear("#45913D"),    roughness=0.88, tex_img=tex["green"], tex_scale=(1.2, 1.2)),
        "hill_right":     make_paper_material("Mat_MM_HillRightGreen", hex_to_linear("#266B2F"),    roughness=0.88, tex_img=tex["green"], tex_scale=(1.2, 1.2)),
        "pine_green":     make_paper_material("Mat_MM_PineGreen",      hex_to_linear("#3A8236"),    roughness=0.86),
        "pine_green_lit": make_paper_material("Mat_MM_PineGreenLit",   hex_to_linear("#529E44"),    roughness=0.86),
        "bush_green":     make_paper_material("Mat_MM_BushGreen",      hex_to_linear("#235D33"),    roughness=0.88),
        "kraft":          make_paper_material("Mat_MM_KraftCardboard", (1.0, 1.0, 1.0),             roughness=0.85, tex_img=tex["kraft"], tex_scale=(1.2, 1.2)),
        "kraft_lit":      make_paper_material("Mat_MM_KraftLit",       hex_to_linear("#ECDCC6"),    roughness=0.84, tex_img=tex["kraft"], tex_scale=(1.2, 1.2)),
        "kraft_dark":     make_paper_material("Mat_MM_KraftDark",      hex_to_linear("#AE9680"),    roughness=0.88, tex_img=tex["kraft"], tex_scale=(1.2, 1.2)),
        "roof":           make_paper_material("Mat_MM_HardcoverRoof",  (1.0, 1.0, 1.0),             roughness=0.84, tex_img=tex["roof"],  tex_scale=(1.5, 1.5)),
        "dark_wood":      make_paper_material("Mat_MM_DarkWood",       hex_to_linear("#4B2D1A"),    roughness=0.88),
        "ink":            make_paper_material("Mat_MM_ArchInk",        hex_to_linear("#23140D"),    roughness=0.95),
        "paper_white":    make_paper_material("Mat_MM_PaperWhite",     hex_to_linear("#F4F0E8"),    roughness=0.90),
        "cloud_white":    make_paper_material("Mat_MM_CloudWhite",     hex_to_linear("#FBF9F5"),    roughness=0.95, emission_strength=0.32),
        "sun_outer":      make_paper_material("Mat_MM_SunOuter",       hex_to_linear("#F29E1C"),    roughness=0.85, emission_strength=0.18),
        "sun_mid":        make_paper_material("Mat_MM_SunMid",         hex_to_linear("#F9C22B"),    roughness=0.85, emission_strength=0.22),
        "sun_inner":      make_paper_material("Mat_MM_SunInner",       hex_to_linear("#FDE04E"),    roughness=0.85, emission_strength=0.26),
        "flag_red":       make_paper_material("Mat_MM_FlagRed",        hex_to_linear("#BE2B35"),    roughness=0.82),
        "flag_gold":      make_paper_material("Mat_MM_FlagGold",       hex_to_linear("#EAB936"),    roughness=0.82),
        "flag_green":     make_paper_material("Mat_MM_FlagGreen",      hex_to_linear("#5E9E3D"),    roughness=0.82),
        "flag_olive":     make_paper_material("Mat_MM_FlagOlive",      hex_to_linear("#A8A642"),    roughness=0.82),
    }

    root = bpy.data.objects.new("MainMenu_Diorama_Root", None)
    link_obj(root, bpy.context.scene.collection)

    build_sky_sun_clouds(root, col_sky, mats)
    build_landscape_and_road(root, col_land, mats)
    build_castle(root, col_castle, mats)
    build_foliage(root, col_foliage, mats)
    build_spawn_markers(root, col_markers)

    setup_preview_scene(preview_render_path=args.preview_render)

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[gen_mainmenu_diorama] Saved editable .blend (NO FBX exported yet — awaiting user approve) -> {BLEND_PATH}")


if globals().get("__name__", "__main__") == "__main__":
    build_mainmenu_diorama()
