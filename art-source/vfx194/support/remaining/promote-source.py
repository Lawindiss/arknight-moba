from pathlib import Path
import json,hashlib,shutil
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[3]
def sha(b):return hashlib.sha256(b).hexdigest()
for hero in ['ines','haruka','mon3tr']:
 source=ROOT/'reports/vfx194/support/ordinary'/('remaining-'+hero)/'mesh-renderers-source.json'
 b=source.read_bytes();d=json.loads(b)
 def copy(file,folder,expected):
  original=ROOT/file;payload=original.read_bytes();assert sha(payload)==expected
  target=HERE/folder/Path(file).name;target.parent.mkdir(exist_ok=True)
  if target.exists():assert target.read_bytes()==payload
  else:target.write_bytes(payload)
  return target.relative_to(ROOT).as_posix()
 for a in d['assets']:a['path']=copy(a['path'],'textures',a['sha256'])
 for m in d['meshProvenance'].values():m['file']=copy(m['file'],'meshes',m['decodedSHA256'])
 d['provenance']['retainedExtraction']={'file':source.relative_to(ROOT).as_posix(),'sha256':sha(b),'bytes':len(b)}
 d['provenance']['promotion']='Only owned paths change; original mesh, UV, COLOR, clip, Animator-instance and material bytes retained'
 (HERE/(hero+'-source.json')).write_text(json.dumps(d,separators=(',',':')),encoding='utf-8')
 print(hero,len(d['prefabs']),sha(b))
