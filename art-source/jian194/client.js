/* JIAN_AUDIO194_BEGIN */
(function(){
 'use strict';const meta=__JIAN_AUDIO194_META__,K={normal1:'p_atk_blkswrdphyc_n_1',normal2:'p_atk_blkswrdphyc_n_2',normalHit:'p_imp_blkswrdphyc_n',qReady:'p_atk_blkswrdphycrdy_d',qSwing:'p_atk_blkswrdphyc_d',eSwing:'p_atk_blkswrdphyc_h',eHit:'p_imp_blkswrdphyc_h',rCharge:'p_atk_blkswrdphyclp_s',rRecast:'p_atk_blkswrdphycslrdy_s',rRelease:'p_atk_blkswrdphycsl_s',rFinish:'p_imp_blkswrdphycsl_s'};
 const casts=new Map(),charge=e=>'jian:'+e.from+':'+e.castId+':charge';
 __HERO_AUDIO194.register({hero:'jian',clips:meta.clips,basic:{swing(e,u,snap){const n=String(e.attack188Id).split('').reduce((n,c)=>n+c.charCodeAt(0),0),empowered=u.jian193?.qUntil>e.time||snap?.events?.some(q=>q.type==='jian193'&&q.phase==='qSweep'&&q.from===e.from&&q.attack188Id===e.attack188Id);return empowered?K.qSwing:n%2?K.normal1:K.normal2;},hit:K.normalHit,volume:.35,hitVolume:.29},reset(){casts.clear();},route(e,a){
  if(e.type!=='jian193')return;const common={tag:'jian:'+e.from+':'+e.castId+':'+e.phase,gap:.08,volume:.35};
  if(e.phase==='qReady')a.request(K.qReady,e,{...common,at:e.fromPoint});
  // qSweep damage is the actual Attack188 contact. Its swing and impact are
  // handled once by the committed basic attack path, not once per cone target.
  else if(e.phase==='eDash')a.request(K.eSwing,e,{...common,at:e.fromPoint});
  else if(e.phase==='eSlash'&&e.targets?.length)a.request(K.eHit,e,{...common,at:e.toPoint,tag:'jian:'+e.from+':'+e.castId+':e-contact',volume:.3});
  else if(e.phase==='rBlink'){casts.set(charge(e),e.from);a.request(e.recast?K.rRecast:K.rCharge,e,{...common,at:e.fromPoint,cancelTag:charge(e),volume:.31});}
  else if(e.phase==='rDetonate'){
   // Three authoritative damage packets arrive in the same tick. One native
   // release layer and one true-contact finish preserve the original phases.
   if(e.index===0){a.cancel(charge(e));casts.delete(charge(e));a.request(K.rRelease,e,{...common,at:e.toPoint,tag:'jian:'+e.from+':'+e.castId+':r-release',volume:.34});}
   if(e.index===2&&e.targets?.length)a.request(K.rFinish,e,{...common,at:e.toPoint,tag:'jian:'+e.from+':'+e.castId+':r-contact',volume:.3});
  }
 },observe(snap,fresh,a){for(const [tag,from] of [...casts]){const u=a.units.get(from);if(!u||!u.alive){a.cancel(tag);casts.delete(tag);}}}});
 window.__JIAN_AUDIO194={status:()=>__HERO_AUDIO194.status('jian'),preload:()=>__HERO_AUDIO194.preload('jian'),reset:()=>__HERO_AUDIO194.reset('jian-manual')};
})();
/* JIAN_AUDIO194_END */
