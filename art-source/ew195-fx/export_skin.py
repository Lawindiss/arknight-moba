"""Exact displayed base-W/token renderer space and muzzle BoneFollower evidence."""
from pathlib import Path
import runpy,json,hashlib
HERE=Path(__file__).resolve().parent
ctx=runpy.run_path(str(HERE/'inventory.py'));env=ctx['env'];ref=ctx['deref'];identity=ctx['identity'];clean=ctx['clean']
def chain(o):
 if o.type.name!='Transform':
  go=ref(o,o.read_typetree()['m_GameObject']);o=next(ref(go,c['component']) for c in go.read_typetree()['m_Component'] if ref(go,c['component']).type.name=='Transform')
 rows=[]
 while True:
  d=o.read_typetree();go=ref(o,d['m_GameObject']);components=[]
  for c in go.read_typetree()['m_Component']:
   q=ref(go,c['component'])
   if q.type.name=='MonoBehaviour':components.append({**identity(q),'raw':clean(q.read_typetree())})
  rows.append({**identity(o),'name':go.read_typetree()['m_Name'],'p':d['m_LocalPosition'],'r':d['m_LocalRotation'],'s':d['m_LocalScale'],'components':components})
  if not d['m_Father']['m_PathID']:break
  o=ref(o,d['m_Father'])
 return list(reversed(rows))
def skeleton(o):
 d=o.read_typetree();sda=ref(o,d['skeletonDataAsset']);sd=sda.read_typetree();text=ref(sda,sd['skeletonJSON']);t=text.read();b=t.m_Script if isinstance(t.m_Script,bytes) else t.m_Script.encode('utf8','surrogateescape')
 return {'source':identity(o),'chain':chain(o),'assetScale':sd['scale'],'skeletonDataAsset':identity(sda),'skeletonText':{**identity(text),'name':t.m_Name,'contentSHA256':hashlib.sha256(b).hexdigest()}}
def point(o,p):
 q=ref(o,p);return {'source':identity(q),'chain':chain(q)}
out={}
for key,path in [('wisdel','dyn/battle/prefabs/skins/character/char_1035_wisdel/defaultskin.prefab'),('wward','dyn/battle/prefabs/[uc]tokens/token_10035_wisdel_wward.prefab')]:
 source=ctx['roots'][path];row=next(r for r in source['objects'] if r.get('script',{}).get('raw',{}).get('m_ClassName')==('CharacterAnimator' if key=='wisdel' else 'SingleSpineAnimator'))
 obj=next(o for o in env.objects if o.assets_file.name==row['cab'] and str(o.path_id)==row['pathID']);d=obj.read_typetree();item={'source':identity(obj),'spineScale':d['_spineScale'],'raw':clean(d)}
 if key=='wisdel':
  for side in ['_front','_back']:
   s=d[side];item[side[1:]]={'renderer':skeleton(ref(obj,s['skeleton'])),'muzzle':point(obj,s['muzzlaTransform'])}
 else:item['front']={'renderer':skeleton(ref(obj,d['_skeleton'])),'muzzle':point(obj,d['_muzzleTransform'])}
 out[key]=item
(HERE/'skin-source.json').write_text(json.dumps(out,ensure_ascii=False,indent=2)+'\n',encoding='utf8');print(json.dumps({'selected':list(out),'skeletons':{k:v['front']['renderer']['skeletonText']['name'] for k,v in out.items()}}))
