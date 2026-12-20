"""Build Chapter 2: Detailed Living Snow Valley Props & Hazard Kit (.blend — 100% Solid Color URP/Lit).

16 handcrafted Tearaway Unfolded papercraft winter props (1 unit = 1m, flat-shaded, zero N-gons,
zero loose verts; bottom-center pivots at Z=0 except RollingSnowball which centers at (0,0,0)):
  Upgraded Originals (9):
    1. Ch2_RollingSnowball_Giant   (Faceted snowball + angular ice crystal protrusions)
    2. Ch2_ExpeditionTent_Snow     (A-frame tent + timber cross-poles, guy-ropes, stakes & bedroll)
    3. Ch2_CampHearth_StonePit     (Stone hearth + crossed firewood + iron tripod & kettle + flames)
    4. Ch2_FrostBanner_Post        (Spear-tipped timber post, rope tie, notched crimson/gold pennant)
    5. Ch2_SnowBunting_Line        (Twin braced timber poles + 11 pennant flags >= 4.6m overhead)
    6. Ch2_SnowmanGuide_Origami    (Tiered snowman + banded hat, buttons, trailing scarf & twigs)
    7. Ch2_CrystalCluster_Ice      (7-spire cyan crystal cluster + stone base & snow drift)
    8. Ch2_BirchSnow_Cluster       (Twin/triple birch trunks w/ bark rings + golden-frost canopy tufts)
    9. Ch2_GlacierGate_Arch        (Stone corbels, braced timber lintel, hanging lanterns, snow cornice)
  New Detailed Props & Mechanics (7):
   10. Ch2_SnowPine_Tree           (Rich 4-tier layered Tearaway alpine pine w/ roots & snow caps)
   11. Ch2_CeilingIcicle_Hazard    (Pointed multi-shard ceiling stalactite for Goa Es falling trap)
   12. Ch2_TimberIce_BridgeDeck    (Detailed plank drawbridge replacing legacy FrostDrawbridge_Deck)
   13. Ch2_WinterFence_Railing     (4.2m timber post-and-rail cliff guardrail topped with snow)
   14. Ch2_FrozenBrazier_Stand     (Carved indigo pedestal brazier + glowing amber crystal brazier)
   15. Ch2_ExpeditionCrate_Stack   (Cargo crates, coiled rope, lanterns & supply pack)
   16. Ch2_FrostCliff_SpireCluster (Tall jagged rock & cyan ice spire outcrop for cliffs/islands)

Usage:
    F:\\blender\\4.5\\blender.exe --background --python Tools\\Blender\\build_ch2_snow_living_props.py
"""

import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

_BLENDER_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(_BLENDER_DIR, "..", ".."))
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "ch2_snow_living_props_kit.blend")
RENDER_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"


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


def make_mat(name, rgba, roughness=0.78, metallic=0.0, emission=None, emission_strength=0.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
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
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def build_prop_materials():
    return {
        "snow_white": make_mat("Mat_Ch2_Solid_SnowWhite", (0.93, 0.95, 0.97, 1.0), 0.78),
        "snow_soft": make_mat("Mat_Ch2_Solid_SnowSoft", (0.81, 0.85, 0.94, 1.0), 0.80),
        "indigo_cliff": make_mat("Mat_Ch2_Solid_IndigoCliff", (0.35, 0.30, 0.48, 1.0), 0.84),
        "stone_plum": make_mat("Mat_Ch2_Solid_StonePlum", (0.62, 0.58, 0.65, 1.0), 0.82),
        "timber": make_mat("Mat_Ch2_Solid_CoasterTimber", (0.56, 0.39, 0.25, 1.0), 0.82),
        "timber_dark": make_mat("Mat_Ch2_Solid_CoasterTimberDark", (0.36, 0.24, 0.16, 1.0), 0.84),
        "birch_bark": make_mat("Mat_Ch2_Solid_BirchBark", (0.88, 0.89, 0.93, 1.0), 0.76),
        "pine_teal": make_mat("Mat_Ch2_Solid_PineTeal", (0.34, 0.56, 0.55, 1.0), 0.78),
        "gold_leaf": make_mat("Mat_Ch2_Solid_GoldLeaf", (0.95, 0.75, 0.24, 1.0), 0.62),
        "crimson_cloth": make_mat("Mat_Ch2_Solid_CrimsonCloth", (0.84, 0.25, 0.24, 1.0), 0.70),
        "cloth_cream": make_mat("Mat_Ch2_Solid_ClothCream", (0.94, 0.89, 0.78, 1.0), 0.76),
        "ice_cyan": make_mat("Mat_Ch2_Solid_IceFacetMid", (0.35, 0.72, 0.85, 1.0), 0.36),
        "ice_bright": make_mat("Mat_Ch2_Solid_IceFacetLight", (0.64, 0.89, 0.96, 1.0), 0.28),
        "amber_glow": make_mat("Mat_Ch2_Solid_LanternAmber", (0.98, 0.74, 0.22, 1.0), 0.35, emission=(0.98, 0.64, 0.16), emission_strength=2.4),
        "rope": make_mat("Mat_Ch2_Solid_RopeCream", (0.82, 0.73, 0.60, 1.0), 0.82),
        "slate_iron": make_mat("Mat_Ch2_Solid_CharcoalBand", (0.22, 0.23, 0.30, 1.0), 0.55, metallic=0.35),
        "flame_orange": make_mat("Mat_Ch2_Solid_FlameOrange", (0.96, 0.42, 0.14, 1.0), 0.32, emission=(0.96, 0.38, 0.10), emission_strength=2.2),
        "flame_yellow": make_mat("Mat_Ch2_Solid_FlameYellow", (1.00, 0.88, 0.34, 1.0), 0.28, emission=(1.00, 0.86, 0.28), emission_strength=2.6),
        "plum_stone": make_mat("Mat_Ch2_Solid_PlumStone", (0.48, 0.43, 0.58, 1.0), 0.84),
        "birch_gold_dark": make_mat("Mat_Ch2_Solid_BirchGoldDark", (0.80, 0.60, 0.20, 1.0), 0.66),
        "canvas_kraft": make_mat("Mat_Ch2_Solid_CanvasKraft", (0.82, 0.72, 0.58, 1.0), 0.80),
    }


CAMPING_TENT_BLEND = os.path.join(PROJECT_ROOT, "Tools", "Blender", "CampingTent_Prism.blend")


def add_box(bm, center, size, mat_idx=0, taper_top=1.0, rot_euler=(0.0, 0.0, 0.0)):
    sx, sy, sz = size
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        t = taper_top if v.co.z > 0 else 1.0
        v.co = xf @ Vector((v.co.x * sx * t, v.co.y * sy * t, v.co.z * sz))
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx


def add_tapered_cyl(bm, center, r_bot, r_top, height, segs=6, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    xf = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4()
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segs,
        radius1=r_bot, radius2=max(0.01, r_top), depth=height,
    )
    verts = res["verts"]
    for v in verts:
        v.co = xf @ v.co
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx


def finalize(bm, name, mat_list, col, location=(0.0, 0.0, 0.0)):
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], quad_method="SHORT_EDGE")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = False
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for m in mat_list:
        mesh.materials.append(m)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    col.objects.link(obj)
    return obj


# ==============================================================================
# UPGRADED ORIGINALS (1..9) + DETAILED NEW PROPS (10..16)
# ==============================================================================

def build_rolling_snowball(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    rng = random.Random(201)
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.42)
    for v in bm.verts:
        jitter = 0.89 + 0.19 * math.sin(v.co.x * 2.8 + v.co.y * 2.1) * math.cos(v.co.z * 2.4)
        v.co *= jitter
    for f in bm.faces:
        f.material_index = 0 if (f.calc_center_median().z > -0.15 or rng.random() < 0.72) else 1
    # Embedded packed-ice facets & craggy snow ridges
    for k in range(14):
        th = (k / 14.0) * math.pi * 2.0 + (k % 2) * 0.25
        ph = ((k % 5) - 2) * 0.48
        d = Vector((math.cos(th) * math.cos(ph), math.sin(th) * math.cos(ph), math.sin(ph))).normalized()
        rot = d.to_track_quat("Z", "Y").to_euler()
        if k % 3 == 0:
            add_tapered_cyl(bm, d * 1.32, 0.26, 0.03, 0.56, segs=5, mat_idx=2, rot_euler=rot)
        else:
            add_box(bm, d * 1.24, (0.56, 0.48, 0.40), mat_idx=1, taper_top=0.68, rot_euler=rot)
    return finalize(bm, "Ch2_RollingSnowball_Giant", [mats["snow_white"], mats["snow_soft"], mats["ice_bright"]], col, loc)


def build_expedition_tent(col, mats, loc=(0, 0, 0)):
    """Import CampingTent_Prism.blend shell/props and sculpt layered solid-color snow drifts + eaves icicles."""
    bm = bmesh.new()
    mat_list = [
        mats["canvas_kraft"],     # 0
        mats["timber"],           # 1
        mats["timber_dark"],      # 2
        mats["crimson_cloth"],    # 3
        mats["gold_leaf"],        # 4
        mats["ice_cyan"],         # 5
        mats["amber_glow"],       # 6
        mats["cloth_cream"],      # 7
        mats["pine_teal"],        # 8
        mats["snow_white"],       # 9
        mats["snow_soft"],        # 10
        mats["ice_bright"],       # 11
    ]

    def map_tent_mat(src_name):
        n = src_name or ""
        if "Dark" in n or "ChestBrown" in n:
            return 2
        if "Red" in n or "Flag" in n or "Orange" in n:
            return 3
        if "LanternYellow" in n:
            return 6
        if "Blue" in n:
            return 5
        if "Green" in n:
            return 8
        if "Chevron" in n or "Spiral" in n or "MapPaper" in n:
            return 4
        if "Cardboard" in n or "LanternTrim" in n:
            return 1
        return 0

    if os.path.exists(CAMPING_TENT_BLEND):
        with bpy.data.libraries.load(CAMPING_TENT_BLEND, link=False) as (data_from, data_to):
            data_to.objects = [
                nm for nm in data_from.objects
                if nm != "StudioFloor" and not nm.startswith("Wire_")
            ]
        imported = [o for o in data_to.objects if o is not None]
        for o in imported:
            if o.type == "MESH" and o.data is not None:
                m = o.data
                vert_map = {}
                for v in m.vertices:
                    wco = o.matrix_world @ v.co
                    vert_map[v.index] = bm.verts.new((wco.x, wco.y, wco.z))
                for p in m.polygons:
                    src_mat = m.materials[p.material_index].name if (m.materials and p.material_index < len(m.materials) and m.materials[p.material_index]) else ""
                    mi = map_tent_mat(src_mat)
                    try:
                        nf = bm.faces.new([vert_map[vi] for vi in p.vertices])
                        nf.material_index = mi
                    except ValueError:
                        pass
        mesh_refs = [o.data for o in imported if o.type == "MESH" and o.data is not None]
        for o in list(bpy.data.objects):
            if o in imported:
                bpy.data.objects.remove(o, do_unlink=True)
        for mr in set(mesh_refs):
            if mr.users == 0:
                bpy.data.meshes.remove(mr)

    # Sculpted Tearaway snow patches hugging slopes while keeping CampingTent_Prism's kraft shell, patches & front flags visible!
    slope_ang = math.radians(57.2)
    for sx in (-1.0, 1.0):
        # Upper-half draped snow cap + staggered lower corner drift (leaves middle colored patches exposed!)
        add_box(bm, (sx * 0.62, 0.10, 2.24), (1.42, 4.58, 0.14), mat_idx=9, taper_top=0.88, rot_euler=(0, sx * slope_ang, 0))
        add_box(bm, (sx * 1.44, 0.85, 0.96), (1.10, 2.55, 0.18), mat_idx=10, taper_top=0.82, rot_euler=(0, sx * slope_ang, 0))
        # Ground snowdrift banks along left & right tent skirts
        add_box(bm, (sx * 2.15, 0.0, 0.16), (0.85, 4.85, 0.34), mat_idx=9, taper_top=0.58)
        for sy in (-2.25, 2.25):
            add_tapered_cyl(bm, (sx * 1.98, sy, 0.14), 0.44, 0.18, 0.28, segs=6, mat_idx=9)
    # Thick snow cornice crest riding atop ridge beam
    add_box(bm, (0.0, 0.0, 3.22), (0.58, 4.92, 0.28), mat_idx=9, taper_top=0.68)
    # Rear snowdrift collar & delicate cyan eaves icicles along front entrance brow
    add_box(bm, (0.0, 2.38, 0.18), (4.10, 0.72, 0.36), mat_idx=10, taper_top=0.62)
    for sx, iz in ((-1.15, 1.38), (-0.65, 2.18), (0.65, 2.18), (1.15, 1.38)):
        add_tapered_cyl(bm, (sx, -2.42, iz - 0.22), 0.015, 0.08, 0.38, segs=4, mat_idx=11)

    return finalize(bm, "Ch2_ExpeditionTent_Snow", mat_list, col, loc)


def build_camp_hearth(col, mats, loc=(0, 0, 0)):
    """Redesigned exact match to papercraft hearth reference: radial paver stones, alternating indigo/grey stone ring, logs, tripod w/ cast-iron kettle & multi-layered paper flame crown."""
    bm = bmesh.new()
    mat_list = [
        mats["stone_plum"],    # 0 base slab & light grey curbstone
        mats["plum_stone"],    # 1 cool plum-purple curbstone
        mats["indigo_cliff"],  # 2 deep indigo center ash ring
        mats["timber"],        # 3 logs & tripod poles
        mats["cloth_cream"],   # 4 cream cut log end grain
        mats["rope"],          # 5 apex lashing & hanger rope
        mats["slate_iron"],    # 6 cast-iron cauldron & hook
        mats["crimson_cloth"], # 7 deep orange-red outer flame
        mats["flame_orange"],  # 8 fiery orange flame body
        mats["flame_yellow"],  # 9 bright yellow inner paper flame
    ]

    # 1. Segmented 10-tile circular paver stone patio ring + recessed ash center
    n_stones = 10
    add_tapered_cyl(bm, (0, 0, 0.05), 1.38, 1.34, 0.10, segs=10, mat_idx=2)
    for i in range(n_stones):
        a = (i / float(n_stones)) * math.pi * 2.0 + 0.15
        # Flat stone paver slice extending outward under stone block
        add_box(bm, (math.cos(a) * 1.48, math.sin(a) * 1.48, 0.09), (0.86, 0.92, 0.18), mat_idx=0, taper_top=0.92, rot_euler=(0, 0, a))
        # Chunky faceted pyramidal-top stone ring block alternating plum-grey & cool stone
        m_st = 1 if i % 2 == 0 else 0
        add_box(bm, (math.cos(a) * 1.46, math.sin(a) * 1.46, 0.34), (0.64, 0.56, 0.36), mat_idx=m_st, taper_top=0.80, rot_euler=(0, 0, a))
        add_box(bm, (math.cos(a) * 1.46, math.sin(a) * 1.46, 0.56), (0.48, 0.42, 0.12), mat_idx=m_st, taper_top=0.45, rot_euler=(0, 0, a))

    # 2. 6 Star-crossed faceted firewood logs w/ cream circular end-grain slices
    for i in range(6):
        a = i * (math.pi / 3.0) + 0.25
        lx, ly = math.cos(a) * 0.56, math.sin(a) * 0.56
        tilt_log = math.radians(82) if i % 2 == 0 else math.radians(87)
        lz = 0.23 if i % 2 == 0 else 0.18
        add_box(bm, (lx, ly, lz), (0.20, 0.20, 1.05), mat_idx=3, taper_top=0.92, rot_euler=(math.sin(a) * tilt_log, -math.cos(a) * tilt_log, a))
        # Cut end facing outward
        ex, ey = math.cos(a) * 1.02, math.sin(a) * 1.02
        add_tapered_cyl(bm, (ex, ey, lz + 0.05), 0.08, 0.08, 0.05, segs=6, mat_idx=4, rot_euler=(math.sin(a) * tilt_log, -math.cos(a) * tilt_log, a))

    # 3. Layered folded paper-ribbon flame crown (outer orange-red tongues -> mid amber-orange -> inner bright yellow)
    for k in range(8):
        fa = (k / 8.0) * math.pi * 2.0
        r_f = 0.28
        add_box(bm, (math.cos(fa) * r_f, math.sin(fa) * r_f, 0.52), (0.26, 0.05, 0.62), mat_idx=7 if k % 2 == 0 else 8, taper_top=0.14, rot_euler=(0.18, 0.0, fa + math.pi * 0.5))
    for k in range(7):
        fa = (k / 7.0) * math.pi * 2.0 + 0.35
        r_f = 0.16
        add_box(bm, (math.cos(fa) * r_f, math.sin(fa) * r_f, 0.62), (0.22, 0.04, 0.72), mat_idx=8, taper_top=0.12, rot_euler=(-0.12, 0.0, fa + math.pi * 0.5))
    for k in range(5):
        fa = (k / 5.0) * math.pi * 2.0 + 0.2
        add_box(bm, (math.cos(fa) * 0.08, math.sin(fa) * 0.08, 0.68), (0.16, 0.04, 0.78), mat_idx=9, taper_top=0.08, rot_euler=(0.08, 0.0, fa))

    # 4. Tall 3-pole wooden tripod w/ unevenly protruding branch tips, twisted rope apex, hook & cast-iron cauldron
    apex = Vector((0.0, 0.0, 2.38))
    leg_bases = [Vector((math.cos(i * 2.0944 + 0.4) * 1.15, math.sin(i * 2.0944 + 0.4) * 1.15, 0.08)) for i in range(3)]
    overhangs = (0.36, 0.44, 0.30)
    for lb, ov in zip(leg_bases, overhangs):
        d = (apex - lb)
        full_len = d.length + ov
        dir_n = d.normalized()
        mid = lb + dir_n * (full_len * 0.5)
        rot_e = dir_n.to_track_quat("Z", "Y").to_euler()
        add_box(bm, mid, (0.09, 0.09, full_len), mat_idx=3, taper_top=0.82, rot_euler=rot_e)
        # Small pruned twig notch partway up pole
        twig_p = lb + dir_n * (d.length * 0.55)
        add_box(bm, twig_p + Vector((dir_n.x * 0.08, dir_n.y * 0.08, 0.08)), (0.04, 0.04, 0.16), mat_idx=3, rot_euler=(0.4, 0.4, 0))
    # Rope coil lashing around apex & hanging rope
    add_tapered_cyl(bm, apex, 0.13, 0.12, 0.18, segs=7, mat_idx=5)
    add_tapered_cyl(bm, (0, 0, 2.02), 0.025, 0.025, 0.72, segs=5, mat_idx=5)
    # Iron S-hook + bail arc + wide low-poly cast-iron cauldron & lid knob
    add_box(bm, (0, 0, 1.66), (0.05, 0.10, 0.16), mat_idx=6)
    add_box(bm, (0, 0, 1.56), (0.64, 0.04, 0.05), mat_idx=6)
    for sx in (-0.31, 0.31):
        add_box(bm, (sx, 0, 1.44), (0.04, 0.05, 0.24), mat_idx=6)
    add_tapered_cyl(bm, (0, 0, 1.18), 0.28, 0.35, 0.38, segs=8, mat_idx=6)
    add_tapered_cyl(bm, (0, 0, 1.38), 0.38, 0.38, 0.06, segs=8, mat_idx=6)
    add_tapered_cyl(bm, (0, 0, 1.43), 0.34, 0.16, 0.09, segs=8, mat_idx=6)
    add_box(bm, (0, 0, 1.49), (0.14, 0.05, 0.05), mat_idx=6)

    return finalize(bm, "Ch2_CampHearth_StonePit", mat_list, col, loc)


def build_frost_banner_post(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.12), (0.76, 0.76, 0.24), mat_idx=0, taper_top=0.72)
    add_tapered_cyl(bm, (0, 0, 2.05), 0.14, 0.10, 4.00, segs=6, mat_idx=1)
    add_tapered_cyl(bm, (0, 0, 4.18), 0.14, 0.02, 0.34, segs=4, mat_idx=3)
    add_box(bm, (0.62, 0, 3.60), (1.36, 0.11, 0.11), mat_idx=1)
    add_box(bm, (0.72, 0, 2.95), (1.18, 0.05, 1.04), mat_idx=2)
    add_box(bm, (0.72, 0, 2.95), (0.64, 0.08, 0.38), mat_idx=3)
    add_box(bm, (0, 0, 3.58), (0.24, 0.24, 0.18), mat_idx=4)
    return finalize(bm, "Ch2_FrostBanner_Post", [mats["snow_white"], mats["timber"], mats["crimson_cloth"], mats["gold_leaf"], mats["rope"]], col, loc)


def build_snow_bunting_line(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    span_x = 11.4
    pole_h = 5.8
    for sx in (-1.0, 1.0):
        px = sx * (span_x * 0.5)
        add_box(bm, (px, 0, 0.16), (0.86, 0.86, 0.32), mat_idx=4, taper_top=0.74)
        add_tapered_cyl(bm, (px, 0, pole_h * 0.5), 0.15, 0.11, pole_h, segs=6, mat_idx=0)
        add_tapered_cyl(bm, (px - sx * 0.24, 0, 0.65), 0.07, 0.06, 0.95, segs=5, mat_idx=0, rot_euler=(0, sx * math.radians(32), 0))
        add_box(bm, (px, 0, pole_h + 0.08), (0.40, 0.40, 0.24), mat_idx=4, taper_top=0.7)
    n_seg = 12
    for i in range(n_seg):
        t0, t1 = i / n_seg, (i + 1) / n_seg
        x0, x1 = -span_x * 0.5 + span_x * t0, -span_x * 0.5 + span_x * t1
        z0 = (pole_h - 0.32) - 0.52 * math.sin(t0 * math.pi)
        z1 = (pole_h - 0.32) - 0.52 * math.sin(t1 * math.pi)
        xm, zm = 0.5 * (x0 + x1), 0.5 * (z0 + z1)
        ang = math.atan2(z1 - z0, x1 - x0)
        add_box(bm, (xm, 0, zm), (math.hypot(x1 - x0, z1 - z0), 0.07, 0.07), mat_idx=1, rot_euler=(0, -ang, 0))
        if i < n_seg - 1:
            add_tapered_cyl(bm, (x1, 0, z1 - 0.30), 0.02, 0.27, 0.52, segs=4, mat_idx=(2 if i % 3 == 0 else (3 if i % 3 == 1 else 5)))
    return finalize(bm, "Ch2_SnowBunting_Line", [mats["timber"], mats["rope"], mats["ice_cyan"], mats["crimson_cloth"], mats["snow_white"], mats["gold_leaf"]], col, loc)


def build_snowman_guide(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    for cz, r in ((0.52, 0.58), (1.30, 0.42), (1.88, 0.30)):
        res = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
        for v in res["verts"]:
            v.co.z += cz
        vset = set(res["verts"])
        for f in bm.faces:
            if all(v in vset for v in f.verts):
                f.material_index = 0
    # Cozy hat + brim + gold hatband + scarf tail + buttons + carrot nose + twig arms
    add_tapered_cyl(bm, (0, 0, 1.56), 0.36, 0.36, 0.14, segs=8, mat_idx=1)
    add_box(bm, (0.28, -0.18, 1.36), (0.16, 0.06, 0.42), mat_idx=1, rot_euler=(0.1, 0.28, 0.2))
    add_tapered_cyl(bm, (0, 0, 2.12), 0.44, 0.44, 0.06, segs=8, mat_idx=2)
    add_tapered_cyl(bm, (0, 0, 2.30), 0.30, 0.24, 0.32, segs=8, mat_idx=2)
    add_tapered_cyl(bm, (0, 0, 2.18), 0.31, 0.31, 0.07, segs=8, mat_idx=3)
    add_tapered_cyl(bm, (0, -0.34, 1.88), 0.07, 0.015, 0.24, segs=5, mat_idx=3, rot_euler=(math.pi * 0.5, 0, 0))
    for bz in (1.16, 1.38):
        add_box(bm, (0, -0.40, bz), (0.08, 0.06, 0.08), mat_idx=2)
    for sx in (-1.0, 1.0):
        add_tapered_cyl(bm, (sx * 0.58, 0, 1.38), 0.04, 0.025, 0.68, segs=5, mat_idx=4, rot_euler=(0, sx * math.radians(65), 0))
    return finalize(bm, "Ch2_SnowmanGuide_Origami", [mats["snow_white"], mats["crimson_cloth"], mats["indigo_cliff"], mats["amber_glow"], mats["timber_dark"]], col, loc)


def build_crystal_cluster(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    add_tapered_cyl(bm, (0, 0, 0.14), 0.96, 0.78, 0.28, segs=7, mat_idx=0)
    specs = [
        ((0.0, 0.0, 0.18), 0.26, 0.02, 1.65, (0.05, -0.08, 0.2)),
        ((-0.38, 0.18, 0.12), 0.20, 0.02, 1.18, (0.28, -0.30, 0.8)),
        ((0.38, -0.16, 0.12), 0.21, 0.02, 1.24, (-0.25, 0.32, 1.4)),
        ((0.18, 0.36, 0.10), 0.16, 0.02, 0.92, (0.35, 0.22, 2.2)),
        ((-0.22, -0.32, 0.10), 0.15, 0.02, 0.86, (-0.32, -0.18, 0.5)),
        ((0.42, 0.28, 0.08), 0.13, 0.02, 0.68, (-0.38, -0.22, 1.1)),
        ((-0.42, -0.18, 0.08), 0.14, 0.02, 0.74, (0.32, 0.26, 1.9)),
    ]
    for i, (base, rb, rt, h, rot) in enumerate(specs):
        add_tapered_cyl(bm, (base[0], base[1], base[2] + h * 0.45), rb, rt, h, segs=5, mat_idx=(1 if i % 2 == 0 else 2), rot_euler=rot)
    return finalize(bm, "Ch2_CrystalCluster_Ice", [mats["snow_soft"], mats["ice_cyan"], mats["ice_bright"]], col, loc)


def _add_folded_leaf(bm, base_pos, yaw, pitch_down, length, width, fold_depth, mat_idx):
    """Single crisp V-folded Tearaway paper leaf angled radially & downward from canopy dome."""
    xf = Matrix.Translation(base_pos) @ Euler((0.0, pitch_down, yaw), "XYZ").to_matrix().to_4x4()
    v0 = bm.verts.new(xf @ Vector((0.0, 0.0, fold_depth * 0.5)))
    v_l = bm.verts.new(xf @ Vector((length * 0.45, -width * 0.5, -fold_depth)))
    v_m = bm.verts.new(xf @ Vector((length * 0.48, 0.0, fold_depth * 0.35)))
    v_r = bm.verts.new(xf @ Vector((length * 0.45, width * 0.5, -fold_depth)))
    v_tip = bm.verts.new(xf @ Vector((length, 0.0, -fold_depth * 1.15)))
    for tri in ((v0, v_l, v_m), (v0, v_m, v_r), (v_l, v_tip, v_m), (v_m, v_tip, v_r)):
        bm.faces.new(tri).material_index = mat_idx


def _add_origami_leaf_dome(bm, center, radius, height, mat_primary, mat_accent):
    """Multi-tiered umbrella dome of overlapping diamond paper leaf scales matching reference silhouette."""
    cx, cy, cz = center
    # Top umbrella faceted crown
    add_tapered_cyl(bm, (cx, cy, cz + height * 0.38), radius * 0.72, 0.02, height * 0.34, segs=10, mat_idx=mat_primary)
    # 3 descending overlapping leaf tiers around the dome
    tiers = [
        (cz + height * 0.25, radius * 0.42, 10, radius * 0.46, radius * 0.28, 0.42, 0.0),
        (cz + height * 0.06, radius * 0.68, 12, radius * 0.48, radius * 0.30, 0.68, 0.26),
        (cz - height * 0.14, radius * 0.62, 12, radius * 0.46, radius * 0.28, 0.92, 0.13),
    ]
    for tz, r_ring, count, l_len, l_wid, pitch, ph in tiers:
        for k in range(count):
            ang = (k / float(count)) * math.pi * 2.0 + ph
            bx = cx + math.cos(ang) * r_ring
            by = cy + math.sin(ang) * r_ring
            _add_folded_leaf(bm, (bx, by, tz), ang, pitch, l_len, l_wid, 0.06, mat_primary if k % 3 != 0 else mat_accent)
    # 3 projecting stray leaf blades sticking out from silhouette just like reference tree
    for a_off in (0.45, 2.35, 4.10):
        bx = cx + math.cos(a_off) * (radius * 0.88)
        by = cy + math.sin(a_off) * (radius * 0.88)
        _add_folded_leaf(bm, (bx, by, cz + height * 0.12), a_off, -0.18, radius * 0.50, radius * 0.24, 0.05, mat_accent)


def build_birch_snow_cluster(col, mats, loc=(0, 0, 0)):
    """Redesigned exact match to left half of reference: flared white birch trunk + dark bark strips + 4 folded origami leaf domes (2 gold, 2 frost-silver)."""
    bm = bmesh.new()
    mat_list = [
        mats["birch_bark"],      # 0 white trunk & branches
        mats["slate_iron"],      # 1 horizontal charcoal birch bark rings
        mats["gold_leaf"],       # 2 warm golden birch foliage
        mats["birch_gold_dark"], # 3 deeper golden accent leaves
        mats["snow_white"],      # 4 bright frosted silver-white foliage
        mats["snow_soft"],       # 5 soft frost leaf accent
    ]

    # Flared star-shaped birch root collar + small folded golden grass tufts at feet
    add_tapered_cyl(bm, (0, 0, 0.28), 0.72, 0.30, 0.56, segs=6, mat_idx=0)
    for k in range(5):
        a = k * (math.pi * 2.0 / 5.0) + 0.2
        add_box(bm, (math.cos(a) * 0.48, math.sin(a) * 0.48, 0.24), (0.58, 0.18, 0.44), mat_idx=0, taper_top=0.42, rot_euler=(0, 0, a))
        add_box(bm, (math.cos(a + 0.3) * 0.62, math.sin(a + 0.3) * 0.62, 0.32), (0.04, 0.12, 0.55), mat_idx=2, taper_top=0.25, rot_euler=(0.15, 0.22, a))

    # Main central white trunk + horizontal notched bark strip collars
    add_tapered_cyl(bm, (0, 0, 2.75), 0.30, 0.18, 5.50, segs=7, mat_idx=0)
    for bz in (0.95, 1.85, 2.65, 3.45, 4.25):
        r_ring = 0.31 - (bz / 5.5) * 0.11
        add_tapered_cyl(bm, (0, 0, bz), r_ring, r_ring, 0.11, segs=7, mat_idx=1)

    # 3 Distinct forked birch branches matching left-gold & right-frost crowns
    branches = [
        ((-0.72, -0.10, 2.95), (0.05, -0.58, 0.10), 2.1, 0.16, 0.10),  # Left-mid gold branch
        (( 0.85,  0.18, 3.25), (-0.10, 0.55, 0.15), 2.3, 0.15, 0.09),  # Back-right frost branch
        (( 0.56, -0.62, 2.35), (-0.42, 0.42, 0.00), 1.9, 0.13, 0.08),  # Front-right lower silver branch
    ]
    for pos, rot, ln, rb, rt in branches:
        add_tapered_cyl(bm, pos, rb, rt, ln, segs=6, mat_idx=0, rot_euler=rot)
        add_tapered_cyl(bm, pos, rb * 0.92, rb * 0.92, 0.09, segs=6, mat_idx=1, rot_euler=rot)

    # 4 Rich Origami Leaf Domes: Top Gold Crown, Left Gold Sub-Dome, Back-Right White Dome, Front-Right Silver Dome
    _add_origami_leaf_dome(bm, ( 0.00,  0.00, 5.45), 1.48, 1.65, 2, 3)  # Large Golden top dome
    _add_origami_leaf_dome(bm, (-1.28, -0.16, 3.82), 1.12, 1.28, 2, 3)  # Left Golden dome
    _add_origami_leaf_dome(bm, ( 1.48,  0.34, 4.18), 1.18, 1.32, 4, 5)  # Back-right White/Frost dome
    _add_origami_leaf_dome(bm, ( 0.96, -1.02, 3.08), 0.98, 1.14, 4, 5)  # Front-right Silver-Snow dome

    return finalize(bm, "Ch2_BirchSnow_Cluster", mat_list, col, loc)


def build_glacier_gate_arch(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    for sx in (-4.8, 4.8):
        add_box(bm, (sx, 0, 0.85), (1.9, 1.9, 1.7), mat_idx=0, taper_top=0.84)
        add_box(bm, (sx, 0, 1.80), (1.6, 1.6, 0.35), mat_idx=2, taper_top=0.86)
        add_box(bm, (sx, 0, 3.75), (1.05, 1.05, 4.0), mat_idx=1, taper_top=0.88)
        add_tapered_cyl(bm, (sx - math.copysign(0.75, sx), 0, 4.55), 0.14, 0.12, 1.45, segs=5, mat_idx=1, rot_euler=(0, math.copysign(0.78, sx), 0))
        add_box(bm, (sx, 0, 5.95), (1.45, 1.45, 0.48), mat_idx=2, taper_top=0.84)
    add_box(bm, (0, 0, 5.55), (11.6, 1.35, 0.90), mat_idx=1)
    add_box(bm, (0, 0, 5.55), (3.4, 1.48, 1.10), mat_idx=4, taper_top=0.88)
    add_box(bm, (0, 0, 6.20), (12.0, 1.60, 0.46), mat_idx=2, taper_top=0.88)
    for sx in (-3.2, 3.2):
        add_box(bm, (sx, -0.58, 4.85), (0.42, 0.42, 0.54), mat_idx=3)
    return finalize(bm, "Ch2_GlacierGate_Arch", [mats["indigo_cliff"], mats["timber"], mats["snow_white"], mats["amber_glow"], mats["ice_cyan"]], col, loc)


def build_snow_pine_detailed(col, mats, loc=(0, 0, 0)):
    """Layered Tearaway 4-tier snow pine w/ jagged teal paper skirt, snow crust, root fins & base rocks."""
    bm = bmesh.new()
    # Hex snow+earth base pad + buttress trunk roots
    add_tapered_cyl(bm, (0, 0, 0.10), 1.75, 1.55, 0.20, segs=7, mat_idx=3)
    add_tapered_cyl(bm, (0, 0, 1.85), 0.42, 0.16, 3.70, segs=7, mat_idx=2)
    for ri in range(4):
        a = ri * (math.pi * 0.5) + 0.35
        add_box(bm, (math.cos(a) * 0.52, math.sin(a) * 0.52, 0.38), (0.72, 0.22, 0.58), mat_idx=2, taper_top=0.55, rot_euler=(0, 0, a))
    add_box(bm, (-0.95, 0.42, 0.32), (0.68, 0.55, 0.46), mat_idx=4, taper_top=0.72, rot_euler=(0.1, -0.1, 0.4))
    add_box(bm, (0.88, -0.52, 0.28), (0.58, 0.48, 0.40), mat_idx=0, taper_top=0.72, rot_euler=(-0.1, 0.1, -0.5))
    # 4 tiered pine boughs (teal bottom cone + thick faceted white snow skirt right above)
    tiers = [
        (2.45, 2.25, 0.38, 1.35),
        (3.65, 1.76, 0.30, 1.25),
        (4.78, 1.28, 0.22, 1.15),
        (5.78, 0.82, 0.04, 1.05),
    ]
    for zc, r_bot, r_top, h in tiers:
        add_tapered_cyl(bm, (0, 0, zc), r_bot, max(0.06, r_top * 0.9), h, segs=9, mat_idx=1)
        add_tapered_cyl(bm, (0, 0, zc + 0.14), r_bot * 0.96, max(0.03, r_top), h * 0.92, segs=8, mat_idx=0, rot_euler=(0, 0, 0.22))
    return finalize(bm, "Ch2_SnowPine_Tree", [mats["snow_white"], mats["pine_teal"], mats["timber_dark"], mats["snow_soft"], mats["indigo_cliff"]], col, loc)


def build_ceiling_icicle_hazard(col, mats, loc=(0, 0, 0)):
    """Stalactite cluster anchored at Z=0 top pointing DOWN (-Z in Blender -> -Y in Unity when upright!)."""
    bm = bmesh.new()
    # Rock anchor cap at Z=0
    add_tapered_cyl(bm, (0, 0, -0.16), 0.72, 0.92, 0.34, segs=6, mat_idx=2)
    # Main central sharp icicle spear pointing DOWN -Z (~2.4m long)
    add_tapered_cyl(bm, (0, 0, -1.30), 0.04, 0.42, 2.35, segs=5, mat_idx=1)
    # Flanking crystal teeth
    for k in range(4):
        a = k * (math.pi * 0.5) + 0.35
        ox, oy = math.cos(a) * 0.38, math.sin(a) * 0.38
        add_tapered_cyl(bm, (ox, oy, -0.88), 0.03, 0.22, 1.38, segs=5, mat_idx=(0 if k % 2 == 0 else 1), rot_euler=(math.sin(a) * 0.12, -math.cos(a) * 0.12, 0))
    return finalize(bm, "Ch2_CeilingIcicle_Hazard", [mats["ice_bright"], mats["ice_cyan"], mats["indigo_cliff"]], col, loc)


def build_timber_ice_bridge_deck(col, mats, loc=(0, 0, 0)):
    """Replacement for legacy Ch2_FrostDrawbridge_Deck_Mesh: 100% Solid Color papercraft timber & ice drawbridge (width 8.4m, length 12.0m)."""
    bm = bmesh.new()
    # Main longitudinal timber stringers
    for sx in (-3.65, 0.0, 3.65):
        add_box(bm, (sx, 0, -0.12), (0.65, 12.0, 0.46), mat_idx=1)
    # 10 individual plank slats separated cleanly
    n_planks = 10
    for i in range(n_planks):
        py = -5.4 + i * (10.8 / (n_planks - 1))
        m_p = 0 if i % 2 == 0 else 1
        add_box(bm, (0, py, 0.14), (7.8, 1.04, 0.22), mat_idx=m_p, taper_top=0.98)
    # Side stone/timber curb ledges topped with drifted snow caps
    for sx in (-4.0, 4.0):
        add_box(bm, (sx, 0, 0.26), (0.55, 12.0, 0.48), mat_idx=2, taper_top=0.88)
        add_box(bm, (sx, 0, 0.52), (0.64, 12.0, 0.18), mat_idx=3, taper_top=0.88)
    # Glowing cyan origami diamond crest in center
    add_box(bm, (0, 0, 0.28), (2.2, 2.2, 0.14), mat_idx=4, taper_top=0.82, rot_euler=(0, 0, math.pi * 0.25))
    return finalize(bm, "Ch2_TimberIce_BridgeDeck", [mats["timber"], mats["timber_dark"], mats["indigo_cliff"], mats["snow_white"], mats["ice_bright"]], col, loc)


def build_winter_fence_railing(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    for sx in (-1.85, 0.0, 1.85):
        add_box(bm, (sx, 0, 0.08), (0.42, 0.42, 0.16), mat_idx=2, taper_top=0.78)
        add_box(bm, (sx, 0, 0.68), (0.20, 0.20, 1.25), mat_idx=1, taper_top=0.92)
        add_box(bm, (sx, 0, 1.32), (0.28, 0.28, 0.12), mat_idx=2, taper_top=0.82)
    for rz in (0.48, 0.98):
        add_box(bm, (0, 0, rz), (4.10, 0.11, 0.14), mat_idx=0)
    add_box(bm, (0, 0, 1.08), (4.05, 0.15, 0.08), mat_idx=2, taper_top=0.88)
    return finalize(bm, "Ch2_WinterFence_Railing", [mats["timber"], mats["timber_dark"], mats["snow_white"]], col, loc)


def build_frozen_brazier_stand(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    add_tapered_cyl(bm, (0, 0, 0.14), 0.72, 0.56, 0.28, segs=6, mat_idx=0)
    add_tapered_cyl(bm, (0, 0, 0.78), 0.34, 0.44, 1.05, segs=6, mat_idx=0)
    add_tapered_cyl(bm, (0, 0, 1.36), 0.58, 0.72, 0.28, segs=6, mat_idx=1)
    add_tapered_cyl(bm, (0, 0, 1.72), 0.34, 0.02, 0.68, segs=5, mat_idx=2)
    add_tapered_cyl(bm, (0.14, 0.08, 1.62), 0.18, 0.02, 0.44, segs=5, mat_idx=2, rot_euler=(0.2, 0.15, 0))
    return finalize(bm, "Ch2_FrozenBrazier_Stand", [mats["indigo_cliff"], mats["slate_iron"], mats["amber_glow"]], col, loc)


def build_expedition_crate_stack(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    add_box(bm, (-0.38, -0.15, 0.42), (0.95, 0.95, 0.84), mat_idx=0)
    add_box(bm, (-0.38, -0.15, 0.86), (1.02, 1.02, 0.10), mat_idx=2, taper_top=0.86)
    add_box(bm, (0.48, 0.22, 0.34), (0.72, 0.72, 0.68), mat_idx=1, rot_euler=(0, 0, 0.35))
    add_box(bm, (-0.28, -0.10, 1.18), (0.58, 0.58, 0.54), mat_idx=0, rot_euler=(0, 0, -0.22))
    add_tapered_cyl(bm, (0.45, -0.42, 0.14), 0.32, 0.28, 0.26, segs=7, mat_idx=3)
    add_box(bm, (-0.28, -0.10, 1.60), (0.28, 0.28, 0.34), mat_idx=4)
    return finalize(bm, "Ch2_ExpeditionCrate_Stack", [mats["timber"], mats["timber_dark"], mats["snow_white"], mats["rope"], mats["amber_glow"]], col, loc)


def build_frost_cliff_spire(col, mats, loc=(0, 0, 0)):
    bm = bmesh.new()
    add_tapered_cyl(bm, (0, 0, 0.20), 1.45, 1.25, 0.40, segs=7, mat_idx=1)
    add_box(bm, (0, 0, 1.65), (1.55, 1.40, 3.10), mat_idx=0, taper_top=0.52, rot_euler=(0.06, -0.04, 0.2))
    add_box(bm, (-0.75, 0.42, 1.05), (0.95, 0.90, 2.00), mat_idx=0, taper_top=0.48, rot_euler=(0.14, 0.12, -0.4))
    add_box(bm, (0.12, 0.08, 3.10), (0.85, 0.78, 0.48), mat_idx=2, taper_top=0.65)
    add_tapered_cyl(bm, (0.82, -0.45, 0.95), 0.26, 0.03, 1.65, segs=5, mat_idx=3, rot_euler=(-0.18, 0.25, 0.4))
    return finalize(bm, "Ch2_FrostCliff_SpireCluster", [mats["indigo_cliff"], mats["snow_soft"], mats["snow_white"], mats["ice_cyan"]], col, loc)


def audit_and_render(col_props):
    loose = 0
    smooth = 0
    ngons = 0
    missing = 0
    objs = [o for o in col_props.all_objects if o.type == "MESH"]
    for o in objs:
        m = o.data
        if not m.materials or any(mat is None for mat in m.materials):
            missing += 1
        used = set()
        for p in m.polygons:
            if p.use_smooth:
                smooth += 1
            if len(p.vertices) > 4:
                ngons += 1
            for vi in p.vertices:
                used.add(vi)
        loose += max(0, len(m.vertices) - len(used))
    print(f"[CH2 PROPS AUDIT] props={len(objs)} | looseVerts={loose} | smoothFaces={smooth} | ngons={ngons} | missingMats={missing}")
    if loose > 0 or smooth > 0 or ngons > 0 or missing > 0:
        raise RuntimeError("Living Props self-audit failed!")

    os.makedirs(RENDER_DIR, exist_ok=True)
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    world = bpy.data.worlds.new("SnowPropsPreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.36, 0.34, 0.56, 1.0)
        bg.inputs["Strength"].default_value = 1.0

    sun = bpy.data.lights.new("Sun_Props", type="SUN")
    sun.energy = 3.2
    sun_obj = bpy.data.objects.new("Sun_Props", sun)
    sun_obj.rotation_euler = (math.radians(45), 0, math.radians(-35))
    scene.collection.objects.link(sun_obj)

    cam_d = bpy.data.cameras.new("PropsCam")
    cam_d.lens = 26.0
    cam_d.clip_end = 2000.0
    cam = bpy.data.objects.new("PropsCam", cam_d)
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.location = (18.5, -46.0, 24.5)
    cam.rotation_euler = (Vector((18.5, 9.5, 2.0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(RENDER_DIR, "ch2_living_props_showcase.png")
    bpy.ops.render.render(write_still=True)

    # Hero close-up #1: CampingTent_Prism + snow & Hearth w/ tripod pot
    cam_d.lens = 34.0
    cam.location = (8.8, -12.5, 4.4)
    cam.rotation_euler = (Vector((9.2, 0.0, 1.6)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(RENDER_DIR, "ch2_props_hero_trio_preview.png")
    bpy.ops.render.render(write_still=True)

    # Hero close-up #2: Layered Origami Birch & 4-tier Snow Pine
    cam_d.lens = 36.0
    cam.location = (27.5, -13.0, 4.5)
    cam.rotation_euler = (Vector((27.8, 0.0, 3.1)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(RENDER_DIR, "ch2_birch_pine_closeup_preview.png")
    bpy.ops.render.render(write_still=True)


def main():
    clear_scene()
    mats = build_prop_materials()
    col_props = get_col("01_Ch2_LivingSnow_Props")

    # 3 clean uncluttered showcase rows so ZERO props hide behind others in showcase render
    build_rolling_snowball(col_props, mats, loc=(0, 0, 1.45))
    build_expedition_tent(col_props, mats, loc=(6.0, 0, 0))
    build_camp_hearth(col_props, mats, loc=(12.8, 0, 0))
    build_frost_banner_post(col_props, mats, loc=(18.5, 0, 0))
    build_birch_snow_cluster(col_props, mats, loc=(24.5, 0, 0))
    build_snow_pine_detailed(col_props, mats, loc=(31.5, 0, 0))

    build_snowman_guide(col_props, mats, loc=(0, 9.5, 0))
    build_crystal_cluster(col_props, mats, loc=(6.0, 9.5, 0))
    build_snow_bunting_line(col_props, mats, loc=(16.5, 9.5, 0))
    build_glacier_gate_arch(col_props, mats, loc=(30.0, 9.5, 0))

    build_ceiling_icicle_hazard(col_props, mats, loc=(0, 19.5, 3.0))
    build_timber_ice_bridge_deck(col_props, mats, loc=(9.0, 19.5, 0.5))
    build_winter_fence_railing(col_props, mats, loc=(18.5, 19.5, 0))
    build_frozen_brazier_stand(col_props, mats, loc=(24.0, 19.5, 0))
    build_expedition_crate_stack(col_props, mats, loc=(28.5, 19.5, 0))
    build_frost_cliff_spire(col_props, mats, loc=(34.5, 19.5, 0))

    audit_and_render(col_props)
    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == "VIEW_3D":
                for sp in area.spaces:
                    if sp.type == "VIEW_3D":
                        sp.shading.type = "MATERIAL"
                        sp.clip_end = 2000.0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[SAVE] {BLEND_PATH}")


if __name__ == "__main__":
    main()
