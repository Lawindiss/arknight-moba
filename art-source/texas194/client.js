/* TEXAS_AUDIO194_BEGIN */
(function(){
 'use strict';
 const meta=__TEXAS_AUDIO194_META__,casts=new Map();
 const castKey=e=>'texas2:'+e.from+':'+e.castId,key=e=>e.from+':'+e.slot;
 // Skill lock/animation deadlines are not sound lengths: Q's .22s windup and
 // E's .45s animation must not chop their original PCM tails. Real cancel,
 // death, match clear and R's actual rEnd still stop their own tagged voices.
 function track(e,api,clip){const tag=castKey(e),prior=casts.get(key(e));if(prior&&prior.tag!==tag)api.cancel(prior.tag);casts.set(key(e),{tag,from:e.from,slot:e.slot,castId:e.castId,until:api.time+meta.clips[clip].duration+.2});return tag;}
 function contact(e,api,units,clip,volume){
  // The source maps these cues to real ability/projectile contact. A visual
  // slash, empty path hit list or hidden unit must not manufacture an impact.
  const ids=e.hitTargets||[];if(!ids.length)return;
  // Snapshots contain the actual units visible to this viewer. Never substitute
  // the caster/event coordinates for an absent target, including on mobile.
  const target=ids.map(id=>units.get(id)).find(Boolean);if(!target)return;
  api.request(clip,e,{at:api.point(target),tag:['texas2',e.from,e.castId,e.phase,e.index??0,'contact'].join(':'),gap:.07,volume,cancelTag:castKey(e),maxDelay:400});
 }
 window.__HERO_AUDIO194.register({hero:'texas2',clips:meta.clips,basic:{hit:'attackHit',hitVolume:.30},
  route(e,api,units){
   if(e.type!=='texas193')return;
   if(e.phase==='qStart'){const tag=track(e,api,'qCast');api.request('qCast',e,{at:e.fromPoint||e,volume:.36,cancelTag:tag});}
   else if(e.phase==='qSlash')contact(e,api,units,'attackHit',.30);
   else if(e.phase==='eDash'){const tag=track(e,api,'eCast');api.request('eCast',e,{at:e.toPoint||e,volume:.40,cancelTag:tag});}
   else if(e.phase==='eHit')contact(e,api,units,'empoweredHit',.28);
   else if(e.phase==='rDash'){const tag=track(e,api,'rCast');api.request('rCast',e,{at:e.toPoint||e,volume:.38,cancelTag:tag});}
   else if(e.phase==='rImpact'||e.phase==='rRainTick')contact(e,api,units,'rainHit',.27);
   else if(e.phase==='passiveHit')contact(e,api,units,'empoweredHit',.28);
   else if(e.phase==='rEnd'||e.phase==='cancel'){
    for(const[k,c]of casts)if(c.from===e.from&&(!e.castId||c.castId===e.castId)){api.cancel(c.tag);casts.delete(k);}
   }
  },
  observe(snap,fresh,api){for(const[k,c]of casts){const u=api.units.get(c.from);if(!u||!u.alive||snap.time>c.until+.1){api.cancel(c.tag);casts.delete(k);}}},
  reset(){casts.clear();}
 });
 window.__TEXAS_AUDIO194={metadata:()=>meta,state:()=>({casts:[...casts.values()]})};
})();
/* TEXAS_AUDIO194_END */
