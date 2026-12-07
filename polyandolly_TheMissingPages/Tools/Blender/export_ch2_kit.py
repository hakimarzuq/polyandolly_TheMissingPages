"""Export Chapter 2 Coastal Valley terrain chunks & centered modular props from ch2_coastal_valley_kit.blend to Unity FBX.

Usage:
    <blender.exe> --background Tools/Blender/ch2_coastal_valley_kit.blend --python Tools/Blender/export_ch2_kit.py
"""

import os
import bpy

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ENV_OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TearawayCoastalKit", "Models", "Environment")
PROPS_OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TearawayCoastalKit", "Models", "Props")

ENV_OBJECTS = [
    "Ch2_Mainland_ValleyTerrain",
    "Ch2_CoastalOcean_And_River",
    "Ch2_Zona0_LandingCoveSplit",
    "Ch2_Adventure1_WindingPeninsula",
    "Ch2_Adventure2_WindingRapids",
    "Ch2_Adventure3_WindingCliffs",
    "Ch2_Adventure4_WindingDelta",
    "Ch2_Coaster_Fase1",
    "Ch2_Coaster_Fase1_Pylons",
    "Ch2_Coaster_Fase2",
    "Ch2_Coaster_Fase2_Pylons",
    "Ch2_Coaster_Fase3_A",
    "Ch2_Coaster_Fase3_A_Pylons",
    "Ch2_Coaster_Fase3_B",
    "Ch2_Coaster_Fase3_B_Pylons",
]

# Maps Blender root Empty/Object name in 02_Modular_Kit_Showcase -> Clean Unity FBX filename
SHOWCASE_PROPS = {
    "Ch2_Reunion_Lighthouse": "Ch2_Reunion_Lighthouse",
    "Kit_Station_Arch": "Ch2_Coastal_StationDeck",
    "Ch2_SkyDrop_ParachuteProp": "Ch2_SkyDrop_ParachuteProp",
    "Ch2_Buoy_Trampoline": "Ch2_Buoy_Trampoline",
    "Ch2_Coral_WindGeyser": "Ch2_Coral_WindGeyser",
    "Ch2_Waterwheel_Seesaw": "Ch2_Waterwheel_Seesaw",
    "Ch2_River_Raft": "Ch2_River_Raft",
    "Ch2_Pearl_Orb": "Ch2_Pearl_Orb",
    "Ch2_Coral_Socket": "Ch2_Coral_Socket",
    "Ch2_Driftwood_Hazard": "Ch2_Driftwood_Hazard",
    "Ch2_Pendulum_Arch": "Ch2_Pendulum_Arch",
    "Ch2_DualWind_Beacon": "Ch2_DualWind_Beacon",
    "Ch2_Coaster_SupportPylon": "Ch2_Coaster_SupportPylon",
    "Ch2_SlamButton": "Ch2_SlamButton",
    "Ch2_BorderGate_ToCh3": "Ch2_BorderGate_ToCh3",
    "Kit_PalmTree": "Ch2_PalmTree",
    "Kit_ValleyOakTree": "Ch2_ValleyOakTree",
    "Kit_LimestoneBoulder": "Ch2_LimestoneBoulder",
}


def unhide_all():
    for col in bpy.data.collections:
        col.hide_viewport = False
        col.hide_render = False
    for view_layer in bpy.context.scene.view_layers:
        def _unexclude(lc):
            lc.exclude = False
            lc.hide_viewport = False
            for c in lc.children:
                _unexclude(c)
        _unexclude(view_layer.layer_collection)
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
    print(f"[export_ch2_kit] Exported {os.path.basename(out_path)} ({os.path.getsize(out_path)} bytes)")


def main():
    unhide_all()

    col_kit = bpy.data.collections.get("02_Modular_Kit_Showcase")
    col_land = bpy.data.collections.get("01_Mainland_Adventure_Layout")
    if col_kit is None or col_land is None:
        raise RuntimeError("Missing required collections in ch2_coastal_valley_kit.blend")

    # 1. Export Environment meshes (already in world coordinates anchored at 0,0,0)
    for obj_name in ENV_OBJECTS:
        obj = None
        for o in col_land.all_objects:
            if o.name == obj_name:
                obj = o
                break
        if obj is None:
            print(f"[WARN] Missing environment object: {obj_name}")
            continue
        for o in bpy.context.scene.objects:
            o.select_set(False)
        obj.select_set(True)
        for ch in obj.children_recursive:
            ch.select_set(True)
        bpy.context.view_layer.objects.active = obj
        export_selected(os.path.join(ENV_OUT_DIR, f"{obj_name}.fbx"))

    # 2. Export Modular Kit Props from 02_Modular_Kit_Showcase temporarily zeroed at (0,0,0) in memory
    kit_roots = {o.name: o for o in col_kit.objects if o.parent is None}
    for src_name, out_name in SHOWCASE_PROPS.items():
        # Search direct objects in col_kit (match prefix if Blender added .001)
        root = kit_roots.get(src_name)
        if root is None:
            for k, v in kit_roots.items():
                if k.startswith(src_name):
                    root = v
                    break
        if root is None:
            print(f"[WARN] Missing showcase root: {src_name}")
            continue

        orig_loc = root.location.copy()
        orig_rot = root.rotation_euler.copy()
        root.location = (0.0, 0.0, 0.0)
        root.rotation_euler = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()

        for o in bpy.context.scene.objects:
            o.select_set(False)
        root.select_set(True)
        for ch in root.children_recursive:
            ch.select_set(True)
        bpy.context.view_layer.objects.active = root

        export_selected(os.path.join(PROPS_OUT_DIR, f"{out_name}.fbx"))

        # Restore showcase transform in memory cleanly
        root.location = orig_loc
        root.rotation_euler = orig_rot
        bpy.context.view_layer.update()

    print("[export_ch2_kit] Completed all Chapter 2 Environment & Modular Props FBX exports.")


if __name__ == "__main__":
    main()
