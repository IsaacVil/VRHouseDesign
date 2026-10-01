import bpy,json
from mathutils.bvhtree import BVHTree
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath='/home/taqui/Desktop/VRHouseDesign/Contexto/Prototipo proyecto.blend')
for o in bpy.context.scene.objects:
 if o.type!='MESH' or not o.name.startswith('Muro'):continue
 vs=[o.matrix_world@v.co for v in o.data.vertices];tree=BVHTree.FromPolygons(vs,[list(p.vertices) for p in o.data.polygons]);lo=[min(v[i] for v in vs) for i in range(2)];hi=[max(v[i] for v in vs) for i in range(2)];a=0 if hi[0]-lo[0]>hi[1]-lo[1] else 1;b=1-a
 spans=[];start=None
 for j in range(int((hi[a]-lo[a])/.01)+1):
  t=lo[a]+j*.01;pos=[0,0,1.2];pos[a]=t;pos[b]=lo[b]-.1;d=[0,0,0];d[b]=1
  hit=tree.ray_cast(Vector(pos),Vector(d),hi[b]-lo[b]+.2)[0]
  if hit is None and start is None:start=t
  if hit is not None and start is not None:
   if t-start>.2:spans.append([round(start-([.923363,4.16273][a]),2),round(t-([.923363,4.16273][a]),2)])
   start=None
 print(o.name,'axis',a,'fixed',round((lo[b]+hi[b])/2-[.923363,4.16273][b],2),'holes',spans)
