'use strict';
// UNITY-MIG-03-R2. Exercise the real embedded projection, independent of the C# smoke.
// For level boundaries only, set a deterministic test fixture level. Combat orders
// and rank projection remain authoritative.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),vm=require('node:vm');
const assert=require('node:assert/strict');
const resources=path.resolve(__dirname,'../../unity/Assets/Resources');
const data=f=>fs.readFileSync(path.join(resources,f));
const context=vm.createContext({module:{exports:{}}});
for(const f of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt'])
  vm.runInContext(data(f).toString(),context,{filename:f});
const config=JSON.parse(data('Match/Config.bytes'));
context.ashCatalog(config);
const options={hero:'talulah',map:'sanctuary-forest-185',team:'A',summons:['flash','ignite'],training:false};
const begin=()=>{context.ashBegin(options);return vm.runInContext('battle',context)};
const self=v=>v.units.find(u=>u.id==='local');
const step=(ticks=1)=>self(JSON.parse(context.ashStep(ticks)));
const cast=(i,me)=>context.ashOrder({type:'skill',i,slot:i,p:{x:me.x+4,z:me.z+4}});
const learn=i=>context.ashOrder({type:'learn',i});
const log={};
const digest=b=>crypto.createHash('sha256').update(b).digest('hex');
const baseline=['7c91df9875c7e70efa0c16db577c5e132c60899968b1bd3b15071621eb00e315',
'38837382f7022d1e47006d12d42a555c726545a53d5bd58c67e72b9ef2c4c155',
'47105fec89ff06cd649f148e0b3a88dfa5136a0021290ca3cf0989b71c8155b1',
'836791564c479d0453ac4958019e130b3c49ff4736da6d4e6ba5d102fc8d8ecc'];
log.icons=[0,1,3,2].map(i=>{
 const sha=digest(data('SkillIcons/talulah_'+i+'.png'));assert.equal(sha,baseline[i]);return {slot:i,sha};
});
let m=begin(), me=step();
assert.deepEqual(me.skillLv,[0,0,0]);assert.equal(me.points,1);assert.equal(me.talulah202.extraRank,1);
log.start={rank:me.skillLv,points:me.points,extra:me.talulah202.extraRank};
assert.equal(learn(1),'ok');assert.equal(cast(1,me),'ok');
let snap=JSON.parse(context.ashDeltaStep(1));
me=self(snap.frame);
assert(me.talulah202.wRemaining>3.7 && me.skillCd[1]>15 && me.points===0);
log.shield={remaining:me.talulah202.wRemaining,cooldown:me.skillCd[1]};
assert.equal(cast(1,me),'ok');
me=self(JSON.parse(context.ashDeltaStep(1)).frame);
assert.equal(me.talulah202.wRemaining,0);assert(me.skillCd[1]>15);
assert.notEqual(cast(1,me),'ok');
log.counter={remaining:me.talulah202.wRemaining,cooldown:me.skillCd[1]};
m=begin();me=step();assert.equal(learn(0),'ok');assert.equal(cast(0,me),'ok');assert(step().skillCd[0]>0);
log.q=true;
m=begin();me=step();
const ally=m.players.find(p=>p.team==='A'&&p.id!=='local');
assert(ally);assert.equal(context.ashOrder({type:'talulahExtra',target:ally.id,i:3,slot:3,p:{x:ally.x,z:ally.z,target:ally.id}}),'ok');
me=step();assert(me.talulah202.extraCooldown>0);assert.equal(me.points,1);log.guard={target:ally.id,cd:me.talulah202.extraCooldown};
m=begin();const player=m.players.find(p=>p.id==='local');
log.ranks=[];
for(let level=1;level<=18;level++){
 player.level=level;
 const view=self(JSON.parse(context.ashLocalSnapshot(m.snapshot('A'),'A')));
 log.ranks.push(view.talulah202.extraRank);
 assert.equal(view.talulah202.extraRank,1+Math.floor((level-1)/4));
}
me=step();assert.equal(learn(2),'ok');assert.equal(cast(2,me),'ok');assert(step().skillCd[2]>0);log.r=true;
console.log(JSON.stringify(log,null,2));