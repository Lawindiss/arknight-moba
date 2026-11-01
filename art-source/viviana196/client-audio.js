(function(){
 const clips=ASSETS_VIVIANA196.audio?.clips||{},tag=e=>'viviana:'+e.from+':'+e.life+':'+e.serial,phases=new Map();
 if(!window.__HERO_AUDIO194)throw Error('Viviana requires native hero audio194');
 function request(a,key,e,options={}){if(!clips[key])return;a.request(key,e,{at:{x:e.x,z:e.z},volume:.34,gap:.08,cancelTag:tag(e),...options});}
 function hit(a,key,e,units,options={}){const target=(e.hitTargets||[]).map(id=>units.get(id)).find(u=>u&&u.visible!==false);if(target)request(a,key,e,{at:a.point(target),volume:.29,...options});}
 __HERO_AUDIO194.register({hero:'viviana',clips,basic:{swing(e,u,snap){const t=snap?.units?.find(t=>t.id===(e.to||e.target)),building=t&&['tower','base'].includes(t.kind);return u.viviana196?.eRemaining>0&&!building?null:u.viviana196?.enlightenedRemaining>0?'p_atk_lghtnswrd_s':'p_atk_lghtnswrd_n';},hit:'p_imp_lghtnswrd_n',volume:.31,hitVolume:.26},
  route(e,a,units){if(e.type!=='viviana196')return;
   if(e.phase==='qCast')request(a,'p_atk_shdswrd_dcast',e);
   else if(e.phase==='qHit'){request(a,'p_atk_shdswrd_drel',e,{volume:e.final?.35:.25,tag:tag(e)+':q:'+e.index});hit(a,'p_imp_shdswrd_d',e,units,{tag:tag(e)+':q-contact:'+e.index});}
   else if(e.phase==='eCast'){const key='e-cast:'+e.from+':'+e.life+':'+(e.castId??e.serial??e.id);if(!phases.has(key)){phases.set(key,true);request(a,'b_char_atkboost',e,{volume:.28,tag:key});if(phases.size>512)phases.delete(phases.keys().next().value);}}
   else if(e.phase==='eAttack'){
    // The two authoritative sweeps form one committed attack. One swing and
    // one real contact per cast avoid doubling volume with two damage packets.
    const key=e.from+':'+e.life+':'+e.castId;if(!phases.has(key)){phases.set(key,false);request(a,'p_atk_dblswrd_h',e,{tag:key+':swing'});}
    if(!phases.get(key)&&(e.hitTargets||[]).length){hit(a,'p_imp_dblswrd_h',e,units,{tag:key+':contact'});phases.set(key,true);}if(phases.size>512)phases.delete(phases.keys().next().value);
   }else if(e.phase==='rCharge')request(a,'p_atk_shdswrd_dcast',e,{volume:.26,cancelTag:tag(e)+':charge'});
   else if(e.phase==='rRelease'){a.cancel(tag(e)+':charge');request(a,'p_atk_lghtnswrd_s',e,{volume:.38});}
   else if(e.phase==='rImpact')hit(a,'p_imp_lghtnswrd_s',e,units,{volume:.35});
   else if(e.phase==='shieldStart')request(a,'p_skill_vvshield',e,{volume:.30});
   else if(e.phase==='rEnd')a.cancel(tag(e)+':charge');
  },reset(){phases.clear();}
 });
 window.__VIVIANA_AUDIO196=Object.freeze({status:()=>__HERO_AUDIO194.status('viviana'),preload:()=>__HERO_AUDIO194.preload('viviana')});
})();
