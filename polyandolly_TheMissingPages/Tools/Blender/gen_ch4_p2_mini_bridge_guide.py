"""Generate Ch.4 Fase 2 Mini Prism Bridge Display Model + Glowing Yellow Guide Lines on P2_Courtyard_Marble.
NOTE: Does NOT modify Tools/Blender/CoveredBridge_Prism.blend!

Usage:
    F:\blender\4.5\blender.exe --background --python Tools\Blender\gen_ch4_p2_mini_bridge_guide.py
"""

import math
import os
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_BLEND = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Ch4_P2_MiniBridgeGuide.blend")
PREVIEW_IMG = (
    r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"
    r"\ch4_p2_mini_bridge_preview.png"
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
            bsdf.inputs["Specular IOR Level"].default_value = 0.16
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = srgb_to_lin(emission)
            bsdf.inputs["Emission Strength"].default_value = em_strength
    mat.diffuse_color = rgba
    return mat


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


def add_line_bar(bm, p0, p1, thickness=0.045, mat_idx=0):
    v0, v1 = Vector(p0), Vector(p1)
    delta = v1 - v0
    length = delta.length
    if length < 1e-4:
        return
    mid = 0.5 * (v0 + v1)
    rot = delta.normalized().to_track_quat("Z", "Y").to_euler()
    add_box(bm, mid, (thickness, thickness, length), mat_idx=mat_idx, rot_euler=rot)


def add_dashed_bar(bm, p0, p1, dashes=5, thickness=0.038, mat_idx=0):
    v0, v1 = Vector(p0), Vector(p1)
    for i in range(dashes):
        t0 = i / dashes
        t1 = (i + 0.62) / dashes
        add_line_bar(bm, v0.lerp(v1, t0), v0.lerp(v1, t1), thickness=thickness, mat_idx=mat_idx)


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


def build_mini_bridge_guide(col, mats):
    root = bpy.data.objects.new("MiniBridge_Guide_Root", None)
    root.empty_display_type = "PLAIN_AXES"
    col.objects.link(root)

    # 1. Marble Display Plinth Stand (fits nicely beside Chalkboard on P2_Courtyard_Marble)
    bm_plinth = bmesh.new()
    # 0=marble_light, 1=marble_slate, 2=brass_gold
    add_box(bm_plinth, (0, 0, 0.08), (2.20, 3.20, 0.16), 1)
    add_box(bm_plinth, (0, 0, 0.44), (1.70, 2.75, 0.56), 0)
    add_box(bm_plinth, (0, 0, 0.76), (1.96, 3.00, 0.10), 2)
    finalize_mesh(bm_plinth, "MiniBridge_StonePlinth", [mats["marble_light"], mats["marble_slate"], mats["brass_gold"]], col, parent=root)

    # 2. Mini Covered Triangular Prism Model atop Plinth (tabletop deck at Z = 0.82)
    z0 = 0.82
    hw = 0.72      # Half width -> alas a = 1.44m display
    hl = 1.25      # Half length -> panjang prisma t2 = 2.50m display
    h_apex = 1.05  # Tinggi segitiga t1 = 1.05m display

    bm_mini = bmesh.new()
    # 0=marble_light(deck), 1=wood_oak(frames), 2=royal_blue(roof), 3=brass_gold(trim)
    add_box(bm_mini, (0, 0, z0 + 0.04), (hw * 2.0, hl * 2.0, 0.08), 0)
    # 3 Mini A-frame trusses inside
    slant_len = math.hypot(hw, h_apex)
    slant_ang = math.atan2(h_apex, hw)
    for y_tr in (-hl * 0.92, 0.0, hl * 0.92):
        add_box(bm_mini, (-hw * 0.5, y_tr, z0 + 0.08 + h_apex * 0.5), (slant_len, 0.08, 0.08), 1, rot_euler=(0, -slant_ang, 0))
        add_box(bm_mini, (hw * 0.5, y_tr, z0 + 0.08 + h_apex * 0.5), (slant_len, 0.08, 0.08), 1, rot_euler=(0, slant_ang, 0))
        add_box(bm_mini, (0, y_tr, z0 + 0.08 + h_apex * 0.65), (hw * 0.72, 0.07, 0.07), 1)
    # Two clean royal-blue & brass roof slopes (with translucent cut-away window/ridge feel)
    for sx in (-1.0, 1.0):
        add_box(
            bm_mini,
            (sx * hw * 0.51, 0.0, z0 + 0.08 + h_apex * 0.52),
            (slant_len * 0.96, hl * 1.94, 0.055),
            2,
            rot_euler=(0, sx * slant_ang, 0),
        )
    # Brass roof ridge cap
    add_box(bm_mini, (0, 0, z0 + 0.08 + h_apex + 0.03), (0.12, hl * 2.02, 0.08), 3)
    finalize_mesh(bm_mini, "MiniBridge_PrismBody", [mats["marble_light"], mats["royal_oak"], mats["royal_blue"], mats["brass_gold"]], col, parent=root)

    # 3. Crisp Glowing Yellow Wireframe Dimension Guide Lines (a, b, t1, t2 edges + t1 center height line + end ticks!)
    bm_wire = bmesh.new()
    # Slight clearance offset so glowing yellow bars never z-fight the prism surface
    pad = 0.055
    zw_bot = z0 + 0.08
    zw_top = zw_bot + h_apex + pad
    xw = hw + pad
    yw = hl + pad

    # Front & Back Triangular Faces (alas a + two roof slopes b)
    for sy in (-yw, yw):
        add_line_bar(bm_wire, (-xw, sy, zw_bot), (xw, sy, zw_bot), thickness=0.048)       # alas a
        add_line_bar(bm_wire, (-xw, sy, zw_bot), (0, sy, zw_top), thickness=0.048)         # sisi miring b (L)
        add_line_bar(bm_wire, (xw, sy, zw_bot), (0, sy, zw_top), thickness=0.048)          # sisi miring b (R)

    # Front Center Vertical Height t1 (dashed drop line + perpendicular right-angle tick at bottom!)
    add_dashed_bar(bm_wire, (0, -yw - 0.03, zw_bot), (0, -yw - 0.03, zw_top), dashes=6, thickness=0.042)
    add_line_bar(bm_wire, (-0.16, -yw - 0.03, zw_bot + 0.16), (0.16, -yw - 0.03, zw_bot + 0.16), thickness=0.032)
    add_line_bar(bm_wire, (0.16, -yw - 0.03, zw_bot), (0.16, -yw - 0.03, zw_bot + 0.16), thickness=0.032)

    # 3 Long Edges along length t2 (left base, right base, apex ridge)
    add_line_bar(bm_wire, (-xw, -yw, zw_bot), (-xw, yw, zw_bot), thickness=0.048)
    add_line_bar(bm_wire, (xw, -yw, zw_bot), (xw, yw, zw_bot), thickness=0.048)
    add_line_bar(bm_wire, (0, -yw, zw_top), (0, yw, zw_top), thickness=0.052)

    # External dimension callout rails for alas a (bottom front) & t2 (east side)
    add_line_bar(bm_wire, (-xw, -yw - 0.22, zw_bot), (xw, -yw - 0.22, zw_bot), thickness=0.035)
    add_line_bar(bm_wire, (-xw, -yw - 0.10, zw_bot), (-xw, -yw - 0.30, zw_bot), thickness=0.035)
    add_line_bar(bm_wire, (xw, -yw - 0.10, zw_bot), (xw, -yw - 0.30, zw_bot), thickness=0.035)

    add_line_bar(bm_wire, (xw + 0.22, -yw, zw_bot), (xw + 0.22, yw, zw_bot), thickness=0.035)
    add_line_bar(bm_wire, (xw + 0.10, -yw, zw_bot), (xw + 0.30, -yw, zw_bot), thickness=0.035)
    add_line_bar(bm_wire, (xw + 0.10, yw, zw_bot), (xw + 0.30, yw, zw_bot), thickness=0.035)

    finalize_mesh(bm_wire, "MiniBridge_YellowGuideLines", [mats["guide_yellow"]], col, parent=root)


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
        bg.inputs["Color"].default_value = (0.15, 0.18, 0.24, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    sun = bpy.data.objects.new("KeySun", bpy.data.lights.new("KeySun", type="SUN"))
    sun.data.energy = 2.6
    sun.rotation_euler = (math.radians(48), math.radians(15), math.radians(-28))
    scene.collection.objects.link(sun)

    cam_d = bpy.data.cameras.new("PreviewCamera")
    cam_d.lens = 38
    cam = bpy.data.objects.new("PreviewCamera", cam_d)
    cam.location = (2.8, -4.4, 2.9)
    cam.rotation_euler = (Vector((0.0, 0.0, 1.25)) - cam.location).to_track_quat("-Z", "Y").to_euler()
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
        "marble_light": make_mat("Mat_Ch4_MarbleLight", "#ECE7DC", 0.74),
        "marble_slate": make_mat("Mat_Ch4_MarbleSlate", "#5A6578", 0.76),
        "brass_gold": make_mat("Mat_Ch4_BrassGold", "#D6A83B", 0.42, metallic=0.4),
        "royal_oak": make_mat("Mat_Ch4_RoyalOak", "#6E472B", 0.80),
        "royal_blue": make_mat("Mat_Ch4_RoyalBlue", "#385EA8", 0.72),
        "guide_yellow": make_mat("Mat_Ch4_GuideYellow", "#FFCE00", 0.35, emission="#FFB800", em_strength=1.2),
    }

    col = bpy.data.collections.new("01_Ch4_P2_MiniBridgeGuide")
    bpy.context.scene.collection.children.link(col)
    build_mini_bridge_guide(col, mats)
    setup_preview()

    os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[gen_ch4_p2_mini_bridge_guide] Saved {OUT_BLEND} -> {PREVIEW_IMG}")


if __name__ == "__main__":
    main()
