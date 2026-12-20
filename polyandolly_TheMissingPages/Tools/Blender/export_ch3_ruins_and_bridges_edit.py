"""Non-destructive exporter for user-edited Tools/Blender/Ch3_RuinsRim_And_Bridges_Edit.blend.
Never writes to or modifies the source .blend file.
Bakes each imported FBX Empty's local (+90, 0, 180) rotation cleanly into mesh vertices
in Blender Z-up space before exporting Unity FBX (matching build_ch3_puzzle_monuments / export_ch3_canyon_kit).
"""

import os
import bpy
from mathutils import Matrix

_BLENDER_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))

EXPORTS = [
    ("Ch3_RuinsSunkenPlatform", os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Props", "Ch3_RuinsSunkenPlatform.fbx")),
    ("Ch3_Puzzle_CanyonBridge", os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Monuments", "Ch3_Puzzle_CanyonBridge.fbx")),
    ("Ch3_RuinedRecallBridge", os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Mechanics", "Ch3_RuinedRecallBridge.fbx")),
    ("Ch3_Puzzle_CanyonRampStairs", os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Monuments", "Ch3_Puzzle_CanyonRampStairs.fbx")),
]


def unhide_all():
    for col in bpy.data.collections:
        col.hide_viewport = False
        col.hide_render = False
    for obj in bpy.data.objects:
        obj.hide_viewport = False
        obj.hide_render = False
        obj.hide_set(False)


def main():
    unhide_all()
    for root_name, out_path in EXPORTS:
        root = bpy.data.objects.get(root_name)
        if root is None:
            print(f"[WARN] Missing root '{root_name}' in blend!")
            continue

        # Detach from showcase group Empty in memory so asset exports at world origin
        root.parent = None
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()

        # Bake root/child transforms cleanly into Blender Z-up vertices (rot=(0,0,0), scale=(1,1,1))
        for o in bpy.context.scene.objects:
            o.select_set(False)
        root.select_set(True)
        for ch in root.children_recursive:
            ch.select_set(True)
        bpy.context.view_layer.objects.active = root

        # Apply Rotation & Scale on root + children (preserves each child's offset location relative to root origin!)
        for ch in list(root.children_recursive):
            m_rel = root.matrix_world @ ch.matrix_local
            if ch.type == "MESH":
                # Keep child location (e.g. BridgeChunk_0 Z offset -> Y offset) as translation, bake rotation/scale into mesh
                rot_scale = m_rel.to_3x3().to_4x4()
                ch.data.transform(rot_scale)
                ch.data.update()
            ch.parent = root
            ch.location = m_rel.translation
            ch.rotation_euler = (0.0, 0.0, 0.0)
            ch.scale = (1.0, 1.0, 1.0)
        root.rotation_euler = (0.0, 0.0, 0.0)
        root.scale = (1.0, 1.0, 1.0)
        bpy.context.view_layer.update()

        for o in bpy.context.scene.objects:
            o.select_set(False)
        root.select_set(True)
        for ch in root.children_recursive:
            ch.select_set(True)
        bpy.context.view_layer.objects.active = root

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
        print(f"[export_ch3_ruins_and_bridges_edit] Exported {root_name} -> {out_path} ({os.path.getsize(out_path)} bytes)")


if __name__ == "__main__":
    main()
