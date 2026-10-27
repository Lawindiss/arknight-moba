"""Bind current ranged particle rows to actual original CAB-scoped components.

Ambiguous or absent matches are reported, never filled by a guessed particle.
This prepares metadata only. It does not change the product or accept visuals.
"""
from pathlib import Path
import argparse,json,math,sys,hashlib
HERE=Path(__file__).resolve().parent;REPO=HERE.parents[2]
HEROES=['eyja','logos','typhon','wisdel','schwarz','ceobe','gdglow','dusk','wang','exusiai']
def safe(v):
    if isinstance(v,dict):return {k:safe(x) for k,x in v.items()}
    if isinstance(v,list):return [safe(x) for x in v]
    if isinstance(v,float) and not math.isfinite(v):return str(v)
    return v
def curve(v):
    if not v:return None
    r={'state':v.get('minMaxState',0),'min':v.get('minScalar',0),'max':v.get('scalar',0)}
    if 'curveMultiplier'in v:r['mult']=v['curveMultiplier']
    for k,n in [('maxCurve','curve'),('minCurve','minCurve')]:
        ks=v.get(k,{}).get('m_Curve',[])
        if ks:r[n]={'t':[x['time'] for x in ks],'v':[x['value'] for x in ks],'in':[x.get('inSlope',0) for x in ks],'out':[x.get('outSlope',0) for x in ks]}
    return safe(r)
def gradient(v):
    if not v:return None
    def col(c):return[c.get(k,1) for k in 'rgba']
    r={'state':v.get('minMaxState',0),'minColor':col(v.get('minColor',{})),'maxColor':col(v.get('maxColor',{}))}
    for k,n in [('maxGradient','grad'),('minGradient','minGrad')]:
        g=v.get(k,{})
        r[n]={'c':[[g.get('ctime'+str(i),0)/65535,*col(g.get('key'+str(i),{}))[:3]] for i in range(g.get('m_NumColorKeys',0))],'a':[[g.get('atime'+str(i),0)/65535,col(g.get('key'+str(i),{}))[3]] for i in range(g.get('m_NumAlphaKeys',0))],'mode':g.get('m_Mode',0),'space':g.get('m_ColorSpace',0)}
    return safe(r)
def modules(t):
    n=t['NoiseModule'];tr=t['TrailModule'];em=t['EmissionModule']
    noise={k:n[k] for k in ['enabled','separateAxes','frequency','damping','octaves','octaveMultiplier','octaveScale','quality','remapEnabled']};noise.update({k:curve(n[k]) for k in ['strength','strengthY','strengthZ','scrollSpeed','remap','remapY','remapZ','positionAmount','rotationAmount','sizeAmount']});noise['raw']=n
    trail={k:tr[k] for k in ['enabled','mode','ratio','minVertexDistance','worldSpace','dieWithParticles','sizeAffectsWidth','sizeAffectsLifetime','inheritParticleColor','textureMode','ribbonCount','splitSubEmitterRibbons','attachRibbonsToTransform','generateLightingData']};trail.update({k:curve(tr[k]) for k in ['lifetime','widthOverTrail']});trail.update({k:gradient(tr[k]) for k in ['colorOverLifetime','colorOverTrail']});trail['raw']=tr
    emission={'enabled':em['enabled'],'rateOverTime':curve(em['rateOverTime']),'rateOverDistance':curve(em['rateOverDistance']),'bursts':[{'time':b['time'],'count':curve(b['countCurve']),'cycleCount':b['cycleCount'],'repeatInterval':b['repeatInterval'],'probability':b['probability']} for b in em.get('m_Bursts',[])],'raw':em}
    return {'nativeNoise194':noise,'nativeTrail194':trail,'nativeEmission194':emission,'sim':t['simulationSpeed']}
def flatten(v):
    if isinstance(v,dict):
        if all(k in v for k in ['effect','name','tex']):yield v
        else:
            for x in v.values():yield from flatten(x)
    elif isinstance(v,list):
        for x in v:yield from flatten(x)
def points(chain):return [float(x) for t in chain or [] for k in ['p','r','s'] for x in t[k]]
def compare(a,b):
    a,b=points(a),points(b)
    if len(a)!=len(b):return 1000+abs(len(a)-len(b))
    return sum(min(100,abs(x-y)) for x,y in zip(a,b))
def main():
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--heroes',default=','.join(HEROES));ap.add_argument('--reports',type=Path,default=REPO/'reports/vfx194/ranged');args=ap.parse_args();reports=args.reports
    current=json.loads((reports/'current-definitions.json').read_text(encoding='utf8'));summary={'sourceRuntimeSHA256':current['runtimeSHA256'],'notVisualAcceptance':True,'heroes':{},'materials':{},'bindings':{}}
    for hero in args.heroes.split(','):
        native=json.loads((reports/('native-effects-'+hero+'.json')).read_text(encoding='utf8'));actual=json.loads((reports/('native-'+hero+'.json')).read_text(encoding='utf8'));sources=[]
        for k,pack in current['constants'].items():
            fx=pack.get('fx',pack)
            if hero in fx.get('data',{}):sources.extend(flatten({'slots':fx['data'][hero],'extra':fx.get('extra',{})}))
        unique={json.dumps(s,sort_keys=True,separators=(',',':')):s for s in sources};rows=list(unique.values());bound=[];unresolved=[];dedup={}
        for r in rows:
            effect=r['effect'] or (r.get('path') or '').split('/')[0];e=native['effects'].get(effect);is_mesh=bool(r.get('originalStaticMesh'))
            if not e:unresolved.append({'effect':effect,'name':r['name'],'tex':r['tex'],'reason':'Exact source prefab not in the original source selection'});continue
            obs=e['objects'];trans={str(o['tree']['m_GameObject']['m_PathID']):o for o in obs if o['type']=='Transform'};byid={o['pathID']:o for o in trans.values()};renders={str(o['tree']['m_GameObject']['m_PathID']):o for o in obs if o['type']==('MeshRenderer' if is_mesh else 'ParticleSystemRenderer')};filters={str(o['tree']['m_GameObject']['m_PathID']):o for o in obs if o['type']=='MeshFilter'}
            cand=[]
            for p in obs:
                if p['type']!=('MeshRenderer' if is_mesh else 'ParticleSystem') or p.get('name')!=r['name']:continue
                pid=str(p['tree']['m_GameObject']['m_PathID']);renderer=renders.get(pid)
                if not renderer or not renderer['materials']:continue
                if is_mesh and str(filters[pid]['tree']['m_Mesh']['m_PathID'])!=str(r.get('originalMeshPathId')):continue
                chain=[];names=[];tr=trans[pid]
                while tr:
                    t=tr['tree'];names.append(tr.get('name'));chain.append({k:[t[n][c] for c in ('xyzw' if k=='r' else 'xyz')] for k,n in [('p','m_LocalPosition'),('r','m_LocalRotation'),('s','m_LocalScale')]});tr=byid.get(str(t['m_Father']['m_PathID']))
                chain.reverse();names.reverse();nativepath='/'.join(names);m=renderer['materials'][0];mt=m['textures'].get('_MainTex',{});score=min(compare(r.get('transformChain'),chain),compare(r.get('transformChain'),chain[1:]))
                if r.get('path') and r['path'].lower()!=nativepath.lower():score+=1000
                # A prefixed runtime texture alias retains the native base name.
                if mt.get('name') and not (r['tex']==mt['name'] or r['tex'].endswith(':'+mt['name'])):score+=10000
                saved=dict(m['properties'].get('m_Colors',[]))
                for k,vals in r.get('mcol',{}).items():
                    if k in saved:score+=sum(abs(float(a)-float(saved[k][c])) for a,c in zip(vals,'rgba'))
                if not is_mesh:
                    life=curve(p['tree']['InitialModule']['startLifetime'])
                    for k in ['min','max']:score+=abs(float(r.get('life',{}).get(k,life[k]))-float(life[k]))
                    for curkey,nativevalue in [('startColor',gradient(p['tree']['InitialModule']['startColor'])),('color',gradient(p['tree']['ColorModule']['gradient']))]:
                        for sub in ['minColor','maxColor']:
                            if sub in r.get(curkey,{}):score+=sum(abs(a-b) for a,b in zip(r[curkey][sub],nativevalue[sub]))
                    for key,field in [('speed','startSpeed'),('size','startSize')]:
                        cv=curve(p['tree']['InitialModule'][field])
                        for k in ['min','max']:score+=abs(float(r.get(key,{}).get(k,cv[k]))-float(cv[k]))
                cand.append((score,p,renderer,chain))
            cand.sort(key=lambda v:v[0])
            if not cand:unresolved.append({'effect':effect,'name':r['name'],'tex':r['tex'],'reason':'No exact original ParticleSystem name and renderer'});continue
            best=cand[0];same=[x for x in cand if abs(x[0]-best[0])<1e-8]
            identities={json.dumps({'m':[{'shader':m['shader']['name'],'passes':m['shader']['passes'],'properties':m['properties'],'pixels':{k:t.get('rgbaSHA256') for k,t in m['textures'].items()}} for m in a[2]['materials']],'modules':None if is_mesh else modules(a[1]['tree'])},sort_keys=True) for a in same}
            if best[0]>=10000 or len(identities)>1:unresolved.append({'effect':effect,'name':r['name'],'tex':r['tex'],'reason':'Ambiguous or different original texture','score':best[0],'candidates':[{'pathID':v[1]['pathID'],'score':v[0]} for v in cand[:6]]});continue
            score,p,renderer,chain=best;materialkeys=[]
            for m in renderer['materials']:
                mk=m['cab']+':'+m['pathID'];materialkeys.append(mk);f=dict(m['properties'].get('m_Floats',[]));pass0=m['shader']['passes'][0];b=pass0['rtBlend0'];resolve=lambda x:f[x['name']] if x.get('name') in f else x.get('val');state={'srcBlend':resolve(b['srcBlend']),'dstBlend':resolve(b['destBlend']),'srcBlendAlpha':resolve(b['srcBlendAlpha']),'dstBlendAlpha':resolve(b['destBlendAlpha']),'zWrite':resolve(pass0['zWrite']),'zTest':resolve(pass0['zTest']),'cull':resolve(pass0['culling'])}
                summary['materials'][mk]={'name':m['name'],'shader':m['shader']['name'],'shaderState':state,'mflt':f,'mcol':{k:[v[c] for c in 'rgba'] for k,v in m['properties'].get('m_Colors',[])},'texenv_st':{k:{'s':[v['m_Scale'][c] for c in 'xy'],'o':[v['m_Offset'][c] for c in 'xy']} for k,v in m['properties'].get('m_TexEnvs',[])},'textures':m['textures'],'provenance':{k:m[k] for k in ['cab','pathID','rawObjectSHA256']}}
            selected_names=[];selected_tr=trans[str(p['tree']['m_GameObject']['m_PathID'])]
            while selected_tr:
                selected_names.append(selected_tr.get('name'));selected_tr=byid.get(str(selected_tr['tree']['m_Father']['m_PathID']))
            selected_native_path='/'.join(reversed(selected_names))
            binding={'hero':hero,'effect':r['effect'],'sourceEffect':effect,'kind':'mesh' if is_mesh else 'particle','name':r['name'],'path':r.get('path',''),'tex':r['tex'],'transformChain':r.get('transformChain',[]),'life':r.get('life'),'startColor':r.get('startColor'),'color':r.get('color'),'speed':r.get('speed'),'size':r.get('size'),'nativePath':selected_native_path,'nativeTransformChain':chain,'nativeParticle':{k:p[k] for k in ['cab','pathID','rawObjectSHA256']},'nativeMaterialKeys194':materialkeys,'matchScore':score,**({} if is_mesh else modules(p['tree']))};key='|'.join([hero,r['effect'] or '',r['name'],r.get('path',''),r['tex']]);dedup.setdefault(key,[]).append(binding);bound.append(binding)
        summary['bindings'].update(dedup);summary['heroes'][hero]={'nativeSkin':actual['currentBattleSource'],'rows':len(rows),'bound':len(bound),'unresolved':unresolved,'originalPositiveRates':sum(r.get('nativeEmission194',{}).get('rateOverTime',{}).get('max',0)>0 for r in bound),'noiseEnabled':sum(r.get('nativeNoise194',{}).get('enabled',False) for r in bound),'trailEnabled':sum(r.get('nativeTrail194',{}).get('enabled',False) for r in bound)}
        print(hero,'rows',len(rows),'bound',len(bound),'unresolved',len(unresolved),flush=True)
    dest=HERE/'bound-native-source.json';dest.write_text(json.dumps(safe(summary),ensure_ascii=False,separators=(',',':'),allow_nan=False)+'\n',encoding='utf8');print(dest,dest.stat().st_size)
if __name__=='__main__':main()
