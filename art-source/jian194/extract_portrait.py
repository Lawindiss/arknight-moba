"""Extract Jian's unchanged native E0 art and a deterministic head/shoulder crop.

Requires the existing tools/ark_spine_export.py Unity bundle decoder, UnityPy,
and Pillow. Run with --ab-root <AB/Windows>. Never writes game/ or other heroes.
"""
from pathlib import Path
import argparse, hashlib, io, json, sys

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / 'tools'))
import ark_spine_export as ark
from PIL import Image

def sha(data):
    return hashlib.sha256(data).hexdigest()

def main():
    cli = argparse.ArgumentParser()
    cli.add_argument('--ab-root', required=True)
    cli.add_argument('--out', default=str(HERE))
    args = cli.parse_args()
    root, out = Path(args.ab_root), Path(args.out).resolve()
    out.mkdir(parents=True, exist_ok=True)
    relative = 'chararts/char_4116_blkkgt.ab'
    source = root / relative
    env = ark.UnityPy.load(str(source))
    matches = [o for o in env.objects if o.type.name == 'Texture2D'
               and o.read().m_Name == 'char_4116_blkkgt_1']
    assert len(matches) == 1, 'One original E0 Texture2D required'
    obj, data = matches[0], matches[0].read()
    original = data.image.convert('RGBA')
    assert original.size == (1532, 1532)
    # Integer source pixels, not the obsolete 180px whole-body thumbnail.
    crop = [590, 87, 896, 393]
    avatar = original.crop(crop).resize((256, 256), Image.Resampling.LANCZOS)
    files = []
    for role, image in [('portrait', original), ('avatar', avatar)]:
        buffer = io.BytesIO()
        image.save(buffer, format='PNG')
        raw = buffer.getvalue()
        file = sha(raw) + '.png'
        (out / file).write_bytes(raw)
        alpha = image.getchannel('A')
        solid = alpha.point(lambda a: 255 if a >= 128 else 0)
        files.append(dict(role=role, file=file, path='art-source/jian194/' + file,
                          url='assets/' + file, sha256=sha(raw), bytes=len(raw),
                          mime='image/png', width=image.width, height=image.height,
                          alphaBounds=list(alpha.getbbox()),
                          opaqueBounds=list(solid.getbbox()),
                          opaquePixels=sum(alpha.histogram()[128:])))
    metadata = dict(schemaVersion=1, hero='jian', originalPose='E0',
                    source=dict(bundle=relative, bytes=source.stat().st_size,
                                sha256=sha(source.read_bytes()),
                                texture=data.m_Name, pathID=str(obj.path_id),
                                rawObjectSHA256=sha(obj.get_raw_data()),
                                width=1532, height=1532), files=files,
                    crop=dict(avatarSourcePixels=crop, method='integer crop and Lanczos downsample; no repaint, AI, sharpening, or upscale',
                              sourceEye=[731, 225], sourceFace=[682, 195, 781, 299],
                              sourceHead=[615, 110, 870, 342]),
                    avatarMeta=dict(w=256, h=256, eye=[118, 115], face=83,
                                    weight=1, nativeAvatar=True),
                    deploymentFocal=[47.6, 0, 1.12],
                    draftPortraitPosition='47.6% 0%')
    (out / 'portrait-assets.json').write_text(json.dumps(metadata, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(files=files, source=metadata['source']), ensure_ascii=False))

if __name__ == '__main__':
    main()
