const VIVIANA_INPUT196=(()=>{
 const owns=()=>LAN.active&&hero.key==='viviana',charge=()=>owns()?LAN.me?.viviana196?.rCharge:null;
 const controller=createVivianaInput196({ready:()=>owns()&&LAN.me?.alive&&!!(skillLv[2]>0)&&!gameResult&&!consoleOpen&&(!LAN.me.viviana196?.gates?.[2]||LAN.me.viviana196.gates[2].canCast),send:cmd=>{recallCancel('施法');stopAim();return lanCmd(cmd);},error:e=>console.warn('Viviana R input',e?.message||e)});
 let suppressClickUntil=0,mousePointer=null,touchTimer=null;
 const target=p=>vivianaVisibleTarget196(LAN.snapshot?.units,LAN.me,p);
 function start(p,device){const t=target(p);if(!t){tacticalNotice('22范围内没有可见的敌方干员');return false;}const ok=controller.begin({x:t.x,z:t.z},device);if(ok){atkQueued=false;MOBILE149O.attack=null;if(typeof TARGETING181!=='undefined'){TARGETING181.attackHeld=false;TARGETING181.hardLock200=null;TARGETING181.autoLock200=null;}}return ok;}
 function clear(){clearTimeout(touchTimer);touchTimer=null;mousePointer=null;controller.reset();}
 const oldKey=skillKey14;skillKey14=function(i,e){
  if(!owns()||i!==2||e.ctrlKey||e.altKey||e.metaKey||e.isComposing||!(skillLv[2]>0))return oldKey.apply(this,arguments);
  const lobby=document.getElementById('lanPanel'),load=document.getElementById('matchDeployment');
  if(e.repeat||consoleOpen||gameResult||lobby&&!lobby.hidden||load&&!load.hidden||window.__LOAD_UI?.blocking)return;
  e.preventDefault();e.stopPropagation();e.stopImmediatePropagation();if(charge()&&!controller.state()){lanCmd({type:'skill',i:2,p:{release:true}});return;}start({x:mouseWorld.x,z:mouseWorld.z},'keyboard');
 };
 window.addEventListener('keyup',e=>{if(e.code===actionKey21('skill2')&&controller.state()?.device==='keyboard'){controller.end(false);e.preventDefault();}},true);
 window.addEventListener('keydown',e=>{if(e.code==='Escape'&&owns()&&(controller.state()||charge())){if(!controller.end(true)&&charge())lanCmd({type:'skill',i:2,p:{cancel:true}});}},true);
 // New attack input cancels deliberately; an attack button held before R is
 // cleared above. Server-side auto-attack retries never manufacture a cancel.
 function explicitAttack(){if(!owns()||!charge())return;if(!controller.end(true))lanCmd({type:'skill',i:2,p:{cancel:true}});}
 window.addEventListener('keydown',e=>{if(e.code==='KeyA'&&!e.repeat&&!e.ctrlKey&&!e.altKey&&!e.metaKey&&!inputGuardEditable155(e))explicitAttack();},true);
 window.addEventListener('pointerdown',e=>{if(e.target?.closest?.('#mobileAttack149o'))explicitAttack();},true);
 const rButton=e=>{const b=tacticalUI?.slots?.[2]?.btn;return b&&(e.target===b||b.contains(e.target));};
 window.addEventListener('pointerdown',e=>{if(!owns()||MOBILE149O.enabled||e.button!==0||!rButton(e)||!(skillLv[2]>0))return;e.preventDefault();e.stopImmediatePropagation();suppressClickUntil=performance.now()+500;if(charge()){lanCmd({type:'skill',i:2,p:{release:true}});return;}if(start({x:mouseWorld.x,z:mouseWorld.z},'pointer'))mousePointer=e.pointerId;},true);
 const pointerEnd=(e,cancel)=>{if(mousePointer!==e.pointerId)return;mousePointer=null;suppressClickUntil=performance.now()+500;controller.end(cancel);};
 window.addEventListener('pointerup',e=>pointerEnd(e,false),true);window.addEventListener('pointercancel',e=>pointerEnd(e,true),true);
 window.addEventListener('click',e=>{if(owns()&&rButton(e)&&performance.now()<suppressClickUntil){e.preventDefault();e.stopImmediatePropagation();}},true);
 const aimStart=mobileAimStart149o;mobileAimStart149o=function(e,kind,i,el){
  const accepted=aimStart.apply(this,arguments);if(!accepted||!owns()||kind!=='skill'||i!==2)return accepted;
  const a=MOBILE149O.aim;a.viviana196=true;a.p=mobileDefaultPoint149o(22,true);mobileMouse149o(a.p);a.lockedPoint=null;
  clearTimeout(touchTimer);touchTimer=setTimeout(()=>{touchTimer=null;if(MOBILE149O.aim!==a||a.cancel||!mobilePlayable149o())return;const t=target(a.p);if(!t)return;
   if(charge())a.releaseExisting196=true;else if(start(a.p,'touch'))a.lockedPoint={x:t.x,z:t.z};
  },180);return accepted;
 };
 const aimRefresh=mobileAimRefresh149o;mobileAimRefresh149o=function(a){if(a?.viviana196&&a.lockedPoint){a.p={...a.lockedPoint};mobileMouse149o(a.p);if(aiming===2)updateIndicator();return;}return aimRefresh.apply(this,arguments);};
 const aimRelease=mobileAimRelease149o;mobileAimRelease149o=function(e,canceled=false){
  const a=MOBILE149O.aim;if(!a?.viviana196||a.id!==e.pointerId)return aimRelease.apply(this,arguments);
  clearTimeout(touchTimer);touchTimer=null;const cancel=canceled||a.cancel||!mobilePlayable149o();
  MOBILE149O.aim=null;MOBILE149O.root.classList.remove('aiming149o','cancel149o');const marker=document.getElementById('mobileAimPoint149o');if(marker)marker.hidden=true;stopAim();
  if(controller.state()?.device==='touch'){controller.end(cancel);return;}
  if(charge()){lanCmd({type:'skill',i:2,p:{[cancel?'cancel':'release']:true}});return;}
  if(!cancel){const t=target(a.p);if(t)commitSkill(2,{x:t.x,z:t.z});else tacticalNotice('22范围内没有可见的敌方干员');}
 };
 const mobileReset=mobileReset149o;mobileReset149o=function(){if(controller.state()?.device==='touch')controller.end(true);clearTimeout(touchTimer);touchTimer=null;return mobileReset.apply(this,arguments);};
 window.addEventListener('blur',()=>{controller.end(true);});document.addEventListener('visibilitychange',()=>{if(document.hidden)controller.end(true);});
 const oldSync=lanSync;lanSync=function(s){const r=oldSync.apply(this,arguments);controller.observe(LAN.me);return r;};
 const oldClear=combatClear;combatClear=function(){clear();return oldClear.apply(this,arguments);};
 return Object.freeze({clear,state:()=>({input:controller.state(),charge:charge(),placement:'Q stacks below overhead mana',protocol:'skill.i2.p.hold/release/cancel'})});
})();
window.__VIVIANA_INPUT196=VIVIANA_INPUT196;
