function installMudrock1512(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of [
        'stats',
        'attack',
        'damage',
        'skill',
        'tick',
        'snapshot',
        'move',
        'intent',
        'summon',
        'control23',
        'air149y',
        'ai',
    ])
        O[k] = P[k];
    const is = p => p?.hero === 'mudrock',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        cfg = m => m.c.heroes.mudrock.mechanics1512;
    const initial = m => Math.min(cfg(m).guard.max, cfg(m).guard.initialShields ?? 1),
        state = (m, p) =>
            p.mudrock1512 ||
            (p.mudrock1512 = {
                shields: p.alive ? initial(m) : 0,
                progress: 0,
                pressure: 0,
                hitAt: -1e9,
                qEnd: 0,
                channelEnd: 0,
                rEnd: 0,
                cast: null,
                life: 0,
                wasAlive: !!p.alive,
            });
    const channel = (m, p) => is(p) && p.alive && state(m, p).channelEnd > m.t + 1e-8,
        locked = (m, p) => channel(m, p) || (is(p) && state(m, p).cast?.end > m.t + 1e-8);
    registerCastMoveLock(['mudrock'], locked);
    const legal = u => u?.alive && !['base', 'tower', 'support1512'].includes(u.kind) && !u.chess23;
    const hit = (m, p, u, hp, shield, seq) =>
        u.hp < hp ||
        (u.shield || 0) < shield ||
        m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
    const slow = (u, n, t) => {
        u.slow = Math.max(u.slow || 0, t);
        u.slowPct23 = Math.max(u.slowPct23 || 0, n);
    };
    P.mudrockEvent1512 = function (p, action, extra = {}) {
        this.emit({
            type: 'mudrock1512',
            hero: 'mudrock',
            from: p.id,
            team: p.team,
            x: p.x,
            z: p.z,
            action,
            ...extra,
        });
    };
    P.mudrockReduction1512 = function (p, u) {
        const source = p?.hero ? p : this.players.find(a => a.id === p?.owner);
        return is(u) && u.alive
            ? cfg(this).kin.sarkazHeroes.includes(source?.hero)
                ? cfg(this).kin.sarkaz
                : cfg(this).kin.normal
            : 0;
    };
    P.mudrockCd1512 = function (p, i) {
        return (cfg(this)[['q', 'e', 'r'][i]].cd[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0));
    };
    P.mudrockPressure1512 = function (p, n) {
        state(this, p).pressure = Math.min(cfg(this).kin.pressureMax, state(this, p).pressure + n);
    };
    P.cancelMudrock1512 = function (p, reason = 'cancel') {
        if (!is(p)) return;
        const s = state(this, p),
            active = !!s.cast || s.channelEnd > this.t;
        s.cast = null;
        s.channelEnd = 0;
        s.life++;
        if (active) this.mudrockEvent1512(p, 'cancel', { reason });
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (is(p)) {
            const s = state(this, p),
                v = cfg(this);
            if (s.qEnd > this.t) p.armor *= 1 + v.q.armor[rank(p, 0)];
            if (s.rEnd > this.t) {
                p.ad *= 1 + v.r.attack[rank(p, 2)];
                p.armor *= 1 + v.r.armor[rank(p, 2)];
                p.as = Math.min(2.5, p.as * (1 + v.r.as));
            }
            p.range = this.baseRange149k(p);
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        return out;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...args) {
        if (p?.timeEnd159F?.until || u?.timeEnd159F?.until)
            return O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args);
        if (is(u) && u.alive && p && p.team !== u.team && Number.isFinite(n) && n > 0) {
            if (channel(this, u)) return 0;
            const s = state(this, u),
                v = cfg(this);
            if (s.shields > 0) {
                s.shields--;
                BrushImpact2513.confirm(this, p, u, slot, magic);
                this.recordHeroImpact170(p, u, 'shield');
                this.cancelRecall(u, '石盾受击');
                u.lastHit = this.t;
                if (p.kind === 'hero') {
                    u.damageBy = u.damageBy || {};
                    u.damageBy[p.id] = this.t;
                    p.revealed = p.revealed || {};
                    p.revealed[u.team] = this.t + 1.5;
                    p.brushRevealedUntil = this.t + 1.5;
                    for (const t of this.units)
                        if (t.alive && ['tower', 'base'].includes(t.kind) && t.team === u.team && D(t, p) <= t.range) {
                            t.aggro = p.id;
                            t.aggroUntil = this.t + 3;
                        }
                }
                const steps = Math.max(1, (v.guard.healMaxLevel ?? 18) - 1),
                    rate =
                        v.guard.healLow +
                        ((v.guard.healHigh - v.guard.healLow) * Math.max(0, Math.min(steps, u.level - 1))) / steps,
                    healed = this.heal(u, u.maxHp * rate, u, 'ability');
                u.skillCd[1] = Math.max(0, u.skillCd[1] - v.guard.cdRefund);
                this.mudrockPressure1512(u, v.guard.pressure);
                this.mudrockEvent1512(u, 'guardBreak', {
                    attacker: p.id,
                    n: Math.round(healed || 0),
                    shields: s.shields,
                    pressure: s.pressure,
                });
                return 0;
            }
        }
        const alive = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0,
            seq = this.eventSeq || 0,
            basic = is(p) && p.oldBasic154?.primary === u && !p.mudrockSplash1512 && slot === null,
            out = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args),
            landed = alive && p && u && p.team !== u.team && hit(this, p, u, hp, shield, seq);
        if (
            landed &&
            is(u) &&
            u.alive &&
            (p.kind === 'hero' || (p.kind === 'camp' && (p.boss23 || ['blue', 'red', 'golem'].includes(p.camp))))
        ) {
            const s = state(this, u),
                v = cfg(this).kin;
            if (this.t - s.hitAt >= v.hitGate - 1e-8) {
                s.hitAt = this.t;
                this.mudrockPressure1512(u, v.pressurePerHit ?? 1);
                u.skillCd[1] = Math.max(0, u.skillCd[1] - v.hitCdRefund);
            }
        }
        if (landed && basic && state(this, p).rEnd > this.t) {
            const v = cfg(this).r,
                others = this.enemies(p, this.range149k(p, v.splashRadius), u, true)
                    .filter(a => a !== u && legal(a))
                    .sort((a, b) => D(a, u) - D(b, u) || a.id.localeCompare(b.id))
                    .slice(0, v.splashExtraTargets);
            p.mudrockSplash1512 = true;
            try {
                for (const a of others)
                    this.damage(p, a, this.amount149k(p, 2, 'damage', p.ad * v.splashAd), false, false, 2);
            } finally {
                p.mudrockSplash1512 = false;
            }
            if (others.length)
                this.mudrockEvent1512(p, 'splash', {
                    slot: 2,
                    to: u.id,
                    x: u.x,
                    z: u.z,
                    targets: others.map(a => a.id),
                });
        }
        if (alive && is(u) && !u.alive) {
            const s = state(this, u);
            s.shields = 0;
            s.progress = 0;
            s.pressure = 0;
            s.qEnd = 0;
            s.channelEnd = 0;
            s.rEnd = 0;
            s.cast = null;
            s.life++;
            s.wasAlive = false;
            this.stats(u);
            this.mudrockEvent1512(u, 'cancel', { reason: 'death' });
        }
        return out;
    };
    P.attack = function (p, ...args) {
        if (locked(this, p)) return false;
        return O.attack.call(this, p, ...args);
    };
    P.move = function (p, ...args) {
        if (locked(this, p)) return false;
        return O.move.call(this, p, ...args);
    };
    P.summon = function (p, ...args) {
        if (locked(this, p)) return false;
        return O.summon.call(this, p, ...args);
    };
    P.intent = function (id, c, ...args) {
        const p = this.players.find(a => a.id === id);
        if (locked(this, p) && ['move', 'moveTo', 'attack', 'recall', 'heal', 'summon', 'skill'].includes(c?.type))
            return false;
        return O.intent.call(this, id, c, ...args);
    };
    P.control23 = function (u, ...args) {
        if (channel(this, u)) return false;
        return O.control23.call(this, u, ...args);
    };
    P.air149y = function (p, u, ...args) {
        if (channel(this, u)) return false;
        return O.air149y.call(this, p, u, ...args);
    };
    P.mudrockHammer1512 = function (p, empowered) {
        const v = cfg(this).e,
            ix = rank(p, 1),
            radius = this.range149k(p, v.radius),
            targets = this.enemies(p, radius, p, true).filter(legal);
        let hits = 0,
            full = false;
        for (const u of targets) {
            const hp = u.hp,
                shield = u.shield || 0,
                seq = this.eventSeq || 0,
                n = this.amount149k(
                    p,
                    1,
                    'damage',
                    (v.base[ix] + p.ad * v.ad + p.armor * v.armor) * (empowered ? v.empowerDamage : 1)
                );
            this.damage(p, u, n, false, false, 1);
            if (!hit(this, p, u, hp, shield, seq)) continue;
            hits++;
            if (u.kind === 'hero' || ['camp', 'crab'].includes(u.kind)) full = true;
            if (u.alive) {
                if (empowered) this.control23(u, 'stun', v.stun, p);
                else slow(u, v.slow, v.slowDuration);
            }
        }
        const healed = hits
            ? this.heal(
                  p,
                  this.amount149k(p, 1, 'heal', p.maxHp * v.heal[ix] * (full ? 1 : (v.minionHealMultiplier ?? 0.5))),
                  p,
                  'ability',
                  1
              )
            : 0;
        this.mudrockEvent1512(p, 'hammer', { slot: 1, empowered, radius, hits, n: Math.round(healed || 0) });
    };
    P.skill = function (p, i, point) {
        if (!is(p)) return O.skill.call(this, p, i, point);
        if (
            this.mudrockAIBlock1512 === p.id ||
            !p.alive ||
            p.timeEnd159F?.until ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            locked(this, p) ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !p.skillLv?.[i] ||
            p.skillCd[i] > 1e-8
        )
            return false;
        const s = state(this, p),
            v = cfg(this)[['q', 'e', 'r'][i]],
            sk = this.c.heroes.mudrock.skills[i];
        if (p.mp < sk.mana || (i === 0 && s.qEnd > this.t) || (i === 2 && s.rEnd > this.t)) return false;
        p.mp -= sk.mana;
        p.skillCd[i] = this.mudrockCd1512(p, i);
        this.cancelRecall(p, '技能中断');
        p.target = null;
        p.attackUntil = 0;
        p.dest = null;
        p.path = null;
        p.goal = null;
        p.input = { x: 0, z: 0 };
        p.attackMoveUntil153 = 0;
        this.state23(p).attackSeq++;
        p.anim = 'attack';
        p.animUntil = this.t + (i === 1 ? v.windup : i === 2 ? v.windup : 0.35);
        this.fountainSpeedCancel159g?.(p);
        this.emit({
            type: 'skill',
            hero: 'mudrock',
            from: p.id,
            team: p.team,
            slot: i,
            x: p.x,
            z: p.z,
            ox: p.x,
            oz: p.z,
        });
        if (i === 0) {
            s.qEnd = this.t + v.duration;
            s.shields = Math.min(cfg(this).guard.max, s.shields + (v.shieldGain ?? 1));
            this.stats(p);
            this.mudrockEvent1512(p, 'cast', { slot: i, duration: v.duration, shields: s.shields });
        }
        if (i === 1) {
            const empowered = s.pressure >= cfg(this).kin.pressureMax;
            if (empowered) s.pressure = 0;
            const life = s.life;
            s.cast = { slot: 1, end: this.t + v.windup, empowered };
            this.mudrockEvent1512(p, 'cast', { slot: i, duration: v.windup, empowered });
            this.pending13.push({
                at: s.cast.end,
                run: () => {
                    if (!p.alive || s.life !== life || s.cast?.slot !== 1) return;
                    s.cast = null;
                    if (p.stun > 0 || p.air149y?.until > this.t) {
                        this.mudrockEvent1512(p, 'cancel', { reason: 'control' });
                        return;
                    }
                    this.mudrockHammer1512(p, empowered);
                },
            });
        }
        if (i === 2) {
            s.channelEnd = this.t + v.windup;
            s.rRank = rank(p, 2);
            BrushImpact2513.remember(this, s);
            this.mudrockEvent1512(p, 'cast', { slot: i, duration: v.windup, radius: this.range149k(p, v.radius) });
        }
        return true;
    };
    const lifeSync = (m, p) => {
        const s = state(m, p);
        if (!p.alive && s.wasAlive) {
            s.shields = 0;
            s.progress = 0;
            s.pressure = 0;
            s.qEnd = 0;
            s.channelEnd = 0;
            s.rEnd = 0;
            s.cast = null;
            s.life++;
            s.wasAlive = false;
        } else if (p.alive && !s.wasAlive) {
            s.wasAlive = true;
            s.shields = initial(m);
            s.progress = 0;
            s.pressure = 0;
            s.hitAt = -1e9;
            m.mudrockEvent1512(p, 'guardGain', { shields: s.shields, respawn: true });
        }
    };
    P.tick = function (dt = 0.05) {
        for (const p of this.players)
            if (is(p)) {
                lifeSync(this, p);
                const s = state(this, p);
                if (channel(this, p)) {
                    p.stun = 0;
                    p.root23 = 0;
                    p.air149y = null;
                    p.input = { x: 0, z: 0 };
                    p.dest = null;
                    p.path = null;
                    p.goal = null;
                    p.target = null;
                    p.attackUntil = 0;
                }
            }
        const out = O.tick.call(this, dt);
        if (this.result) return out;
        for (const p of this.players)
            if (is(p)) {
                lifeSync(this, p);
                if (!p.alive || p.timeEnd159F?.until) continue;
                const s = state(this, p),
                    v = cfg(this);
                if (s.shields < v.guard.max) {
                    s.progress += dt;
                    while (s.progress >= v.guard.interval - 1e-8 && s.shields < v.guard.max) {
                        s.progress = Math.max(0, s.progress - v.guard.interval);
                        s.shields++;
                        this.mudrockEvent1512(p, 'guardGain', { shields: s.shields });
                    }
                } else s.progress = 0;
                if (s.channelEnd > 0) {
                    const radius = this.range149k(p, v.r.radius);
                    for (const u of this.enemies(p, radius, p, true).filter(legal)) {
                        slow(u, v.r.slow, v.r.slowRefresh ?? 0.15);
                        this.recordHeroDebuff170(p, u, v.r.slowRefresh ?? 0.15, v.r.slow);
                    }
                    if (this.t >= s.channelEnd - 1e-8) {
                        s.channelEnd = 0;
                        s.rEnd = this.t + v.r.duration[s.rRank];
                        this.stats(p);
                        p.skillCd[1] = 0;
                        let hits = 0;
                        for (const u of this.enemies(p, radius, p, true).filter(legal)) {
                            const hp = u.hp,
                                shield = u.shield || 0,
                                seq = this.eventSeq || 0;
                            BrushImpact2513.resume(this, s, () =>
                                this.damage(
                                    p,
                                    u,
                                    this.amount149k(p, 2, 'damage', v.r.base[s.rRank] + p.ad * v.r.ad),
                                    false,
                                    false,
                                    2
                                )
                            );
                            if (hit(this, p, u, hp, shield, seq)) {
                                hits++;
                                if (u.alive) this.control23(u, 'stun', v.r.stun[s.rRank], p);
                            }
                        }
                        this.mudrockEvent1512(p, 'rise', {
                            slot: 2,
                            radius,
                            hits,
                            duration: v.r.duration[s.rRank],
                            stun: v.r.stun[s.rRank],
                        });
                        p.anim = 'idle';
                        p.animUntil = this.t;
                    }
                }
                let recalc = false;
                if (s.qEnd && s.qEnd <= this.t) {
                    s.qEnd = 0;
                    recalc = true;
                }
                if (s.rEnd && s.rEnd <= this.t) {
                    s.rEnd = 0;
                    recalc = true;
                    this.mudrockEvent1512(p, 'end', { slot: 2 });
                }
                if (recalc) this.stats(p);
            }
        return out;
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        for (const row of out.units) {
            const p = SnapshotIndex173.find(this, 'units', row.id);
            if (!is(p)) continue;
            const s = state(this, p),
                v = cfg(this);
            row.mudrock1512 = {
                shields: s.shields,
                maxShields: v.guard.max,
                shieldProgress: s.progress,
                shieldInterval: v.guard.interval,
                pressure: s.pressure,
                maxPressure: v.kin.pressureMax,
                qRemaining: Math.max(0, s.qEnd - this.t),
                channelRemaining: Math.max(0, s.channelEnd - this.t),
                rRemaining: Math.max(0, s.rEnd - this.t),
                rDuration: v.r.duration[s.rRank ?? rank(p, 2)],
                cast: s.cast
                    ? { slot: s.cast.slot, remaining: Math.max(0, s.cast.end - this.t), empowered: s.cast.empowered }
                    : null,
            };
        }
        return out;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        if (p.alive && !locked(this, p)) {
            const near = this.enemies(p, this.range149k(p, cfg(this).e.radius), p, true).filter(legal),
                heroes = near.filter(u => u.kind === 'hero'),
                s = state(this, p);
            if (heroes.length && (heroes.length >= 2 || p.hp / p.maxHp < 0.45)) this.skill(p, 2, p);
            else if (
                near.length &&
                (p.hp / p.maxHp < 0.8 || s.pressure >= cfg(this).kin.pressureMax || near.length >= 2)
            )
                this.skill(p, 1, p);
            else if (near.length && s.shields < 2) this.skill(p, 0, p);
        }
        const prev = this.mudrockAIBlock1512;
        this.mudrockAIBlock1512 = p.id;
        let out;
        try {
            out = O.ai.call(this, p, dt);
        } finally {
            this.mudrockAIBlock1512 = prev;
        }
        return out;
    };
}
