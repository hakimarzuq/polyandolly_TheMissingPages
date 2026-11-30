"""Generator model 3D Blender untuk Fase 1 Chapter 5 Revisi:
Bangunan Kantor Pos ("POS") Papercraft Solid-Color (4 Tampak sesuai Referensi).

Aturan Approval Gate (.agents/rules/blender-approval-gate.md):
- Script ini HANYA menyimpan file editan .blend di Tools/Blender/PosOffice_Building.blend
  dan merender pratinjau PNG ke folder artifact.
- DILARANG mengekspor .fbx/.glb ke Assets/ sebelum user membalas "oke" / "approve".
- Semua material menggunakan SOLID MATTE COLOR (Principled BSDF tanpa tekstur noise).
"""

import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "PosOffice_Building.blend")
ARTIFACT_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"


def srgb_hex_to_linear(hex_str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def ensure_collection(name, parent_col=None):
    if name in bpy.data.collections:
        return bpy.data.collections[name]
    col = bpy.data.collections.new(name)
    target = parent_col if parent_col is not None else bpy.context.scene.collection
    target.children.link(col)
    return col


def link_obj(obj, col=None):
    target = col if col is not None else bpy.context.scene.collection
    if obj.name not in target.objects:
        target.objects.link(obj)
    for c in list(obj.users_collection):
        if c != target:
            c.objects.unlink(obj)
    return obj


def make_solid_mat(name, hex_color, roughness=0.90, specular=0.10):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    lin = srgb_hex_to_linear(hex_color)
    mat.diffuse_color = lin
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = lin
        bsdf.inputs["Roughness"].default_value = roughness
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = specular
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = 0.0
    return mat


def create_materials():
    return {
        "kraft": make_solid_mat("Mat_Pos_Kraft", "#B5895A", roughness=0.92),
        "kraft_light": make_solid_mat("Mat_Pos_KraftLight", "#C69A6B", roughness=0.91),
        "kraft_dark": make_solid_mat("Mat_Pos_KraftDark", "#8A603A", roughness=0.93),
        "red": make_solid_mat("Mat_Pos_Red", "#C8423B", roughness=0.88),
        "salmon": make_solid_mat("Mat_Pos_Salmon", "#DD665B", roughness=0.88),
        "crimson": make_solid_mat("Mat_Pos_Crimson", "#9C2F2A", roughness=0.90),
        "blue": make_solid_mat("Mat_Pos_Blue", "#2E6FB2", roughness=0.88),
        "blue_dark": make_solid_mat("Mat_Pos_BlueDark", "#1D4E83", roughness=0.90),
        "blue_light": make_solid_mat("Mat_Pos_BlueLight", "#72B2E8", roughness=0.85),
        "navy": make_solid_mat("Mat_Pos_Navy", "#122338", roughness=0.85),
        "yellow": make_solid_mat("Mat_Pos_Yellow", "#E8BD35", roughness=0.88),
        "tan": make_solid_mat("Mat_Pos_Tan", "#D9B356", roughness=0.90),
        "green_sign": make_solid_mat("Mat_Pos_GreenSign", "#84A352", roughness=0.90),
        "mint_tile": make_solid_mat("Mat_Pos_MintTile", "#C3D8C0", roughness=0.90),
        "olive_tile": make_solid_mat("Mat_Pos_OliveTile", "#C6B442", roughness=0.90),
        "white": make_solid_mat("Mat_Pos_White", "#F2EFE9", roughness=0.90),
    }


def make_mesh_obj(name, bm, mat, parent, col, loc=(0, 0, 0), rot=(0, 0, 0)):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    if mat is not None:
        obj.data.materials.append(mat)
    obj.parent = parent
    link_obj(obj, col)
    return obj


def add_box(name, size, loc, mat, parent, col, rot=(0, 0, 0), bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0.0:
        bmesh.ops.bevel(
            bm,
            geom=list(bm.edges),
            offset=bevel,
            segments=2,
            affect="EDGES",
            clamp_overlap=True,
        )
    return make_mesh_obj(name, bm, mat, parent, col, loc=loc, rot=rot)


def add_rounded_slab(name, width, depth, height, radius, loc, mat, parent, col, segs=6):
    bm = bmesh.new()
    hw = width * 0.5
    hd = depth * 0.5
    r = min(radius, hw * 0.48, hd * 0.48)
    corners = [
        (hw - r, hd - r, 0.0, math.pi * 0.5),
        (-hw + r, hd - r, math.pi * 0.5, math.pi),
        (-hw + r, -hd + r, math.pi, math.pi * 1.5),
        (hw - r, -hd + r, math.pi * 1.5, math.pi * 2.0),
    ]
    pts = []
    for cx, cy, a0, a1 in corners:
        for i in range(segs + 1):
            ang = a0 + (a1 - a0) * (i / segs)
            pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
    bot_verts = [bm.verts.new((x, y, 0.0)) for (x, y) in pts]
    top_verts = [bm.verts.new((x, y, height)) for (x, y) in pts]
    bm.faces.new(list(reversed(bot_verts)))
    bm.faces.new(top_verts)
    n = len(pts)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([bot_verts[i], bot_verts[j], top_verts[j], top_verts[i]])
    return make_mesh_obj(name, bm, mat, parent, col, loc=loc)


def add_gable_prism(name, width, depth, wall_h, peak_h, loc, mat, parent, col):
    """Pentagonal gable house core spanning X: [-w/2..+w/2], Y: [-d/2..+d/2], Z: [0..peak_h]."""
    bm = bmesh.new()
    hw = width * 0.5
    hd = depth * 0.5
    profile = [
        (-hd, 0.0),
        (hd, 0.0),
        (hd, wall_h),
        (0.0, peak_h),
        (-hd, wall_h),
    ]
    left_v = [bm.verts.new((-hw, y, z)) for (y, z) in profile]
    right_v = [bm.verts.new((hw, y, z)) for (y, z) in profile]
    bm.faces.new(list(reversed(left_v)))
    bm.faces.new(right_v)
    n = len(profile)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([left_v[i], left_v[j], right_v[j], right_v[i]])
    return make_mesh_obj(name, bm, mat, parent, col, loc=loc)


def add_scalloped_shingle(name, width, length, thickness, loc, rot, mat, parent, col):
    """Rounded-bottom papercraft shingle lying in local XY, rounded tip at -Y, thickness along Z."""
    bm = bmesh.new()
    hw = width * 0.5
    top_y = length * 0.5
    arc_r = hw * 0.96
    arc_cy = -length * 0.5 + arc_r
    pts = [(-hw, top_y), (hw, top_y), (hw, arc_cy)]
    segs = 8
    for i in range(1, segs):
        ang = -math.pi * (i / segs)
        pts.append((math.cos(ang) * hw, arc_cy + math.sin(ang) * arc_r))
    pts.append((-hw, arc_cy))

    bot = [bm.verts.new((x, y, -thickness * 0.5)) for (x, y) in pts]
    top = [bm.verts.new((x, y, thickness * 0.5)) for (x, y) in pts]
    bm.faces.new(list(reversed(bot)))
    bm.faces.new(top)
    n = len(pts)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([bot[i], bot[j], top[j], top[i]])
    return make_mesh_obj(name, bm, mat, parent, col, loc=loc, rot=rot)


def add_bold_letter_mesh(letter, height, depth, loc, rot, mat, parent, col):
    """Build crisp bold 3D mesh letters 'P', 'O', 'S' using procedural thick curves/segments."""
    bm = bmesh.new()

    def add_seg_bar(p0, p1, w, d):
        v0 = Vector((p0[0], 0.0, p0[1]))
        v1 = Vector((p1[0], 0.0, p1[1]))
        dv = v1 - v0
        L = dv.length
        if L < 1e-5:
            return
        mid = (v0 + v1) * 0.5
        ang = math.atan2(dv.z, dv.x)
        sub = bmesh.new()
        bmesh.ops.create_cube(sub, size=1.0)
        bmesh.ops.scale(sub, vec=(L + w * 0.12, d, w), verts=sub.verts)
        bmesh.ops.rotate(sub, matrix=Matrix.Rotation(-ang, 3, "Y"), verts=sub.verts)
        bmesh.ops.translate(sub, vec=mid, verts=sub.verts)
        temp_mesh = bpy.data.meshes.new("_tmp_seg")
        sub.to_mesh(temp_mesh)
        sub.free()
        bm.from_mesh(temp_mesh)
        bpy.data.meshes.remove(temp_mesh)

    def add_arc_ring(cx, cz, rx, rz, a0, a1, stroke, d, steps=14):
        hy = d * 0.5
        hw = stroke * 0.5
        for i in range(steps):
            t0 = a0 + (a1 - a0) * (i / steps)
            t1 = a0 + (a1 - a0) * ((i + 1) / steps)
            in0 = (cx + math.cos(t0) * (rx - hw), cz + math.sin(t0) * (rz - hw))
            out0 = (cx + math.cos(t0) * (rx + hw), cz + math.sin(t0) * (rz + hw))
            in1 = (cx + math.cos(t1) * (rx - hw), cz + math.sin(t1) * (rz - hw))
            out1 = (cx + math.cos(t1) * (rx + hw), cz + math.sin(t1) * (rz + hw))
            f0 = bm.verts.new((in0[0], -hy, in0[1]))
            f1 = bm.verts.new((out0[0], -hy, out0[1]))
            f2 = bm.verts.new((out1[0], -hy, out1[1]))
            f3 = bm.verts.new((in1[0], -hy, in1[1]))
            b0 = bm.verts.new((in0[0], hy, in0[1]))
            b1 = bm.verts.new((out0[0], hy, out0[1]))
            b2 = bm.verts.new((out1[0], hy, out1[1]))
            b3 = bm.verts.new((in1[0], hy, in1[1]))
            bm.faces.new([f0, f1, f2, f3])
            bm.faces.new([b3, b2, b1, b0])
            bm.faces.new([f1, b1, b2, f2])
            bm.faces.new([f3, b3, b0, f0])
            if i == 0:
                bm.faces.new([f0, b0, b1, f1])
            if i == steps - 1:
                bm.faces.new([f2, b2, b3, f3])

    s = height
    stroke = s * 0.25

    if letter == "P":
        stem_x = -s * 0.22
        add_seg_bar((stem_x, -s * 0.48), (stem_x, s * 0.48), stroke, depth)
        add_seg_bar((stem_x, s * 0.36), (s * 0.08, s * 0.36), stroke, depth)
        add_seg_bar((stem_x, -s * 0.04), (s * 0.08, -s * 0.04), stroke, depth)
        add_arc_ring(s * 0.06, s * 0.16, s * 0.22, s * 0.20, -math.pi * 0.5, math.pi * 0.5, stroke, depth, steps=12)
    elif letter == "O":
        add_arc_ring(0.0, 0.0, s * 0.28, s * 0.36, 0.0, math.pi * 2.0, stroke, depth, steps=22)
    elif letter == "S":
        add_arc_ring(0.0, s * 0.19, s * 0.22, s * 0.17, math.radians(15), math.radians(270), stroke * 0.96, depth, steps=14)
        add_arc_ring(0.0, -s * 0.19, s * 0.23, s * 0.17, math.radians(-165), math.radians(90), stroke * 0.96, depth, steps=14)

    return make_mesh_obj(f"POS_Letter_{letter}", bm, mat, parent, col, loc=loc, rot=rot)


def add_tapered_bin(name, bot_w, bot_d, top_w, top_d, h, wall_t, loc, mat_out, parent, col):
    """Flared open-top cardboard mail bin (Tampak Kanan right corner)."""
    bm = bmesh.new()
    bw, bd = bot_w * 0.5, bot_d * 0.5
    tw, td = top_w * 0.5, top_d * 0.5
    ibw, ibd = bw - wall_t, bd - wall_t
    itw, itd = tw - wall_t, td - wall_t

    ob = [bm.verts.new((-bw, -bd, 0)), bm.verts.new((bw, -bd, 0)), bm.verts.new((bw, bd, 0)), bm.verts.new((-bw, bd, 0))]
    ot = [bm.verts.new((-tw, -td, h)), bm.verts.new((tw, -td, h)), bm.verts.new((tw, td, h)), bm.verts.new((-tw, td, h))]
    it = [bm.verts.new((-itw, -itd, h)), bm.verts.new((itw, -itd, h)), bm.verts.new((itw, itd, h)), bm.verts.new((-itw, itd, h))]
    ib = [bm.verts.new((-ibw, -ibd, wall_t)), bm.verts.new((ibw, -ibd, wall_t)), bm.verts.new((ibw, ibd, wall_t)), bm.verts.new((-ibw, ibd, wall_t))]

    bm.faces.new(list(reversed(ob)))
    bm.faces.new(ib)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new([ob[i], ob[j], ot[j], ot[i]])
        bm.faces.new([ot[i], ot[j], it[j], it[i]])
        bm.faces.new([it[i], it[j], ib[j], ib[i]])

    return make_mesh_obj(name, bm, mat_out, parent, col, loc=loc)


def build_pos_office():
    clear_scene()
    mats = create_materials()

    col_base = ensure_collection("01_Base_And_MainBody")
    col_roof = ensure_collection("02_Roof_Shingles_And_POS_Sign")
    col_left = ensure_collection("03_Left_Slanted_Stall")
    col_right = ensure_collection("04_Right_Lockers_Awning_And_MailBin")
    col_front = ensure_collection("05_Front_Kiosk_And_Parcels")

    root = bpy.data.objects.new("PosOffice_Root", None)
    root.empty_display_type = "PLAIN_AXES"
    root.empty_display_size = 1.0
    link_obj(root, bpy.context.scene.collection)

    # =========================================================================
    # 1. BASE PLATFORM & MAIN GABLE HOUSE BODY
    # =========================================================================
    base_top_z = 0.22
    add_rounded_slab(
        "Pos_Base_BottomLayer",
        width=6.80,
        depth=5.10,
        height=0.09,
        radius=0.55,
        loc=(0.0, 0.0, 0.0),
        mat=mats["kraft"],
        parent=root,
        col=col_base,
    )
    add_rounded_slab(
        "Pos_Base_CorrugatedSeam",
        width=6.72,
        depth=5.02,
        height=0.035,
        radius=0.53,
        loc=(0.0, 0.0, 0.09),
        mat=mats["kraft_dark"],
        parent=root,
        col=col_base,
    )
    add_rounded_slab(
        "Pos_Base_TopLayer",
        width=6.80,
        depth=5.10,
        height=0.095,
        radius=0.55,
        loc=(0.0, 0.0, 0.125),
        mat=mats["kraft_light"],
        parent=root,
        col=col_base,
    )

    # Main gable house dimensions (proportioned faithfully to all 4 views!)
    W = 4.30
    D = 3.16
    H_wall = 2.45
    H_peak = 4.42  # roof rise = 1.97 m over half-depth 1.58 m -> pitch ~51.3 deg

    add_gable_prism(
        "Pos_MainBody_GableCore",
        width=W,
        depth=D,
        wall_h=H_wall,
        peak_h=H_peak,
        loc=(0.0, 0.0, base_top_z),
        mat=mats["kraft"],
        parent=root,
        col=col_base,
    )

    # Front facade wall color panels (Y = -D/2 = -1.58)
    front_y = -D * 0.5 - 0.035
    panel_t = 0.07

    # Far-left crimson backdrop behind left stall (X: -2.16 .. -1.28)
    add_box(
        "Pos_FrontWall_CrimsonLeft",
        (0.90, panel_t, H_wall),
        (-1.72, front_y, base_top_z + H_wall * 0.5),
        mats["crimson"],
        root,
        col_base,
    )

    # Cobalt Blue front wall frame around doorway (X: -1.26 .. +0.52)
    door_x0, door_x1 = -0.94, 0.22
    door_h = 1.84
    blue_x0, blue_x1 = -1.26, 0.52

    lw = door_x0 - blue_x0
    add_box(
        "Pos_FrontWall_Blue_Left",
        (lw, panel_t + 0.05, H_wall),
        (blue_x0 + lw * 0.5, front_y - 0.02, base_top_z + H_wall * 0.5),
        mats["blue"],
        root,
        col_base,
    )
    rw = blue_x1 - door_x1
    add_box(
        "Pos_FrontWall_Blue_Right",
        (rw, panel_t + 0.05, H_wall),
        (door_x1 + rw * 0.5, front_y - 0.02, base_top_z + H_wall * 0.5),
        mats["blue"],
        root,
        col_base,
    )
    th = H_wall - door_h
    add_box(
        "Pos_FrontWall_Blue_Header",
        (door_x1 - door_x0, panel_t + 0.05, th),
        ((door_x0 + door_x1) * 0.5, front_y - 0.02, base_top_z + door_h + th * 0.5),
        mats["blue"],
        root,
        col_base,
    )

    # Recessed Door Leaf, Dark Navy Window & Light Sky Blue Handle
    door_cx = (door_x0 + door_x1) * 0.5
    door_w = door_x1 - door_x0
    add_box(
        "Pos_FrontDoor_Leaf",
        (door_w - 0.04, 0.06, door_h - 0.04),
        (door_cx, front_y + 0.05, base_top_z + (door_h - 0.04) * 0.5),
        mats["blue_dark"],
        root,
        col_base,
    )
    add_box(
        "Pos_FrontDoor_WindowFrame",
        (door_w - 0.28, 0.05, 0.62),
        (door_cx, front_y + 0.02, base_top_z + 1.35),
        mats["navy"],
        root,
        col_base,
    )
    add_box(
        "Pos_FrontDoor_WindowSill",
        (door_w - 0.26, 0.06, 0.07),
        (door_cx, front_y + 0.01, base_top_z + 1.02),
        mats["blue"],
        root,
        col_base,
    )
    add_box(
        "Pos_FrontDoor_Handle",
        (0.11, 0.08, 0.24),
        (door_x1 - 0.18, front_y - 0.01, base_top_z + 0.70),
        mats["blue_light"],
        root,
        col_base,
    )

    # Mustard Yellow front-right wall panel (X: +0.52 .. +2.16)
    yel_w = 2.16 - blue_x1
    add_box(
        "Pos_FrontWall_YellowRight",
        (yel_w, panel_t, H_wall),
        (blue_x1 + yel_w * 0.5, front_y, base_top_z + H_wall * 0.5),
        mats["yellow"],
        root,
        col_base,
    )

    # =========================================================================
    # 2. PITCHED SCALLOPED SHINGLE ROOF & "POS" SIGNBOARD
    # =========================================================================
    roof_w = W + 0.78  # 5.08 m eaves width across X
    ridge_z = base_top_z + H_peak + 0.02
    eave_y = D * 0.5 + 0.42  # 2.00 m horizontal reach front & back
    roof_rise = H_peak - H_wall  # 1.97 m
    roof_run = D * 0.5  # 1.58 m
    pitch_angle = math.atan2(roof_rise, roof_run)  # ~51.3 deg
    slope_full_len = eave_y / math.cos(pitch_angle)  # ~3.19 m along slope

    # Front & Back roof kraft backing boards sitting flush on gable slopes
    for side_name, sign in [("Front", -1.0), ("Back", 1.0)]:
        mid_s = slope_full_len * 0.50
        my = sign * mid_s * math.cos(pitch_angle)
        mz = ridge_z - mid_s * math.sin(pitch_angle)
        rot_x = -sign * pitch_angle
        add_box(
            f"Pos_Roof_Backing_{side_name}",
            (roof_w, slope_full_len, 0.10),
            (0.0, my, mz),
            mats["kraft_dark"],
            root,
            col_roof,
            rot=(rot_x, 0.0, 0.0),
        )

    # 5 rows x 11 columns of chunky rounded scalloped shingles (matches Tampak Depan & Tampak Atas!)
    palette_map = {"R": mats["red"], "S": mats["salmon"], "K": mats["kraft_light"]}
    front_pattern = [
        "KRSSKRRSSKR",
        "SSKRSSKRSSK",
        "RKRRKSSKRSR",
        "KSSKRSSKRRK",
        "KRRSSKRSSKK",
    ]
    back_pattern = [
        "KRRSSKRRSSK",
        "SSKRRSSKRRS",
        "RKSSKRRSSKR",
        "KRRSKSSKRRK",
        "KSSKRRSSKRK",
    ]

    n_rows = 5
    n_cols = 11
    shingle_w = (roof_w - 0.04) / n_cols
    shingle_len = 0.72
    shingle_t = 0.055

    for side_name, sign, pat in [("Front", -1.0, front_pattern), ("Back", 1.0, back_pattern)]:
        n_vec = Vector((0.0, sign * math.sin(pitch_angle), math.cos(pitch_angle)))
        t_down = Vector((0.0, sign * math.cos(pitch_angle), -math.sin(pitch_angle)))

        for r in range(n_rows):
            s_dist = 0.52 + r * ((slope_full_len - 0.72) / (n_rows - 1))
            layer_lift = 0.08 + (n_rows - 1 - r) * 0.010
            stagger = (0.14 * shingle_w) if (r % 2 == 1) else 0.0

            row_str = pat[r % len(pat)]
            for c in range(n_cols):
                cx = -roof_w * 0.5 + (c + 0.5) * shingle_w + (stagger if c < n_cols - 1 else 0.0)
                if c == 0 and stagger > 0:
                    cx -= stagger * 0.5
                pos = Vector((cx, 0.0, ridge_z)) + t_down * s_dist + n_vec * layer_lift

                # NOTE: In XYZ Euler, rot_x runs BEFORE rot_z.
                # Positive rot_x tilts local -Y downward; then rot_z=pi mirrors it onto the BACK slope!
                if sign < 0:
                    rot = (pitch_angle - math.radians(3.5), 0.0, 0.0)
                else:
                    rot = (pitch_angle - math.radians(3.5), 0.0, math.pi)

                mat_key = row_str[c % len(row_str)]
                add_scalloped_shingle(
                    f"Shingle_{side_name}_R{r}_C{c}",
                    width=shingle_w * 0.96,
                    length=shingle_len,
                    thickness=shingle_t,
                    loc=pos,
                    rot=rot,
                    mat=palette_map[mat_key],
                    parent=root,
                    col=col_roof,
                )

    # Flush folded ridge cap tabs along the roof peak (Tampak Atas alternating Red/Salmon/Kraft rectangles)
    ridge_pattern = "KRSSKRKRSS"
    n_ridge = len(ridge_pattern)
    ridge_tab_w = (roof_w - 0.06) / n_ridge
    for i, ch in enumerate(ridge_pattern):
        rx = -roof_w * 0.5 + 0.03 + (i + 0.5) * ridge_tab_w
        mat_tab = palette_map[ch]
        add_box(
            f"Roof_RidgeCap_Top_{i}",
            (ridge_tab_w * 0.94, 0.28, 0.075),
            (rx, 0.0, ridge_z + 0.065),
            mat_tab,
            root,
            col_roof,
        )
        for s_tag, sign in [("F", -1.0), ("B", 1.0)]:
            n_vec = Vector((0.0, sign * math.sin(pitch_angle), math.cos(pitch_angle)))
            t_down = Vector((0.0, sign * math.cos(pitch_angle), -math.sin(pitch_angle)))
            flap_pos = Vector((rx, 0.0, ridge_z)) + t_down * 0.24 + n_vec * 0.095
            add_box(
                f"Roof_RidgeCap_{s_tag}_{i}",
                (ridge_tab_w * 0.94, 0.46, 0.065),
                flap_pos,
                mat_tab,
                root,
                col_roof,
                rot=(-sign * pitch_angle, 0.0, 0.0),
            )

    # "POS" Signboard mounted cleanly ABOVE front roof shingles (zero clipping, readable from Front AND Top!)
    sign_root = bpy.data.objects.new("Pos_Signboard_Root", None)
    sign_root.parent = root
    n_front = Vector((0.0, -math.sin(pitch_angle), math.cos(pitch_angle)))
    t_front_down = Vector((0.0, -math.cos(pitch_angle), -math.sin(pitch_angle)))
    # Anchor at ~48% down the front slope, lifted proudly outside the shingles
    sign_anchor = Vector((0.04, 0.0, ridge_z)) + t_front_down * 1.50 + n_front * 0.25
    sign_root.location = sign_anchor
    # Negative X rotation tilts top (+Z) backward (+Y) along the roof slope so P-O-S reads clearly from Front AND Top!
    sign_root.rotation_euler = (math.radians(-30.0), 0.0, 0.0)
    link_obj(sign_root, col_roof)

    # Kraft support wedges behind the signboard connecting smoothly to roof surface
    for wx in (-0.95, 0.95):
        add_box(
            f"Pos_Sign_SupportBracket_{'L' if wx < 0 else 'R'}",
            (0.14, 0.34, 0.50),
            (wx, 0.20, 0.02),
            mats["kraft"],
            sign_root,
            col_roof,
            rot=(math.radians(12.0), 0.0, 0.0),
        )

    # Olive/Sage Green backing plate + kraft back sheet
    add_box(
        "Pos_Sign_BackKraft",
        (2.86, 0.06, 1.18),
        (0.0, 0.06, 0.0),
        mats["kraft"],
        sign_root,
        col_roof,
    )
    add_box(
        "Pos_Sign_GreenPlate",
        (2.82, 0.08, 1.14),
        (0.0, 0.0, 0.0),
        mats["green_sign"],
        sign_root,
        col_roof,
    )

    # Three square letter cards + crisp 3D extruded letters P, O, S
    letter_specs = [
        ("P", -0.88, mats["tan"], mats["red"], math.radians(2.5)),
        ("O", 0.00, mats["mint_tile"], mats["blue"], math.radians(-1.5)),
        ("S", 0.88, mats["olive_tile"], mats["crimson"], math.radians(2.0)),
    ]
    for ch, lx, tile_mat, letter_mat, tilt_y in letter_specs:
        add_box(
            f"Pos_Sign_Tile_{ch}",
            (0.80, 0.055, 0.88),
            (lx, -0.055, 0.0),
            tile_mat,
            sign_root,
            col_roof,
            rot=(0.0, tilt_y, 0.0),
        )
        add_bold_letter_mesh(
            ch,
            height=0.70,
            depth=0.08,
            loc=(lx, -0.115, 0.0),
            rot=(0.0, tilt_y, 0.0),
            mat=letter_mat,
            parent=sign_root,
            col=col_roof,
        )

    # =========================================================================
    # 3. LEFT SLANTED SIDE STALL (Tampak Depan Left & Tampak Kiri)
    # =========================================================================
    left_stall = bpy.data.objects.new("Pos_LeftStall_Root", None)
    left_stall.parent = root
    left_stall.location = (-2.50, -0.58, base_top_z)
    left_stall.rotation_euler = (0.0, math.radians(-11.0), 0.0)
    link_obj(left_stall, col_left)

    # Lower counter box:
    # From Tampak Depan (-Y): LEFT half is Coral Red, RIGHT half (closer to house) is Kraft!
    # From Tampak Kiri (-X): LEFT half (+Y rear) is Coral Red, RIGHT half (-Y front) is Kraft!
    # Build two neat blocks so BOTH views show Red on left and Kraft on right!
    add_box(
        "LeftStall_LowerBox_RedOuter",
        (0.54, 1.15, 0.66),
        (-0.24, 0.14, 0.33),
        mats["red"],
        left_stall,
        col_left,
    )
    add_box(
        "LeftStall_LowerBox_RedFrontLeft",
        (0.46, 0.56, 0.66),
        (-0.28, -0.68, 0.33),
        mats["red"],
        left_stall,
        col_left,
    )
    add_box(
        "LeftStall_LowerBox_KraftInner",
        (0.44, 0.60, 0.66),
        (0.16, -0.66, 0.33),
        mats["kraft"],
        left_stall,
        col_left,
    )
    add_box(
        "LeftStall_LowerBox_KraftSide",
        (0.36, 1.05, 0.66),
        (0.16, 0.14, 0.33),
        mats["kraft"],
        left_stall,
        col_left,
    )
    add_box(
        "LeftStall_CounterTop",
        (0.96, 1.78, 0.07),
        (-0.06, -0.14, 0.69),
        mats["kraft_dark"],
        left_stall,
        col_left,
    )

    # Cobalt Blue vertical pillars & top headers
    for tag, py in [("Front", -0.88), ("Rear", 0.56)]:
        add_box(
            f"LeftStall_BluePost_Outer_{tag}",
            (0.16, 0.16, 1.38),
            (-0.44, py, 1.38),
            mats["blue"],
            left_stall,
            col_left,
        )
        add_box(
            f"LeftStall_BluePost_Inner_{tag}",
            (0.15, 0.15, 1.50),
            (0.28, py, 1.44),
            mats["blue"],
            left_stall,
            col_left,
        )
    add_box(
        "LeftStall_BlueHeader_Outer",
        (0.17, 1.62, 0.18),
        (-0.44, -0.16, 1.98),
        mats["blue"],
        left_stall,
        col_left,
    )
    add_box(
        "LeftStall_BlueHeader_Front",
        (0.84, 0.16, 0.18),
        (-0.08, -0.88, 2.02),
        mats["blue"],
        left_stall,
        col_left,
    )
    add_box(
        "LeftStall_BlueHeader_Rear",
        (0.84, 0.16, 0.18),
        (-0.08, 0.56, 2.02),
        mats["blue"],
        left_stall,
        col_left,
    )

    # Warm Yellow-Tan horizontal shelf bars
    for sz_idx, sz in enumerate([1.18, 1.62]):
        add_box(
            f"LeftStall_ShelfBar_Outer_{sz_idx}",
            (0.14, 1.44, 0.16),
            (-0.42, -0.16, sz),
            mats["tan"],
            left_stall,
            col_left,
        )
        add_box(
            f"LeftStall_ShelfBar_Front_{sz_idx}",
            (0.74, 0.14, 0.16),
            (-0.08, -0.86, sz),
            mats["tan"],
            left_stall,
            col_left,
        )
    add_box(
        "LeftStall_InnerShelfFloor",
        (0.68, 1.38, 0.06),
        (-0.08, -0.16, 1.11),
        mats["kraft_dark"],
        left_stall,
        col_left,
    )

    # Parcels & rolled tubes sitting inside the left stall
    add_box(
        "LeftStall_Parcel_Yellow",
        (0.38, 0.36, 0.34),
        (-0.06, -0.46, 0.89),
        mats["yellow"],
        left_stall,
        col_left,
    )
    add_box(
        "LeftStall_Parcel_Kraft",
        (0.36, 0.42, 0.32),
        (-0.06, 0.02, 0.88),
        mats["kraft_light"],
        left_stall,
        col_left,
    )
    add_box(
        "LeftStall_Parcel_Blue",
        (0.32, 0.28, 0.30),
        (-0.08, 0.36, 0.87),
        mats["blue_dark"],
        left_stall,
        col_left,
    )

    # Mini slanted roof on left stall with properly oriented Coral Red scalloped shingles!
    stall_roof_pitch = math.radians(17.0)
    roof_center = Vector((-0.14, -0.16, 2.18))
    add_box(
        "LeftStall_Roof_Backing",
        (1.24, 1.90, 0.08),
        roof_center,
        mats["kraft_dark"],
        left_stall,
        col_left,
        rot=(0.0, -stall_roof_pitch, 0.0),
    )
    # Normal & down-slope tangent for left stall roof (slopes down toward -X)
    sn = Vector((-math.sin(stall_roof_pitch), 0.0, math.cos(stall_roof_pitch)))
    st_down = Vector((-math.cos(stall_roof_pitch), 0.0, -math.sin(stall_roof_pitch)))
    for r in range(3):
        s_off = -0.34 + r * 0.34  # from upper (+X) to lower (-X)
        lift = 0.072 + (2 - r) * 0.009
        for c in range(5):
            ry = -0.92 + c * 0.38
            pos = Vector((roof_center.x, ry, roof_center.z)) + st_down * s_off + sn * lift
            smat = mats["red"] if (r + c) % 3 != 1 else mats["salmon"]
            # In XYZ Euler: rot_x tilts local -Y down, then rot_z = -pi/2 rotates local -Y to -X!
            add_scalloped_shingle(
                f"LeftStall_Shingle_{r}_{c}",
                width=0.37,
                length=0.44,
                thickness=0.05,
                loc=pos,
                rot=(stall_roof_pitch - math.radians(2.5), 0.0, -math.pi * 0.5),
                mat=smat,
                parent=left_stall,
                col=col_left,
            )

    # =========================================================================
    # 4. RIGHT SIDE: 5-STRIPE AWNING, 3x2 MAIL LOCKERS, & OVERFLOWING MAIL BIN
    # =========================================================================
    right_x = W * 0.5  # +2.15

    # 4A. 5-Stripe Slanted Awning Canopy (Red, White, Yellow, Blue, Red from -Y to +Y)
    awning_colors = [mats["red"], mats["white"], mats["yellow"], mats["blue"], mats["red"]]
    awning_total_y = 2.08
    stripe_y = awning_total_y / 5.0
    awning_y0 = -1.16
    awning_pitch = math.radians(24.0)

    for i, smat in enumerate(awning_colors):
        cy = awning_y0 + (i + 0.5) * stripe_y
        add_box(
            f"RightAwning_Stripe_{i}",
            (0.92, stripe_y - 0.004, 0.08),
            (right_x + 0.42, cy, base_top_z + 2.18),
            smat,
            root,
            col_right,
            rot=(0.0, awning_pitch, 0.0),
        )
        add_box(
            f"RightAwning_Valance_{i}",
            (0.06, stripe_y - 0.004, 0.22),
            (right_x + 0.84, cy, base_top_z + 1.90),
            smat,
            root,
            col_right,
        )

    # 4B. 3x2 PO Box Mail Locker Rack on Red Frame/Legs
    locker_w_y = 1.92
    locker_d_x = 0.68
    locker_h = 1.34
    locker_cy = -0.12
    locker_cx = right_x + locker_d_x * 0.5
    leg_h = 0.24

    add_box(
        "RightLockers_RedCabinet",
        (locker_d_x, locker_w_y, locker_h),
        (locker_cx, locker_cy, base_top_z + leg_h + locker_h * 0.5),
        mats["red"],
        root,
        col_right,
    )
    for ly in (locker_cy - locker_w_y * 0.46, locker_cy + locker_w_y * 0.46):
        for lx in (right_x + 0.08, right_x + locker_d_x - 0.08):
            add_box(
                f"RightLockers_Leg_{lx:.1f}_{ly:.1f}",
                (0.11, 0.11, leg_h),
                (lx, ly, base_top_z + leg_h * 0.5),
                mats["red"],
                root,
                col_right,
            )

    locker_grid = [
        (1, 0, mats["kraft_light"]),
        (1, 1, mats["yellow"]),
        (1, 2, mats["kraft_light"]),
        (0, 0, mats["kraft_light"]),
        (0, 1, mats["blue"]),
        (0, 2, mats["yellow"]),
    ]
    cell_y = (locker_w_y - 0.16) / 3.0
    cell_z = (locker_h - 0.16) / 2.0
    for r, c, door_mat in locker_grid:
        dy = (locker_cy - locker_w_y * 0.5 + 0.08) + (c + 0.5) * cell_y
        dz = (base_top_z + leg_h + 0.08) + (r + 0.5) * cell_z
        add_box(
            f"RightLocker_Door_R{r}_C{c}",
            (0.06, cell_y - 0.06, cell_z - 0.06),
            (right_x + locker_d_x + 0.02, dy, dz),
            door_mat,
            root,
            col_right,
        )
        add_box(
            f"RightLocker_Slot_R{r}_C{c}",
            (0.04, cell_y * 0.48, 0.065),
            (right_x + locker_d_x + 0.045, dy, dz + cell_z * 0.22),
            mats["navy"],
            root,
            col_right,
        )
        add_box(
            f"RightLocker_Tag_R{r}_C{c}",
            (0.03, cell_y * 0.30, 0.09),
            (right_x + locker_d_x + 0.04, dy, dz - cell_z * 0.08),
            mats["white"] if door_mat != mats["yellow"] else mats["kraft_dark"],
            root,
            col_right,
        )

    # Parcels & folded white letters sitting on top of the locker cabinet
    rack_top_z = base_top_z + leg_h + locker_h
    add_box(
        "RightLockerTop_KraftBox",
        (0.42, 0.44, 0.28),
        (right_x + 0.34, -0.74, rack_top_z + 0.14),
        mats["kraft_light"],
        root,
        col_right,
        rot=(0.0, 0.0, math.radians(6)),
    )
    add_box(
        "RightLockerTop_YellowBox",
        (0.38, 0.40, 0.22),
        (right_x + 0.32, -0.14, rack_top_z + 0.11),
        mats["yellow"],
        root,
        col_right,
        rot=(0.0, 0.0, math.radians(-5)),
    )
    add_box(
        "RightLockerTop_WhiteLetters1",
        (0.46, 0.46, 0.15),
        (right_x + 0.34, 0.44, rack_top_z + 0.075),
        mats["white"],
        root,
        col_right,
        rot=(0.0, 0.0, math.radians(10)),
    )
    add_box(
        "RightLockerTop_WhiteLetters2",
        (0.34, 0.40, 0.09),
        (right_x + 0.36, 0.48, rack_top_z + 0.19),
        mats["white"],
        root,
        col_right,
        rot=(math.radians(8), math.radians(-10), math.radians(-12)),
    )

    # 4C. Overflowing Cardboard Mail Basket at Rear-Right Corner (clean envelopes sticking out top, zero wall clipping!)
    bin_cx = right_x + 0.48
    bin_cy = 1.56
    bin_h = 0.76
    add_tapered_bin(
        "Pos_Right_MailBin",
        bot_w=0.68,
        bot_d=0.82,
        top_w=0.84,
        top_d=1.00,
        h=bin_h,
        wall_t=0.06,
        loc=(bin_cx, bin_cy, base_top_z),
        mat_out=mats["kraft"],
        parent=root,
        col=col_right,
    )
    # Crisp protruding White Envelopes emerging cleanly above the rim of the bin (matching Tampak Kanan!)
    env_specs = [
        ((0.00, 0.08, 0.92), (0.045, 0.68, 0.56), (math.radians(-18), math.radians(6), math.radians(10))),
        ((0.06, -0.06, 0.88), (0.045, 0.62, 0.50), (math.radians(22), math.radians(-8), math.radians(-12))),
        ((-0.07, 0.22, 0.98), (0.045, 0.66, 0.58), (math.radians(-26), math.radians(-10), math.radians(16))),
        ((0.02, -0.18, 0.82), (0.045, 0.54, 0.46), (math.radians(14), math.radians(12), math.radians(-6))),
        ((-0.05, 0.02, 0.86), (0.045, 0.58, 0.50), (math.radians(6), math.radians(-14), math.radians(20))),
    ]
    for idx, (offset, sz, erot) in enumerate(env_specs):
        add_box(
            f"Pos_Right_MailEnvelope_{idx}",
            sz,
            (bin_cx + offset[0], bin_cy + offset[1], base_top_z + offset[2]),
            mats["white"],
            root,
            col_right,
            rot=erot,
        )

    # =========================================================================
    # 5. FRONT-RIGHT KIOSK BOOTH & FRONT PARCELS (Tampak Depan & Tampak Kanan)
    # =========================================================================
    kiosk_x = 1.50
    kiosk_y = -1.90
    kiosk_w = 0.86
    kiosk_d = 0.68
    kiosk_h = 1.68

    add_box(
        "FrontKiosk_RedLower",
        (kiosk_w, kiosk_d, 0.90),
        (kiosk_x, kiosk_y, base_top_z + 0.45),
        mats["red"],
        root,
        col_front,
    )
    for tag, dx in [("L", -0.34), ("R", 0.34)]:
        add_box(
            f"FrontKiosk_RedPillar_{tag}",
            (0.18, kiosk_d, 0.58),
            (kiosk_x + dx, kiosk_y, base_top_z + 0.90 + 0.29),
            mats["red"],
            root,
            col_front,
        )
    add_box(
        "FrontKiosk_WindowInterior",
        (0.52, kiosk_d - 0.16, 0.56),
        (kiosk_x, kiosk_y + 0.07, base_top_z + 0.90 + 0.28),
        mats["navy"],
        root,
        col_front,
    )
    add_box(
        "FrontKiosk_WindowSill",
        (0.62, kiosk_d + 0.06, 0.06),
        (kiosk_x, kiosk_y - 0.03, base_top_z + 0.91),
        mats["kraft_light"],
        root,
        col_front,
    )
    add_box(
        "FrontKiosk_RedHeader",
        (kiosk_w, kiosk_d, 0.20),
        (kiosk_x, kiosk_y, base_top_z + 1.48 + 0.10),
        mats["red"],
        root,
        col_front,
    )
    add_box(
        "FrontKiosk_YellowRoofCap",
        (kiosk_w + 0.16, kiosk_d + 0.16, 0.16),
        (kiosk_x, kiosk_y - 0.03, base_top_z + kiosk_h + 0.08),
        mats["yellow"],
        root,
        col_front,
        rot=(math.radians(3.0), 0.0, 0.0),
    )

    # Tall Kraft Cardboard Parcel Box beside front-right kiosk
    add_box(
        "FrontRight_TallKraftBox",
        (0.56, 0.64, 1.02),
        (2.26, -1.86, base_top_z + 0.51),
        mats["kraft"],
        root,
        col_front,
        rot=(0.0, 0.0, math.radians(-3.0)),
    )
    add_box(
        "FrontRight_TallKraftBox_TopRim",
        (0.58, 0.66, 0.06),
        (2.26, -1.86, base_top_z + 1.01),
        mats["kraft_light"],
        root,
        col_front,
        rot=(0.0, 0.0, math.radians(-3.0)),
    )
    add_box(
        "FrontRight_RedParcelBehind",
        (0.46, 0.50, 0.70),
        (2.28, -1.28, base_top_z + 0.35),
        mats["red"],
        root,
        col_front,
    )

    # Front-Left Yellow Parcel/Gift Box beside blue door
    add_box(
        "FrontLeft_YellowParcel",
        (0.64, 0.58, 0.46),
        (-1.46, -1.88, base_top_z + 0.23),
        mats["yellow"],
        root,
        col_front,
        rot=(0.0, 0.0, math.radians(5.0)),
    )
    add_box(
        "FrontLeft_YellowParcel_RibbonBand",
        (0.14, 0.60, 0.48),
        (-1.46, -1.88, base_top_z + 0.23),
        mats["kraft"],
        root,
        col_front,
        rot=(0.0, 0.0, math.radians(5.0)),
    )
    add_box(
        "FrontLeft_WhiteSlip",
        (0.44, 0.36, 0.06),
        (-1.48, -1.90, base_top_z + 0.49),
        mats["white"],
        root,
        col_front,
        rot=(math.radians(6), math.radians(-4), math.radians(14)),
    )

    # Subtle small red postbox at rear-left corner
    add_box(
        "RearLeft_RedPostbox",
        (0.32, 0.34, 0.96),
        (-2.28, 1.46, base_top_z + 0.48),
        mats["red"],
        root,
        col_front,
    )

    # =========================================================================
    # 6. STUDIO PREVIEW LIGHTING, CAMERA, VIEWPORT SHADING & 5 RENDERS
    # =========================================================================
    setup_studio_and_render()

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[gen_pos_office_building] Saved editable .blend (NO FBX exported!) -> {BLEND_PATH}")


def setup_studio_and_render():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 960
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"

    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = -0.05

    world = bpy.data.worlds.new("PosStudio_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.94, 0.94, 0.93, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    # Studio floor plane (not parented to PosOffice_Root so FBX export ignores it!)
    bm_floor = bmesh.new()
    bmesh.ops.create_grid(bm_floor, x_segments=1, y_segments=1, size=24.0)
    floor_mesh = bpy.data.meshes.new("Studio_Floor_Mesh")
    bm_floor.to_mesh(floor_mesh)
    bm_floor.free()
    floor_obj = bpy.data.objects.new("Studio_Floor", floor_mesh)
    floor_obj.location = (0.0, 0.0, -0.005)
    floor_mat = make_solid_mat("Mat_StudioFloor", "#F4F3F1", roughness=0.96, specular=0.05)
    floor_obj.data.materials.append(floor_mat)
    bpy.context.scene.collection.objects.link(floor_obj)

    sun_data = bpy.data.lights.new(name="Studio_KeySun", type="SUN")
    sun_data.energy = 2.6
    sun_data.angle = math.radians(12.0)
    sun_obj = bpy.data.objects.new(name="Studio_KeySun", object_data=sun_data)
    bpy.context.scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(42), math.radians(16), math.radians(-32))

    fill_data = bpy.data.lights.new(name="Studio_FillFront", type="AREA")
    fill_data.energy = 180.0
    fill_data.size = 7.0
    fill_obj = bpy.data.objects.new(name="Studio_FillFront", object_data=fill_data)
    bpy.context.scene.collection.objects.link(fill_obj)
    fill_obj.location = (-3.5, -8.5, 4.5)
    fill_obj.rotation_euler = (Vector((0, 0, 2.2)) - fill_obj.location).to_track_quat("-Z", "Y").to_euler()

    rim_data = bpy.data.lights.new(name="Studio_FillRight", type="AREA")
    rim_data.energy = 150.0
    rim_data.size = 7.0
    rim_obj = bpy.data.objects.new(name="Studio_FillRight", object_data=rim_data)
    bpy.context.scene.collection.objects.link(rim_obj)
    rim_obj.location = (8.5, 3.0, 4.8)
    rim_obj.rotation_euler = (Vector((0, 0, 2.2)) - rim_obj.location).to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new(name="Preview_Cam")
    cam_obj = bpy.data.objects.new(name="Preview_Cam", object_data=cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    os.makedirs(ARTIFACT_DIR, exist_ok=True)

    target = Vector((0.0, 0.0, 2.40))
    views = [
        ("pos_office_preview_front.png", "ORTHO", 8.4, Vector((0.0, -14.0, 2.40)), target, "Y"),
        ("pos_office_preview_right.png", "ORTHO", 7.6, Vector((14.0, 0.0, 2.40)), target, "Y"),
        ("pos_office_preview_left.png", "ORTHO", 7.6, Vector((-14.0, 0.0, 2.40)), target, "Y"),
        ("pos_office_preview_top.png", "ORTHO", 8.4, Vector((0.0, -0.001, 16.0)), Vector((0.0, 0.0, 2.0)), "Y"),
        ("pos_office_preview_persp.png", "PERSP", 42.0, Vector((7.6, -10.8, 5.0)), Vector((0.0, 0.0, 2.25)), "Y"),
    ]

    for fname, cam_type, lens_or_scale, cam_loc, look_at, up_axis in views:
        cam_data.type = cam_type
        if cam_type == "ORTHO":
            cam_data.ortho_scale = lens_or_scale
        else:
            cam_data.lens = lens_or_scale
        cam_obj.location = cam_loc
        if fname.endswith("_top.png"):
            cam_obj.rotation_euler = (0.0, 0.0, 0.0)
        else:
            cam_obj.rotation_euler = (look_at - cam_loc).to_track_quat("-Z", up_axis).to_euler()
        scene.render.filepath = os.path.join(ARTIFACT_DIR, fname)
        bpy.ops.render.render(write_still=True)

    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        if space.region_3d is not None:
                            space.region_3d.view_perspective = "CAMERA"


if __name__ == "__main__":
    build_pos_office()
