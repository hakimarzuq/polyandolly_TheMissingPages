"""Build stylized Tearaway origami tumbleweed prop (Ch3_Tumbleweed_Paper.fbx).
Exported with center-at-origin (radius ~0.62m) so Ch3TumbleweedRoller spins cleanly around its center!
"""
import math, os, random, bpy, bmesh
from mathutils import Vector, Matrix, Euler

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_FBX = os.path.join(ROOT, "Assets", "TearawayCanyonKit", "Models", "LivingProps", "Ch3_Tumbleweed_Paper.fbx")
os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)

for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
for mt in list(bpy.data.materials): bpy.data.materials.remove(mt)

def make_mat(name, rgba):
    mt = bpy.data.materials.new(name)
    mt.use_nodes = True
    bsdf = mt.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = 0.88
    return mt

mat_gold = make_mat("Mat_Ch3_DesertGoldLeaf", (0.78, 0.60, 0.24, 1.0))
mat_wood = make_mat("Mat_Ch3_CedarWood", (0.48, 0.26, 0.16, 1.0))

rng = random.Random(7731)
bm = bmesh.new()

# Build 9 interlocking tilted twig hoops (folded low-poly cardboard ribbons!) around origin
def add_twig_strip(p0, p1, w, mat_idx):
    d = p1 - p0
    L = d.length
    if L < 1e-4: return
    mid = (p0 + p1) * 0.5
    z_axis = d.normalized()
    ref = Vector((0, 0, 1)) if abs(z_axis.z) < 0.9 else Vector((1, 0, 0))
    x_axis = z_axis.cross(ref).normalized()
    y_axis = z_axis.cross(x_axis).normalized()
    rot = Matrix((x_axis, y_axis, z_axis)).transposed().to_4x4()
    xf = Matrix.Translation(mid) @ rot
    res = bmesh.ops.create_cube(bm, size=1.0)
    vs = res["verts"]
    for v in vs:
        v.co = xf @ Vector((v.co.x * w, v.co.y * w * 0.55, v.co.z * L))
    vset = set(vs)
    for f in bm.faces:
        if all(v in vset for v in f.verts):
            f.material_index = mat_idx

for h in range(9):
    rad = rng.uniform(0.46, 0.64)
    segs = 8
    rot_m = Euler((rng.uniform(0, math.pi), rng.uniform(0, math.pi), rng.uniform(0, math.pi)), "XYZ").to_matrix()
    pts = []
    for i in range(segs):
        a = (i / segs) * math.tau
        jr = rad * rng.uniform(0.86, 1.12)
        p = Vector((math.cos(a) * jr, math.sin(a) * jr, rng.uniform(-0.10, 0.10)))
        pts.append(rot_m @ p)
    mi = 0 if (h % 3 != 0) else 1
    for i in range(segs):
        add_twig_strip(pts[i], pts[(i + 1) % segs], rng.uniform(0.065, 0.095), mi)

bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
for f in bm.faces: f.smooth = False
mesh = bpy.data.meshes.new("Ch3_Tumbleweed_Mesh")
bm.to_mesh(mesh)
bm.free()
mesh.materials.append(mat_gold)
mesh.materials.append(mat_wood)

obj = bpy.data.objects.new("Ch3_Tumbleweed_Paper", mesh)
bpy.context.scene.collection.objects.link(obj)
bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
bpy.context.view_layer.objects.active = obj

bpy.ops.export_scene.fbx(
    filepath=OUT_FBX,
    use_selection=True,
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="Z",
    axis_up="Y",
    bake_space_transform=True,
    use_mesh_modifiers=True,
    add_leaf_bones=False,
    armature_nodetype="NULL",
    path_mode="COPY",
    embed_textures=False,
)
print(f"[TUMBLEWEED] Exported {OUT_FBX} ({os.path.getsize(OUT_FBX)} bytes, verts={len(mesh.vertices)}, faces={len(mesh.polygons)})")
