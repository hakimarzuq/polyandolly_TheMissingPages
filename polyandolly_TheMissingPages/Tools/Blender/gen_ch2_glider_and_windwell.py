"""Generate Tools/Blender/Ch2_Glider_And_WindWell.blend for user inspection & approval:
1. Ch2_WoodenGlider_Redesign (Root: Ch2_WoodenGlider):
   Cessna-style cardboard/paper bush plane with twin snow skis, white paper fuselage,
   red side stripes, yellow nose intake scoop, 2-blade nose propeller, cyan cockpit windows,
   high double-layer corrugated cardboard wings with white top trim ribs & wingtips,
   angled wing struts, and red vertical tail fin with dark-brown leading edge.
2. Ch2_SnowStoneWellHousing (Root: Ch2_BlizzardWindTurbin_Well):
   Directly imports Chapter 1's M_Ch1_Fan_StoneWellHousing.fbx, scales to fit cleanly
   between Adv3_DualBtn_L/R around Ch2_BlizzardWindTurbin_Blades, and re-themes all
   5 submeshes + added glowing ice vortex core into Snow Valley solid/papercraft palette.

Usage:
    F:\\blender\\4.5\\blender.exe --background --python Tools\\Blender\\gen_ch2_glider_and_windwell.py
"""

import math
import os
import bpy
import bmesh
from mathutils import Vector, Euler, Matrix

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_BLEND = os.path.join(SCRIPT_DIR, "Ch2_Glider_And_WindWell.blend")
CH1_WELL_FBX = os.path.join(PROJECT_ROOT, "Assets", "TearawayJungleKit", "MechanicsKit", "Models", "M_Ch1_Fan_StoneWellHousing.fbx")

# Materials mapped to existing Chapter 2 SnowValley palette names for automatic Unity remapping
MAT_SPECS = {
    "Mat_Ch2_Solid_SnowWhite": ((0.93, 0.95, 0.98, 1.0), 0.55, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_CoasterDeckLight": ((0.76, 0.58, 0.36, 1.0), 0.72, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_CoasterTimber": ((0.58, 0.41, 0.27, 1.0), 0.75, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_CoasterTimberDark": ((0.33, 0.22, 0.14, 1.0), 0.80, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_RailRed": ((0.80, 0.24, 0.21, 1.0), 0.55, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_LanternAmber": ((0.94, 0.76, 0.22, 1.0), 0.42, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_IceCyan": ((0.46, 0.82, 0.94, 1.0), 0.18, 0.0, (0.12, 0.52, 0.74)),
    "Mat_Ch2_IndigoCliff": ((0.36, 0.33, 0.52, 1.0), 0.75, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_SnowSoft": ((0.84, 0.88, 0.96, 1.0), 0.65, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_RopeCream": ((0.82, 0.74, 0.61, 1.0), 0.70, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_Solid_PineTeal": ((0.50, 0.74, 0.76, 1.0), 0.58, 0.0, (0.0, 0.0, 0.0)),
    "Mat_Ch2_SnowWhite": ((0.94, 0.96, 0.99, 1.0), 0.50, 0.0, (0.0, 0.0, 0.0)),
}


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def setup_materials():
    mats = {}
    for name, (col, rough, metal, emit_col) in MAT_SPECS.items():
        mat = bpy.data.materials.new(name=name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = col
            if "Roughness" in bsdf.inputs:
                bsdf.inputs["Roughness"].default_value = rough
            if "Metallic" in bsdf.inputs:
                bsdf.inputs["Metallic"].default_value = metal
            if "Emission Color" in bsdf.inputs:
                bsdf.inputs["Emission Color"].default_value = (*emit_col, 1.0)
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = 0.65 if any(emit_col) else 0.0
        mats[name] = mat
    return mats


def ensure_collection(name):
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    return col


def add_box(bm, center, size, mat_idx=0, rot_euler=(0.0, 0.0, 0.0), taper_top_x=1.0, taper_top_y=1.0):
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    sx, sy, sz = size
    cx, cy, cz = center
    rot_m = Euler(rot_euler, "XYZ").to_matrix()
    for v in verts:
        x = v.co.x * sx
        y = v.co.y * sy
        z = v.co.z * sz
        if v.co.z > 0.0:
            x *= taper_top_x
            y *= taper_top_y
        p = rot_m @ Vector((x, y, z))
        v.co = Vector((cx + p.x, cy + p.y, cz + p.z))
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
    return verts


def add_cylinder(bm, center, radius1, radius2, depth, segments, axis="Z", mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    res = bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segments,
        radius1=radius1, radius2=radius2, depth=depth
    )
    verts = res["verts"]
    axis_rot = Matrix.Identity(3)
    if axis == "X":
        axis_rot = Euler((0.0, math.pi * 0.5, 0.0), "XYZ").to_matrix()
    elif axis == "Y":
        axis_rot = Euler((math.pi * 0.5, 0.0, 0.0), "XYZ").to_matrix()
    rot_m = Euler(rot_euler, "XYZ").to_matrix() @ axis_rot
    cvec = Vector(center)
    for v in verts:
        v.co = cvec + (rot_m @ v.co)
    vset = set(verts)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx
    return verts


def build_wooden_glider_redesign(mats, col):
    """Build Cessna-style cardboard/paper bush plane with snow skis facing +Y forward in Blender (= +Z forward in Unity).
    Grounded on snow skis at Z = 0.0m.
    Material slots:
      0: Mat_Ch2_Solid_SnowWhite (white fuselage, wingtips, wing trim bars, window frames)
      1: Mat_Ch2_Solid_CoasterDeckLight (corrugated cardboard top/bottom wing skins)
      2: Mat_Ch2_Solid_CoasterTimber (mid cardboard / propeller / ski runners)
      3: Mat_Ch2_Solid_CoasterTimberDark (corrugated inner edge core, struts, tail dark trim, spinner tip)
      4: Mat_Ch2_Solid_RailRed (red tail fin & side racing stripes)
      5: Mat_Ch2_Solid_LanternAmber (yellow nose intake hood)
      6: Mat_Ch2_IceCyan (cockpit windshield & side windows)
    """
    bm = bmesh.new()

    # 1. Twin Snow Skis Landing Gear resting at Z = 0.0
    for sgn in (-1.0, 1.0):
        sx = sgn * 0.78
        # Main straight ski blade
        add_box(bm, (sx, -0.05, 0.045), (0.21, 2.25, 0.09), mat_idx=2)
        add_box(bm, (sx, -0.05, 0.095), (0.14, 2.15, 0.04), mat_idx=3)
        # Upturned front ski shovel & gentle rear kick
        add_box(bm, (sx, 1.24, 0.14), (0.21, 0.52, 0.085), mat_idx=2, rot_euler=(math.radians(24), 0.0, 0.0))
        add_box(bm, (sx, -1.25, 0.08), (0.21, 0.34, 0.08), mat_idx=2, rot_euler=(math.radians(-14), 0.0, 0.0))
        # Angled gear legs connecting skis to fuselage belly (Z = 0.09 -> 0.62)
        add_box(bm, (sx * 0.84, 0.55, 0.34), (0.11, 0.16, 0.56), mat_idx=3, rot_euler=(math.radians(8), math.radians(-sgn * 18), 0.0))
        add_box(bm, (sx * 0.84, -0.58, 0.34), (0.11, 0.15, 0.56), mat_idx=3, rot_euler=(math.radians(-10), math.radians(-sgn * 18), 0.0))

    # 2. White Paper Fuselage (cabin + tapered nose + tapered tail boom)
    # Main lower cabin body
    add_box(bm, (0.0, 0.05, 0.86), (1.18, 2.10, 0.58), mat_idx=0, taper_top_x=0.96)
    # Belly cardboard keel plate
    add_box(bm, (0.0, 0.05, 0.55), (0.94, 1.98, 0.10), mat_idx=2)
    # Forward tapered engine cowling nose (+Y toward +2.10m)
    add_box(bm, (0.0, 1.56, 0.84), (1.10, 0.56, 1.08), mat_idx=0, taper_top_x=0.58, taper_top_y=0.46, rot_euler=(math.radians(-90), 0.0, 0.0))
    # Nose flat radiator front face & dark intake recess
    add_box(bm, (0.0, 2.08, 0.84), (0.58, 0.10, 0.44), mat_idx=0)
    add_box(bm, (0.0, 2.05, 0.72), (0.34, 0.08, 0.16), mat_idx=3)

    # Solid Yellow Cardboard Cowling Scoop/Hood on top of nose
    add_box(bm, (0.0, 1.44, 1.12), (0.64, 0.64, 0.17), mat_idx=5, taper_top_x=0.90, taper_top_y=0.88, rot_euler=(math.radians(10), 0.0, 0.0))
    add_box(bm, (0.0, 1.72, 1.07), (0.52, 0.10, 0.11), mat_idx=3, rot_euler=(math.radians(10), 0.0, 0.0))

    # Twin Red Decorative Side Stripes on left/right fuselage flanks
    for sgn in (-1.0, 1.0):
        add_box(bm, (sgn * 0.595, 0.72, 0.96), (0.03, 0.92, 0.10), mat_idx=4, rot_euler=(math.radians(-4), 0.0, 0.0))
        add_box(bm, (sgn * 0.595, 0.76, 0.78), (0.03, 0.78, 0.09), mat_idx=4, rot_euler=(math.radians(-4), 0.0, 0.0))

    # 3. 2-Blade Brown Cardboard Propeller at Nose (+Y = 2.20m, Z = 0.85m)
    add_cylinder(bm, (0.0, 2.20, 0.85), radius1=0.14, radius2=0.06, depth=0.22, segments=6, axis="Y", mat_idx=3)
    for b_sgn in (-1.0, 1.0):
        add_box(
            bm,
            (b_sgn * 0.42, 2.20, 0.85),
            (0.76, 0.06, 0.16),
            mat_idx=2,
            taper_top_x=0.92,
            rot_euler=(math.radians(b_sgn * 18), 0.0, math.radians(b_sgn * 4)),
        )
        add_box(
            bm,
            (b_sgn * 0.76, 2.20, 0.85),
            (0.14, 0.055, 0.12),
            mat_idx=3,
            rot_euler=(math.radians(b_sgn * 18), 0.0, math.radians(b_sgn * 4)),
        )

    # 4. Cockpit Cabin Greenhouse + Cyan Windshield + Side Cabin Windows
    # Cabin side walls / rear cabin frame
    add_box(bm, (0.0, -0.05, 1.32), (1.08, 1.48, 0.44), mat_idx=0, taper_top_x=0.90)
    # Sloped Cyan Front Windshield panes (2 panes separated by white center pillar)
    add_box(bm, (0.0, 0.88, 1.30), (0.98, 0.56, 0.40), mat_idx=6, rot_euler=(math.radians(-38), 0.0, 0.0))
    # Crisp white mullions across front windshield (left, center, right)
    for mx in (-0.48, 0.0, 0.48):
        add_box(bm, (mx, 0.90, 1.32), (0.075, 0.58, 0.44), mat_idx=0, rot_euler=(math.radians(-38), 0.0, 0.0))
    # Top & bottom windshield horizontal header bars
    add_box(bm, (0.0, 0.68, 1.50), (1.06, 0.14, 0.09), mat_idx=0)
    add_box(bm, (0.0, 1.08, 1.15), (1.08, 0.16, 0.09), mat_idx=0)
    # Left & Right Cyan Side Cabin Windows + diagonal rear window frame
    for sgn in (-1.0, 1.0):
        add_box(bm, (sgn * 0.535, 0.08, 1.32), (0.06, 1.10, 0.28), mat_idx=6)
        add_box(bm, (sgn * 0.545, -0.08, 1.32), (0.07, 0.08, 0.34), mat_idx=0)

    # Rear Cabin Roof Skylight & Tapered White Tail Boom
    add_box(bm, (0.0, -0.58, 1.44), (0.88, 0.56, 0.10), mat_idx=6)
    add_box(bm, (0.0, -1.78, 0.94), (1.04, 0.52, 1.72), mat_idx=0, taper_top_x=0.38, taper_top_y=0.45, rot_euler=(math.radians(90), 0.0, 0.0))

    # 5. Double-Layer Corrugated Cardboard High Wing + White Top Trim Ribs + White Wingtips
    # Center cabin-roof wing bridge
    add_box(bm, (0.0, 0.22, 1.58), (1.42, 1.72, 0.16), mat_idx=1)
    add_box(bm, (0.0, 0.22, 1.58), (1.38, 1.76, 0.08), mat_idx=3)
    add_box(bm, (0.0, 0.22, 1.69), (1.06, 0.52, 0.07), mat_idx=0)

    for sgn in (-1.0, 1.0):
        dihedral = math.radians(-sgn * 3.5)
        sweep = math.radians(-sgn * 2.5)
        # Main cardboard outer wing panels (double-deck sandwich showing dark corrugated edge core)
        wing_pos = Vector((sgn * 1.98, 0.20, 1.66))
        add_box(bm, wing_pos, (2.78, 1.68, 0.15), mat_idx=1, rot_euler=(0.0, dihedral, sweep))
        add_box(bm, wing_pos, (2.74, 1.72, 0.075), mat_idx=3, rot_euler=(0.0, dihedral, sweep))
        # Raised White Folded Paper Rib Panel on top of each wing
        add_box(bm, Vector((sgn * 1.96, 0.24, 1.77)), (2.18, 0.44, 0.065), mat_idx=0, rot_euler=(0.0, dihedral, sweep))
        # White Folded Paper Outer Wingtip Extensions
        add_box(bm, Vector((sgn * 3.60, 0.12, 1.76)), (0.76, 1.38, 0.12), mat_idx=0, rot_euler=(0.0, dihedral, sweep))
        # Angled Brown Cardboard Wing Support Struts (Fuselage lower flank -> Wing underside)
        add_box(bm, Vector((sgn * 1.24, 0.26, 1.25)), (1.58, 0.14, 0.10), mat_idx=3, rot_euler=(0.0, math.radians(-sgn * 24), 0.0))

    # 6. Horizontal Tail Stabilizer + Solid Red Vertical Tail Fin
    # Brown cardboard horizontal stabilizer + dark corrugated edge + white top trim bar
    add_box(bm, (0.0, -2.26, 1.12), (2.72, 0.92, 0.13), mat_idx=1)
    add_box(bm, (0.0, -2.26, 1.12), (2.68, 0.95, 0.065), mat_idx=3)
    add_box(bm, (0.0, -2.22, 1.21), (2.05, 0.30, 0.055), mat_idx=0)
    # Tall Solid Red Vertical Tail Fin with dark brown front leading strip & white rivet accents
    add_box(bm, (0.0, -2.26, 1.68), (0.14, 0.96, 1.06), mat_idx=4, taper_top_y=0.68)
    add_box(bm, (0.0, -1.90, 1.68), (0.17, 0.20, 1.04), mat_idx=3, rot_euler=(math.radians(-10), 0.0, 0.0))
    for rz in (1.45, 1.98):
        add_cylinder(bm, (0.0, -2.30, rz), 0.032, 0.032, 0.17, segments=6, axis="X", mat_idx=0)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("Ch2_WoodenGlider_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    for mk in (
        "Mat_Ch2_Solid_SnowWhite",
        "Mat_Ch2_Solid_CoasterDeckLight",
        "Mat_Ch2_Solid_CoasterTimber",
        "Mat_Ch2_Solid_CoasterTimberDark",
        "Mat_Ch2_Solid_RailRed",
        "Mat_Ch2_Solid_LanternAmber",
        "Mat_Ch2_IceCyan",
    ):
        mesh.materials.append(mats[mk])
    for p in mesh.polygons:
        p.use_smooth = False

    glider_obj = bpy.data.objects.new("Ch2_WoodenGlider", mesh)
    glider_obj.location = (-6.8, 0.0, 0.0)
    col.objects.link(glider_obj)
    print("[gen_ch2_glider_and_windwell] Built Ch2_WoodenGlider redesign.")
    return glider_obj


def build_snow_themed_stone_well(mats, col):
    """Build snow-themed Ch2_BlizzardWindTurbin (Well + Propeller Blades) directly from Chapter 1's
    M_Ch1_Fan_StoneWellHousing.fbx and M_Ch1_Fan_MainRotor.fbx:
    - Removes all jungle plants (palm leaves, palm trunks, grass blades, rope collars) from the Ch1 stone well.
    - Preserves the Ch1 carved octagonal stone well rings, rim cap, and structural timber crossbeams,
      adding 8 arctic snow-capped stone bollards & glowing cyan ice vortex core.
    - Mounts Chapter 1's M_Ch1_Fan_MainRotor propeller inside the well with Snow Valley icy-cyan/white materials.
    """
    ch1_rotor_fbx = os.path.join(PROJECT_ROOT, "Assets", "TearawayJungleKit", "MechanicsKit", "Models", "M_Ch1_Fan_MainRotor.fbx")
    if not os.path.isfile(CH1_WELL_FBX) or not os.path.isfile(ch1_rotor_fbx):
        raise RuntimeError("Missing Chapter 1 Fan_StoneWellHousing or Fan_MainRotor FBX.")

    root = bpy.data.objects.new("Ch2_BlizzardWindTurbin", None)
    root.location = (6.8, 0.0, 0.0)
    col.objects.link(root)

    # --- 1. Import M_Ch1_Fan_StoneWellHousing and strip ALL jungle plants (leaves, grass, palm trunks) ---
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=CH1_WELL_FBX)
    imported_well = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    src_well = imported_well[0]

    for o in bpy.data.objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = src_well
    src_well.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.mesh.separate(type="LOOSE")
    loose_parts = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]

    bm_well = bmesh.new()
    # Target material indices on bm_well:
    # 0: Mat_Ch2_IndigoCliff (carved octagonal stone base + pillars)
    # 1: Mat_Ch2_SnowWhite   (snow rim blanket + pillar snow caps)
    # 2: Mat_Ch2_Solid_CoasterTimber (structural crossbeams)
    # 3: Mat_Ch2_IceCyan     (glowing ice vortex core & corner ice shards)
    keep_min_z = float("inf")
    kept_parts = []
    for p in loose_parts:
        if not p.data.polygons:
            bpy.data.objects.remove(p, do_unlink=True)
            continue
        mat_name = p.data.materials[p.data.polygons[0].material_index].name if p.data.materials else ""
        poly_count = len(p.data.polygons)
        max_dim = max(p.dimensions)
        is_plant = False
        target_mat = 0

        if "Stone" in mat_name:
            target_mat = 0  # Keep octagonal stone base
        elif "Grass" in mat_name:
            if poly_count >= 24 and max_dim > 4.0:
                target_mat = 1  # Keep large octagonal rim cap ring as thick snow blanket!
            else:
                is_plant = True  # Remove 24 vertical jungle grass spikes
        elif "Bark" in mat_name:
            if poly_count <= 12 and max_dim > 4.0:
                target_mat = 2  # Keep structural crossbeams supporting center hub
            else:
                is_plant = True  # Remove 8 curved palm-tree trunks
        else:
            is_plant = True  # Remove Mat_J_Leaf_Lime palm fronds & Mat_J_Rope palm wraps

        if is_plant:
            bpy.data.objects.remove(p, do_unlink=True)
        else:
            for v in p.data.vertices:
                if v.co.z < keep_min_z:
                    keep_min_z = v.co.z
            kept_parts.append((p, target_mat))

    sx, sy, sz = 0.82, 0.82, 1.42
    for p, tmat in kept_parts:
        bm_tmp = bmesh.new()
        bm_tmp.from_mesh(p.data)
        for v in bm_tmp.verts:
            v.co.x *= sx
            v.co.y *= sy
            v.co.z = (v.co.z - keep_min_z) * sz - 0.12
        vert_map = {}
        for v in bm_tmp.verts:
            vert_map[v] = bm_well.verts.new(v.co)
        for f in bm_tmp.faces:
            try:
                nf = bm_well.faces.new([vert_map[v] for v in f.verts])
                nf.material_index = tmat
            except ValueError:
                pass
        bm_tmp.free()
        bpy.data.objects.remove(p, do_unlink=True)

    # Add glowing cyan ice vortex disc floor & center rotor pedestal hub
    add_cylinder(bm_well, (0.0, 0.0, 0.16), 3.12, 3.05, 0.24, segments=12, mat_idx=3)
    add_cylinder(bm_well, (0.0, 0.0, 0.50), 0.56, 0.46, 0.52, segments=8, mat_idx=0)

    # Add 8 clean arctic snow-capped stone bollards at octagon corners (replacing tropical palm tufts)
    for k in range(8):
        ang = (2.0 * math.pi * k) / 8.0 + (math.pi / 8.0)
        bx, by = math.cos(ang) * 3.55, math.sin(ang) * 3.55
        add_box(bm_well, (bx, by, 1.05), (0.58, 0.58, 1.15), mat_idx=0, taper_top_x=0.82, taper_top_y=0.82, rot_euler=(0.0, 0.0, ang))
        add_box(bm_well, (bx, by, 1.66), (0.64, 0.64, 0.20), mat_idx=1, taper_top_x=0.86, taper_top_y=0.86, rot_euler=(0.0, 0.0, ang))

    bmesh.ops.recalc_face_normals(bm_well, faces=bm_well.faces)
    well_mesh = bpy.data.meshes.new("Ch2_BlizzardWindTurbin_Well_Mesh")
    bm_well.to_mesh(well_mesh)
    bm_well.free()
    for mk in ("Mat_Ch2_IndigoCliff", "Mat_Ch2_SnowWhite", "Mat_Ch2_Solid_CoasterTimber", "Mat_Ch2_IceCyan"):
        well_mesh.materials.append(mats[mk])
    for p in well_mesh.polygons:
        p.use_smooth = False

    well_obj = bpy.data.objects.new("Ch2_BlizzardWindTurbin_Well", well_mesh)
    well_obj.parent = root
    well_obj.location = (0.0, 0.0, 0.0)
    col.objects.link(well_obj)

    # --- 2. Import M_Ch1_Fan_MainRotor and convert to Snow Valley Icy Propeller ---
    before_r = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=ch1_rotor_fbx)
    rotor_objs = [o for o in bpy.data.objects if o not in before_r and o.type == "MESH"]
    rotor_obj = rotor_objs[0]
    rotor_obj.name = "Ch2_BlizzardWindTurbin_Blades"
    for c in list(rotor_obj.users_collection):
        c.objects.unlink(rotor_obj)
    col.objects.link(rotor_obj)

    for o in bpy.data.objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = rotor_obj
    rotor_obj.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    bm_rot = bmesh.new()
    bm_rot.from_mesh(rotor_obj.data)
    r_scale = 0.74  # radius ~2.76m fits cleanly inside 2.94m stone well opening
    center_z = (min(v.co.z for v in bm_rot.verts) + max(v.co.z for v in bm_rot.verts)) * 0.5
    for v in bm_rot.verts:
        v.co.x *= r_scale
        v.co.y *= r_scale
        v.co.z = (v.co.z - center_z) * 1.15
    # Add crisp snow-white & cyan center spinner cap
    add_cylinder(bm_rot, (0.0, 0.0, 0.14), 0.50, 0.30, 0.36, segments=8, mat_idx=3)
    bmesh.ops.recalc_face_normals(bm_rot, faces=bm_rot.faces)

    # Re-theme Ch1 MainRotor materials BEFORE bm_rot.to_mesh:
    # 0: Kraft_Bark  -> Mat_Ch2_Solid_CoasterTimber (propeller frame & hub)
    # 1: Rope        -> Mat_Ch2_Solid_RopeCream
    # 2: Leaf_Forest -> Mat_Ch2_IceCyan (icy fan blades)
    # 3: Leaf_Gold   -> Mat_Ch2_SnowWhite (frost trim & spinner cap)
    rotor_mats = (
        mats["Mat_Ch2_Solid_CoasterTimber"],
        mats["Mat_Ch2_Solid_RopeCream"],
        mats["Mat_Ch2_IceCyan"],
        mats["Mat_Ch2_SnowWhite"],
    )
    while len(rotor_obj.data.materials) < len(rotor_mats):
        rotor_obj.data.materials.append(rotor_mats[len(rotor_obj.data.materials)])
    for idx, rm in enumerate(rotor_mats):
        rotor_obj.data.materials[idx] = rm

    bm_rot.to_mesh(rotor_obj.data)
    bm_rot.free()
    rotor_obj.data.name = "Ch2_BlizzardWindTurbin_Blades_Mesh"
    for p in rotor_obj.data.polygons:
        p.use_smooth = False

    rotor_obj.parent = root
    rotor_obj.location = (0.0, 0.0, 0.96)
    print(f"[gen_ch2_glider_and_windwell] Built plant-free snow StoneWellHousing ({len(well_mesh.polygons)} polys) + Fan MainRotor propeller ({len(rotor_obj.data.polygons)} polys).")
    return root


def setup_camera_and_lighting():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items else "CYCLES"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720

    world = bpy.data.worlds.new("Ch2_Preview_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg is not None:
        bg.inputs["Color"].default_value = (0.31, 0.28, 0.44, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    sun_data = bpy.data.lights.new("Sun", type="SUN")
    sun_data.energy = 2.8
    sun_obj = bpy.data.objects.new("Preview_Sun", sun_data)
    sun_obj.rotation_euler = Euler((0.72, 0.18, -0.62), "XYZ")
    scene.collection.objects.link(sun_obj)

    fill_data = bpy.data.lights.new("Fill", type="AREA")
    fill_data.energy = 260.0
    fill_data.size = 12.0
    fill_obj = bpy.data.objects.new("Preview_Fill", fill_data)
    fill_obj.location = (-8.0, 10.0, 6.0)
    fill_obj.rotation_euler = Euler((1.0, 0.0, 2.4), "XYZ")
    scene.collection.objects.link(fill_obj)

    cam_data = bpy.data.cameras.new("Preview_Camera")
    cam_obj = bpy.data.objects.new("Preview_Camera", cam_data)
    cam_obj.location = (0.0, 21.5, 7.2)
    direction = Vector((0.0, 0.0, 0.7)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"
                        space.clip_end = 500.0
                        if space.region_3d is not None:
                            space.region_3d.view_location = Vector((0.0, 0.0, 0.7))
                            space.region_3d.view_rotation = direction.to_track_quat("-Z", "Y")
                            space.region_3d.view_distance = 22.0


def render_previews():
    art_dir = os.path.join(
        os.environ.get("USERPROFILE", ""),
        ".gemini", "antigravity", "brain", "2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"
    )
    if not os.path.isdir(art_dir):
        return
    scene = bpy.context.scene
    cam = scene.camera

    # 1. Overview
    scene.render.filepath = os.path.join(art_dir, "ch2_glider_well_overview_blender.png")
    bpy.ops.render.render(write_still=True)

    # 2. Glider front-left 3/4 view matching reference photo
    glider_target = Vector((-6.8, 0.1, 0.95))
    cam.location = Vector((-12.2, 6.8, 2.95))
    cam.rotation_euler = (glider_target - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(art_dir, "ch2_glider_redesign_blender.png")
    bpy.ops.render.render(write_still=True)

    # 3. Snow StoneWellHousing 3/4 view
    well_target = Vector((6.8, 0.0, 0.65))
    cam.location = Vector((14.2, 7.8, 6.4))
    cam.rotation_euler = (well_target - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(art_dir, "ch2_snow_well_housing_blender.png")
    bpy.ops.render.render(write_still=True)

    # Restore overview camera
    cam.location = Vector((0.0, 21.5, 7.2))
    cam.rotation_euler = (Vector((0.0, 0.0, 0.7)) - cam.location).to_track_quat("-Z", "Y").to_euler()


def main():
    clear_scene()
    mats = setup_materials()
    col_glider = ensure_collection("01_Ch2_WoodenGlider")
    col_well = ensure_collection("02_Ch2_SnowStoneWellHousing")

    build_wooden_glider_redesign(mats, col_glider)
    build_snow_themed_stone_well(mats, col_well)
    setup_camera_and_lighting()
    render_previews()

    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[gen_ch2_glider_and_windwell] Saved -> {OUT_BLEND}")


if __name__ == "__main__":
    main()
