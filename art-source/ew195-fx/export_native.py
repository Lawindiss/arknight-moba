"""Export only the original Supernova attack and independent token attack prefabs.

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

NAMES = ['wisdel_attack_'+n+'_start_sale#14' for n in ['a','b','c','down_a','down_b','down_c']] + ['wisdel_attack_01_trail_sale#14','wisdel_attack_01_hit_sale#14','wisdel_attack_01_hit_02_sale#14','token_wisdel_attack_01_start','token_wisdel_attack_01_line','token_wisdel_attack_01_hit','token_wisdel_attack_01_hit_02','token_wisdel_birth_01_start','token_wisdel_buff_01','wisdel_bomb_01_hit','wisdel_bomb_buff_01']
bundle = 'battle/prefabs/effects/wisdel.ab'
idx = next(ark.ROOT.glob('*.idx'))
mf = schema.ROOT_TYPE.GetRootAs(idx.read_bytes()[128:])
bn = [mf.Bundles(i).Name().decode() for i in range(mf.BundlesLength())]
row = mf.Bundles(bn.index(bundle))
inventory=json.loads((HERE/'inventory-source.json').read_text(encoding='utf-8'))
dependencies=[]
for name in NAMES:
    selected=inventory['effectManifest']['dyn/battle/prefabs/effects/'+name+'.prefab']
    row=mf.Bundles(bn.index(selected))
    for rel in [selected]+[bn[row.AllDependencies(i)] for i in range(row.AllDependenciesLength())]:
        if rel not in dependencies:dependencies.append(rel)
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
                    "assert out.is_relative_to(HERE), 'EW source extraction writes its author directory only'")
code = replace_once(code, "choices=['chen','ascln','ulpian','mlynar','zuole','bagpipe']", "choices=['wisdel']")
start = code.index("    source=json.loads((REPO/('reports/vfx194/melee/native/native-effects-'")
end = code.index('    paths=[root/r for r in relatives]', start)
code = code[:start] + '    PREFABS={n:n for n in ' + repr(NAMES) + '}\n    relatives=' + repr(dependencies) + '\n' + code[end:]
sources['ordinaryDecoder'] = {'path': str(ordinary_file.relative_to(REPO)), 'sha256': sha(ordinary_file.read_bytes()), 'selectedExecutedSourceSHA256': sha(code.encode())}
sys.argv = [str(HERE / 'export_native.py'), '--hero=wisdel', '--out=' + str(HERE / 'ordinary')]
exec(compile(code, str(HERE / 'export_native.py'), 'exec'), {'__file__': str(HERE / 'export_native.py'), '__name__': '__main__'})

groups={}
for name in NAMES:
    group_bundle=inventory['effectManifest']['dyn/battle/prefabs/effects/'+name+'.prefab']
    groups.setdefault(group_bundle,[]).append(name)
for group_index,(group_bundle,group_names) in enumerate(groups.items()):
    label='group'+str(group_index)
    row=mf.Bundles(bn.index(group_bundle))
    group_dependencies=[group_bundle]+[bn[row.AllDependencies(i)] for i in range(row.AllDependenciesLength())]
    particle_file = REPO / 'art-source/vfx194/mudrock/export_particles.py'
    code = particle_file.read_text(encoding='utf-8')
    code = replace_once(code, 'REPO = HERE.parents[2]', 'REPO = HERE.parents[1]')
    code = replace_once(code, "EFFECT = 'battle/prefabs/effects/mudrok.ab'", "EFFECT = " + repr(group_bundle))
    a = code.index('DEPENDENCIES = ['); b = code.index('\nLEGACY_SHA', a)
    code = code[:a] + 'DEPENDENCIES = ' + repr(group_dependencies[1:]) + '\n' + code[b:]
    code = replace_once(code, "PREFIX = 'mudrock194:'", "PREFIX = 'ew195-"+label+":'")
    code = replace_once(code, "if name.startswith('dyn/battle/prefabs/effects/mudrok_') and 'ambiencesynesthesia#2' in name.lower()",
                        "if name in " + repr(['dyn/battle/prefabs/effects/' + n + '.prefab' for n in group_names]))
    code = replace_once(code, 'if len(containers) != 21:', 'if len(containers) != '+str(len(group_names))+':')
    code = replace_once(code, "animations = json.loads((HERE / 'skin-rig-inspection.json').read_text(encoding='utf-8'))", "animations = {'nativeKey':'char_1035_wisdel','selectedSkin':'sale#14','wholeHeroSkinReplacement':False}")
    code = replace_once(code, "        pd = tree(ps)\n", "        pd = tree(ps)\n        row['nativeRawPS194'] = pd\n")
    code = replace_once(code, "            row['native']['vertexStreams'] = tree(renderer.object_reader).get('m_VertexStreams')", "            row['nativeRenderer194'] = tree(renderer.object_reader)\n            native_mat=ref(renderer.object_reader,row['nativeRenderer194']['m_Materials'][0])\n            row['nativeMaterial195']={'cab':native_mat.assets_file.name,'pathID':str(native_mat.path_id),'rawObjectSHA256':sha(native_mat.get_raw_data())}\n            row['native']['vertexStreams'] = tree(renderer.object_reader).get('m_VertexStreams')")
    code = code.replace("'hero': 'mudrock'", "'hero': 'wisdel'").replace("'char_311_mudrok_ambienceSynesthesia#2'", "'char_1035_wisdel'").replace("'baseSkinOnly': False", "'baseSkinOnly': True")
    # Legacy root detection understands ParticleEffect only. Resolve every PS
    # through its exact CAB-scoped selected prefab; ProjectileEffect is distinct.
    fix = """    exact_configs = {}
    for selected_root in roots:
        root_obj = containers[selected_root['container']].deref()
        candidates = []
        for component in tree(root_obj).get('m_Component', []):
            component_obj = ref(root_obj, component['component'])
            if component_obj.type.name != 'MonoBehaviour': continue
            raw_component = tree(component_obj)
            class_name = tree(ref(component_obj, raw_component['m_Script'])).get('m_ClassName')
            if class_name in ('ParticleEffect', 'ProjectileEffect', 'LineEffect', 'EffectLine'):
                candidates.append((component_obj, class_name, raw_component))
        assert len(candidates) == 1, (selected_root['name'], [v[1] for v in candidates])
        component_obj, class_name, raw_component = candidates[0]
        config = {k:v for k,v in raw_component.items() if k.startswith('_')}
        exact_configs[selected_root['name']] = {'name': selected_root['name'], 'gameObject': str(root_obj.path_id), 'cfg': config, 'sourceClass': class_name, 'source': {'cab':component_obj.assets_file.name,'pathID':str(component_obj.path_id),'rawSHA256':sha(component_obj.get_raw_data())}}
    data['effects'] = list(exact_configs.values())
"""
    code = replace_once(code, "    data = json.loads(raw_path.read_text(encoding='utf-8'))\n", "    data = json.loads(raw_path.read_text(encoding='utf-8'))\n"+fix)
    code = replace_once(code, "        pd = tree(ps)\n", "        pd = tree(ps)\n        exact_owner=[r for r in roots if key(ps) in r['nativeObjectKeys']]\n        assert len(exact_owner)==1\n        row['effect']=exact_owner[0]['name']\n        row['nativeEffectClass195']=exact_configs[row['effect']]['sourceClass']\n")
    sources['particleDecoder-'+label] = {'path': str(particle_file.relative_to(REPO)), 'sha256': sha(particle_file.read_bytes()), 'selectedExecutedSourceSHA256': sha(code.encode())}
    sys.argv = [str(HERE / 'export_native.py'), '--ab-root=' + str(ark.ROOT), '--out=' + str(HERE / 'particles' / label)]
    exec(compile(code, str(HERE / 'export_native.py'), 'exec'), {'__file__': str(HERE / 'export_native.py'), '__name__': '__main__'})
merged={'schemaVersion':1,'hero':'wisdel','effects':{},'tex':{},'textureSettings':{},'meshes':{},'alphaFromRGB':[],'sources':[],'provenance':{'materials':{},'animationClips':[],'drivers':[],'effects':[]}}
files={}
import shutil
texdir=HERE/'particles/textures';texdir.mkdir(parents=True,exist_ok=True)
for i in range(len(groups)):
    folder=HERE/'particles'/('group'+str(i));d=json.loads((folder/'native-data.json').read_text(encoding='utf-8'));am=json.loads((folder/'native-assets.json').read_text(encoding='utf-8'))
    for key in ['effects','tex','textureSettings','meshes']:merged[key].update(d[key])
    merged['sources']+=d['sources']
    merged['provenance']['materials'].update(d['provenance']['materials'])
    for key in ['animationClips','drivers','effects']:merged['provenance'][key]+=d['provenance'][key]
    for asset in am['files']:
        source=folder/'textures'/asset['file'];target=texdir/asset['file']
        if target.exists():assert sha(target.read_bytes())==asset['sha256']
        else:shutil.copyfile(source,target)
        files[asset['file']]=asset
(HERE/'particles/native-data.json').write_text(json.dumps(merged,separators=(',',':'))+'\n',encoding='utf-8')
(HERE/'particles/native-assets.json').write_text(json.dumps({'files':list(files.values()),'groups':len(groups)},separators=(',',':'))+'\n',encoding='utf-8')
(HERE / 'export-proof.json').write_text(json.dumps({'kind':'original-ew195-selected-fx-export', 'manifest':{'file':idx.name,'sha256':sha(idx.read_bytes())}, 'bundle':bundle, 'prefabs':NAMES, 'dependencies':dependencies, 'decoders':sources, 'exporterSHA256':sha(Path(__file__).read_bytes()), 'productWrites':False}, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')

