"""
Exports all 44 clean origin-centered Chapter 4 V3 assets from
00_Export_Library_Origin in ch4_sky_citadel_v3_assets_showroom.blend
to Assets/TearawaySkyCitadelKit/Models_V2/*.fbx using the exact V2 Unity drop-in FBX flags.
"""
import os
import bpy

REPO_ROOT = r"D:\Adli\Dev\Games\polyandolly_TheMissingPages\polyandolly_TheMissingPages"
FBX_DIR = os.path.join(REPO_ROOT, "Assets", "TearawaySkyCitadelKit", "Models_V2")

def export_all():
    os.makedirs(FBX_DIR, exist_ok=True)
    col_lib = bpy.data.collections.get("00_Export_Library_Origin")
    assert col_lib is not None, "Collection '00_Export_Library_Origin' not found!"

    # Temporarily unhide export library so select_set(True) succeeds
    col_lib.hide_viewport = False
    col_lib.hide_render = False
    for vl_col in bpy.context.view_layer.layer_collection.children:
        if vl_col.collection == col_lib:
            vl_col.hide_viewport = False
            vl_col.exclude = False

    roots = [o for o in col_lib.objects if o.parent is None and o.type == 'EMPTY']
    roots.sort(key=lambda o: o.name)
    print(f"[V3 EXPORT] Found {len(roots)} root assets in 00_Export_Library_Origin")

    exported = 0
    for root_obj in roots:
        bpy.ops.object.select_all(action='DESELECT')
        root_obj.hide_viewport = False
        root_obj.select_set(True)
        for c in root_obj.children_recursive:
            c.hide_viewport = False
            c.select_set(True)
        bpy.context.view_layer.objects.active = root_obj

        fbx_path = os.path.join(FBX_DIR, f"{root_obj.name}.fbx")
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=True,
            global_scale=1.0,
            apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_ALL',
            bake_space_transform=True,
            object_types={'EMPTY', 'MESH'},
            mesh_smooth_type='FACE',
            path_mode='AUTO',
            embed_textures=False,
        )
        size_kb = os.path.getsize(fbx_path) / 1024.0
        print(f"[V3 EXPORT OK] {root_obj.name:36s} -> {size_kb:7.1f} KB")
        exported += 1

    print(f"[V3 EXPORT SUMMARY] Exported {exported}/44 V3 FBXs to {FBX_DIR}")
    assert exported == 44, f"Expected 44 FBXs, exported {exported}!"

if __name__ == "__main__":
    export_all()
