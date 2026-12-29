"""Generate Themed Final Castles for Chapter 1 (Tropics), Chapter 2 (Snow - Image 4), Chapter 3 (Canyon).
Each Castle features an open courtyard interior for the chapter's Paper Fragment & Portal + rising Shutter Door.

Usage:
    F:\blender\4.5\blender.exe --background --python Tools\Blender\gen_ch1_to_ch3_final_castles.py
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_BLEND = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Ch1_to_Ch3_FinalCastles.blend")
PREVIEW_IMG = (
    r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"
    r"\ch1_to_ch3_final_castles_preview.png"
)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def srgb_to_lin(hex_str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def make_mat(name, hex_col, roughness=0.76, metallic=0.0, emission=None, em_strength=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    rgba = srgb_to_lin(hex_col)
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.14
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = srgb_to_lin(emission)
            bsdf.inputs["Emission Strength"].default_value = em_strength
    mat.diffuse_color = rgba
    return mat


def add_prism(bm, center, radius, height, sides=8, mat_idx=0, rot_euler=(0, 0, 0), top_scale=1.0):
    rot_m = Euler(rot_euler, "XYZ").to_matrix()
    c_vec = Vector(center)
    bot_v, top_v = [], []
    hh = height * 0.5
    off = math.pi / sides
    for i in range(sides):
        a = off + (i / sides) * math.tau
        bx, by = math.cos(a) * radius, math.sin(a) * radius
        bot_v.append(bm.verts.new(c_vec + (rot_m @ Vector((bx, by, -hh)))))
        top_v.append(bm.verts.new(c_vec + (rot_m @ Vector((bx * top_scale, by * top_scale, hh)))))
    f_b = bm.faces.new(list(reversed(bot_v)))
    f_b.material_index = mat_idx
    f_b.smooth = False
    if top_scale > 0.001:
        f_t = bm.faces.new(top_v)
        f_t.material_index = mat_idx
        f_t.smooth = False
    for i in range(sides):
        j = (i + 1) % sides
        if top_scale > 0.001:
            f = bm.faces.new((bot_v[i], bot_v[j], top_v[j], top_v[i]))
        else:
            f = bm.faces.new((bot_v[i], bot_v[j], top_v[0]))
        f.material_index = mat_idx
        f.smooth = False


def add_box(bm, center, size_xyz, mat_idx=0, rot_euler=(0, 0, 0)):
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size_xyz
    for v in res["verts"]:
        v.co = xf @ Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
    vset = set(res["verts"])
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
            f.smooth = False


def add_accent_blob(bm, center, radii_xyz, mat_idx=0, seed=0):
    rng = random.Random(seed)
    rx, ry, rz = radii_xyz
    res = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
    c = Vector(center)
    for v in res["verts"]:
        v.co.x *= rx
        v.co.y *= ry
        v.co.z *= rz
        if v.co.z < 0.0:
            v.co.z *= 0.25
        v.co.x += rng.uniform(-0.05, 0.05) * rx
        v.co.y += rng.uniform(-0.05, 0.05) * ry
        v.co += c
    vset = set(res["verts"])
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
            f.smooth = False


def finalize_mesh(bm, name, mats, col, parent=None, loc=(0, 0, 0)):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_MeshData")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    for m in mats:
        obj.data.materials.append(m)
    col.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    obj.location = loc
    return obj


def build_castle(prefix, theme_mats, biome_type, col, root_loc):
    """Build complete walk-in Papercraft Castle (Image 4 style):
    Front Arched Gate (Y = -8.0) + Moving Shutter Door + Side Crenellated Walls + Rear Keep + Tall Central Spire & Twin Conical Turrets (Y = +8..+11)!
    Inner courtyard spans X: [-6.8..+6.8], Y: [-6.5..+7.5] -> plenty of room for PaperFragment & Portal!
    """
    # Material indices: 0=wall_main, 1=trim_accent, 2=brick_patch, 3=dark_inner, 4=cap_accent(snow/moss/sand), 5=crest_gem, 6=lantern
    ml = [
        theme_mats["wall"],
        theme_mats["trim"],
        theme_mats["patch"],
        theme_mats["dark"],
        theme_mats["cap"],
        theme_mats["crest"],
        theme_mats["lantern"],
    ]

    root = bpy.data.objects.new(f"{prefix}_Root", None)
    root.empty_display_type = "PLAIN_AXES"
    col.objects.link(root)
    root.location = root_loc

    bm = bmesh.new()

    front_y = -8.0
    back_y = 9.0
    wall_x = 7.4

    # 1. Front Twin Octagonal Guard Towers (X = ±5.0, Y = front_y)
    for side in (-1, 1):
        tx = side * 5.0
        add_prism(bm, (tx, front_y, 0.42), 1.35, 0.84, sides=8, mat_idx=1)
        add_prism(bm, (tx, front_y, 3.05), 1.12, 4.45, sides=8, mat_idx=0)
        add_box(bm, (tx + side * 0.20, front_y - 1.06, 2.15), (0.50, 0.14, 0.22), mat_idx=2)
        add_box(bm, (tx - side * 0.25, front_y - 1.06, 4.30), (0.45, 0.14, 0.20), mat_idx=2)
        # Slit window front/side
        add_box(bm, (tx, front_y - 1.02, 3.20), (0.24, 0.14, 0.88), mat_idx=3)
        add_prism(bm, (tx, front_y, 5.48), 1.28, 0.44, sides=8, mat_idx=1)
        for m_i in range(6):
            a = (m_i / 6.0) * math.tau + 0.25
            mx = tx + math.cos(a) * 1.05
            my = front_y + math.sin(a) * 1.05
            add_box(bm, (mx, my, 5.88), (0.38, 0.38, 0.42), mat_idx=0, rot_euler=(0, 0, a))
            add_accent_blob(bm, (mx, my, 6.12), (0.22, 0.22, 0.08), mat_idx=4, seed=20 + m_i + side)
        # Front snow/moss/sand base mounds
        add_accent_blob(bm, (tx + side * 0.9, front_y - 0.8, 0.12), (0.78, 0.56, 0.26), mat_idx=4, seed=40 + side)
        # Lantern on front tower
        add_box(bm, (tx, front_y - 1.20, 4.10), (0.24, 0.46, 0.18), mat_idx=1)
        add_prism(bm, (tx, front_y - 1.38, 3.66), 0.20, 0.42, sides=6, mat_idx=6)
        add_prism(bm, (tx, front_y - 1.38, 3.90), 0.32, 0.12, sides=6, mat_idx=1, top_scale=0.6)

    # Front Gate Arch Jambs & Curved Canopy Lintel (opening width ~7.4m, height ~4.8m!)
    for side in (-1, 1):
        add_box(bm, (side * 3.88, front_y, 2.40), (0.48, 0.95, 4.80), mat_idx=3)
    arch_segs = 6
    span_w = 8.40
    for i in range(arch_segs):
        t = (i + 0.5) / arch_segs - 0.5
        x = t * span_w
        arc = (1.0 - (t * 2.0) ** 2) * 0.65
        zm = 4.95 + arc
        ang = -math.atan(-8.0 * t * 0.65 / span_w)
        sw = (span_w / arch_segs) * 1.08
        add_box(bm, (x, front_y - 0.08, zm), (sw, 1.02, 0.82), mat_idx=1, rot_euler=(0, ang, 0))
        add_box(bm, (x, front_y - 0.08, zm + 0.44), (sw * 0.98, 1.06, 0.12), mat_idx=3, rot_euler=(0, ang, 0))
        add_accent_blob(bm, (x, front_y - 0.08, zm + 0.56), (0.78, 0.52, 0.18), mat_idx=4, seed=90 + i)
    # Center Emblem Crest
    add_box(bm, (0.0, front_y - 0.65, 5.55), (0.68, 0.24, 0.68), mat_idx=5, rot_euler=(0, math.radians(45), 0))

    # 2. Side & Rear Crenellated Courtyard Walls (forming clean enclosed castle interior!)
    for side in (-1, 1):
        wx = side * wall_x
        # Angled front corner connector from Front Tower (5.0 -> 7.4) cleanly overlapped
        add_box(bm, (side * 6.2, front_y + 0.5, 2.35), (3.4, 1.15, 4.70), mat_idx=0, rot_euler=(0, 0, side * math.radians(-22)))
        add_box(bm, (side * 6.2, front_y + 0.5, 0.35), (3.5, 1.35, 0.70), mat_idx=1, rot_euler=(0, 0, side * math.radians(-22)))
        add_box(bm, (side * 6.2, front_y + 0.5, 4.78), (3.4, 1.25, 0.28), mat_idx=1, rot_euler=(0, 0, side * math.radians(-22)))

        # Side Wall spanning Y = -7.0 .. +9.0 (16m long)
        add_box(bm, (wx, 1.0, 2.35), (1.15, 16.0, 4.70), mat_idx=0)
        add_box(bm, (wx, 1.0, 0.38), (1.42, 16.2, 0.76), mat_idx=1)
        add_box(bm, (wx, 1.0, 4.78), (1.36, 16.2, 0.26), mat_idx=1)
        # Buttresses & brick patches along side walls
        for by in (-3.5, 1.0, 5.5):
            add_box(bm, (wx + side * 0.65, by, 1.85), (0.45, 0.90, 3.70), mat_idx=0)
            add_box(bm, (wx + side * 0.60, by + 2.0, 3.10), (0.16, 0.75, 0.26), mat_idx=2)
        # Side battlement merlons
        for mi in range(8):
            my = -6.0 + mi * 2.0
            add_box(bm, (wx, my, 5.18), (0.85, 0.85, 0.55), mat_idx=0)
            add_accent_blob(bm, (wx, my, 5.48), (0.38, 0.38, 0.10), mat_idx=4, seed=120 + mi + side)

    # Rear Curtain Wall (Y = back_y = +9.0, width 16.0m)
    add_box(bm, (0.0, back_y, 2.60), (15.8, 1.25, 5.20), mat_idx=0)
    add_box(bm, (0.0, back_y, 0.38), (16.2, 1.50, 0.76), mat_idx=1)
    add_box(bm, (0.0, back_y, 5.25), (16.0, 1.45, 0.30), mat_idx=1)
    for mi in range(-6, 7, 2):
        add_box(bm, (mi * 1.15, back_y, 5.68), (0.88, 0.88, 0.56), mat_idx=0)
        add_accent_blob(bm, (mi * 1.15, back_y, 5.98), (0.38, 0.38, 0.10), mat_idx=4, seed=200 + mi)

    # 3. Rear Tall Keep + Conical Turret Spires (EXACTLY Image 4 silhouette behind courtyard!)
    keep_y = back_y + 1.8
    # Central squared castle keep box
    add_box(bm, (0.0, keep_y, 4.20), (5.60, 4.40, 8.40), mat_idx=0)
    add_box(bm, (0.0, keep_y, 8.55), (6.00, 4.80, 0.45), mat_idx=1)
    for kx in (-2.4, -0.8, 0.8, 2.4):
        add_box(bm, (kx, keep_y - 2.25, 9.05), (0.72, 0.55, 0.62), mat_idx=0)
        add_accent_blob(bm, (kx, keep_y - 2.25, 9.38), (0.32, 0.28, 0.10), mat_idx=4, seed=250 + int(kx * 10))
    # Main octagonal central spire tower rising up to Z ~ 15.8m!
    add_prism(bm, (0.0, keep_y + 0.2, 9.80), 2.05, 3.60, sides=8, mat_idx=0)
    add_prism(bm, (0.0, keep_y + 0.2, 11.70), 2.25, 0.40, sides=8, mat_idx=1)
    # Conical spire roof + top crystal finial
    add_prism(bm, (0.0, keep_y + 0.2, 13.75), 2.55, 3.70, sides=8, mat_idx=1, top_scale=0.04)
    add_prism(bm, (0.0, keep_y + 0.2, 16.05), 0.16, 1.05, sides=6, mat_idx=5, top_scale=0.10)
    add_accent_blob(bm, (-0.95, keep_y - 0.85, 12.15), (0.75, 0.55, 0.20), mat_idx=4, seed=310)

    # Tall windows & dormers on Keep shaft
    for a_deg in (-35, 0, 35):
        ar = math.radians(a_deg)
        wx_w = math.sin(ar) * 2.02
        wy_w = keep_y + 0.2 - math.cos(ar) * 2.02
        add_box(bm, (wx_w, wy_w, 10.10), (0.44, 0.22, 1.15), mat_idx=3, rot_euler=(0, 0, ar))

    # Flanking Rear Corner Conical Turrets (X = ±7.4, Y = back_y)
    for side in (-1, 1):
        rx = side * wall_x
        add_prism(bm, (rx, back_y, 3.80), 1.48, 7.60, sides=8, mat_idx=0)
        add_prism(bm, (rx, back_y, 7.80), 1.65, 0.42, sides=8, mat_idx=1)
        add_prism(bm, (rx, back_y, 9.65), 1.85, 3.30, sides=8, mat_idx=1, top_scale=0.04)
        add_prism(bm, (rx, back_y, 11.75), 0.13, 0.90, sides=6, mat_idx=5, top_scale=0.10)
        add_accent_blob(bm, (rx + side * 0.65, back_y - 0.7, 8.20), (0.58, 0.45, 0.16), mat_idx=4, seed=350 + side)

    # Theme-specific organic accents (Vines for Ch1, Extra Icicles for Ch2, Desert Banners/Torches for Ch3)
    if biome_type == "tropics":
        for vx, vy, vz in ((-3.5, front_y - 0.85, 4.3), (3.5, front_y - 0.85, 4.1), (-7.9, -2.0, 3.8), (7.9, 3.0, 4.0)):
            add_accent_blob(bm, (vx, vy, vz), (0.65, 0.55, 0.45), mat_idx=4, seed=400 + int(vx * 10))
    elif biome_type == "canyon":
        for sx in (-6.2, 6.2):
            add_box(bm, (sx, front_y - 1.15, 2.8), (0.28, 0.16, 1.45), mat_idx=5)

    finalize_mesh(bm, f"{prefix}_KeepAndWalls", ml, col, parent=root)

    # 4. Articulated Front Shutter Door (Pivot at top edge Z = 4.75m -> scales down cleanly upward!)
    bm_door = bmesh.new()
    pivot_z = 4.75
    door_w = 7.30
    door_h = 4.75
    slats = 8
    slat_h = door_h / slats
    for i in range(slats):
        zc = -(i + 0.5) * slat_h
        m_i = 1 if i % 2 == 0 else 2
        add_box(bm_door, (0.0, 0.0, zc), (door_w, 0.36, slat_h * 0.94), mat_idx=m_i)
    for sx in (-door_w * 0.45, door_w * 0.45):
        add_box(bm_door, (sx, 0.0, -door_h * 0.5), (0.28, 0.44, door_h * 0.98), mat_idx=0)
    finalize_mesh(bm_door, f"{prefix}_ShutterDoor", [theme_mats["wall"], theme_mats["trim"], theme_mats["patch"]], col, parent=root, loc=(0.0, front_y, pivot_z))
    return root


def setup_preview():
    scene = bpy.context.scene
    scene.render.engine = (
        "BLENDER_EEVEE_NEXT"
        if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
        else "BLENDER_EEVEE"
    )
    world = bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.85, 0.89, 0.94, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    sun = bpy.data.objects.new("KeySun", bpy.data.lights.new("KeySun", type="SUN"))
    sun.data.energy = 2.7
    sun.rotation_euler = (math.radians(50), math.radians(18), math.radians(-30))
    scene.collection.objects.link(sun)

    cam_d = bpy.data.cameras.new("PreviewCamera")
    cam_d.lens = 35
    cam = bpy.data.objects.new("PreviewCamera", cam_d)
    cam.location = (0.0, -58.0, 23.0)
    cam.rotation_euler = (Vector((0.0, 1.5, 5.5)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam)
    scene.camera = cam

    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        space.clip_end = 1000.0

    os.makedirs(os.path.dirname(PREVIEW_IMG), exist_ok=True)
    scene.render.resolution_x = 1440
    scene.render.resolution_y = 720
    scene.render.filepath = PREVIEW_IMG
    bpy.ops.render.render(write_still=True)


def main():
    clear_scene()

    ch1_mats = {
        "wall": make_mat("Mat_Ch1_StoneMoss", "#7F8B79", 0.78),
        "trim": make_mat("Mat_Ch1_JungleGreen", "#3F7D47", 0.74),
        "patch": make_mat("Mat_Ch1_BambooTan", "#A67C52", 0.78),
        "dark": make_mat("Mat_Ch1_TrimDark", "#2E4032", 0.84),
        "cap": make_mat("Mat_Ch1_VineLeaf", "#62A84D", 0.74),
        "crest": make_mat("Mat_Ch1_SunGold", "#F5B82E", 0.45),
        "lantern": make_mat("Mat_Ch1_Lantern", "#FFAE33", 0.35, emission="#FFAE33", em_strength=1.4),
    }

    ch2_mats = {
        "wall": make_mat("Mat_Ch2_CastleSlateBlue", "#4F72A3", 0.76),
        "trim": make_mat("Mat_Ch2_CastlePurple", "#6B4D96", 0.74),
        "patch": make_mat("Mat_Ch2_CastleLavender", "#9473BD", 0.72),
        "dark": make_mat("Mat_Ch2_CastleTrimDark", "#3B2C59", 0.82),
        "cap": make_mat("Mat_Ch2_SnowWhite", "#EFF5FC", 0.68),
        "crest": make_mat("Mat_Ch2_IceCyan", "#41C4EA", 0.45),
        "lantern": make_mat("Mat_Ch2_LanternAmber", "#FFAE33", 0.35, emission="#FFAE33", em_strength=1.5),
    }

    ch3_mats = {
        "wall": make_mat("Mat_Ch3_CanyonSand", "#C87A50", 0.78),
        "trim": make_mat("Mat_Ch3_Terracotta", "#9E452C", 0.76),
        "patch": make_mat("Mat_Ch3_Ochre", "#DF9D4A", 0.76),
        "dark": make_mat("Mat_Ch3_RockDark", "#593022", 0.84),
        "cap": make_mat("Mat_Ch3_DuneCream", "#EBCE9E", 0.74),
        "crest": make_mat("Mat_Ch3_OasisTeal", "#3BB5A8", 0.45),
        "lantern": make_mat("Mat_Ch3_TorchAmber", "#FF9A28", 0.35, emission="#FF9A28", em_strength=1.5),
    }

    c1 = bpy.data.collections.new("01_Ch1_FinalCastle_Tropics")
    c2 = bpy.data.collections.new("02_Ch2_FinalCastle_Snow")
    c3 = bpy.data.collections.new("03_Ch3_FinalCastle_Canyon")
    for c in (c1, c2, c3):
        bpy.context.scene.collection.children.link(c)

    build_castle("Ch1_FinalCastle_Tropics", ch1_mats, "tropics", c1, (-22.0, 0.0, 0.0))
    build_castle("Ch2_FinalCastle_Snow", ch2_mats, "snow", c2, (0.0, 0.0, 0.0))
    build_castle("Ch3_FinalCastle_Canyon", ch3_mats, "canyon", c3, (22.0, 0.0, 0.0))

    setup_preview()
    os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[gen_ch1_to_ch3_final_castles] Saved {OUT_BLEND} -> {PREVIEW_IMG}")


if __name__ == "__main__":
    main()
