"""Read only exact local EW character/skin/token sources. No product writes."""
from pathlib import Path
import sys, json, hashlib
HERE=Path(__file__).resolve().parent; REPO=HERE.parents[1]
sys.path.insert(0,str(REPO/'tools')); import ark_spine_export as ark
sys.path.insert(0,'D:/CodexBuild/ark-moba-collaboration/reports/theresis-11-17-assets/schema'); import resource_manifest as schema
from UnityPy.classes import PPtr
sha=lambda b:hashlib.sha256(b).hexdigest()
def clean(v,k=''):
 if isinstance(v,dict):return {n:clean(w,n) for n,w in v.items()}
 if isinstance(v,(list,tuple)):return [clean(w,k) for w in v]
 return str(v) if k=='m_PathID' else v
def identity(o):return {'cab':o.assets_file.name,'pathID':str(o.path_id),'class':o.type.name,'rawSHA256':sha(o.get_raw_data())}
def deref(o,p):return PPtr(m_FileID=p['m_FileID'],m_PathID=p['m_PathID'],assetsfile=o.assets_file).deref()
idx=next(ark.ROOT.glob('*.idx'));mf=schema.ROOT_TYPE.GetRootAs(idx.read_bytes()[128:]);bn=[mf.Bundles(i).Name().decode() for i in range(mf.BundlesLength())]
manifest={}
for i in range(mf.AssetToBundleListLength()):
 a=mf.AssetToBundleList(i);p=(a.Path()or b'').decode()
 if p:manifest[p]=bn[a.BundleIndex()]
selected=[p for p in manifest if '/battle/prefabs/' in p and ('char_1035_wisdel' in p or 'token_10035_wisdel_wward' in p) and ('/skins/' in p or '/characters/' in p or '/tokens/' in p or '[uc]tokens/' in p)]
selected += [p for p in manifest if '/battle/prefabs/[uc]projectiles/' in p and p.rsplit('/',1)[-1] in ('projectile_chr_wisdel_default.prefab','projectile_chr_wisdel_default_graphic.prefab','projectile_chr_wisdel_default_logic.prefab','projectile_chr_wisdel_token.prefab','projectile_chr_wisdel_token_graphic.prefab','projectile_chr_wisdel_token_logic.prefab')]
selected += [p for p in manifest if p.endswith('/sktok_wisdel_wward.prefab')]
rels=[]
for p in selected:
 bundle=manifest[p];row=mf.Bundles(bn.index(bundle))
 for r in [bundle]+[bn[row.AllDependencies(i)] for i in range(row.AllDependenciesLength())]:
  if r not in rels:rels.append(r)
env=ark.UnityPy.load(*(str(ark.ROOT/p) for p in rels))
roots={}
for p in selected:
 if p not in env.container:raise ValueError(p)
 root=env.container[p].deref();pending=[root];seen=set();nodes=[]
 while pending:
  o=pending.pop();key=(o.assets_file.name,o.path_id)
  if key in seen:continue
  seen.add(key);raw=o.read_typetree();row={**identity(o),'raw':clean(raw)}
  if o.type.name=='GameObject':
   for c in raw.get('m_Component',[]):pending.append(deref(o,c['component']))
  elif o.type.name=='Transform':
   for c in raw.get('m_Children',[]):
    child=deref(o,c);pending.append(child);pending.append(deref(child,child.read_typetree()['m_GameObject']))
  elif o.type.name=='MonoBehaviour':
   script=deref(o,raw['m_Script']);row['script']={**identity(script),'raw':clean(script.read_typetree())}
   for k in ['_front','_back']:
    value=raw.get(k)
    if isinstance(value,dict):
     for n,ptr in value.items():
      if isinstance(ptr,dict) and ptr.get('m_PathID'):
       try:
        q=deref(o,ptr);pending.append(q)
        qt=q.read_typetree()
        if 'm_GameObject' in qt:pending.append(deref(q,qt['m_GameObject']))
       except Exception:pass
  nodes.append(row)
 roots[p]={'bundle':manifest[p],'root':identity(root),'objects':nodes}
effects={p:bundle for p,bundle in manifest.items() if '/battle/prefabs/effects/' in p and 'wisdel' in p}
out={'kind':'ew195-original-source-inventory','manifest':{'file':idx.name,'sha256':sha(idx.read_bytes())},'dependencies':rels,'roots':roots,'effectManifest':effects,'productWrites':False}
HERE.mkdir(parents=True,exist_ok=True);(HERE/'inventory-source.json').write_text(json.dumps(out,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'roots':len(roots),'objects':{p:len(v['objects']) for p,v in roots.items()},'effectManifest':len(effects),'file':str(HERE/'inventory-source.json')},ensure_ascii=True))
