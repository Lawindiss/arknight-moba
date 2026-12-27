"""py -3 -B tools/fog20.py <4ops.zip> <arknights_tools> <range.json>
Rebuild just the base costume. Source materials point to missing external
bundles; never substitute the differently authored iteration#5 costume.
"""
from pathlib import Path
import sys, zipfile, hashlib, json, zlib, math, uuid
from particle_source import unpack, tree, ref, mat, pairs, walk, cleaned, mesh, nm

out=Path(__file__).resolve().parents[1]/'unity/Assets/Resources/SkillFX/Native19'
source=Path(sys.argv[1])
archive=hashlib.sha256(source.read_bytes()).hexdigest()
assert archive=='6b222a49e4ef3dac1c448ff1ba19e899f938ac77e7a68522533d8dd9e7e718c9'
z=zipfile.ZipFile(source)
def raw(name):return z.read('crownslayer/'+name)
path=next(n for n in z.namelist() if n.startswith('crownslayer/raw/') and n.endswith('.ab'))
roots=unpack(z.read(path),out)
audit=json.loads(Path(sys.argv[3]).read_text(encoding='utf8'))
assert hashlib.sha256(z.read(audit['animation'])).hexdigest()==audit['sha256']
channels={o['pathCRC32']:o for o in audit['nodes'] if o['enabled'] and 'channel' in o}
meshes=json.loads(raw('objects.json'))['lists']['meshes']
meshids=[i for i,(t,obj) in tree.items() if t=='Mesh']
assert [nm(i)for i in meshids]==[m['name']for m in meshes]
names={i:o['file']for i,o in zip(meshids,meshes)}
def geo(name):return mesh(name,raw('meshes/'+name))
def xy(x,y,z=0):return dict(x=x,y=y,z=z)
def part(name,mode=0,**fields):
    return dict(name=name,mode=mode,parent=0,pos=xy(0,0),scale=xy(1,1,1),rot=dict(x=0,y=0,z=0,w=1),**fields)
def root(name):return {**part(name),'parent':-1}
def material(m):
    values=pairs(m,'Floats')
    scale=pairs(m,'TexEnvs').get('_MainTex',{}).get('m_Scale',{'x':1})
    return dict(material=m.get('m_Name',''),tint=pairs(m,'Colors').get('_MainColor',dict(r=1,g=1,b=1,a=1)),
                uvFlow=dict(x=values.get('_MainUSpeed',0),y=values.get('_DissolveUSpeed',0),
                            z=values.get('_DissolveVSpeed',0),w=scale['x']))
def emitter(g,c,mode,tex):
    ps=c['ParticleSystem'];pr=c['ParticleSystemRenderer'];main=ps['InitialModule']
    assert pr['m_Enabled'] and pr['m_RenderMode']!=4 and g['m_IsActive']
    src={k:v for k,v in ps.items() if k in ('lengthInSec','startDelay','looping','InitialModule','EmissionModule','simulationSpeed','moveWithTransform') or (k in ('ColorModule','SizeModule','RotationModule','ShapeModule','VelocityModule','ForceModule','ClampVelocityModule','UVModule') and v['enabled'])}
    n=part(g['m_Name'],mode,**material(mat(pr)),texture=tex,render=pr['m_RenderMode'],alignment=pr['m_RenderAlignment'],vel=pr['m_VelocityScale'],stretch=pr['m_LengthScale'],
           life=main['startLifetime']['scalar'],size=main['startSize']['scalar'],bursts=ps['EmissionModule']['m_BurstCount'],settings=json.dumps(cleaned(src),separators=(',',':'),allow_nan=False))
    tr=c['Transform']
    n.update(pos=tr['m_LocalPosition'],rot=tr['m_LocalRotation'],scale=tr['m_LocalScale'])
    return n

# Project the authored tile perimeter onto a circle, preserving strip UVs,
# seams. Split the long edges so the MOBA radius stays accurate.
def strip(src,label,radius,width):
    uv=src['uv']; verts=[]; coords=[]; tri=[]
    def add(u,v):
        a=(u+.25)*math.tau;r=radius-width*v
        verts.append(xy(r*math.cos(a),r*math.sin(a)));coords.append(dict(x=u,y=v))
    for i in range(0,len(src['tri']),3):
        ids=src['tri'][i:i+3]
        a,b,c=sorted((uv[j] for j in ids),key=lambda x:x['y'])
        if a['y']==b['y']:a,c=c,a
        assert b['y']==c['y'] and a['y']!=c['y']
        for j in range(6):
            def lerp(p,q,k):return (p*(6-k)+q*k)/6
            u=lerp(b['x'],c['x'],j);v=lerp(b['x'],c['x'],j+1)
            # Subdivide the original paired triangles as one strip below.
            if a['y']<b['y']:continue
            base=len(verts)
            for s,t in [(u,0),(u,1),(v,1),(v,0)]:add(s,t)
            tri.extend(base+x for x in [0,1,2,0,2,3])
    assert len(verts)==480
    return dict(name=label,vertices=verts,uv=coords,tri=tri)

name='crosly_skill_03_range'
nodes=[root(name)];outputs=[];seen=[];rims={}
stack=[]
for depth,g,c in walk(roots[name]):
    key=g['m_Name'];stack=stack[:depth]+[key]
    if not g['m_IsActive']:continue
    if key in ('bao','liziyan','lizi (1)'):
        nodes.append(emitter(g,c,{'bao':26,'liziyan':27,'lizi (1)':28}[key],'crosly_09' if key!='lizi (1)' else 'crosly_11'))
    if 'MeshRenderer' not in c:continue
    crc=zlib.crc32('/'.join(stack[1:]).encode());o=channels[crc];seen.append(crc)
    assert o['path']=='/'.join(stack[1:])
    keyframes=o['channel']; curve=dict(x=keyframes['start'],y=keyframes['end'],z=keyframes['v0'],w=keyframes['v1'])
    m=mat(c['MeshRenderer']);data=material(m)
    for chan,v in o.get('constants',{}).items():data['tint'][chan[-1]]=v
    sourceMesh=names[ref(c['MeshFilter']['m_Mesh'])]
    mode={'03_02':21,'05_02':22,'06_02':23,'07':24,'08':25}[m['m_Name']]
    assert keyframes['property']==('_Amount' if mode==21 else '_MainColor.a')
    if mode<=23:
        ring=strip(geo(sourceMesh),sourceMesh+'_'+str(mode),3.0 if mode!=22 else 2.97,.19 if mode==21 else .34)
        nodes.append(part(key,mode,mesh=ring['name'],texture='crosly_09',curve=curve,**data))
        outputs.append(ring)
    else:
        # The 12 parent/child pairs have identical curves per pass.
        # Batch each pass into a single renderer without dropping any source strip.
        if mode not in rims:
            batch=dict(name='Plane004_'+str(mode),vertices=[],uv=[],tri=[])
            rims[mode]=(batch,curve,data);outputs.append(batch)
            nodes.append(part('gao'+str(mode),mode,mesh=batch['name'],texture='crosly_09',curve=curve,**data))
        batch,frozen,props=rims[mode]
        assert curve==frozen and props==data
        pos=next(row['pos']for row in channels.values() if row['path']==('/'.join(stack[1:4])))
        theta=math.atan2(pos['y'],pos['x']);plane=geo(sourceMesh)
        base=len(batch['vertices'])
        for p,uv in zip(plane['vertices'],plane['uv']):
            a=theta+6*p['x']/2.65
            r=2.60 if mode==24 else 2.67
            batch['vertices'].append(xy(r*math.cos(a),r*math.sin(a),-.25+p['y']*(4 if mode==24 else 2)))
            batch['uv'].append(uv)
        batch['tri'].extend(base+i for i in plane['tri'])
assert len(seen)==len(channels)==27 and set(seen)==set(channels)
for batch,_,_ in rims.values():assert len(batch['vertices'])==72
# MOBA interior, using unmodified textures of the same operator (not direct
# R references). Neither a pre-rendered old field nor a new costume.
outputs.append(dict(name='field',vertices=[xy(x,y)for x,y in [(-3,-3),(-3,3),(3,3),(3,-3)]],uv=[dict(x=x,y=y)for x,y in [(0,0),(0,1),(1,1),(1,0)]],tri=[0,1,2,0,2,3]))
nodes.append(part('body',20,mesh='field',texture='crosly_06',material='fog'))
groups=[dict(name=name,nodes=nodes)]
for key in ['crosly_skill_03_hit','crosly_skill_03_hit_02']:
    g,c=next((g,c)for dep,g,c in walk(roots[key]) if g['m_Name']=='jj')
    image=nm(pairs(mat(c['ParticleSystemRenderer']),'TexEnvs')['_MainTex']['m_Texture'])
    assert image in ['crosly_02','crosly_03']
    groups.append(dict(name=key+'_echo',nodes=[root(key+'_echo'),emitter(g,c,29,image)]))
# Original birth includes both banks of streaks and both star emitters.
# The old pack skipped the second bank. All their ancestors are identities.
for key in ['crosly_skill_03_birth_start','crosly_skill_03_end_start']:
    group=[root(key)]
    for dep,g,c in walk(roots[key]):
        pr=c.get('ParticleSystemRenderer')
        if not pr or not pr['m_Enabled']:continue
        k=g['m_Name']
        mode=(30 if k.startswith('yanwu') else 31 if k=='yan01' else
              32 if k.startswith('xingdian') or k=='tezi' else 33 if k=='bao' else 34)
        ps=c['ParticleSystem']
        uv=ps['UVModule']
        assert (not uv['enabled'] and mode not in (31,32)) or (mode in (31,32) and uv['tilesX']==uv['tilesY']==2)
        group.append(emitter(g,c,mode,'crosly_09' if mode<=31 else 'crosly_11'))
    assert len(group)==(11 if 'birth' in key else 4)
    groups.append(dict(name=key,nodes=group))
# jian uses Unity's built-in quad. Keep its position, scale and texture transform.
key='crosly_skill_03_buff'
g,c=next((g,c)for _,g,c in walk(roots[key]) if g['m_Name']=='jian')
tr=c['Transform'];mt=mat(c['MeshRenderer']);tex=pairs(mt,'TexEnvs')['_MainTex']
assert nm(tex['m_Texture'])=='crosly_05' and c['MeshFilter']['m_Mesh']['m_PathID']==10210
quad=dict(name='jian',vertices=[xy(x*.5,y*.5)for x,y in [(-1,-1),(-1,1),(1,1),(1,-1)]],
          uv=[dict(x=x*tex['m_Scale']['x']+tex['m_Offset']['x'],y=y*tex['m_Scale']['y']+tex['m_Offset']['y'])for x,y in [(0,0),(0,1),(1,1),(1,0)]],tri=[0,1,2,0,2,3])
outputs.append(quad)
sword=part('jian',35,mesh='jian',texture='crosly_05',**material(mt))
sword.update(pos=tr['m_LocalPosition'],rot=tr['m_LocalRotation'],scale=tr['m_LocalScale'])
groups.append(dict(name=key,nodes=[root(key),sword]))
for image in ('crosly_02','crosly_03','crosly_05','crosly_06','crosly_09','crosly_11'):
    dest=out/(image+'.png')
    data=raw('textures/'+image+'.png')
    if dest.exists():assert dest.read_bytes()==data
    else:dest.write_bytes(data)
    meta=Path(str(dest)+'.meta')
    if not meta.exists():
        tmpl=(out/'crosly_06.png.meta').read_text()
        meta.write_text(tmpl.replace(tmpl.splitlines()[1],'guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'ash/fog20/'+image).hex),encoding='utf8')
pack=dict(archive=archive,hero='Fog20',groups=groups,meshes=outputs)
(out/'Fog20.qfx').write_bytes(json.dumps(cleaned(pack),allow_nan=False,separators=(',',':')).encode())
print('FOG20_SOURCE_PASS',len(seen),'active curves; 2 batches;',len(groups),'groups')
