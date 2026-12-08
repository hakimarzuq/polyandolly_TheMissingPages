import math
import os
import random
import bpy
import bmesh
from mathutils import Vector

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FBX_PATH = os.path.join(PROJECT_ROOT, "Assets", "Assets", "Models", "Chapter4", "Pond_Kolam_Parts.fbx")
BLEND_PATH = os.path.join(PROJECT_ROOT, "Tools", "Blender", "Pond_Kolam_Parts.blend")
TEX_WELL_DIR = os.path.join(PROJECT_ROOT, "Assets", "Assets", "Textures", "Chapter4", "Well")


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def load_or_fallback_textures():
    def load_img(path):
        if os.path.exists(path):
            return bpy.data.images.load(path, check_existing=True)
        return None

    return {
        "stone": load_img(os.path.join(TEX_WELL_DIR, "Tex_Well_StoneGrain.png")),
        "wood": load_img(os.path.join(TEX_WELL_DIR, "Tex_Well_WoodGrain.png")),
        "rope": load_img(os.path.join(TEX_WELL_DIR, "Tex_Well_Rope.png")),
        "water": load_img(os.path.join(TEX_WELL_DIR, "Tex_Well_Water.png")),
        "earth": load_img(os.path.join(TEX_WELL_DIR, "Tex_Well_Earth.png")),
    }


def make_material(
    name,
    base_color,
    roughness=0.75,
    metallic=0.0,
    tex_image=None,
    tex_tint=None,
    tex_scale=(1.0, 1.0),
    alpha=1.0,
    transmission=0.0,
    ior=1.45,
):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()

    out = nodes.new("ShaderNodeOutputMaterial")
    out.location = (420, 0)
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (120, 0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = alpha
    if "Transmission Weight" in bsdf.inputs and transmission > 0.0:
        bsdf.inputs["Transmission Weight"].default_value = transmission
    if "IOR" in bsdf.inputs:
        bsdf.inputs["IOR"].default_value = ior
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    if alpha < 0.99:
        if hasattr(mat, "blend_method"):
            mat.blend_method = 'BLEND'
        if hasattr(mat, "surface_render_method"):
            mat.surface_render_method = 'BLENDED'

    if tex_image is not None:
        tex_coord = nodes.new("ShaderNodeTexCoord")
        tex_coord.location = (-520, 0)
        mapping = nodes.new("ShaderNodeMapping")
        mapping.location = (-340, 0)
        mapping.inputs["Scale"].default_value = (tex_scale[0], tex_scale[1], 1.0)
        tex = nodes.new("ShaderNodeTexImage")
        tex.location = (-140, 0)
        tex.image = tex_image
        links.new(tex_coord.outputs["UV"], mapping.inputs["Vector"])
        links.new(mapping.outputs["Vector"], tex.inputs["Vector"])

        if tex_tint is not None:
            mix = nodes.new("ShaderNodeMix")
            mix.data_type = 'RGBA'
            mix.blend_type = 'MULTIPLY'
            mix.location = (-10, 0)
            mix.inputs["Factor"].default_value = 1.0
            mix.inputs["B"].default_value = (tex_tint[0], tex_tint[1], tex_tint[2], 1.0)
            links.new(tex.outputs["Color"], mix.inputs["A"])
            links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
        else:
            links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = (base_color[0], base_color[1], base_color[2], 1.0)

    return mat


def create_materials(textures):
    return {
        "grass": make_material("Mat_Pond_Grass", (0.28, 0.70, 0.30), roughness=0.88),
        "earth": make_material("Mat_Pond_Earth", (0.27, 0.19, 0.12), roughness=0.92, tex_image=textures["earth"], tex_tint=(0.78, 0.70, 0.62), tex_scale=(3.0, 3.0)),
        "mud_deep": make_material("Mat_Pond_MudDeep", (0.20, 0.14, 0.09), roughness=0.95, tex_image=textures["earth"], tex_tint=(0.60, 0.54, 0.48), tex_scale=(3.5, 3.5)),
        "concrete": make_material("Mat_Pond_Concrete", (0.64, 0.65, 0.67), roughness=0.82, tex_image=textures["stone"], tex_tint=(0.86, 0.87, 0.90), tex_scale=(2.2, 2.2)),
        "concrete_curb": make_material("Mat_Pond_ConcreteCurb", (0.53, 0.54, 0.56), roughness=0.85),
        "water": make_material(
            "Mat_Pond_Water",
            (0.14, 0.68, 0.88),
            roughness=0.05,
            tex_image=textures["water"],
            tex_tint=(0.72, 0.95, 1.0),
            tex_scale=(2.6, 2.6),
            alpha=0.64,
            transmission=0.58,
            ior=1.333,
        ),
        "stone_warm": make_material("Mat_Pond_StoneWarm", (0.52, 0.47, 0.41), roughness=0.85, tex_image=textures["stone"], tex_tint=(0.86, 0.80, 0.74)),
        "stone_cool": make_material("Mat_Pond_StoneCool", (0.40, 0.42, 0.45), roughness=0.85, tex_image=textures["stone"], tex_tint=(0.72, 0.75, 0.79)),
        "stone_rim": make_material("Mat_Pond_StoneRim", (0.56, 0.52, 0.46), roughness=0.84, tex_image=textures["stone"], tex_tint=(0.90, 0.86, 0.80)),
        "wood_warm": make_material("Mat_Pond_WoodWarm", (0.50, 0.33, 0.18), roughness=0.72, tex_image=textures["wood"], tex_tint=(0.88, 0.78, 0.68)),
        "wood_dark": make_material("Mat_Pond_WoodDark", (0.31, 0.20, 0.11), roughness=0.78, tex_image=textures["wood"], tex_tint=(0.64, 0.55, 0.47)),
        "deck_wood": make_material("Mat_Pond_DeckWood", (0.64, 0.42, 0.22), roughness=0.74),
        "deck_plank_alt": make_material("Mat_Pond_DeckPlankAlt", (0.54, 0.34, 0.17), roughness=0.76),
        "deck_trim": make_material("Mat_Pond_DeckTrim", (0.35, 0.21, 0.12), roughness=0.78),
        "marker_yellow": make_material("Mat_Pond_MarkerYellow", (0.98, 0.80, 0.16), roughness=0.45),
        "fish_orange": make_material("Mat_Pond_FishOrange", (0.96, 0.38, 0.12), roughness=0.48),
        "fish_gold": make_material("Mat_Pond_FishGold", (0.98, 0.76, 0.15), roughness=0.45),
        "fish_cyan": make_material("Mat_Pond_FishCyan", (0.14, 0.72, 0.84), roughness=0.45),
        "fish_white": make_material("Mat_Pond_FishWhite", (0.96, 0.96, 0.94), roughness=0.52),
        "fish_eye": make_material("Mat_Pond_FishEye", (0.06, 0.07, 0.09), roughness=0.35),
        # Cardboard Papercraft Jump Pump Palette (matching attached photo)
        "pump_blue": make_material("Mat_Pond_PumpBlue", (0.20, 0.48, 0.79), roughness=0.72),
        "pump_cyan": make_material("Mat_Pond_PumpCyan", (0.17, 0.70, 0.85), roughness=0.68),
        "pump_light": make_material("Mat_Pond_PumpLight", (0.56, 0.79, 0.96), roughness=0.70),
        "pump_cardboard": make_material("Mat_Pond_Cardboard", (0.64, 0.49, 0.33), roughness=0.88),
        "pump_arrow": make_material("Mat_Pond_PumpArrow", (0.94, 0.73, 0.60), roughness=0.65),
        "pump_hose": make_material("Mat_Pond_Hose", (0.12, 0.42, 0.60), roughness=0.52),
    }


def ensure_collection(name, parent_col=None):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        if parent_col is None:
            bpy.context.scene.collection.children.link(col)
        else:
            parent_col.children.link(col)
    return col


def link_obj(obj, parent=None, target_collection=None):
    col = target_collection if target_collection is not None else bpy.context.scene.collection
    col.objects.link(obj)
    if parent is not None:
        obj.parent = parent
    return obj


def finalize_bmesh_to_object(bm, name, mat_or_mats, parent=None, location=(0, 0, 0), rotation=(0, 0, 0), smooth=False, collection=None):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    uv_layer = mesh.uv_layers.new(name="UVMap")
    verts = mesh.vertices
    for poly in mesh.polygons:
        n = poly.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop_idx in poly.loop_indices:
            v = verts[mesh.loops[loop_idx].vertex_index].co
            if az >= ax and az >= ay:
                uv_layer.data[loop_idx].uv = (v.x * 0.35 + 0.5, v.y * 0.35 + 0.5)
            elif ax >= ay and ax >= az:
                uv_layer.data[loop_idx].uv = (v.y * 0.35 + 0.5, v.z * 0.35 + 0.5)
            else:
                uv_layer.data[loop_idx].uv = (v.x * 0.35 + 0.5, v.z * 0.35 + 0.5)

    if smooth:
        for poly in mesh.polygons:
            poly.use_smooth = True

    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = rotation
    if isinstance(mat_or_mats, (list, tuple)):
        for m in mat_or_mats:
            obj.data.materials.append(m)
    elif mat_or_mats is not None:
        obj.data.materials.append(mat_or_mats)
    return link_obj(obj, parent, collection)


def make_beveled_cobble_bmesh(size_x, size_y, size_z, rng, subdiv=2, wobble=0.075):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=max(1, subdiv), radius=1.0)
    px_phase = rng.uniform(0.0, 6.28)
    py_phase = rng.uniform(0.0, 6.28)
    pz_phase = rng.uniform(0.0, 6.28)
    for v in bm.verts:
        d = v.co.normalized()
        p = 3.6
        denom = (abs(d.x) ** p + abs(d.y) ** p + abs(d.z) ** p) ** (1.0 / p)
        s = d / max(1e-5, denom)
        s.z = max(-0.88, min(0.88, s.z))
        crag = (
            math.sin(s.x * 3.1 + px_phase) * 0.50
            + math.cos(s.y * 3.5 + py_phase) * 0.35
            + math.sin(s.z * 4.2 + pz_phase) * 0.25
        ) * wobble
        scale_r = 1.0 + crag
        v.co = Vector((
            s.x * size_x * 0.5 * scale_r,
            s.y * size_y * 0.5 * scale_r,
            s.z * size_z * 0.5 * (1.0 + crag * 0.45),
        ))
    return bm


def make_beveled_plank_bmesh(sx, sy, sz, bevel_amt=0.015):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= sx
        v.co.y *= sy
        v.co.z *= sz
    if bevel_amt > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel_amt, segments=1, affect='EDGES')
    return bm


def make_cylinder_z0_bmesh(r_bot, r_top, height, segs=24, cap=True):
    """Cylinder spanning strictly z = [0 .. height]."""
    bm = bmesh.new()
    bot_ring = [bm.verts.new((math.cos(2.0 * math.pi * i / segs) * r_bot, math.sin(2.0 * math.pi * i / segs) * r_bot, 0.0)) for i in range(segs)]
    top_ring = [bm.verts.new((math.cos(2.0 * math.pi * i / segs) * r_top, math.sin(2.0 * math.pi * i / segs) * r_top, height)) for i in range(segs)]
    for i in range(segs):
        ni = (i + 1) % segs
        bm.faces.new((bot_ring[i], bot_ring[ni], top_ring[ni], top_ring[i]))
    if cap:
        bm.faces.new(list(reversed(bot_ring)))
        bm.faces.new(top_ring)
    return bm


def make_tube_along_points_bmesh(points, radii, segs=12):
    """Build closed-cap smooth hose/water-jet mesh swept cleanly along 3D curve points."""
    bm = bmesh.new()
    rings = []
    n = len(points)
    prev_up = Vector((0.0, 0.0, 1.0))

    for idx in range(n):
        p = points[idx]
        if idx == 0:
            tan = (points[1] - points[0]).normalized()
        elif idx == n - 1:
            tan = (points[n - 1] - points[n - 2]).normalized()
        else:
            tan = (points[idx + 1] - points[idx - 1]).normalized()

        # Gram-Schmidt parallel transport frame
        normal = prev_up - tan * prev_up.dot(tan)
        if normal.length < 1e-4:
            fallback = Vector((0.0, 1.0, 0.0)) if abs(tan.y) < 0.9 else Vector((1.0, 0.0, 0.0))
            normal = fallback - tan * fallback.dot(tan)
        normal.normalize()
        binorm = tan.cross(normal).normalized()
        prev_up = normal

        r = radii[idx]
        ring = []
        for s in range(segs):
            ang = 2.0 * math.pi * s / segs
            offset = (normal * math.cos(ang) + binorm * math.sin(ang)) * r
            ring.append(bm.verts.new(p + offset))
        rings.append(ring)

    for i in range(n - 1):
        r0 = rings[i]
        r1 = rings[i + 1]
        for s in range(segs):
            ns = (s + 1) % segs
            bm.faces.new((r0[s], r0[ns], r1[ns], r1[s]))

    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    return bm


def signed_area_2d(pts):
    area = 0.0
    for i in range(len(pts)):
        x1, y1 = pts[i]
        x2, y2 = pts[(i + 1) % len(pts)]
        area += x1 * y2 - x2 * y1
    return 0.5 * area


def ensure_ccw(pts):
    return list(pts) if signed_area_2d(pts) > 0 else list(reversed(pts))


def line_intersection_2d(p1, p2, p3, p4):
    x1, y1 = p1; x2, y2 = p2
    x3, y3 = p3; x4, y4 = p4
    denom = (x1 - x2) * (y3 - y4) - (y1 - y2) * (x3 - x4)
    if abs(denom) < 1e-7:
        return ((x2 + x3) * 0.5, (y2 + y3) * 0.5)
    t = ((x1 - x3) * (y3 - y4) - (y1 - y3) * (x3 - x4)) / denom
    return (x1 + t * (x2 - x1), y1 + t * (y2 - y1))


def inset_triangle_2d(tri_ccw, dist):
    cx = sum(p[0] for p in tri_ccw) / 3.0
    cy = sum(p[1] for p in tri_ccw) / 3.0

    inradius_approx = 1e9
    offset_lines = []
    for i in range(3):
        ax, ay = tri_ccw[i]
        bx, by = tri_ccw[(i + 1) % 3]
        ex, ey = bx - ax, by - ay
        elen = math.hypot(ex, ey)
        nx, ny = -ey / elen, ex / elen
        d_c = (cx - ax) * nx + (cy - ay) * ny
        inradius_approx = min(inradius_approx, d_c)
        offset_lines.append(((ax + nx * dist, ay + ny * dist), (bx + nx * dist, by + ny * dist)))

    if dist >= inradius_approx * 0.94:
        scale = max(0.05, 1.0 - dist / max(0.1, inradius_approx))
        return [(cx + (px - cx) * scale, cy + (py - cy) * scale) for px, py in tri_ccw]

    res = []
    for i in range(3):
        l_prev = offset_lines[(i - 1) % 3]
        l_curr = offset_lines[i]
        res.append(line_intersection_2d(l_prev[0], l_prev[1], l_curr[0], l_curr[1]))
    return res


def sample_triangle_perimeter(tri_ccw, segs_per_edge=14):
    pts = []
    for i in range(3):
        p0 = tri_ccw[i]
        p1 = tri_ccw[(i + 1) % 3]
        for s in range(segs_per_edge):
            t = s / float(segs_per_edge)
            pts.append((p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t))
    return pts


def map_perimeter_to_rect(tri_pts, tri_centroid, half_x, half_y):
    cx, cy = tri_centroid
    rect_pts = []
    for px, py in tri_pts:
        dx, dy = px - cx, py - cy
        tx = abs(dx) / max(1e-5, half_x)
        ty = abs(dy) / max(1e-5, half_y)
        denom = max(tx, ty, 1e-5)
        rect_pts.append((dx / denom, dy / denom))
    return rect_pts


def clip_polygon_halfplane_2d(poly, a, b):
    """Clip 2D polygon to left side (cross >= 0) of directed segment a -> b."""
    if not poly:
        return []
    ax, ay = a
    bx, by = b
    ex, ey = bx - ax, by - ay

    def inside(pt):
        return (ex * (pt[1] - ay) - ey * (pt[0] - ax)) >= -1e-7

    def intersect(p1, p2):
        x1, y1 = p1
        x2, y2 = p2
        dx, dy = x2 - x1, y2 - y1
        denom = ex * dy - ey * dx
        if abs(denom) < 1e-9:
            return p1
        t = (ey * (x1 - ax) - ex * (y1 - ay)) / denom
        t = max(0.0, min(1.0, t))
        return (x1 + dx * t, y1 + dy * t)

    out = []
    n = len(poly)
    for i in range(n):
        cur = poly[i]
        nxt = poly[(i + 1) % n]
        cur_in = inside(cur)
        nxt_in = inside(nxt)
        if cur_in and nxt_in:
            out.append(nxt)
        elif cur_in and not nxt_in:
            out.append(intersect(cur, nxt))
        elif not cur_in and nxt_in:
            out.append(intersect(cur, nxt))
            out.append(nxt)
    return out


def clip_polygon_convex_2d(poly, convex_ccw):
    res = list(poly)
    n = len(convex_ccw)
    for i in range(n):
        res = clip_polygon_halfplane_2d(res, convex_ccw[i], convex_ccw[(i + 1) % n])
        if not res:
            return []
    return res


def dedupe_poly_2d(poly, eps=1e-4):
    cleaned = []
    for pt in poly:
        if not cleaned or math.hypot(pt[0] - cleaned[-1][0], pt[1] - cleaned[-1][1]) > eps:
            cleaned.append(pt)
    if len(cleaned) >= 2 and math.hypot(cleaned[0][0] - cleaned[-1][0], cleaned[0][1] - cleaned[-1][1]) <= eps:
        cleaned.pop()
    return cleaned


def add_extruded_poly_to_bmesh(bm, poly_2d, z_bot, z_top, mat_idx, u_dir=(1.0, 0.0), v_dir=(0.0, 1.0), uv_layer=None):
    poly = dedupe_poly_2d(poly_2d)
    if len(poly) < 3:
        return
    if signed_area_2d(poly) < 0:
        poly.reverse()

    bot_verts = [bm.verts.new((px, py, z_bot)) for px, py in poly]
    top_verts = [bm.verts.new((px, py, z_top)) for px, py in poly]
    n = len(poly)

    try:
        f_top = bm.faces.new(top_verts)
        f_top.material_index = mat_idx
        f_bot = bm.faces.new(list(reversed(bot_verts)))
        f_bot.material_index = mat_idx
        for i in range(n):
            ni = (i + 1) % n
            f_side = bm.faces.new((bot_verts[i], bot_verts[ni], top_verts[ni], top_verts[i]))
            f_side.material_index = mat_idx
    except ValueError:
        return


def build_hollow_triangle_wooden_deck_bmesh(tri_ccw):
    """
    Build a hollow triangular wooden boardwalk around the pond (outer triangle minus inner pond cutout):
      - Dark wood sub-deck support skirt & mitered inner/outer rim frames (mat 1 = wood_dark)
      - Evenly spaced transverse wooden planks across each of the 3 mitered edge quads (mat 0 = wood_warm, subtle accent = mat 1)
    """
    bm = bmesh.new()

    rail_in_a = inset_triangle_2d(tri_ccw, -0.34)
    plank_in = inset_triangle_2d(tri_ccw, -0.46)
    plank_out = inset_triangle_2d(tri_ccw, -1.50)
    rail_out_b = inset_triangle_2d(tri_ccw, -1.62)

    for e_idx in range(3):
        ne = (e_idx + 1) % 3

        # 1. Sub-deck foundation skirt sealing cleanly onto ground/collar (z = -0.025 .. 0.025)
        sub_quad = [rail_in_a[e_idx], rail_out_b[e_idx], rail_out_b[ne], rail_in_a[ne]]
        add_extruded_poly_to_bmesh(bm, sub_quad, -0.025, 0.025, mat_idx=1)

        # 2. Inner dark mitered border rail (z = 0.020 .. 0.110)
        inner_rail_quad = [rail_in_a[e_idx], plank_in[e_idx], plank_in[ne], rail_in_a[ne]]
        add_extruded_poly_to_bmesh(bm, inner_rail_quad, 0.020, 0.110, mat_idx=1)

        # 3. Outer dark mitered border rail (z = 0.020 .. 0.114)
        outer_rail_quad = [plank_out[e_idx], rail_out_b[e_idx], rail_out_b[ne], plank_out[ne]]
        add_extruded_poly_to_bmesh(bm, outer_rail_quad, 0.020, 0.114, mat_idx=1)

        # 4. Walkable boardwalk planks cleanly clipped inside mitered plank quad [plank_in[e], plank_out[e], plank_out[ne], plank_in[ne]]
        miter_quad = [plank_in[e_idx], plank_out[e_idx], plank_out[ne], plank_in[ne]]
        pa = Vector(plank_in[e_idx])
        pb = Vector(plank_in[ne])
        edge_vec = pb - pa
        tangent = edge_vec.normalized()
        outward = Vector((tangent.y, -tangent.x))

        # Project all 4 vertices onto tangent axis so acute outer corners are covered end-to-end!
        projs = [Vector(pt).dot(tangent) for pt in miter_quad]
        s_min = min(projs) - 0.05
        s_max = max(projs) + 0.05
        u_vals = [Vector(pt).dot(outward) for pt in miter_quad]
        u_min = min(u_vals) - 0.10
        u_max = max(u_vals) + 0.10

        pitch = 0.34
        gap = 0.026
        plank_w = pitch - gap
        s_cur = s_min
        p_idx = 0
        while s_cur < s_max:
            s0 = s_cur + gap * 0.5
            s1 = s0 + plank_w
            rect_pts = [
                tuple(tangent * s0 + outward * u_min),
                tuple(tangent * s0 + outward * u_max),
                tuple(tangent * s1 + outward * u_max),
                tuple(tangent * s1 + outward * u_min),
            ]
            clipped = clip_polygon_convex_2d(rect_pts, miter_quad)
            if len(clipped) >= 3 and abs(signed_area_2d(clipped)) > 0.008:
                # Subtle organic plank height variation (z = 0.086 .. 0.094) for stylized hand-built charm
                top_z = 0.088 + (0.004 if p_idx % 2 == 0 else -0.002)
                mat_i = 0 if p_idx % 3 != 1 else 2
                add_extruded_poly_to_bmesh(bm, clipped, 0.024, top_z, mat_idx=mat_i)
            s_cur += pitch
            p_idx += 1

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bm.edges:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.008, segments=1, affect='EDGES', clamp_overlap=True)
    return bm


def build_papercraft_fish(name, body_mat, fin_mat, eye_mat, parent, col, scale=1.0):
    """
    Origami/papercraft koi facing -X in Blender so Unity's FBX X-mirror converts snout strictly to +X forward!
    """
    fish_root = bpy.data.objects.new(name, None)
    fish_root.scale = (scale, scale, scale)
    link_obj(fish_root, parent, col)

    # 1. Diamond Origami Body (snout at x = -0.32, tail peduncle at x = +0.31)
    bm = bmesh.new()
    slices = [
        (-0.32, 0.004, 0.012, -0.008),  # Snout tip (-X in Blender -> +X forward in Unity!)
        (-0.20, 0.070, 0.088, -0.058),  # Head
        (-0.03, 0.095, 0.118, -0.078),  # Wide mid-body
        ( 0.16, 0.055, 0.072, -0.048),  # Tapered rear
        ( 0.31, 0.010, 0.022, -0.018),  # Tail peduncle
    ]
    rings = []
    for sx, wy, tz, bz in slices:
        v_top = bm.verts.new((sx, 0.0, tz))
        v_r = bm.verts.new((sx, -wy, 0.008))
        v_bot = bm.verts.new((sx, 0.0, bz))
        v_l = bm.verts.new((sx, wy, 0.008))
        rings.append((v_top, v_r, v_bot, v_l))

    for i in range(len(rings) - 1):
        r0 = rings[i]
        r1 = rings[i + 1]
        for k in range(4):
            nk = (k + 1) % 4
            bm.faces.new((r0[k], r0[nk], r1[nk], r1[k]))
    bm.faces.new((rings[0][0], rings[0][3], rings[0][2], rings[0][1]))
    bm.faces.new((rings[-1][0], rings[-1][1], rings[-1][2], rings[-1][3]))
    finalize_bmesh_to_object(bm, name + "_Body", body_mat, parent=fish_root, smooth=False, collection=col)

    # 2. Folded Paper Tail Fin (+X rear) + Dorsal Crest + Pectoral Wings
    bm_fin = bmesh.new()
    t_base_u = bm_fin.verts.new((0.29, -0.008, 0.025))
    t_base_d = bm_fin.verts.new((0.29, 0.008, -0.020))
    t_tip_u = bm_fin.verts.new((0.49, -0.015, 0.135))
    t_mid = bm_fin.verts.new((0.41, 0.0, 0.004))
    t_tip_d = bm_fin.verts.new((0.48, 0.015, -0.115))
    tail_front = [t_base_u, t_tip_u, t_mid, t_tip_d, t_base_d]
    tail_back = [bm_fin.verts.new((v.co.x, v.co.y + 0.014, v.co.z)) for v in tail_front]
    bm_fin.faces.new(tail_front)
    bm_fin.faces.new(list(reversed(tail_back)))
    for i in range(len(tail_front)):
        ni = (i + 1) % len(tail_front)
        bm_fin.faces.new((tail_front[i], tail_back[i], tail_back[ni], tail_front[ni]))

    d_pts = [
        (-0.08, -0.006, 0.100),
        ( 0.04, -0.006, 0.185),
        ( 0.17, -0.006, 0.140),
        ( 0.15, -0.006, 0.068),
    ]
    df = [bm_fin.verts.new(p) for p in d_pts]
    db = [bm_fin.verts.new((p[0], p[1] + 0.012, p[2])) for p in d_pts]
    bm_fin.faces.new(df)
    bm_fin.faces.new(list(reversed(db)))
    for i in range(4):
        ni = (i + 1) % 4
        bm_fin.faces.new((df[i], db[i], db[ni], df[ni]))

    for side in (-1.0, 1.0):
        pf_pts = [
            (-0.09, side * 0.080, -0.005),
            ( 0.02, side * 0.175, -0.028),
            ( 0.08, side * 0.125, -0.042),
            ( 0.02, side * 0.070, -0.025),
        ]
        pf_top = [bm_fin.verts.new(p) for p in pf_pts]
        pf_bot = [bm_fin.verts.new((p[0], p[1], p[2] - 0.010)) for p in pf_pts]
        bm_fin.faces.new(pf_top)
        bm_fin.faces.new(list(reversed(pf_bot)))
        for i in range(4):
            ni = (i + 1) % 4
            bm_fin.faces.new((pf_top[i], pf_bot[i], pf_bot[ni], pf_top[ni]))

    finalize_bmesh_to_object(bm_fin, name + "_Fins", fin_mat, parent=fish_root, smooth=False, collection=col)

    for side in (-1.0, 1.0):
        bm_eye = bmesh.new()
        bmesh.ops.create_icosphere(bm_eye, subdivisions=1, radius=0.018)
        finalize_bmesh_to_object(
            bm_eye,
            name + ("_EyeL" if side > 0 else "_EyeR"),
            eye_mat,
            parent=fish_root,
            location=(-0.21, side * 0.056, 0.032),
            smooth=False,
            collection=col,
        )

    return fish_root


def build_cardboard_pump(prefix, pump_pos_2d, rim_entry_2d, mats, parent, col):
    """
    Build one papercraft/cardboard stomp water pump matching user's reference photo:
      - Origin at ground (pump_pos_2d.x, pump_pos_2d.y, 0.0), local +X aimed at rim_entry_2d
      - Children:
          <prefix>_Body (cardboard bottom flange, blue drum, striped top rim, eyelets, hex bolts, arrow strip, bottom stitched hose flap)
          <prefix>_Bellows (fluted 12-pleat accordion shaft with origin at z=0.52m so Z-scale squishes cleanly!)
          <prefix>_TopCap (stepped turquoise/blue scalloped jump pad drum at z=0.94..1.10m, comfortable single-jump height for both Poly & Olly!)
          <prefix>_Hose (curved corrugated blue-teal pipe from bottom flap over stone embankment lip into pond)
          <prefix>_WaterJet (translucent liquid stream arching out of hose nozzle down onto concrete pond floor)
    """
    delta = rim_entry_2d - pump_pos_2d
    dist_to_rim = delta.length
    yaw = math.atan2(delta.y, delta.x)

    pump_root = bpy.data.objects.new(prefix, None)
    pump_root.location = (pump_pos_2d.x, pump_pos_2d.y, 0.0)
    pump_root.rotation_euler = (0.0, 0.0, yaw)
    link_obj(pump_root, parent, col)

    # ------------------------------------------------------------------
    # 1. Stationary Pump Body (Barrel + Trim + Bolts + Arrow + Stitched Port)
    # ------------------------------------------------------------------
    body_root = bpy.data.objects.new(prefix + "_Body", None)
    link_obj(body_root, pump_root, col)

    bm_bot_rim = make_cylinder_z0_bmesh(0.66, 0.66, 0.04, segs=32)
    finalize_bmesh_to_object(bm_bot_rim, prefix + "_BotCardboardRim", mats["pump_cardboard"], parent=body_root, smooth=True, collection=col)

    bm_drum = make_cylinder_z0_bmesh(0.62, 0.62, 0.46, segs=32)
    finalize_bmesh_to_object(bm_drum, prefix + "_DrumWall", mats["pump_blue"], parent=body_root, location=(0, 0, 0.03), smooth=True, collection=col)

    # Top striped annular collar around accordion opening
    bm_collar = bmesh.new()
    segs = 32
    r_out, r_in = 0.65, 0.30
    z0, z1 = 0.48, 0.525
    rings_c = []
    for rad, zval in ((r_in, z0), (r_out, z0), (r_out, z1), (r_in, z1)):
        rings_c.append([bm_collar.verts.new((math.cos(2 * math.pi * i / segs) * rad, math.sin(2 * math.pi * i / segs) * rad, zval)) for i in range(segs)])
    for r_i in range(4):
        nr = (r_i + 1) % 4
        for s in range(segs):
            ns = (s + 1) % segs
            bm_collar.faces.new((rings_c[r_i][s], rings_c[r_i][ns], rings_c[nr][ns], rings_c[nr][s]))
    finalize_bmesh_to_object(bm_collar, prefix + "_TopCollar", [mats["pump_light"], mats["pump_cardboard"]], parent=body_root, smooth=False, collection=col)

    bm_top_cb = make_cylinder_z0_bmesh(0.66, 0.66, 0.025, segs=32)
    finalize_bmesh_to_object(bm_top_cb, prefix + "_TopCardboardTrim", mats["pump_cardboard"], parent=body_root, location=(0, 0, 0.465), smooth=True, collection=col)

    # Two papercraft eyelet ears sticking up from barrel top
    for side in (-1.0, 1.0):
        bm_ear = make_beveled_plank_bmesh(0.04, 0.14, 0.16, bevel_amt=0.008)
        finalize_bmesh_to_object(bm_ear, f"{prefix}_Ear_{int(side)}", mats["pump_light"], parent=body_root, location=(0.0, side * 0.52, 0.59), collection=col)

    # Side hex bolts & upward/downward arrow emblem visible on outer side walls
    for b_z in (0.15, 0.37):
        for side in (-1.0, 1.0):
            bm_bolt = make_cylinder_z0_bmesh(0.072, 0.072, 0.04, segs=6)
            finalize_bmesh_to_object(
                bm_bolt,
                f"{prefix}_HexBolt_{int(side)}_{int(b_z * 100)}",
                mats["pump_light"],
                parent=body_root,
                location=(0.12, side * 0.62, b_z),
                rotation=(side * -math.pi * 0.5, 0.0, 0.0),
                collection=col,
            )

    for side in (-1.0, 1.0):
        bm_arrow = make_beveled_plank_bmesh(0.065, 0.025, 0.30, bevel_amt=0.005)
        finalize_bmesh_to_object(
            bm_arrow,
            f"{prefix}_ArrowStrip_{int(side)}",
            mats["pump_arrow"],
            parent=body_root,
            location=(-0.05, side * 0.635, 0.26),
            collection=col,
        )

    # Stitched lower hose port arch on front (+X facing pond)
    bm_port = make_beveled_plank_bmesh(0.16, 0.32, 0.22, bevel_amt=0.015)
    finalize_bmesh_to_object(bm_port, prefix + "_HosePortFrame", mats["pump_cyan"], parent=body_root, location=(0.59, 0.0, 0.14), collection=col)
    bm_flap = make_beveled_plank_bmesh(0.17, 0.22, 0.03, bevel_amt=0.006)
    finalize_bmesh_to_object(bm_flap, prefix + "_HoseFlap", mats["pump_light"], parent=body_root, location=(0.68, 0.0, 0.26), rotation=(0.0, 0.45, 0.0), collection=col)

    # ------------------------------------------------------------------
    # 2. Fluted Accordion Bellows Column (origin z=0.44m, exposed up to z=0.90m!)
    # ------------------------------------------------------------------
    bm_bel = bmesh.new()
    pleats = 24  # 12 ridges + 12 valleys
    b_height = 0.46
    b_bot = []
    b_top = []
    for s in range(pleats):
        ang = 2.0 * math.pi * s / pleats
        rad = 0.275 if s % 2 == 0 else 0.210
        b_bot.append(bm_bel.verts.new((math.cos(ang) * rad, math.sin(ang) * rad, 0.0)))
        b_top.append(bm_bel.verts.new((math.cos(ang) * rad, math.sin(ang) * rad, b_height)))
    for s in range(pleats):
        ns = (s + 1) % pleats
        bm_bel.faces.new((b_bot[s], b_bot[ns], b_top[ns], b_top[s]))
    bm_bel.faces.new(list(reversed(b_bot)))
    bm_bel.faces.new(b_top)
    finalize_bmesh_to_object(
        bm_bel,
        prefix + "_Bellows",
        mats["pump_light"],
        parent=pump_root,
        location=(0.0, 0.0, 0.44),
        smooth=False,
        collection=col,
    )

    # ------------------------------------------------------------------
    # 3. Top Stomp Cap Drum (location z=0.88m, cap thickness 0.165m -> top @ 1.045m!)
    # ------------------------------------------------------------------
    cap_root = bpy.data.objects.new(prefix + "_TopCap", None)
    cap_root.location = (0.0, 0.0, 0.88)
    link_obj(cap_root, pump_root, col)

    # Underside cardboard lip
    bm_cap_cb0 = make_cylinder_z0_bmesh(0.76, 0.76, 0.025, segs=32)
    finalize_bmesh_to_object(bm_cap_cb0, prefix + "_CapBottomCB", mats["pump_cardboard"], parent=cap_root, location=(0, 0, 0.0), smooth=True, collection=col)

    # Scalloped wavy blue lower trim band + main cyan stomp pad drum
    bm_cap_drum = make_cylinder_z0_bmesh(0.74, 0.74, 0.125, segs=32)
    finalize_bmesh_to_object(bm_cap_drum, prefix + "_CapDrum", mats["pump_cyan"], parent=cap_root, location=(0, 0, 0.02), smooth=True, collection=col)

    bm_cap_band = make_cylinder_z0_bmesh(0.755, 0.755, 0.036, segs=24)
    finalize_bmesh_to_object(bm_cap_band, prefix + "_CapLowerBand", mats["pump_blue"], parent=cap_root, location=(0, 0, 0.025), smooth=True, collection=col)

    # Top cardboard rim & inner scalloped jump disc + circular paper rivets
    bm_cap_cb1 = make_cylinder_z0_bmesh(0.76, 0.76, 0.022, segs=32)
    finalize_bmesh_to_object(bm_cap_cb1, prefix + "_CapTopCB", mats["pump_cardboard"], parent=cap_root, location=(0, 0, 0.14), smooth=True, collection=col)

    bm_cap_disc = make_cylinder_z0_bmesh(0.56, 0.56, 0.018, segs=28)
    finalize_bmesh_to_object(bm_cap_disc, prefix + "_CapTopDisc", mats["pump_light"], parent=cap_root, location=(0, 0, 0.155), smooth=True, collection=col)

    for rv in range(10):
        ang = 2.0 * math.pi * rv / 10.0
        bm_rv = make_cylinder_z0_bmesh(0.038, 0.038, 0.015, segs=10)
        finalize_bmesh_to_object(
            bm_rv,
            f"{prefix}_CapRivet_{rv:02d}",
            mats["pump_blue"],
            parent=cap_root,
            location=(math.cos(ang) * 0.64, math.sin(ang) * 0.64, 0.160),
            collection=col,
        )

    # ------------------------------------------------------------------
    # 4. Curved Hose riding smoothly OVER Stone Embankment + Nozzle + Water Jet
    # ------------------------------------------------------------------
    rim_x = max(1.4, dist_to_rim)
    hose_pts = [
        Vector((0.56, 0.0, 0.14)),
        Vector((0.86, 0.0, 0.22)),
        Vector((rim_x * 0.42, 0.0, 0.32)),  # Clears outer wooden deck rail comfortably
        Vector((rim_x - 0.85, 0.0, 0.50)),
        Vector((rim_x - 0.38, 0.0, 0.66)),  # Clears top of 2-layer brick wall cleanly!
        Vector((rim_x + 0.12, 0.0, 0.64)),
        Vector((rim_x + 0.40, 0.0, 0.48)),
        Vector((rim_x + 0.48, 0.0, 0.32)),  # Nozzle clearing inside pond basin!
    ]
    hose_r = [0.095, 0.09, 0.09, 0.09, 0.09, 0.09, 0.092, 0.108]
    bm_hose = make_tube_along_points_bmesh(hose_pts, hose_r, segs=12)
    finalize_bmesh_to_object(bm_hose, prefix + "_Hose", mats["pump_hose"], parent=pump_root, smooth=True, collection=col)

    # Liquid Water Jet gushing from nozzle (x = rim_x + 0.46) down onto concrete floor (z = -0.82)
    nozzle_pt = hose_pts[-1]
    jet_pts = [
        Vector((0.0, 0.0, 0.0)),
        Vector((0.28, 0.0, -0.10)),
        Vector((0.55, 0.0, -0.44)),
        Vector((0.72, 0.0, -0.92)),
    ]
    jet_r = [0.08, 0.105, 0.135, 0.20]
    bm_jet = make_tube_along_points_bmesh(jet_pts, jet_r, segs=12)
    finalize_bmesh_to_object(
        bm_jet,
        prefix + "_WaterJet",
        mats["water"],
        parent=pump_root,
        location=(nozzle_pt.x, nozzle_pt.y, nozzle_pt.z),
        smooth=True,
        collection=col,
    )


def build_pond_variant(root_parent, variant_name, tri_pts_raw, has_center_height_beam, pump_configs, mats, rng, col, brick_counts_sorted=None, brick_sample_pos=None):
    """
    Build one complete editable pond variant in its own Collection:
      1. DryBasin (GroundCollar + earth pit + pebbles + dry corner stones)
      2. HeightMarkers (3D yellow L-bracket + SamaKaki center plank)
      3. StoneEmbankment (EmbEdge_0..2 superellipsoid fieldstones — Stage 1 Keliling)
      4. ConcreteFloor (Cast concrete floor slab — Stage 2 Luas 'Mengecor Dasar')
      5. PumpGroup (2 cardboard stomp pumps + curved hoses + water jets — Stage 3 Co-op 0%->100%)
      6. WaterVolume (Finely subdivided translucent liquid water slab filling 0%->100%)
      7. FishGroup (5 origami fishes facing -X_blender -> +X_unity forward, spawned at 100%)
    """
    var_root = bpy.data.objects.new(variant_name, None)
    link_obj(var_root, root_parent, col)

    tri = ensure_ccw(tri_pts_raw)
    centroid = (
        sum(p[0] for p in tri) / 3.0,
        sum(p[1] for p in tri) / 3.0,
    )
    segs_per_edge = 14

    # ------------------------------------------------------------------
    # 1. DryBasin (GroundCollar sealing 13.6m x 11.6m Island_Phase3 cutout)
    # ------------------------------------------------------------------
    bm = bmesh.new()
    tri_rim_pts = sample_triangle_perimeter(tri, segs_per_edge=segs_per_edge)
    skirt_pts = map_perimeter_to_rect(tri_rim_pts, centroid, 7.25, 6.25)
    lip_pts = map_perimeter_to_rect(tri_rim_pts, centroid, 7.02, 5.98)
    meadow_mid_pts = [
        (0.45 * sp[0] + 0.55 * tp[0], 0.45 * sp[1] + 0.55 * tp[1])
        for sp, tp in zip(lip_pts, tri_rim_pts)
    ]

    tri_outer_lip = sample_triangle_perimeter(inset_triangle_2d(tri, -0.25), segs_per_edge=segs_per_edge)
    tri_edge = tri_rim_pts
    tri_bank_up = sample_triangle_perimeter(inset_triangle_2d(tri, 0.32), segs_per_edge=segs_per_edge)
    tri_bank_lo = sample_triangle_perimeter(inset_triangle_2d(tri, 0.65), segs_per_edge=segs_per_edge)
    tri_floor_out = sample_triangle_perimeter(inset_triangle_2d(tri, 1.05), segs_per_edge=segs_per_edge)
    tri_floor_in = sample_triangle_perimeter(inset_triangle_2d(tri, 1.65), segs_per_edge=segs_per_edge)

    profile = [
        (skirt_pts, -0.036, 0),
        (lip_pts, 0.008, 0),
        (meadow_mid_pts, 0.015, 0),
        (tri_outer_lip, 0.030, 0),
        (tri_edge, 0.018, 1),
        (tri_bank_up, -0.24, 1),
        (tri_bank_lo, -0.70, 2),
        (tri_floor_out, -0.94, 2),
        (tri_floor_in, -0.97, 2),
    ]

    rings = []
    n_pts = len(tri_rim_pts)
    for ring_pts, rz, _ in profile:
        v_ring = []
        for idx, (px, py) in enumerate(ring_pts):
            wob = 0.014 * math.sin(idx * 1.1) if rz < 0.0 and rz > -0.90 else 0.0
            v_ring.append(bm.verts.new((px + wob, py - wob * 0.5, rz)))
        rings.append(v_ring)

    center_bot = bm.verts.new((centroid[0], centroid[1], -0.98))
    for r_i in range(len(rings) - 1):
        mat_idx = profile[r_i][2]
        for s in range(n_pts):
            ns = (s + 1) % n_pts
            f = bm.faces.new((rings[r_i][s], rings[r_i][ns], rings[r_i + 1][ns], rings[r_i + 1][s]))
            f.material_index = mat_idx

    last_r = rings[-1]
    for s in range(n_pts):
        ns = (s + 1) % n_pts
        f = bm.faces.new((last_r[s], last_r[ns], center_bot))
        f.material_index = 2

    dry_group = bpy.data.objects.new(variant_name + "_DryBasin", None)
    link_obj(dry_group, var_root, col)
    finalize_bmesh_to_object(bm, variant_name + "_GroundCollar", [mats["grass"], mats["earth"], mats["mud_deep"]], parent=dry_group, smooth=True, collection=col)

    inner_safe = inset_triangle_2d(tri, 1.15)
    for p_i in range(20):
        sq_r1 = math.sqrt(rng.uniform(0.0, 1.0))
        r2 = rng.uniform(0.0, 1.0)
        w0 = 1.0 - sq_r1
        w1 = sq_r1 * (1.0 - r2)
        w2 = sq_r1 * r2
        px = w0 * inner_safe[0][0] + w1 * inner_safe[1][0] + w2 * inner_safe[2][0]
        py = w0 * inner_safe[0][1] + w1 * inner_safe[1][1] + w2 * inner_safe[2][1]
        bm_p = make_beveled_cobble_bmesh(rng.uniform(0.24, 0.44), rng.uniform(0.20, 0.36), rng.uniform(0.10, 0.18), rng, subdiv=1, wobble=0.12)
        finalize_bmesh_to_object(
            bm_p,
            f"{variant_name}_BasinPebble_{p_i:02d}",
            mats["stone_cool"] if p_i % 2 == 0 else mats["stone_warm"],
            parent=dry_group,
            location=(px, py, -0.92),
            rotation=(rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1), rng.uniform(0, 6.28)),
            smooth=True,
            collection=col,
        )

    for c_i in range(3):
        vx, vy = tri[c_i]
        bm_c = make_beveled_cobble_bmesh(0.36, 0.32, 0.14, rng, subdiv=1, wobble=0.08)
        finalize_bmesh_to_object(
            bm_c,
            f"{variant_name}_DryCornerStone_{c_i}",
            mats["stone_cool"],
            parent=dry_group,
            location=(vx + (centroid[0] - vx) * 0.06, vy + (centroid[1] - vy) * 0.06, -0.02),
            rotation=(0.0, 0.0, rng.uniform(0, 6.28)),
            smooth=True,
            collection=col,
        )

    # ------------------------------------------------------------------
    # 2. HeightMarkers (3D yellow L-bracket + SamaKaki center plank)
    # ------------------------------------------------------------------
    markers_group = bpy.data.objects.new(variant_name + "_HeightMarkers", None)
    link_obj(markers_group, var_root, col)

    if not has_center_height_beam:
        best_dot = 1e9
        p_90_idx = 0
        for idx in range(3):
            p_cur = Vector(tri[idx])
            v1 = (Vector(tri[(idx + 1) % 3]) - p_cur).normalized()
            v2 = (Vector(tri[(idx - 1) % 3]) - p_cur).normalized()
            d = abs(v1.dot(v2))
            if d < best_dot:
                best_dot = d
                p_90_idx = idx
        p_corner90 = tri[p_90_idx]
        other_pts = [tri[(p_90_idx + 1) % 3], tri[(p_90_idx + 2) % 3]]
        other_sorted = sorted(other_pts, key=lambda pt: pt[1], reverse=True)
        p_front_a, p_front_b, p_apex = p_corner90, other_sorted[0], other_sorted[1]

        ex1 = Vector((p_front_b[0] - p_front_a[0], p_front_b[1] - p_front_a[1])).normalized()
        ex2 = Vector((p_apex[0] - p_front_a[0], p_apex[1] - p_front_a[1])).normalized()
        corner_pt = Vector(p_front_a) + (ex1 + ex2) * 0.42
        arm_len = 0.88
        thick = 0.12
        bm_arm1 = make_beveled_plank_bmesh(thick, arm_len, 0.10, bevel_amt=0.015)
        pos1 = corner_pt + ex1 * arm_len + ex2 * (arm_len * 0.5)
        ang1 = math.atan2(ex2.y, ex2.x) - math.pi * 0.5
        finalize_bmesh_to_object(bm_arm1, variant_name + "_RightAngle_Arm1", mats["marker_yellow"], parent=markers_group, location=(pos1.x, pos1.y, -0.74), rotation=(0, 0, ang1), collection=col)

        bm_arm2 = make_beveled_plank_bmesh(arm_len + thick, thick, 0.10, bevel_amt=0.015)
        pos2 = corner_pt + ex1 * (arm_len * 0.5) + ex2 * arm_len
        ang2 = math.atan2(ex1.y, ex1.x)
        finalize_bmesh_to_object(bm_arm2, variant_name + "_RightAngle_Arm2", mats["marker_yellow"], parent=markers_group, location=(pos2.x, pos2.y, -0.74), rotation=(0, 0, ang2), collection=col)
    else:
        sorted_by_y = sorted(tri, key=lambda pt: pt[1], reverse=True)
        p_front_a, p_front_b = sorted(sorted_by_y[:2], key=lambda pt: pt[0])
        p_apex = sorted_by_y[2]
        p_mid = ((p_front_a[0] + p_front_b[0]) * 0.5, (p_front_a[1] + p_front_b[1]) * 0.5)
        vx, vy = p_apex[0] - p_mid[0], p_apex[1] - p_mid[1]
        h_len = math.hypot(vx, vy)
        h_ang = math.atan2(vy, vx)
        mid_center = ((p_mid[0] + p_apex[0]) * 0.5, (p_mid[1] + p_apex[1]) * 0.5)

        bm_beam = make_beveled_plank_bmesh(h_len - 0.15, 0.22, 0.08, bevel_amt=0.012)
        finalize_bmesh_to_object(bm_beam, variant_name + "_SamaKaki_HeightBeam", mats["wood_warm"], parent=markers_group, location=(mid_center[0], mid_center[1], 0.15), rotation=(0, 0, h_ang), smooth=True, collection=col)
        dir_u = Vector((vx / h_len, vy / h_len))
        num_dashes = 5
        for d_i in range(num_dashes):
            t = 0.14 + (d_i / max(1, num_dashes - 1)) * 0.72
            dp = Vector(p_mid) + dir_u * (h_len * t)
            bm_dash = make_beveled_plank_bmesh(0.55, 0.09, 0.045, bevel_amt=0.008)
            finalize_bmesh_to_object(bm_dash, f"{variant_name}_HeightDash_{d_i}", mats["marker_yellow"], parent=markers_group, location=(dp.x, dp.y, 0.205), rotation=(0, 0, h_ang), collection=col)

        for st_t in (0.28, 0.68):
            sp = Vector(p_mid) + dir_u * (h_len * st_t)
            bm_post = make_beveled_plank_bmesh(0.14, 0.14, 1.15, bevel_amt=0.015)
            finalize_bmesh_to_object(bm_post, f"{variant_name}_HeightPost_{st_t:.1f}", mats["wood_dark"], parent=markers_group, location=(sp.x, sp.y, -0.44), collection=col)

        base_dir = Vector((p_front_b[0] - p_front_a[0], p_front_b[1] - p_front_a[1])).normalized()
        l_origin = Vector(p_mid) + dir_u * 0.18
        arm_s = 0.72
        bm_la1 = make_beveled_plank_bmesh(0.11, arm_s, 0.09, bevel_amt=0.012)
        p_la1 = l_origin + base_dir * arm_s + dir_u * (arm_s * 0.5)
        finalize_bmesh_to_object(bm_la1, variant_name + "_RightAngle_Arm1", mats["marker_yellow"], parent=markers_group, location=(p_la1.x, p_la1.y, 0.14), rotation=(0, 0, h_ang - math.pi * 0.5), collection=col)

        bm_la2 = make_beveled_plank_bmesh(arm_s + 0.11, 0.11, 0.09, bevel_amt=0.012)
        p_la2 = l_origin + base_dir * (arm_s * 0.5) + dir_u * arm_s
        finalize_bmesh_to_object(bm_la2, variant_name + "_RightAngle_Arm2", mats["marker_yellow"], parent=markers_group, location=(p_la2.x, p_la2.y, 0.14), rotation=(0, 0, math.atan2(base_dir.y, base_dir.x)), collection=col)

    # ------------------------------------------------------------------
    # 3. BrickEmbankment (Stage 2 Balok Bata — 2-layer coursed grey/cream stone bricks)
    # ------------------------------------------------------------------
    emb_group = bpy.data.objects.new(variant_name + "_StoneEmbankment", None)
    link_obj(emb_group, var_root, col)

    emb_tri = inset_triangle_2d(tri, -0.09)
    edge_lengths = [
        (Vector(emb_tri[(i + 1) % 3]) - Vector(emb_tri[i])).length
        for i in range(3)
    ]
    bricks_per_edge = [max(8, int(round(edge_len / 0.78))) for edge_len in edge_lengths]
    if brick_counts_sorted is not None and len(brick_counts_sorted) == 3:
        sorted_indices = sorted(range(3), key=lambda idx: edge_lengths[idx])
        target_sorted = sorted(brick_counts_sorted)
        for rank, e_idx in enumerate(sorted_indices):
            bricks_per_edge[e_idx] = target_sorted[rank]

    brick_mats = [mats["stone_cool"], mats["stone_warm"], mats["stone_rim"]]
    brick_d = 0.38
    brick_h = 0.19
    layer_specs = [
        ("Low", 0.105, 0.08, -0.34),
        ("Top", 0.305, 0.34, -0.08),
    ]

    for e_idx in range(3):
        edge_obj = bpy.data.objects.new(f"{variant_name}_EmbEdge_{e_idx}", None)
        link_obj(edge_obj, emb_group, col)

        pa = Vector(emb_tri[e_idx])
        pb = Vector(emb_tri[(e_idx + 1) % 3])
        edge_vec = pb - pa
        edge_len = edge_vec.length
        tangent = edge_vec.normalized()
        outward = Vector((tangent.y, -tangent.x))
        edge_ang = math.atan2(tangent.y, tangent.x)
        num_bricks = bricks_per_edge[e_idx]

        for layer_tag, z_center, s_pad_a, s_pad_b in layer_specs:
            span_start = s_pad_a
            span_end = edge_len + s_pad_b
            usable_len = max(1.0, span_end - span_start)
            pitch = usable_len / float(num_bricks)
            brick_w = pitch * 0.935

            for b_i in range(num_bricks):
                s_dist = span_start + (b_i + 0.5) * pitch
                b_pos = pa + tangent * s_dist + outward * rng.uniform(-0.006, 0.006)
                mat_i = brick_mats[(b_i + e_idx + (1 if layer_tag == "Top" else 0)) % len(brick_mats)]
                bm_brick = make_beveled_plank_bmesh(brick_w, brick_d, brick_h, bevel_amt=0.020)
                finalize_bmesh_to_object(
                    bm_brick,
                    f"{variant_name}_BrickE{e_idx}_{layer_tag}_{b_i:02d}",
                    mat_i,
                    parent=edge_obj,
                    location=(b_pos.x, b_pos.y, z_center),
                    rotation=(0.0, 0.0, edge_ang),
                    smooth=False,
                    collection=col,
                )

    if brick_sample_pos is not None:
        bx, by = brick_sample_pos
        sample_root = bpy.data.objects.new(variant_name + "_BrickSample", None)
        link_obj(sample_root, var_root, col)
        sample_root.location = (bx, by, 0.0)
        bm_stand = make_beveled_plank_bmesh(1.16, 0.66, 0.14, bevel_amt=0.015)
        finalize_bmesh_to_object(
            bm_stand,
            f"{variant_name}_BrickSampleStand",
            mats["wood_dark"],
            parent=sample_root,
            location=(0.0, 0.0, 0.07),
            rotation=(0.0, 0.0, math.radians(-24.0)),
            smooth=False,
            collection=col,
        )
        bm_sample = make_beveled_plank_bmesh(0.84, 0.42, 0.24, bevel_amt=0.022)
        finalize_bmesh_to_object(
            bm_sample,
            f"{variant_name}_BrickSampleBlock",
            mats["stone_rim"],
            parent=sample_root,
            location=(0.0, 0.0, 0.26),
            rotation=(0.0, 0.0, math.radians(-24.0)),
            smooth=False,
            collection=col,
        )

        # Tumpukan batu bata bertingkat di belakang batu bata sampel agar mencolok bagi pemain
        pile_base_x, pile_base_y = -0.30, 1.38
        bm_pallet = make_beveled_plank_bmesh(2.15, 1.45, 0.10, bevel_amt=0.014)
        finalize_bmesh_to_object(
            bm_pallet,
            f"{variant_name}_BrickPilePallet",
            mats["wood_warm"],
            parent=sample_root,
            location=(pile_base_x, pile_base_y, 0.05),
            rotation=(0.0, 0.0, math.radians(-14.0)),
            smooth=False,
            collection=col,
        )
        pile_specs = [
            # Lapis 1 (4 bata bawah rapi bersela)
            (-0.48, -0.26, 0.205, -14.0, 0),
            ( 0.48, -0.26, 0.205, -14.0, 1),
            (-0.48,  0.26, 0.205, -14.0, 2),
            ( 0.48,  0.26, 0.205, -14.0, 0),
            # Lapis 2 (3 bata tengah tanpa bersinggungan)
            (-0.46, -0.18, 0.415, -11.0, 2),
            ( 0.46, -0.12, 0.415, -18.0, 0),
            ( 0.00,  0.34, 0.415, -14.0, 1),
            # Lapis 3 (2 bata atas)
            (-0.14, -0.14, 0.625, -12.0, 1),
            ( 0.12,  0.34, 0.625, -16.0, 2),
            # Lapis 4 (1 bata puncak miring agar mencolok dari jauh)
            (-0.02,  0.08, 0.835, -26.0, 0),
        ]
        for p_idx, (ox, oy, oz, yaw_deg, m_idx) in enumerate(pile_specs):
            bm_pb = make_beveled_plank_bmesh(0.84, 0.42, 0.21, bevel_amt=0.020)
            ang = math.radians(-14.0)
            wx = pile_base_x + ox * math.cos(ang) - oy * math.sin(ang)
            wy = pile_base_y + ox * math.sin(ang) + oy * math.cos(ang)
            finalize_bmesh_to_object(
                bm_pb,
                f"{variant_name}_BrickPile_{p_idx:02d}",
                brick_mats[m_idx % len(brick_mats)],
                parent=sample_root,
                location=(wx, wy, oz),
                rotation=(0.0, 0.0, math.radians(yaw_deg)),
                smooth=False,
                collection=col,
            )

    # ------------------------------------------------------------------
    # 4. ConcreteFloor (Stage 2 Luas — Smooth Poured Concrete Basin Slab!)
    # ------------------------------------------------------------------
    bm_conc = bmesh.new()
    conc_outer = sample_triangle_perimeter(inset_triangle_2d(tri, 0.62), segs_per_edge=12)
    conc_curb = sample_triangle_perimeter(inset_triangle_2d(tri, 0.78), segs_per_edge=12)
    n_c = len(conc_outer)

    c_top_center = bm_conc.verts.new((centroid[0], centroid[1], -0.82))
    c_bot_center = bm_conc.verts.new((centroid[0], centroid[1], -0.96))

    v_c_in_top = [bm_conc.verts.new((p[0], p[1], -0.82)) for p in conc_curb]
    v_c_out_top = [bm_conc.verts.new((p[0], p[1], -0.78)) for p in conc_outer]
    v_c_out_bot = [bm_conc.verts.new((p[0], p[1], -0.96)) for p in conc_outer]

    for s in range(n_c):
        ns = (s + 1) % n_c
        f1 = bm_conc.faces.new((c_top_center, v_c_in_top[s], v_c_in_top[ns]))
        f1.material_index = 0
        f2 = bm_conc.faces.new((v_c_in_top[s], v_c_out_top[s], v_c_out_top[ns], v_c_in_top[ns]))
        f2.material_index = 1
        f3 = bm_conc.faces.new((v_c_out_top[s], v_c_out_bot[s], v_c_out_bot[ns], v_c_out_top[ns]))
        f3.material_index = 1
        f4 = bm_conc.faces.new((c_bot_center, v_c_out_bot[ns], v_c_out_bot[s]))
        f4.material_index = 1

    finalize_bmesh_to_object(
        bm_conc,
        variant_name + "_ConcreteFloor",
        [mats["concrete"], mats["concrete_curb"]],
        parent=var_root,
        smooth=False,
        collection=col,
    )

    # ------------------------------------------------------------------
    # 4b. WoodenDeck (Stage 2 Luas — Hollow Triangular Wooden Boardwalk Surrounding Pond)
    # ------------------------------------------------------------------
    bm_deck = build_hollow_triangle_wooden_deck_bmesh(tri)
    finalize_bmesh_to_object(
        bm_deck,
        variant_name + "_WoodenDeck",
        [mats["deck_wood"], mats["deck_trim"], mats["deck_plank_alt"]],
        parent=var_root,
        smooth=False,
        collection=col,
    )

    # ------------------------------------------------------------------
    # 5. PumpGroup (2 Papercraft Jump Pumps + Hoses + WaterJets — Stage 3 Co-op)
    # ------------------------------------------------------------------
    pump_group = bpy.data.objects.new(variant_name + "_PumpGroup", None)
    link_obj(pump_group, var_root, col)

    for p_idx, (p_pos, p_rim) in enumerate(pump_configs):
        build_cardboard_pump(
            f"{variant_name}_Pump_{p_idx + 1:02d}",
            Vector(p_pos),
            Vector(p_rim),
            mats,
            pump_group,
            col,
        )

    # ------------------------------------------------------------------
    # 6. WaterVolume (Finely Subdivided Translucent Liquid Slab)
    # ------------------------------------------------------------------
    bm_w = bmesh.new()
    water_outer = inset_triangle_2d(tri, 0.14)
    perim_outer = sample_triangle_perimeter(water_outer, segs_per_edge=12)
    n_w = len(perim_outer)
    num_rings = 10

    top_center = bm_w.verts.new((centroid[0], centroid[1], 0.0))
    bot_center = bm_w.verts.new((centroid[0], centroid[1], -0.45))

    top_rings = []
    for r_step in range(1, num_rings + 1):
        frac = r_step / float(num_rings)
        ring_v = []
        for px, py in perim_outer:
            rx = centroid[0] + (px - centroid[0]) * frac
            ry = centroid[1] + (py - centroid[1]) * frac
            ring_v.append(bm_w.verts.new((rx, ry, 0.0)))
        top_rings.append(ring_v)

    bot_outer = [bm_w.verts.new((px, py, -0.45)) for px, py in perim_outer]

    # Inner fan
    for s in range(n_w):
        ns = (s + 1) % n_w
        bm_w.faces.new((top_center, top_rings[0][s], top_rings[0][ns]))

    # Subdivided quad grid rings across surface for smooth URP vertex waves
    for r_i in range(len(top_rings) - 1):
        for s in range(n_w):
            ns = (s + 1) % n_w
            bm_w.faces.new((top_rings[r_i][s], top_rings[r_i + 1][s], top_rings[r_i + 1][ns], top_rings[r_i][ns]))

    # Side walls & closed bottom cap
    top_edge = top_rings[-1]
    for s in range(n_w):
        ns = (s + 1) % n_w
        bm_w.faces.new((top_edge[s], bot_outer[s], bot_outer[ns], top_edge[ns]))
        bm_w.faces.new((bot_center, bot_outer[ns], bot_outer[s]))

    finalize_bmesh_to_object(
        bm_w,
        variant_name + "_WaterVolume",
        mats["water"],
        parent=var_root,
        location=(0.0, 0.0, -0.06),
        smooth=True,
        collection=col,
    )

    # ------------------------------------------------------------------
    # 7. FishGroup (5 Origami/Papercraft Fish facing forward!)
    # ------------------------------------------------------------------
    fish_group = bpy.data.objects.new(variant_name + "_FishGroup", None)
    link_obj(fish_group, var_root, col)

    fish_styles = [
        (mats["fish_orange"], mats["fish_white"], 1.38),
        (mats["fish_gold"], mats["fish_orange"], 1.24),
        (mats["fish_cyan"], mats["fish_white"], 1.32),
        (mats["fish_orange"], mats["fish_gold"], 1.18),
        (mats["fish_cyan"], mats["fish_gold"], 1.26),
    ]
    swim_tri = inset_triangle_2d(tri, 1.25)
    for f_i, (b_mat, fin_mat, sc) in enumerate(fish_styles):
        bary = [
            (0.68, 0.16, 0.16),
            (0.16, 0.68, 0.16),
            (0.16, 0.16, 0.68),
            (0.42, 0.42, 0.16),
            (0.24, 0.36, 0.40),
        ][f_i]
        fx = bary[0] * swim_tri[0][0] + bary[1] * swim_tri[1][0] + bary[2] * swim_tri[2][0]
        fy = bary[0] * swim_tri[0][1] + bary[1] * swim_tri[1][1] + bary[2] * swim_tri[2][1]
        fish_obj = build_papercraft_fish(
            f"{variant_name}_Fish_{f_i:02d}",
            b_mat,
            fin_mat,
            mats["fish_eye"],
            fish_group,
            col,
            scale=sc,
        )
        fish_obj.location = (fx, fy, -0.08 + (f_i % 2) * 0.03)
        fish_obj.rotation_euler = (0.0, 0.0, f_i * 1.25)

    return var_root


def setup_preview_scene():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE_NEXT' if hasattr(bpy.types, 'ShaderNode') else 'BLENDER_EEVEE'

    world = bpy.data.worlds.new("Preview_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.58, 0.76, 0.96, 1.0)
        bg.inputs["Strength"].default_value = 0.75

    sun_data = bpy.data.lights.new(name="Preview_Sun", type='SUN')
    sun_data.energy = 3.0
    sun_obj = bpy.data.objects.new(name="Preview_Sun", object_data=sun_data)
    bpy.context.scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = (math.radians(46), math.radians(18), math.radians(-38))

    cam_data = bpy.data.cameras.new(name="Preview_Cam")
    cam_obj = bpy.data.objects.new(name="Preview_Cam", object_data=cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    cam_obj.location = (-8.8, 16.5, 12.2)
    direction = Vector((-1.6, 2.8, 0.1)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_obj

    # Set Material Preview & camera view across saved workspaces (Layout, Modeling, etc.) even when built in --background
    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type == 'VIEW_3D':
                for space in area.spaces:
                    if space.type == 'VIEW_3D':
                        space.shading.type = 'MATERIAL'
                        if space.region_3d is not None:
                            space.region_3d.view_perspective = 'CAMERA'


def build_pond_scene(export_fbx=False):
    clear_scene()
    rng = random.Random(2026)
    textures = load_or_fallback_textures()
    mats = create_materials(textures)

    col_siku = ensure_collection("01_Pond_Siku")
    col_samakaki = ensure_collection("02_Pond_SamaKaki")

    pond_root = bpy.data.objects.new("Pond_Kolam_Root", None)
    link_obj(pond_root, None)

    # Siku-Siku: Blender (+4.5, +3.6) -> Unity (-4.5, -3.6) Bottom-Left 90 deg.
    # Pumps sit on the North-East meadow bank outside the wooden deck border, with hoses arcing cleanly into basin!
    siku_pts = [(4.5, 3.6), (-4.5, 3.6), (4.5, -3.4)]
    siku_pumps = [
        ((0.65, -3.68), (1.85, -1.55)),   # Pump 1 (North-Left outer bank, clear of deck_outer) -> Unity (-0.65, +3.68)
        ((-3.85, -0.18), (-1.75, 0.90)),  # Pump 2 (East outer bank, clear of deck_outer) -> Unity (+3.85, +0.18)
    ]

    # Sama Kaki: symmetric left/right pumps flanking the apex outside the wooden deck!
    samakaki_pts = [(-4.8, 3.6), (4.8, 3.6), (0.0, -3.6)]
    samakaki_pumps = [
        ((3.00, -2.67), (1.20, -1.60)),   # Pump 1 (Left upper bank) -> Unity (-3.00, +2.67)
        ((-3.00, -2.67), (-1.20, -1.60)), # Pump 2 (Right upper bank) -> Unity (+3.00, +2.67)
    ]

    siku_root = build_pond_variant(
        pond_root,
        "Pond_Siku",
        siku_pts,
        False,
        siku_pumps,
        mats,
        rng,
        col_siku,
        brick_counts_sorted=(9, 12, 15),
        brick_sample_pos=(-4.80, 6.15),
    )
    samakaki_root = build_pond_variant(pond_root, "Pond_SamaKaki", samakaki_pts, True, samakaki_pumps, mats, rng, col_samakaki)

    # Default viewport focus shows 01_Pond_Siku cleanly while keeping 02_Pond_SamaKaki toggleable in Outliner!
    col_samakaki.hide_viewport = True
    col_samakaki.hide_render = True

    setup_preview_scene()

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"[gen_pond] Saved editable .blend -> {BLEND_PATH}")

    # Approval Gate Notice: export_fbx MUST stay False until user replies "oke" / "approve"
    if export_fbx:
        col_samakaki.hide_viewport = False
        os.makedirs(os.path.dirname(FBX_PATH), exist_ok=True)
        bpy.ops.object.select_all(action='DESELECT')
        for root_obj in (pond_root, siku_root, samakaki_root):
            root_obj.select_set(True)
            for child in root_obj.children_recursive:
                child.select_set(True)
        bpy.context.view_layer.objects.active = pond_root
        bpy.ops.export_scene.fbx(
            filepath=FBX_PATH,
            use_selection=True,
            apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_ALL',
            bake_space_transform=False,
            use_mesh_modifiers=True,
            path_mode='COPY',
            embed_textures=True,
        )
        print(f"[gen_pond] Exported Pond FBX ({os.path.getsize(FBX_PATH)} bytes) to {FBX_PATH}")

    print("[gen_pond] Ready for user inspection in Blender GUI!")


if globals().get("__name__", "__main__") == "__main__":
    build_pond_scene(export_fbx=False)
