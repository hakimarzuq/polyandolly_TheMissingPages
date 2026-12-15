"""Generate faceted low-poly glacier ice river (Ch2_FrostWater_River) and stepped snowbank +
rock canyon flanking cliffs (Ch2_FrostRiver_SideCliffs) for Chapter 2 Snow Valley.

Outputs:
    Tools/Blender/Ch2_FrostRiver_IceAndCliffs.blend

Coordinate convention (Blender Z-up -> Unity Y-up via FBX axis_forward='Z', axis_up='Y', bake_space_transform=True):
    Blender X == Unity X
    Blender Y == Unity Z
    Blender Z == Unity Y
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
BLEND_PATH = os.path.join(SCRIPT_DIR, "Ch2_FrostRiver_IceAndCliffs.blend")


# ---------------------------------------------------------------------------
# Deterministic Noise & Spline Helpers
# ---------------------------------------------------------------------------

def clamp01(t):
    return 0.0 if t < 0.0 else (1.0 if t > 1.0 else t)


def smoothstep(edge0, edge1, x):
    if abs(edge1 - edge0) < 1e-6:
        return 0.0
    t = clamp01((x - edge0) / (edge1 - edge0))
    return t * t * (3.0 - 2.0 * t)


def hash2(ix, iy, seed=42):
    n = (ix * 374761393 + iy * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n = n ^ (n >> 16)
    return n / 4294967295.0


def value_noise(x, y, scale=1.0, seed=42):
    px, py = x * scale, y * scale
    ix, iy = math.floor(px), math.floor(py)
    fx, fy = px - ix, py - iy
    ux = fx * fx * (3.0 - 2.0 * fx)
    uy = fy * fy * (3.0 - 2.0 * fy)
    a = hash2(ix, iy, seed)
    b = hash2(ix + 1, iy, seed)
    c = hash2(ix, iy + 1, seed)
    d = hash2(ix + 1, iy + 1, seed)
    return (a + (b - a) * ux) + ((c - a) + (a - b - c + d) * ux) * uy


def fbm2(x, y, seed=42):
    return (
        value_noise(x, y, 0.075, seed) * 0.55
        + value_noise(x, y, 0.19, seed + 17) * 0.30
        + value_noise(x, y, 0.43, seed + 53) * 0.15
    )


def catmull_rom_val(v0, v1, v2, v3, t):
    return 0.5 * (
        (2.0 * v1)
        + (-v0 + v2) * t
        + (2.0 * v0 - 5.0 * v1 + 4.0 * v2 - v3) * (t * t)
        + (-v0 + 3.0 * v1 - 3.0 * v2 + v3) * (t * t * t)
    )


# ---------------------------------------------------------------------------
# Stage 2 Coaster Track Centerline (Unity XZ) for P7 Clearance
# ---------------------------------------------------------------------------
FASE2_TRACK_SAMPLES = [
    (1350.0, 58.0, 0.4),
    (1379.7, 64.9, 3.7),
    (1404.1, 85.1, 13.6),
    (1433.9, 84.4, 16.4),
    (1454.1, 58.9, 9.6),
    (1473.9, 33.3, 2.3),
    (1502.6, 29.2, 0.5),
    (1524.1, 53.8, 6.5),
    (1545.5, 78.3, 12.5),
    (1575.4, 76.9, 12.5),
    (1598.8, 53.9, 7.4),
    (1624.2, 33.3, 2.8),
    (1654.4, 42.4, 5.1),
    (1679.0, 64.2, 10.1),
    (1708.5, 76.6, 11.1),
    (1738.4, 64.9, 3.3),
    (1770.0, 60.0, 0.4),
]


def sample_fase2_track_xz(z_u):
    pts = FASE2_TRACK_SAMPLES
    if z_u <= pts[0][0]:
        return pts[0][1], pts[0][2]
    if z_u >= pts[-1][0]:
        return pts[-1][1], pts[-1][2]
    for i in range(len(pts) - 1):
        z0, x0, y0 = pts[i]
        z1, x1, y1 = pts[i + 1]
        if z0 <= z_u <= z1:
            t = (z_u - z0) / max(1e-5, z1 - z0)
            p_prev = pts[max(0, i - 1)]
            p_next = pts[min(len(pts) - 1, i + 2)]
            x = catmull_rom_val(p_prev[1], x0, x1, p_next[1], t)
            y = catmull_rom_val(p_prev[2], y0, y1, p_next[2], t)
            return x, y
    return 58.0, 6.0


# ---------------------------------------------------------------------------
# River Channel Definitions (7 Pockets)
# Each returns list of centerline stations: (x_center, y_len(Unity Z), z_surf(Unity Y), left_w, right_w, end_taper)
# ---------------------------------------------------------------------------

def build_pocket_stations():
    pockets = {}

    # P1: Goa Es Crystal Chasm (enclosed inside Goa Es walls, sits under FloatingIceBlock Y=1.6)
    p1 = []
    for s in range(9):
        t = s / 8.0
        y = 114.0 + t * 32.0
        cx = 18.0 + t * 4.0 + math.sin(y * 0.14) * 1.4
        lw = 17.5 + math.sin(y * 0.21) * 1.5
        rw = 19.0 + math.cos(y * 0.19) * 1.5
        p1.append((cx, y, -2.0, lw, rw, 0.0))
    pockets["P1_GoaEs"] = {
        "stations": p1, "nu": 10, "has_cliffs": False, "low_snow_rim": True,
        "cliff_h_l": 1.2, "cliff_h_r": 1.2, "end_clear": True,
    }

    # P2: Adv1 Exit Seesaw / Rising Bridge Gorge (under RisingBridge (-15,353)->(-6,376))
    p2 = []
    for s in range(8):
        t = s / 7.0
        y = 351.0 + t * 26.0
        cx = -14.0 + t * 4.2 + math.sin(y * 0.17) * 0.9
        lw = 8.2 + math.sin(y * 0.27) * 0.9
        rw = 8.8 + math.cos(y * 0.25) * 0.9
        p2.append((cx, y, -1.6, lw, rw, 1.0))
    pockets["P2_Adv1Seesaw"] = {
        "stations": p2, "nu": 6, "has_cliffs": True, "low_snow_rim": False,
        "cliff_h_l": 4.2, "cliff_h_r": 3.8, "taper_ends": 7.5,
    }

    # P3: Adv1 Exit Geyser Gorge (Z=450..478)
    p3 = []
    for s in range(9):
        t = s / 8.0
        y = 449.0 + t * 30.0
        cx = 11.5 + t * 5.5 + math.sin(y * 0.16) * 1.2
        lw = 13.5 + math.sin(y * 0.22) * 1.4
        rw = 14.5 + math.cos(y * 0.20) * 1.4
        p3.append((cx, y, -1.6, lw, rw, 1.0))
    pockets["P3_Adv1Geyser"] = {
        "stations": p3, "nu": 8, "has_cliffs": True, "low_snow_rim": False,
        "cliff_h_l": 5.2, "cliff_h_r": 5.5, "taper_ends": 8.0,
    }

    # P4: Adv2 Action River Sled Raft Gorge (Hero Showcase! (28,920) -> (66,1000))
    p4_pts = [
        (23.5, 903.0, 13.8, 14.5),
        (28.0, 920.0, 15.2, 16.0),
        (37.5, 941.0, 16.5, 16.8),
        (47.8, 962.0, 17.2, 16.5),
        (58.0, 983.0, 16.5, 17.0),
        (65.5, 1000.0, 15.2, 15.8),
        (68.0, 1015.0, 13.8, 14.2),
    ]
    p4 = []
    n4 = 28
    for s in range(n4 + 1):
        u = s / float(n4) * (len(p4_pts) - 1)
        idx = min(len(p4_pts) - 2, int(u))
        t = u - idx
        p_0, p_1, p_2, p_3 = (
            p4_pts[max(0, idx - 1)], p4_pts[idx],
            p4_pts[idx + 1], p4_pts[min(len(p4_pts) - 1, idx + 2)]
        )
        cx = catmull_rom_val(p_0[0], p_1[0], p_2[0], p_3[0], t)
        y = catmull_rom_val(p_0[1], p_1[1], p_2[1], p_3[1], t)
        lw = catmull_rom_val(p_0[2], p_1[2], p_2[2], p_3[2], t) + math.sin(y * 0.13) * 1.4
        rw = catmull_rom_val(p_0[3], p_1[3], p_2[3], p_3[3], t) + math.cos(y * 0.11) * 1.4
        p4.append((cx, y, -1.6, lw, rw, 1.0))
    pockets["P4_Adv2Raft"] = {
        "stations": p4, "nu": 10, "has_cliffs": True, "low_snow_rim": False,
        "cliff_h_l": 10.5, "cliff_h_r": 11.0, "taper_ends": 11.0,
    }

    # P5: Adv2 Folding Snow Bridge Gorge (under (-10, 11.8, 1234) -> (20, 10.2, 1266))
    p5 = []
    for s in range(13):
        t = s / 12.0
        y = 1227.0 + t * 46.0
        cx = -7.0 + t * 19.0 + math.sin(y * 0.14) * 1.8
        lw = 17.5 + math.sin(y * 0.18) * 1.6
        rw = 17.5 + math.cos(y * 0.17) * 1.6
        p5.append((cx, y, -1.6, lw, rw, 1.0))
    pockets["P5_Adv2Fold"] = {
        "stations": p5, "nu": 10, "has_cliffs": True, "low_snow_rim": False,
        "cliff_h_l": 6.8, "cliff_h_r": 6.8, "taper_ends": 10.0,
    }

    # P6: Adv2 Cryo Creek (under Adv2_CryoBridgeGate (46,1.8,1327)->(58,0.45,1348))
    p6 = []
    for s in range(9):
        t = s / 8.0
        y = 1317.0 + t * 32.0
        cx = 36.0 + t * 18.0 + math.sin(y * 0.15) * 1.4
        lw = 14.5 + math.sin(y * 0.21) * 1.3
        rw = 15.0 + math.cos(y * 0.19) * 1.3
        p6.append((cx, y, -1.6, lw, rw, 1.0))
    pockets["P6_Adv2Creek"] = {
        "stations": p6, "nu": 8, "has_cliffs": True, "low_snow_rim": False,
        "cliff_h_l": 5.5, "cliff_h_r": 5.5, "taper_ends": 8.0,
    }

    # P7: Fase 2 Glacial River Canyon Canal (Z=1350..1762, weaves generously around Curved_Capsule_Track_F2)
    p7 = []
    n7 = 86
    for s in range(n7 + 1):
        y = 1350.0 + (s / float(n7)) * 414.0
        tx, _ = sample_fase2_track_xz(y)
        # Keep bank comfortably outside coaster track (track half_w ~4m + 14m buffer = 18m)
        wob_l = math.sin(y * 0.047) * 3.5 + (fbm2(tx - 24.0, y, 71) - 0.5) * 5.0
        wob_r = math.cos(y * 0.041) * 3.5 + (fbm2(tx + 24.0, y, 89) - 0.5) * 5.0
        left_x = min(tx - 18.5, 32.0 + math.sin(y * 0.025) * 6.0) + wob_l
        right_x = max(tx + 18.5, 84.0 + math.cos(y * 0.023) * 6.0) + wob_r
        cx = 0.5 * (left_x + right_x)
        lw = max(16.0, cx - left_x)
        rw = max(16.0, right_x - cx)
        p7.append((cx, y, -1.6, lw, rw, 1.0))
    pockets["P7_Fase2Canal"] = {
        "stations": p7, "nu": 14, "has_cliffs": True, "low_snow_rim": False,
        "cliff_h_l": 15.5, "cliff_h_r": 16.5, "taper_ends": 12.0,
    }

    return pockets


# ---------------------------------------------------------------------------
# Blender Materials (Preview Look Matching Reference Image & Ch2 Palette)
# ---------------------------------------------------------------------------

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_or_create_collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def make_ice_preview_material():
    mat = bpy.data.materials.new(name="Mat_Ch2_FrostWater")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.22
    bsdf.inputs["IOR"].default_value = 1.24

    vcol = nt.nodes.new("ShaderNodeVertexColor")
    vcol.layer_name = "Col"
    sep = nt.nodes.new("ShaderNodeSeparateColor")

    # Facet color ramp driven by vertex G (per-triangle random tint) matching reference glacier cyan
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.0
    ramp.color_ramp.elements[0].color = (0.14, 0.54, 0.76, 1.0)  # Deep Glacier Cyan
    e_mid = ramp.color_ramp.elements.new(0.46)
    e_mid.color = (0.34, 0.76, 0.89, 1.0)                        # Mid Ice Cyan
    ramp.color_ramp.elements[-1].position = 1.0
    ramp.color_ramp.elements[-1].color = (0.68, 0.90, 0.97, 1.0) # Pale Frost Ice

    # Blend crisp shore frost white driven by vertex R
    mix_shore = nt.nodes.new("ShaderNodeMix")
    mix_shore.data_type = "RGBA"
    mix_shore.inputs["B"].default_value = (0.94, 0.97, 1.0, 1.0)

    nt.links.new(vcol.outputs["Color"], sep.inputs["Color"])
    nt.links.new(sep.outputs["Green"], ramp.inputs["Fac"])
    nt.links.new(sep.outputs["Red"], mix_shore.inputs["Factor"])
    nt.links.new(ramp.outputs["Color"], mix_shore.inputs["A"])
    nt.links.new(mix_shore.outputs["Result"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def make_solid_mat(name, rgba, roughness=0.78):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = roughness
    return mat


def finalize_object(bm, name, materials, col, vcol_fn=None):
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()

    for m in materials:
        mesh.materials.append(m)

    for p in mesh.polygons:
        p.use_smooth = False

    if vcol_fn is not None:
        vcol_fn(mesh)

    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    return obj


# ---------------------------------------------------------------------------
# Geometry Builder 1: Faceted Low-Poly Ice River (Ch2_FrostWater_River)
# ---------------------------------------------------------------------------

def build_faceted_ice_river(pockets, mat_ice, col):
    bm = bmesh.new()
    color_layer = bm.loops.layers.color.new("Col")
    rng = random.Random(2026)

    for pname, cfg in pockets.items():
        stations = cfg["stations"]
        nu = cfg["nu"]
        ny = len(stations)
        grid = []
        u_vals = []

        for iy, (cx, y, z_surf, lw, rw, _) in enumerate(stations):
            row = []
            row_u = []
            # Tangent for perturbation orientation
            y_prev = stations[max(0, iy - 1)][1]
            y_next = stations[min(ny - 1, iy + 1)][1]
            dy_step = max(1.5, (y_next - y_prev) * 0.5)

            for ix in range(nu + 1):
                u = (ix / float(nu)) * 2.0 - 1.0  # -1 left bank .. +1 right bank
                # Extend slightly under bank snow rim (+0.7m on outer edges) so zero gaps appear
                x_base = cx + (u * lw if u < 0.0 else u * rw)
                if ix == 0:
                    x_base -= 1.0
                elif ix == nu:
                    x_base += 1.0

                is_border = (ix == 0 or ix == nu or iy == 0 or iy == ny - 1)
                if is_border:
                    jx, jy, jz = 0.0, 0.0, 0.0
                else:
                    # Irregular organic low-poly triangulation jitter matching reference image
                    cell_w = (lw + rw) / float(nu)
                    jx = (fbm2(x_base + 11.3, y + 7.1, 31) - 0.5) * cell_w * 0.62
                    jy = (fbm2(x_base - 5.7, y + 19.4, 47) - 0.5) * dy_step * 0.62
                    jz = (fbm2(x_base, y, 61) - 0.5) * 0.095

                v = bm.verts.new((x_base + jx, y + jy, z_surf + jz))
                row.append(v)
                row_u.append(u)
            grid.append(row)
            u_vals.append(row_u)

        # Create crisp irregular triangles with alternating / organic split diagonal
        for iy in range(ny - 1):
            y_edge_factor = 0.0
            if iy <= 1:
                y_edge_factor = max(y_edge_factor, 1.0 - iy * 0.55)
            elif iy >= ny - 3:
                y_edge_factor = max(y_edge_factor, 1.0 - (ny - 2 - iy) * 0.55)

            for ix in range(nu):
                v00 = grid[iy][ix]
                v10 = grid[iy][ix + 1]
                v11 = grid[iy + 1][ix + 1]
                v01 = grid[iy + 1][ix]

                u00 = u_vals[iy][ix]
                u10 = u_vals[iy][ix + 1]
                u11 = u_vals[iy + 1][ix + 1]
                u01 = u_vals[iy + 1][ix]

                flip = ((ix + iy) % 2 == 1) ^ (hash2(ix, iy, 99) > 0.68)
                if not flip:
                    tri_pairs = [((v00, v10, v11), (u00, u10, u11)), ((v00, v11, v01), (u00, u11, u01))]
                else:
                    tri_pairs = [((v00, v10, v01), (u00, u10, u01)), ((v10, v11, v01), (u10, u11, u01))]

                for tri_verts, tri_us in tri_pairs:
                    f = bm.faces.new(tri_verts)
                    f.material_index = 0
                    cx_f = sum(v.co.x for v in tri_verts) / 3.0
                    cy_f = sum(v.co.y for v in tri_verts) / 3.0
                    # Constant per-triangle random tint G (creates distinct mosaic facets!)
                    facet_g = clamp01(
                        0.15
                        + 0.50 * fbm2(cx_f * 0.45, cy_f * 0.45, 107)
                        + 0.35 * rng.random()
                    )
                    # Center depth mask B
                    u_avg = abs(sum(tri_us) / 3.0)
                    center_b = clamp01(1.0 - smoothstep(0.25, 0.92, u_avg))
                    # Frost/snow shore mask R tighter to banks so vibrant faceted glacier cyan shines in middle
                    for loop, u_v in zip(f.loops, tri_us):
                        au = abs(u_v)
                        n_shore = fbm2(loop.vert.co.x, loop.vert.co.y, 137)
                        # Heavy frosted rim near bank, fading with organic patches inward
                        shore_r = smoothstep(0.76 - n_shore * 0.22, 0.98, au)
                        shore_r = max(shore_r, y_edge_factor * (0.35 + 0.55 * n_shore))
                        # Subtle scattered frost flecks near banks
                        if au > 0.64 and rng.random() < 0.14:
                            shore_r = max(shore_r, 0.52)
                        loop[color_layer] = (clamp01(shore_r), facet_g, center_b, 1.0)

        # Bottom solid edge thickness skirt (-0.30m) along bank outline for neat watertightness
        # (Not strictly necessary because snowbanks overlap outer edges, so keep mesh lightweight!)

    return finalize_object(bm, "Ch2_FrostWater_River", [mat_ice], col)


# ---------------------------------------------------------------------------
# Geometry Builder 2: Stepped Snowbanks & Flanking Rock Cliffs (Ch2_FrostRiver_SideCliffs)
# ---------------------------------------------------------------------------

def build_side_cliffs(pockets, cliff_mats, col):
    """Build organic multi-tier snowbanks & steep indigo canyon cliffs flanking river banks.
    Material slots:
      0: Mat_Ch2_SnowWhite
      1: Mat_Ch2_SnowSoft
      2: Mat_Ch2_IndigoCliff
      3: Mat_Ch2_DeepIndigo
      4: Mat_Ch2_LavenderMist
    """
    bm = bmesh.new()
    rng = random.Random(707)

    for pname, cfg in pockets.items():
        stations = cfg["stations"]
        n = len(stations)

        if not cfg.get("has_cliffs", True):
            # P1_GoaEs: only low snowbank edge cushion under cavern floor (-2.0 .. -0.6)
            if cfg.get("low_snow_rim", False):
                for side in (-1.0, 1.0):
                    r_in, r_top, r_bot = [], [], []
                    for i, (cx, y, z_s, lw, rw, _) in enumerate(stations):
                        w = lw if side < 0 else rw
                        x0 = cx + side * (w - 1.2)
                        x1 = cx + side * (w + 1.8)
                        x2 = cx + side * (w + 4.5)
                        r_in.append(bm.verts.new((x0, y, z_s - 0.15)))
                        r_top.append(bm.verts.new((x1, y, z_s + 0.85 + math.sin(i * 0.9) * 0.25)))
                        r_bot.append(bm.verts.new((x2, y, z_s - 3.5)))
                    for i in range(n - 1):
                        if side < 0:
                            bm.faces.new((r_top[i], r_in[i], r_in[i + 1], r_top[i + 1])).material_index = 0
                            bm.faces.new((r_bot[i], r_top[i], r_top[i + 1], r_bot[i + 1])).material_index = 2
                        else:
                            bm.faces.new((r_in[i], r_top[i], r_top[i + 1], r_in[i + 1])).material_index = 0
                            bm.faces.new((r_top[i], r_bot[i], r_bot[i + 1], r_top[i + 1])).material_index = 2
            continue

        taper_len = cfg.get("taper_ends", 9.0)
        y_start = stations[0][1]
        y_end = stations[-1][1]

        for side in (-1.0, 1.0):
            base_h = cfg["cliff_h_l"] if side < 0 else cfg["cliff_h_r"]
            rows_in = []       # buried slightly inside ice edge (Y = z_s - 0.35)
            rows_shore = []    # snow mound lip hugging ice edge (Y = z_s + 0.4..1.4)
            rows_terrace = []  # stepped mid snow terrace (Y = z_s + 1.6..3.2)
            rows_crest = []    # rock cliff top crest (Y = z_s + cliff_h)
            rows_back = []     # outer snow slope shoulder falling into valley terrain
            rows_skirt = []    # deep canyon base (-39.5m) directly under cliff rim so ZERO floating gaps!

            for i, (cx, y, z_s, lw, rw, _) in enumerate(stations):
                w = lw if side < 0 else rw
                edge_taper = min(
                    smoothstep(y_start - 1.0, y_start + taper_len, y),
                    1.0 - smoothstep(y_end - taper_len, y_end + 1.0, y),
                )
                # Keep gentle shore mounds even near ends, but suppress tall upper cliffs near bridges/docks
                n_a = fbm2(cx + side * w, y, 301 if side < 0 else 401)
                n_b = fbm2(cx + side * (w + 14.0), y, 501 if side < 0 else 601)
                n_micro = math.sin(y * 0.16 + (0.7 if side > 0 else -0.4))

                # 1. Under-ice anchor inside river bank
                x_in = cx + side * (w - 1.5)
                rows_in.append(bm.verts.new((x_in, y, z_s - 0.45)))

                # 2. Inner scalloped snowbank lip (+0.35m .. +1.5m)
                w_shore = w + 1.2 + n_a * 1.8
                h_shore = z_s + (0.45 + 1.05 * n_a) * (0.25 + 0.75 * edge_taper)
                rows_shore.append(bm.verts.new((cx + side * w_shore, y, h_shore)))

                # 3. Second stepped snowbank terrace (+1.4m .. +3.4m)
                w_ter = w + 4.4 + n_b * 2.8 + n_micro * 0.9
                h_ter = z_s + (1.3 + 2.2 * n_b) * (0.15 + 0.85 * edge_taper)
                rows_terrace.append(bm.verts.new((cx + side * w_ter, y, h_ter)))

                # 4. Steep rocky cliff crest (+3.5m .. +base_h) framing the river canyon
                w_crest = w + 9.2 + n_a * 4.2
                h_crest = z_s + (base_h * (0.58 + 0.52 * n_b) + n_micro * 1.4) * edge_taper
                if edge_taper < 0.15:
                    h_crest = min(h_crest, z_s - 0.15)
                rows_crest.append(bm.verts.new((cx + side * w_crest, y, h_crest)))

                # 5. Back snow cap ridge falling outward to meet chasm/mountains
                w_back = w + 18.5 + n_b * 5.0
                h_back = max(z_s - 4.0, h_crest - 2.2)
                rows_back.append(bm.verts.new((cx + side * w_back, y, h_back)))

                # 6. Deep canyon cliff foundation skirt flaring OUTWARD to -46.0m (sinks cleanly below -45.4m terrain)
                w_skirt = w_back + 7.0 + n_a * 2.5
                rows_skirt.append(bm.verts.new((cx + side * w_skirt, y, -46.0)))

            def add_quad_triangulated(va0, vb0, vb1, va1, mat_idx, flip_dir=False):
                quad = (va0, vb0, vb1, va1) if not flip_dir else (vb0, va0, va1, vb1)
                # Split into crisp faceted triangles with alternating diagonal for Tearaway low-poly look
                if rng.random() < 0.5:
                    t1, t2 = (quad[0], quad[1], quad[2]), (quad[0], quad[2], quad[3])
                else:
                    t1, t2 = (quad[0], quad[1], quad[3]), (quad[1], quad[2], quad[3])
                bm.faces.new(t1).material_index = mat_idx
                bm.faces.new(t2).material_index = mat_idx

            for i in range(n - 1):
                is_left = (side < 0)
                # Shore mound (SnowWhite / SnowSoft)
                m_snow_inner = 0 if (hash2(i, int(side + 2), 11) > 0.32) else 1
                m_snow_ter = 1 if (hash2(i, int(side + 2), 23) > 0.45) else 0
                m_cliff = 2 if (hash2(i, int(side + 2), 37) > 0.38) else 3
                m_back = 0 if (rows_crest[i].co.z > 2.0) else 4

                # Note: outward strip ordering from inner -> outer
                add_quad_triangulated(rows_in[i], rows_shore[i], rows_shore[i + 1], rows_in[i + 1], m_snow_inner, flip_dir=is_left)
                add_quad_triangulated(rows_shore[i], rows_terrace[i], rows_terrace[i + 1], rows_shore[i + 1], m_snow_ter, flip_dir=is_left)
                add_quad_triangulated(rows_terrace[i], rows_crest[i], rows_crest[i + 1], rows_terrace[i + 1], m_cliff, flip_dir=is_left)
                add_quad_triangulated(rows_crest[i], rows_back[i], rows_back[i + 1], rows_crest[i + 1], m_back, flip_dir=is_left)
                # Deep bottom canyon skirt downward (connects back ridge down into abyss -39.5m!)
                add_quad_triangulated(rows_back[i], rows_skirt[i], rows_skirt[i + 1], rows_back[i + 1], 3, flip_dir=is_left)
                # Inner underside lip down to skirt so even from underneath/ends, ice is seated on rock!
                add_quad_triangulated(rows_skirt[i], rows_in[i], rows_in[i + 1], rows_skirt[i + 1], 3, flip_dir=is_left)

            # End caps closing front/back of each cliff strip cleanly with triangles down to -46.0m
            for end_idx, rev in ((0, side > 0), (-1, side < 0)):
                v_a = rows_in[end_idx]
                v_b = rows_shore[end_idx]
                v_c = rows_terrace[end_idx]
                v_d = rows_crest[end_idx]
                v_e = rows_back[end_idx]
                v_f = rows_skirt[end_idx]
                cap_tris = [(v_a, v_b, v_f), (v_b, v_c, v_f), (v_c, v_d, v_f), (v_d, v_e, v_f)]
                for tv in cap_tris:
                    try:
                        bm.faces.new(tuple(reversed(tv)) if rev else tv).material_index = 3
                    except ValueError:
                        pass

            # Scatter signature low-poly riverbank snow-capped boulders along snowbank rim
            for i in range(2, n - 2, 3):
                cx, y, z_s, lw, rw, _ = stations[i]
                edge_taper = min(
                    smoothstep(y_start, y_start + taper_len, y),
                    1.0 - smoothstep(y_end - taper_len, y_end, y),
                )
                if edge_taper < 0.45:
                    continue
                w = lw if side < 0 else rw
                bx = cx + side * (w + rng.uniform(1.8, 5.2))
                by = y + rng.uniform(-1.5, 1.5)
                bz = z_s + rng.uniform(0.3, 1.2)
                r_rock = rng.uniform(1.5, 2.8)
                res = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r_rock)
                yaw = rng.uniform(0.0, math.tau)
                sx, sy, sz = rng.uniform(0.85, 1.35), rng.uniform(0.85, 1.35), rng.uniform(0.55, 0.95)
                for v in res["verts"]:
                    lx = v.co.x * sx
                    ly = v.co.y * sy
                    lz = v.co.z * sz
                    rx = lx * math.cos(yaw) - ly * math.sin(yaw)
                    ry = lx * math.sin(yaw) + ly * math.cos(yaw)
                    v.co = Vector((bx + rx, by + ry, bz + lz))
                    v.co.z += (fbm2(v.co.x, v.co.y, 911) - 0.5) * 0.45
                for f in bm.faces:
                    if all(v in res["verts"] for v in f.verts):
                        f.normal_update()
                        f.material_index = 0 if f.normal.z > 0.46 else 2

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize_object(bm, "Ch2_FrostRiver_SideCliffs", cliff_mats, col)


# ---------------------------------------------------------------------------
# Camera & Lighting for Blender Live Preview & Inspection
# ---------------------------------------------------------------------------

def setup_preview_scene(col_env):
    world = bpy.data.worlds.new("Ch2FrostWorld")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.48, 0.48, 0.68, 1.0)
        bg.inputs[1].default_value = 0.65

    sun_data = bpy.data.lights.new("Sun", type="SUN")
    sun_data.energy = 3.2
    sun_data.color = (1.0, 0.97, 0.94)
    sun_obj = bpy.data.objects.new("Sun", sun_data)
    sun_obj.rotation_euler = (math.radians(46), math.radians(-22), math.radians(34))
    col_env.objects.link(sun_obj)

    # Frame P4_Adv2Raft Hero Canyon View directly so Blender GUI opens straight onto it!
    cam_data = bpy.data.cameras.new("Cam_P4_RaftCanyon")
    cam_data.clip_start = 0.5
    cam_data.clip_end = 3000.0
    cam_data.lens = 28.0
    cam_obj = bpy.data.objects.new("Cam_P4_RaftCanyon", cam_data)
    cam_obj.location = (18.0, 885.0, 22.0)
    target = Vector((47.0, 962.0, -1.0))
    cam_obj.rotation_euler = (target - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    col_env.objects.link(cam_obj)
    bpy.context.scene.camera = cam_obj

    # Secondary bookmark camera for P7_Fase2Canal
    cam2_data = bpy.data.cameras.new("Cam_P7_Fase2Canal")
    cam2_data.clip_start = 0.5
    cam2_data.clip_end = 3000.0
    cam2_data.lens = 28.0
    cam2_obj = bpy.data.objects.new("Cam_P7_Fase2Canal", cam2_data)
    cam2_obj.location = (58.0, 1320.0, 28.0)
    target2 = Vector((58.0, 1460.0, 0.0))
    cam2_obj.rotation_euler = (target2 - cam2_obj.location).to_track_quat("-Z", "Y").to_euler()
    col_env.objects.link(cam2_obj)
    return cam_obj, cam2_obj


def main():
    clear_scene()
    col_main = get_or_create_collection("01_FrostRiver_And_SideCliffs")
    col_env = get_or_create_collection("02_Preview_Lighting")

    mat_ice = make_ice_preview_material()
    mat_snow_white = make_solid_mat("Mat_Ch2_SnowWhite", (0.91, 0.92, 0.97, 1.0), 0.85)
    mat_snow_soft = make_solid_mat("Mat_Ch2_SnowSoft", (0.81, 0.84, 0.93, 1.0), 0.82)
    mat_indigo_cliff = make_solid_mat("Mat_Ch2_IndigoCliff", (0.37, 0.32, 0.50, 1.0), 0.86)
    mat_deep_indigo = make_solid_mat("Mat_Ch2_DeepIndigo", (0.25, 0.21, 0.37, 1.0), 0.88)
    mat_lavender = make_solid_mat("Mat_Ch2_LavenderMist", (0.52, 0.49, 0.68, 1.0), 0.84)
    cliff_mats = [mat_snow_white, mat_snow_soft, mat_indigo_cliff, mat_deep_indigo, mat_lavender]

    pockets = build_pocket_stations()
    river_obj = build_faceted_ice_river(pockets, mat_ice, col_main)
    cliffs_obj = build_side_cliffs(pockets, cliff_mats, col_main)
    setup_preview_scene(col_env)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(
        f"[CH2 FROST RIVER BLEND] Saved -> {BLEND_PATH} | "
        f"river_tris={len(river_obj.data.polygons)}, cliff_tris={len(cliffs_obj.data.polygons)}"
    )


if __name__ == "__main__":
    main()
