"""Read-only extraction of the six requested native Pathfinder troop models.

Uses the existing local Unity/LZ4 decoder and optional --schema manifest reader.
Writes only this source directory (or --out), never game/.
"""
from pathlib import Path
import argparse, hashlib, json, sys, struct

HERE=Path(__file__).resolve().parent
REPO=HERE.parents[1]
sys.path.insert(0,str(REPO/'tools'))
import ark_spine_export as ark
from UnityPy.classes import PPtr

ROLES=[('SK1','A','melee'),('SK2','B','melee'),('SK3','A','ranged'),('SK4','B','ranged'),('SK9','A','siege'),('SK10','B','siege')]
sha=lambda b:hashlib.sha256(b).hexdigest()

def native_handbook_rows(raw):
    """Follow each enemyIndex's validated real FlatBuffer record to enemyId.

    Source slots 0/1 are enemyId/enemyIndex. Unlike guessing by enemy numeric
    sequence, this makes every requested SK code traceable to its actual row.
    """
    u=lambda p:struct.unpack_from('<I',raw,p)[0]
    i=lambda p:struct.unpack_from('<i',raw,p)[0]
    def string(p):
        if p<128 or p+4>=len(raw):return None
        n=u(p)
        if n>20000 or p+4+n>=len(raw) or raw[p+4+n]!=0:return None
        try:return raw[p+4:p+4+n].decode('utf8')
        except UnicodeDecodeError:return None
    rows={}
    for code,team,role in ROLES:
        n=code.encode();target=raw.find(struct.pack('<I',len(n))+n+b'\0')
        if target<0:raise RuntimeError('Native handbook lacks '+code)
        found=[]
        for p in range(128,target,4):
            if u(p)!=target-p:continue
            for t in range(max(128,p-160),p,4):
                v=t-i(t)
                if v<128 or v+4>=len(raw):continue
                vl,sz=struct.unpack_from('<HH',raw,v)
                if vl<8 or vl>160 or vl%2 or sz<4 or sz>200 or t+sz>len(raw) or v+vl>len(raw):continue
                off=list(struct.unpack_from('<'+'H'*((vl-4)//2),raw,v+4))
                if p-t not in off or any(x and (x<4 or x>=sz) for x in off) or len(off)<2 or not off[0] or not off[1]:continue
                enemy=string(t+off[0]+u(t+off[0]));index=string(t+off[1]+u(t+off[1]))
                if index==code and enemy and enemy.startswith('enemy_'):found.append({'enemyIndex':index,'enemyId':enemy,'recordOffset':t,'vtableOffset':v,'enemyIdFieldSlot':0,'enemyIndexFieldSlot':1,'team':team,'role':role})
        if len(found)!=1:raise RuntimeError('Ambiguous native handbook row '+code+' '+repr(found))
        rows[code]=found[0]
    return rows

def ptrs(v,key=''):
    if isinstance(v,dict):
        if set(v)=={'m_FileID','m_PathID'}:
            if v['m_PathID'] and key not in ('m_Script','m_Shader'):yield v
        else:
            for k,w in v.items():yield from ptrs(w,k)
    elif isinstance(v,(list,tuple)):
        for w in v:yield from ptrs(w,key)

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--ab-root',type=Path,default=ark.ROOT)
    ap.add_argument('--schema',type=Path,default=Path('D:/CodexBuild/ark-moba-collaboration/reports/theresis-11-17-assets/schema'))
    ap.add_argument('--out',type=Path,default=HERE)
    args=ap.parse_args();root=args.ab_root.resolve();out=args.out.resolve();out.mkdir(parents=True,exist_ok=True)
    sys.path.insert(0,str(args.schema));import resource_manifest as schema
    idx=next(root.glob('*.idx'));mf=schema.ROOT_TYPE.GetRootAs(idx.read_bytes()[128:]);bn=[mf.Bundles(i).Name().decode() for i in range(mf.BundlesLength())]
    manifest_assets={}
    for i in range(mf.AssetToBundleListLength()):
        a=mf.AssetToBundleList(i);p=(a.Path() or b'').decode()
        if p:manifest_assets[p]=bn[a.BundleIndex()]
    handbook_path=next(p for p in manifest_assets if p.startswith('dyn/gamedata/excel/enemy_handbook_table') and p.endswith('.bytes'))
    handbook_bundle=manifest_assets[handbook_path];handbook_env=ark.UnityPy.load(str(root/handbook_bundle));handbook=handbook_env.container[handbook_path].deref();h=handbook.read();raw=h.m_Script if isinstance(h.m_Script,bytes) else h.m_Script.encode('utf8','surrogateescape');rows=native_handbook_rows(raw)
    models=[(code,rows[code]['enemyId'],team,role) for code,team,role in ROLES]
    rels=[]
    for code,name,team,role in models:
        bundle=manifest_assets['dyn/battle/prefabs/enemies/'+name+'.prefab'];row=mf.Bundles(bn.index(bundle))
        for rel in [bundle]+[bn[row.AllDependencies(i)] for i in range(row.AllDependenciesLength())]:
            if rel not in rels:rels.append(rel)
    env=ark.UnityPy.load(*(str(root/r) for r in rels));by_cab={}
    for rel in rels:
        probe=ark.UnityPy.load(str(root/rel))
        def visit(f):
            for name,child in (getattr(f,'files',None)or{}).items():by_cab[name]=rel;visit(child)
        for f in probe.files.values():visit(f)
    report={'version':194,'sourceRoot':str(root),'sourceManifest':{'file':idx.name,'sha256':sha(idx.read_bytes())},'handbook':{'asset':handbook_path,'bundle':handbook_bundle,'cab':handbook.assets_file.name,'pathID':str(handbook.path_id),'rawObjectSHA256':sha(handbook.get_raw_data()),'contentSHA256':sha(raw),'rows':rows},'models':{},'files':[]}
    asset_by_file={}
    for code,name,team,role in models:
        asset_path='dyn/battle/prefabs/enemies/'+name+'.prefab';p=env.container[asset_path];stack=[p.deref()];seen=set();objects={};native_bindings=[];native_attacks=[]
        while stack:
            o=stack.pop();key=(o.assets_file.name,o.path_id)
            if key in seen or o.type.name in ('MonoScript','Shader','AssetBundle'):continue
            seen.add(key);tree=o.read_typetree();nm=tree.get('m_Name','')
            if o.type.name in ('Texture2D','TextAsset') and nm.startswith(name):objects[nm]=o
            if '_animations' in tree:native_bindings.append({'cab':o.assets_file.name,'pathID':str(o.path_id),'rawObjectSHA256':sha(o.get_raw_data()),'animations':tree['_animations']})
            if tree.get('_animKey','').startswith('Attack'):native_attacks.append({'cab':o.assets_file.name,'pathID':str(o.path_id),'rawObjectSHA256':sha(o.get_raw_data()),'animation':tree['_animKey'],'projectile':tree.get('_projectileKey'),'damageType':tree.get('_damageType')})
            for ref in ptrs(tree):
                try:stack.append(PPtr(m_FileID=ref['m_FileID'],m_PathID=ref['m_PathID'],assetsfile=o.assets_file).deref())
                except Exception:pass
        expected=[name+'.skel',name+'.atlas',name,name+'[alpha]']
        if set(objects)!=set(expected):raise RuntimeError('Unexpected selected model objects '+name+' '+str(list(objects)))
        attack='Attack_A' if role=='siege' else 'Attack'
        if not any(a['animation']==attack and not a.get('projectile') for a in native_attacks) and role=='siege':raise RuntimeError('Expected native heavy melee attack binding missing')
        model={'code':code,'native':name,'team':team,'role':role,'prefab':asset_path,'sources':[],'animationMap':{'Idle':'Idle','Move':'Move','Attack':attack,'Die':'Die'},'nativeAnimationBindings':native_bindings,'nativeAttackAbilities':native_attacks}
        def record(o,role,raw,ext,mime):
            file=sha(raw)+ext;(out/file).write_bytes(raw)
            row={'file':file,'url':'assets/'+file,'bytes':len(raw),'sha256':sha(raw),'mime':mime}
            asset_by_file[file]=row;model[role]=row
            model['sources'].append({'role':role,'name':o.read_typetree().get('m_Name'),'type':o.type.name,'cab':o.assets_file.name,'pathID':str(o.path_id),'bundle':by_cab[o.assets_file.name],'rawObjectSHA256':sha(o.get_raw_data())})
        for kind,ext,mime in [('skel','.skel','application/octet-stream'),('atlas','.atlas','text/plain')]:
            o=objects[name+'.'+kind];d=o.read();raw=d.m_Script if isinstance(d.m_Script,bytes) else d.m_Script.encode('utf8','surrogateescape');record(o,kind,raw,ext,mime)
        rgb=objects[name].read();alpha=objects[name+'[alpha]'].read();im=rgb.image.convert('RGBA');mask=alpha.image.getchannel('R')
        if im.size!=mask.size:raise RuntimeError('RGB/alpha dimensions differ')
        im.putalpha(mask)
        import io
        data=io.BytesIO();im.save(data,format='PNG');record(objects[name],'png',data.getvalue(),'.png','image/png')
        model['png'].update(width=im.width,height=im.height)
        model['sources'].append({'role':'alpha','name':name+'[alpha]','type':'Texture2D','cab':objects[name+'[alpha]'].assets_file.name,'pathID':str(objects[name+'[alpha]'].path_id),'bundle':by_cab[objects[name+'[alpha]'].assets_file.name],'rawObjectSHA256':sha(objects[name+'[alpha]'].get_raw_data())})
        model['textureAssembly']='Native RGB plus native separate alpha R channel; no repaint, recoloring or resampling.'
        report['models'][name]=model
        print(name,len(seen),im.size,flush=True)
    report['files']=list(asset_by_file.values());report['bundles']=[{'file':r,'bytes':(root/r).stat().st_size,'sha256':sha((root/r).read_bytes())} for r in rels]
    (out/'native-assets.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
    print(json.dumps({'models':len(report['models']),'assets':len(report['files']),'bytes':sum(a['bytes'] for a in report['files'])}))

if __name__=='__main__':main()

