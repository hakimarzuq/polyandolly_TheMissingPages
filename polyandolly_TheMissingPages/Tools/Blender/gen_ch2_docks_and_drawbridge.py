import math
import os
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

REPO_ROOT = r"f:\unity_ta\polyandolly_TheMissingPages\polyandolly_TheMissingPages"
KIT_BLEND = os.path.join(REPO_ROOT, "Tools", "Blender", "ch2_snow_valley_kit.blend")
BLEND_OUT = os.path.join(REPO_ROOT, "Tools", "Blender", "Ch2_DocksAndDrawbridge_Redesign.blend")
ARTIFACT_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"


def append_docks_from_kit():
    names = [
        "Ch2_Adventure3_WindingCliffs_WoodenDock_01",
        "Ch2_Adventure3_WindingCliffs_WoodenDock_02",
    ]
    with bpy.data.libraries.load(KIT_BLEND, link=False) as (data_from, data_to):
        data_to.objects = [n for n in names if n in data_from.objects]
    return list(data_to.objects)


def strip_handrails_from_dock(obj):
    """Surgically remove side handrail posts, long side rails, and post snow caps while keeping deck planks, snow tufts, and under-pilings."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()

    visited = set()
    islands = []
    for f in bm.faces:
        if f.index in visited:
            continue
        stack = [f]
        comp = []
        visited.add(f.index)
        while stack:
            cur = stack.pop()
            comp.append(cur)
            for e in cur.edges:
                for lf in e.link_faces:
                    if lf.index not in visited:
                        visited.add(lf.index)
                        stack.append(lf)
        xs = [v.co.x for cf in comp for v in cf.verts]
        ys = [v.co.y for cf in comp for v in cf.verts]
        zs = [v.co.z for cf in comp for v in cf.verts]
        mats = set(obj.data.materials[cf.material_index].name for cf in comp)
        islands.append({
            "faces": comp,
            "minX": min(xs), "maxX": max(xs),
            "minY": min(ys), "maxY": max(ys),
            "minZ": min(zs), "maxZ": max(zs),
            "cx": 0.5 * (min(xs) + max(xs)),
            "cy": 0.5 * (min(ys) + max(ys)),
            "mats": mats,
        })

    # Pass 1: find all vertical railing posts & long side rails (WinterWood)
    removed_posts = []
    faces_to_delete = set()

    for isl in islands:
        dz = isl["maxZ"] - isl["minZ"]
        dx = isl["maxX"] - isl["minX"]
        dy = isl["maxY"] - isl["minY"]
        if "Mat_Ch2_WinterWood" in isl["mats"]:
            # Tall narrow post (height > 0.65m and footprint < 0.6m)
            if dz > 0.65 and dx < 0.60 and dy < 0.60:
                removed_posts.append((isl["cx"], isl["cy"], isl["maxZ"]))
                for f in isl["faces"]:
                    faces_to_delete.add(f)
            # Long elevated handrail beam (many faces, sloped/long > 8m, not thin 6-face plank)
            elif len(isl["faces"]) >= 20 and (dx > 6.0 or dy > 6.0):
                for f in isl["faces"]:
                    faces_to_delete.add(f)

    # Pass 2: remove snow caps sitting on top of the removed vertical posts
    for isl in islands:
        if "Mat_Ch2_SnowWhite" not in isl["mats"]:
            continue
        dx = isl["maxX"] - isl["minX"]
        dy = isl["maxY"] - isl["minY"]
        if dx > 0.55 or dy > 0.55:
            continue
        for px, py, pmax_z in removed_posts:
            if math.hypot(isl["cx"] - px, isl["cy"] - py) < 0.45 and isl["minZ"] >= pmax_z - 0.18:
                for f in isl["faces"]:
                    faces_to_delete.add(f)
                break

    if faces_to_delete:
        bmesh.ops.delete(bm, geom=list(faces_to_delete), context="FACES")

    # Remove loose orphan verts
    loose = [v for v in bm.verts if len(v.link_faces) == 0]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")

    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    print(f"[Dock Strip] {obj.name}: removed {len(removed_posts)} posts, {len(faces_to_delete)} faces")


def get_or_make_solid_mat(name, hex_srgb, roughness=0.72):
    existing = bpy.data.materials.get(name)
    if existing is not None:
        return existing
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")

    r_s = int(hex_srgb[1:3], 16) / 255.0
    g_s = int(hex_srgb[3:5], 16) / 255.0
    b_s = int(hex_srgb[5:7], 16) / 255.0

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    col = (to_lin(r_s), to_lin(g_s), to_lin(b_s), 1.0)
    bsdf.inputs["Base Color"].default_value = col
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.2
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    mat.diffuse_color = col
    return mat


def add_box(bm, center, size, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    sx, sy, sz = size
    mat = (
        Matrix.Translation(center)
        @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
        @ Matrix.Diagonal((sx, sy, sz, 1.0))
    )
    res = bmesh.ops.create_cube(bm, size=1.0, matrix=mat)
    verts = res["verts"]
    for f in bm.faces:
        if all(v in verts for v in f.verts):
            f.material_index = mat_idx
            f.smooth = False


def build_doorpanel_style_drawbridge(col):
    """Build Ch2_FrostDrawbridge_Deck_Mesh redesigned like DoorPanel (8.4m x 12.0m x 0.46m)."""
    mat_wood = get_or_make_solid_mat("Mat_Ch2_WinterWood", "#6B4C35", roughness=0.78)
    mat_dark = get_or_make_solid_mat("Mat_Ch2_DarkBranch", "#412D21", roughness=0.82)
    mat_indigo = get_or_make_solid_mat("Mat_Ch2_IndigoCliff", "#473473", roughness=0.75)
    mat_cyan = get_or_make_solid_mat("Mat_Ch2_CoralCyan", "#28AEC9", roughness=0.45)

    # Footprint matched 1:1 to Ch2_FrostDrawbridge_Deck_Mesh bounds (8.40 x 0.86 x 12.12 in Unity -> Blender X=8.4, Y=12.0, Z=0.56)
    W = 8.40
    L = 12.00
    T = 0.56

    bm = bmesh.new()
    # 0 = Mat_Ch2_WinterWood main door panel slab (split cleanly into 4 warm wood planks with tiny bevel seams)
    add_box(bm, (0.0, 0.0, 0.0), (W - 0.70, L - 0.08, T), mat_idx=0)

    # 1 = Mat_Ch2_DarkBranch sturdy side stile frames (DoorFrame_L & DoorFrame_R)
    for sx in (-W * 0.465, W * 0.465):
        add_box(bm, (sx, 0.0, 0.0), (0.68, L + 0.12, T * 1.42), mat_idx=1)

    # 2 = Mat_Ch2_IndigoCliff upper & lower crossbars protruding cleanly on BOTH +Z and -Z faces (DoorCross_Top & Bot)
    for sy in (-L * 0.325, L * 0.325):
        add_box(bm, (0.0, sy, 0.0), (W + 0.10, 0.66, T * 1.46), mat_idx=2)

    # 3 = Mat_Ch2_CoralCyan center diamond crest protruding cleanly on BOTH top (+Z) and bottom (-Z) faces
    add_box(bm, (0.0, 0.0, 0.0), (2.45, 2.45, T * 1.54), mat_idx=3, rot_euler=(0.0, 0.0, math.radians(45.0)))

    mesh = bpy.data.meshes.new("Ch2_FrostDrawbridge_Deck_Mesh")
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("Ch2_FrostDrawbridge_Deck_Mesh", mesh)
    col.objects.link(obj)
    obj.data.materials.append(mat_wood)
    obj.data.materials.append(mat_dark)
    obj.data.materials.append(mat_indigo)
    obj.data.materials.append(mat_cyan)
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)

    col_docks = bpy.data.collections.new("01_WoodenDocks_NoRail")
    col_bridge = bpy.data.collections.new("02_Drawbridge_DoorPanel")
    bpy.context.scene.collection.children.link(col_docks)
    bpy.context.scene.collection.children.link(col_bridge)

    docks = append_docks_from_kit()
    for i, d in enumerate(docks):
        col_docks.objects.link(d)
        # Re-center geometry around origin in preview without breaking export pivot?
        # Wait: keep original object-space coordinates untouched so Unity replacement keeps user dock transforms 1:1!
        strip_handrails_from_dock(d)

    bridge_obj = build_doorpanel_style_drawbridge(col_bridge)
    # Place bridge cleanly beside dock top in blend? Wait: keep bridge_obj at (0,0,0) in its own collection!
    # Notice wooden docks in ch2_snow_valley_kit sit at Z=31..33 in local coords so pillars extend down from +31 to 0!
    # Wait: let's NOT move dock vertices — keep exact original dock origin so swapping in Unity changes ZERO positions!

    world = bpy.data.worlds.new("PreviewWorld")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.16, 0.18, 0.24, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    key = bpy.data.objects.new("KeySun", bpy.data.lights.new("KeySun", type="SUN"))
    key.data.energy = 2.8
    bpy.context.scene.collection.objects.link(key)
    key.rotation_euler = (math.radians(52), math.radians(15), math.radians(-30))

    fill = bpy.data.objects.new("FillSun", bpy.data.lights.new("FillSun", type="SUN"))
    fill.data.energy = 1.0
    bpy.context.scene.collection.objects.link(fill)
    fill.rotation_euler = (math.radians(-40), math.radians(10), math.radians(145))

    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"

    os.makedirs(os.path.dirname(BLEND_OUT), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
    print("Saved .blend:", BLEND_OUT)

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 900

    cam = bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam"))
    bpy.context.scene.collection.objects.link(cam)
    scene.camera = cam

    def look_at(loc, target):
        cam.location = Vector(loc)
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()

    # Render 1: DoorPanel-style Ch2_FrostDrawbridge_Deck_Mesh (hide docks temporarily)
    for d in docks:
        d.hide_render = True
    bridge_obj.hide_render = False
    look_at((8.5, -13.5, 11.0), (0.0, 0.0, 0.0))
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "ch2_drawbridge_doorpanel_blender.png")
    bpy.ops.render.render(write_still=True)

    # Render 2: Dock_01 + Dock_02 without handrails (hide bridge temporarily)
    bridge_obj.hide_render = True
    for d in docks:
        d.hide_render = False
    # Frame WoodenDock_01 & 02 at their deck height Z~31.5
    if len(docks) >= 1:
        docks[0].location = (0, 0, 0)
    if len(docks) >= 2:
        docks[1].location = (0, 20, 0)  # temporary only in render view; NOT saved back!
    look_at((18.0, -14.0, 44.0), (0.0, 6.0, 31.0))
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "ch2_woodendocks_norail_blender.png")
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
