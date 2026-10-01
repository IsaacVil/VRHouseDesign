"""Pose the "minecraft tuxedo cat" (JohnElkes, Sketchfab, CC BY 4.0) lying down and export it for Unity.

Unzip Contexto/assests/minecraft-tuxedo-cat.zip into Downloads/Pets/cat, then run with Blender 4.x from the project root:
  blender -b --python Tools/convert_cat.py

The Blockbench parts are regrouped into Body / Head / Tail objects (pivots at the neck and the tail base), the legs are
folded under the body and the model is scaled to a real cat (about 0.55 m long). Output: Assets/CasaPatio/Art/Pets/pet_cat.fbx
and pet_cat.png, registered in Assets/CasaPatio/Art/Modern/manifest.json.
"""
import bpy, json, math
from mathutils import Matrix, Vector
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/CasaPatio/Art/Pets'
manifest_path = ROOT / 'Assets/CasaPatio/Art/Modern/manifest.json'
manifest = {i['name']: i for i in json.loads(manifest_path.read_text())['items']}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(ROOT / 'Downloads/Pets/cat/source/model.gltf'))
for action in list(bpy.data.actions):
    bpy.data.actions.remove(action)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in meshes:  # bake the Blockbench hierarchy into world-space vertices
    o.data.transform(o.matrix_world)
    o.parent = None
    o.matrix_world = Matrix.Identity(4)
for o in [o for o in bpy.context.scene.objects if o.type != 'MESH']:
    bpy.data.objects.remove(o, do_unlink=True)


def bounds(objs):
    pts = [v.co for o in objs for v in o.data.vertices]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])


part = lambda prefix: [o for o in meshes if o.name.startswith(prefix)]


def paint_rukia():
    """Repaint the tuxedo coat as Rukia, a blue-point Siamese: cream body that greys towards the hindquarters,
    grey face mask, darker grey ears, legs shading to dark paws, dark grey tail, blue eyes."""
    import numpy as np
    image = bpy.data.images[0]
    w, h = image.size
    src = np.array(image.pixels[:]).reshape(h, w, 4)
    out = src.copy()
    rng = np.random.default_rng(7)
    cream, mask, point, paw = np.array((.84, .78, .70)), np.array((.50, .49, .52)), np.array((.36, .36, .40)), np.array((.24, .24, .28))
    body_lo, body_hi = bounds(part('body'))
    head_lo, head_hi = bounds(part('head'))
    fwd = ((head_lo + head_hi) / 2 - (body_lo + body_hi) / 2); fwd.z = 0; fwd.normalize()
    span = lambda lo, hi: (min((lo.x * fwd.x + lo.y * fwd.y), (hi.x * fwd.x + hi.y * fwd.y)), max((lo.x * fwd.x + lo.y * fwd.y), (hi.x * fwd.x + hi.y * fwd.y)))
    b0, b1 = span(body_lo, body_hi)
    leg_lo, leg_hi = bounds(sum((part(n) for n in ('frontLeg', 'backLeg')), []))
    lateral_axis = fwd.cross(Vector((0, 0, 1)))
    blue, pupil, nose = np.array((.33, .60, .95)), np.array((.07, .07, .10)), np.array((.16, .14, .16))

    def face_layout(name, cell):
        """Front of the head (5 x 4 px) and muzzle (3 x 2 px): [blue|pupil|mask|pupil|blue] eyes, dark nose."""
        col, row, cols, rows = cell
        if name.startswith('head.001') and row == rows - 2:
            if col in (0, cols - 1):
                return blue
            if col in (1, cols - 2):
                return pupil
        if name.startswith('head.002') and row == rows - 1 and col == cols // 2:
            return nose
        return None

    def colour(name, p, face_front):
        if name.startswith('tail'):
            return point * .85
        if name.startswith('head.003') or name.startswith('head.004'):
            return point                                   # ears
        if name.startswith('head.002'):
            return mask * .78                              # muzzle
        if name.startswith('head'):
            if face_front:                                 # mask fades out towards the edges of the face
                c = (head_lo + head_hi) / 2
                d = min(1, (Vector((p.x - c.x, p.y - c.y, (p.z - c.z) * 1.3)).length) / ((head_hi - head_lo).length * .55))
                return mask * (1 - d) + cream * .92 * d
            return cream * .9
        if 'Leg' in name:                                  # legs darken towards the paws
            t = (p.z - leg_lo.z) / max(leg_hi.z - leg_lo.z, 1e-6)
            return paw * (1 - t) + (cream * .75 + point * .25) * t
        t = ((p.x * fwd.x + p.y * fwd.y) - b0) / max(b1 - b0, 1e-6)   # body: 0 at the rump, 1 at the shoulders
        return (cream * .82 + point * .18) * (1 - t) + cream * t

    for o in meshes:
        me = o.data
        uv = me.uv_layers.active.data
        for poly in me.polygons:
            loops = list(poly.loop_indices)
            uvs = [Vector((uv[i].uv.x * w, uv[i].uv.y * h)) for i in loops]
            pts = [me.vertices[me.loops[i].vertex_index].co for i in loops]
            front = poly.normal.dot(fwd) > .7
            lat = [(q - pts[0]).dot(lateral_axis) for q in pts]
            zs = [q.z for q in pts]
            x0, x1 = int(round(min(u.x for u in uvs))), int(round(max(u.x for u in uvs)))
            y0, y1 = int(round(min(u.y for u in uvs))), int(round(max(u.y for u in uvs)))
            if x1 <= x0 or y1 <= y0:
                continue
            # Affine map from texture space to the face, from three of its corners.
            a, b, c = uvs[0], uvs[1], uvs[2]
            m = Matrix(((b.x - a.x, c.x - a.x), (b.y - a.y, c.y - a.y)))
            if abs(m.determinant()) < 1e-9:
                continue
            mi = m.inverted()
            for y in range(y0, y1):
                for x in range(x0, x1):
                    st = mi @ Vector((x + .5 - a.x, y + .5 - a.y))
                    p3 = pts[0] + (pts[1] - pts[0]) * st.x + (pts[2] - pts[0]) * st.y
                    if front and o.name.startswith(('head.001', 'head.002')):
                        cols, rows = x1 - x0, y1 - y0
                        u = ((p3 - pts[0]).dot(lateral_axis) - min(lat)) / max(max(lat) - min(lat), 1e-6)
                        v = (p3.z - min(zs)) / max(max(zs) - min(zs), 1e-6)
                        special = face_layout(o.name, (min(cols - 1, int(u * cols)), min(rows - 1, int(v * rows)), cols, rows))
                        if special is not None:
                            out[y, x, :3] = special
                            continue
                    out[y, x, :3] = np.clip(colour(o.name, p3, front) * (1 + rng.uniform(-.05, .05)), 0, 1)
    image.pixels[:] = out.ravel()


paint_rukia()
body, head, tail = part('body'), part('head'), part('tail')
legs = {n: part(n) for n in ('frontLegL', 'frontLegR', 'backLegL', 'backLegR')}
(blo, bhi), (hlo, hhi) = bounds(body), bounds(head)
centre = (blo + bhi) / 2
forward = ((hlo + hhi) / 2 - centre)
forward.z = 0
forward.normalize()
side = forward.cross(Vector((0, 0, 1)))


def rotate(objs, pivot, axis, degrees):
    m = Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(degrees), 4, axis) @ Matrix.Translation(-pivot)
    for o in objs:
        o.data.transform(m)


# Lying on her side like Minecraft's sleeping cat (and Rukia in the photo): legs stretch out sideways, front legs
# reaching towards the head and hind legs back, each pair slightly staggered; tail flat on the bed; head turned up.
for name, objs in legs.items():
    lo, hi = bounds(objs)
    hip = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, hi.z))
    rotate(objs, hip, side, {'frontLegL': 48, 'frontLegR': 26, 'backLegL': -14, 'backLegR': -34}[name])
import numpy as np
blo, bhi = bounds(body)
rump = Vector(((blo.x + bhi.x) / 2, (blo.y + bhi.y) / 2, 0)) - forward * ((bhi - blo).dot(Vector((abs(forward.x), abs(forward.y), 0))) / 2)
start = rump + Vector((0, 0, (blo.z + bhi.z) / 2))
segments = sorted(tail, key=lambda o: min((v.co - start).length for v in o.data.vertices))
for o in segments:
    pts = np.array([v.co[:] for v in o.data.vertices])
    centre_pt = pts.mean(axis=0)
    axis = Vector(np.linalg.eigh(np.cov((pts - centre_pt).T))[1][:, -1])
    length = float(np.ptp((pts - centre_pt) @ np.array(axis[:])))
    if axis.dot(-forward) < 0:
        axis = -axis
    rot = axis.rotation_difference(-forward).to_matrix().to_4x4()
    target = start - forward * (length / 2)
    o.data.transform(Matrix.Translation(target) @ rot @ Matrix.Translation(-Vector(centre_pt)))
    start = start - forward * (length - .01)
body_centre = (blo + bhi) / 2
rotate(meshes, body_centre, forward, 90)          # roll onto her side
hlo, hhi = bounds(head)
rotate(head, (hlo + hhi) / 2, forward, 50)        # head turned up towards the visitor
blo, bhi = bounds(body)
tlo, thi = bounds(tail)
for o in tail:                                    # tail rests on the bed
    o.data.transform(Matrix.Translation((0, 0, blo.z - tlo.z)))
lo, hi = bounds(meshes)
for o in meshes:
    o.data.transform(Matrix.Translation((0, 0, -lo.z)))


def join(objs, name, pivot):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = obj.data.name = name
    obj.data.transform(Matrix.Translation(-pivot))
    obj.location = pivot
    return obj


hlo, hhi = bounds(head)
neck = Vector(((hlo.x + hhi.x) / 2, (hlo.y + hhi.y) / 2, hlo.z)) - forward * ((hhi - hlo).dot(forward) * .3)
tlo, thi = bounds(tail)
tail_base = max([v.co for o in tail for v in o.data.vertices], key=lambda p: p.dot(forward))
parts = [join(head, 'Head', neck), join(tail, 'Tail', Vector(tail_base)), join(body + sum(legs.values(), []), 'Body', Vector((0, 0, 0)))]
# Scale to a real cat and centre the base on the origin.
lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
bpy.context.view_layer.update()
for o in parts:
    for v in o.data.vertices:
        p = o.matrix_world @ v.co
        lo = Vector(map(min, lo, p)); hi = Vector(map(max, hi, p))
core = [o.matrix_world @ v.co for o in parts if o.name != 'Tail' for v in o.data.vertices]
k = .50 / max(max(p.x for p in core) - min(p.x for p in core), max(p.y for p in core) - min(p.y for p in core))  # head + body of a real cat, tail excluded
offset = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
for o in parts:
    o.data.transform(Matrix.Scale(k, 4))
    o.location = (o.location - offset) * k
# Make the model face -Y like the other catalogue models (front = Unity +Z after export).
yaw = math.atan2(forward.x, -forward.y)
for o in parts:
    o.location = Matrix.Rotation(-yaw, 4, 'Z') @ o.location
    o.data.transform(Matrix.Rotation(-yaw, 4, 'Z'))
image = bpy.data.images[0]
image.filepath_raw = str(OUT / 'pet_cat.png')
image.file_format = 'PNG'
image.save()
bpy.ops.object.select_all(action='DESELECT')
for o in parts:
    o.select_set(True)
    o.data.materials.clear()
    o.data.materials.append(bpy.data.materials.new('pet_cat_m0') if not bpy.data.materials.get('pet_cat_m0') else bpy.data.materials['pet_cat_m0'])
bpy.ops.export_scene.fbx(filepath=str(OUT / 'pet_cat.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', path_mode='STRIP', mesh_smooth_type='FACE')
bpy.context.view_layer.update()
pts = [o.matrix_world @ v.co for o in parts for v in o.data.vertices]
size = [max(p[i] for p in pts) - min(p[i] for p in pts) for i in range(3)]
manifest['pet_cat'] = {'source': 'sketchfab', 'id': 'f1d00e42150f46b18fd4876a252c3e1c', 'label': 'minecraft tuxedo cat, JohnElkes (CC BY 4.0)',
                       'size': [round(size[0], 3), round(size[2], 3), round(size[1], 3)], 'triangles': sum(len(o.data.polygons) * 2 for o in parts),
                       'materials': [{'albedo': 'Assets/CasaPatio/Art/Pets/pet_cat.png', 'normal': None, 'color': [1, 1, 1, 1], 'metallic': 0.0,
                                      'smoothness': 0.08, 'transparent': False, 'emissive': False, 'pixel': True}]}
manifest_path.write_text(json.dumps({'items': [dict(v, name=k) for k, v in sorted(manifest.items())]}, indent=1))
print('CAT', manifest['pet_cat']['size'], [o.name for o in parts])
