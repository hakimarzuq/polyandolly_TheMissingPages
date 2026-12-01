"""
Poly & Olly: The Missing Pages — Blender 4.5 4-Bone Wind Fan Ribbon Kit
=======================================================================
Generates 4-bone rigged craft ribbons (Red, Yellow, Green, Blue + Tie Knot)
inspired by the user's fan-ribbon reference photo and Tearaway aesthetic into:
    Tools/Blender/VFX/WindFan_Ribbons.blend

Features:
  - Smooth double-sided 3D ribbon geometry (1.85m long, 28 lengthwise segments, 4 crosswise)
  - 4 connected deform bones per ribbon: Ribbon_Bone_01 .. Ribbon_Bone_04
  - Smooth overlapping linear vertex weights (sum = 1.0)
  - 2 Actions & NLA tracks:
      * Anim_Ribbon_Sleep (frames 1..30): limp/sleeping pose on fan rim
      * Anim_Ribbon_ActiveWave (frames 40..100): standing upright & waving in updraft

APPROVAL GATE (.agents/rules/blender-approval-gate.md):
  - Saves ONLY Tools/Blender/VFX/WindFan_Ribbons.blend (+ optional preview render in brain/).
  - NEVER exports .fbx to Assets/ until the user inspects and approves the .blend!
"""

import math
import os
import bpy
import bmesh
from mathutils import Vector

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "VFX", "WindFan_Ribbons.blend")
PREVIEW_PATH = r"C:\Users\kurai\.gemini\antigravity\brain\cf1b9506-15f3-4e9e-bb19-7921a3c77563\wind_fan_ribbons_preview.png"

RIBBON_LENGTH = 1.85
RIBBON_BASE_WIDTH = 0.155
RIBBON_TIP_WIDTH = 0.125
RIBBON_THICKNESS = 0.006
LEN_SEGMENTS = 28
CROSS_SEGMENTS = 4


def srgb_hex(hex_str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def make_ribbon_mat(name, hex_color, roughness=0.45, sheen=0.45):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    col = srgb_hex(hex_color)
    bsdf.inputs["Base Color"].default_value = col
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.35
    if "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = sheen
    return mat


def compute_4bone_weights(t):
    """Smooth tent weights across 4 bones centered at t = 0.0, 0.33, 0.66, 1.0."""
    centers = (0.0, 0.3333, 0.6667, 1.0)
    raw = [max(0.0, 1.0 - abs(t - c) / 0.38) for c in centers]
    s = sum(raw)
    if s <= 1e-6:
        return [1.0, 0.0, 0.0, 0.0]
    return [w / s for w in raw]


def build_ribbon_mesh(name, ribbon_mat, knot_mat):
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    # 1. Main ribbon double-sided thin solid grid (along +Z from 0 to RIBBON_LENGTH)
    rows_front = []
    rows_back = []
    half_t = RIBBON_THICKNESS * 0.5

    for iz in range(LEN_SEGMENTS + 1):
        v = iz / float(LEN_SEGMENTS)
        z = v * RIBBON_LENGTH
        half_w = 0.5 * ((1.0 - v) * RIBBON_BASE_WIDTH + v * RIBBON_TIP_WIDTH)
        # Subtle organic ribbon ripple even in rest pose
        y_wave = math.sin(v * math.pi * 2.0) * 0.014 * v
        row_f = []
        row_b = []
        for ix in range(CROSS_SEGMENTS + 1):
            u = ix / float(CROSS_SEGMENTS)
            x = (u - 0.5) * 2.0 * half_w
            # Slight dovetail V-notch at the very tip (iz == LEN_SEGMENTS)
            z_mod = z
            if iz == LEN_SEGMENTS:
                center_dist = 1.0 - abs(u - 0.5) * 2.0
                z_mod -= center_dist * 0.06
            row_f.append(bm.verts.new((x, y_wave - half_t, z_mod)))
            row_b.append(bm.verts.new((x, y_wave + half_t, z_mod)))
        rows_front.append(row_f)
        rows_back.append(row_b)

    bm.verts.ensure_lookup_table()

    def make_quad(verts, mat_idx, uv_coords):
        f = bm.faces.new(verts)
        f.material_index = mat_idx
        for loop, uv in zip(f.loops, uv_coords):
            loop[uv_layer].uv = uv
        return f

    for iz in range(LEN_SEGMENTS):
        v0 = iz / float(LEN_SEGMENTS)
        v1 = (iz + 1) / float(LEN_SEGMENTS)
        for ix in range(CROSS_SEGMENTS):
            u0 = ix / float(CROSS_SEGMENTS)
            u1 = (ix + 1) / float(CROSS_SEGMENTS)
            # Front face
            make_quad(
                (rows_front[iz][ix], rows_front[iz][ix + 1], rows_front[iz + 1][ix + 1], rows_front[iz + 1][ix]),
                0,
                ((u0, v0), (u1, v0), (u1, v1), (u0, v1)),
            )
            # Back face (reversed winding)
            make_quad(
                (rows_back[iz][ix + 1], rows_back[iz][ix], rows_back[iz + 1][ix], rows_back[iz + 1][ix + 1]),
                0,
                ((u1, v0), (u0, v0), (u0, v1), (u1, v1)),
            )

        # Left & Right thin side edges
        make_quad(
            (rows_back[iz][0], rows_front[iz][0], rows_front[iz + 1][0], rows_back[iz + 1][0]),
            0,
            ((0.0, v0), (0.0, v0), (0.0, v1), (0.0, v1)),
        )
        make_quad(
            (rows_front[iz][-1], rows_back[iz][-1], rows_back[iz + 1][-1], rows_front[iz + 1][-1]),
            0,
            ((1.0, v0), (1.0, v0), (1.0, v1), (1.0, v1)),
        )

    # Bottom & Top caps
    for ix in range(CROSS_SEGMENTS):
        u0 = ix / float(CROSS_SEGMENTS)
        u1 = (ix + 1) / float(CROSS_SEGMENTS)
        make_quad(
            (rows_back[0][ix], rows_back[0][ix + 1], rows_front[0][ix + 1], rows_front[0][ix]),
            0,
            ((u0, 0.0), (u1, 0.0), (u1, 0.0), (u0, 0.0)),
        )
        make_quad(
            (rows_front[-1][ix], rows_front[-1][ix + 1], rows_back[-1][ix + 1], rows_back[-1][ix]),
            0,
            ((u0, 1.0), (u1, 1.0), (u1, 1.0), (u0, 1.0)),
        )

    # 2. Small craft tape / knot wrap at base (Z = -0.015 .. 0.055)
    knot_bm = bmesh.new()
    bmesh.ops.create_cube(knot_bm, size=1.0)
    for v in knot_bm.verts:
        v.co.x *= (RIBBON_BASE_WIDTH * 1.18)
        v.co.y *= 0.045
        v.co.z = v.co.z * 0.065 + 0.025
    bmesh.ops.bevel(knot_bm, geom=list(knot_bm.edges), offset=0.008, segments=1, affect="EDGES")
    knot_bm.verts.ensure_lookup_table()

    v_map = {}
    for kv in knot_bm.verts:
        v_map[kv.index] = bm.verts.new(kv.co)
    for kf in knot_bm.faces:
        nf = bm.faces.new([v_map[kv.index] for kv in kf.verts])
        nf.material_index = 1
        for lp in nf.loops:
            lp[uv_layer].uv = (0.5, 0.02)
    knot_bm.free()

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(ribbon_mat)
    mesh.materials.append(knot_mat)
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    mesh.update()
    return mesh


def create_4bone_actions():
    """Creates reusable Sleep and ActiveWave actions for Ribbon_Bone_01..04."""
    # 1. Anim_Ribbon_Sleep (frames 1..30): natural gravity drape curving downward over the fan rim edge
    act_sleep = bpy.data.actions.new(name="Anim_Ribbon_Sleep")
    sleep_poses = [
        ("Ribbon_Bone_01", (math.radians(74.0), 0.0, 0.0)),
        ("Ribbon_Bone_02", (math.radians(38.0), 0.0, math.radians(3.0))),
        ("Ribbon_Bone_03", (math.radians(34.0), 0.0, math.radians(-2.5))),
        ("Ribbon_Bone_04", (math.radians(24.0), 0.0, math.radians(2.0))),
    ]
    for bname, rot in sleep_poses:
        for axis_idx in range(3):
            fc = act_sleep.fcurves.new(data_path=f'pose.bones["{bname}"].rotation_euler', index=axis_idx)
            for frame, amp in ((1, 1.0), (15, 0.985), (30, 1.0)):
                kp = fc.keyframe_points.insert(frame, rot[axis_idx] * amp)
                kp.interpolation = "BEZIER"

    # 2. Anim_Ribbon_ActiveWave (frames 1..60 @ 30fps seamless loop): standing upright + S-wave flutter
    act_wave = bpy.data.actions.new(name="Anim_Ribbon_ActiveWave")
    bone_wave_params = [
        # (bone_name, base_tilt_x_deg, amp_x_deg, amp_z_deg, amp_twist_y_deg, phase_rad)
        ("Ribbon_Bone_01", -4.0, 9.0, 5.0, 4.0, 0.0),
        ("Ribbon_Bone_02", 2.0, 16.0, 8.0, 7.0, -1.1),
        ("Ribbon_Bone_03", -2.0, 24.0, 12.0, 10.0, -2.2),
        ("Ribbon_Bone_04", 0.0, 30.0, 16.0, 12.0, -3.3),
    ]
    num_frames = 60
    sample_frames = list(range(1, num_frames + 1, 5)) + [num_frames]
    for bname, base_x, amp_x, amp_z, amp_y, ph in bone_wave_params:
        fcurves = [
            act_wave.fcurves.new(data_path=f'pose.bones["{bname}"].rotation_euler', index=i)
            for i in range(3)
        ]
        for fr in sample_frames:
            tau = 2.0 * math.pi * ((fr - 1) / float(num_frames - 1))
            rx = math.radians(base_x + amp_x * math.sin(tau + ph))
            ry = math.radians(amp_y * math.sin(tau * 2.0 + ph * 0.7))
            rz = math.radians(amp_z * math.cos(tau + ph * 0.85))
            for idx, val in enumerate((rx, ry, rz)):
                kp = fcurves[idx].keyframe_points.insert(fr, val)
                kp.interpolation = "BEZIER"

    return act_sleep, act_wave


def create_rigged_ribbon(col, name, location, ribbon_mat, knot_mat, act_sleep, act_wave):
    # Armature with 4 connected bones along +Z
    arm_data = bpy.data.armatures.new(f"Arm_{name}")
    arm_data.display_type = "STICK"
    arm_obj = bpy.data.objects.new(f"Rig_{name}", arm_data)
    arm_obj.location = location
    col.objects.link(arm_obj)

    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")
    seg_len = RIBBON_LENGTH / 4.0
    prev_bone = None
    bone_names = []
    for i in range(4):
        bname = f"Ribbon_Bone_{i+1:02d}"
        bone_names.append(bname)
        eb = arm_data.edit_bones.new(bname)
        eb.head = Vector((0.0, 0.0, i * seg_len))
        eb.tail = Vector((0.0, 0.0, (i + 1) * seg_len))
        if prev_bone is not None:
            eb.parent = prev_bone
            eb.use_connect = True
        prev_bone = eb
    bpy.ops.object.mode_set(mode="OBJECT")

    for pb in arm_obj.pose.bones:
        pb.rotation_mode = "XYZ"

    # Push both actions onto NLA tracks (Sleep at 1..30, ActiveWave at 40..100) without HOLD bleed
    anim_data = arm_obj.animation_data_create()
    track_sleep = anim_data.nla_tracks.new()
    track_sleep.name = "Sleep"
    strip_sleep = track_sleep.strips.new("Anim_Ribbon_Sleep", 1, act_sleep)
    strip_sleep.frame_end = 30
    strip_sleep.extrapolation = "NOTHING"

    track_wave = anim_data.nla_tracks.new()
    track_wave.name = "ActiveWave"
    strip_wave = track_wave.strips.new("Anim_Ribbon_ActiveWave", 40, act_wave)
    strip_wave.frame_end = 100
    strip_wave.extrapolation = "NOTHING"

    # Mesh object parented to armature with 4-bone vertex groups
    mesh = build_ribbon_mesh(f"Mesh_{name}", ribbon_mat, knot_mat)
    mesh_obj = bpy.data.objects.new(name, mesh)
    col.objects.link(mesh_obj)
    mesh_obj.parent = arm_obj

    for bname in bone_names:
        mesh_obj.vertex_groups.new(name=bname)

    knot_threshold_z = 0.062
    for vert in mesh.vertices:
        if vert.co.z <= knot_threshold_z and abs(vert.co.y) > 0.004:
            mesh_obj.vertex_groups[bone_names[0]].add([vert.index], 1.0, "REPLACE")
        else:
            t = max(0.0, min(1.0, vert.co.z / RIBBON_LENGTH))
            ws = compute_4bone_weights(t)
            for bname, w in zip(bone_names, ws):
                if w > 0.001:
                    mesh_obj.vertex_groups[bname].add([vert.index], w, "REPLACE")

    mod = mesh_obj.modifiers.new(name="Armature", type="ARMATURE")
    mod.object = arm_obj
    return arm_obj, mesh_obj


def setup_preview_scene(col):
    # Fan rim bar at base (ribbons hang down over its front +Y edge when sleeping)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 1.85
        v.co.y = v.co.y * 0.22 + 0.12
        v.co.z = v.co.z * 0.14 - 0.075
    mesh = bpy.data.meshes.new("Ref_FanRim")
    bm.to_mesh(mesh)
    bm.free()
    mat_ref = make_ribbon_mat("Mat_Ref_SteelRim", "#546E7A", roughness=0.55, sheen=0.0)
    mesh.materials.append(mat_ref)
    ref_obj = bpy.data.objects.new("Ref_FanRim_VisualOnly", mesh)
    col.objects.link(ref_obj)

    # Lighting + Camera framed at 3/4 angle to clearly show downward curve & upright wave
    light_data = bpy.data.lights.new(name="PreviewSun", type="SUN")
    light_data.energy = 3.2
    light_obj = bpy.data.objects.new("PreviewSun", light_data)
    light_obj.rotation_euler = (math.radians(42.0), math.radians(15.0), math.radians(-35.0))
    bpy.context.scene.collection.objects.link(light_obj)

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_obj = bpy.data.objects.new("PreviewCam", cam_data)
    cam_obj.location = (2.15, -2.85, 0.35)
    direction = Vector((0.0, -0.35, -0.30)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(cam_obj)
    bpy.context.scene.camera = cam_obj

    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for sp in area.spaces:
                    if sp.type == "VIEW_3D":
                        sp.shading.type = "MATERIAL"


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.render.fps = 30
    scene.frame_start = 1
    scene.frame_end = 100
    scene.frame_set(15)  # Show downward curved Sleep pose by default on frame 15

    col = bpy.data.collections.new("WindFan_Ribbons")
    scene.collection.children.link(col)

    knot_mat = make_ribbon_mat("Mat_Ribbon_KnotTape", "#EDE7D9", roughness=0.72, sheen=0.1)
    variants = [
        ("WindRibbon_Red", "#E53935", Vector((-0.60, 0.0, 0.0))),
        ("WindRibbon_Yellow", "#FDD835", Vector((-0.20, 0.0, 0.0))),
        ("WindRibbon_Green", "#43A047", Vector((0.20, 0.0, 0.0))),
        ("WindRibbon_Blue", "#1E88E5", Vector((0.60, 0.0, 0.0))),
    ]

    act_sleep, act_wave = create_4bone_actions()
    for name, hex_c, pos in variants:
        rmat = make_ribbon_mat(f"Mat_{name}", hex_c)
        create_rigged_ribbon(col, name, pos, rmat, knot_mat, act_sleep, act_wave)

    setup_preview_scene(col)

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[gen_wind_fan_ribbons] Saved {BLEND_PATH}")

    # Quick preview render for verification
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "CYCLES"
    scene.render.resolution_x = 960
    scene.render.resolution_y = 640
    scene.render.filepath = PREVIEW_PATH
    bpy.ops.render.render(write_still=True)
    print(f"[gen_wind_fan_ribbons] Rendered preview -> {PREVIEW_PATH}")


if __name__ == "__main__":
    main()
