"""Extract original Jian signal records and unchanged PCM; never writes game/.

The audio_data flatbuffer is signed (128-byte header). Field numbers below are
retained with raw sample scalar bytes, rather than guessing pitch/gain names.
"""
from pathlib import Path
import hashlib,json,struct,sys,argparse,wave,io,math,array
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parents[1]/'tools'))
import ark_spine_export as ark
sha=lambda b:hashlib.sha256(b).hexdigest()
def signals(root,query):
 p=root/'anon/c794e3498cab3d9f80c71014c6841157.bin'
 env=ark.UnityPy.load(str(p));obj=next(o for o in env.objects if o.type.name=='TextAsset')
 raw=obj.read().m_Script.encode('utf8','surrogateescape'); b=raw[128:]
 u16=lambda p:struct.unpack_from('<H',b,p)[0]
 u32=lambda p:struct.unpack_from('<I',b,p)[0]
 i32=lambda p:struct.unpack_from('<i',b,p)[0]
 def field(t,n):
  v=t-i32(t);q=v+4+n*2
  return t+u16(q) if q<v+u16(v) and u16(q) else None
 def string(f):
  if f is None:return ''
  q=f+u32(f);return b[q+4:q+4+u32(q)].decode('utf8')
 def vector(f):
  if f is None:return []
  q=f+u32(f);return [q+4+i*4+u32(q+4+i*4) for i in range(u32(q))]
 rows=[]
 for idx,t in enumerate(vector(field(u32(0),1))):
  signal=string(field(t,5))
  if query not in signal:continue
  samples=[]
  for s in vector(field(t,0)):
   samples.append({'path':string(field(s,0)),'tableOffset':s+128,'rawScalarFields':{str(i):b[field(s,i):field(s,i)+4].hex() for i in range(1,16) if field(s,i)}})
  rows.append({'recordIndex':idx,'tableOffset':t+128,'sourceEvent':signal,'samples':samples})
 return {'sourceAsset':'gamedata/excel/'+obj.read().m_Name,'sourceBundle':str(p.relative_to(root)).replace('\\','/'),'sourceBundleSHA256':sha(p.read_bytes()),'sha256':sha(raw),'decode':'Skip 128 signature bytes; root field1 SoundEffect vector; record field5 signal; field0 sample vector; sample field0 AudioClip path. Sample scalar fields retained raw.','records':rows}
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--ab-root',type=Path,default=ark.ROOT);ap.add_argument('--out',type=Path,default=HERE);ap.add_argument('--query',default='blkkgt');args=ap.parse_args();args.out.mkdir(parents=True,exist_ok=True)
 data=signals(args.ab_root,args.query);(args.out/'native-signal-records.json').write_text(json.dumps(data,indent=2),encoding='utf8')
 if args.query!='blkkgt':print(json.dumps(data,indent=2));return
 from UnityPy.export.AudioClipConverter import get_resource_data
 wanted={Path(s['path']).name for r in data['records'] for s in r['samples'] if '/Player/' in s['path']}
 clips={};(args.out/'audio').mkdir(exist_ok=True);(args.out/'native-fsb').mkdir(exist_ok=True)
 for bundle in sorted((args.ab_root/'audio/sound_beta_2/player').glob('p_*.ab')):
  if not bundle.stem.startswith(('p_atk','p_imp')):continue
  env=ark.UnityPy.load(str(bundle))
  for obj in env.objects:
   if obj.type.name!='AudioClip':continue
   c=obj.read()
   if c.m_Name not in wanted:continue
   r=c.m_Resource;fsb=bytes(c.m_AudioData) if c.m_AudioData else get_resource_data(r.m_Source,obj.assets_file,r.m_Offset,r.m_Size)
   wavs=c.samples;assert len(wavs)==1;filename,wav=next(iter(wavs.items()));assert filename.endswith('.wav');assert wav[:4]==b'RIFF' and wav[8:12]==b'WAVE'
   (args.out/'audio'/filename).write_bytes(wav);(args.out/'native-fsb'/(c.m_Name+'.fsb')).write_bytes(fsb)
   w=wave.open(io.BytesIO(wav));pcm=w.readframes(w.getnframes());assert w.getsampwidth()==2;v=array.array('h',pcm);rms=math.sqrt(sum(x*x for x in v)/len(v))/32768;peak=max(abs(x) for x in v)/32768
   clips[c.m_Name]={'sourceEvents':[r['sourceEvent'] for r in data['records'] if any(Path(s['path']).name==c.m_Name for s in r['samples'])],'nativeClip':next(s['path'] for r in data['records'] for s in r['samples'] if Path(s['path']).name==c.m_Name),'sourceBundle':str(bundle.relative_to(args.ab_root)).replace('\\','/'),'sourceBundleSHA256':sha(bundle.read_bytes()),'assetFile':obj.assets_file.name,'pathID':str(obj.path_id),'file':filename,'url':'assets/jian194-'+filename,'bytes':len(wav),'sha256':sha(wav),'fsbBytes':len(fsb),'fsbSHA256':sha(fsb),'native':{'channels':c.m_Channels,'sampleRate':c.m_Frequency,'duration':c.m_Length,'compressionFormat':int(c.m_CompressionFormat)},'decoded':{'channels':w.getnchannels(),'sampleRate':w.getframerate(),'frames':w.getnframes(),'sampleWidth':2,'duration':w.getnframes()/w.getframerate(),'rms':rms,'peak':peak},'scheduled':True}
 assert set(clips)==wanted,(set(clips)^wanted)
 for c in clips.values():
  c['sourceFile']=c['file'];c['file']=c['sha256']+'.wav';c['url']='assets/'+c['file']
 for k in ['p_imp_blkswrdphycdrg_s','p_imp_blkswrdphyc_s']:clips[k]['scheduled']=False
 meta={'version':194,'hero':'jian','sourceSignalTableSHA256':data['sha256'],'unchangedPCM':True,'format':'Original native FSB5 Vorbis decoded by UnityPy/fmod_toolkit into PCM16 WAV at original channels/rate; no gain, pitch, resampling or trimming.','clips':clips}
 (args.out/'assets.json').write_text(json.dumps(meta,indent=2),encoding='utf8');print(json.dumps({'clips':len(clips),'names':list(clips)},indent=2))
if __name__=='__main__':main()
