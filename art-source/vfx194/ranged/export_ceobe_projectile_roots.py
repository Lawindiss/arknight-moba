"""Read-only CAB-scoped original projectile root/Animator evidence; no game writes."""
from pathlib import Path
import hashlib,json,sys,re
HERE=Path(__file__).resolve().parent;ROOT=HERE.parents[2]
sys.path.insert(0,str(ROOT/'tools'));import ark_spine_export as ark
from UnityPy.classes import PPtr
inv=json.loads((ROOT/'reports/vfx194/ranged/native-effects-ceobe.json').read_text(encoding='utf-8'))
deps=sorted({p for v in inv['bundles'].values() for p in v['dependencies']})
env=ark.UnityPy.load(*(str(ark.ROOT/p) for p in deps));cache={}
def tree(o):
 k=(o.assets_file.name,o.path_id)
 if k not in cache:cache[k]=o.read_typetree()
 return cache[k]
def ref(o,p):return PPtr(m_FileID=p['m_FileID'],m_PathID=int(p['m_PathID']),assetsfile=o.assets_file).deref()
def ident(o):return {'cab':o.assets_file.name,'pathID':str(o.path_id),'rawObjectSHA256':hashlib.sha256(o.get_raw_data()).hexdigest()}
def clean(v,k=''):
 if isinstance(v,dict):return {n:clean(x,n) for n,x in v.items()}
 if isinstance(v,list):return [clean(x,k) for x in v]
 return str(v) if k=='m_PathID' else v
bound=json.loads((HERE/'bound-native-source.json').read_text(encoding='utf-8'))
out={'schemaVersion':1,'kind':'ceobe-original-projectile-instance-root-evidence','rule':'The native prefab root is an instance placement. ceobeLaunch149w owns the real world sprite/shot; exclude only the verified first root from matching private trail PS runtime clones. Preserve original archive, all descendants, source shape/velocity, authoritative sprite and hit.', 'prefabs':{},'productWrites':False,'visualAccepted':False}
html=(ROOT/'game/moba_single.html').read_text(encoding='utf-8');runtime_name=next(iter(set(re.findall(r'assets/(runtime-05-[a-f0-9]+\.js)',html))));runtime_bytes=(ROOT/'game/assets'/runtime_name).read_bytes();runtime=runtime_bytes.decode('utf-8');start=runtime.index('function ceobeLaunch149w(');end=runtime.index('function ceobeSetPose149w(',start);owner=runtime[start:end]
assert "b.trail=nPlay10(c,'loop',from,()=>({x:b.sprite.position.x,y:3.1,z:b.sprite.position.z})" in owner
out['actualOwner']={'name':'ceobeLaunch149w','runtimeSHA256':hashlib.sha256(runtime_bytes).hexdigest(),'functionSHA256':hashlib.sha256(owner.encode('utf-8')).hexdigest(),'code':owner,'contract':'The actual private trail group follows the real sprite world position; it is not a hero body group. The source root placement must not translate that instance a second time.'}
for key in ['cerber_attack_01_trail','cerber_skill_01_trail','cerber_skill_02_trail','cerber_skill_03_trail']:
 info=inv['effects'][key];go=env.container[info['container']].deref();gd=tree(go);tr=next(ref(go,c['component']) for c in gd['m_Component'] if ref(go,c['component']).type.name=='Transform');td=tree(tr);assert td['m_Father']['m_PathID']==0
 def go_path(o):
  t=tree(o);names=[]
  while True:
   g=ref(o,t['m_GameObject']);names.append(tree(g)['m_Name'])
   if not t['m_Father']['m_PathID']:break
   o=ref(o,t['m_Father']);t=tree(o)
  return '/'.join(reversed(names[:-1]))
 animators=[]
 for a in info['objects']:
  if a['type']!='Animator':continue
  reader=next(o for o in env.objects if o.assets_file.name==a['cab'] and str(o.path_id)==a['pathID']);d=tree(reader);ag=ref(reader,d['m_GameObject']);at=next(ref(ag,c['component']) for c in tree(ag)['m_Component'] if ref(ag,c['component']).type.name=='Transform');p=go_path(at);clips=[]
  if d['m_Controller']['m_PathID']:
   co=ref(reader,d['m_Controller']);ct=tree(co)
   for cp in ct.get('m_AnimationClips',[]):
    if not cp['m_PathID']:continue
    clip=ref(co,cp);c=tree(clip);bindings=c['m_ClipBindingConstant']['genericBindings'];root_bindings=[b for b in bindings if b['typeID']==4 and b['path']==0 and p==''];assert not root_bindings, 'Actual root animation requires a separate conversion'
    clips.append({**ident(clip),'name':c['m_Name'],'genericBindings':clean(bindings),'rootTransformBindings':clean(root_bindings)})
  animators.append({**ident(reader),'ownerPath':p,'controller':clean(d['m_Controller']),'clips':clips})
 rows=[r for rr in bound['bindings'].values() for r in rr if r['hero']=='ceobe' and r.get('sourceEffect')==key]
 trs={'p':[td['m_LocalPosition'][k] for k in 'xyz'],'r':[td['m_LocalRotation'][k] for k in 'xyzw'],'s':[td['m_LocalScale'][k] for k in 'xyz']}
 out['prefabs'][key]={'root':{**ident(tr),'gameObject':ident(go),'parentPathID':'0','trs':trs,'rawTransform':clean(td)},'animators':animators,'particles':[{'nativeParticle':r['nativeParticle'],'nativePath':r['nativePath'],'sourceTransformChain':r['transformChain'],'nativeTransformChain':r['nativeTransformChain']} for r in rows]}
out['sourceBundles']=[{'file':p,'sha256':hashlib.sha256((ark.ROOT/p).read_bytes()).hexdigest()} for p in deps]
destination=HERE/'ceobe/projectile-placement-source.json';destination.parent.mkdir(exist_ok=True);destination.write_text(json.dumps(clean(out),ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
summary={k:{'particles':len(p['particles']),'animators':[(a['ownerPath'],len(a['clips'])) for a in p['animators']]} for k,p in out['prefabs'].items()}
print(json.dumps({'out':str(destination),'prefabs':summary}))
