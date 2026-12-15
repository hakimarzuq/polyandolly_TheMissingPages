import math
import os
import random
import bpy
import bmesh
from mathutils import Vector

REPO_ROOT = r"f:\unity_ta\polyandolly_TheMissingPages\polyandolly_TheMissingPages"
BLEND_OUT = os.path.join(REPO_ROOT, "Tools", "Blender", "Ch2_SlideSlab_Redesign.blend")
ARTIFACT_DIR = r"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def ensure_collection(name, parent=None):
    col = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(col)
    else:
        parent.children.link(col)
    return col


def make_solid_material(name, hex_srgb, roughness=0.72):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()

    out = nodes.new("ShaderNodeOutputMaterial")
    out.location = (300, 0)
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (0, 0)

    r_s = int(hex_srgb[1:3], 16) / 255.0
    g_s = int(hex_srgb[3:5], 16) / 255.0
    b_s = int(hex_srgb[5:7], 16) / 255.0

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    col = (to_lin(r_s), to_lin(g_s), to_lin(b_s), 1.0)
    bsdf.inputs["Base Color"].default_value = col
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.25
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    mat.diffuse_color = col
    return mat


def create_mesh_obj(name, bm, col, mat):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.normal_update()
    for f in bm.faces:
        f.smooth = False
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def add_faceted_box(bm, x0, x1, y0, y1, z0, z1, nx=4, nz=4, jitter_y=0.04, seed=42):
    """Build a crisp triangulated low-poly slab box with faceted front/back relief."""
    rng = random.Random(seed)
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        v.co.x = x0 if v.co.x < 0 else x1
        v.co.y = y0 if v.co.y < 0 else y1
        v.co.z = z0 if v.co.z < 0 else z1

    # Subdivide front and back faces via grid-like edge bisects so facets look crisp
    # Actually better: construct explicit grid box for clean irregular triangulation!
    bm.clear()

    def build_grid_face(y_val, flip):
        grid = []
        for ix in range(nx + 1):
            tx = ix / nx
            x = x0 + (x1 - x0) * tx
            col_v = []
            for iz in range(nz + 1):
                tz = iz / nz
                z = z0 + (z1 - z0) * tz
                dy = 0.0
                dx = 0.0
                dz = 0.0
                if 0 < ix < nx and 0 < iz < nz:
                    dy = (rng.uniform(-1.0, 1.0) * jitter_y)
                    dx = rng.uniform(-0.08, 0.08)
                    dz = rng.uniform(-0.06, 0.06)
                elif (ix == 0 or ix == nx) and 0 < iz < nz:
                    dy = rng.uniform(-jitter_y * 0.4, jitter_y * 0.4)
                col_v.append(bm.verts.new((x + dx, y_val + dy, z + dz)))
            grid.append(col_v)
        for ix in range(nx):
            for iz in range(nz):
                v00 = grid[ix][iz]
                v10 = grid[ix + 1][iz]
                v11 = grid[ix + 1][iz + 1]
                v01 = grid[ix][iz + 1]
                if rng.random() < 0.5:
                    tris = [(v00, v10, v11), (v00, v11, v01)]
                else:
                    tris = [(v00, v10, v01), (v10, v11, v01)]
                for a, b, c in tris:
                    try:
                        bm.faces.new((a, c, b) if flip else (a, b, c))
                    except ValueError:
                        pass
        return grid

    front = build_grid_face(y0, flip=False)
    back = build_grid_face(y1, flip=True)

    # Stitch outer perimeter: bottom (iz=0), top (iz=nz), left (ix=0), right (ix=nx)
    for ix in range(nx):
        f0, f1 = front[ix][0], front[ix + 1][0]
        b0, b1 = back[ix][0], back[ix + 1][0]
        bm.faces.new((f0, b0, b1, f1))

        ft0, ft1 = front[ix][nz], front[ix + 1][nz]
        bt0, bt1 = back[ix][nz], back[ix + 1][nz]
        bm.faces.new((ft0, ft1, bt1, bt0))

    for iz in range(nz):
        fl0, fl1 = front[0][iz], front[0][iz + 1]
        bl0, bl1 = back[0][iz], back[0][iz + 1]
        bm.faces.new((fl0, fl1, bl1, bl0))

        fr0, fr1 = front[nx][iz], front[nx][iz + 1]
        br0, br1 = back[nx][iz], back[nx][iz + 1]
        bm.faces.new((fr0, br0, br1, fr1))


def build_slideslab_assets():
    clear_scene()
    col_slab = ensure_collection("Ch2_SlideSlab_Redesign")

    mat_indigo = make_solid_material("Mat_Ch2_IndigoCliff", "#483576", roughness=0.78)
    mat_cardboard = make_solid_material("Mat_Ch2_CardboardKraft", "#7B5338", roughness=0.82)
    mat_snow = make_solid_material("Mat_Ch2_SnowWhite", "#ECEEF6", roughness=0.65)
    mat_ice = make_solid_material("Mat_Ch2_IceCyan", "#62ACC7", roughness=0.52)

    # Dimensions matched 1:1 to Adv4_EastFork_SlideSlab (5.2m wide x 4.4m tall x 1.2m deep)
    # Z goes -2.2 .. +2.2 (height 4.4m), X goes -2.6 .. +2.6 (width 5.2m), Y goes -0.6 .. +0.6 (thickness 1.2m)

    # 1. Main Faceted Purple Indigo Slab
    bm_body = bmesh.new()
    add_faceted_box(bm_body, x0=-2.46, x1=2.46, y0=-0.48, y1=0.48, z0=-2.18, z1=1.96, nx=6, nz=6, jitter_y=0.075, seed=101)
    create_mesh_obj("SlideSlab_IndigoBody", bm_body, col_slab, mat_indigo)

    # 2. Brown Cardboard Rim / Edge Frame (slightly wider left/right & recessed backing border)
    bm_rim = bmesh.new()
    # Left cardboard strip, right cardboard strip, bottom cardboard trim
    add_faceted_box(bm_rim, x0=-2.54, x1=-2.43, y0=-0.43, y1=0.43, z0=-2.20, z1=1.94, nx=1, nz=5, jitter_y=0.01, seed=201)
    bm_rim_r = bmesh.new()
    add_faceted_box(bm_rim_r, x0=2.43, x1=2.54, y0=-0.43, y1=0.43, z0=-2.20, z1=1.94, nx=1, nz=5, jitter_y=0.01, seed=202)
    for f in bm_rim_r.faces:
        verts = [bm_rim.verts.new(v.co) for v in f.verts]
        bm_rim.faces.new(verts)
    bm_rim_r.free()
    bmesh.ops.remove_doubles(bm_rim, verts=bm_rim.verts, dist=0.0005)

    bm_rim_b = bmesh.new()
    add_faceted_box(bm_rim_b, x0=-2.54, x1=2.54, y0=-0.44, y1=0.44, z0=-2.20, z1=-2.10, nx=4, nz=1, jitter_y=0.005, seed=203)
    for f in bm_rim_b.faces:
        verts = [bm_rim.verts.new(v.co) for v in f.verts]
        bm_rim.faces.new(verts)
    bm_rim_b.free()
    create_mesh_obj("SlideSlab_CardboardRim", bm_rim, col_slab, mat_cardboard)

    # 3. Top Faceted Snow Cap (flares slightly at shoulders & dips subtly at center X=0 like reference)
    bm_snow = bmesh.new()
    # Build sculpted snow cap via grid with gentle V-dip in middle & soft front/back overhang
    nx_s = 8
    xs = [-2.62, -2.10, -1.35, -0.55, 0.0, 0.65, 1.45, 2.15, 2.62]
    z_tops = [2.04, 2.20, 2.22, 2.14, 2.12, 2.18, 2.21, 2.16, 2.02]
    z_bots = [1.80, 1.72, 1.76, 1.78, 1.74, 1.80, 1.75, 1.72, 1.82]
    y_over = 0.56
    f_top, f_bot, b_top, b_bot = [], [], [], []
    rng_s = random.Random(305)
    for i in range(len(xs)):
        dy_f = -y_over - rng_s.uniform(0.0, 0.05)
        dy_b = y_over + rng_s.uniform(0.0, 0.05)
        f_top.append(bm_snow.verts.new((xs[i], dy_f * 0.92, z_tops[i])))
        f_bot.append(bm_snow.verts.new((xs[i], dy_f, z_bots[i])))
        b_top.append(bm_snow.verts.new((xs[i], dy_b * 0.92, z_tops[i])))
        b_bot.append(bm_snow.verts.new((xs[i], dy_b, z_bots[i])))

    for i in range(len(xs) - 1):
        # Front triangles
        bm_snow.faces.new((f_bot[i], f_bot[i + 1], f_top[i + 1]))
        bm_snow.faces.new((f_bot[i], f_top[i + 1], f_top[i]))
        # Back triangles
        bm_snow.faces.new((b_bot[i], b_top[i + 1], b_bot[i + 1]))
        bm_snow.faces.new((b_bot[i], b_top[i], b_top[i + 1]))
        # Top crest
        bm_snow.faces.new((f_top[i], f_top[i + 1], b_top[i + 1], b_top[i]))
        # Bottom overhang
        bm_snow.faces.new((f_bot[i], b_bot[i], b_bot[i + 1], f_bot[i + 1]))
    # Side caps
    bm_snow.faces.new((f_bot[0], f_top[0], b_top[0], b_bot[0]))
    bm_snow.faces.new((f_bot[-1], b_bot[-1], b_top[-1], f_top[-1]))

    # Add 4-5 crisp hanging icicles emerging cleanly from under the snow cap overhang
    icicle_specs = [
        (-2.22, 1.77, 0.24, 0.42),
        (-1.86, 1.75, 0.34, 0.66),
        (-1.46, 1.77, 0.22, 0.35),
        (1.68,  1.75, 0.36, 0.76),
        (2.14,  1.77, 0.24, 0.42),
    ]
    for cx, tz, w, drop in icicle_specs:
        hw = w * 0.5
        for side_sign in (-1.0, 1.0):
            y_outer = side_sign * 0.57
            y_inner = side_sign * 0.48
            y_tip = side_sign * 0.56
            v_l = bm_snow.verts.new((cx - hw, y_outer, tz + 0.04))
            v_r = bm_snow.verts.new((cx + hw, y_outer, tz + 0.04))
            v_il = bm_snow.verts.new((cx - hw * 0.6, y_inner, tz + 0.04))
            v_ir = bm_snow.verts.new((cx + hw * 0.6, y_inner, tz + 0.04))
            v_tip = bm_snow.verts.new((cx + 0.02, y_tip, tz - drop))
            if side_sign < 0:
                bm_snow.faces.new((v_l, v_tip, v_r))
                bm_snow.faces.new((v_l, v_il, v_tip))
                bm_snow.faces.new((v_r, v_tip, v_ir))
                bm_snow.faces.new((v_il, v_ir, v_tip))
            else:
                bm_snow.faces.new((v_l, v_r, v_tip))
                bm_snow.faces.new((v_l, v_tip, v_il))
                bm_snow.faces.new((v_r, v_ir, v_tip))
                bm_snow.faces.new((v_il, v_tip, v_ir))

    create_mesh_obj("SlideSlab_SnowCap", bm_snow, col_slab, mat_snow)

    # 4. Middle Faceted Cyan Ice Band (Z ~ -0.78 .. -0.08)
    bm_ice = bmesh.new()
    add_faceted_box(bm_ice, x0=-2.50, x1=2.50, y0=-0.56, y1=0.56, z0=-0.78, z1=-0.06, nx=7, nz=2, jitter_y=0.085, seed=404)
    create_mesh_obj("SlideSlab_IceCyanBand", bm_ice, col_slab, mat_ice)

    # 5. Two Snow Tufts Sitting on Top of Middle Cyan Ice Band (Z ~ -0.06 .. +0.26)
    bm_tuft = bmesh.new()
    tuft_ranges = [
        ([-2.46, -1.85, -1.15, -0.55, -0.14], [0.06, 0.25, 0.15, 0.08, -0.01]),
        ([0.92,  1.45,  2.05,  2.46],         [0.02, 0.17, 0.15, 0.05]),
    ]
    for xs_t, zs_t in tuft_ranges:
        for side_sign in (-1.0, 1.0):
            y_out = side_sign * 0.61
            y_in = side_sign * 0.44
            vt_f, vb_f, vt_b = [], [], []
            for tx, tz in zip(xs_t, zs_t):
                vt_f.append(bm_tuft.verts.new((tx, y_out * 0.90, tz)))
                vb_f.append(bm_tuft.verts.new((tx, y_out, -0.07)))
                vt_b.append(bm_tuft.verts.new((tx, y_in, tz * 0.6)))
            for k in range(len(xs_t) - 1):
                if side_sign < 0:
                    bm_tuft.faces.new((vb_f[k], vb_f[k + 1], vt_f[k + 1]))
                    bm_tuft.faces.new((vb_f[k], vt_f[k + 1], vt_f[k]))
                    bm_tuft.faces.new((vt_f[k], vt_f[k + 1], vt_b[k + 1], vt_b[k]))
                else:
                    bm_tuft.faces.new((vb_f[k], vt_f[k + 1], vb_f[k + 1]))
                    bm_tuft.faces.new((vb_f[k], vt_f[k], vt_f[k + 1]))
                    bm_tuft.faces.new((vt_f[k], vt_b[k], vt_b[k + 1], vt_f[k + 1]))
    create_mesh_obj("SlideSlab_MidSnowTufts", bm_tuft, col_slab, mat_snow)

    # 6. Two Lower Side Folded Bracket Tabs (Purple front tabs + thin cardboard edge rim)
    bm_tabs_purple = bmesh.new()
    bm_tabs_rim = bmesh.new()
    for sx in (-1.0, 1.0):
        tx0 = sx * 2.46
        tx1 = sx * 2.84
        xa, xb = min(tx0, tx1), max(tx0, tx1)
        bm_p = bmesh.new()
        add_faceted_box(bm_p, x0=xa, x1=xb, y0=-0.42, y1=0.42, z0=-1.36, z1=-1.04, nx=1, nz=1, jitter_y=0.01, seed=505)
        for f in bm_p.faces:
            verts = [bm_tabs_purple.verts.new(v.co) for v in f.verts]
            bm_tabs_purple.faces.new(verts)
        bm_p.free()

        # Thin brown cardboard backing rim slightly taller/wider around bracket tab
        bx0 = sx * 2.48
        bx1 = sx * 2.87
        ba, bb = min(bx0, bx1), max(bx0, bx1)
        bm_r = bmesh.new()
        add_faceted_box(bm_r, x0=ba, x1=bb, y0=-0.36, y1=0.36, z0=-1.39, z1=-1.01, nx=1, nz=1, jitter_y=0.005, seed=506)
        for f in bm_r.faces:
            verts = [bm_tabs_rim.verts.new(v.co) for v in f.verts]
            bm_tabs_rim.faces.new(verts)
        bm_r.free()

    bmesh.ops.remove_doubles(bm_tabs_purple, verts=bm_tabs_purple.verts, dist=0.0005)
    bmesh.ops.remove_doubles(bm_tabs_rim, verts=bm_tabs_rim.verts, dist=0.0005)
    create_mesh_obj("SlideSlab_SideBrackets", bm_tabs_purple, col_slab, mat_indigo)
    create_mesh_obj("SlideSlab_SideBrackets_Rim", bm_tabs_rim, col_slab, mat_cardboard)

    # Lighting + World for clean render preview
    world = bpy.data.worlds.new("PreviewWorld")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.14, 0.16, 0.22, 1.0)
        bg.inputs["Strength"].default_value = 0.8

    sun_data = bpy.data.lights.new("KeySun", type="SUN")
    sun_data.energy = 2.8
    sun_obj = bpy.data.objects.new("KeySun", sun_data)
    bpy.context.scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(48), math.radians(15), math.radians(-35))

    fill_data = bpy.data.lights.new("FillSun", type="SUN")
    fill_data.energy = 1.1
    fill_obj = bpy.data.objects.new("FillSun", fill_data)
    bpy.context.scene.collection.objects.link(fill_obj)
    fill_obj.rotation_euler = (math.radians(-35), math.radians(10), math.radians(145))

    # Set Material Preview mode in all 3D Viewports per blender-approval-gate.md
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"

    # Save .blend before rendering
    os.makedirs(os.path.dirname(BLEND_OUT), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
    print("Saved .blend:", BLEND_OUT)

    # Render Front & 3/4 Previews
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 900

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_obj = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    def look_at(obj, loc, target):
        obj.location = Vector(loc)
        direction = Vector(target) - obj.location
        obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

    # 1) Front view
    look_at(cam_obj, (0.0, -9.2, 0.15), (0.0, 0.0, 0.0))
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "ch2_slideslab_redesign_front_blender.png")
    bpy.ops.render.render(write_still=True)

    # 2) 3/4 view showing side brackets, cardboard rim, faceted relief
    look_at(cam_obj, (6.2, -7.8, 2.2), (0.0, 0.0, 0.0))
    scene.render.filepath = os.path.join(ARTIFACT_DIR, "ch2_slideslab_redesign_3q_blender.png")
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build_slideslab_assets()
