"""Build Chapter 3: Arid Canyon & Desert Ruins — Living Desert Props Kit (.blend).

10 handcrafted Tearaway Unfolded papercraft desert storytelling props (1 unit = 1m, flat-shaded, zero N-gons,
bottom-center pivots at Z=0, matching Mat_Ch3_* palette 1:1 with Chapter3CanyonAtmosphereBuilder.cs):
  1. Ch3_NomadTent_Shade       (Slanted striped cloth canopy on 4 cedar poles + woven rug)
  2. Ch3_DesertCampfire_Pit    (Cobble ring + crossed logs + layered origami amber flame)
  3. Ch3_BrokenClayPot_Cluster (3 amphorae/pots, 1 tipped spilling sand)
  4. Ch3_AncientWall_Fragment  (Stepped crumbled ruin wall + cyan mosaic niche + fallen blocks)
  5. Ch3_SandstoneObelisk_Small(Tapered ruin marker obelisk + gold collar + cyan glyphs)
  6. Ch3_WoodenCrate_Stack     (3 strapped expedition crates + rope coil)
  7. Ch3_BoneRib_Fossil        (Stylized curved desert ribcage arches half-buried in sand)
  8. Ch3_DatePalm_Paper        (Curved segmented palm trunk + folded fan fronds + date clusters)
  9. Ch3_WindBunting_Line      (Twin 5.4m cedar poles + sagging festive pennant cord, clear >=4.6m)
 10. Ch3_SandStone_StepCluster (Low flat sandstone slabs <=0.34m + prickly pear succulents)

Usage:
    D:\\Tools\\Blender\\blender.exe --background --python Tools/Blender/build_ch3_desert_living_props.py
"""

import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

_BLENDER_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch3_desert_living_props_kit.blend")
RENDER_DIR = r"C:\Users\T\.gemini\antigravity\brain\d0f784cc-f5c5-44f0-afa5-2595eac1f67e"


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(bpy.data.collections):
        bpy.data.collections.remove(col)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)
    for cam in list(bpy.data.cameras):
        bpy.data.cameras.remove(cam)
    for lt in list(bpy.data.lights):
        bpy.data.lights.remove(lt)


def get_col(name, parent=None):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name)
        (bpy.context.scene.collection if parent is None else parent).children.link(c)
    return c


def create_empty(name, col, location=(0, 0, 0)):
    o = bpy.data.objects.new(name, None)
    o.location = location
    col.objects.link(o)
    return o


def make_mat(name, rgba, roughness=0.80, metallic=0.0, emission=None, emission_strength=0.0, alpha=1.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emission is not None and emission_strength > 0:
        bsdf.inputs["Emission Color"].default_value = (*emission[:3], 1.0)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    if alpha < 0.999:
        bsdf.inputs["Alpha"].default_value = alpha
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def build_materials():
    return {
        "sandstone_light":  make_mat("Mat_Ch3_SandstoneLight",  (0.87, 0.61, 0.34, 1.0), 0.84),
        "sandstone_mid":    make_mat("Mat_Ch3_SandstoneMid",    (0.79, 0.43, 0.27, 1.0), 0.86),
        "terracotta":       make_mat("Mat_Ch3_Terracotta",      (0.68, 0.31, 0.20, 1.0), 0.86),
        "terracotta_dark":  make_mat("Mat_Ch3_TerracottaDark",  (0.35, 0.23, 0.28, 1.0), 0.88),
        "sand_flap":        make_mat("Mat_Ch3_SandFlap",        (0.93, 0.72, 0.44, 1.0), 0.82),
        "cactus_green":     make_mat("Mat_Ch3_CactusGreen",     (0.26, 0.56, 0.33, 1.0), 0.80),
        "acacia_olive":     make_mat("Mat_Ch3_AcaciaOlive",     (0.44, 0.52, 0.24, 1.0), 0.85),
        "desert_gold_leaf": make_mat("Mat_Ch3_DesertGoldLeaf",  (0.78, 0.60, 0.24, 1.0), 0.84),
        "cedar_wood":       make_mat("Mat_Ch3_CedarWood",       (0.48, 0.26, 0.16, 1.0), 0.84),
        "crimson_cloth":    make_mat("Mat_Ch3_CrimsonCloth",    (0.86, 0.22, 0.19, 1.0), 0.72),
        "chevron_gold":     make_mat("Mat_Ch3_ChevronGold",     (0.98, 0.75, 0.22, 1.0), 0.60, emission=(0.35, 0.24, 0.04), emission_strength=0.45),
        "cloth_cream":      make_mat("Mat_Ch3_ClothCream",      (0.94, 0.89, 0.78, 1.0), 0.82),
        "oasis_cyan":       make_mat("Mat_Ch3_OasisCyan",       (0.14, 0.71, 0.69, 1.0), 0.24, alpha=0.86),
        "amber_glow":       make_mat("Mat_Ch3_AmberGlow",       (1.00, 0.68, 0.18, 1.0), 0.40, emission=(1.0, 0.62, 0.14), emission_strength=1.8),
    }


def _tag_faces(bm, vset, mat_idx):
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx


def add_box(bm, center, size, mat_idx=0, taper_top=1.0, rot_euler=(0.0, 0.0, 0.0)):
    sx, sy, sz = size
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        t = taper_top if v.co.z > 0 else 1.0
        v.co = xf @ Vector((v.co.x * sx * t, v.co.y * sy * t, v.co.z * sz))
    _tag_faces(bm, set(verts), mat_idx)
    return verts


def add_prism(bm, center, r_bot, r_top, height, segs=6, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    """Closed prism/frustum strictly built from quads & triangulated caps (zero N-gons!)."""
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    hz = height * 0.5
    vb, vt = [], []
    for i in range(segs):
        a = (2.0 * math.pi * i) / segs
        ca, sa = math.cos(a), math.sin(a)
        vb.append(bm.verts.new(xf @ Vector((ca * r_bot, sa * r_bot, -hz))))
        vt.append(bm.verts.new(xf @ Vector((ca * r_top, sa * r_top,  hz))))
    cb = bm.verts.new(xf @ Vector((0, 0, -hz)))
    ct = bm.verts.new(xf @ Vector((0, 0,  hz)))
    for i in range(segs):
        j = (i + 1) % segs
        bm.faces.new((vb[i], vb[j], vt[j], vt[i])).material_index = mat_idx
        bm.faces.new((cb, vb[j], vb[i])).material_index = mat_idx
        bm.faces.new((ct, vt[i], vt[j])).material_index = mat_idx


def add_strut(bm, p0, p1, radius, segs=4, mat_idx=0, extend=0.0):
    a, b = Vector(p0), Vector(p1)
    d = b - a
    length = d.length
    if length < 1e-4:
        return
    u = d / length
    q = Vector((0, 0, 1)).rotation_difference(u)
    mid = (a + b) * 0.5
    add_prism(bm, mid, radius, radius, length + extend, segs=segs, mat_idx=mat_idx, rot_euler=q.to_euler())


def add_pyramid(bm, center, rx, ry, height, segs=4, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    hz = height * 0.5
    base = []
    for i in range(segs):
        a = (2.0 * math.pi * i) / segs + (math.pi * 0.25 if segs == 4 else 0.0)
        base.append(bm.verts.new(xf @ Vector((math.cos(a) * rx, math.sin(a) * ry, -hz))))
    apex = bm.verts.new(xf @ Vector((0, 0, hz)))
    cb = bm.verts.new(xf @ Vector((0, 0, -hz)))
    for i in range(segs):
        j = (i + 1) % segs
        bm.faces.new((base[i], base[j], apex)).material_index = mat_idx
        bm.faces.new((cb, base[j], base[i])).material_index = mat_idx


def add_lathe(bm, profile_rz, segs=8, xf=None, mat_idx_fn=None):
    """Build closed lathe shape strictly out of quads + fan tris (zero N-gons!)."""
    if xf is None:
        xf = Matrix.Identity(4)
    rings = []
    for r, z in profile_rz:
        ring = []
        for i in range(segs):
            a = (2.0 * math.pi * i) / segs
            ring.append(bm.verts.new(xf @ Vector((math.cos(a) * r, math.sin(a) * r, z))))
        rings.append(ring)
    for k in range(len(rings) - 1):
        mi = mat_idx_fn(k) if mat_idx_fn else 0
        for i in range(segs):
            j = (i + 1) % segs
            bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i])).material_index = mi
    # Bottom & top triangle caps
    cb = bm.verts.new(xf @ Vector((0, 0, profile_rz[0][1])))
    ct = bm.verts.new(xf @ Vector((0, 0, profile_rz[-1][1])))
    mb = mat_idx_fn(0) if mat_idx_fn else 0
    mt = mat_idx_fn(len(rings) - 2) if mat_idx_fn else 0
    for i in range(segs):
        j = (i + 1) % segs
        bm.faces.new((cb, rings[0][j], rings[0][i])).material_index = mb
        bm.faces.new((ct, rings[-1][i], rings[-1][j])).material_index = mt


def finalize(bm, name, mat_list, col, parent=None, local_pos=(0, 0, 0)):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if len(f.verts) > 4:
            bmesh.ops.triangulate(bm, faces=[f])
    for f in bm.faces:
        f.smooth = False
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    for m in mat_list:
        mesh.materials.append(m)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = local_pos
    col.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    return obj


# ==============================================================================
# 10 NEW LIVING DESERT CANYON ASSETS
# ==============================================================================

def build_nomad_tent(col, mats, location):
    root = create_empty("Ch3_NomadTent_Shade", col, location)
    bm = bmesh.new()
    ml = [mats["cedar_wood"], mats["crimson_cloth"], mats["cloth_cream"], mats["chevron_gold"], mats["sandstone_mid"]]

    # 4 corner poles (taller front +Y = 3.05m, shorter back -Y = 2.25m)
    slope_ang = math.atan2(3.05 - 2.25, 3.30)  # +13.6 deg
    z_mid = (2.25 + 3.05) * 0.5 + 0.06
    corners = [(-2.05, -1.65, 2.25), (2.05, -1.65, 2.25), (-2.05, 1.65, 3.05), (2.05, 1.65, 3.05)]
    for cx, cy, h in corners:
        add_prism(bm, (cx, cy, h * 0.5), 0.11, 0.085, h, segs=6, mat_idx=0)
        add_prism(bm, (cx, cy, 0.12), 0.24, 0.17, 0.24, segs=6, mat_idx=4)
        # Brass finial rises cleanly above the slanted canopy roof
        add_pyramid(bm, (cx, cy, h + 0.26), 0.11, 0.11, 0.28, segs=4, mat_idx=3)

    # Slanted striped canopy (5 alternating folded panels)
    for s in range(5):
        px = -1.76 + s * 0.88
        mi = 1 if s % 2 == 0 else 2
        add_box(bm, (px, 0.0, z_mid), (0.90, 3.85, 0.09), mat_idx=mi, rot_euler=(slope_ang, 0, 0))
        # Subtle valance flap flush under front & back lip
        add_box(bm, (px, 1.88, 2.98), (0.88, 0.07, 0.34), mat_idx=3 if s == 2 else mi, rot_euler=(-0.10, 0, 0))
        add_box(bm, (px, -1.88, 2.13), (0.88, 0.07, 0.30), mat_idx=3 if s == 2 else mi, rot_euler=(0.10, 0, 0))

    # Cross roof beams
    add_box(bm, (0, 1.65, 2.98), (4.35, 0.13, 0.13), mat_idx=0)
    add_box(bm, (0, -1.65, 2.18), (4.35, 0.13, 0.13), mat_idx=0)

    # Ground woven carpet mat
    add_box(bm, (0, 0.0, 0.025), (3.30, 2.50, 0.05), mat_idx=1)
    add_box(bm, (0, 0.0, 0.045), (2.75, 1.95, 0.03), mat_idx=2)
    add_box(bm, (0, 0.0, 0.058), (1.90, 1.10, 0.02), mat_idx=3)

    finalize(bm, "NomadTent_Mesh", ml, col, parent=root)
    return root


def build_desert_campfire(col, mats, location):
    root = create_empty("Ch3_DesertCampfire_Pit", col, location)
    bm = bmesh.new()
    ml = [mats["sandstone_mid"], mats["terracotta_dark"], mats["cedar_wood"], mats["amber_glow"], mats["chevron_gold"], mats["crimson_cloth"]]

    # Ash bed
    add_prism(bm, (0, 0, 0.04), 0.62, 0.56, 0.08, segs=8, mat_idx=1)
    # Ring of 8 cobbles
    for i in range(8):
        a = (2.0 * math.pi * i) / 8.0
        sx = math.cos(a) * 0.64
        sy = math.sin(a) * 0.64
        h = 0.22 + (0.06 if i % 2 == 0 else 0.0)
        add_box(bm, (sx, sy, h * 0.5), (0.34, 0.26, h), mat_idx=0 if i % 3 else 1, taper_top=0.80, rot_euler=(0, 0, a + 0.15))
    # Crossed logs
    for a in (0.2, 1.25, 2.35, 3.05):
        add_prism(bm, (0, 0, 0.20), 0.08, 0.065, 0.88, segs=5, mat_idx=2, rot_euler=(1.18, 0, a))
    # Crisp layered origami flame
    add_pyramid(bm, (0, 0, 0.54), 0.30, 0.30, 0.72, segs=4, mat_idx=5, rot_euler=(0.06, -0.05, 0.3))
    add_pyramid(bm, (0.05, -0.04, 0.62), 0.22, 0.22, 0.68, segs=4, mat_idx=3, rot_euler=(-0.08, 0.07, 1.0))
    add_pyramid(bm, (-0.04, 0.03, 0.48), 0.16, 0.16, 0.48, segs=4, mat_idx=4, rot_euler=(0.04, 0.08, 0.7))

    finalize(bm, "Campfire_Mesh", ml, col, parent=root)
    return root


def build_clay_pot_cluster(col, mats, location):
    root = create_empty("Ch3_BrokenClayPot_Cluster", col, location)
    bm = bmesh.new()
    ml = [mats["terracotta"], mats["sandstone_mid"], mats["chevron_gold"], mats["cloth_cream"], mats["sand_flap"], mats["terracotta_dark"]]

    # Pot 1: tall upright amphora
    prof1 = [(0.16, 0.0), (0.30, 0.22), (0.32, 0.46), (0.20, 0.66), (0.14, 0.78), (0.20, 0.86), (0.18, 0.90)]
    add_lathe(bm, prof1, segs=8, xf=Matrix.Translation((-0.26, 0.16, 0.0)), mat_idx_fn=lambda k: 2 if k == 2 else (5 if k == 5 else 0))
    # Handle
    add_strut(bm, (-0.06, 0.16, 0.72), (0.06, 0.16, 0.54), 0.035, segs=4, mat_idx=0)
    add_strut(bm, (0.06, 0.16, 0.54), (-0.02, 0.16, 0.38), 0.035, segs=4, mat_idx=0)

    # Pot 2: medium wide cream-striped jug
    prof2 = [(0.18, 0.0), (0.28, 0.18), (0.26, 0.36), (0.15, 0.50), (0.20, 0.58)]
    add_lathe(bm, prof2, segs=8, xf=Matrix.Translation((0.28, 0.26, 0.0)), mat_idx_fn=lambda k: 3 if k == 1 else 1)

    # Pot 3: smaller tipped pot spilling sand!
    tip_xf = Matrix.Translation((0.12, -0.26, 0.18)) @ Euler((1.38, 0.0, 0.55), "XYZ").to_matrix().to_4x4()
    prof3 = [(0.12, 0.0), (0.21, 0.16), (0.19, 0.30), (0.12, 0.40), (0.16, 0.46)]
    add_lathe(bm, prof3, segs=7, xf=tip_xf, mat_idx_fn=lambda k: 2 if k == 1 else 0)
    # Sand spill cone/flap
    add_prism(bm, (0.34, -0.46, 0.035), 0.36, 0.14, 0.07, segs=7, mat_idx=4, rot_euler=(0, 0, 0.4))

    finalize(bm, "ClayPotCluster_Mesh", ml, col, parent=root)
    return root


def build_ancient_wall_fragment(col, mats, location):
    root = create_empty("Ch3_AncientWall_Fragment", col, location)
    bm = bmesh.new()
    ml = [mats["terracotta_dark"], mats["sandstone_mid"], mats["sandstone_light"], mats["chevron_gold"], mats["oasis_cyan"], mats["sand_flap"]]

    # Foundation plinth
    add_box(bm, (0, 0, 0.22), (5.2, 1.15, 0.44), mat_idx=0, taper_top=0.95)
    # Stepped ruin masonry blocks
    add_box(bm, (-1.65, 0, 1.35), (1.75, 0.88, 1.90), mat_idx=2)
    add_box(bm, (-1.75, 0, 2.40), (1.88, 1.02, 0.28), mat_idx=1, taper_top=0.90)
    add_box(bm, (0.05, 0, 1.08), (1.80, 0.84, 1.36), mat_idx=1)
    add_box(bm, (0.05, 0, 1.84), (1.20, 0.82, 0.26), mat_idx=2)
    add_box(bm, (1.58, 0, 0.82), (1.35, 0.86, 0.84), mat_idx=2)
    # Cyan & gold diamond mosaic niche on both faces
    for sy in (-0.45, 0.45):
        add_box(bm, (-1.65, sy, 1.48), (0.68, 0.08, 0.68), mat_idx=3, rot_euler=(0, math.pi * 0.25, 0))
        add_box(bm, (-1.65, sy * 1.06, 1.48), (0.42, 0.06, 0.42), mat_idx=4, rot_euler=(0, math.pi * 0.25, 0))
    # Fallen blocks resting cleanly outside the broken east end (no plinth clipping!)
    add_box(bm, (2.98, -0.38, 0.26), (0.68, 0.56, 0.52), mat_idx=2, rot_euler=(0, 0.08, 0.35))
    add_box(bm, (2.82,  0.46, 0.20), (0.52, 0.44, 0.40), mat_idx=1, rot_euler=(0.06, 0, -0.45))

    finalize(bm, "AncientWall_Mesh", ml, col, parent=root)
    return root


def build_small_obelisk(col, mats, location):
    root = create_empty("Ch3_SandstoneObelisk_Small", col, location)
    bm = bmesh.new()
    ml = [mats["terracotta_dark"], mats["sandstone_light"], mats["sandstone_mid"], mats["chevron_gold"], mats["oasis_cyan"], mats["amber_glow"]]

    # Stepped plinth
    add_box(bm, (0, 0, 0.22), (1.56, 1.56, 0.44), mat_idx=0, taper_top=0.90)
    add_box(bm, (0, 0, 0.58), (1.18, 1.18, 0.30), mat_idx=2, taper_top=0.92)
    # Tapered shaft
    add_box(bm, (0, 0, 2.28), (0.94, 0.94, 3.12), mat_idx=1, taper_top=0.58)
    # Gold collar bands
    add_box(bm, (0, 0, 1.32), (0.96, 0.96, 0.16), mat_idx=3)
    add_box(bm, (0, 0, 3.68), (0.66, 0.66, 0.18), mat_idx=3)
    # Recessed glowing cyan glyph strips tilted inward to sit flush with the tapered shaft!
    taper_ang = math.atan2((0.94 * 0.5) - (0.94 * 0.58 * 0.5), 3.12)
    for a in (0, math.pi * 0.5, math.pi, math.pi * 1.5):
        gx = math.sin(a) * 0.36
        gy = math.cos(a) * 0.36
        add_box(bm, (gx, gy, 2.48), (0.14, 0.12, 1.52), mat_idx=4, rot_euler=(taper_ang, 0, -a))
    # Pyramidion tip
    add_pyramid(bm, (0, 0, 4.18), 0.42, 0.42, 0.84, segs=4, mat_idx=5)

    finalize(bm, "ObeliskSmall_Mesh", ml, col, parent=root)
    return root


def build_wooden_crate_stack(col, mats, location):
    root = create_empty("Ch3_WoodenCrate_Stack", col, location)
    bm = bmesh.new()
    ml = [mats["sand_flap"], mats["cedar_wood"], mats["chevron_gold"], mats["cloth_cream"], mats["terracotta_dark"]]

    def one_crate(center, s, yaw):
        cx, cy, cz = center
        add_box(bm, (cx, cy, cz), (s, s, s), mat_idx=0, rot_euler=(0, 0, yaw))
        # Outer rim frame bands (offset cleanly inside top/bottom planes so ZERO z-fighting!)
        add_box(bm, (cx, cy, cz + s * 0.41), (s * 1.05, s * 1.05, s * 0.12), mat_idx=1, rot_euler=(0, 0, yaw))
        add_box(bm, (cx, cy, cz - s * 0.41), (s * 1.05, s * 1.05, s * 0.12), mat_idx=1, rot_euler=(0, 0, yaw))
        # Gold clasp latches on front/back
        fx, fy = math.sin(yaw) * (s * 0.52), math.cos(yaw) * (s * 0.52)
        add_box(bm, (cx + fx, cy + fy, cz), (s * 0.18, 0.06, s * 0.22), mat_idx=2, rot_euler=(0, 0, yaw))
        add_box(bm, (cx - fx, cy - fy, cz), (s * 0.18, 0.06, s * 0.22), mat_idx=2, rot_euler=(0, 0, yaw))

    one_crate((-0.44, 0.0, 0.46), 0.92, 0.10)
    one_crate((0.50, 0.16, 0.40), 0.80, -0.22)
    one_crate((-0.26, 0.06, 1.24), 0.64, 0.45)

    # Coiled expedition rope cylinder beside crates
    add_prism(bm, (0.48, -0.52, 0.10), 0.30, 0.28, 0.18, segs=7, mat_idx=3)
    add_prism(bm, (0.48, -0.52, 0.22), 0.22, 0.20, 0.10, segs=7, mat_idx=3)

    finalize(bm, "CrateStack_Mesh", ml, col, parent=root)
    return root


def build_bone_rib_fossil(col, mats, location):
    root = create_empty("Ch3_BoneRib_Fossil", col, location)
    bm = bmesh.new()
    ml = [mats["cloth_cream"], mats["sand_flap"], mats["sandstone_mid"]]

    # Low buried sand-drift base
    add_box(bm, (0, 0, 0.16), (4.6, 2.7, 0.32), mat_idx=1, taper_top=0.72)
    # 5 graduated curved stylized rib arches (open at top, classic desert landmark!)
    heights = [2.15, 2.75, 3.05, 2.55, 1.85]
    half_ws = [1.05, 1.28, 1.38, 1.18, 0.92]
    for i in range(5):
        y = -1.65 + i * 0.82
        h = heights[i]
        hw = half_ws[i]
        for side in (-1.0, 1.0):
            pts = [
                Vector((side * hw, y, 0.05)),
                Vector((side * (hw * 1.12), y, h * 0.44)),
                Vector((side * (hw * 0.72), y, h * 0.84)),
                Vector((side * (hw * 0.28), y + 0.08, h)),
            ]
            rads = [0.16, 0.14, 0.11, 0.075]
            for s in range(len(pts) - 1):
                add_strut(bm, pts[s], pts[s + 1], rads[s], segs=5, mat_idx=0, extend=0.14)
        # Small spine vertebra stump along center sand
        add_box(bm, (0, y, 0.28), (0.36, 0.32, 0.34), mat_idx=0, taper_top=0.75)

    finalize(bm, "BoneRibFossil_Mesh", ml, col, parent=root)
    return root


def build_date_palm(col, mats, location):
    root = create_empty("Ch3_DatePalm_Paper", col, location)
    bm = bmesh.new()
    ml = [mats["cedar_wood"], mats["sand_flap"], mats["cactus_green"], mats["acacia_olive"], mats["terracotta"], mats["chevron_gold"]]

    # Small sand mound base
    add_prism(bm, (0, 0, 0.18), 0.92, 0.56, 0.36, segs=7, mat_idx=1)

    # Curved 7-segment segmented palm trunk
    cur = Vector((0, 0, 0.22))
    crown_pos = cur
    for i in range(7):
        lean = 0.26 * (i + 1) * 0.38
        nxt = Vector((lean, lean * 0.35, 0.22 + (i + 1) * 0.74))
        rb = 0.34 - i * 0.025
        rt = rb * 1.08  # stepped palm ring bark flare!
        mid = (cur + nxt) * 0.5
        q = Vector((0, 0, 1)).rotation_difference((nxt - cur).normalized())
        add_prism(bm, mid, rb, rt, (nxt - cur).length * 1.04, segs=6, mat_idx=0, rot_euler=q.to_euler())
        cur = nxt
        crown_pos = nxt

    # Date clusters under crown
    for a in (0.6, 2.7, 4.8):
        dp = crown_pos + Vector((math.cos(a) * 0.38, math.sin(a) * 0.38, -0.35))
        add_pyramid(bm, dp, 0.18, 0.18, 0.42, segs=5, mat_idx=4, rot_euler=(math.pi, 0, a))
        add_pyramid(bm, dp + Vector((0, 0, 0.06)), 0.12, 0.12, 0.22, segs=5, mat_idx=5, rot_euler=(math.pi, 0, a))

    # 7 arched folded-paper fan fronds (two rings: 4 outer lower + 3 upper)
    for k in range(7):
        a = (2.0 * math.pi * k) / 7.0
        lower = (k % 2 == 0)
        pitch = 0.48 if lower else 0.16
        length = 2.45 if lower else 1.95
        mi = 2 if k % 2 == 0 else 3
        dx, dy = math.cos(a), math.sin(a)
        p0 = crown_pos + Vector((dx * 0.18, dy * 0.18, 0.05 if lower else 0.22))
        p1 = p0 + Vector((dx * length * 0.48, dy * length * 0.48, 0.55 if lower else 0.85))
        p2 = p1 + Vector((dx * length * 0.58, dy * length * 0.58, -0.95 if lower else -0.35))
        # Tapered blade segments with slight V-fold
        side = Vector((-dy, dx, 0.0))
        v0l = bm.verts.new(p0 - side * 0.16)
        v0c = bm.verts.new(p0 + Vector((0, 0, 0.10)))
        v0r = bm.verts.new(p0 + side * 0.16)
        v1l = bm.verts.new(p1 - side * 0.48 + Vector((0, 0, -0.10)))
        v1c = bm.verts.new(p1 + Vector((0, 0, 0.14)))
        v1r = bm.verts.new(p1 + side * 0.48 + Vector((0, 0, -0.10)))
        v2 = bm.verts.new(p2)
        bm.faces.new((v0l, v1l, v1c, v0c)).material_index = mi
        bm.faces.new((v0c, v1c, v1r, v0r)).material_index = mi
        bm.faces.new((v1l, v2, v1c)).material_index = mi
        bm.faces.new((v1c, v2, v1r)).material_index = mi

    finalize(bm, "DatePalm_Mesh", ml, col, parent=root)
    return root


def build_wind_bunting_line(col, mats, location):
    root = create_empty("Ch3_WindBunting_Line", col, location)
    bm = bmesh.new()
    ml = [mats["cedar_wood"], mats["terracotta_dark"], mats["chevron_gold"], mats["crimson_cloth"], mats["oasis_cyan"], mats["cloth_cream"]]

    # Twin 5.45m poles at X = -4.2 and +4.2
    for sx in (-4.2, 4.2):
        add_prism(bm, (sx, 0, 0.18), 0.36, 0.24, 0.36, segs=6, mat_idx=1)
        add_prism(bm, (sx, 0, 2.75), 0.13, 0.095, 5.20, segs=6, mat_idx=0)
        add_pyramid(bm, (sx, 0, 5.52), 0.14, 0.14, 0.34, segs=4, mat_idx=2)

    # Sagging overhead cord (10 segments dipping cleanly to Z=4.68m!)
    n_seg = 10
    pts = []
    for i in range(n_seg + 1):
        t = i / n_seg
        x = -4.2 + t * 8.4
        z = 5.22 - 4.0 * 0.54 * t * (1.0 - t)  # center dip = 5.22 - 0.54 = 4.68m!
        pts.append(Vector((x, 0.0, z)))
    for i in range(n_seg):
        add_strut(bm, pts[i], pts[i + 1], 0.032, segs=4, mat_idx=0)

    # 9 festive triangular paper pennants hanging downward (bottom tip >= 4.10m clear!)
    pennant_mats = [3, 2, 4, 5]
    for i in range(1, n_seg):
        p_left = pts[i] + Vector((-0.26, 0.0, -0.02))
        p_right = pts[i] + Vector((0.26, 0.0, -0.02))
        tip = pts[i] + Vector((0.0, 0.06, -0.58))
        mi = pennant_mats[(i - 1) % len(pennant_mats)]
        vl = bm.verts.new(p_left)
        vr = bm.verts.new(p_right)
        vt = bm.verts.new(tip)
        bm.faces.new((vl, vr, vt)).material_index = mi
        # Double-sided thickness back face slightly offset
        vl2 = bm.verts.new(p_left + Vector((0, -0.04, 0)))
        vr2 = bm.verts.new(p_right + Vector((0, -0.04, 0)))
        vt2 = bm.verts.new(tip + Vector((0, -0.04, 0)))
        bm.faces.new((vr2, vl2, vt2)).material_index = mi

    finalize(bm, "WindBunting_Mesh", ml, col, parent=root)
    return root


def build_sandstone_step_cluster(col, mats, location):
    root = create_empty("Ch3_SandStone_StepCluster", col, location)
    bm = bmesh.new()
    ml = [mats["sandstone_light"], mats["sandstone_mid"], mats["sand_flap"], mats["cactus_green"], mats["desert_gold_leaf"], mats["crimson_cloth"]]

    # 3 low flat slabs (<= 0.34m height -> zero trip hazard!)
    add_box(bm, (-0.35, -0.15, 0.11), (2.25, 1.85, 0.22), mat_idx=0, taper_top=0.92, rot_euler=(0, 0, 0.14))
    add_box(bm, (0.72, 0.32, 0.16), (1.65, 1.42, 0.32), mat_idx=1, taper_top=0.90, rot_euler=(0, 0, -0.22))
    add_box(bm, (0.18, -0.78, 0.07), (1.25, 0.92, 0.14), mat_idx=2, taper_top=0.90, rot_euler=(0, 0, 0.36))

    # Prickly pear succulent pads nestled at back corner
    add_box(bm, (0.85, 0.52, 0.50), (0.42, 0.12, 0.42), mat_idx=3, taper_top=0.84, rot_euler=(0.08, 0, 0.4))
    add_box(bm, (0.64, 0.56, 0.72), (0.30, 0.10, 0.32), mat_idx=3, taper_top=0.82, rot_euler=(-0.12, -0.18, 0.5))
    add_box(bm, (1.06, 0.44, 0.68), (0.28, 0.10, 0.30), mat_idx=3, taper_top=0.82, rot_euler=(0.12, 0.22, 0.2))
    add_pyramid(bm, (0.62, 0.56, 0.92), 0.09, 0.09, 0.14, segs=4, mat_idx=5)
    add_pyramid(bm, (1.08, 0.44, 0.87), 0.08, 0.08, 0.13, segs=4, mat_idx=4)

    finalize(bm, "StepCluster_Mesh", ml, col, parent=root)
    return root


# ==============================================================================
# STUDIO SHOWCASE, AUDIT & RENDERS
# ==============================================================================

def run_self_audit(col):
    roots = [o for o in col.objects if o.parent is None]
    meshes = [o for o in col.all_objects if o.type == "MESH"]
    loose_verts = 0
    smooth_faces = 0
    ngons = 0
    missing_mats = 0
    for o in meshes:
        m = o.data
        if len(m.materials) == 0 or any(mat is None for mat in m.materials):
            missing_mats += 1
        used = set()
        for p in m.polygons:
            if p.use_smooth:
                smooth_faces += 1
            if len(p.vertices) > 4:
                ngons += 1
            for vi in p.vertices:
                used.add(vi)
        loose_verts += max(0, len(m.vertices) - len(used))
    print(f"[CH3 LIVING AUDIT] assets={len(roots)} | meshes={len(meshes)} | looseVerts={loose_verts} | smoothFaces={smooth_faces} | ngons={ngons} | missingMats={missing_mats}")


def setup_studio_and_render():
    os.makedirs(RENDER_DIR, exist_ok=True)
    col_st = get_col("99_Preview_Studio")
    floor_mat = make_mat("Mat_Studio_Floor", (0.52, 0.44, 0.46, 1.0), 0.92)
    bm = bmesh.new()
    add_box(bm, (0, 0, -0.10), (36.0, 26.0, 0.20), mat_idx=0)
    finalize(bm, "Studio_Floor", [floor_mat], col_st)

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.world = bpy.data.worlds.new("LivingPropsWorld")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.48, 0.34, 0.36, 1.0)
        bg.inputs["Strength"].default_value = 0.72

    sun_d = bpy.data.lights.new("Sun_Desert", type="SUN")
    sun_d.energy = 3.6
    sun_d.color = (1.0, 0.84, 0.62)
    sun = bpy.data.objects.new("Sun_Desert", sun_d)
    sun.rotation_euler = (math.radians(46), 0, math.radians(-38))
    col_st.objects.link(sun)

    fill_d = bpy.data.lights.new("Fill_Sky", type="SUN")
    fill_d.energy = 1.0
    fill_d.color = (0.68, 0.78, 1.0)
    fill = bpy.data.objects.new("Fill_Sky", fill_d)
    fill.rotation_euler = (math.radians(60), 0, math.radians(145))
    col_st.objects.link(fill)

    cam_d = bpy.data.cameras.new("PreviewCam")
    cam_d.lens = 28.0
    cam_d.clip_end = 500.0
    cam = bpy.data.objects.new("PreviewCam", cam_d)
    col_st.objects.link(cam)
    scene.camera = cam

    def shoot(fname, loc, target):
        cam.location = loc
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, fname)
        bpy.ops.render.render(write_still=True)
        print(f"[RENDER] Saved {fname}")

    shoot("ch3_living_showcase.png", (0.0, -24.5, 11.5), (0.0, 0.6, 2.0))
    shoot("ch3_living_closeup_camp.png", (-7.6, -12.5, 4.4), (-7.8, -2.0, 1.4))
    shoot("ch3_living_closeup_ruins.png", (8.2, -13.5, 4.8), (8.2, 0.2, 1.9))
    shoot("ch3_living_closeup_nature.png", (-3.5, -14.5, 6.2), (-2.5, 3.8, 2.8))


def main():
    clear_scene()
    mats = build_materials()
    col = get_col("01_Ch3_Living_Desert_Props")

    # Row 1 (front Y=-2.6): Camp cluster (left) & Ruins cluster (right)
    build_nomad_tent(col, mats, (-8.8, -2.4, 0.0))
    build_desert_campfire(col, mats, (-4.8, -3.4, 0.0))
    build_clay_pot_cluster(col, mats, (-3.4, -1.6, 0.0))
    build_wooden_crate_stack(col, mats, (-12.4, -1.6, 0.0))

    build_ancient_wall_fragment(col, mats, (4.8, -2.0, 0.0))
    build_small_obelisk(col, mats, (9.8, -2.4, 0.0))
    build_bone_rib_fossil(col, mats, (11.5, 3.8, 0.0))

    # Row 2 (back Y=+3.8): Nature & Overhead Bunting (well separated!)
    build_date_palm(col, mats, (-10.8, 4.0, 0.0))
    build_sandstone_step_cluster(col, mats, (-6.2, 3.6, 0.0))
    build_wind_bunting_line(col, mats, (1.8, 4.0, 0.0))

    run_self_audit(col)
    if os.environ.get("CH3_SKIP_RENDER", "0") != "1":
        setup_studio_and_render()

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[SAVE] Saved living desert kit to {BLEND_PATH}")


if __name__ == "__main__":
    main()
