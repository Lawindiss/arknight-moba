'use strict';
const SPEC=require('../art-source/viviana196/spec.json');
const {installViviana196}=require('../art-source/viviana196/core.js');
const list=xs=>xs.join('/');
const TEXT={
 passive:`散华：普攻实际命中敌方干员时，获得${SPEC.passive.shieldRatio*100}%最大生命护盾${SPEC.passive.duration}秒；等级1/5/9/13/17时冷却${list(SPEC.passive.cooldowns)}秒。每次完整普攻最多触发一次，命中兵线、野怪或建筑不触发。`,
 q:`普攻命中非建筑敌人积1层充能，最多3层，6秒未命中消失，学会Q后启用。朝前方半径8、120°消耗全部充能，连续斩击1+充能层数次，每次造成${list(SPEC.q.damage)}+7%法强法术伤害，最后一斩造成${list(SPEC.q.finalDamage)}+35%法强法术伤害；消耗3层时末斩眩晕0.5秒。每次斩击间隔0.12秒，末斩再间隔0.18秒。冷却${list(SPEC.q.cd)}秒，法力40。`,
 e:`朝瞄准方向后跳5距离，遇墙停止。随后3秒普攻变为半径10、120°的二连横扫；两段合计造成一次正常普攻物理伤害，合计额外造成${list(SPEC.e.magicTotal)}+50%法强法术伤害。一次二连击只积一次Q充能、一次燃烛施明层数，基础吸血和攻击特效不会因两段翻倍。冷却${list(SPEC.e.cd)}秒，法力55。`,
 r:`燃烛施明：学会R后，普攻或Q命中非建筑敌人获得2%百分比法术穿透与3%双抗，最多3层，持续${list(SPEC.r.stackDuration)}秒；一次完整普攻只加1层，Q每目标每次施放最多1层。主动锁定22范围内可见敌方干员，引导1至3秒，期间目标减速20%，自己可移动。释放时向目标当前位置发射可被敌方干员阻挡、穿过小兵的光弹，爆炸半径随蓄力由4增至7，造成${list(SPEC.r.damage)}+80%法强法术伤害。实际命中干员后闪到最近命中者近侧合法位置，获得${list(SPEC.r.enlightenedDuration)}秒明灭：攻速+40%，燃烛施明效果翻倍，伤害使目标法抗降低15%持续2秒且不叠加，并重置散华冷却。目标死亡/失去视野、受控或主动取消返还50法力并进入5秒冷却，自身阵亡不返还。Q/E/主动普攻取消引导，移动不取消。冷却${list(SPEC.r.cd)}秒，法力100。`
};
const HERO={key:'viviana',name:'薇薇安娜',title:'烛骑士',role:'战士|法师',range:SPEC.base.range,implemented:true,disabled:false,base:{level:1,...structuredClone(SPEC.base)},mechanics196:structuredClone(SPEC),
 recommendedBuild149m:['arena_3020','arena_3115','arena_4633','arena_3152','arena_3157','arena_3089'],
 startingItems196:{lane:['arena_1056','arena_2003'],jungle:['arena_1101','arena_2003']},
 talents:[{id:'viviana_sanhua196',name:SPEC.passive.name,innate:true,on:true,desc:TEXT.passive},{id:'viviana_burning196',name:SPEC.r.passiveName,innate:true,on:true,desc:'学会R后，普攻或Q命中积累燃烛施明，最多3层；明灭期间每层加成翻倍。'}],
 skills:[
  {key:'KeyQ',label:'Q',name:SPEC.q.name,anim:'Attack',cd:SPEC.q.cd[0],mana:SPEC.q.mana,range:SPEC.q.radius,radius:SPEC.q.radius,angle:SPEC.q.angle,shape:'cone',kind:'vivianaQ196',color:'#e0b87b',desc:TEXT.q,aggro170:'direction'},
  {key:'KeyE',label:'E',name:SPEC.e.name,anim:'Skill_2',cd:SPEC.e.cd[0],mana:SPEC.e.mana,range:SPEC.e.distance,shape:'line',kind:'vivianaE196',color:'#e9ce9d',desc:TEXT.e,aggro170:'basicBuff'},
  {key:'KeyR',label:'R',name:SPEC.r.name,anim:'Skill_3',cd:SPEC.r.cd[0],mana:SPEC.r.mana,range:SPEC.r.range,radius:SPEC.r.maximumRadius,shape:'circle',kind:'vivianaR196',color:'#f1d3a5',desc:TEXT.r,aggro170:'targetedChannel'}
 ],desc:[TEXT.passive,TEXT.q,TEXT.e,TEXT.r]};
module.exports={HERO,SPEC,TEXT,installViviana:installViviana196,installViviana196};
