(function installSurtrRework170(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of [
        'stats',
        'heal',
        'damage',
        'tick',
        'snapshot',
        'equipmentResist160',
        'clearHeroCredit170',
        'skill',
        'attack',
        'intent',
    ])
        O[k] = P[k];
    const is = p => p?.kind === 'hero' && p.hero === 'surtr',
        S = p =>
            p.surtr170 ||
            (p.surtr170 = {
                life: 0,
                wasAlive: !!p.alive,
                emberUsed: false,
                emberEnd: 0,
                emberStart: 0,
                attacker: null,
                rEnd: 0,
                rKills: 0,
            }),
        cfg = m => m.c.heroes.surtr.mechanics170,
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        building = u => ['tower', 'base'].includes(u?.kind),
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv[i] || 1) - 1));
    const legal = (m, p, u) =>
        !!(
            u &&
            u !== p &&
            u.alive &&
            u.team !== p.team &&
            !building(u) &&
            !u.chess23 &&
            u.kind !== 'support1512' &&
            !(u.timeEnd159F?.until > m.t) &&
            !(u.shop160?.stasis > m.t) &&
            !m.schwarzUntargetable149m?.(u)
        );
    function expireRevival(m, p) {
        const s = p?.timeEnd159F;
        if (!p?.alive || !s?.until || s.until > m.t) return;
        s.until = 0;
        if (Number.isFinite(s.restoreHp)) {
            p.x = s.x;
            p.z = s.z;
            p.input = { x: 0, z: 0 };
            p.dest = p.path = p.goal = p.target = null;
            p.attackUntil = 0;
            p.stun = p.slow = p.root23 = 0;
            p.anim = 'idle';
            p.hp = Math.max(1, Math.round(p.maxHp * s.restoreHp));
            p.mp = Math.max(p.mp, Math.round(p.maxMp * s.restoreMp));
            m.emit({
                type: 'relic159F',
                kind: 'reviveEnd',
                from: p.id,
                to: p.id,
                hero: p.hero,
                team: p.team,
                x: p.x,
                z: p.z,
                n: p.hp,
            });
        }
    }
    const landed = (m, p, u, hp, shield, seq) =>
        u.hp < hp ||
        (u.shield || 0) < shield ||
        m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
    P.surtrPen170 = function (p) {
        const passive = cfg(this).passive,
            [lo, hi] = passive.penetration,
            steps = Math.max(1, (passive.penetrationMaxLevel ?? 18) - 1);
        return lo + ((hi - lo) * Math.max(0, Math.min(steps, (p.level || 1) - 1))) / steps;
    };
    P.surtrRActive170 = function (p) {
        return is(p) && S(p).rEnd > this.t;
    };
    P.surtrRange170 = function (p) {
        return this.surtrRActive170(p) ? this.range149k(p, cfg(this).r.range) : this.baseRange149k(p);
    };
    P.stats = function (p) {
        const savedHP = is(p) ? p.hp : undefined,
            r = O.stats.call(this, p);
        if (!is(p)) return r;
        const s = S(p),
            v = cfg(this);
        if (s.rEnd > this.t) {
            p.maxHp *= 1 + v.r.hp;
            p.ap *= 1 + v.r.ap;
            p.speed *= 1 + v.r.speed;
        }
        if (Number.isFinite(savedHP)) p.hp = Math.min(savedHP, p.maxHp);
        if (s.emberEnd > this.t) p.speed *= 1 + v.passive.speed;
        p.range = this.surtrRange170(p);
        return r;
    };
    P.heal = function (p, n, ...a) {
        if (is(p)) expireRevival(this, p);
        if (this.surtrRActive170(p)) n *= 1 + cfg(this).r.healing;
        return O.heal.call(this, p, n, ...a);
    };
    // The historical revival wrapper treats any nonzero until as active. Complete
    // expired Surtr revivals before entering it, without changing other operators.
    P.skill = function (p, ...a) {
        if (is(p)) expireRevival(this, p);
        return O.skill.call(this, p, ...a);
    };
    P.attack = function (p, u, ...a) {
        if (is(p)) {
            expireRevival(this, p);
            expireRevival(this, u);
        }
        return O.attack.call(this, p, u, ...a);
    };
    P.intent = function (id, ...a) {
        const p = this.players.find(p => p.id === id);
        if (is(p)) expireRevival(this, p);
        return O.intent.call(this, id, ...a);
    };
    P.equipmentResist160 = function (p, u, magic) {
        const n = O.equipmentResist160.call(this, p, u, magic);
        return magic && is(p) && !building(u) ? n * (1 - this.surtrPen170(p)) : n;
    };
    P.surtrEvent170 = function (p, action, extra = {}) {
        this.emit({ type: 'surtr170', hero: 'surtr', from: p.id, action, x: p.x, z: p.z, ...extra });
    };
    P.surtrStartEmber170 = function (p, source, reason = 'lethal') {
        const s = S(p);
        if (!p.alive || s.emberEnd > 0) return false;
        s.emberUsed = true;
        s.emberStart = this.t;
        s.emberEnd = this.t + cfg(this).passive.duration;
        s.attacker = source?.id || s.attacker;
        p.hp = Math.min(p.maxHp, cfg(this).passive.emberHp ?? 1);
        this.cancelRecall(p, '余烬不熄');
        this.stats(p);
        this.surtrEvent170(p, 'emberStart', { reason, duration: cfg(this).passive.duration, endsAt: s.emberEnd });
        return true;
    };
    P.surtrLethal170 = function (p, source) {
        if (!is(p) || this.surtrForceDeath170 || p.hp > 0) return false;
        const s = S(p);
        if (s.emberEnd > this.t) {
            p.hp = Math.min(p.maxHp, cfg(this).passive.emberHp ?? 1);
            return true;
        }
        if (p.level >= cfg(this).passive.unlock && !s.emberUsed) return this.surtrStartEmber170(p, source);
        return false;
    };
    P.surtrExecute170 = function (p) {
        if (!is(p) || !p.alive) return;
        const s = S(p);
        s.rEnd = 0;
        delete p.buffs.surtr2;
        this.stats(p);
        // The cost is a real death through the shared damage/death/reward path. A neutral
        // execution source preserves the existing 15-second hostile-hero credit rule.
        const source = {
            id: 'surtrEmber170:' + p.id,
            kind: 'camp',
            alive: true,
            team: p.team === 'A' ? 'E' : 'A',
            items: [],
            buffs: {},
            ad: 0,
            x: p.x,
            z: p.z,
        };
        if (p.timeEnd159F) p.timeEnd159F.until = 0;
        if (p.shop160) {
            p.shop160.stasis = 0;
            p.shop160.reviving = false;
        }
        p.silenceFloorUntil1512 = 0;
        p.shield = 0;
        this.ordinaryShieldsP0?.delete(p);
        const force = this.surtrForceDeath170,
            legacy = this.legacyForceDeath154;
        this.surtrForceDeath170 = true;
        this.legacyForceDeath154 = true;
        try {
            this.damage(source, p, 1e12, false, true, 3, true);
        } finally {
            this.surtrForceDeath170 = force;
            this.legacyForceDeath154 = legacy;
        }
        this.surtrEvent170(p, 'emberDeath');
    };
    P.surtrCast170 = function (p, i, point) {
        const s = S(p),
            v = cfg(this),
            sk = this.c.heroes.surtr.skills[i];
        if (
            !p.alive ||
            p.stun > 0 ||
            p.silence23 > 0 ||
            p.air149y?.until > this.t ||
            !sk ||
            !p.skillLv[i] ||
            p.skillCd[i] > 1e-8 ||
            p.mp < sk.mana ||
            (i === 2 && s.rEnd > this.t)
        )
            return false;
        const old = { x: p.x, z: p.z },
            aim =
                point && Number.isFinite(point.x) && Number.isFinite(point.z)
                    ? point
                    : { x: p.x + p.face * 10, z: p.z },
            length = D(old, aim),
            dx = length > 1e-8 ? (aim.x - old.x) / length : p.face || 1,
            dz = length > 1e-8 ? (aim.z - old.z) / length : 0;
        p.mp -= sk.mana;
        p.skillCd[i] =
            ((sk.cooldowns?.[rank(p, i)] ?? sk.cd * (1 - (sk.cooldownReductionPerRank ?? 0.05) * rank(p, i))) * 100) /
            (100 + Math.max(0, p.haste || 0));
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        p.attackMoveUntil153 = 0;
        this.cancelRecall(p, '释放技能');
        if (Math.abs(dz) > 0.003) p.face = dz >= 0 ? 1 : -1;
        if (i === 2) {
            s.rEnd = this.t + v.r.duration;
            s.rKills = 0;
            delete p.buffs.surtr1;
            p.buffs.surtr2 = { t: v.r.duration, duration: v.r.duration, slot: 2, rework170: true };
            this.stats(p);
            this.emit({ type: 'skill', from: p.id, hero: 'surtr', slot: 2, x: p.x, z: p.z, ox: old.x, oz: old.z });
            this.surtrEvent170(p, 'rStart', { duration: v.r.duration });
            return true;
        }
        const spec = i === 0 ? v.q : v.e,
            ir = rank(p, i),
            range = this.range149k(p, spec.range);
        let end = {
            x: old.x + dx * Math.min(length || range, range),
            z: old.z + dz * Math.min(length || range, range),
        };
        if (i === 1) {
            end = this.nav.clamp149h(end.x, end.z);
            if (!this.nav.walkClear24(end.x, end.z)) {
                // Oversized walls may still contain the desired landing point. Search backwards
                // from the endpoint; collision never blocks travel through the wall itself.
                let found = null;
                const desired = Math.min(length || range, range);
                for (let step = 1; step <= Math.ceil(desired / 0.2); step++) {
                    const d = Math.max(0, desired - step * 0.2),
                        q = this.nav.clamp149h(old.x + dx * d, old.z + dz * d);
                    if (this.nav.walkClear24(q.x, q.z)) {
                        found = q;
                        break;
                    }
                }
                end = found || old;
            }
            p.x = end.x;
            p.z = end.z;
            p.dest = p.path = p.pathGoal = null;
            p.destStall = 0;
            p.input = { x: 0, z: 0 };
            p.inputTime = 0;
        }
        this.emit({ type: 'skill', from: p.id, hero: 'surtr', slot: i, x: end.x, z: end.z, ox: old.x, oz: old.z });
        let hits = 0,
            heroes = 0;
        const damage = spec.base[ir] + (p.ap || 0) * spec.ap,
            heal = spec.heal[ir] + (p.ap || 0) * spec.healAP;
        const targets = this.units
            .filter(u => legal(this, p, u))
            .filter(u => {
                const x = u.x - old.x,
                    z = u.z - old.z;
                if (i === 0) {
                    const d = Math.hypot(x, z);
                    return (
                        d <= range + 1e-8 &&
                        (d < 1e-8 || (x * dx + z * dz) / d >= Math.cos((spec.angle * Math.PI) / 360) - 1e-8)
                    );
                }
                const ex = end.x - old.x,
                    ez = end.z - old.z,
                    den = ex * ex + ez * ez;
                if (den < 1e-8) return Math.hypot(x, z) <= spec.width / 2;
                const t = (x * ex + z * ez) / den;
                return t >= -1e-8 && t <= 1 + 1e-8 && Math.hypot(x - t * ex, z - t * ez) <= spec.width / 2 + 1e-8;
            });
        for (const u of targets) {
            const hp = u.hp,
                shield = u.shield || 0,
                seq = this.eventSeq;
            this.damage(p, u, damage, true, false, i);
            if (!landed(this, p, u, hp, shield, seq)) continue;
            hits++;
            if (u.kind === 'hero') {
                heroes++;
                if (i === 1) p.skillCd[0] = 0;
            }
            if (i === 0 || u.kind === 'hero') this.heal(p, heal, p, 'ability', i);
            if (i === 1 && u.alive) {
                u.slow = Math.max(u.slow || 0, spec.slowDuration);
                u.slowPct23 = Math.max(u.slowPct23 || 0, spec.slow);
                this.recordHeroDebuff170?.(p, u, spec.slowDuration, spec.slow);
            }
        }
        this.surtrEvent170(p, i === 0 ? 'qHit' : 'dash', {
            slot: i,
            ox: old.x,
            oz: old.z,
            x: end.x,
            z: end.z,
            hits,
            heroes,
            duration: i === 1 ? 0.22 : 0,
        });
        return true;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...a) {
        if (is(p)) {
            expireRevival(this, p);
            expireRevival(this, u);
        } else if (is(u)) expireRevival(this, u);
        const was = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0,
            seq = this.eventSeq,
            twilight = this.surtrRActive170(p),
            basic =
                is(p) && p.oldBasic154?.primary === u && !p.legacyExtra154 && !this.itemProcDepth160 && slot === null;
        if (is(p) && magic && !trueDmg && S(p).emberEnd > this.t) n *= 1 + cfg(this).passive.magicDamage;
        const r = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...a);
        if (was && is(u) && !u.alive) {
            const s = S(u);
            s.wasAlive = false;
            s.emberEnd = 0;
            s.rEnd = 0;
            delete u.buffs.surtr1;
            delete u.buffs.surtr2;
            this.stats(u);
            u.hp = 0;
        }
        if (was && u?.kind === 'hero' && !u.alive && !u.noBounty149f) {
            const credit = u.deathCredit170;
            if (credit && !credit.surtrSettled170) {
                credit.surtrSettled170 = true;
                const killer = this.creditedHero170(p, u);
                if (is(killer) && killer.alive && this.surtrRActive170(killer)) {
                    S(killer).rKills++;
                    killer.skillCd[0] = 0;
                    this.surtrEvent170(killer, 'killReset', { to: u.id, kills: S(killer).rKills, damageFrom: p.id });
                }
            }
        }
        if (was && u?.alive && !building(u) && twilight && basic && landed(this, p, u, hp, shield, seq)) {
            const spec = cfg(this).r;
            u.slow = Math.max(u.slow || 0, spec.slowDuration);
            u.slowPct23 = Math.max(u.slowPct23 || 0, spec.slow);
            this.recordHeroDebuff170?.(p, u, spec.slowDuration, spec.slow);
        }
        return r;
    };
    P.clearHeroCredit170 = function (p, ...a) {
        const r = O.clearHeroCredit170.call(this, p, ...a);
        if (is(p)) {
            const s = S(p);
            s.life++;
            s.wasAlive = true;
            s.emberUsed = false;
            s.emberEnd = s.emberStart = 0;
            s.attacker = null;
            s.rEnd = 0;
            s.rKills = 0;
            delete p.buffs.surtr1;
            delete p.buffs.surtr2;
        }
        return r;
    };
    P.tick = function (dt = 0.05) {
        for (const p of this.players) if (is(p)) expireRevival(this, p);
        const r = O.tick.call(this, dt);
        for (const p of this.players) {
            if (!is(p)) continue;
            const s = S(p);
            if (!p.alive) {
                s.wasAlive = false;
                continue;
            }
            if (!s.wasAlive) {
                s.life++;
                s.wasAlive = true;
                s.emberUsed = false;
                s.emberEnd = 0;
                s.rEnd = 0;
                s.rKills = 0;
            }
            if (s.rEnd > 0 && this.t + 1e-8 >= s.rEnd) {
                s.rEnd = 0;
                delete p.buffs.surtr2;
                this.stats(p);
                p.hp = Math.min(p.hp, p.maxHp);
                this.surtrEvent170(p, 'rEnd', { kills: s.rKills });
                if (s.rKills === 0) this.surtrStartEmber170(p, null, 'noKill');
            }
            if (s.emberEnd > 0 && this.t + 1e-8 >= s.emberEnd) this.surtrExecute170(p);
        }
        return r;
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        for (const row of out.units) {
            const p = SnapshotIndex173.find(this, 'players', row.id);
            if (!is(p)) continue;
            const s = S(p),
                v = cfg(this);
            row.surtr170 = {
                life: s.life,
                penetration: this.surtrPen170(p),
                unlocked: p.level >= v.passive.unlock,
                emberReady: p.level >= v.passive.unlock && !s.emberUsed,
                emberRemaining: Math.max(0, s.emberEnd - this.t),
                emberDuration: v.passive.duration,
                rRemaining: Math.max(0, s.rEnd - this.t),
                rKills: s.rKills,
                rDuration: v.r.duration,
            };
        }
        return out;
    };
})(Match);
