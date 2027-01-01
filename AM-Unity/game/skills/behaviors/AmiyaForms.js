function installAmiya1512(Match) {
    const P = Match.prototype,
        O = {};
    for (const key of [
        'stats',
        'attack',
        'skill',
        'intent',
        'tick',
        'snapshot',
        'ai',
        'damage',
        'learn',
        'move',
        'navigate',
    ])
        O[key] = P[key];
    const is = p => p?.hero === 'amiya',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        ix = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        v = m => m.c.heroes.amiya.mechanics1512;
    const state = p =>
        p.amiya1512 ||
        (p.amiya1512 = {
            form: 'caster',
            unlocked: false,
            shiftCd: 0,
            cast: null,
            qEnd: 0,
            eEnd: 0,
            rEnd: 0,
            rInvulnerable: 0,
            life: 0,
            wasAlive: p.alive,
            relay: null,
            lastMana: -99,
            seq: 0,
            rKills: 0,
            medicRAd: 0,
        });
    registerCastMoveLock(['amiya'], (m, p) => state(p).cast || state(p).rInvulnerable > m.t);
    const friends = (m, p, r, at = p) => m.players.filter(a => a.alive && a.team === p.team && D(a, at) <= r + 1e-8),
        can = p => p?.alive && p.stun <= 0 && !p.recall;
    P.amiyaEvent1512 = function (p, action, extra = {}) {
        this.emit({
            type: 'amiya1512',
            hero: 'amiya',
            form: state(p).form,
            from: p.id,
            team: p.team,
            x: p.x,
            z: p.z,
            action,
            ...extra,
        });
    };
    P.amiyaRange1512 = function (p) {
        if (!is(p)) return undefined;
        const s = state(p),
            f = this.c.heroes.amiya.forms1512[s.form];
        return this.range149k(p, f.range) + (s.form === 'caster' && s.rEnd > this.t ? v(this).r.caster.rangeAdd : 0);
    };
    P.amiyaReduction1512 = function (p, magic) {
        return is(p) && magic && state(p).form === 'guard' && state(p).qEnd > this.t
            ? v(this).q.guard.reduction[ix(p, 0)]
            : 0;
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (is(p)) {
            const s = state(p),
                c = v(this);
            s.unlocked = !!p.skillLv?.[2] && p.level >= (SkillKit.talent(this, p, 1).unlockLevel ?? 6);
            if (s.form === 'guard') {
                const aura = SkillKit.talent(this, p, 1);
                p.armor += aura.guardArmor ?? 20;
                p.mr += aura.guardMagicResist ?? 10;
                if (s.qEnd > this.t) p.as *= 1 + (c.q.guard.attackSpeedBonus ?? 0.05);
                if (s.rEnd > this.t) {
                    p.ad *= 1 + Math.min(c.r.guard.killCap ?? 3, s.rKills) * (c.r.guard.attackPerKill ?? 0.1);
                    p.mr += Math.min(c.r.guard.killCap ?? 3, s.rKills) * (c.r.guard.magicResistPerKill ?? 8);
                }
            }
            if (s.qEnd > this.t && s.form !== 'guard') p.as *= 1 + c.q[s.form].as[ix(p, 0)];
            if (s.form === 'caster' && s.eEnd > this.t) p.as *= c.e.caster.as;
            if (s.form === 'caster' && s.rEnd > this.t) p.ad *= 1 + c.r.caster.ad[ix(p, 2)];
            if (s.form === 'medic' && s.rEnd > this.t) p.ad *= 1 + s.medicRAd;
            p.range = this.amiyaRange1512(p);
        }
        let power = 0,
            health = 0;
        for (const a of this.players || []) {
            if (!is(a) || !a.alive || a.team !== p.team) continue;
            const s = state(a),
                aura = SkillKit.talent(this, a, 1);
            if (s.form === 'guard' && D(a, p) <= (aura.guardRadius ?? 12))
                power = Math.max(
                    power,
                    s.qEnd > this.t || s.rEnd > this.t ? (aura.guardEmpoweredAura ?? 0.06) : (aura.guardAura ?? 0.03)
                );
            if (s.form === 'medic' && D(a, p) <= (aura.medicRadius ?? 13)) health = aura.medicAura ?? 0.03;
        }
        if (power) {
            p.ad *= 1 + power;
            p.armor *= 1 + power;
        }
        if (health) p.maxHp *= 1 + health;
        if (p.amiyaSlowAttack1512?.end > this.t) p.as *= 1 - p.amiyaSlowAttack1512.value;
        p.as = Math.min(2.5, p.as);
        p.atkCd = 1 / Math.max(0.25, p.as);
        return out;
    };
    P.learn = function (p, i, ...args) {
        const ok = O.learn.call(this, p, i, ...args);
        if (ok && is(p) && i === 2 && p.level >= (SkillKit.talent(this, p, 1).unlockLevel ?? 6)) {
            state(p).unlocked = true;
            this.amiyaEvent1512(p, 'unlock');
        }
        return ok;
    };
    P.cancelAmiya1512 = function (p, reason = 'cancel') {
        if (!is(p)) return false;
        const s = state(p),
            was = !!s.cast || s.rInvulnerable > this.t;
        s.life++;
        s.cast = null;
        s.rInvulnerable = 0;
        s.rTarget = null;
        p.attackUntil = 0;
        p.target = null;
        this.state23(p).attackSeq++;
        this.amiyaEvent1512(p, 'channelCancel', { reason });
        return was;
    };
    P.amiyaShift1512 = function (p, targetForm) {
        if (!is(p) || !can(p) || this.result || p.air149y?.until > this.t) return false;
        const s = state(p),
            c = v(this).shift;
        if (!s.unlocked || s.shiftCd > 1e-8 || s.cast || s.rEnd > this.t || s.fatigueUntil > this.t) return false;
        const forms = ['caster', 'guard', 'medic'],
            next = targetForm ?? forms[(forms.indexOf(s.form) + 1) % 3];
        if (!forms.includes(next) || next === s.form || p.mp < c.mana) return false;
        p.mp -= c.mana;
        s.qEnd = 0;
        s.eEnd = 0;
        this.stats(p);
        s.shiftCd = (c.cd * 100) / (100 + Math.max(0, p.haste || 0));
        s.cast = { to: next, from: s.form, start: this.t, end: this.t + c.cast, life: s.life };
        p.dest = null;
        p.goal = null;
        p.path = null;
        p.input = { x: 0, z: 0 };
        p.attackUntil = 0;
        p.target = null;
        p.anim = 'attack';
        p.animUntil = this.t + c.cast;
        p.attackMoveUntil153 = 0;
        this.state23(p).attackSeq++;
        this.cancelRecall(p, '升变中断');
        this.fountainSpeedCancel159g?.(p);
        this.amiyaEvent1512(p, 'shiftBegin', { toForm: next, duration: c.cast });
        return true;
    };
    P.amiyaRelay1512 = function (p, target, kind) {
        const s = state(p),
            r = s.relay;
        if (!r || r.end <= this.t || r.used) return;
        if (r.from !== 'guard' && kind !== 'damage') return;
        r.used = true;
        const ap = p.ap || 0,
            relay = v(this).shift;
        if (r.from === 'caster') {
            if (target?.alive && target.team !== p.team) {
                this.damage(p, target, (relay.casterDamage ?? 30) + ap * (relay.casterApRatio ?? 0.2), true, false, 1);
                target.slow = Math.max(target.slow || 0, relay.casterSlowDuration ?? 1);
                target.slowPct23 = Math.max(target.slowPct23 || 0, relay.casterSlow ?? 0.25);
            }
        } else if (r.from === 'guard')
            this.shield23(
                p,
                kind === 'heal' && target?.team === p.team ? target : p,
                (relay.guardShield ?? 50) + ap * (relay.guardApRatio ?? 0.35),
                relay.guardDuration ?? 2,
                1
            );
        else if (r.from === 'medic') {
            p.mp = Math.min(p.maxMp, p.mp + (relay.medicMana ?? 15));
            p.skillCd[0] = Math.max(0, p.skillCd[0] - (relay.medicCooldownRefund ?? 1));
        }
        this.amiyaEvent1512(p, 'relay', { relay: r.from, to: target?.id, x: target?.x ?? p.x, z: target?.z ?? p.z });
    };
    P.amiyaHit1512 = function (p, u, n, trueDmg, slot, life) {
        if (!p.alive || state(p).life !== life || !u?.alive || u.team === p.team) return 0;
        const before = u.hp,
            shield = u.shield || 0;
        this.damage(p, u, n, true, trueDmg, slot, false, slot === null ? -1 : slot);
        return Math.max(0, before - u.hp) + Math.max(0, shield - (u.shield || 0));
    };
    P.attack = function (p, u, ...args) {
        if (!is(p)) return O.attack.call(this, p, u, ...args);
        const s = state(p);
        p.range = this.amiyaRange1512(p);
        if (
            !can(p) ||
            p.cd > 0 ||
            s.cast ||
            s.fatigueUntil > this.t ||
            s.rInvulnerable > this.t ||
            this.attackMovementBlocked153?.(p) ||
            !u?.alive ||
            u.team === p.team ||
            u.chess23 ||
            this.schwarzUntargetable149m?.(u) ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && D(p, u) > p.range + 1)
        )
            return false;
        const c = v(this),
            f = s.form,
            b = c.basic[f],
            n = p.ad * b.ad + (p.ap || 0) * b.ap,
            life = s.life,
            from = { x: p.x, z: p.z },
            flight =
                f === 'guard'
                    ? (b.flight ?? 0.12)
                    : Math.max(b.minimumFlight ?? 0.08, D(p, u) / (b.projectileSpeed ?? 48)),
            q = s.qEnd > this.t,
            e = s.eEnd > this.t,
            r = s.rEnd > this.t,
            slot = r ? 2 : e ? 1 : q ? 0 : -1,
            targets =
                f === 'medic' && r
                    ? [
                          u,
                          ...this.enemies(p, p.range)
                              .filter(a => a !== u && !['tower', 'base'].includes(a.kind))
                              .slice(0, c.r.medic.extraTargets ?? 1),
                      ]
                    : [u];
        p.cd = p.atkCd;
        this.startAttackMovement153?.(p, p.cd);
        this.fountainSpeedCancel159g?.(p);
        this.state23(p).attackSeq++;
        if (Math.abs(u.z - p.z) > 0.01) p.face = u.z >= p.z ? 1 : -1;
        let count = f === 'caster' && e ? c.e.caster.hits : f === 'guard' && q ? (c.q.guard.hits ?? 2) : 1,
            mul =
                f === 'caster' && e
                    ? c.e.caster.hit[ix(p, 1)]
                    : f === 'guard' && q
                      ? c.q.guard.hit[ix(p, 0)]
                      : f === 'medic' && r
                        ? c.r.medic.shot
                        : 1;
        this.emit({
            type: 'attack',
            hero: 'amiya',
            form: f,
            from: p.id,
            to: u.id,
            slot,
            x: u.x,
            z: u.z,
            ox: from.x,
            oz: from.z,
            team: p.team,
            flight40: flight,
            hits: count,
            attackDuration153: p.attackDuration153,
            attackMoveUntil153: p.attackMoveUntil153,
        });
        const interval = (f === 'guard' ? c.q.guard.hitInterval : c.e.caster.hitInterval) ?? 0.06;
        for (let j = 0; j < count; j++) {
            let target = u;
            if (f === 'caster' && e && j > 0) {
                const list = this.enemies(p, p.range).filter(a => !['tower', 'base'].includes(a.kind));
                if (list.length) target = list[(s.seq + j) % list.length];
            }
            const list = count === 1 ? targets : [target];
            for (const target of list) {
                this.amiyaEvent1512(p, 'projectile', {
                    form: f,
                    slot,
                    variant: r ? 'r' : e ? 'e' : 'normal',
                    to: target.id,
                    x: target.x,
                    z: target.z,
                    ox: from.x,
                    oz: from.z,
                    flight,
                    delay: j * interval,
                    hit: j,
                });
                this.pending13.push({
                    at: this.t + flight + j * interval,
                    flying195: p.range > 9 ? this.projectileMeta195(p, target, flight, null, j * interval) : null,
                    run: () => {
                        if (!p.alive || state(p).life !== life || !target.alive) return;
                        const basic = p.basic23;
                        p.basic23 = true;
                        let dealt = 0;
                        try {
                            dealt = this.amiyaHit1512(
                                p,
                                target,
                                n * mul,
                                r && (f === 'caster' || f === 'medic'),
                                null,
                                life
                            );
                        } finally {
                            p.basic23 = basic;
                        }
                        if (dealt <= 0) return;
                        this.fire23?.(p, target);
                        this.amiyaEvent1512(p, 'attackHit', {
                            form: f,
                            slot,
                            to: target.id,
                            x: target.x,
                            z: target.z,
                            hit: j,
                            n: Math.round(dealt),
                        });
                        if (f === 'medic' && !['tower', 'base'].includes(target.kind)) {
                            const hurt = friends(this, p, this.amiyaRange1512(p))
                                    .filter(a => a.hp < a.maxHp)
                                    .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp),
                                ally = hurt[0];
                            if (ally) {
                                const healed = this.heal(
                                    ally,
                                    dealt *
                                        (target.kind === 'hero'
                                            ? (SkillKit.talent(this, p, 1).heroHealRatio ?? 0.5)
                                            : (SkillKit.talent(this, p, 1).unitHealRatio ?? 0.25)),
                                    p,
                                    'ability',
                                    slot < 0 ? null : slot
                                );
                                if (healed > 0) {
                                    this.support23?.(p, ally, healed);
                                    this.amiyaEvent1512(p, 'heal', {
                                        to: ally.id,
                                        x: ally.x,
                                        z: ally.z,
                                        n: Math.round(healed),
                                    });
                                    this.amiyaRelay1512(p, ally, 'heal');
                                }
                            }
                            if (q)
                                for (const a of friends(this, p, c.q.medic.radius ?? 10)) {
                                    const healed = this.heal(a, n * c.q.medic.heal[ix(p, 0)], p, 'ability', 0);
                                    if (healed > 0) {
                                        this.support23?.(p, a, healed);
                                        this.amiyaEvent1512(p, 'heal', {
                                            slot: 0,
                                            to: a.id,
                                            x: a.x,
                                            z: a.z,
                                            n: Math.round(healed),
                                        });
                                        this.amiyaRelay1512(p, a, 'heal');
                                    }
                                }
                        }
                    },
                });
            }
        }
        s.seq++;
        return true;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...args) {
        if (is(u) && state(u).rInvulnerable > this.t) return 0;
        const hp = u?.hp,
            was = u?.alive,
            r = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args);
        if (!is(p) || !was || u.hp >= hp) return r;
        const s = state(p),
            mana = SkillKit.talent(this, p);
        if (this.t - s.lastMana >= (mana.triggerInterval ?? 0.5) - 1e-8) {
            p.mp = Math.min(p.maxMp, p.mp + (mana.mana ?? 2) + (mana.manaPerLevel ?? 0.15) * p.level);
            s.lastMana = this.t;
        }
        if (!u.alive && !u.noBounty149f)
            p.mp = Math.min(p.maxMp, p.mp + (u.kind === 'hero' ? (mana.heroMana ?? 20) : (mana.unitMana ?? 5)));
        if (slot === 0 || slot === 1 || (p.basic23 && (s.qEnd > this.t || s.eEnd > this.t)))
            this.amiyaRelay1512(p, u, 'damage');
        if (!u.alive && u.kind === 'hero' && s.form === 'guard' && s.rInvulnerable > this.t) {
            s.rKills = Math.min(v(this).r.guard.killCap ?? 3, s.rKills + 1);
            this.stats(p);
        }
        return r;
    };
    P.skill = function (p, i, point) {
        if (!is(p)) return O.skill.call(this, p, i, point);
        const s = state(p);
        if (
            !can(p) ||
            s.cast ||
            s.fatigueUntil > this.t ||
            s.rInvulnerable > this.t ||
            p.air149y?.until > this.t ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !p.skillLv?.[i] ||
            p.skillCd[i] > 1e-8 ||
            s.rEnd > this.t
        )
            return false;
        const c = v(this),
            f = s.form,
            sk = this.c.heroes.amiya.forms1512[f].skills[i],
            rank = ix(p, i);
        if (p.mp < sk.mana || (i === 2 && (s.qEnd > this.t || s.eEnd > this.t))) return false;
        let pt = validPoint(point) ? { x: point.x, z: point.z } : { x: p.x + p.face * 5, z: p.z },
            target = null;
        if (f === 'guard' && i === 2) {
            const dx = pt.x - p.x,
                dz = pt.z - p.z,
                len = Math.hypot(dx, dz) || 1,
                list = this.enemies(p, this.range149k(p, c.r.guard.range)).filter(
                    a =>
                        !['tower', 'base', 'minion', 'construct', 'sentry'].includes(a.kind) &&
                        (a.kind === 'hero' || a.kind === 'camp' || a.boss23) &&
                        ((a.x - p.x) * dx + (a.z - p.z) * dz) / Math.max(0.001, D(a, p) * len) >=
                            (c.r.guard.minimumAimCosine ?? -0.15)
                );
            target = list.sort(
                (a, b) => (a.kind === 'hero' ? 0 : 1) - (b.kind === 'hero' ? 0 : 1) || a.hp / a.maxHp - b.hp / b.maxHp
            )[0];
            if (!target) return false;
            pt = { x: target.x, z: target.z };
        }
        if (i === 1 && f === 'medic') {
            const len = D(p, pt),
                range = this.range149k(p, c.e.medic.range);
            if (len > range) pt = { x: p.x + ((pt.x - p.x) * range) / len, z: p.z + ((pt.z - p.z) * range) / len };
            if (!this.nav.inside149h(pt.x, pt.z)) return false;
        }
        p.mp -= sk.mana;
        p.skillCd[i] = (c[['qCd', 'eCd', 'rCd'][i]][rank] * 100) / (100 + Math.max(0, p.haste || 0));
        this.cancelRecall(p, '技能中断');
        this.fountainSpeedCancel159g?.(p);
        p.target = null;
        p.dest = null;
        p.path = null;
        p.attackUntil = 0;
        p.attackMoveUntil153 = 0;
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        this.state23(p).attackSeq++;
        const life = s.life;
        if (i === 0) {
            s.qEnd = this.t + c.q[f].duration;
            this.stats(p);
        }
        if (i === 1 && f === 'caster') {
            s.eEnd = this.t + c.e.caster.duration;
            this.stats(p);
        }
        if (i === 1 && f === 'guard') {
            const spec = c.e.guard,
                old = { x: p.x, z: p.z },
                len = D(old, pt) || 1,
                range = this.range149k(p, spec.range),
                raw = {
                    x: old.x + ((pt.x - old.x) / len) * Math.min(len, range),
                    z: old.z + ((pt.z - old.z) / len) * Math.min(len, range),
                },
                end = this.nav.resolve(raw.x, raw.z);
            p.x = end.x;
            p.z = end.z;
            pt = end;
            for (const u of this.enemies(p, range + spec.width, old, true)) {
                if (['tower', 'base'].includes(u.kind) || lineDistance(u, old, end) > this.range149k(p, spec.width))
                    continue;
                this.damage(p, u, spec.base[rank] + p.ad * spec.ad + (p.ap || 0) * spec.ap, true, false, 1);
                if (u.alive) {
                    u.slow = Math.max(u.slow || 0, spec.slowDuration ?? 1.2);
                    u.slowPct23 = Math.max(u.slowPct23 || 0, spec.slow ?? 0.3);
                }
                if (u.kind === 'hero') s.hasteEnd = this.t + (spec.hasteDuration ?? 2);
            }
        }
        if (i === 1 && f === 'medic') {
            const spec = c.e.medic,
                amount = spec.base[rank] + p.ad * spec.ad + (p.ap || 0) * spec.ap;
            for (let j = 0; j < spec.pulses; j++)
                this.pending13.push({
                    at: this.t + j * (spec.interval ?? 1),
                    run: () => {
                        if (!p.alive || state(p).life !== life) return;
                        for (const a of friends(this, p, this.range149k(p, spec.radius), pt)) {
                            const heal = this.heal(a, amount, p, 'ability', 1);
                            if (heal > 0) {
                                this.support23?.(p, a, heal);
                                this.amiyaEvent1512(p, 'heal', {
                                    slot: 1,
                                    to: a.id,
                                    x: a.x,
                                    z: a.z,
                                    n: Math.round(heal),
                                });
                                this.amiyaRelay1512(p, a, 'heal');
                            }
                        }
                        this.amiyaEvent1512(p, 'pulse', { slot: 1, x: pt.x, z: pt.z, radius: spec.radius });
                    },
                });
            for (const u of this.enemies(p, spec.radius, pt)) {
                u.slow = Math.max(u.slow || 0, spec.slowDuration ?? 1.2);
                u.slowPct23 = Math.max(u.slowPct23 || 0, spec.slow ?? 0.25);
                this.recordHeroDebuff170(p, u, spec.slowDuration ?? 1.2, spec.slow ?? 0.25);
            }
        }
        if (i === 2) {
            s.rEnd = this.t + (f === 'guard' ? c.r.guard.duration : c.r.duration[rank]);
            s.rKills = 0;
            s.medicRAd = 0;
            if (f === 'caster') {
                this.stats(p);
                this.shield23(p, p, p.maxHp * c.r.caster.shield, c.r.duration[rank], 2);
            }
            if (f === 'medic') {
                const spec = c.r.medic,
                    targets = this.enemies(p, this.range149k(p, spec.range)).filter(
                        a => !['tower', 'base'].includes(a.kind)
                    );
                s.medicRAd =
                    Math.min(spec.heroCap ?? 5, targets.filter(a => a.kind === 'hero').length) *
                    (spec.attackPerHero ?? 0.05);
                this.stats(p);
                for (const u of targets) {
                    this.damage(p, u, spec.base[rank] + p.ad * spec.ad + (p.ap || 0) * spec.ap, true, false, 2);
                    if (u.alive) {
                        u.slow = Math.max(u.slow || 0, spec.slowDuration ?? 2.5);
                        u.slowPct23 = Math.max(u.slowPct23 || 0, spec.slow ?? 0.35);
                        u.amiyaSlowAttack1512 = {
                            end: this.t + (spec.slowDuration ?? 2.5),
                            value: spec.attackSlow ?? 0.25,
                        };
                    }
                }
            }
            if (f === 'guard') {
                const spec = c.r.guard,
                    sequence = SkillKit.sequence(
                        {
                            tickCount: spec.tickCount ?? 10,
                            windup: spec.cast,
                            interval: spec.interval,
                            duration: spec.duration,
                        },
                        this.t
                    );
                s.rInvulnerable = sequence.firstAt + spec.interval * sequence.tickCount;
                s.rTarget = target.id;
                for (let j = 0; j < sequence.tickCount; j++)
                    this.pending13.push({
                        at: SkillKit.at(sequence, j),
                        run: () => {
                            if (!p.alive || state(p).life !== life || s.rEnd <= this.t) return;
                            let u = this.units.find(a => a.id === s.rTarget && a.alive && a.team !== p.team);
                            if (!u) {
                                u = this.enemies(p, spec.retargetRadius ?? 7)
                                    .filter(a => !['tower', 'base', 'minion', 'construct', 'sentry'].includes(a.kind))
                                    .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0];
                                if (u) s.rTarget = u.id;
                            }
                            if (!u) return;
                            const end = this.nav.resolve(u.x + (p.x >= u.x ? 1 : -1) * (spec.landingOffset ?? 2), u.z);
                            p.x = end.x;
                            p.z = end.z;
                            const last = SkillKit.final(sequence, j),
                                amount = last
                                    ? spec.final[rank] + p.ad * spec.finalAd + (p.ap || 0) * spec.finalAp
                                    : spec.small[rank] + p.ad * spec.smallAd + (p.ap || 0) * spec.smallAp;
                            this.amiyaHit1512(p, u, amount, last || s.rKills > 0, 2, life);
                            this.amiyaEvent1512(p, 'slash', { slot: 2, to: u.id, x: u.x, z: u.z, hit: j, last });
                        },
                    });
            }
        }
        this.emit({
            type: 'skill',
            hero: 'amiya',
            form: f,
            from: p.id,
            slot: i,
            x: pt.x,
            z: pt.z,
            ox: p.x,
            oz: p.z,
            team: p.team,
        });
        this.amiyaEvent1512(p, 'cast', {
            slot: i,
            x: pt.x,
            z: pt.z,
            duration:
                i === 0
                    ? c.q[f].duration
                    : i === 1 && f === 'caster'
                      ? c.e.caster.duration
                      : i === 2
                        ? s.rEnd - this.t
                        : 0,
        });
        return true;
    };
    P.intent = function (id, cmd, ...args) {
        const p = this.players.find(a => a.id === id);
        if (is(p)) {
            if (cmd?.type === 'amiyaShift1512') return this.amiyaShift1512(p, cmd.form);
            if (
                (state(p).cast || state(p).rInvulnerable > this.t || state(p).fatigueUntil > this.t) &&
                ['attack', 'summon', 'heal', 'recall'].includes(cmd?.type)
            )
                return false;
        }
        return O.intent.call(this, id, cmd, ...args);
    };
    for (const k of ['move', 'navigate'])
        P[k] = function (p, ...args) {
            if (is(p) && (state(p).cast || state(p).rInvulnerable > this.t || state(p).fatigueUntil > this.t))
                return false;
            return O[k].call(this, p, ...args);
        };
    P.tick = function (dt = 0.05) {
        if (this.result) return O.tick.call(this, dt);
        for (const p of this.players)
            if (is(p)) {
                const s = state(p);
                s.shiftCd = Math.max(0, s.shiftCd - dt);
                s.unlocked = !!p.skillLv[2] && p.level >= (SkillKit.talent(this, p, 1).unlockLevel ?? 6);
                if (!p.alive && s.wasAlive) {
                    s.wasAlive = false;
                    s.life++;
                    s.cast = null;
                    s.qEnd = 0;
                    s.eEnd = 0;
                    s.rEnd = 0;
                    s.rInvulnerable = 0;
                    s.relay = null;
                    s.fatigueUntil = 0;
                }
                if (p.alive && !s.wasAlive) {
                    s.wasAlive = true;
                    s.form = 'caster';
                    s.cast = null;
                    this.stats(p);
                }
                if (s.cast && (p.stun > 0 || p.air149y?.until > this.t || !p.alive)) {
                    const old = s.cast;
                    s.cast = null;
                    if (p.alive)
                        p.mp = Math.min(p.maxMp, p.mp + v(this).shift.mana * (v(this).shift.cancelRefund ?? 0.5));
                    s.shiftCd = Math.min(s.shiftCd, v(this).shift.cancelCooldown ?? 6);
                    this.amiyaEvent1512(p, 'shiftCancel', { toForm: old.to });
                }
                if (s.cast && s.cast.end <= this.t + dt) {
                    const old = s.cast;
                    s.cast = null;
                    s.form = old.to;
                    s.qEnd = 0;
                    s.eEnd = 0;
                    s.relay = { from: old.from, end: this.t + dt + v(this).shift.relayDuration, used: false };
                    this.stats(p);
                    p.hp = Math.min(p.maxHp, p.hp);
                    this.amiyaEvent1512(p, 'shiftEnd', { fromForm: old.from, toForm: old.to, relay: old.from });
                }
                if (s.cast || s.rInvulnerable > this.t) {
                    p.input = { x: 0, z: 0 };
                    p.dest = null;
                    p.path = null;
                    p.goal = null;
                    p.attackUntil = 0;
                    if (s.rInvulnerable > this.t) {
                        p.stun = 0;
                        p.root23 = 0;
                    }
                }
                if (s.qEnd && s.qEnd <= this.t + dt) {
                    s.qEnd = 0;
                    this.stats(p);
                }
                if (s.eEnd && s.eEnd <= this.t + dt) {
                    s.eEnd = 0;
                    s.fatigueUntil = this.t + dt + v(this).e.caster.fatigue;
                    this.stats(p);
                }
                if (s.rEnd && s.rEnd <= this.t + dt) {
                    s.rEnd = 0;
                    s.rInvulnerable = 0;
                    if (s.form === 'caster') {
                        s.fatigueUntil = this.t + dt + v(this).r.caster.fatigue;
                        s.postFatigueSlow =
                            this.t + dt + v(this).r.caster.fatigue + (v(this).r.caster.slowDuration ?? 2);
                    }
                    this.stats(p);
                }
                if (s.hasteEnd > this.t) p.amiyaHaste1512 = true;
                else delete p.amiyaHaste1512;
            }
        const out = O.tick.call(this, dt);
        const interval = this.c.heroes.amiya?.mechanics1512?.r?.medic?.regenInterval ?? 0.25;
        this.amiyaPulse1512 = (this.amiyaPulse1512 || 0) + dt;
        while (interval > 0 && this.amiyaPulse1512 >= interval - 1e-8) {
            this.amiyaPulse1512 = Math.max(0, this.amiyaPulse1512 - interval);
            for (const a of this.players.filter(p => p.alive)) {
                let rate = 0,
                    owner = null;
                for (const p of this.players) {
                    if (!is(p) || !p.alive || p.team !== a.team) continue;
                    const s = state(p);
                    if (s.form === 'medic' && s.rEnd >= this.t - 1e-8 && D(p, a) <= v(this).r.medic.range) {
                        const n = v(this).r.medic.regen[ix(p, 2)];
                        if (n > rate) {
                            rate = n;
                            owner = p;
                        }
                    }
                }
                if (rate) this.heal(a, a.maxHp * rate * interval, owner, 'regen');
            }
        }
        for (const p of this.players)
            if (is(p) && p.alive) {
                const s = state(p);
                p.range = this.amiyaRange1512(p);
                if (s.postFatigueSlow > this.t && s.fatigueUntil <= this.t) {
                    p.slow = Math.max(p.slow || 0, v(this).r.caster.slowRefresh ?? 0.1);
                    p.slowPct23 = Math.max(p.slowPct23 || 0, v(this).r.caster.slow ?? 0.35);
                }
                if (s.relay?.end <= this.t) s.relay = null;
            }
        return out;
    };
    const amiyaStats1512 = P.stats;
    P.stats = function (p) {
        const out = amiyaStats1512.call(this, p);
        if (is(p) && state(p).hasteEnd > this.t)
            p.speed = Math.min(this.balance.moveCap || 28, p.speed * (1 + (v(this).e.guard.moveBonus ?? 0.15)));
        return out;
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        for (const row of out.units) {
            const p = SnapshotIndex173.find(this, 'units', row.id);
            if (!is(p)) continue;
            const s = state(p);
            row.amiya1512 = {
                form: s.form,
                unlocked: s.unlocked,
                shiftCd: s.shiftCd,
                shifting: !!s.cast,
                channelRemaining: s.cast ? Math.max(0, s.cast.end - this.t) : 0,
                cast: s.cast ? { ...s.cast, remaining: Math.max(0, s.cast.end - this.t) } : null,
                qRemaining: Math.max(0, s.qEnd - this.t),
                eRemaining: Math.max(0, s.eEnd - this.t),
                rRemaining: Math.max(0, s.rEnd - this.t),
                invulnerable: Math.max(0, s.rInvulnerable - this.t),
                fatigue: Math.max(0, (s.fatigueUntil || 0) - this.t),
                relay:
                    s.relay && !s.relay.used
                        ? { from: s.relay.from, remaining: Math.max(0, s.relay.end - this.t) }
                        : null,
            };
        }
        return out;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        const s = state(p);
        if (p.alive) {
            const allies = friends(this, p, 18).filter(a => a !== p && a.hp / a.maxHp < 0.6),
                near = this.enemies(p, 16).filter(a => a.kind === 'hero');
            if (s.unlocked && !s.cast && s.shiftCd <= 0 && !s.rEnd && !s.qEnd && !s.eEnd) {
                if (allies.length && s.form !== 'medic') this.amiyaShift1512(p, 'medic');
                else if (!allies.length && near.some(a => D(a, p) < 7) && p.hp / p.maxHp > 0.55 && s.form !== 'guard')
                    this.amiyaShift1512(p, 'guard');
                else if (!allies.length && !near.some(a => D(a, p) < 8) && s.form !== 'caster')
                    this.amiyaShift1512(p, 'caster');
            }
            if (s.form === 'medic' && allies.length) {
                this.skill(p, 1, allies[0]);
                if (near.length) this.skill(p, 2, p);
            } else if (near.length) {
                if (near.length >= 2 || near.some(a => a.hp / a.maxHp < 0.3)) this.skill(p, 2, near[0]);
                if (s.form === 'guard' && D(p, near[0]) > p.range) this.skill(p, 1, near[0]);
                this.skill(p, 0, p);
                if (s.form === 'caster') this.skill(p, 1, p);
            }
        }
        return O.ai.call(this, p, dt);
    };
}
