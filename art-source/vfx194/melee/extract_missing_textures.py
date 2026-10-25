"""Extract only explicitly named, CAB-scoped missing material channels."""
from pathlib import Path
import json,sys,hashlib
HERE=Path(__file__).resolve().parent;REPO=HERE.parents[2]
sys.path.insert(0,str(REPO/'tools'));import ark_spine_export as ark
sha=lambda b:hashlib.sha256(b).hexdigest()
names=set(next((v.split('=',1)[1] for v in sys.argv if v.startswith('--names=')),'flow_69').split(','))
db=json.loads((HERE/'runtime-data.json').read_text(encoding='utf8'))
requested={v['texture']['cab']+':'+v['texture']['pathID']:v['texture'] for v in db['missingChannels'] if v['texture']['name'] in names}
assert requested,'No explicitly requested source texture is missing'
native=json.loads((REPO/'reports/vfx194/melee/native/native-effects-ascln.json').read_text(encoding='utf8'))
paths=set(p for b in native['bundles'].values() for p in b['dependencies']);env=ark.UnityPy.load(*(str(ark.ROOT/p) for p in paths))
dest=HERE/'textures';dest.mkdir(exist_ok=True);assets=[]
texmap=json.loads((HERE/'source-textures.json').read_text(encoding='utf8'))
for obj in env.objects:
 key=obj.assets_file.name+':'+str(obj.path_id)
 if key not in requested:continue
 assert obj.type.name=='Texture2D';expected=requested.pop(key);assert sha(obj.get_raw_data())==expected['rawObjectSHA256']
 image=obj.read().image.convert('RGBA');assert sha(image.tobytes())==expected['rgbaSHA256']
 temporary=dest/(expected['name']+'.png');image.save(temporary);digest=sha(temporary.read_bytes());target=dest/(digest+'.png');temporary.replace(target)
 alias='melee194:'+key;url='assets/'+digest+'.png';texmap[expected['rgbaSHA256']]={'url':url,'aliases':[alias],'sha256':digest}
 assets.append({'source':'textures/'+target.name,'url':url,'sha256':digest,'native':expected,'rgbaSHA256':sha(image.tobytes()),'sampler':obj.read_typetree().get('m_TextureSettings')})
assert not requested,requested
(HERE/'extra-native-assets.json').write_text(json.dumps(assets,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
(HERE/'source-textures.json').write_text(json.dumps(texmap,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
print(json.dumps({'extracted':[a['native']['name'] for a in assets],'sourceSHA256':[a['native']['rawObjectSHA256'] for a in assets],'pngSHA256':[a['sha256'] for a in assets]}))
