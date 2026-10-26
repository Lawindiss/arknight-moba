/* CONTROLS194_CLIENT_BEGIN */
(function installControlsClient194(){
 'use strict';
 const S={locked:null,touch:null,lastBrush:0,lastBanner:0,match:null,dirty:false,hero:''},id=u=>u?.net?.id||u?.id;
 function mapTitle194(){document.documentElement.classList.toggle('controls194Match',!!LAN.active);}
 const healing194=()=>LAN.active&&LAN.me?.hero==='silence2'&&LAN.me?.silence1512?.qRemaining>0;
 const visible=u=>!!(u?.alive&&isVisible(u));
 function candidates(){if(!healing194())return unitCandidates181().filter(visible);const self={id:LAN.id,net:LAN.me,x:charX,z:charZ,alive:LAN.me.alive,team:'A',type:{isHero:true,barY:8.2}};return[...LAN.views.values(),self].filter(u=>u?.alive&&u.team==='A'&&u.net?.kind==='hero'&&u.net.hp<u.net.maxHp-1e-6&&visible(u));}
 function targetAt(x,y){let best=null,score=1.35;for(const u of candidates()){const b=targetBounds181(u),d=Math.hypot((x-b.x)/b.rx,(y-b.y)/b.ry);if(d<score){score=d;best=u;}}return best;}
 const oldHover194=hoverTarget181;hoverTarget181=function(){return healing194()?targetAt((mouseNDC.x*.5+.5)*cssW,(1-(mouseNDC.y*.5+.5))*cssH):oldHover194.apply(this,arguments);};
 function attack(unit){const target=id(unit);if(!target||!visible(unit))return false;S.locked=target;TARGETING181.hover=unit;TARGETING181.lastAttack=performance.now();lanCmd({type:'attack',p:{x:unit.x,z:unit.z},target});return true;}
 const command=lanCmd;lanCmd=function(c){
  if(!MOBILE149O.enabled&&c?.type==='attack'&&c.target===undefined&&c.p&&Math.hypot(c.p.x-mouseWorld.x,c.p.z-mouseWorld.z)<.01){const u=hoverTarget181();if(u&&id(u))c={...c,target:id(u)};}
  if(['moveTo','skill','recall','heal','summon'].includes(c?.type)||c?.type==='move'&&Math.hypot(c.x,c.z)>.05)S.locked=null;
  return command.call(this,c);
 };
 const issue=issueAttack181;issueAttack181=function(now=performance.now()){if(!LAN.active)return issue.call(this,now);const hover=hoverTarget181();if(hover&&attack(hover))return hover;const p=playerPosition181(),range=attackRange181()+1,target=candidates().filter(u=>Math.hypot(u.x-p.x,u.z-p.z)<=range).sort((a,b)=>Math.hypot(a.x-mouseWorld.x,a.z-mouseWorld.z)-Math.hypot(b.x-mouseWorld.x,b.z-mouseWorld.z)||Math.hypot(a.x-p.x,a.z-p.z)-Math.hypot(b.x-p.x,b.z-p.z))[0];return target&&attack(target)?target:null;};
 if(window.__TARGETING181)window.__TARGETING181.attack=issueAttack181;
 function installMobile194(){const mobile=mobileAttack149o;mobileAttack149o=function(){
  if(!MOBILE149O.enabled||!LAN.active)return mobile.apply(this,arguments);
  if(!mobilePlayable149o())return;
  const unit=S.locked&&candidates().find(u=>id(u)===S.locked);if(unit){mobileMouse149o(unit);attack(unit);return;}
  S.locked=null;return mobile.apply(this,arguments);
 };}
 function down(e){if(!MOBILE149O.enabled||e.pointerType==='mouse'||e.button!==0||!inputGuardScope155()||e.target?.tagName!=='CANVAS'||MOBILE149O.aim)return;const u=targetAt(e.clientX,e.clientY);if(u){S.touch={pointer:e.pointerId,x:e.clientX,y:e.clientY,target:id(u)};e.preventDefault();e.stopImmediatePropagation();}}
 function up(e){const t=S.touch;if(!t||t.pointer!==e.pointerId)return;S.touch=null;if(Math.hypot(e.clientX-t.x,e.clientY-t.y)>14||!mobilePlayable149o())return;const u=candidates().find(u=>id(u)===t.target);if(u)attack(u);}
 window.addEventListener('pointerdown',down,{capture:true,passive:false});window.addEventListener('pointerup',up,{capture:true,passive:true});window.addEventListener('pointercancel',e=>{if(S.touch?.pointer===e.pointerId)S.touch=null;},{passive:true});
 const sync=lanSync;lanSync=function(snap){const r=sync.apply(this,arguments);if(S.locked&&!snap.units?.some(u=>u.id===S.locked&&u.alive&&(healing194()?u.team===LAN.me.team:u.team!==LAN.me.team)))S.locked=null;mapTitle194();updateTiming();return r;};
 const clear=combatClear;combatClear=function(){S.locked=S.touch=null;S.match=null;try{return clear.apply(this,arguments);}finally{document.documentElement.classList.remove('controls194Match');}};
 function placeBanner194(force=false){const now=performance.now();if(!force&&now-S.lastBanner<180)return;S.lastBanner=now;if(MOBILE149O.enabled)return;let top=82;for(const e of document.querySelectorAll('#tacticalTop,.tacticalTools')){const r=e.getBoundingClientRect(),style=getComputedStyle(e);if(!e.hidden&&style.display!=='none'&&style.visibility!=='hidden'&&r.width>0&&r.height>0&&r.right>innerWidth/2-130&&r.left<innerWidth/2+130)top=Math.max(top,r.bottom+6);}document.documentElement.style.setProperty('--reinforcement-top194',Math.round(top)+'px');}
 const frame=lanFrame;lanFrame=function(){mapTitle194();placeBanner194();return frame.apply(this,arguments);};window.addEventListener('resize',()=>placeBanner194(true));
 const brush=brushTick9;brushTick9=function(){const out=brush.apply(this,arguments),tag=BRUSH_VIEW9.tag;if(!tag||tag.hidden)return out;const now=performance.now(),mobile=!!MOBILE149O.enabled;
  const exposed=tag.classList.contains('exposed'),until=LAN.active?LAN.me?.brushRevealedUntil||0:BRUSH_VIEW9.exposedUntil,clock=LAN.active?LAN.snapshot?.time??gameTime:gameTime;
  tag.setAttribute('aria-label',exposed?'草丛中，已暴露位置':'草丛中，攻击会短暂暴露位置');tag.textContent=exposed?'草丛 · 暴露 '+Math.max(0,Math.ceil(until-clock))+'s':'草丛内';
  if(now-S.lastBrush>180||tag.dataset.mobile194!==String(mobile)){S.lastBrush=now;tag.dataset.mobile194=String(mobile);if(mobile){const slot=window.__MOBILE_STATUS193?.measure(),active=['theresisState2026','jianState193','texasState193'].some(k=>{const e=document.getElementById(k);return e&&!e.hidden&&e.getBoundingClientRect().height>0;});if(slot)Object.assign(tag.style,{left:(slot.left+slot.width/2)+'px',bottom:(slot.bottom+(active?24:0))+'px',transform:'translateX(-50%)'});}else Object.assign(tag.style,{left:'14px',bottom:'14px',transform:'none'});}
  return out;
 };
 const style=document.createElement('style');style.id='controls194Style';style.textContent='#brushState9{font:10px/16px Microsoft YaHei,sans-serif!important;padding:1px 6px!important;max-width:130px!important;white-space:nowrap;overflow:hidden;min-height:18px;box-sizing:border-box;pointer-events:none!important}#reinforcementBanner171{width:260px!important;max-width:calc(100vw - 28px)!important;min-height:0!important;max-height:30px!important;left:50%!important;right:auto!important;top:var(--reinforcement-top194,112px)!important;bottom:auto!important;transform:translateX(-50%)!important;padding:4px 8px!important;box-sizing:border-box;pointer-events:none!important;overflow:hidden!important}#reinforcementBanner171 .wavePortraits171,#reinforcementBanner171 .waveOverline171{display:none!important}#reinforcementBanner171 .waveCopy171{display:flex!important;align-items:center;gap:7px;min-width:0}#reinforcementBanner171 .waveCopy171 strong{font-size:11px!important;line-height:17px!important;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}#reinforcementBanner171 .waveRoute171{font-size:10px!important;line-height:17px!important;white-space:nowrap}#reinforcementBanner171 .waveTime171{height:2px!important}#trainingTiming194 .trainingRow176{flex-wrap:wrap}#trainingTiming194 input{width:78px}html.mobile149o #reinforcementBanner171{top:calc(var(--m-safe-top,0px) + 54px)!important;left:56%!important;width:240px!important;max-height:26px!important;padding:3px 6px!important}';document.head.appendChild(style);placeBanner194(true);
 function timingData(){return LAN.snapshot?.training176?.enabled===true?LAN.snapshot.training176.attackTiming194:null;}
 function updateTiming(){
  const host=document.querySelector('#trainingPanel176 .trainingScroll176');if(!host)return;let section=document.getElementById('trainingTiming194');
  if(!section){section=document.createElement('section');section.id='trainingTiming194';section.innerHTML='<h3>普攻前摇与保护 <small>仅本次训练 · 按干员</small></h3><div class="trainingRow176"><label>干员 <select id="timingHero194"></select></label><label>前摇 <input id="timingWindup194" type="number" min="0" max="600" step="5" value="0"> ms</label><label>末段保护 <input id="timingProtect194" type="number" min="0" max="150" step="5" value="0"> ms</label><button type="button" id="timingApply194">应用</button><button type="button" id="timingReset194">还原本干员</button></div><p class="trainingNote176" id="timingStatus194"></p><p class="trainingNote176">前摇填 0 使用原始值；保护填 0 关闭。保护期间的移动指令在出手后执行；控制、死亡与技能仍可打断。设置仅在当前训练生效，可用「撤回设置」撤销。</p>';const after=document.getElementById('trainingAttackInterval176');if(after)after.after(section);else host.appendChild(section);
   const el=k=>document.getElementById(k);el('timingHero194').onchange=()=>{S.hero=el('timingHero194').value;S.dirty=false;updateTiming();};for(const k of ['timingWindup194','timingProtect194'])el(k).addEventListener('input',()=>S.dirty=true);
   const send=op=>{const windupMs=Number(el('timingWindup194').value),protectMs=Number(el('timingProtect194').value);if(!Number.isFinite(windupMs)||windupMs<0||windupMs>600||!Number.isFinite(protectMs)||protectMs<0||protectMs>150){el('timingStatus194').textContent='请输入范围内的毫秒数。';return;}lanCmd({type:'training176',action:'attackTiming194',op,hero:el('timingHero194').value,windupMs,protectMs});S.dirty=false;};el('timingApply194').onclick=()=>send('set');el('timingReset194').onclick=()=>send('reset');
  }
  const data=timingData(),enabled=!!data&&LAN.active&&!!local23,select=document.getElementById('timingHero194');for(const e of section.querySelectorAll('input,select,button'))e.disabled=!enabled;if(!enabled)return;
  if(S.match!==local23){S.match=local23;S.hero=LAN.me?.hero||'';S.dirty=false;}
  const signature=data.catalog.map(r=>r.hero).join('|');if(select.dataset.signature!==signature){select.replaceChildren(...data.catalog.map(r=>{const e=document.createElement('option');e.value=r.hero;e.textContent=r.name;return e;}));select.dataset.signature=signature;}
  if(!data.catalog.some(r=>r.hero===S.hero))S.hero=data.catalog[0]?.hero||'';select.value=S.hero;const row=data.catalog.find(r=>r.hero===S.hero);if(!S.dirty){document.getElementById('timingWindup194').value=row.windupMs;document.getElementById('timingProtect194').value=row.protectMs;}
  document.getElementById('timingStatus194').textContent='当前：'+row.name+'，前摇 '+(row.windupMs?row.windupMs+' ms':'原始值')+'，末段保护 '+row.protectMs+' ms。攻速与伤害独立保留。';
 }
 style.textContent+='html.controls194Match #tacticalTop>.brandBlock{display:none!important}';mapTitle194();
 window.__CONTROLS194={state:()=>({locked:S.locked,touch:S.touch&&{...S.touch}}),targetAt,attack,updateTiming,installMobile:installMobile194,syncMapTitle:mapTitle194};
})();
/* CONTROLS194_CLIENT_END */
