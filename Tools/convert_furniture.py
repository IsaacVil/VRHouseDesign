"""Convert downloaded furniture (Downloads/ModernFurniture) into Quest-ready FBX files.

Run with Blender 4.x from the project root:
  blender -b --python Tools/convert_furniture.py [-- name1 name2 ...]

Each model is joined into one mesh, decimated to the catalog face budget, placed with its base
centred on the origin, and exported to Assets/CasaPatio/Art/Modern/<name>.fbx. Textures are
down-scaled into Art/Modern/Textures and described in Art/Modern/manifest.json, which
BuildCasaPatio.cs uses to create URP materials (albedo, normal map, metallic, smoothness).
"""
import bpy, json, sys
import numpy as np
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / 'Downloads/ModernFurniture'
OUT = ROOT / 'Assets/CasaPatio/Art/Modern'
TEX = OUT / 'Textures'
TEX.mkdir(parents=True, exist_ok=True)
catalog = json.loads((ROOT / 'Tools/modern_furniture.json').read_text())['items']
only = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
manifest_path = OUT / 'manifest.json'
# Stored as a list for Unity's JsonUtility; handled here as a dictionary keyed by name.
manifest = {i['name']: i for i in json.loads(manifest_path.read_text())['items']} if manifest_path.exists() else {}


def linked_image(socket):
    """Image feeding a socket, following through separate/normal-map nodes."""
    if not socket or not socket.is_linked:
        return None
    node = socket.links[0].from_node
    if node.type == 'TEX_IMAGE':
        return node.image
    for s in node.inputs:
        if s.is_linked:
            image = linked_image(s)
            if image:
                return image
    return None


def save_image(image, path, size, keep_alpha):
    copy = image.copy()
    w, h = copy.size
    if max(w, h) > size:
        copy.scale(max(1, w * size // max(w, h)), max(1, h * size // max(w, h)))
    copy.filepath_raw = str(path)
    copy.file_format = 'PNG' if keep_alpha else 'JPEG'
    copy.save()
    bpy.data.images.remove(copy)
    return str(path.relative_to(ROOT))


def channel_mean(image, channel):
    pixels = np.empty(len(image.pixels), dtype=np.float32)
    image.pixels.foreach_get(pixels)
    return float(pixels.reshape(-1, 4)[:, channel].mean())


def convert(item):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    name = item['name']
    source = SRC / (name + '.glb') if item['source'] in ('abo', 'polypizza') else SRC / name / (item['id'] + '.gltf')
    bpy.ops.import_scene.gltf(filepath=str(source))
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    for o in [o for o in bpy.context.scene.objects if o.type != 'MESH']:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    mesh = obj.data
    triangles = sum(len(p.vertices) - 2 for p in mesh.polygons)
    if triangles > item['faces']:
        modifier = obj.modifiers.new('decimate', 'DECIMATE')
        modifier.ratio = item['faces'] / triangles
        modifier.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    co = np.empty(len(mesh.vertices) * 3, dtype=np.float64)
    mesh.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3)
    lo, hi = co.min(axis=0), co.max(axis=0)
    offset = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]])
    mesh.vertices.foreach_set('co', (co - offset).ravel())
    mesh.update()
    size = hi - lo  # Blender X = width, Y = depth, Z = height
    materials = []
    for index, material in enumerate(mesh.materials):
        entry = {'albedo': None, 'normal': None, 'color': [1, 1, 1, 1], 'metallic': 0.0, 'smoothness': 0.3, 'transparent': False}
        bsdf = next((n for n in material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if material and material.use_nodes else None
        if bsdf:
            base = bsdf.inputs['Base Color']
            entry['color'] = list(base.default_value) if not base.is_linked else [1, 1, 1, 1]
            alpha = bsdf.inputs['Alpha']
            entry['transparent'] = alpha.is_linked or alpha.default_value < 0.99
            if not alpha.is_linked:
                entry['color'][3] = alpha.default_value
            albedo = linked_image(base)
            if albedo:
                entry['albedo'] = save_image(albedo, TEX / f'{name}_{index}_albedo.{"png" if entry["transparent"] else "jpg"}', item['tex'], entry['transparent'])
            normal = linked_image(bsdf.inputs['Normal'])
            if normal:
                entry['normal'] = save_image(normal, TEX / f'{name}_{index}_normal.jpg', item['tex'], False)
            rough = linked_image(bsdf.inputs['Roughness'])
            metal = linked_image(bsdf.inputs['Metallic'])
            # glTF packs roughness in G and metallic in B; Poly Haven ships a separate roughness map.
            roughness = channel_mean(rough, 1 if item['source'] == 'abo' else 0) if rough else bsdf.inputs['Roughness'].default_value
            entry['metallic'] = round(channel_mean(metal, 2) if metal else bsdf.inputs['Metallic'].default_value, 3)
            entry['smoothness'] = round(min(0.85, max(0.05, 1 - roughness)), 3)
        if material:
            material.name = f'{name}_m{index}'
        materials.append(entry)
    bpy.ops.export_scene.fbx(filepath=str(OUT / (name + '.fbx')), use_selection=True, object_types={'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE', use_mesh_modifiers=True)
    manifest[name] = {'source': item['source'], 'id': item['id'], 'label': item['label'],
                      'size': [round(float(size[0]), 3), round(float(size[2]), 3), round(float(size[1]), 3)],
                      'triangles': sum(len(p.vertices) - 2 for p in mesh.polygons), 'materials': materials}
    print('CONVERTED', name, manifest[name]['size'], manifest[name]['triangles'], 'tris', len(materials), 'materials')


for item in catalog:
    if not only or item['name'] in only:
        convert(item)
manifest_path.write_text(json.dumps({'items': [dict(v, name=k) for k, v in sorted(manifest.items())]}, indent=1))
