"""Generate low-poly solid-color wooden trestle roller-coaster bridges & X-braced timber pylons
for Chapter 2 Snow Valley (Ch2_Coaster_Fase1, Fase2, Fase3_A, Fase3_B + *_Pylons).

Matches CurvedPathTrack.cs Catmull-Rom + arc-length math (laneOffsetDistance = 2.5m)
and exports cleanly with axis_forward='Z', axis_up='Y', bake_space_transform=True:
    Blender X == Unity X
    Blender Y == Unity Z
    Blender Z == Unity Y
"""

import math
import os
import bpy
import bmesh
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
BLEND_PATH = os.path.join(SCRIPT_DIR, "Ch2_Coaster_WoodenTrestle.blend")

DZ_FASE1 = 210.0
DZ_FASE2 = 340.0
DZ_FASE3 = 480.0

# Exact waypoints matching Chapter2SnowPuzzleStageBuilder.cs (converted to Blender X, Y=UnityZ, Z=UnityY)
FASE1_WAYPOINTS = [
    (18.0, 280.0 + DZ_FASE1, 0.4), (18.0, 300.0 + DZ_FASE1, 0.4),
    (48.0, 355.0 + DZ_FASE1, 10.5), (-10.0, 420.0 + DZ_FASE1, 1.8), (40.0, 490.0 + DZ_FASE1, 16.5),
    (4.0, 560.0 + DZ_FASE1, 2.8), (32.0, 622.0 + DZ_FASE1, 11.0),
    (20.0, 672.0 + DZ_FASE1, 0.4), (20.0, 690.0 + DZ_FASE1, 0.4),
]

FASE2_WAYPOINTS = [
    (58.0, 1010.0 + DZ_FASE2, 0.4), (58.0, 1030.0 + DZ_FASE2, 0.4),
    (90.0, 1085.0 + DZ_FASE2, 17.5), (24.0, 1150.0 + DZ_FASE2, -0.6), (84.0, 1218.0 + DZ_FASE2, 14.0),
    (32.0, 1290.0 + DZ_FASE2, 2.5), (76.0, 1358.0 + DZ_FASE2, 12.0),
    (60.0, 1410.0 + DZ_FASE2, 0.4), (60.0, 1430.0 + DZ_FASE2, 0.4),
]

FASE3_CENTER_WAYPOINTS = [
    (92.0, 1760.0 + DZ_FASE3, 0.4), (92.0, 1780.0 + DZ_FASE3, 0.4),
    (56.0, 1848.0 + DZ_FASE3, 12.5), (124.0, 1922.0 + DZ_FASE3, 2.5), (62.0, 2000.0 + DZ_FASE3, 21.5),
    (118.0, 2080.0 + DZ_FASE3, 4.0), (72.0, 2162.0 + DZ_FASE3, 16.0), (112.0, 2238.0 + DZ_FASE3, 5.5),
    (92.0, 2308.0 + DZ_FASE3, 1.4), (92.0, 2330.0 + DZ_FASE3, 1.4),
]


# ---------------------------------------------------------------------------
# Catmull-Rom + Arc-Length Evaluator Matching CurvedPathTrack.cs
# ---------------------------------------------------------------------------

def catmull_rom(p0, p1, p2, p3, t):
    return 0.5 * (
        (2.0 * p1)
        + (-p0 + p2) * t
        + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * (t * t)
        + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * (t * t * t)
    )


def evaluate_spline(wps, t):
    n = len(wps)
    scaled = max(0.0, min(1.0, t)) * (n - 1)
    idx = min(int(math.floor(scaled)), n - 2)
    seg_t = scaled - idx
    p0 = wps[idx - 1] if idx > 0 else wps[idx]
    p1 = wps[idx]
    p2 = wps[idx + 1]
    p3 = wps[idx + 2] if (idx + 2) < n else p2
    return catmull_rom(p0, p1, p2, p3, seg_t)


def bake_arc_length_table(pts_xyz, resolution=240):
    wps = [Vector(p) for p in pts_xyz]
    baked = []
    cum = []
    acc = 0.0
    prev = Vector((0.0, 0.0, 0.0))
    for i in range(resolution + 1):
        t = i / float(resolution)
        pt = evaluate_spline(wps, t)
        baked.append(pt)
        if i > 0:
            acc += (pt - prev).length
        cum.append(acc)
        prev = pt
    return baked, cum, acc


def eval_arc_pos(baked, cum, total_len, s_norm):
    s = max(0.0, min(1.0, s_norm))
    target = s * total_len
    if target <= 0.0:
        return baked[0].copy()
    if target >= cum[-1]:
        return baked[-1].copy()
    low, high = 0, len(cum) - 1
    while low <= high:
        mid = (low + high) >> 1
        if cum[mid] < target:
            low = mid + 1
        else:
            high = mid - 1
    seg_end = max(1, min(low, len(cum) - 1))
    seg_start = seg_end - 1
    seg_len = cum[seg_end] - cum[seg_start]
    u = (target - cum[seg_start]) / seg_len if seg_len > 1e-5 else 0.0
    return baked[seg_start].lerp(baked[seg_end], u)


def sample_frame(baked, cum, total_len, dist_m):
    s = max(0.0, min(1.0, dist_m / total_len))
    pos = eval_arc_pos(baked, cum, total_len, s)
    ds = 0.005
    p_next = eval_arc_pos(baked, cum, total_len, min(1.0, s + ds))
    p_prev = eval_arc_pos(baked, cum, total_len, max(0.0, s - ds))
    fwd = p_next - p_prev
    if fwd.length < 1e-5:
        fwd = Vector((0.0, 1.0, 0.0))
    else:
        fwd.normalize()
    # Exact CurvedPathTrack.cs right vector: Cross(UnityUp, forward) -> Blender (fwd.y, -fwd.x, 0)
    right = Vector((fwd.y, -fwd.x, 0.0))
    if right.length < 1e-5:
        right = Vector((1.0, 0.0, 0.0))
    else:
        right.normalize()
    up = right.cross(fwd).normalized()
    return pos, fwd, right, up


# ---------------------------------------------------------------------------
# BMesh Low-Poly Geometry Primitives
# ---------------------------------------------------------------------------

def add_oriented_box(bm, center, x_axis, y_axis, z_axis, sx, sy, sz, mat_idx):
    """Add an oriented rectangular prism centered at `center` with half-sizes sx/2, sy/2, sz/2."""
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    vx = x_axis * hx
    vy = y_axis * hy
    vz = z_axis * hz
    corners = [
        center - vx - vy - vz,
        center + vx - vy - vz,
        center + vx + vy - vz,
        center - vx + vy - vz,
        center - vx - vy + vz,
        center + vx - vy + vz,
        center + vx + vy + vz,
        center - vx + vy + vz,
    ]
    verts = [bm.verts.new(c) for c in corners]
    faces = [
        (0, 3, 2, 1),  # bottom
        (4, 5, 6, 7),  # top
        (0, 1, 5, 4),  # back
        (2, 3, 7, 6),  # front
        (0, 4, 7, 3),  # left
        (1, 2, 6, 5),  # right
    ]
    for fidx in faces:
        bm.faces.new([verts[i] for i in fidx]).material_index = mat_idx


def add_strut_between(bm, p0, p1, thickness, mat_idx):
    """Add a low-poly 4-sided timber beam spanning cleanly from world p0 to p1."""
    d = p1 - p0
    length = d.length
    if length < 1e-4:
        return
    y_ax = d / length
    ref = Vector((0.0, 1.0, 0.0)) if abs(y_ax.z) > 0.92 else Vector((0.0, 0.0, 1.0))
    x_ax = y_ax.cross(ref).normalized()
    z_ax = x_ax.cross(y_ax).normalized()
    mid = (p0 + p1) * 0.5
    add_oriented_box(bm, mid, x_ax, y_ax, z_ax, thickness, length, thickness, mat_idx)


def extrude_profile_tube(bm, frames, local_offsets, mat_idx):
    """Extrude rectangular cross-sections along sampled (pos, fwd, right, up) frames.
    local_offsets is a list of 4 (dx_right, dz_up) tuples in CCW order looking along +fwd.
    """
    rings = []
    for pos, _, right, up in frames:
        ring = [bm.verts.new(pos + right * ox + up * oz) for (ox, oz) in local_offsets]
        rings.append(ring)
    n_pts = len(local_offsets)
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(n_pts):
            nk = (k + 1) % n_pts
            bm.faces.new((r0[k], r0[nk], r1[nk], r1[k])).material_index = mat_idx
    # Cap both ends
    bm.faces.new(tuple(reversed(rings[0]))).material_index = mat_idx
    bm.faces.new(tuple(rings[-1])).material_index = mat_idx


def add_hanging_lantern(bm, hook_pos, fwd, right, timber_dark_idx, amber_idx):
    """Build a crisp low-poly solid-color hanging lantern centered under hook_pos."""
    up_w = Vector((0.0, 0.0, 1.0))
    # Short rope/chain hanger
    add_oriented_box(bm, hook_pos - up_w * 0.14, right, fwd, up_w, 0.07, 0.07, 0.28, timber_dark_idx)
    # Lantern roof cap
    add_oriented_box(bm, hook_pos - up_w * 0.30, right, fwd, up_w, 0.42, 0.42, 0.10, timber_dark_idx)
    # Glowing amber paper glass body
    add_oriented_box(bm, hook_pos - up_w * 0.54, right, fwd, up_w, 0.30, 0.30, 0.40, amber_idx)
    # Bottom wooden base cap
    add_oriented_box(bm, hook_pos - up_w * 0.77, right, fwd, up_w, 0.36, 0.36, 0.08, timber_dark_idx)


# ---------------------------------------------------------------------------
# Bridge + Track + Railing + Trestle Pylons Builder
# ---------------------------------------------------------------------------

def build_wooden_trestle_coaster(name, waypoints, half_w, bridge_mats, pylon_mats, col, dual_side="both"):
    baked, cum, total_len = bake_arc_length_table(waypoints, resolution=240)

    bm_bridge = bmesh.new()
    # Bridge material indices:
    # 0: CoasterDeckLight, 1: CoasterDeckDark, 2: CoasterTimber, 3: CoasterTimberDark
    # 4: RailBlue, 5: RailGreen, 6: RailRed, 7: LanternAmber

    plank_step = 1.45
    num_planks = max(4, int(round(total_len / plank_step)))
    actual_step = total_len / float(num_planks)

    frames = []
    for i in range(num_planks + 1):
        dist = i * actual_step
        frames.append(sample_frame(baked, cum, total_len, dist))

    # 1. Cross-planks along the entire bridge (top surface at track_z - 0.04m)
    lane_x_offsets = (-2.5, 0.0, 2.5)
    lane_mats = (4, 5, 6)  # Blue, Green, Red

    for i, (pos, fwd, right, up) in enumerate(frames):
        deck_mat = 0 if ((i + (i // 3)) % 2 == 0) else 1
        plank_z_off = -0.15  # plank top at -0.04m, bottom at -0.26m
        plank_len = half_w * 2.0
        # Slight alternating plank length micro-jitter for handmade wooden bridge charm
        jitter_w = 0.10 if (i % 2 == 0) else -0.06
        add_oriented_box(
            bm_bridge,
            pos + up * plank_z_off,
            right, fwd, up,
            plank_len + jitter_w, actual_step * 0.82, 0.22,
            deck_mat
        )

        # Colored rail sleepers/ties on top of plank for each of the 3 railway lanes
        for lx, lmat in zip(lane_x_offsets, lane_mats):
            tie_center = pos + right * lx + up * (-0.015)
            add_oriented_box(
                bm_bridge,
                tie_center,
                right, fwd, up,
                1.46, 0.34, 0.055,
                lmat
            )

    # 2. Longitudinal timber stringers underneath the planks (left, right, and center spine)
    stringer_offsets = [-(half_w - 0.38), -2.5, 0.0, 2.5, (half_w - 0.38)]
    for sx in stringer_offsets:
        sw = 0.20 if abs(sx) > 3.0 else 0.16
        sh_top, sh_bot = -0.25, -0.68
        extrude_profile_tube(
            bm_bridge, frames,
            [(sx - sw, sh_bot), (sx + sw, sh_bot), (sx + sw, sh_top), (sx - sw, sh_top)],
            2
        )

    # Side trim plank lip along outer edges
    for sgn in (-1.0, 1.0):
        ex = sgn * (half_w - 0.06)
        extrude_profile_tube(
            bm_bridge, frames,
            [(ex - 0.10, -0.30), (ex + 0.10, -0.30), (ex + 0.10, 0.00), (ex - 0.10, 0.00)],
            3
        )

    # 3. Continuous Twin Colored Steel/Wood Rails for Lane 0 (Blue), Lane 1 (Green), Lane 2 (Red)
    rail_half_gauge = 0.45
    rail_hw = 0.065
    rail_bot, rail_top = 0.005, 0.075
    for lx, lmat in zip(lane_x_offsets, lane_mats):
        for r_sgn in (-1.0, 1.0):
            rx = lx + r_sgn * rail_half_gauge
            extrude_profile_tube(
                bm_bridge, frames,
                [(rx - rail_hw, rail_bot), (rx + rail_hw, rail_bot), (rx + rail_hw, rail_top), (rx - rail_hw, rail_top)],
                lmat
            )

    # 4. Wooden Side Railings & Hanging Lantern Posts (skip first/last 12.5m so Station platforms stay open!)
    rail_start_idx = max(1, int(math.ceil(12.5 / actual_step)))
    rail_end_idx = min(num_planks - 1, int(math.floor((total_len - 12.5) / actual_step)))

    if rail_end_idx > rail_start_idx + 2:
        rail_frames = frames[rail_start_idx:rail_end_idx + 1]
        rx_pos = half_w - 0.22
        for sgn in (-1.0, 1.0):
            edge_x = sgn * rx_pos
            # 2 continuous horizontal railing beams
            for rz in (0.50, 0.98):
                extrude_profile_tube(
                    bm_bridge, rail_frames,
                    [(edge_x - 0.08, rz - 0.07), (edge_x + 0.08, rz - 0.07),
                     (edge_x + 0.08, rz + 0.07), (edge_x - 0.08, rz + 0.07)],
                    2
                )

        # Railing posts every 3 planks (~3.5m) + Lantern posts every 18 planks (~21m)
        up_world = Vector((0.0, 0.0, 1.0))
        lantern_counter = 0
        for idx in range(rail_start_idx, rail_end_idx + 1, 3):
            pos, fwd, right, _ = frames[idx]
            # Vertical posts in world-up orientation look strongest & match trestle bridges
            is_lantern_bay = ((idx - rail_start_idx) % 18 == 3)
            for sgn in (-1.0, 1.0):
                post_base = pos + right * (sgn * rx_pos)
                post_h = 1.38
                # Post
                add_oriented_box(
                    bm_bridge,
                    post_base + up_world * (post_h * 0.5 - 0.26),
                    right, fwd, up_world,
                    0.22, 0.22, post_h,
                    2
                )
                # Dark post cap
                add_oriented_box(
                    bm_bridge,
                    post_base + up_world * (post_h - 0.22),
                    right, fwd, up_world,
                    0.28, 0.28, 0.08,
                    3
                )

            if is_lantern_bay:
                # Choose side (for dual track Fase 3, keep lantern posts cleanly on outer bank side or alternate safely)
                if dual_side == "left_only":
                    l_sgn = -1.0
                elif dual_side == "right_only":
                    l_sgn = 1.0
                else:
                    l_sgn = -1.0 if (lantern_counter % 2 == 0) else 1.0
                lantern_counter += 1

                l_base = pos + right * (l_sgn * rx_pos)
                tall_h = 2.85
                add_oriented_box(
                    bm_bridge,
                    l_base + up_world * (tall_h * 0.5 - 0.26),
                    right, fwd, up_world,
                    0.24, 0.24, tall_h,
                    2
                )
                # Inward cantilever beam + diagonal knee brace
                in_dir = -right * l_sgn
                arm_len = 0.85
                arm_z = l_base + up_world * (tall_h - 0.36)
                add_oriented_box(
                    bm_bridge,
                    arm_z + in_dir * (arm_len * 0.5),
                    in_dir, fwd, up_world,
                    arm_len + 0.16, 0.16, 0.16,
                    2
                )
                add_strut_between(
                    bm_bridge,
                    l_base + up_world * (tall_h - 0.82),
                    arm_z + in_dir * (arm_len * 0.55),
                    0.11, 2
                )
                hook_pt = arm_z + in_dir * (arm_len * 0.88) - up_world * 0.06
                add_hanging_lantern(bm_bridge, hook_pt, fwd, right, 3, 7)

    bmesh.ops.recalc_face_normals(bm_bridge, faces=bm_bridge.faces)
    mesh_bridge = bpy.data.meshes.new(name)
    bm_bridge.to_mesh(mesh_bridge)
    bm_bridge.free()
    for m in bridge_mats:
        mesh_bridge.materials.append(m)
    for p in mesh_bridge.polygons:
        p.use_smooth = False
    obj_bridge = bpy.data.objects.new(name, mesh_bridge)
    col.objects.link(obj_bridge)

    # 5. Framed Timber Trestle Support Pylons (*_Pylons)
    bm_py = bmesh.new()
    pylon_step_m = 25.0
    pylon_start_m = 16.0
    pylon_end_m = total_len - 16.0
    bottom_z = -44.0
    bay_h = 6.2
    leg_x = half_w - 0.65
    up_w = Vector((0.0, 0.0, 1.0))

    d_cur = pylon_start_m
    while d_cur <= pylon_end_m:
        pos, fwd, right, _ = sample_frame(baked, cum, total_len, d_cur)
        top_z = pos.z - 0.52
        if top_z > bottom_z + 2.0:
            # Horizontal cap beam directly under stringers
            cap_center = Vector((pos.x, pos.y, top_z - 0.16))
            add_oriented_box(bm_py, cap_center, right, fwd, up_w, (half_w * 2.0) - 0.3, 0.44, 0.34, 1)

            # Vertical timber columns left & right + diagonal knee braces
            for sgn in (-1.0, 1.0):
                lx_pt = Vector((pos.x + right.x * (sgn * leg_x), pos.y + right.y * (sgn * leg_x), 0.0))
                col_h = top_z - bottom_z
                add_oriented_box(
                    bm_py,
                    Vector((lx_pt.x, lx_pt.y, bottom_z + col_h * 0.5)),
                    right, fwd, up_w,
                    0.46, 0.46, col_h,
                    0
                )
                # Knee brace near cap beam
                if col_h > 4.0:
                    brace_a = Vector((lx_pt.x, lx_pt.y, top_z - 1.8))
                    brace_b = Vector((pos.x + right.x * (sgn * leg_x * 0.52), pos.y + right.y * (sgn * leg_x * 0.52), top_z - 0.22))
                    add_strut_between(bm_py, brace_a, brace_b, 0.22, 0)

            # Framed bays with horizontal cross-beams & X-bracing down into deep chasms (-38m)
            visible_floor = max(bottom_z, -38.0)
            bay_step = 7.2
            z_hi = top_z - 0.35
            while z_hi - 2.6 > visible_floor:
                z_lo = max(visible_floor, z_hi - bay_step)
                p_l_hi = Vector((pos.x - right.x * leg_x, pos.y - right.y * leg_x, z_hi))
                p_r_hi = Vector((pos.x + right.x * leg_x, pos.y + right.y * leg_x, z_hi))
                p_l_lo = Vector((pos.x - right.x * leg_x, pos.y - right.y * leg_x, z_lo))
                p_r_lo = Vector((pos.x + right.x * leg_x, pos.y + right.y * leg_x, z_lo))

                # Horizontal tie beam at z_lo
                add_strut_between(bm_py, p_l_lo, p_r_lo, 0.26, 1)
                # Diagonal X-brace inside bay
                add_strut_between(bm_py, p_l_hi, p_r_lo, 0.18, 0)
                add_strut_between(bm_py, p_r_hi, p_l_lo, 0.18, 0)
                z_hi = z_lo

        d_cur += pylon_step_m

    bmesh.ops.recalc_face_normals(bm_py, faces=bm_py.faces)
    mesh_py = bpy.data.meshes.new(f"{name}_Pylons")
    bm_py.to_mesh(mesh_py)
    bm_py.free()
    for m in pylon_mats:
        mesh_py.materials.append(m)
    for p in mesh_py.polygons:
        p.use_smooth = False
    obj_py = bpy.data.objects.new(f"{name}_Pylons", mesh_py)
    col.objects.link(obj_py)

    return obj_bridge, obj_py


# ---------------------------------------------------------------------------
# Scene Setup & Blender Preview Cameras
# ---------------------------------------------------------------------------

def make_solid_mat(name, rgba, roughness=0.75, emission=None, emission_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = roughness
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = emission
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def setup_preview_lighting_and_cameras(col_env):
    world = bpy.data.worlds.new("Ch2CoasterWorld")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.50, 0.49, 0.68, 1.0)
        bg.inputs[1].default_value = 0.75

    sun_data = bpy.data.lights.new("Sun", type="SUN")
    sun_data.energy = 3.2
    sun_obj = bpy.data.objects.new("Sun", sun_data)
    sun_obj.rotation_euler = (math.radians(44), math.radians(-22), math.radians(32))
    col_env.objects.link(sun_obj)

    # Cam 1: Close-up uphill shot on Ch2_Coaster_Fase2 showing wooden planks, 3 colored rails, railings, lanterns & trestle pylons!
    c1_d = bpy.data.cameras.new("Cam_Fase2_CoasterPreview")
    c1_d.clip_start = 0.2
    c1_d.clip_end = 3000.0
    c1_d.lens = 28.0
    c1 = bpy.data.objects.new("Cam_Fase2_CoasterPreview", c1_d)
    c1.location = (70.0, 1368.0, 5.2)
    t1 = Vector((82.0, 1412.0, 12.5))
    c1.rotation_euler = (t1 - c1.location).to_track_quat("-Z", "Y").to_euler()
    col_env.objects.link(c1)
    bpy.context.scene.camera = c1

    # Cam 2: Side angle on Fase 2 showing X-braced timber pylons & deck curvature
    c2_d = bpy.data.cameras.new("Cam_Fase2_TrestleSide")
    c2_d.clip_start = 0.2
    c2_d.clip_end = 3000.0
    c2_d.lens = 28.0
    c2 = bpy.data.objects.new("Cam_Fase2_TrestleSide", c2_d)
    c2.location = (40.0, 1385.0, 6.0)
    t2 = Vector((78.0, 1425.0, 7.0))
    c2.rotation_euler = (t2 - c2.location).to_track_quat("-Z", "Y").to_euler()
    col_env.objects.link(c2)

    # Cam 3: Dual-track Fase 3 separation check
    c3_d = bpy.data.cameras.new("Cam_Fase3_DualPreview")
    c3_d.clip_start = 0.2
    c3_d.clip_end = 3000.0
    c3_d.lens = 28.0
    c3 = bpy.data.objects.new("Cam_Fase3_DualPreview", c3_d)
    c3.location = (82.0, 2265.0, 8.0)
    t3 = Vector((74.0, 2325.0, 8.0))
    c3.rotation_euler = (t3 - c3.location).to_track_quat("-Z", "Y").to_euler()
    col_env.objects.link(c3)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    col_main = bpy.data.collections.new("01_Ch2_WoodenTrestle_Coasters")
    bpy.context.scene.collection.children.link(col_main)
    col_env = bpy.data.collections.new("02_Preview_Lighting")
    bpy.context.scene.collection.children.link(col_env)

    mat_deck_light = make_solid_mat("Mat_Ch2_Solid_CoasterDeckLight", (0.76, 0.50, 0.14, 1.0), 0.78)
    mat_deck_dark = make_solid_mat("Mat_Ch2_Solid_CoasterDeckDark", (0.62, 0.39, 0.10, 1.0), 0.80)
    mat_timber = make_solid_mat("Mat_Ch2_Solid_CoasterTimber", (0.44, 0.27, 0.15, 1.0), 0.82)
    mat_timber_dark = make_solid_mat("Mat_Ch2_Solid_CoasterTimberDark", (0.28, 0.17, 0.09, 1.0), 0.84)
    mat_rail_blue = make_solid_mat("Mat_Ch2_Solid_RailBlue", (0.11, 0.34, 0.72, 1.0), 0.45)
    mat_rail_green = make_solid_mat("Mat_Ch2_Solid_RailGreen", (0.16, 0.56, 0.23, 1.0), 0.45)
    mat_rail_red = make_solid_mat("Mat_Ch2_Solid_RailRed", (0.74, 0.14, 0.12, 1.0), 0.45)
    mat_amber = make_solid_mat("Mat_Ch2_Solid_LanternAmber", (0.98, 0.74, 0.22, 1.0), 0.35, (1.0, 0.65, 0.14, 1.0), 2.5)

    bridge_mats = [
        mat_deck_light, mat_deck_dark, mat_timber, mat_timber_dark,
        mat_rail_blue, mat_rail_green, mat_rail_red, mat_amber,
    ]
    pylon_mats = [mat_timber, mat_timber_dark]

    fase3_a_pts = [(x - 5.5, y, z) for (x, y, z) in FASE3_CENTER_WAYPOINTS]
    fase3_b_pts = [(x + 5.5, y, z) for (x, y, z) in FASE3_CENTER_WAYPOINTS]

    built = []
    for cname, wps, hw, dside in [
        ("Ch2_Coaster_Fase1", FASE1_WAYPOINTS, 4.6, "both"),
        ("Ch2_Coaster_Fase2", FASE2_WAYPOINTS, 4.6, "both"),
        ("Ch2_Coaster_Fase3_A", fase3_a_pts, 4.1, "left_only"),
        ("Ch2_Coaster_Fase3_B", fase3_b_pts, 4.1, "right_only"),
    ]:
        ob, op = build_wooden_trestle_coaster(cname, wps, hw, bridge_mats, pylon_mats, col_main, dual_side=dside)
        built.append((ob.name, len(ob.data.polygons), op.name, len(op.data.polygons)))

    setup_preview_lighting_and_cameras(col_env)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[CH2 COASTER TRESTLE] Saved -> {BLEND_PATH} | summary={built}")


if __name__ == "__main__":
    main()
