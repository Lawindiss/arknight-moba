function createLogos195UIModel195(){
 const n=(v,f=0)=>Number.isFinite(Number(v))?Number(v):f,seconds=v=>{v=Math.max(0,n(v));return v<10?v.toFixed(1):String(Math.ceil(v));},amount=v=>String(Math.floor(Math.max(0,n(v))*10)/10),labels=['Q','E','R'];
 function valid(u){return u?.hero==='logos'&&u?.alive!==false&&u.logos195&&typeof u.logos195==='object';}
 function row(kind,label,value,max,text,description){return{logos195:true,compact195:true,kind,label,value,max,text,description};}
 function rows(u){if(!valid(u))return[];const s=u.logos195,out=[],evolved=(s.evolved||[]).filter(Boolean).length,credits=Math.max(0,Math.floor(n(s.credits))),progress=Math.min(99.999,Math.max(0,n(s.progress)));
  out.push(row('meter','演化',evolved===3?100:progress,100,evolved===3?'3/3 完成':amount(progress)+'/100'+(credits?' · '+credits+'次':''),'演化进度 '+amount(progress)+'/100；待选择 '+credits+' 次；已演化 '+evolved+'/3。演化须明确选择已学技能，普通升级优先。'));
  if(s.nextQEnhanced||s.nextEEnhanced)out.push(row('meter','强化',1,1,s.nextQEnhanced&&s.nextEEnhanced?'下Q / 下E':s.nextQEnhanced?'下一Q':'下一E','下次'+(s.nextQEnhanced?'Q':'')+(s.nextQEnhanced&&s.nextEEnhanced?'和':'')+(s.nextEEnhanced?'E':'')+'获得强化，施放对应技能时消耗。'));
  for(let i=0;i<3;i++){const active=s[labels[i]+'active'],remaining=n(s[labels[i]+'remaining']);if(active&&remaining>0)out.push(row('duration',labels[i],remaining,remaining,seconds(remaining)+'s',labels[i]+'有效状态剩余 '+seconds(remaining)+' 秒。'));}
  return out;
 }
 function learnAction(u,i,nativeCanLearn){if(!valid(u))return null;if(nativeCanLearn)return{kind:'upgrade',blue:false,index:i};const s=u.logos195;if(n(u.skillLv?.[i])>0&&n(s.credits)>0&&s.canEvolve?.[i]===true&&!s.evolved?.[i])return{kind:'evolve',blue:true,index:i};return{kind:'none',blue:false,index:i};}
 const reasons={blocked:'暂不可用',unlearned:'未学习',cooldown:'冷却中',mana:'法力不足',target:'需要有效目标',range:'目标超出范围',exclusive:'另一技能生效中','mutual-exclusion':'另一技能生效中'};
 function button(u,i){if(!valid(u))return null;const s=u.logos195,g=s.gates?.[i]||{},learned=n(u.skillLv?.[i])>0,active=!!s[labels[i]+'active'],remaining=Math.max(0,n(s[labels[i]+'remaining'])),cd=Math.max(0,n(s.skillCd?.[i])),evolved=!!s.evolved?.[i];return{index:i,learned,active,remaining,evolved,canCast:g.canCast===true,canCancel:g.canCancel===true,disabled:learned&&(active?g.canCancel!==true:g.canCast===false),actualCooldown:cd,cooldown:active||g.canCast===true?0:cd,state:!learned?'未学习':active?'生效 '+seconds(remaining)+'s':g.canCast===true?'就绪':Object.hasOwn(reasons,g.reason)?reasons[g.reason]:'暂不可用'};}
 return{valid,rows,learnAction,button,seconds};
}
