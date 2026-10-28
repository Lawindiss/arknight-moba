'use strict';
// Only self-contained checks that use source and assets shipped in this repo.
const fs=require('node:fs'),path=require('node:path'),{spawnSync}=require('node:child_process');
const root=path.resolve(__dirname,'..');
const U=require('./jian186-patch-utils.cjs'),game=path.join(root,'game'),runtime=U.linkedRuntime(fs.readFileSync(path.join(game,'moba_single.html'),'utf8')),runtimeSHA256=U.sha256(fs.readFileSync(path.join(game,'assets',runtime)));
const tests=[
 {name:'test-upstream-pr6.cjs',installed:true},
 {name:'tests/minion-bodies.test.cjs',args:['--engine=server'],label:'minion-bodies (server)'},
 {name:'tests/minion-bodies.test.cjs',args:['--engine=CORE23'],label:'minion-bodies (CORE23)'},
 'tests/player-commands.test.cjs',
 'tests/combat-polish200.test.cjs',
 {name:'test-pr8-compat1951.cjs',installed:true,label:'PR8 + 195 dual-engine compatibility'},
 'test-theresis.cjs','test-theresis-trial.cjs',
 'test-theresis-attack191.cjs','test-theresis-audio.cjs','test-theresis-attack-audio193.cjs','test-theresis-q191.cjs',
 'test-theresis-q192.cjs','test-theresis-portrait192.cjs','test-chen190.cjs',
 'test-wang189-board.cjs','test-wang189-native.cjs',
 'test-theresis-e193.cjs','test-theresis-q193.cjs','test-jian193.cjs',
 'test-jian193-availability.cjs','test-jian193-native.cjs','test-lane-navigation193.cjs',
 'test-texas193.cjs','test-texas193-availability.cjs','test-texas193-visuals.cjs',
 'test-mobile-status193.cjs','test-theresis-trial-navigation193.cjs',
 'test-jian194-portrait.cjs','test-jian194-audio.cjs','test-texas194-audio.cjs',
 'test-texas194-feedback.cjs','test-combat194.cjs','test-controls194.cjs',
 'test-minions194.cjs',{name:'test-minion-separation194.cjs',installed:false,args:['--legacy-reference'],label:'minion-separation194 (legacy reference)'},
 'test-native-particle194.cjs','test-melee-vfx194.cjs','test-vfx-ranged194.cjs',
 'test-support-vfx194.cjs','test-render-contract194.cjs','test-mudrock194.cjs',
 'test-native-custom-material194.cjs','test-native-canvas-alpha194.cjs','test-native-clear194.cjs',
 'test-melee-ordinary194.cjs','test-ranged-ordinary194.cjs','test-support-custom194.cjs',
 'test-support-ordinary194.cjs','test-nearl-ordinary194.cjs','test-support-remaining194.cjs','test-haruka-wave-boundary194.cjs','test-support-zdistort194.cjs','test-support-skinned194.cjs',
 'test-eyja-native-calibration194.cjs','test-eyja-summer-projectiles194.cjs','test-ranged-projectile-placement194.cjs',
 'test-ranged-material-defaults194.cjs','test-ranged-custom-materials194.cjs',
 'test-eyja-composite-alpha194.cjs','test-ranged-mesh-colors194.cjs','test-ranged-mobile-ui194.cjs',
 'test-ranged-body-space194.cjs','test-support-special194-fixtures.cjs','test-support-portable194.cjs',
 'test-support-anchors194.cjs','test-ranged-attachments194.cjs',
 'test-summoners194.cjs','test-playerhud194.cjs','test-shop194.cjs',
 'test-zuole-shield194.cjs','test-dionysus-qer194.cjs','test-zuole-e194.cjs','test-ceobe-e194.cjs',
 {name:'test-ines195.cjs',installed:true},{name:'test-ew195.cjs',installed:true},
 {name:'test-logos195.cjs',installed:true},{name:'test-snapshot195.cjs',installed:true},
 {name:'test-ew195-fx.cjs',installed:true},{name:'test-logos195-fx.cjs',installed:true},
 {name:'test-rework-audio195.cjs',installed:true},
 {name:'test-qa-resource-clock194.cjs',installed:false,label:'QA resource-clock scheduling contract'}
];
if(process.argv.includes('--list')){console.log(JSON.stringify(tests.map(t=>typeof t==='string'?{name:t}:t),null,2));process.exit(0);}
for(const entry of tests){
 const spec=typeof entry==='string'?{name:entry}:entry,name=spec.name,label=spec.label||name;
 const file=path.join(__dirname,name);
 if(!fs.existsSync(file))throw Error('Missing regression check: '+name);
 // This host's Node24 has exited silently while processing large native data.
 // Disable optimization there while keeping WebAssembly/HTTP probes available.
 const installed=spec.installed??(name.includes('194')||['test-theresis-q193.cjs','test-theresis-e193.cjs','test-theresis-attack-audio193.cjs','test-jian193.cjs','test-jian193-availability.cjs','test-lane-navigation193.cjs','test-texas193.cjs','test-texas193-availability.cjs','test-texas193-visuals.cjs','test-mobile-status193.cjs','test-theresis-trial-navigation193.cjs'].includes(name));
 const args=['--max-old-space-size=4096',...(Number(process.versions.node.split('.')[0])>=24?['--no-opt']:[]),file,...(installed?['--installed','--expected-sha='+runtimeSHA256]:[]),...(spec.args||[])];
 // This suite completes 43k+ real collision/movement ticks in both engines.
 // Keep the complete scenarios on busy CI runners with a bounded 5-minute cap.
 const timeout=['test-theresis-trial-navigation193.cjs','test-lane-navigation193.cjs'].includes(name)?300000:120000;
 const started=Date.now(),r=spawnSync(process.execPath,args,{cwd:root,encoding:'utf8',windowsHide:true,timeout,maxBuffer:8*1024*1024});
 if(r.error||r.status!==0){
  console.error('FAIL '+label+'\n'+JSON.stringify({node:process.version,status:r.status,signal:r.signal,elapsedMs:Date.now()-started,error:r.error?{code:r.error.code,message:r.error.message}:null,stdoutTail:String(r.stdout||'').slice(-5000),stderrTail:String(r.stderr||'').slice(-5000)}));
  process.exitCode=1;break;
 }
 console.log('PASS '+label);
}
if(!process.exitCode)console.log('Passed '+tests.length+' gameplay and presentation regression suites.');
