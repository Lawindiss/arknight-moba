'use strict';
// Windows BP only. The 2.5.4 user project must be available locally.
// node tools/sync-draft-audio22.cjs <game> [--write [--ffmpeg <local ffmpeg>] | --check-player <AshLAN_Data>]
// Existing checked-in WAVs need no decoder. Only missing cues need the offline importer.
const fs=require('node:fs'), path=require('node:path'), crypto=require('node:crypto'), assert=require('node:assert/strict');
const spec=require('./draft-audio22.json');
const args=process.argv.slice(3);
const write=args[0]==='--write', at=args[0]==='--check-player';
assert(process.argv[2] && (!args.length || (write && (args.length===1 || (args.length===3 && args[1]==='--ffmpeg'))) ||
  (at && args.length===2)), 'Invalid arguments');
const base=path.resolve(process.argv[2]);
const root=at?path.resolve(args[1]):path.resolve(__dirname,'../unity/Assets');
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function original(name,hash) {
  const data=fs.readFileSync(path.join(base,name));
  assert.equal(sha(data),hash,name);
  return data;
}
function wave(data,channels) {
  assert(data.length>=44 && data.length<=8*1024*1024,'bad WAV size');
  assert.equal(data.toString('ascii',0,4),'RIFF');
  assert.equal(data.readUInt32LE(4)+8,data.length);
  assert.equal(data.toString('ascii',8,12),'WAVE');
  let rate=0;
  for(let p=12; p+8<=data.length;){
    const type=data.toString('ascii',p,p+4),size=data.readUInt32LE(p+4);
    p+=8;
    assert(p+size<=data.length,'truncated WAV');
    if(type==='fmt '){
      assert(size>=16 && data.readUInt16LE(p)===1 && data.readUInt16LE(p+2)===channels);
      rate=data.readUInt32LE(p+4);
      assert(rate>=8000 && rate<=96000 && (channels===1 || rate===48000));
      assert.equal(data.readUInt32LE(p+8),rate*channels*2);
      assert.equal(data.readUInt16LE(p+12),channels*2);
      assert.equal(data.readUInt16LE(p+14),16);
    }
    if(type==='data'){
      assert(rate && size>0 && size%(channels*2)===0);
      assert(data.subarray(p,p+size).some(x=>x!==0),'silent WAV');
      return;
    }
    p+=size+(size&1);
  }
  assert.fail('missing WAV data');
}
function convert(input){
  assert(write && args[1]==='--ffmpeg' && path.isAbsolute(args[2]),'Missing BP cue: supply --write --ffmpeg <absolute local path>');
  const {spawnSync}=require('node:child_process');
  const result=spawnSync(args[2],[
    '-nostdin','-hide_banner','-loglevel','error','-protocol_whitelist','pipe','-threads','1','-f','ogg','-i','pipe:0',
    '-map','0:a:0','-vn','-sn','-dn','-acodec','pcm_s16le','-ar','48000','-ac','2','-fflags','+bitexact','-flags:a','+bitexact','-f','s16le','pipe:1'
  ],{input,windowsHide:true,maxBuffer:4*1024*1024});
  if(result.error) throw result.error;
  assert.equal(result.status,0,result.stderr.toString());
  const pcm=result.stdout,header=Buffer.alloc(44);
  header.write('RIFF');header.writeUInt32LE(36+pcm.length,4);
  header.write('WAVEfmt ',8);header.writeUInt32LE(16,16);header.writeUInt16LE(1,20);
  header.writeUInt16LE(2,22);header.writeUInt32LE(48000,24);header.writeUInt32LE(192000,28);
  header.writeUInt16LE(4,32);header.writeUInt16LE(16,34);header.write('data',36);header.writeUInt32LE(pcm.length,40);
  return Buffer.concat([header,pcm]);
}
const runtime=original('assets/release2540-'+spec.reference.slice(0,16)+'.js',spec.reference).toString();
const catalog=JSON.parse(original('lan-config.json',spec.configSHA256));
const roster=Object.keys(catalog.heroes).sort();
const map=JSON.parse(runtime.match(/const DRAFT_AUDIO149S=(\{[^\r\n]*?\});/)[1]);
const scheduled=[];
function stage(folder,name,hash,source) {
  assert(/^[A-Za-z0-9_]+$/.test(name));
  const file=path.join(root,'StreamingAssets',folder,name+'.wav');
  const data=fs.existsSync(file)?fs.readFileSync(file):source();
  assert.equal(sha(data),hash,file);
  wave(data,folder==='DraftVoices'?1:2);
  scheduled.push({file,data,hash});
}
// Pin the audited 2.5.4 actor-to-file pairings, independent of file names or JSON order.
// A swapped row must fail even if the corresponding packaged files were swapped too.
const mapping=spec.rows.map(x=>x.id+'='+x.sha256).sort().join('\n');
assert.equal(sha(mapping),'13f5a849af2a41015d6c1e78b7c9d05e53ac51fc0f219065b46fdd10947e46ef','Unexpected operator-to-WAV mapping');
const units=new Set();
for(const row of spec.rows){
  assert(/^[a-z0-9_]+$/.test(row.id) && !units.has(row.id) && /^[0-9a-f]{64}$/.test(row.sha256),row.id);
  units.add(row.id);
  assert.equal(row.relative,['kaltsit','talulah'].includes(row.id)
    ? 'assets/release201-'+row.id+'-squad-'+row.sha256.slice(0,16)+'.wav' : 'assets/'+row.sha256+'.wav');
  const audio=original(row.relative,row.sha256);
  stage('DraftVoices',row.id,row.sha256,()=>audio);
}
assert.deepEqual([...units,...spec.withoutVoice].sort(),roster,'Each operator must have one known disposition');
assert.deepEqual(spec.withoutVoice,['jian','texas2','theresis','viviana'],'Do not substitute missing voices');
assert.deepEqual(spec.selectionExceptions,{duke234:'DUKE_ART234.sfx.e_atk_bldmnrchbr'});
const duke=spec.rows.find(x=>x.id==='duke234');
assert(runtime.includes('voice:'+spec.selectionExceptions.duke234) && runtime.includes('"e_atk_bldmnrchbr":"'+duke.relative+'"'));
assert.deepEqual(Object.keys(spec.draftCues).sort(),Object.keys(map).sort());
for(const [key,value] of Object.entries(spec.draftCues)){
  assert(/^[a-f0-9]{64}$/.test(value.ogg));
  assert.equal(map[key],'assets/'+value.ogg+'.ogg');
  const ogg=original(map[key],value.ogg);
  stage('DraftCues',key,value.wav,()=>convert(ogg));
}
const planned=new Set(scheduled.map(x=>x.file));
for(const dir of new Set(scheduled.map(x=>path.dirname(x.file)))){
  if(!fs.existsSync(dir))continue;
  assert(!fs.lstatSync(dir).isSymbolicLink(),'no linked audio directories');
  for(const f of fs.readdirSync(dir)){
    if(f.endsWith('.meta') && !at)continue;
    assert(planned.has(path.join(dir,f)),'Unexpected audio, external index or substitution: '+f);
  }
}
for(const {file,data,hash} of scheduled){
  if(write && !fs.existsSync(file)){
    fs.mkdirSync(path.dirname(file),{recursive:true});
    fs.writeFileSync(file,data,{flag:'wx'});
  }
  assert.equal(sha(fs.readFileSync(file)),hash,file);
}
console.log('DRAFT_LOCAL_PASS count='+units.size+' roster='+roster.length+' missing='+spec.withoutVoice.join(',')+
  ' cues='+Object.keys(map).length+' bytes='+scheduled.reduce((sum,x)=>sum+x.data.length,0)+' root='+root);
