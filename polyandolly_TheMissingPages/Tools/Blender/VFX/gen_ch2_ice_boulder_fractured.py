"""
Generate pre-fractured 3D Voronoi ice shards for Ch2_CrackedIceBoulder in Blender 4.5.
Produces Tools/Blender/VFX/Ch2_CrackedIceBoulder_Fractured.blend for user live preview & approval
before exporting FBX to Assets/.

Usage:
    F:\blender\4.5\blender.exe --background --python Tools/Blender/VFX/gen_ch2_ice_boulder_fractured.py
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
SRC_FBX = os.path.join(PROJECT_ROOT, "Assets", "TearawaySnowKit", "Models", "Props", "Ch2_CrackedIceBoulder.fbx")
OUT_BLEND = os.path.join(PROJECT_ROOT, "Tools", "Blender", "VFX", "Ch2_CrackedIceBoulder_Fractured.blend")

MAT_COLORS = {
    "Mat_Ch2_IceCyan": ((0.35, 0.85, 0.96, 1.0), 0.18, (0.20, 0.72, 0.90)),
    "Mat_Ch2_SnowWhite": ((0.95, 0.97, 1.00, 1.0), 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_IndigoCliff": ((0.18, 0.22, 0.42, 1.0), 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_ChevronGold": ((1.00, 0.76, 0.16, 1.0), 0.65, (1.00, 0.65, 0.10)),
}


def setup_material_visuals():
    for mat_name, (base_col, emit_strength, emit_col) in MAT_COLORS.items():
        mat = bpy.data.materials.get(mat_name)
        if mat is None:
            mat = bpy.data.materials.new(name=mat_name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = base_col
            if "Roughness" in bsdf.inputs:
                bsdf.inputs["Roughness"].default_value = 0.28 if "Ice" in mat_name else 0.65
            if "Emission Color" in bsdf.inputs:
                bsdf.inputs["Emission Color"].default_value = (*emit_col, 1.0)
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = emit_strength


def build_voronoi_seeds():
    """Create 18 jagged faceted seeds across the boulder (denser around the central glowing X-crack)."""
    rng = random.Random(202612)
    bands_x = [-4.0, -2.85, -1.75, -0.75, 0.0, 0.75, 1.75, 2.85, 4.0]
    seeds = []
    for ix, sx in enumerate(bands_x):
        tier_pairs = [(0.55, 2.55), (1.10, 2.95)] if ix % 2 == 0 else [(0.95, 2.15), (0.65, 2.80)]
        z_low, z_high = tier_pairs[0]
        for row_z in (z_low, z_high):
            jx = sx + rng.uniform(-0.36, 0.36)
            jy = rng.uniform(-0.55, 0.55)
            jz = row_z + rng.uniform(-0.38, 0.38)
            seeds.append(Vector((jx, jy, jz)))
    return seeds


def extract_loose_world_bmeshes(src_mesh_obj):
    """Split source FBX mesh into individual clean convex sub-parts in world coordinates."""
    for o in bpy.data.objects:
        o.select_set(False)
    src_mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = src_mesh_obj
    bpy.ops.mesh.separate(type="LOOSE")

    parts = [o for o in bpy.context.selected_objects if o.type == "MESH"]
    world_bms = []
    for p in parts:
        bm = bmesh.new()
        bm.from_mesh(p.data)
        bmesh.ops.transform(bm, matrix=p.matrix_world, verts=bm.verts)
        bm.normal_update()
        world_bms.append(bm)
    return parts, world_bms


def clip_bmesh_to_voronoi_cell(src_bm, seeds, cell_idx, inner_mat_idx):
    """Clip a copy of src_bm against all half-space planes of Voronoi cell cell_idx."""
    bm = src_bm.copy()
    si = seeds[cell_idx]

    for j, sj in enumerate(seeds):
        if j == cell_idx:
            continue
        mid = (si + sj) * 0.5
        normal = sj - si
        if normal.length_squared < 1e-8:
            continue
        normal.normalize()

        # Quick AABB reject if all verts already lie strictly on the kept (inner) side
        if all((v.co - mid).dot(normal) <= 1e-5 for v in bm.verts):
            continue
        # Quick reject if all verts lie strictly outside
        if all((v.co - mid).dot(normal) >= -1e-5 for v in bm.verts):
            bm.free()
            return None

        old_faces = set(bm.faces)
        geom = list(bm.verts) + list(bm.edges) + list(bm.faces)
        bmesh.ops.bisect_plane(
            bm,
            geom=geom,
            dist=1e-5,
            plane_co=mid,
            plane_no=normal,
            clear_outer=True,
            clear_inner=False,
        )

        # Fill open cut loops produced by bisect
        open_edges = [e for e in bm.edges if e.is_boundary]
        if open_edges:
            res_fill = bmesh.ops.holes_fill(bm, edges=open_edges, sides=0)
            for f in res_fill.get("faces", []):
                f.material_index = inner_mat_idx

        for f in bm.faces:
            if f not in old_faces and f.material_index < 0:
                f.material_index = inner_mat_idx

        if len(bm.verts) < 4 or len(bm.faces) < 4:
            bm.free()
            return None

    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    if len(bm.verts) < 4 or len(bm.faces) < 4:
        bm.free()
        return None
    bm.normal_update()
    return bm


def configure_viewport_and_camera():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"

    if scene.world is None:
        scene.world = bpy.data.worlds.new("FracturePreviewWorld")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg is not None:
        bg.inputs["Color"].default_value = (0.12, 0.16, 0.26, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    if not bpy.data.lights:
        light_data = bpy.data.lights.new(name="SunKey", type="SUN")
        light_data.energy = 2.8
        light_obj = bpy.data.objects.new(name="SunKey", object_data=light_data)
        light_obj.rotation_euler = (math.radians(48), math.radians(18), math.radians(-30))
        scene.collection.objects.link(light_obj)

    cam_data = bpy.data.cameras.new(name="PreviewCam")
    cam_data.lens = 35.0
    cam_obj = bpy.data.objects.new(name="PreviewCam", object_data=cam_data)
    cam_obj.location = (0.0, -21.5, 6.2)
    direction = Vector((0.0, 0.0, 4.3)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        space.overlay.show_wireframes = True
                        space.overlay.wireframe_threshold = 0.8


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC_FBX)
    setup_material_visuals()

    src_mesh_obj = next((o for o in bpy.data.objects if o.type == "MESH"), None)
    if src_mesh_obj is None:
        raise RuntimeError(f"No mesh found in {SRC_FBX}")

    mat_slots = [bpy.data.materials.get(name) for name in MAT_COLORS.keys()]
    loose_objs, loose_bms = extract_loose_world_bmeshes(src_mesh_obj)

    # Clean temporary imported objects so only our organized collections remain
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)

    col_export = bpy.data.collections.new("Ch2_CrackedIceBoulder_Fractured")
    col_preview = bpy.data.collections.new("Preview_Fracture_Exploded")
    bpy.context.scene.collection.children.link(col_export)
    bpy.context.scene.collection.children.link(col_preview)

    root_empty = bpy.data.objects.new("Ch2_CrackedIceBoulder_Fractured", None)
    root_empty.empty_display_type = "PLAIN_AXES"
    col_export.objects.link(root_empty)

    preview_empty = bpy.data.objects.new("Preview_Fracture_Exploded_Root", None)
    preview_empty.location = (0.0, 0.0, 4.8)
    preview_empty.empty_display_type = "PLAIN_AXES"
    col_preview.objects.link(preview_empty)

    seeds = build_voronoi_seeds()
    boulder_center = Vector((0.0, 0.0, 1.7))
    shard_count = 0

    for idx, seed in enumerate(seeds):
        merged_bm = bmesh.new()
        # Center shards reveal glowing amber-gold fracture cores; outer shards gleam ice-cyan
        inner_mat_idx = 3 if abs(seed.x) < 1.85 else 0

        for src_bm in loose_bms:
            clipped = clip_bmesh_to_voronoi_cell(src_bm, seeds, idx, inner_mat_idx)
            if clipped is None:
                continue
            tmp_mesh = bpy.data.meshes.new("_tmp_clip")
            clipped.to_mesh(tmp_mesh)
            merged_bm.from_mesh(tmp_mesh)
            bpy.data.meshes.remove(tmp_mesh)
            clipped.free()

        if len(merged_bm.verts) < 4 or len(merged_bm.faces) < 4:
            merged_bm.free()
            continue

        com = sum((v.co for v in merged_bm.verts), Vector((0.0, 0.0, 0.0))) / len(merged_bm.verts)
        for v in merged_bm.verts:
            v.co -= com
        for f in merged_bm.faces:
            f.smooth = False
        merged_bm.normal_update()

        shard_name = f"Ch2_CrackedIceBoulder_Shard_{shard_count:02d}"
        mesh = bpy.data.meshes.new(f"{shard_name}_Mesh")
        merged_bm.to_mesh(mesh)
        merged_bm.free()
        for m in mat_slots:
            mesh.materials.append(m)

        shard_obj = bpy.data.objects.new(shard_name, mesh)
        shard_obj.parent = root_empty
        shard_obj.location = com
        col_export.objects.link(shard_obj)

        # Duplicate into exploded preview above so user can visually inspect all cut faces
        prev_obj = bpy.data.objects.new(f"{shard_name}_Exploded", mesh)
        prev_obj.parent = preview_empty
        offset = com - boulder_center
        prev_obj.location = com + offset * 0.42
        col_preview.objects.link(prev_obj)

        shard_count += 1

    for bm in loose_bms:
        bm.free()

    configure_viewport_and_camera()

    os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[gen_ch2_ice_boulder_fractured] Saved {shard_count} Voronoi shards -> {OUT_BLEND}")


if __name__ == "__main__":
    main()
