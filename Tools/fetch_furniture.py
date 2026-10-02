"""Download the modern furniture catalog (Tools/modern_furniture.json) into Downloads/ModernFurniture.

Sources are free: Amazon Berkeley Objects (CC BY-NC 4.0), Poly Haven (CC0) and Quaternius via Poly Pizza (CC0).
Run from the project root: python3 Tools/fetch_furniture.py
"""
import json, re, urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Downloads/ModernFurniture'
ABO = 'https://amazon-berkeley-objects.s3.amazonaws.com/3dmodels/original/'
HEADERS = {'User-Agent': 'EntrePatios-VR-course-project/1.0'}  # Poly Haven rejects the default Python agent


def open_url(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers=HEADERS))


def fetch(url, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.exists() and path.stat().st_size > 0:
        return
    path.write_bytes(open_url(url).read())


for item in json.loads((ROOT / 'Tools/modern_furniture.json').read_text())['items']:
    if item['source'] == 'polypizza':
        # Poly Pizza (Quaternius, CC0): the model page links its .glb on static.poly.pizza.
        page = open_url('https://poly.pizza/m/' + item['id']).read().decode('utf8', 'ignore')
        fetch(re.search(r'https://static\.poly\.pizza/[0-9a-f-]+\.glb', page).group(0), OUT / (item['name'] + '.glb'))
    elif item['source'] == 'abo':
        # ABO files live under a folder named after the last character of the id.
        fetch(ABO + item['id'][-1] + '/' + item['id'] + '.glb', OUT / (item['name'] + '.glb'))
    else:
        files = json.load(open_url('https://api.polyhaven.com/files/' + item['id']))
        gltf = files['gltf']['1k']['gltf']
        folder = OUT / item['name']
        fetch(gltf['url'], folder / (item['id'] + '.gltf'))
        for relative, info in gltf['include'].items():
            fetch(info['url'], folder / relative)
    print('OK', item['name'])
