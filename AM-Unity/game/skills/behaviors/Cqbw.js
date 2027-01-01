function installCqbw1514(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of ['stats', 'skill', 'attack', 'damage', 'tick', 'snapshot', 'ai', 'refreshSkills1512']) O[k] = P[k];
    const is = p => p?.hero === 'cqbw',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        cfg = m => m.c.heroes.cqbw.mechanics1514;
    const state = (m, p) =>
        p.cqbw1514 ||
        (p.cqbw1514 = {
            qCharges: cfg(m).q.maxCharges ?? 2,
            nextQ: 0,
            moveStacks: 0,
            moveEnd: 0,
            seq: 0,
            wasAlive: !!p.alive,
        });
    const building = u => u?.kind === 'tower' || u?.kind === 'base',
        legal = u => u?.alive && !building(u) && !u.chess23 && !u.timeEnd159F?.until && u.kind !== 'support1512';
    const targetable = (m, p, u) => legal(u) && u.team !== p.team && !m.schwarzUntargetable149m?.(u);
    const hit = (m, p, u, hp, shield, seq) =>
        u.hp < hp ||
        (u.shield || 0) < shield ||
        m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
    P.cqbwEvent1514 = function (p, action, extra = {}) {
        this.emit({ type: 'cqbw1514', hero: 'cqbw', from: p.id, team: p.team, x: p.x, z: p.z, action, ...extra });
    };
    P.cqbwCooldown1514 = function (p, i) {
        const v = cfg(this)[['q', 'e', 'r'][i]],
            n = (i === 0 ? v.recharge : v.cd)[rank(p, i)];
        return (n * 100) / (100 + Math.max(0, p.haste || 0));
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (is(p)) {
            const s = state(this, p),
                v = cfg(this).passive;
            p.speed = Math.min(
                this.balance.moveCap || v.moveCap,
                p.speed * (s.moveEnd > this.t ? 1 + v.movePerStack * s.moveStacks : 1)
            );
            p.range = this.baseRange149k(p);
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        return out;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...args) {
        const c = this.cqbwDirect1514;
        if (
            is(p) &&
            c &&
            !c.used &&
            c.from === p.id &&
            c.to === u?.id &&
            (slot === null || (slot >= 0 && slot <= 2))
        ) {
            c.used = true;
            if (c.stunned && !building(u)) n *= 1 + cfg(this).passive.stunnedDamageBonus;
        }
        return O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args);
    };
    P.cqbwHit1514 = function (p, u, n, slot, stunned) {
        if (!u?.alive || u.team === p.team) return false;
        const hp = u.hp,
            shield = u.shield || 0,
            seq = this.eventSeq || 0,
            old = this.cqbwDirect1514;
        this.cqbwDirect1514 = {
            from: p.id,
            to: u.id,
            stunned: stunned ?? u.stun > 0,
            used: false,
            posthumous: !p.alive,
        };
        try {
            this.damage(p, u, n, false, false, slot);
        } finally {
            this.cqbwDirect1514 = old;
        }
        return hit(this, p, u, hp, shield, seq);
    };
    P.attack = function (p, u, ...args) {
        if (!is(p)) return O.attack.call(this, p, u, ...args);
        if (
            !p.alive ||
            p.timeEnd159F?.until ||
            !u?.alive ||
            u.team === p.team ||
            p.cd > 0 ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            this.schwarzUntargetable149m?.(u) ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && D(p, u) > p.range + 1) ||
            this.attackMovementBlocked153?.(p)
        )
            return false;
        const n = p.ad,
            flight = Math.max(cfg(this).basic.minimumFlight ?? 0.08, D(p, u) / cfg(this).basic.speed);
        p.cd = p.atkCd;
        this.startAttackMovement153?.(p, p.cd);
        this.fountainSpeedCancel159g?.(p);
        this.state23(p).attackSeq++;
        if (Math.abs(u.z - p.z) > 0.01) p.face = u.z >= p.z ? 1 : -1;
        this.emit({
            type: 'attack',
            hero: 'cqbw',
            from: p.id,
            to: u.id,
            team: p.team,
            x: u.x,
            z: u.z,
            ox: p.x,
            oz: p.z,
            slot: null,
            flight40: flight,
            attackDuration153: p.attackDuration153,
            attackMoveUntil153: p.attackMoveUntil153,
        });
        this.pending13.push({
            at: this.t + flight,
            flying195: this.projectileMeta195(p, u, flight),
            run: () => {
                if (!u.alive) return;
                const old = p.oldBasic154;
                p.oldBasic154 = { primary: u, rewarded: false };
                try {
                    this.cqbwHit1514(p, u, n, null);
                } finally {
                    p.oldBasic154 = old;
                }
            },
        });
        return true;
    };
    P.cqbwRecoil1514 = function (p, dx, dz) {
        const old = { x: p.x, z: p.z },
            v = cfg(this).q;
        for (let d = 0.1; d < v.recoil + 0.1; d += 0.1) {
            const n = Math.min(d, v.recoil),
                x = old.x - dx * n,
                z = old.z - dz * n;
            if (!this.nav.walkClear24(x, z)) break;
            p.x = x;
            p.z = z;
        }
        this.cqbwEvent1514(p, 'recoil', { slot: 0, ox: old.x, oz: old.z });
    };
    P.skill = function (p, i, point) {
        if (!is(p)) return O.skill.call(this, p, i, point);
        if (
            this.cqbwAIBlock1514 === p.id ||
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
        const s = state(this, p),
            v = cfg(this)[['q', 'e', 'r'][i]],
            ix = rank(p, i);
        if (p.mp < v.mana) return false;
        if (i === 0 ? s.qCharges <= 0 || this.t < s.nextQ - 1e-8 : p.skillCd[i] > 1e-8) return false;
        if (!validPoint(point)) return false;
        const ox = p.x,
            oz = p.z,
            d = D(p, point),
            dx = d > 0.001 ? (point.x - p.x) / d : p.face >= 0 ? 1 : -1,
            dz = d > 0.001 ? (point.z - p.z) / d : 0,
            range = this.range149k(p, v.range),
            length = i === 2 ? range : Math.min(range, d),
            pt = { x: ox + dx * length, z: oz + dz * length };
        if (i === 1 && !this.nav.walkClear24(pt.x, pt.z)) return false;
        p.mp -= v.mana;
        if (i === 0) {
            s.qCharges--;
            s.nextQ = this.t + v.castInterval;
            if (p.skillCd[0] <= 1e-8) p.skillCd[0] = this.cqbwCooldown1514(p, 0);
        } else p.skillCd[i] = this.cqbwCooldown1514(p, i);
        p.target = p.dest = p.path = p.goal = null;
        p.attackUntil = p.attackMoveUntil153 = 0;
        p.input = { x: 0, z: 0 };
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        this.state23(p).attackSeq++;
        this.cancelRecall(p, '技能中断');
        this.fountainSpeedCancel159g?.(p);
        const pv = cfg(this).passive;
        s.moveStacks = Math.min(pv.maxStacks, s.moveStacks + 1);
        s.moveEnd = this.t + pv.duration;
        this.stats(p);
        this.cqbwEvent1514(p, 'passive', { stacks: s.moveStacks, duration: pv.duration });
        this.emit({ type: 'skill', hero: 'cqbw', from: p.id, team: p.team, slot: i, x: pt.x, z: pt.z, ox, oz });
        this.cqbwEvent1514(p, 'cast', {
            slot: i,
            x: pt.x,
            z: pt.z,
            ox,
            oz,
            tx: pt.x,
            tz: pt.z,
            dx,
            dz,
            range: length,
        });
        this.cqbwObjects1514 ||= [];
        const group = p.id + ':w:' + ++s.seq,
            damage = v.base[ix] + p.ad * v.ad;
        if (i === 1) {
            const id = group + ':0',
                o = {
                    id,
                    group,
                    owner: p.id,
                    team: p.team,
                    slot: i,
                    x: ox,
                    z: oz,
                    ox,
                    oz,
                    tx: pt.x,
                    tz: pt.z,
                    dx,
                    dz,
                    speed: length / v.landingDelay,
                    radius: this.range149k(p, v.radius),
                    phase: 'flight',
                    start: this.t,
                    land: this.t + v.landingDelay,
                    end: this.t + v.landingDelay + v.duration,
                    damage,
                    lastAt: this.t,
                };
            this.cqbwObjects1514.push(BrushImpact2513.remember(this, o));
            this.cqbwEvent1514(p, 'launch', {
                slot: i,
                objectId: id,
                x: ox,
                z: oz,
                ox,
                oz,
                tx: pt.x,
                tz: pt.z,
                dx,
                dz,
                speed: o.speed,
                duration: v.landingDelay,
                range: length,
            });
        } else
            for (const [index, deg] of (i === 2 ? v.angles : [0]).entries()) {
                const a = (deg * Math.PI) / 180,
                    bx = dx * Math.cos(a) - dz * Math.sin(a),
                    bz = dx * Math.sin(a) + dz * Math.cos(a),
                    id = group + ':' + index,
                    o = {
                        id,
                        group,
                        owner: p.id,
                        team: p.team,
                        slot: i,
                        index,
                        x: ox,
                        z: oz,
                        ox,
                        oz,
                        dx: bx,
                        dz: bz,
                        tx: ox + bx * length,
                        tz: oz + bz * length,
                        speed: v.speed,
                        radius: this.range149k(p, v.radius),
                        range: length,
                        travel: 0,
                        phase: 'flight',
                        damage,
                        lastAt: this.t,
                    };
                this.cqbwObjects1514.push(BrushImpact2513.remember(this, o));
                this.cqbwEvent1514(p, 'launch', {
                    slot: i,
                    index,
                    objectId: id,
                    x: ox,
                    z: oz,
                    ox,
                    oz,
                    tx: o.tx,
                    tz: o.tz,
                    dx: bx,
                    dz: bz,
                    speed: v.speed,
                    range: length,
                    duration: length / v.speed,
                });
            }
        if (i === 0) this.cqbwRecoil1514(p, dx, dz);
        return true;
    };
    P.cqbwUpdate1514 = function () {
        const objects = this.cqbwObjects1514 || [],
            due = [];
        for (const o of objects) {
            if (o.done) continue;
            const p = this.players.find(p => p.id === o.owner);
            if (!p) {
                o.done = true;
                continue;
            }
            const v = cfg(this)[['q', 'e', 'r'][o.slot]];
            if (o.slot === 1) {
                if (o.phase === 'flight') {
                    const elapsed195 = Math.max(0, this.t - o.lastAt),
                        factor195 = this.projectileFields195(o).speedFactor;
                    o.lastAt = this.t;
                    o.start += elapsed195 * (1 - factor195);
                    o.land += elapsed195 * (1 - factor195);
                    o.end += elapsed195 * (1 - factor195);
                    const f = Math.min(1, Math.max(0, (this.t - o.start) / v.landingDelay));
                    o.x = o.ox + (o.tx - o.ox) * f;
                    o.z = o.oz + (o.tz - o.oz) * f;
                    if (this.t >= o.land - 1e-8) {
                        o.x = o.tx;
                        o.z = o.tz;
                        o.phase = 'trap';
                        this.cqbwEvent1514(p, 'trapLand', {
                            slot: 1,
                            objectId: o.id,
                            x: o.x,
                            z: o.z,
                            radius: o.radius,
                            duration: v.duration,
                        });
                    }
                }
                if (
                    o.phase === 'trap' &&
                    (this.t >= o.end - 1e-8 ||
                        this.units.some(u => targetable(this, p, u) && D(u, o) <= v.triggerRadius))
                ) {
                    o.done = true;
                    due.push(BrushImpact2513.inherit(o, { ...o, stun: 0 }));
                }
                continue;
            }
            if (o.phase === 'attached') {
                const u = this.units.find(u => u.id === o.to);
                if (u?.alive) {
                    o.x = u.x;
                    o.z = u.z;
                }
                if (this.t >= o.end - 1e-8) {
                    o.done = true;
                    due.push(BrushImpact2513.inherit(o, { ...o, stun: v.stun, attached: true }));
                }
                continue;
            }
            const step = Math.min(o.range - o.travel, this.projectileStep195(o, Math.max(0, this.t - o.lastAt)));
            o.lastAt = this.t;
            const collisions = this.units
                .filter(u => targetable(this, p, u))
                .map(u => {
                    const x = u.x - o.x,
                        z = u.z - o.z,
                        along = x * o.dx + z * o.dz,
                        across = Math.abs(x * o.dz - z * o.dx),
                        r = v.collisionRadius;
                    return {
                        u,
                        along: Math.max(0, along - Math.sqrt(Math.max(0, r * r - across * across))),
                        across,
                        center: along,
                    };
                })
                .filter(c => c.across <= v.collisionRadius && c.center >= -v.collisionRadius && c.along <= step + 1e-8)
                .sort((a, b) => a.along - b.along || String(a.u.id).localeCompare(String(b.u.id)));
            if (collisions.length) {
                const { u, along } = collisions[0];
                o.x += o.dx * along;
                o.z += o.dz * along;
                o.travel += along;
                if (o.slot === 2) {
                    o.phase = 'attached';
                    o.to = u.id;
                    o.x = u.x;
                    o.z = u.z;
                    o.end = this.t + v.attachDelay;
                    this.cqbwEvent1514(p, 'attach', {
                        slot: 2,
                        index: o.index,
                        objectId: o.id,
                        to: u.id,
                        x: o.x,
                        z: o.z,
                        duration: v.attachDelay,
                    });
                } else {
                    o.done = true;
                    due.push(BrushImpact2513.inherit(o, { ...o, stun: v.stun }));
                }
                continue;
            }
            o.x += o.dx * step;
            o.z += o.dz * step;
            o.travel += step;
            if (o.travel >= o.range - 1e-8) {
                o.done = true;
                due.push(BrushImpact2513.inherit(o, { ...o, stun: o.slot === 0 ? v.stun : 0 }));
            }
        }
        // Every explosion in this simulation batch samples stun before any of these explosions apply it.
        const stunned = new Map(this.units.map(u => [u.id, (u.stun || 0) > 0])),
            controls = [];
        for (const o of due) {
            const p = this.players.find(p => p.id === o.owner),
                v = cfg(this)[['q', 'e', 'r'][o.slot]],
                targets = this.units.filter(
                    u =>
                        u.alive &&
                        u.team !== p.team &&
                        !u.chess23 &&
                        !u.timeEnd159F?.until &&
                        u.kind !== 'support1512' &&
                        (o.slot === 1 || !building(u)) &&
                        D(u, o) <= o.radius
                );
            let hits = 0;
            for (const u of targets) {
                if (
                    !BrushImpact2513.resume(this, o, () =>
                        this.cqbwHit1514(
                            p,
                            u,
                            o.damage * (building(u) ? v.buildingMultiplier : 1),
                            o.slot,
                            stunned.get(u.id)
                        )
                    )
                )
                    continue;
                hits++;
                if (u.alive && !building(u)) {
                    if (o.stun > 0) controls.push({ p, u, stun: o.stun });
                    if (o.slot === 1) {
                        u.slow = Math.max(u.slow || 0, v.slowDuration);
                        u.slowPct23 = Math.max(u.slowPct23 || 0, v.slow);
                    }
                }
            }
            this.cqbwEvent1514(p, 'explode', {
                slot: o.slot,
                index: o.index,
                objectId: o.id,
                x: o.x,
                z: o.z,
                radius: o.radius,
                attached: !!o.attached,
                stun: o.stun,
                hits,
            });
        }
        for (const c of controls) if (c.u.alive) this.control23(c.u, 'stun', c.stun, c.p);
        this.cqbwObjects1514 = objects.filter(o => !o.done);
    };
    P.tick = function (dt = 0.05) {
        if (!this.c.heroes.cqbw || this.result) return O.tick.call(this, dt);
        const before = this.t,
            cds = new Map();
        for (const p of this.players)
            if (is(p)) {
                const s = state(this, p);
                cds.set(p.id, p.skillCd[0]);
                if (!p.alive) {
                    s.wasAlive = false;
                    s.moveStacks = 0;
                    s.moveEnd = 0;
                } else if (!s.wasAlive) {
                    s.wasAlive = true;
                    this.stats(p);
                }
                if (s.moveEnd > 0 && s.moveEnd <= this.t + dt + 1e-8) {
                    s.moveStacks = 0;
                    s.moveEnd = 0;
                    this.stats(p);
                }
            }
        const out = O.tick.call(this, dt),
            elapsed = this.t - before;
        if (elapsed <= 0 || this.result) return out;
        for (const p of this.players)
            if (is(p)) {
                const s = state(this, p);
                if (p.skillLv[0] > 0 && s.qCharges < (cfg(this).q.maxCharges ?? 2) && p.skillCd[0] <= 1e-8) {
                    let overflow = Math.max(0, elapsed * (p.buffs.blue ? 1.2 : 1) - (cds.get(p.id) || 0));
                    do {
                        s.qCharges++;
                        p.skillCd[0] =
                            s.qCharges < (cfg(this).q.maxCharges ?? 2) ? this.cqbwCooldown1514(p, 0) - overflow : 0;
                        overflow = Math.max(0, -p.skillCd[0]);
                    } while (s.qCharges < (cfg(this).q.maxCharges ?? 2) && p.skillCd[0] <= 1e-8);
                    p.skillCd[0] = Math.max(0, p.skillCd[0]);
                }
            }
        this.cqbwUpdate1514();
        return out;
    };
    P.refreshSkills1512 = function (p, ...a) {
        const out = O.refreshSkills1512.call(this, p, ...a);
        if (is(p)) {
            const s = state(this, p);
            s.qCharges = cfg(this).q.maxCharges ?? 2;
            s.nextQ = 0;
        }
        return out;
    };
    P.cqbwObjectVisible1514 = function (team, o) {
        if (!team || team === o.team) return true;
        const pseudo = { ...o, kind: 'minion', alive: true };
        if (!this.visible(team, pseudo)) return false;
        if (o.phase !== 'trap') return true;
        return this.visionSources(team).some(s => detects(this.map, s, o));
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        if (!this.c.heroes.cqbw) return out;
        for (const row of [...out.units, ...out.roster]) {
            const p = SnapshotIndex173.find(this, 'players', row.id);
            if (!is(p)) continue;
            const s = state(this, p);
            row.cqbw1514 = {
                qCharges: p.skillLv[0] > 0 ? s.qCharges : 0,
                qMax: cfg(this).q.maxCharges ?? 2,
                qRecharge: s.qCharges < (cfg(this).q.maxCharges ?? 2) ? p.skillCd[0] : 0,
                qRechargeTotal: this.cqbwCooldown1514(p, 0),
                qReadyGap: Math.max(0, s.nextQ - this.t),
                moveStacks: s.moveEnd > this.t ? s.moveStacks : 0,
                moveRemaining: Math.max(0, s.moveEnd - this.t),
                moveBonus: s.moveEnd > this.t ? s.moveStacks * cfg(this).passive.movePerStack : 0,
            };
        }
        out.cqbwObjects1514 = (this.cqbwObjects1514 || [])
            .filter(o => this.cqbwObjectVisible1514(team, o))
            .map(o => {
                const phase = o.phase,
                    duration =
                        phase === 'attached'
                            ? cfg(this).r.attachDelay
                            : phase === 'trap'
                              ? cfg(this).e.duration
                              : o.slot === 1
                                ? cfg(this).e.landingDelay
                                : o.range / o.speed,
                    remaining =
                        phase === 'attached' || phase === 'trap'
                            ? Math.max(0, o.end - this.t)
                            : o.slot === 1
                              ? Math.max(0, o.land - this.t)
                              : Math.max(0, (o.range - o.travel) / o.speed);
                return {
                    id: o.id,
                    owner: o.owner,
                    team: o.team,
                    slot: o.slot,
                    index: o.index,
                    x: o.x,
                    z: o.z,
                    ox: o.ox,
                    oz: o.oz,
                    dx: o.dx,
                    dz: o.dz,
                    tx: o.tx,
                    tz: o.tz,
                    speed: o.speed,
                    radius: o.radius,
                    phase,
                    remaining,
                    duration,
                    to: o.to,
                };
            });
        // Hidden traps must not leak their position through landing/explosion events.
        const show = e =>
            !team ||
            e.team === team ||
            (this.visible(team, { x: e.x, z: e.z, kind: 'minion', alive: true, team: e.team }) &&
                (e.action !== 'trapLand' || this.visionSources(team).some(s => detects(this.map, s, e))));
        out.events = out.events.filter(e => e.type !== 'cqbw1514');
        for (const e of this.events)
            if (e.type === 'cqbw1514' && this.t - e.time < 1.2 && show(e)) out.events.push({ ...e });
        out.events.sort((a, b) => a.id - b.id);
        return out;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        const prev = this.cqbwAIBlock1514;
        this.cqbwAIBlock1514 = p.id;
        let out;
        try {
            out = O.ai.call(this, p, dt);
        } finally {
            this.cqbwAIBlock1514 = prev;
        }
        if (!p.alive || p.retreat || p.stun > 0) return out;
        const list = this.enemies(p, cfg(this).r.range)
            .filter(u => targetable(this, p, u))
            .sort((a, b) => Number(b.kind === 'hero') - Number(a.kind === 'hero') || D(p, a) - D(p, b));
        const u = list[0];
        if (u) {
            if (
                u.kind === 'hero' &&
                (u.stun > 0 || list.filter(u => u.kind === 'hero').length >= 2 || u.hp / u.maxHp < 0.5) &&
                this.skill(p, 2, u)
            )
                return out;
            if (D(p, u) <= cfg(this).q.range && this.skill(p, 0, u)) return out;
            if (D(p, u) <= cfg(this).e.range) this.skill(p, 1, u);
        }
        return out;
    };
}
