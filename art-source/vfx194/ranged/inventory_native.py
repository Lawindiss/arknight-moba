"""Read-only native source identity / ability signal inventory for ranged audit.

Uses the installed game's manifest and each selected prefab's own CAB pointers.
No screenshot extraction, reinterpretation of IDs, or game/ writes.
"""
from pathlib import Path
import argparse,sys,json,hashlib
HERE=Path(__file__).resolve().parent;REPO=HERE.parents[2]
sys.path.insert(0,str(REPO/'tools'))
import ark_spine_export as ark
from UnityPy.classes import PPtr
IDS={'eyja':'char_180_amgoat','logos':'char_4133_logos','typhon':'char_2012_typhon','wisdel':'char_1035_wisdel','schwarz':'char_340_shwaz','ceobe':'char_2013_cerber','gdglow':'char_377_gdglow','dusk':'char_2015_dusk','wang':'char_2027_wang','exusiai':'char_1041_angel2'}
sha=lambda b:hashlib.sha256(b).hexdigest()
def refs(v,k=''):
    if isinstance(v,dict):
        if set(v)=={'m_FileID','m_PathID'}:
            if v['m_PathID'] and k not in ('m_Script','m_Shader'):yield v
        else:
            for k,w in v.items():yield from refs(w,k)
    elif isinstance(v,(list,tuple)):
        for w in v:yield from refs(w,k)
def obj(o):return {'cab':o.assets_file.name,'pathID':str(o.path_id),'type':o.type.name,'rawObjectSHA256':sha(o.get_raw_data())}
def clean(v,k=''):
    if isinstance(v,dict):return {key:clean(value,key) for key,value in v.items()}
    if isinstance(v,(list,tuple)):return [clean(value,k) for value in v]
    return str(v) if k=='m_PathID' else v
def main():
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--heroes');ap.add_argument('--id-map',type=Path,help='JSON object of game hero keys to actual char_ID names; replaces the default ten');ap.add_argument('--current-source',type=Path,help='JSON with game, runtimeSHA256 and models(viewKey -> skel/atlas/png URLs)');ap.add_argument('--out',type=Path,default=REPO/'reports/vfx194/ranged');args=ap.parse_args();args.out.mkdir(parents=True,exist_ok=True)
    ids=json.loads(args.id_map.read_text(encoding='utf-8-sig')) if args.id_map else IDS
    sys.path.insert(0,'D:/CodexBuild/ark-moba-collaboration/reports/theresis-11-17-assets/schema');import resource_manifest as schema
    idx=next(ark.ROOT.glob('*.idx'));mf=schema.ROOT_TYPE.GetRootAs(idx.read_bytes()[128:]);bn=[mf.Bundles(i).Name().decode() for i in range(mf.BundlesLength())]
    manifest={}
    for i in range(mf.AssetToBundleListLength()):
        a=mf.AssetToBundleList(i);p=(a.Path()or b'').decode()
        if p:manifest[p]=bn[a.BundleIndex()]
    current=json.loads((args.current_source or args.out/'current-source.json').read_text(encoding='utf-8-sig'));game=Path(current['game']);report={'sourceManifest':{'file':idx.name,'sha256':sha(idx.read_bytes())},'sourceRuntimeSHA256':current['runtimeSHA256'],'heroes':{},'notVisualAcceptance':True}
    for hero in (args.heroes.split(',') if args.heroes else ids):
        native=ids[hero];bundle='charpack/'+native+'.ab';rels=[]
        for selected in [bundle,'chararts/'+native+'.ab','skinpack/'+native+'.ab']:
            if selected not in bn:continue
            row=mf.Bundles(bn.index(selected))
            for rel in [selected]+[bn[row.AllDependencies(i)] for i in range(row.AllDependenciesLength())]:
                if rel not in rels:rels.append(rel)
        env=ark.UnityPy.load(*(str(ark.ROOT/p) for p in rels));record={'nativeId':native,'bundle':bundle,'bundleSHA256':sha((ark.ROOT/bundle).read_bytes()),'dependencies':rels,'prefabs':[],'skeletons':[],'currentModelMatches':[],'abilities':[],'animatorMappings':[],'materialReferences':[]};native_skeletons={}
        for o in env.objects:
            if o.type.name!='TextAsset':continue
            t=o.read()
            if native not in t.m_Name or not t.m_Name.endswith('.skel'):continue
            raw=t.m_Script if isinstance(t.m_Script,bytes) else t.m_Script.encode('utf8','surrogateescape');native_skeletons[sha(raw)]={**obj(o),'name':t.m_Name,'bytes':len(raw),'contentSHA256':sha(raw)}
        record['skeletons']=list(native_skeletons.values())
        for key in [hero,hero+'Build',hero+'Back']:
            model=current.get('models',{}).get(key)
            if not model:continue
            b=(game/model['skel']).read_bytes();h=sha(b);record['currentModelMatches'].append({'viewKey':key,'file':model['skel'],'sha256':h,'nativeMatch':native_skeletons.get(h),'matched':h in native_skeletons})
        roots=[(p,q) for p,q in env.container.items() if p.endswith('.prefab') and native in p and '/battle/' in p]
        record['prefabs']=[{'path':p,**obj(q.deref())} for p,q in roots]
        battle=next((m['nativeMatch']['name'].removesuffix('.skel') for m in record['currentModelMatches'] if m['viewKey']==hero and m['matched']),None)
        active=[(p,q) for p,q in roots if '/prefabs/characters/' in p or battle and p.endswith('/'+('defaultskin' if battle==native else battle)+'.prefab')]
        record['currentBattleSource']=battle;record['activePrefabPaths']=[p for p,q in active]
        stack=[q.deref() for p,q in active];seen=set()
        while stack:
            o=stack.pop();key=(o.assets_file.name,o.path_id)
            if key in seen or o.type.name in ('MonoScript','Shader','AssetBundle','Texture2D','TextAsset'):continue
            seen.add(key);tree=o.read_typetree()
            if o.type.name=='MonoBehaviour':
                picked={k:v for k,v in tree.items() if k in ('m_Name','_animKey','_endAnimKey','_downAnimKey','_downEndAnimKey','_upAnimKey','_upEndAnimKey','_castEffects','_hitEffects','_attachEffects','_inputTargetEffects','_castTargetEffects','_projectileKey','_mountPointType','_mountGroup','_waitForAttackEvent','_runActionOnEvent','_preDelay','_escapeTime','_maxAnimScale','_selector','_animationName','boneName','followXYPosition','followBoneRotation','followSkeletonFlip','_muzzleTransform','_hitTransform','_headTransform') or ('effect' in k.lower() and any(t in k.lower() for t in ('replace','override','pair','map')))}
                if len(picked)>1:record['abilities'].append({**obj(o),'fields':clean(picked)})
                if '_animations' in tree:record['animatorMappings'].append({**obj(o),'animations':tree['_animations']})
            if o.type.name=='Material':record['materialReferences'].append({**obj(o),'name':tree.get('m_Name'),'shader':clean(tree.get('m_Shader')),'properties':clean(tree.get('m_SavedProperties'))})
            for ref in refs(tree):
                try:stack.append(PPtr(m_FileID=ref['m_FileID'],m_PathID=ref['m_PathID'],assetsfile=o.assets_file).deref())
                except Exception:pass
        record['visitedObjects']=len(seen);report['heroes'][hero]=record
        (args.out/('native-'+hero+'.json')).write_text(json.dumps(record,ensure_ascii=False,indent=2,default=str)+'\n',encoding='utf8')
        print(hero,native,'prefabs',len(roots),'rigs',len(record['skeletons']),'matched',[(m['viewKey'],m['matched']) for m in record['currentModelMatches']],'abilities',len(record['abilities']),flush=True)
    (args.out/'native-source-index.json').write_text(json.dumps(report,ensure_ascii=False,indent=2,default=str)+'\n',encoding='utf8')
if __name__=='__main__':main()
