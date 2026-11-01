'use strict';

function installBounty1953(Match, RULES) {
  const P=Match.prototype,O={emit:P.emit,credit:P.credit,snapshot:P.snapshot},ledgers=new WeakMap(),settled=new WeakMap(),EPS=1e-8;
  const enabled=m=>!(m.c?.devSandbox===true||(m.c?.training176===true&&m.c?.devSandbox!==false));
  const excluded=p=>!p||p.noBounty149f||p.trainingDummy176||p.training||p.dummy;
  const player=(m,p)=>!excluded(p)&&p.kind==='hero'&&['A','E'].includes(p.team)&&m.players.includes(p);
  const valid=(m,p)=>enabled(m)&&player(m,p);
  const normal=p=>Math.min(RULES.baseCap,RULES.base+Math.max(0,Math.floor(Number(p?.level)||1)-RULES.levelStart)*RULES.levelGrowth);
  function table(m){let t=ledgers.get(m);if(!t){t=new Map();ledgers.set(m,t);}return t;}
  function peek(m,p){return ledgers.get(m)?.get(p.id)||{potential:0,debt:0,income:0};}
  function state(m,p){const t=table(m);let s=t.get(p.id);if(!s){s={potential:0,debt:0,income:0};t.set(p.id,s);}return s;}
  function suppression(m,p){if(m.t<RULES.suppressionAt)return false;const allies=m.players.filter(u=>player(m,u)&&u.team===p.team),enemies=m.players.filter(u=>player(m,u)&&u.team!==p.team);if(!allies.length||!enemies.length)return false;const a=allies.reduce((n,u)=>n+peek(m,u).income,0)/allies.length,b=enemies.reduce((n,u)=>n+peek(m,u).income,0)/enemies.length;return a-b+EPS<Math.max(RULES.leadPerPlayer,b*RULES.leadRatio);}
  function view(m,p){if(!valid(m,p))return{base:0,bonus:0,display:0,total:0};const s=peek(m,p),base=Math.max(RULES.minimum,Math.floor(normal(p)-s.debt+EPS)),bonus=suppression(m,p)?0:Math.min(RULES.bonusCap,Math.max(0,Math.floor(s.potential-RULES.freePotential+EPS))),display=bonus>=RULES.displayMinimum?Math.floor(bonus/RULES.displayStep)*RULES.displayStep:0;return{base,bonus,display,total:base+bonus};}
  P.bountyView1953=function(p){return view(this,p);};
  P.bountyDebug1953=function(p){return{...peek(this,p),suppressed:valid(this,p)?suppression(this,p):false};};
  P.bountyIncome1953=function(p,n,kind){
    if(!valid(this,p)||!Number.isFinite(n)||n<=0||!['combat','farm','bonus'].includes(kind))return;
    const s=state(this,p),amount=Math.max(0,n);let remainder=amount;
    if(s.debt>0){const recovered=Math.min(s.debt,amount*RULES.debtRecovery);s.debt-=recovered;remainder=Math.max(0,amount-recovered/RULES.debtRecovery);}
    if(kind==='bonus')return;
    s.income+=amount;s.potential+=remainder/(kind==='combat'?RULES.combatDivisor:RULES.farmDivisor);
  };
  P.bountyCredit1953=function(p,n,at,kind){
    if(excluded(p)||excluded(at))return 0;
    const before=Number(p?.gold)||0,out=O.credit.call(this,p,n,at,false),earned=Math.max(0,(Number(p?.gold)||0)-before);this.bountyIncome1953(p,earned,kind);return out;
  };
  // This is called only at the old ordinary death-settlement site, never generic income.
  P.bountyBaseDeathCredit1953=function(h,killer,u){
    if(excluded(h)||excluded(u)||u.kind==='minion'||u.epic163==='baron')return;
    if(u.kind==='hero'){if(!enabled(this))this.credit(h,h===killer?Math.max(90,230-35*((u.deathStreak||1)-1)):8,u);return;}
    const n=h===killer?(u.gold||(u.kind==='tower'?200:24)):8;
    if(h===killer&&['camp','crab'].includes(u.kind)&&!u.noBounty149f)this.bountyCredit1953(h,n,u,'farm');else this.credit(h,n,u);
  };
  function settle(m,e){
    const victim=m.players.find(p=>p.id===e.to),killer=m.players.find(p=>p.id===e.from),credit=victim?.deathCredit170;
    if(!victim||!credit||credit.at!==m.t||victim.alive||!valid(m,victim))return null;
    if(settled.has(credit))return settled.get(credit);
    const empty={base:0,bonus:0,total:0,assistPool:0};settled.set(credit,empty);
    // A genuine environmental execution keeps the victim's bounty and negative value unchanged.
    if(e.execution170||e.killerKind!=='hero'||credit.killer!==killer?.id||!valid(m,killer)||killer.team===victim.team)return empty;
    const price=view(m,victim),assists=m.players.filter(p=>valid(m,p)&&p!==killer&&p.team===killer.team&&p.team!==victim.team&&Number.isFinite(credit.damageBy?.[p.id])&&m.t-credit.damageBy[p.id]>=-EPS&&m.t-credit.damageBy[p.id]<RULES.assistWindow).sort((a,b)=>String(a.id).localeCompare(String(b.id))),pool=assists.length?Math.floor(price.base*RULES.assistRatio):0;
    const result={base:price.base,bonus:price.bonus,total:price.total,assistPool:pool};settled.set(credit,result);
    const vs=state(m,victim);if(price.bonus>0)vs.potential=Math.max(0,vs.potential-price.bonus-RULES.freePotential);vs.debt=Math.min(normal(victim)-RULES.minimum,vs.debt+RULES.deathDebt*(price.base+pool));
    m.bountyCredit1953(killer,price.base,victim,'combat');if(price.bonus>0)m.bountyCredit1953(killer,price.bonus,victim,'bonus');
    const share=assists.length?Math.floor(pool/assists.length):0,extra=pool-share*assists.length;assists.forEach((p,i)=>m.bountyCredit1953(p,share+(i<extra?1:0),victim,'combat'));
    return result;
  }
  P.emit=function(e){if(e?.type==='heroKill36'){const result=settle(this,e);if(result)e.bounty1953={...result};}return O.emit.call(this,e);};
  P.snapshot=function(...args){const out=O.snapshot.apply(this,args),players=new Map(this.players.map(p=>[p.id,p]));for(const row of[...(out.roster||[]),...(out.units||[])]){const p=players.get(row.id);if(p)row.bounty1953=view(this,p);}return out;};
  module.exports.Bounty1953=Object.freeze({version:1953,rules:{...RULES},adaptedLoLStyle:true,ordinaryIncomeOnly:true,publicScalarSnapshot:true});
}
module.exports={installBounty1953};
