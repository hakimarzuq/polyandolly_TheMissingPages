"""Generator model 3D Blender untuk Fase 2 Chapter 4 (eks Fase 2 Ch.5 yang diubah jadi Jembatan):
Jembatan Atap Prisma Segitiga Papercraft (CoveredBridge_Prism.blend):
- 01_Wireframe_Guide          : Garis putus-putus tapak prisma segitiga & pita ukur.
- 02_Stage1_BridgeDeck_Frame  : Jawaban Tahap 1 (Volume Prisma) -> Pilar abutment batu, ramp papan kayu masuk/keluar,
                                lantai bata cobble papercraft, 5 rangka A-frame kayu berpakunya, lentera, bendera bunting,
                                peti/kereta dekoratif sisi tepi.
- 03_Stage2_Patchwork_Roof    : Jawaban Tahap 2 (Luas Permukaan Prisma) -> Panel atap patchwork kardus & kertas warna
                                (mustard, teal, slate, corrugated, sirap) lengkap dengan lubang jendela wajik & segitiga asli!

Aturan Approval Gate (.agents/rules/blender-approval-gate.md):
- Script ini HANYA menyimpan Tools/Blender/CoveredBridge_Prism.blend dan render pratinjau PNG.
- DILARANG mengekspor .fbx ke Assets/ sebelum user membalas "oke" / "approve".
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "CoveredBridge_Prism.blend")
TEX_DIR = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Textures")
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


def make_mat(name, hex_col, roughness=0.82, metallic=0.0, tex_img=None, tex_mix=0.0, emission=None, em_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic

    rgba = srgb_hex_to_linear(hex_col)
    if tex_img is not None and tex_mix > 0.0:
        tex_node = nodes.new("ShaderNodeTexImage")
        tex_node.image = tex_img
        mix = nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs["Factor"].default_value = tex_mix
        mix.inputs["A"].default_value = rgba
        links.new(tex_node.outputs["Color"], mix.inputs["B"])
        links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = rgba

    if emission is not None and em_strength > 0:
        bsdf.inputs["Emission Color"].default_value = srgb_hex_to_linear(emission)
        bsdf.inputs["Emission Strength"].default_value = em_strength

    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def build_materials():
    kraft_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_Kraft.png")
    flute_path = os.path.join(TEX_DIR, "Tex_Ch5_Cardboard_CorrugatedEdge.png")
    tex_kraft = bpy.data.images.load(kraft_path) if os.path.exists(kraft_path) else None
    tex_flute = bpy.data.images.load(flute_path) if os.path.exists(flute_path) else None

    return {
        "kraft": make_mat("Mat_Bridge_CardboardKraft", "#BA9369", 0.86, tex_img=tex_kraft, tex_mix=0.35),
        "kraft_light": make_mat("Mat_Bridge_CardboardLight", "#CEAB82", 0.84, tex_img=tex_kraft, tex_mix=0.25),
        "kraft_dark": make_mat("Mat_Bridge_CardboardDark", "#8E6947", 0.88, tex_img=tex_kraft, tex_mix=0.35),
        "corrugated": make_mat("Mat_Bridge_Corrugated", "#9E754F", 0.88, tex_img=tex_flute, tex_mix=0.55),
        "wood_warm": make_mat("Mat_Bridge_WoodWarm", "#A47247", 0.82),
        "wood_dark": make_mat("Mat_Bridge_WoodDark", "#6B452A", 0.86),
        "stone_a": make_mat("Mat_Bridge_StonePierA", "#B5A58B", 0.90),
        "stone_b": make_mat("Mat_Bridge_StonePierB", "#9A8B73", 0.92),
        "cobble_tan": make_mat("Mat_Bridge_CobbleTan", "#B98D68", 0.88),
        "cobble_terra": make_mat("Mat_Bridge_CobbleTerra", "#A67157", 0.88),
        "cobble_slate": make_mat("Mat_Bridge_CobbleSlate", "#8E7F72", 0.90),
        "patch_teal": make_mat("Mat_Bridge_PatchTeal", "#5AA2A6", 0.82),
        "patch_slate": make_mat("Mat_Bridge_PatchBlue", "#5B6487", 0.84),
        "patch_mustard": make_mat("Mat_Bridge_PatchMustard", "#D8AF4D", 0.80),
        "patch_shingle": make_mat("Mat_Bridge_ShingleTerra", "#AE6E56", 0.86),
        "stud": make_mat("Mat_Bridge_RivetStud", "#5A4230", 0.55, metallic=0.3),
        "lantern_frame": make_mat("Mat_Bridge_LanternFrame", "#3B2E26", 0.60, metallic=0.35),
        "lantern_glow": make_mat("Mat_Bridge_LanternGlow", "#FFF3BE", 0.25, emission="#FFCA57", em_strength=3.6),
        "banner_red": make_mat("Mat_Bridge_BannerRed", "#C84B42", 0.78),
        "banner_cyan": make_mat("Mat_Bridge_BannerCyan", "#4AA8AE", 0.78),
        "banner_gold": make_mat("Mat_Bridge_BannerGold", "#E0B446", 0.78),
        "rope": make_mat("Mat_Bridge_Rope", "#C8AF84", 0.90),
        "leaf_green": make_mat("Mat_Bridge_LeafGreen", "#4C8C42", 0.80),
        "wire": make_mat("Mat_Bridge_WireGuideYellow", "#FFD438", 0.35, emission="#FFC424", em_strength=1.5),
    }


def add_box(bm, center, size, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    sx, sy, sz = size
    for v in verts:
        v.co = xf @ Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
    return verts


def add_cyl(bm, center, r_bot, height, segs=12, mat_idx=0, rot_euler=(0.0, 0.0, 0.0), r_top=None):
    if r_top is None:
        r_top = r_bot
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segs,
        radius1=r_bot, radius2=r_top, depth=height
    )
    verts = res["verts"]
    for v in verts:
        v.co = xf @ v.co
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
    return verts


def finalize_mesh(bm, name, mats, col, parent=None, loc=(0.0, 0.0, 0.0)):
    mesh = bpy.data.meshes.new(name + "_MeshData")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    for m in mats:
        obj.data.materials.append(m)
    col.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    obj.location = loc
    return obj


def build_wireframe_guide(col, mats, root):
    bm = bmesh.new()
    half_w = 3.45
    half_l = 8.0
    apex_h = 5.10
    # Dashed ground perimeter & apex ridge
    steps = 16
    for i in range(steps):
        if i % 2 != 0:
            continue
        t0 = -half_l + (2.0 * half_l) * (i / steps)
        t1 = -half_l + (2.0 * half_l) * ((i + 0.75) / steps)
        ym = 0.5 * (t0 + t1)
        seg_l = t1 - t0
        add_box(bm, (-half_w, ym, 0.08), (0.10, seg_l, 0.10), 0)
        add_box(bm, (half_w, ym, 0.08), (0.10, seg_l, 0.10), 0)
        add_box(bm, (0.0, ym, apex_h), (0.10, seg_l, 0.10), 0)

    # End A-frame outlines
    slant_len = math.hypot(half_w, apex_h)
    slant_ang = math.atan2(apex_h, half_w)
    for sy in (-half_l, half_l):
        add_box(bm, (0.0, sy, 0.08), (half_w * 2.0, 0.10, 0.10), 0)
        add_box(bm, (-half_w * 0.5, sy, apex_h * 0.5), (slant_len, 0.10, 0.10), 0, rot_euler=(0.0, -slant_ang, 0.0))
        add_box(bm, (half_w * 0.5, sy, apex_h * 0.5), (slant_len, 0.10, 0.10), 0, rot_euler=(0.0, slant_ang, 0.0))

    return finalize_mesh(bm, "Bridge_Wireframe_Guide", [mats["wire"]], col, parent=root)


def build_deck_and_piers(col, mats, root):
    bm = bmesh.new()
    ml = [
        mats["stone_a"],       # 0
        mats["stone_b"],       # 1
        mats["cobble_tan"],    # 2
        mats["cobble_terra"],  # 3
        mats["cobble_slate"],  # 4
        mats["wood_warm"],     # 5
        mats["wood_dark"],     # 6
        mats["kraft"],         # 7
    ]

    half_w = 3.20
    half_l = 8.00

    # Structural girder underside base slab
    add_box(bm, (0.0, 0.0, -0.35), (6.50, 16.40, 0.55), 6)
    add_box(bm, (0.0, 0.0, -0.10), (6.65, 16.20, 0.18), 7)

    # Raised stone/cardboard walkways curbs along L & R interior sides (as seen in interior ref)
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 3.10, 0.0, 0.10), (0.68, 16.0, 0.24), 7)

    # Cobblestone brick deck rows inside bridge corridor (Y = -7.8..+7.8, X = -2.5..+2.5)
    rng = random.Random(42)
    rows = 24
    cols_x = 9
    tile_l = 15.6 / rows
    tile_w = 5.0 / cols_x
    for r in range(rows):
        yc = -7.8 + (r + 0.5) * tile_l
        x_stagger = (0.14 if r % 2 == 1 else -0.14)
        for c in range(cols_x):
            xc = -2.5 + (c + 0.5) * tile_w + x_stagger * 0.4
            xc = max(-2.45, min(2.45, xc))
            m_idx = rng.choice([2, 2, 3, 4])
            h_var = rng.uniform(0.08, 0.13)
            add_box(bm, (xc, yc, h_var * 0.5 - 0.02), (tile_w * 0.90, tile_l * 0.90, h_var), m_idx)

    # Entrance & Exit Wooden Plank Aprons extending past stone piers (Y = -10.8..-8.0 & +8.0..+10.8)
    for sy in (-1.0, 1.0):
        y_base = sy * 9.4
        # Under-beams & diagonal support struts
        for sx in (-1.45, 0.0, 1.45):
            add_box(bm, (sx, sy * 9.35, -0.20), (0.28, 3.0, 0.28), 6)
        for sx in (-1.65, 1.65):
            add_box(bm, (sx, sy * 8.65, -0.95), (0.24, 1.9, 0.24), 6, rot_euler=(sy * math.radians(-38), 0.0, 0.0))

        # 5 wooden plank rows of outer bridge apron
        for pi in range(5):
            yp = sy * (8.18 + pi * 0.56)
            for ci in range(4):
                xp = -1.62 + ci * 1.08
                m_w = 5 if (pi + ci) % 2 == 0 else 7
                add_box(bm, (xp, yp, 0.02), (1.02, 0.50, 0.14), m_w)
        # Side wooden edge trims
        for sx in (-1.0, 1.0):
            add_box(bm, (sx * 2.22, y_base, 0.08), (0.18, 2.90, 0.22), 5)

    # Carved Papercraft Stone Bridge Piers (4 abutments on ends + 2 middle piers descending -4.2m into water)
    for sy in (-1.0, 1.0):
        for sx in (-1.0, 1.0):
            px, py = sx * 3.15, sy * 7.20
            add_box(bm, (px, py, -1.85), (1.75, 2.15, 3.70), 1)
            add_box(bm, (px, py, -0.30), (1.92, 2.32, 0.55), 0)
            # Individual corner stone blocks matching reference
            for bz in (-0.85, -1.55, -2.25):
                add_box(bm, (px + sx * 0.12, py + sy * 0.12, bz), (1.84, 2.22, 0.45), 0 if int(abs(bz)*10)%2==0 else 1)

    for px in (-3.10, 3.10):
        add_box(bm, (px, 0.0, -2.0), (1.40, 1.80, 3.8), 1)

    return finalize_mesh(bm, "Stage1_BridgeDeck_And_Piers", ml, col, parent=root)


def add_beam_between(bm, p0, p1, width, thick, mat_idx, up_hint=Vector((0.0, 0.0, 1.0))):
    """Build a crisp oriented rectangular beam from 3D point p0 to p1 using exact vector basis."""
    p0v = Vector(p0)
    p1v = Vector(p1)
    delta = p1v - p0v
    length = delta.length
    if length < 1e-4:
        return
    y_ax = delta / length
    if abs(y_ax.dot(up_hint.normalized())) > 0.98:
        up_hint = Vector((1.0, 0.0, 0.0))
    x_ax = y_ax.cross(up_hint).normalized()
    z_ax = x_ax.cross(y_ax).normalized()
    rot_mat = Matrix((x_ax, y_ax, z_ax)).transposed()
    center = 0.5 * (p0v + p1v)

    hx, hy, hz = width * 0.5, length * 0.5, thick * 0.5
    corners = [
        Vector((-hx, -hy, -hz)), Vector((hx, -hy, -hz)), Vector((hx, hy, -hz)), Vector((-hx, hy, -hz)),
        Vector((-hx, -hy, hz)), Vector((hx, -hy, hz)), Vector((hx, hy, hz)), Vector((-hx, hy, hz)),
    ]
    verts = [bm.verts.new(center + rot_mat @ c) for c in corners]
    faces = [
        (0, 3, 2, 1), (4, 5, 6, 7),
        (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7),
    ]
    for fv in faces:
        f = bm.faces.new([verts[k] for k in fv])
        f.material_index = mat_idx


def build_aframe_trusses(col, mats, root):
    bm = bmesh.new()
    ml = [
        mats["kraft"],         # 0
        mats["wood_dark"],     # 1
        mats["corrugated"],    # 2
        mats["stud"],          # 3
        mats["wood_warm"],     # 4
    ]

    half_w = 3.45
    apex_h = 5.10

    def roof_pt(sx, y, u, out_off=0.0):
        n_out = Vector((sx * apex_h, 0.0, half_w)).normalized()
        return Vector((sx * half_w * (1.0 - u), y, apex_h * u)) + n_out * out_off

    bay_y_positions = [-7.8, -3.9, 0.0, 3.9, 7.8]
    for by in bay_y_positions:
        # Left & right inclined thick A-frame rafters (angled crisp V apex, resting cleanly on piers)
        for sx in (-1.0, 1.0):
            p_bot = roof_pt(sx, by, -0.02, out_off=0.02)
            p_top = roof_pt(sx, by, 1.02, out_off=0.02)
            n_out = Vector((sx * apex_h, 0.0, half_w)).normalized()
            add_beam_between(bm, p_bot, p_top, 0.44, 0.36, 0, up_hint=n_out)
            # Inner wood flange strip flush underneath rafter
            add_beam_between(bm, roof_pt(sx, by, 0.04, out_off=-0.16), roof_pt(sx, by, 0.94, out_off=-0.16), 0.28, 0.16, 4, up_hint=n_out)
            # Rivet studs along beam exterior face
            for r_i in range(4):
                t = (r_i + 0.5) / 4.0
                rp = roof_pt(sx, by, t, out_off=0.22)
                add_box(bm, (rp.x, rp.y - 0.16, rp.z), (0.08, 0.06, 0.08), 3)
                add_box(bm, (rp.x, rp.y + 0.16, rp.z), (0.08, 0.06, 0.08), 3)

        # High overhead horizontal collar tie beam (at Z = 3.40m, leaving full center hallway open!)
        tie_z = 3.40
        u_tie = tie_z / apex_h
        tie_half_x = half_w * (1.0 - u_tie) + 0.15
        add_box(bm, (0.0, by, tie_z), (tie_half_x * 2.0, 0.38, 0.28), 4)
        # King post above tie beam + neat high corner knee braces tucked safely into upper triangles!
        add_box(bm, (0.0, by, 4.18), (0.24, 0.30, 1.30), 1)
        for sx in (-1.0, 1.0):
            p_wall = roof_pt(sx, by, 0.50, out_off=-0.10)  # Z = 2.55m, X = ±1.72m
            p_tie = Vector((sx * 0.72, by, tie_z - 0.05))  # Z = 3.35m, X = ±0.72m
            add_beam_between(bm, p_wall, p_tie, 0.22, 0.18, 1)

        # Exterior purlin rail & flat sloped diagonal rib between bays (lies 100% flat ON roof plane!)
        if by < 7.0:
            y0_bay = by + 0.12
            y1_bay = by + 3.78
            for sx in (-1.0, 1.0):
                n_out = Vector((sx * apex_h, 0.0, half_w)).normalized()
                # Horizontal purlin at u=0.50
                add_beam_between(bm, roof_pt(sx, y0_bay, 0.50, 0.06), roof_pt(sx, y1_bay, 0.50, 0.06), 0.20, 0.14, 2, up_hint=n_out)
                # Diagonal cross-brace sitting cleanly inside bay on the roof surface (alternating bay pattern like ref!)
                if int(round((by + 7.8) / 3.9)) % 2 == 0:
                    d0, d1 = roof_pt(sx, y0_bay, 0.08, 0.14), roof_pt(sx, y1_bay, 0.92, 0.14)
                else:
                    d0, d1 = roof_pt(sx, y0_bay, 0.92, 0.14), roof_pt(sx, y1_bay, 0.08, 0.14)
                add_beam_between(bm, d0, d1, 0.34, 0.14, 0, up_hint=n_out)

    # Apex corrugated ridge cap beam spanning full 16m length
    add_box(bm, (0.0, 0.0, apex_h + 0.12), (0.50, 16.40, 0.32), 2)
    add_box(bm, (0.0, 0.0, apex_h + 0.28), (0.34, 16.50, 0.12), 0)

    # Entrance & exit portal timber posts (clear central doorway X = -2.4..+2.4)
    for sy in (-1.0, 1.0):
        py = sy * 7.85
        for sx in (-1.0, 1.0):
            add_box(bm, (sx * 2.50, py, 1.45), (0.34, 0.34, 2.90), 1)
            p_p = Vector((sx * 2.45, py, 2.05))
            p_b = Vector((sx * 1.40, py, 3.05))
            add_beam_between(bm, p_p, p_b, 0.22, 0.20, 4)

    return finalize_mesh(bm, "Stage1_Bridge_AFrameTrusses", ml, col, parent=root)


def build_interior_lanterns_and_props(col, mats, root):
    bm = bmesh.new()
    ml = [
        mats["lantern_frame"],  # 0
        mats["lantern_glow"],   # 1
        mats["wood_warm"],      # 2
        mats["wood_dark"],      # 3
        mats["kraft"],          # 4
        mats["kraft_light"],    # 5
        mats["banner_red"],     # 6
        mats["banner_cyan"],    # 7
        mats["banner_gold"],    # 8
        mats["rope"],           # 9
        mats["leaf_green"],     # 10
    ]

    # 4 Warm Interior Hanging Lanterns + 4 Entrance/Exit Porch Lanterns
    for ly in (-7.8, -3.9, 3.9, 7.8):
        is_end = abs(ly) > 6.0
        for sx in (-1.0, 1.0):
            lx = sx * (2.82 if is_end else 1.55)
            lz = (2.35 if is_end else 2.95)
            # Bracket arm
            if is_end:
                add_box(bm, (lx - sx * 0.25, ly + (0.28 if ly > 0 else -0.28), lz + 0.32), (0.55, 0.10, 0.10), 3)
            else:
                add_box(bm, (lx, ly, lz + 0.34), (0.08, 0.08, 0.36), 0)
            # Lantern cap + glow glass + bottom base
            add_box(bm, (lx, ly, lz + 0.16), (0.30, 0.30, 0.08), 0)
            add_box(bm, (lx, ly, lz), (0.24, 0.24, 0.26), 1)
            add_box(bm, (lx, ly, lz - 0.16), (0.28, 0.28, 0.07), 0)

    # Overhead Rope String & Crisp Triangular Bunting Pennants hanging under tie beams (Z = 3.22..2.85)
    banner_colors = [6, 7, 8, 6, 8, 7, 6]
    for by in (-5.8, -1.9, 1.9, 5.8):
        add_box(bm, (0.0, by, 3.24), (2.25, 0.04, 0.04), 9)
        for bi in range(7):
            bx = -0.96 + bi * 0.32
            top_z = 3.24 - math.sin((bi / 6.0) * math.pi) * 0.10
            # True pointed downward triangle extruded 0.03m in Y!
            w_t = 0.12
            h_t = 0.30
            p0 = bm.verts.new((bx - w_t, by - 0.015, top_z))
            p1 = bm.verts.new((bx + w_t, by - 0.015, top_z))
            p2 = bm.verts.new((bx, by - 0.015, top_z - h_t))
            q0 = bm.verts.new((bx - w_t, by + 0.015, top_z))
            q1 = bm.verts.new((bx + w_t, by + 0.015, top_z))
            q2 = bm.verts.new((bx, by + 0.015, top_z - h_t))
            mc = banner_colors[bi]
            for fvs in [(p0, p2, p1), (q0, q1, q2), (p0, p1, q1, q0), (p1, p2, q2, q1), (p2, p0, q0, q2)]:
                f = bm.faces.new(fvs)
                f.material_index = mc

    # Decorative crates, wagon & low-poly potted fern tufts along side curbs (|X| >= 2.65m, central 5.2m 100% open!)
    add_box(bm, (-2.68, -5.0, 0.42), (0.68, 1.10, 0.34), 2)
    add_box(bm, (-2.68, -4.9, 0.76), (0.48, 0.52, 0.32), 4)
    add_box(bm, (2.72, -3.5, 0.38), (0.64, 0.68, 0.48), 4)
    add_box(bm, (2.72, 3.2, 0.36), (0.60, 0.80, 0.42), 5)
    add_box(bm, (2.72, 3.1, 0.74), (0.44, 0.44, 0.34), 4)
    # Faceted potted fern plants on stone curbs (replacing blocky cubes)
    for fx, fy in ((2.78, -6.4), (-2.78, 6.4), (-2.78, -6.4), (2.78, 6.4)):
        add_cyl(bm, (fx, fy, 0.30), 0.20, 0.32, segs=7, mat_idx=2, r_top=0.26)
        for li in range(5):
            ang = (li / 5.0) * math.pi * 2.0
            add_box(bm, (fx + math.cos(ang) * 0.16, fy + math.sin(ang) * 0.16, 0.54), (0.28, 0.10, 0.05), 10, rot_euler=(0.0, math.radians(-35), ang))

    return finalize_mesh(bm, "Stage1_Bridge_InteriorDetails", ml, col, parent=root)


def add_sloped_panel_with_cutout(bm, side_sign, y0, y1, u0, u1, half_w, apex_h, thickness, mat_idx, hole_type=None):
    """Build a crisp quadrilateral slope panel along the A-frame wall, optionally punching a clean diamond or triangle cutout window!
    u in [0..1] along slope from bottom eave (u=0) to apex (u=1).
    """
    n_out = Vector((side_sign * apex_h, 0.0, half_w)).normalized()

    def pt(y, u, offset_n):
        x = side_sign * half_w * (1.0 - u)
        z = apex_h * u
        return Vector((x, y, z)) + n_out * offset_n

    # Outer 4 corners (SW, SE, NE, NW in (y, u) coords)
    if hole_type is None:
        p0 = pt(y0, u0, 0.0)
        p1 = pt(y1, u0, 0.0)
        p2 = pt(y1, u1, 0.0)
        p3 = pt(y0, u1, 0.0)
        q0 = pt(y0, u0, thickness)
        q1 = pt(y1, u0, thickness)
        q2 = pt(y1, u1, thickness)
        q3 = pt(y0, u1, thickness)
        vs = [bm.verts.new(p) for p in (p0, p1, p2, p3, q0, q1, q2, q3)]
        faces = [
            (0, 3, 2, 1), (4, 5, 6, 7),
            (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)
        ]
        for fverts in faces:
            f = bm.faces.new([vs[k] for k in fverts])
            f.material_index = mat_idx
        return

    # Cutout window (diamond or triangle!) cleanly stitched with 4 surrounding quads & bevel window frame
    ym = 0.5 * (y0 + y1)
    um = 0.5 * (u0 + u1)
    dy = (y1 - y0) * 0.24
    du = (u1 - u0) * 0.24

    if hole_type == "diamond":
        hole_yu = [(ym, um - du), (ym + dy, um), (ym, um + du), (ym - dy, um)]
        outer_yu = [(y0, u0), (y1, u0), (y1, u1), (y0, u1)]
    else:  # triangle cutout
        hole_yu = [(ym - dy, um - du * 0.8), (ym + dy, um - du * 0.8), (ym, um + du), (ym - dy * 0.5, um + du * 0.1)]
        # Make clean 3-corner mapped to 4 boundary sectors via duplicated corner split -> better: 3 segments!
        tri = [(ym - dy, um - du * 0.85), (ym + dy, um - du * 0.85), (ym, um + du)]
        outer = [(y0, u0), (y1, u0), (y1, u1), (y0, u1)]
        # Connect outer quad corners to 3 inner triangle vertices (5 surrounding faces!)
        v_in_b = [bm.verts.new(pt(y, u, 0.0)) for (y, u) in tri]
        v_in_t = [bm.verts.new(pt(y, u, thickness)) for (y, u) in tri]
        v_out_b = [bm.verts.new(pt(y, u, 0.0)) for (y, u) in outer]
        v_out_t = [bm.verts.new(pt(y, u, thickness)) for (y, u) in outer]
        sectors = [
            (v_out_b[0], v_out_b[1], v_in_b[1], v_in_b[0]),
            (v_out_b[1], v_out_b[2], v_in_b[2], v_in_b[1]),
            (v_out_b[2], v_out_b[3], v_in_b[2]),
            (v_out_b[3], v_out_b[0], v_in_b[0], v_in_b[2]),
        ]
        sectors_t = [
            (v_out_t[0], v_in_t[0], v_in_t[1], v_out_t[1]),
            (v_out_t[1], v_in_t[1], v_in_t[2], v_out_t[2]),
            (v_out_t[2], v_in_t[2], v_out_t[3]),
            (v_out_t[3], v_in_t[2], v_in_t[0], v_out_t[0]),
        ]
        for s in sectors + sectors_t:
            f = bm.faces.new(s)
            f.material_index = mat_idx
        for i in range(3):
            j = (i + 1) % 3
            f = bm.faces.new((v_in_b[i], v_in_b[j], v_in_t[j], v_in_t[i]))
            f.material_index = 0  # corrugated rim inside cutout
        for i in range(4):
            j = (i + 1) % 4
            f = bm.faces.new((v_out_b[j], v_out_b[i], v_out_t[i], v_out_t[j]))
            f.material_index = mat_idx
        return

    v_in_b = [bm.verts.new(pt(y, u, 0.0)) for (y, u) in hole_yu]
    v_in_t = [bm.verts.new(pt(y, u, thickness)) for (y, u) in hole_yu]
    v_out_b = [bm.verts.new(pt(y, u, 0.0)) for (y, u) in outer_yu]
    v_out_t = [bm.verts.new(pt(y, u, thickness)) for (y, u) in outer_yu]
    for i in range(4):
        j = (i + 1) % 4
        f1 = bm.faces.new((v_out_b[i], v_out_b[j], v_in_b[j], v_in_b[i]))
        f2 = bm.faces.new((v_out_t[j], v_out_t[i], v_in_t[i], v_in_t[j]))
        f3 = bm.faces.new((v_in_b[i], v_in_b[j], v_in_t[j], v_in_t[i]))
        f4 = bm.faces.new((v_out_b[j], v_out_b[i], v_out_t[i], v_out_t[j]))
        f1.material_index = mat_idx
        f2.material_index = mat_idx
        f3.material_index = 0  # kraft corrugated window rim!
        f4.material_index = mat_idx


def build_patchwork_roof_panels(col, mats, root):
    bm = bmesh.new()
    ml = [
        mats["kraft"],          # 0
        mats["corrugated"],     # 1
        mats["patch_teal"],     # 2
        mats["patch_slate"],    # 3
        mats["patch_mustard"],  # 4
        mats["patch_shingle"],  # 5
        mats["kraft_light"],    # 6
        mats["stud"],           # 7
    ]

    half_w = 3.45
    apex_h = 5.10

    # 4 bays between the 5 A-frames: [-7.8..-3.9], [-3.9..0], [0..3.9], [3.9..7.8]
    bays = [(-7.76, -3.94), (-3.86, -0.04), (0.04, 3.86), (3.94, 7.76)]
    # Patchwork pattern per bay/tier matching exterior reference image
    tier_defs = [
        # (u0, u1, left_mats, right_mats, cutout_bays_L, cutout_bays_R)
        (0.03, 0.34, [3, 4, 2, 1], [1, 2, 4, 3], {}, {}),
        (0.35, 0.66, [5, 1, 2, 5], [2, 5, 1, 5], {1: "triangle", 2: "diamond"}, {0: "diamond", 3: "triangle"}),
        (0.67, 0.98, [5, 0, 5, 0], [0, 5, 0, 5], {0: "diamond", 3: "triangle"}, {1: "triangle", 2: "diamond"}),
    ]

    for bay_i, (y0, y1) in enumerate(bays):
        for u0, u1, lmats, rmats, cutL, cutR in tier_defs:
            add_sloped_panel_with_cutout(
                bm, -1.0, y0, y1, u0, u1, half_w, apex_h, 0.11,
                lmats[bay_i], hole_type=cutL.get(bay_i, None)
            )
            add_sloped_panel_with_cutout(
                bm, 1.0, y0, y1, u0, u1, half_w, apex_h, 0.11,
                rmats[bay_i], hole_type=cutR.get(bay_i, None)
            )

    # Extra decorative overlapping shingle flaps on outer lower roof
    for sx in (-1.0, 1.0):
        for sy in (-5.8, -1.9, 1.9, 5.8):
            add_sloped_panel_with_cutout(bm, sx, sy - 0.55, sy + 0.55, 0.08, 0.28, half_w, apex_h, 0.16, 6 if sy < 0 else 4)

    return finalize_mesh(bm, "Stage2_Bridge_PatchworkRoof", ml, col, parent=root)


def setup_viewport_and_render(col_wire, col_s1, col_s2):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES" if "CYCLES" in bpy.context.preferences.addons else "BLENDER_EEVEE_NEXT"
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except Exception:
        scene.render.engine = "CYCLES"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720

    # Sunlight & soft fill world
    world = bpy.data.worlds.new("BridgePreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.62, 0.80, 0.94, 1.0)
        bg.inputs["Strength"].default_value = 0.95

    sun_data = bpy.data.lights.new("PreviewSun", type="SUN")
    sun_data.energy = 3.2
    sun = bpy.data.objects.new("PreviewSun", sun_data)
    scene.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(48), math.radians(-22), math.radians(38))

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def look_at(loc, target):
        d = (Vector(target) - Vector(loc)).normalized()
        cam.location = loc
        cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

    # Exterior full-length 3/4 view showing piers, aprons, A-frame trusses & roof cutouts
    col_wire.hide_render = True
    look_at((18.5, -18.5, 11.2), (0.0, 0.0, 1.8))
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "ch4_covered_bridge_exterior.png")
    bpy.ops.render.render(write_still=True)

    # Interior render looking down corridor
    look_at((0.0, -9.8, 1.85), (0.0, 4.0, 1.50))
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "ch4_covered_bridge_interior.png")
    bpy.ops.render.render(write_still=True)

    # Remove helper camera/sun before saving .blend, leave clean VIEW_3D shading!
    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.objects.remove(sun, do_unlink=True)
    col_wire.hide_render = False
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                sp = area.spaces.active
                if sp and hasattr(sp, "shading"):
                    sp.shading.type = "MATERIAL"


def main():
    clear_scene()
    mats = build_materials()

    col_root = ensure_collection("CoveredBridge_Prism")
    col_wire = ensure_collection("01_Wireframe_Guide", col_root)
    col_s1 = ensure_collection("02_Stage1_BridgeDeck_And_Frame", col_root)
    col_s2 = ensure_collection("03_Stage2_Patchwork_Roof", col_root)

    root = bpy.data.objects.new("CoveredBridge_Prism_Root", None)
    col_root.objects.link(root)

    build_wireframe_guide(col_wire, mats, root)
    build_deck_and_piers(col_s1, mats, root)
    build_aframe_trusses(col_s1, mats, root)
    build_interior_lanterns_and_props(col_s1, mats, root)
    build_patchwork_roof_panels(col_s2, mats, root)

    setup_viewport_and_render(col_wire, col_s1, col_s2)

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[OK] Saved {BLEND_PATH}")


if __name__ == "__main__":
    main()
