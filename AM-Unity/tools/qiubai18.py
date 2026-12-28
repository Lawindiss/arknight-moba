"""Build the Windows Qiubai native particle source from the supplied archive.
Usage: py -3 -B tools/qiubai18.py <four-operator.zip> <path to arknights_tools>
The installed project adapter reads the original LZ4AK bundle. No runtime code from the bundle is imported.
"""
from pathlib import Path
import sys, io, json, zipfile, hashlib, math
am=Path(__file__).resolve().parents[1]
source=Path(sys.argv[1]).resolve()
out=am/'unity/Assets/Resources/SkillFX/Qiubai18'
out.mkdir(exist_ok=True)
archive=hashlib.sha256(source.read_bytes()).hexdigest()
assert archive=="6b222a49e4ef3dac1c448ff1ba19e899f938ac77e7a68522533d8dd9e7e718c9"
z=zipfile.ZipFile(source)
from particle_source import unpack,ref,ob,nm,walk,mat,pairs,cleaned,mesh,tree
roots=unpack(z.read('qiubai/raw/qiubai.ee7efe.ab'),out)
# Channel number maps to the shared replacement shader for external references.
# A short hit uses only the contact layers, not the long smoke of the stage skill.
selected={
 'attack_start_01':{'DG_01':1,'DG_02':2,'spark':3},
 'attack_combat_a_start_01':{'DG_01':10,'DG_02':10,'spark':3,'line':4},
 'attack_combat_b_start_01':{'DG_01':10,'DG_02':10,'spark':3,'line':4},
 'attack_hit_01':{'circle':5,'spark_white':4,'line':4,'darkglow':9},
 'buff_01_hit':{'body':8,'line_white':4,'spark':3},
 'skill_01_buff_boom':{'ring_01':6,'ring_01 (1)':6,'ring_01 (2)':6,'star_01':7,'star_ab_01':7,'ci_01':4,'spark_ab_white_01':3},
 'skill_02_start_01':{'dilie02':11,'light_boom':4,'spark_boom':3,'daoguang (1)':12,'daoguang (3)':12,'daoguang (4)':12},
 'skill_02_start_02':{'dilie':11,'dilie_02':11,'line (1)':4,'spark_boom':3},
 'skill_03_start_01':{'DG_01':1,'DG_02':2,'DG_02_02':2,'spark':3},
 'skill_03_buff_01':{'spark':3,'spark02':3},
 'skill_03_hit_01':{'circle':5,'line':4,'spark_white':4,'line02':4}
}
textures=['dilie_46','star_02','qiubai_01','flow_02']
for key in textures:(out/(key+'.png')).write_bytes(z.read('qiubai/textures/'+key+'.png'))
groups=[];meshes=set()
for name,layers in selected.items():
    stack=[];nodes=[]
    for depth,g,c in walk(roots['qiubai_'+name]):
        tr=c['Transform'];key=g['m_Name']
        stack=stack[:depth]
        n=dict(name=key,parent=stack[-1] if stack else -1,pos=tr['m_LocalPosition'],rot=tr['m_LocalRotation'],scale=tr['m_LocalScale'])
        stack.append(len(nodes));nodes.append(n)
        if key not in layers or 'ParticleSystem' not in c:continue
        ps=c['ParticleSystem'];pr=c['ParticleSystemRenderer']
        if not pr['m_Enabled']:continue
        mat0=mat(pr)
        mode=layers[key]
        msh=nm(pr['m_Mesh']) if pr['m_RenderMode']==4 else ''
        if msh:meshes.add(msh)
        colors=pairs(mat0,'Colors')
        col=colors.get('_MainColor',colors.get('_TintColor',dict(r=1,g=1,b=1,a=1)))
        src={k:v for k,v in ps.items() if k in ['lengthInSec','startDelay','looping','InitialModule','EmissionModule','simulationSpeed','moveWithTransform'] or (k in ('ColorModule','SizeModule','RotationModule','ShapeModule','VelocityModule','ForceModule','ClampVelocityModule') and v['enabled'])}
        main=ps['InitialModule']
        n.update(mode=mode,mesh=msh,render=pr['m_RenderMode'],alignment=pr['m_RenderAlignment'],vel=pr['m_VelocityScale'],stretch=pr['m_LengthScale'],tint=col,material=mat0.get('m_Name',''),life=main['startLifetime']['scalar'],size=main['startSize']['scalar'],bursts=ps['EmissionModule']['m_BurstCount'],settings=json.dumps(cleaned(src),separators=(',',':'),allow_nan=False))
    groups.append(dict(name=name,nodes=nodes))
report=dict(archive=archive,groups=groups,meshes=[mesh(key,z.read('qiubai/meshes/'+key+'.obj')) for key in sorted(meshes)])
(out/'Qiubai.qfx').write_bytes(json.dumps(cleaned(report),separators=(',',':'),ensure_ascii=False,allow_nan=False).encode())
print('QIUBAI_DATA',len(groups),sum('mode' in n for g in groups for n in g['nodes']),sorted(meshes))
