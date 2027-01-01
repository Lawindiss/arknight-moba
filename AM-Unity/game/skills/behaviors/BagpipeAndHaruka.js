function installDuo149y(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of [
        'stats',
        'skill',
        'attack',
        'damage',
        'tick',
        'snapshot',
        'move',
        'summon',
        'intent',
        'ai',
        'assignRoles38',
    ])
        O[k] = P[k];
    const duo = p => ['bagpipe', 'haruka'].includes(p?.hero),
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        building = u => ['tower', 'base', 'construct'].includes(u?.kind),
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        spec = (m, p) => m.c.heroes[p.hero].mechanics149y;
    const state = (m, p) =>
        p.duo149y ||
        (p.duo149y = {
            ammo: spec(m, p)?.ammo?.start ?? 3,
            ammoProgress: 0,
            charges: spec(m, p)?.e?.charges ?? 3,
            chargeProgress: 0,
            nextE: 0,
            life: 0,
            seq: 0,
            passiveAt: 0,
            wasAlive: p.alive,
            cast: null,
        });
    const locked = (m, p) => duo(p) && !!state(m, p).cast;
    registerCastMoveLock(['bagpipe', 'haruka'], (m, p) => locked(m, p) && state(m, p).cast.type !== 'reload');
    const eligible = u =>
        u?.team === 'N' &&
        u.kind === 'camp' &&
        (u.boss23 || u.objective || ['red', 'blue', 'golem'].includes(u.camp)) &&
        !u.noBounty149f;
    const immune = u => building(u) || u.boss23 || u.objective;
    const slow = (u, amount, duration) => {
        u.slow = Math.max(u.slow || 0, duration);
        u.slowPct23 = Math.max(u.slowPct23 || 0, amount);
    };
    P.duoCd149y = function (p, i) {
        return (spec(this, p)[['q', 'e', 'r'][i]].cd[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0));
    };
    P.duoEvent149y = function (p, action, extra = {}) {
        this.emit({ type: 'duo149y', hero: p.hero, from: p.id, team: p.team, x: p.x, z: p.z, action, ...extra });
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (duo(p)) {
            const s = state(this, p);
            p.range = this.baseRange149k(p);
            if (p.hero === 'bagpipe') {
                if (s.cast?.type === 'reload') p.speed *= 1 + spec(this, p).q.move;
                if (p.buffs?.bagpipeArmor149y) p.armor += p.buffs.bagpipeArmor149y.armor;
            }
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        if (p.buffs?.harukaSpeed149y) p.speed *= 1 + p.buffs.harukaSpeed149y.amount;
        return out;
    };
    P.addAmmo149y = function (p, n, reason) {
        const s = state(this, p),
            cap = spec(this, p).ammo.max,
            before = s.ammo;
        s.ammo = Math.min(cap, s.ammo + n);
        if (s.ammo === cap) s.ammoProgress = 0;
        if (s.ammo > before) this.duoEvent149y(p, 'ammo', { n: s.ammo - before, ammo: s.ammo, reason });
    };
    P.bubble149y = function (p, u, slot = -1) {
        if (!u?.alive || u.kind !== 'hero' || u.team !== p.team) return false;
        const b = spec(this, p).bubble,
            q = spec(this, p).q,
            heal =
                slot === 0
                    ? q.heal[rank(p, 0)] + (p.ap || 0) * q.ap
                    : b.heal + Math.max(0, p.level - 1) * b.healPer + (p.ap || 0) * b.ap;
        const refreshed = !!u.harukaBubble149y;
        u.harukaBubble149y = {
            owner: p.id,
            expires: this.t + b.duration,
            heal: Math.round(this.amount149k(p, slot, 'heal', heal)),
            reduction: b.reduction,
            slot,
        };
        this.duoEvent149y(p, 'bubble', { to: u.id, x: u.x, z: u.z, duration: b.duration, refreshed, slot });
        this.support23?.(p, u, heal);
        return true;
    };
    P.air149y = function (p, u, duration) {
        if (!u.alive || immune(u)) return;
        const applied = this.control23(u, 'stun', duration, p, 'airborne');
        if (this.c.balanceP0 && !applied) return;
        u.air149y = { start: this.t, until: this.t + duration, duration };
        this.duoEvent149y(p, 'air', { to: u.id, x: u.x, z: u.z, duration });
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, fixed = false, ...rest) {
        const alive = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0,
            bubble = u?.harukaBubble149y,
            validBubble = alive && n > 0 && p?.team !== u.team && bubble && bubble.expires > this.t,
            assist = alive && u.kind === 'hero' ? { ...u.damageBy } : null;
        if (alive && u.duoDeath149y) u.duoDeath149y = false;
        if (validBubble) delete u.harukaBubble149y;
        const sequence = this.events.at(-1)?.id || 0,
            result = O.damage.call(
                this,
                p,
                u,
                n * (validBubble ? 1 - bubble.reduction : 1),
                magic,
                trueDmg,
                slot,
                fixed,
                ...rest
            );
        let recorded = false;
        for (let i = this.events.length - 1; i >= 0 && this.events[i].id > sequence; i--) {
            const e = this.events[i];
            if (e.type === 'hit' && e.to === u?.id && e.n > 0) {
                recorded = true;
                break;
            }
        }
        const landed = alive && (u.hp < hp || (u.shield || 0) < shield || recorded);
        if (landed) u.duoHitSeq149y = (u.duoHitSeq149y || 0) + 1;
        if (validBubble) {
            if (landed) {
                const source = this.players.find(a => a.id === bubble.owner),
                    healed = u.alive ? this.heal(u, bubble.heal, source || u, 'ability') : 0;
                this.emit({
                    type: 'duo149y',
                    hero: 'haruka',
                    action: 'break',
                    from: bubble.owner,
                    to: u.id,
                    team: u.team,
                    x: u.x,
                    z: u.z,
                    n: healed,
                    slot: bubble.slot,
                });
            } else if (!u.harukaBubble149y) u.harukaBubble149y = bubble;
        }
        if (alive && !u.alive && !u.duoDeath149y) {
            u.duoDeath149y = true;
            const killer170 = this.creditedHero170(p, u) || p;
            if (u.kind === 'hero')
                for (const a of this.players)
                    if (
                        a.hero === 'bagpipe' &&
                        a.team !== u.team &&
                        (a.id === killer170?.id || (assist?.[a.id] !== undefined && this.t - assist[a.id] < 10))
                    )
                        this.addAmmo149y(a, spec(this, a).ammo.takedownGain ?? 1, a === killer170 ? 'kill' : 'assist');
            if (killer170?.hero === 'bagpipe' && !u.noBounty149f) {
                if (eligible(u)) this.addAmmo149y(killer170, spec(this, killer170).ammo.takedownGain ?? 1, 'elite');
                if (killer170.skillLv?.[2] > 0 && (u.kind === 'hero' || eligible(u))) {
                    const r = spec(this, killer170).r,
                        n = (u.kind === 'hero' ? r.heroCost : r.eliteCost)[rank(killer170, 2)];
                    this.costAward100(killer170.team, n, u, '军事传统');
                }
            }
            if (duo(u)) {
                const s = state(this, u);
                s.life++;
                s.cast = null;
                s.wasAlive = false;
                this.duoEvent149y(u, 'cancel');
            }
            delete u.harukaBubble149y;
            delete u.air149y;
        }
        return result;
    };
    P.move = function (p, ...args) {
        if ((locked(this, p) && state(this, p).cast.type !== 'reload') || p.air149y?.until > this.t) return false;
        return O.move.call(this, p, ...args);
    };
    P.summon = function (p, ...args) {
        if (locked(this, p) || p.air149y?.until > this.t) return false;
        return O.summon.call(this, p, ...args);
    };
    P.intent = function (id, c, ...args) {
        const p = this.players.find(p => p.id === id);
        if (p && locked(this, p) && ['recall', 'heal', 'summon', 'attack'].includes(c?.type)) return false;
        return O.intent.call(this, id, c, ...args);
    };
    P.attack = function (p, u) {
        if (locked(this, p) || p.air149y?.until > this.t) return false;
        if (p.hero !== 'haruka') return O.attack.call(this, p, u);
        if (
            !p.alive ||
            p.stun > 0 ||
            p.cd > 0 ||
            !u?.alive ||
            u.team === p.team ||
            u.chess23 ||
            this.schwarzUntargetable149m?.(u) ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && D(p, u) > p.range + 1)
        )
            return false;
        const s = state(this, p),
            life = s.life,
            b = spec(this, p).basic,
            n = p.ad + (p.ap || 0) * b.ap,
            flight = Math.max(b.minimumFlight ?? 0.08, D(p, u) / b.speed);
        p.cd = p.atkCd;
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        this.state23(p).attackSeq++;
        if (Math.abs(u.z - p.z) > 0.01) p.face = u.z >= p.z ? 1 : -1;
        this.emit({
            type: 'attack',
            hero: p.hero,
            from: p.id,
            to: u.id,
            slot: -1,
            x: u.x,
            z: u.z,
            ox: p.x,
            oz: p.z,
            team: p.team,
            flight40: flight,
        });
        this.duoEvent149y(p, 'shot', { to: u.id, tx: u.x, tz: u.z, flight, slot: -1 });
        this.pending13.push({
            at: this.t + flight,
            flying195: p.range > 9 ? this.projectileMeta195(p, u, flight) : null,
            run: () => {
                if (!p.alive || state(this, p).life !== life || !u.alive) return;
                const basic = p.basic23;
                p.basic23 = true;
                try {
                    this.damage(p, u, n, true, false, null, false, -1);
                } finally {
                    p.basic23 = basic;
                }
                this.fire23?.(p, u);
                this.duoEvent149y(p, 'hit', { to: u.id, x: u.x, z: u.z, slot: -1 });
            },
        });
        return true;
    };
    P.skill = function (p, i, point) {
        if (!duo(p)) {
            if (p.air149y?.until > this.t && !(p.hero === 'nearl2' && i === 1)) return false;
            return O.skill.call(this, p, i, point);
        }
        if (
            !p.alive ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            locked(this, p) ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !p.skillLv?.[i]
        )
            return false;
        const s = state(this, p),
            h = this.c.heroes[p.hero],
            v = spec(this, p)[['q', 'e', 'r'][i]],
            ix = rank(p, i),
            skill = h.skills[i];
        if (
            p.mp < skill.mana ||
            p.skillCd[i] > 1e-8 ||
            (i === 1 && (s.charges <= 0 || this.t < s.nextE)) ||
            (p.hero === 'bagpipe' && i > 0 && p.root23 > 0)
        )
            return false;
        const target = validPoint(point) ? point : null;
        let ally;
        if (p.hero === 'haruka' && i === 0) {
            ally =
                (target &&
                    this.friends(p, this.range149k(p, v.range))
                        .filter(a => D(a, target) <= (v.allyPickRadius ?? 3))
                        .sort((a, b) => D(a, target) - D(b, target))[0]) ||
                p;
        }
        const d = target ? D(p, target) : 0,
            dx = d > 0.01 ? (target.x - p.x) / d : p.face >= 0 ? 1 : -1,
            dz = d > 0.01 ? (target.z - p.z) / d : 0,
            range = this.range149k(p, v.range || 0),
            to =
                i === 1 && p.hero === 'haruka'
                    ? { x: p.x + dx * Math.min(d, range), z: p.z + dz * Math.min(d, range) }
                    : { x: p.x + dx * range, z: p.z + dz * range };
        if (p.hero === 'haruka' && i === 1 && ((v.maxActive ?? 3) <= 0 || !this.nav.walkClear24(to.x, to.z)))
            return false;
        p.mp -= skill.mana;
        this.cancelRecall(p, '技能中断');
        p.target = null;
        p.attackUntil = 0;
        this.state23(p).attackSeq = (this.state23(p).attackSeq || 0) + 1;
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        if (i === 1) {
            s.charges--;
            s.nextE = this.t + v.recast;
            p.skillCd[1] = s.charges > 0 ? 0 : Math.max(0, this.duoCd149y(p, 1) - s.chargeProgress);
        } else p.skillCd[i] = this.duoCd149y(p, i);
        this.emit({
            type: 'skill',
            hero: p.hero,
            from: p.id,
            slot: i,
            x: to.x,
            z: to.z,
            ox: p.x,
            oz: p.z,
            team: p.team,
        });
        if (p.hero === 'bagpipe') {
            if (i === 0) {
                s.cast = { type: 'reload', slot: i, start: this.t, end: this.t + v.duration, life: s.life };
                this.stats(p);
                this.duoEvent149y(p, 'reload', { slot: i, duration: v.duration });
                return true;
            }
            const empowered = s.ammo >= v.cost;
            if (empowered) s.ammo -= v.cost;
            s.cast = BrushImpact2513.remember(this, {
                type: 'dash',
                slot: i,
                start: this.t + (i === 2 ? v.windup : 0),
                end: this.t + (i === 2 ? v.windup : 0) + v.duration,
                life: s.life,
                origin: { x: p.x, z: p.z },
                last: { x: p.x, z: p.z },
                dx,
                dz,
                range,
                distance: 0,
                empowered,
                targets: new Map(),
                ticks: 0,
                ad: p.ad,
                ix,
            });
            this.duoEvent149y(p, 'dashStart', {
                slot: i,
                empowered,
                tx: to.x,
                tz: to.z,
                duration: v.duration,
                windup: i === 2 ? v.windup : 0,
            });
            return true;
        }
        if (i === 0) {
            this.bubble149y(p, ally, 0);
            ally.buffs.harukaSpeed149y = { t: v.duration, amount: v.move };
            this.stats(ally);
            this.duoEvent149y(p, 'q', { slot: i, to: ally.id, x: ally.x, z: ally.z });
            return true;
        }
        if (i === 1) {
            const fields = this.harukaFields149y || (this.harukaFields149y = []),
                own = fields.filter(f => f.owner === p.id && !f.done);
            if (own.length >= (v.maxActive ?? 3) && own.length) own[0].done = true;
            const id = 'haruka149y-' + p.id + '-' + ++s.seq;
            fields.push(
                BrushImpact2513.remember(this, {
                    id,
                    owner: p.id,
                    team: p.team,
                    x: to.x,
                    z: to.z,
                    radius: v.radius,
                    armed: this.t + v.arm,
                    expires: this.t + v.duration,
                    life: s.life,
                    damage: v.base[ix] + p.ad * v.ad + (p.ap || 0) * v.ap,
                })
            );
            this.duoEvent149y(p, 'trap', { slot: i, field: id, x: to.x, z: to.z, duration: v.duration });
            return true;
        }
        s.cast = BrushImpact2513.remember(this, {
            type: 'wave',
            slot: i,
            start: this.t,
            end: this.t + v.windup,
            life: s.life,
            dx,
            dz,
            range,
            damage: v.base[ix] + p.ad * v.ad + (p.ap || 0) * v.ap,
        });
        this.duoEvent149y(p, 'waveCast', { slot: i, duration: v.windup, tx: to.x, tz: to.z });
        return true;
    };
    P.finishDash149y = function (p, c) {
        const v = spec(this, p)[c.slot === 1 ? 'e' : 'r'],
            ix = c.ix;
        let hit = false;
        for (const [u, track] of c.targets) {
            if (!track.landed) continue;
            hit = true;
            if (!u.alive || u.team === p.team) continue;
            if (c.slot === 1 && c.empowered && !immune(u)) this.control23(u, 'stun', v.stun, p);
            if (c.slot === 2) {
                this.damage(p, u, v.end[ix] + c.ad * v.endAd, false, false, 2);
                if (u.alive) slow(u, v.endSlow ?? 0.5, v.endSlowDuration ?? 1);
            }
        }
        if (c.slot === 1 && c.empowered && hit)
            this.heal(p, this.amount149k(p, 1, 'heal', v.heal[ix] + c.ad * v.healAd), p);
        if (c.slot === 2 && c.empowered) {
            for (const u of this.enemies(p, v.radius, p, true).filter(u => !building(u))) {
                this.damage(p, u, v.burst[ix] + c.ad * v.burstAd, false, false, 2);
                if (u.alive && !immune(u)) this.control23(u, 'stun', v.stun, p);
            }
            p.buffs.bagpipeArmor149y = { t: v.buff, armor: v.armor[ix] };
            this.stats(p);
        }
        state(this, p).cast = null;
        this.duoEvent149y(p, 'dashEnd', { slot: c.slot, empowered: c.empowered, hit });
    };
    P.updateCast149y = function (p, dt) {
        const s = state(this, p),
            c = s.cast;
        if (!c) return;
        if (!p.alive || p.stun > 0 || p.air149y?.until > this.t || c.life !== s.life) {
            s.cast = null;
            this.stats(p);
            this.duoEvent149y(p, 'cancel', { slot: c.slot });
            return;
        }
        if (c.type === 'reload') {
            if (this.t >= c.end - 1e-8) {
                s.cast = null;
                this.addAmmo149y(p, spec(this, p).q.ammo, 'reload');
                this.stats(p);
                this.duoEvent149y(p, 'reloadEnd', { slot: 0 });
            }
            return;
        }
        if (c.type === 'wave') {
            if (this.t < c.end - 1e-8) return;
            s.cast = null;
            const v = spec(this, p).r,
                w = {
                    id: 'wave149y-' + p.id + '-' + ++s.seq,
                    owner: p.id,
                    team: p.team,
                    x: p.x,
                    z: p.z,
                    dx: c.dx,
                    dz: c.dz,
                    distance: 0,
                    range: c.range,
                    width: v.width,
                    speed: v.speed,
                    damage: c.damage,
                    seen: new Set(),
                };
            (this.harukaWaves149y || (this.harukaWaves149y = [])).push(BrushImpact2513.remember(this, w));
            this.bubble149y(p, p, 2);
            w.seen.add(p.id);
            this.duoEvent149y(p, 'wave', {
                slot: 2,
                wave: w.id,
                tx: p.x + c.dx * c.range,
                tz: p.z + c.dz * c.range,
                duration: c.range / v.speed,
                width: v.width,
            });
            return;
        }
        if (this.t < c.start - 1e-8) return;
        const v = spec(this, p)[c.slot === 1 ? 'e' : 'r'],
            progress = Math.min(1, Math.max(0, (this.t - c.start) / v.duration)),
            want = c.range * progress,
            step = Math.max(0, want - c.distance),
            a = { x: p.x, z: p.z };
        let moved = 0,
            blocked = false;
        for (let n = 0; n < step - 1e-8; n += 0.2) {
            const delta = Math.min(0.2, step - n),
                x = p.x + c.dx * delta,
                z = p.z + c.dz * delta;
            if (!this.nav.walkClear24(x, z)) {
                blocked = true;
                break;
            }
            p.x = x;
            p.z = z;
            moved += delta;
        }
        c.distance += moved;
        p.anim = 'attack';
        p.animUntil = this.t + 0.15;
        const b = { x: p.x, z: p.z },
            targets = this.enemies(p, Infinity, p, true).filter(
                u => !building(u) && lineDistance(u, a, b) <= v.width / 2 + (v.hitPadding ?? 1)
            );
        for (const u of targets) if (!c.targets.has(u)) c.targets.set(u, { ticks: 0, landed: false });
        const ticks = Math.min(v.hits, Math.max(1, Math.ceil(progress * v.hits)));
        for (const [u, track] of c.targets) {
            if (!u.alive || u.team === p.team) continue;
            let landed = false;
            for (let k = track.ticks; k < ticks; k++) {
                const hit = u.duoHitSeq149y || 0;
                this.damage(p, u, (v.base[c.ix] + c.ad * v.ad) / v.hits, false, false, c.slot);
                landed = landed || (u.duoHitSeq149y || 0) > hit;
                if (!u.alive) break;
            }
            track.ticks = ticks;
            track.landed = track.landed || landed;
            if (landed) {
                if (c.slot === 1) slow(u, v.slow ?? 0.35, v.slowDuration ?? 0.5);
                this.duoEvent149y(p, 'hit', { to: u.id, x: u.x, z: u.z, slot: c.slot, empowered: c.empowered });
            }
            if (c.slot === 2 && track.landed && !this.skadiGuard210(u) && !immune(u) && u.alive) {
                this.control23(u, 'stun', Math.max(v.minDisplacementStun ?? 0.1, c.end - this.t), p, 'displacement');
                const tx = u.x + c.dx * moved,
                    tz = u.z + c.dz * moved;
                if (this.nav.walkLine24(u, { x: tx, z: tz })) {
                    u.x = tx;
                    u.z = tz;
                    u.forcedMoveUntil153 = Math.max(u.forcedMoveUntil153 || 0, c.end);
                    u.walkAttackTick153 = this.tickNo;
                    u.attackMoveUntil153 = 0;
                }
            }
        }
        c.last = b;
        if (blocked || progress >= 1 - 1e-8) this.finishDash149y(p, c);
    };
    P.tick = function (dt = 0.05) {
        if (this.result) return O.tick.call(this, dt);
        // Observe short stuns before the old tick decreases them.
        for (const p of this.players)
            if (duo(p) && state(this, p).cast && (p.stun > 0 || !p.alive)) {
                state(this, p).cast = null;
                this.duoEvent149y(p, 'cancel');
                this.stats(p);
            }
        const out = O.tick.call(this, dt);
        for (const u of this.units) {
            if (u.harukaBubble149y && (!u.alive || u.harukaBubble149y.expires <= this.t)) {
                delete u.harukaBubble149y;
            }
            if (u.air149y?.until <= this.t) delete u.air149y;
        }
        for (const p of this.players)
            if (duo(p)) {
                const s = state(this, p),
                    v = spec(this, p);
                if (!p.alive && s.wasAlive) {
                    s.life++;
                    s.cast = null;
                }
                s.wasAlive = p.alive;
                if (s.charges < v.e.charges) {
                    s.chargeProgress += dt;
                    let cd = this.duoCd149y(p, 1);
                    while (s.charges < v.e.charges && s.chargeProgress >= cd - 1e-8) {
                        s.charges++;
                        s.chargeProgress = Math.max(0, s.chargeProgress - cd);
                    }
                    if (s.charges === v.e.charges) s.chargeProgress = 0;
                }
                p.skillCd[1] = s.charges > 0 ? 0 : Math.max(0, this.duoCd149y(p, 1) - s.chargeProgress);
                if (p.hero === 'bagpipe') {
                    const interval = v.ammo.interval - v.ammo.perPassive * (p.passiveLv || 0);
                    if (s.ammo < v.ammo.max) {
                        s.ammoProgress += dt * (p.buffs.bagpipeArmor149y ? (v.r.ammoRegenMultiplier ?? 2) : 1);
                        while (s.ammoProgress >= interval - 1e-8 && s.ammo < v.ammo.max) {
                            s.ammoProgress -= interval;
                            this.addAmmo149y(p, 1, 'auto');
                        }
                    } else s.ammoProgress = 0;
                }
                if (p.hero === 'haruka' && p.alive && this.t >= s.passiveAt) {
                    s.passiveAt = this.t + v.bubble.interval - v.bubble.perPassive * (p.passiveLv || 0);
                    this.bubble149y(p, p);
                    const friend = this.friends(p, this.range149k(p, v.bubble.radius))
                        .filter(q => q !== p && !q.harukaBubble149y)
                        .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp || D(a, p) - D(b, p))[0];
                    if (friend) this.bubble149y(p, friend);
                }
                this.updateCast149y(p, dt);
                this.stats(p);
            }
        for (const f of this.harukaFields149y || []) {
            if (f.done) continue;
            const p = this.players.find(p => p.id === f.owner);
            if (!p?.alive || state(this, p).life !== f.life || this.t >= f.expires) {
                f.done = true;
                continue;
            }
            if (this.t < f.armed) continue;
            const u = this.enemies(p, f.radius + (spec(this, p).e.hitPadding ?? 1), f, true)
                .filter(u => !building(u))
                .sort((a, b) => D(a, f) - D(b, f))[0];
            if (u) {
                f.done = true;
                const before = u.duoHitSeq149y || 0;
                BrushImpact2513.resume(this, f, () => this.damage(p, u, f.damage, true, false, 1));
                if ((u.duoHitSeq149y || 0) > before) this.air149y(p, u, spec(this, p).e.air);
                this.duoEvent149y(p, 'trapBreak', { slot: 1, field: f.id, to: u.id, x: f.x, z: f.z });
            }
        }
        this.harukaFields149y = (this.harukaFields149y || []).filter(f => !f.done);
        for (const w of this.harukaWaves149y || []) {
            if (w.done) continue;
            const p = this.players.find(p => p.id === w.owner);
            if (!p) {
                w.done = true;
                continue;
            }
            const step = Math.min(w.range - w.distance, this.projectileStep195(w, dt)),
                a = { x: w.x, z: w.z },
                b = { x: w.x + w.dx * step, z: w.z + w.dz * step };
            for (const u of this.units.filter(
                u =>
                    u.alive &&
                    !building(u) &&
                    !u.chess23 &&
                    !w.seen.has(u.id) &&
                    lineDistance(u, a, b) <= w.width / 2 + (spec(this, p).r.hitPadding ?? 1)
            )) {
                w.seen.add(u.id);
                if (u.team === p.team) {
                    if (u.kind === 'hero') this.bubble149y(p, u, 2);
                } else {
                    const before = u.duoHitSeq149y || 0;
                    BrushImpact2513.resume(this, w, () => this.damage(p, u, w.damage, true, false, 2));
                    if ((u.duoHitSeq149y || 0) > before) this.air149y(p, u, spec(this, p).r.air);
                    this.duoEvent149y(p, 'hit', { slot: 2, to: u.id, x: u.x, z: u.z });
                }
            }
            w.x = b.x;
            w.z = b.z;
            w.distance += step;
            if (w.distance >= w.range - 1e-8) w.done = true;
        }
        this.harukaWaves149y = (this.harukaWaves149y || []).filter(w => !w.done);
        return out;
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        for (const row of out.units) {
            const u = SnapshotIndex173.find(this, 'units', row.id);
            if (!u) continue;
            if (duo(u)) {
                const s = state(this, u);
                row.duo149y = {
                    ammo: s.ammo,
                    maxAmmo: spec(this, u).ammo?.max ?? 6,
                    ammoProgress: s.ammoProgress,
                    ammoInterval:
                        u.hero === 'bagpipe'
                            ? spec(this, u).ammo.interval - spec(this, u).ammo.perPassive * (u.passiveLv || 0)
                            : 0,
                    charges: s.charges,
                    maxCharges: spec(this, u).e.charges,
                    chargeRemaining:
                        s.charges < spec(this, u).e.charges ? Math.max(0, this.duoCd149y(u, 1) - s.chargeProgress) : 0,
                    chargeDuration: this.duoCd149y(u, 1),
                    recast: Math.max(0, s.nextE - this.t),
                    cast: s.cast
                        ? {
                              type: s.cast.type,
                              slot: s.cast.slot,
                              remaining: Math.max(0, s.cast.end - this.t),
                              duration: s.cast.end - s.cast.start,
                              empowered: !!s.cast.empowered,
                          }
                        : null,
                    passiveIn: Math.max(0, s.passiveAt - this.t),
                };
            }
            if (u.harukaBubble149y)
                row.harukaBubble149y = {
                    ...u.harukaBubble149y,
                    remaining: Math.max(0, u.harukaBubble149y.expires - this.t),
                };
            if (u.air149y) row.air149y = { ...u.air149y, remaining: Math.max(0, u.air149y.until - this.t) };
        }
        out.harukaFields149y = (this.harukaFields149y || [])
            .filter(f => !team || f.team === team || this.visible(team, f))
            .map(f => ({
                id: f.id,
                owner: f.owner,
                team: f.team,
                x: f.x,
                z: f.z,
                radius: f.radius,
                remaining: Math.max(0, f.expires - this.t),
                armed: this.t >= f.armed,
            }));
        out.harukaWaves149y = (this.harukaWaves149y || [])
            .filter(w => !team || w.team === team || this.visible(team, w))
            .map(w => ({
                id: w.id,
                owner: w.owner,
                team: w.team,
                x: w.x,
                z: w.z,
                dx: w.dx,
                dz: w.dz,
                width: w.width,
                remaining: (w.range - w.distance) / w.speed,
            }));
        return out;
    };
    P.ai = function (p, dt) {
        if (!duo(p)) return O.ai.call(this, p, dt);
        const s = state(this, p);
        if (!p.alive) return O.ai.call(this, p, dt);
        if (!s.cast) {
            const enemy = this.enemies(p, 28)
                .filter(u => !building(u))
                .sort((a, b) => Number(b.kind === 'hero') - Number(a.kind === 'hero') || D(a, p) - D(b, p))[0];
            if (p.hero === 'bagpipe') {
                if (s.ammo <= 2 && (!enemy || D(p, enemy) > 9)) this.skill(p, 0, p);
                else if (enemy) {
                    if (D(p, enemy) <= spec(this, p).r.range && p.skillLv[2]) this.skill(p, 2, enemy);
                    if (!s.cast && D(p, enemy) <= 10) this.skill(p, 1, enemy);
                }
            } else {
                const hurt = this.friends(p, spec(this, p).q.range)
                    .filter(u => u.hp / u.maxHp < 0.8 && !u.harukaBubble149y)
                    .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0];
                if (hurt) this.skill(p, 0, hurt);
                if (enemy) {
                    if (enemy.kind === 'hero') this.skill(p, 2, enemy);
                    if (!s.cast) this.skill(p, 1, enemy);
                }
            }
        }
        // Keep base navigation, shopping and team roles, but prevent generic AI from wasting new abilities.
        const old = this.duoAIBlock149y;
        this.duoAIBlock149y = p.id;
        try {
            return O.ai.call(this, p, dt);
        } finally {
            this.duoAIBlock149y = old;
        }
    };
    const explicitSkill = P.skill;
    P.skill = function (p, ...args) {
        if (duo(p) && this.duoAIBlock149y === p.id) return false;
        return explicitSkill.call(this, p, ...args);
    };
    P.assignRoles38 = function () {
        const out = O.assignRoles38.call(this);
        if (this.teamSize149h === 1) return out;
        for (const p of this.players.filter(p => p.bot && duo(p))) {
            const wanted = p.hero === 'bagpipe' ? 'jungle' : 'bot',
                other = this.players.find(
                    q =>
                        q !== p &&
                        q.bot &&
                        q.team === p.team &&
                        q.lane === wanted &&
                        (p.hero === 'bagpipe' || q.support38)
                );
            if (other && p.lane !== wanted) {
                other.lane = p.lane;
                other.homeLane38 = p.lane;
                other.support38 = false;
                other.path = null;
                other.routeIndex = 1;
            }
            p.lane = wanted;
            p.homeLane38 = wanted;
            p.support38 = p.hero === 'haruka';
            p.path = null;
            p.routeIndex = 1;
            p.summons = p.hero === 'bagpipe' ? ['flash', 'smite'] : ['flash', 'heal'];
        }
        return out;
    };
}
