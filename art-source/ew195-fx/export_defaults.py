"""Read original default texture declarations; no shader or material guesses."""
from pathlib import Path
import sys,json,hashlib
HERE=Path(__file__).resolve().parent;REPO=HERE.parents[1]
sys.path.insert(0,str(REPO/'tools'))
import ark_spine_export as ark
from UnityPy.classes import PPtr
sha=lambda b:hashlib.sha256(b).hexdigest()
raw=json.loads((HERE/'ordinary/wisdel-ordinary-source.json').read_text(encoding='utf-8'))
env=ark.UnityPy.load(*[s['file'] for s in raw['provenance']['sources']])
objects={o.assets_file.name+':'+str(o.path_id):o for o in env.objects if o.type.name=='Material'}
result={}
for key,m in raw['materials'].items():
    identity=key.removeprefix('melee194scene:')
    obj=objects[identity]
    tree=obj.read_typetree();p=tree['m_Shader']
    shader=PPtr(m_FileID=p['m_FileID'],m_PathID=p['m_PathID'],assetsfile=obj.assets_file).deref()
    form=shader.read_typetree()['m_ParsedForm'];defaults={}
    for prop in form['m_PropInfo']['m_Props']:
        name=prop['m_Name'];default=prop.get('m_DefTexture',{}).get('m_DefaultName')
        if default in ('white','black'):
            defaults[name]={'defaultName':default,'shader':form['m_Name'],'property':prop,'shaderSource':{'cab':shader.assets_file.name,'pathID':str(shader.path_id),'rawObjectSHA256':sha(shader.get_raw_data())}}
    result[key]=defaults
dest=HERE/'texture-defaults-source.json';dest.write_text(json.dumps(result,ensure_ascii=True,separators=(',',':')),encoding='utf-8');print(dest,sha(dest.read_bytes()))
