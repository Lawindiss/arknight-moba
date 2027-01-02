function installSwire158(Match) {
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
        'air149y',
        'ai',
        'costWave100',
    ])
        O[k] = P[k];
    const is = p => p?.hero === 'swire2',
        dist = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        spec = m => m.c.heroes.swire2.mechanics158;
    const state = (m, p) =>
            p.swire158 ||
            (p.swire158 = {
                coins: spec(m).coins.initial ?? 3,
                revives: 0,
                progress: 0,
                reviveUsed: false,
                life: 0,
                wasAlive: !!p.alive,
                cast: null,
                seq: 0,
            }),
        locked = (m, p) => is(p) && !!state(m, p).cast && m.t < state(m, p).cast.end - 1e-8,
        immune = (m, p) => p?.alive && locked(m, p) && state(m, p).cast.slot === 2;
    const targetable = u => u?.alive && !['tower', 'base'].includes(u.kind),
        legal = u => targetable(u) && !u.noBounty149f && !u.chess23;
    const slow = (u, n, t) => {
        u.slow = Math.max(u.slow || 0, t);
        u.slowPct23 = Math.max(u.slowPct23 || 0, n);
    };
    const hit = (m, p, u, before, shield, seq) =>
        u.hp < before ||
        (u.shield || 0) < shield ||
        m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
    P.swireEvent158 = function (p, action, extra = {}) {
        this.emit({ type: 'swire158', hero: 'swire2', from: p.id, team: p.team, x: p.x, z: p.z, action, ...extra });
    };
    P.swireFee158 = function () {
        const v = spec(this).revive;
        return Math.min(v.maxTeamCost, v.baseTeamCost + v.costIncrease * Math.floor(this.t / v.increaseEverySeconds));
    };
    P.swireCd158 = function (p, i) {
        return (spec(this)[['q', 'e', 'r'][i]].cd[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0));
    };
    P.swireCoins158 = function (p, n, reason) {
        const s = state(this, p),
            v = spec(this).coins,
            b = s.coins;
        s.coins = Math.max(0, Math.min(v.max, s.coins + n));
        if (s.coins === v.max) s.progress = 0;
        if (s.coins !== b) this.swireEvent158(p, 'coin', { gain: s.coins - b, coins: s.coins, reason });
    };
    P.swireLethal158 = function (p) {
        if (
            !is(p) ||
            !p.alive ||
            p.hp > 0 ||
            (state(this, p).revives ?? 0) >= (spec(this).revive.chargesPerLife ?? 1) ||
            state(this, p).reviveUsed ||
            !((spec(this).revive.restoredMaxHpFraction ?? 1) > 0)
        )
            return false;
        const fee = this.swireFee158();
        if (!this.spendTeamCost158(p.team, fee)) return false;
        const s = state(this, p),
            v = spec(this).revive;
        s.revives = (s.revives ?? 0) + 1;
        s.reviveUsed = s.revives >= (v.chargesPerLife ?? 1);
        p.hp = p.maxHp * (v.restoredMaxHpFraction ?? 1);
        this.swireEvent158(p, 'revive', { fee, n: Math.round(p.hp) });
        return true;
    };
    P.stats = function (p) {
        const result = O.stats.call(this, p);
        if (is(p)) {
            state(this, p);
            p.range = this.baseRange149k(p);
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        return result;
    };
    P.damage = function (p, u, ...args) {
        if (immune(this, u)) return;
        const alive = !!u?.alive,
            assist = alive && u.kind === 'hero' ? { ...u.damageBy } : null,
            owner = this.costOwner149g?.(p) || p;
        if (alive && u.swireDeath158) delete u.swireDeath158;
        const result = O.damage.call(this, p, u, ...args);
        if (alive && u && !u.alive && !u.swireDeath158) {
            u.swireDeath158 = true;
            const credited170 = this.creditedHero170(p, u) || owner;
            if (!u.noBounty149f) {
                if (u.kind === 'hero') {
                    for (const a of this.players)
                        if (
                            is(a) &&
                            a.team !== u.team &&
                            (a.id === credited170?.id || (assist?.[a.id] !== undefined && this.t - assist[a.id] < (spec(this).coins.assistWindow ?? 10)))
                        )
                            this.swireCoins158(
                                a,
                                spec(this).coins.heroTakedownReward ?? 1,
                                a.id === credited170?.id ? 'kill' : 'assist'
                            );
                } else if (is(owner) && ['minion', 'camp', 'crab'].includes(u.kind))
                    this.swireCoins158(
                        owner,
                        (u.kind === 'minion'
                            ? spec(this).coins.minionLastHitReward
                            : spec(this).coins.monsterLastHitReward) ?? 1,
                        'lastHit'
                    );
            }
            if (is(u)) {
                const s = state(this, u);
                s.cast = null;
                s.wasAlive = false;
                s.life++;
                this.swireTraps158 = (this.swireTraps158 || []).filter(t => t.owner !== u.id);
                this.swireShots158 = (this.swireShots158 || []).filter(t => t.owner !== u.id);
                this.swireEvent158(u, 'cancel');
            }
        }
        return result;
    };
    P.control23 = function (u, ...a) {
        if (immune(this, u)) return false;
        return O.control23.call(this, u, ...a);
    };
    P.air149y = function (p, u, ...a) {
        if (immune(this, u)) return false;
        return O.air149y.call(this, p, u, ...a);
    };
    P.move = function (p, ...a) {
        if (locked(this, p)) return false;
        return O.move.call(this, p, ...a);
    };
    P.attack = function (p, ...a) {
        if (locked(this, p)) return false;
        return O.attack.call(this, p, ...a);
    };
    P.summon = function (p, ...a) {
        if (locked(this, p)) return false;
        return O.summon.call(this, p, ...a);
    };
    P.intent = function (id, c, ...a) {
        const p = this.players.find(p => p.id === id);
        if (p && locked(this, p) && ['recall', 'heal', 'summon', 'attack'].includes(c?.type)) return false;
        return O.intent.call(this, id, c, ...a);
    };
    P.swireLayout158 = function (p, point) {
        const v = spec(this).e,
            r = this.range149k(p, v.range),
            target = validPoint(point) ? point : p,
            d = dist(p, target),
            f = d > r ? r / d : 1,
            at = { x: p.x + (target.x - p.x) * f, z: p.z + (target.z - p.z) * f },
            inside = q =>
                Math.abs(q.x) <= this.map.halfX - 0.7 &&
                Math.abs(q.z) <= this.map.halfZ - 0.7 &&
                this.nav.walkClear24(q.x, q.z);
        if (!(v.maxActiveGroups > 0)) return null;
        const layout = SkillKit.placement(
            at,
            v.pattern,
            v.axisSpacing,
            Math.min(v.maxCoinCost, state(this, p).coins),
            v.maxBottlesPerCast ?? Infinity,
            inside
        );
        return layout && { at, points: layout.points, coins: layout.groups };
    };
    P.swireTarget158 = function (p, point) {
        const range = this.range149k(p, spec(this).q.range),
            pool = this.friends(p, range).filter(u => u.kind === 'hero' && u.alive),
            explicit = validPoint(point)
                ? this.players
                      .filter(
                          u => u.team === p.team && u.alive && dist(u, point) <= (spec(this).q.allyPickRadius ?? 2.5)
                      )
                      .sort((a, b) => dist(a, point) - dist(b, point) || a.id.localeCompare(b.id))[0]
                : null;
        if (explicit && dist(explicit, p) > range) return null;
        if (explicit && explicit !== p) return explicit.hp < explicit.maxHp ? explicit : null;
        if (p.hp < p.maxHp) return p;
        return (
            pool
                .filter(u => u.hp < u.maxHp)
                .sort(
                    (a, b) => a.hp / a.maxHp - b.hp / b.maxHp || dist(a, p) - dist(b, p) || a.id.localeCompare(b.id)
                )[0] || null
        );
    };
    P.skill = function (p, i, point) {
        if (!is(p)) return O.skill.call(this, p, i, point);
        if (
            this.swireAIBlock158 === p.id ||
            !p.alive ||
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
            v = spec(this)[['q', 'e', 'r'][i]],
            ix = rank(p, i);
        let target = null,
            layout = null;
        if (i === 0) {
            if (s.coins < (v.coinCost ?? 1) || !(target = this.swireTarget158(p, point))) return false;
        }
        if (i === 1 && !(layout = this.swireLayout158(p, point))) return false;
        if (i === 2 && s.coins < (v.minimumCoins ?? 1)) return false;
        const d = validPoint(point) ? dist(p, point) : 0,
            dx = d > 0.001 ? (point.x - p.x) / d : p.face >= 0 ? 1 : -1,
            dz = d > 0.001 ? (point.z - p.z) / d : 0,
            range = this.range149k(p, v.range),
            spent =
                i === 0
                    ? (v.coinCost ?? 1)
                    : i === 1
                      ? layout.coins
                      : v.consumeAllCoinsOnCast === false
                        ? (v.minimumCoins ?? 1)
                        : s.coins;
        if (i === 2 && spent <= 0) return false;
        this.swireCoins158(p, -spent, 'skill');
        p.skillCd[i] = this.swireCd158(p, i);
        this.cancelRecall(p, '技能中断');
        p.target = null;
        p.attackUntil = 0;
        this.state23(p).seq++;
        this.state23(p).attackSeq = (this.state23(p).attackSeq || 0) + 1;
        p.anim = 'attack';
        p.animUntil = this.t + (i === 2 ? v.windup + (spent - 1) * v.coinInterval + v.recovery : 0.45);
        if (Math.abs(dz) > 0.01) p.face = dz > 0 ? 1 : -1;
        this.emit({
            type: 'skill',
            hero: 'swire2',
            from: p.id,
            slot: i,
            team: p.team,
            ox: p.x,
            oz: p.z,
            x: i === 1 ? layout.at.x : i === 0 ? target.x : p.x + dx * range,
            z: i === 1 ? layout.at.z : i === 0 ? target.z : p.z + dz * range,
        });
        this.swireEvent158(p, 'cast', {
            slot: i,
            spent,
            to: target?.id,
            tx: layout?.at.x ?? target?.x ?? p.x + dx * range,
            tz: layout?.at.z ?? target?.z ?? p.z + dz * range,
            dx,
            dz,
            duration: p.animUntil - this.t,
        });
        if (i === 0) {
            const life = s.life,
                amount = this.amount149k(
                    p,
                    0,
                    'heal',
                    v.healBase[ix] + (p.ap || 0) * v.healAp + target.maxHp * v.healTargetMaxHp
                );
            s.cast = { slot: 0, duration: v.castTime, end: this.t + v.castTime };
            this.pending13.push({
                at: this.t + v.castTime - 1e-8,
                run: () => {
                    if (!p.alive || state(this, p).life !== life || !target.alive) return;
                    const n = this.heal(target, amount, p, 'ability');
                    this.support23?.(p, target, n);
                    this.swireEvent158(p, 'heal', {
                        slot: 0,
                        to: target.id,
                        x: target.x,
                        z: target.z,
                        n: Math.round(n || 0),
                    });
                },
            });
        }
        if (i === 1) {
            const group = p.id + ':' + ++s.seq;
            this.swireTraps158 ||= [];
            const groups = [...new Set(this.swireTraps158.filter(t => t.owner === p.id).map(t => t.group))];
            while (groups.length >= v.maxActiveGroups) {
                const first = groups.shift();
                this.swireTraps158 = this.swireTraps158.filter(t => t.group !== first);
            }
            for (const [j, at] of layout.points.entries())
                this.swireTraps158.push(
                    BrushImpact2513.remember(this, {
                        id: group + ':' + j,
                        group,
                        owner: p.id,
                        team: p.team,
                        ...at,
                        arm: this.t + v.armTime,
                        end: this.t + v.duration,
                        damage: v.damageBase[ix] + (p.ap || 0) * v.damageAp,
                    })
                );
            this.swireEvent158(p, 'place', {
                slot: 1,
                count: layout.points.length,
                group,
                x: layout.at.x,
                z: layout.at.z,
            });
        }
        if (i === 2) {
            s.cast = BrushImpact2513.remember(this, {
                slot: 2,
                duration: p.animUntil - this.t,
                series: SkillKit.sequence(
                    {
                        tickCount: spent,
                        windup: v.windup,
                        interval: v.coinInterval,
                        duration: v.windup + Math.max(0, spent - 1) * v.coinInterval + v.recovery,
                    },
                    this.t
                ),
                start: this.t + v.windup,
                end: p.animUntil,
                count: spent,
                sent: 0,
                dx,
                dz,
                range,
                damage: v.perCoinBase[ix] + p.ad * v.perCoinAd + (p.ap || 0) * v.perCoinAp,
            });
            p.path = null;
            p.goal = null;
        }
        return true;
    };
    P.swireKnock158 = function (p, u, dx, dz) {
        if (!u.alive || u.boss23 || u.objective || immune(this, u)) return;
        const v = spec(this).r;
        this.control23(u, 'stun', v.stun, p);
        const x = u.x,
            z = u.z;
        for (let a = 1; a <= 8; a++) {
            const nx = x + (dx * v.knockback * a) / 8,
                nz = z + (dz * v.knockback * a) / 8;
            if (
                Math.abs(nx) > this.map.halfX - 0.5 ||
                Math.abs(nz) > this.map.halfZ - 0.5 ||
                !this.nav.walkClear24(nx, nz)
            )
                break;
            u.x = nx;
            u.z = nz;
        }
        u.path = null;
    };
    P.swireUpdate158 = function (dt) {
        this.swireTraps158 ||= [];
        this.swireShots158 ||= [];
        const v = spec(this),
            now = this.t;
        for (const p of this.players)
            if (is(p)) {
                const s = state(this, p);
                if (!p.alive) {
                    if (s.wasAlive) {
                        s.life++;
                        s.cast = null;
                    }
                    s.wasAlive = false;
                    continue;
                }
                if (!s.wasAlive) {
                    s.wasAlive = true;
                    s.revives = 0;
                    s.reviveUsed = false;
                    delete p.swireDeath158;
                }
                const interval = Math.max(
                    v.coins.minimumInterval ?? 1,
                    v.coins.interval - (p.passiveLv || 0) * v.coins.intervalReductionPerPassiveRank
                );
                if (s.coins < v.coins.max) {
                    s.progress += dt;
                    while (s.progress >= interval - 1e-8 && s.coins < v.coins.max) {
                        s.progress = Math.max(0, s.progress - interval);
                        this.swireCoins158(p, 1, 'auto');
                    }
                } else s.progress = 0;
                const c = s.cast;
                if (c?.slot === 2) {
                    while (c.sent < c.count && SkillKit.due(c.series, c.sent, now, 1e-8)) {
                        const id = p.id + ':coin:' + ++s.seq;
                        this.swireShots158.push(
                            BrushImpact2513.inherit(c, {
                                id,
                                owner: p.id,
                                team: p.team,
                                x: p.x,
                                z: p.z,
                                ox: p.x,
                                oz: p.z,
                                dx: c.dx,
                                dz: c.dz,
                                range: c.range,
                                travel: 0,
                                speed: v.r.projectileSpeed,
                                damage: c.damage,
                                lastAt: now,
                            })
                        );
                        c.sent++;
                        this.swireEvent158(p, 'shot', {
                            slot: 2,
                            shotId: id,
                            x: p.x,
                            z: p.z,
                            dx: c.dx,
                            dz: c.dz,
                            range: c.range,
                            index: c.sent,
                            count: c.count,
                        });
                    }
                    p.anim = 'attack';
                    p.animUntil = c.end;
                }
                if (c && now >= c.end - 1e-8) {
                    s.cast = null;
                    p.anim = 'idle';
                    this.swireEvent158(p, 'end', { slot: c.slot });
                }
            }
        this.swireOverlap158 ||= new Map();
        const remove = new Set();
        for (const t of this.swireTraps158) {
            const p = this.players.find(p => p.id === t.owner);
            if (!p?.alive || now >= t.end - 1e-8) {
                remove.add(t.id);
                continue;
            }
            if (now < t.arm) continue;
            const enemies = this.units.filter(u => legal(u) && u.team !== p.team && dist(u, t) <= v.e.blastRadius);
            if (!enemies.some(u => dist(u, t) <= v.e.triggerRadius)) continue;
            remove.add(t.id);
            for (const u of enemies) {
                const key = t.group + '|' + u.id,
                    last = this.swireOverlap158.get(key),
                    overlap = last !== undefined && now - last < v.e.overlapWindow - 1e-8;
                if (!overlap) this.swireOverlap158.set(key, now);
                const hp = u.hp,
                    shield = u.shield || 0,
                    seq = this.eventSeq || 0;
                BrushImpact2513.resume(this, t, () =>
                    this.damage(p, u, t.damage * (overlap ? v.e.overlapDamageMultiplier : 1), true, false, 1)
                );
                if (hit(this, p, u, hp, shield, seq) && u.alive && !immune(this, u))
                    slow(u, v.e.slow, v.e.slowDuration);
            }
            this.swireEvent158(p, 'explode', { slot: 1, trapId: t.id, x: t.x, z: t.z, radius: v.e.blastRadius });
        }
        this.swireTraps158 = this.swireTraps158.filter(t => !remove.has(t.id));
        for (const [key, at] of this.swireOverlap158)
            if (now - at > v.e.duration + 1) this.swireOverlap158.delete(key);
        this.swireShots158 = this.swireShots158.filter(b => {
            if (b.logosCleared195) return false;
            const p = this.players.find(p => p.id === b.owner);
            if (!p?.alive) return false;
            const step = Math.min(b.range - b.travel, this.projectileStep195(b, Math.max(0, now - b.lastAt)));
            b.lastAt = now;
            const targets = this.units
                .filter(
                    u =>
                        targetable(u) &&
                        u.team !== p.team &&
                        dist(u, b) <= step + v.r.projectileWidth + 2 &&
                        !this.schwarzUntargetable149m?.(u)
                )
                .map(u => {
                    const x = u.x - b.x,
                        z = u.z - b.z;
                    return { u, along: x * b.dx + z * b.dz, across: Math.abs(x * b.dz - z * b.dx) };
                })
                .filter(
                    t =>
                        t.along >= -v.r.projectileWidth / 2 &&
                        t.along <= step + v.r.projectileWidth / 2 &&
                        t.across <= v.r.projectileWidth / 2
                )
                .sort((a, b) => a.along - b.along || a.u.id.localeCompare(b.u.id));
            if (targets.length) {
                const u = targets[0].u,
                    hp = u.hp,
                    shield = u.shield || 0,
                    seq = this.eventSeq || 0;
                BrushImpact2513.resume(this, b, () => this.damage(p, u, b.damage, true, false, 2));
                if (hit(this, p, u, hp, shield, seq)) this.swireKnock158(p, u, b.dx, b.dz);
                this.swireEvent158(p, 'coinHit', { slot: 2, shotId: b.id, to: u.id, x: u.x, z: u.z });
                return false;
            }
            b.x += b.dx * step;
            b.z += b.dz * step;
            b.travel += step;
            return b.travel < b.range - 1e-8;
        });
    };
    P.tick = function (dt = 0.05) {
        if (!this.c.heroes.swire2 || this.result) return O.tick.call(this, dt);
        for (const p of this.players)
            if (immune(this, p)) {
                p.stun = 0;
                p.root23 = 0;
                delete p.air149y;
            }
        const old = this.swireAutoTick158;
        this.swireAutoTick158 = true;
        let result;
        const before = this.t;
        try {
            result = O.tick.call(this, dt);
        } finally {
            this.swireAutoTick158 = old;
        }
        const elapsed = this.t - before;
        if (elapsed > 0 && !this.result) this.swireUpdate158(elapsed);
        return result;
    };
    P.costWave100 = function (team, tier, free = false, ...a) {
        if (
            this.swireAutoTick158 &&
            !free &&
            this.players.some(p => is(p) && p.team === team && p.alive && !state(this, p).reviveUsed) &&
            this.costPublic100()[team] - tier < this.swireFee158()
        )
            return false;
        return O.costWave100.call(this, team, tier, free, ...a);
    };
    P.snapshot = function (team) {
        const r = O.snapshot.call(this, team);
        if (!this.c.heroes.swire2) return r;
        const cfg = spec(this);
        for (const row of r.units) {
            const p = SnapshotIndex173.find(this, 'units', row.id);
            if (is(p)) {
                const s = state(this, p),
                    c = s.cast;
                row.swire158 = {
                    coins: s.coins,
                    max: cfg.coins.max,
                    progress: s.progress,
                    interval: Math.max(
                        cfg.coins.minimumInterval ?? 1,
                        cfg.coins.interval - (p.passiveLv || 0) * cfg.coins.intervalReductionPerPassiveRank
                    ),
                    reviveUsed: s.reviveUsed,
                    fee: this.swireFee158(),
                    canRevive: !s.reviveUsed && this.costPublic100()[p.team] >= this.swireFee158(),
                    cast: c
                        ? {
                              slot: c.slot,
                              remaining: Math.max(0, c.end - this.t),
                              duration: c.duration,
                              count: c.count,
                              sent: c.sent,
                              dx: c.dx,
                              dz: c.dz,
                          }
                        : null,
                    invincible: immune(this, p),
                };
            }
        }
        const visible = o => o.team === team || this.visible(team, { ...o, kind: 'minion', alive: true });
        r.swireTraps158 = (this.swireTraps158 || [])
            .filter(visible)
            .map(t => ({
                id: t.id,
                group: t.group,
                owner: t.owner,
                team: t.team,
                x: t.x,
                z: t.z,
                armed: this.t >= t.arm,
                remaining: Math.max(0, t.end - this.t),
            }));
        r.swireShots158 = (this.swireShots158 || [])
            .filter(visible)
            .map(b => ({
                id: b.id,
                owner: b.owner,
                team: b.team,
                x: b.x,
                z: b.z,
                dx: b.dx,
                dz: b.dz,
                speed: b.speed,
                remaining: (b.range - b.travel) / b.speed,
            }));
        return r;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        if (p.alive && !locked(this, p)) {
            const q = this.swireTarget158(p, null);
            if (q && q.hp / q.maxHp < 0.8) this.skill(p, 0, q);
            const u = this.enemies(p, spec(this).r.range)
                .filter(legal)
                .sort((a, b) => Number(b.kind === 'hero') - Number(a.kind === 'hero') || dist(p, a) - dist(p, b))[0];
            if (u) {
                if (u.kind === 'hero' && state(this, p).coins >= (p.hp / p.maxHp < 0.35 ? 1 : 3)) this.skill(p, 2, u);
                if (!locked(this, p) && dist(p, u) <= spec(this).e.range) this.skill(p, 1, u);
            }
        }
        const old = this.swireAIBlock158;
        this.swireAIBlock158 = p.id;
        try {
            return O.ai.call(this, p, dt);
        } finally {
            this.swireAIBlock158 = old;
        }
    };
}
