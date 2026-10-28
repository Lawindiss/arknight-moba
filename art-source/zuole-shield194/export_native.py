"""Export only the three original default-skin Zuo Le shield prefabs.

Reuses the established exact geometry/curve and particle decoders, with explicit
source-selection substitutions. Writes this author directory only; no game edits.
"""
from pathlib import Path
import sys, json, hashlib

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / 'tools'))
import ark_spine_export as ark
sys.path.insert(0, str(REPO.parent / 'ark-moba-collaboration/reports/theresis-11-17-assets/schema'))
import resource_manifest as schema

NAMES = ['zuole_shield_front_01', 'zuole_shield_back_01', 'zuole_shield_02']
bundle = 'battle/prefabs/effects/zuole.ab'
idx = next(ark.ROOT.glob('*.idx'))
mf = schema.ROOT_TYPE.GetRootAs(idx.read_bytes()[128:])
bn = [mf.Bundles(i).Name().decode() for i in range(mf.BundlesLength())]
row = mf.Bundles(bn.index(bundle))
dependencies = [bundle] + [bn[row.AllDependencies(i)] for i in range(row.AllDependenciesLength())]
sha = lambda b: hashlib.sha256(b).hexdigest()
sources = {}

def replace_once(code, old, new):
    assert code.count(old) == 1, old[:80]
    return code.replace(old, new)

ordinary_file = REPO / 'tools/export-melee194-ordinary.py'
code = ordinary_file.read_text(encoding='utf-8')
code = replace_once(code, 'HERE = Path(__file__).resolve().parent\nREPO = HERE.parent',
                    'HERE = Path(__file__).resolve().parent\nREPO = HERE.parents[1]')
code = replace_once(code, "assert out.is_relative_to(REPO/'reports'), 'Read-only source extraction writes reports only'",
                    "assert out.is_relative_to(HERE), 'Shield source extraction writes its author directory only'")
start = code.index("    source=json.loads((REPO/('reports/vfx194/melee/native/native-effects-'")
end = code.index('    paths=[root/r for r in relatives]', start)
code = code[:start] + '    PREFABS={n:n for n in ' + repr(NAMES) + '}\n    relatives=' + repr(dependencies) + '\n' + code[end:]
sources['ordinaryDecoder'] = {'path': str(ordinary_file.relative_to(REPO)), 'sha256': sha(ordinary_file.read_bytes()), 'selectedExecutedSourceSHA256': sha(code.encode())}
sys.argv = [str(HERE / 'export_native.py'), '--hero=zuole', '--out=' + str(HERE / 'ordinary')]
exec(compile(code, str(HERE / 'export_native.py'), 'exec'), {'__file__': str(HERE / 'export_native.py'), '__name__': '__main__'})

particle_file = REPO / 'art-source/vfx194/mudrock/export_particles.py'
code = particle_file.read_text(encoding='utf-8')
code = replace_once(code, 'REPO = HERE.parents[2]', 'REPO = HERE.parents[1]')
code = replace_once(code, "EFFECT = 'battle/prefabs/effects/mudrok.ab'", "EFFECT = " + repr(bundle))
a = code.index('DEPENDENCIES = ['); b = code.index('\nLEGACY_SHA', a)
code = code[:a] + 'DEPENDENCIES = ' + repr(dependencies[1:]) + '\n' + code[b:]
code = replace_once(code, "PREFIX = 'mudrock194:'", "PREFIX = 'zuoleShield194:'")
code = replace_once(code, "if name.startswith('dyn/battle/prefabs/effects/mudrok_') and 'ambiencesynesthesia#2' in name.lower()",
                    "if name in " + repr(['dyn/battle/prefabs/effects/' + n + '.prefab' for n in NAMES]))
code = replace_once(code, 'if len(containers) != 21:', 'if len(containers) != 3:')
code = replace_once(code, "animations = json.loads((HERE / 'skin-rig-inspection.json').read_text(encoding='utf-8'))", "animations = {'nativeKey':'char_4121_zuole','defaultSkin':True}")
code = replace_once(code, "        pd = tree(ps)\n", "        pd = tree(ps)\n        row['nativeRawPS194'] = pd\n")
code = replace_once(code, "            row['native']['vertexStreams'] = tree(renderer.object_reader).get('m_VertexStreams')", "            row['nativeRenderer194'] = tree(renderer.object_reader)\n            row['native']['vertexStreams'] = tree(renderer.object_reader).get('m_VertexStreams')")
code = code.replace("'hero': 'mudrock'", "'hero': 'zuole'").replace("'char_311_mudrok_ambienceSynesthesia#2'", "'char_4121_zuole'").replace("'baseSkinOnly': False", "'baseSkinOnly': True")
sources['particleDecoder'] = {'path': str(particle_file.relative_to(REPO)), 'sha256': sha(particle_file.read_bytes()), 'selectedExecutedSourceSHA256': sha(code.encode())}
sys.argv = [str(HERE / 'export_native.py'), '--ab-root=' + str(ark.ROOT), '--out=' + str(HERE / 'particles')]
exec(compile(code, str(HERE / 'export_native.py'), 'exec'), {'__file__': str(HERE / 'export_native.py'), '__name__': '__main__'})
(HERE / 'export-proof.json').write_text(json.dumps({'kind':'original-zuole-shield-export', 'manifest':{'file':idx.name,'sha256':sha(idx.read_bytes())}, 'bundle':bundle, 'prefabs':NAMES, 'dependencies':dependencies, 'decoders':sources, 'exporterSHA256':sha(Path(__file__).read_bytes()), 'productWrites':False}, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
import runpy
runpy.run_path(str(HERE/'export_skin.py'),run_name='__main__')
