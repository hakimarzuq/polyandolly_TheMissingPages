"""Convert Blender 5.2 ch2_snow_valley_kit.blend into clean native Blender 4.5.1 LTS
and split the 7 monolithic environment zones into individually editable sub-objects
with centered bottom pivots (origin = AABB center XY, min Z).

Usage:
    F:\blender\4.5\blender.exe --background --python Tools\Blender\convert_and_split_ch2_kit_v45.py
"""

import math
import os
import shutil
import bpy
import bmesh
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
SRC_BLEND = os.path.join(SCRIPT_DIR, "ch2_snow_valley_kit.blend")
BACKUP_BLEND = os.path.join(SCRIPT_DIR, "ch2_snow_valley_kit_v52_backup.blend")
OUT_BLEND = os.path.join(SCRIPT_DIR, "ch2_snow_valley_kit.blend")

ZONE_NAMES = [
    "Ch2_Zona0_SnowLanding",
    "Ch2_Adventure1_WindingPeninsula",
    "Ch2_IceCavern_GoaEs",
    "Ch2_IceCavern_Coaster1",
    "Ch2_Adventure2_WindingRapids",
    "Ch2_Adventure3_WindingCliffs",
    "Ch2_Adventure4_WindingDelta",
]

# Spatial AABB merge margin (meters) & clean prefix per mesh category
SPLIT_RULES = {
    "_SnowDeck":           ("SnowDeck",       0.20),
    "_FlankingRockWedges": ("RockWedge",      0.45),
    "_SnowBlanket":        ("SnowBlanket",    0.15),
    "_WoodenDocks":        ("WoodenDock",     1.35),
    "_FoldedSnowFlaps":    ("FoldedSnowFlap", 0.15),
    "_MossAndReeds":       ("MossPatch",      0.55),
    "_IcePatches":         ("IcePatch",       0.15),
    "_Walls":              ("CavernWall",     0.20),
    "_Ceiling":            ("CavernCeiling",  0.20),
}


def find_loose_islands_bmesh(src_bm):
    """Return list of (vert_indices_set, face_indices_set, aabb_min, aabb_max) for each connected component."""
    visited_v = set()
    islands = []
    for start_v in src_bm.verts:
        if start_v.index in visited_v:
            continue
        comp_v = set()
        comp_f = set()
        stack = [start_v]
        min_co = Vector((1e9, 1e9, 1e9))
        max_co = Vector((-1e9, -1e9, -1e9))
        while stack:
            v = stack.pop()
            if v.index in visited_v:
                continue
            visited_v.add(v.index)
            comp_v.add(v.index)
            co = v.co
            if co.x < min_co.x: min_co.x = co.x
            if co.y < min_co.y: min_co.y = co.y
            if co.z < min_co.z: min_co.z = co.z
            if co.x > max_co.x: max_co.x = co.x
            if co.y > max_co.y: max_co.y = co.y
            if co.z > max_co.z: max_co.z = co.z
            for f in v.link_faces:
                comp_f.add(f.index)
            for e in v.link_edges:
                ov = e.other_vert(v)
                if ov.index not in visited_v:
                    stack.append(ov)
        if comp_f:
            islands.append((comp_v, comp_f, min_co, max_co))
    return islands


def aabb_within_margin(a_min, a_max, b_min, b_max, margin):
    return (
        a_min.x - margin <= b_max.x and a_max.x + margin >= b_min.x
        and a_min.y - margin <= b_max.y and a_max.y + margin >= b_min.y
        and a_min.z - margin <= b_max.z and a_max.z + margin >= b_min.z
    )


def cluster_islands(islands, margin):
    """Group loose islands whose AABBs are within `margin` meters using union-find / BFS."""
    n = len(islands)
    if n <= 1:
        return [list(range(n))] if n == 1 else []

    visited = [False] * n
    clusters = []
    for i in range(n):
        if visited[i]:
            continue
        cluster = []
        queue = [i]
        visited[i] = True
        while queue:
            cur = queue.pop()
            cluster.append(cur)
            _, _, cmin, cmax = islands[cur]
            for j in range(n):
                if visited[j]:
                    continue
                _, _, jmin, jmax = islands[j]
                if aabb_within_margin(cmin, cmax, jmin, jmax, margin):
                    visited[j] = True
                    queue.append(j)
        clusters.append(cluster)
    return clusters


def split_object_into_clusters(obj, prefix, margin, target_col):
    """Split `obj` into spatial clusters, re-centering each cluster's origin to (bbox center XY, min Z)."""
    src_mesh = obj.data
    src_mats = list(src_mesh.materials)
    bm = bmesh.new()
    bm.from_mesh(src_mesh)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()

    # Apply object's world matrix so coordinates are accurate relative to parent/world
    world_mat = obj.matrix_world.copy()
    if world_mat != world_mat.Identity(4):
        bmesh.ops.transform(bm, matrix=world_mat, verts=bm.verts)

    islands = find_loose_islands_bmesh(bm)
    clusters = cluster_islands(islands, margin)
    if not clusters:
        bm.free()
        return []

    # Sort clusters deterministically along Y (progress forward), then X
    def _cluster_sort_key(cl):
        mn_x = min(islands[k][2].x for k in cl)
        mn_y = min(islands[k][2].y for k in cl)
        return (round(mn_y, 2), round(mn_x, 2))
    clusters.sort(key=_cluster_sort_key)

    parent_obj = obj.parent
    parent_inv = parent_obj.matrix_world.inverted() if parent_obj is not None else world_mat.Identity(4)

    created = []
    for idx, cl in enumerate(clusters):
        face_set = set()
        used_mats = []
        mat_remap = {}
        min_co = Vector((1e9, 1e9, 1e9))
        max_co = Vector((-1e9, -1e9, -1e9))

        for k in cl:
            face_set.update(islands[k][1])
            mn, mx = islands[k][2], islands[k][3]
            min_co.x = min(min_co.x, mn.x)
            min_co.y = min(min_co.y, mn.y)
            min_co.z = min(min_co.z, mn.z)
            max_co.x = max(max_co.x, mx.x)
            max_co.y = max(max_co.y, mx.y)
            max_co.z = max(max_co.z, mx.z)

        pivot_world = Vector((0.5 * (min_co.x + max_co.x), 0.5 * (min_co.y + max_co.y), min_co.z))

        sub_bm = bmesh.new()
        vert_map = {}
        for f_idx in face_set:
            sf = bm.faces[f_idx]
            new_verts = []
            for sv in sf.verts:
                nv = vert_map.get(sv.index)
                if nv is None:
                    nv = sub_bm.verts.new(sv.co - pivot_world)
                    vert_map[sv.index] = nv
                new_verts.append(nv)
            nf = sub_bm.faces.new(new_verts)
            m_idx = sf.material_index
            if m_idx not in mat_remap and 0 <= m_idx < len(src_mats):
                mat_remap[m_idx] = len(used_mats)
                used_mats.append(src_mats[m_idx])
            nf.material_index = mat_remap.get(m_idx, 0)
            nf.smooth = sf.smooth

        sub_bm.normal_update()
        part_name = f"{parent_obj.name}_{prefix}_{idx + 1:02d}" if parent_obj else f"{obj.name}_{idx + 1:02d}"
        sub_mesh = bpy.data.meshes.new(part_name)
        sub_bm.to_mesh(sub_mesh)
        sub_bm.free()

        for m in used_mats:
            sub_mesh.materials.append(m)
        for p in sub_mesh.polygons:
            p.use_smooth = False

        sub_obj = bpy.data.objects.new(part_name, sub_mesh)
        target_col.objects.link(sub_obj)
        if parent_obj is not None:
            sub_obj.parent = parent_obj
            sub_obj.location = parent_inv @ pivot_world
        else:
            sub_obj.location = pivot_world
        created.append(sub_obj)

    bm.free()
    return created


def find_collection_for_obj(obj):
    for col in bpy.data.collections:
        if obj.name in col.objects:
            return col
    return bpy.context.scene.collection


def setup_clean_v45_lighting():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"

    if scene.world is None:
        world = bpy.data.worlds.new("Ch2SnowValleyWorld")
        scene.world = world
    else:
        world = scene.world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg is not None:
        bg.inputs["Color"].default_value = (0.48, 0.48, 0.68, 1.0)
        bg.inputs["Strength"].default_value = 0.75

    # Position preview camera near Adv2_WindingRapids (Z=1200..1350) so user sees modular docks & decks immediately
    cam = bpy.data.objects.get("PreviewCam")
    if cam is not None and cam.type == "CAMERA":
        cam.data.clip_start = 0.5
        cam.data.clip_end = 4500.0
        cam.location = (-26.0, 1215.0, 26.0)
        target = Vector((28.0, 1285.0, 3.0))
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.camera = cam

    # Clean workspace shading & clip range for all 3D Viewports in factory Blender 4.5 UI
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "SOLID"
                        space.shading.color_type = "MATERIAL"
                        space.clip_start = 0.5
                        space.clip_end = 4500.0


def main():
    if not os.path.exists(SRC_BLEND):
        raise RuntimeError(f"Source blend not found: {SRC_BLEND}")

    # 1. Preserve original Blender 5.2 file safely
    if not os.path.exists(BACKUP_BLEND):
        shutil.copy2(SRC_BLEND, BACKUP_BLEND)
        print(f"[convert_v45] Backed up original v5.2 file -> {BACKUP_BLEND}")
    else:
        print(f"[convert_v45] Backup already exists -> {BACKUP_BLEND}")

    # 2. Start a clean Blender 4.5.1 factory scene (zero 5.2 UI/Action/Node data!)
    #    and append ONLY valid scene collections cleanly via libraries.load()
    source_to_read = BACKUP_BLEND
    bpy.ops.wm.read_factory_settings(use_empty=True)

    with bpy.data.libraries.load(source_to_read, link=False) as (data_from, data_to):
        data_to.collections = list(data_from.collections)

    for col in data_to.collections:
        if col is not None and col.name not in bpy.context.scene.collection.children:
            bpy.context.scene.collection.children.link(col)

    print(f"[convert_v45] Cleanly appended {len(data_to.collections)} collections into Blender {bpy.app.version_string}")

    # Ensure view layer & depsgraph updated
    bpy.context.view_layer.update()

    # 3. Split merged Zone shells into individually editable objects with centered pivots
    total_before = 0
    total_after = 0
    for zone_name in ZONE_NAMES:
        zone_empty = bpy.data.objects.get(zone_name)
        if zone_empty is None:
            print(f"[WARN] Zone not found: {zone_name}")
            continue
        children = list(zone_empty.children)
        zone_col = find_collection_for_obj(zone_empty)
        zone_after = 0
        for child in children:
            if child.type != "MESH":
                continue
            matched_rule = None
            for suffix, (prefix, margin) in SPLIT_RULES.items():
                if child.name.endswith(suffix):
                    matched_rule = (prefix, margin)
                    break
            if matched_rule is None:
                continue

            total_before += 1
            prefix, margin = matched_rule
            created = split_object_into_clusters(child, prefix, margin, zone_col)
            zone_after += len(created)
            total_after += len(created)
            # Remove the merged monolithic object
            old_mesh = child.data
            bpy.data.objects.remove(child, do_unlink=True)
            if old_mesh.users == 0:
                bpy.data.meshes.remove(old_mesh)

        print(f"[convert_v45] {zone_name}: split {len(children)} merged meshes -> {zone_after} modular objects")

    setup_clean_v45_lighting()
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[convert_v45] Saved clean native Blender {bpy.app.version_string} file -> {OUT_BLEND} ({total_before} merged -> {total_after} modular objects)")


if __name__ == "__main__":
    main()
