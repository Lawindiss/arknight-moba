#if UNITY_STANDALONE_WIN
// Generated from src/wires.cjs & src/rules.js. All hook anchors fail closed.
using System;
using System.Text;
namespace AshLan { internal static class TrialCore35 {
internal const string Source=@"'use strict';
// Offline trials only. The decoded, immutable plan belongs to this exact match.
// The renderer reads this acknowledgement rather than menu state or saved presets.
function ashPlan35(code,duke){
    const match=typeof code==='string'&&/^CC35-([TD])-([0123]{3}[012][0123]{6}[0123ABC]{2})$/.exec(code);
    if(!match||code.length!==19||match[1]!== (duke?'D':'T'))throw Error('CC35 invalid contract');
    return Object.freeze(Array.from(match[2],s=>s>='A'?64-s.charCodeAt(0):+s));
}
function ashBeginContract35(options){
    const d=!!options.dukeTrial,code=options.trialCode35,v=ashPlan35(code,d);
    if(options.trial!==true||options.team!=='A'||options.training||
       options.scrim?.length||options.hexMode)throw Error('CC35 invalid trial session');
    const reply=ashBeginSolo87({...options,map:'prts-duel149h',draft:false,seats:null});
    const m=battle,p=m.players.find(u=>u.id==='rival'),h=m.players.find(u=>u.id==='local');
    const ticket=d?m.c.dukeTrial234:m.c.theresisTrial;
    if(!ticket?.enabled||!ticket.matchId||ticket.playerId!=='local'||!p?.bot||h?.bot||h?.team!=='A'||p?.team!=='E'||
       m.players.length!==2||p.hero!==(d?'duke234':'theresis')||m.map.id!=='prts-duel149h'||m.result||m.cc35)
        throw Error('CC35 missing local trial proof');
    const cc={code,v,boss:p,player:h,attempt:ticket.matchId,points:v.reduce((n,i)=>n+Math.abs(i),0),duke:d,
        get sword(){const q=m.c.heroes.theresis.skills[0];return q.width+v[5]*q.trial.widthPerLevel},
        get fog(){const q=m.c.heroes.duke234.skills[0];return q.radius+v[5]*q.trial.radiusPerLevel},
        get column(){const r=m.c.heroes.duke234.skills[2];return r.width+Math.max(0,-v[11])*r.trial.widthPerLevel}};
    Object.defineProperty(m,'cc35',{value:cc});
    ashInstall35(m,cc);
    return reply;
}
function ashInstall35(m,c){
    const {v,boss:p,player:h,duke:d}=c;
    const kit=m.c.heroes[d?'duke234':'theresis'];
    const [q,e,r]=kit.skills.map(skill=>skill.trial),[passive,edict]=kit.talents.map(t=>t.trial);
    let flag=null,feast=null,halfLife=-1,nextBlood=0,nextTrace=0,flagId=0;
    const wards=new Map(),queue=[],hits=[],struck=new WeakMap();
    const near=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
    const wave=u=>u.kind==='minion'&&/^m\d+$/.test(u.id)&&!u.costWave;
    const living=()=>p.alive&&p.hp>0&&!p.court234?.body;
    const pos=u=>({x:u.x,z:u.z});
    const usable=u=>u.alive&&u.hp>0;
    const blood=n=>{p.mp=Math.min(p.maxMp,p.mp+n)};
    const amber=u=>u.kind==='amber234'&&u.ownerId===p.id&&usable(u)&&near(p,u)<=edict.feastRadius+1e-7;
    const icon=(type,u,r,until,status={})=>({type,x:u.x,z:u.z,r,until,...status});
    const old={};
    function hook(name,fn){old[name]=m[name].bind(m);m[name]=fn}
    c.frame=rows=>{
        const visible=new Set(rows.filter(u=>u.alive).map(u=>u.id)),markers=[];
        if(flag?.alive&&visible.has(flag.id))markers.push(icon('flag',flag,passive.flagRadius,flag.until35,{count:flag.hp}));
        for(const [tower,s] of wards)if(s.left>0&&tower.alive&&s.end>m.t&&visible.has(tower.id))
            markers.push(icon('shield',tower,e.towerShieldRadius,s.end,{count:Math.ceil(s.left),max:s.max}));
        if(feast)for(const a of feast.list)if(a.alive&&visible.has(a.id))markers.push(icon('feast',a,1,feast.end));
        for(const e of queue) for(const z of e.zones)
            if(e.public||m.visible('A',{...z,kind:'minion',team:'E',alive:true})||near(h,z)<=(z.length||z.r)+1)
                markers.push({...z,type:e.type,until:e.end});
        return {code:c.code,points:c.points,attempt:c.attempt,markers};
    };
    c.absorb=(u,dmg)=>{
        const s=wards.get(u);
        if(!s||s.left<=0||s.end<=m.t||dmg<=0)return 0;
        const n=Math.min(s.left,dmg);s.left-=n;return n;
    };
    const blast=(type,zones,wait,n,group=null)=> {
        if(zones.length)queue.push({type,zones,end:m.t+wait,n,group,public:m.visible('A',p)});
    };
    c.burst=list=>{if(d&&v[10]>0)blast('burst',list.map(a=>({...pos(a),r:e.burstRadius})),e.burstDelay,(e.burstAbilityPowerRatio+e.burstRatioPerLevel*v[10])*p.ap)};
    if(!c.points)return;
    const core=m.units.find(u=>u.id==='baseA');if(!core)throw Error('CC35 missing home core');
    if(v[3])core.hp=core.maxHp=Math.round(core.maxHp*(1-.2*v[3]));
    if(v[0]){
        const apply=()=>{p.maxHp=Math.round(p.maxHp*(1+.08*v[0]))};
        apply();p.hp=p.maxHp;
        hook('stats',function(u,...args){
            // Several stock stat layers clamp current HP before this multiplier is applied.
            // Retain the pre-refresh pool (with no free heal) up to the fully adjusted cap.
            const before=u===p?p.hp:0;
            const result=old.stats(u,...args);
            if(u===p&&!p.court234?.body){
                apply();
                if(Number.isFinite(before))p.hp=Math.min(p.maxHp,Math.max(before,p.hp));
            }
            return result;
        });
    }
    function tune(u){
        if(!u||u.team!=='E')return;
        if(v[1]&&wave(u))u.ad*=1+.08*v[1];
        if(d&&v[6]&&u.kind==='amber234'&&u.ownerId===p.id)u.hp=u.maxHp=Math.round(u.maxHp*(1+edict.amberHealthRatioPerLevel*v[6]));
    }
    m.units.forEach(tune);
    hook('add',function(...args){const u=old.add(...args);tune(u);return u});
    function removeFlag(){
        if(!flag)return;
        flag.alive=false;flag.hp=0;hits.length=0;
        if(h.target===flag.id)h.target=null;
        flag=null;
    }
    function half(){
        if(!v[9]||!living()||p.hp>p.maxHp*(d?edict.feastHealthThreshold:passive.flagHealthThreshold)||halfLife===p.deaths)return;
        halfLife=p.deaths;
        if(d){
            const list=m.units.filter(amber).sort((a,b)=>near(p,a)-near(p,b)).slice(0,v[9]);
            if(list.length)feast={list,end:m.t+edict.feastDelay};
        }else{
            removeFlag();
            flag=m.add({id:'standard35-'+(++flagId),kind:'trialFlag35',name:'王庭战旗',team:'E',...pos(p),
                maxHp:passive.flagHealth,armor:0,mr:0,range:0,ad:0,cd:0,atkCd:1,speed:0,noBounty149f:true,items:[],buffs:{},until35:m.t+passive.flagDuration+passive.flagDurationPerLevel*v[9]});
        }
    }
    hook('damage',function(source,u,n,...args){
        if(u?.kind==='trialFlag35')return; // Explicit launch arrivals below count once, not per splash, DoT or on-hit.
        if(flag?.alive&&u&&u.team==='E'&&wave(u)&&near(u,flag)<=passive.flagRadius)n*=passive.flagDamageMultiplier;
        const above=!d&&u&&u.hp>u.maxHp*e.towerHealthThreshold;
        const result=old.damage(source,u,n,...args);
        if(u===p){half();if(!living()){removeFlag();feast=null}}
        if(!d&&v[8]&&above&&u?.team==='E'&&u.kind==='tower'&&usable(u)&&u.hp<=u.maxHp*e.towerHealthThreshold&&!wards.has(u)){
            const max=Math.round(u.maxHp*(e.towerShieldRatio+e.towerShieldRatioPerLevel*v[8]));
            wards.set(u,{max,left:max,end:m.t+e.towerShieldDuration});
        }
        return result;
    });
    hook('emit',function(e){
        const result=old.emit(e);
        if(flag?.alive&&e.type==='attack'&&e.from===h.id&&e.to===flag.id){
            hits.push({flag,at:m.t+(e.flight40||0)});
        }
        if(d){
            if(v[8]&&e.type==='structureHit154'&&e.dukePool234&&e.to===h.id&&living()&&m.t+1e-7>=nextBlood){
                blood(passive.poolBlood+passive.poolBloodPerLevel*v[8]);nextBlood=m.t+passive.poolInterval;
            }
        }else if(e.from===p.id){
            if(v[10]&&e.type==='theresisQ'&&e.phase==='launch'&&!e.clone&&m.t+1e-7>=nextTrace){
                const a=e.fromPoint,b=e.toPoint,angle=Math.atan2(b.z-a.z,b.x-a.x),split=v[10]<0;
                const length=split?q.splitRange:q.traceRange,r=(split?q.splitWidth:q.traceWidth)/2;
                const zones=(split?[-q.splitAngle,q.splitAngle]:[0]).map(deg=>{
                    const t=angle+deg*Math.PI/180;return {...pos(a),r,length,dx:Math.cos(t),dz:Math.sin(t)};
                });
                blast('trace',zones,split?q.splitDelay:q.traceDelay,p.ad*(split?q.splitAttackDamageRatio-q.splitRatioPerLevel*v[10]:q.traceAttackDamageRatio+q.traceRatioPerLevel*v[10]));
                nextTrace=m.t+q.traceCooldown;
            }
            if(v[11]<0&&e.type==='theresisR'&&e.phase==='cloneEnd'&&e.reason==='defeated'&&
               m.units.some(u=>u.kind==='theresisClone'&&u.owner===p.id&&u.id!==e.cloneId&&u.alive&&u.theresisClone.group===e.group))
                blast('fall',[{...pos(e),r:r.fallRadius}],r.fallDelay,p.ad*(r.fallAttackDamageRatio-r.fallRatioPerLevel*v[11]),e.group);
        }
        return result;
    });
    function inside(u,z){
        if(!z.length)return near(u,z)<=z.r+1e-7;
        const x=u.x-z.x,y=u.z-z.z,t=x*z.dx+y*z.dz;
        return t>=0&&t<=z.length&&Math.abs(x*z.dz-y*z.dx)<=z.r+1e-7;
    }
    // A dedicated non-hero damage source preserves attribution without re-triggering the boss kit.
    function resolve(e){
        const source={id:'contract35-'+p.id,team:p.team,owner:p.id,ownerId:p.id,kind:'contract35',
            x:e.zones[0].x,z:e.zones[0].z,ad:0,ap:0,level:p.level,items:[],buffs:{},hp:1,maxHp:1,alive:true};
        for(const u of m.units.slice()){
            if(!usable(u)||u.team!=='A'||(u!==h&&(e.type==='burst'||!wave(u)))||!e.zones.some(z=>inside(u,z)))continue;
            if(e.type==='fall'){
                if((struck.get(u)||0)>m.t+1e-7)continue;
                struck.set(u,m.t+r.fallTargetCooldown);
            }
            m.damage(source,u,e.n,e.type==='burst',false,null,true);
        }
    }
    hook('tick',function(...args){
        const result=old.tick(...args);
        if(m.result)return result;
        if(!living()){removeFlag();feast=null}
        half();
        if(flag&&m.t+1e-7>=flag.until35)removeFlag();
        for(let i=hits.length-1;i>=0;i--){
            if(m.t+1e-7<hits[i].at)continue;
            const [hit]=hits.splice(i,1);
            if(hit.flag===flag&&flag?.alive&&--flag.hp<=0){removeFlag();break}
        }
        if(feast&&m.t+1e-7>=feast.end){
            for(const a of feast.list)if(amber(a)){a.alive=false;a.hp=0;m.heal(p,p.maxHp*edict.feastHealRatio,p,'ability');blood(edict.feastBlood)}
            feast=null;
        }
        for(let i=queue.length-1;i>=0;i--){
            const e=queue[i];
            if(e.group&&(!p.theresis?.r?.active||p.theresis.r.group!==e.group)){queue.splice(i,1);continue}
            if(m.t+1e-7>=e.end){queue.splice(i,1);resolve(e)}
        }
        return result;
    });
}
(function(){
    const prev=ashLocalView;
    ashLocalView=function(view,side){
        const out=prev(view,side),cc=battle?.cc35;
        if(side==='A'&&cc&&out.trialMatch29===cc.attempt)out.contract35=cc.frame(out.units);
        return out;
    };
})();
";
static readonly string[] Anchors={
@"factor=Math.pow(1.2,r.killCount);",
@"function addStack(table,id,t,rule) {",
@"Math.min(rule.maxStacks,a.stacks+1);a.lastHit=t",
@"addStack(state(m,p).offense,u.id,m.t,SkillKit.talent(m,HERO,0))",
@"range:V.q.range,width:V.q.width,windup:V.q.windup",
@"projection(u,a,z,V.q.width)",
@"value=p.maxHp*V.e.shield[lv-1]",
@"until:m.t+V.r.duration,rank:lv,hpRatio:V.r.hp[lv-1],adRatio:V.r.ad[lv-1]",
@"/* THERESIS_SHIELD_ABSORB */",
@"b.stacks=Math.min(badBlood(this).maxStacks,b.stacks+1);b.end=this.t+badBlood(this).duration;",
@"near(u,at)>q.radius){z.entry.delete(u)",
@"effect(m,p,'q',at,Q(m).duration,Q(m).radius);",
@"near(at,u)<=Q(m).radius)fogEntry235(m,zone,u)",
@"function convert(m,p,lv,available,n){",
@"summon(m,p,at,lv);",
@"Math.min(E(m).conversionLimit[lv-1],list.length):E(m).forceSummonCount[lv-1]);",
@"let best=null,ratio=R(m).targetHealthPercent[lv-1]/100;",
@"const skill=m.c.heroes[hero].skills[2],sight=m.visionSources(p.team);",
@"effect(m,p,'r',at,R(m).windup,m.c.heroes[hero].skills[2].width/2);",
};
static readonly string[] Changes={
@"factor=Math.pow(1.2,r.killCount)*(m.cc35?.player===owner?1-.15*m.cc35.v[2]:1);",
@"function addStack(table,id,t,rule,inc=1) {",
@"Math.min(rule.maxStacks,a.stacks+inc);a.lastHit=t",
@"addStack(state(m,p).offense,u.id,m.t,SkillKit.talent(m,HERO,0),m.cc35?.boss===p&&m.cc35.player===u?1+SkillKit.talent(m,HERO,0).trial.extraStacksPerLevel*m.cc35.v[4]:1)",
@"range:V.q.range,width:!b.clone&&m.cc35?.boss===source?m.cc35.sword:V.q.width,windup:V.q.windup",
@"projection(u,a,z,!b.clone&&m.cc35?.boss===source?m.cc35.sword:V.q.width)",
@"value=p.maxHp*(V.e.shield[lv-1]+(m.cc35?.boss===p?V.e.trial.shieldRatioPerLevel*m.cc35.v[6]:0))",
@"until:m.t+V.r.duration+(m.cc35?.boss===p?V.r.trial.durationPerLevel*m.cc35.v[7]:0),rank:lv,hpRatio:V.r.hp[lv-1],adRatio:V.r.ad[lv-1]+(m.cc35?.boss===p?V.r.trial.cloneDamageRatioPerLevel*Math.max(0,m.cc35.v[11]):0)",
@"if(this.cc35&&u.kind===""tower""){const shield35=this.cc35.absorb(u,dmg);dmg-=shield35;absorbed171+=shield35;}/* THERESIS_SHIELD_ABSORB */",
@"b.stacks=Math.min(badBlood(this).maxStacks,b.stacks+1);b.end=this.t+badBlood(this).duration+(this.cc35?.boss===p&&!p.court234.body?badBlood(this).trial.durationPerLevel*this.cc35.v[4]:0);",
@"near(u,at)>(m.cc35?.boss===p&&!z.body?m.cc35.fog:q.radius)){z.entry.delete(u)",
@"effect(m,p,'q',at,Q(m).duration,m.cc35?.boss===p&&!s.body?m.cc35.fog:Q(m).radius);",
@"near(at,u)<=(m.cc35?.boss===p&&!s.body?m.cc35.fog:Q(m).radius))fogEntry235(m,zone,u)",
@"function convert(m,p,lv,available,n){if(m.cc35?.boss===p)m.cc35.burst(available.slice(0,n));",
@"const child35=summon(m,p,at,lv);if(m.cc35?.boss===p&&child35)child35.expires234+=E(m).trial.durationPerLevel*m.cc35.v[7];",
@"Math.min(E(m).conversionLimit[lv-1],list.length):E(m).forceSummonCount[lv-1]+(m.cc35?.boss===p?E(m).trial.extraSummonsPerLevel*Math.max(0,-m.cc35.v[10]):0));",
@"let best=null,ratio=(R(m).targetHealthPercent[lv-1]+(m.cc35?.boss===p?R(m).trial.targetHealthPercentPerLevel*Math.max(0,m.cc35.v[11]):0))/100;",
@"const column35=m.c.heroes[hero].skills[2],skill=m.cc35?.boss===p?{...column35,width:m.cc35.column}:column35,sight=m.visionSources(p.team);",
@"effect(m,p,'r',at,R(m).windup,(m.cc35?.boss===p?m.cc35.column:m.c.heroes[hero].skills[2].width)/2);",
};
internal static byte[] Prepare(byte[] input) {
    string s=Encoding.UTF8.GetString(input);
    int[] offsets=new int[Anchors.Length]; int[] idx=new int[Anchors.Length];
    for(int i=0;i<Anchors.Length;i++) {
        var a=Anchors[i]; int j=s.IndexOf(a,StringComparison.Ordinal);
        if(j<0 || s.IndexOf(a,j+1,StringComparison.Ordinal)>=0)throw new InvalidOperationException("CC35 anchor "+i);
        idx[i]=i; offsets[i]=j;
    }
    Array.Sort(offsets,idx); int start=0; var result=new StringBuilder(s.Length+2200);
    for(int i=0;i<idx.Length;i++){int at=offsets[i],k=idx[i];result.Append(s,start,at-start).Append(Changes[k]); start=at+Anchors[k].Length;}
    return Encoding.UTF8.GetBytes(result.Append(s,start,s.Length-start).ToString());
}
} }
#endif
