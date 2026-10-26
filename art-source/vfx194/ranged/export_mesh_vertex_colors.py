"""CAB-local native PS mesh COLOR extraction with ordered geometry proof.

CLI input: {groups:[{name, files:[absolute AB files], entries:[{
  key, renderer:{cab,pathID}, meshAlias, geometry:{v,uv,tri}
}]}]}. Output retains entries by key. No vertex reordering, UV correction or
geometry substitution is performed. A failed comparison never supplies colors.

Reusable API: extract_mesh_colors(env, renderer_ref, current_geometry,
                                   objects=None, tolerance=1e-5).
"""
from pathlib import Path
import argparse, hashlib, json, math, sys
HERE=Path(__file__).resolve().parent;REPO=HERE.parents[2]
sys.path.insert(0,str(REPO/'tools'))
import ark_spine_export as ark
from UnityPy.classes import PPtr
from UnityPy.helpers.MeshHelper import MeshHandler
sha=lambda b:hashlib.sha256(b).hexdigest()

def provenance(o):
    return {'cab':o.assets_file.name,'pathID':str(o.path_id),'rawObjectSHA256':sha(o.get_raw_data())}

def extract_mesh_colors(env, renderer_ref, current_geometry, objects=None, tolerance=1e-5):
    """Read a true renderer PPtr and require identical vertex / UV / index order."""
    objects=objects or {o.assets_file.name+':'+str(o.path_id):o for o in env.objects}
    key=renderer_ref['cab']+':'+str(renderer_ref['pathID'])
    renderer=objects[key]
    assert renderer.type.name=='ParticleSystemRenderer','Actual PS renderer required'
    tree=renderer.read_typetree()
    result={'renderer':provenance(renderer),'matched':False}
    if tree.get('m_RenderMode')!=4:
        return {**result,'reason':'Original renderer is not Mesh mode'}
    ptr=tree.get('m_Mesh',{})
    if not ptr.get('m_PathID'):
        return {**result,'reason':'Original Mesh PPtr is null'}
    mesh=PPtr(m_FileID=ptr['m_FileID'],m_PathID=int(ptr['m_PathID']),assetsfile=renderer.assets_file).deref()
    assert mesh.type.name=='Mesh'
    mh=MeshHandler(mesh.read());mh.process()
    vertices=mh.m_Vertices;uv=mh.m_UV0
    triangles=[i for group in mh.get_triangles() for tri in group for i in tri]
    result.update(mesh=provenance(mesh),name=mesh.read().m_Name,vertexCount=len(vertices),channels=mesh.read_typetree()['m_VertexData']['m_Channels'])
    def delta(a,b,n):
        if len(a)!=len(b) or any(len(x)<n or len(y)<n for x,y in zip(a,b)):return None
        return max((abs(float(x[i])-float(y[i])) for x,y in zip(a,b) for i in range(n)),default=0)
    dp=delta(vertices,current_geometry.get('v',[]),3)
    du=delta(uv,current_geometry.get('uv',[]),2)
    ti=triangles==current_geometry.get('tri',[])
    result['geometryMatch']={'positionMaxDelta':dp,'uvMaxDelta':du,'triangleOrderEqual':ti,'tolerance':tolerance}
    if dp is None or du is None or dp>tolerance or du>tolerance or not ti:
        return {**result,'reason':'Original ordered vertex / UV / triangle geometry differs'}
    colors=mh.m_Colors or []
    if colors:
        assert len(colors)==len(vertices),'Native color vertex count must be exact'
        channels=result['channels'];fmt=channels[3]['format']
        if max(abs(v) for color in colors for v in color)>1:
            assert fmt==2,'Non-unit native COLOR requires actual UNorm8 semantic'
            colors=[[float(v)/255 for v in color] for color in colors]
        else:colors=[[float(v) for v in color] for color in colors]
        assert all(len(c)==4 and all(math.isfinite(v) and 0<=v<=1 for v in c) for c in colors)
    result.update(matched=True,colors=colors or None,
                  nonWhiteVertices=sum(any(abs(v-1)>1e-6 for v in c) for c in colors),
                  colorMin=[min(c[i] for c in colors) for i in range(4)] if colors else None,
                  colorMax=[max(c[i] for c in colors) for i in range(4)] if colors else None)
    return result

def main():
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--input',required=True,type=Path);ap.add_argument('--out',required=True,type=Path);args=ap.parse_args()
    data=json.loads(args.input.read_text(encoding='utf-8-sig'));result={'schemaVersion':1,'notVisualAcceptance':True,'entries':{},'groups':{}}
    for group in data['groups']:
        env=ark.UnityPy.load(*group['files']);objects={o.assets_file.name+':'+str(o.path_id):o for o in env.objects}
        for entry in group['entries']:
            row=extract_mesh_colors(env,entry['renderer'],entry['geometry'],objects)
            row.update(meshAlias=entry.get('meshAlias'),sourceKey=entry['key'])
            old=result['entries'].get(entry['key'])
            if old is not None:assert old==row,'Duplicate source key must mean the same exact mesh'
            result['entries'][entry['key']]=row
        result['groups'][group['name']]={'files':[{'file':p,'sha256':sha(Path(p).read_bytes())} for p in group['files']],'entries':len(group['entries'])}
        print(group['name'],len(group['entries']),flush=True)
    args.out.parent.mkdir(parents=True,exist_ok=True);args.out.write_text(json.dumps(result,ensure_ascii=True,separators=(',',':'))+'\n',encoding='utf-8')
    print(args.out,'matched',sum(r['matched'] for r in result['entries'].values()),'total',len(result['entries']),flush=True)

if __name__=='__main__':main()
