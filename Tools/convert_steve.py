"""Split "Minecraft - Steve" (Vincent Yanez, Sketchfab, CC BY 4.0) into animatable parts for the aura-farming dance.

Unzip Contexto/assets/steve.zip into Downloads/Steve, then run with Blender 4.x from the project root:
  blender -b --python Tools/convert_steve.py

The mesh is one object made of separate boxes (head, hat layer, body, arms, legs). They are grouped by position into
Head / Body / ArmLeft / ArmRight / LegLeft / LegRight with pivots at the neck, shoulders and hips, Steve faces -Y
(Unity +Z), and he is scaled to 1.85 m. Output: Assets/CasaPatio/Art/Pets/char_steve.fbx and char_steve.png.
"""
import bpy, bmesh, json
from mathutils import Matrix, Vector
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/CasaPatio/Art/Pets'
manifest_path = ROOT / 'Assets/CasaPatio/Art/Modern/manifest.json'
manifest = {i['name']: i for i in json.loads(manifest_path.read_text())['items']}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(ROOT / 'Downloads/Steve/scene.gltf'))
src = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
src.data.transform(src.matrix_world)
src.parent = None
src.matrix_world = Matrix.Identity(4)
for o in [o for o in bpy.context.scene.objects if o is not src]:
    bpy.data.objects.remove(o, do_unlink=True)
me = src.data
co = [v.co.copy() for v in me.vertices]
lo = Vector([min(c[i] for c in co) for i in range(3)]); hi = Vector([max(c[i] for c in co) for i in range(3)])
size = hi - lo
up = max(range(3), key=lambda i: size[i])                 # Steve is twice as tall as he is wide
width = max((i for i in range(3) if i != up), key=lambda i: size[i])
depth = 3 - up - width
# Rotate into Blender's Z-up frame with the shoulders along X.
basis = Matrix.Identity(3)
basis[0] = Vector([1 if i == width else 0 for i in range(3)])
basis[1] = Vector([1 if i == depth else 0 for i in range(3)])
basis[2] = Vector([1 if i == up else 0 for i in range(3)])
if basis.determinant() < 0:
    basis[1] = -basis[1]
me.transform(basis.to_4x4())
if min(v.co.z for v in me.vertices) < -abs(max(v.co.z for v in me.vertices)):  # upside down
    me.transform(Matrix.Rotation(3.14159265, 4, 'X'))
co = [v.co for v in me.vertices]
lo = Vector([min(c[i] for c in co) for i in range(3)]); hi = Vector([max(c[i] for c in co) for i in range(3)])
me.transform(Matrix.Translation(-Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))))
H = hi.z - lo.z
uv = me.uv_layers.active.data

# Face direction: the head's front face carries the skin's face region (u 8..16, v 8..16 of a 64x64 skin).
bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
layer = bm.loops.layers.uv.active
front = None
for f in bm.faces:
    c = f.calc_center_median()
    if c.z < H * .75:
        continue
    u = sum(l[layer].uv.x for l in f.loops) / len(f.loops); v = sum(l[layer].uv.y for l in f.loops) / len(f.loops)
    if 8 / 64 < u < 16 / 64 and (8 / 64 < v < 16 / 64 or 48 / 64 < v < 56 / 64):
        front = f.normal.copy(); break
bm.free()
if front is not None and front.y > 0:
    me.transform(Matrix.Rotation(3.14159265, 4, 'Z'))   # face -Y

# Each face is classified by a point half a pixel inside the box it belongs to, so faces where boxes touch
# (arm against body, leg against leg) land in the right part.
def classify(c):
    if c.z > H * .75: return 'Head'
    if c.z < H * .375: return 'LegLeft' if c.x < 0 else 'LegRight'
    if abs(c.x) > H * .125: return 'ArmLeft' if c.x < 0 else 'ArmRight'
    return 'Body'


groups = {}
for name in ('Head', 'Body', 'ArmLeft', 'ArmRight', 'LegLeft', 'LegRight'):
    obj = src.copy(); obj.data = src.data.copy(); obj.name = name; bpy.context.scene.collection.objects.link(obj)
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if classify(f.calc_center_median() - f.normal * .5) != name], context='FACES')
    bm.to_mesh(obj.data); bm.free()
    groups[name] = [obj]
bpy.data.objects.remove(src, do_unlink=True)
k = 1.85 / H
pivots = {'Head': Vector((0, 0, H * .75)), 'Body': Vector((0, 0, 0))}
for side, sx in (('Left', -1), ('Right', 1)):
    pivots['Arm' + side] = Vector((sx * H * .1875, 0, H * .6875))   # inside the top of the arm, like Minecraft
    pivots['Leg' + side] = Vector((sx * H * .0625, 0, H * .375))
parts = []
for name, objs in groups.items():
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = obj.data.name = name
    obj.data.transform(Matrix.Scale(k, 4) @ Matrix.Translation(-pivots[name]))
    obj.location = pivots[name] * k
    obj.data.materials.clear()
    parts.append(obj)
mat = bpy.data.materials.new('char_steve_m0')
for o in parts:
    o.data.materials.append(mat)
image = next(i for i in bpy.data.images if i.size[0] > 0)
image.filepath_raw = str(OUT / 'char_steve.png'); image.file_format = 'PNG'; image.save()
bpy.ops.object.select_all(action='DESELECT')
for o in parts:
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT / 'char_steve.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', path_mode='STRIP', mesh_smooth_type='FACE')
manifest['char_steve'] = {'source': 'sketchfab', 'id': 'cb228dcc137042cc9a3dc588758cc6e9', 'label': 'Minecraft - Steve, Vincent Yanez (CC BY 4.0)',
                          'size': [round(H * k * .5, 3), 1.85, round(H * k * .25, 3)], 'triangles': sum(len(o.data.polygons) * 2 for o in parts),
                          'materials': [{'albedo': 'Assets/CasaPatio/Art/Pets/char_steve.png', 'normal': None, 'color': [1, 1, 1, 1], 'metallic': 0.0,
                                         'smoothness': 0.08, 'transparent': False, 'emissive': False, 'pixel': True}]}
manifest_path.write_text(json.dumps({'items': [dict(v, name=n) for n, v in sorted(manifest.items())]}, indent=1))
print('STEVE', {n: len(g[0].data.polygons) for n, g in groups.items()}, 'front', front, 'height', round(H, 2))
