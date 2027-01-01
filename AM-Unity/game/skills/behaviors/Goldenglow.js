function installGdglow1516(Match) {
    Balance149k.FIELDS.ap = [0, 10000];
    const P = Match.prototype,
        O = {};
    for (const k of ['stats', 'skill', 'attack', 'damage', 'tick', 'snapshot', 'ai', 'refreshSkills1512']) O[k] = P[k];
    const is = p => p?.hero === 'gdglow',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        building = u => ['tower', 'base'].includes(u?.kind),
        cfg = m => m.c.heroes.gdglow.mechanics1516;
    const state = p =>
        p.gdglow1516 ||
        (p.gdglow1516 = {
            life: 0,
            wasAlive: !!p.alive,
            qEnd: 0,
            eEnd: 0,
            eNext: 0,
            eShield: 0,
            targets: {},
            r: null,
            seq: 0,
            killed: new WeakSet(),
        });
    const rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        legal = u => u?.alive && !building(u) && !u.chess23 && u.kind !== 'support1512' && !u.timeEnd159F?.until;
    const targetable = (m, p, u) => legal(u) && u.team !== p.team && !m.schwarzUntargetable149m?.(u);
    const landed = (m, p, u, hp, shield, seq) =>
        u.hp < hp ||
        (u.shield || 0) < shield ||
        m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
    P.gdglowEvent1516 = function (p, action, extra = {}) {
        this.emit({ type: 'gdglow1516', hero: 'gdglow', from: p.id, team: p.team, x: p.x, z: p.z, action, ...extra });
    };
    P.gdglowCd1516 = function (p, i) {
        return (cfg(this)[['q', 'e', 'r'][i]].cd[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0));
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (is(p)) {
            const s = state(p),
                v = cfg(this).e;
            let converted = 0;
            for (const id of p.items || []) {
                const item = this.c.items.find(x => x.id === id);
                if (item?.legacyArtsConversion160) converted += Number(item.ad) || 0;
            }
            p.ad -= converted;
            p.ap += converted + (Number(this.base149k(p).ap) || 0);
            if (s.eEnd > 0 && s.eEnd >= this.t - 1e-8) {
                p.ap *= 1 + v.apBonus;
                p.speed = Math.min(this.balance.moveCap || 28, p.speed * (1 + v.move));
            }
            p.range = this.baseRange149k(p);
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        return out;
    };
    P.gdglowEndE1516 = function (p, reason = 'expire') {
        const s = state(p);
        if (!s.eEnd) return false;
        s.eEnd = 0;
        s.eNext = 0;
        if (this.c.balanceP0) this.refreshShieldP0(p, 'gdglow1', 0);
        else p.shield = Math.max(0, (p.shield || 0) - s.eShield);
        s.eShield = 0;
        delete p.buffs.gdglow1;
        p.skillCd[1] = Math.max(p.skillCd[1] || 0, this.gdglowCd1516(p, 1));
        this.stats(p);
        this.gdglowEvent1516(p, 'eEnd', { slot: 1, reason });
        return true;
    };
    P.gdglowKill1516 = function (p, u) {
        if (!p.alive || !legal({ ...u, alive: true }) || building(u)) return;
        const s = state(p);
        if (!s.eEnd || s.killed.has(u)) return;
        s.killed.add(u);
        s.eEnd = this.t + cfg(this).e.duration;
        p.skillCd[0] = 0;
        p.buffs.gdglow1 = { t: cfg(this).e.duration, duration: cfg(this).e.duration };
        if (this.c.balanceP0) this.refreshShieldP0(p, 'gdglow1', s.eEnd);
        else if (p.buffs.shield && s.eShield > 0)
            p.buffs.shield.t = Math.max(p.buffs.shield.t || 0, cfg(this).e.duration);
        this.gdglowEvent1516(p, 'eRefresh', { slot: 1, duration: cfg(this).e.duration, to: u.id });
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...args) {
        const was = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0,
            ownedShield = is(u) ? state(u).eShield : 0,
            seq = this.eventSeq || 0,
            ctx = this.gdglowDirect1516;
        const direct = is(p) && ctx && !ctx.used && ctx.from === p.id && ctx.to === u?.id;
        if (direct) ctx.used = true;
        if (is(p) && magic && !trueDmg && n > 0 && !building(u)) {
            const v = cfg(this).passive,
                a = Math.max(0, u.mr || 0) * (p.items?.includes('relic_emperor') ? 0.85 : 1),
                pen = v.pen + v.penPerLevel * (Math.max(1, p.level) - 1);
            n *= (100 + a) / (100 + a * (1 - Math.min(v.maxPenetration ?? 0.95, pen)));
        }
        if (is(p) && was) state(p).killed.delete(u);
        const out = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args);
        if (is(u) && shield > (u.shield || 0)) {
            const s = state(u);
            s.eShield = Math.max(0, Math.min(s.eShield, ownedShield - (shield - (u.shield || 0))));
        }
        if (was && !u.alive) {
            const killer170 = this.creditedHero170(p, u) || p;
            if (is(killer170)) this.gdglowKill1516(killer170, u);
        }
        if (direct && ctx.count && was && legal({ ...u, alive: true }) && landed(this, p, u, hp, shield, seq)) {
            const s = state(p),
                v = cfg(this).passive,
                a = s.targets[u.id] || (s.targets[u.id] = { n: 0, last: -Infinity });
            if (this.t - a.last >= v.timeout - 1e-8) a.n = 0;
            a.last = this.t;
            a.n++;
            if (a.n >= v.hits) {
                a.n = 0;
                if (p.alive && u.alive) {
                    const prior = this.gdglowDirect1516;
                    this.gdglowDirect1516 = null;
                    try {
                        this.damage(
                            p,
                            u,
                            v.base + v.perLevel * (p.level - 1) + (p.ap || 0) * v.ap,
                            true,
                            false,
                            3,
                            false,
                            -1
                        );
                    } finally {
                        this.gdglowDirect1516 = prior;
                    }
                    this.gdglowEvent1516(p, 'passive', { to: u.id, x: u.x, z: u.z });
                }
            }
        }
        return out;
    };
    P.gdglowHit1516 = function (p, u, n, slot, count = true, basic = false) {
        if (!p.alive || !u?.alive || u.team === p.team || this.schwarzUntargetable149m?.(u)) return false;
        const hp = u.hp,
            shield = u.shield || 0,
            seq = this.eventSeq || 0,
            old = this.gdglowDirect1516,
            ctx = p.oldBasic154,
            wasBasic = p.basic23;
        this.gdglowDirect1516 = { from: p.id, to: u.id, count, used: false };
        if (basic) {
            p.oldBasic154 = { primary: u, rewarded: false };
            p.basic23 = true;
        }
        try {
            this[slot === 1 || slot === 2 ? 'damageOverTime' : 'damage'](
                p,
                u,
                n,
                true,
                false,
                slot,
                false,
                slot === null ? -1 : slot
            );
        } finally {
            this.gdglowDirect1516 = old;
            p.oldBasic154 = ctx;
            p.basic23 = wasBasic;
        }
        return landed(this, p, u, hp, shield, seq);
    };
    P.attack = function (p, u, ...args) {
        if (!is(p)) return O.attack.call(this, p, u, ...args);
        if (
            !p.alive ||
            p.timeEnd159F?.until ||
            !u?.alive ||
            u.team === p.team ||
            u.chess23 ||
            p.cd > 0 ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            this.schwarzUntargetable149m?.(u) ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && D(p, u) > p.range + 1) ||
            this.attackMovementBlocked153?.(p)
        )
            return false;
        const s = state(p),
            life = s.life,
            enhanced = s.qEnd > this.t,
            v = cfg(this),
            flight = Math.max(v.basic.minimumFlight ?? 0.08, D(p, u) / v.basic.speed),
            amount = enhanced
                ? v.q.base[rank(p, 0)] + p.ad * v.q.ad + (p.ap || 0) * v.q.ap
                : p.ad * v.basic.ad + (p.ap || 0) * v.basic.ap;
        if (enhanced) {
            s.qEnd = 0;
            delete p.buffs.gdglow0;
        }
        p.cd = p.atkCd;
        this.startAttackMovement153?.(p, p.cd);
        this.fountainSpeedCancel159g?.(p);
        this.state23(p).attackSeq++;
        p.anim = 'attack';
        p.animUntil = this.t + (p.attackDuration153 || 0.45);
        if (Math.abs(u.z - p.z) > 0.01) p.face = u.z >= p.z ? 1 : -1;
        this.emit({
            type: 'attack',
            hero: 'gdglow',
            from: p.id,
            to: u.id,
            team: p.team,
            slot: enhanced ? 0 : null,
            isQ1516: enhanced,
            x: u.x,
            z: u.z,
            ox: p.x,
            oz: p.z,
            flight40: flight,
            attackDuration153: p.attackDuration153,
            attackMoveUntil153: p.attackMoveUntil153,
        });
        this.pending13.push({
            at: this.t + flight,
            flying195: this.projectileMeta195(p, u, flight),
            run: () => {
                if (!p.alive || state(p).life !== life || !u.alive) return;
                let slowApplied = false;
                const strike = j => {
                    if (!p.alive || state(p).life !== life || !u.alive) return;
                    const ok = this.gdglowHit1516(p, u, amount, enhanced ? 0 : null, true, j === 0);
                    if (ok) {
                        if (enhanced && !slowApplied && u.alive) {
                            slowApplied = true;
                            u.slow = Math.max(u.slow || 0, v.q.slowDuration);
                            u.slowPct23 = Math.max(u.slowPct23 || 0, v.q.slow);
                        }
                        this.gdglowEvent1516(p, enhanced ? 'qHit' : 'basicHit', {
                            slot: enhanced ? 0 : null,
                            to: u.id,
                            x: u.x,
                            z: u.z,
                            segment: j,
                        });
                    }
                };
                if (!enhanced) strike(0);
                else
                    for (const [j, offset] of v.q.offsets.entries()) {
                        if (!u.alive) break;
                        if (offset <= 0) strike(j);
                        else this.pending13.push({ at: this.t + offset, run: () => strike(j) });
                    }
            },
        });
        return true;
    };
    P.skill = function (p, i, point) {
        if (!is(p)) return O.skill.call(this, p, i, point);
        if (
            this.gdglowAIBlock1516 === p.id ||
            !p.alive ||
            p.timeEnd159F?.until ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !p.skillLv?.[i]
        )
            return false;
        const s = state(p),
            v = cfg(this)[['q', 'e', 'r'][i]];
        if (p.mp < v.mana || p.skillCd[i] > 1e-8 || (i === 1 && s.eEnd > this.t) || (i === 2 && s.r)) return false;
        p.mp -= v.mana;
        this.cancelRecall(p, '技能中断');
        this.fountainSpeedCancel159g?.(p);
        p.anim = 'attack';
        p.animUntil = Math.max(p.animUntil || 0, this.t + 0.25);
        if (i !== 1) p.skillCd[i] = this.gdglowCd1516(p, i);
        if (i === 0) {
            s.qEnd = this.t + v.duration;
            p.buffs.gdglow0 = { t: v.duration, duration: v.duration };
        }
        if (i === 1) {
            s.eEnd = this.t + v.duration;
            s.eNext = this.t + v.tick;
            const before = p.shield || 0;
            this.shield23(p, p, p.maxHp * v.shield, v.duration, 1);
            s.eShield = Math.max(0, (p.shield || 0) - before);
            p.buffs.gdglow1 = BrushImpact2513.remember(this, { t: v.duration, duration: v.duration });
            this.stats(p);
        }
        if (i === 2) {
            const castId = p.id + ':gdglow:' + ++s.seq;
            s.r = {
                series: SkillKit.sequence(
                    {
                        tickCount: v.pulses,
                        windup: v.delay,
                        interval: v.interval,
                        duration: v.delay + v.interval * (v.pulses - 1),
                    },
                    this.t
                ),
                id: castId,
                life: s.life,
                start: this.t,
                next: this.t + v.delay,
                pulse: 0,
                rank: rank(p, 2),
                radius: this.range149k(p, v.radius),
                targets: this.players.filter(u => u.alive && u.team !== p.team).map(u => u.id),
                stunned: new Set(),
            };
            BrushImpact2513.remember(this, s.r);
            for (const id of s.r.targets) {
                const u = this.players.find(u => u.id === id);
                this.gdglowEvent1516(p, 'rMark', {
                    slot: 2,
                    castId,
                    to: id,
                    targetTeam: u.team,
                    x: u.x,
                    z: u.z,
                    radius: s.r.radius,
                    duration: v.delay,
                    pulse: 0,
                });
            }
        }
        this.emit({
            type: 'skill',
            hero: 'gdglow',
            from: p.id,
            team: p.team,
            slot: i,
            x: p.x,
            z: p.z,
            ox: p.x,
            oz: p.z,
        });
        this.gdglowEvent1516(p, 'cast', {
            slot: i,
            duration: i === 2 ? v.delay + v.interval * (v.pulses - 1) : v.duration,
            radius: i === 0 ? 0 : this.range149k(p, v.radius),
            castId: s.r?.id,
        });
        return true;
    };
    P.gdglowUpdate1516 = function () {
        for (const p of this.players)
            if (is(p)) {
                const s = state(p),
                    v = cfg(this);
                if (!p.alive) {
                    if (s.wasAlive) {
                        s.life++;
                        s.wasAlive = false;
                        s.qEnd = 0;
                        s.targets = {};
                        delete p.buffs.gdglow0;
                        this.gdglowEndE1516(p, 'death');
                        if (s.r) this.gdglowEvent1516(p, 'rEnd', { slot: 2, castId: s.r.id, reason: 'death' });
                        s.r = null;
                    }
                    continue;
                }
                if (!s.wasAlive) {
                    s.wasAlive = true;
                    this.stats(p);
                }
                for (const [id, a] of Object.entries(s.targets))
                    if (this.t - a.last >= v.passive.timeout - 1e-8) delete s.targets[id];
                if (s.qEnd && s.qEnd <= this.t + 1e-8) {
                    s.qEnd = 0;
                    delete p.buffs.gdglow0;
                }
                while (s.eEnd > 0 && v.e.tick > 0 && s.eNext <= Math.min(this.t, s.eEnd) + 1e-8) {
                    const at = s.eNext;
                    s.eNext += v.e.tick;
                    for (const u of this.units.filter(
                        u => targetable(this, p, u) && D(p, u) <= this.range149k(p, v.e.radius)
                    ))
                        BrushImpact2513.resume(this, p.buffs.gdglow1, () =>
                            this.gdglowHit1516(p, u, v.e.base[rank(p, 1)] + (p.ap || 0) * v.e.ap, 1)
                        );
                    this.gdglowEvent1516(p, 'ePulse', { slot: 1, radius: this.range149k(p, v.e.radius), at });
                    if (!p.alive) break;
                }
                if (s.eEnd > 0 && s.eEnd <= this.t + 1e-8) this.gdglowEndE1516(p);
                const r = s.r;
                if (!r) continue;
                r.targets = r.targets.filter(id => this.players.some(u => u.id === id && u.alive));
                while (SkillKit.due(r.series, r.pulse, this.t, 1e-8)) {
                    const centers = r.targets.map(id => this.players.find(u => u.id === id)),
                        targets = this.units.filter(
                            u => targetable(this, p, u) && centers.some(a => D(u, a) <= r.radius)
                        );
                    r.pulse++;
                    for (const u of targets) {
                        const ok = BrushImpact2513.resume(this, r, () =>
                            this.gdglowHit1516(p, u, v.r.base[r.rank] + (p.ap || 0) * v.r.ap, 2)
                        );
                        if (ok && u.alive && !r.stunned.has(u.id)) {
                            r.stunned.add(u.id);
                            this.control23(u, 'stun', v.r.stun, p);
                        }
                    }
                    for (const u of centers)
                        this.gdglowEvent1516(p, 'rPulse', {
                            slot: 2,
                            castId: r.id,
                            to: u.id,
                            targetTeam: u.team,
                            x: u.x,
                            z: u.z,
                            radius: r.radius,
                            pulse: r.pulse,
                        });
                    r.next += r.series.interval;
                    r.targets = r.targets.filter(id => this.players.some(u => u.id === id && u.alive));
                }
                if (r.pulse >= r.series.tickCount) {
                    this.gdglowEvent1516(p, 'rEnd', { slot: 2, castId: r.id });
                    s.r = null;
                }
            }
    };
    P.tick = function (dt = 0.05) {
        if (!this.c.heroes.gdglow || this.result) return O.tick.call(this, dt);
        const before = this.t;
        for (const p of this.players) if (is(p) && !p.alive && state(p).wasAlive) this.gdglowUpdate1516();
        const out = O.tick.call(this, dt);
        if (this.t > before && !this.result) this.gdglowUpdate1516();
        return out;
    };
    P.refreshSkills1512 = function (p, ...a) {
        const out = O.refreshSkills1512.call(this, p, ...a);
        if (is(p) && state(p).eEnd > this.t) p.skillCd[1] = 0;
        return out;
    };
    P.gdglowPositionVisible1516 = function (team, pt, targetTeam) {
        return (
            !team ||
            team === targetTeam ||
            this.visible(team, { x: pt.x, z: pt.z, kind: 'minion', team: targetTeam || 'N', alive: true })
        );
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        if (!this.c.heroes.gdglow) return out;
        for (const row of [...out.units, ...out.roster]) {
            const p = SnapshotIndex173.find(this, 'players', row.id);
            if (!is(p)) continue;
            const s = state(p),
                v = cfg(this);
            row.gdglow1516 = {
                qReady: s.qEnd > this.t,
                qRemaining: Math.max(0, s.qEnd - this.t),
                eRemaining: Math.max(0, s.eEnd - this.t),
                eRadius: this.range149k(p, v.e.radius),
                eDuration: v.e.duration,
                rRemaining: s.r
                    ? Math.max(0, s.r.next + (s.r.series.tickCount - 1 - s.r.pulse) * s.r.series.interval - this.t)
                    : 0,
                rPulse: s.r?.pulse || 0,
                penetration: v.passive.pen + v.passive.penPerLevel * (p.level - 1),
            };
        }
        out.gdglowMarks1516 = [];
        for (const p of this.players)
            if (is(p) && state(p).r) {
                const r = state(p).r;
                for (const id of r.targets) {
                    const u = this.players.find(u => u.id === id);
                    if (!u?.alive || !this.gdglowPositionVisible1516(team, u, u.team)) continue;
                    out.gdglowMarks1516.push({
                        id: r.id + ':' + id,
                        castId: r.id,
                        owner: p.id,
                        team: p.team,
                        to: id,
                        x: u.x,
                        z: u.z,
                        radius: r.radius,
                        remaining: Math.max(
                            0,
                            r.next + (r.series.tickCount - 1 - r.pulse) * r.series.interval - this.t
                        ),
                        pulse: r.pulse,
                        delayRemaining: Math.max(0, r.next - this.t),
                    });
                }
            }
        out.events = out.events.filter(
            e =>
                e.type !== 'gdglow1516' &&
                !(
                    e.hero === 'gdglow' &&
                    e.type === 'hit' &&
                    !this.gdglowPositionVisible1516(team, e, this.units.find(u => u.id === e.to)?.team)
                )
        );
        for (const e of this.events)
            if (e.type === 'gdglow1516' && this.t - e.time < 1.2) {
                const positional = ['rMark', 'rPulse', 'qHit', 'basicHit', 'passive'].includes(e.action),
                    target = this.units.find(u => u.id === e.to),
                    show = positional
                        ? this.gdglowPositionVisible1516(team, e, e.targetTeam || target?.team)
                        : !team || e.team === team || this.gdglowPositionVisible1516(team, e, e.team);
                if (show) out.events.push({ ...e });
            }
        out.events.sort((a, b) => a.id - b.id);
        return out;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        const old = this.gdglowAIBlock1516;
        this.gdglowAIBlock1516 = p.id;
        let out;
        try {
            out = O.ai.call(this, p, dt);
        } finally {
            this.gdglowAIBlock1516 = old;
        }
        if (!p.alive || p.retreat || p.stun > 0 || p.air149y?.until > this.t) return out;
        const enemies = this.enemies(p, 24).filter(u => targetable(this, p, u)),
            near = enemies.filter(u => D(p, u) <= this.range149k(p, cfg(this).e.radius)),
            heroes = this.players.filter(u => u.alive && u.team !== p.team);
        if (heroes.some(u => u.hp / u.maxHp < 0.35) || enemies.filter(u => u.kind === 'hero').length >= 2)
            this.skill(p, 2, p);
        if (near.length && (p.hp / p.maxHp < 0.8 || near.some(u => u.kind === 'hero'))) this.skill(p, 1, p);
        if (enemies.some(u => D(p, u) <= p.range + 1) && state(p).qEnd <= this.t) this.skill(p, 0, p);
        return out;
    };
}
