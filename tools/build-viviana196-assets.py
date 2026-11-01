"""Export exact local original Viviana assets. Writes only art-source/viviana196/assets.

Run with py -3 -B tools/build-viviana196-assets.py inventory|model|icons|fx|audio|all.
Original Unity assets remain read-only. Skeleton/atlas bytes and native UVs are preserved.
"""
from pathlib import Path
import sys, json, hashlib, argparse, re, io

REPO = Path(__file__).resolve().parents[1]
OUT = REPO / 'art-source/viviana196/assets'
sys.path.insert(0, str(REPO / 'tools'))
import ark_spine_export as ark
sys.path.insert(0, 'D:/CodexBuild/ark-moba-collaboration/reports/theresis-11-17-assets/schema')
import resource_manifest as schema
from UnityPy.classes import PPtr

sha = lambda b: hashlib.sha256(b).hexdigest()

def deref(o, p):
    return PPtr(m_FileID=p['m_FileID'],m_PathID=p['m_PathID'],assetsfile=o.assets_file).deref()

def identity(o):
    return {'cab':o.assets_file.name,'pathID':str(o.path_id),'rawObjectSHA256':sha(o.get_raw_data())}

def bytes_of(o):
    b=o.read().m_Script
    return bytes(b) if isinstance(b,(bytes,bytearray)) else b.encode('utf-8','surrogateescape')

def output_bytes(folder,name,b,**meta):
    target=OUT/folder/name
    target.parent.mkdir(parents=True,exist_ok=True)
    target.write_bytes(b)
    return {'path':target.relative_to(REPO).as_posix(),'file':name,'bytes':len(b),'sha256':sha(b),**meta}

def output_png(folder,name,image,**meta):
    b=io.BytesIO();image.save(b,format='PNG')
    return output_bytes(folder,name,b.getvalue(),width=image.width,height=image.height,mode=image.mode,**meta)

def write_json(name, data):
    p = OUT / name
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    return p

def index():
    p = next(ark.ROOT.glob('*.idx'))
    mf = schema.ROOT_TYPE.GetRootAs(p.read_bytes()[128:])
    names = [mf.Bundles(i).Name().decode() for i in range(mf.BundlesLength())]
    bundles = {name: [names[mf.Bundles(i).AllDependencies(j)] for j in range(mf.Bundles(i).AllDependenciesLength())]
               for i, name in enumerate(names)}
    assets = {}
    for i in range(mf.AssetToBundleListLength()):
        row = mf.AssetToBundleList(i)
        path = (row.Path() or b'').decode()
        if path:
            assets[path] = names[row.BundleIndex()]
    return p, assets, bundles

def sources(rels):
    result = []
    for r in dict.fromkeys(rels):
        p = ark.ROOT / r
        result.append({'file': r, 'absoluteSource': str(p), 'bytes': p.stat().st_size, 'sha256': sha(p.read_bytes())})
    return result

def inventory():
    idx, assets, deps = index()
    selected = {p:b for p,b in assets.items() if any(s in p.lower() for s in ['vvana','candleknight','viviana'])}
    groups = {}
    for p,b in selected.items():
        groups.setdefault(b, []).append(p)
    rows = [{'bundle':b, 'bytes':(ark.ROOT/b).stat().st_size, 'assets':a, 'dependencies':deps[b]} for b,a in groups.items()]
    result = {'hero':'viviana','nativeKey':'char_4098_vvana','readOnlySourceRoot':str(ark.ROOT),
              'index':{'file':str(idx),'sha256':sha(idx.read_bytes())},'bundles':rows}
    write_json('source-index.json',result)
    print(json.dumps({'bundles':[{'file':r['bundle'],'assets':len(r['assets']),'bytes':r['bytes']} for r in rows]},ensure_ascii=False))

def model():
    rel='chararts/char_4098_vvana.ab'
    env=ark.UnityPy.load(str(ark.ROOT/rel))
    skin=next(o for o in env.objects if o.type.name=='MonoBehaviour' and '_front' in o.read_typetree())
    body=skin.read_typetree();result={'hero':'viviana','nativeKey':'char_4098_vvana','source':sources([rel]),'models':{},
       'nativeAnimationMapping':body['_animations'],'nativeMixes':body.get('_mixes',[]),'anchors':{}}
    selections=[]
    for label,key in [('battle','_front'),('battle-back','_back')]:
        skeleton=deref(skin,body[key]['skeleton']);skeletonData=deref(skeleton,skeleton.read_typetree()['skeletonDataAsset'])
        selections.append((label,skeletonData))
        anchors={}
        for n,p in body[key].items():
            if n=='skeleton' or not p.get('m_PathID'):continue
            q=deref(skin,p);d=q.read_typetree();anchors[n]={**identity(q),'name':deref(q,d['m_GameObject']).read().m_Name,
                'localPosition':d['m_LocalPosition'],'localRotation':d['m_LocalRotation'],'localScale':d['m_LocalScale']}
        result['anchors'][label]=anchors
    build=next(o for o in env.objects if o.type.name=='MonoBehaviour' and o.read_typetree().get('m_Name')=='build_char_4098_vvana_SkeletonData')
    selections.append(('walk',build))
    for label,obj in selections:
        d=obj.read_typetree();skel=deref(obj,d['skeletonJSON']);atlasobj=deref(obj,d['atlasAssets'][0]);atlas=atlasobj.read_typetree()
        atlasfile=deref(atlasobj,atlas['atlasFile']);mat=deref(atlasobj,atlas['materials'][0]);md=mat.read_typetree()
        tex=dict(md['m_SavedProperties']['m_TexEnvs']);rgb=deref(mat,tex['_MainTex']['m_Texture']);image=rgb.read().image.convert('RGBA')
        base={'sourceBundle':rel,'skeletonData':identity(obj),'material':identity(mat),'nativeScale':d['scale']}
        row={'skel':output_bytes('model/'+label,'char_4098_vvana.skel',bytes_of(skel),native=identity(skel)),
             'atlas':output_bytes('model/'+label,'char_4098_vvana.atlas',bytes_of(atlasfile),native=identity(atlasfile)),**base}
        alpha=tex.get('_AlphaTex',{}).get('m_Texture',{})
        if alpha.get('m_PathID'):
            ao=deref(mat,alpha);mask=ao.read().image.getchannel('R')
            if mask.size!=image.size:raise ValueError('native split alpha dimensions differ')
            image.putalpha(mask);row['splitAlpha']={'rgb':identity(rgb),'alpha':identity(ao),'decoded':'Unchanged native RGB plus native _AlphaTex R channel; no mask synthesis'}
            output_png('model/'+label+'/original','rgb.png',rgb.read().image,native=identity(rgb))
            output_png('model/'+label+'/original','alpha.png',ao.read().image,native=identity(ao))
        row['png']=output_png('model/'+label,'char_4098_vvana.png',image,native=identity(rgb),preservedUV=True)
        result['models'][label]=row
    result['portraits']={}
    for o in env.objects:
        if o.type.name=='Texture2D' and o.read().m_Name in ['char_4098_vvana_1','char_4098_vvana_2']:
            im=o.read().image.convert('RGBA');alpha=im.getchannel('A')
            # RGB padding outside the character is intentionally arbitrary but
            # the native alpha is zero there. Preserve the full original canvas.
            result['portraits'][o.read().m_Name]=output_png('portraits',o.read().m_Name+'.png',im,native=identity(o),sourceBundle=rel,
                decoder='UnityPy Texture2D BC7 RGBA, unchanged native canvas and alpha',alphaBounds=list(alpha.getbbox()),alphaZeroPixels=alpha.histogram()[0])
            if o.read().m_Name.endswith('_1'):
                from PIL import Image
                output_png('qa','portrait-on-gray.png',Image.alpha_composite(Image.new('RGBA',im.size,(96,101,108,255)),im),sourceOnly=True)
    result['chosenPortrait']={**result['portraits']['char_4098_vvana_1'],'w':1736,'h':1736,
        'eye':[960,422],'eyes':[[932,428],[987,416]],'face':112,'faceBounds':[899,395,1011,482],
        'measurement':'Original E0 full canvas pixel coordinates; eye midpoint and face width measured with source pixel grid. No crop or resize.',
        'sourceOnlyMeasurement':'qa/eye-measure.png'}
    write_json('model.json',result)
    print(json.dumps({'models':{k:{n:r[n]['path'] for n in ['skel','atlas','png']} for k,r in result['models'].items()},'portraits':result['portraits']},ensure_ascii=False))

def icons():
    _,assets,deps=index()
    selected={p:b for p,b in assets.items() if ('skill_icon_skchr_vvana_' in p or ('ui_char_avatar' in b and '/char_4098_vvana' in p) or ('char_portrait' in b and '/char_4098_vvana' in p)) and 'epoque' not in p}
    result={'hero':'viviana','sources':sources(selected.values()),'icons':{},'images':{}}
    for rel in dict.fromkeys(selected.values()):
        env=ark.UnityPy.load(str(ark.ROOT/rel))
        for o in env.objects:
            if o.type.name!='Sprite':continue
            d=o.read();n=d.m_Name
            if n.startswith('skill_icon_skchr_vvana_'):
                result['icons'][dict(zip('123','QER'))[n[-1]]]=output_png('icons',n+'.png',d.image,native=identity(o),sourceBundle=rel)
            elif n in ('char_4098_vvana','char_4098_vvana_1','char_4098_vvana_2'):
                label='avatar' if 'ui_char_avatar' in rel else 'portrait'
                result['images'][label+'/'+n]=output_png('ui/'+label,n+'.png',d.image,native=identity(o),sourceBundle=rel)
    if set(result['icons'])!={'Q','E','R'}:raise ValueError('three native skill icons are required')
    write_json('icons.json',result);print(json.dumps(result,ensure_ascii=False))

def fx():
    # Reuse the already verified NATIVE10 particle/material/mesh exporter.
    # Its generic decoder is unchanged; only source selection/output identity differ.
    original=REPO/'art-source/texas193/export_native_assets.py'
    source=original.read_text(encoding='utf-8')
    source=source.replace("HERE = Path(__file__).resolve().parent", "HERE = Path("+repr(str(original.parent))+ ")")
    source=source.replace('texas2','vvana').replace('char_1028_vvana','char_4098_vvana').replace("PREFIX = 'texas193:'","PREFIX = 'viviana196:'")
    source=source.replace("if name.startswith('dyn/battle/prefabs/effects/vvana_')}","if name.startswith('dyn/battle/prefabs/effects/vvana_') and '#' not in name}")
    source=source.replace('len(containers) != 74','len(containers) != 41').replace('verified 74 original base/skin Texas2','verified 41 original base Viviana')
    source=source.replace("'baseSkinOnly': False","'baseSkinOnly': True")
    line=next(line for line in source.splitlines() if 'animations = json.loads(subprocess.check_output' in line)
    source=source.replace(line,"    animations = json.loads((out.parent / 'spine-inspection.json').read_text(encoding='utf-8'))")
    source=source.replace("'hero': 'vvana'","'hero': 'viviana'")
    destination=OUT/'fx';destination.mkdir(parents=True,exist_ok=True)
    write_json('fx/exporter-provenance.json',{'adaptedFrom':original.relative_to(REPO).as_posix(),'originalScriptSHA256':sha(original.read_bytes()),
         'adaptedScriptSHA256':sha(source.encode()),'changes':['Viviana original base-only 41 prefab filter','char_4098_vvana identity','existing exact model inspection','output folder only'],
         'noGameWrites':True,'legacyDecoderUnchanged':True})
    namespace={'__name__':'viviana_assets_export','__file__':str(original)}
    exec(compile(source,str(original), 'exec'),namespace)
    before=sys.argv;sys.argv=[str(original),'--ab-root',str(ark.ROOT),'--out',str(destination)]
    try:namespace['main']()
    finally:sys.argv=before

def audio():
    # Reuse the exact signed audio flatbuffer decoder already used by Texas2.
    helper=REPO/'art-source/texas194/export_audio.py'
    source=helper.read_text(encoding='utf-8').replace("HERE = Path(__file__).resolve().parent", "HERE = Path("+repr(str(helper.parent))+")")
    source=source.replace("if not signal or 'texas2' not in signal.lower(): continue", "if not signal or 'vvana' not in signal.lower(): continue")
    ns={'__name__':'viviana_audio_helper','__file__':str(helper)}
    exec(compile(source,str(helper),'exec'),ns)
    result=ns['signal_records']()
    write_json('audio/native-signals.json',result)
    print(json.dumps({'records':len(result['records']),'events':[{'event':r['sourceEvent'],'clips':[s['path'] for s in r['samples']]} for r in result['records']]},ensure_ascii=False),flush=True)
    import wave, array, math, gc
    wanted={Path(s['path']).name for r in result['records'] for s in r['samples']}
    banks=sorted((ark.ROOT/'audio/sound_beta_2/player').glob('*.ab'))+sorted((ark.ROOT/'audio/sound_beta_2').glob('btl_snd_*.ab'))
    clips=[];errors=[]
    for bank in banks:
        env=ark.UnityPy.load(str(bank))
        for obj in env.objects:
            if obj.type.name!='AudioClip':continue
            d=obj.read()
            if d.m_Name not in wanted:continue
            try:
                for sample,b in d.samples.items():
                    with wave.open(io.BytesIO(b),'rb') as w:
                        frames=w.getnframes();rate=w.getframerate();channels=w.getnchannels();width=w.getsampwidth();pcm=w.readframes(frames)
                    if width!=2:raise ValueError('Unexpected native sample width')
                    a=array.array('h',pcm);peak=max(abs(v) for v in a)/32768;rms=math.sqrt(sum(v*v for v in a)/len(a))/32768
                    row=output_bytes('audio/clips',d.m_Name+'.wav',b,nativeName=d.m_Name,sample=sample,native=identity(obj),
                          sourceBundle=bank.relative_to(ark.ROOT).as_posix(),sourceBundleSHA256=sha(bank.read_bytes()),duration=frames/rate,
                          channels=channels,sampleRate=rate,sampleWidth=width,frames=frames,peak=peak,rms=rms,
                          sourceEvents=[r['sourceEvent'] for r in result['records'] if any(Path(s['path']).name==d.m_Name for s in r['samples'])])
                    clips.append(row);print('EXPORTED '+d.m_Name+' '+str(row['duration']),flush=True)
            except Exception as e:errors.append({'clip':d.m_Name,'error':str(e)})
        del env;gc.collect()
        if wanted.issubset({r['nativeName'] for r in clips}):break
    missing=sorted(wanted-{r['nativeName'] for r in clips})
    manifest={'hero':'viviana','nativeKey':'char_4098_vvana','originalDecodedPCM':True,'signalTable':result['sourceAssetSHA256'],
          'clips':clips,'missing':missing,'errors':errors,'searchedBanks':[p.relative_to(ark.ROOT).as_posix() for p in banks]}
    write_json('audio/audio-source.json',manifest)
    print(json.dumps({'clips':len(clips),'missing':missing,'errors':errors}))
    if missing or errors:raise RuntimeError('Audio extraction incomplete; see audio-source.json')

def production():
    d=json.loads((OUT/'fx/native-data.json').read_text(encoding='utf-8'))
    m=json.loads((OUT/'fx/native-assets.json').read_text(encoding='utf-8'))
    effect_names=['vvana_attack_01_start','vvana_attack_01_hit',
      'vvana_skill_01_L_start_01','vvana_skill_01_L_start_02','vvana_skill_01_L_hit_02',
      'vvana_skill_02_start_01','vvana_skill_02_start_02','vvana_skill_02_buff_01','vvana_skill_02_hit_01',
      'vvana_skill_01_L_buff','vvana_skill_03_L_start_03','vvana_skill_03_L_hit_01','vvana_skill_03_L_hit_02','vvana_skill_03_S_buff_02','vvana_buff_01']
    effects={k:[r for r in d['effects'][k] if r['native']['activeInHierarchy'] and r['native']['rendererEnabled']] for k in effect_names}
    if any(not rows for rows in effects.values()):raise ValueError('Production selection contains an empty original active effect')
    # UnityPy's MinMaxCurve uses .scalar, not .value. The retained generic legacy
    # exporter float(curveObject) fallback yielded zero for continuous emission.
    # Correct only this hero's 93 selected constant curves from the actual source;
    # do not regenerate other heroes or synthesize rates/enable dormant layers.
    emission=restore_original_constant_emission(d,effects)
    def strings(v):
        if isinstance(v,str):yield v
        elif isinstance(v,dict):
            for x in v.values():yield from strings(x)
        elif isinstance(v,list):
            for x in v:yield from strings(x)
    refs=set(strings(effects));tex={k:v for k,v in d['tex'].items() if k in refs}
    meshes={k:v for k,v in d['meshes'].items() if k in refs}
    files=[r for r in m['files'] if r['key'] in tex]
    fxdata={'schemaVersion':1,'hero':'viviana','nativeKey':'char_4098_vvana','effects':effects,'tex':tex,'meshes':meshes,
       'alphaFromRGB':d['alphaFromRGB'],'textureSettings':{k:v for k,v in d['textureSettings'].items() if k in tex},'files':files,
       'baseSkinOnly':True,'nativeActiveOnly':True,'sourceNativeDataSHA256':sha((OUT/'fx/native-data.json').read_bytes()),
       'sources':m['sources'], 'adaptation':{'originalAssets':True,'originalGameplay':False,
           'Q':'Original S1 base slash layers adapted to custom successive cuts; fully disabled S_start_01 omitted in favor of active L_start_01.',
           'E':'Original S2 base double-cut start/hit/buff layers adapted to backward dash and two custom sweeps.',
           'R':'Original S1 candle-light buff/S3 base layers adapted to a custom travelling orb and arrival. No claim that original character has this projectile or teleport mechanic.'}}
    write_json('fx.json',fxdata)
    audio=json.loads((OUT/'audio/audio-source.json').read_text(encoding='utf-8'))
    wanted=['p_atk_lghtnswrd_n','p_imp_lghtnswrd_n','p_atk_shdswrd_dcast','p_atk_shdswrd_drel','p_imp_shdswrd_d',
         'p_atk_dblswrd_h','p_imp_dblswrd_h','p_atk_lghtnswrd_s','p_imp_lghtnswrd_s','p_skill_vvshield','b_char_atkboost']
    clips={r['nativeName']:{**r,'sourceFile':r['file'],'file':r['sha256']+'.wav','url':'assets/'+r['sha256']+'.wav'} for r in audio['clips'] if r['nativeName'] in wanted}
    if set(clips)!=set(wanted):raise ValueError('Production original audio is missing')
    write_json('audio.json',{'schemaVersion':1,'hero':'viviana','nativeKey':'char_4098_vvana','originalDecodedPCM':True,
           'clips':clips,'sourceSignalTableSHA256':audio['signalTable'],'noPCMTransform':True})
    use={'hero':'viviana','nativeKey':'char_4098_vvana','model':'model.json','modelValidation':'spine-inspection.json','icons':'icons.json',
      'productionFX':'fx.json','productionAudio':'audio.json','fx':{'effects':len(effects),'activeLayers':sum(map(len,effects.values())),
       'textures':len(files),'meshes':len(meshes),'textureBytes':sum(r['bytes'] for r in files)},
      'audio':{'clips':len(clips),'bytes':sum(r['bytes'] for r in clips.values()),'missing':[]},
      'emission':{'source':'fx/emission-native-source.json','correction':'fx/emission-correction.json',
          'checkedProductionLayers':emission['checkedProductionLayers'],'correctedLayers':emission['correctedLayers'],
          'correctedFields':emission['correctedFields'],'constantCurvesOnly':True,'syntheticRates':False},
      'sourceOnlyNotForProduct':['model/*/original/*','portraits/* (use one chosen illustration only)','fx/textures-original/*',
             'fx/native-assets.json and fx/native-data.json are full base source audits, production uses reduced fx.json',
             'audio/audio-source.json contains 18 audited clips, production audio.json uses '+str(len(clips))],
      'limitations':['Original gameplay differs from the approved custom MOBA kit; custom light-orb trajectory and teleport use original same-character particle assets.',
          'Full native AnimatorController state playback is not exported into particle runtime. Fully disabled source layers are excluded, not forcibly enabled.',
          'These are source exports plus CPU Spine and PCM decoding checks, not an in-browser rendering or audible playback acceptance claim.']}
    write_json('resource-use.json',use)
    print(json.dumps(use,ensure_ascii=False))

def restore_original_constant_emission(full,selected):
    import copy
    relatives='battle/prefabs/effects/vvana.ab';source=ark.ROOT/relatives
    all_rows=[r for rows in full['effects'].values() for r in rows]
    by_id={int(r['native']['particlePathID']):r for r in all_rows}
    chosen={int(r['native']['particlePathID']):r for rows in selected.values() for r in rows}
    if len(chosen)!=93:raise ValueError('Known 93 original production layers required')
    env=ark.UnityPy.load(str(source));records=[];changes=[];checked=[]
    for obj in env.objects:
        if obj.type.name!='ParticleSystem' or obj.path_id not in by_id:continue
        raw=obj.read_typetree();row=by_id[obj.path_id];em=raw['EmissionModule'];native_sha=sha(obj.get_raw_data())
        if native_sha!=row['native']['rawObjectSHA256']:raise ValueError('Native particle raw bytes changed')
        records.append({'name':row['name'],'effect':row['effect'],'path':row['path'],'pathID':str(obj.path_id),
          'rawObjectSHA256':native_sha,'production':obj.path_id in chosen,'active':row['native']['activeInHierarchy'] and row['native']['rendererEnabled'],
          'enabled':em['enabled'],'rateOverTime':em['rateOverTime'],'rateOverDistance':em['rateOverDistance'],'bursts':em['m_Bursts'],
          'exportRate':row['rate'],'maxParticles':row['maxP']})
        if obj.path_id not in chosen:continue
        target=chosen[obj.path_id];before=copy.deepcopy(target);fields={}
        if not em['enabled']:raise ValueError('Selected original emission unexpectedly disabled')
        for output,key in [('rate','rateOverTime'),('rateDist','rateOverDistance')]:
            curve=em[key]
            if curve['minMaxState']!=0:raise ValueError('Only verified native constant emission curves may be restored')
            value=round(float(curve['scalar']),3)
            if target[output]!=value:
                if target[output]!=0:raise ValueError('Unknown nonzero source emission export requires explicit review')
                fields[output]={'before':target[output],'after':value,'nativeScalar':curve['scalar'],'nativeMinMaxState':curve['minMaxState']}
                target[output]=value
        # Every other serialized particle attribute must remain exactly equal.
        old=copy.deepcopy(before);new=copy.deepcopy(target)
        for field in ['rate','rateDist']:old.pop(field,None);new.pop(field,None)
        if old!=new:raise ValueError('A non-emission field changed during native rate restoration')
        checked.append({'effect':target['effect'],'path':target['path'],'pathID':str(obj.path_id),'rawObjectSHA256':native_sha,
           'rate':target['rate'],'rateDist':target['rateDist'],'nativeStateOverTime':em['rateOverTime']['minMaxState'],
           'nativeStateOverDistance':em['rateOverDistance']['minMaxState']})
        if fields:changes.append({'effect':target['effect'],'path':target['path'],'pathID':str(obj.path_id),
               'rawObjectSHA256':native_sha,'changes':fields,'nativeEmissionModule':em})
    if len(records)!=354 or len(checked)!=93 or len(changes)!=26:raise ValueError('Unexpected original emission source inventory: '+json.dumps({'records':len(records),'checked':len(checked),'changes':len(changes),'fields':sum(len(r['changes']) for r in changes),'changed':[(r['effect'],r['path'],r['changes']) for r in changes]},ensure_ascii=False))
    bundle_hash=sha(source.read_bytes())
    write_json('fx/emission-native-source.json',{'sourceBundle':relatives,'sourceBundleSHA256':bundle_hash,'records':records})
    correction={'hero':'viviana','sourceBundle':relatives,'sourceBundleSHA256':bundle_hash,'checkedProductionLayers':len(checked),
       'correctedLayers':len(changes),'correctedFields':sum(len(r['changes']) for r in changes),'unchangedProductionLayers':len(checked)-len(changes),
       'sourceField':'EmissionModule.rateOverTime.scalar / rateOverDistance.scalar when minMaxState=0',
       'cause':'Retained legacy exporter num() reads .value and float(object); native UnityPy MinMaxCurve has .scalar. Correct exact constants only.',
       'nonEmissionFieldsUnchanged':True,'disabledLayersEnabled':False,'otherHeroesModified':False,'checked':checked,'changes':changes}
    write_json('fx/emission-correction.json',correction)
    return correction

if __name__ == '__main__':
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('mode',choices=['inventory','model','icons','fx','audio','production','all'])
    args=ap.parse_args()
    if args.mode=='inventory':inventory()
    elif args.mode=='model':model()
    elif args.mode=='icons':icons()
    elif args.mode=='fx':fx()
    elif args.mode=='audio':audio()
    elif args.mode=='production':production()
    elif args.mode=='all':
        import subprocess
        inventory();model()
        subprocess.run(['D:/CodexBuild/node22.14-portable/node-v22.14.0-win-x64/node.exe',str(REPO/'tools/build-viviana196-assets.cjs')],check=True)
        icons();fx();audio();production()
        subprocess.run(['D:/CodexBuild/node22.14-portable/node-v22.14.0-win-x64/node.exe',str(REPO/'tools/build-viviana196-assets.cjs')],check=True)
    else:raise SystemExit('Export mode not yet implemented')
