function installInes149(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of [
        'stats',
        'skill',
        'attack',
        'damage',
        'tick',
        'snapshot',
        'visionSources',
        'visible',
        'move',
        'ai',
        'intent',
    ])
        O[k] = P[k];
    const isInes = p => p?.hero === 'ines',
        unit = u => u && ['hero', 'minion', 'camp', 'crab', 'summon'].includes(u.kind);
    const sentryRule = m => SkillKit.talent(m, 'ines', 1),
        capacity = (m, i) => SkillKit.slot(m, 'ines', i).maxCharges ?? (i === 0 ? 3 : 2);
    const state = (m, p) => {
        const s =
            p.ines149 ||
            (p.ines149 = { charges: capacity(m, 0), recharge: 0, last: {}, steals: [], wasAlive: true, feeAt: -99 });
        s.rCharges ??= capacity(m, 2);
        s.rRecharge ??= 0;
        return s;
    };
    const cooldown = (m, p, i) => {
        const sk = SkillKit.slot(m, p, i),
            lv = Math.max(1, p.skillLv[i]);
        return (
            ((sk.cooldowns?.[lv - 1] ?? sk.cd - (lv - 1) * (i === 2 ? 6 : 1)) * 100) /
            (100 + Math.max(0, p.haste || 0))
        );
    };
    P.sentries149 = function (p) {
        return this.units
            .filter(u => u.kind === 'sentry' && u.alive && u.owner === p.id)
            .sort((a, b) => a.order149 - b.order149);
    };
    P.sentryTarget149 = function (p) {
        const sk = SkillKit.slot(this, p, 2),
            r = sk.range + (sk.rangePerRank ?? 10) * (Math.max(1, p.skillLv[2]) - 1);
        return this.sentries149(p).find(u => dist(p, u) <= r + 0.001 && this.nav.walkClear24(u.x, u.z));
    };
    P.placeSentry149 = function (p, point) {
        let q = this.nav.resolve(point.x, point.z);
        if (!this.nav.walkClear24(q.x, q.z)) {
            if (!this.nav.walkClear24(p.x, p.z)) return null;
            q = p;
        }
        const rule = sentryRule(this),
            u = this.add({
                id: 'sentry' + ++this.seq,
                kind: 'sentry',
                role: 'inesSentry',
                name: '影哨',
                team: p.team,
                owner: p.id,
                x: q.x,
                z: q.z,
                maxHp: Math.round(
                    (rule.baseHealth ?? 250) +
                        (this.hexNativeAttribute208?.(p, 'maxHp') ?? p.maxHp) * (rule.ownerHealthRatio ?? 0.3)
                ),
                armor: 0,
                mr: 0,
                ad: 0,
                range: 0,
                radius149: SkillKit.slot(this, p, 0).radius ?? 10.5,
                order149: this.seq,
                pickAt149: this.t + (rule.pickupDelay ?? 0.4),
                expires149: this.t + (rule.lifetime ?? 60),
            });
        const all = this.sentries149(p);
        while (all.length > (rule.maxActive ?? 3)) all.shift().alive = false;
        this.emit({ type: 'inesPlace149', from: p.id, to: u.id, hero: 'ines', team: p.team, x: u.x, z: u.z });
        return u;
    };
    P.pickSentry149 = function (p, u, teleport = false) {
        if (!p.alive || !u?.alive || u.owner !== p.id || u.kind !== 'sentry') return false;
        u.alive = false;
        const s = state(this, p),
            cd = cooldown(this, p, 0),
            cap = capacity(this, 0),
            duration = SkillKit.slot(this, p, 2).duration ?? 6;
        if (s.charges < cap) {
            s.recharge -= cd * (this.c.heroes.ines.pickupQCooldownRefund195 ?? 0.2);
            while (s.recharge <= 0 && s.charges < cap) {
                s.charges++;
                if (s.charges < cap) s.recharge += cd;
            }
            if (s.charges === cap) s.recharge = 0;
        }
        p.buffs.ines2 = { t: duration, duration, slot: 2 };
        const healed = this.heal(p, p.maxHp * (sentryRule(this).healMaxHealthRatio ?? 0.05), p, 'ability', 2);
        if (healed > 0)
            this.emit({ type: 'passiveHeal', from: p.id, to: p.id, n: Math.round(healed), x: p.x, z: p.z });
        this.stats(p);
        this.emit({
            type: 'inesPickup149',
            from: p.id,
            hero: 'ines',
            x: u.x,
            z: u.z,
            teleport,
            charges: s.charges,
            recharge: s.recharge,
        });
        return true;
    };
    P.stats = function (p) {
        O.stats.call(this, p);
        if (isInes(p)) {
            const s = state(this, p),
                e = SkillKit.slot(this, p, 1),
                r = SkillKit.slot(this, p, 2);
            p.ad += s.steals
                .filter(x => x.until > this.t && this.players.some(t => t.id === x.target && t.alive) && p.alive)
                .reduce((n, x) => n + x.amount, 0);
            if (p.buffs.ines1) {
                p.as = Math.min(
                    operatorLimits.attackSpeedCap,
                    p.as * (1 + (e.attackSpeedRatio ?? 0.4) + (e.attackSpeedPerRank ?? 0.05) * (p.skillLv[1] - 1))
                );
                p.range += e.rangeBonus149q ?? 3;
            }
            if (p.buffs.ines2)
                p.ad *= 1 + (r.attackRatio ?? 0.15) + (r.attackPerRank ?? 0.05) * (Math.max(1, p.skillLv[2]) - 1);
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        let lost = 0;
        for (const h of this.players || [])
            if (isInes(h) && h.alive)
                lost += state(this, h)
                    .steals.filter(x => x.target === p.id && x.until > this.t && p.alive)
                    .reduce((n, x) => n + x.amount, 0);
        p.ad = Math.max(1, p.ad - lost);
    };
    P.visionSources = function (team) {
        return O.visionSources
            .call(this, team)
            .concat(
                this.units
                    .filter(u => u.alive && u.kind === 'sentry' && u.team === team)
                    .map(u => ({ x: u.x, z: u.z, r: u.radius149, detectR: u.radius149, kind: 'sentry' }))
            );
    };
    P.visible = function (team, u, sources) {
        const v = O.visible.call(this, team, u, sources);
        if (!v || !team || u.team === team) return v;
        if (u.costElite === 'costCleaner' && (u.cleanerReveal149 || 0) <= this.t) {
            const src = sources || this.visionSources(team);
            return (
                src.some(s => detects(this.map, s, u)) ||
                this.units.some(s => s.alive && s.team === team && unit(s) && dist(s, u) <= 4)
            );
        }
        return v;
    };
    P.move = function (p, ...a) {
        if (p.root23 > 0) return false;
        return O.move.call(this, p, ...a);
    };
    P.skill = function (p, i, point) {
        if (!isInes(p)) return O.skill.call(this, p, i, point);
        if (
            !p.alive ||
            p.stun > 0 ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !p.skillLv[i] ||
            ((i === 1 || i === 2) && p.root23 > 0)
        )
            return false;
        const s = state(this, p),
            sk = this.c.heroes.ines.skills[i],
            rank = p.skillLv[i];
        if (i === 0 ? s.charges <= 0 : i === 2 ? s.rCharges <= 0 : p.skillCd[i] > 0) return false;
        if (p.mp < sk.mana) return false;
        let target = i === 2 ? this.sentryTarget149(p) : null;
        if (i === 2 && !target) return false;
        if (i !== 2 && !validPoint(point)) return false;
        const from = { x: p.x, z: p.z },
            distance = i === 2 ? 0 : dist(p, point);
        if (i !== 2 && distance < 0.15) return false;
        const len = Math.min(sk.range, distance),
            pt =
                i === 2
                    ? target
                    : { x: p.x + ((point.x - p.x) * len) / distance, z: p.z + ((point.z - p.z) * len) / distance };
        let end = pt;
        if (i === 1) {
            // Ines may cross a wall. Only the landing must be legal and within the cast.
            end = from;
            const steps = Math.ceil(len / 0.1);
            for (let n = steps; n > 0; n--) {
                const fraction = n / steps;
                const q =
                    n === steps
                        ? pt
                        : { x: from.x + (pt.x - from.x) * fraction, z: from.z + (pt.z - from.z) * fraction };
                if (this.nav.walkClear24(q.x, q.z)) {
                    end = q;
                    break;
                }
            }
            if (dist(from, end) < 0.1) return false;
        }
        this.cancelRecall(p, '施法中断');
        p.mp -= sk.mana;
        p.anim = 'attack';
        p.animUntil = this.t + 0.35;
        this.state23(p).attackSeq = (this.state23(p).attackSeq || 0) + 1;
        if (i === 0) {
            s.charges--;
            if (s.recharge <= 0) s.recharge = cooldown(this, p, 0);
            p.skillCd[0] = s.charges ? 0 : s.recharge;
        } else if (i === 2) {
            s.rCharges--;
            if (s.rRecharge <= 0) s.rRecharge = cooldown(this, p, 2);
            p.skillCd[2] = s.rCharges ? 0 : s.rRecharge;
        } else p.skillCd[i] = cooldown(this, p, i);
        if (i === 0 || i === 1) {
            let fee = 0;
            const ad = p.ad;
            for (const u of this.enemies(p, Infinity, p, true)) {
                if (!unit(u) || lineDistance(u, from, end) > sk.width / 2) continue;
                const hp = u.hp,
                    shield = u.shield || 0;
                this.damage(
                    p,
                    u,
                    (sk.damage?.[rank - 1] ?? (i === 0 ? 60 + 25 * (rank - 1) : 35 + 20 * (rank - 1))) +
                        ad * (sk.pathAdRatio ?? (i === 0 ? 0.8 : 0.65)),
                    false,
                    false,
                    i
                );
                if (u.hp < hp || (u.shield || 0) < shield) {
                    if (i === 1 && u.alive) this.control23(u, 'stun', sk.stunDuration ?? 0.5, p);
                    if (!u.noBounty149f) fee = Math.min(sk.teamCostCap ?? 3, fee + (sk.teamCostPerHit ?? 1));
                }
            }
            this.costAward100(p.team, fee, end, 'inesSkill');
        }
        if (i === 0) this.placeSentry149(p, pt);
        if (i === 1) {
            p.x = end.x;
            p.z = end.z;
            p.dest = null;
            p.path = null;
            p.input = { x: 0, z: 0 };
            s.steals = [];
            s.stealCap = p.ad * (sk.stealCapRatio ?? 0.3);
            s.targetAD = {};
            p.buffs.ines1 = { t: sk.duration ?? 7, duration: sk.duration ?? 7, slot: 1 };
        }
        if (i === 2) {
            // Resolve the arrival once, using attack power before this pickup's buff.
            const radius = target.radius149 ?? SkillKit.slot(this, p, 0).radius ?? 10.5,
                damage = (sk.arrivalBase || [80, 130, 180])[rank - 1] + p.ad * (sk.arrivalAd ?? 1),
                hits = [];
            p.x = target.x;
            p.z = target.z;
            p.dest = null;
            p.path = null;
            p.input = { x: 0, z: 0 };
            for (const u of this.enemies(p, radius, target, true)) {
                if (!unit(u) && !(u.kind === 'construct' && !u.chess23)) continue;
                const hp = u.hp,
                    shield = u.shield || 0;
                this.damage(p, u, damage, false, false, 2);
                if (u.hp < hp || (u.shield || 0) < shield) hits.push(u.id);
            }
            this.emit({
                type: 'inesArrival149h',
                from: p.id,
                hero: 'ines',
                slot: 2,
                team: p.team,
                x: target.x,
                z: target.z,
                radius,
                damage,
                hits,
            });
            this.pickSentry149(p, target, true);
        }
        this.stats(p);
        this.emit({
            type: 'inesCast149',
            from: p.id,
            hero: 'ines',
            slot: i,
            ox: from.x,
            oz: from.z,
            x: i === 0 ? pt.x : p.x,
            z: i === 0 ? pt.z : p.z,
        });
        return true;
    };
    P.attack = function (p, u) {
        if (
            p.costElite === 'costCleaner' &&
            p.cd <= 0 &&
            u?.alive &&
            dist(p, u) <= p.range + 1 &&
            this.visible(p.team, u)
        )
            p.cleanerReveal149 = this.t + 3;
        if (!isInes(p)) return O.attack.call(this, p, u);
        if (
            !p.alive ||
            p.stun > 0 ||
            p.cd > 0 ||
            !u?.alive ||
            u.team === p.team ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && dist(p, u) > p.range + 1)
        )
            return;
        p.cd = p.atkCd;
        p.anim = 'attack';
        p.animUntil = this.t + 0.42;
        if (Math.abs(u.z - p.z) > 0.03) p.face = u.z >= p.z ? 1 : -1;
        const e = SkillKit.slot(this, p, 1),
            ad = p.ad,
            attackLife199 = p.deaths || 0,
            empowered = !!p.buffs.ines1,
            flight = empowered
                ? (e.attackWindup ?? 0.12) + Math.min(e.flightLimit ?? 0.45, dist(p, u) / (e.projectileSpeed ?? 36))
                : (SkillKit.talent(this, p).attackDelay ?? 0.16);
        this.emit({
            type: 'attack',
            from: p.id,
            to: u.id,
            hero: 'ines',
            slot: -1,
            x: u.x,
            z: u.z,
            empowered,
            flight40: flight,
        });
        this.pending13.push({
            at: this.t + flight,
            run: () => {
                if (!p.alive || !u.alive || (p.deaths || 0) !== attackLife199) return;
                const hp = u.hp,
                    shield = u.shield || 0;
                p.basic23 = true;
                try {
                    this.damage(p, u, ad, false, false, null);
                } finally {
                    p.basic23 = false;
                }
                if (u.hp >= hp && (u.shield || 0) >= shield) return;
                this.emit({ type: 'inesAttackHit149', from: p.id, to: u.id, hero: 'ines', empowered, x: u.x, z: u.z });
                if (p.buffs.ines1 && u.kind === 'hero') {
                    const s = state(this, p);
                    if (u.alive) {
                        s.targetAD[u.id] ??= u.ad;
                        const count = s.steals.filter(x => x.target === u.id && x.until > this.t).length,
                            total = s.steals.reduce((n, x) => n + x.amount, 0),
                            amount = Math.min(
                                s.targetAD[u.id] * (e.stealRatio ?? 0.02),
                                Math.max(0, s.stealCap - total)
                            );
                        if (count < (e.maxStealStacks ?? 5) && amount > 0)
                            s.steals.push({ target: u.id, amount, until: this.t + p.buffs.ines1.t });
                    }
                    if (this.t - s.feeAt >= (e.teamCostInterval ?? 2)) {
                        s.feeAt = this.t;
                        this.costAward100(p.team, e.teamCostPerAttack ?? 1, u, 'inesAttack');
                    }
                    this.stats(p);
                    this.stats(u);
                }
            },
        });
    };
    P.damage = function (p, u, ...args) {
        if (u?.kind === 'sentry') {
            if (!p?.alive || !u.alive || u.team === p.team || !(args[0] > 0)) return;
            const n = Math.min(u.hp, Math.max(1, Math.round(args[0])));
            u.hp -= n;
            u.alive = u.hp > 0;
            this.emit({ type: 'hit', from: p.id, to: u.id, hero: p.hero, slot: args[3], n, x: u.x, z: u.z });
            if (!u.alive && p.kind === 'hero') this.credit(p, sentryRule(this).killReward ?? 10, u);
            return;
        }
        const was = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0;
        const r = O.damage.call(this, p, u, ...args);
        if (!was || (u.hp >= hp && (u.shield || 0) >= shield)) return r;
        if (u.costElite === 'costCleaner') u.cleanerReveal149 = this.t + 3;
        if (isInes(p) && unit(u)) {
            const passive = SkillKit.talent(this, p),
                s = state(this, p),
                last = s.last[u.id] ?? -Infinity;
            s.last[u.id] = this.t;
            if (this.t - last >= (passive.triggerInterval ?? 8) && u.alive) {
                this.control23(
                    u,
                    'root23',
                    (passive.rootDuration ?? 0.75) + (passive.rootPerRank ?? 0.05) * (p.passiveLv || 0),
                    p
                );
                this.emit({ type: 'inesRoot149', from: p.id, to: u.id, hero: 'ines', x: u.x, z: u.z });
            }
            if (!u.alive && !u.noBounty149f)
                this.costAward100(
                    p.team,
                    u.kind === 'hero' ? (passive.heroCost ?? 4) : (passive.unitCost ?? 1),
                    u,
                    'inesKill'
                );
        }
        if (isInes(u) && !u.alive) {
            const s = state(this, u);
            if (s.wasAlive) {
                s.wasAlive = false;
                this.placeSentry149(u, u);
                s.steals = [];
            }
        }
        return r;
    };
    P.tick = function (dt) {
        for (const u of this.units) {
            if (u.kind !== 'hero') u.root23 = Math.max(0, (u.root23 || 0) - dt);
            if (u.kind === 'sentry' && u.alive) {
                const rule = sentryRule(this),
                    slow = rule.slowRatio ?? 0.25,
                    duration = rule.slowDuration ?? 0.2;
                if (this.t >= u.expires149) {
                    u.alive = false;
                    continue;
                }
                for (const e of this.units)
                    if (e.alive && e.team !== u.team && unit(e) && dist(e, u) <= u.radius149) {
                        e.slow = Math.max(e.slow || 0, duration);
                        e.slowPct23 = Math.max(e.slowPct23 || 0, slow);
                        this.recordHeroDebuff170(u, e, duration, slow);
                        e.revealed ||= {};
                        e.revealed[u.team] = this.t + (rule.revealDuration ?? 0.12);
                    }
            }
        }
        for (const p of this.players.filter(isInes)) {
            const s = state(this, p),
                qMax = capacity(this, 0),
                rMax = capacity(this, 2);
            if (!p.alive && s.wasAlive) {
                this.placeSentry149(p, p);
                s.steals = [];
            }
            s.wasAlive = p.alive;
            if (p.skillLv[0] && s.charges < qMax) {
                s.recharge -= dt * (p.buffs.blue ? 1.2 : 1);
                while (s.recharge <= 0 && s.charges < qMax) {
                    s.charges++;
                    s.recharge += s.charges < qMax ? cooldown(this, p, 0) : 0;
                }
                if (s.charges === qMax) s.recharge = 0;
            }
            if (p.skillLv[2] && s.rCharges < rMax) {
                s.rRecharge -= dt * (p.buffs.blue ? 1.2 : 1);
                while (s.rRecharge <= 0 && s.rCharges < rMax) {
                    s.rCharges++;
                    if (s.rCharges < rMax) s.rRecharge += cooldown(this, p, 2);
                }
                if (s.rCharges === rMax) s.rRecharge = 0;
            }
            s.steals = s.steals.filter(
                x =>
                    p.alive &&
                    p.buffs.ines1 &&
                    x.until > this.t &&
                    this.players.some(t => t.id === x.target && t.alive)
            );
            p.skillCd[0] = s.charges ? 0 : Math.max(0, s.recharge);
            for (const id in s.last)
                if (this.t - s.last[id] > (SkillKit.talent(this, p).triggerInterval ?? 8) + 1) delete s.last[id];
        }
        const r = O.tick.call(this, dt);
        for (const p of this.players.filter(isInes)) {
            if (p.devNoCd101) {
                state(this, p).charges = capacity(this, 0);
                state(this, p).recharge = 0;
                state(this, p).rCharges = capacity(this, 2);
                state(this, p).rRecharge = 0;
            }
            if (p.alive) {
                const u = this.sentries149(p).find(
                    u => this.t >= u.pickAt149 && dist(p, u) <= (sentryRule(this).pickupRadius ?? 3.2)
                );
                if (u) this.pickSentry149(p, u);
            }
            p.skillCd[0] = state(this, p).charges ? 0 : Math.max(0, state(this, p).recharge);
            p.skillCd[2] = state(this, p).rCharges ? 0 : Math.max(0, state(this, p).rRecharge);
        }
        this.units = this.units.filter(u => u.kind !== 'sentry' || u.alive);
        return r;
    };
    P.snapshot = function (team) {
        const s = O.snapshot.call(this, team);
        for (const row of s.units) {
            const u = SnapshotIndex173.find(this, 'units', row.id);
            if (isInes(u)) {
                const st = state(this, u);
                row.ines149 = {
                    charges: st.charges,
                    recharge: st.recharge,
                    rCharges: st.rCharges,
                    rRecharge: st.rRecharge,
                    sentries: this.sentries149(u).map(x => ({ id: x.id, x: x.x, z: x.z, order: x.order149 })),
                    returnTarget: this.sentryTarget149(u)?.id || null,
                };
            }
            if (u.kind === 'sentry') for (const k of ['owner', 'radius149', 'expires149', 'order149']) row[k] = u[k];
        }
        return s;
    };
    P.ai = function (p, dt) {
        if (isInes(p) && p.alive) {
            const s = state(this, p);
            if (p.hp < p.maxHp * 0.3 && this.sentryTarget149(p) && this.skill(p, 2, p)) return;
            if (
                s.charges > 1 &&
                p.skillLv[0] &&
                this.t > (s.scoutAt || 0) &&
                !this.enemies(p, 20).some(u => u.kind === 'hero')
            ) {
                const brush = (this.map.brushes || []).find(
                    b =>
                        dist(p, b) < SkillKit.slot(this, p, 0).range &&
                        dist(p, b) > 3 &&
                        !this.sentries149(p).some(u => dist(u, b) < u.radius149)
                );
                if (brush && this.skill(p, 0, brush)) s.scoutAt = this.t + SkillKit.slot(this, p, 0).cd;
            }
        }
        return O.ai.call(this, p, dt);
    };
}
