'use strict';
// Reimport only existing non-vocal recordings attached to the 2.5.4 blood court.
// node tools/sync-court-sfx254.cjs [--check] [--root=D:/CodexBuild/ark-moba-sync197]
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(process.argv.find(a=>a.startsWith('--root='))?.slice(7)||'D:/CodexBuild/ark-moba-sync197');
const check=process.argv.includes('--check'),base=path.resolve(__dirname,'../unity/Assets/Resources');
const sha=data=>crypto.createHash('sha256').update(data).digest('hex');
const verified=(file,hash)=>{
  const data=fs.readFileSync(path.join(root,file));
  assert.equal(sha(data),hash,file);
  return data;
};
const src=JSON.parse(verified('docs/releases/2.5.4-source.json','b73edbce3e73d0ffd2224498aa2d537bfad1d2c213d71600207e2a94275ed368'));
const inventory=JSON.parse(verified('docs/releases/2.5.4-files.json',src.fileInventorySHA256)).files;
const bytes=file=>verified(path.join(src.game,file),inventory[file].sha256);
const script=bytes('assets/release2540-f600154772715d40.js').toString();
const sfx=JSON.parse(script.match(/"sfx":(\{"e_atk_bldmnrch":[^{}]+\})/)[1]);
const keys={attack:'e_atk_bldmnrch',windup:'e_atk_bldmnrchmgc',fog:'e_atk_bldmnrchfgrls',
  fountain:'e_atk_bldmnrchsarls',amber:'e_atk_bldcyst',spawn:'e_atk_bldwrmbr'};
const cues=script.match(/const courtCues234=\{([\s\S]+?)\};/)[1];
const recordings=Object.entries(keys).map(([id,key])=>{
  assert(cues.includes("'"+key+"'"),key);
  const file=sfx[key];
  assert.match(file,/^assets\/[0-9a-f]{64}\.wav$/);
  const data=bytes(file),name=sha(data);
  assert.equal(file,'assets/'+name+'.wav');
  assert.equal(data.toString('ascii',0,4),'RIFF');assert.equal(data.toString('ascii',8,12),'WAVE');
  assert.equal(data.readUInt16LE(20),1);assert.equal(data.readUInt16LE(22),1);
  assert.equal(data.readUInt32LE(24),48000);assert.equal(data.readUInt16LE(34),16);
  return {id,data,name,path:'Audio/'+name};
});
const tablePath=path.join(base,'BattleAudio.json');
const text=fs.readFileSync(tablePath,'utf8'),audio=JSON.parse(text),nl=text.includes('\r\n')?'\r\n':'\n';
const rows=recordings.map(({id,path})=>({id,path}));
if(check||audio.duke234)assert.deepEqual(audio.duke234,rows);
const importer=fs.readFileSync(path.join(base,'Audio/014e5eb9e60db66fd2b4270f937cb729396d6f8a1d77eed50a080ba04d7d4ed4.wav.meta'),'utf8');
for(const row of recordings){
  const wave=path.join(base,row.path+'.wav');
  // PCM on import, with the source sampling rate. Six sub-second clips fit in the roster preload.
  const meta=importer.replace(/guid: [0-9a-f]{32}/,'guid: '+sha('court254/'+row.name).slice(0,32))
    .replace(/compressionFormat: \d+/,'compressionFormat: 0').replace(/preloadAudioData: \d+/,'preloadAudioData: 1');
  if(!check&&!fs.existsSync(wave+'.meta'))fs.writeFileSync(wave+'.meta',meta,{flag:'wx'});
  if(!check&&!fs.existsSync(wave))fs.writeFileSync(wave,row.data,{flag:'wx'});
  assert.equal(sha(fs.readFileSync(wave)),row.name);
  const config=fs.readFileSync(wave+'.meta','utf8');
  assert(config.includes('compressionFormat: 0')&&config.includes('sampleRateSetting: 0'),wave);
}
if(!check&&!audio.duke234){
  const output=text.replace(/\s*\}\s*$/,','+nl+'  "duke234": '+JSON.stringify(rows,null,2).replace(/\n/g,nl+'  ')+nl+'}'+nl);
  assert.deepEqual(JSON.parse(output),{...audio,duke234:rows});
  fs.writeFileSync(tablePath,output);
}
console.log('Verified six original court cues,',recordings.reduce((n,r)=>n+r.data.length,0),'bytes. Other profiles:',audio.heroes.length);
