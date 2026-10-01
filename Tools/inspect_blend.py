import bpy,json
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath='/home/taqui/Desktop/VRHouseDesign/Contexto/Prototipo proyecto.blend')
data=[]
for o in bpy.context.scene.objects:
 if o.type=='MESH':
  pts=[o.matrix_world@Vector(v) for v in o.bound_box]
  data.append(dict(name=o.name,dimensions=list(o.dimensions),location=list(o.location),min=[min(p[i] for p in pts) for i in range(3)],max=[max(p[i] for p in pts) for i in range(3)],vertices=len(o.data.vertices)))
print(json.dumps(data,indent=2))
open('/home/taqui/Desktop/VRHouseDesign/Documentation/prototype-geometry.json','w').write(json.dumps(data,indent=2))
