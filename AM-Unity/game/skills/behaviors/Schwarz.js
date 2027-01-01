function installSchwarz149m(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of ['stats', 'skill', 'attack', 'tick', 'damage', 'enemies', 'snapshot', 'ai', 'assignRoles38'])
        O[k] = P[k];
    const isBlack = p => p?.hero === 'schwarz',
        distance = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        structure = u => u?.kind === 'tower' || u?.kind === 'base';
    const spec = m => m.c.heroes.schwarz.mechanics149m,
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1));
    const state = p =>
        p.schwarzState149m ||
        (p.schwarzState149m = { readyAt: 0, lastProc: null, reserved: null, seq: 0, life: 0, wasAlive: p.alive });
    const aura = (m, p) =>
        !!p?.alive &&
        spec(m).auraHeroes.includes(p.hero) &&
        [...m.players, p].some(q => isBlack(q) && q.alive && q.team === p.team && distance(q, p) <= spec(m).auraRange);
    const liveShot = (p, shot) => p.alive && state(p).life === shot.life;
    P.schwarzPenFactor149m = function (p) {
        if (!isBlack(p)) return 1;
        const a = spec(this).armorPen,
            pen = p.schwarzPenShot149m ?? a[0] + ((a[1] - a[0]) * (Math.max(1, Math.min(18, p.level || 1)) - 1)) / 17;
        return 1 - pen;
    };
    P.schwarzUntargetable149m = function (p) {
        return isBlack(p) && p.alive && (p.buffs?.schwarz1?.untargetableUntil || 0) > this.t;
    };
    P.schwarzRange149m = function (p) {
        return p.buffs?.schwarz2 ? this.range149k(p, spec(this).r.range[rank(p, 2)]) : this.baseRange149k(p);
    };
    P.schwarzCooldown149m = function (p, i) {
        return (
            ([spec(this).q, spec(this).e, spec(this).r][i].cd[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0))
        );
    };
    P.schwarzNeedsItem149m = function (p, id) {
        const nested = (item, part, seen = new Set()) => {
            if (seen.has(item)) return false;
            seen.add(item);
            const recipe = this.c.items.find(x => x.id === item)?.recipe || [];
            return recipe.includes(part) || recipe.some(x => nested(x, part, seen));
        };
        return !p.items.some(owned => owned === id || nested(owned, id));
    };
    P.stats = function (p) {
        const r = O.stats.call(this, p);
        if (!this.c.heroes.schwarz) return r;
        p.schwarzAuraFactor149m = aura(this, p) ? 1 + spec(this).auraAd : 1;
        p.ad *= p.schwarzAuraFactor149m;
        if (isBlack(p)) {
            state(p);
            p.range = this.schwarzRange149m(p);
            const e = p.buffs?.schwarz1;
            p.speed *=
                ((e?.moveUntil || 0) > this.t ? 1 + e.moveBonus : 1) *
                (p.buffs?.schwarz2 ? 1 - spec(this).r.movePenalty : 1);
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        return r;
    };
    P.refreshSchwarzAura149m = function (p) {
        const factor = aura(this, p) ? 1 + spec(this).auraAd : 1;
        if (factor !== (p.schwarzAuraFactor149m || 1)) {
            p.ad = (p.ad / (p.schwarzAuraFactor149m || 1)) * factor;
            p.schwarzAuraFactor149m = factor;
        }
    };
    P.endSchwarz149m = function (p, reason = 'cancel') {
        if (!p.buffs.schwarz2) return false;
        delete p.buffs.schwarz2;
        p.skillCd[2] = this.schwarzCooldown149m(p, 2);
        const s = state(p);
        if (s.lastProc !== null) s.readyAt = s.lastProc + spec(this).talentPeriod;
        this.stats(p);
        this.emit({
            type: 'schwarzAim149m',
            from: p.id,
            hero: 'schwarz',
            active: false,
            ammo: 0,
            duration: 0,
            reason,
            x: p.x,
            z: p.z,
            team: p.team,
        });
        return true;
    };
    P.reserveSchwarz149m = function (p, aiming) {
        const s = state(p);
        if (this.t + 1e-8 < s.readyAt || s.reserved) return null;
        return (s.reserved = {
            id: ++s.seq,
            life: s.life,
            bonus: p.ad * (aiming ? spec(this).r.talentBonusAd[rank(p, 2)] : spec(this).talentBonusAd),
        });
    };
    P.releaseSchwarz149m = function (p, token) {
        const s = state(p);
        if (token && s.reserved === token) s.reserved = null;
    };
    P.shotSchwarz149m = function (p, slot, base) {
        const r = p.buffs.schwarz2,
            s = state(p),
            rs = spec(this).r,
            ri = rank(p, 2),
            aiming = !!r,
            token = slot !== 0 || aiming ? this.reserveSchwarz149m(p, aiming) : null;
        const shot = {
            slot,
            base,
            ad: p.ad,
            aiming,
            token,
            life: s.life,
            pen: 1 - this.schwarzPenFactor149m(p),
            heavy: aiming ? rs.heavyBonus[ri] : 0,
            missing: aiming ? rs.lastShotMissingHp[ri] : 0,
            last: false,
            remaining: r?.charges ?? 0,
        };
        if (aiming) {
            shot.remaining = this.consumeAmmo149m(p, 2, 1, r);
            shot.last = shot.remaining === 0;
            if (shot.last) this.endSchwarz149m(p, 'ammo');
        }
        return shot;
    };
    P.hitSchwarz149m = function (p, u, shot, withTalent = true, withLast = true, basic = false) {
        if (!liveShot(p, shot) || !u?.alive || u.team === p.team) return false;
        const token = withTalent && shot.token && state(p).reserved === shot.token ? shot.token : null,
            heavy = shot.aiming && spec(this).r.heavyTargets.includes(u.hero),
            last = withLast && shot.last && !structure(u);
        let n = (shot.base + (token?.bonus || 0)) * (heavy ? 1 + shot.heavy : 1);
        if (last) {
            let extra = Math.max(0, u.maxHp - u.hp) * shot.missing;
            if (u.kind === 'camp' || u.kind === 'crab')
                extra = Math.min(extra, u.boss23 ? spec(this).r.largeMonsterCap : spec(this).r.regularMonsterCap);
            n += extra;
        }
        const hp = u.hp,
            shield = u.shield || 0,
            hitSeq154 = this.eventSeq || 0,
            prior = p.schwarzPenShot149m,
            visual = p.visualSlot13,
            wasBasic = p.basic23;
        p.schwarzPenShot149m = shot.pen;
        p.visualSlot13 = shot.slot >= 0 ? shot.slot : null;
        p.basic23 = basic;
        try {
            this.damage(
                p,
                u,
                n,
                false,
                false,
                shot.slot >= 0 ? shot.slot : null,
                false,
                shot.slot >= 0 ? shot.slot : -1
            );
        } finally {
            p.schwarzPenShot149m = prior;
            p.visualSlot13 = visual;
            p.basic23 = wasBasic;
        }
        const landed =
            u.hp < hp ||
            (u.shield || 0) < shield ||
            this.events.some(e => e.id > hitSeq154 && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
        if (landed) {
            if (token) {
                const s = state(p);
                s.lastProc = this.t;
                s.readyAt =
                    this.t + (p.buffs.schwarz2 ? spec(this).r.talentPeriod[rank(p, 2)] : spec(this).talentPeriod);
                s.reserved = null;
            }
            if (basic && p.buffs.schwarz1?.slowReady) {
                const e = p.buffs.schwarz1;
                u.slow = Math.max(u.slow || 0, e.slowDuration);
                u.slowPct23 = Math.max(u.slowPct23 || 0, e.slow);
                e.slowReady = false;
            }
            if (
                basic &&
                u.hp < hp &&
                p.items.includes('relic_blood') &&
                !structure(u) &&
                this.t - (p.relicAt13 ?? -99) >= 0.8
            ) {
                p.relicAt13 = this.t;
                p.skillCd[0] = Math.max(0, p.skillCd[0] - 0.35);
                p.skillCd[1] = Math.max(0, p.skillCd[1] - 0.35);
            }
            if (basic && u.hp < hp) this.fire23?.(p, u);
            this.emit({
                type: 'schwarzHit149m',
                from: p.id,
                to: u.id,
                hero: 'schwarz',
                slot: shot.slot,
                x: u.x,
                z: u.z,
                last,
                aiming: shot.aiming,
                empowered: !!token,
                heavy,
                n: Math.round(hp - u.hp),
                team: p.team,
            });
        }
        return landed;
    };
    P.skill = function (p, i, point) {
        if (!isBlack(p)) return O.skill.call(this, p, i, point);
        if (!p.alive || p.stun > 0 || !Number.isInteger(i) || i < 0 || i > 2 || !p.skillLv[i]) return false;
        if (i === 2 && p.buffs.schwarz2) {
            if (this.schwarzAI149m === p.id) return false;
            return this.endSchwarz149m(p, 'cancel');
        }
        if (p.skillCd[i] > 0 || p.mp < this.c.heroes.schwarz.skills[i].mana) return false;
        const sk = this.c.heroes.schwarz.skills[i],
            s = spec(this),
            idx = rank(p, i),
            from = { x: p.x, z: p.z };
        if (!validPoint(point) || distance(p, point) < 0.01) point = { x: p.x + (p.face >= 0 ? 1 : -1) * 10, z: p.z };
        if (i === 1 && this.schwarzAI149m === p.id) {
            if (distance(p, point) > 9 || p.hp > p.maxHp * 0.7) return false;
            point = { x: p.x - (point.x - p.x), z: p.z - (point.z - p.z) };
        }
        const d = distance(p, point) || 1,
            dx = (point.x - p.x) / d,
            dz = (point.z - p.z) / d;
        p.mp -= sk.mana;
        this.cancelRecall(p, '技能中断');
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        if (Math.abs(dz) > 0.01) p.face = dz >= 0 ? 1 : -1;
        if (i === 0) {
            const aiming = !!p.buffs.schwarz2,
                rr = aiming ? this.schwarzRange149m(p) : this.range149k(p, s.q.range),
                base = (s.q.base[idx] + p.ad * s.q.ad) * (aiming ? s.r.shotAd[rank(p, 2)] : 1),
                shot = this.shotSchwarz149m(p, 0, base),
                id = 'sq149m-' + ++state(p).seq;
            p.skillCd[0] = this.schwarzCooldown149m(p, 0);
            const to = { x: from.x + dx * rr, z: from.z + dz * rr };
            (this.schwarzProjectiles149m || (this.schwarzProjectiles149m = [])).push(
                BrushImpact2513.remember(this, {
                    id,
                    p,
                    shot,
                    x: from.x,
                    z: from.z,
                    dx,
                    dz,
                    distance: 0,
                    max: rr,
                    width: s.q.width,
                    speed: s.q.speed,
                    updatedAt: this.t,
                    hit: new Set(),
                    talentUsed: false,
                    lastUsed: false,
                })
            );
            this.emit({
                type: 'skill',
                from: p.id,
                hero: 'schwarz',
                slot: 0,
                x: to.x,
                z: to.z,
                ox: from.x,
                oz: from.z,
                team: p.team,
            });
            this.emit({
                type: 'schwarzShot149m',
                from: p.id,
                hero: 'schwarz',
                slot: 0,
                x: from.x,
                z: from.z,
                tx: to.x,
                tz: to.z,
                range: rr,
                width: s.q.width,
                flight: rr / s.q.speed,
                speed: s.q.speed,
                aiming: shot.aiming,
                empowered: !!shot.token,
                last: shot.last,
                ammo: shot.remaining,
                max: s.r.ammo,
                team: p.team,
                projectileId: id,
            });
        } else if (i === 1) {
            let to = from;
            const reach = Math.min(d, s.e.dash);
            for (let q = 0.2; q <= reach + 0.001; q += 0.2) {
                const at = { x: from.x + dx * Math.min(q, reach), z: from.z + dz * Math.min(q, reach) },
                    resolved = this.nav.resolve(at.x, at.z);
                if (distance(at, resolved) > 0.05) break;
                to = at;
            }
            p.x = to.x;
            p.z = to.z;
            p.dest = null;
            p.path = null;
            p.input = { x: 0, z: 0 };
            p.buffs.schwarz1 = {
                t: s.e.empowerDuration,
                duration: s.e.empowerDuration,
                slot: 1,
                untargetableUntil: this.t + s.e.untargetable,
                moveUntil: this.t + s.e.moveDuration,
                moveBonus: s.e.moveBonus[idx],
                slow: s.e.slow[idx],
                slowDuration: s.e.slowDuration,
                slowReady: true,
            };
            p.skillCd[1] = this.schwarzCooldown149m(p, 1);
            this.stats(p);
            this.emit({
                type: 'skill',
                from: p.id,
                hero: 'schwarz',
                slot: 1,
                x: p.x,
                z: p.z,
                ox: from.x,
                oz: from.z,
                team: p.team,
            });
            this.emit({
                type: 'schwarzDash149m',
                from: p.id,
                hero: 'schwarz',
                ox: from.x,
                oz: from.z,
                x: p.x,
                z: p.z,
                duration: s.e.untargetable,
                team: p.team,
            });
        } else {
            const b = (p.buffs.schwarz2 = {
                t: s.r.duration,
                duration: s.r.duration,
                slot: 2,
                charges: s.r.ammo,
                maxCharges: s.r.ammo,
            });
            this.beginAmmo149m(p, 2, b, s.r.ammo);
            p.skillCd[2] = 0;
            const st = state(p);
            if (st.lastProc !== null) st.readyAt = Math.min(st.readyAt, st.lastProc + s.r.talentPeriod[idx]);
            this.stats(p);
            this.emit({ type: 'skill', from: p.id, hero: 'schwarz', slot: 2, x: p.x, z: p.z, team: p.team });
            this.emit({
                type: 'schwarzAim149m',
                from: p.id,
                hero: 'schwarz',
                active: true,
                ammo: s.r.ammo,
                duration: s.r.duration,
                x: p.x,
                z: p.z,
                team: p.team,
            });
        }
        return true;
    };
    P.attack = function (p, u) {
        if (this.schwarzUntargetable149m(u)) return false;
        if (!isBlack(p)) return O.attack.call(this, p, u);
        if (
            !p.alive ||
            p.cd > 0 ||
            p.stun > 0 ||
            !u?.alive ||
            u.team === p.team ||
            u.chess23 ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && distance(p, u) > this.schwarzRange149m(p) + 1)
        )
            return false;
        const from = { x: p.x, z: p.z },
            aiming = !!p.buffs.schwarz2,
            base = p.ad * (aiming ? spec(this).r.shotAd[rank(p, 2)] : 1),
            shot = this.shotSchwarz149m(p, aiming ? 2 : -1, base),
            flight = Math.max(
                spec(this).basicMinimumFlight ?? 0.08,
                distance(from, u) / (spec(this).basicSpeed ?? 55)
            );
        p.cd = aiming ? Math.max(spec(this).r.minimumAttackInterval, p.atkCd) : p.atkCd;
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        if (Math.abs(u.z - p.z) > 0.03) p.face = u.z >= p.z ? 1 : -1;
        this.emit({
            type: 'attack',
            from: p.id,
            to: u.id,
            hero: 'schwarz',
            slot: shot.slot,
            x: u.x,
            z: u.z,
            ox: from.x,
            oz: from.z,
            team: p.team,
            flight40: flight,
        });
        this.emit({
            type: 'schwarzShot149m',
            from: p.id,
            to: u.id,
            hero: 'schwarz',
            slot: shot.slot,
            x: from.x,
            z: from.z,
            tx: u.x,
            tz: u.z,
            range: distance(from, u),
            width: 1,
            flight,
            speed: spec(this).basicSpeed ?? 55,
            aiming: shot.aiming,
            empowered: !!shot.token,
            last: shot.last,
            ammo: shot.remaining,
            max: spec(this).r.ammo,
            team: p.team,
        });
        this.pending13.push({
            at: this.t + flight,
            flying195: this.projectileMeta195(p, u, flight, null, 0, shot.token),
            run: () => {
                try {
                    this.hitSchwarz149m(p, u, shot, true, true, true);
                } finally {
                    this.releaseSchwarz149m(p, shot.token);
                }
            },
        });
        return true;
    };
    P.enemies = function (p, r, pt, blind = false) {
        const list = O.enemies.call(this, p, r, pt, blind);
        return blind ? list : list.filter(u => !this.schwarzUntargetable149m(u));
    };
    P.damage = function (p, u, ...args) {
        const alive = !!u?.alive,
            active = isBlack(u) && u.buffs?.schwarz2,
            r = O.damage.call(this, p, u, ...args);
        if (alive && isBlack(u) && !u.alive) {
            const st = state(u);
            st.life++;
            st.reserved = null;
            st.wasAlive = false;
            u.respawn = Math.ceil(u.respawn * spec(this).respawnMultiplier);
            if (active) u.skillCd[2] = this.schwarzCooldown149m(u, 2);
        }
        return r;
    };
    P.tick = function (dt = 0.05) {
        if (this.result) return O.tick.call(this, dt);
        if (this.c.heroes.schwarz)
            for (const p of this.players)
                if (isBlack(p) && p.buffs?.schwarz2 && p.buffs.schwarz2.t <= dt + 1e-8)
                    this.endSchwarz149m(p, 'expired');
        const result = O.tick.call(this, dt);
        for (const pr of this.schwarzProjectiles149m || []) {
            if (pr.done) continue;
            const { p, shot } = pr;
            if (!liveShot(p, shot)) {
                pr.done = true;
                this.releaseSchwarz149m(p, shot.token);
                continue;
            }
            const elapsed = Math.max(0, this.t - pr.updatedAt),
                step = Math.min(pr.max - pr.distance, this.projectileStep195(pr, elapsed));
            if (step <= 0) continue;
            const a = { x: pr.x, z: pr.z },
                b = { x: pr.x + pr.dx * step, z: pr.z + pr.dz * step };
            pr.updatedAt = this.t;
            const candidates = this.enemies(p, Infinity, p, true)
                .filter(
                    u =>
                        !structure(u) &&
                        !pr.hit.has(u.id) &&
                        lineDistance(u, a, b) <= pr.width / 2 + (spec(this).q.hitPadding ?? 1)
                )
                .sort(
                    (u, v) => (u.x - a.x) * pr.dx + (u.z - a.z) * pr.dz - ((v.x - a.x) * pr.dx + (v.z - a.z) * pr.dz)
                );
            for (const u of candidates) {
                pr.hit.add(u.id);
                const talent = !!shot.token && !pr.talentUsed,
                    last = shot.last && !pr.lastUsed;
                if (BrushImpact2513.resume(this, pr, () => this.hitSchwarz149m(p, u, shot, talent, last, false))) {
                    if (talent) pr.talentUsed = true;
                    if (last) pr.lastUsed = true;
                }
            }
            pr.x = b.x;
            pr.z = b.z;
            pr.distance += step;
            if (pr.distance >= pr.max - 1e-8) {
                pr.done = true;
                this.releaseSchwarz149m(p, shot.token);
            }
        }
        if (this.schwarzProjectiles149m)
            this.schwarzProjectiles149m = this.schwarzProjectiles149m.filter(p => !p.done);
        if (this.c.heroes.schwarz)
            for (const p of this.players) {
                if (isBlack(p)) {
                    const st = state(p);
                    if (p.alive && !st.wasAlive) {
                        st.readyAt = this.t;
                        st.lastProc = null;
                        st.reserved = null;
                    }
                    st.wasAlive = p.alive;
                    this.stats(p);
                } else if (spec(this).auraHeroes.includes(p.hero)) this.refreshSchwarzAura149m(p);
            }
        return result;
    };
    P.snapshot = function (team) {
        const s = O.snapshot.call(this, team);
        if (!this.c.heroes.schwarz) return s;
        for (const row of s.units) {
            const p = SnapshotIndex173.find(this, 'players', row.id);
            if (isBlack(p)) {
                const st = state(p);
                row.schwarz149m = {
                    ready: this.t >= st.readyAt && !st.reserved,
                    readyIn: Math.max(0, st.readyAt - this.t),
                    armorPen: 1 - this.schwarzPenFactor149m(p),
                    untargetable: this.schwarzUntargetable149m(p),
                    aura: aura(this, p),
                    aiming: !!p.buffs?.schwarz2,
                    ammo: p.buffs?.schwarz2?.charges || 0,
                    max: spec(this).r.ammo,
                };
            }
        }
        return s;
    };
    P.ai = function (p, dt) {
        if (!isBlack(p)) return O.ai.call(this, p, dt);
        const prior = this.schwarzAI149m;
        this.schwarzAI149m = p.id;
        try {
            return O.ai.call(this, p, dt);
        } finally {
            this.schwarzAI149m = prior;
        }
    };
    P.assignRoles38 = function () {
        const r = O.assignRoles38.call(this);
        if (!this.c.heroes.schwarz) return r;
        if (this.teamSize149h !== 1)
            for (const p of this.players.filter(p => p.bot && isBlack(p))) {
                if (p.lane !== 'bot') {
                    const swap = this.players.find(q => q !== p && q.bot && q.team === p.team && q.lane === 'bot');
                    if (swap) {
                        swap.lane = p.lane;
                        swap.homeLane38 = p.lane;
                        swap.path = null;
                        swap.routeIndex = 1;
                    }
                    p.lane = 'bot';
                    p.homeLane38 = 'bot';
                    p.path = null;
                    p.routeIndex = 1;
                }
                p.support38 = false;
                p.summons = ['flash', 'heal'];
            }
        for (const p of this.players) if (spec(this).auraHeroes.includes(p.hero)) this.stats(p);
        return r;
    };
}
