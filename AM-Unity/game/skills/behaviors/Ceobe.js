function installCeobe149w(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of ['stats', 'skill', 'attack', 'damage', 'tick', 'snapshot', 'assignRoles38']) O[k] = P[k];
    const isCeobe = p => p?.hero === 'ceobe',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        building = u => ['tower', 'base'].includes(u?.kind),
        spec = m => m.c.heroes.ceobe.mechanics149w;
    /* CEOBE_E194_CORE_BEGIN */
    // The existing hot-knife cadence uses exactly this live AS / level-1 base AS basis.
    P.ceobeAmmo194 = function (p) {
        const base = Number(this.base149k(p).as) || 0.76,
            ratio = Math.max(0, Number(p.as) || 0) / Math.max(0.05, base);
        const e = spec(this).e;
        return e.ammoByCastAttackSpeed194 === false
            ? e.ammo
            : Math.max(e.ammo, Math.min(e.ammoCap194 ?? 20, Math.floor((e.ammoPerRatio ?? 10) * ratio + 1e-9)));
    };
    /* CEOBE_E194_CORE_END */
    const rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1));
    const state = p =>
        p.ceobeState149w ||
        (p.ceobeState149w = { target: null, stacks: 0, last: -Infinity, life: 0, seq: 0, wasAlive: p.alive });
    const live = (p, life) => p.alive && state(p).life === life;
    P.ceobeCooldown149w = function (p, i) {
        return (
            ([spec(this).q, spec(this).e, spec(this).r][i].cd[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0))
        );
    };
    P.stats = function (p) {
        const r = O.stats.call(this, p);
        if (isCeobe(p) && this.c.heroes.ceobe) {
            state(p);
            if (p.buffs.ceobe1) p.speed *= 1 + spec(this).e.moveBonus;
            p.range = this.baseRange149k(p);
            p.atkCd = p.buffs.ceobe1
                ? Math.max(
                      spec(this).e.minimumInterval,
                      (spec(this).e.interval * (this.base149k(p).as || 0.76)) / Math.max(0.05, p.as)
                  )
                : 1 / Math.max(0.25, p.as);
        }
        return r;
    };
    P.endCeobe149w = function (p, reason = 'cancel') {
        if (!p.buffs.ceobe1) return false;
        const castMax = p.buffs.ceobe1.maxCharges;
        delete p.buffs.ceobe1;
        p.skillCd[1] = this.ceobeCooldown149w(p, 1);
        this.stats(p);
        this.emit({
            type: 'ceobeVolley149w',
            from: p.id,
            hero: 'ceobe',
            active: false,
            ammo: 0,
            max: castMax,
            duration: 0,
            reason,
            x: p.x,
            z: p.z,
            team: p.team,
        });
        return true;
    };
    P.clearCeobe149w = function (p, reason = 'death') {
        const s = state(p);
        s.life++;
        s.target = null;
        s.stacks = 0;
        s.last = -Infinity;
        s.wasAlive = p.alive;
        if (s.windup) s.windup.cancelled = true;
        for (const a of this.ceobeAxes149w || [])
            if (a.owner === p.id && !a.done) {
                a.done = true;
                this.emit({
                    type: 'ceobeAxe149w',
                    action: 'expire',
                    active: false,
                    from: p.id,
                    hero: 'ceobe',
                    axeId: a.id,
                    x: a.x,
                    z: a.z,
                    reason,
                    team: p.team,
                });
            }
        for (const pr of this.ceobeProjectiles149w || []) if (pr.p === p) pr.done = true;
        for (const [id, flight] of this.ceobeFlights149w || []) if (flight.p === p) this.ceobeEnd149w(p, id);
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, fixed = false, ...rest) {
        /* PASSIVE154 real-hit audit */
        const wasAlive = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0,
            hitSeq154 = this.eventSeq || 0,
            own = isCeobe(p) && p.alive && this.c.heroes.ceobe,
            depth = this.ceobeDamageDepth149w || 0;
        const root = own && depth === 0 && !fixed && slot !== 3 && !p.ceobeNoPassive149w,
            boost =
                own && depth === 0
                    ? (p.ceobeDamageFactor149w ?? (p.buffs?.ceobe1 ? 1 + spec(this).e.damageBonus : 1))
                    : 1;
        this.ceobeDamageDepth149w = depth + 1;
        let result;
        try {
            result = O.damage.call(this, p, u, n * boost, magic, trueDmg, slot, fixed, ...rest);
        } finally {
            this.ceobeDamageDepth149w = depth;
        }
        const landed =
            wasAlive &&
            (u.hp < hp ||
                (u.shield || 0) < shield ||
                this.events.some(
                    e => e.id > hitSeq154 && e.type === 'hit' && e.from === p?.id && e.to === u?.id && e.n > 0
                ));
        if (root && landed && !building(u)) {
            const s = state(p),
                ps = spec(this).passive;
            s.stacks =
                s.target === u.id && this.t - s.last <= ps.reset + 1e-8
                    ? Math.min(Math.round(ps.max / ps.step), s.stacks + 1)
                    : 1;
            s.target = u.id;
            s.last = this.t;
            const coefficient = Math.min(ps.max, s.stacks * ps.step),
                bonus = Math.max(0, u.armor || 0) * coefficient;
            if (u.alive && bonus > 0) {
                const prior = this.extra23;
                this.extra23 = true;
                this.ceobeDamageDepth149w = depth + 1;
                try {
                    O.damage.call(this, p, u, bonus * boost, true, false, 3, false, -1);
                } finally {
                    this.ceobeDamageDepth149w = depth;
                    this.extra23 = prior;
                }
            }
            this.emit({
                type: 'ceobeShell149w',
                from: p.id,
                to: u.id,
                hero: 'ceobe',
                stacks: s.stacks,
                coefficient,
                x: u.x,
                z: u.z,
                team: p.team,
            });
        }
        if (wasAlive && isCeobe(u) && !u.alive) {
            this.clearCeobe149w(u);
            u.skillCd[1] = Math.max(u.skillCd[1], this.ceobeCooldown149w(u, 1));
        }
        return result;
    };
    P.hitCeobe149w = function (p, u, n, magic, slot, boost = 1, passive = true) {
        if (!p.alive || !u?.alive || u.team === p.team) return false;
        const hp = u.hp,
            shield = u.shield || 0,
            hitSeq154 = this.eventSeq || 0,
            f = p.ceobeDamageFactor149w,
            no = p.ceobeNoPassive149w,
            visual = p.visualSlot13;
        p.ceobeDamageFactor149w = boost;
        p.ceobeNoPassive149w = !passive;
        p.visualSlot13 = slot >= 0 ? slot : null;
        try {
            this.damage(p, u, n, magic, false, slot >= 0 ? slot : null, false, slot >= 0 ? slot : -1);
        } finally {
            p.ceobeDamageFactor149w = f;
            p.ceobeNoPassive149w = no;
            p.visualSlot13 = visual;
        }
        return (
            u.hp < hp ||
            (u.shield || 0) < shield ||
            this.events.some(e => e.id > hitSeq154 && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0)
        );
    };
    P.ceobeShot149w = function (p, weapon, slot, from, to, extra = {}) {
        const st = state(p),
            s = spec(this),
            speed = weapon === 'axe' ? s.q.speed : weapon === 'spear' ? s.r.speed : s.basic.speed,
            range = D(from, to),
            id = 'ceobe149w-' + p.id + '-' + ++st.seq,
            projectile = weapon === 'normal' ? 'bolt' : weapon;
        (this.ceobeFlights149w || (this.ceobeFlights149w = new Map())).set(id, { p });
        const ev = {
            type: 'ceobeShot149w',
            from: p.id,
            hero: 'ceobe',
            slot,
            weapon,
            projectile,
            projectileId: id,
            x: from.x,
            z: from.z,
            tx: to.x,
            tz: to.z,
            range,
            speed,
            flight: range / speed,
            team: p.team,
            ...extra,
        };
        this.emit(ev);
        return ev;
    };
    P.ceobeEnd149w = function (p, projectileId) {
        if (!this.ceobeFlights149w?.has(projectileId)) return false;
        this.ceobeFlights149w.delete(projectileId);
        this.emit({ type: 'ceobeEnd149w', from: p.id, hero: 'ceobe', projectileId, x: p.x, z: p.z, team: p.team });
        return true;
    };
    P.skill = function (p, i, point) {
        if (!isCeobe(p)) return O.skill.call(this, p, i, point);
        if (!p.alive || p.stun > 0 || !Number.isInteger(i) || i < 0 || i > 2 || !p.skillLv?.[i]) return false;
        if (i === 1 && p.buffs.ceobe1) {
            if (this.ceobeAI149w === p.id) return false;
            return this.endCeobe149w(p, 'cancel');
        }
        const sk = this.c.heroes.ceobe.skills[i],
            s = spec(this),
            ix = rank(p, i);
        if (p.skillCd[i] > 0 || p.mp < sk.mana) return false;
        if (!validPoint(point) || D(p, point) < 0.01) point = { x: p.x + (p.face >= 0 ? 1 : -1) * 10, z: p.z };
        const from = { x: p.x, z: p.z },
            len = D(p, point) || 1,
            dx = (point.x - p.x) / len,
            dz = (point.z - p.z) / len,
            life = state(p).life,
            boost = p.buffs.ceobe1 ? 1 + s.e.damageBonus : 1;
        p.mp -= sk.mana;
        this.cancelRecall(p, '技能中断');
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        if (Math.abs(dz) > 0.01) p.face = dz >= 0 ? 1 : -1;
        if (i === 1) {
            const castMax = this.ceobeAmmo194(p);
            p.ceobeLastMax194 = castMax;
            const b = (p.buffs.ceobe1 = {
                t: s.e.duration,
                duration: s.e.duration,
                slot: 1,
                charges: castMax,
                maxCharges: castMax,
                castMax194: castMax,
            });
            this.beginAmmo149m(p, 1, b, castMax);
            p.skillCd[1] = 0;
            this.stats(p);
            this.emit({
                type: 'skill',
                from: p.id,
                hero: 'ceobe',
                slot: 1,
                x: p.x,
                z: p.z,
                ox: from.x,
                oz: from.z,
                team: p.team,
            });
            this.emit({
                type: 'ceobeVolley149w',
                from: p.id,
                hero: 'ceobe',
                active: true,
                ammo: castMax,
                max: castMax,
                duration: s.e.duration,
                x: p.x,
                z: p.z,
                team: p.team,
            });
            return true;
        }
        p.skillCd[i] = this.ceobeCooldown149w(p, i);
        const range =
                i === 0
                    ? this.range149k(p, s.q.range)
                    : Math.max(
                          s.r.range,
                          Math.hypot((this.map.halfX || 84) * 2, (this.map.halfZ || this.map.halfX || 84) * 2) +
                              (s.r.mapPadding ?? 4)
                      ),
            to = { x: from.x + dx * range, z: from.z + dz * range },
            weapon = i === 0 ? 'axe' : 'spear';
        this.emit({
            type: 'skill',
            from: p.id,
            hero: 'ceobe',
            slot: i,
            x: to.x,
            z: to.z,
            ox: from.x,
            oz: from.z,
            team: p.team,
        });
        const windup = i === 2 ? { life, cancelled: false } : null;
        if (windup) state(p).windup = windup;
        const launch = () => {
            if (windup && state(p).windup === windup) state(p).windup = null;
            if (!live(p, life) || (i === 2 && (p.stun > 0 || windup.cancelled))) {
                this.emit({
                    type: 'ceobeWindup149w',
                    from: p.id,
                    hero: 'ceobe',
                    slot: i,
                    active: false,
                    cancelled: true,
                    x: from.x,
                    z: from.z,
                    team: p.team,
                });
                return;
            }
            const v = i === 0 ? s.q : s.r,
                ev = this.ceobeShot149w(p, weapon, i, from, to, { width: v.width });
            (this.ceobeProjectiles149w || (this.ceobeProjectiles149w = [])).push(
                BrushImpact2513.remember(this, {
                    id: ev.projectileId,
                    p,
                    life,
                    weapon,
                    slot: i,
                    x: from.x,
                    z: from.z,
                    dx,
                    dz,
                    distance: 0,
                    max: range,
                    width: v.width,
                    speed: v.speed,
                    at: this.t,
                    ad: p.ad,
                    ap: p.ap || 0,
                    base: v.base[ix],
                    boost,
                })
            );
        };
        if (i === 2) {
            this.emit({
                type: 'ceobeWindup149w',
                from: p.id,
                hero: 'ceobe',
                slot: 2,
                active: true,
                duration: s.r.windup,
                x: from.x,
                z: from.z,
                tx: to.x,
                tz: to.z,
                team: p.team,
            });
            this.pending13.push({ at: this.t + s.r.windup - 1e-8, run: launch });
        } else launch();
        return true;
    };
    const oldAI = P.ai;
    P.ai = function (p, dt) {
        if (!isCeobe(p)) return oldAI.call(this, p, dt);
        const old = this.ceobeAI149w;
        this.ceobeAI149w = p.id;
        try {
            return oldAI.call(this, p, dt);
        } finally {
            this.ceobeAI149w = old;
        }
    };
    P.attack = function (p, u) {
        if (!isCeobe(p)) return O.attack.call(this, p, u);
        if (
            !p.alive ||
            p.cd > 0 ||
            p.stun > 0 ||
            !u?.alive ||
            u.team === p.team ||
            u.chess23 ||
            this.schwarzUntargetable149m?.(u) ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && D(p, u) > this.baseRange149k(p) + 1)
        )
            return false;
        const s = spec(this),
            b = p.buffs.ceobe1,
            empowered = !!b,
            weapon = empowered ? 'knife' : 'normal',
            slot = empowered ? 1 : -1,
            from = { x: p.x, z: p.z },
            target = { x: u.x, z: u.z },
            life = state(p).life,
            n = p.ad + (p.ap || 0) * s.basic.ap,
            boost = empowered ? 1 + s.e.damageBonus : 1,
            flight = Math.max(s.basic.minimumFlight ?? 0.08, D(from, u) / s.basic.speed);
        p.cd = empowered
            ? Math.max(s.e.minimumInterval, (s.e.interval * (this.base149k(p).as || 0.76)) / Math.max(0.05, p.as))
            : p.atkCd;
        p.anim = 'attack';
        p.animUntil = this.t + Math.min(0.45, p.cd);
        if (Math.abs(u.z - p.z) > 0.03) p.face = u.z >= p.z ? 1 : -1;
        let ammo = b?.charges || 0;
        if (b) {
            ammo = this.consumeAmmo149m(p, 1, 1, b);
            if (ammo <= 0) this.endCeobe149w(p, 'ammo');
        }
        this.emit({
            type: 'attack',
            from: p.id,
            to: u.id,
            hero: 'ceobe',
            slot,
            x: u.x,
            z: u.z,
            ox: from.x,
            oz: from.z,
            team: p.team,
            flight40: flight,
        });
        const shot = this.ceobeShot149w(p, weapon, slot, from, target, {
            to: u.id,
            target: u.id,
            flight,
            ammo,
            max: b?.maxCharges ?? p.ceobeLastMax194 ?? this.ceobeAmmo194(p),
            width: 1,
        });
        this.pending13.push({
            at: this.t + flight,
            flying195: this.projectileMeta195(p, u, flight, shot.projectileId),
            run: () => {
                if (!live(p, life) || !u.alive || u.team === p.team) {
                    this.ceobeEnd149w(p, shot.projectileId);
                    return;
                }
                const hp = u.hp,
                    basic = p.basic23;
                p.basic23 = true;
                let landed;
                try {
                    landed = this.hitCeobe149w(p, u, n, true, slot, boost);
                } finally {
                    p.basic23 = basic;
                }
                if (landed) {
                    if (
                        u.hp < hp &&
                        p.items.includes('relic_blood') &&
                        !building(u) &&
                        this.t - (p.relicAt13 ?? -99) >= 0.8
                    ) {
                        p.relicAt13 = this.t;
                        p.skillCd[0] = Math.max(0, p.skillCd[0] - 0.35);
                        p.skillCd[1] = Math.max(0, p.skillCd[1] - 0.35);
                    }
                    this.fire23?.(p, u);
                    this.emit({
                        type: 'ceobeHit149w',
                        from: p.id,
                        to: u.id,
                        hero: 'ceobe',
                        slot,
                        weapon,
                        projectile: weapon === 'normal' ? 'bolt' : weapon,
                        projectileId: shot.projectileId,
                        x: u.x,
                        z: u.z,
                        n: Math.round(hp - u.hp),
                        team: p.team,
                    });
                }
                this.ceobeEnd149w(p, shot.projectileId);
            },
        });
        return true;
    };
    P.tick = function (dt = 0.05) {
        if (this.result) return O.tick.call(this, dt);
        if (this.c.heroes.ceobe)
            for (const p of this.players)
                if (isCeobe(p)) {
                    if (state(p).windup && p.stun > 0) state(p).windup.cancelled = true;
                    if (p.buffs.ceobe1 && p.buffs.ceobe1.t <= dt + 1e-8) this.endCeobe149w(p, 'expired');
                }
        const result = O.tick.call(this, dt);
        if (!this.c.heroes.ceobe) return result;
        for (const p of this.players)
            if (isCeobe(p)) {
                const st = state(p);
                if (!p.alive && st.wasAlive) this.clearCeobe149w(p);
                else if (p.alive && !st.wasAlive) {
                    st.target = null;
                    st.stacks = 0;
                    st.last = -Infinity;
                }
                st.wasAlive = p.alive;
                if (st.target && this.t - st.last > spec(this).passive.reset) {
                    st.target = null;
                    st.stacks = 0;
                }
                this.stats(p);
            }
        for (const pr of this.ceobeProjectiles149w || []) {
            if (pr.done) continue;
            const p = pr.p;
            if (!live(p, pr.life)) {
                pr.done = true;
                this.ceobeEnd149w(p, pr.id);
                continue;
            }
            const step = Math.min(pr.max - pr.distance, this.projectileStep195(pr, Math.max(0, this.t - pr.at)));
            if (step <= 0) continue;
            const a = { x: pr.x, z: pr.z },
                b = { x: pr.x + pr.dx * step, z: pr.z + pr.dz * step },
                units = this.enemies(p, Infinity, p, true)
                    .filter(
                        u =>
                            !building(u) &&
                            (pr.slot !== 2 || u.kind === 'hero') &&
                            lineDistance(u, a, b) <=
                                pr.width / 2 + (spec(this)[pr.slot === 2 ? 'r' : 'q'].hitPadding ?? 1)
                    )
                    .sort(
                        (u, v) =>
                            (u.x - a.x) * pr.dx + (u.z - a.z) * pr.dz - ((v.x - a.x) * pr.dx + (v.z - a.z) * pr.dz)
                    );
            const u = units[0];
            if (u) {
                const hp = u.hp,
                    s = spec(this),
                    v = pr.slot === 0 ? s.q : s.r,
                    missing = Math.max(0, u.maxHp - u.hp),
                    landed = BrushImpact2513.resume(this, pr, () =>
                        this.hitCeobe149w(
                            p,
                            u,
                            pr.base + pr.ad * v.ad + pr.ap * v.ap,
                            pr.slot === 0,
                            pr.slot,
                            pr.boost
                        )
                    );
                if (landed) {
                    if (pr.slot === 0) {
                        u.slow = Math.max(u.slow || 0, s.q.slowDuration);
                        u.slowPct23 = Math.max(u.slowPct23 || 0, s.q.slow);
                        if (u.kind === 'hero') {
                            const id = 'ceobeAxe149w-' + p.id + '-' + ++state(p).seq,
                                axe = {
                                    id,
                                    owner: p.id,
                                    team: p.team,
                                    x: u.x,
                                    z: u.z,
                                    expires: this.t + s.q.axeDuration,
                                    armed: this.t + s.q.pickupDelay,
                                    pickupRadius: s.q.pickupRadius,
                                    life: pr.life,
                                };
                            (this.ceobeAxes149w || (this.ceobeAxes149w = [])).push(axe);
                            this.emit({
                                type: 'ceobeAxe149w',
                                action: 'drop',
                                active: true,
                                axeId: id,
                                from: p.id,
                                hero: 'ceobe',
                                x: axe.x,
                                z: axe.z,
                                duration: s.q.axeDuration,
                                pickupRadius: axe.pickupRadius,
                                team: p.team,
                            });
                        }
                    } else if (u.alive && missing > 0) {
                        const f = p.ceobeDamageFactor149w,
                            no = p.ceobeNoPassive149w;
                        p.ceobeDamageFactor149w = pr.boost;
                        p.ceobeNoPassive149w = true;
                        try {
                            this.damage(p, u, missing * s.r.missingHp, false, true, 2, false, 2);
                        } finally {
                            p.ceobeDamageFactor149w = f;
                            p.ceobeNoPassive149w = no;
                        }
                    }
                    this.emit({
                        type: 'ceobeHit149w',
                        from: p.id,
                        to: u.id,
                        hero: 'ceobe',
                        slot: pr.slot,
                        weapon: pr.weapon,
                        projectile: pr.weapon,
                        projectileId: pr.id,
                        x: u.x,
                        z: u.z,
                        n: Math.round(hp - u.hp),
                        team: p.team,
                    });
                }
                pr.done = true;
                this.ceobeEnd149w(p, pr.id);
            }
            pr.x = b.x;
            pr.z = b.z;
            pr.distance += step;
            pr.at = this.t;
            if (pr.distance >= pr.max - 1e-8) {
                pr.done = true;
                this.ceobeEnd149w(p, pr.id);
            }
        }
        this.ceobeProjectiles149w = (this.ceobeProjectiles149w || []).filter(p => !p.done);
        for (const a of this.ceobeAxes149w || []) {
            if (a.done) continue;
            const p = this.players.find(p => p.id === a.owner),
                dead = !p || !live(p, a.life),
                expired = this.t >= a.expires;
            if (dead || expired) {
                a.done = true;
                this.emit({
                    type: 'ceobeAxe149w',
                    action: 'expire',
                    active: false,
                    axeId: a.id,
                    from: a.owner,
                    hero: 'ceobe',
                    x: a.x,
                    z: a.z,
                    team: a.team,
                });
            } else if (this.t >= a.armed && D(p, a) <= a.pickupRadius) {
                a.done = true;
                p.skillCd[0] = 0;
                this.emit({
                    type: 'ceobeAxe149w',
                    action: 'pickup',
                    active: false,
                    axeId: a.id,
                    from: p.id,
                    hero: 'ceobe',
                    x: a.x,
                    z: a.z,
                    team: p.team,
                });
            }
        }
        this.ceobeAxes149w = (this.ceobeAxes149w || []).filter(a => !a.done);
        return result;
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        if (!this.c.heroes.ceobe) return out;
        for (const row of out.units) {
            const p = SnapshotIndex173.find(this, 'players', row.id);
            if (isCeobe(p)) {
                const s = state(p),
                    active = p.buffs?.ceobe1;
                row.ceobe149w = {
                    target: s.target,
                    stacks: s.stacks,
                    coefficient: Math.min(spec(this).passive.max, s.stacks * spec(this).passive.step),
                    resetIn: Math.max(0, spec(this).passive.reset - (this.t - s.last)),
                    ammo: active?.charges || 0,
                    maxAmmo: active?.maxCharges ?? p.ceobeLastMax194 ?? this.ceobeAmmo194(p),
                    active: !!active,
                };
            }
        }
        out.ceobeAxes149w = (this.ceobeAxes149w || [])
            .filter(a => !a.done && (!team || a.team === team || this.visible(team, a)))
            .map(a => ({
                id: a.id,
                owner: a.owner,
                team: a.team,
                x: a.x,
                z: a.z,
                remaining: Math.max(0, a.expires - this.t),
                pickupRadius: a.pickupRadius,
            }));
        return out;
    };
    P.assignRoles38 = function () {
        const r = O.assignRoles38.call(this);
        if (!this.c.heroes.ceobe || this.teamSize149h === 1) return r;
        for (const p of this.players.filter(p => p.bot && isCeobe(p))) {
            if (p.lane !== 'mid') {
                const other = this.players.find(q => q !== p && q.bot && q.team === p.team && q.lane === 'mid');
                if (other) {
                    other.lane = p.lane;
                    other.homeLane38 = p.lane;
                    other.path = null;
                    other.routeIndex = 1;
                }
                p.lane = 'mid';
                p.homeLane38 = 'mid';
                p.path = null;
                p.routeIndex = 1;
            }
            p.support38 = false;
            p.summons = ['flash', 'heal'];
        }
        return r;
    };
}
