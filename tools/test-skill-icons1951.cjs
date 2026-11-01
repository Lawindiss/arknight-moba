'use strict';
// Exercise real HUD authors across independently throttled native PC/phone updates.
// The native PC HUD replaces className every 90 ms; checking only paint(true)
// cannot detect missing classes during the frames between decorator updates.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const assert=require('node:assert/strict'),crypto=require('node:crypto');
const {execFileSync}=require('node:child_process');
const root=path.resolve(__dirname,'..');
const arg=k=>process.argv.find(v=>v.startsWith('--'+k+'='))?.slice(k.length+3);
const sourceRef=arg('source-ref'),sourceFiles=['ew195-ui/model.js','ew195-ui/client.js','logos195-ui/model.js','logos195-ui/client.js'];
const sources=sourceFiles.map(file=>{
  const name='art-source/'+file;
  return {name,text:sourceRef?execFileSync('git',['show',sourceRef+':'+name],{cwd:root,encoding:'utf8'}):fs.readFileSync(path.join(root,name),'utf8')};
});
const sourceHashes=Object.fromEntries(sources.map(s=>[s.name,crypto.createHash('sha256').update(s.text).digest('hex')]));
const checks=[];
function test(name,fn){fn();checks.push({name,passed:true});console.log('PASS '+name);}

function element(className=''){
  let classes=new Set(className.split(/\s+/).filter(Boolean));
  const attrs=new Map(),el={hidden:false,disabled:false,dataset:{},title:'',textContent:'',children:[],isConnected:true,parentNode:null,
    get className(){return [...classes].join(' ');},set className(v){classes=new Set(String(v).split(/\s+/).filter(Boolean));},
    get lastElementChild(){return this.children.at(-1);},
    classList:{add(...values){values.forEach(v=>classes.add(v));},remove(...values){values.forEach(v=>classes.delete(v));},contains:v=>classes.has(v),toggle(v,on){if(on===undefined)on=!classes.has(v);on?classes.add(v):classes.delete(v);return on;}},
    setAttribute(k,v){attrs.set(k,String(v));},getAttribute(k){return attrs.get(k)??null;},removeAttribute(k){attrs.delete(k);},
    append(...nodes){for(const node of nodes){node.parentNode=this;this.children.push(node);}},
    insertBefore(node,before){node.parentNode=this;const i=this.children.indexOf(before);i<0?this.children.push(node):this.children.splice(i,0,node);},
    remove(){if(this.parentNode){const a=this.parentNode.children;a.splice(a.indexOf(this),1);}this.isConnected=false;},
    replaceChildren(...nodes){this.children=[];this.append(...nodes);},querySelector(selector){return this.parts?.[selector]??null;}
  };return el;
}
function sample(hero){
  const u={id:'p',hero,alive:true,skillLv:[1,1,1]};
  if(hero==='wisdel')u.ew195={life:1,counter:0,counterRemaining:0,reserveQuarters:0,Eactive:true,Eremaining:8,Ractive:false,Rremaining:0,Rammo:0,skillCd:[0,12,0],q:{canCast:false,reason:'shadow-limit',charges:2,maxCharges:2,rechargeRemaining:0},e:{canCast:false,canCancel:false,reason:'active'},r:{canCast:false,reason:'ammo'},shadows:[]};
  else u.logos195={life:1,credits:1,progress:0,evolved:[false,false,true],canEvolve:[true,true,false],Qactive:false,Qremaining:0,Eactive:true,Eremaining:5,Ractive:false,Rremaining:0,skillCd:[0,13,10],gates:[{canCast:false,reason:'mana'},{canCast:true,canCancel:true},{canCast:false,reason:'mutual-exclusion'}]};
  return u;
}
function sandbox(hero,{mobile=false}={}){
  const state={time:0,pcStamp:-Infinity,phoneStamp:-Infinity,detailReads:0,commands:[],nativeLearn:false};
  const slots=Array.from({length:3},()=>({btn:element('skillAction'),state:element(),cd:element(),learn:element('skillLearn')}));
  const phones=Array.from({length:3},()=>{const e=element('mobileSkill149o');e.parts={'.mobileCd149o':element(),'.mobileState149o':element()};return e;});
  const phoneLearn=Array.from({length:3},()=>element('mobileLearn149o')),menu=element();
  const metadata=Object.fromEntries(['wisdel','logos','chen'].map(h=>[h,{skills:['Q','E','R'].map(name=>({name,desc:'Actual '+name}))}]));
  const ctx={window:{__PLAYERHUD194:{overhead:r=>r},__NATIVE10:{bars:{}},__EXPANSION:{config:()=>({heroes:metadata})}},
    document:{documentElement:element(),getElementById(id){if(id==='mobileMore149o'){state.detailReads++;return mobile?menu:null;}if(/^mobileSkill[012]$/.test(id))return phones[Number(id.at(-1))];if(/^mobileLearn[012]$/.test(id))return phoneLearn[Number(id.at(-1))];return null;},querySelectorAll:()=>[],createElement:()=>element()},
    performance:{now:()=>state.time},LAN:{active:true,id:'p',me:sample(hero),lastRx:0,room:{phase:'playing'}},hero:{key:hero},MOBILE149O:{enabled:mobile},tacticalUI:{slots},tacticalTip:-1,
    tacticalText(e,t){if(e.textContent!==String(t))e.textContent=String(t);},HEROES:metadata,SKILL_VFX_DATA:metadata,
    tacticalCharges:()=>-1,tacticalCooldown:()=>0,tacticalStatus:()=>'',tacticalRecast:()=>false,tacticalTooltip(){},combatClear(){},skillRows10:()=>[],
    canLearn:()=>state.nativeLearn,skillTryLearn21(i){state.commands.push({type:'learn',i});return true;},skillKey14(){},beginAim(){},stopAim(){},commitSkill(){},tacticalNotice(){},
    lanCmd(command){state.commands.push({...command});return true;},local23:{},consoleOpen:false,gameResult:null,charX:0,charZ:0,
    tacticalHudUpdate(force){
      if(!force&&state.time-state.pcStamp<90)return;state.pcStamp=state.time;
      for(let i=0;i<3;i++){const s=slots[i];s.btn.className='skillAction'+(i===0?' aim':'');s.learn.hidden=!state.nativeLearn;s.state.textContent='native';}
    },
    mobileHud149o(){
      if(state.time-state.phoneStamp<100)return;state.phoneStamp=state.time;
      for(let i=0;i<3;i++){phones[i].parts['.mobileState149o'].textContent='native';phoneLearn[i].hidden=!state.nativeLearn;}
    }
  };
  vm.createContext(ctx);for(const source of sources)vm.runInContext(source.text,ctx,{filename:source.name});
  return {ctx,state,slots,phones,phoneLearn,menu,step(time){state.time=time;ctx.tacticalHudUpdate();ctx.mobileHud149o();}};
}
function expected(hero){return hero==='wisdel'?
  [{disabled:true,active:false},{disabled:true,active:true},{disabled:true,active:false}]:
  [{disabled:true,active:false,evolved:false},{disabled:false,active:true,evolved:false},{disabled:true,active:false,evolved:true}];}
function assertButtons(s,hero,label){
  const prefix=hero==='wisdel'?'ew195':'logos195';
  for(const [i,want]of expected(hero).entries())for(const [kind,b]of [['pc',s.slots[i].btn],['phone',s.phones[i]]]){
    const where=label+' '+kind+' '+i;
    assert.equal(b.classList.contains(prefix+'Disabled'),want.disabled,where+' disabled appearance');
    assert.equal(b.classList.contains(prefix+'Active'),want.active,where+' active appearance');
    assert.equal(b.disabled,want.disabled,where+' native disabled');
    assert.equal(b.getAttribute('aria-disabled'),String(want.disabled),where+' accessible disabled');
    if(kind==='pc')assert.equal(b.classList.contains('active'),want.active,where+' native active appearance');
    if(hero==='logos')assert.equal(b.classList.contains(prefix+'Evolved'),want.evolved,where+' evolved badge');
  }
  assert(s.slots[0].btn.classList.contains('aim'),label+' keeps unrelated native aim class');
}

for(const hero of ['wisdel','logos'])for(const hz of [60,120,144])test(hero+' authoritative icon classes remain stable at '+hz+' Hz',()=>{
  const s=sandbox(hero),before=JSON.stringify(s.ctx.LAN.me);
  for(let frame=0;frame<hz*2;frame++){s.step(frame*1000/hz);assertButtons(s,hero,'frame '+frame);}
  assert.equal(JSON.stringify(s.ctx.LAN.me),before,'HUD must not advance authoritative state');
  assert.equal(s.state.commands.length,0,'Continuous painting must never cast or evolve');
});
test('Logos native yellow upgrade wins, then blue evolution returns without a frame delay',()=>{
  const s=sandbox('logos');s.step(0);
  const buttons=[s.slots[0].learn,s.phoneLearn[0]];
  for(const b of buttons){assert.equal(b.hidden,false);assert(b.classList.contains('logosEvolve195'));}
  s.state.nativeLearn=true;s.step(1);
  for(const b of buttons){assert.equal(b.hidden,false);assert(!b.classList.contains('logosEvolve195'));assert.equal(b.dataset.logos195Action,'upgrade');}
  s.ctx.skillTryLearn21(0);assert.deepEqual(s.state.commands,[{type:'learn',i:0}]);
  s.state.commands=[];s.state.nativeLearn=false;s.step(2);
  for(const b of buttons){assert.equal(b.hidden,false);assert(b.classList.contains('logosEvolve195'));}
  s.ctx.skillTryLearn21(0);assert.deepEqual(s.state.commands,[{type:'evolveLogos195',i:0}]);
});
for(const hero of ['wisdel','logos'])test(hero+' owns no stale disabled classes after death or hero change',()=>{
  const s=sandbox(hero),prefix=hero==='wisdel'?'ew195':'logos195';s.step(0);s.ctx.LAN.me.alive=false;s.step(1);
  for(const b of [...s.slots.map(v=>v.btn),...s.phones]){assert(!b.classList.contains(prefix+'Disabled'));assert(!b.classList.contains(prefix+'Active'));assert.equal(b.disabled,false);assert.equal(b.getAttribute('aria-disabled'),null);}
  s.ctx.LAN.me=sample(hero);s.step(2);assertButtons(s,hero,'revived');
  s.ctx.hero.key='chen';s.ctx.LAN.me={id:'p',hero:'chen',alive:true,skillLv:[1,1,1]};s.ctx.tacticalHudUpdate(true);s.ctx.mobileHud149o();
  for(const b of [...s.slots.map(v=>v.btn),...s.phones])assert(!b.classList.contains(prefix+'Disabled'));
  assert(!s.ctx.document.documentElement.classList.contains(prefix==='ew195'?'ew195UIActive':'logos195UIActive'));
  if(hero==='logos')for(const b of [...s.slots.map(v=>v.learn),...s.phoneLearn]){assert(!b.classList.contains('logosEvolve195'));assert.equal(b.dataset.logos195Action,undefined);}
});
for(const hero of ['wisdel','logos'])test(hero+' mobile details stay bounded while icons update immediately',()=>{
  const s=sandbox(hero,{mobile:true});
  for(let frame=0;frame<288;frame++){
    const u=s.ctx.LAN.me;if(hero==='wisdel')u.ew195.Eremaining=8-frame/144;else u.logos195.Eremaining=5-frame/144;
    s.step(frame*1000/144);assertButtons(s,hero,'mobile frame '+frame);
  }
  assert(s.state.detailReads>=10&&s.state.detailReads<=26,'2 seconds of 144 Hz rendering must refresh details at most 26 times');
  assert.equal(s.menu.children.length,1,'Use one persistent details container');
  assert.equal(s.menu.children[0].hidden,false);
  const count=s.state.detailReads;s.ctx.tacticalHudUpdate(true);assert.equal(s.state.detailReads,count+1,'Forced state refresh updates detail text');
  s.ctx.combatClear();assert.equal(s.menu.children[0].hidden,true,'Match teardown hides details');
});
const report={kind:'skill-icon-cadence1951',passed:true,sourceRef:sourceRef||'working-tree',sourceHashes,checks};
if(arg('out')){const out=path.resolve(arg('out'));fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(report,null,2)+'\n',{flag:'wx'});}
console.log(JSON.stringify({passed:true,checks:checks.length,sourceRef:report.sourceRef}));
