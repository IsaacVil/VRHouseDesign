import bpy,bmesh,json
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath='/home/taqui/Desktop/VRHouseDesign/Contexto/Prototipo proyecto.blend')
items=[]
for o in bpy.context.scene.objects:
 if o.type!='MESH' or not o.name.startswith('Muro'):continue
 mesh=o.data.copy();mesh.transform(o.matrix_world)
 bm=bmesh.new();bm.from_mesh(mesh)
 bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=0.00001,plane_co=(0,0,2.6),plane_no=(0,0,1),clear_outer=True)
 bm.to_mesh(mesh);bm.free();mesh.calc_loop_triangles()
 vs=[dict(x=v.co.x-.923363,y=v.co.z,z=v.co.y-4.16273) for v in mesh.vertices]
 ts=[i for t in mesh.loop_triangles for i in reversed(t.vertices)]
 items.append(dict(name=o.name,vertices=vs,triangles=ts))
 # cross-section at midheight, expose edges/openings
 bm=bmesh.new();bm.from_mesh(mesh);r=bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=.00001,plane_co=(0,0,1.2),plane_no=(0,0,1),clear_outer=True)
 pts=sorted(set((round(v.co.x-.923363,2),round(v.co.y-4.16273,2)) for v in bm.verts if abs(v.co.z-1.2)<.001))
 print(o.name,pts);bm.free()
open('/home/taqui/Desktop/VRHouseDesign/Assets/CasaPatio/Models/PrototypeWalls.json','w').write(json.dumps(dict(meshes=items)))
