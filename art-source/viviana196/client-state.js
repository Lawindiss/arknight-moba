'use strict';
// UI projection and command ordering only. Combat timing, targeting and damage
// always come from the authoritative match; a held key is never a damage input.
function createVivianaInput196(io) {
 let epoch=0,serial=0,held=null;
 function rejected(r){return r===false||r?.accepted===false||r?.ok===false;}
 function begin(point,device='keyboard') {
  if(held||!io.ready()||!point||![point.x,point.z].every(Number.isFinite))return false;
  const h={serial:++serial,epoch,point:{x:point.x,z:point.z},device,confirmed:false,autoReleased:false};held=h;
  try{h.promise=Promise.resolve(io.send({type:'skill',i:2,p:{...h.point,hold:true}})).then(r=>{h.accepted=!rejected(r);if(!h.accepted&&held===h)held=null;return h.accepted;}).catch(e=>{if(held===h)held=null;io.error?.(e);return false;});}
  catch(e){held=null;io.error?.(e);return false;}
  return true;
 }
 function end(cancel=false) {
  const h=held;if(!h)return false;held=null;
  h.promise.then(ok=>{if(ok&&h.epoch===epoch&&!h.autoReleased)return io.send({type:'skill',i:2,p:{...h.point,[cancel?'cancel':'release']:true}});}).catch(e=>io.error?.(e));return true;
 }
 function observe(unit){if(!held)return;const c=unit?.alive&&unit?.hero==='viviana'&&unit?.viviana196?.rCharge;if(c)held.confirmed=true;else if(held.confirmed)held.autoReleased=true;}
 return Object.freeze({begin,end,observe,reset(){held=null;epoch++;},state:()=>held?{serial:held.serial,device:held.device,point:{...held.point},confirmed:held.confirmed,autoReleased:held.autoReleased}:null});
}
function vivianaButton196(unit,i) {
 if(!unit||unit.hero!=='viviana'||!unit.viviana196)return null;
 const s=unit.viviana196,c=s.rCharge,lv=unit.skillLv?.[i]||0,g=s.gates?.[i],cd=Math.max(0,Number(unit.skillCd?.[i])||0);
 const active=i===0?(s.qRemaining||0)>0:i===1?s.eRemaining>0:!!c||s.enlightenedRemaining>0;
 const reason=!unit.alive?'阵亡':!lv?'未学习':i===2&&c?c.releaseQueued?'等待最小蓄力':'蓄力 '+Math.min(3,c.elapsed||0).toFixed(1)+'/3秒':i===0&&s.qStacks?'光影 '+s.qStacks+'/3':i===1&&s.eRemaining>0?'双扫 '+s.eRemaining.toFixed(1)+'秒':i===2&&s.enlightenedRemaining>0?'明灭 '+s.enlightenedRemaining.toFixed(1)+'秒':cd>.05?'冷却中':g?.reason||'就绪';
 return{learned:lv>0,active,disabled:!unit.alive||!lv||!!(g&&!g.canCast&&!g.canRelease),state:reason,cooldown:i===2&&c?0:cd,charge:c?Math.max(0,Math.min(1,(c.elapsed||0)/3)):0};
}
function vivianaVisibleTarget196(units,me,point,range=22) {
 if(!me?.alive||!point)return null;
 const choices=(units||[]).filter(u=>u&&u.kind==='hero'&&u.hero&&u.team!==me.team&&u.alive&&u.visible!==false&&Number.isFinite(u.x)&&Number.isFinite(u.z)&&Math.hypot(u.x-me.x,u.z-me.z)<=range+.0001);
 choices.sort((a,b)=>Math.hypot(a.x-point.x,a.z-point.z)-Math.hypot(b.x-point.x,b.z-point.z)||String(a.id).localeCompare(String(b.id)));return choices[0]||null;
}
if(typeof module!=='undefined'&&module.exports)module.exports={createVivianaInput196,vivianaButton196,vivianaVisibleTarget196};
