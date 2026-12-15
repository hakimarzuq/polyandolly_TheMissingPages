"""Generate Chapter 2 Solid-Color Papercraft Props (Kit_SnowPine_Tree & Kit_WovenLantern) in Blender.

Matches the two user-provided reference images:
1. Kit_SnowPine_Tree  (~9.35m tall, R~2.95m, 4 tiers of faceted white snow cones over fringed teal paper tabs,
                       flared cardboard buttress roots & trunk, polygonal grass base + snowy rocks + grass tufts)
2. Kit_WovenLantern   (~3.72m tall, R~1.45m, asymmetric tilted rectangular timber frame with snow top cap,
                       tall faceted warm yellow lantern core, wrapped rope cords + center knot & paper tassel,
                       snowy faceted stone pedestal + small rocks & grass tufts)

All materials use clean solid Principled BSDF colors (zero texture maps).
Saves to Tools/Blender/Ch2_Props_Lantern_Pine.blend and renders a preview PNG.
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector


PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_OUT_PATH = os.path.join(os.path.dirname(__file__), "Ch2_Props_Lantern_Pine.blend")


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_or_create_collection(name, parent=None):
    col = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(col)
    else:
        parent.children.link(col)
    return col


def make_solid_mat(name, rgba, roughness=0.78, emission_strength=0.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (300, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (0, 0)
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.20

    if emission_strength > 0.0:
        if "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = rgba
        if "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = emission_strength

    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    mat.diffuse_color = rgba
    return mat


def create_material_library():
    return {
        # Snow Pine Tree Solid Colors
        "pine_trunk": make_solid_mat("Mat_Ch2_Solid_PineTrunk", (0.28, 0.14, 0.07, 1.0), roughness=0.84),
        "pine_teal": make_solid_mat("Mat_Ch2_Solid_PineTeal", (0.14, 0.36, 0.33, 1.0), roughness=0.78),
        "snow_white": make_solid_mat("Mat_Ch2_Solid_SnowWhite", (0.86, 0.89, 0.94, 1.0), roughness=0.72),
        "stone_grey": make_solid_mat("Mat_Ch2_Solid_StoneGrey", (0.34, 0.30, 0.33, 1.0), roughness=0.86),
        "olive_grass": make_solid_mat("Mat_Ch2_Solid_OliveGrass", (0.43, 0.46, 0.25, 1.0), roughness=0.82),

        # Woven Lantern Solid Colors
        "lantern_wood": make_solid_mat("Mat_Ch2_Solid_LanternWood", (0.34, 0.17, 0.09, 1.0), roughness=0.82),
        "lantern_amber": make_solid_mat("Mat_Ch2_Solid_LanternAmber", (0.95, 0.56, 0.05, 1.0), roughness=0.52, emission_strength=0.35),
        "rope_cream": make_solid_mat("Mat_Ch2_Solid_RopeCream", (0.64, 0.49, 0.32, 1.0), roughness=0.84),
        "stone_plum": make_solid_mat("Mat_Ch2_Solid_StonePlum", (0.39, 0.33, 0.38, 1.0), roughness=0.86),
    }


def create_empty(name, col, location=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    obj.empty_display_type = "PLAIN_AXES"
    obj.empty_display_size = 0.8
    obj.location = location
    col.objects.link(obj)
    return obj


def finalize_mesh(bm, mesh_name, mat_list, col, parent=None):
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    for f in bm.faces:
        f.smooth = False
    mesh = bpy.data.meshes.new(mesh_name)
    bm.to_mesh(mesh)
    bm.free()
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    for m in mat_list:
        mesh.materials.append(m)

    obj = bpy.data.objects.new(mesh_name, mesh)
    if parent is not None:
        obj.parent = parent
    col.objects.link(obj)
    return obj


def add_box(bm, center, size, mat_idx=0, rot_euler=None, taper_top=1.0, xform=None):
    sx, sy, sz = size
    verts = [
        Vector((-0.5 * sx, -0.5 * sy, -0.5 * sz)),
        Vector((0.5 * sx, -0.5 * sy, -0.5 * sz)),
        Vector((0.5 * sx, 0.5 * sy, -0.5 * sz)),
        Vector((-0.5 * sx, 0.5 * sy, -0.5 * sz)),
        Vector((-0.5 * sx * taper_top, -0.5 * sy * taper_top, 0.5 * sz)),
        Vector((0.5 * sx * taper_top, -0.5 * sy * taper_top, 0.5 * sz)),
        Vector((0.5 * sx * taper_top, 0.5 * sy * taper_top, 0.5 * sz)),
        Vector((-0.5 * sx * taper_top, 0.5 * sy * taper_top, 0.5 * sz)),
    ]
    rot = Euler(rot_euler).to_matrix().to_4x4() if rot_euler else Matrix.Identity(4)
    c = Vector(center)
    bvs = []
    for v in verts:
        p = c + (rot @ v)
        if xform is not None:
            p = xform @ p
        bvs.append(bm.verts.new(p))
    for fi in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        bm.faces.new([bvs[i] for i in fi]).material_index = mat_idx


def add_beam_between(bm, p0, p1, w, d, mat_idx=0, roll=0.0):
    a = Vector(p0)
    b = Vector(p1)
    vec = b - a
    length = vec.length
    if length < 1e-4:
        return
    z_axis = vec.normalized()
    ref = Vector((0.0, 1.0, 0.0)) if abs(z_axis.z) > 0.92 else Vector((0.0, 0.0, 1.0))
    x_axis = ref.cross(z_axis).normalized()
    y_axis = z_axis.cross(x_axis).normalized()
    if abs(roll) > 1e-4:
        rm = Matrix.Rotation(roll, 3, z_axis)
        x_axis = rm @ x_axis
        y_axis = rm @ y_axis
    m = Matrix((
        (x_axis.x, y_axis.x, z_axis.x, (a.x + b.x) * 0.5),
        (x_axis.y, y_axis.y, z_axis.y, (a.y + b.y) * 0.5),
        (x_axis.z, y_axis.z, z_axis.z, (a.z + b.z) * 0.5),
        (0.0, 0.0, 0.0, 1.0),
    ))
    add_box(bm, (0.0, 0.0, 0.0), (w, d, length), mat_idx=mat_idx, xform=m)


def add_tapered_prism(bm, center, r_bot, r_top, height, segs=8, mat_idx=0, rot_euler=None, twist=0.0):
    rot = Euler(rot_euler).to_matrix().to_4x4() if rot_euler else Matrix.Identity(4)
    c = Vector(center)
    hz = 0.5 * height
    bot_v, top_v = [], []
    for i in range(segs):
        a = twist + (2.0 * math.pi * i) / segs
        ca, sa = math.cos(a), math.sin(a)
        bot_v.append(bm.verts.new(c + (rot @ Vector((ca * r_bot, sa * r_bot, -hz)))))
        if r_top > 0.005:
            top_v.append(bm.verts.new(c + (rot @ Vector((ca * r_top, sa * r_top, hz)))))
    bm.faces.new(list(reversed(bot_v))).material_index = mat_idx
    if r_top > 0.005:
        bm.faces.new(top_v).material_index = mat_idx
        for i in range(segs):
            ni = (i + 1) % segs
            bm.faces.new((bot_v[i], bot_v[ni], top_v[ni], top_v[i])).material_index = mat_idx
    else:
        apex = bm.verts.new(c + (rot @ Vector((0.0, 0.0, hz))))
        for i in range(segs):
            ni = (i + 1) % segs
            bm.faces.new((bot_v[i], bot_v[ni], apex)).material_index = mat_idx


def add_rock_with_snow(bm, cx, cy, z0, rx, ry, h, seed, mat_stone, mat_snow):
    rng = random.Random(seed)
    segs = 7
    bot_v, mid_v, snow_top_v = [], [], []
    for i in range(segs):
        a = (2.0 * math.pi * i) / segs + rng.uniform(-0.14, 0.14)
        rv = rng.uniform(0.78, 1.15)
        bx, by = cx + math.cos(a) * rx * rv, cy + math.sin(a) * ry * rv
        mx, my = cx + math.cos(a) * rx * rv * 0.80, cy + math.sin(a) * ry * rv * 0.80
        sx, sy = cx + math.cos(a) * rx * rv * 0.62, cy + math.sin(a) * ry * rv * 0.62
        top_z = z0 + h * rng.uniform(0.76, 1.05)
        bot_v.append(bm.verts.new((bx, by, z0)))
        mid_v.append(bm.verts.new((mx, my, top_z)))
        snow_top_v.append(bm.verts.new((sx, sy, top_z + h * rng.uniform(0.18, 0.30))))

    s_apex = bm.verts.new((cx + rng.uniform(-0.08, 0.08) * rx, cy + rng.uniform(-0.08, 0.08) * ry, z0 + h * 1.24))
    bm.faces.new(list(reversed(bot_v))).material_index = mat_stone
    for i in range(segs):
        ni = (i + 1) % segs
        bm.faces.new((bot_v[i], bot_v[ni], mid_v[ni], mid_v[i])).material_index = mat_stone
        bm.faces.new((mid_v[i], mid_v[ni], snow_top_v[ni], snow_top_v[i])).material_index = mat_snow
        bm.faces.new((snow_top_v[i], snow_top_v[ni], s_apex)).material_index = mat_snow


def add_snow_mound(bm, cx, cy, z0, rx, ry, h, seed, mat_snow):
    rng = random.Random(seed)
    segs = 8
    rim_v = []
    for i in range(segs):
        a = (2.0 * math.pi * i) / segs + rng.uniform(-0.12, 0.12)
        rv = rng.uniform(0.76, 1.16)
        rim_v.append(bm.verts.new((cx + math.cos(a) * rx * rv, cy + math.sin(a) * ry * rv, z0)))
    apex = bm.verts.new((cx + rng.uniform(-0.12, 0.12) * rx, cy + rng.uniform(-0.12, 0.12) * ry, z0 + h))
    bm.faces.new(list(reversed(rim_v))).material_index = mat_snow
    for i in range(segs):
        ni = (i + 1) % segs
        bm.faces.new((rim_v[i], rim_v[ni], apex)).material_index = mat_snow


def add_grass_tuft(bm, cx, cy, z0, scale, yaw, seed, mat_grass):
    rng = random.Random(seed)
    n_blades = rng.randint(3, 5)
    for k in range(n_blades):
        a = yaw + (k - (n_blades - 1) * 0.5) * 0.42 + rng.uniform(-0.1, 0.1)
        lean = rng.uniform(0.14, 0.34)
        h = scale * rng.uniform(0.75, 1.15)
        w = 0.055 * scale
        dir_x, dir_y = math.cos(a), math.sin(a)
        px, py = -dir_y * w, dir_x * w
        bx, by = cx + dir_x * 0.05 * scale, cy + dir_y * 0.05 * scale
        tx, ty = bx + dir_x * lean * h, by + dir_y * lean * h
        v0 = bm.verts.new((bx - px, by - py, z0))
        v1 = bm.verts.new((bx + px, by + py, z0))
        v2 = bm.verts.new((tx + px * 0.15, ty + py * 0.15, z0 + h))
        v3 = bm.verts.new((tx - px * 0.15, ty - py * 0.15, z0 + h))
        # Double-sided thickness via subtle triangular wedge so grass is visible from any angle
        v_back = bm.verts.new((bx + dir_y * 0.015, by - dir_x * 0.015, z0))
        v_tip = bm.verts.new((tx, ty, z0 + h))
        bm.faces.new((v0, v1, v2, v3)).material_index = mat_grass
        bm.faces.new((v1, v_back, v_tip)).material_index = mat_grass
        bm.faces.new((v_back, v0, v_tip)).material_index = mat_grass


def add_faceted_snow_cone(bm, z_bot, z_peak, r_outer, segs=14, rings=3, seed=1, mat_snow=2):
    """Creates a multi-ring faceted origami snow cone with scalloped rim over the teal paper tabs."""
    rng = random.Random(seed)
    ring_verts = []
    for ri in range(rings):
        frac = ri / float(rings)  # 0 at rim, <1 near top
        r_ring = r_outer * (1.0 - frac * 0.88)
        z_ring = z_bot + (z_peak - z_bot) * frac
        verts = []
        for si in range(segs):
            ang = (2.0 * math.pi * si) / segs + (0.14 if ri % 2 == 1 else 0.0)
            r_jit = r_ring * rng.uniform(0.93, 1.07)
            z_jit = z_ring + (rng.uniform(-0.12, 0.14) if ri == 0 else rng.uniform(-0.07, 0.08))
            verts.append(bm.verts.new((math.cos(ang) * r_jit, math.sin(ang) * r_jit, z_jit)))
        ring_verts.append(verts)

    apex = bm.verts.new((0.0, 0.0, z_peak))
    # Connect rings
    for ri in range(rings - 1):
        cur, nxt = ring_verts[ri], ring_verts[ri + 1]
        for si in range(segs):
            nsi = (si + 1) % segs
            bm.faces.new((cur[si], cur[nsi], nxt[nsi])).material_index = mat_snow
            bm.faces.new((cur[si], nxt[nsi], nxt[si])).material_index = mat_snow
    # Cap to apex
    top_r = ring_verts[-1]
    for si in range(segs):
        nsi = (si + 1) % segs
        bm.faces.new((top_r[si], top_r[nsi], apex)).material_index = mat_snow
    # Underside skirt lip so snow cap looks solid cardboard-thick rather than paper-thin from below
    inner_bot = []
    for si in range(segs):
        ang = (2.0 * math.pi * si) / segs
        inner_bot.append(bm.verts.new((math.cos(ang) * r_outer * 0.58, math.sin(ang) * r_outer * 0.58, z_bot + 0.18)))
    for si in range(segs):
        nsi = (si + 1) % segs
        bm.faces.new((ring_verts[0][nsi], ring_verts[0][si], inner_bot[si], inner_bot[nsi])).material_index = mat_snow


def add_fringed_teal_skirt(bm, z_top_join, r_inner, r_outer, drop_h, n_tabs, seed, mat_teal):
    """Creates separated cut paper fringe tabs flaring outward under the snow cap (matches Reference #1)."""
    rng = random.Random(seed)
    # Inner dark/teal cone shell so there are no hollow gaps behind the cut tabs
    add_tapered_prism(bm, (0.0, 0.0, z_top_join - drop_h * 0.32), r_outer * 0.80, r_inner * 0.90, drop_h * 0.85, segs=12, mat_idx=mat_teal)

    step = (2.0 * math.pi) / n_tabs
    for i in range(n_tabs):
        ang = i * step + rng.uniform(-0.015, 0.015)
        ang_w = step * rng.uniform(0.24, 0.34)  # Crisp narrow paper strips with clear air slits between them
        tab_len_var = rng.uniform(0.92, 1.07)
        r0 = r_inner
        r1 = r_outer * tab_len_var
        z0 = z_top_join + 0.14
        z1 = z_top_join - drop_h * tab_len_var

        # Slight twist/curl for handmade paper silhouette
        aL = ang - ang_w
        aR = ang + ang_w
        v_tl = bm.verts.new((math.cos(aL) * r0, math.sin(aL) * r0, z0))
        v_tr = bm.verts.new((math.cos(aR) * r0, math.sin(aR) * r0, z0))
        v_br = bm.verts.new((math.cos(aR) * r1, math.sin(aR) * r1, z1))
        v_bl = bm.verts.new((math.cos(aL) * r1, math.sin(aL) * r1, z1))

        # Subtle thickness (0.045m) inward so every strip is a crisp 3D cardboard piece
        n_dir = Vector((math.cos(ang), math.sin(ang), 0.55)).normalized() * 0.045
        b_tl = bm.verts.new(v_tl.co - n_dir)
        b_tr = bm.verts.new(v_tr.co - n_dir)
        b_br = bm.verts.new(v_br.co - n_dir)
        b_bl = bm.verts.new(v_bl.co - n_dir)

        bm.faces.new((v_tl, v_tr, v_br, v_bl)).material_index = mat_teal
        bm.faces.new((b_tr, b_tl, b_bl, b_br)).material_index = mat_teal
        bm.faces.new((v_bl, v_br, b_br, b_bl)).material_index = mat_teal
        bm.faces.new((v_tr, b_tr, b_br, v_br)).material_index = mat_teal
        bm.faces.new((b_tl, v_tl, v_bl, b_bl)).material_index = mat_teal


def build_kit_snow_pine_tree(col, mats, location=(-4.5, 0.0, 0.0)):
    """Builds Kit_SnowPine_Tree matching Reference Image 1 with solid colors (~9.35m height)."""
    root = create_empty("Kit_SnowPine_Tree", col, location=location)
    bm = bmesh.new()
    # Material indices:
    # 0: pine_trunk, 1: pine_teal, 2: snow_white, 3: stone_grey, 4: olive_grass
    M_TRUNK, M_TEAL, M_SNOW, M_STONE, M_GRASS = 0, 1, 2, 3, 4

    # 1. Thin polygonal base island with stepped outer rim
    rng_base = random.Random(101)
    segs_base = 12
    base_top, base_bot = [], []
    for i in range(segs_base):
        a = (2.0 * math.pi * i) / segs_base + rng_base.uniform(-0.08, 0.08)
        r = rng_base.uniform(2.05, 2.55)
        base_bot.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, 0.0)))
        base_top.append(bm.verts.new((math.cos(a) * r * 0.98, math.sin(a) * r * 0.98, 0.09)))
    bm.faces.new(list(reversed(base_bot))).material_index = M_TRUNK
    bm.faces.new(base_top).material_index = M_GRASS
    for i in range(segs_base):
        ni = (i + 1) % segs_base
        bm.faces.new((base_bot[i], base_bot[ni], base_top[ni], base_top[i])).material_index = M_TRUNK

    # 2. Flared cardboard trunk & 5 buttress roots (lower, sleeker flare matching Reference #1)
    add_tapered_prism(bm, (0.0, 0.0, 4.10), 0.48, 0.18, 8.1, segs=8, mat_idx=M_TRUNK)
    for k in range(5):
        ang = (2.0 * math.pi * k) / 5.0 + 0.32
        ca, sa = math.cos(ang), math.sin(ang)
        perp = Vector((-sa, ca, 0.0)) * 0.065
        r_pts = [
            Vector((ca * 0.22, sa * 0.22, 0.08)),
            Vector((ca * 1.02, sa * 1.02, 0.08)),
            Vector((ca * 0.96, sa * 0.96, 0.20)),
            Vector((ca * 0.48, sa * 0.48, 0.72)),
            Vector((ca * 0.22, sa * 0.22, 0.98)),
        ]
        front_vs = [bm.verts.new(p + perp) for p in r_pts]
        back_vs = [bm.verts.new(p - perp) for p in r_pts]
        bm.faces.new(front_vs).material_index = M_TRUNK
        bm.faces.new(list(reversed(back_vs))).material_index = M_TRUNK
        for j in range(len(r_pts)):
            nj = (j + 1) % len(r_pts)
            bm.faces.new((front_vs[j], front_vs[nj], back_vs[nj], back_vs[j])).material_index = M_TRUNK

    # 3. Ground snowy rocks, snow mounds & grass blades around base
    add_rock_with_snow(bm, -1.25, -0.45, 0.08, 0.56, 0.44, 0.48, seed=21, mat_stone=M_STONE, mat_snow=M_SNOW)
    add_rock_with_snow(bm, 1.15, -0.75, 0.08, 0.48, 0.38, 0.36, seed=22, mat_stone=M_STONE, mat_snow=M_SNOW)
    add_rock_with_snow(bm, 0.95, 1.10, 0.08, 0.46, 0.36, 0.38, seed=23, mat_stone=M_STONE, mat_snow=M_SNOW)

    add_snow_mound(bm, -0.55, -1.25, 0.08, 0.72, 0.50, 0.22, seed=31, mat_snow=M_SNOW)
    add_snow_mound(bm, 0.40, -1.48, 0.08, 0.85, 0.52, 0.16, seed=32, mat_snow=M_SNOW)
    add_snow_mound(bm, -0.95, 1.15, 0.08, 0.68, 0.48, 0.24, seed=33, mat_snow=M_SNOW)

    for gx, gy, gyaw, gs in (
        (-1.65, -0.15, 0.4, 0.46),
        (-1.05, -1.15, 1.3, 0.38),
        (1.48, -0.25, -0.5, 0.44),
        (0.55, 1.45, 2.2, 0.40),
    ):
        add_grass_tuft(bm, gx, gy, 0.09, gs, gyaw, seed=int((gx + 5) * 100), mat_grass=M_GRASS)

    # 4. 4 Tiered Snow Cones + Fringed Teal Paper Skirts (clear trunk peek between upper tiers like Reference #1)
    tiers = [
        # (z_bot, z_peak, r_cone, r_fringe_in, r_fringe_out, drop_h, n_tabs, segs, seed)
        (2.85, 4.75, 2.86, 1.85, 2.82, 0.58, 44, 16, 401),
        (4.65, 6.45, 2.28, 1.42, 2.24, 0.54, 36, 14, 402),
        (6.35, 7.95, 1.68, 1.02, 1.64, 0.48, 30, 12, 403),
        (7.95, 9.38, 1.06, 0.58, 1.02, 0.40, 22, 10, 404),
    ]
    for z_bot, z_peak, r_cone, r_fin, r_fout, drop_h, n_tabs, segs, seed in tiers:
        add_fringed_teal_skirt(bm, z_bot, r_fin, r_fout, drop_h, n_tabs, seed=seed, mat_teal=M_TEAL)
        add_faceted_snow_cone(bm, z_bot, z_peak, r_cone, segs=segs, rings=3, seed=seed + 10, mat_snow=M_SNOW)

    finalize_mesh(
        bm,
        "Kit_SnowPine_Tree_Mesh",
        [mats["pine_trunk"], mats["pine_teal"], mats["snow_white"], mats["stone_grey"], mats["olive_grass"]],
        col,
        parent=root,
    )
    return root


def build_kit_woven_lantern(col, mats, location=(3.5, 0.0, 0.0)):
    """Builds Kit_WovenLantern matching Reference Image 2 with solid colors (~3.74m height)."""
    root = create_empty("Kit_WovenLantern", col, location=location)
    bm = bmesh.new()
    # Material indices:
    # 0: lantern_wood, 1: lantern_amber, 2: rope_cream, 3: stone_plum, 4: snow_white, 5: olive_grass
    M_WOOD, M_AMBER, M_ROPE, M_STONE, M_SNOW, M_GRASS = 0, 1, 2, 3, 4, 5

    # 1. Faceted stone base + thick snow layer + small surrounding rocks/snow/grass
    add_tapered_prism(bm, (0.0, 0.0, 0.19), 0.98, 0.80, 0.38, segs=9, mat_idx=M_STONE, twist=0.2)
    add_snow_mound(bm, 0.0, 0.0, 0.36, 0.82, 0.80, 0.18, seed=501, mat_snow=M_SNOW)

    add_rock_with_snow(bm, -0.78, -0.62, 0.0, 0.32, 0.25, 0.24, seed=502, mat_stone=M_STONE, mat_snow=M_SNOW)
    add_rock_with_snow(bm, -0.45, -0.82, 0.0, 0.18, 0.15, 0.14, seed=503, mat_stone=M_STONE, mat_snow=M_SNOW)
    add_snow_mound(bm, -1.16, -0.35, 0.0, 0.30, 0.22, 0.06, seed=504, mat_snow=M_SNOW)
    add_snow_mound(bm, 0.88, -0.72, 0.0, 0.42, 0.24, 0.07, seed=505, mat_snow=M_SNOW)

    for gx, gy, gyaw, gs in (
        (-1.12, 0.15, 0.4, 0.48),
        (-0.30, -0.92, 1.6, 0.36),
        (0.98, 0.20, -0.5, 0.46),
    ):
        add_grass_tuft(bm, gx, gy, 0.0, gs, gyaw, seed=int((gx + 4) * 100), mat_grass=M_GRASS)

    # 2. Asymmetric 4-post rectangular timber frame (mirrors Reference Image 2!)
    # Front-Left, Front-Right, Back-Left posts go straight up slightly tilted inward;
    # Outer-Right brace kicks out at an elbow around Z=2.6m then angles back into the top beam!
    p_fl_b, p_fl_t = Vector((-0.56, -0.42, 0.18)), Vector((-0.34, -0.26, 3.55))
    p_fr_b, p_fr_t = Vector((0.40, -0.46, 0.18)), Vector((0.18, -0.24, 3.50))
    p_bl_b, p_bl_t = Vector((-0.34, 0.56, 0.22)), Vector((-0.12, 0.32, 3.56))
    p_or_b, p_or_mid, p_or_t = Vector((0.46, -0.36, 0.20)), Vector((0.88, 0.22, 2.85)), Vector((0.36, 0.26, 3.50))

    add_beam_between(bm, p_fl_b, p_fl_t, 0.18, 0.18, mat_idx=M_WOOD, roll=0.10)
    add_beam_between(bm, p_fr_b, p_fr_t, 0.18, 0.18, mat_idx=M_WOOD, roll=-0.08)
    add_beam_between(bm, p_bl_b, p_bl_t, 0.16, 0.16, mat_idx=M_WOOD, roll=0.15)
    add_beam_between(bm, p_or_b, p_or_mid, 0.17, 0.17, mat_idx=M_WOOD, roll=-0.12)
    add_beam_between(bm, p_or_mid, p_or_t, 0.17, 0.17, mat_idx=M_WOOD, roll=-0.12)

    # Crossed top cap beams + white snow resting on top crossbar
    top_a0, top_a1 = Vector((-0.78, -0.18, 3.46)), Vector((0.68, 0.34, 3.36))
    top_b0, top_b1 = Vector((-0.38, -0.34, 3.60)), Vector((0.48, 0.32, 3.52))
    add_beam_between(bm, top_a0, top_a1, 0.20, 0.20, mat_idx=M_WOOD, roll=0.05)
    add_beam_between(bm, top_b0, top_b1, 0.19, 0.19, mat_idx=M_WOOD, roll=-0.06)
    add_snow_mound(bm, -0.02, 0.05, 3.62, 0.42, 0.24, 0.10, seed=506, mat_snow=M_SNOW)

    # 3. Tall faceted warm yellow lantern core hanging inside frame + upper cord loop
    add_tapered_prism(bm, (0.0, 0.0, 1.85), 0.35, 0.39, 2.36, segs=8, mat_idx=M_AMBER, twist=0.22)
    add_beam_between(bm, Vector((0.0, 0.0, 3.00)), Vector((-0.02, 0.02, 3.48)), 0.08, 0.08, mat_idx=M_ROPE)

    # 4. Wrapped rope cords (top joint ties, mid waist wraps around frame & lantern, front knot & paper tassel!)
    for z_band, r_band, rot_e in (
        (3.40, 0.20, (0.20, 0.15, 0.3)),
        (1.88, 0.43, (0.05, -0.04, 0.0)),
        (1.96, 0.44, (-0.04, 0.06, 0.2)),
        (2.14, 0.45, (0.06, 0.03, -0.1)),
    ):
        add_tapered_prism(bm, (0.0, 0.0, z_band), r_band, r_band, 0.055, segs=10, mat_idx=M_ROPE, rot_euler=rot_e)

    # Pillar cord wraps (left/right mid grips matching Reference #2)
    for px, py, pz in ((-0.46, -0.35, 1.92), (-0.45, -0.34, 2.02), (0.30, -0.36, 1.98), (0.31, -0.37, 2.08), (-0.42, -0.32, 3.30), (0.24, -0.28, 3.26)):
        add_tapered_prism(bm, (px, py, pz), 0.145, 0.145, 0.048, segs=8, mat_idx=M_ROPE)

    # Outer cord wrap linking front pillars around back/side strut
    add_beam_between(bm, Vector((-0.46, -0.34, 2.02)), Vector((0.30, -0.36, 1.98)), 0.055, 0.055, mat_idx=M_ROPE)
    add_beam_between(bm, Vector((0.30, -0.36, 1.94)), Vector((0.76, 0.06, 1.94)), 0.050, 0.050, mat_idx=M_ROPE)

    # Center front knot + cylindrical collar + 6 splayed paper tassel strips in front of yellow lantern!
    knot_pos = Vector((-0.02, -0.43, 1.98))
    add_box(bm, knot_pos, (0.14, 0.12, 0.12), mat_idx=M_ROPE)
    add_tapered_prism(bm, (knot_pos.x, knot_pos.y - 0.01, knot_pos.z - 0.14), 0.075, 0.065, 0.12, segs=8, mat_idx=M_ROPE)
    for ti in range(6):
        t_frac = (ti - 2.5) / 2.5
        tx_top = knot_pos.x + t_frac * 0.04
        tx_bot = knot_pos.x + t_frac * 0.17
        ty_bot = knot_pos.y - 0.06 - abs(t_frac) * 0.02
        add_beam_between(
            bm,
            Vector((tx_top, knot_pos.y - 0.01, knot_pos.z - 0.18)),
            Vector((tx_bot, ty_bot, knot_pos.z - 0.56)),
            0.036,
            0.024,
            mat_idx=M_ROPE,
        )

    finalize_mesh(
        bm,
        "Kit_WovenLantern_Mesh",
        [mats["lantern_wood"], mats["lantern_amber"], mats["rope_cream"], mats["stone_plum"], mats["snow_white"], mats["olive_grass"]],
        col,
        parent=root,
    )
    return root


def setup_preview_scene(render_path):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "CYCLES"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720

    # Soft bright twilight-studio world so solid colors read clearly
    world = bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.18, 0.18, 0.26, 1.0)
        bg.inputs["Strength"].default_value = 0.9

    # Key + fill sun/area lights
    sun_d = bpy.data.lights.new("Sun_Key", type="SUN")
    sun_d.energy = 2.6
    sun_d.color = (1.0, 0.97, 0.94)
    sun_o = bpy.data.objects.new("Sun_Key", sun_d)
    sun_o.rotation_euler = (math.radians(48), math.radians(15), math.radians(-32))
    scene.collection.objects.link(sun_o)

    fill_d = bpy.data.lights.new("Area_Fill", type="AREA")
    fill_d.energy = 600.0
    fill_d.size = 12.0
    fill_o = bpy.data.objects.new("Area_Fill", fill_d)
    fill_o.location = (6.0, -10.0, 6.0)
    fill_o.rotation_euler = (math.radians(65), 0.0, math.radians(30))
    scene.collection.objects.link(fill_o)

    # Preview Camera framing both SnowPine (-4.5, 0, 0) & WovenLantern (+3.5, 0, 0) with full top/bottom margin
    cam_d = bpy.data.cameras.new("PreviewCam")
    cam_d.lens = 35.0
    cam_o = bpy.data.objects.new("PreviewCam", cam_d)
    cam_o.location = (-0.5, -20.5, 5.4)
    direction = Vector((-0.5, 0.0, 4.7)) - cam_o.location
    cam_o.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam_o)
    scene.camera = cam_o

    # Set Material Preview shading in all screens so Blender GUI opens showing solid colors cleanly
    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        space.shading.use_scene_lights = True
                        space.shading.use_scene_world = True

    scene.render.filepath = render_path


def main():
    clear_scene()
    mats = create_material_library()
    col_pine = get_or_create_collection("01_SnowPine_Tree")
    col_lantern = get_or_create_collection("02_WovenLantern")

    build_kit_snow_pine_tree(col_pine, mats, location=(-4.5, 0.0, 0.0))
    build_kit_woven_lantern(col_lantern, mats, location=(3.5, 0.0, 0.0))

    render_path = os.environ.get("CH2_PROPS_RENDER_PATH", "")
    setup_preview_scene(render_path)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT_PATH)
    print(f"[gen_ch2_props_lantern_pine] Saved {BLEND_OUT_PATH}")

    if render_path:
        bpy.ops.render.render(write_still=True)
        print(f"[gen_ch2_props_lantern_pine] Rendered preview to {render_path}")


if __name__ == "__main__":
    main()
