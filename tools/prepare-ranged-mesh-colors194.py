"""Prepare exact PS Renderer / current mesh geometry joins for ranged COLOR."""
from pathlib import Path
import json
ROOT=Path(__file__).resolve().parents[1];HERE=ROOT/'art-source/vfx194/ranged'
read=lambda p:json.loads(p.read_text(encoding='utf-8'))
source=read(HERE/'bound-native-source.json');current=read(ROOT/'reports/vfx194/ranged/current-definitions.json')['constants'];groups=[]
def layers(v):
    if isinstance(v,dict):
        if all(k in v for k in ['name','effect','tex']):yield v
        else:
            for x in v.values():yield from layers(x)
    elif isinstance(v,list):
        for x in v:yield from layers(x)
for hero in ['eyja','logos','typhon','wisdel','schwarz','ceobe','gdglow','dusk','exusiai']:
    audit=read(ROOT/f'reports/vfx194/ranged/native-effects-{hero}.json');candidates=[]
    if hero=='eyja':
        pack=read(HERE/'eyja/native-data.json')
        for rows in pack['effects'].values():
            for r in rows:
                if r.get('mesh') and r.get('renderMode')==4 and r['native']['activeInHierarchy']:
                    candidates.append((r,pack['meshes'][r['mesh']],r['native']['cab'],r['native']['particlePathID'],r['effect']))
    else:
        for pack in current.values():
            fx=pack.get('fx',pack)
            if hero not in fx.get('data',{}):continue
            for r in layers({'data':fx['data'][hero],'extra':fx.get('extra',{})}):
                if not r.get('mesh') or r.get('renderMode')!=4:continue
                key='|'.join([hero,r.get('effect')or'',r['name'],r.get('path')or'',r['tex']]);bs=source['bindings'].get(key,[])
                if not bs:continue
                fields=['transformChain','life','startColor','color','speed','size']
                exact=[b for b in bs if all(b.get(k)==r.get(k) for k in fields)]
                b=(exact or bs)[0]
                if b['kind']!='particle':continue
                mesh=fx.get('meshes',{}).get(r['mesh'])
                if mesh is None:continue
                candidates.append((r,mesh,b['nativeParticle']['cab'],b['nativeParticle']['pathID'],b['sourceEffect']))
    entries={}
    for r,mesh,cab,pid,effect in candidates:
        key=cab+':'+pid;obs=audit['effects'][effect]['objects'];ps=next(o for o in obs if o['type']=='ParticleSystem' and o['cab']==cab and o['pathID']==pid)
        renderer=next(o for o in obs if o['type']=='ParticleSystemRenderer' and o['cab']==cab and o['tree']['m_GameObject']['m_PathID']==ps['tree']['m_GameObject']['m_PathID'])
        if renderer['tree']['m_RenderMode']!=4:continue
        row={'key':key,'hero':hero,'renderer':{k:renderer[k] for k in ['cab','pathID']},'meshAlias':r['mesh'],'geometry':mesh}
        if key in entries:assert entries[key]['geometry']==row['geometry'],'Same exact source particle must have identical ordered geometry'
        entries[key]=row
    files=[]
    for record in audit['bundles'].values():
        for p in record['dependencies']:
            full=str(Path(audit.get('sourceRoot','D:/Hypergryph Launcher/games/Arknights Game/Arknights_Data/StreamingAssets/AB/Windows'))/p)
            if full not in files:files.append(full)
    groups.append({'name':hero,'files':files,'entries':list(entries.values())})
out=ROOT/'reports/vfx194/ranged/mesh-color-input.json';out.write_text(json.dumps({'groups':groups},separators=(',',':')),encoding='utf-8');print(out,{g['name']:len(g['entries']) for g in groups})
