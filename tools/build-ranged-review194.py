"""Lossless contact sheets for human review; never scores or approves a frame."""
from pathlib import Path
from PIL import Image, ImageDraw
import argparse, json, hashlib

p = argparse.ArgumentParser()
p.add_argument('--directory', required=True)
p.add_argument('--hero', required=True)
p.add_argument('--times', default='0.7,0.7,0.7,0.5')
p.add_argument('--out-directory')
a = p.parse_args(); folder = Path(a.directory).resolve()
output_folder = Path(a.out_directory).resolve() if a.out_directory else folder
output_folder.mkdir(parents=True, exist_ok=True)
times = a.times.split(','); assert len(times) == 4
for side in ['local', 'remote']:
    chosen = []
    for phase, time in zip(['basic', 'Q', 'E', 'R'], times):
        source = folder / f'{a.hero}-{side}-{phase}-{time.replace(".", "p")}.png'
        chosen.append((phase, time, source, Image.open(source).convert('RGB')))
    w, h = chosen[0][3].size; assert all(im.size == (w, h) for _, _, _, im in chosen)
    sheet = Image.new('RGB', (w * 2, (h + 24) * 2), '#1a2027'); draw = ImageDraw.Draw(sheet)
    records = []
    for i, (phase, time, source, im) in enumerate(chosen):
        x, y = i % 2 * w, i // 2 * (h + 24)
        draw.text((x + 8, y + 5), f'{a.hero} {side} {phase} t={time} | full native screenshot', fill='white')
        sheet.paste(im, (x, y + 24))
        records.append({'hero': a.hero, 'side': side, 'phase': phase, 'time': float(time),
                        'path': str(source), 'sha256': hashlib.sha256(source.read_bytes()).hexdigest(),
                        'originalSize': [w, h], 'resized': False})
    out = output_folder / f'review-{a.hero}-{side}.png'; sheet.save(out)
    out.with_suffix('.json').write_text(json.dumps({'humanReviewRequired': True, 'visualAccepted': False,
                                                  'sheet': str(out), 'frames': records}, indent=2), encoding='utf8')
    print(out)
