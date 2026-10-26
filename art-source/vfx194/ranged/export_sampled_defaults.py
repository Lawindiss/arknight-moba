"""Retain the actual Shader defaults for four sampled null texture slots.

Only this scoped metadata is written. No texture pixels or game files change.
Unreferenced shader branches are deliberately not assigned invented defaults.
"""
from pathlib import Path
import hashlib, json, sys
HERE=Path(__file__).resolve().parent; REPO=HERE.parents[2]
sys.path.insert(0,str(REPO/'tools'))
import ark_spine_export as ark
from UnityPy.classes import PPtr
sha=lambda b:hashlib.sha256(b).hexdigest()

def main():
    wis=json.loads((REPO/'reports/vfx194/ranged/native-effects-wisdel.json').read_text(encoding='utf-8'))
    native=json.loads((HERE/'eyja/mesh-renderers-source.json').read_text(encoding='utf-8'))
    paths=[]
    for p in wis['bundles'][wis['effects']['wisdel_skill_02_start']['bundle']]['dependencies']:
        if str(ark.ROOT/p) not in paths:paths.append(str(ark.ROOT/p))
    for r in native['provenance']['sources']:
        if r['file'] not in paths:paths.append(r['file'])
    env=ark.UnityPy.load(*paths)
    objects={o.assets_file.name+':'+str(o.path_id):o for o in env.objects if o.type.name=='Material'}
    targets=['CAB-c7652ce46df203864eccb3489abb2bc9:-1409150871034610885',
             'CAB-c7652ce46df203864eccb3489abb2bc9:-3856904793208093367',
             'ranged194eyjamesh:CAB-5289d9e37062370b337812b446c8f9ad:4013773422197327054',
             'ranged194eyjamesh:CAB-5289d9e37062370b337812b446c8f9ad:8756384883645071173']
    result={'schemaVersion':1,'sampledSlots':{},'notVisualAcceptance':True}
    for key in targets:
        o=objects[key.removeprefix('ranged194eyjamesh:')]; tree=o.read_typetree()
        saved=dict(tree['m_SavedProperties']['m_TexEnvs']).get('_DissolveTex')
        assert saved is None or saved['m_Texture']['m_PathID']==0
        ptr=tree['m_Shader']; shader=PPtr(m_FileID=ptr['m_FileID'],m_PathID=ptr['m_PathID'],assetsfile=o.assets_file).deref()
        form=shader.read_typetree()['m_ParsedForm']; props=form['m_PropInfo']['m_Props']
        prop=next(p for p in props if p['m_Name']=='_DissolveTex'); default=prop['m_DefTexture']['m_DefaultName']
        assert default=='white',(key,default)
        result['sampledSlots'][key]={'_DissolveTex':{'defaultName':default,'shader':form['m_Name'],
            'shaderSource':{'cab':shader.assets_file.name,'pathID':str(shader.path_id),'rawObjectSHA256':sha(shader.get_raw_data())},
            'materialSource':{'cab':o.assets_file.name,'pathID':str(o.path_id),'rawObjectSHA256':sha(o.get_raw_data())},
            'property':prop}}
    dest=HERE/'sampled-texture-defaults.json';dest.write_text(json.dumps(result,ensure_ascii=True,indent=2)+'\n',encoding='utf-8')
    print(dest,len(result['sampledSlots']))

if __name__=='__main__':main()
