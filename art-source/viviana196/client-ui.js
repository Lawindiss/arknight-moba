const VIVIANA_UI196=(()=>{
 const own=()=>LAN.active&&hero.key==='viviana',buttons=new Set();
 BUILDS17.viviana={style:'光影连斩 · 魔法近战',tip:'普攻积累三层光影后用Q连斩；E后跳拉开距离再回身双扫，R蓄力命中敌方干员后进场。',start:['arena_1056','arena_2003'],items:['arena_3020','arena_3115','arena_4633','arena_3152','arena_3157','arena_3089'],why:['移速与固定技艺穿透','攻速积攒光影，普攻附加技艺伤害','生命、技艺强度与持续作战','主动位移衔接进场','护甲与主动凝滞保护','后期强化源石技艺强度'],situ:['arena_3135','arena_3102','arena_3116']};
 const framing=ASSETS_VIVIANA196.portraitFraming||{eye:[94,129],face:90,w:180,h:360,deploy:[51,34,1.02]};
 PORTRAITS19.viviana={...framing,src:ASSETS_VIVIANA196.portrait};
 DRAFT_PRESENTATION149V.heroes.viviana={...(DRAFT_PRESENTATION149V.heroes.viviana||{}),portrait:ASSETS_VIVIANA196.portrait,skin:'初始外观'};
 // Source canvas coordinates are measured before rendering. Its native alpha
 // removes packed transparent RGB; no crop or synthetic mask is introduced.
 const focal=deploymentFocal179;deploymentFocal179=function(key){return key==='viviana'?framing.deploy:focal.apply(this,arguments);};
 const config=window.__EXPANSION.config;window.__EXPANSION.config=function(){const c=config.apply(this,arguments);c.heroes.viviana=JSON.parse(JSON.stringify(HEROES.viviana));c.version='1.9.6';c.build='ark-moba-release-196';return c;};
 function clean(){for(const b of buttons){b.classList.remove('vivianaActive196','vivianaCharging196');b.style.removeProperty('--viviana-charge196');b.removeAttribute('data-viviana196');b.querySelector('.vivianaCharge196')?.remove();}buttons.clear();}
 function paint(){if(!own()){if(buttons.size)clean();return;}
  for(let i=0;i<3;i++){const state=vivianaButton196(LAN.me,i);if(!state)continue;const slot=tacticalUI?.slots?.[i];for(const b of[slot?.btn,document.getElementById('mobileSkill'+i)])if(b){buttons.add(b);b.dataset.viviana196='true';b.classList.toggle('vivianaActive196',state.active);b.classList.toggle('vivianaCharging196',i===2&&!!LAN.me.viviana196.rCharge);if(b.classList.contains('skillAction'))b.classList.toggle('active',state.active);b.setAttribute('aria-label',['Q','E','R'][i]+' '+HEROES.viviana.skills[i].name+' · '+state.state);
    if(i===2){let bar=b.querySelector('.vivianaCharge196');if(!bar){bar=document.createElement('span');bar.className='vivianaCharge196';bar.setAttribute('aria-hidden','true');b.append(bar);}bar.hidden=!LAN.me.viviana196.rCharge;b.style.setProperty('--viviana-charge196',String(state.charge));}
    if(b===slot?.btn){tacticalText(slot.state,state.state);slot.cd.hidden=state.cooldown<=.05;if(!slot.cd.hidden)tacticalText(slot.cd,state.cooldown.toFixed(1));}
    else{const text=b.querySelector('.mobileState149o');if(text)tacticalText(text,state.state);}
   }
  }
 }
 const oldStatus=tacticalStatus;tacticalStatus=function(i){return own()?vivianaButton196(LAN.me,i)?.state||oldStatus.apply(this,arguments):oldStatus.apply(this,arguments);};
 const oldRecast=tacticalRecast;tacticalRecast=function(i){return own()&&i===2&&!!LAN.me?.viviana196?.rCharge||oldRecast.apply(this,arguments);};
 const oldCooldown=tacticalCooldown;tacticalCooldown=function(i){return own()?vivianaButton196(LAN.me,i)?.cooldown??oldCooldown.apply(this,arguments):oldCooldown.apply(this,arguments);};
 const oldRows=skillRows10;skillRows10=function(unit){const u=unit||(LAN.active?LAN.me:null),rows=oldRows.apply(this,arguments);if(u?.hero!=='viviana'||!u.alive||!u.viviana196)return rows;return rows.concat({kind:'ammo',label:'光影',max:3,value:Math.max(0,Math.min(3,u.viviana196.qStacks||0)),above149y:false,ammoHUD1951:true,ammoText1951:(u.viviana196.qStacks||0)+'/3',viviana196:true});};
 const hud=window.__PLAYERHUD194;window.__PLAYERHUD194=Object.freeze({...hud,overhead(rows){const ownRows=(rows||[]).filter(r=>r.viviana196);return ownRows.concat(hud.overhead((rows||[]).filter(r=>!r.viviana196))||[]);}});
 const oldHud=tacticalHudUpdate;tacticalHudUpdate=function(){const r=oldHud.apply(this,arguments);paint();return r;};
 const oldMobile=mobileHud149o;mobileHud149o=function(){const r=oldMobile.apply(this,arguments);paint();return r;};
 const oldClear=combatClear;combatClear=function(){clean();return oldClear.apply(this,arguments);};
 return Object.freeze({paint,clear:clean,state:()=>({active:own(),source:'LAN.me.viviana196',buttons:[0,1,2].map(i=>vivianaButton196(LAN.me,i)),stacksPlacement:'overhead-below-mana',portraitSource:ASSETS_VIVIANA196.portrait})});
})();
window.__VIVIANA_UI196=VIVIANA_UI196;
