"""Rebuild Windows VFX clips from the supplied 4-operator archive.
py -3 -B tools/native19.py <archive> <arknights_tools>
The mesh index follows the archive's object order, including duplicate names.
"""
from pathlib import Path
import sys,zipfile,json,hashlib,math
from particle_source import cleaned, mesh, walk, unpack, mat, nm, pairs, ref, tree
am=Path(__file__).resolve().parents[1]
out=am/'unity/Assets/Resources/SkillFX/Native19'
out.mkdir(exist_ok=True)
source=Path(sys.argv[1])
archive=hashlib.sha256(source.read_bytes()).hexdigest()
assert archive=="6b222a49e4ef3dac1c448ff1ba19e899f938ac77e7a68522533d8dd9e7e718c9"
z=zipfile.ZipFile(source)
# Shader channels: flecks, glint, ring, shadow, directional flash,
# smoke, native texture, brush, dark rim, radial mesh and ground.
def parts(**kw):return kw
maps={
'hellagur':{
'attack_01_start':parts(hammer_liang=8,hammer_andi=9,baoci=5),
'attack_01_hit':parts(xian=1,andi=4,star=2,baoci=5,huan=3),
'skill_01_start':{'1_hammer_liang':8,'2_hammer_liang':8,'1_hammer_andi':9,'2_hammer_andi':9,'baoci':5,'ray':2},
'skill_02_start':parts(suduxian=1,baoci=5,ray=2,baoshan=4),
'skill_02_hit':{'1_hammer_liang':8,'2_hammer_liang':8,'3_hammer_liang':8,'manyue':3},
'skill_02_hit_02':parts(xian=1,star=2,huan=3,baoci=5),
'skill_03_buff':parts(daoguang=7,lizi=1,liangsechaorao=10),
'skill_03_range':parts(dao_l=7,dao_a=7,hammer_liang=8,hammer_andi=9,qiliang=10,qilang=10,baoci=1,lizi=1)
},
'chongyue':{
'attack_start_a':parts(xian_01=8,xian_02=8,xian_hei=9,baoshan=2,lizi_hei=7,lizi_2=1),
'attack_start_b':parts(xian_01=8,xian_02=8,xian_hei=9,baoshan=2,lizi_hei=7,lizi_2=1),
'attack_hit_01':parts(bg_01=4,baohuan=3,baozx=5,baoci=2,lizi_hei=7,lizi_2=1),
'skill_01_start_01':parts(xian_01=8,xian_02=8,xian_hei=9,sdx=1,baoshan=2,lizi_hei=7,lizi_2=1),
'skill_01_hit_01':parts(baohuan=3,baozx=5,baoan=4,baoci=2,lizi_hei=7,lizi_2=1),
'skill_02_start_01':{'3':8,'1':8,'an':9,'lizi_hei':7,'lizi_2':1,'baoshan':2},
'skill_02_range_02':parts(yezi_01=7,yezi_02=1,baoci=5,wenli=10),
'skill_03_start_01':{'3':8,'1':8,'an':9,'lizi_hei':7,'lizi_2':1,'baoshan':2},
'skill_03_hit_01':{'baohuan':3,'baozao':10,'lizi_hei':7,'lizi_hei (1)':7,'baozx':5,'lizi_2':1},
'skill_03_buff':parts(lizi_1=7,lizi_0=7,lizi_01=7,qiliuhei=10,huan=10),
'skill_03_start_05':parts(baohuan=3,sdx=1,lizi_hei=7,lizi_2=1,baoshan=2),
'buff_01_hit':parts(bao=7)
},
'crownslayer':{
'attack_a_start':parts(liang=12,andi=9),
'attack_b_start':parts(liang=12,andi=9),
'attack_01_hit':{'an':4,'xian':1,'bao':5,'dianadd (2)':13,'suyan':14},
'skill_01_buff':parts(yan01=6,lizi=1,addx=10),
'skill_01_a_start':parts(liang=12,andi=9,cl=8),
'skill_01_b_start':parts(liang=12,andi=9,cl=8),
'skill_01_hit':{'xian':1,'bao':5,'dianadd (2)':13,'suyan':14},
'skill_02_birth_start':parts(xingdian=1,suduxian=1,yanwu=6,yanwu02=6,yanwu03=6,bao=5),
'skill_02_end_hit':{'xingdian':1,'baohuan':3,'baoci (4)':7,'baoci (5)':7,'suduxian_dao':15,'dilie1 (2)':7,'lizi':1},
'skill_03_birth_start':parts(xingdian=1,suduxian=1,yanwu=6,yanwu02=6,yanwu03=6,tezi=1,yan01=6),
'skill_03_end_start':parts(bao=5,yan01=6,xian=1),
'skill_03_hit':{'xian':1,'dianadd (2)':13,'suyan':14,'liang':12,'andi':9},
'skill_03_hit_02':{'xian':1,'dianadd (2)':13,'suyan':14,'liang':12,'andi':9}
}}
for hero,selected in maps.items():
    path=next(n for n in z.namelist() if n.startswith(hero+'/raw/') and n.endswith('.ab'))
    prefix=Path(path).name.split('.')[0]
    roots=unpack(z.read(path),out)
    objlist=json.loads(z.read(hero+'/objects.json'))['lists']['meshes']
    objects=[(i,o['m_Name']) for i,(t,o) in tree.items() if t=='Mesh']
    assert [x[1] for x in objects]==[x['name'] for x in objlist]
    index={i:row['file'] for (i,name),row in zip(objects,objlist)}
    groups=[];meshes=set();textures=set()
    for name,layers in selected.items():
        stack=[];nodes=[]
        for depth,g,c in walk(roots[prefix+'_'+name]):
            tr=c['Transform'];key=g['m_Name']
            stack=stack[:depth]
            n=dict(name=key,parent=stack[-1] if stack else -1,pos=tr['m_LocalPosition'],rot=tr['m_LocalRotation'],scale=tr['m_LocalScale'])
            stack.append(len(nodes));nodes.append(n)
            if key not in layers or not g['m_IsActive']:continue
            ps=c.get('ParticleSystem')
            pr=c.get('ParticleSystemRenderer') if ps else c.get('MeshRenderer')
            if not pr or not pr['m_Enabled']:continue
            mode=layers[key]
            meshId=ref(c['MeshFilter']['m_Mesh']) if not ps else ref(pr['m_Mesh']) if pr['m_RenderMode']==4 else 0
            msh=index[meshId] if meshId else ''
            if not ps and not msh:continue
            if msh:meshes.add(msh)
            if msh and ps and mode==3:mode=10
            mt=mat(pr)
            colors=pairs(mt,'Colors')
            col=colors.get('_MainColor',colors.get('_TintColor',dict(r=1,g=1,b=1,a=1)))
            images=[nm(tex['m_Texture']) for tex in pairs(mt,'TexEnvs').values() if nm(tex['m_Texture'])!='_']
            img=images[0] if images else ''
            if mode in (7,12,13,14,15) and not img:raise RuntimeError((name,key,mt.get('m_Name')))
            if img:textures.add(img)
            n.update(mode=mode,mesh=msh,tint=col,material=mt.get('m_Name',''),texture=img)
            if ps:
                src={k:v for k,v in ps.items() if k in ['lengthInSec','startDelay','looping','InitialModule','EmissionModule','simulationSpeed','moveWithTransform'] or (k in ('ColorModule','SizeModule','RotationModule','ShapeModule','VelocityModule','ForceModule','ClampVelocityModule','UVModule') and v['enabled'])}
                main=ps['InitialModule']
                n.update(render=pr['m_RenderMode'],alignment=pr['m_RenderAlignment'],vel=pr['m_VelocityScale'],stretch=pr['m_LengthScale'],life=main['startLifetime']['scalar'],size=main['startSize']['scalar'],bursts=ps['EmissionModule']['m_BurstCount'],settings=json.dumps(cleaned(src),separators=(',',':'),allow_nan=False))
        # Prune unused branches, preserving the authored transform chain.
        ids=set()
        for i,n in enumerate(nodes):
            if 'mode' not in n:continue
            while i>=0:ids.add(i);i=nodes[i]['parent']
        assert len(ids)>0,(hero,name)
        remap={i:j for j,i in enumerate(sorted(ids))}
        groups.append(dict(name=prefix+'_'+name,nodes=[dict(nodes[i],parent=remap.get(nodes[i]['parent'],-1)) for i in sorted(ids)]))
    for img in sorted(textures):
        (out/(img+'.png')).write_bytes(z.read(hero+'/textures/'+img+'.png'))
    report=dict(archive=archive,hero=hero,groups=groups,meshes=[mesh(key,z.read(hero+'/meshes/'+key)) for key in sorted(meshes)])
    (out/(hero+'.qfx')).write_bytes(json.dumps(cleaned(report),separators=(',',':'),ensure_ascii=False,allow_nan=False).encode())
    print(hero,len(groups),sum('settings' in n for g in groups for n in g['nodes']),sorted(meshes),sorted(textures))
