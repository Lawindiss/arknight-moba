(function installSurtrMolten171(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of ['surtrCast170', 'damage', 'tick', 'snapshot', 'clearHeroCredit170', 'ai']) O[k] = P[k];
    const EPS = 1e-8,
        is = p => p?.kind === 'hero' && p.hero === 'surtr',
        building = u => ['tower', 'base'].includes(u?.kind),
        cfg = m => m.c.heroes.surtr.molten171;
    const state = p =>
        p.surtrCombo171 ||
        (p.surtrCombo171 = { target: null, hits: 0, secondUntil: 0, secondReady: 0, castSerial: 0 });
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
    const landed = (m, p, u, hp, shield, seq) =>
        u.hp < hp - EPS ||
        (u.shield || 0) < shield - EPS ||
        m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
    const rank = (p, i) => Math.max(0, Math.min(4, (p.skillLv[i] || 1) - 1));
    P.surtrStacks171 = function (p, u) {
        const row = u?.surtrMoltenMarks171?.[p?.id];
        if (!row) return 0;
        if (!p?.alive || !u.alive || row.expires <= this.t + EPS) {
            delete u.surtrMoltenMarks171[p.id];
            return 0;
        }
        return row.stacks;
    };
    P.surtrAddMark171 = function (p, u) {
        if (!is(p) || !legal(this, p, u)) return 0;
        const v = cfg(this),
            n = Math.min(v.max, this.surtrStacks171(p, u) + 1);
        (u.surtrMoltenMarks171 || (u.surtrMoltenMarks171 = {}))[p.id] = { stacks: n, expires: this.t + v.duration };
        (this.surtrMarkedUnits171 || (this.surtrMarkedUnits171 = new Set())).add(u);
        this.emit({
            type: 'surtrMolten171',
            action: 'mark',
            hero: 'surtr',
            from: p.id,
            to: u.id,
            stacks: n,
            duration: v.duration,
            x: u.x,
            z: u.z,
        });
        return n;
    };
    P.surtrClear171 = function (p) {
        if (p?.surtrCombo171) {
            p.surtrCombo171.target = null;
            p.surtrCombo171.hits = 0;
            p.surtrCombo171.secondUntil = p.surtrCombo171.secondReady = 0;
        }
        if (p?.surtrMoltenMarks171) p.surtrMoltenMarks171 = {};
        for (const u of this.surtrMarkedUnits171 || []) if (u.surtrMoltenMarks171) delete u.surtrMoltenMarks171[p.id];
    };
    P.surtrCast170 = function (p, i, point) {
        if (i !== 0 && i !== 1) return O.surtrCast170.call(this, p, i, point);
        const v = cfg(this),
            oldSpec = this.c.heroes.surtr.mechanics170,
            sk = this.c.heroes.surtr.skills[i],
            s = state(p),
            second = i === 1 && s.secondUntil > this.t + EPS;
        if (
            !p.alive ||
            p.stun > 0 ||
            p.silence23 > 0 ||
            p.air149y?.until > this.t ||
            p.timeEnd159F?.until > this.t ||
            p.shop160?.stasis > this.t ||
            !sk ||
            !p.skillLv[i] ||
            (!second && (p.skillCd[i] > EPS || p.mp < sk.mana)) ||
            (second && this.t + EPS < s.secondReady)
        )
            return false;
        const origin = { x: p.x, z: p.z },
            aim =
                point && Number.isFinite(point.x) && Number.isFinite(point.z)
                    ? point
                    : { x: p.x + (p.face || 1) * 10, z: p.z },
            length = Math.hypot(aim.x - p.x, aim.z - p.z),
            dx = length > EPS ? (aim.x - p.x) / length : p.face || 1,
            dz = length > EPS ? (aim.z - p.z) / length : 0,
            ir = rank(p, i),
            spec = i === 0 ? oldSpec.q : v.e,
            range = this.range149k(p, spec.range),
            end = { x: p.x + dx * range, z: p.z + dz * range };
        if (!second) {
            p.mp -= sk.mana;
            p.skillCd[i] =
                ((sk.cooldowns?.[ir] ?? sk.cd * (1 - (sk.cooldownReductionPerRank ?? 0.05) * ir)) * 100) /
                (100 + Math.max(0, p.haste || 0));
        }
        if (i === 1) {
            s.secondUntil = 0;
            s.secondReady = 0;
        }
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        p.attackMoveUntil153 = 0;
        this.cancelRecall(p, '释放技能');
        if (Math.abs(dz) > 0.003) p.face = dz >= 0 ? 1 : -1;
        const stage = second ? 2 : 1;
        this.emit({
            type: 'skill',
            from: p.id,
            hero: 'surtr',
            slot: i,
            x: end.x,
            z: end.z,
            ox: origin.x,
            oz: origin.z,
            surtrStage171: stage,
            range171: range,
            width171: i === 1 ? spec.width : undefined,
        });
        s.castSerial++;
        const targets = this.units
            .filter(u => legal(this, p, u))
            .filter(u => {
                const x = u.x - origin.x,
                    z = u.z - origin.z,
                    along = x * dx + z * dz;
                if (i === 0) {
                    const d = Math.hypot(x, z);
                    return d <= range + EPS && (d < EPS || along / d >= Math.cos((spec.angle * Math.PI) / 360) - EPS);
                }
                return along >= -EPS && along <= range + EPS && Math.abs(x * dz - z * dx) <= spec.width / 2 + EPS;
            });
        let hits = 0,
            heroes = 0;
        for (const u of targets) {
            const stacks = this.surtrStacks171(p, u),
                full = stacks === v.max,
                hp = u.hp,
                shield = u.shield || 0,
                seq = this.eventSeq;
            const damage =
                i === 0
                    ? spec.base[ir] + (p.ap || 0) * (spec.ap + stacks * v.q.apPerStack + (full ? v.q.fullAP : 0))
                    : spec.base[ir] + (p.ap || 0) * spec.ap;
            this.damage(p, u, damage, true, false, i);
            if (!landed(this, p, u, hp, shield, seq)) continue;
            hits++;
            if (u.kind === 'hero') heroes++;
            if (i === 0) {
                const heal =
                    (spec.heal[ir] + (p.ap || 0) * spec.healAP) *
                    (1 + stacks * v.q.healPerStack + (full ? v.q.fullHeal : 0));
                this.heal(p, heal, p, 'ability', 0);
                if (u.surtrMoltenMarks171) delete u.surtrMoltenMarks171[p.id];
                if (stacks)
                    this.emit({
                        type: 'surtrMolten171',
                        action: 'consume',
                        hero: 'surtr',
                        from: p.id,
                        to: u.id,
                        stacks,
                        x: u.x,
                        z: u.z,
                    });
            } else {
                this.surtrAddMark171(p, u);
                if (u.alive) {
                    u.slow = Math.max(u.slow || 0, spec.slowDuration);
                    u.slowPct23 = Math.max(u.slowPct23 || 0, spec.slow);
                    this.recordHeroDebuff170?.(p, u, spec.slowDuration, spec.slow);
                }
            }
        }
        if (i === 1 && !second && hits > 0) {
            s.secondUntil = this.t + v.e.recast;
            s.secondReady = this.t + v.e.minRecast;
        }
        this.surtrEvent170(p, i === 0 ? 'qHit' : 'slash171', {
            slot: i,
            stage,
            ox: origin.x,
            oz: origin.z,
            x: end.x,
            z: end.z,
            hits,
            heroes,
            recastRemaining: Math.max(0, s.secondUntil - this.t),
        });
        return true;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...args) {
        const outer = !(this.surtrDamageDepth171 > 0),
            own = is(p),
            ordinary = !p?.legacyExtra154 && !this.itemProcDepth160,
            ctx = p?.oldBasic154,
            basic = outer && own && ordinary && ctx?.primary === u && slot === null,
            was = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0,
            seq = this.eventSeq;
        if (outer && p?.hero === 'ulpian' && ordinary && ctx?.primary === u && ctx.ulpian && slot === null)
            ctx.ulpianLow171 = p.hp < p.maxHp * (SkillKit.slot(this, p, 1).lowHealthRatio ?? 0.5);
        if (outer && own && ordinary && magic && !trueDmg && !building(u) && this.surtrRActive170(p)) {
            const stacks = this.surtrStacks171(p, u);
            if (stacks) n *= 1 + stacks * cfg(this).r.damagePerStack;
        }
        this.surtrDamageDepth171 = (this.surtrDamageDepth171 || 0) + 1;
        let out;
        try {
            out = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args);
        } finally {
            this.surtrDamageDepth171--;
        }
        if (basic && was && landed(this, p, u, hp, shield, seq) && !building(u)) {
            const s = state(p);
            if (s.target !== u.id) {
                s.target = u.id;
                s.hits = 0;
            }
            s.hits++;
            if (s.hits >= cfg(this).basicHits) {
                s.hits = 0;
                this.surtrAddMark171(p, u);
            }
        }
        if (was && !u?.alive) this.surtrClear171(u);
        return out;
    };
    P.clearHeroCredit170 = function (p, ...args) {
        const out = O.clearHeroCredit170.call(this, p, ...args);
        this.surtrClear171(p);
        return out;
    };
    P.ai = function (p, dt, ...args) {
        if (is(p) && p.alive) {
            const s = state(p),
                v = cfg(this);
            if (s.secondUntil > this.t + EPS && this.t + EPS >= s.secondReady) {
                const target = this.enemies(p, this.range149k(p, v.e.range), p, true)
                    .filter(u => legal(this, p, u))
                    .sort((a, b) => Math.hypot(a.x - p.x, a.z - p.z) - Math.hypot(b.x - p.x, b.z - p.z))[0];
                if (target && this.skill(p, 1, target)) return;
            }
        }
        return O.ai.call(this, p, dt, ...args);
    };
    P.tick = function (dt = 0.05) {
        const out = O.tick.call(this, dt);
        for (const p of this.players) {
            if (is(p)) {
                if (!p.alive) this.surtrClear171(p);
                else {
                    const s = state(p);
                    if (s.secondUntil && s.secondUntil <= this.t + EPS) s.secondUntil = s.secondReady = 0;
                    if (s.target && !this.units.find(u => u.id === s.target && u.alive)) {
                        s.target = null;
                        s.hits = 0;
                    }
                }
            }
        }
        for (const u of this.surtrMarkedUnits171 || []) {
            for (const [id, row] of Object.entries(u.surtrMoltenMarks171 || {}))
                if (
                    !u.alive ||
                    row.expires <= this.t + EPS ||
                    !this.players.some(p => p.id === id && p.alive && is(p))
                )
                    delete u.surtrMoltenMarks171[id];
            if (!Object.keys(u.surtrMoltenMarks171 || {}).length) this.surtrMarkedUnits171.delete(u);
        }
        return out;
    };
    P.snapshot = function (...args) {
        const out = O.snapshot.apply(this, args),
            lookup = SnapshotIndex173.map(this, 'units');
        for (const row of out.units) {
            const u = lookup.get(row.id);
            if (!u) continue;
            const sources = Object.entries(u.surtrMoltenMarks171 || {})
                .filter(([id, v]) => v.expires > this.t + EPS)
                .map(([from, v]) => ({ from, stacks: v.stacks, remaining: Math.max(0, v.expires - this.t) }));
            if (sources.length) row.molten171 = { sources, max: cfg(this).max };
            if (is(u)) {
                const s = state(u);
                row.surtrCombo171 = {
                    secondRemaining: u.alive ? Math.max(0, s.secondUntil - this.t) : 0,
                    secondReadyIn: Math.max(0, s.secondReady - this.t),
                    basicTarget: s.target,
                    basicHits: s.hits,
                    max: cfg(this).basicHits,
                };
            }
        }
        return out;
    };
})(Match);
