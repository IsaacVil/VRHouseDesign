"""Model the modern fixtures that the free furniture libraries do not provide.

Run with Blender 4.x from the project root:
  blender -b --python Tools/model_fixtures.py

Outputs FBX files to Assets/CasaPatio/Art/Modern and adds them to manifest.json, using the same
conventions as convert_furniture.py: real-world metres, base centred on the origin, front facing -Y.
"""
import bpy, bmesh, json, math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/CasaPatio/Art/Modern'
manifest_path = OUT / 'manifest.json'
# Stored as a list for Unity's JsonUtility; handled here as a dictionary keyed by name.
manifest = {i['name']: i for i in json.loads(manifest_path.read_text())['items']} if manifest_path.exists() else {}

# Finishes: colour (linear), metallic, smoothness, transparent.
FINISH = {
    'ceramic': ([0.92, 0.92, 0.90, 1], 0.0, 0.82, False),
    'chrome': ([0.80, 0.80, 0.80, 1], 1.0, 0.86, False),
    'black_metal': ([0.03, 0.03, 0.03, 1], 0.8, 0.55, False),
    'steel': ([0.62, 0.62, 0.60, 1], 1.0, 0.62, False),
    'white_enamel': ([0.88, 0.89, 0.89, 1], 0.0, 0.70, False),
    'dark_glass': ([0.02, 0.025, 0.03, 0.85], 0.0, 0.92, True),
    'smoked_glass': ([0.25, 0.30, 0.32, 0.45], 0.0, 0.92, True),
    'quartz': ([0.86, 0.85, 0.82, 1], 0.0, 0.55, False),
    'graphite': ([0.06, 0.065, 0.07, 1], 0.0, 0.35, False),
    'switch_white': ([0.86, 0.86, 0.84, 1], 0.0, 0.45, False),
    'lamp_glow': ([0.95, 0.92, 0.85, 1], 0.0, 0.3, False),
    'cloud': ([1, 1, 1, 1], 0.0, 0.0, False),
}
EMISSIVE = {'lamp_glow'}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    return m


def rounded_box(name, size, location, radius, finish, segments=5, taper=1.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if taper != 1.0:  # narrow the bottom face, e.g. wall-hung toilet bowl
        for v in obj.data.vertices:
            if v.co.z < 0:
                v.co.x *= taper
                v.co.y = (v.co.y + size[1] / 2) * taper - size[1] / 2
    if radius > 0:
        bevel = obj.modifiers.new('bevel', 'BEVEL')
        bevel.width = radius
        bevel.segments = segments
        bevel.limit_method = 'NONE'
        bpy.ops.object.modifier_apply(modifier='bevel')
    obj.data.materials.append(material(finish))
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj


def cylinder(name, radius, depth, location, finish, vertices=32, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(material(finish))
    for p in obj.data.polygons:
        p.use_smooth = len(p.vertices) == 4
    return obj


def carve(target, cutter):
    boolean = target.modifiers.new('carve', 'BOOLEAN')
    boolean.operation = 'DIFFERENCE'
    boolean.solver = 'EXACT'
    boolean.object = cutter
    bpy.context.view_layer.objects.active = target
    bpy.ops.object.modifier_apply(modifier='carve')
    bpy.data.objects.remove(cutter, do_unlink=True)


def pipe(name, points, radius, finish):
    """Tube following a polyline with rounded bends (faucets)."""
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = radius
    curve.bevel_resolution = 4
    curve.resolution_u = 8
    spline = curve.splines.new('BEZIER')
    spline.bezier_points.add(len(points) - 1)
    for point, co in zip(spline.bezier_points, points):
        point.co = co
        point.handle_left_type = point.handle_right_type = 'AUTO'
    curve.use_fill_caps = True
    obj = bpy.data.objects.new(name, curve)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target='MESH')
    obj = bpy.context.object
    obj.data.materials.append(material(finish))
    return obj


def export(name):
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    xs = [v.co.x for v in obj.data.vertices]; ys = [v.co.y for v in obj.data.vertices]; zs = [v.co.z for v in obj.data.vertices]
    offset = ((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, min(zs))
    for v in obj.data.vertices:
        v.co.x -= offset[0]; v.co.y -= offset[1]; v.co.z -= offset[2]
    finishes = [m.name for m in obj.data.materials]
    for i, m in enumerate(obj.data.materials):
        m.name = f'{name}_m{i}'
    bpy.ops.export_scene.fbx(filepath=str(OUT / (name + '.fbx')), use_selection=True, object_types={'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             path_mode='STRIP', mesh_smooth_type='FACE')
    manifest[name] = {
        'source': 'own', 'id': name, 'label': 'Modelado propio (Tools/model_fixtures.py)',
        'size': [round(max(xs) - min(xs), 3), round(max(zs) - min(zs), 3), round(max(ys) - min(ys), 3)],
        'triangles': sum(len(p.vertices) - 2 for p in obj.data.polygons),
        'materials': [{'albedo': None, 'normal': None, 'color': FINISH[f][0], 'metallic': FINISH[f][1],
                       'smoothness': FINISH[f][2], 'transparent': FINISH[f][3], 'emissive': f in EMISSIVE} for f in finishes]}
    print('MODELED', name, manifest[name]['size'], manifest[name]['triangles'], 'tris')


# Back-to-wall floor-standing toilet: tapered rounded pedestal, closed seat and lid; back face (+Y) on the wall.
reset()
rounded_box('bowl', (0.36, 0.56, 0.40), (0, 0, 0.20), 0.07, 'ceramic', taper=0.72)
rounded_box('seat', (0.355, 0.50, 0.025), (0, -0.025, 0.4125), 0.012, 'ceramic', segments=3)
rounded_box('lid', (0.345, 0.47, 0.02), (0, -0.03, 0.435), 0.012, 'ceramic', segments=3)
rounded_box('hinge', (0.22, 0.05, 0.035), (0, 0.255, 0.43), 0.012, 'chrome', segments=3)
export('toilet')

# Rectangular vessel basin with a drain.
reset()
basin = rounded_box('basin', (0.50, 0.38, 0.13), (0, 0, 0.065), 0.04, 'ceramic')
cut = rounded_box('cut', (0.45, 0.33, 0.13), (0, 0, 0.145), 0.035, 'ceramic')
carve(basin, cut)
cylinder('drain', 0.022, 0.004, (0, 0, 0.021), 'chrome')
export('vessel_sink')

# Tall matte-black basin mixer.
reset()
cylinder('base', 0.026, 0.02, (0, 0, 0.01), 'black_metal')
pipe('spout', [(0, 0, 0.01), (0, 0, 0.27), (0, -0.05, 0.31), (0, -0.16, 0.30)], 0.014, 'black_metal')
cylinder('lever', 0.008, 0.08, (0.035, 0, 0.22), 'black_metal', rotation=(0, math.radians(90), 0))
export('faucet_bath')

# Kitchen counter section with an undermount stainless basin (0.90 x 0.62 x 0.04 slab).
reset()
slab = rounded_box('slab', (0.90, 0.62, 0.04), (0, 0, 0.02), 0.004, 'quartz', segments=2)
hole = rounded_box('hole', (0.66, 0.42, 0.10), (0, 0.02, 0.02), 0.03, 'quartz')
carve(slab, hole)
tub = rounded_box('tub', (0.68, 0.44, 0.22), (0, 0.02, -0.11), 0.03, 'steel')
inside = rounded_box('inside', (0.66, 0.42, 0.22), (0, 0.02, -0.095), 0.025, 'steel')
carve(tub, inside)
cylinder('drain', 0.045, 0.004, (0, 0.02, -0.199), 'black_metal')
export('counter_sink')

# Pull-down kitchen mixer, matte black.
reset()
cylinder('base', 0.03, 0.03, (0, 0, 0.015), 'black_metal')
pipe('spout', [(0, 0, 0.02), (0, 0, 0.36), (0, -0.08, 0.44), (0, -0.20, 0.40), (0, -0.23, 0.30)], 0.016, 'black_metal')
cylinder('lever', 0.009, 0.10, (0.045, 0, 0.12), 'black_metal', rotation=(0, math.radians(80), 0))
export('faucet_kitchen')

# Large-capacity front-loading washer (0.70 x 0.72 x 1.00 m): rounded white body, chrome door ring, smoked glass, control strip.
reset()
rounded_box('body', (0.70, 0.72, 1.00), (0, 0, 0.50), 0.035, 'white_enamel')
rounded_box('panel', (0.66, 0.01, 0.12), (0, -0.362, 0.90), 0.004, 'graphite', segments=2)
bpy.ops.mesh.primitive_torus_add(major_radius=0.23, minor_radius=0.03, location=(0, -0.366, 0.48), rotation=(math.radians(90), 0, 0))
ring = bpy.context.object
ring.data.materials.append(material('chrome'))
for p in ring.data.polygons:
    p.use_smooth = True
cylinder('glass', 0.22, 0.012, (0, -0.362, 0.48), 'smoked_glass', rotation=(math.radians(90), 0, 0))
cylinder('knob', 0.035, 0.02, (0.24, -0.37, 0.90), 'chrome', rotation=(math.radians(90), 0, 0))
export('washer')

# Countertop blender: motor base, smoked jar and lid.
reset()
rounded_box('motor', (0.17, 0.19, 0.13), (0, 0, 0.065), 0.025, 'graphite')
cylinder('collar', 0.065, 0.03, (0, 0, 0.145), 'black_metal')
bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=0.06, radius2=0.085, depth=0.24, location=(0, 0, 0.28))
jar = bpy.context.object
jar.data.materials.append(material('smoked_glass'))
for p in jar.data.polygons:
    p.use_smooth = len(p.vertices) == 4
cylinder('lid', 0.088, 0.025, (0, 0, 0.412), 'graphite')
export('kitchen_blender')

# Two-gang wall plate: rocker switch (top) and dimmer knob (bottom). Moving parts are separate models.
reset()
rounded_box('plate', (0.086, 0.009, 0.15), (0, 0, 0.075), 0.004, 'switch_white', segments=3)
export('switch_plate')
reset()
rounded_box('rocker', (0.040, 0.010, 0.050), (0, 0, 0.025), 0.004, 'switch_white', segments=3)
export('switch_rocker')
reset()
cylinder('knob', 0.017, 0.016, (0, 0, 0.017), 'steel', rotation=(math.radians(90), 0, 0))
rounded_box('mark', (0.003, 0.004, 0.012), (0, -0.009, 0.026), 0.0, 'graphite')
export('dimmer_knob')

# Wall sconce for terraces and patios: black cylinder with glowing ends (up/down light).
reset()
cylinder('body', 0.045, 0.16, (0, 0, 0.08), 'black_metal')
cylinder('top', 0.040, 0.006, (0, 0, 0.163), 'lamp_glow')
cylinder('bottom', 0.040, 0.006, (0, 0, -0.003), 'lamp_glow')
rounded_box('arm', (0.03, 0.08, 0.03), (0, 0.06, 0.08), 0.005, 'black_metal', segments=2)
export('wall_sconce')

# Garden bollard: graphite post with a glowing band near the top.
reset()
rounded_box('post', (0.12, 0.12, 0.50), (0, 0, 0.25), 0.01, 'graphite', segments=2)
rounded_box('band', (0.105, 0.105, 0.08), (0, 0, 0.55), 0.004, 'lamp_glow', segments=2)
rounded_box('cap', (0.13, 0.13, 0.03), (0, 0, 0.605), 0.008, 'graphite', segments=2)
export('bollard')

# Low-poly clouds: clusters of flat-shaded icospheres.
import random
random.seed(11)
for variant in range(3):
    reset()
    puffs = random.randint(5, 8)
    for k in range(puffs):
        r = random.uniform(1.6, 3.2)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r, location=(k * 2.2 - puffs * 1.1 + random.uniform(-.6, .6), random.uniform(-1.5, 1.5), r * 0.55 + random.uniform(0, .8)))
        puff = bpy.context.object
        puff.scale = (1, 1, 0.72)
        puff.data.materials.append(material('cloud'))
    export('cloud_' + 'abc'[variant])

manifest_path.write_text(json.dumps({'items': [dict(v, name=k) for k, v in sorted(manifest.items())]}, indent=1))
