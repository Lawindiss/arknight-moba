(function installEW195(Match) {
    const P = Match.prototype;
    if (P.ewInstalled195) return;
    Object.defineProperty(P, 'ewInstalled195', { value: true });
    const O = {};
    for (const name of [
        'stats',
        'skill',
        'tick',
        'damage',
        'snapshot',
        'emit',
        'ai',
        'visionSources',
        'heroDeathSource170',
        'spawnShadow154',
        'shadows154',
    ])
        O[name] = P[name];
    const EPS = 1e-7,
        is = p => p?.kind === 'hero' && p.hero === 'wisdel';
    const distance = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);
    const cooldown = (p, n) => (n * 100) / (100 + Math.max(0, p.haste || 0));
    const blocked = (m, p) =>
        !p?.alive ||
        p.stun > 0 ||
        p.silence23 > 0 ||
        p.suppress23 > 0 ||
        p.air149y?.until > m.t ||
        p.timeEnd159F?.until > m.t ||
        p.shop160?.stasis > m.t;
    function rules(m) {
        const r = m.c.heroes.wisdel.mechanics195;
        if (!r?.finalized) throw Error('EW195 requires the finalized explicit rules metadata');
        return r;
    }
    function state(m, p) {
        if (!p.ew195) {
            const r = rules(m);
            p.ew195 = {
                version: 195,
                life: 1,
                wasAlive: p.alive !== false,
                counter: 0,
                lastAttack: null,
                reserveQuarters: 0,
                qCharges: r.q.charges,
                qRecharge: 0,
                eUntil: 0,
                eSerial: 0,
                r: null,
                shotSequence: 0,
                volleySequence: 0,
            };
        }
        return p.ew195;
    }
    function event(m, p, action, extra = {}) {
        const s = state(m, p);
        m.emit({
            type: 'ew195',
            action,
            from: p.id,
            owner: p.id,
            hero: 'wisdel',
            actor: p.id,
            life195: s.life,
            x: p.x,
            z: p.z,
            ...extra,
        });
    }
    function alive(m, p, life) {
        return is(p) && p.alive && state(m, p).life === life;
    }
    function shadows(m, p) {
        const life = state(m, p).life;
        return m.units.filter(
            u =>
                u.alive && u.ewShadow195 && u.owner === p.id && u.ewOwnerLife195 === life && u.ewExpires195 > m.t + EPS
        );
    }
    /* PERF206_SHADOW_GUARD_BEGIN */ function shadowValid(m, u) {
        if (!(u.alive && u.ewShadow195 && u.ewExpires195 > m.t + EPS)) return null;
        const p = m.players.find(p => p.id === u.owner);
        return alive(m, p, u.ewOwnerLife195) ? p : null;
    } /* PERF206_SHADOW_GUARD_END */
    function legal(m, p, u, origin = p, range = p.range) {
        return (
            u?.alive &&
            u.team !== p.team &&
            !u.chess23 &&
            !m.structureLockP0(u) &&
            !m.schwarzUntargetable149m?.(u) &&
            ((origin === p && m.committedBasic188(p, u)) || distance(origin, u) <= range + 1 + EPS) &&
            m.visible(p.team, u) &&
            (origin === p && (u.kind === 'tower' || u.kind === 'base')
                ? m.ewStructureLine254(origin, u, u)
                : m.clearLine23(origin, u))
        );
    }
    function killQuarter(m, p, u) {
        const r = SkillKit.slot(m, p, 2);
        if (u.noBounty149f) return 0;
        if (u.kind === 'hero') return r.majorKillQuarters;
        if (u.kind === 'camp' || u.kind === 'crab')
            return ['red', 'blue'].includes(u.camp) || u.boss23 || u.epic163
                ? r.majorKillQuarters
                : r.minorKillQuarters;
        return u.kind === 'minion' && !u.costElite ? r.minorKillQuarters : 0;
    }
    function addReserve(m, p, u, reason = 'kill') {
        const s = state(m, p),
            amount = killQuarter(m, p, u);
        if (!p.alive || !amount || s.r?.until > m.t + EPS || m.ewNoReserve195 === p.id) return 0;
        const before = s.reserveQuarters;
        s.reserveQuarters = Math.min(SkillKit.slot(m, p, 2).ammoCap * 4, Math.max(0, before + amount));
        if (s.reserveQuarters !== before)
            event(m, p, 'reserve', {
                reason,
                target: u.id,
                quarters: s.reserveQuarters,
                delta: s.reserveQuarters - before,
            });
        return s.reserveQuarters - before;
    }
    function removeShadow(m, p, u, reason) {
        if (!u?.alive) return;
        u.alive = false;
        u.hp = 0;
        u.respawn = 0;
        event(m, p, 'shadowEnd', { actor: u.id, source: 'shadow', reason });
    }
    function endE(m, p, reason) {
        const s = state(m, p);
        if (s.eUntil <= 0) return;
        s.eUntil = 0;
        s.eSerial++;
        delete p.buffs.wisdel1;
        event(m, p, 'eEnd', { reason });
    }
    function endR(m, p, reason) {
        const s = state(m, p),
            r = s.r;
        if (!r) return;
        s.r = null;
        delete p.buffs.wisdel2;
        p.skillCd[2] = cooldown(
            p,
            rules(m).r.secondsPerRound * r.startedRounds * SkillKit.slot(m, p, 2).cooldownMultipliers[rank(p, 2)]
        );
        event(m, p, 'rEnd', { reason, unusedAmmo: r.ammo, quarters: s.reserveQuarters, cooldown: p.skillCd[2] });
        m.stats(p);
    }
    function death(m, p, reason) {
        const s = state(m, p);
        if (!s.wasAlive) return;
        for (const u of shadows(m, p)) removeShadow(m, p, u, reason);
        // Invalidate legacy Good Gift's delayed aftershock as well as new flights.
        if (p.legacy154) p.legacy154.life = (p.legacy154.life || 0) + 1;
        s.wasAlive = false;
        s.life++;
        s.counter = 0;
        s.lastAttack = null;
        endE(m, p, reason);
        endR(m, p, reason);
    }
    function counter(m, p) {
        const s = state(m, p);
        if (s.lastAttack !== null && m.t - s.lastAttack >= SkillKit.talent(m, p, 1).resetDelay - EPS) s.counter = 0;
        const fifth = s.counter >= SkillKit.talent(m, p, 1).attackCount - 1;
        s.counter = fifth ? 0 : s.counter + 1;
        s.lastAttack = m.t;
        return fifth;
    }

    P.ewRules195 = function () {
        return rules(this);
    };
    P.ewState195 = function (p) {
        return state(this, p);
    };
    P.ewShadows195 = function (p) {
        return shadows(this, p);
    };
    P.ewShadowOwner195 = function (u) {
        return shadowValid(this, u);
    };
    P.ewEmit195 = function (p, action, extra) {
        return event(this, p, action, extra);
    };
    P.ewCounterLaunch195 = function (p) {
        return counter(this, p);
    };
    P.ewReserveKill195 = function (p, u, reason) {
        return addReserve(this, p, u, reason);
    };
    P.ewLifeAlive195 = function (p, life) {
        return alive(this, p, life);
    };
    P.ewLegalTarget195 = function (p, u, origin, range) {
        return legal(this, p, u, origin, range);
    };
    P.emit = function (e) {
        const c = this.ewHitContext195;
        if (c && e?.type === 'hit' && e.from === c.actor && e.to === c.target && e.slot !== 3)
            Object.assign(e, {
                ew195: true,
                fifth: c.fifth,
                source: c.source,
                shotId: c.shotId,
                projectileId: c.shotId,
                volleyId: c.volleyId,
                ewActor195: c.actor,
                ownerID: c.owner,
            });
        return O.emit.call(this, e);
    };

    // Legacy creator/follower/8%-coattack/30%-reduction are isolated. The renderer
    // marker on a new stationary Q entity is not a license to re-enter old AI.
    P.spawnShadow154 = function (p, ...args) {
        return is(p) ? null : O.spawnShadow154.call(this, p, ...args);
    };
    P.shadows154 = function (p, ...args) {
        return is(p) ? [] : O.shadows154.call(this, p, ...args);
    };

    function active(m, p) {
        const s = state(m, p);
        if (s.eUntil > 0 && s.eUntil <= m.t + EPS) endE(m, p, 'expired');
        if (s.r && s.r.until <= m.t + EPS) endR(m, p, 'expired');
        return s;
    }
    function rank(p, i) {
        return Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv[i] || 1) - 1));
    }
    function qCycle(m, p) {
        return cooldown(p, rules(m).q.cd[rank(p, 0)]);
    }
    function gate(m, p, i) {
        const s = state(m, p);
        if (blocked(m, p)) return 'blocked';
        if (!p.skillLv[i]) return 'unlearned';
        if (i === 2 && s.r) return null;
        if (i === 1 && s.r) return 'r-active';
        if (i === 1 && s.eUntil > m.t + EPS) return null;
        if (i === 0) {
            if (s.qCharges <= 0) return 'charges';
            if (shadows(m, p).length >= SkillKit.slot(m, p, 0).summonCap) return 'shadow-limit';
        } else if (p.skillCd[i] > EPS) return 'cooldown';
        if (i === 2 && s.reserveQuarters < 4) return 'ammo';
        if (p.mp < rules(m)[['q', 'e', 'r'][i]].mana) return 'mana';
        return null;
    }
    function serialize(m, p) {
        const s = state(m, p),
            remaining =
                s.counter && s.lastAttack !== null
                    ? Math.max(0, SkillKit.talent(m, p, 1).resetDelay - (m.t - s.lastAttack))
                    : 0;
        const qReason = gate(m, p, 0),
            eReason = gate(m, p, 1),
            rReason = gate(m, p, 2);
        return {
            version: 195,
            life: s.life,
            counter: remaining > EPS ? s.counter : 0,
            counterRemaining: remaining,
            reserveQuarters: s.reserveQuarters,
            reserveMaxQuarters: SkillKit.slot(m, p, 2).ammoCap * 4,
            Ractive: !!s.r,
            Rremaining: s.r ? Math.max(0, s.r.until - m.t) : 0,
            Rammo: s.r?.ammo || 0,
            Eactive: s.eUntil > m.t + EPS,
            Eremaining: Math.max(0, s.eUntil - m.t),
            skillCd: p.skillCd.slice(),
            q: {
                charges: s.qCharges,
                maxCharges: rules(m).q.charges,
                rechargeRemaining: s.qRecharge,
                cycle: qCycle(m, p),
                canCast: qReason === null,
                reason: qReason,
            },
            e: { canCast: eReason === null, reason: eReason, canCancel: s.eUntil > m.t + EPS && !s.r },
            r: { canCast: rReason === null, reason: rReason, canCancel: !!s.r },
            shadows: shadows(m, p).map(u => ({
                id: u.id,
                x: u.x,
                z: u.z,
                hp: u.hp,
                maxHp: u.maxHp,
                remaining: Math.max(0, u.ewExpires195 - m.t),
                empowered: !!u.ewEmpowered195,
                range: u.range,
                ownerLife: u.ewOwnerLife195,
            })),
        };
    }
    P.ewSnapshot195 = function (p) {
        return serialize(this, p);
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (is(p)) {
            const s = state(this, p);
            p.atkCd = 1 / Math.max(0.25, p.as);
            if (s.r?.until > this.t + EPS) {
                const r = SkillKit.slot(this, p, 2);
                p.speed *= r.speedMultiplier;
                p.atkCd *= r.attackIntervalMultiplier;
            } else if (s.eUntil > this.t + EPS) p.atkCd *= SkillKit.slot(this, p, 1).attackIntervalMultiplier;
        }
        return out;
    };
    P.ewSpawnShadow195 = function (p, point) {
        const q = SkillKit.slot(this, p, 0),
            s = state(this, p),
            u = this.add({
                id: 'ew195-shadow-' + ++this.seq,
                kind: 'summon',
                wisShadow154: true,
                ewShadow195: true,
                owner: p.id,
                team: p.team,
                name: '魂灵之影',
                x: point.x,
                z: point.z,
                maxHp: (this.hexNativeAttribute208?.(p, 'maxHp') ?? p.maxHp) * q.summonHealthRatio,
                armor: 0,
                mr: 0,
                ad: (this.hexNativeAttribute208?.(p, 'ad') ?? p.ad) * rules(this).q.damage[rank(p, 0)],
                as: (this.hexNativeAttribute208?.(p, 'as') ?? p.as) * q.summonAttackSpeedRatio,
                range: p.range * q.summonRangeRatio,
                items: [],
                buffs: {},
                speed: 0,
                cd: 0,
                respawn: 0,
                noBounty149f: true,
                ewOwnerLife195: s.life,
                ewExpires195: this.t + q.duration,
                ewEmpowered195: false,
                ewShot195: 0,
            });
        event(this, p, 'shadowSpawn', {
            actor: u.id,
            source: 'shadow',
            x: u.x,
            z: u.z,
            expires: u.ewExpires195,
            ownerLife: s.life,
        });
        return u;
    };
    P.ewSkill195 = function (p, i, point) {
        const s = active(this, p),
            r = rules(this);
        if (gate(this, p, i) !== null) return false;
        if (i === 2 && s.r) {
            if (this.ewAI195 === p.id) return false;
            endR(this, p, 'manual');
            return true;
        }
        if (i === 1 && s.eUntil > this.t + EPS) {
            if (this.ewAI195 === p.id) return false;
            endE(this, p, 'manual');
            this.stats(p);
            return true;
        }
        let q;
        if (i === 0) {
            if (
                !Number.isFinite(point?.x) ||
                !Number.isFinite(point?.z) ||
                distance(p, point) > p.range + EPS ||
                !this.nav.walkClear24(point.x, point.z) ||
                (this.nav.inside149h && !this.nav.inside149h(point.x, point.z))
            )
                return false;
            q = { x: point.x, z: point.z };
        }
        p.mp -= r[['q', 'e', 'r'][i]].mana;
        this.cancelRecall(p, '施法');
        p.anim = 'attack';
        p.animUntil = this.t + 0.35;
        if (i === 0) {
            s.qCharges--;
            if (s.qRecharge <= EPS) s.qRecharge = qCycle(this, p);
            p.skillCd[0] = s.qCharges ? 0 : s.qRecharge;
            this.ewSpawnShadow195(p, q);
        }
        if (i === 1) {
            const e = SkillKit.slot(this, p, 1);
            s.eUntil = this.t + e.duration;
            s.eSerial++;
            p.skillCd[1] = cooldown(p, r.e.cd[rank(p, 1)]);
            p.buffs.wisdel1 = { t: e.duration, duration: e.duration, slot: 1 };
            for (const u of shadows(this, p))
                if (distance(u, p) <= p.range + EPS) {
                    this.heal(u, u.maxHp * e.summonHealRatio, p, 'ability', 1);
                    u.ewExpires195 = this.t + SkillKit.slot(this, p, 0).duration;
                    u.ewEmpowered195 = true;
                }
            event(this, p, 'eStart', { duration: e.duration });
        }
        if (i === 2) {
            endE(this, p, 'R');
            const skill = SkillKit.slot(this, p, 2),
                ammo = Math.min(skill.ammoCap, Math.floor(s.reserveQuarters / 4));
            s.r = { until: this.t + skill.duration, ammo, startedRounds: ammo };
            p.skillCd[2] = 0;
            p.buffs.wisdel2 = { t: skill.duration, duration: skill.duration, slot: 2, charges: ammo };
            event(this, p, 'rStart', { duration: skill.duration, ammo, quarters: s.reserveQuarters });
        }
        this.stats(p);
        this.emit({ type: 'skill', from: p.id, hero: p.hero, team: p.team, slot: i, x: q?.x ?? p.x, z: q?.z ?? p.z });
        return true;
    };
    function packet(m, p, source, u, n, slot, volley, primary, impact) {
        const prior = p.oldBasic154,
            basic = source.basic23,
            extra = source.legacyExtra154,
            credit = m.ewRewardOwner195,
            noReserve = m.ewNoReserve195,
            itemContext = m.basicItem160,
            critContext = m.critContext1517,
            hitContext = m.ewHitContext195;
        const hp = u.hp,
            shield = u.shield || 0,
            seq = m.eventSeq || 0;
        if (source === p) {
            p.oldBasic154 = {
                primary: volley.target,
                rewarded: false,
                ewSkipAftershock195: volley.shared.goodGiftUsed,
                ewVolley195: { id: volley.id, shotId: volley.shotId, life: volley.life, mode: volley.mode },
            };
            source.basic23 = true;
            m.basicItem160 = volley.itemContext;
            m.critContext1517 = volley.critContext;
        } else {
            source.basic23 = false;
            source.legacyExtra154 = true;
            m.ewRewardOwner195 = p;
            m.basicItem160 = null;
            m.critContext1517 = null;
        }
        if (volley.mode === 'R') m.ewNoReserve195 = p.id;
        m.ewHitContext195 = {
            actor: source.id,
            target: u.id,
            owner: p.id,
            fifth: volley.fifth,
            source: source === p ? 'owner' : 'shadow',
            shotId: volley.shotId,
            volleyId: volley.id,
        };
        try {
            m.damage(source, u, n, false, false, slot);
        } finally {
            p.oldBasic154 = prior;
            source.basic23 = basic;
            source.legacyExtra154 = extra;
            m.ewRewardOwner195 = credit;
            m.ewNoReserve195 = noReserve;
            m.basicItem160 = itemContext;
            m.critContext1517 = critContext;
            m.ewHitContext195 = hitContext;
        }
        const hit = m.events.findLast(
            e =>
                e.id > seq &&
                e.type === 'hit' &&
                e.from === source.id &&
                e.to === u.id &&
                (e.n > 0 || e.absorbed171 > 0)
        );
        const landed = u.hp < hp || (u.shield || 0) < shield || !!hit;
        if (landed) {
            if (source === p && primary) volley.shared.goodGiftUsed = true;
            if (volley.fifth && source === p && u.alive) {
                const talent = SkillKit.talent(m, p, 1);
                m.control23(u, 'slow', talent.slowDuration, p);
                u.slowPct23 = Math.max(u.slowPct23 || 0, talent.slow);
                m.recordHeroDebuff170(p, u, talent.slowDuration, talent.slow);
            }
            event(m, p, 'hit', {
                actor: source.id,
                source: source === p ? 'owner' : 'shadow',
                mode: volley.mode,
                shotId: volley.shotId,
                volleyId: volley.id,
                subshot: volley.subshot,
                slot,
                target: u.id,
                centerTarget: volley.target.id,
                primary,
                fifth: volley.fifth,
                x: u.x,
                z: u.z,
                impactX: impact.x,
                impactZ: impact.z,
                n: hit?.n || 0,
                absorbed: hit?.absorbed171 || 0,
            });
        }
        return landed;
    }
    function launch(m, p, source, u, volley, n, slot, radius, fullSplash) {
        if (
            !alive(m, p, volley.life) ||
            (source !== p && !shadowValid(m, source)) ||
            blocked(m, source) ||
            !legal(m, p, u, source, source.range)
        )
            return false;
        const from = { x: source.x, z: source.z },
            at = { x: u.x, z: u.z },
            d = distance(source, u),
            talent = SkillKit.talent(m, p, 1),
            flight = SkillKit.flight(talent, d),
            shot = { ...volley, shotId: p.id + ':' + volley.life + ':' + ++state(m, p).shotSequence };
        // At overlap the target can leave before the first projectile tick.
        const speed = d > EPS ? d / flight : talent.projectileSpeed;
        event(m, p, 'launch', {
            actor: source.id,
            source: source === p ? 'owner' : 'shadow',
            mode: shot.mode,
            projectileId: shot.shotId,
            shotId: shot.shotId,
            volleyId: shot.id,
            subshot: shot.subshot,
            slot,
            target: u.id,
            fifth: shot.fifth,
            flight,
            x: from.x,
            z: from.z,
            tx: at.x,
            tz: at.z,
        });
        if (source === p && shot.subshot === 0)
            m.emit({
                type: 'attack',
                from: p.id,
                to: u.id,
                hero: p.hero,
                slot,
                x: at.x,
                z: at.z,
                flight40: flight,
                ew195: true,
                ewMode195: shot.mode,
                fifth195: shot.fifth,
                fifth: shot.fifth,
                source: 'owner',
                projectileId: shot.shotId,
                volleyId: shot.id,
            });
        source.anim = 'attack';
        source.animUntil = m.t + 0.45;
        if (Math.abs(u.z - source.z) > 0.03) source.face = u.z >= source.z ? 1 : -1;
        (m.ewProjectiles195 || (m.ewProjectiles195 = [])).push({
            id: shot.shotId,
            shotId: shot.shotId,
            ownerID: p.id,
            actor: source.id,
            team: p.team,
            x: from.x,
            z: from.z,
            toID: u.id,
            speed,
            alive: true,
            life: shot.life,
            kind: source === p ? 'ewOwner195' : 'ewShadow195',
            slot,
            updatedAt: m.t,
            origin: from,
            owner: p,
            source,
            target: u,
            volley: shot,
            amount: n,
            radius,
            fullSplash,
        });
        return true;
    }
    function projectiles(m) {
        for (const q of m.ewProjectiles195 || []) {
            if (!q.alive) continue;
            const p = q.owner,
                u = q.target,
                elapsed = m.t - q.updatedAt;
            q.updatedAt = m.t;
            if (!alive(m, p, q.life) || (q.source !== p && !shadowValid(m, q.source)) || !u.alive) {
                q.alive = false;
                continue;
            } /* PR8_RELEASED_EW_BASIC195 */
            const field = m.projectileFields195?.(q) || {},
                factor = Number.isFinite(field.speedFactor) ? Math.max(0, field.speedFactor) : 1;
            if (field.canExist === false) {
                q.alive = false;
                continue;
            }
            if (elapsed <= EPS) continue;
            const d = distance(q, u),
                travel = q.speed * elapsed * factor,
                next =
                    d <= travel + EPS
                        ? { x: u.x, z: u.z }
                        : { x: q.x + ((u.x - q.x) / d) * travel, z: q.z + ((u.z - q.z) / d) * travel };
            if (
                !(q.source === p && (u.kind === 'tower' || u.kind === 'base')
                    ? m.ewStructureLine254(q, next, u)
                    : m.clearLine23(q, next))
            ) {
                q.alive = false;
                continue;
            }
            q.x = next.x;
            q.z = next.z;
            if (d > travel + EPS) continue;
            q.alive = false;
            const impact = { x: u.x, z: u.z },
                targets = q.radius
                    ? m
                          .enemies(p, q.radius, impact, true)
                          .filter(v => m.visible(p.team, v) && m.clearLine23(impact, v))
                    : [u];
            if (!targets.includes(u)) targets.unshift(u);
            for (const v of targets)
                if (v.alive && !v.chess23)
                    packet(
                        m,
                        p,
                        q.source,
                        v,
                        q.amount * (v === u || q.fullSplash ? 1 : 0.5),
                        q.slot,
                        q.volley,
                        v === u,
                        impact
                    );
        }
        m.ewProjectiles195 = (m.ewProjectiles195 || []).filter(q => q.alive);
    }
    P.ewAttack195 = function (p, u) {
        const s = active(this, p);
        if (blocked(this, p) || p.cd > EPS || !legal(this, p, u)) return false;
        const mode = s.r ? 'R' : s.eUntil > this.t + EPS ? 'E' : 'basic';
        if (mode === 'R' && (s.r.ammo <= 0 || s.reserveQuarters < 4)) {
            endR(this, p, 'ammo');
            return false;
        }
        const fifth = counter(this, p),
            interval = p.atkCd;
        const volley = {
            id: p.id + ':' + s.life + ':v' + ++s.volleySequence,
            life: s.life,
            target: u,
            mode,
            fifth,
            subshot: 0,
            shared: { goodGiftUsed: false },
            itemContext: this.basicItem160,
            critContext: this.critContext1517,
        };
        let amount =
            mode === 'R' ? rules(this).r.damage[rank(p, 2)] : mode === 'E' ? rules(this).e.damage[rank(p, 1)] : 1;
        amount *= p.ad * (fifth ? SkillKit.talent(this, p, 1).damageMultiplier : 1);
        if (p.buffs.red) amount += 18;
        const radius =
                mode === 'R' ? SkillKit.slot(this, p, 2).radius : fifth ? SkillKit.talent(this, p, 1).radius : 0,
            slot = mode === 'R' ? 2 : mode === 'E' ? 1 : -1;
        if (mode === 'R') {
            if (s.r.ammo <= 0 || s.reserveQuarters < 4) return false;
            s.r.ammo--;
            s.reserveQuarters -= 4;
            if (p.buffs.wisdel2) p.buffs.wisdel2.charges = s.r.ammo;
        }
        p.cd = interval;
        const ok = launch(this, p, p, u, volley, amount, slot, radius, mode === 'R' || fifth);
        if (!ok) throw Error('EW195 launch passed public legality but failed the same synchronous release check');
        if (mode === 'E') {
            const e = SkillKit.slot(this, p, 1),
                serial = s.eSerial,
                gap = Math.min(e.shotInterval, interval / e.shotIntervalDivisor);
            for (let subshot = 1; subshot < e.shotCount; subshot++)
                this.pending13.push({
                    at: this.t + gap * subshot,
                    run: () => {
                        if (
                            !alive(this, p, volley.life) ||
                            state(this, p).eSerial !== serial ||
                            state(this, p).eUntil <= this.t + EPS ||
                            state(this, p).r
                        )
                            return;
                        launch(this, p, p, u, { ...volley, subshot }, amount, slot, radius, fifth);
                    },
                });
        }
        if (mode === 'R' && s.r.ammo === 0) endR(this, p, 'ammo');
        return true;
    };
    P.heroDeathSource170 = function (source, u) {
        const owner = source?.ewShadow195 ? this.players.find(p => p.id === source.owner) : null;
        return O.heroDeathSource170.call(this, owner || source, u);
    };
    P.damage = function (source, u, n, magic = false, trueDmg = false, ...rest) {
        const was = !!u?.alive,
            owner = is(source) ? source : source?.ewShadow195 ? this.players.find(p => p.id === source.owner) : null;
        const rewarded = this.ewRewardedDeaths195 || (this.ewRewardedDeaths195 = new WeakSet());
        if (was) rewarded.delete(u);
        if (is(u) && !trueDmg)
            n *=
                1 -
                SkillKit.slot(this, u, 0).damageReductionPerSummon *
                    shadows(this, u).filter(v => distance(v, u) <= u.range + EPS).length;
        const out = O.damage.call(this, source, u, n, magic, trueDmg, ...rest);
        if (was && !u.alive && !rewarded.has(u)) {
            rewarded.add(u);
            if (is(u)) death(this, u, 'death');
            if (owner && u.team !== owner.team) addReserve(this, owner, u);
        }
        return out;
    };
    P.visionSources = function (team) {
        return O.visionSources
            .call(this, team)
            .concat(
                this.units
                    .filter(u => u.team === team && shadowValid(this, u))
                    .map(u => ({ x: u.x, z: u.z, r: u.range, kind: 'ewShadow195' }))
            );
    };
    P.ai = function (p, ...args) {
        if (!is(p)) return O.ai.call(this, p, ...args);
        const prior = this.ewAI195;
        this.ewAI195 = p.id;
        try {
            return O.ai.call(this, p, ...args);
        } finally {
            this.ewAI195 = prior;
        }
    };
    P.tick = function (dt = 0.05) {
        for (const p of this.players.filter(is)) {
            const s = state(this, p);
            if (!p.alive) death(this, p, 'death');
            else if (!s.wasAlive) {
                s.wasAlive = true;
                s.life++;
                s.counter = 0;
                s.lastAttack = null;
            }
            active(this, p);
            if (s.lastAttack !== null && this.t - s.lastAttack >= SkillKit.talent(this, p, 1).resetDelay - EPS)
                s.counter = 0;
            for (const u of this.units.filter(u => u.ewShadow195 && u.owner === p.id))
                if (u.alive && !shadowValid(this, u)) removeShadow(this, p, u, 'expired');
        }
        const before = this.t,
            out = O.tick.call(this, dt),
            elapsed = this.t - before;
        if (elapsed <= 0) return out;
        projectiles(this);
        for (const p of this.players.filter(is)) {
            const s = state(this, p);
            active(this, p);
            if (s.qCharges < rules(this).q.charges) {
                s.qRecharge -= elapsed * (p.buffs.blue ? 1.2 : 1);
                while (s.qRecharge <= EPS && s.qCharges < rules(this).q.charges) {
                    s.qCharges++;
                    if (s.qCharges < rules(this).q.charges) s.qRecharge += qCycle(this, p);
                }
                if (s.qCharges === rules(this).q.charges) s.qRecharge = 0;
            }
            p.skillCd[0] = s.qCharges ? 0 : Math.max(0, s.qRecharge);
            for (const u of shadows(this, p)) {
                const q = SkillKit.slot(this, p, 0),
                    empower = u.ewEmpowered195 ? SkillKit.slot(this, p, 1).summonEmpowerMultiplier : 1;
                u.range = p.range * q.summonRangeRatio;
                u.ad = (this.hexNativeAttribute208?.(p, 'ad') ?? p.ad) * rules(this).q.damage[rank(p, 0)] * empower;
                u.as = (this.hexNativeAttribute208?.(p, 'as') ?? p.as) * q.summonAttackSpeedRatio * empower;
                u.atkCd = 1 / Math.max(0.25, u.as);
                u.path = u.dest = u.goal = null;
                u.input = { x: 0, z: 0 };
                const targets = this.units.filter(
                    v => ['hero', 'minion', 'camp', 'crab'].includes(v.kind) && legal(this, p, v, u, u.range)
                );
                targets.sort(
                    (a, b) =>
                        ({ hero: 0, minion: 1, camp: 2, crab: 2 })[a.kind] -
                            { hero: 0, minion: 1, camp: 2, crab: 2 }[b.kind] ||
                        distance(a, u) - distance(b, u) ||
                        String(a.id).localeCompare(String(b.id))
                );
                if (u.cd <= EPS && targets.length) {
                    const target = targets[0],
                        volley = {
                            id: u.id + ':' + ++u.ewShot195,
                            life: s.life,
                            target,
                            mode: 'shadow',
                            fifth: false,
                            subshot: 0,
                            shared: { goodGiftUsed: true },
                        };
                    if (launch(this, p, u, target, volley, u.ad, 0, 0, false)) u.cd = u.atkCd;
                }
            }
        }
        this.units = this.units.filter(u => !u.ewShadow195 || u.alive);
        return out;
    };
    P.snapshot = function (...args) {
        const out = O.snapshot.apply(this, args),
            team = args[0],
            table = new Map(this.players.filter(is).map(p => [p.id, p]));
        for (const row of [...out.units, ...(out.roster || [])]) {
            const p = table.get(row.id);
            if (p) row.ew195 = serialize(this, p);
            const u = this.units.find(u => u.id === row.id);
            if (u?.ewShadow195)
                Object.assign(row, {
                    ewShadow195: true,
                    owner: u.owner,
                    ewOwnerLife195: u.ewOwnerLife195,
                    ewRemaining195: Math.max(0, u.ewExpires195 - this.t),
                    ewEmpowered195: u.ewEmpowered195,
                });
        }
        out.ewProjectiles195 = (this.ewProjectiles195 || [])
            .filter(q => q.alive && (!team || q.team === team || this.visible(team, { ...q, kind: 'summon' })))
            .map(q => ({
                id: q.id,
                shotId: q.shotId,
                ownerID: q.ownerID,
                actor: q.actor,
                team: q.team,
                x: q.x,
                z: q.z,
                toID: q.toID,
                speed: q.speed,
                alive: true,
                life: q.life,
                kind: q.kind,
                source: q.kind === 'ewOwner195' ? 'owner' : 'shadow',
                slot: q.slot,
                mode: q.volley.mode,
                fifth: q.volley.fifth,
                subshot: q.volley.subshot,
                volleyId: q.volley.id,
            }));
        return out;
    };

    module.exports.EW195 = {
        version: 195,
        reserveUnit: 'quarter-round',
        reserveMaximum: 24,
        ownerAndShadowLifeGuard: true,
    };
})(Match);
