'use strict';
// QA only: reuses native boot/manual-clock infrastructure, while every shield
// state is produced by the actual E command and actual Match.damage.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto'),vm=require('node:vm');
const baseFile=path.join(__dirname,'audit-vfx194-browser.cjs'),base=fs.readFileSync(baseFile,'utf8');
const arg=k=>process.argv.find(v=>v.startsWith('--'+k+'='))?.slice(k.length+3);
const out=path.resolve(arg('out')||path.join(__dirname,'../reports/zuole-shield194/browser'));
const start=base.indexOf(" for(const side of sides)for(const phase of phases)")>=0?base.indexOf(" for(const side of sides)for(const phase of phases)"):base.indexOf(" for(const side of sides)for(const phase of['basic','Q','E','R'])");
const end=base.indexOf(' await context.close();}',start);
assert(start>0&&end>start,'Known maintained capture action boundary');

const helpers=String.raw`
const {unlockWorldGesture194,assertActorVisible194}=require('./qa-camera194.cjs');
const originalSnapZuole194=snap;
snap=async function(){
 const state=await originalSnapZuole194();
 const extra=await E('('+function(){
  const m=local23,p=m.players.find(u=>u.id===__VFX194_ACTOR),v=p.id===LAN.id?battle:LAN.views.get(p.id),api=window.__ZUOLE_SHIELD194;
  camera.updateMatrixWorld(true);
  const project=a=>{const q=new THREE.Vector3(...a).project(camera);return{x:(q.x+1)*innerWidth/2,y:(1-q.y)*innerHeight/2,z:q.z};};
  const box=b=>{
   if(!b)return null;const min=Array.isArray(b.min)?b.min:[b.min.x,b.min.y,b.min.z],max=Array.isArray(b.max)?b.max:[b.max.x,b.max.y,b.max.z];
   if(![...min,...max].every(Number.isFinite))throw Error('Invalid actual shield world bounds');
   const corners=[];for(const x of[min[0],max[0]])for(const y of[min[1],max[1]])for(const z of[min[2],max[2]])corners.push(project([x,y,z]));
   const left=Math.min(...corners.map(q=>q.x)),right=Math.max(...corners.map(q=>q.x)),top=Math.min(...corners.map(q=>q.y)),bottom=Math.max(...corners.map(q=>q.y));
   return{left,right,top,bottom,width:right-left,height:bottom-top,corners};
  };
  let body=null;
  if(v?.skeleton?.getBounds){const offset=new spine.Vector2(),size=new spine.Vector2();v.skeleton.getBounds(offset,size,[]);body={left:innerWidth/2+offset.x,right:innerWidth/2+offset.x+size.x,top:innerHeight/2-offset.y-size.y,bottom:innerHeight/2-offset.y,width:size.x,height:size.y};}
  const status=api?.status?.()||null;
  let expectedMapping=null;const back=!!v?.skeleton?.findBone('B_Hip')&&!v?.skeleton?.findBone('F_Hip'),skin=window.__ZUOLE_QA_SKIN194[back?'back':'front'];if(v?.scale>0){const native=new THREE.Matrix4();for(const t of skin.renderer)native.multiply(new THREE.Matrix4().compose(new THREE.Vector3(...t.p),new THREE.Quaternion(...t.r),new THREE.Vector3(...t.s)));native.multiply(new THREE.Matrix4().makeScale(skin.assetScale,skin.assetScale,skin.assetScale));const local=p.id===LAN.id,direction=local?face:v.face||p.face||1,size=(local?hero.sizeMul:v.sizeMul)||1,unit=v.scale*CHAR_SCALE*size;expectedMapping=new THREE.Matrix4().compose(new THREE.Vector3(),camera.quaternion,new THREE.Vector3(unit*direction,unit,unit)).multiply(native.invert());expectedMapping.setPosition(p.x,.18,p.z);expectedMapping=expectedMapping.toArray();}

  const projectedOwners=(status?.owners||[]).filter(o=>o.ownerID===p.id).flatMap(o=>(o.prefabs||[]).map(f=>({ownerID:o.ownerID,prefab:f.prefab,faceVariant:o.faceVariant,bodyModel:o.bodyModel,nativeBone:o.nativeBone,age:o.age,born:o.born,shieldRemaining:o.shieldRemaining,buffRemaining:o.buffRemaining,root:f.root,ordinary:(f.ordinary||[]).map(r=>({...r,screenBounds:box(r.worldBounds)})),particles:f.particles||[]})));
  return{zuole:{actor:{id:p.id,hero:p.hero,team:p.team,alive:p.alive,hp:p.hp,maxHp:p.maxHp,shield:p.shield||0,shieldT:p.shieldT,ad:p.ad,face:p.face,bufft:p.buffs?.zuole1?.t||0,buff:p.buffs?.zuole1||null,zuoleEActive154:p.zuoleEActive154},snapshotActor:(LAN.snapshot?.units||[]).find(u=>u.id===p.id)||null,status,expectedMapping,projectedOwners,bodyBounds:body,footPoint:project([p.x,.18,p.z]),actorPoint:project([p.x,1,p.z]),cameraMode:window.__TARGETING181.state().cameraMode,meleeOrdinary:window.__MELEE_ORDINARY194?.status?.()||null,weaponBuffSystems:NATIVE10.systems.filter(s=>s.c?.hero==='zuole'&&s.r.effect==='zuole_skill_02_buff_01').map(s=>({effect:s.r.effect,name:s.r.name,particles:s.particles.length,time:s.t})),glError:renderer.getContext().getError(),contextLost:renderer.getContext().isContextLost()}};
 }.toString()+')()');
 return{...state,...extra};
};
function ownedShieldZuole194(state){return(state.zuole.status?.owners||[]).filter(o=>o.ownerID===state.actor.id);}
function assertShieldZuole194(state,label,visible=true){
 assert(state.zuole.status,'Installed native shield owner API is required');
 assert(state.zuole.actor.alive&&state.zuole.actor.shield>0&&state.zuole.actor.bufft>0,label+' must have a real live E shield');
 assert.equal(state.zuole.glError,0);assert.equal(state.zuole.contextLost,false);assert.equal(state.zuole.cameraMode,'locked');
 const owners=ownedShieldZuole194(state),prefabs=owners.flatMap(o=>o.prefabs||[]),face=prefabs.filter(o=>/^zuole_shield_(front|back)_01$/.test(o.prefab));
 assert.equal(face.length,1,label+' requires one actual front/back shield, never both stacked');
 assert(prefabs.some(o=>o.prefab==='zuole_shield_02'),label+' requires the original additional shield at its native hip mount');
 assert(prefabs.every(o=>/^zuole_shield_(front_01|back_01|02)$/.test(o.prefab)),label+' cannot count the weapon buff as a shield');
 for(const owner of owners){assert(Math.abs(owner.shieldRemaining-state.zuole.actor.shield)<1e-5,label+' shield owner amount');assert(Math.abs(owner.buffRemaining-state.zuole.actor.bufft)<.075,label+' actual remaining E duration');}
 if(visible){
  const rects=state.zuole.projectedOwners.flatMap(o=>o.ordinary.filter(r=>r.visible).map(r=>r.screenBounds).filter(Boolean));
  assert(rects.length,label+' requires visible original shield geometry');
  const union={left:Math.min(...rects.map(b=>b.left)),right:Math.max(...rects.map(b=>b.right)),top:Math.min(...rects.map(b=>b.top)),bottom:Math.max(...rects.map(b=>b.bottom))};
  union.width=union.right-union.left;union.height=union.bottom-union.top;state.zuole.projectedShieldUnion=union;
  const body=state.zuole.bodyBounds;assert(body&&body.width>0&&body.height>0,label+' actual rendered body bounds required');
  assert(union.height>body.height*.6&&union.width>body.width*.6,label+' shield must have two-dimensional extent around the real body, not a horizontal line');
  const overlapX=Math.max(0,Math.min(union.right,body.right)-Math.max(union.left,body.left)),overlapY=Math.max(0,Math.min(union.bottom,body.bottom)-Math.max(union.top,body.top));const centerDelta={x:Math.abs((union.left+union.right-body.left-body.right)/2),y:Math.abs((union.top+union.bottom-body.top-body.bottom)/2)};state.zuole.shieldCoverage={bodyFractionX:overlapX/body.width,bodyFractionY:overlapY/body.height,centerDelta,maximumCenterDelta:{x:body.width*.35,y:body.height*.25}};
  assert(overlapX/body.width>=.65&&overlapY/body.height>=.65,label+' native ring must cover at least65% of the actual body in both screen axes');const centerY=(union.top+union.bottom)/2;state.zuole.shieldCoverage.centerPolicy='Original head/chest ring is not centered on the weapon-inclusive Spine bounds. Require its actual center below the head-top and above the actual foot, plus precise native source linear basis/foot root.';assert(centerY>=body.top&&centerY<=state.zuole.footPoint.y,label+' original ring center must lie below the real head-top and above the actor foot');for(const owner of owners){assert(state.zuole.expectedMapping?.length===16,'Native source body-to-world basis required');assert(owner.mapping.every((v,i)=>Math.abs(v-state.zuole.expectedMapping[i])<1e-6),'Actual ring mapping must preserve original native linear basis and exact actor foot');for(const prefab of owner.prefabs){assert(Math.abs(prefab.root.position[0]-state.actor.x)<1e-6&&Math.abs(prefab.root.position[1]-.18)<1e-6&&Math.abs(prefab.root.position[2]-state.actor.z)<1e-6,label+' actual FOOT_POINT must equal actor foot, without duplicate Skin normalization translation');}}
 }
 return owners;
}
function assertNoShieldZuole194(state,label){assert.equal(ownedShieldZuole194(state).length,0,label+' must release actual shield owners');assert.equal(state.zuole.glError,0);}
async function captureZuole194(entry,side,label,active=false){
 const state=await snap();
 const view=await assertActorVisible194({page,name:'__VFX194_AUDIT_EVAL',report,label:'zuole/'+side+'/'+label});
 const p=state.zuole.actorPoint,size=page.viewportSize();assert(p.x>size.width*.025&&p.x<size.width*.975&&p.y>size.height*.05&&p.y<size.height*.95,'Actual tested caster must remain in the normal screenshot');
 const screenshot=await capture('zuole',side,entry.phase,label);entry.frames.push({screenshot,state,normalView:view});if(active)assertShieldZuole194(state,label,label!=='E-0p15');return state;
}
async function moveZuole194(sign){
 const result=await E('('+function(sign){const m=local23,p=m.players.find(u=>u.id===__VFX194_ACTOR);let point=null;for(const distance of[2,1.5,1]){const q={x:p.x,z:p.z+distance*sign};if(m.nav.walkClear24(q.x,q.z)&&m.nav.walkLine24(p,q)){point=q;break;}}if(!point)throw Error('No legal native facing movement');const command={type:'moveTo',x:point.x,z:point.z};if(p.id===LAN.id)lanCmd(command);else m.intent(p.id,command);return{point,from:{x:p.x,z:p.z},sign};}.toString()+')('+sign+')');
 let reached=false;for(let n=0;n<30;n++){await step(.1);reached=await E('(()=>{const p=local23.players.find(u=>u.id===__VFX194_ACTOR);return Math.hypot(p.x-'+result.point.x+',p.z-'+result.point.z+')<.15})()');if(reached)break;}assert(reached,'Original movement must reach the legal facing point');
 await E('(()=>{const p=local23.players.find(u=>u.id===__VFX194_ACTOR),c={type:"moveTo",x:p.x,z:p.z};return p.id===LAN.id?lanCmd(c):local23.intent(p.id,c);})()');await sync();return result;
}
async function castZuole194(entry){
 entry.cast=await E('('+function(){const m=local23,p=m.players.find(u=>u.id===__VFX194_ACTOR),before={time:m.t,hp:p.hp,shield:p.shield||0,bufft:p.buffs?.zuole1?.t||0},at=__VFX194_COMMANDS.length,c={type:'skill',i:1,p:{x:p.x,z:p.z}};if(p.id===LAN.id)lanCmd(c);else m.intent(p.id,c);return{before,after:{time:m.t,hp:p.hp,shield:p.shield||0,bufft:p.buffs?.zuole1?.t||0},commands:__VFX194_COMMANDS.slice(at)};}.toString()+')()');
 assert(entry.cast.commands.some(c=>c.type==='skill'&&c.i===1&&c.accepted===true),'Actual E command must be accepted');
 assert.equal(entry.cast.before.shield,0,'Fresh E precondition must not contain a manually assigned shield');assert(entry.cast.after.shield>0&&entry.cast.after.bufft>0);assert(entry.cast.after.hp<entry.cast.before.hp,'Original E health cost must actually occur');entry.commandAccepted=true;await sync();
}
`;

const loop=String.raw`
 assert(await E('!!window.__ZUOLE_SHIELD194?.status'),'Candidate must install original Zuole shield owner, not only E weapon buff');
 row.actualFaceVariants=[];
 for(const side of sides){
  for(const sign of[0]){
   await fresh(hero,side);const entry={side,phase:'E-natural-current-displayed-rig',frames:[],before:await snap(),resultFieldsAssigned:false};row.cases.push(entry);entry.movement={policy:'Primary E lifecycle remains at the original legal fixture position. No precondition movement or fabricated back rig.'};await castZuole194(entry);
   let at=0;for(const t of[.15,.35,2,7.5,8.1]){await step(t-at);at=t;const state=await captureZuole194(entry,side,'E-'+String(t).replace('.','p'),t<8);if(t<8){assert(state.zuole.actor.shield>0);for(const owner of ownedShieldZuole194(state))if(!row.actualFaceVariants.includes(owner.faceVariant))row.actualFaceVariants.push(owner.faceVariant);}else{assert.equal(state.zuole.actor.shield,0);assert.equal(state.zuole.actor.bufft,0);assertNoShieldZuole194(state,'Real 8-second expiry');}}
   entry.frontBackPolicy='Actual displayed skeleton selects native front/back. Directional movement never fabricates a back rig.';fs.writeFileSync(path.join(out,'report.partial.json'),JSON.stringify(report,null,2));
  }
  await fresh(hero,side);let entry={side,phase:'E-real-damage-break',frames:[],before:await snap(),resultFieldsAssigned:false};row.cases.push(entry);await castZuole194(entry);await step(.35);await captureZuole194(entry,side,'before-damage',true);
  entry.partialDamage=await E('('+function(){const m=local23,p=m.players.find(u=>u.id===__VFX194_ACTOR),q=m.players.find(u=>u.id===__VFX194_TARGET),before={shield:p.shield,hp:p.hp,bufft:p.buffs?.zuole1?.t||0},raw=Math.max(1,p.shield*.25),at=m.eventSeq;m.damage(q,p,raw,false,true);return{raw,before,after:{shield:p.shield,hp:p.hp,bufft:p.buffs?.zuole1?.t||0},events:m.events.filter(e=>e.id>at)};}.toString()+')()');
  assert(entry.partialDamage.after.shield>0&&entry.partialDamage.after.shield<entry.partialDamage.before.shield);assert.equal(entry.partialDamage.after.hp,entry.partialDamage.before.hp);await step(.025);await captureZuole194(entry,side,'partially-absorbed',true);
  entry.breakDamage=await E('('+function(){const m=local23,p=m.players.find(u=>u.id===__VFX194_ACTOR),q=m.players.find(u=>u.id===__VFX194_TARGET),raw=Math.max(1,p.shield*.2),hits=[];for(let i=0;i<40&&(p.shield||0)>0;i++){const before={shield:p.shield,hp:p.hp};m.damage(q,p,raw,false,true);hits.push({raw,before,after:{shield:p.shield||0,hp:p.hp,alive:p.alive}});}return{hits,actor:{shield:p.shield||0,hp:p.hp,alive:p.alive,bufft:p.buffs?.zuole1?.t||0,ad:p.ad}};}.toString()+')()');
  assert(entry.breakDamage.hits.length&&entry.breakDamage.actor.alive&&entry.breakDamage.actor.shield===0&&entry.breakDamage.actor.bufft>0);await step(.025);let state=await captureZuole194(entry,side,'broken-shield-buff-still-live');assertNoShieldZuole194(state,'Damage-broken shield');assert(state.zuole.actor.bufft>0&&state.zuole.actor.zuoleEActive154&&state.zuole.actor.ad>entry.before.zuole.actor.ad*2.39,'Breaking the shield must preserve the real E attack buff');
  await E('(()=>{const p=local23.players.find(u=>u.id===__VFX194_ACTOR),q=local23.players.find(u=>u.id===__VFX194_TARGET),c={type:"attack",target:q.id,p:{x:q.x,z:q.z}};return p.id===LAN.id?lanCmd(c):local23.intent(p.id,c);})()');await step(.8);state=await captureZuole194(entry,side,'empowered-attack-after-break');assert(state.events.some(e=>e.type==='attack'&&e.from===state.actor.id&&e.slot===1),'A real empowered E attack must still execute after shield break');assertNoShieldZuole194(state,'Post-break empowered attack');
  await fresh(hero,side);entry={side,phase:'E-real-death',frames:[],before:await snap(),resultFieldsAssigned:false};row.cases.push(entry);await castZuole194(entry);await step(.35);await captureZuole194(entry,side,'before-real-death',true);entry.lethalDamage=await E('(()=>{const p=local23.players.find(u=>u.id===__VFX194_ACTOR),q=local23.players.find(u=>u.id===__VFX194_TARGET),at=local23.eventSeq;local23.damage(q,p,1e9,false,true);return{alive:p.alive,hp:p.hp,events:local23.events.filter(e=>e.id>at)};})()');assert.equal(entry.lethalDamage.alive,false);await step(.05);state=await captureZuole194(entry,side,'after-real-death');assertNoShieldZuole194(state,'Real lethal damage');
  await fresh(hero,side);entry={side,phase:'E-real-exit-reentry',frames:[],before:await snap(),resultFieldsAssigned:false};row.cases.push(entry);await castZuole194(entry);await step(.35);await captureZuole194(entry,side,'before-actual-exit',true);entry.exitBefore={documentID:await page.evaluate(()=>window.__ZUOLE_QA_DOCUMENT_ID),url:page.url(),status:await E('window.__ZUOLE_SHIELD194.status()')};assert(entry.exitBefore.status.active>0&&entry.exitBefore.status.owners.length,'Actual exit must begin with a live original shield');const traceAt=report.clearTraces.length,navAt=report.navigationTrace.length;await E('exitOpen149x()');await Promise.all([page.waitForURL(u=>!u.search,{timeout:30000}),page.locator('[data-exit-confirm149x]').click({force:true})]);await page.waitForFunction(oldID=>window.__ZUOLE_QA_DOCUMENT_ID&&window.__ZUOLE_QA_DOCUMENT_ID!==oldID,entry.exitBefore.documentID,{timeout:30000});await page.waitForFunction(()=>window.__V23?.ready&&window.__VFX194_AUDIT_EVAL,null,{timeout:120000});entry.exitReady=await E('({documentID:window.__ZUOLE_QA_DOCUMENT_ID,url:location.href,active:LAN.active,match:!!local23})');assert(!entry.exitReady.active&&!entry.exitReady.match,'New main-page document must not retain the exited match');await wait(80);entry.actualExit={documentID:await page.evaluate(()=>window.__ZUOLE_QA_DOCUMENT_ID),url:page.url(),status:await E('window.__ZUOLE_SHIELD194.status()'),clearTraces:report.clearTraces.slice(traceAt),navigationTrace:report.navigationTrace.slice(navAt)};const exitState=entry.actualExit.status;assert.equal(exitState.active,0);assert.equal(exitState.owners.length,0);assert.equal(exitState.resources.particles,0);for(const key of['holders','geometryCount'])assert.equal(exitState.resources.ordinary[key],0);for(const key of['systems','ordinary','registrations'])assert.equal(exitState.resources.custom[key],0);entry.actualExit.documentReplaced=entry.actualExit.documentID!==entry.exitBefore.documentID;assert(entry.actualExit.documentReplaced?entry.actualExit.navigationTrace.length>0:entry.actualExit.clearTraces.some(t=>t.before?.active>0&&t.after?.active===0),'A real nonempty exit must destroy the original document or release the same-document owner');entry.actualExit.policy=entry.actualExit.documentReplaced?'Original leaveToHome149x navigated to location.pathname and destroyed the live old document; new-document owner and owned resources are zero.':'Original same-document exit cleared a live shield owner.';
  await fresh(hero,side);entry.reentered={before:await snap()};assert.equal(entry.reentered.before.zuole.actor.shield,0);assertNoShieldZuole194(entry.reentered.before,'New match before E');await castZuole194(entry.reentered);await step(.35);await captureZuole194(entry,side,'real-reentry-E',true);
  await fresh(hero,side);entry={side,phase:'E-late-positive-snapshot',frames:[],before:await snap(),resultFieldsAssigned:false};row.cases.push(entry);assertNoShieldZuole194(entry.before,'Before a delayed positive snapshot');
  entry.delayedSnapshot=await E('('+function(){const m=local23,p=m.players.find(u=>u.id===__VFX194_ACTOR),at=__VFX194_COMMANDS.length,c={type:'skill',i:1,p:{x:p.x,z:p.z}},before=window.__ZUOLE_SHIELD194.status();if(p.id===LAN.id)lanCmd(c);else m.intent(p.id,c);for(let t=0;t<2-1e-9;t+=.025)m.tick(.025);const actual={time:m.t,shield:p.shield,bufft:p.buffs?.zuole1?.t||0},cursor={before:LAN.lastEvent,after:m.eventSeq};LAN.lastEvent=m.eventSeq;return{before,actual,cursor,commands:__VFX194_COMMANDS.slice(at),policy:'Actual E and two seconds of core ticks before the first positive visual snapshot. Only receiver event cursor is advanced; shield, buff, model and owner fields are not assigned.'};}.toString()+')()');
  assert(entry.delayedSnapshot.commands.some(c=>c.type==='skill'&&c.i===1&&c.accepted));assert(entry.delayedSnapshot.actual.shield>0&&entry.delayedSnapshot.actual.bufft>5&&entry.delayedSnapshot.actual.bufft<6.1);entry.commandAccepted=true;await sync();await step(.025);await captureZuole194(entry,side,'first-late-positive-snapshot',true);await step(6.2);state=await captureZuole194(entry,side,'late-snapshot-original-expiry');assert.equal(state.zuole.actor.shield,0);assert.equal(state.zuole.actor.bufft,0);assertNoShieldZuole194(state,'Late snapshot must not extend the original lifetime');
  fs.writeFileSync(path.join(out,'report.partial.json'),JSON.stringify(report,null,2));
 }
 row.backVariantExercised=row.actualFaceVariants.some(v=>String(v).toLowerCase().includes('back'));
 row.unexercisedBackReason=row.backVariantExercised?null:'No back skeleton was fabricated. If only the native front rig was displayed, native back selection remains a source/CPU proof, not a claimed visual case.';
`;

let generated=base.slice(0,start)+loop+base.slice(end);
function replaceOnce(old,next){assert.equal(generated.split(old).length,2,'Known native harness anchor: '+old.slice(0,70));generated=generated.replace(old,next);}
replaceOnce("arg('heroes')||'saria,hsguma,mon3tr,ines,swire2,silence2,dionysus,haruka,cqbw,nearl2'","arg('heroes')||'zuole'");
replaceOnce("kind:'installed-vfx-baseline-capture'","kind:'installed-zuole-native-shield194-capture',releaseAcceptance:false,clearTraces:[],navigationTrace:[]");
replaceOnce("await E(`(()=>{gameSpeed=0;combatClear();local23=null;LAN.active=false","await E(`(async()=>{gameSpeed=0;combatClear();local23=null;LAN.active=false");
replaceOnce('selectHero(${JSON.stringify(hero)});return startLocal23','await selectHero(${JSON.stringify(hero)});return startLocal23');
replaceOnce("document.getElementById('retreatQA149e').hidden=true;","{const retreat=document.getElementById('retreatQA149e');if(retreat)retreat.hidden=true;}");
replaceOnce('await page.mouse.click(20,20);',"await unlockWorldGesture194({page,name:'__VFX194_AUDIT_EVAL',report});");
replaceOnce('page=await context.newPage();',"page=await context.newPage();await page.addInitScript(()=>{window.__ZUOLE_QA_DOCUMENT_ID=crypto.randomUUID();});page.on('framenavigated',frame=>{if(frame===page.mainFrame())report.navigationTrace.push({device,url:frame.url(),observedAt:new Date().toISOString()});});await page.exposeFunction('__ZUOLE_QA_CLEAR_REPORT',trace=>report.clearTraces.push({device,...trace}));");
replaceOnce("const anchor='\\ninitClient23();';", "const anchor='\\ninitClient23();';");
const nativeShieldSkin=JSON.parse(fs.readFileSync(path.join(__dirname,'../art-source/zuole-shield194/runtime-data.json'),'utf8')).skin;
const injection='window.__VFX194_AUDIT_EVAL=s=>eval(s);';
replaceOnce(injection,injection+'window.__ZUOLE_QA_SKIN194='+JSON.stringify(nativeShieldSkin)+';{const oldClearZuole194=combatClear;combatClear=function(...args){const before=window.__ZUOLE_SHIELD194?.status?.();try{return oldClearZuole194.apply(this,args);}finally{window.__ZUOLE_QA_CLEAR_REPORT?.({before,after:window.__ZUOLE_SHIELD194?.status?.()});}};}');
replaceOnce('async function fresh(hero,side){',helpers+'\nasync function fresh(hero,side){');
replaceOnce('report.captureComplete=true;',"assert(report.heroes.every(h=>h.hero==='zuole'&&h.cases.length&&h.cases.every(c=>c.commandAccepted)),'All real E branches required');report.captureComplete=true;");
replaceOnce("(await fetch(url+'/api/status')).ok","(await probeZuole194(url+'/api/status')).ok");
replaceOnce("(async()=>{child=cp.spawn", "function probeZuole194(url){return new Promise((resolve,reject)=>{const r=require('node:http').get(url,v=>{v.resume();resolve({ok:v.statusCode>=200&&v.statusCode<300});});r.setTimeout(1500,()=>r.destroy(Error('Owned local probe timeout')));r.on('error',reject);});}\n(async()=>{assert(!(await probeZuole194(url+'/api/status').catch(()=>({ok:false}))).ok,'Allocated owned capture port is occupied');child=cp.spawn");
new vm.Script(generated,{filename:__filename});
fs.mkdirSync(out,{recursive:true});
assert(!fs.existsSync(path.join(out,'report.json')),'Preserve existing original report and trace');
fs.writeFileSync(path.join(out,'capture-harness.cjs'),generated);
fs.writeFileSync(path.join(out,'harness-provenance.json'),JSON.stringify({base:'tools/audit-vfx194-browser.cjs',baseSHA256:crypto.createHash('sha256').update(base).digest('hex'),generatedSHA256:crypto.createHash('sha256').update(generated).digest('hex'),realNativeCommands:true,productionWrites:false,manualVisualReviewRequired:true,shieldResultFieldsAssigned:false,nativeTraceRewritten:false,source:'Original Zuole shield front/back/02 only; never a generated SphereGeometry'},null,2)+'\n');
if(process.argv.includes('--syntax-only'))console.log(JSON.stringify({syntax:true,out,gpuStarted:false}));else module._compile(generated,__filename);
