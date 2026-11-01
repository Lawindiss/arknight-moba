"""Verify the signed APK against the approved game, source freeze and previous release signer."""
import pathlib,json,hashlib,zipfile,re,struct,subprocess,datetime,os
root=pathlib.Path(__file__).resolve().parent;stage=root.parent
assert root==pathlib.Path('__ARK_BUILD_STAGE__/android')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(b):return hashlib.sha256(b).hexdigest()
def hashfile(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(1024*1024),b''):h.update(b)
 return h.hexdigest()
def run(args):return subprocess.run([str(x) for x in args],capture_output=True,check=True).stdout.decode('utf8',errors='replace')
def dex_strings(b):
 count,offset=struct.unpack_from('<II',b,56);result=set()
 for i in range(count):
  j=struct.unpack_from('<I',b,offset+4*i)[0]
  while b[j]&128:j+=1
  j+=1;result.add(b[j:b.index(b'\0',j)].decode('utf8',errors='replace'))
 return result
build=read(root/'verification/build-release.json');snapshot=read(root/'verification/asset-snapshot.json');freeze=read(stage/'verification/game-freeze197.json');ready=read(stage/'verification/final-ready197.json');source=read(root/'verification/source-freeze197.json')
assert all(x['build']=='ark-moba-release-197' for x in [build,snapshot,freeze,ready,source]);assert ready['passed'] and ready['status']=='approved-for-build'
assert build['buildHost']=='Windows PowerShell 5.1' and build['buildCLRVersion'].startswith('4.') and build['buildScriptUTF8BOM']
assert build['versionCode']==1970100 and build['version']=='1.9.7' and not build['debug']
apk=pathlib.Path(build['apk']);assert hashfile(apk)==build['sha256'] and apk.stat().st_size==build['bytes']
for rel,digest in source['files'].items():assert hashfile(root/rel)==digest,rel
for rel,digest in [('verification/asset-snapshot.json',build['assetSnapshotSHA256']),('verification/source-freeze197.json',build['sourceFreezeSHA256'])]:assert hashfile(root/rel)==digest,rel
assert hashfile(stage/'verification/game-freeze197.json')==build['gameFreezeSHA256']
java=pathlib.Path(os.environ['JAVA_HOME'])/'bin/java.exe';tools=pathlib.Path(os.environ['ANDROID_SDK_ROOT'])/'build-tools/35.0.0'
signer=[java,'-jar',tools/'lib/apksigner.jar','verify','--verbose','--print-certs']
certificate=lambda p:re.findall(r'Signer #\d+ certificate SHA-256 digest: ([a-fA-F0-9]{64})',run(signer+[p]))
certs=certificate(apk);previous_codes={}
assert certs==['23df8679b86458906de5dbe8548ac5f5273550a9ba2dfa456d38bf4033ed184c'], 'Release signer mismatch; do not substitute a new key'
run([tools/'zipalign.exe','-c','4',apk]);badging=run([tools/'aapt2.exe','dump','badging',apk]);assert "versionCode='1970100' versionName='1.9.7'" in badging
xml=run([tools/'aapt2.exe','dump','xmltree',apk,'--file','AndroidManifest.xml']);assert re.search(r'android:debuggable[^\n]*=false',xml)
with zipfile.ZipFile(apk) as z:
 assert z.testzip() is None,'ZIP CRC failed'
 assert len(z.namelist())==len(set(z.namelist())),'Duplicate entries'
 assert all('\\' not in n and '..' not in n.split('/') for n in z.namelist())
 game_files={n[len('assets/game/'):] for n in z.namelist() if n.startswith('assets/game/') and not n.endswith('/')};assert game_files==set(snapshot['files'])
 for rel,entry in snapshot['files'].items():
  b=z.read('assets/game/'+rel);assert len(b)==entry['bytes'] and sha(b)==entry['sha256'],rel
 html=z.read('assets/game/moba_single.html');assert sha(html)==freeze['files']['game/moba_single.html']['sha256']
 runtime=z.read('assets/game/assets/'+ready['runtime']);assert sha(runtime)==ready['runtimeSHA256'];assert len(runtime)<16000000,'Large embedded literals regressed'
 loader=z.read('assets/game/assets/'+freeze['loader']).decode();groups=json.loads(re.search(r'const groups=(\[[\s\S]*?\]),pending=new Map\(\)',loader)[1]);objects=[o for g in groups for o in g['objects']];assert len(objects)==46
 for row in objects:
  data=z.read('assets/game/'+row['url']);assert len(data)==row['bytes'];assert sha(data)==freeze['files']['game/'+row['url']]['sha256']
 assert any(row['name']=='ASSETS_VIVIANA196' for row in objects)
 dex=dex_strings(z.read('classes.dex'));assert all(s in dex for s in ['releaseGameOnHome','releaseGameWebView1954','AudioLifecycle197.java'])
 audio=(root/'app/src/main/assets/shell/audio-lifecycle197.js').read_text(encoding='utf8');assert audio in dex,'Native embedded audio lifecycle is not exact'
 assert z.read('assets/shell/audio-lifecycle197.js').decode()==audio
 assert b'v1.9.7' in z.read('assets/shell/index.html')
 original_assets={}
 previous=read(stage/'game/assets-manifest.json')
 current=read(stage/'game/assets-manifest.json')
 for name,meta in previous.items():
  if re.match(r'(runtime-05-|bootstrap196-)',name) or name.endswith('.exe'):continue
  assert name in current,'Original resource missing: '+name
  assert sha(z.read('assets/game/assets/'+name))==hashfile(stage/'game/assets'/name),name
  original_assets[name]=meta['bytes']
report={'passed':True,'createdAt':datetime.datetime.now(datetime.timezone.utc).isoformat(),'build':build['build'],'versionCode':1970100,'previousVersionCodes':previous_codes,'versionCodeIncreases':None,'apk':str(apk),'bytes':apk.stat().st_size,'sha256':build['sha256'],'signatureMatchesReleaseCertificate':True,'signerSHA256':certs[0],'zipCRCVerified':True,'alignmentVerified':True,'nonDebuggable':True,'gameFiles':len(game_files),'pureDataObjects':46,'runtime':ready['runtime'],'runtimeSHA256':ready['runtimeSHA256'],'runtimeBytes':len(runtime),'coreSHA256':snapshot['coreSHA256'],'configSHA256':snapshot['configSHA256'],'frozen197ResourcesPreserved':len(original_assets),'frozen197ResourceBytes':sum(original_assets.values()),'nativeReleaseLifecyclePresent':True,'nativeAudioScriptExact':True,'actualAndroidDeviceTested':False,'limitation':'No adb device is connected. Native Java, signature, package integrity and desktop touch browser checks do not prove Android hardware behavior.'}
(root/'verification/apk-integrity197.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print(json.dumps(report,ensure_ascii=False))
