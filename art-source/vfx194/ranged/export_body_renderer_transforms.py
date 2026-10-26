"""Exact selected-skin renderer transforms, relative to its native prefab root.

The prefab's instance/world placement is deliberately excluded. Effect prefabs
are authored in skin-local Unity units, whereas the displayed browser Spine
still uses raw skeleton coordinates. Preserve the entire conversion chain.
"""
from pathlib import Path
import hashlib,json,sys
HERE=Path(__file__).resolve().parent;REPO=HERE.parents[2]
sys.path.insert(0,str(REPO/'tools'));import ark_spine_export as ark
from UnityPy.classes import PPtr
def sha(b):return hashlib.sha256(b).hexdigest()
def ident(o):return {'cab':o.assets_file.name,'pathID':str(o.path_id),'rawObjectSHA256':sha(o.get_raw_data())}
def main():
    root=Path('D:/Hypergryph Launcher/games/Arknights Game/Arknights_Data/StreamingAssets/AB/Windows')
    scales=json.loads((HERE/'ordinary/rig-scales.json').read_text());scales['eyja']=json.loads((HERE/'eyja/rig-calibration.json').read_text())['skeletonDataAsset'];result={}
    for hero in ['eyja','logos','exusiai']:
        native=json.loads((REPO/f'reports/vfx194/ranged/native-{hero}.json').read_text());target=scales[hero];env=ark.UnityPy.load(*(str(root/p) for p in native['dependencies']))
        def ref(o,p):return PPtr(m_FileID=p['m_FileID'],m_PathID=int(p['m_PathID']),assetsfile=o.assets_file).deref()
        matches=[]
        for o in env.objects:
            if o.type.name!='MonoBehaviour':continue
            t=o.read_typetree();p=t.get('skeletonDataAsset')
            if not p or not p.get('m_PathID'):continue
            q=ref(o,p)
            if q.assets_file.name!=target['cab'] or str(q.path_id)!=target['pathID']:continue
            go=ref(o,t['m_GameObject']);gd=go.read_typetree();tr=next(ref(go,c['component']) for c in gd['m_Component'] if ref(go,c['component']).type.name=='Transform');chain=[];cur=tr
            for _ in range(20):
                tt=cur.read_typetree();g=ref(cur,tt['m_GameObject']);name=g.read_typetree()['m_Name'];chain.append({'name':name,**ident(cur),'p':[tt['m_LocalPosition'][k] for k in 'xyz'],'r':[tt['m_LocalRotation'][k] for k in 'xyzw'],'s':[tt['m_LocalScale'][k] for k in 'xyz']})
                if not tt['m_Father']['m_PathID']:break
                cur=ref(cur,tt['m_Father'])
            assert len(chain)>=2
            skinroot=chain[-1];skinGO=ref(cur,cur.read_typetree()['m_GameObject']);skinScale=[]
            for c in skinGO.read_typetree()['m_Component']:
                component=ref(skinGO,c['component'])
                if component.type.name!='MonoBehaviour':continue
                body=component.read_typetree()
                if body.get('_front',{}).get('skeleton',{}).get('m_PathID')==o.path_id:skinScale.append({'value':body['_spineScale'],**ident(component)})
            assert len(skinScale)==1 and skinScale[0]['value']==1,'Non-unit native controller scale requires an explicit source transform'
            matches.append({'hero':hero,'renderer':ident(o),'skeletonDataAsset':target,'skinRootExcluded':skinroot,'controllerSpineScale':skinScale[0],'rendererFromSkinRoot':list(reversed(chain[:-1])),'mapping':'displayRawSpineToWorld * inverse(nativeRendererFromSkinRoot * nativeAssetScale); root instance placement excluded'})
        assert len(matches)==1,(hero,len(matches));result[hero]=matches[0];print(hero,[x['s'] for x in matches[0]['rendererFromSkinRoot']])
    (HERE/'body-renderer-transforms.json').write_text(json.dumps(result,ensure_ascii=True,separators=(',',':'))+'\n',encoding='utf-8')
if __name__=='__main__':main()
