"""Inspect only original Mudrock Obsidian VFX. Never writes game or old authors."""
from pathlib import Path
import collections, hashlib, importlib.util, json, sys

HERE=Path(__file__).resolve().parent
REPO=HERE.parents[2]
sys.path.insert(0,str(REPO/'tools'))
import ark_spine_export as ark
from UnityPy.classes import PPtr

ROOT=Path(r'D:/Hypergryph Launcher/games/Arknights Game/Arknights_Data/StreamingAssets/AB/Windows')
spec=importlib.util.spec_from_file_location('texas_native_deps',REPO/'art-source/texas193/export_native_assets.py')
dep=importlib.util.module_from_spec(spec);spec.loader.exec_module(dep)
paths=[ROOT/r for r in [*dep.DEPENDENCIES,'battle/prefabs/effects/mudrok.ab','skinpack/char_311_mudrok.ab','charpack/char_311_mudrok.ab','chararts/char_311_mudrok.ab']]+[ROOT.parents[2]/'Resources/unity default resources']
assert all(p.is_file() for p in paths)
env=ark.UnityPy.load(*(str(p) for p in paths));cache={}
def sha(b):return hashlib.sha256(b).hexdigest()
def identity(o):return o.assets_file.name+':'+str(o.path_id)
def tree(o):
 k=identity(o)
 if k not in cache:cache[k]=o.read_typetree()
 return cache[k]
def ref(o,p):return PPtr(m_FileID=p['m_FileID'],m_PathID=p['m_PathID'],assetsfile=o.assets_file).deref()
def clean(v,key=''):
 if isinstance(v,dict):return {k:clean(x,k) for k,x in v.items()}
 if isinstance(v,(list,tuple)):return [clean(x,key) for x in v]
 if key=='m_PathID':return str(v)
 return v
def provenance(o):return {'cab':o.assets_file.name,'pathID':str(o.path_id),'rawSHA256':sha(o.get_raw_data())}
def hierarchy(root):
 todo=[root];found={}
 while todo:
  o=todo.pop();k=identity(o)
  if k in found:continue
  found[k]=o;d=tree(o)
  if o.type.name=='GameObject':todo.extend(ref(o,c['component']) for c in d.get('m_Component',[]))
  if o.type.name=='Transform':todo.extend(ref(o,p) for p in d.get('m_Children',[]));todo.append(ref(o,d['m_GameObject']))
 return found
def clip(o):
 d=tree(o);muscle=d.get('m_MuscleClip',{});bindings=d.get('m_ClipBindingConstant',{}).get('genericBindings',[])
 return {'name':d.get('m_Name'),**provenance(o),'duration':muscle.get('m_StopTime'),'bindings':clean(bindings),'raw':clean(d)}
prefabs={};materials={};clips={};drivers={}
for container,ptr in sorted(env.container.items()):
 if not(container.startswith('dyn/battle/prefabs/effects/mudrok_') and 'ambiencesynesthesia#2' in container.lower()):continue
 go=ptr.deref();found=hierarchy(go);trans={tree(o)['m_GameObject']['m_PathID']:o for o in found.values() if o.type.name=='Transform'};by_id={o.path_id:o for o in trans.values()}
 def node(go_id):
  cur=trans[go_id];names=[];active=True
  while cur:
   d=tree(cur);g=ref(cur,d['m_GameObject']);gd=tree(g);active=active and bool(gd.get('m_IsActive',True));names.append(gd['m_Name']);cur=by_id.get(d['m_Father']['m_PathID'])
  return {'path':'/'.join(reversed(names)),'activeInHierarchy':active}
 rows=[];anims=[];mb=[]
 for o in found.values():
  typ=o.type.name;d=tree(o)
  if typ in ['MeshRenderer','ParticleSystemRenderer','TrailRenderer']:
   row={**node(d['m_GameObject']['m_PathID']),'type':typ,'enabled':bool(d.get('m_Enabled')),**provenance(o),'materials':[]}
   for p in d.get('m_Materials',[]):
    if not p['m_PathID']:continue
    mat=ref(o,p);key=identity(mat);row['materials'].append(key)
    if key not in materials:
     md=tree(mat);sd=tree(ref(mat,md['m_Shader']));properties=md.get('m_SavedProperties',{});tex={}
     for name,entry in properties.get('m_TexEnvs',[]):
      if not entry['m_Texture']['m_PathID']:continue
      texture=ref(mat,entry['m_Texture']);td=tree(texture)
      tex[name]={'name':td.get('m_Name'),**provenance(texture),'width':td.get('m_Width'),'height':td.get('m_Height'),'format':td.get('m_TextureFormat'),'scale':entry['m_Scale'],'offset':entry['m_Offset']}
     materials[key]={'name':md.get('m_Name'),'shader':sd.get('m_ParsedForm',{}).get('m_Name'),**provenance(mat),'textures':tex,'savedProperties':clean(properties),'shaderState':clean(sd.get('m_ParsedForm',{}).get('m_SubShaders',[{}])[0].get('m_Passes',[{}])[0].get('m_State',{}))}
   rows.append(row)
  elif typ=='Animator':
   if d['m_Controller']['m_PathID']:
    controller=ref(o,d['m_Controller']);cd=tree(controller)
    for p in cd.get('m_AnimationClips',[]):
     if p['m_PathID']:
      obj=ref(controller,p);key=identity(obj);clips[key]=clip(obj);anims.append(key)
  elif typ=='Animation':
   for p in d.get('m_Animations',[]):
    if p['m_PathID']:
     obj=ref(o,p);key=identity(obj);clips[key]=clip(obj);anims.append(key)
  elif typ=='MonoBehaviour':
   key=identity(o);drivers[key]={'type':typ,**provenance(o),'raw':clean(d)};mb.append(key)
 prefabs[tree(go)['m_Name']]={'container':container,**provenance(go),'types':dict(collections.Counter(o.type.name for o in found.values())),'renderers':rows,'clips':anims,'drivers':mb}
assert prefabs
source={'skin':'Obsidian / 黑曜石','skinKey':'char_311_mudrok_ambienceSynesthesia#2','files':[{**({'file':p.relative_to(ROOT).as_posix()} if p.is_relative_to(ROOT) else {'file':str(p)}),'bytes':p.stat().st_size,'sha256':sha(p.read_bytes())} for p in paths],'prefabs':prefabs,'materials':materials,'clips':clips,'drivers':drivers}
(HERE/'native-inspection.json').write_text(json.dumps(source,ensure_ascii=False,indent=2),encoding='utf-8')
summary={'prefabs':len(prefabs),'particleRenderers':sum(sum(r['type']=='ParticleSystemRenderer' for r in p['renderers']) for p in prefabs.values()),'meshRenderers':sum(sum(r['type']=='MeshRenderer' for r in p['renderers']) for p in prefabs.values()),'materials':len(materials),'clips':len(clips),'shaderFamilies':dict(collections.Counter(m['shader'] for m in materials.values())),'profiles':{n:{'types':p['types'],'activeRenderers':sum(r['enabled'] and r['activeInHierarchy'] for r in p['renderers']),'clips':[clips[k]['name'] for k in p['clips']]} for n,p in prefabs.items()}}
(HERE/'inspection-summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8');print(json.dumps(summary,ensure_ascii=False))
