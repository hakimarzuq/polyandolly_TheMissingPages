"""Generate Blender preview & export assets for:
1. Ch2_IceAnswerBarrier + Ch2_IceAnswerBarrier_Fractured (simpler Ch2_CrackedIceBoulder style without center X emblem, sized 7.6m x 2.6m x 1.1m to fit inside Dual QA Coaster railings)
2. Ch2_OrigamiSnowTile_Fractured (14 Voronoi shards matching 4.50m x 0.42m x 5.05m OrigamiSnowTile)

Outputs:
    Tools/Blender/VFX/Ch2_AnswerBarrier_And_TileFracture.blend
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", ".."))
OUT_BLEND = os.path.join(SCRIPT_DIR, "Ch2_AnswerBarrier_And_TileFracture.blend")

MAT_COLORS = {
    "Mat_Ch2_IceCyan": ((0.38, 0.86, 0.96, 1.0), 0.14, (0.20, 0.72, 0.90)),
    "Mat_Ch2_SnowWhite": ((0.94, 0.96, 1.00, 1.0), 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_IndigoCliff": ((0.26, 0.24, 0.44, 1.0), 0.0, (0.0, 0.0, 0.0)),
}


def setup_materials():
    mats = {}
    for mat_name, (base_col, emit_str, emit_col) in MAT_COLORS.items():
        mat = bpy.data.materials.get(mat_name) or bpy.data.materials.new(name=mat_name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = base_col
            if "Roughness" in bsdf.inputs:
                bsdf.inputs["Roughness"].default_value = 0.24 if "Ice" in mat_name else 0.72
            if "Emission Color" in bsdf.inputs:
                bsdf.inputs["Emission Color"].default_value = (*emit_col, 1.0)
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = emit_str
        mats[mat_name] = mat
    return mats


def add_tapered_box(bm, center, size, mat_idx=0, taper_top=1.0, rot_euler=(0.0, 0.0, 0.0)):
    """Create a tapered oriented box in Blender coords (Z-up)."""
    from mathutils import Euler
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    sx, sy, sz = size
    cx, cy, cz = center
    rot_m = Euler(rot_euler, "XYZ").to_matrix()
    for v in verts:
        x = v.co.x * sx
        y = v.co.y * sy
        z = v.co.z * sz
        if v.co.z > 0.0:
            x *= taper_top
            y *= taper_top
        p = rot_m @ Vector((x, y, z))
        v.co = Vector((cx + p.x, cy + p.y, cz + p.z))
    for f in bm.faces:
        if all(v in verts for v in f.verts):
            f.material_index = mat_idx


def clip_bmesh_to_voronoi_cell(src_bm, seeds, cell_idx, inner_mat_idx):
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

        if all((v.co - mid).dot(normal) <= 1e-5 for v in bm.verts):
            continue
        if all((v.co - mid).dot(normal) >= -1e-5 for v in bm.verts):
            bm.free()
            return None

        old_faces = set(bm.faces)
        geom = list(bm.verts) + list(bm.edges) + list(bm.faces)
        bmesh.ops.bisect_plane(
            bm, geom=geom, dist=1e-5, plane_co=mid, plane_no=normal,
            clear_outer=True, clear_inner=False
        )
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


def extract_loose_bmeshes(mesh):
    """Split a BMesh into separate clean loose convex sub-bmeshes using an isolated temp object."""
    tmp_obj = bpy.data.objects.new("_tmp_extract", mesh)
    bpy.context.scene.collection.objects.link(tmp_obj)
    for o in bpy.data.objects:
        o.select_set(False)
    tmp_obj.select_set(True)
    bpy.context.view_layer.objects.active = tmp_obj
    bpy.ops.mesh.separate(type="LOOSE")

    parts = [o for o in bpy.context.selected_objects if o.type == "MESH"]
    bms = []
    for p in parts:
        bm = bmesh.new()
        bm.from_mesh(p.data)
        bm.normal_update()
        bms.append(bm)
        bpy.data.objects.remove(p, do_unlink=True)
    return bms


def create_ice_answer_barrier(mats, col_intact, col_frac, col_prev):
    """Build Ch2_IceAnswerBarrier (centered around (0,0,0), width=7.6m, height=2.6m, depth=1.1m).
    Simpler Ch2_CrackedIceBoulder style: faceted ice slab + light snow cap + low side crags, NO center X emblem.
    """
    w, h, d = 7.6, 2.6, 1.1
    bm = bmesh.new()

    # Main clean faceted ice slab (centered at Z=0 so it drops straight onto localPosition (0, 1.30, 0) in Unity)
    add_tapered_box(bm, (0.0, 0.0, 0.0), (w, d, h * 0.94), mat_idx=0, taper_top=0.90)
    # Crisp snow cap trim along top ridge
    add_tapered_box(bm, (0.0, 0.0, h * 0.48), (w * 0.90, d * 0.94, 0.22), mat_idx=1, taper_top=0.92)
    # Low-poly shoulder crags strictly on far left/right outer edges so center face stays wide & flat for AnswerText_TMP
    for sgn, rot_y in ((-1.0, 0.16), (1.0, -0.14)):
        add_tapered_box(
            bm, (sgn * w * 0.43, 0.0, -h * 0.08), (w * 0.18, d * 1.12, h * 0.78),
            mat_idx=2, taper_top=0.72, rot_euler=(0.0, rot_y, 0.0)
        )

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("Ch2_IceAnswerBarrier_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    for m_key in ("Mat_Ch2_IceCyan", "Mat_Ch2_SnowWhite", "Mat_Ch2_IndigoCliff"):
        mesh.materials.append(mats[m_key])
    for p in mesh.polygons:
        p.use_smooth = False

    obj = bpy.data.objects.new("Ch2_IceAnswerBarrier", mesh)
    col_intact.objects.link(obj)

    # Pre-fractured 16 Voronoi shards for Ch2_IceAnswerBarrier_Fractured
    loose_bms = extract_loose_bmeshes(mesh)
    rng = random.Random(3042)
    seeds = []
    bands_x = [-3.2, -2.2, -1.3, -0.45, 0.45, 1.3, 2.2, 3.2]
    for ix, sx in enumerate(bands_x):
        z_pair = (-0.65, 0.65) if ix % 2 == 0 else (-0.42, 0.80)
        for sz in z_pair:
            seeds.append(Vector((sx + rng.uniform(-0.22, 0.22), rng.uniform(-0.32, 0.32), sz + rng.uniform(-0.22, 0.22))))

    root_empty = bpy.data.objects.new("Ch2_IceAnswerBarrier_Fractured", None)
    root_empty.empty_display_type = "PLAIN_AXES"
    col_frac.objects.link(root_empty)

    prev_empty = bpy.data.objects.new("Preview_AnswerBarrier_Exploded", None)
    prev_empty.location = (0.0, 0.0, 3.6)
    prev_empty.empty_display_type = "PLAIN_AXES"
    col_prev.objects.link(prev_empty)

    mat_list = [mats["Mat_Ch2_IceCyan"], mats["Mat_Ch2_SnowWhite"], mats["Mat_Ch2_IndigoCliff"]]
    shard_idx = 0
    for idx in range(len(seeds)):
        merged = bmesh.new()
        for src_bm in loose_bms:
            clipped = clip_bmesh_to_voronoi_cell(src_bm, seeds, idx, 0)
            if clipped is None:
                continue
            tmp_m = bpy.data.meshes.new("_tmp_ab")
            clipped.to_mesh(tmp_m)
            merged.from_mesh(tmp_m)
            bpy.data.meshes.remove(tmp_m)
            clipped.free()

        if len(merged.verts) < 4 or len(merged.faces) < 4:
            merged.free()
            continue

        com = sum((v.co for v in merged.verts), Vector((0.0, 0.0, 0.0))) / len(merged.verts)
        for v in merged.verts:
            v.co -= com
        for f in merged.faces:
            f.smooth = False
        merged.normal_update()

        smesh = bpy.data.meshes.new(f"Ch2_IceAnswerBarrier_Shard_{shard_idx:02d}_Mesh")
        merged.to_mesh(smesh)
        merged.free()
        for m in mat_list:
            smesh.materials.append(m)

        sobj = bpy.data.objects.new(f"Ch2_IceAnswerBarrier_Shard_{shard_idx:02d}", smesh)
        sobj.parent = root_empty
        sobj.location = com
        col_frac.objects.link(sobj)

        pobj = bpy.data.objects.new(f"Preview_AB_Shard_{shard_idx:02d}", smesh)
        pobj.parent = prev_empty
        pobj.location = com + (com * 0.35)
        col_prev.objects.link(pobj)
        shard_idx += 1

    for bm_l in loose_bms:
        bm_l.free()
    return obj, shard_idx


def create_origami_tile_fractured(mats, col_tile_frac, col_prev):
    """Build 12 Voronoi shards for a unit (1.0 x 1.0 x 1.0) OrigamiSnowTile cube
    so each shard group inherits the exact localScale (4.5, 0.42, segLen) & material of OrigamiSnowTile!
    Wait: actually we can build at true scale (4.50, 5.05, 0.42) in Blender (4.50 X, 0.42 Y_up, 5.05 Z_fwd in Unity)
    so shard colliders & normals stay uniformly scaled!
    """
    src_bm = bmesh.new()
    add_tapered_box(src_bm, (0.0, 0.0, 0.0), (4.50, 5.05, 0.42), mat_idx=0, taper_top=1.0)
    src_bm.normal_update()

    rng = random.Random(8842)
    seeds = []
    for ix, sx in enumerate((-1.5, -0.5, 0.5, 1.5)):
        for iy, sy in enumerate((-1.6, 0.0, 1.6)):
            seeds.append(Vector((sx + rng.uniform(-0.28, 0.28), sy + rng.uniform(-0.38, 0.38), rng.uniform(-0.08, 0.08))))

    root_empty = bpy.data.objects.new("Ch2_OrigamiSnowTile_Fractured", None)
    root_empty.empty_display_type = "PLAIN_AXES"
    col_tile_frac.objects.link(root_empty)

    prev_empty = bpy.data.objects.new("Preview_Tile_Exploded", None)
    prev_empty.location = (9.0, 0.0, 0.5)
    prev_empty.empty_display_type = "PLAIN_AXES"
    col_prev.objects.link(prev_empty)

    shard_idx = 0
    for idx in range(len(seeds)):
        clipped = clip_bmesh_to_voronoi_cell(src_bm, seeds, idx, 0)
        if clipped is None:
            continue
        com = sum((v.co for v in clipped.verts), Vector((0.0, 0.0, 0.0))) / len(clipped.verts)
        for v in clipped.verts:
            v.co -= com
        for f in clipped.faces:
            f.smooth = False
        clipped.normal_update()

        smesh = bpy.data.meshes.new(f"Ch2_OrigamiSnowTile_Shard_{shard_idx:02d}_Mesh")
        clipped.to_mesh(smesh)
        clipped.free()
        smesh.materials.append(mats["Mat_Ch2_SnowWhite"])

        sobj = bpy.data.objects.new(f"Ch2_OrigamiSnowTile_Shard_{shard_idx:02d}", smesh)
        sobj.parent = root_empty
        sobj.location = com
        col_tile_frac.objects.link(sobj)

        pobj = bpy.data.objects.new(f"Preview_Tile_Shard_{shard_idx:02d}", smesh)
        pobj.parent = prev_empty
        pobj.location = com + (com * 0.30)
        col_prev.objects.link(pobj)
        shard_idx += 1

    src_bm.free()
    return shard_idx


def setup_preview(col_env):
    world = bpy.data.worlds.new("AnswerTilePreviewWorld")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.22, 0.23, 0.36, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    sun_d = bpy.data.lights.new("SunKey", type="SUN")
    sun_d.energy = 2.8
    sun_o = bpy.data.objects.new("SunKey", sun_d)
    sun_o.rotation_euler = (math.radians(45), math.radians(18), math.radians(-30))
    col_env.objects.link(sun_o)

    cam_d = bpy.data.cameras.new("PreviewCam")
    cam_d.lens = 32.0
    cam_o = bpy.data.objects.new("PreviewCam", cam_d)
    cam_o.location = (3.5, -22.0, 4.5)
    d = Vector((3.5, 0.0, 1.5)) - cam_o.location
    cam_o.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    col_env.objects.link(cam_o)
    bpy.context.scene.camera = cam_o


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = setup_materials()

    col_intact = bpy.data.collections.new("01_Ch2_IceAnswerBarrier")
    col_ab_frac = bpy.data.collections.new("02_Ch2_IceAnswerBarrier_Fractured")
    col_tile_frac = bpy.data.collections.new("03_Ch2_OrigamiSnowTile_Fractured")
    col_prev = bpy.data.collections.new("04_Preview_Exploded")
    col_env = bpy.data.collections.new("05_Preview_Lighting")
    for c in (col_intact, col_ab_frac, col_tile_frac, col_prev, col_env):
        bpy.context.scene.collection.children.link(c)

    _, ab_shards = create_ice_answer_barrier(mats, col_intact, col_ab_frac, col_prev)
    tile_shards = create_origami_tile_fractured(mats, col_tile_frac, col_prev)
    setup_preview(col_env)

    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[CH2 ANSWER BARRIER & TILE FRACTURE] Saved -> {OUT_BLEND} | barrierShards={ab_shards}, tileShards={tile_shards}")


if __name__ == "__main__":
    main()
