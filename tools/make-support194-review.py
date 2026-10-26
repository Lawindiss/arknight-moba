"""Full-frame review sheets only; never creates an acceptance record.

Inputs are complete installed captures bound to the supplied actual runtime.
The original PNGs remain untouched and are the only release evidence.
"""
from pathlib import Path
import argparse, hashlib, json
from PIL import Image, ImageDraw

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('--verification', type=Path, required=True)
p.add_argument('--out', type=Path, required=True)
p.add_argument('--expected-sha', required=True)
p.add_argument('--device', choices=['pc', 'mobile'], required=True)
p.add_argument('--hero', required=True)
a = p.parse_args()
assert len(a.expected_sha) == 64 and set(a.expected_sha) <= set('abcdef0123456789')
assert a.out.resolve().drive.upper() == 'C:', 'Derived sheets belong on C; originals stay in stage verification'
capture = a.verification / ('supportVfxNormalPC' if a.device == 'pc' else 'supportVfxNormalMobile')
report = json.loads((capture / 'report.json').read_text(encoding='utf-8'))
assert report['captureComplete'] and report['runtimeClean'] and report['sourceUnchanged']
assert report['installedOnly'] and not report['candidate']
assert report['runtimeSHA256'] == a.expected_sha and report['device'] == a.device
row = next(h for h in report['heroes'] if h['hero'] == a.hero)
preferred = {
    'saria': ['0p35', '0p15', '0p35', '1'],
    'hsguma': ['0p275', '0p35', '0p7', '0p5'],
    'mon3tr': ['0p35', '0p35', '0p15', '1'],
    'ines': ['0p35', '0p15', '0p15', '0p15'],
    'swire2': ['0p35', '0p15', '0p15', '0p15'],
    'silence2': ['0p35', '0p55', '0p35', '0p5'],
    'dionysus': ['0p7', '0p35', '0p7', '1'],
    'haruka': ['0p35', '0p15', '0p35', '1'],
    'cqbw': ['0p35', '0p35', '0p35', '1'],
    'nearl2': ['0p7', '0p25', '0p35', '3p05'],
}
a.out.mkdir(parents=True, exist_ok=True)
for side in ['local', 'remote']:
    selected = []
    for phase, time in zip(['basic', 'Q', 'E', 'R'], preferred[a.hero]):
        cases = [c for c in row['cases'] if c['side'] == side and c['phase'] == phase]
        if a.hero == 'nearl2' and phase == 'Q':
            cases = [c for c in cases if c.get('variant194') == 'actual-five-hero-kills-unlocked-Q']
        else:
            cases = [c for c in cases if not c.get('variant194')]
        assert len(cases) == 1, (a.hero, side, phase, len(cases))
        case = cases[0]
        assert case['commandAccepted']
        if a.hero == 'nearl2' and phase in ['Q', 'E']:
            exact = case['nativeOriginalStart194']['actualFrame']
            frame = next(f for f in case['frames'] if f['screenshot'] == exact)
        else:
            frame = next(f for f in case['frames'] if Path(f['screenshot']).name.endswith('-' + time + '.png'))
        file = Path(frame['screenshot']).resolve()
        assert file.is_relative_to(a.verification.resolve()), file
        im = Image.open(file).convert('RGB')
        selected.append((phase, file, im, case.get('variant194')))
    w, h = selected[0][2].size
    assert all(im.size == (w, h) for _, _, im, _ in selected)
    sheet = Image.new('RGB', (w * 2, (h + 28) * 2), '#10242a')
    draw = ImageDraw.Draw(sheet)
    panels = []
    for i, (phase, file, im, variant) in enumerate(selected):
        x, y = (i % 2) * w, (i // 2) * (h + 28)
        draw.text((x + 8, y + 7), f'{a.hero} / {a.device} / {side} / {phase} / {file.stem}', fill='white')
        sheet.paste(im, (x, y + 28))
        panels.append({'hero': a.hero, 'platform': a.device, 'side': side, 'skill': phase, 'view': 'normal-gameplay', 'path': file.as_posix(), 'sha256': hashlib.sha256(file.read_bytes()).hexdigest(), 'variant': variant, 'observation': None})
    dest = a.out / f'{a.hero}-{a.device}-{side}.png'
    meta = {'kind': 'full-original-frame-review-sheet', 'runtimeSHA256': a.expected_sha, 'accepted': False, 'releaseEvidence': False, 'panels': panels}
    # A changed selection needs a new explicit output folder, never silently
    # replace an already reviewed sheet with different original evidence.
    if dest.with_suffix('.json').exists():
        assert json.loads(dest.with_suffix('.json').read_text('utf-8')) == meta
    else:
        sheet.save(dest)
        dest.with_suffix('.json').write_text(json.dumps(meta, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(dest)
