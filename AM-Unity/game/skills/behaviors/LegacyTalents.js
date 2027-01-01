(function installLegacyTalents154() {
    const P = Match.prototype,
        O = {};
    for (const k of ['stats', 'attack', 'damage', 'heal', 'tick', 'skill', 'snapshot', 'assignRoles38']) O[k] = P[k];
    const D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        hero = p => p?.kind === 'hero',
        building = u => ['tower', 'base'].includes(u?.kind),
        rank = p => Math.max(0, Math.min(5, p.passiveLv || 0));
    const fury = (m, p) => {
        const cut = SkillKit.talent(m, p).lowHealthRatio ?? 0.5;
        return cut > 0 ? Math.max(0, Math.min(1, (cut - p.hp / p.maxHp) / cut)) : 0;
    };
    const S = p =>
        p.legacy154 ||
        (p.legacy154 = {
            born: 0,
            wasAlive: !!p.alive,
            typ: null,
            first: {},
            emberUsed: false,
            emberEnd: 0,
            emberStart: 0,
            life: 0,
        });
    const real = (m, p, u, hp, shield, seq) =>
        u.hp < hp ||
        (u.shield || 0) < shield ||
        m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
    P.legacyReal154 = function (p, u, fn) {
        const hp = u.hp,
            shield = u.shield || 0,
            seq = this.eventSeq || 0;
        fn();
        return real(this, p, u, hp, shield, seq);
    };
    P.shadows154 = function (p) {
        return this.units.filter(u => u.alive && u.wisShadow154 && u.owner === p.id);
    };
    P.spawnShadow154 = function (p) {
        if (!p.alive || this.shadows154(p).length >= 2) return null;
        const q = this.nav.resolve(p.x + 3, p.z);
        return this.add({
            id: 'wisShadow154-' + ++this.seq,
            kind: 'summon',
            wisShadow154: true,
            owner: p.id,
            team: p.team,
            name: '魂灵之影',
            x: q.x,
            z: q.z,
            maxHp: (this.hexNativeAttribute208?.(p, 'maxHp') ?? p.maxHp) * 1.5,
            armor: 0,
            mr: 0,
            range: p.range,
            ad: (this.hexNativeAttribute208?.(p, 'ad') ?? p.ad) * 0.08,
            items: [],
            buffs: {},
            speed: 6,
            cd: 0,
            respawn: 0,
            noBounty149f: true,
        });
    };
    P.assignRoles38 = function () {
        const out = O.assignRoles38.call(this);
        for (const p of this.players) {
            S(p);
            this.stats(p);
            if (p.hero === 'wisdel') {
                S(p).spawned = true;
                this.spawnShadow154(p);
            }
        }
        return out;
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (!hero(p)) return out;
        const ps = this.players || [];
        if (ps.some(q => q.alive && q.team === p.team && q.hero === 'eyja'))
            p.ad *= 1 + (SkillKit.talent(this, 'eyja').attackBonus ?? 0.1);
        if (p.hero === 'saria' && p.alive && this.t - S(p).born >= (SkillKit.talent(this, p).delay ?? 60) - 1e-8) {
            const t = SkillKit.talent(this, p);
            p.ad *= 1 + (t.attackBonus ?? 0.2);
            p.armor *= 1 + (t.armorBonus ?? 0.2);
        }
        if (
            ps.some(q => q.alive && q.team === p.team && q.hero === 'hsguma') &&
            (
                SkillKit.talent(this, 'hsguma', 1).allyIds ?? [
                    'ulpian',
                    'saria',
                    'hsguma',
                    'surtr',
                    'zuole',
                    'mlynar',
                    'bagpipe',
                    'chen',
                    'mudrock',
                ]
            ).includes(p.hero)
        )
            p.armor *= 1 + (SkillKit.talent(this, 'hsguma', 1).armorBonus ?? 0.06);
        if (p.hero === 'ascln') {
            p.as *= 1 + (SkillKit.talent(this, p, 1).attackSpeedRatio ?? 0.15);
            if (p.buffs.asclnRush?.t > 0) p.speed *= 1 + (SkillKit.slot(this, p, 0).moveBonus ?? 0.25);
        }
        if (p.hero === 'zuole') {
            const low = fury(this, p);
            if (low) p.as *= 1 + (SkillKit.talent(this, p).attackSpeedRatio ?? 0.3) * low;
        }
        if (p.logosShredUntil154 > this.t) p.mr = Math.max(0, p.mr - 10);
        if (p.hero === 'ascln' || p.hero === 'zuole') p.atkCd = 1 / Math.max(0.25, p.as);
        return out;
    };
    P.heal = function (p, n, source = p, kind = 'ability', ...rest) {
        if (hero(p) && p.hero === 'zuole' && source !== p && kind !== 'fountain')
            n *= SkillKit.talent(this, p).allyHealRatio ?? 0.5;
        const amount = O.heal.call(this, p, n, source, kind, ...rest);
        if (amount > 0 && source?.alive && source.hero === 'saria' && source !== p && p.team === source.team)
            this.sariaReduce1511(source);
        return amount;
    };
    // v154 E owns its one heal and Q consumption; this context adds only the innate CD roll.
    P.attack = function (p, u, ...args) {
        if (p?.hero !== 'zuole' || !p.alive || !p.zuoleEActive154) return O.attack.call(this, p, u, ...args);
        const before = p.oldBasic154;
        p.oldBasic154 = { primary: u, rewarded: false, alreadyHealed: true, zuoleQ: !!p.buffs?.zuole0 };
        try {
            return O.attack.call(this, p, u, ...args);
        } finally {
            p.oldBasic154 = before;
        }
    };
    P.skill = function (p, i, point) {
        const own = hero(p),
            seq = this.eventSeq || 0;
        const out = O.skill.call(this, p, i, point);
        if (
            out &&
            own &&
            p.hero === 'eyja' &&
            this.events.some(e => e.id > seq && e.type === 'skill' && e.from === p.id)
        ) {
            const innate = SkillKit.talent(this, p),
                pct = (innate.cooldownRefundMin ?? 0.05) + Math.random() * (innate.cooldownRefundSpread ?? 0.1);
            for (let j = 0; j < 3; j++) p.skillCd[j] *= 1 - pct;
        }
        if (out && own && p.hero === 'wisdel' && i === 2 && p.buffs.wisdel2) this.spawnShadow154(p);
        return out;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, fixed = false, ...rest) {
        if (!p?.alive) return O.damage.call(this, p, u, n, magic, trueDmg, slot, fixed, ...rest);
        if (!u?.alive || u.team === p.team || !(n > 0)) return;
        const own = hero(p),
            victim = hero(u),
            s = own ? S(p) : null,
            ctx = p.oldBasic154,
            basic = !!ctx && !p.legacyExtra154,
            ordinary = !p.legacyExtra154 && !fixed && (slot === null || slot < 3),
            hp = u.hp,
            shield = u.shield || 0,
            seq = this.eventSeq || 0;
        if (victim && !trueDmg && !this.legacyForceDeath154) {
            if (
                p.kind !== 'tower' &&
                u.hero === 'ascln' &&
                ordinary &&
                !this.extra23 &&
                !this.itemProcDepth160 &&
                !(this.periodicHit?.source === p && this.periodicHit.target === u) &&
                this.t >= (u.asclnDodgeAt ?? 0)
            ) {
                const innate = SkillKit.talent(this, u, 1),
                    r = SkillKit.slot(this, u, 2),
                    active = u.buffs?.ascln2?.t > 0;
                if (
                    Math.random() <
                    (active
                        ? (r.dodgeChance ?? 0.2) + (r.dodgeChancePerRank ?? 0.025) * (u.skillLv[2] - 1)
                        : (innate.dodgeChance ?? 0.1))
                ) {
                    u.asclnDodgeAt = this.t + (innate.dodgeInterval ?? 1.5);
                    if (active) this.heal(u, u.maxHp * (r.dodgeHealMaxHealthRatio ?? 0.04), u, 'ability', 2);
                    this.emit({ type: 'legacyDodge154', from: u.id, to: u.id, x: u.x, z: u.z });
                    return;
                }
            }
            if (u.hero === 'hsguma') n *= 1 - (SkillKit.talent(this, u).damageReduction ?? 0.28);
            if (u.hero === 'zuole' && hp < u.maxHp * (SkillKit.talent(this, u).lowHealthRatio ?? 0.5))
                n *= 1 - (SkillKit.talent(this, u).damageReduction ?? 0.15);
            if (u.hero === 'wisdel' && this.shadows154(u).some(v => D(v, u) <= 7)) n *= 0.7;
        }
        let typNext = null,
            typFirst = false,
            typCast = null;
        if (own && ordinary && !building(u)) {
            if (p.hero === 'wisdel' && basic && u === ctx.primary)
                n *= SkillKit.talent(this, p).primaryMultiplier ?? 1.15;
            if (p.hero === 'typhon' && !this.itemProcDepth160 && !magic && !trueDmg) {
                const main = basic && ctx.primary === u,
                    extra = this.typhonArrow;
                const packet = extra?.p === p && extra.u === u && extra.slot === slot;
                if (main || packet) {
                    // R can sustain several chains. An ordinary attack can only continue its own target.
                    const prior = s.typByUnit?.get(u) ?? (!extra?.splash && s.typ?.id === u.id ? s.typ : null);
                    const fang = SkillKit.talent(this, p),
                        stacks = prior && this.t - prior.at < (fang.duration ?? 6) - 1e-7 ? prior.n : 0;
                    if (main || slot === 2)
                        typNext = { id: u.id, n: Math.min(fang.maxStacks ?? 5, stacks + 1), at: this.t };
                    const a =
                        Math.max(0, this.equipmentResist160(p, u, false)) *
                        (p.items?.includes('relic_photo') ? 0.85 : 1);
                    n *= (100 + a) / (100 + a * (1 - (fang.armorPenPerStack ?? 0.07) * (typNext?.n ?? stacks)));
                    typCast = main ? ctx.doubleBow?.cast : extra.cast;
                    typFirst = this.typhonOpener(p, u, typCast);
                    if (typFirst) n *= SkillKit.talent(this, p, 1).openingMultiplier ?? 1.25;
                }
            }
            /* Surtr170 penetration uses equipmentResist160 after item penetration. */
            if (p.hero === 'logos' && !this.logosInstalled195 && magic && !trueDmg) n *= 1.08;
        }
        const out = O.damage.call(this, p, u, n, magic, trueDmg, slot, fixed, ...rest),
            landed = real(this, p, u, hp, shield, seq);
        if (victim && hp > 0 && !u.alive) {
            const us = S(u);
            us.born = this.t;
            us.wasAlive = false;
            us.typ = null;
            us.typByUnit = null;
            us.first = {};
            us.emberEnd = 0;
            for (const sh of this.shadows154(u)) sh.alive = false;
        }
        if (!landed) return out;
        /* Surtr170 kills refresh Q during Twilight and never extend Embers. */
        if (!own || !ordinary || building(u)) return out;
        if (typNext) {
            if (slot === 2 && u.alive) (s.typByUnit ??= new WeakMap()).set(u, typNext);
            else s.typByUnit?.delete(u);
            // The snapshot has one indicator. Splash can stack, but cannot take it from the aimed unit.
            if (!this.typhonArrow?.splash) s.typ = u.alive ? typNext : null;
        }
        if (typCast) {
            this.typhonSilt(p, u, typCast, typFirst);
            if (ctx?.doubleBow?.last && u === ctx.primary && u.alive)
                this.control23(u, 'stun', SkillKit.slot(this, p, 1).finalStun ?? 0.6, p);
        }
        if (basic && u === ctx.primary && !ctx.rewarded) {
            ctx.rewarded = true;
            if (p.hero === 'ulpian' && ctx.ulpian)
                this.heal(
                    p,
                    p.maxHp *
                        (SkillKit.slot(this, p, 1).healMaxHealthRatio ?? 0.1) *
                        (ctx.ulpianLow171 ? (SkillKit.slot(this, p, 1).lowHealthHealMultiplier ?? 1.2) : 1),
                    p,
                    'ability',
                    1
                );
            if (p.hero === 'zuole') {
                const t = SkillKit.talent(this, p),
                    low = p.hp < p.maxHp * (t.lowHealthRatio ?? 0.5);
                if (!ctx.alreadyHealed)
                    this.heal(
                        p,
                        ctx.zuoleQ
                            ? (p.maxHp - p.hp) * (SkillKit.slot(this, p, 0).missingHealthRatio ?? 0.08)
                            : p.ad * (t.attackHealRatio ?? 0.12),
                        p,
                        'ability',
                        ctx.zuoleQ ? 0 : null
                    );
                this.zuoleRefund154(p, low);
            }
            if (p.items?.includes('relic_blood') && this.t - (p.relicAt13 ?? -99) >= 0.8) {
                p.relicAt13 = this.t;
                p.skillCd[0] = Math.max(0, p.skillCd[0] - 0.35);
                p.skillCd[1] = Math.max(0, p.skillCd[1] - 0.35);
            }
        }
        if (p.hero === 'ascln' && basic && u.kind === 'hero' && u.alive) {
            u.ascDot154 = u.ascDot154 || {};
            const poison = SkillKit.talent(this, p),
                interval = Math.max(0.01, poison.interval ?? 1),
                v = u.ascDot154[p.id] || (u.ascDot154[p.id] = { n: 0, next: this.t + interval });
            v.interval = interval;
            v.slowRatio = poison.slowRatio ?? 0.06;
            v.n = Math.min(poison.maxStacks ?? 3, v.n + 1);
            v.until = this.t + (poison.duration ?? 6);
            applyAsclnPoisonSlow(u, v, this.t);
            p.brushRevealedUntil = this.t + (poison.revealDuration ?? 1.5);
        }
        if (p.hero === 'wisdel' && basic && u === ctx.primary && !ctx.ewSkipAftershock195) {
            const gift = SkillKit.talent(this, p),
                at = { x: u.x, z: u.z },
                token = S(p).life;
            this.pending13.push({
                at: this.t + (gift.aftershockDelay ?? 0.2),
                run: () => {
                    if (!p.alive || S(p).life !== token) return;
                    const ewReservePrior195 = this.ewNoReserve195;
                    if (ctx.ewVolley195?.mode === 'R') this.ewNoReserve195 = p.id;
                    const prev = p.legacyExtra154;
                    p.legacyExtra154 = true;
                    try {
                        let landed = false;
                        for (const q of this.enemies(p, gift.radius ?? 2.4, at, true)) {
                            const did = this.legacyReal154(p, q, () =>
                                this.damage(p, q, p.ad * (gift.aftershockAdRatio ?? 0.5), false, false, 3)
                            );
                            if (did && ctx.ewVolley195)
                                this.ewEmit195(p, 'goodgiftHit', {
                                    mode: ctx.ewVolley195.mode,
                                    volleyId: ctx.ewVolley195.id,
                                    shotId: ctx.ewVolley195.shotId,
                                    target: q.id,
                                    x: q.x,
                                    z: q.z,
                                    impactX: at.x,
                                    impactZ: at.z,
                                });
                            landed = did || landed;
                        }
                        if (landed && Math.random() < (gift.detonateChance ?? 0.15)) {
                            for (const q of this.enemies(p, gift.radius ?? 2.4, at, true)) {
                                if (
                                    this.legacyReal154(p, q, () =>
                                        this.damage(p, q, p.ad * (gift.detonateAdRatio ?? 1.5), false, false, 3)
                                    ) &&
                                    q.alive
                                )
                                    this.control23(q, 'stun', gift.stun ?? 1, p);
                            }
                            this.emit({ type: 'legacyAftershock154', from: p.id, hero: p.hero, x: at.x, z: at.z });
                        }
                    } finally {
                        p.legacyExtra154 = prev;
                        this.ewNoReserve195 = ewReservePrior195;
                    }
                },
            });
            for (const shadow of this.shadows154(p)) {
                shadow.anim = 'attack';
                shadow.animUntil = this.t + Math.max(0.5, p.atkCd);
                if (u.alive) this.extraLegacy154(p, () => this.damage(p, u, p.ad * 0.08, true, false, 3));
            }
        }
        if (p.hero === 'logos' && !this.logosInstalled195) {
            if (u.kind === 'hero' && u.alive) {
                u.logosShredUntil154 = this.t + 5;
                this.stats(u);
            }
            if (Math.random() < 0.6) {
                const pool = this.enemies(p, p.range, p, true).filter(q => !building(q));
                if (pool.length) {
                    const q = pool[Math.floor(Math.random() * pool.length)],
                        debuff = q.slow > 0 || q.stun > 0 || q.root23 > 0 || q.charm23 || q.buffs?.mark || q.ascDot154;
                    this.extraLegacy154(p, () => {
                        this.damage(p, q, this.artsPower160(p) * 0.6, true, false, 3);
                        if (debuff && q.alive) this.damage(p, q, this.artsPower160(p) * 0.6, false, true, 3);
                    });
                    if (q.alive) q.slow = Math.max(q.slow || 0, 0.8);
                }
            }
        }
        return out;
    };
    P.extraLegacy154 = function (p, fn) {
        const prior = p.legacyExtra154;
        p.legacyExtra154 = true;
        try {
            return fn();
        } finally {
            p.legacyExtra154 = prior;
        }
    };
    P.tick = function (dt = 0.05) {
        for (const p of this.players) {
            const s = S(p);
            if (p.alive && !s.wasAlive) {
                s.born = this.t;
                s.life++;
                s.emberUsed = false;
                s.emberEnd = 0;
                s.first = {};
                s.typ = null;
                s.typByUnit = null;
                if (p.hero === 'wisdel') this.spawnShadow154(p);
            }
            if (p.hero === 'wisdel' && p.alive && !s.spawned) {
                s.spawned = true;
                this.spawnShadow154(p);
            }
            s.wasAlive = p.alive;
        }
        const before = this.t,
            result = O.tick.call(this, dt),
            elapsed = this.t - before;
        if (!(elapsed > 0)) return result;
        for (const p of this.players) {
            const s = S(p);
            if (!p.alive) {
                s.wasAlive = false;
                continue;
            }
            /* Surtr170 owns its fixed five-second death clock. */
            if (p.hero === 'typhon' && s.typ && this.t - s.typ.at >= (SkillKit.talent(this, p).duration ?? 6) - 1e-7)
                s.typ = null;
            if (p.hero === 'zuole') {
                const low = fury(this, p);
                if (low)
                    for (let i = 0; i < 3; i++)
                        p.skillCd[i] = Math.max(
                            0,
                            p.skillCd[i] -
                                elapsed *
                                    (1 /
                                        Math.max(
                                            0.0001,
                                            1 - (SkillKit.talent(this, p).cooldownReduction ?? 0.25) * low
                                        ) -
                                        1)
                        );
            }
            this.stats(p);
        }
        for (const u of this.units) {
            if (!u.alive) continue;
            if (u.wisShadow154 && !u.ewShadow195) {
                const p = this.players.find(p => p.id === u.owner);
                if (!p?.alive) {
                    u.alive = false;
                    continue;
                }
                const d = D(p, u);
                if (d > 4) this.move(u, p.x, p.z, elapsed, 6);
                if (this.t > (u.animUntil || 0)) u.anim = 'idle';
            }
            for (const [id, v] of Object.entries(u.ascDot154 || {})) {
                const p = this.players.find(p => p.id === id);
                if (!p?.alive || !u.alive) {
                    delete u.ascDot154[id];
                    continue;
                }
                while (u.alive && v.next <= this.t + 1e-7 && v.next <= v.until + 1e-7) {
                    v.next += v.interval ?? 1;
                    this.extraLegacy154(p, () =>
                        this.damage(p, u, p.ad * (SkillKit.talent(this, p).attackRatio ?? 0.1) * v.n, true, false, 3)
                    );
                }
                if (v.until <= this.t + 1e-7) delete u.ascDot154[id];
                else if (v.waiting && u.alive) applyAsclnPoisonSlow(u, v, this.t);
            }
        }
        this.units = this.units.filter(u => !u.wisShadow154 || u.alive);
        return result;
    };
    P.snapshot = function (team) {
        const s = O.snapshot.call(this, team);
        for (const row of s.units) {
            const u = SnapshotIndex173.find(this, 'units', row.id);
            if (u?.wisShadow154) {
                row.wisShadow154 = true;
                row.owner = u.owner;
            }
            if (hero(u)) {
                const z = S(u);
                row.legacy154 = {
                    survive: Math.max(0, this.t - z.born),
                    calcium: u.hero === 'saria' && this.t - z.born >= (SkillKit.talent(this, u).delay ?? 60),
                    typ: z.typ,
                    ember: Math.max(0, z.emberEnd - this.t),
                };
            }
        }
        return s;
    };
})();
