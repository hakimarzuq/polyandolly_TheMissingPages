"""Generate redesigned Ch.2 Snow Castle Barrier Gate (Gate_Frame + upward-rolling Gate_ShutterDoor).

Usage:
    F:\blender\4.5\blender.exe --background --python Tools\Blender\gen_ch2_castle_barrier_gate.py
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

OUT_BLEND = os.path.abspath("Tools/Blender/Ch2_CastleBarrierGate_Redesign.blend")
PREVIEW_IMG = (
    r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"
    r"\ch2_castle_gate_blender_preview.png"
)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_solid_mat(name, srgb_hex, roughness=0.76, emission=None, emission_strength=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    r_s = int(srgb_hex[1:3], 16) / 255.0
    g_s = int(srgb_hex[3:5], 16) / 255.0
    b_s = int(srgb_hex[5:7], 16) / 255.0

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    rgba = (to_lin(r_s), to_lin(g_s), to_lin(b_s), 1.0)
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = roughness
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.14
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = emission
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    mat.diffuse_color = rgba
    return mat


def add_prism(bm, center, radius, height, sides=8, mat_idx=0, rot_euler=(0.0, 0.0, 0.0), top_scale=1.0):
    """Add flat-shaded regular polygon prism centered around `center`."""
    rot_m = Euler(rot_euler, "XYZ").to_matrix()
    c_vec = Vector(center)
    bot_v = []
    top_v = []
    half_h = height * 0.5
    ang_off = math.pi / sides
    for i in range(sides):
        a = ang_off + (i / sides) * math.tau
        bx = math.cos(a) * radius
        by = math.sin(a) * radius
        tx = bx * top_scale
        ty = by * top_scale
        bot_v.append(bm.verts.new(c_vec + (rot_m @ Vector((bx, by, -half_h)))))
        top_v.append(bm.verts.new(c_vec + (rot_m @ Vector((tx, ty, half_h)))))

    f_bot = bm.faces.new(list(reversed(bot_v)))
    f_top = bm.faces.new(top_v)
    f_bot.material_index = mat_idx
    f_top.material_index = mat_idx
    f_bot.smooth = False
    f_top.smooth = False

    for i in range(sides):
        j = (i + 1) % sides
        f = bm.faces.new((bot_v[i], bot_v[j], top_v[j], top_v[i]))
        f.material_index = mat_idx
        f.smooth = False


def add_box(bm, center, size_xyz, mat_idx=0, rot_euler=(0.0, 0.0, 0.0), jitter=0.0, seed=0):
    rng = random.Random(seed)
    sx, sy, sz = size_xyz
    m = (
        Matrix.Translation(center)
        @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
        @ Matrix.Diagonal((sx, sy, sz, 1.0))
    )
    res = bmesh.ops.create_cube(bm, size=1.0, matrix=m)
    verts = res["verts"]
    if jitter > 0.0:
        for v in verts:
            v.co.x += rng.uniform(-jitter, jitter)
            v.co.y += rng.uniform(-jitter, jitter) * 0.35
            v.co.z += rng.uniform(-jitter, jitter) * 0.45
    for f in bm.faces:
        if all(v in verts for v in f.verts):
            f.material_index = mat_idx
            f.smooth = False


def add_icicle(bm, top_center, length, radius, mat_idx=0):
    segs = 5
    tc = Vector(top_center)
    ring = []
    for i in range(segs):
        a = (i / segs) * math.tau
        ring.append(bm.verts.new(tc + Vector((math.cos(a) * radius, math.sin(a) * radius, 0.0))))
    tip = bm.verts.new(tc + Vector((0.0, 0.0, -length)))
    f_top = bm.faces.new(ring)
    f_top.material_index = mat_idx
    f_top.smooth = False
    for i in range(segs):
        f = bm.faces.new((ring[(i + 1) % segs], ring[i], tip))
        f.material_index = mat_idx
        f.smooth = False


def add_pennant(bm, top_center, width, drop, thickness, mat_idx=0):
    tc = Vector(top_center)
    hw = width * 0.5
    ht = thickness * 0.5
    fl = bm.verts.new(tc + Vector((-hw, -ht, 0.0)))
    fr = bm.verts.new(tc + Vector((hw, -ht, 0.0)))
    ft = bm.verts.new(tc + Vector((0.0, -ht, -drop)))
    bl = bm.verts.new(tc + Vector((-hw, ht, 0.0)))
    br = bm.verts.new(tc + Vector((hw, ht, 0.0)))
    bt = bm.verts.new(tc + Vector((0.0, ht, -drop)))
    for verts in (
        (fl, ft, fr),
        (bl, br, bt),
        (fl, fr, br, bl),
        (fl, bl, bt, ft),
        (fr, ft, bt, br),
    ):
        f = bm.faces.new(verts)
        f.material_index = mat_idx
        f.smooth = False


def add_snow_blob(bm, center, radii_xyz, mat_idx=0, seed=0, flatten_bottom=True):
    rng = random.Random(seed)
    rx, ry, rz = radii_xyz
    res = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
    verts = res["verts"]
    c = Vector(center)
    for v in verts:
        v.co.x *= rx
        v.co.y *= ry
        v.co.z *= rz
        if flatten_bottom and v.co.z < 0.0:
            v.co.z *= 0.25
        v.co.x += rng.uniform(-0.04, 0.04) * rx
        v.co.y += rng.uniform(-0.04, 0.04) * ry
        v.co.z += rng.uniform(-0.03, 0.05) * rz
        v.co += c
    for f in bm.faces:
        if all(v in verts for v in f.verts):
            f.material_index = mat_idx
            f.smooth = False


def build_gate_frame(col, root):
    mat_slate = make_solid_mat("Mat_Ch2_CastleSlateBlue", "#4F72A3", roughness=0.76)
    mat_purple = make_solid_mat("Mat_Ch2_CastlePurple", "#6B4D96", roughness=0.74)
    mat_lavender = make_solid_mat("Mat_Ch2_CastleLavender", "#9473BD", roughness=0.72)
    mat_dark = make_solid_mat("Mat_Ch2_CastleTrimDark", "#3B2C59", roughness=0.82)
    mat_snow = make_solid_mat("Mat_Ch2_SnowWhite", "#EFF5FC", roughness=0.68)
    mat_cyan = make_solid_mat("Mat_Ch2_IceCyan", "#41C4EA", roughness=0.45)
    mat_lantern = make_solid_mat(
        "Mat_Ch2_LanternAmber",
        "#FFAE33",
        roughness=0.35,
        emission=(1.0, 0.64, 0.14, 1.0),
        emission_strength=1.5,
    )

    # Material indices:
    # 0=slate, 1=purple, 2=lavender, 3=dark, 4=snow, 5=cyan, 6=lantern
    bm = bmesh.new()

    tower_x = 4.35
    # 1. Flanking Octagonal Castle Towers
    for side in (-1, 1):
        tx = side * tower_x
        # Base plinth collar (grounded at Z = 0)
        add_prism(bm, (tx, 0.0, 0.39), radius=1.22, height=0.78, sides=8, mat_idx=1)
        add_snow_blob(bm, (tx + side * 0.25, -0.82, 0.80), (0.48, 0.24, 0.12), mat_idx=4, seed=10 + side)
        # Main blue-slate octagonal shaft
        add_prism(bm, (tx, 0.0, 2.95), radius=1.02, height=4.40, sides=8, mat_idx=0)
        # Decorative lavender brick patches on tower front/sides
        add_box(bm, (tx + side * 0.18, -0.98, 2.05), (0.48, 0.12, 0.20), mat_idx=2)
        add_box(bm, (tx - side * 0.25, -0.98, 4.35), (0.42, 0.12, 0.18), mat_idx=2)
        # Upper purple rim band
        add_prism(bm, (tx, 0.0, 5.34), radius=1.16, height=0.42, sides=8, mat_idx=1)

        # 6 castellated battlements + tiny snow caps
        merlons = 6
        for m_i in range(merlons):
            a = (m_i / merlons) * math.tau + 0.25
            mx = tx + math.cos(a) * 0.94
            my = math.sin(a) * 0.94
            add_box(bm, (mx, my, 5.74), (0.36, 0.36, 0.42), mat_idx=0, rot_euler=(0.0, 0.0, a))
            add_snow_blob(bm, (mx, my, 5.96), (0.20, 0.20, 0.08), mat_idx=4, seed=30 + m_i + side)

        # Hanging side lantern facing -Y
        lx = tx
        ly = -1.26
        add_box(bm, (lx, -1.04, 4.18), (0.24, 0.44, 0.20), mat_idx=1)
        add_snow_blob(bm, (lx, -1.08, 4.30), (0.18, 0.18, 0.07), mat_idx=4, seed=50 + side)
        # Glowing core + purple lantern cage + snow cap
        add_prism(bm, (lx, ly, 3.68), radius=0.22, height=0.44, sides=6, mat_idx=6)
        add_prism(bm, (lx, ly, 3.92), radius=0.38, height=0.14, sides=6, mat_idx=1, top_scale=0.65)
        add_prism(bm, (lx, ly, 3.42), radius=0.26, height=0.10, sides=6, mat_idx=5)
        add_snow_blob(bm, (lx, ly, 4.00), (0.32, 0.32, 0.10), mat_idx=4, seed=55 + side)
        for c_i in range(4):
            ca = math.radians(45 + c_i * 90)
            add_box(
                bm,
                (lx + math.cos(ca) * 0.22, ly + math.sin(ca) * 0.22, 3.68),
                (0.05, 0.05, 0.44),
                mat_idx=1,
            )

        # Base snow mounds & corner rocks around tower foot
        add_snow_blob(bm, (tx + side * 0.95, -0.55, 0.08), (0.76, 0.56, 0.28), mat_idx=4, seed=70 + side)
        add_snow_blob(bm, (tx - side * 0.72, -0.92, 0.06), (0.58, 0.48, 0.22), mat_idx=4, seed=75 + side)
        add_snow_blob(bm, (tx - side * 0.65, -1.08, 0.14), (0.28, 0.24, 0.22), mat_idx=1, seed=80 + side)
        add_snow_blob(bm, (tx - side * 0.65, -1.08, 0.28), (0.24, 0.20, 0.09), mat_idx=4, seed=81 + side)

    # Inner shadow jamb pillars inside doorway sides
    for side in (-1, 1):
        add_box(bm, (side * 3.48, 0.0, 2.35), (0.42, 0.88, 4.70), mat_idx=3)

    # 2. Curved Arched Canopy Lintel spanning between both towers
    arch_segs = 5
    span_w = 7.80
    for i in range(arch_segs):
        t = (i + 0.5) / arch_segs - 0.5  # -0.4 .. +0.4
        x = t * span_w
        arch_arc = (1.0 - (t * 2.0) ** 2) * 0.62
        z_mid = 4.65 + arch_arc
        slope_angle = -math.atan(-8.0 * t * 0.62 / span_w)
        seg_w = (span_w / arch_segs) * 1.06
        add_box(bm, (x, -0.10, z_mid), (seg_w, 0.96, 0.78), mat_idx=1, rot_euler=(0.0, slope_angle, 0.0))
        add_box(bm, (x, -0.10, z_mid + 0.40), (seg_w * 0.98, 1.00, 0.10), mat_idx=3, rot_euler=(0.0, slope_angle, 0.0))

    # Corner arch wing gussets connecting arch ends to towers
    for side in (-1, 1):
        add_pennant(bm, (side * 3.38, -0.32, 4.55), width=0.85, drop=0.85, thickness=0.20, mat_idx=1)

    # Center Cyan Diamond Crest + tiny snow highlight on top
    add_box(bm, (0.0, -0.62, 5.18), (0.64, 0.22, 0.64), mat_idx=5, rot_euler=(0.0, math.radians(45), 0.0))
    add_snow_blob(bm, (0.0, -0.62, 5.56), (0.28, 0.16, 0.08), mat_idx=4, seed=91)

    # Thick layered crown snow cap + peeking cyan ridge across arch top
    for i in range(9):
        t = i / 8.0 - 0.5
        sx = t * 7.40
        sz = 5.14 + (1.0 - (t * 2.0) ** 2) * 0.66
        add_snow_blob(bm, (sx, -0.10, sz), (0.85, 0.58, 0.24), mat_idx=4, seed=100 + i)
    add_box(bm, (0.0, -0.10, 5.88), (2.40, 0.76, 0.10), mat_idx=5)

    # Under-arch hanging cyan/purple pennants & 4 crisp white icicles
    for px, p_mat in ((-2.45, 5), (-1.45, 1), (1.45, 1), (2.45, 5)):
        add_pennant(bm, (px, -0.44, 4.72), width=0.64, drop=0.64, thickness=0.12, mat_idx=p_mat)
    for ix, ilen, irad in (
        (-2.95, 0.55, 0.09),
        (-0.98, 0.48, 0.08),
        (0.98, 0.48, 0.08),
        (2.95, 0.58, 0.09),
        (1.65, 0.62, 0.095),
        (-1.65, 0.44, 0.075),
    ):
        iz = 5.10 if abs(ix) > 2.0 else 4.90
        add_icicle(bm, (ix, -0.58, iz), ilen, irad, mat_idx=4)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new("Ch2_CastleGate_Frame_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("Gate_Frame", mesh)
    obj.parent = root
    for m in (mat_slate, mat_purple, mat_lavender, mat_dark, mat_snow, mat_cyan, mat_lantern):
        obj.data.materials.append(m)
    col.objects.link(obj)
    return obj


def build_shutter_door(col, root):
    """Build inner horizontal slatted shutter door with PIVOT AT TOP EDGE (Z_blender = 4.65m).
    Scaling Z down -> 0.04 in Blender (localScale.y -> 0.04 in Unity) rolls the door cleanly UP into the arch header!
    """
    mat_slate = make_solid_mat("Mat_Ch2_CastleSlateBlue", "#4F72A3", roughness=0.76)
    mat_purple = make_solid_mat("Mat_Ch2_CastlePurple", "#6B4D96", roughness=0.74)
    mat_lavender = make_solid_mat("Mat_Ch2_CastleLavender", "#9473BD", roughness=0.72)

    pivot_z = 4.65
    door_w = 6.60
    door_h = 4.65
    slats = 8
    slat_h = door_h / slats

    bm = bmesh.new()
    # 0=slate, 1=purple, 2=lavender
    for i in range(slats):
        # Local Z runs from -door_h (bottom at floor) up to 0 (top pivot)
        z_c = -(i + 0.5) * slat_h
        m_idx = 1 if (i % 2 == 0) else 2
        add_box(bm, (0.0, 0.0, z_c), (door_w, 0.36, slat_h * 0.94), mat_idx=m_idx, jitter=0.025, seed=200 + i)

    # Vertical riveted metal straps on left & right of shutter
    for sx in (-door_w * 0.44, door_w * 0.44):
        add_box(bm, (sx, 0.0, -door_h * 0.5), (0.28, 0.44, door_h * 0.98), mat_idx=0)
        for r_i in range(slats):
            rz = -(r_i + 0.5) * slat_h
            add_box(bm, (sx, -0.24, rz), (0.10, 0.08, 0.10), mat_idx=0)
            if r_i in (1, 6):
                add_box(bm, (sx - math.copysign(0.22, sx), -0.20, rz), (0.42, 0.10, 0.12), mat_idx=0)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new("Ch2_FrostDrawbridge_Deck_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("Gate_ShutterDoor", mesh)
    obj.parent = root
    obj.location = (0.0, 0.0, pivot_z)
    for m in (mat_slate, mat_purple, mat_lavender):
        obj.data.materials.append(m)
    col.objects.link(obj)
    return obj


def setup_scene_and_preview():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"

    world = bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.16, 0.18, 0.25, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    sun_key = bpy.data.objects.new("KeySun", bpy.data.lights.new("KeySun", type="SUN"))
    sun_key.data.energy = 2.7
    sun_key.rotation_euler = (math.radians(52), math.radians(16), math.radians(-28))
    scene.collection.objects.link(sun_key)

    sun_fill = bpy.data.objects.new("FillSun", bpy.data.lights.new("FillSun", type="SUN"))
    sun_fill.data.energy = 1.0
    sun_fill.rotation_euler = (math.radians(65), math.radians(-24), math.radians(148))
    scene.collection.objects.link(sun_fill)

    cam_data = bpy.data.cameras.new("PreviewCamera")
    cam_data.lens = 36
    cam_obj = bpy.data.objects.new("PreviewCamera", cam_data)
    cam_obj.location = (0.0, -14.8, 3.3)
    cam_obj.rotation_euler = (Vector((0.0, 0.0, 2.9)) - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        space.clip_end = 500.0

    os.makedirs(os.path.dirname(PREVIEW_IMG), exist_ok=True)
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.filepath = PREVIEW_IMG
    bpy.ops.render.render(write_still=True)


def main():
    clear_scene()
    col = bpy.data.collections.new("01_Ch2_CastleBarrierGate")
    bpy.context.scene.collection.children.link(col)

    root = bpy.data.objects.new("Ch2_CastleBarrierGate_Root", None)
    root.empty_display_type = "PLAIN_AXES"
    col.objects.link(root)

    build_gate_frame(col, root)
    build_shutter_door(col, root)
    setup_scene_and_preview()

    os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[gen_ch2_castle_barrier_gate] Saved {OUT_BLEND} & preview {PREVIEW_IMG}")


if __name__ == "__main__":
    main()
