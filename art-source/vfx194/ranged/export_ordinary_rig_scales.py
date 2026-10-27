"""Resolve the selected original battle SkeletonDataAsset, by exact skeleton SHA.

This records native Unity units; production still obtains its actual displayed
body scale from models[hero].scale. No model or product file is changed.
"""
from pathlib import Path
import hashlib, json, sys
HERE=Path(__file__).resolve().parent
REPO=HERE.parents[2]
sys.path.insert(0,str(REPO/'tools'))
import ark_spine_export as ark
from UnityPy.classes import PPtr

def sha(x):return hashlib.sha256(x).hexdigest()
def main():
    root=Path('D:/Hypergryph Launcher/games/Arknights Game/Arknights_Data/StreamingAssets/AB/Windows')
    result={}
    for hero in ['logos','wisdel','exusiai']:
        src=json.loads((REPO/f'reports/vfx194/ranged/native-{hero}.json').read_text(encoding='utf-8'))
        selected=next(x for x in src['currentModelMatches'] if x['viewKey']==hero)
        assert selected['matched']
        env=ark.UnityPy.load(*(str(root/p) for p in src['dependencies']))
        matches=[]
        for o in env.objects:
            if o.type.name!='MonoBehaviour':continue
            t=o.read_typetree();p=t.get('skeletonJSON')
            if not p or not p.get('m_PathID') or 'scale' not in t:continue
            asset=PPtr(m_FileID=p['m_FileID'],m_PathID=int(p['m_PathID']),assetsfile=o.assets_file).deref()
            if asset.assets_file.name!=selected['nativeMatch']['cab'] or str(asset.path_id)!=selected['nativeMatch']['pathID']:continue
            matches.append({'scale':t['scale'],'cab':o.assets_file.name,'pathID':str(o.path_id),'rawObjectSHA256':sha(o.get_raw_data()),'skeletonSHA256':selected['sha256'],'nativeSkeleton':selected['nativeMatch'],'raw':t})
        assert len(matches)==1,(hero,len(matches))
        result[hero]=matches[0]
        print(hero,matches[0]['scale'])
    (HERE/'ordinary/rig-scales.json').write_text(json.dumps(result,ensure_ascii=True,separators=(',',':'))+'\n',encoding='utf-8')
if __name__=='__main__':main()
