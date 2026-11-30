import bpy
import bmesh
import math
import os
import random
import numpy as np
from mathutils import Vector, Euler, Matrix

PROJECT_ROOT = r"F:\unity_ta\polyandolly_TheMissingPages\polyandolly_TheMissingPages"
TEX_DIR = os.path.join(PROJECT_ROOT, "Assets", "Assets", "Textures", "Chapter4", "Well")
FBX_PATH = os.path.join(PROJECT_ROOT, "Assets", "Assets", "Models", "Chapter4", "Well_Sumur_Parts.fbx")
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Well_Sumur.blend")


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)
    for mat in list(bpy.data.materials):
        if mat.users == 0:
            bpy.data.materials.remove(mat)
    for img in list(bpy.data.images):
        if img.users == 0:
            bpy.data.images.remove(img)
    for cam in list(bpy.data.cameras):
        if cam.users == 0:
            bpy.data.cameras.remove(cam)
    for light in list(bpy.data.lights):
        if light.users == 0:
            bpy.data.lights.remove(light)


def generate_tileable_textures(tex_dir):
    """Generate crisp 512x512 tileable organic textures using periodic numpy value noise."""
    os.makedirs(tex_dir, exist_ok=True)
    size = 512

    def periodic_fbm(seed, base_freq_x, base_freq_y, octaves=4):
        rng = np.random.default_rng(seed)
        acc = np.zeros((size, size), dtype=np.float32)
        amp = 1.0
        amp_sum = 0.0
        for o in range(octaves):
            fx = int(base_freq_x * (2 ** o))
            fy = int(base_freq_y * (2 ** o))
            grid = rng.random((fy, fx), dtype=np.float32)
            # Upsample bilinearly periodically
            ys = (np.arange(size, dtype=np.float32) * fy) / size
            xs = (np.arange(size, dtype=np.float32) * fx) / size
            y0 = np.floor(ys).astype(int) % fy
            x0 = np.floor(xs).astype(int) % fx
            y1 = (y0 + 1) % fy
            x1 = (x0 + 1) % fx
            wy = (ys - np.floor(ys))[:, None]
            wx = (xs - np.floor(xs))[None, :]
            # Smoothstep
            wy = wy * wy * (3.0 - 2.0 * wy)
            wx = wx * wx * (3.0 - 2.0 * wx)
            top = grid[y0[:, None], x0[None, :]] * (1.0 - wx) + grid[y0[:, None], x1[None, :]] * wx
            bot = grid[y1[:, None], x0[None, :]] * (1.0 - wx) + grid[y1[:, None], x1[None, :]] * wx
            layer = top * (1.0 - wy) + bot * wy
            acc += layer * amp
            amp_sum += amp
            amp *= 0.5
        return acc / max(1e-6, amp_sum)

    def save_rgb_png(name, rgb):
        path = os.path.join(tex_dir, name)
        img = bpy.data.images.new(name, width=size, height=size, alpha=False)
        rgba = np.ones((size, size, 4), dtype=np.float32)
        rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
        img.pixels.foreach_set(rgba.ravel())
        img.filepath_raw = path
        img.file_format = 'PNG'
        img.save()
        img.filepath = path
        img.source = 'FILE'
        img.colorspace_settings.name = 'sRGB'
        return img

    # 1. Weathered Stone grain
    n1 = periodic_fbm(101, 8, 8, 5)
    n2 = periodic_fbm(102, 24, 24, 3)
    speck = np.where(n2 > 0.72, -0.09, np.where(n2 < 0.28, 0.07, 0.0))
    val = 0.58 + (n1 - 0.5) * 0.28 + speck
    stone_rgb = np.stack([val * 1.02, val * 1.00, val * 0.95], axis=-1)
    tex_stone = save_rgb_png("Tex_Well_StoneGrain.png", stone_rgb)

    # 2. Warm Weathered Timber / Shingle Wood grain (streaked along U)
    w_streak = periodic_fbm(201, 4, 48, 4)
    w_ring = periodic_fbm(202, 8, 16, 4)
    grain = np.sin((np.linspace(0, 14 * math.pi, size)[:, None] + w_ring * 8.0)) * 0.5 + 0.5
    wood_val = 0.42 + w_streak * 0.28 + grain * 0.14
    wood_rgb = np.stack([wood_val * 1.08, wood_val * 0.78, wood_val * 0.49], axis=-1)
    tex_wood = save_rgb_png("Tex_Well_WoodGrain.png", wood_rgb)

    # 3. Woven Hemp Rope texture
    xs_grid = np.arange(size)[None, :]
    ys_grid = np.arange(size)[:, None]
    twist = 0.5 + 0.5 * np.sin((xs_grid * 0.18 + ys_grid * 0.32))
    fiber = periodic_fbm(301, 16, 16, 3)
    r_val = 0.56 + twist * 0.18 + (fiber - 0.5) * 0.18
    rope_rgb = np.stack([r_val * 1.06, r_val * 0.88, r_val * 0.62], axis=-1)
    tex_rope = save_rgb_png("Tex_Well_Rope.png", rope_rgb)

    # 4. Water Ripples & Caustics
    caust1 = periodic_fbm(401, 6, 6, 4)
    caust2 = periodic_fbm(402, 14, 14, 3)
    ridge = 1.0 - np.abs(caust2 * 2.0 - 1.0)
    water_rgb = np.stack([
        0.10 + ridge * 0.14 + caust1 * 0.08,
        0.46 + ridge * 0.24 + caust1 * 0.14,
        0.64 + ridge * 0.22 + caust1 * 0.16,
    ], axis=-1)
    tex_water = save_rgb_png("Tex_Well_Water.png", water_rgb)

    # 5. Moist Dark Earth / Pit Wall
    earth_n = periodic_fbm(501, 10, 10, 4)
    e_val = 0.22 + earth_n * 0.18
    earth_rgb = np.stack([e_val * 1.08, e_val * 0.80, e_val * 0.56], axis=-1)
    tex_earth = save_rgb_png("Tex_Well_Earth.png", earth_rgb)

    return {
        "stone": tex_stone,
        "wood": tex_wood,
        "rope": tex_rope,
        "water": tex_water,
        "earth": tex_earth,
    }


def make_material(name, base_color, roughness=0.75, metallic=0.0, tex_image=None, tex_tint=None, tex_scale=(1.0, 1.0)):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    if tex_image is not None:
        coord = nt.nodes.new("ShaderNodeTexCoord")
        mapping = nt.nodes.new("ShaderNodeMapping")
        mapping.inputs["Scale"].default_value = (tex_scale[0], tex_scale[1], 1.0)
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = tex_image
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = 'RGBA'
        mix.blend_type = 'MULTIPLY'
        mix.inputs["Factor"].default_value = 1.0
        tint = tex_tint if tex_tint is not None else base_color
        mix.inputs[7].default_value = (tint[0], tint[1], tint[2], 1.0)

        nt.links.new(coord.outputs["UV"], mapping.inputs["Vector"])
        nt.links.new(mapping.outputs["Vector"], tex.inputs["Vector"])
        nt.links.new(tex.outputs["Color"], mix.inputs[6])
        nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = (base_color[0], base_color[1], base_color[2], 1.0)

    return mat


def create_materials(textures):
    return {
        "grass": make_material("Mat_Well_Grass", (0.28, 0.70, 0.30), roughness=0.88),
        "earth": make_material("Mat_Well_EarthPit", (0.22, 0.16, 0.10), roughness=0.92, tex_image=textures["earth"], tex_tint=(0.75, 0.68, 0.62), tex_scale=(3.0, 3.0)),
        "water": make_material("Mat_Well_Water", (0.08, 0.42, 0.64), roughness=0.08, tex_image=textures["water"], tex_tint=(0.72, 0.88, 0.96), tex_scale=(2.2, 2.2)),
        "stone_warm": make_material("Mat_Well_StoneWarm", (0.48, 0.44, 0.39), roughness=0.86, tex_image=textures["stone"], tex_tint=(0.82, 0.78, 0.72)),
        "stone_cool": make_material("Mat_Well_StoneCool", (0.38, 0.39, 0.40), roughness=0.86, tex_image=textures["stone"], tex_tint=(0.68, 0.71, 0.74)),
        "stone_rim": make_material("Mat_Well_StoneRim", (0.54, 0.50, 0.44), roughness=0.84, tex_image=textures["stone"], tex_tint=(0.88, 0.84, 0.77)),
        "mortar": make_material("Mat_Well_Mortar", (0.14, 0.13, 0.12), roughness=0.96),
        "wood_warm": make_material("Mat_Well_WoodWarm", (0.48, 0.31, 0.17), roughness=0.72, tex_image=textures["wood"], tex_tint=(0.88, 0.78, 0.68)),
        "wood_dark": make_material("Mat_Well_WoodDark", (0.30, 0.19, 0.10), roughness=0.76, tex_image=textures["wood"], tex_tint=(0.62, 0.54, 0.46)),
        "wood_shingle": make_material("Mat_Well_WoodShingle", (0.52, 0.37, 0.22), roughness=0.78, tex_image=textures["wood"], tex_tint=(0.94, 0.84, 0.74)),
        "rope": make_material("Mat_Well_Rope", (0.68, 0.54, 0.34), roughness=0.90, tex_image=textures["rope"], tex_tint=(0.96, 0.90, 0.80), tex_scale=(3.0, 1.0)),
        "iron": make_material("Mat_Well_Iron", (0.11, 0.11, 0.12), roughness=0.58, metallic=0.30),
    }


def link_obj(obj, parent=None):
    bpy.context.collection.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    return obj


def finalize_bmesh_to_object(bm, name, mat_or_mats, parent=None, location=(0, 0, 0), rotation=(0, 0, 0), smooth=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    uv_layer = mesh.uv_layers.new(name="UVMap")
    verts = mesh.vertices
    for poly in mesh.polygons:
        n = poly.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop_idx in poly.loop_indices:
            v = verts[mesh.loops[loop_idx].vertex_index].co
            if az >= ax and az >= ay:
                uv_layer.data[loop_idx].uv = (v.x * 0.45 + 0.5, v.y * 0.45 + 0.5)
            elif ax >= ay and ax >= az:
                uv_layer.data[loop_idx].uv = (v.y * 0.45 + 0.5, v.z * 0.45 + 0.5)
            else:
                uv_layer.data[loop_idx].uv = (v.x * 0.45 + 0.5, v.z * 0.45 + 0.5)

    if smooth:
        for poly in mesh.polygons:
            poly.use_smooth = True

    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rotation
    if isinstance(mat_or_mats, (list, tuple)):
        for m in mat_or_mats:
            obj.data.materials.append(m)
    elif mat_or_mats is not None:
        obj.data.materials.append(mat_or_mats)
    return link_obj(obj, parent)


def make_beveled_cobble_bmesh(size_x, size_y, size_z, rng, subdiv=2, wobble=0.075):
    """Create a smooth rounded superellipsoid cobblestone with organic crag variation (no pinched corners)."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=max(2, subdiv), radius=1.0)
    px_phase = rng.uniform(0.0, 6.28)
    py_phase = rng.uniform(0.0, 6.28)
    pz_phase = rng.uniform(0.0, 6.28)

    for v in bm.verts:
        d = v.co.normalized()
        # Superellipsoid squircle mapping (exponent p=3.6 gives chunky masonry blocks with soft beveled edges)
        p = 3.6
        denom = (abs(d.x) ** p + abs(d.y) ** p + abs(d.z) ** p) ** (1.0 / p)
        s = d / max(1e-5, denom)
        # Flatten top & bottom slightly like quarried flagstones/cobbles
        s.z = max(-0.88, min(0.88, s.z))
        crag = (
            math.sin(s.x * 3.1 + px_phase) * 0.50
            + math.cos(s.y * 3.5 + py_phase) * 0.35
            + math.sin(s.z * 4.2 + pz_phase) * 0.25
        ) * wobble
        scale_r = 1.0 + crag
        v.co = Vector((
            s.x * size_x * 0.5 * scale_r,
            s.y * size_y * 0.5 * scale_r,
            s.z * size_z * 0.5 * (1.0 + crag * 0.45),
        ))
    return bm


def make_beveled_plank_bmesh(sx, sy, sz, bevel_amt=0.015, rng=None, taper_top=1.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= sx
        v.co.y *= sy
        v.co.z *= sz
        if v.co.y > 0 and taper_top != 1.0:
            v.co.x *= taper_top
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(bevel_amt, min(sx, sy, sz) * 0.22), segments=1, affect='EDGES', clamp_overlap=True)
    if rng is not None:
        for v in bm.verts:
            v.co.x += rng.uniform(-0.004, 0.004)
            v.co.y += rng.uniform(-0.004, 0.004)
            v.co.z += rng.uniform(-0.004, 0.004)
    return bm


def make_cylinder_bmesh(radius_bot, radius_top, height, segs=24, cap_ends=True):
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=cap_ends,
        cap_tris=False,
        segments=segs,
        radius1=radius_bot,
        radius2=radius_top,
        depth=height,
    )
    return bm


def make_torus_bmesh(major_r, minor_r, major_segs=32, minor_segs=10):
    bm = bmesh.new()
    ring_verts = []
    for i in range(major_segs):
        theta = (2.0 * math.pi * i) / major_segs
        ct, st = math.cos(theta), math.sin(theta)
        loop = []
        for j in range(minor_segs):
            phi = (2.0 * math.pi * j) / minor_segs
            cp, sp = math.cos(phi), math.sin(phi)
            r = major_r + minor_r * cp
            loop.append(bm.verts.new((ct * r, st * r, minor_r * sp)))
        ring_verts.append(loop)
    for i in range(major_segs):
        ni = (i + 1) % major_segs
        for j in range(minor_segs):
            nj = (j + 1) % minor_segs
            bm.faces.new((ring_verts[i][j], ring_verts[ni][j], ring_verts[ni][nj], ring_verts[i][nj]))
    return bm


def build_water_hole(root_parent, mats, rng):
    """Build Group 1: Well_WaterHole (initial state matching Photo 1: grass rim + earth/stone pit + water + natural rim stones)."""
    group = bpy.data.objects.new("Well_WaterHole", None)
    link_obj(group, root_parent)

    # 1. Ground Collar (outer square 5.5m x 5.5m blending flush onto Island_Phase2 cutout, sloping into circular pit r=1.38m..1.05m down to Z=-0.78m)
    bm = bmesh.new()
    segs = 48
    rings = []
    # Ring profiles: (radius_or_square_half, z, is_square, mat_idx)
    profile = [
        (2.90, -0.038, True, 0),   # Outer skirt tucked outside the 2.40m pit cutout
        (2.60, 0.006, True, 0),    # Flush square lip sealing past the 2.40m pit cutout with zero gap/hairline
        (2.10, 0.018, False, 0),   # Outer grass collar ring
        (1.66, 0.036, False, 0),   # Rim grass transition
        (1.42, 0.022, False, 1),   # Earth/mud rim edge
        (1.30, -0.18, False, 1),   # Pit inner upper bank
        (1.20, -0.48, False, 1),   # Pit inner lower wall
        (0.95, -0.74, False, 1),   # Pit floor outer
        (0.45, -0.78, False, 1),   # Pit floor inner
    ]
    for radius, z, is_sq, _ in profile:
        loop = []
        for s in range(segs):
            ang = (2.0 * math.pi * s) / segs
            ca, sa = math.cos(ang), math.sin(ang)
            if is_sq:
                denom = max(abs(ca), abs(sa), 1e-5)
                x = (ca / denom) * radius
                y = (sa / denom) * radius
            else:
                jitter = 1.0 + (math.sin(ang * 5.0) * 0.025 + math.cos(ang * 7.0) * 0.018) if radius < 2.0 else 1.0
                x = ca * radius * jitter
                y = sa * radius * jitter
            loop.append(bm.verts.new((x, y, z)))
        rings.append(loop)

    center_bot = bm.verts.new((0.0, 0.0, -0.80))
    for r_idx in range(len(rings) - 1):
        mat_i = 0 if r_idx <= 2 else 1  # Grass collar rings (outermost 3), then Earth/pit inner wall & floor
        for s in range(segs):
            ns = (s + 1) % segs
            f = bm.faces.new((rings[r_idx][s], rings[r_idx][ns], rings[r_idx + 1][ns], rings[r_idx + 1][s]))
            f.material_index = mat_i

    last_ring = rings[-1]
    for s in range(segs):
        ns = (s + 1) % segs
        f = bm.faces.new((last_ring[s], last_ring[ns], center_bot))
        f.material_index = 1

    finalize_bmesh_to_object(bm, "WH_GroundCollar", [mats["grass"], mats["earth"]], parent=group, smooth=True)

    # 2. Inner Pit Stone Lining Rings (visible inside water & around inner bank like Photo 1)
    for idx in range(18):
        ang = (2.0 * math.pi * idx) / 18.0 + rng.uniform(-0.08, 0.08)
        r = 1.32 + rng.uniform(-0.04, 0.04)
        bm_s = make_beveled_cobble_bmesh(0.46, 0.28, 0.36, rng, subdiv=1, wobble=0.10)
        mat_s = mats["stone_cool"] if idx % 2 == 0 else mats["stone_warm"]
        finalize_bmesh_to_object(
            bm_s,
            f"WH_InnerBankStone_{idx:02d}",
            mat_s,
            parent=group,
            location=(math.cos(ang) * r, math.sin(ang) * r, -0.14 + rng.uniform(-0.05, 0.04)),
            rotation=(rng.uniform(-0.18, 0.18), rng.uniform(-0.18, 0.18), ang + math.pi * 0.5),
            smooth=True,
        )

    # 3. Natural Fieldstone Rim around Ground Level (18 irregular stones at R = 1.46..1.72 so stone wall sits cleanly atop/around them)
    for idx in range(20):
        ang = (2.0 * math.pi * idx) / 20.0 + rng.uniform(-0.06, 0.06)
        r = 1.54 + rng.uniform(-0.08, 0.16)
        sx = rng.uniform(0.42, 0.64)
        sy = rng.uniform(0.34, 0.50)
        sz = rng.uniform(0.18, 0.30)
        bm_rim = make_beveled_cobble_bmesh(sx, sy, sz, rng, subdiv=2, wobble=0.12)
        mat_s = mats["stone_rim"] if idx % 3 != 2 else mats["stone_cool"]
        finalize_bmesh_to_object(
            bm_rim,
            f"WH_RimStone_{idx:02d}",
            mat_s,
            parent=group,
            location=(math.cos(ang) * r, math.sin(ang) * r, sz * 0.34),
            rotation=(rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15), ang + math.pi * 0.5 + rng.uniform(-0.2, 0.2)),
            smooth=True,
        )

    # 4. Closed-Manifold Sparkling Recessed Water Disc with Concentric Ripple Wave Geometry at Z = -0.060
    bm_w = bmesh.new()
    w_segs = 48
    w_rings = 7
    water_r = 1.44
    z_bot_w = -0.22
    w_center_top = bm_w.verts.new((0.0, 0.0, -0.055))
    w_center_bot = bm_w.verts.new((0.0, 0.0, z_bot_w))
    ring_loops = []
    bot_loops = []
    for ri in range(1, w_rings + 1):
        rr = (ri / w_rings) * water_r
        z_rip = -0.060 + 0.014 * math.sin(ri * 2.1) * (1.0 - ri / (w_rings + 1))
        t_loop = []
        b_loop = []
        for s in range(w_segs):
            ang = (2.0 * math.pi * s) / w_segs
            x = math.cos(ang) * rr
            y = math.sin(ang) * rr
            z_var = z_rip + 0.006 * math.cos(ang * 3.0 + ri)
            t_loop.append(bm_w.verts.new((x, y, z_var)))
            b_loop.append(bm_w.verts.new((x, y, z_bot_w)))
        ring_loops.append(t_loop)
        bot_loops.append(b_loop)

    for s in range(w_segs):
        ns = (s + 1) % w_segs
        bm_w.faces.new((w_center_top, ring_loops[0][s], ring_loops[0][ns]))
        bm_w.faces.new((w_center_bot, bot_loops[0][ns], bot_loops[0][s]))
    for ri in range(w_rings - 1):
        for s in range(w_segs):
            ns = (s + 1) % w_segs
            bm_w.faces.new((ring_loops[ri][s], ring_loops[ri + 1][s], ring_loops[ri + 1][ns], ring_loops[ri][ns]))
            bm_w.faces.new((bot_loops[ri][ns], bot_loops[ri + 1][ns], bot_loops[ri + 1][s], bot_loops[ri][s]))
    # Stitch outer rim wall so mesh is 100% closed manifold (recalc_face_normals guaranteed +Z outward!)
    for s in range(w_segs):
        ns = (s + 1) % w_segs
        bm_w.faces.new((ring_loops[-1][s], bot_loops[-1][s], bot_loops[-1][ns], ring_loops[-1][ns]))

    finalize_bmesh_to_object(bm_w, "WH_WaterSurface", mats["water"], parent=group, smooth=True)
    return group


def build_stone_wall(root_parent, mats, rng):
    """Build Group 2: Well_StoneWall (built after Keliling = 44 cm, matching Photo 2's cobblestone well cylinder)."""
    group = bpy.data.objects.new("Well_StoneWall", None)
    link_obj(group, root_parent)

    # 1. Ground Base Flagstones Collar (flat apron stones right outside the well wall as in Photo 2)
    base_group = bpy.data.objects.new("SW_BaseFlagstones", None)
    link_obj(base_group, group)
    for i in range(16):
        ang = (2.0 * math.pi * i) / 16.0 + rng.uniform(-0.05, 0.05)
        r = 1.76 + rng.uniform(-0.04, 0.06)
        sx = rng.uniform(0.68, 0.86)
        sy = rng.uniform(0.52, 0.64)
        sz = rng.uniform(0.14, 0.20)
        bm_flag = make_beveled_cobble_bmesh(sx, sy, sz, rng, subdiv=1, wobble=0.08)
        finalize_bmesh_to_object(
            bm_flag,
            f"SW_Flagstone_{i:02d}",
            mats["stone_warm"] if i % 2 == 0 else mats["stone_cool"],
            parent=base_group,
            location=(math.cos(ang) * r, math.sin(ang) * r, sz * 0.42),
            rotation=(0.0, 0.0, ang + math.pi * 0.5),
            smooth=True,
        )

    # 2. Inner Mortar Core Cylinder (hollow stone-lined tube so no daylight leaks through cobblestone gaps)
    bm_m = bmesh.new()
    m_segs = 36
    r_in = 1.15
    r_out = 1.44
    z_bot = 0.04
    z_top = 1.52
    ring_in_b = [bm_m.verts.new((math.cos(2 * math.pi * i / m_segs) * r_in, math.sin(2 * math.pi * i / m_segs) * r_in, z_bot)) for i in range(m_segs)]
    ring_out_b = [bm_m.verts.new((math.cos(2 * math.pi * i / m_segs) * r_out, math.sin(2 * math.pi * i / m_segs) * r_out, z_bot)) for i in range(m_segs)]
    ring_in_t = [bm_m.verts.new((math.cos(2 * math.pi * i / m_segs) * r_in, math.sin(2 * math.pi * i / m_segs) * r_in, z_top)) for i in range(m_segs)]
    ring_out_t = [bm_m.verts.new((math.cos(2 * math.pi * i / m_segs) * r_out, math.sin(2 * math.pi * i / m_segs) * r_out, z_top)) for i in range(m_segs)]
    for i in range(m_segs):
        ni = (i + 1) % m_segs
        bm_m.faces.new((ring_out_b[i], ring_out_b[ni], ring_out_t[ni], ring_out_t[i]))
        bm_m.faces.new((ring_in_b[ni], ring_in_b[i], ring_in_t[i], ring_in_t[ni]))
        bm_m.faces.new((ring_out_t[i], ring_out_t[ni], ring_in_t[ni], ring_in_t[i]))
        bm_m.faces.new((ring_in_b[i], ring_in_b[ni], ring_out_b[ni], ring_out_b[i]))
    finalize_bmesh_to_object(bm_m, "SW_MortarCore", mats["mortar"], parent=group, smooth=False)

    # 3. 4 Courses of Sculpted Rounded Cobblestones (outer AND visible inside stone courses!)
    courses = [
        (0.24, 16, 0.34),
        (0.58, 17, 0.34),
        (0.92, 16, 0.33),
        (1.26, 17, 0.32),
    ]
    for c_idx, (z_c, count, stone_h) in enumerate(courses):
        course_obj = bpy.data.objects.new(f"SW_Course_{c_idx + 1:02d}", None)
        link_obj(course_obj, group)
        phase = (c_idx % 2) * (math.pi / count)
        for i in range(count):
            ang = (2.0 * math.pi * i) / count + phase + rng.uniform(-0.025, 0.025)
            arc_w = (2.0 * math.pi * 1.44) / count * rng.uniform(0.90, 1.04)
            depth = rng.uniform(0.46, 0.56)
            h_var = stone_h * rng.uniform(0.92, 1.12)
            bm_st = make_beveled_cobble_bmesh(arc_w, depth, h_var, rng, subdiv=2, wobble=0.10)
            mat_st = mats["stone_warm"] if (i + c_idx) % 3 != 1 else mats["stone_cool"]
            finalize_bmesh_to_object(
                bm_st,
                f"SW_Cobble_C{c_idx + 1}_{i:02d}",
                mat_st,
                parent=course_obj,
                location=(math.cos(ang) * 1.38, math.sin(ang) * 1.38, z_c + rng.uniform(-0.02, 0.02)),
                rotation=(rng.uniform(-0.05, 0.05), rng.uniform(-0.05, 0.05), ang + math.pi * 0.5),
                smooth=True,
            )

    # 4. Thick Rounded Coping / Top Rim Capstones (Z = 1.56..1.80, matching Photo 2's thick stone lip)
    coping_obj = bpy.data.objects.new("SW_TopCopingStones", None)
    link_obj(coping_obj, group)
    rim_count = 14
    for i in range(rim_count):
        ang = (2.0 * math.pi * i) / rim_count
        arc_w = (2.0 * math.pi * 1.46) / rim_count * 1.02
        bm_cap = make_beveled_cobble_bmesh(arc_w, 0.62, 0.30, rng, subdiv=2, wobble=0.07)
        mat_cap = mats["stone_rim"] if i % 2 == 0 else mats["stone_warm"]
        finalize_bmesh_to_object(
            bm_cap,
            f"SW_RimCapstone_{i:02d}",
            mat_cap,
            parent=coping_obj,
            location=(math.cos(ang) * 1.43, math.sin(ang) * 1.43, 1.62),
            rotation=(0.0, 0.0, ang + math.pi * 0.5),
            smooth=True,
        )

    return group


def build_roof_and_cover(root_parent, mats, rng):
    """Build Group 3: Well_RoofCover (built after Luas = 154 cm², includes circular wooden lid + Photo 2 posts, roof shingles, pulley wheel, & bucket)."""
    group = bpy.data.objects.new("Well_RoofCover", None)
    link_obj(group, root_parent)

    # 1. Circular Wooden Well Cover / Hatch (Penutup Sumur = Luas Lingkaran, sitting on top of the coping rim at Z = 1.76)
    lid_group = bpy.data.objects.new("RC_WellLid", None)
    link_obj(lid_group, group)

    # Circular rim ring of the wooden lid (annulus R_out=1.48, R_in=1.28) + planked center discs
    num_planks = 9
    lid_radius = 1.42
    plank_step = (2.0 * lid_radius) / num_planks
    for i in range(num_planks):
        py = -lid_radius + (i + 0.5) * plank_step
        chord_half = math.sqrt(max(0.05, lid_radius * lid_radius - py * py))
        p_len = chord_half * 2.0 * 0.98
        bm_p = make_beveled_plank_bmesh(p_len, plank_step * 0.92, 0.10, bevel_amt=0.015, rng=rng)
        finalize_bmesh_to_object(
            bm_p,
            f"RC_LidPlank_{i:02d}",
            mats["wood_warm"] if i % 2 == 0 else mats["wood_shingle"],
            parent=lid_group,
            location=(0.0, py, 1.78),
        )

    # Beveled outer collar ring around the wooden lid
    bm_ring = make_torus_bmesh(1.42, 0.08, major_segs=36, minor_segs=10)
    finalize_bmesh_to_object(bm_ring, "RC_LidOuterRim", mats["wood_dark"], parent=lid_group, location=(0.0, 0.0, 1.79), smooth=True)

    # Two transverse batten bars + iron lifting rings on the wooden cover
    for bx in (-0.62, 0.62):
        bm_bat = make_beveled_plank_bmesh(0.18, 2.20, 0.07, bevel_amt=0.014)
        finalize_bmesh_to_object(bm_bat, f"RC_LidBatten_{'L' if bx < 0 else 'R'}", mats["wood_dark"], parent=lid_group, location=(bx, 0.0, 1.85))
    bm_eye = make_torus_bmesh(0.11, 0.032, major_segs=20, minor_segs=8)
    finalize_bmesh_to_object(bm_eye, "RC_LidRopeCollar", mats["iron"], parent=lid_group, location=(0.0, 0.0, 1.85), smooth=True)

    # 2. Twin Vertical Timber Posts & Crossbeams (X = ±1.78m, rising from stone plinth to roof apex Z=4.55m)
    frame_group = bpy.data.objects.new("RC_TimberFrame", None)
    link_obj(frame_group, group)
    post_x = 1.78
    for side_name, sx_sign in (("L", -1.0), ("R", 1.0)):
        px = sx_sign * post_x
        bm_post = make_beveled_plank_bmesh(0.28, 0.28, 4.30, bevel_amt=0.025, rng=rng)
        finalize_bmesh_to_object(
            bm_post,
            f"RC_Post_{side_name}",
            mats["wood_dark"],
            parent=frame_group,
            location=(px, 0.0, 2.16),
        )
        # Angled knee braces bracing inward & outward to the roof rafters
        for by_sign, bname in ((-1.0, "Front"), (1.0, "Back")):
            bm_brace = make_beveled_plank_bmesh(0.18, 1.18, 0.18, bevel_amt=0.018)
            finalize_bmesh_to_object(
                bm_brace,
                f"RC_Brace_{side_name}_{bname}",
                mats["wood_dark"],
                parent=frame_group,
                location=(px, by_sign * 0.58, 3.22),
                rotation=(by_sign * math.radians(-38.0), 0.0, 0.0),
            )
        bm_tie = make_beveled_plank_bmesh(0.22, 2.85, 0.22, bevel_amt=0.02)
        finalize_bmesh_to_object(
            bm_tie,
            f"RC_RafterTie_{side_name}",
            mats["wood_dark"],
            parent=frame_group,
            location=(px, 0.0, 3.22),
        )

    # Heavy Ridge Beam running along top X with carved overhanging tails matching Photo 2
    bm_ridge = make_beveled_plank_bmesh(5.10, 0.26, 0.36, bevel_amt=0.028, rng=rng)
    finalize_bmesh_to_object(bm_ridge, "RC_RidgeBeam", mats["wood_dark"], parent=frame_group, location=(0.0, 0.0, 4.68))

    # Gable triangle plank walls under the front/back slope near the ridge at L & R posts
    for side_name, sx_sign in (("L", -1.0), ("R", 1.0)):
        for tier_idx, (tz, tw) in enumerate(((3.52, 2.25), (3.86, 1.55), (4.20, 0.85))):
            bm_gb = make_beveled_plank_bmesh(0.14, tw, 0.28, bevel_amt=0.015)
            finalize_bmesh_to_object(
                bm_gb,
                f"RC_GableBeam_{side_name}_{tier_idx}",
                mats["wood_warm"],
                parent=frame_group,
                location=(sx_sign * post_x, 0.0, tz),
            )

    # 3. Winch Axle, Wound Rope Coils, & Spoked Pulley Wheel (right post X = +2.02)
    winch_group = bpy.data.objects.new("RC_WinchAndPulley", None)
    link_obj(winch_group, group)
    axle_z = 2.64
    bm_axle = make_cylinder_bmesh(0.14, 0.14, 4.18, segs=18)
    finalize_bmesh_to_object(
        bm_axle,
        "RC_WinchAxle",
        mats["wood_warm"],
        parent=winch_group,
        location=(0.14, 0.0, axle_z),
        rotation=(0.0, math.radians(90.0), 0.0),
        smooth=True,
    )

    # Helical / wrapped rope rings around center of axle
    for w_i in range(11):
        wx = -0.35 + w_i * 0.07
        bm_wrap = make_torus_bmesh(0.165, 0.038, major_segs=20, minor_segs=8)
        finalize_bmesh_to_object(
            bm_wrap,
            f"RC_WinchRopeCoil_{w_i:02d}",
            mats["rope"],
            parent=winch_group,
            location=(wx, 0.0, axle_z),
            rotation=(0.0, math.radians(90.0), 0.0),
            smooth=True,
        )

    # Vertical rope hanging down from winch into the lid eyelet
    bm_droprope = make_cylinder_bmesh(0.036, 0.036, axle_z - 1.82, segs=10)
    finalize_bmesh_to_object(
        bm_droprope,
        "RC_VerticalRope",
        mats["rope"],
        parent=winch_group,
        location=(0.0, 0.0, 1.82 + (axle_z - 1.82) * 0.5),
        smooth=True,
    )
    # Dark wood cap inside lid eyelet so water does not bleed through hole visually
    bm_cap_eye = make_cylinder_bmesh(0.11, 0.11, 0.09, segs=14)
    finalize_bmesh_to_object(bm_cap_eye, "RC_LidCenterPlug", mats["wood_dark"], parent=lid_group, location=(0.0, 0.0, 1.81))

    # Prominent Spoked Pulley Wheel on right side (X = +2.02) facing outward cleanly
    wheel_x = post_x + 0.24
    wheel_r = 0.70
    bm_wrim = make_torus_bmesh(wheel_r, 0.095, major_segs=32, minor_segs=10)
    finalize_bmesh_to_object(
        bm_wrim,
        "RC_PulleyWheel_Rim",
        mats["wood_warm"],
        parent=winch_group,
        location=(wheel_x, 0.0, axle_z),
        rotation=(0.0, math.radians(90.0), 0.0),
        smooth=True,
    )
    bm_hub = make_cylinder_bmesh(0.18, 0.18, 0.22, segs=18)
    finalize_bmesh_to_object(
        bm_hub,
        "RC_PulleyWheel_Hub",
        mats["wood_dark"],
        parent=winch_group,
        location=(wheel_x + 0.02, 0.0, axle_z),
        rotation=(0.0, math.radians(90.0), 0.0),
        smooth=True,
    )
    for sp_i in range(6):
        sp_ang = (math.pi * sp_i) / 3.0
        bm_sp = make_beveled_plank_bmesh(0.11, 0.10, wheel_r * 1.92, bevel_amt=0.012)
        finalize_bmesh_to_object(
            bm_sp,
            f"RC_PulleySpoke_{sp_i:02d}",
            mats["wood_warm"],
            parent=winch_group,
            location=(wheel_x, 0.0, axle_z),
            rotation=(sp_ang, 0.0, 0.0),
        )

    # 4. Pitched Stepped Wooden Shingle Roof (Front -Y and Back +Y slopes)
    roof_group = bpy.data.objects.new("RC_ShingleRoof", None)
    link_obj(roof_group, group)

    pitch_deg = 42.0
    pitch_rad = math.radians(pitch_deg)
    slope_len = 2.48
    roof_w = 4.55
    ridge_z = 4.54

    for slope_sign, s_label in ((-1.0, "Front"), (1.0, "Back")):
        # Under-roof solid timber sheathing panel
        mid_d = slope_len * 0.5
        cy = slope_sign * math.cos(pitch_rad) * mid_d
        cz = ridge_z - math.sin(pitch_rad) * mid_d - 0.08
        bm_board = make_beveled_plank_bmesh(roof_w - 0.18, slope_len, 0.10, bevel_amt=0.015)
        finalize_bmesh_to_object(
            bm_board,
            f"RC_RoofSheathing_{s_label}",
            mats["wood_dark"],
            parent=roof_group,
            location=(0.0, cy, cz),
            rotation=(slope_sign * (-pitch_rad), 0.0, 0.0),
        )

        # Exposed rafter tails poking below eaves
        for rf_i in range(5):
            rx = -1.75 + rf_i * (3.50 / 4.0)
            r_d = slope_len + 0.04
            bm_raf = make_beveled_plank_bmesh(0.18, 0.65, 0.16, bevel_amt=0.015)
            finalize_bmesh_to_object(
                bm_raf,
                f"RC_RafterTail_{s_label}_{rf_i}",
                mats["wood_dark"],
                parent=roof_group,
                location=(rx, slope_sign * math.cos(pitch_rad) * (r_d - 0.16), ridge_z - math.sin(pitch_rad) * (r_d - 0.16) - 0.14),
                rotation=(slope_sign * (-pitch_rad), 0.0, 0.0),
            )

        # 4 stepped courses of chunky beveled wooden shingles matching Photo 2
        num_rows = 4
        cols = 9
        shingle_w = roof_w / cols
        shingle_l = 0.66
        for row in range(num_rows):
            d_along = 0.34 + row * 0.53
            x_stag = ((row % 2) * 0.5 - 0.25) * shingle_w * 0.35
            row_cols = cols + (1 if row % 2 == 1 else 0)
            for col in range(row_cols):
                sx = -roof_w * 0.5 + (col + 0.5) * (roof_w / row_cols) + rng.uniform(-0.012, 0.012)
                sw_var = (roof_w / row_cols) * rng.uniform(0.90, 0.96)
                sl_var = shingle_l * rng.uniform(0.94, 1.04)
                st_var = rng.uniform(0.065, 0.088)
                # Slight overlap shingle tilt (+3 deg steeper than slope)
                s_rot_x = slope_sign * (-pitch_rad + math.radians(-3.5 + rng.uniform(-1.0, 1.0)))
                normal_up = Vector((0.0, slope_sign * math.sin(pitch_rad), math.cos(pitch_rad))) * (0.045 + (num_rows - row) * 0.008)
                base_pos = Vector((sx, slope_sign * math.cos(pitch_rad) * d_along, ridge_z - math.sin(pitch_rad) * d_along)) + normal_up

                bm_sh = make_beveled_plank_bmesh(sw_var, sl_var, st_var, bevel_amt=0.014, rng=rng, taper_top=0.97)
                mat_sh = mats["wood_shingle"] if (row + col) % 3 != 0 else mats["wood_warm"]
                finalize_bmesh_to_object(
                    bm_sh,
                    f"RC_Shingle_{s_label}_R{row}_{col:02d}",
                    mat_sh,
                    parent=roof_group,
                    location=(base_pos.x, base_pos.y, base_pos.z),
                    rotation=(s_rot_x, rng.uniform(-0.02, 0.02), rng.uniform(-0.03, 0.03)),
                )

    # Ridge cap shingles along the very peak
    bm_cap = make_beveled_plank_bmesh(4.55, 0.42, 0.14, bevel_amt=0.022)
    finalize_bmesh_to_object(bm_cap, "RC_RoofCapBeam", mats["wood_dark"], parent=roof_group, location=(0.0, 0.0, ridge_z + 0.06))

    # 5. Coopered Wooden Bucket & Slack Rope beside the well at front-left (-2.28, -0.78, 0) as in Photo 2
    bucket_group = bpy.data.objects.new("RC_WoodenBucket", None)
    link_obj(bucket_group, group)
    bx, by = -2.26, -0.78
    num_staves = 14
    r_bot_b, r_top_b, b_h = 0.25, 0.34, 0.64
    for s_i in range(num_staves):
        ang = (2.0 * math.pi * s_i) / num_staves
        r_mid = (r_bot_b + r_top_b) * 0.5
        flare = math.atan2(r_top_b - r_bot_b, b_h)
        bm_sv = make_beveled_plank_bmesh(0.135, 0.055, b_h, bevel_amt=0.008)
        finalize_bmesh_to_object(
            bm_sv,
            f"RC_BucketStave_{s_i:02d}",
            mats["wood_warm"] if s_i % 2 == 0 else mats["wood_shingle"],
            parent=bucket_group,
            location=(bx + math.cos(ang) * r_mid, by + math.sin(ang) * r_mid, b_h * 0.5 + 0.02),
            rotation=(math.sin(ang) * flare, -math.cos(ang) * flare, ang + math.pi * 0.5),
        )
    # Bucket floor disc
    bm_bf = make_cylinder_bmesh(0.24, 0.24, 0.05, segs=18)
    finalize_bmesh_to_object(bm_bf, "RC_BucketFloor", mats["wood_dark"], parent=bucket_group, location=(bx, by, 0.08))
    # Two dark iron barrel hoops wrapping outside staves
    for hoop_z, hoop_r in ((0.18, 0.305), (0.52, 0.362)):
        bm_hp = make_torus_bmesh(hoop_r, 0.022, major_segs=24, minor_segs=6)
        finalize_bmesh_to_object(bm_hp, f"RC_BucketHoop_{hoop_z:.2f}", mats["iron"], parent=bucket_group, location=(bx, by, hoop_z), smooth=True)
    # Rope handle arc on bucket
    handle_pts = []
    for k in range(13):
        a = (math.pi * k) / 12.0
        handle_pts.append(Vector((bx + math.cos(a) * 0.34, by, b_h + 0.02 + math.sin(a) * 0.28)))
    create_rope_tube_along_points(handle_pts, 0.024, "RC_BucketHandle", mats["rope"], bucket_group)

    # Draped side rope curling down from the front-left coping rim outside the flagstones beside the bucket as in Photo 2
    drape_pts = [
        Vector((-1.32, -0.32, 1.70)),
        Vector((-1.54, -0.54, 1.76)),
        Vector((-1.72, -0.62, 1.32)),
        Vector((-1.80, -0.68, 0.72)),
        Vector((-1.86, -0.76, 0.24)),
        Vector((-1.98, -0.92, 0.14)),
        Vector((-2.14, -1.16, 0.09)),
        Vector((-2.38, -1.30, 0.06)),
    ]
    create_rope_tube_along_points(drape_pts, 0.032, "RC_DrapeRope", mats["rope"], bucket_group)

    return group


def create_rope_tube_along_points(points, radius, name, mat, parent, segs=8):
    bm = bmesh.new()
    rings = []
    for idx, p in enumerate(points):
        if idx == 0:
            tang = (points[1] - points[0]).normalized()
        elif idx == len(points) - 1:
            tang = (points[-1] - points[-2]).normalized()
        else:
            tang = (points[idx + 1] - points[idx - 1]).normalized()
        up = Vector((0, 0, 1)) if abs(tang.z) < 0.92 else Vector((1, 0, 0))
        side = tang.cross(up).normalized()
        binorm = side.cross(tang).normalized()
        loop = []
        for s in range(segs):
            a = (2.0 * math.pi * s) / segs
            offset = (side * math.cos(a) + binorm * math.sin(a)) * radius
            loop.append(bm.verts.new(p + offset))
        rings.append(loop)
    for r in range(len(rings) - 1):
        for s in range(segs):
            ns = (s + 1) % segs
            bm.faces.new((rings[r][s], rings[r][ns], rings[r + 1][ns], rings[r + 1][s]))
    bm.faces.new(reversed(rings[0]))
    bm.faces.new(rings[-1])
    finalize_bmesh_to_object(bm, name, mat, parent=parent, smooth=True)


def setup_preview_scene():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE_NEXT' if hasattr(bpy.types, 'ShaderNode') else 'BLENDER_EEVEE'
    # Add sun light + warm rim light for viewport inspection
    sun_data = bpy.data.lights.new(name="Preview_Sun", type='SUN')
    sun_data.energy = 3.2
    sun_obj = bpy.data.objects.new(name="Preview_Sun", object_data=sun_data)
    bpy.context.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(48), math.radians(15), math.radians(-35))

    cam_data = bpy.data.cameras.new(name="Preview_Cam")
    cam_obj = bpy.data.objects.new(name="Preview_Cam", object_data=cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = (6.2, -9.2, 4.9)
    direction = Vector((-0.1, 0.0, 2.05)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_obj

    if not bpy.app.background and bpy.context.screen is not None:
        for area in bpy.context.screen.areas:
            if area.type == 'VIEW_3D':
                for space in area.spaces:
                    if space.type == 'VIEW_3D':
                        space.shading.type = 'MATERIAL'
                        space.region_3d.view_perspective = 'CAMERA'
                break


def build_well_scene(export_fbx=True):
    clear_scene()
    rng = random.Random(42)
    textures = generate_tileable_textures(TEX_DIR)
    mats = create_materials(textures)

    well_root = bpy.data.objects.new("Well_Sumur_Root", None)
    link_obj(well_root, None)

    wh = build_water_hole(well_root, mats, rng)
    sw = build_stone_wall(well_root, mats, rng)
    rc = build_roof_and_cover(well_root, mats, rng)

    setup_preview_scene()

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)

    if export_fbx:
        os.makedirs(os.path.dirname(FBX_PATH), exist_ok=True)
        bpy.ops.object.select_all(action='DESELECT')
        for root_obj in (well_root, wh, sw, rc):
            root_obj.select_set(True)
            for child in root_obj.children_recursive:
                child.select_set(True)
        bpy.context.view_layer.objects.active = well_root
        bpy.ops.export_scene.fbx(
            filepath=FBX_PATH,
            use_selection=True,
            apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_ALL',
            bake_space_transform=False,
            use_mesh_modifiers=True,
            path_mode='COPY',
            embed_textures=True,
        )
        print(f"[gen_well] Exported modular well FBX ({os.path.getsize(FBX_PATH)} bytes) to {FBX_PATH}")

    print("[gen_well] Complete! Groups: Well_WaterHole, Well_StoneWall, Well_RoofCover")


if globals().get("__name__", "__main__") == "__main__":
    build_well_scene(export_fbx=True)
