"""Export Chapter 2 Snowy Paper Valley terrain chunks & centered modular props from ch2_snow_valley_kit.blend to Unity FBX.

Usage:
    <blender.exe> --background Tools/Blender/ch2_snow_valley_kit.blend --python Tools/Blender/export_ch2_snow_kit.py
"""

import os
import bpy

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ENV_OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TearawaySnowKit", "Models", "Environment")
PROPS_OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TearawaySnowKit", "Models", "Props")

ENV_OBJECTS = [
    "Ch2_Mainland_ValleyTerrain",
    "Ch2_FrostWater_River",
    "Ch2_Zona0_SnowLanding",
    "Ch2_Adventure1_WindingPeninsula",
    "Ch2_IceCavern_GoaEs",
    "Ch2_IceCavern_Coaster1",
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

SHOWCASE_PROPS = {
    "Ch2_Reunion_SnowKeep": "Ch2_Reunion_SnowKeep",
    "Kit_Station_Arch": "Ch2_Frost_StationDeck",
    "Ch2_WoodenGlider": "Ch2_WoodenGlider",
    "Ch2_SkyDrop_ParachuteProp": "Ch2_SkyDrop_ParachuteProp",
    "Ch2_Buoy_Trampoline": "Ch2_IceSpring_Trampoline",
    "Ch2_Coral_WindGeyser": "Ch2_Glacier_WindGeyser",
    "Ch2_Waterwheel_Seesaw": "Ch2_FrostWheel_Seesaw",
    "Ch2_River_Raft": "Ch2_Snow_SledRaft",
    "Ch2_Pearl_Orb": "Ch2_Snow_PearlOrb",
    "Ch2_Coral_Socket": "Ch2_Ice_Socket",
    "Ch2_Driftwood_Hazard": "Ch2_FrostLog_Hazard",
    "Ch2_Pendulum_Arch": "Ch2_Ice_PendulumArch",
    "Ch2_DualWind_Beacon": "Ch2_BlizzardWind_Beacon",
    "Ch2_Coaster_SupportPylon": "Ch2_Coaster_SupportPylon",
    "Ch2_SlamButton": "Ch2_SlamButton",
    "Ch2_BorderGate_ToCh3": "Ch2_BorderGate_ToCh3",
    "Kit_SnowPine_Tree": "Ch2_SnowPine_Tree",
    "Kit_TallBirch_Tree": "Ch2_TallBirch_Tree",
    "Kit_BareSilhouette_Tree": "Ch2_BareSilhouette_Tree",
    "Kit_IndigoBoulder": "Ch2_IndigoBoulder",
    "Kit_WovenLantern": "Ch2_WovenLantern",
    "Kit_WinterFence": "Ch2_WinterFence",
    "Kit_AccordionRamp": "Ch2_AccordionRamp",
    "Kit_GiantScrollWave": "Ch2_GiantScrollWave",
    "Kit_OrigamiStag": "Ch2_OrigamiStag",
    "Kit_CrystalStarFlower": "Ch2_CrystalStarFlower",
    "Kit_StarCheckpointPad": "Ch2_StarCheckpointPad",
    "Kit_ScrollCloud": "Ch2_ScrollCloud",
    "Kit_CutoutSnowflake": "Ch2_CutoutSnowflake",
    "Ch2_FloatingIceBlock": "Ch2_FloatingIceBlock",
    "Ch2_GlacialPendulum": "Ch2_GlacialPendulum",
    "Ch2_CryoCore_Orb": "Ch2_CryoCore_Orb",
    "Ch2_FrozenRelic_Pedestal": "Ch2_FrozenRelic_Pedestal",
    "Ch2_IceGeyser_Pad": "Ch2_IceGeyser_Pad",
    "Ch2_FrostPineLog": "Ch2_FrostPineLog",
    "Ch2_FrostArchBeam": "Ch2_FrostArchBeam",
    "Ch2_FrostArchBeam_River": "Ch2_FrostArchBeam_River",
    "Ch2_BlizzardWindTurbin": "Ch2_BlizzardWindTurbin",
    "Ch2_SnowWindEmitter": "Ch2_SnowWindEmitter",
    "Ch2_FrostDrawbridge_Deck": "Ch2_FrostDrawbridge_Deck",
    "Ch2_CrackedIceBoulder": "Ch2_CrackedIceBoulder",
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
    print(f"[export_ch2_snow_kit] Exported {os.path.basename(out_path)} ({os.path.getsize(out_path)} bytes)")


def select_hierarchy(root):
    for o in bpy.context.scene.objects:
        o.select_set(False)
    root.select_set(True)
    for ch in root.children_recursive:
        ch.select_set(True)
    bpy.context.view_layer.objects.active = root


def main():
    unhide_all()
    col_kit = bpy.data.collections.get("02_Modular_Kit_Showcase")
    col_land = bpy.data.collections.get("01_Mainland_Adventure_Layout")
    if col_kit is None or col_land is None:
        raise RuntimeError("Missing required collections in ch2_snow_valley_kit.blend")

    for obj_name in ENV_OBJECTS:
        obj = next((o for o in col_land.all_objects if o.name == obj_name), None)
        if obj is None:
            print(f"[WARN] Missing environment object: {obj_name}")
            continue
        select_hierarchy(obj)
        export_selected(os.path.join(ENV_OUT_DIR, f"{obj_name}.fbx"))

    kit_roots = {o.name: o for o in col_kit.objects if o.parent is None}
    for src_name, out_name in SHOWCASE_PROPS.items():
        root = kit_roots.get(src_name) or next((v for k, v in kit_roots.items() if k.startswith(src_name)), None)
        if root is None:
            print(f"[WARN] Missing showcase prop: {src_name}")
            continue
        orig_loc = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        select_hierarchy(root)
        export_selected(os.path.join(PROPS_OUT_DIR, f"{out_name}.fbx"))
        root.location = orig_loc
        bpy.context.view_layer.update()

    mono = bpy.data.objects.get("Ch2_MountainMonolith_1")
    if mono is not None:
        orig_loc = mono.location.copy()
        mono.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        select_hierarchy(mono)
        export_selected(os.path.join(PROPS_OUT_DIR, "Ch2_MountainMonolith.fbx"))
        mono.location = orig_loc
        bpy.context.view_layer.update()


if __name__ == "__main__":
    main()
