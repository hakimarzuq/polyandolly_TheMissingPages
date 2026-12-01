"""
Poly & Olly: The Missing Pages — Blender 4.5 Papercraft 3D VFX Mesh Kit Generator
=================================================================================
Builds 8 stylized, low-poly 3D VFX meshes inspired by Tearaway, Super Mario,
Biped, It Takes Two, and Donkey Kong Bananza into:
    Tools/Blender/VFX/VFX_Papercraft_Meshes.blend

Meshes created (each normalized around ~1.0m, UV-unwrapped, clean pivot):
  1. VFX_Mesh_OrigamiTriangle  - Creased folded-paper triangle confetti/shard
  2. VFX_Mesh_PaperStrip       - Curved S-wave confetti ribbon strip
  3. VFX_Mesh_CrumpledPaper    - Faceted crumpled kraft chunk (DK Bananza debris)
  4. VFX_Mesh_SparkleStar4     - Chunky 3D 4-point paper star (Mario/Biped pop)
  5. VFX_Mesh_ShockRingJagged  - Radial shockwave ring with polar UVs (u=angle, v=radius)
  6. VFX_Mesh_CartoonPuff      - Faceted papercraft cloud puff (footsteps/jump/skid)
  7. VFX_Mesh_ImpactSpikeCrown - 8-wedge radial slam impact crown
  8. VFX_Mesh_WaterSplashCrown - Stylized origami water splash crown

APPROVAL GATE (.agents/rules/blender-approval-gate.md):
  - Saves ONLY Tools/Blender/VFX/VFX_Papercraft_Meshes.blend (+ preview render).
  - NEVER exports .fbx to Assets/ until the user inspects the .blend and approves.
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "VFX", "VFX_Papercraft_Meshes.blend")
PREVIEW_PATH = os.path.join(
    r"C:\Users\kurai\.gemini\antigravity\brain\2a9dd26e-9974-48ca-b0c4-8231d80a455b",
    "vfx_papercraft_meshes_preview.png",
)


def srgb_hex(hex_str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def make_paper_mat(name, hex_color, roughness=0.78, emission_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    col = srgb_hex(hex_color)
    bsdf.inputs["Base Color"].default_value = col
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.25
    if emission_strength > 0.0 and "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = col
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def finalize_mesh(name, bm, mat, col, location, flat_shade=True):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()

    if flat_shade:
        mesh.polygons.foreach_set("use_smooth", [False] * len(mesh.polygons))
    else:
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    mesh.update()

    obj = bpy.data.objects.new(name, mesh)
    obj.location = Vector(location)
    if mat is not None:
        obj.data.materials.append(mat)
    col.objects.link(obj)
    return obj


def build_origami_triangle(col, mat, loc):
    """Creased double-faceted origami triangle confetti."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    v_top = bm.verts.new((0.0, 0.52, 0.0))
    v_bl = bm.verts.new((-0.46, -0.36, 0.06))
    v_br = bm.verts.new((0.46, -0.36, 0.06))
    v_mid = bm.verts.new((0.0, -0.08, -0.10))  # center origami crease!

    f1 = bm.faces.new((v_top, v_bl, v_mid))
    f2 = bm.faces.new((v_top, v_mid, v_br))
    f3 = bm.faces.new((v_mid, v_bl, v_br))

    # Add subtle thickness via solidify-like duplicate? Keep single-sided lightweight for double-sided particle shader,
    # or thin 0.02m prism so it reads cleanly in Blender & standard lit Unity shaders too!
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.025)

    for face in bm.faces:
        for loop in face.loops:
            co = loop.vert.co
            loop[uv_layer].uv = (co.x + 0.5, co.y + 0.5)

    return finalize_mesh("VFX_Mesh_OrigamiTriangle", bm, mat, col, loc, flat_shade=True)


def build_paper_strip(col, mat, loc):
    """Curved S-wave Tearaway confetti ribbon strip."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    segs = 8
    length = 1.0
    half_w = 0.16
    rows = []
    for i in range(segs + 1):
        t = i / segs
        y = (t - 0.5) * length
        z = math.sin(t * math.pi * 2.0) * 0.11
        twist = (t - 0.5) * 0.45
        cx = math.cos(twist) * half_w
        cz = math.sin(twist) * half_w
        vL = bm.verts.new((-cx, y, z - cz))
        vR = bm.verts.new((cx, y, z + cz))
        rows.append((vL, vR, t))

    for i in range(segs):
        vL0, vR0, t0 = rows[i]
        vL1, vR1, t1 = rows[i + 1]
        f = bm.faces.new((vL0, vR0, vR1, vL1))
        uvs = [(0.0, t0), (1.0, t0), (1.0, t1), (0.0, t1)]
        for loop, uv in zip(f.loops, uvs):
            loop[uv_layer].uv = uv

    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.018)
    return finalize_mesh("VFX_Mesh_PaperStrip", bm, mat, col, loc, flat_shade=True)


def build_crumpled_paper(col, mat, loc):
    """Faceted crumpled kraft debris chunk (DK Bananza / Tearaway impact chunks)."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.45)
    rng = random.Random(42)
    for v in bm.verts:
        # Sharp origami-like faceted displacement
        jitter = 0.72 + rng.random() * 0.48
        v.co *= jitter
        v.co.z *= 0.82
    bmesh.ops.triangulate(bm, faces=bm.faces)
    uv_layer = bm.loops.layers.uv.new("UVMap")
    for face in bm.faces:
        for loop in face.loops:
            co = loop.vert.co
            loop[uv_layer].uv = (co.x + 0.5, co.y + 0.5)
    return finalize_mesh("VFX_Mesh_CrumpledPaper", bm, mat, col, loc, flat_shade=True)


def build_sparkle_star4(col, mat, loc):
    """Chunky 3D 4-point Mario/Biped sparkle star."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    v_front = bm.verts.new((0.0, 0.0, 0.16))
    v_back = bm.verts.new((0.0, 0.0, -0.16))

    ring = []
    outer_r = 0.52
    inner_r = 0.17
    for i in range(8):
        ang = i * (math.pi / 4.0)
        r = outer_r if i % 2 == 0 else inner_r
        ring.append(bm.verts.new((math.cos(ang) * r, math.sin(ang) * r, 0.0)))

    for i in range(8):
        v1 = ring[i]
        v2 = ring[(i + 1) % 8]
        bm.faces.new((v_front, v1, v2))
        bm.faces.new((v_back, v2, v1))

    for face in bm.faces:
        for loop in face.loops:
            co = loop.vert.co
            loop[uv_layer].uv = (co.x + 0.5, co.y + 0.5)

    return finalize_mesh("VFX_Mesh_SparkleStar4", bm, mat, col, loc, flat_shade=True)


def build_shock_ring_jagged(col, mat, loc):
    """Stylized origami radial shockwave ring with polar UVs (u=angle, v=radius)."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    segs = 24
    r_inner = 0.58
    r_outer = 1.00
    inner_verts = []
    outer_verts = []

    for i in range(segs):
        t = i / segs
        ang = t * math.pi * 2.0
        # Slight alternating jagged paper edge
        jag = 1.0 + (0.09 if i % 2 == 0 else -0.05)
        lift = 0.06 if i % 2 == 0 else 0.0
        inner_verts.append(bm.verts.new((math.cos(ang) * r_inner, math.sin(ang) * r_inner, 0.02)))
        outer_verts.append(bm.verts.new((math.cos(ang) * r_outer * jag, math.sin(ang) * r_outer * jag, lift)))

    for i in range(segs):
        ni = (i + 1) % segs
        u0 = i / segs
        u1 = (i + 1) / segs
        f = bm.faces.new((inner_verts[i], outer_verts[i], outer_verts[ni], inner_verts[ni]))
        uvs = [(u0, 0.0), (u0, 1.0), (u1, 1.0), (u1, 0.0)]
        for loop, uv in zip(f.loops, uvs):
            loop[uv_layer].uv = uv

    return finalize_mesh("VFX_Mesh_ShockRingJagged", bm, mat, col, loc, flat_shade=True)


def build_cartoon_puff(col, mat, loc):
    """Faceted Tearaway/Mario papercraft smoke puff (clustered low-poly puffs)."""
    bm = bmesh.new()
    lobes = [
        ((0.0, 0.0, 0.05), 0.36),
        ((0.26, 0.06, -0.04), 0.25),
        ((-0.24, 0.10, -0.03), 0.24),
        ((0.04, -0.22, -0.05), 0.23),
        ((-0.05, 0.22, 0.02), 0.22),
    ]
    for center, rad in lobes:
        ret = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=rad)
        bmesh.ops.translate(bm, verts=ret["verts"], vec=Vector(center))

    uv_layer = bm.loops.layers.uv.new("UVMap")
    for face in bm.faces:
        for loop in face.loops:
            co = loop.vert.co
            loop[uv_layer].uv = (co.x + 0.5, co.y + 0.5)

    return finalize_mesh("VFX_Mesh_CartoonPuff", bm, mat, col, loc, flat_shade=True)


def build_impact_spike_crown(col, mat, loc):
    """DK Bananza / It Takes Two 8-wedge radial slam impact spike crown."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    spikes = 8
    for i in range(spikes):
        ang = (i / spikes) * math.pi * 2.0
        tilt = -0.58 if i % 2 == 0 else -0.80  # flare OUTWARD radially from impact center!
        h = 0.78 if i % 2 == 0 else 0.55
        w = 0.16

        ret = bmesh.ops.create_cone(
            bm,
            cap_ends=True,
            cap_tris=False,
            segments=4,
            radius1=w,
            radius2=0.015,
            depth=h,
        )
        verts = ret["verts"]
        # Shift base to Z=0, tilt outward, move onto ring radius 0.38
        bmesh.ops.translate(bm, verts=verts, vec=Vector((0.0, 0.0, h * 0.5)))
        bmesh.ops.rotate(bm, verts=verts, cent=Vector((0, 0, 0)), matrix=Euler((tilt, 0.0, 0.0), "XYZ").to_matrix())
        bmesh.ops.translate(bm, verts=verts, vec=Vector((0.0, 0.36, 0.0)))
        bmesh.ops.rotate(bm, verts=verts, cent=Vector((0, 0, 0)), matrix=Euler((0.0, 0.0, ang), "XYZ").to_matrix())

    for face in bm.faces:
        for loop in face.loops:
            co = loop.vert.co
            loop[uv_layer].uv = (co.x * 0.5 + 0.5, co.z)

    return finalize_mesh("VFX_Mesh_ImpactSpikeCrown", bm, mat, col, loc, flat_shade=True)


def build_water_splash_crown(col, mat, loc):
    """Stylized papercraft water splash crown (10 curved wave petals)."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    petals = 10
    for i in range(petals):
        ang = (i / petals) * math.pi * 2.0
        height = 0.65 if i % 2 == 0 else 0.45
        r_base = 0.34
        r_mid = 0.52
        r_tip = 0.72
        w_base = 0.16
        w_mid = 0.13
        w_tip = 0.03

        def pt(r, w, z):
            ca, sa = math.cos(ang), math.sin(ang)
            px, py = -sa * w, ca * w
            return bm.verts.new((ca * r + px, sa * r + py, z))

        bL, bR = pt(r_base, -w_base, 0.0), pt(r_base, w_base, 0.0)
        mL, mR = pt(r_mid, -w_mid, height * 0.72), pt(r_mid, w_mid, height * 0.72)
        tL, tR = pt(r_tip, -w_tip, height), pt(r_tip, w_tip, height)

        f1 = bm.faces.new((bL, bR, mR, mL))
        f2 = bm.faces.new((mL, mR, tR, tL))
        for loop, uv in zip(f1.loops, [(0, 0), (1, 0), (1, 0.6), (0, 0.6)]):
            loop[uv_layer].uv = uv
        for loop, uv in zip(f2.loops, [(0, 0.6), (1, 0.6), (1, 1), (0, 1)]):
            loop[uv_layer].uv = uv

    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.025)
    return finalize_mesh("VFX_Mesh_WaterSplashCrown", bm, mat, col, loc, flat_shade=True)


def setup_studio_and_viewport(scene):
    # Ground matte kraft presentation pad (inside separate Showcase_Stage collection so exporter can pick VFX_Meshes only)
    stage_col = bpy.data.collections.new("Showcase_Stage")
    scene.collection.children.link(stage_col)

    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=6.5)
    mat_floor = make_paper_mat("Mat_Showcase_KraftMat", "#D8C29D", roughness=0.92)
    floor_obj = finalize_mesh("Showcase_Floor_DO_NOT_EXPORT", bm, mat_floor, stage_col, (0.0, 0.0, -0.55))

    # Warm sun + soft fill
    sun_data = bpy.data.lights.new("Key_Sun", type="SUN")
    sun_data.energy = 3.2
    sun_obj = bpy.data.objects.new("Key_Sun", sun_data)
    sun_obj.rotation_euler = Euler((math.radians(48), math.radians(15), math.radians(-35)), "XYZ")
    stage_col.objects.link(sun_obj)

    fill_data = bpy.data.lights.new("Fill_Area", type="AREA")
    fill_data.energy = 140.0
    fill_data.size = 6.0
    fill_data.color = (0.85, 0.93, 1.0)
    fill_obj = bpy.data.objects.new("Fill_Area", fill_data)
    fill_obj.location = Vector((-4.5, -3.5, 4.2))
    fill_obj.rotation_euler = Euler((math.radians(55), 0.0, math.radians(-50)), "XYZ")
    stage_col.objects.link(fill_obj)

    # World soft sky
    world = bpy.data.worlds.new("VFX_Studio_World")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = srgb_hex("#232A38")
    bg.inputs["Strength"].default_value = 0.85
    scene.world = world

    # Camera framed comfortably around the full 2x4 grid of VFX meshes
    cam_data = bpy.data.cameras.new("Showcase_Camera")
    cam_data.lens = 38.0
    cam_obj = bpy.data.objects.new("Showcase_Camera", cam_data)
    cam_obj.location = Vector((0.0, -9.0, 5.2))
    direction = Vector((0.0, 0.0, 0.1)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    stage_col.objects.link(cam_obj)
    scene.camera = cam_obj

    # Set VIEW_3D shading to MATERIAL so when the user opens the .blend it looks great immediately
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        space.shading.use_scene_lights = True
                        space.shading.use_scene_world = False


def main():
    bpy.ops.wm.read_factory_settings(use_empty=False)
    # Remove default Cube, Light, Camera cleanly while keeping default UI screens for VIEW_3D MATERIAL setup
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(bpy.data.collections):
        bpy.data.collections.remove(col)

    scene = bpy.context.scene
    vfx_col = bpy.data.collections.new("VFX_Papercraft_Meshes")
    scene.collection.children.link(vfx_col)

    # Materials (Tearaway vibrant craft palette)
    mat_coral = make_paper_mat("Mat_VFX_Paper_Coral", "#FF5C6C", roughness=0.72)
    mat_teal = make_paper_mat("Mat_VFX_Paper_Teal", "#2DD4BF", roughness=0.72)
    mat_kraft = make_paper_mat("Mat_VFX_Paper_Kraft", "#C9935B", roughness=0.88)
    mat_gold = make_paper_mat("Mat_VFX_Paper_GoldStar", "#FFD43B", roughness=0.45, emission_strength=0.35)
    mat_ring = make_paper_mat("Mat_VFX_ShockRing_Cyan", "#4DE8FF", roughness=0.35, emission_strength=0.65)
    mat_puff = make_paper_mat("Mat_VFX_CartoonPuff_Cream", "#FFF8EC", roughness=0.85)
    mat_slam = make_paper_mat("Mat_VFX_SlamCrown_Orange", "#FF8A2B", roughness=0.60, emission_strength=0.25)
    mat_water = make_paper_mat("Mat_VFX_WaterSplash_Azure", "#38BDF8", roughness=0.40, emission_strength=0.20)

    # 2 rows x 4 columns clean showcase grid (spacing 2.0m)
    build_origami_triangle(vfx_col, mat_coral, (-3.0, 1.0, 0.35))
    build_paper_strip(vfx_col, mat_teal, (-1.0, 1.0, 0.35))
    build_crumpled_paper(vfx_col, mat_kraft, (1.0, 1.0, 0.35))
    build_sparkle_star4(vfx_col, mat_gold, (3.0, 1.0, 0.35))

    build_shock_ring_jagged(vfx_col, mat_ring, (-3.0, -1.0, 0.0))
    build_cartoon_puff(vfx_col, mat_puff, (-1.0, -1.0, 0.30))
    build_impact_spike_crown(vfx_col, mat_slam, (1.0, -1.0, -0.15))
    build_water_splash_crown(vfx_col, mat_water, (3.0, -1.0, -0.15))

    setup_studio_and_viewport(scene)

    # Save .blend (ONLY .blend — NO FBX export until user approval!)
    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[VFX_Kit] Saved Blender file: {BLEND_PATH}")

    # Render fast workbench/EEVEE preview PNG to artifact dir so user can preview immediately
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.filepath = PREVIEW_PATH
    bpy.ops.render.render(write_still=True)
    print(f"[VFX_Kit] Rendered preview: {PREVIEW_PATH}")


if __name__ == "__main__":
    main()
