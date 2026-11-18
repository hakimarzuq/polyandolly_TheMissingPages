import bpy
import math
import os

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def create_cylinder_net(export_path):
    clear_scene()
    
    # Parameters
    radius = 0.8
    height = 2.0
    thickness = 0.04
    num_slats = 12
    circumference = 2.0 * math.pi * radius
    slat_width = circumference / num_slats
    
    root = bpy.data.objects.new("CylinderNet_Root", None)
    bpy.context.collection.objects.link(root)
    
    # 1. Slats (Flat along X axis)
    # Total width centered around origin: -circumference/2 to +circumference/2
    start_x = -circumference / 2.0 + slat_width / 2.0
    for i in range(num_slats):
        x = start_x + i * slat_width
        bpy.ops.mesh.primitive_cube_add(
            size=1.0,
            location=(x, 0.0, 0.0),
            scale=(slat_width * 0.98, thickness, height)
        )
        cube = bpy.context.active_object
        cube.name = f"Slat_{i:02d}"
        cube.parent = root
        
    # 2. Top Circle Lid
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=32,
        radius=radius,
        depth=thickness,
        location=(0.0, 0.0, height / 2.0 + radius),
        rotation=(math.radians(90), 0.0, 0.0)
    )
    top_lid = bpy.context.active_object
    top_lid.name = "Top_Circle_Lid"
    top_lid.parent = root

    # 3. Bottom Circle Lid
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=32,
        radius=radius,
        depth=thickness,
        location=(0.0, 0.0, -(height / 2.0 + radius)),
        rotation=(math.radians(90), 0.0, 0.0)
    )
    bot_lid = bpy.context.active_object
    bot_lid.name = "Bottom_Circle_Lid"
    bot_lid.parent = root

    # Select all and export FBX
    bpy.ops.object.select_all(action='SELECT')
    os.makedirs(os.path.dirname(export_path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=export_path, use_selection=True)
    print(f"[Blender] Exported Cylinder Net to: {export_path}")

def create_cone_net(export_path):
    clear_scene()
    
    # Parameters
    radius = 1.0
    cone_height = 1.6
    thickness = 0.04
    slant_height = math.sqrt(radius * radius + cone_height * cone_height) # ~1.8868
    total_angle = 2.0 * math.pi * (radius / slant_height) # in radians
    num_wedges = 12
    step_angle = total_angle / num_wedges
    
    root = bpy.data.objects.new("ConeNet_Root", None)
    bpy.context.collection.objects.link(root)
    
    # 1. Wedges as sector triangular prisms
    start_angle = -total_angle / 2.0
    for i in range(num_wedges):
        a1 = start_angle + i * step_angle
        a2 = a1 + step_angle
        
        # Mesh vertices: tip at (0, 0, 0), two outer arc points at slant_height
        v0_b = (0.0, -thickness/2.0, 0.0)
        v1_b = (slant_height * math.sin(a1), -thickness/2.0, slant_height * math.cos(a1))
        v2_b = (slant_height * math.sin(a2), -thickness/2.0, slant_height * math.cos(a2))
        
        v0_t = (0.0, thickness/2.0, 0.0)
        v1_t = (slant_height * math.sin(a1), thickness/2.0, slant_height * math.cos(a1))
        v2_t = (slant_height * math.sin(a2), thickness/2.0, slant_height * math.cos(a2))
        
        verts = [v0_b, v1_b, v2_b, v0_t, v1_t, v2_t]
        faces = [
            (0, 2, 1), # bottom
            (3, 4, 5), # top
            (0, 1, 4, 3), # side 1
            (1, 2, 5, 4), # outer curved/straight
            (2, 0, 3, 5)  # side 2
        ]
        
        mesh = bpy.data.meshes.new(f"WedgeMesh_{i:02d}")
        mesh.from_pydata(verts, [], faces)
        mesh.update()
        
        obj = bpy.data.objects.new(f"Wedge_{i:02d}", mesh)
        bpy.context.collection.objects.link(obj)
        obj.parent = root

    # 2. Base Circle Lid (attached next to central wedge)
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=32,
        radius=radius,
        depth=thickness,
        location=(0.0, 0.0, slant_height + radius),
        rotation=(math.radians(90), 0.0, 0.0)
    )
    base_lid = bpy.context.active_object
    base_lid.name = "Base_Circle_Lid"
    base_lid.parent = root

    bpy.ops.object.select_all(action='SELECT')
    os.makedirs(os.path.dirname(export_path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=export_path, use_selection=True)
    print(f"[Blender] Exported Cone Net to: {export_path}")

if __name__ == "__main__":
    project_root = r"F:\unity_ta\polyandolly_TheMissingPages\polyandolly_TheMissingPages"
    cyl_fbx = os.path.join(project_root, "Assets", "Assets", "Models", "NetBuild", "CylinderNet_Parts.fbx")
    cone_fbx = os.path.join(project_root, "Assets", "Assets", "Models", "NetBuild", "ConeNet_Parts.fbx")
    
    create_cylinder_net(cyl_fbx)
    create_cone_net(cone_fbx)
