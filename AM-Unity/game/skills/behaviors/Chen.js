function installChen152(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of [
        'stats',
        'damage',
        'skill',
        'attack',
        'tick',
        'snapshot',
        'move',
        'intent',
        'summon',
        'control23',
        'ai',
    ])
        O[k] = P[k];
    const is = p => p?.hero === 'chen',
        building = u => ['tower', 'base', 'construct'].includes(u?.kind),
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        cfg = (m, p) => m.c.heroes.chen.mechanics152,
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        state = p => p.chen152 || (p.chen152 = { stacks: 0, progress: 0, life: 0, cast: null, wasAlive: p.alive });
    const locked = p => is(p) && !!state(p).cast,
        immune = (m, p) => is(p) && p.alive && state(p).cast?.slot === 2 && m.t < state(p).cast.end - 1e-8;
    registerCastMoveLock(['chen'], (m, p) => locked(p));
    const facing = (p, point) => {
        const d = point ? D(p, point) : 0;
        return d > 0.01 ? { dx: (point.x - p.x) / d, dz: (point.z - p.z) / d } : { dx: p.face >= 0 ? 1 : -1, dz: 0 };
    };
    P.chenEvent152 = function (p, action, extra = {}) {
        this.emit({ type: 'chen152', hero: 'chen', from: p.id, team: p.team, x: p.x, z: p.z, action, ...extra });
    };
    P.chenStacks152 = function (p, n, reason) {
        const s = state(p),
            v = cfg(this, p).passive,
            before = s.stacks;
        s.stacks = Math.min(v.max, Math.max(0, s.stacks + n));
        if (s.stacks === v.max) s.progress = 0;
        if (s.stacks !== before) this.chenEvent152(p, 'sword', { stacks: s.stacks, gain: s.stacks - before, reason });
    };
    P.chenCd152 = function (p, i) {
        return (cfg(this, p)[['q', 'e', 'r'][i]].cd[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0));
    };
    P.stats = function (p) {
        const r = O.stats.call(this, p);
        if (is(p)) {
            state(p);
            p.range = this.baseRange149k(p);
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        return r;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, fixed = false, ...args) {
        if (immune(this, u)) return;
        const before = u?.hp,
            shield = u?.shield || 0,
            seq = this.eventSeq || 0,
            wasAlive = !!u?.alive,
            mayGain =
                is(p) && p.alive && !this.extra23 && ((slot === null && p.chenBasic152) || slot === 0 || slot === 1),
            stack = is(p) ? state(p).stacks : 0;
        if (is(p) && !magic && !trueDmg) n *= 1 + stack * cfg(this, p).passive.physicalPerStack;
        const r = O.damage.call(this, p, u, n, magic, trueDmg, slot, fixed, ...args),
            hit =
                wasAlive &&
                ((u?.hp ?? before) < before ||
                    (u?.shield || 0) < shield ||
                    this.events.some(
                        e => e.id > seq && e.type === 'hit' && e.from === p?.id && e.to === u?.id && e.n > 0
                    ));
        if (mayGain && hit)
            this.chenStacks152(
                p,
                cfg(this, p).passive.stacksPerHit ?? 1,
                slot === null ? 'attack' : slot === 0 ? 'q' : 'e'
            );
        if (is(u) && wasAlive && !u.alive) {
            const s = state(u);
            s.cast = null;
            s.life++;
            s.wasAlive = false;
            this.chenEvent152(u, 'cancel');
        }
        return r;
    };
    P.control23 = function (u, ...args) {
        if (immune(this, u)) return;
        return O.control23.call(this, u, ...args);
    };
    P.move = function (p, ...args) {
        if (locked(p)) return false;
        return O.move.call(this, p, ...args);
    };
    P.attack = function (p, ...args) {
        if (locked(p)) return false;
        if (!is(p)) return O.attack.call(this, p, ...args);
        const previous = p.chenBasic152;
        p.chenBasic152 = true;
        try {
            return O.attack.call(this, p, ...args);
        } finally {
            p.chenBasic152 = previous;
        }
    };
    P.summon = function (p, ...args) {
        if (locked(p)) return false;
        return O.summon.call(this, p, ...args);
    };
    P.intent = function (id, c, ...args) {
        const p = this.players.find(p => p.id === id);
        if (locked(p) && ['recall', 'heal', 'summon', 'attack'].includes(c?.type)) return false;
        return O.intent.call(this, id, c, ...args);
    };
    P.chenTargets152 = function (p, c) {
        const v = cfg(this, p)[['q', 'e', 'r'][c.slot]],
            range = c.range;
        return this.enemies(p, range + (v.width || 0), p, true).filter(u => {
            if (building(u) || this.schwarzUntargetable149m?.(u)) return false;
            const x = u.x - c.x,
                z = u.z - c.z,
                along = x * c.dx + z * c.dz,
                across = Math.abs(x * c.dz - z * c.dx);
            if (c.slot === 0) {
                const d = Math.hypot(x, z);
                return d <= range + 1e-8 && (d < 0.001 || along / d >= Math.cos(v.angle / 2) - 1e-8);
            }
            return along >= 0 && along <= range + 1e-8 && across <= v.width / 2 + 1e-8;
        });
    };
    P.skill = function (p, i, point) {
        if (!is(p)) return O.skill.call(this, p, i, point);
        if (
            this.chenAIBlock152 === p.id ||
            !p.alive ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            locked(p) ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !p.skillLv?.[i]
        )
            return false;
        const s = state(p),
            h = this.c.heroes.chen,
            v = cfg(this, p)[['q', 'e', 'r'][i]],
            sk = h.skills[i];
        if (p.mp < sk.mana || p.skillCd[i] > 1e-8 || (i === 2 && s.stacks < cfg(this, p).passive.max)) return false;
        const dir = facing(p, validPoint(point) ? point : null),
            full = s.stacks === cfg(this, p).passive.max,
            ix = rank(p, i),
            range = this.range149k(p, v.range),
            start = this.t + v.windup,
            end = i === 2 ? this.t + v.duration : start;
        p.mp -= sk.mana;
        p.skillCd[i] = this.chenCd152(p, i);
        this.cancelRecall(p, '技能中断');
        p.target = null;
        p.attackUntil = 0;
        if (Math.abs(dir.dz) > 0.03) p.face = dir.dz > 0 ? 1 : -1;
        this.state23(p).seq++;
        this.state23(p).attackSeq = (this.state23(p).attackSeq || 0) + 1;
        p.anim = 'attack';
        p.animUntil = end;
        s.cast = BrushImpact2513.remember(this, {
            series: i === 2 ? SkillKit.sequence({ ...v, tickCount: v.hits }, this.t) : null,
            slot: i,
            start,
            end,
            life: s.life,
            x: p.x,
            z: p.z,
            dx: dir.dx,
            dz: dir.dz,
            range,
            full,
            ix,
            ad: p.ad,
            ap: p.ap || 0,
            ticks: 0,
        });
        if (i === 2) {
            this.chenStacks152(p, -cfg(this, p).passive.max, 'r');
            s.progress = 0;
        }
        this.emit({
            type: 'skill',
            hero: 'chen',
            from: p.id,
            slot: i,
            team: p.team,
            ox: p.x,
            oz: p.z,
            x: p.x + dir.dx * range,
            z: p.z + dir.dz * range,
        });
        this.chenEvent152(p, 'cast', {
            slot: i,
            dx: dir.dx,
            dz: dir.dz,
            tx: p.x + dir.dx * range,
            tz: p.z + dir.dz * range,
            range,
            width: v.width || 0,
            full,
            duration: Math.max(v.windup, i === 2 ? v.duration : 0),
            windup: v.windup,
        });
        return true;
    };
    P.chenStrike152 = function (p, c, tick = 0) {
        const v = cfg(this, p)[['q', 'e', 'r'][c.slot]];
        let total = 0;
        for (const u of this.chenTargets152(p, c)) {
            const hp = u.hp,
                shield = u.shield || 0,
                seq = this.eventSeq;
            if (c.slot === 0) this.damage(p, u, v.base[c.ix] + c.ad * v.ad, false, false, 0);
            else if (c.slot === 1) {
                this.damage(p, u, v.physical[c.ix] + c.ad * v.physicalAd, false, false, 1);
                if (u.alive) this.damage(p, u, v.magic[c.ix] + c.ad * v.magicAd + c.ap * v.ap, true, false, 1);
            } else if (!SkillKit.final(c.series, tick))
                this.damage(p, u, v.physical[c.ix] + c.ad * v.physicalAd, false, false, 2);
            else this.damage(p, u, v.magic[c.ix] + c.ad * v.magicAd + c.ap * v.ap, true, false, 2);
            const landed =
                u.hp < hp ||
                (u.shield || 0) < shield ||
                this.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
            if (landed) {
                total++;
                if (u.alive && !u.boss23 && !u.objective) {
                    if (c.slot === 0) this.control23(u, 'stun', v.stun, p);
                    if (c.slot === 1 && c.full) {
                        u.slow = Math.max(u.slow || 0, v.slowTime);
                        u.slowPct23 = Math.max(u.slowPct23 || 0, v.slow);
                    }
                }
                this.chenEvent152(p, 'hit', {
                    slot: c.slot,
                    to: u.id,
                    x: u.x,
                    z: u.z,
                    tick,
                    final: c.slot === 2 && SkillKit.final(c.series, tick),
                });
            }
        }
        this.chenEvent152(p, 'slash', {
            slot: c.slot,
            tick,
            final: c.slot === 2 && SkillKit.final(c.series, tick),
            dx: c.dx,
            dz: c.dz,
            range: c.range,
            width: v.width || 0,
            hits: total,
        });
    };
    P.chenUpdate152 = function (p, dt) {
        const s = state(p),
            c = s.cast;
        if (!c) return;
        if (!p.alive || c.life !== s.life || (c.slot !== 2 && (p.stun > 0 || p.air149y?.until > this.t))) {
            s.cast = null;
            this.chenEvent152(p, 'cancel', { slot: c.slot });
            return;
        }
        if (c.slot === 2) {
            p.stun = 0;
            p.root23 = 0;
            delete p.air149y;
            p.anim = 'attack';
            p.animUntil = c.end;
            while (SkillKit.due(c.series, c.ticks, this.t, 1e-8)) {
                this.chenStrike152(p, c, c.ticks);
                c.ticks++;
            }
            if (this.t >= c.end - 1e-8) {
                s.cast = null;
                p.anim = 'idle';
                this.chenEvent152(p, 'end', { slot: 2 });
            }
        } else if (this.t >= c.start - 1e-8) {
            this.chenStrike152(p, c);
            s.cast = null;
            this.chenEvent152(p, 'end', { slot: c.slot });
        }
    };
    P.tick = function (dt = 0.05) {
        if (this.result) return O.tick.call(this, dt);
        for (const p of this.players)
            if (is(p)) {
                const s = state(p);
                if (s.cast?.slot === 2) {
                    p.stun = 0;
                    p.root23 = 0;
                    delete p.air149y;
                } else if (s.cast && (p.stun > 0 || !p.alive)) {
                    s.cast = null;
                    this.chenEvent152(p, 'cancel');
                }
            }
        const r = O.tick.call(this, dt);
        for (const p of this.players)
            if (is(p)) {
                const s = state(p);
                if (!p.alive && s.wasAlive) {
                    s.life++;
                    s.cast = null;
                    this.chenEvent152(p, 'cancel');
                }
                s.wasAlive = p.alive;
                this.chenUpdate152(p, dt);
                if (p.alive && s.cast?.slot !== 2 && s.stacks < cfg(this, p).passive.max) {
                    s.progress += dt;
                    while (s.progress >= cfg(this, p).passive.interval - 1e-8 && s.stacks < cfg(this, p).passive.max) {
                        s.progress = Math.max(0, s.progress - cfg(this, p).passive.interval);
                        this.chenStacks152(p, cfg(this, p).passive.naturalGain ?? 1, 'auto');
                    }
                }
            }
        return r;
    };
    P.snapshot = function (team) {
        const r = O.snapshot.call(this, team);
        for (const row of r.units) {
            const p = SnapshotIndex173.find(this, 'units', row.id);
            if (is(p)) {
                const s = state(p),
                    c = s.cast;
                row.chen152 = {
                    stacks: s.stacks,
                    max: cfg(this, p).passive.max,
                    progress: s.progress,
                    interval: cfg(this, p).passive.interval,
                    physicalBonus: s.stacks * cfg(this, p).passive.physicalPerStack,
                    cast: c
                        ? {
                              slot: c.slot,
                              remaining: Math.max(0, c.end - this.t),
                              duration:
                                  c.slot === 2 ? cfg(this, p).r.duration : cfg(this, p)[c.slot ? 'e' : 'q'].windup,
                              dx: c.dx,
                              dz: c.dz,
                              range: c.range,
                              ticks: c.ticks,
                          }
                        : null,
                    invincible: immune(this, p),
                };
            }
        }
        return r;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        if (p.alive && !locked(p)) {
            const spec = cfg(this, p),
                u = this.enemies(p, Math.max(spec.q.range, spec.e.range, spec.r.range))
                    .filter(u => !building(u))
                    .sort((a, b) => Number(b.kind === 'hero') - Number(a.kind === 'hero') || D(a, p) - D(b, p))[0];
            if (u) {
                if (state(p).stacks === spec.passive.max && p.skillLv[2] && D(p, u) <= spec.r.range)
                    this.skill(p, 2, u);
                if (!locked(p) && D(p, u) <= spec.q.range) this.skill(p, 0, u);
                if (!locked(p) && D(p, u) <= spec.e.range) this.skill(p, 1, u);
            }
        }
        const prev = this.chenAIBlock152;
        this.chenAIBlock152 = p.id;
        try {
            return O.ai.call(this, p, dt);
        } finally {
            this.chenAIBlock152 = prev;
        }
    };
}
