// Pure formatting of authoritative snapshot fields; never advances a timer.
function createEW195UIModel195(){
 const number=(v,f=0)=>Number.isFinite(Number(v))?Number(v):f,clamp=(v,a,b)=>Math.max(a,Math.min(b,number(v))),sec=v=>{v=Math.max(0,number(v));return v<10?v.toFixed(1):String(Math.ceil(v));},fraction=v=>String(Math.round(number(v)*100)/100);
 const quarter=q=>fraction(clamp(q,0,24)/4),textRow=(kind,label,value,max,text,description)=>({ew195:true,compact195:true,kind,label,value,max,text,description});
 function valid(unit){return unit?.hero==='wisdel'&&unit?.alive!==false&&unit.ew195&&typeof unit.ew195==='object';}
 function shadows(unit){const e=unit.ew195;return(e.shadows||[]).filter(s=>number(s.hp)>0&&number(s.remaining)>0&&s.ownerLife===e.life).slice(0,2);}
 function rows(unit){if(!valid(unit))return[];const e=unit.ew195,rows=[],count=clamp(e.counter,0,4),window=Math.max(0,number(e.counterRemaining));
  if(count>0&&window>0)rows.push(textRow('meter','连击',count,4,count===4?'4/4 待强化':count+'/4','普通攻击计数 '+count+'/4；第5次攻击强化。计数剩余 '+sec(window)+' 秒；E三连仅算1次。'));
  const q=e.q||{},learned=number(unit.skillLv?.[0])>0;
  if(learned&&Number.isFinite(q.charges)&&Number.isFinite(q.maxCharges)&&q.maxCharges>0)rows.push(textRow('ammo','Q',q.charges,q.maxCharges,fraction(q.charges)+'/'+fraction(q.maxCharges),'Q充能 '+fraction(q.charges)+'/'+fraction(q.maxCharges)+(number(q.rechargeRemaining)>0?'；下次充能 '+sec(q.rechargeRemaining)+' 秒':'')));
  else if(learned&&number(q.remaining)>0)rows.push(textRow('duration','Q',q.remaining,q.duration||q.remaining,sec(q.remaining)+'s','Q实际冷却剩余 '+sec(q.remaining)+' 秒。'));
  if(number(unit.skillLv?.[2])>0){if(e.Ractive)rows.push(textRow('ammo','R',clamp(e.Rammo,0,6),6,fraction(clamp(e.Rammo,0,6))+'/6','R弹药 '+fraction(clamp(e.Rammo,0,6))+'/6；剩余 '+sec(e.Rremaining)+' 秒；R期间不补弹。'));
   else rows.push(textRow('meter','备弹',clamp(e.reserveQuarters,0,24),24,quarter(e.reserveQuarters)+'/6','R备弹 '+quarter(e.reserveQuarters)+'/6；至少1发才可开启，最多6发。'));}
  const living=shadows(unit);if(living.length){const shortest=Math.min(...living.map(s=>number(s.remaining)));rows.push(textRow('duration','魂影',shortest,Math.max(...living.map(s=>number(s.remaining))),living.length+'/2 · '+sec(shortest)+'s','场上有效魂影 '+living.length+'/2；各自剩余 '+living.map(s=>sec(s.remaining)+' 秒').join('、')+'。'));}
  return rows;
 }
 const reasons={ammo:'备弹不足1发',cooldown:'冷却中',mana:'法力不足',dead:'已倒下',unlearned:'未学习',active:'生效中',busy:'动作中',blocked:'暂不可用',charges:'充能不足','shadow-limit':'魂影已满',Eactive:'E生效中',Ractive:'R生效中'};
 function button(unit,i){if(!valid(unit))return null;const e=unit.ew195,q=e.q||{},gate=i===0?q:i===1?e.e||{}:e.r||{},learned=number(unit.skillLv?.[i])>0,active=i===1?!!e.Eactive:i===2?!!e.Ractive:false,cd=Math.max(0,number(e.skillCd?.[i])),available=gate.canCast===true;
  let state=!learned?'未学习':active?(i===1?'三连 · '+sec(e.Eremaining)+'s':'弹药 '+fraction(e.Rammo)+'/6'):i===1&&e.Ractive?'R生效中':gate.canCast===false&&['shadow-limit','mana','blocked'].includes(gate.reason)?reasons[gate.reason]:i===0&&Number.isFinite(q.charges)?fraction(q.charges)+'/'+fraction(q.maxCharges)+(q.charges===0?' 待充能':''):i===2&&number(e.reserveQuarters)<4?'备弹 '+quarter(e.reserveQuarters)+'/6':cd>0?'冷却 '+sec(cd)+'s':available?'就绪':reasons[gate.reason]||String(gate.reason||'暂不可用');
  const disabled=learned&&(active?gate.canCancel!==true:gate.canCast===false),effectiveCD=available||active?0:i===0&&q.charges===0?Math.max(cd,number(q.rechargeRemaining)):cd;
  return{index:i,learned,active,disabled,canCast:available,canCancel:gate.canCancel===true,reason:gate.reason||null,cooldown:effectiveCD,actualCooldown:cd,state};
 }
 return{valid,rows,button,quarter,sec,shadows};
}
