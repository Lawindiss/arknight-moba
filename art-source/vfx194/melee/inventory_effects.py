"""Read-only, CAB-scoped original effect/material/texture inventory.

The output is source evidence, never a visual-acceptance result. Each selected
container is traversed through its own PPtr graph. No global PathID lookup.
"""
from pathlib import Path
from collections import Counter
import argparse, hashlib, json, sys, gc, math

HERE=Path(__file__).resolve().parent;REPO=HERE.parents[2]
sys.path.insert(0,str(REPO/'tools'))
import ark_spine_export as ark
from UnityPy.classes import PPtr

sha=lambda b:hashlib.sha256(b).hexdigest()
def clean(v,k=''):
    if isinstance(v,dict):return {key:clean(x,key) for key,x in v.items()}
    if isinstance(v,(list,tuple)):return [clean(x,k) for x in v]
    if isinstance(v,float) and not math.isfinite(v):return 'Infinity' if v>0 else '-Infinity' if v<0 else 'NaN'
    return str(v) if k=='m_PathID' else v
def ident(o):return o.assets_file.name+':'+str(o.path_id)
def provenance(o):return {'cab':o.assets_file.name,'pathID':str(o.path_id),'type':o.type.name,'rawObjectSHA256':sha(o.get_raw_data())}
def strings(v):
    if isinstance(v,str):yield v
    elif isinstance(v,dict):
        for x in v.values():yield from strings(x)
    elif isinstance(v,list):
        for x in v:yield from strings(x)

def main():
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--heroes',default='eyja');ap.add_argument('--out',type=Path,default=REPO/'reports/vfx194/melee/native');args=ap.parse_args();out=args.out;out.mkdir(parents=True,exist_ok=True)
    sys.path.insert(0,'D:/CodexBuild/ark-moba-collaboration/reports/theresis-11-17-assets/schema');import resource_manifest as schema
    idx=next(ark.ROOT.glob('*.idx'));mf=schema.ROOT_TYPE.GetRootAs(idx.read_bytes()[128:]);bn=[mf.Bundles(i).Name().decode() for i in range(mf.BundlesLength())];manifest={}
    for i in range(mf.AssetToBundleListLength()):
        a=mf.AssetToBundleList(i);p=(a.Path()or b'').decode()
        if p:manifest[p]=bn[a.BundleIndex()]
    current=json.loads((out/'current-definitions.json').read_text(encoding='utf8'));inventory=json.loads((out/'current-source.json').read_text(encoding='utf8'))
    from PIL import Image
    for hero in args.heroes.split(','):
        native=json.loads((out/('native-'+hero+'.json')).read_text(encoding='utf8'));effects={}
        for collection in inventory['heroes'][hero]['collections']:
            for slot in collection['slots']:
                for phase,layers in slot['phases'].items():
                    for r in layers:
                        if r.get('effect'):effects.setdefault(r['effect'],[]).append({'slot':slot['slot'],'phase':phase,'collection':collection['constant']})
        for entry in json.loads((HERE/'current-rows.json').read_text(encoding='utf-8')):
            if entry['hero']!=hero:continue
            r=entry['r'];name=r.get('path','').split('/')[0] or r['effect']
            if 'dyn/battle/prefabs/effects/'+name+'.prefab' in manifest:effects.setdefault(name,[]).append({'currentNativeHierarchy':r.get('path')})
        # Include the actual selected skin replacements and native ability refs.
        for ability in native['abilities']:
            for s in strings(ability['fields']):
                if 'dyn/battle/prefabs/effects/'+s+'.prefab' in manifest:effects.setdefault(s,[]).append({'nativeAbility':ability['pathID']})
        bundle_effects={};unresolved=[]
        for name,uses in effects.items():
            p='dyn/battle/prefabs/effects/'+name+'.prefab'
            if p not in manifest:
                matches=[x for x in manifest if x.casefold()==p.casefold()]
                if len(matches)==1:p=matches[0]
            if p not in manifest:unresolved.append({'name':name,'reason':'Exact original manifest path absent'});continue
            bundle_effects.setdefault(manifest[p],[]).append((name,p,uses))
        result={'hero':hero,'sourceRuntimeSHA256':inventory['runtimeSHA256'],'nativeBattleSource':native['currentBattleSource'],'notVisualAcceptance':True,'effects':{},'unresolved':unresolved,'bundles':{}}
        for bundle,entries in bundle_effects.items():
            row=mf.Bundles(bn.index(bundle));rels=[bundle]+[bn[row.AllDependencies(i)] for i in range(row.AllDependenciesLength())]
            env=ark.UnityPy.load(*(str(ark.ROOT/p) for p in rels));containers=dict(env.container.items());result['bundles'][bundle]={'sha256':sha((ark.ROOT/bundle).read_bytes()),'dependencies':rels};cache={};materials={};textures={}
            def tree(o):
                k=ident(o)
                if k not in cache:cache[k]=o.read_typetree()
                return cache[k]
            def ref(o,p):return PPtr(m_FileID=p['m_FileID'],m_PathID=int(p['m_PathID']),assetsfile=o.assets_file).deref()
            def texture(o):
                k=ident(o)
                if k not in textures:
                    d=o.read();im=d.image.convert('RGBA');textures[k]={**provenance(o),'name':d.m_Name,'width':im.width,'height':im.height,'rgbaSHA256':sha(im.tobytes())}
                return textures[k]
            def material(o):
                k=ident(o)
                if k in materials:return materials[k]
                t=tree(o);saved=t.get('m_SavedProperties',{});d={**provenance(o),'name':t.get('m_Name'),'properties':clean(saved),'validKeywords':t.get('m_ValidKeywords',t.get('m_ShaderKeywords','').split()),'textures':{}}
                for key,spec in saved.get('m_TexEnvs',[]):
                    if spec['m_Texture']['m_PathID']:
                        try:d['textures'][key]=texture(ref(o,spec['m_Texture']))
                        except Exception as e:d['textures'][key]={'unresolved':type(e).__name__+':'+str(e)}
                if t.get('m_Shader',{}).get('m_PathID'):
                    try:
                        sh=ref(o,t['m_Shader']);form=tree(sh).get('m_ParsedForm',{});d['shader']={**provenance(sh),'name':form.get('m_Name'),'passes':[clean(p.get('m_State',{})) for sub in form.get('m_SubShaders',[]) for p in sub.get('m_Passes',[])]}
                    except Exception as e:d['shader']={'unresolved':type(e).__name__+':'+str(e)}
                materials[k]=d;return d
            for name,p,uses in entries:
                root=containers.get(p)
                if root is None:result['unresolved'].append({'name':name,'reason':'Manifest bundle container missing'});continue
                selected={};stack=[root.deref()]
                while stack:
                    o=stack.pop();k=ident(o)
                    if k in selected:continue
                    selected[k]=o;t=tree(o)
                    if o.type.name=='GameObject':stack.extend(ref(o,c['component']) for c in t.get('m_Component',[]))
                    elif o.type.name=='Transform':stack.extend([ref(o,t['m_GameObject'])]+[ref(o,x) for x in t.get('m_Children',[])])
                objects=[]
                for o in selected.values():
                    t=tree(o);d=provenance(o)
                    go=None
                    if t.get('m_GameObject',{}).get('m_PathID'):
                        try:go=tree(ref(o,t['m_GameObject']))
                        except Exception:pass
                    if go:d.update(name=go.get('m_Name'),activeSelf=go.get('m_IsActive'))
                    elif 'm_Name'in t:d['name']=t['m_Name']
                    if o.type.name in ('Transform','ParticleSystem','ParticleSystemRenderer','TrailRenderer','MeshRenderer','MeshFilter','Animator','Animation','MonoBehaviour'):
                        d['tree']=clean(t)
                    if o.type.name in ('ParticleSystemRenderer','TrailRenderer','MeshRenderer'):
                        d['materials']=[material(ref(o,x)) for x in t.get('m_Materials',[]) if x['m_PathID']]
                    objects.append(d)
                result['effects'][name]={'container':p,'bundle':bundle,'root':provenance(root.deref()),'uses':uses,'types':dict(Counter(o.type.name for o in selected.values())),'objects':objects}
            del env,cache,materials,textures;gc.collect()
        # Resolve current layer texture pixels separately. A matching name alone
        # never establishes that a selected skin's pixels/materials are active.
        current_tex={}
        for collection in inventory['heroes'][hero]['collections']:
            pack=current['constants'][collection['constant']];fx=pack.get('fx',pack)
            for row in fx.get('data',{}).get(hero,[]):
                for layers in row.get('phases',{}).values():
                    for r in layers:
                        for tex in set([r.get('tex')]+list(r.get('texenv',{}).values()))-{None}:
                            url=fx.get('tex',{}).get(tex)
                            if not url:continue
                            fp=Path(inventory['game'])/url
                            if not fp.is_file():continue
                            im=Image.open(fp).convert('RGBA');current_tex[collection['constant']+':'+tex]={'url':url,'fileSHA256':sha(fp.read_bytes()),'width':im.width,'height':im.height,'rgbaSHA256':sha(im.tobytes())}
        result['currentLayerTextures']=current_tex
        fp=out/('native-effects-'+hero+'.json');fp.write_text(json.dumps(clean(result),ensure_ascii=False,indent=2,default=str,allow_nan=False)+'\n',encoding='utf8');print(hero,'bundles',len(bundle_effects),'effects',len(result['effects']),'unresolved',len(result['unresolved']),'reportBytes',fp.stat().st_size,flush=True)

if __name__=='__main__':main()

