import bpy,json,hashlib
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Contexto/Prototipo proyecto.blend'))
items=[];seen=set()
for o in bpy.context.scene.objects:
 if o.type!='MESH' or o.name.startswith('Nivel') or any(t in o.name for t in ['Hierba','Asfalto']):continue
 mesh=o.data.copy();mesh.transform(o.matrix_world);mesh.calc_loop_triangles()
 vs=[dict(x=round(v.co.x-.923363,6),y=round(v.co.z,6),z=round(v.co.y-4.16273,6)) for v in mesh.vertices]
 ts=[i for t in mesh.loop_triangles for i in reversed(t.vertices)]
 fingerprint=hashlib.sha256(json.dumps([vs,ts]).encode()).hexdigest()
 if fingerprint in seen:continue
 seen.add(fingerprint)
 n=o.name
 kind='wall' if n.startswith('Muro') else 'roof' if n.startswith('Cubierta') else 'ceiling' if n.startswith('Techo') else 'floor' if n.startswith('Suelo') else 'stair' if 'Escalera' in n or 'Tramo' in n else 'rail'
 items.append(dict(name=n,kind=kind,vertices=vs,triangles=ts))
# Wall openings that the prototype lacks (laundry -> terrace) are built in BuildCasaPatio.cs with proper reveals.
path=ROOT/'Assets/CasaPatio/Models/PrototypeComplete.json';path.write_text(json.dumps(dict(meshes=items)))
print('EXPORTED',len(items),'meshes', {k:sum(o['kind']==k for o in items) for k in set(o['kind'] for o in items)})
print('TOTAL HEIGHT',max(v['y'] for o in items for v in o['vertices']))
