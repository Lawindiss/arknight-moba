// Immediate effects are composed in definition order. Cost, cooldown, targeting
// and the cast event run once in Match.skill before these effects execute.
const StandardCasts = Object.freeze({
    timedBuff({sk,buff}) {
        buff(sk.duration);
    },
    chargedAttacks({sk,buff}) {
        buff(sk.duration,{charges:sk.attackCount});
    },
    guard({p,sk}) {
        p.buffs.guard={t:sk.sequence?.duration ?? sk.duration,rate:sk.damageReduction};
    },
    healthShield({p,i,sk}) {
        const value=this.amount149k(p,i,'shield',p.maxHp*(sk.shieldHpRatio??.18));
        const amount=this.shieldAmountFang1511(p,value);
        if(this.c.balanceP0)this.addShieldP0(p,amount,sk.duration);
        else {
            p.shield=amount;
            p.buffs.shield={t:sk.duration};
        }
    },
    anchorLine({p,i,sk,pt,r,ad}) {
        this.line(p,pt,sk.width,(sk.lineBase??90)+ad*(sk.lineAdRatio??1.3),false,i);
        for(const u of this.enemies(p,r)){
            if(lineDistance(u,p,pt)>=sk.markDistance)continue;
            if(u.buffs)u.buffs.mark={t:sk.markDuration??5};
            p.skillCd[2]=Math.max(0,p.skillCd[2]-(sk.anchorRefund??2));
        }
    },
    placeAnchor({p,i,sk,pt,ad}) {
        this.line(p,pt,sk.width,(sk.base??90)+ad*(sk.ad??1.2),false,i);
        p.anchor=this.nav.resolve(pt.x,pt.z);
        p.anchorT=sk.returnWindow;
        p.skillCd[i]=0;
    },
    artsArea({pt,sk,area,ad}) {
        area(pt,sk.radius,ad*(sk.ad??2.5),true);
    },
    endIgnition({p}) {
        delete p.buffs.eyja0;
    },
    injector({p,pt,sk,ad}) {
        this.fireInjector(p,pt,sk,ad*(sk.healAdRatio??2.1));
    },
    healArea({sk,ad,heal}) {
        heal(sk.radius,ad*(sk.healAdRatio??1.4));
    },
    medicineBurst({p,sk,ad,area}) {
        area(p,sk.radius,ad*(sk.damageAdRatio??2.4),true);
    },
    slowArea({p,sk}) {
        for(const u of this.enemies(p,sk.radius)){
            u.slow=sk.slowDuration;
            // Legacy generic slow uses its existing stacking and expiry rules.
            if(sk.slowRatio!==.4)u.slowPct23=sk.slowRatio;
        }
    },
    physicalArea({p,i,sk,area}) {
        const amount=sk.pulseAdRatio!=null
            ? SkillKit.rank(sk.baseDamage,p.skillLv[i])+sk.pulseAdRatio*p.ad
            : SkillKit.amount(sk,p.skillLv[i],p.ad,0);
        area(p,sk.radius,amount,false);
    },
    rush({p,i,sk}) {
        p.buffs.asclnRush={t:sk.hasteDuration,skillIcon:i};
    },
    poisonDash({p,i,sk,point}) {
        this.ascalonDash199(p,point,true);
        for(const u of this.enemies(p,sk.radius,p,true)){
            if(u.kind==='tower'||u.kind==='base')continue;
            const toxin=u.ascDot154?.[p.id];
            if(toxin&&!toxin.waiting&&u.slow>0&&u.slowPct23===(toxin.slowRatio??.06)*toxin.n&&
                    u.slow<=toxin.until-this.t+.06){
                toxin.waiting=true;
                u.slow=0;
                delete u.slowPct23;
            }
            if(this.c.balanceP0){
                this.control23(u,'stun',sk.stunDuration,p);
                this.control23(u,'slow',sk.slowDuration,p);
            }else if(u.kind==='hero'&&u.team!==p.team){
                const prior=this.asclnControlF02;
                this.asclnControlF02=u;
                try {
                    this.withHeroSource170(p,()=>{
                        this.control23(u,'stun',sk.stunDuration);
                        this.control23(u,'slow',sk.slowDuration);
                    });
                } finally {
                    if(prior===undefined)delete this.asclnControlF02;
                    else this.asclnControlF02=prior;
                }
            }else{
                u.stun=Math.max(u.stun||0,sk.stunDuration);
                u.slow=Math.max(u.slow||0,sk.slowDuration);
                this.cancelRecall(u,'眩晕中断');
            }
            SkillKit.damage(this,p,u,sk,p.skillLv[i],p.ad,0,i);
        }
    },
    coneStrike({p,i,point,sk,ad}) {
        this.cone(p,point,sk.range,sk.angle*Math.PI/180,ad*(sk.coneAdRatio??1.95),false,i);
    },
    startField({p,sk}) {
        p.fieldTick=sk.interval;
    },
    primeStrike({p,buff}) {
        buff(999999,{charges:1,permanent:true});
        p.cd=0;
        p.anim='idle';
    },
    bloodShield({p}) {
        this.startZuoleE154(p);
    },
    multiSlash({p,i,sk,point,buff}) {
        const cast=buff(sk.sequence.duration,{
            aim:{x:point.x,z:point.z},elapsed:0,index:0,ad:p.ad,rank:p.skillLv[i]
        });
        BrushImpact2513.remember(this,cast);
    }
});
