r"""Export 13 Chapter 3 Desert Mechanics assets from ch3_desert_mechanics_kit.blend to Unity FBX.

Exports each asset root centered at origin (0,0,0) so Unity pivots match modular standards:
    Assets/TearawayCanyonKit/Models/Mechanics/<AssetName>.fbx

Usage:
    D:\Tools\Blender\blender.exe --background Tools/Blender/ch3_desert_mechanics_kit.blend --python Tools/Blender/export_ch3_desert_mechanics.py
"""

import os
import bpy

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Mechanics")


def unhide_collection(col):
    col.hide_viewport = False
    col.hide_render = False
    for obj in col.all_objects:
        if obj is None:
            continue
        obj.hide_viewport = False
        obj.hide_render = False
        obj.hide_set(False)


def select_hierarchy(root):
    for o in bpy.context.scene.objects:
        o.select_set(False)
    root.select_set(True)
    for ch in root.children_recursive:
        ch.select_set(True)
    bpy.context.view_layer.objects.active = root


def export_selected(out_path):
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="Z",
        axis_up="Y",
        bake_space_transform=True,
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        armature_nodetype="NULL",
        use_armature_deform_only=True,
        path_mode="COPY",
        embed_textures=False,
    )
    print(f"[export_ch3_desert_mechanics] Exported {os.path.basename(out_path)} ({os.path.getsize(out_path)} bytes)")


def main():
    col = bpy.data.collections.get("01_Ch3_Desert_Mechanics")
    if col is None:
        raise RuntimeError("Missing collection '01_Ch3_Desert_Mechanics' in ch3_desert_mechanics_kit.blend")
    unhide_collection(col)

    roots = [o for o in col.objects if o.parent is None]
    for root in roots:
        orig_loc = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        select_hierarchy(root)
        export_selected(os.path.join(OUT_DIR, f"{root.name}.fbx"))
        root.location = orig_loc
        bpy.context.view_layer.update()


if __name__ == "__main__":
    main()
