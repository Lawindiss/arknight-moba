"""Read original transform trees and indexed meshes as data only."""
from pathlib import Path
import sys,math
tree={}
def unpack(raw,out):
    sys.path.insert(0,str(Path(sys.argv[2]).resolve()))
    from ak_lz4ak import install_patch
    install_patch()
    import UnityPy
    env=UnityPy.load(raw,path=str(out))
    roots={k.split('/')[-1][:-7]:v.path_id for k,v in env.container.items() if '#' not in k and k.endswith('.prefab')}
    tree.clear()
    for o in env.objects:
        kind=o.type.name
        if kind in ('GameObject','Transform','ParticleSystem','ParticleSystemRenderer','Material','MeshFilter','MeshRenderer'):
            tree[o.path_id]=(kind,o.read_typetree())
        elif kind in ('Mesh','Texture2D'):
            tree[o.path_id]=(kind,{'m_Name':o.read().m_Name})
    return roots
def ref(o):return o['m_PathID'] if not o['m_FileID'] else 0
def ob(q):return tree.get(q if isinstance(q,int) else ref(q),['',{}])[1]
def nm(q):return ob(q).get('m_Name','_')
def walk(g,d=0):
 obj=ob(g)
 cs={tree[i][0]:ob(i) for i in (ref(x['component']) for x in obj['m_Component']) if i in tree}
 yield d,obj,cs
 for t in cs['Transform']['m_Children']:yield from walk(ref(ob(t)['m_GameObject']),d+1)
def mat(p):return ob(p['m_Materials'][0]) if p['m_Materials'] else {}
def pairs(ms,e):return dict(ms.get('m_SavedProperties',{}).get('m_'+e,[]))

# Preserve the source hierarchy, UV seams, burst counts, colours and kinetics.
# Only import drawn modules. All component links are rebuilt locally.
def cleaned(v):
    if isinstance(v,list):return [cleaned(x) for x in v]
    if isinstance(v,dict):
        if 'm_FileID' in v:return {'instanceID':0}
        return {k:cleaned(x) for k,x in v.items()}
    if isinstance(v,float):return round(v,7) if math.isfinite(v) else 0
    return v
def mesh(name,raw):
    pts=[];uv=[];tri=[]
    for line in raw.decode('utf-8-sig').splitlines():
        tok=line.split()
        if not tok:continue
        if tok[0]=='v':
            x,y,zv=map(float,tok[1:4]);pts.append(dict(x=-x,y=y,z=zv))
        if tok[0]=='vt':
            x,y=map(float,tok[1:3]);uv.append(dict(x=x,y=y))
        if tok[0]=='f':
            corners=[list(map(int,p.split('/')[:2]))for p in tok[1:]]
            assert all(i==j for i,j in corners) and len(corners)==3
            tri.extend(i-1 for i,_ in reversed(corners))
    assert len(pts)==len(uv)>0
    return dict(name=name,vertices=pts,uv=uv,tri=tri)
