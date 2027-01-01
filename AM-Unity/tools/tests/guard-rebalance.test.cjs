let c=require('../../game/lan-config.json');let {Match}=require('../../game/lan-core.cjs');function pair(hero='skadi',enemy='chen',extras=[]){let m=new Match(c,[{id:'local',hero,team:'A'},{id:'target',hero:enemy,team:'E'},...extras],{fillAI:false});let [p,u]=m.players; m.t=60; Object.assign(p,{skillLv:[5,5,3],x:0,z:0});Object.assign(u,{x:5,z:0});m.stats(p);m.stats(u);return {m,p,u}};function tick(m,d){for(let i=0;i<Math.round(d*20);i++)m.tick(.05)};
const {strict:A}=require('assert');let count=0;
const eq=(actual,expected,eps=1e-6)=>{A(Math.abs(actual-expected)<eps,actual+' expected '+expected);count++};
const check=b=>{A(b);count++};
const rand=Math.random;Math.random=()=>.999;
try{
{
 let {m,p,u}=pair();eq(p.range,8);eq(p.maxHp,1220);eq(p.ad,84);eq(p.as,.75);p.level=18;m.stats(p);eq(p.ad,155.4);eq(p.maxHp,2835);eq(p.as,1.107);
}
{
 let {m,p,u}=pair();let ms=p.speed;
 check(m.skill(p,0,p));eq(p.range,10.5);eq(p.speed,ms*1.6);eq(p.skillCd[0],0);eq(p.mp,280);
 m.control23(p,'stun',2,u);eq(p.stun,0);
 check(m.attack(p,u));tick(m,.3);check(u.stun>0&&u.slow>0&&u.slowPct23===.4&&p.x>0);eq(p.range,8);tick(m,.4);eq(p.skillCd[0],8.95,.06);
}
{
 let {m,p,u}=pair();p.hp=300;
 for(let i=1;i<=3;i++){p.x=0;p.z=0;p.cd=.8;check(m.skill(p,1,u));eq(u.skadiBreak.layers,i);eq(p.cd,0);eq(p.x,i===3?4.5:3.2);eq(p.skillCd[1],i===3?8:0);if(i===1)eq(p.hp,346);if(i<3)tick(m,.25);}
 eq(u.air149y.duration,.5);eq(m.equipmentResist160(p,u,false),u.armor*.85);tick(m,3.6);eq(m.equipmentResist160(p,u,false),u.armor);
}
{
 let {m,p,u}=pair();p.hp=610;check(m.skill(p,2,{x:5,z:0}));eq(p.mp,220);eq(p.skillCd[2],0);let snap=m.snapshot('A').units.find(r=>r.id===p.id).skadi210;eq(snap.landingX,5);eq(snap.channelRemaining,.55);
 tick(m,.55);eq(p.x,5);eq(p.maxHp,1647);eq(p.hp,823.5);eq(p.ad,139);eq(p.range,9.5);check(u.hp<u.maxHp&&u.slow>0);
 const end=p.skadiState210.tide.end;p.skillCd[0]=5;u.hp=1;m.damage(p,u,100,false,false,1);eq(p.skillCd[0],0);eq(p.hp,823.5*1.08);
 eq(p.skadiState210.tide.end,end+2);m.skadiDeath210(u,p);m.skadiDeath210(u,p);eq(p.skadiState210.tide.end,end+4);
 let f=p.hp/p.maxHp;tick(m,12.05);eq(p.range,8);eq(p.maxHp,1220);eq(p.hp/p.maxHp,f);eq(p.skillCd[2],59.95,.06);
}
{
 let {m,p,u}=pair('skadi','chen',[{team:'E',id:'second',hero:'zuole'}]);Object.assign(m.players[2],{x:4,z:2});p.hp=610;tick(m,1);eq(p.hp,619.15);
 check(m.skill(p,0,p));check(m.attack(p,u));tick(m,.35);eq(u.stun,0);
}
{
 let {m,p,u}=pair('zuole');check(m.skill(p,1,p));eq(p.shield,427);eq(p.ad,78*1.65);eq(p.buffs.zuole1.t,6);eq(p.hp,610);p.hp=500;check(m.skill(p,0,p));check(m.attack(p,u));tick(m,.35);eq(p.hp,557.6);
}
{
 let {m,p,u}=pair('zuole','chen',[{team:'E',id:'second',hero:'ascln'}]);Object.assign(m.players[2],{x:-4,z:0});check(m.skill(p,2,u));eq(p.skillCd[2],40);eq(p.buffs.guard.rate,.2);tick(m,1.1);let hits=m.events.filter(e=>e.type==='hit'&&e.from===p.id);eq(hits.filter(e=>e.to===u.id).length,7);eq(hits.filter(e=>e.to==='second').length,7);
}
{
 let {m,p,u}=pair('ascln');const speed=p.speed;check(m.skill(p,0,p));eq(p.skillCd[0],5.5);m.stats(p);eq(p.speed,speed*1.25);check(m.skill(p,1,u));eq(u.stun,.65);eq(p.buffs.ascln1.t,5);check(m.skill(p,2,p));eq(p.skillCd[2],45);eq(p.buffs.guard.rate,.1);eq(p.buffs.ascln2.t,6);
}
{
 let {m,p,u}=pair('ascln');check(m.attack(p,u));tick(m,.3);eq(u.slowPct23,.06);tick(m,6);eq(m.events.filter(e=>e.type==='hit'&&e.from===p.id).length,7);check(!u.ascDot154.local);
}
{
 let {m,p,u}=pair('mlynar');p.hp=500;check(m.skill(p,2,u));m.stats(p);eq(p.ad,87*2.4);eq(p.buffs.mlynar2.t,9);check(m.skill(p,1,u));check(m.attack(p,u));tick(m,.35);eq(p.hp,604.4);
 p.skillCd[0]=4;p.skillCd[1]=5;u.hp=1;m.damage(p,u,100,false,false,2);eq(p.skillCd[0],0);eq(p.skillCd[1],5);eq(p.buffs.mlynar2.duration,10);tick(m,9.8);eq(p.skillCd[2],54.85,.06);
}
{
 let {m,p,u}=pair('ascln');p.hp=500;m.skill(p,2,p);Math.random=()=>0;m.damage(u,p,100,false,false,3);check(p.hp<500);let before=p.hp;m.damage(u,p,100,false,false,1);eq(p.hp,before+43.2);m.damage(u,p,100,false,false,1);check(p.hp<before+43.2);
}
console.log('PASS',count,'checks');
}finally{Math.random=rand;}
