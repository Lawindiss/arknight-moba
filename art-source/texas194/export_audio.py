"""Read native Texas2 signal-to-clip mappings; never modifies the game."""
from pathlib import Path
import argparse, gc, hashlib, io, json, math, re, struct, sys, wave
from array import array

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1] / 'tools'))
import ark_spine_export as ark

ROOT = ark.ROOT
SIGNAL_BUNDLE = 'anon/c794e3498cab3d9f80c71014c6841157.bin'

def sha(b):
    return hashlib.sha256(b).hexdigest()

class Table:
    def __init__(self, b): self.b = b
    def u32(self, p): return struct.unpack_from('<I', self.b, p)[0]
    def field(self, p, n):
        v = p - struct.unpack_from('<i', self.b, p)[0]
        size = struct.unpack_from('<H', self.b, v)[0]
        if 4 + n * 2 >= size: return None
        offset = struct.unpack_from('<H', self.b, v + 4 + n * 2)[0]
        return p + offset if offset else None
    def string(self, p, n):
        f = self.field(p, n)
        if f is None: return None
        q = f + self.u32(f)
        if q + 4 > len(self.b): return None
        size = self.u32(q)
        if size > 5000 or q + 4 + size > len(self.b): return None
        try: return self.b[q+4:q+4+size].decode('utf-8')
        except UnicodeDecodeError: return None
    def vector(self, p, n):
        f = self.field(p, n)
        if f is None: return []
        q = f + self.u32(f)
        count = self.u32(q)
        return [q + 4 + i * 4 + self.u32(q + 4 + i * 4) for i in range(count)]

def signal_records():
    path = ROOT / SIGNAL_BUNDLE
    env = ark.UnityPy.load(str(path))
    rows = [o for o in env.objects if o.type.name == 'TextAsset']
    obj = next(o for o in rows if 'audio_data' in o.read().m_Name)
    data = obj.read()
    raw = data.m_Script.encode('utf-8', 'surrogateescape') if isinstance(data.m_Script, str) else data.m_Script
    t = Table(raw[128:])
    records = []
    for i, p in enumerate(t.vector(t.u32(0), 1)):
        signal = t.string(p, 5)
        if not signal or 'texas2' not in signal.lower(): continue
        samples = []
        for v in t.vector(p, 0):
            fields = {}
            for n in range(1, 12):
                f = t.field(v, n)
                if f is not None: fields[str(n)] = {'offset': f-v, 'first4Bytes': t.b[f:f+4].hex()}
            samples.append({'path': t.string(v, 0), 'tableOffset': v, 'rawScalarFields': fields})
        records.append({'recordIndex': i, 'tableOffset': p, 'sourceEvent': signal,
                        'stringFields': {str(n): t.string(p,n) for n in range(1,10) if t.string(p,n)},
                        'samples': samples})
    return {'sourceBundle': SIGNAL_BUNDLE, 'sourceBundleSHA256': sha(path.read_bytes()),
            'sourceAsset': data.m_Name, 'sourceAssetSHA256': sha(raw),
            'cab': obj.assets_file.name, 'pathID': str(obj.path_id),
            'decode': 'Original signed flatbuffer: 128-byte signature prefix; root field1 records, record field5 emitted signal, record field0 samples, sample field0 native clip path. Scalar fields retained as raw bytes.',
            'records': records}

def inspect_skin():
    """Keep a bounded, reproducible audit; absence here is not a global claim."""
    rows=[]
    def audio_fields(value, prefix=''):
        found=[]
        if isinstance(value,dict):
            for key, child in value.items():
                p=prefix+'.'+key if prefix else key
                if re.search('audio|sound|signal',key,re.I): found.append({'path':p,'value':child})
                found.extend(audio_fields(child,p))
        elif isinstance(value,list):
            for i,child in enumerate(value): found.extend(audio_fields(child,f'{prefix}[{i}]'))
        return found
    for relative in ['charpack/char_1028_texas2.ab','skinpack/char_1028_texas2.ab']:
        bundle=ROOT/relative
        env=ark.UnityPy.load(str(bundle))
        objects=[]
        for obj in env.objects:
            if obj.type.name!='MonoBehaviour': continue
            d=obj.read_typetree()
            objects.append({'pathID':str(obj.path_id),'cab':obj.assets_file.name,'name':d.get('m_Name',''),
                            'audioFields':audio_fields(d),'rootKeys':list(d)})
        rows.append({'bundle':relative,'sha256':sha(bundle.read_bytes()),'objects':objects})
    return {'records':rows,'scope':'Exact native MonoBehaviour serialized audio/sound/signal fields in the base and skin char_1028_texas2 bundles; does not assert absence outside these inspected objects.'}

def select_assets(source, inspection):
    mapping={
        'qCast':('b_char_atkboost','Original native S1 start, adapted to this MOBA Q start'),
        'attackHit':('p_atk_reticentsword_n','Original basic attack HIT; also adapts actual MOBA Q contact'),
        'eCast':('p_skill_reticentsword_h','Original native S2 start used at actual MOBA E dash'),
        'rCast':('p_skill_reticentsword_s','Original native S3 ability start used once at MOBA R dash'),
        'rainHit':('p_imp_reticentsword_s','Original S3 sword-rain projectile HIT, actual MOBA R contact only'),
        'empoweredHit':('p_imp_reticentsword_h','Original empowered ability ON, adapted to MOBA empowered hit/E contact')}
    by_name={c['nativeName']:c for c in source['clips']}
    skin=next(r for r in inspection['records'] if r['bundle'].startswith('skinpack/'))
    nonempty=[f for o in skin['objects'] for f in o['audioFields'] if f['value']]
    assert not nonempty, 'Native skin audio override requires an explicit mapping review'
    return {'version':194,'hero':'texas2','sourceSignalTableSHA256':source['sourceSignalTableSHA256'],'unchangedPCM':True,
            'clips':{key:{**by_name[name],'scheduled':True,'label':label} for key,(name,label) in mapping.items()},
            'skinAudit':{'file':'skin-audio-inspection.json','nativeSignalRecords':6,'skinSpecificSignalRecords':0,
                         'skinMonoBehavioursInspected':len(skin['objects']),'nonEmptyAudioReplacementFields':len(nonempty),
                         'note':'No skin-specific Texas2 signals or nonempty audio/sound replacement fields were found in the inspected original base/skin bundles; use the verified base PCM rather than inventing skin-only sounds.'},
            'adaptation':{'qCast':'qStart','qContact':'qSlash with actual visible hitTargets; native basic HIT adapted to MOBA cone',
                          'eCast':'eDash','eContact':'eHit with actual visible hitTargets; native empowered ability sound adapted to MOBA path contact',
                          'rCast':'rDash once; stop on rEnd/death/cancel instead of restarting 5sec clip each pulse',
                          'rContact':'rImpact/rRainTick only actual visible hitTargets','passive':'passiveHit only real landed packet',
                          'basic':'No independent native swing mapping; original HIT only on genuine contact'}}

def main():
    HERE.mkdir(parents=True, exist_ok=True)
    result = signal_records()
    (HERE/'native-signals.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    wanted = {Path(s['path']).name for r in result['records'] for s in r['samples']}
    clips = []
    (HERE/'audio').mkdir(exist_ok=True)
    banks = sorted((ROOT/'audio/sound_beta_2/player').glob('*.ab')) + sorted((ROOT/'audio/sound_beta_2').glob('btl_snd_*.ab'))
    matches = []
    for bank in banks:
        env = ark.UnityPy.load(str(bank))
        for obj in env.objects:
            if obj.type.name != 'AudioClip': continue
            d = obj.read()
            name = d.m_Name
            if 'reticentsword' not in name.lower() and name not in wanted: continue
            matches.append(name)
            for sample, data in d.samples.items():
                with wave.open(io.BytesIO(data),'rb') as w:
                    info = {'sampleRate':w.getframerate(),'channels':w.getnchannels(),'frames':w.getnframes(),'sampleWidth':w.getsampwidth()}
                    pcm = w.readframes(w.getnframes())
                assert info['sampleWidth'] == 2
                values = array('h',pcm)
                info.update(duration=info['frames']/info['sampleRate'],peak=max(abs(v) for v in values)/32768,rms=math.sqrt(sum(v*v for v in values)/len(values))/32768)
                file = sha(data)+'.wav'
                (HERE/'audio'/file).write_bytes(data)
                clips.append({'nativeName':name,'sample':sample,'file':file,'url':'assets/'+file,'bytes':len(data),'sha256':sha(data),**info,
                              'native':{'bundle':bank.relative_to(ROOT).as_posix(),'bundleSHA256':sha(bank.read_bytes()),'cab':obj.assets_file.name,'pathID':str(obj.path_id),'frequency':d.m_Frequency,'channels':d.m_Channels},
                              'sourceEvents':[r['sourceEvent'] for r in result['records'] if any(Path(s['path']).name==name for s in r['samples'])]})
                print('EXPORTED '+name+' '+str(info['duration']),flush=True)
        del env
        gc.collect()
    assert wanted.issubset({c['nativeName'] for c in clips}),wanted-{c['nativeName'] for c in clips}
    manifest={'hero':'texas2','format':'Original PCM WAV decoded by UnityPy from native AudioClip; no gain, pitch, sample rate or channel transformation.',
              'sourceSignalTableSHA256':result['sourceAssetSHA256'],'signalRecordsFile':'native-signals.json','clips':clips,
              'bankAudit':{'searched':[p.relative_to(ROOT).as_posix() for p in banks],'matchingNativeNames':matches}}
    (HERE/'audio-source.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    inspection=inspect_skin()
    (HERE/'skin-audio-inspection.json').write_text(json.dumps(inspection,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    (HERE/'assets.json').write_text(json.dumps(select_assets(manifest,inspection),ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps({'records':len(result['records']),'clips':len(clips),'matches':matches},ensure_ascii=False))

if __name__ == '__main__': main()
