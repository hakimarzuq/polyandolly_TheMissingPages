"""Build an editable Blender workbench containing Chapter 3 RuinsRimSkin + Bridges:
1. Ch3_RuinsSunkenPlatform (Ch3_RuinsRimSkin)
2. Ch3_Puzzle_CanyonBridge (Aqueduct Bridge Fase 2)
3. Ch3_RuinedRecallBridge (Mirage / Recall Chunk Bridge)
4. Ch3_Puzzle_CanyonRampStairs (Stairs Fase 1, included for completeness)

Opens in Blender GUI so the user can edit directly before any FBX export/approval.
"""

import os
import bpy

_BLENDER_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Ch3_RuinsRim_And_Bridges_Edit.blend")

IMPORTS = [
    ("01_Ch3_RuinsRimSkin", os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Props", "Ch3_RuinsSunkenPlatform.fbx"), (-28.0, 0.0, 0.0)),
    ("02_Jembatan_Aqueduct_Fase2", os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Monuments", "Ch3_Puzzle_CanyonBridge.fbx"), (0.0, 0.0, 0.0)),
    ("03_Jembatan_Mirage_Recall", os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Mechanics", "Ch3_RuinedRecallBridge.fbx"), (22.0, 0.0, 0.0)),
    ("04_Tangga_Monument_Fase1", os.path.join(PROJECT_ROOT, "Assets", "TearawayCanyonKit", "Models", "Monuments", "Ch3_Puzzle_CanyonRampStairs.fbx"), (44.0, 0.0, 0.0)),
]


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(bpy.data.collections):
        bpy.data.collections.remove(col)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)


def import_to_collection(col_name, fbx_path, offset):
    if not os.path.exists(fbx_path):
        print(f"[WARN] Missing FBX: {fbx_path}")
        return

    col = bpy.data.collections.new(col_name)
    bpy.context.scene.collection.children.link(col)

    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fbx_path)
    added = [o for o in bpy.data.objects if o not in before]

    root_objs = [o for o in added if o.parent is None]
    group_empty = bpy.data.objects.new(col_name + "_Group", None)
    group_empty.location = offset
    col.objects.link(group_empty)

    for obj in added:
        for sc in list(obj.users_collection):
            sc.objects.unlink(obj)
        col.objects.link(obj)

    for obj in root_objs:
        obj.parent = group_empty


def main():
    clear_scene()
    for col_name, fbx_path, offset in IMPORTS:
        import_to_collection(col_name, fbx_path, offset)

    # Frame viewport nicely
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space = area.spaces.active
                if space and hasattr(space, "shading"):
                    space.shading.type = "SOLID"
                    space.shading.color_type = "MATERIAL"
                space.clip_end = 2000.0

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[OK] Saved {BLEND_PATH}")


if __name__ == "__main__":
    main()
