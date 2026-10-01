import bpy,bmesh,os
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath='/home/taqui/Desktop/VRHouseDesign/Contexto/Prototipo proyecto.blend')
for o in list(bpy.context.scene.objects):
 if o.type!='MESH' or not o.name.startswith('Muro'):
  bpy.data.objects.remove(o,do_unlink=True);continue
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 bm=bmesh.new();bm.from_mesh(o.data)
 bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=0.00001,plane_co=(0,0,2.6),plane_no=(0,0,1),clear_outer=True)
 bm.to_mesh(o.data);bm.free()
 # center prototype in X; original Y becomes forward Z in Unity FBX export
 for v in o.data.vertices:v.co.x-=0.923363;v.co.y-=4.16273
 o.data.materials.clear()
mat=bpy.data.materials.new('Warm plaster');mat.diffuse_color=(0.84,0.81,0.74,1)
for o in bpy.context.scene.objects:o.data.materials.append(mat)
os.makedirs('/home/taqui/Desktop/VRHouseDesign/Assets/CasaPati o/Models'.replace(' ',''),exist_ok=True)
bpy.ops.export_scene.fbx(filepath='/home/taqui/Desktop/VRHouseDesign/Assets/CasaPatio/Models/PrototypeWalls.fbx',object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True)
# overhead review
for o in list(bpy.context.scene.objects):
 bm=bmesh.new();bm.from_mesh(o.data)
 bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=0.00001,plane_co=(0,0,1.2),plane_no=(0,0,1),clear_outer=True)
 bm.to_mesh(o.data);bm.free()

bpy.ops.object.camera_add(location=(0,0,22));cam=bpy.context.object;cam.rotation_euler=(0,0,0);cam.data.type='ORTHO';cam.data.ortho_scale=12;bpy.context.scene.camera=cam
scene=bpy.context.scene;scene.render.engine='BLENDER_WORKBENCH';scene.display.shading.light='STUDIO';scene.display.shading.color_type='MATERIAL';scene.display.shading.show_shadows=True;scene.display.shading.show_cavity=True
scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100;scene.render.filepath='/home/taqui/Desktop/VRHouseDesign/Documentation/prototype-plan.png';bpy.ops.render.render(write_still=True)
