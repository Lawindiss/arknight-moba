"""Export the unchanged original Texas2 dorm Move rig for game locomotion.

Run with the installed UnityPy/lz4 decoder environment. Only writes --out.
The complete battle rig is retained for attacks, casts, idle, and death.
"""
from pathlib import Path
import argparse, hashlib, io, json, sys

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1] / 'tools'))
import ark_spine_export as ark

def sha(b): return hashlib.sha256(b).hexdigest()

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--ab-root', type=Path, default=ark.ROOT)
    ap.add_argument('--out', type=Path, default=HERE)
    args = ap.parse_args()
    out = args.out.resolve()
    (out / 'walk').mkdir(parents=True, exist_ok=True)
    relative = 'chararts/char_1028_texas2.ab'
    bundle = args.ab_root / relative
    native = ark.UnityPy.load(str(bundle))
    name = 'build_char_1028_texas2'
    files = []
    for role, extension, typ, object_name, mime in [
        ('atlas', '.atlas', 'TextAsset', name + '.atlas', 'text/plain'),
        ('skel', '.skel', 'TextAsset', name + '.skel', 'application/octet-stream'),
        ('png', '.png', 'Texture2D', name, 'image/png'),
    ]:
        objects = [o for o in native.objects if o.type.name == typ
                   and o.read().m_Name == object_name]
        assert len(objects) == 1, (role, len(objects))
        obj = objects[0]
        data = obj.read()
        if typ == 'TextAsset':
            raw = data.m_Script
            raw = bytes(raw) if isinstance(raw, (bytes, bytearray)) else raw.encode('utf-8', 'surrogateescape')
            extra = {}
        else:
            image = data.image.convert('RGBA')
            stream = io.BytesIO()
            image.save(stream, format='PNG')
            raw = stream.getvalue()
            extra = {'width': image.width, 'height': image.height,
                     'pixelSHA256': sha(image.tobytes()),
                     'textureDataSHA256': sha(bytes(data.get_image_data()))}
        digest = sha(raw)
        filename = digest + extension
        (out / 'walk' / filename).write_bytes(raw)
        files.append({'role': role, 'file': filename, 'url': 'assets/' + filename,
                      'path': 'walk/' + filename, 'mime': mime, 'bytes': len(raw),
                      'sha256': digest, 'nativeObject': object_name,
                      'pathID': str(obj.path_id), **extra})
    result = {'hero': 'texas2', 'modelKey': 'texas194Walk',
              'nativeName': name, 'bundle': relative,
              'bundleSHA256': sha(bundle.read_bytes()), 'files': files,
              'model': {row['role']: row['url'] for row in files},
              'animation': 'Move', 'syntheticAnimation': False,
              'format': 'Unchanged native Spine/atlas plus decoded original Texture2D RGBA; no new animation frames.'}
    (out / 'walk-assets.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps({'files': len(files), 'model': result['model'], 'bundleSHA256': result['bundleSHA256']}))

if __name__ == '__main__': main()
