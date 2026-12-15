r"""Export Chapter 3 Arid Canyon terrain chunks & modular props from ch3_desert_canyon_kit.blend to Unity FBX.

Usage:
    D:\Tools\Blender\blender.exe --background Tools/Blender/ch3_desert_canyon_kit.blend --python Tools/Blender/export_ch3_canyon_kit.py
"""

import os
import bpy

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ENV_OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Environment")
PROPS_OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Props")

ENV_OBJECTS = [
    "Ch3_Terrain_Z0",
    "Ch3_Arena_Fase1",
    "Ch3_Terrain_Adv1",
    "Ch3_Arena_Fase2",
    "Ch3_Terrain_Adv2",
    "Ch3_Arena_Fase3",
    "Ch3_Terrain_Adv3",
    "Ch3_OasisWater_Pockets",
    "Ch3_DistantMesas_Ring",
    "Ch3_CanyonGorge_Floor",
]


def unhide_all():
    for col in bpy.data.collections:
        col.hide_viewport = False
        col.hide_render = False
    for obj in bpy.data.objects:
        obj.hide_viewport = False
        obj.hide_render = False
        obj.hide_set(False)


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
    print(f"[export_ch3_canyon_kit] Exported {os.path.basename(out_path)} ({os.path.getsize(out_path)} bytes)")


def select_hierarchy(root):
    for o in bpy.context.scene.objects:
        o.select_set(False)
    root.select_set(True)
    for ch in root.children_recursive:
        ch.select_set(True)
    bpy.context.view_layer.objects.active = root


def main():
    unhide_all()
    col_land = bpy.data.collections.get("01_Canyon_Layout_4960m")
    col_kit = bpy.data.collections.get("02_Modular_Kit_Showcase")
    if col_land is None or col_kit is None:
        raise RuntimeError("Missing required collections in ch3_desert_canyon_kit.blend")

    for obj_name in ENV_OBJECTS:
        obj = next((o for o in col_land.all_objects if o.name == obj_name), None)
        if obj is None:
            print(f"[WARN] Missing environment object: {obj_name}")
            continue
        select_hierarchy(obj)
        export_selected(os.path.join(ENV_OUT_DIR, f"{obj_name}.fbx"))

    for root in [o for o in col_kit.objects if o.parent is None]:
        orig_loc = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        select_hierarchy(root)
        export_selected(os.path.join(PROPS_OUT_DIR, f"{root.name}.fbx"))
        root.location = orig_loc
        bpy.context.view_layer.update()


if __name__ == "__main__":
    main()
