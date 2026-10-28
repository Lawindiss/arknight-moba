"""CAB-scoped selected default Skin renderer and SPECIAL_0 source evidence."""
from pathlib import Path
import sys,json,hashlib
HERE=Path(__file__).resolve().parent;ROOT=HERE.parents[1]
sys.path.insert(0,str(ROOT/'tools'));import ark_spine_export as ark
from UnityPy.classes import PPtr
sys.path.insert(0,str(ROOT.parent/'ark-moba-collaboration/reports/theresis-11-17-assets/schema'));import resource_manifest as schema
idx=next(ark.ROOT.glob('*.idx'));mf=schema.ROOT_TYPE.GetRootAs(idx.read_bytes()[128:]);names=[mf.Bundles(i).Name().decode() for i in range(mf.BundlesLength())]
dependencies=[]
for bundle in ['charpack/char_4121_zuole.ab','chararts/char_4121_zuole.ab','skinpack/char_4121_zuole.ab']:
 row=mf.Bundles(names.index(bundle))
 for file in [bundle]+[names[row.AllDependencies(i)] for i in range(row.AllDependenciesLength())]:
  if file not in dependencies:dependencies.append(file)
env=ark.UnityPy.load(*(str(ark.ROOT/x) for x in dependencies));CAB='CAB-2931fb9916da117dd6e1d429d11c2942'
def identity(o):return {'cab':o.assets_file.name,'pathID':str(o.path_id),'rawSHA256':hashlib.sha256(o.get_raw_data()).hexdigest()}
def ref(o,p):return PPtr(m_FileID=p['m_FileID'],m_PathID=int(p['m_PathID']),assetsfile=o.assets_file).deref()
def clean(v,k=''):
 if isinstance(v,dict):return {k:clean(x,k) for k,x in v.items()}
 if isinstance(v,(list,tuple)):return [clean(x,k) for x in v]
 return str(v) if k=='m_PathID' else v
def chain(o):
 if o.type.name!='Transform':
  o=ref(o,o.read_typetree()['m_GameObject']);o=next(ref(o,c['component']) for c in o.read_typetree()['m_Component'] if ref(o,c['component']).type.name=='Transform')
 rows=[]
 while True:
  t=o.read_typetree();go=ref(o,t['m_GameObject']);components=[]
  for c in go.read_typetree()['m_Component']:
   q=ref(go,c['component'])
   if q.type.name=='MonoBehaviour':components.append({**identity(q),'raw':clean(q.read_typetree())})
  rows.append({**identity(o),'name':go.read_typetree()['m_Name'],'p':t['m_LocalPosition'],'q':t['m_LocalRotation'],'s':t['m_LocalScale'],'components':components})
  if not t['m_Father']['m_PathID']:break
  o=ref(o,t['m_Father'])
 return list(reversed(rows))
rows=[]
for o in env.objects:
 if o.type.name!='MonoBehaviour' or o.assets_file.name!=CAB:continue
 t=o.read_typetree()
 if '_front' not in t:continue
 result={**identity(o),'raw':clean(t)}
 for side in ['_front','_back']:
  result[side]={}
  for key,p in t[side].items():
   if isinstance(p,dict) and p.get('m_PathID'):
    q=ref(o,p);item={'identity':identity(q),'chain':chain(q)}
    if key=='skeleton':
     sda=ref(q,q.read_typetree()['skeletonDataAsset']);item['skeletonDataAssetScale']=sda.read_typetree()['scale'];item['skeletonDataAsset']=identity(sda)
    result[side][key]=item
 rows.append(result)
assert len(rows)==1
(HERE/'skin-source.json').write_text(json.dumps({'hero':'zuole','skinCAB':CAB,'rows':rows,'exporterSHA256':hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),'pathIDPolicy':'64-bit PPtr path IDs are decimal strings'},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print('Selected native default Skin, front/back SPECIAL_0 and native renderer matrices exported')
