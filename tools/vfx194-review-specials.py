from PIL import Image, ImageDraw
import json, sys, os, math

base, hero = sys.argv[1:3]
dest = sys.argv[3] if len(sys.argv)>3 else base
os.makedirs(dest, exist_ok=True)
r = json.load(open(os.path.join(base, 'report.partial.json'), encoding='utf8'))
h = next(h for h in r['heroes'] if h['hero'] == hero)
for side in ('local', 'remote'):
    cases = [c for c in h['cases'] if c['side'] == side and c['phase'] not in ('basic', 'Q', 'E', 'R')]
    picks = [(c['phase'], f['screenshot']) for c in cases for f in c['frames']]
    if not picks: continue
    width, height = 740, 417
    sheet = Image.new('RGB', (width * 2, (height + 24) * math.ceil(len(picks) / 2)), (24, 30, 34))
    d = ImageDraw.Draw(sheet)
    for n, (phase, p) in enumerate(picks):
        im = Image.open(p).convert('RGB')
        im.thumbnail((width, height))
        x, y = (n % 2) * width, (n // 2) * (height + 24)
        d.text((x + 8, y + 4), hero + ' ' + r['device'] + ' ' + side + ' ' + phase + ' ' + os.path.basename(p), (240, 240, 240))
        sheet.paste(im, (x + (width - im.width) // 2, y + 24 + (height - im.height) // 2))
    output = os.path.join(dest, hero + '-' + side + '-special-review.png')
    sheet.save(output)
    json.dump({'derivedForReviewOnly': True, 'screenshots': [p for _, p in picks]}, open(output + '.json', 'w', encoding='utf8'), indent=2)
    print(output)
