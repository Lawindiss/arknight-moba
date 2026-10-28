"""Prove the local FlatBuffer skin record connects sale#14 to its display name."""
from pathlib import Path
import sys,json,hashlib,struct
HERE=Path(__file__).resolve().parent; REPO=HERE.parents[1]
sys.path.insert(0,str(REPO/'tools'));import ark_spine_export as ark
bundle='anon/2da7225e825baf5d0edc1e7dbe34102c.bin'
env=ark.UnityPy.load(str(ark.ROOT/bundle));o=next(o for o in env.objects if o.type.name=='TextAsset');a=o.read();b=a.m_Script if isinstance(a.m_Script,bytes) else a.m_Script.encode('utf8','surrogateescape')
sha=lambda v:hashlib.sha256(v).hexdigest()
u16=lambda p:struct.unpack_from('<H',b,p)[0]
u32=lambda p:struct.unpack_from('<I',b,p)[0]
i32=lambda p:struct.unpack_from('<i',b,p)[0]
def table(t):
 try:
  v=t-i32(t);n=u16(v);size=u16(v+2)
  if v<0 or n<4 or n>256 or n%2 or size<4 or size>1024 or t+size>len(b) or v+n>len(b):return None
  offsets=[u16(v+i) for i in range(4,n,2)]
  if any(x and (x<4 or x>=size) for x in offsets):return None
  return {'offset':t,'vtable':v,'vtableBytes':n,'objectBytes':size,'fields':[t+x if x else None for x in offsets]}
 except (IndexError,struct.error):return None
tables={t:r for t in range(128,len(b)-8,4) if (r:=table(t))}
strings={}
for text in ['char_1035_wisdel_sale#14','char_1035_wisdel@sale#14','\u8d85\u65b0\u661f']:
 pos=b.find(text.encode());assert pos>=4 and u32(pos-4)==len(text.encode())
 parents=[]
 for t,r in tables.items():
  for index,p in enumerate(r['fields']):
   if p is not None and p+4<=len(b) and p+u32(p)==pos-4:parents.append({'table':t,'field':index,'pointer':p})
 strings[text]={'offset':pos,'prefix':pos-4,'parents':parents}
links={}
for t,r in tables.items():
 for index,p in enumerate(r['fields']):
  if p is None or p+4>len(b):continue
  target=p+u32(p)
  if target in tables:links.setdefault(t,[]).append({'field':index,'pointer':p,'target':target})
idparents={p['table'] for key,r in strings.items() if key.startswith('char_') for p in r['parents']};nameparents={p['table'] for p in strings['\u8d85\u65b0\u661f']['parents']};chains=[]
for start in idparents:
 pending=[(start,[])];seen=set()
 while pending:
  at,chain=pending.pop()
  if at in seen or len(chain)>4:continue
  seen.add(at)
  if at in nameparents:chains.append({'idTable':start,'displayNameTable':at,'links':chain})
  for edge in links.get(at,[]):pending.append((edge['target'],chain+[edge]))
assert chains,'Exact skin ID table must reference display-name table'
used={c['idTable'] for c in chains}|{c['displayNameTable'] for c in chains}
for c in chains:
 for e in c['links']:used.add(e['target'])
out={'kind':'original-skin-table-pointer-proof','bundle':bundle,'cab':o.assets_file.name,'pathID':str(o.path_id),'rawObjectSHA256':sha(o.get_raw_data()),'textAssetName':a.m_Name,'payloadSHA256':sha(b),'strings':strings,'chains':chains,'tables':{str(t):{**tables[t],'objectHex':b[t:t+tables[t]['objectBytes']].hex(),'vtableHex':b[tables[t]['vtable']:tables[t]['vtable']+tables[t]['vtableBytes']].hex()} for t in used},'result':{'character':'char_1035_wisdel','skin':'sale#14','displayName':'\u8d85\u65b0\u661f'},'productWrites':False}
(HERE/'skin-identity-source.json').write_text(json.dumps(out,ensure_ascii=False,indent=2)+'\n',encoding='utf8');print(json.dumps({'result':out['result'],'chains':chains},ensure_ascii=True))
