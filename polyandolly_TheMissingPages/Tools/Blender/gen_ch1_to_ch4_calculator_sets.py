"""Generate Mr. Calculator Themed Pedestal Bases (Ch1-4) & Simple Chapter Head Accessories (Ch1-3).

Usage:
    F:\blender\4.5\blender.exe --background --python Tools\Blender\gen_ch1_to_ch4_calculator_sets.py
"""

import math
import os
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_BLEND = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Ch1_to_Ch4_Calculator_Sets.blend")
PREVIEW_IMG = (
    r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"
    r"\ch1_to_ch4_calculator_sets_preview.png"
)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def srgb_to_lin(hex_str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def make_mat(name, hex_col, roughness=0.76, metallic=0.0):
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
            bsdf.inputs["Specular IOR Level"].default_value = 0.16
    mat.diffuse_color = rgba
    return mat


def add_prism(bm, center, radius, height, sides=16, mat_idx=0, rot_euler=(0, 0, 0), top_scale=1.0):
    rot_m = Euler(rot_euler, "XYZ").to_matrix()
    c_vec = Vector(center)
    bot_v, top_v = [], []
    hh = height * 0.5
    for i in range(sides):
        a = (i / sides) * math.tau
        bx, by = math.cos(a) * radius, math.sin(a) * radius
        bot_v.append(bm.verts.new(c_vec + (rot_m @ Vector((bx, by, -hh)))))
        top_v.append(bm.verts.new(c_vec + (rot_m @ Vector((bx * top_scale, by * top_scale, hh)))))
    f_b = bm.faces.new(list(reversed(bot_v)))
    f_t = bm.faces.new(top_v)
    f_b.material_index = mat_idx
    f_t.material_index = mat_idx
    f_b.smooth = False
    f_t.smooth = False
    for i in range(sides):
        j = (i + 1) % sides
        f = bm.faces.new((bot_v[i], bot_v[j], top_v[j], top_v[i]))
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


def add_tri_fold_tab(bm, center_radius, z_base, width, height, depth, angle, mat_idx=0, tilt=0.20):
    """Add crisp triangular folded paper tab sticking cleanly along outer pedestal rim (Image 2!)."""
    rot_z = Matrix.Rotation(angle, 4, "Z")
    c = Vector((math.cos(angle) * center_radius, math.sin(angle) * center_radius, z_base))
    # Build in local space (+X = outward, +Y = tangent, +Z = up)
    ht = depth * 0.5
    hw = width * 0.5
    in_off = -height * tilt
    pts_local = [
        Vector((-ht, -hw, 0.0)),
        Vector((-ht, hw, 0.0)),
        Vector((-ht + in_off, 0.0, height)),
        Vector((ht, -hw, 0.0)),
        Vector((ht, hw, 0.0)),
        Vector((ht + in_off, 0.0, height)),
    ]
    verts = [bm.verts.new(c + (rot_z.to_3x3() @ p)) for p in pts_local]
    faces_idx = [
        (0, 2, 1),
        (3, 4, 5),
        (0, 1, 4, 3),
        (0, 3, 5, 2),
        (1, 2, 5, 4),
    ]
    for f_i in faces_idx:
        f = bm.faces.new([verts[k] for k in f_i])
        f.material_index = mat_idx
        f.smooth = False


def finalize_mesh(bm, name, mats, col, loc=(0, 0, 0)):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_MeshData")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    for m in mats:
        obj.data.materials.append(m)
    col.objects.link(obj)
    obj.location = loc
    return obj


def build_pedestal(name, mat_kraft, mat_band, mat_deck, mat_trim, col, loc):
    """Build low circular papercraft pedestal matching Image 2 (kraft base, colored band, cream deck, trim ring, 8 fold tabs)."""
    bm = bmesh.new()
    # 0=kraft, 1=band, 2=deck, 3=trim
    # Outer corrugated kraft base disc (r=1.18m, z=0..0.05m)
    add_prism(bm, (0, 0, 0.025), 1.18, 0.05, sides=16, mat_idx=0, top_scale=0.98)
    # Main colored band cylinder (r=1.06m -> 1.03m, z=0.05..0.16m)
    add_prism(bm, (0, 0, 0.105), 1.06, 0.11, sides=16, mat_idx=1, top_scale=0.97)
    # Raised inner cream deck (r=0.96m, z=0.16..0.18m)
    add_prism(bm, (0, 0, 0.17), 0.96, 0.025, sides=16, mat_idx=2, top_scale=0.99)
    # Accent circular trim ring inset around top deck (16 segments forming crisp octagonal/16-gon ring)
    ring_r = 0.86
    for i in range(16):
        a = (i + 0.5) / 16.0 * math.tau
        seg_l = 2.0 * ring_r * math.sin(math.pi / 16.0) * 1.06
        add_box(bm, (math.cos(a) * ring_r, math.sin(a) * ring_r, 0.19), (0.075, seg_l, 0.022), mat_idx=3, rot_euler=(0, 0, a))

    # 8 Folded triangular paper tabs around outer upper rim (EXACTLY Image 2 detail!)
    for i in range(8):
        a = (i / 8.0) * math.tau + (math.pi / 8.0)
        add_tri_fold_tab(bm, center_radius=1.00, z_base=0.16, width=0.28, height=0.13, depth=0.04, angle=a, mat_idx=3, tilt=0.18)

    return finalize_mesh(bm, name, [mat_kraft, mat_band, mat_deck, mat_trim], col, loc=loc)


def build_ch1_leaf_hat(col, mats, loc):
    """Ch.1 Tropical Leaf Explorer Cap (simple geometric pith brim + dual jungle leaves + orange hibiscus bud)."""
    bm = bmesh.new()
    # 0=pith_tan, 1=band_green, 2=leaf_emerald, 3=flower_orange
    # Brim & cap dome
    add_prism(bm, (0, 0, 0.04), 0.42, 0.06, sides=10, mat_idx=0, top_scale=0.92)
    add_prism(bm, (0, 0, 0.14), 0.30, 0.16, sides=10, mat_idx=0, top_scale=0.76)
    add_prism(bm, (0, 0, 0.09), 0.32, 0.05, sides=10, mat_idx=1)
    # 2 Swept jungle paper leaves on sides + top sprout leaf
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 0.34, 0.0, 0.22), (0.34, 0.18, 0.04), mat_idx=2, rot_euler=(0.15, sx * -0.45, sx * 0.25))
    add_box(bm, (0.0, -0.02, 0.28), (0.14, 0.32, 0.04), mat_idx=2, rot_euler=(0.35, 0.0, 0.0))
    # Front warm sun-berry crest
    add_prism(bm, (0.0, -0.32, 0.11), 0.08, 0.06, sides=6, mat_idx=3, rot_euler=(math.radians(90), 0, 0))
    return finalize_mesh(bm, "CalcAcc_Ch1_Tropics", [mats["tan_pith"], mats["jungle_green"], mats["leaf_lime"], mats["trop_orange"]], col, loc=loc)


def build_ch2_winter_beanie(col, mats, loc):
    """Ch.2 Cozy Winter Knit Beanie + Snow Pom-Pom (glacier blue cap, folded white brim, cyan snow crystal pom)."""
    bm = bmesh.new()
    # 0=ice_blue, 1=snow_white, 2=cyan_accent
    # Thick folded white cuff brim
    add_prism(bm, (0, 0, 0.06), 0.36, 0.12, sides=10, mat_idx=1, top_scale=0.96)
    # Blue layered low-poly dome crown
    add_prism(bm, (0, 0, 0.18), 0.33, 0.14, sides=10, mat_idx=0, top_scale=0.82)
    add_prism(bm, (0, 0, 0.29), 0.26, 0.12, sides=10, mat_idx=0, top_scale=0.52)
    # Side diamond/button earflap accent tabs
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 0.35, 0.0, 0.02), (0.07, 0.18, 0.16), mat_idx=2, rot_euler=(0, sx * 0.15, 0))
    # Top faceted Snow Pom-Pom
    res = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.11, matrix=Matrix.Translation((0, 0, 0.42)))
    vset = set(res["verts"])
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = 1
            f.smooth = False
    return finalize_mesh(bm, "CalcAcc_Ch2_Snow", [mats["snow_blue"], mats["snow_white"], mats["snow_cyan"]], col, loc=loc)


def build_ch3_desert_hat(col, mats, loc):
    """Ch.3 Arid Canyon Explorer Hat (wide terracotta-tan brim + pinched explorer crown + gold/oasis band)."""
    bm = bmesh.new()
    # 0=canyon_tan, 1=terracotta, 2=oasis_gold, 3=oasis_teal
    # Wide slightly curved octagonal brim
    add_prism(bm, (0, 0, 0.04), 0.50, 0.045, sides=10, mat_idx=0, top_scale=0.96)
    # Crown & gold/terracotta ribbon band
    add_prism(bm, (0, 0, 0.15), 0.29, 0.18, sides=10, mat_idx=0, top_scale=0.80)
    add_prism(bm, (0, 0, 0.09), 0.30, 0.055, sides=10, mat_idx=1)
    # Front turquoise & gold canyon badge
    add_box(bm, (0.0, -0.30, 0.10), (0.11, 0.05, 0.11), mat_idx=3, rot_euler=(0.0, math.radians(45), 0.0))
    add_box(bm, (0.0, -0.32, 0.10), (0.06, 0.04, 0.06), mat_idx=2, rot_euler=(0.0, math.radians(45), 0.0))
    return finalize_mesh(bm, "CalcAcc_Ch3_Canyon", [mats["canyon_tan"], mats["canyon_red"], mats["brass_gold"], mats["oasis_teal"]], col, loc=loc)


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
        bg.inputs["Color"].default_value = (0.86, 0.89, 0.93, 1.0)
        bg.inputs["Strength"].default_value = 0.9

    sun = bpy.data.objects.new("KeySun", bpy.data.lights.new("KeySun", type="SUN"))
    sun.data.energy = 2.6
    sun.rotation_euler = (math.radians(45), math.radians(20), math.radians(-25))
    scene.collection.objects.link(sun)

    cam_d = bpy.data.cameras.new("PreviewCamera")
    cam_d.lens = 35
    cam = bpy.data.objects.new("PreviewCamera", cam_d)
    cam.location = (0.0, -12.5, 5.2)
    cam.rotation_euler = (Vector((0.0, 0.0, 0.65)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam)
    scene.camera = cam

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
    mats = {
        "kraft": make_mat("Mat_Calc_Kraft", "#A6845E", 0.82),
        "cream": make_mat("Mat_Calc_CreamDeck", "#EFE5CF", 0.74),
        "brass_gold": make_mat("Mat_Calc_BrassGold", "#D7A63B", 0.42, metallic=0.35),
        "jungle_green": make_mat("Mat_Calc_JungleGreen", "#498C42", 0.76),
        "leaf_lime": make_mat("Mat_Calc_LeafLime", "#71B34E", 0.74),
        "tan_pith": make_mat("Mat_Calc_TanPith", "#D7BA87", 0.78),
        "trop_orange": make_mat("Mat_Calc_TropOrange", "#F28B30", 0.68),
        "snow_blue": make_mat("Mat_Calc_SnowBlue", "#4A7EB5", 0.74),
        "snow_white": make_mat("Mat_Calc_SnowWhite", "#F2F7FE", 0.68),
        "snow_cyan": make_mat("Mat_Calc_SnowCyan", "#56CBEB", 0.55),
        "canyon_red": make_mat("Mat_Calc_CanyonRed", "#C25634", 0.76),
        "canyon_tan": make_mat("Mat_Calc_CanyonTan", "#DFC092", 0.78),
        "oasis_teal": make_mat("Mat_Calc_OasisTeal", "#3AB5A6", 0.62),
        "royal_blue": make_mat("Mat_Calc_RoyalBlue", "#3E5FA8", 0.74),
    }

    col_bases = bpy.data.collections.new("01_Calculator_Pedestals_Ch1_4")
    col_hats = bpy.data.collections.new("02_Calculator_Accessories_Ch1_3")
    bpy.context.scene.collection.children.link(col_bases)
    bpy.context.scene.collection.children.link(col_hats)

    # Row of 4 Pedestal Bases side by side
    build_pedestal("CalcBase_Ch1_Tropics", mats["kraft"], mats["jungle_green"], mats["cream"], mats["brass_gold"], col_bases, (-4.2, 0.0, 0.0))
    build_pedestal("CalcBase_Ch2_Snow", mats["kraft"], mats["snow_blue"], mats["snow_white"], mats["snow_cyan"], col_bases, (-1.4, 0.0, 0.0))
    build_pedestal("CalcBase_Ch3_Canyon", mats["kraft"], mats["canyon_red"], mats["canyon_tan"], mats["brass_gold"], col_bases, (1.4, 0.0, 0.0))
    build_pedestal("CalcBase_Ch4_Royal", mats["kraft"], mats["royal_blue"], mats["cream"], mats["brass_gold"], col_bases, (4.2, 0.0, 0.0))

    # Row of 3 New Chapter Accessories floating clearly above Ch1-Ch3 pedestals for inspection
    build_ch1_leaf_hat(col_hats, mats, (-4.2, 0.0, 1.45))
    build_ch2_winter_beanie(col_hats, mats, (-1.4, 0.0, 1.45))
    build_ch3_desert_hat(col_hats, mats, (1.4, 0.0, 1.45))

    setup_preview()
    os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[gen_ch1_to_ch4_calculator_sets] Saved {OUT_BLEND} -> {PREVIEW_IMG}")


if __name__ == "__main__":
    main()
