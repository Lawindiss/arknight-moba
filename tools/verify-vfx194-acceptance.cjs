'use strict';
// A release gate, never an image-quality judge. The separate visual review is
// written only after actually viewing final installed PC/mobile screenshots.
const fs=require('fs'),path=require('path'),assert=require('assert/strict'),crypto=require('crypto'),U=require('./jian186-patch-utils.cjs');
const sha=b=>crypto.createHash('sha256').update(b).digest('hex'),read=f=>JSON.parse(fs.readFileSync(f)),same=(a,b)=>path.resolve(a).toLowerCase()===path.resolve(b).toLowerCase();
const special={mudrock:['three-shield-stages','R-charge-rise-buff-end','hammer-contact'],jian:['Q-enhanced-basic','R-three-recasts-finisher'],chen:['R-full-passive'],mon3tr:['medical-and-meltdown'],silence2:['Q-ally-healing-basic'],ines:['Q-sentry-R-arrival'],mlynar:['R-enhanced-basic'],surtr:['R-enhanced-basic'],bagpipe:['empowered-basic'],ulpian:['empowered-basic'],eyja:['summer5-projectile-and-R'],texas2:['R-rain-full-duration']};
const normalPhases=Object.freeze(['basic','Q','E','R']);
const extendedPhases=Object.freeze({
 'Q-AA':Object.freeze({heroes:['jian','mlynar','surtr','bagpipe'],slot:0,kind:'buff-attack'}),
 'E-AA':Object.freeze({heroes:['mlynar','surtr','bagpipe','ulpian'],slot:1,kind:'buff-attack'}),
 'R-AA':Object.freeze({heroes:['theresis','mlynar','surtr','bagpipe'],slot:2,kind:'buff-attack'}),
 'R-recasts':Object.freeze({heroes:['jian'],slot:2,kind:'four-casts'}),
 'basic-cancel':Object.freeze({heroes:['jian','chen','theresis'],kind:'attack-cancel'}),
 'R-hide':Object.freeze({heroes:['surtr'],slot:2,kind:'hide',side:'remote'})
});
function validateAction194(hero,c){
 const normal=normalPhases.includes(c.phase),rule=extendedPhases[c.phase];
 assert(normal||rule,'Unknown native VFX phase: '+c.phase);
 if(!normal){assert(rule.heroes.includes(hero),'Special phase is not declared for this hero');if(rule.side)assert.equal(c.side,rule.side,'Special phase requires its declared side');}
 assert(['local','remote'].includes(c.side));assert(c.frames?.length>0);
 const actor=c.before.actor.id,commands=c.frames.flatMap(f=>f.state.commands||[]),has=(type,i)=>commands.find(a=>a.actor===actor&&a.type===type&&(i===undefined||a.i===i)&&a.accepted===true);
 assert(c.commandAccepted===true,'An accepted move is not proof that the intended spell was cast');
 if(normal){const command=commands.find(a=>a.actor===actor&&a.type===(c.phase==='basic'?'attack':'skill')&&(c.phase==='basic'||a.i===normalPhases.indexOf(c.phase)-1));assert(command?.accepted===true,'An accepted move is not proof that the intended spell was cast');return true;}
 if(rule.kind==='buff-attack'){
  const buff=has('skill',rule.slot),attack=has('attack');assert(buff&&attack&&c.buffCommandAccepted===true,'Special phase requires both accepted native buff and attack');
  assert(Number.isFinite(buff.time)&&Number.isFinite(attack.time)&&attack.time>=buff.time,'Special attack must follow its actual native buff');
 }else if(rule.kind==='four-casts'){
  const casts=[...new Map(commands.filter(a=>a.actor===actor&&a.type==='skill'&&a.i===rule.slot).map(a=>[a.time,a])).values()];
  assert(casts.length>=4&&casts.slice(0,4).every(a=>a.accepted===true&&Number.isFinite(a.time)),'Special recast phase needs four distinct accepted native R casts');
 }else if(rule.kind==='attack-cancel'){
  assert(has('attack')&&has('moveTo')&&c.cancelObserved===true&&c.frames.some(f=>f.state.events?.some(e=>e.type==='attackCancel188'&&e.from===actor)),'Special cancel phase needs accepted attack/move and its native cancellation');
 }else if(rule.kind==='hide'){
  assert(has('skill',rule.slot)&&c.hiddenResult?.alive===true&&c.hiddenResult.visible===false&&c.hiddenResult.ownedParticleSystems===0,'Special hide phase needs accepted native R and actual hidden living owner with no owned particles');
 }
 return false;
}
function verify({game,review,captures}){
 game=path.resolve(game);const html=fs.readFileSync(path.join(game,'moba_single.html'),'utf8'),runtime=U.linkedRuntime(html),runtimeSHA256=sha(fs.readFileSync(path.join(game,'assets',runtime))),config=read(path.join(game,'lan-config.json')),playable=Object.keys(config.heroes).filter(h=>config.heroes[h].disabled!==true&&config.heroes[h].previewOnly!==true).sort(),evidence=new Map(),covered=new Map();assert.equal(playable.length,32,'The requested current roster must be reviewed explicitly');
 for(const file of captures){const r=read(file);assert(r.captureComplete===true&&r.runtimeClean===true&&r.sourceUnchanged===true,'Complete, clean native captures required: '+file);assert(r.installedOnly===true&&r.overlay!==true&&r.patchBeforeTests!==true,'Author overlays are not final acceptance');assert(same(r.game,game),'Capture must use the staged game itself');assert.equal(r.runtimeSHA256,runtimeSHA256);assert(['pc','mobile'].includes(r.device));for(const k of ['errors','consoleErrors','missing'])assert(Array.isArray(r[k])&&r[k].length===0,'Browser errors invalidate visual evidence');
  for(const h of r.heroes){assert(playable.includes(h.hero));for(const c of h.cases){const normal=validateAction194(h.hero,c);if(normal)covered.set([h.hero,r.device,c.side,c.phase].join('/'),true);for(const f of c.frames){assert(fs.existsSync(f.screenshot));evidence.set(path.resolve(f.screenshot).toLowerCase(),{hero:h.hero,platform:r.device,side:c.side,skill:c.phase,path:f.screenshot});}}}
 }
 for(const h of playable)for(const p of ['pc','mobile'])for(const side of ['local','remote'])for(const skill of ['basic','Q','E','R'])assert(covered.has([h,p,side,skill].join('/')),'Missing actual cast/capture '+[h,p,side,skill].join('/'));
 const v=read(review);assert(v.kind==='manual-operator-vfx-review'&&v.passed===true&&v.accepted===true,'Actual visual review must be completed separately');assert.equal(v.runtimeSHA256,runtimeSHA256);assert(typeof v.reviewer==='string'&&v.reviewer.trim());assert(typeof v.conclusion==='string'&&v.conclusion.trim());assert.deepEqual(v.operators.map(h=>h.hero).sort(),playable,'Every playable operator must be reviewed once');
 for(const h of v.operators){assert(h.accepted===true&&typeof h.reference==='string'&&h.reference.trim());assert(Array.isArray(h.observations)&&h.observations.length&&h.observations.every(x=>typeof x==='string'&&x.trim()));assert(Array.isArray(h.screenshots));for(const s of h.screenshots){const actual=evidence.get(path.resolve(s.path).toLowerCase());assert(actual&&actual.hero===h.hero&&actual.platform===s.platform&&actual.side===s.side&&actual.skill===s.skill&&s.view==='normal-gameplay','Reviewed image must come from that operator and action');assert.equal(sha(fs.readFileSync(s.path)),s.sha256,'Reviewed image bytes changed');assert(typeof s.observation==='string'&&s.observation.trim());}for(const platform of ['pc','mobile'])for(const side of ['local','remote'])for(const skill of ['basic','Q','E','R'])assert(h.screenshots.some(s=>s.platform===platform&&s.side===side&&s.skill===skill&&s.view==='normal-gameplay'),'Missing normal gameplay visual observation '+h.hero+'/'+platform+'/'+side+'/'+skill);for(const name of special[h.hero]||[]){const x=h.extraChecks?.find(x=>x.name===name);assert(x?.accepted===true&&typeof x.observation==='string'&&x.observation.trim()&&Array.isArray(x.evidence)&&x.evidence.length,'Missing native special phase review '+h.hero+'/'+name);for(const p of x.evidence)assert(evidence.get(path.resolve(p).toLowerCase())?.hero===h.hero,'Special-phase evidence must belong to the reviewed operator');}}
 return{passed:true,kind:'operator-vfx-release-gate',game,runtime,runtimeSHA256,operators:playable,review:path.resolve(review),captures:captures.map(f=>({path:path.resolve(f),sha256:sha(fs.readFileSync(f))})),reviewSHA256:sha(fs.readFileSync(review)),manualReviewRequired:true,physicalAndroidTestClaimed:false};
}
if(require.main===module){const arg=n=>process.argv.find(s=>s.startsWith('--'+n+'='))?.slice(n.length+3),result=verify({game:arg('game'),review:arg('review'),captures:arg('captures').split(',')});if(arg('out'))fs.writeFileSync(path.resolve(arg('out')),JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify(result));}
module.exports={verify,special,normalPhases,extendedPhases,validateAction194};
