"""Minecraft-style pets for Entre Patios: shih tzu (sitting), standard schnauzer (standing), pomeranian (sleeping).

Run with Blender 4.x from the project root:
  blender -b --python Tools/model_pets.py

Every part is a box measured in texture pixels; each face gets its own region of a pixel-art atlas painted here
(fur noise, patches, eyes, nose). The dog is exported as separate Body / Head / Tail objects whose origins sit at
the neck and tail base, so Unity can nod the head and wag the tail. Output: Assets/CasaPatio/Art/Pets/<name>.fbx
plus <name>.png, registered in Assets/CasaPatio/Art/Modern/manifest.json.
"""
import bpy, json, math, random
import numpy as np
from mathutils import Euler, Vector
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/CasaPatio/Art/Pets'
OUT.mkdir(parents=True, exist_ok=True)
manifest_path = ROOT / 'Assets/CasaPatio/Art/Modern/manifest.json'
manifest = {i['name']: i for i in json.loads(manifest_path.read_text())['items']}

# Face frames (outward normal, u axis, v axis) so every face is painted as seen from outside.
FACES = {
    'front': ((0, -1, 0), (1, 0, 0), (0, 0, 1)), 'back': ((0, 1, 0), (-1, 0, 0), (0, 0, 1)),
    'right': ((1, 0, 0), (0, 1, 0), (0, 0, 1)), 'left': ((-1, 0, 0), (0, -1, 0), (0, 0, 1)),
    'top': ((0, 0, 1), (1, 0, 0), (0, 1, 0)), 'bottom': ((0, 0, -1), (1, 0, 0), (0, -1, 0)),
}
AXIS = {(1, 0, 0): 0, (0, 1, 0): 1, (0, 0, 1): 2}


def face_dims(size, face):
    _, u, v = FACES[face]
    return int(size[AXIS[tuple(abs(c) for c in u)]]), int(size[AXIS[tuple(abs(c) for c in v)]])


def fur(w, h, color, rng, spread=.05, speckle=None):
    """Blockbench-style fur: soft pixel noise plus a light top-to-bottom gradient; speckle=(colour, probability)."""
    base = np.array(color, dtype=np.float32)
    shade = np.linspace(.90, 1.06, h)[:, None, None] if h > 1 else np.ones((1, 1, 1))
    px = np.clip(base[None, None, :] * shade * (1 + rng.uniform(-spread, spread, (h, w, 1))), 0, 1)
    if speckle:
        mask = rng.random((h, w)) < speckle[1]
        px[mask] = np.array(speckle[0]) * (1 + rng.uniform(-.05, .05, (mask.sum(), 1)))
    return px


class Atlas:
    """Shelf-packs face rectangles into a square texture."""
    def __init__(self, size=128):
        self.size, self.x, self.y, self.row = size, 0, 0, 0
        self.image = np.zeros((size, size, 4), dtype=np.float32)
        self.image[..., 3] = 1

    def add(self, pixels):
        h, w = pixels.shape[:2]
        if self.x + w > self.size:
            self.x, self.y, self.row = 0, self.y + self.row, 0
        assert self.y + h <= self.size, 'atlas full'
        self.image[self.y:self.y + h, self.x:self.x + w, :3] = pixels
        rect = (self.x / self.size, self.y / self.size, (self.x + w) / self.size, (self.y + h) / self.size)
        self.x += w
        self.row = max(self.row, h)
        return rect


class Dog:
    def __init__(self, name, px, seed):
        self.name, self.px, self.rng = name, px, np.random.default_rng(seed)
        self.atlas = Atlas()
        self.parts = {}  # object name -> list of (verts, faces, uvs)

    def box(self, part, size, center, paint, rotation=(0, 0, 0)):
        """size/center in pixels, relative to the part's pivot. paint(face, w, h) -> (h, w, 3) array, row 0 at the bottom."""
        rot = Euler(tuple(math.radians(a) for a in rotation)).to_matrix()
        verts, quads, uvs = [], [], []
        for face, (n, u, v) in FACES.items():
            w, h = face_dims(size, face)
            u0, v0, u1, v1 = self.atlas.add(paint(face, w, h))
            c = Vector(center) + Vector(n) * (size[AXIS[tuple(abs(x) for x in n)]] / 2)
            hu, hv = Vector(u) * (w / 2), Vector(v) * (h / 2)
            start = len(verts)
            for corner, uv in ((-hu - hv, (u0, v0)), (hu - hv, (u1, v0)), (hu + hv, (u1, v1)), (-hu + hv, (u0, v1))):
                p = rot @ (c + corner - Vector(center)) + Vector(center)
                verts.append(p * self.px)
                uvs.append(uv)
            quads.append((start, start + 1, start + 2, start + 3))
        self.parts.setdefault(part, []).append((verts, quads, uvs))

    def plain(self, color, spread=.09, speckle=None, faces=None):
        """Painter: uniform fur, optionally a different colour on some faces ({'top': color})."""
        return lambda face, w, h: fur(w, h, (faces or {}).get(face, color), self.rng, spread, speckle)

    def build(self, pivots, rotations):
        image = bpy.data.images.new(self.name, self.atlas.size, self.atlas.size)
        image.pixels.foreach_set(self.atlas.image.ravel())
        image.filepath_raw = str(OUT / (self.name + '.png'))
        image.file_format = 'PNG'
        image.save()
        mat = bpy.data.materials.new(self.name + '_m0')
        objects = []
        for part, boxes in self.parts.items():
            mesh = bpy.data.meshes.new(part)
            verts, faces, uvs = [], [], []
            for v, f, uv in boxes:
                faces += [tuple(i + len(verts) for i in q) for q in f]
                verts += v
                uvs += uv
            mesh.from_pydata([tuple(v) for v in verts], [], faces)
            layer = mesh.uv_layers.new()
            for loop in mesh.loops:
                layer.data[loop.index].uv = uvs[loop.vertex_index]
            mesh.materials.append(mat)
            obj = bpy.data.objects.new(part, mesh)
            bpy.context.scene.collection.objects.link(obj)
            obj.location = Vector(pivots.get(part, (0, 0, 0))) * self.px
            obj.rotation_euler = Euler(tuple(math.radians(a) for a in rotations.get(part, (0, 0, 0))))
            objects.append(obj)
        bpy.context.view_layer.update()
        corners = [o.matrix_world @ v.co for o in objects for v in o.data.vertices]
        lo = Vector((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
        hi = Vector((max(c.x for c in corners), max(c.y for c in corners), max(c.z for c in corners)))
        offset = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
        for o in objects:
            o.location -= offset
        bpy.ops.object.select_all(action='DESELECT')
        for o in objects:
            o.select_set(True)
        bpy.ops.export_scene.fbx(filepath=str(OUT / (self.name + '.fbx')), use_selection=True, object_types={'MESH'},
                                 apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                                 path_mode='STRIP', mesh_smooth_type='FACE')
        size = hi - lo
        manifest[self.name] = {'source': 'own', 'id': self.name, 'label': 'Modelado propio estilo Minecraft (Tools/model_pets.py)',
                               'size': [round(size.x, 3), round(size.z, 3), round(size.y, 3)], 'triangles': sum(len(o.data.polygons) * 2 for o in objects),
                               'materials': [{'albedo': str((OUT / (self.name + '.png')).relative_to(ROOT)), 'normal': None, 'color': [1, 1, 1, 1],
                                              'metallic': 0.0, 'smoothness': 0.08, 'transparent': False, 'emissive': False, 'pixel': True}]}
        print('PET', self.name, manifest[self.name]['size'], [o.name for o in objects])


def eyes(px, w, h, row, color_eye, gap, closed=False, highlight=None):
    """Two eyes on a face; closed eyes are 2-pixel lines."""
    c = w // 2
    for x in (c - gap // 2 - 2, c + (gap + 1) // 2):
        if closed:
            px[row, x:x + 2] = color_eye
        else:
            px[row:row + 2, x:x + 2] = color_eye
            if highlight is not None:
                px[row + 1, x + 1] = highlight


BLACK, EYE, WHITE = (0.05, 0.04, 0.04), (0.10, 0.06, 0.04), (0.93, 0.92, 0.88)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def paint(dog, color, faces=None, edit=None, spread=.05, speckle=None):
    """Painter with optional per-face colours and a per-face edit(face, px) for details (eyes, nose, patches)."""
    def painter(face, w, h):
        px = fur(w, h, (faces or {}).get(face, color), dog.rng, spread, speckle)
        if edit:
            edit(face, px)
        return px
    return painter


# Designs follow JessDragon12's Blockbench dogs (reference only; their files are not downloadable), rebuilt here.

# ---------- Standard schnauzer, standing at the entrance: salt-and-pepper grey, white brows, beard and socks. ----------
reset()
d = Dog('pet_schnauzer', .024, 5)
grey, grey_dark, white, eye = (0.62, 0.62, 0.64), (0.47, 0.47, 0.50), (0.93, 0.91, 0.90), (0.42, 0.62, 0.66)
def chest(face, px):
    h, w = px.shape[:2]
    if face == 'front':
        px[:h - 3, 1:w - 1] = np.array(white) * .97
d.box('Body', (8, 13, 8), (0, 0, 13), paint(d, grey, {'top': grey_dark}, chest))
def sock(face, px):
    if face in ('front', 'back', 'left', 'right'):
        px[:4] = np.array(white) * (1 + d.rng.uniform(-.03, .03, (4, px.shape[1], 1)))
    elif face == 'bottom':
        px[:] = white
for x in (-2.5, 2.5):
    for y in (-4.5, 4.5):
        d.box('Body', (3, 3, 9), (x, y, 4.5), paint(d, grey, edit=sock))
def schnauzer_face(face, px):
    h, w = px.shape[:2]
    if face == 'front':
        px[h - 2, :] = white                                  # eyebrow band
        for x in (1, w - 3):
            px[h - 4:h - 2, x:x + 2] = eye                    # light blue eyes
            px[h - 4, x + (1 if x > 1 else 0)] = (0.20, 0.25, 0.27)
    if face in ('left', 'right'):
        px[:2, :] = white
d.box('Head', (8, 7, 7), (0, -3.5, 3), paint(d, grey, {'top': grey_dark}, schnauzer_face))
def muzzle(face, px):
    h, w = px.shape[:2]
    if face == 'front':
        px[h - 1, w // 2 - 2:w // 2 + 1] = (0.13, 0.12, 0.13)   # nose
        px[h - 2, w // 2 - 1] = (0.30, 0.29, 0.30)
        px[1, w // 2 - 1:w // 2 + 1] = (0.80, 0.78, 0.77)
d.box('Head', (6, 4, 5), (0, -9, 0.5), paint(d, white, edit=muzzle))
for x in (-2.5, 2.5):
    d.box('Head', (3, 3, 1), (x, -2, 7), paint(d, grey_dark), rotation=(25, 0, 15 if x > 0 else -15))
d.box('Tail', (2, 2, 6), (0, 0, 3), paint(d, grey, {'top': grey_dark}), rotation=(-20, 0, 0))
d.build({'Body': (0, 0, 0), 'Head': (0, -6.5, 15), 'Tail': (0, 6.5, 16)}, {})

# ---------- Shih tzu (long-haired), lying on the sofa: white body under long brown side curtains, long streaked ears,
# topknot with an orange bow, white blaze, white muzzle with a big black nose, plumed tail over the back. ----------
reset()
d = Dog('pet_shihtzu', .03, 3)
white, brown, mauve, bow = (0.97, 0.93, 0.92), (0.43, 0.24, 0.19), (0.56, 0.40, 0.39), (0.98, 0.58, 0.16)
def hair(base, tip=None, along='v'):
    """Long hair: per-strand streaks plus a light gradient towards the tips."""
    def painter(face, w, h):
        cols = 1 + d.rng.uniform(-.13, .10, (1, w, 1)) if along == 'v' else 1 + d.rng.uniform(-.13, .10, (h, 1, 1))
        px = np.clip(np.array(base)[None, None, :] * cols * (1 + d.rng.uniform(-.03, .03, (h, w, 1))), 0, 1)
        if tip is not None and face not in ('top', 'bottom') and h > 2:
            t = np.linspace(1, 0, h)[:, None, None] ** 2          # lighter ends at the bottom of the hair
            px = px * (1 - t * .55) + np.array(tip)[None, None, :] * t * .55
        return px
    return painter
# Body and legs (white), then the coat.
d.box('Body', (8, 12, 6), (0, 0, 4), paint(d, white))
for x in (-2.3, 2.3):
    d.box('Body', (3, 5, 2), (x, -7.5, 1), paint(d, white))           # front paws stretched forward
    d.box('Body', (3, 5, 3), (x * 1.25, 3.5, 1.5), paint(d, white))   # hind legs tucked beside the body
d.box('Body', (9, 11, 1.5), (0, .8, 7.6), hair(brown, along='h'))     # saddle over the back
for x in (-4.6, 4.6):
    d.box('Body', (1.2, 10, 6.5), (x, 1.2, 5.1), hair(brown, mauve))   # long curtains down the sides
def shih_face(face, px):
    h, w = px.shape[:2]
    if face == 'front':
        px[:, w // 2 - 1:w // 2 + 1] = white                       # blaze
        px[:3, 1:w - 1] = white
        for x in (1, w - 3):
            px[3:5, x:x + 2] = (0.07, 0.05, 0.05)
            px[4, x + (1 if x > 1 else 0)] = (0.85, 0.82, 0.82)        # catch light
d.box('Head', (8, 7, 7), (0, -2, 3), paint(d, brown, {'bottom': white}, shih_face))
def shih_muzzle(face, px):
    h, w = px.shape[:2]
    if face == 'front':
        px[h - 2:, w // 2 - 1:w // 2 + 2] = (0.06, 0.05, 0.06)         # big black nose
        px[0, w // 2 - 1:w // 2 + 2] = (0.35, 0.22, 0.22)              # mouth
    if face == 'top':
        px[:2, w // 2 - 1:w // 2 + 2] = (0.06, 0.05, 0.06)
d.box('Head', (5, 3, 3), (0, -6.5, .8), paint(d, white, edit=shih_muzzle))
d.box('Head', (7, 8, 3), (0, .3, 7.8), hair(brown, along='h'))         # topknot swept back
def ribbon(face, px):
    h, w = px.shape[:2]
    px[:, w // 2 - 1:w // 2 + 1] = np.array(bow) * .75                 # knot
d.box('Head', (7.4, 1.2, 1.5), (0, -3.5, 6.9), paint(d, bow, edit=ribbon, spread=.03))
for x in (-4.9, 4.9):
    d.box('Head', (2, 4, 10), (x, -1.2, -.6), hair(brown, mauve))       # long ears falling past the chin
d.box('Tail', (4, 4, 7), (0, -1.2, 2.6), hair(brown, mauve), rotation=(-50, 0, 0))   # plume arching up and over the back
d.build({'Body': (0, 0, 0), 'Head': (0, -6, 8), 'Tail': (0, 5.5, 7.5)}, {})

# ---------- Pomeranian, asleep and curled up: light orange, cream face and plume, closed eyes. ----------
reset()
d = Dog('pet_pomeranian', .028, 9)
orange, orange_dark, cream = (0.93, 0.68, 0.42), (0.80, 0.52, 0.28), (0.98, 0.86, 0.66)
d.box('Body', (7, 9, 5), (0, 0, 3.5), paint(d, orange, {'top': orange_dark}))
d.box('Body', (9, 3, 6), (0, -4.5, 4), paint(d, orange, {'front': cream}))     # mane
for x in (-1.5, 1.5):
    d.box('Body', (2, 4, 2), (x, -6.5, 1), paint(d, cream))                 # front paws
    d.box('Body', (2, 3, 2), (x * 2.3, 3, 1), paint(d, orange))             # hind legs tucked
def pom_face(face, px):
    h, w = px.shape[:2]
    if face == 'front':
        px[:h // 2 + 1, 1:w - 1] = cream
        for x in (0, w - 2):
            px[h - 3, x:x + 2] = (0.20, 0.12, 0.08)                         # closed eyes
d.box('Head', (6, 5, 5), (0, -2.5, 0), paint(d, orange, {'top': orange_dark}, pom_face))
def pom_muzzle(face, px):
    h, w = px.shape[:2]
    if face == 'front':
        px[h - 1, w // 2] = (0.12, 0.08, 0.06)
d.box('Head', (3, 2, 2), (0, -6, -1.5), paint(d, cream, edit=pom_muzzle))
for x in (-2, 2):
    d.box('Head', (2, 1, 2), (x, -1, 3.5), paint(d, orange_dark))
d.box('Tail', (5, 5, 4), (0, 0.5, 1.5), paint(d, cream, {'bottom': orange}))
d.build({'Body': (0, 0, 0), 'Head': (0, -5, 4), 'Tail': (1.5, 4, 5)}, {'Head': (8, 0, -18), 'Tail': (0, 0, 25)})

manifest_path.write_text(json.dumps({'items': [dict(v, name=k) for k, v in sorted(manifest.items())]}, indent=1))
