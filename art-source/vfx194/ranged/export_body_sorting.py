"""Read selected Front MeshRenderer sorting and native material queues.

This is an offline provenance exporter; the runtime/CI uses its checked-in
result, never the local game installation or ignored diagnostic reports.
"""
from pathlib import Path
import hashlib, json, sys
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
sys.path.insert(0, str(REPO / 'tools'))
import ark_spine_export as ark
from UnityPy.classes import PPtr

def ident(o):
    return {'cab': o.assets_file.name, 'pathID': str(o.path_id),
            'rawObjectSHA256': hashlib.sha256(o.get_raw_data()).hexdigest()}

def main():
    base = Path('D:/Hypergryph Launcher/games/Arknights Game/Arknights_Data/StreamingAssets/AB/Windows')
    rigs = json.loads((HERE / 'body-renderer-transforms.json').read_text())
    result = {'schemaVersion': 1, 'heroes': {}, 'effectMaterials': {},
              'depthConvention': 'Native Skin XY faces the original negative-Z camera; greater Skin-local Z is behind the Front body plane. Different sorting-layer priorities are not inferred.'}
    for hero in ['logos', 'exusiai']:
        native = json.loads((REPO / f'reports/vfx194/ranged/native-{hero}.json').read_text())
        effects = json.loads((REPO / f'reports/vfx194/ranged/native-effects-{hero}.json').read_text())
        deps = set(native['dependencies'])
        for bundle in effects['bundles'].values():
            deps.update(bundle['dependencies'])
        env = ark.UnityPy.load(*(str(base / p) for p in sorted(deps)))
        objects = {(o.assets_file.name, str(o.path_id)): o for o in env.objects}
        def ref(o, p):
            return PPtr(m_FileID=p['m_FileID'], m_PathID=int(p['m_PathID']), assetsfile=o.assets_file).deref()
        def material(o):
            t = o.read_typetree(); sh = ref(o, t['m_Shader']); st = sh.read_typetree()
            tags = dict(st['m_ParsedForm']['m_SubShaders'][0]['m_Tags']['tags'])
            return {'material': ident(o), 'shader': ident(sh), 'shaderName': st['m_ParsedForm']['m_Name'],
                    'customRenderQueue': t['m_CustomRenderQueue'], 'shaderTags': tags,
                    'resolvedQueue': t['m_CustomRenderQueue'] if t['m_CustomRenderQueue'] >= 0 else {'Transparent': 3000}.get(tags.get('QUEUE'))}
        sr = rigs[hero]['renderer']; skeleton = objects[(sr['cab'], sr['pathID'])]
        go = ref(skeleton, skeleton.read_typetree()['m_GameObject'])
        renderers = [ref(go, c['component']) for c in go.read_typetree()['m_Component'] if ref(go, c['component']).type.name == 'MeshRenderer']
        assert len(renderers) == 1
        r = renderers[0]; tree = r.read_typetree()
        result['heroes'][hero] = {'renderer': ident(r), 'rawRenderer': tree,
                                'materials': [material(ref(r, p)) for p in tree['m_Materials']],
                                'bodyTransformSource': sr, 'bodyPlaneRawSpineZ': 0}
        ordinary = json.loads((HERE / 'ordinary' / hero / 'mesh-renderers-source.json').read_text())
        for key, m in ordinary['materials'].items():
            result['effectMaterials'][key] = material(objects[(m['cab'], m['pathID'])])
        print(hero, result['heroes'][hero]['renderer'], len(ordinary['materials']))
    (HERE / 'ordinary/body-sorting-source.json').write_text(json.dumps(result, ensure_ascii=True, separators=(',', ':')) + '\n', encoding='utf-8')

if __name__ == '__main__':
    main()
