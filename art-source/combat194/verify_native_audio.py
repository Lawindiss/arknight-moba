"""Verify already-shipped Mon3tr PCM against own char_4179 native AudioClips."""
import hashlib,importlib.util,json,sys,wave,io,re
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('tx_audio',ROOT/'art-source/texas194/export_audio.py');tx=importlib.util.module_from_spec(spec);spec.loader.exec_module(tx)
sha=lambda b:hashlib.sha256(b).hexdigest()
html=(ROOT/'game/moba_single.html').read_text(encoding='utf8');runtime_name=re.search(r'assets/(runtime-05-[^"\']+\.js)',html).group(1);runtime=(ROOT/'game/assets'/runtime_name).read_text(encoding='utf8')
current=[]
for key in ['p_atk_kxdtctm_n','p_imp_kxdtctm_n','p_atk_kxdtctm_s','p_imp_kxdtctm_s']:
    url=re.search(r'["\']'+re.escape(key)+r'["\']\s*:\s*["\']([^"\']+)',runtime).group(1);data=(ROOT/'game'/url).read_bytes();current.append({'key':key,'url':url,'sha256':sha(data),'bytes':len(data)})
wanted={r['key']:r for r in current};found=[]
for bank in sorted((tx.ROOT/'audio/sound_beta_2/player').glob('*.ab')):
    env=tx.ark.UnityPy.load(str(bank))
    for obj in env.objects:
        if obj.type.name!='AudioClip':continue
        d=obj.read();name=d.m_Name
        if name not in wanted:continue
        for sample,data in d.samples.items():
            if Path(sample).stem!=name:continue
            row=wanted[name];assert sha(data)==row['sha256'],(name,sha(data),row['sha256'])
            with wave.open(io.BytesIO(data),'rb') as wav:
                fmt={'sampleRate':wav.getframerate(),'channels':wav.getnchannels(),'sampleWidth':wav.getsampwidth(),'frames':wav.getnframes(),'duration':wav.getnframes()/wav.getframerate()}
            found.append({**row,**fmt,'native':{'bundle':bank.relative_to(tx.ROOT).as_posix(),'bundleSHA256':sha(bank.read_bytes()),'cab':obj.assets_file.name,'pathID':str(obj.path_id)}})
    if len({r['key'] for r in found})==len(wanted):break
assert {r['key'] for r in found}==set(wanted)
signal_file=tx.ROOT/tx.SIGNAL_BUNDLE;env=tx.ark.UnityPy.load(str(signal_file));obj=next(o for o in env.objects if o.type.name=='TextAsset' and 'audio_data' in o.read().m_Name);data=obj.read();raw=data.m_Script.encode('utf8','surrogateescape') if isinstance(data.m_Script,str) else data.m_Script;t=tx.Table(raw[128:]);records=[]
for i,p in enumerate(t.vector(t.u32(0),1)):
    signal=t.string(p,5)
    if not signal or not any(tag in signal.lower() for tag in ['char_4179_monstr','projectile_chr_monstr','skchr_monstr_3']):continue
    records.append({'recordIndex':i,'sourceEvent':signal,'samples':[t.string(v,0) for v in t.vector(p,0)]})
signals={'sourceBundle':tx.SIGNAL_BUNDLE,'sourceBundleSHA256':sha(signal_file.read_bytes()),'sourceAsset':data.m_Name,'sourceAssetSHA256':sha(raw),'cab':obj.assets_file.name,'pathID':str(obj.path_id),'records':records}
result={'passed':True,'hero':'mon3tr','nativeCharacter':'char_4179_monstr','format':'Existing shipped PCM WAV equals original UnityPy-decoded AudioClip SHA256; no gain, resampling, pitch or channel transform. No duplicate assets added.','clips':found,'signals':signals}
(ROOT/'art-source/combat194/native-audio.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
print(json.dumps({'passed':True,'clips':len(found)}))
