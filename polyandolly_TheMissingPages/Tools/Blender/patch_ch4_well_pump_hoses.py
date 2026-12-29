"""Non-destructive patch for Tools/Blender/Ch4_GardenFlowers_And_WellPump.blend:
Removes the red valve cap, brass spout, grey/white trough box, and side delivery stubs.
Keeps clean Fase-3-style pneumatic layout:
- Two curved blue hoses from PumpBase_L & PumpBase_R merge at a single clean Brass Y-Hub
- One unified pipe goes up onto the Well (Sumur) rim/cover center
- One clean blue irrigation pipe runs smoothly West (-X) toward GardenPlot_Phase1.
Preserves all other objects & user edits inside the .blend!
"""

import math
import os
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Ch4_GardenFlowers_And_WellPump.blend")
PREVIEW_IMG = (
    r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"
    r"\ch4_wellpump_hoses_preview.png"
)


def add_cyl(bm, center, r_bot, height, segs=12, mat_idx=0, rot_euler=(0.0, 0.0, 0.0), r_top=None):
    rt = r_bot if r_top is None else r_top
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r_bot, radius2=rt, depth=height, matrix=xf
    )
    vset = set(res["verts"])
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
            f.smooth = False


def add_bezier_hose(bm, ctrl_pts, steps=12, r_main=0.13, r_rib=0.16, mat_idx=0):
    p0, p1, p2, p3 = [Vector(p) for p in ctrl_pts]
    for i in range(steps):
        t0 = i / steps
        t1 = (i + 1) / steps
        u0, u1 = 1.0 - t0, 1.0 - t1
        pt0 = (u0**3) * p0 + 3 * (u0**2) * t0 * p1 + 3 * u0 * (t0**2) * p2 + (t0**3) * p3
        pt1 = (u1**3) * p0 + 3 * (u1**2) * t1 * p1 + 3 * u1 * (t1**2) * p2 + (t1**3) * p3
        delta = pt1 - pt0
        mid = 0.5 * (pt0 + pt1)
        rot = delta.normalized().to_track_quat("Z", "Y").to_euler()
        add_cyl(bm, mid, r_main if i % 2 == 0 else r_rib, delta.length * 1.15, segs=10, mat_idx=mat_idx, rot_euler=rot)


def remove_obj(name):
    obj = bpy.data.objects.get(name)
    if obj is not None:
        mesh = obj.data
        bpy.data.objects.remove(obj, do_unlink=True)
        if mesh and mesh.users == 0:
            bpy.data.meshes.remove(mesh)


def main():
    bpy.ops.wm.open_mainfile(filepath=BLEND_PATH)
    root = bpy.data.objects.get("Well_WaterPumpStation_Root")
    if root is None:
        raise RuntimeError("Well_WaterPumpStation_Root not found!")

    col = root.users_collection[0] if root.users_collection else bpy.context.scene.collection
    mat_hose = bpy.data.materials.get("Mat_Ch4_HoseBlue")
    mat_brass = bpy.data.materials.get("Mat_Ch4_BrassGold")
    mat_dark = bpy.data.materials.get("Mat_Ch4_IronDark")
    mat_cyan = bpy.data.materials.get("Mat_Ch4_PumpCyan")

    # Remove old trough box, red valve/spout, delivery stubs, and prior hose objects cleanly
    for old_name in (
        "Well_Hose_Intake_L",
        "Well_Hose_Intake_R",
        "Well_Hose_Delivery_L",
        "Well_Hose_Delivery_R",
        "Well_Manifold_Trough_GardenPipe",
        "Well_Unified_Sumur_Pipe",
        "Well_Garden_Hose",
    ):
        remove_obj(old_name)

    # Central Brass Y/T Junction Hub (no red cap, no trough box!)
    junc = Vector((0.0, -1.75, 0.34))

    # 1. Two clean blue hoses connecting Pump_L & Pump_R inward to the single center Brass Hub
    for tag, px in (("L", -2.65), ("R", 2.65)):
        bm = bmesh.new()
        add_bezier_hose(
            bm,
            [
                (px * 0.78, -2.95, 0.30),
                (px * 0.55, -2.30, 0.34),
                (px * 0.28, -1.85, 0.34),
                (junc.x, junc.y, junc.z),
            ],
            steps=12,
            r_main=0.13,
            r_rib=0.16,
            mat_idx=0,
        )
        add_cyl(bm, (px * 0.78, -2.95, 0.30), 0.19, 0.14, segs=10, mat_idx=1, rot_euler=(math.radians(65), 0, math.copysign(0.55, -px)))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        mesh = bpy.data.meshes.new(f"Well_Hose_Intake_{tag}_Mesh")
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(f"Well_Hose_Intake_{tag}", mesh)
        for m in (mat_hose, mat_brass):
            obj.data.materials.append(m)
        col.objects.link(obj)
        obj.parent = root

    # 2. Brass Y-Hub + ONE unified central pipe rising cleanly into the Well (Sumur) lid center
    bm_sumur = bmesh.new()
    add_cyl(bm_sumur, (junc.x, junc.y, junc.z), 0.25, 0.34, segs=12, mat_idx=1)
    add_cyl(bm_sumur, (junc.x, junc.y, junc.z + 0.19), 0.18, 0.08, segs=12, mat_idx=2)

    add_bezier_hose(
        bm_sumur,
        [
            (0.0, -1.75, 0.36),
            (0.0, -1.60, 1.18),
            (0.0, -1.42, 2.02),
            (0.0, -0.20, 1.86),
        ],
        steps=16,
        r_main=0.16,
        r_rib=0.20,
        mat_idx=0,
    )
    add_cyl(bm_sumur, (0.0, -0.20, 1.82), 0.28, 0.18, segs=12, mat_idx=1)
    add_cyl(bm_sumur, (0.0, -0.20, 1.68), 0.18, 0.26, segs=12, mat_idx=2)
    add_cyl(bm_sumur, (0.0, -0.20, 1.94), 0.22, 0.08, segs=12, mat_idx=3)

    bmesh.ops.recalc_face_normals(bm_sumur, faces=bm_sumur.faces)
    mesh_s = bpy.data.meshes.new("Well_Unified_Sumur_Pipe_Mesh")
    bm_sumur.to_mesh(mesh_s)
    bm_sumur.free()
    obj_s = bpy.data.objects.new("Well_Unified_Sumur_Pipe", mesh_s)
    for m in (mat_hose, mat_brass, mat_dark, mat_cyan):
        obj_s.data.materials.append(m)
    col.objects.link(obj_s)
    obj_s.parent = root

    # 3. Clean Westward Garden Irrigation Hose exiting Pump_L outer West side toward GardenPlot (zero clipping!)
    bm_g = bmesh.new()
    add_cyl(bm_g, (-3.45, -3.05, 0.28), 0.19, 0.16, segs=10, mat_idx=1, rot_euler=(0, math.radians(90), 0))
    add_bezier_hose(
        bm_g,
        [
            (-3.45, -3.05, 0.28),
            (-5.40, -2.55, 0.20),
            (-8.20, -2.00, 0.20),
            (-11.20, -1.65, 0.22),
        ],
        steps=16,
        r_main=0.14,
        r_rib=0.17,
        mat_idx=0,
    )
    add_cyl(bm_g, (-11.20, -1.65, 0.26), 0.24, 0.36, segs=12, mat_idx=1)
    add_cyl(bm_g, (-11.20, -1.65, 0.50), 0.32, 0.14, segs=12, mat_idx=2)

    bmesh.ops.recalc_face_normals(bm_g, faces=bm_g.faces)
    mesh_g = bpy.data.meshes.new("Well_Garden_Hose_Mesh")
    bm_g.to_mesh(mesh_g)
    bm_g.free()
    obj_g = bpy.data.objects.new("Well_Garden_Hose", mesh_g)
    for m in (mat_hose, mat_brass, mat_cyan):
        obj_g.data.materials.append(m)
    col.objects.link(obj_g)
    obj_g.parent = root

    # Render clear 3/4 preview
    scene = bpy.context.scene
    cam = bpy.data.objects.get("PreviewCamera") or scene.camera
    if cam is not None:
        cam.location = Vector((-4.2, -1.2, 5.2))
        target = Vector((-1.2, 5.2, 0.90))
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.camera = cam

    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"

    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.filepath = PREVIEW_IMG
    bpy.ops.render.render(write_still=True)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[patch_ch4_well_pump_hoses] Cleaned {BLEND_PATH} & rendered {PREVIEW_IMG}")


if __name__ == "__main__":
    main()
