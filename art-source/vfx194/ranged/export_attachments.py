"""Read-only original character attachment evidence; no product writes."""
from pathlib import Path
import sys,json,hashlib,gc
ROOT=Path(__file__).resolve().parents[3];OUT=Path(__file__).resolve().parent/'attachments';OUT.mkdir(parents=True,exist_ok=True)
sys.path.insert(0,str(ROOT/'tools'));import ark_spine_export as ark
from UnityPy.classes import PPtr
def ident(o):return {'cab':o.assets_file.name,'pathID':str(o.path_id),'type':o.type.name,'rawObjectSHA256':hashlib.sha256(o.get_raw_data()).hexdigest()}
def clean(v,k=''):
 if isinstance(v,dict):return {k:clean(x,k) for k,x in v.items()}
 if isinstance(v,(list,tuple)):return [clean(x,k) for x in v]
 return str(v) if k=='m_PathID' else v
for hero in ['eyja','logos','typhon','wisdel','schwarz','ceobe','gdglow','dusk','wang','exusiai']:
 native=json.loads((ROOT/f'reports/vfx194/ranged/native-{hero}.json').read_text(encoding='utf-8'))
 env=ark.UnityPy.load(*(str(ark.ROOT/p) for p in native['dependencies']));cache={}
 def tree(o):
  k=(o.assets_file.name,o.path_id)
  if k not in cache:cache[k]=o.read_typetree()
  return cache[k]
 def ref(o,p):return PPtr(m_FileID=p['m_FileID'],m_PathID=int(p['m_PathID']),assetsfile=o.assets_file).deref()
 def chain(o):
  if o.type.name=='GameObject':o=next(ref(o,c['component']) for c in tree(o)['m_Component'] if ref(o,c['component']).type.name=='Transform')
  elif o.type.name!='Transform':o=ref(o,tree(o)['m_GameObject']);return chain(o)
  result=[]
  for _ in range(30):
   t=tree(o);go=ref(o,t['m_GameObject']);result.append({**ident(o),'name':tree(go)['m_Name'],'p':[t['m_LocalPosition'][k] for k in 'xyz'],'q':[t['m_LocalRotation'][k] for k in 'xyzw'],'s':[t['m_LocalScale'][k] for k in 'xyz']})
   if not t['m_Father']['m_PathID']:break
   o=ref(o,t['m_Father'])
  return list(reversed(result))
 def pointer(o,v):
  if not isinstance(v,dict):return None
  if set(v)=={'m_FileID','m_PathID'}:
   if not v['m_PathID']:return {'null':True}
   try:
    q=ref(o,v);r=ident(q)
    if q.type.name in ('Transform','GameObject'):
     r['transformChain']=chain(q);go=ref(q,tree(q)['m_GameObject']) if q.type.name=='Transform' else q
     r['components']=[{**ident(c),'fields':clean(tree(c))} for p in tree(go)['m_Component'] if (c:=ref(go,p['component'])).type.name=='MonoBehaviour']
    return r
   except Exception as e:return {'error':type(e).__name__+':'+str(e)}
  return None
 rows=[]
 for o in env.objects:
  if o.type.name!='MonoBehaviour':continue
  t=tree(o)
  if not any(k in t for k in ['_front','_back','boneName','_castEffects','_muzzleTransform','_hitTransform','_headTransform']):continue
  fields={k:v for k,v in t.items() if k not in ('m_Script','m_EditorClassIdentifier')};pointers={}
  def walk(v,at=''):
   p=pointer(o,v)
   if p is not None:pointers[at]=p
   elif isinstance(v,dict):
    for k,x in v.items():
     if k not in ('m_GameObject','m_Script'):walk(x,at+'.'+k)
   elif isinstance(v,list):
    for i,x in enumerate(v):walk(x,at+'['+str(i)+']')
  walk(fields)
  extra={}
  if t.get('_front',{}).get('skeleton',{}).get('m_PathID'):
   sr=ref(o,t['_front']['skeleton']);srt=tree(sr);sda=ref(sr,srt['skeletonDataAsset']);sdat=tree(sda);skel=ref(sda,sdat['skeletonJSON']);skelt=skel.read();raw=skelt.m_Script if isinstance(skelt.m_Script,bytes) else skelt.m_Script.encode('utf8','surrogateescape')
   extra['frontRenderer']={**ident(sr),'transformChain':chain(sr),'assetScale':sdat['scale'],'skeletonDataAsset':ident(sda),'nativeSkeleton':{**ident(skel),'name':skelt.m_Name,'contentSHA256':hashlib.sha256(raw).hexdigest()}}
  rows.append({**ident(o),'transformChain':chain(o) if t.get('m_GameObject',{}).get('m_PathID') else None,'fields':clean(fields),'pointers':pointers,**extra})
 output={'kind':'original-ranged-attachment-readonly-evidence','hero':hero,'currentBattleSource':native['currentBattleSource'],'sourceNativeInventorySHA256':hashlib.sha256((ROOT/f'reports/vfx194/ranged/native-{hero}.json').read_bytes()).hexdigest(),'dependencies':native['dependencies'],'rows':rows,'productWrites':False,'visualAcceptance':False,'enumInterpretation':'Raw native numeric enum values retained. No speculative spawn-location or mount-point meanings assigned.'}
 (OUT/f'native-attachments-{hero}.json').write_text(json.dumps(clean(output),ensure_ascii=False,indent=2)+'\n',encoding='utf-8');print(hero,len(rows),flush=True)
 del env,cache;gc.collect()
