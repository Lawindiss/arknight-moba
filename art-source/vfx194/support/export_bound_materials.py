"""Export only original textures referenced by the verified support bindings.

Texture identity is CAB+64-bit PathID and decoded pixels must equal the source
audit. PNG pixels are unchanged; no recolouring, invented alpha or screenshot.
"""
from pathlib import Path
import json,sys,hashlib,io,gc
HERE=Path(__file__).resolve().parent;REPO=HERE.parents[2]
sys.path.insert(0,str(REPO/'tools'));import ark_spine_export as ark
from UnityPy.classes import PPtr
sha=lambda b:hashlib.sha256(b).hexdigest()
def identity(o):return o.assets_file.name+':'+str(o.path_id)
def main():
    source=json.loads((HERE/'material-requests.json').read_text(encoding='utf8'));dest=HERE/'material-textures';dest.mkdir(exist_ok=True);db={'schemaVersion':1,'materials':{},'tex':{},'textureSettings':{},'assets':[],'sources':{},'notVisualAcceptance':True};need=set(source['materials'])
    for hero in source['heroes']:
        audit=json.loads((REPO/'reports/vfx194/support/native'/('native-effects-'+hero+'.json')).read_text(encoding='utf8'));paths=[]
        for bundle,record in audit['bundles'].items():
            for name in [bundle]+record['dependencies']:
                if name not in paths:paths.append(name)
        env=ark.UnityPy.load(*(str(ark.ROOT/p) for p in paths));objects={identity(o):o for o in env.objects if o.type.name in ('Material','Texture2D')}
        for key in list(need):
            if key not in objects:continue
            original=source['materials'][key];obj=objects[key];assert sha(obj.get_raw_data())==original['provenance']['rawObjectSHA256'];tree=obj.read_typetree();m={k:v for k,v in original.items() if k not in ('textures',)};m.update(texenv={},validKeywords=tree.get('m_ValidKeywords',[]),invalidKeywords=tree.get('m_InvalidKeywords',[]),keywords=tree.get('m_ShaderKeywords'))
            for channel,spec in tree['m_SavedProperties']['m_TexEnvs']:
                pointer=spec['m_Texture']
                if not pointer['m_PathID']:continue
                texture=PPtr(m_FileID=pointer['m_FileID'],m_PathID=pointer['m_PathID'],assetsfile=obj.assets_file).deref();tk='support194:'+identity(texture);t=texture.read();im=t.image;expected=original['textures'][channel];assert sha(im.convert('RGBA').tobytes())==expected['rgbaSHA256'],(key,channel,'Original source pixel hash differs')
                if tk not in db['tex']:
                    buf=io.BytesIO();im.save(buf,format='PNG');b=buf.getvalue();h=sha(b);fp=dest/(h+'.png')
                    if fp.exists():assert fp.read_bytes()==b
                    else:fp.write_bytes(b)
                    settings=texture.read_typetree().get('m_TextureSettings',{});db['tex'][tk]='assets/'+h+'.png';db['textureSettings'][tk]={'wrapU':settings.get('m_WrapU',0),'wrapV':settings.get('m_WrapV',0),'filter':settings.get('m_FilterMode',1)};db['assets'].append({'key':tk,'name':t.m_Name,'path':fp.relative_to(REPO).as_posix(),'file':h+'.png','url':'assets/'+h+'.png','sha256':h,'bytes':len(b),'width':im.width,'height':im.height,'rgbaSHA256':expected['rgbaSHA256'],'cab':texture.assets_file.name,'pathID':str(texture.path_id),'rawObjectSHA256':sha(texture.get_raw_data())})
                m['texenv'][channel]=tk
            db['materials'][key]=m;need.remove(key)
        for name in paths:
            if name not in db['sources']:db['sources'][name]=sha((ark.ROOT/name).read_bytes())
        print(hero,'remaining',len(need),'materials',len(db['materials']),'textures',len(db['tex']),flush=True);del env,objects;gc.collect()
    assert not need,need
    fp=HERE/'native-materials-source.json';fp.write_text(json.dumps(db,ensure_ascii=False,separators=(',',':'),allow_nan=False)+'\n',encoding='utf8');print(fp,fp.stat().st_size,'assets',len(db['assets']))
if __name__=='__main__':main()
