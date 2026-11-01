'use strict';
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'..'),arg=k=>process.argv.find(v=>v.startsWith('--'+k+'='))?.slice(k.length+3);
const U=require('./jian186-patch-utils.cjs'),OriginalAmmo=require('../art-source/ammo-hud1951/patch.js'),BountyOrder=require('./bounty1953-test-compat.cjs');
require('./optimization197-test-compat.cjs');const Preserve=require('./viviana196-test-compat.cjs');
const P={...OriginalAmmo,patchRuntime:s=>Preserve.runtime(s,x=>BountyOrder.runtime(x,OriginalAmmo.patchRuntime)),stripRuntime:s=>Preserve.runtime(s,x=>BountyOrder.runtime(x,OriginalAmmo.stripRuntime))};
const sha=s=>crypto.createHash('sha256').update(s).digest('hex'),game=path.resolve(arg('game')||path.join(root,'game'));
const runtime=U.linkedRuntime(fs.readFileSync(path.join(game,'moba_single.html'),'utf8')),file=path.join(game,'assets',runtime),raw=fs.readFileSync(file,'utf8');
const source=fs.readFileSync(path.join(root,'art-source/ammo-hud1951/client.js'),'utf8'),ewModel=fs.readFileSync(path.join(root,'art-source/ew195-ui/model.js'),'utf8');
const inputNames=['moba_single.html','assets-manifest.json','lan-core.cjs','lan-config.json','lan-server.cjs','assets/'+runtime];
const inputs=()=>Object.fromEntries(inputNames.map(name=>[name,sha(fs.readFileSync(path.join(game,name)))])),before=inputs(),checks=[];
if(arg('expected-sha'))assert.equal(sha(raw),arg('expected-sha'));
function test(name,fn){fn();checks.push({name,passed:true});console.log('PASS '+name);}
function between(start,end){const a=U.uniqueIndex(raw,start),b=raw.indexOf(end,a+start.length);assert(b>a,'Native end anchor '+end);return raw.slice(a,b);}
const originalDraw=between('function drawSkillRows10(rows,left,y,width,height)','if(window.__NATIVE10)');
const originalHealth=between('function drawHealthBarBody13(wx,wy,wz,level,cur,max,color,name,alive,manaCur,manaMax,shield,ammoCur,ammoMaxCap,status,skillRows)','function drawSkillBar()');
const bagpipeWrappers=between('const duoDrawRows149y=drawSkillRows10;','const duoAttackVisual149y=');
function ew(id='p'){return{id,hero:'wisdel',alive:true,skillLv:[1,1,1],ew195:{life:1,counter:3,counterRemaining:4,reserveQuarters:1,Ractive:false,Rammo:0,Rremaining:0,q:{charges:2,maxCharges:2,rechargeRemaining:0},shadows:[{hp:20,remaining:8,ownerLife:1}]}};}
function sandbox(key,rows=[]){
  const log=[],delegated=[],state={rows,fallback:[],originalCalls:[]};let shape=null;const stack=[];
  const canvas={fillStyle:'',strokeStyle:'',save(){stack.push({fillStyle:this.fillStyle,strokeStyle:this.strokeStyle});},restore(){Object.assign(this,stack.pop());},fillRect(x,y,w,h){log.push({type:'rect',color:this.fillStyle,x,y,w,h});},strokeText(text,x,y){log.push({type:'strokeText',text,x,y});},fillText(text,x,y){log.push({type:'text',color:this.fillStyle,text,x,y});},fill(){if(shape)log.push({type:'round',color:this.fillStyle,...shape});},stroke(){},beginPath(){},moveTo(){},lineTo(){}};
  const me={id:'p',hero:key,alive:true},ctx={window:{__PLAYERHUD194:{overhead(other){delegated.push(other);return state.fallback;},state:()=>({original:true})},__NATIVE10:{bars:{existing:'preserved'}}},LAN:{active:true,id:'p',me},hero:{key},uctx:canvas,
    worldToScreen:()=>({x:100,y:100}),pxPerWorld:()=>10,roundRect(x,y,w,h){shape={x,y,w,h};},UI_PERFORMANCE173:{enabled:false},uiBarOutside173:()=>false,
    skillRows10(unit){state.originalCalls.push(unit);return state.rows;}
  };
  vm.createContext(ctx);vm.runInContext(ewModel,ctx);ctx.window.__EW195_UI={model:vm.runInContext('createEW195UIModel195()',ctx)};
  vm.runInContext(originalDraw+'\n'+originalHealth+'\n'+bagpipeWrappers,ctx,{filename:'actual-installed-native-health-renderer.js'});
  const legacyHealth=ctx.drawHealthBarBody13,legacyDraw=ctx.drawSkillRows10;
  vm.runInContext(source,ctx,{filename:'art-source/ammo-hud1951/client.js'});
  return{ctx,state,log,delegated,legacyHealth,legacyDraw,api:ctx.window.__AMMO_HUD1951,health(rows){return ctx.drawHealthBarBody13(0,0,0,18,100,100,'#46c05a','hero',true,50,100,0,0,0,null,rows);}};
}
const trueMagazines=[['wisdel','R'],['typhon','R'],['exusiai','Q'],['exusiai','R'],['schwarz','R'],['ceobe','E'],['bagpipe','弹药']];
test('All six ammunition heroes and seven skill/common magazine rows are routed; other slots stay native',()=>{
  for(const[key,label]of trueMagazines){const row={kind:'ammo',label,value:3,max:6},s=sandbox(key,[row]),beforeRow=JSON.stringify(row),out=s.ctx.skillRows10(s.ctx.LAN.me);assert.equal(out.length,1);assert.equal(out[0].ammoHUD1951,true,key+' '+label);assert.equal(out[0].above149y,false);assert.equal(JSON.stringify(row),beforeRow);assert.notEqual(out[0],row);}
  const unaffected=[['wisdel','Q'],['ceobe','剥壳'],['mudrock','石盾'],['mudrock','碎岩'],['chen','剑意'],['wang','黑棋'],['wang','白棋'],['mlynar','蓄势'],['mon3tr','熔毁印记'],['mon3tr','跃迁'],['ines','影哨'],['saria','急救'],['dusk','工笔'],['gladiia','Q'],['swire2','金币'],['jian','E'],['theresis','Q']];
  for(const[key,label]of unaffected){const row={kind:'ammo',label,value:1,max:3,above149y:label==='金币'},s=sandbox(key,[row]);assert.equal(s.ctx.skillRows10(s.ctx.LAN.me)[0],row,key+' '+label+' must retain the same object');}
});
test('EW quarter reserves preserve fractional display and fractional segment fill',()=>{
  for(const q of[0,1,2,3,4,23,24]){const s=sandbox('wisdel'),u=ew();u.ew195.reserveQuarters=q;s.state.rows=s.ctx.window.__EW195_UI.model.rows(u);const original=s.state.rows.find(r=>r.label==='备弹'),row=s.ctx.skillRows10(u).find(r=>r.ammoHUD1951);assert.equal(row.value,q/4);assert.equal(row.max,6);assert.equal(row.ammoText1951,String(q/4)+'/6');assert.equal(original.value,q);assert.equal(original.max,24);s.ctx.drawSkillRows10([row],0,20,60,4);assert(s.log.some(e=>e.type==='text'&&e.text==='备弹 '+q/4+'/6'));const filled=s.log.filter(e=>e.type==='rect'&&e.color==='#f8ce43');assert.equal(filled.length,Math.ceil(q/4));if(q%4)assert.equal(filled.at(-1).w,8*(q%4)/4,'Last segment represents a fraction of one round');}
});
test('EW active R replaces reserve and does not route Q charges, counter, or shadow duration',()=>{
  const s=sandbox('wisdel'),u=ew();u.ew195.Ractive=true;u.ew195.Rammo=3;u.ew195.Rremaining=8;s.state.rows=s.ctx.window.__EW195_UI.model.rows(u);const rows=s.ctx.skillRows10(u);assert.equal(rows.filter(r=>r.ammoHUD1951).length,1);assert.equal(rows.find(r=>r.ammoHUD1951).label,'R');for(const r of s.state.rows.filter(r=>r.label!=='R'))assert(rows.includes(r));assert(!rows.some(r=>r.label==='备弹'));
});
test('Repeated routing preserves already converted quarter reserves by reference',()=>{
  const s=sandbox('wisdel'),row=s.ctx.window.__EW195_UI.model.rows(ew()).find(r=>r.label==='备弹'),first=s.api.annotate('wisdel',[row])[0],second=s.api.annotate('wisdel',[first])[0];assert.equal(second,first);assert.equal(second.value,.25);assert.equal(second.max,6);assert.equal(second.ammoText1951,'0.25/6');
});
test('Compact HUD receives only non-ammunition; its fallback rows and scalar values remain unchanged',()=>{
  const magazine={kind:'ammo',label:'E',value:10,max:20},duration={kind:'duration',label:'E',value:5.7,max:8},passive={kind:'ammo',label:'剥壳',value:2,max:10},s=sandbox('ceobe',[duration,magazine,passive]);
  const rows=s.ctx.skillRows10(s.ctx.LAN.me),over=s.ctx.window.__PLAYERHUD194.overhead(rows);assert.equal(over.length,1);assert.equal(over[0],rows[1]);assert.deepEqual(Array.from(s.delegated[0]),[duration,passive]);assert.equal(s.delegated[0][0],duration);assert.equal(s.delegated[0][1],passive);
  s.state.fallback=[duration,passive];const fallback=s.ctx.window.__PLAYERHUD194.overhead(rows);assert.equal(fallback[0],rows[1]);assert.equal(fallback[1],duration);assert.equal(fallback[2],passive);assert.equal(duration.value,5.7);assert.equal(passive.value,2);assert.equal(s.ctx.window.__PLAYERHUD194.state().original,true);
});
test('Bagpipe magazine is drawn once below actual native blue mana bar without mutating above149y input',()=>{
  const row={kind:'ammo',label:'弹药',value:3,max:6,above149y:true},s=sandbox('bagpipe',[row]),routed=s.ctx.skillRows10(s.ctx.LAN.me);s.health(routed);const mana=s.log.find(e=>e.type==='round'&&e.color==='#3d7ae0'),ammo=s.log.find(e=>e.type==='rect'&&e.color==='#f8ce43');assert(mana&&ammo);assert.equal(ammo.y,mana.y+mana.h+3);assert.equal(s.log.filter(e=>e.type==='text'&&e.text==='弹药 3/6').length,1);assert.equal(row.above149y,true);assert.equal(routed[0].above149y,false);
});
test('Multiple real magazines precede duration below mana while unrelated renderer output is retained',()=>{
  const q={kind:'ammo',label:'Q',value:3,max:6},r={kind:'ammo',label:'R',value:8,max:15},duration={kind:'duration',label:'R',value:7,max:20},s=sandbox('exusiai',[duration,q,r]);s.health(s.ctx.skillRows10(s.ctx.LAN.me));const texts=s.log.filter(e=>e.type==='text'&&/^[QR] /.test(e.text));assert.deepEqual(texts.map(e=>e.text),['Q 3/6','R 8/15','R 7s']);assert(texts[0].y<texts[1].y&&texts[1].y<texts[2].y);
  const legacy=sandbox('mudrock',[{kind:'ammo',label:'石盾',value:2,max:3},{kind:'duration',label:'蓄势',value:1.5,max:2}]);const args=[0,0,0,18,100,100,'#46c05a','hero',true,50,100,0,0,0,null,legacy.state.rows];legacy.legacyHealth(...args);const beforeLog=JSON.stringify(legacy.log);legacy.log.length=0;legacy.health(legacy.ctx.skillRows10(legacy.ctx.LAN.me));assert.equal(JSON.stringify(legacy.log),beforeLog,'Non-ammo drawing must remain identical');
});
test('Remote EW restores ammunition only from the explicit public snapshot, never from local resources',()=>{
  const s=sandbox('ceobe'),remote=ew('remote'),remoteBefore=JSON.stringify(remote);const rows=s.ctx.skillRows10(remote);assert.equal(rows.length,1);assert.equal(rows[0].label,'备弹');assert.equal(rows[0].ammoText1951,'0.25/6');assert.equal(JSON.stringify(remote),remoteBefore);assert.equal(s.state.originalCalls.at(-1),remote);assert.equal(s.ctx.window.__NATIVE10.bars.existing,'preserved');assert.equal(s.ctx.window.__NATIVE10.bars.remote(remote)[0].ammoText1951,'0.25/6');assert.equal(s.ctx.skillRows10({...remote,alive:false}).length,0);assert.equal(s.ctx.skillRows10({id:'remote',hero:'wisdel',alive:true}).length,0);assert.equal(s.ctx.skillRows10().length,0,'No target snapshot means no inferred remote ammunition');
});
test('Module installation is reversible and idempotent without changing any original runtime bytes',()=>{
  const base=P.stripRuntime(raw),once=P.patchRuntime(base),twice=P.patchRuntime(once);assert.equal(sha(twice),sha(once));assert.equal(sha(P.stripRuntime(once)),sha(base));assert.equal(P.assets().length,0);if(process.argv.includes('--installed'))assert.equal(sha(once),sha(raw),'Installed runtime must contain the exact author');
});
assert.deepEqual(inputs(),before,'Read-only regression must not modify game inputs');
const report={kind:'ammo-hud1951',passed:true,installed:process.argv.includes('--installed'),runtimeSHA256:sha(raw),sourceSHA256:sha(source),nativeHealthSHA256:sha(originalHealth),nativeRowsSHA256:sha(originalDraw),sourceUnchanged:true,before,after:inputs(),checks};
if(arg('out')){const out=path.resolve(arg('out'));fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(report,null,2)+'\n',{flag:'wx'});}
console.log(JSON.stringify({passed:true,checks:checks.length,installed:report.installed,runtimeSHA256:report.runtimeSHA256}));
