"""Non-destructive exporter that exports an already-reviewed/user-edited .blend scene to Unity FBX.

Usage:
    F:\blender\4.5\blender.exe --background Tools\Blender\Pond_Kolam_Parts.blend --python Tools\Blender\export_blend_to_fbx.py -- --output Assets\Assets\Models\Chapter4\Pond_Kolam_Parts.fbx [--root Pond_Kolam_Root] [--dry-run]
"""

import argparse
import os
import sys
import bpy


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []

    parser = argparse.ArgumentParser(description="Export open .blend scene cleanly to Unity FBX without modifying the .blend file.")
    parser.add_argument("--output", required=True, help="Destination FBX path")
    parser.add_argument("--root", default="", help="Optional top-level object name to select with its hierarchy")
    parser.add_argument("--collection", default="", help="Optional collection name whose objects should be exported exclusively")
    parser.add_argument("--center-root", action="store_true", help="Zero root object location in memory before exporting")
    parser.add_argument("--bake-space", action="store_true", help="Bake Z-forward/Y-up axis transform into mesh vertices (matches export_ch2_snow_kit)")
    parser.add_argument("--dry-run", action="store_true", help="Inspect scene & selection without writing FBX")
    return parser.parse_args(argv)


def main():
    args = parse_args()
    out_path = os.path.abspath(args.output)

    # Ensure hidden collections/objects in user's viewport are temporarily exportable in memory (never saved back to .blend)
    for col in bpy.data.collections:
        col.hide_viewport = False
        col.hide_render = False
    for view_layer in bpy.context.scene.view_layers:
        def _unexclude(lc):
            lc.exclude = False
            lc.hide_viewport = False
            for child_lc in lc.children:
                _unexclude(child_lc)
        _unexclude(view_layer.layer_collection)
    for obj in bpy.data.objects:
        obj.hide_viewport = False
        obj.hide_render = False

    for obj in bpy.context.scene.objects:
        obj.hide_set(False)
        obj.select_set(False)
    selected = []

    if args.root:
        root_obj = bpy.data.objects.get(args.root)
        if root_obj is None:
            raise RuntimeError(f"Root object '{args.root}' not found in '{bpy.data.filepath}'.")
        if args.center_root:
            root_obj.location = (0.0, 0.0, 0.0)
            bpy.context.view_layer.update()
        root_obj.select_set(True)
        selected.append(root_obj.name)
        for child in root_obj.children_recursive:
            child.select_set(True)
            selected.append(child.name)
        bpy.context.view_layer.objects.active = root_obj
    elif args.collection:
        col = bpy.data.collections.get(args.collection)
        if col is None:
            raise RuntimeError(f"Collection '{args.collection}' not found in '{bpy.data.filepath}'.")
        for obj in col.all_objects:
            if obj.type in ("MESH", "EMPTY", "ARMATURE"):
                obj.select_set(True)
                selected.append(obj.name)
        if selected:
            bpy.context.view_layer.objects.active = bpy.data.objects.get(selected[0])
    else:
        for obj in bpy.context.scene.objects:
            if obj.type in ("MESH", "EMPTY", "ARMATURE"):
                obj.select_set(True)
                selected.append(obj.name)

    print(f"[export_blend_to_fbx] Source blend: {bpy.data.filepath}")
    print(f"[export_blend_to_fbx] Selected objects: {len(selected)}")
    print(f"[export_blend_to_fbx] Target FBX: {out_path}")

    if args.dry_run:
        print("[export_blend_to_fbx] Dry-run enabled; skipping FBX export.")
        return

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=len(selected) > 0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="Z" if args.bake_space else "-Z",
        axis_up="Y",
        bake_space_transform=args.bake_space,
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        armature_nodetype="NULL",
        use_armature_deform_only=True,
        path_mode="COPY",
        embed_textures=True,
    )
    print(f"[export_blend_to_fbx] Exported FBX ({os.path.getsize(out_path)} bytes) -> {out_path}")


if globals().get("__name__", "__main__") == "__main__":
    main()
