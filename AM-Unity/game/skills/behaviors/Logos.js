(function installLogos195(Match, systems) {
    const P = Match.prototype;
    if (P.logosInstalled195) return;
    Object.defineProperty(P, 'logosInstalled195', { value: true });
    const O = {};
    for (const k of [
        'stats',
        'skill',
        'attack',
        'intent',
        'tick',
        'snapshot',
        'equipmentResist160',
        'damage',
        'summon',
        'ai',
    ])
        O[k] = P[k];
    const EPS = 1e-7,
        is = p => p?.kind === 'hero' && p.hero === 'logos',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv[i] || 1) - 1));
    const S = p =>
        p.logos195State ||
        (p.logos195State = {
            life: 1,
            wasAlive: p.alive !== false,
            progress: 0,
            credits: 0,
            manaCarry: 0,
            evolved: [false, false, false],
            nextQEnhanced: false,
            nextEEnhanced: false,
            q: null,
            e: null,
            r: null,
            sequence: 0,
            paid: 0,
        });
    const blocked = (m, p) =>
        !p?.alive ||
        p.stun > 0 ||
        p.silence23 > 0 ||
        p.suppress23 > 0 ||
        p.air149y?.until > m.t ||
        p.timeEnd159F?.until > m.t ||
        p.shop160?.stasis > m.t;
    const cool = (p, n) => (n * 100) / (100 + Math.max(0, p.haste || 0));
    function event(m, p, action, extra = {}) {
        m.emit({
            type: 'logos195' + action,
            hero: 'logos',
            from: p.id,
            owner: p.id,
            team: p.team,
            life: S(p).life,
            x: p.x,
            z: p.z,
            ...extra,
        });
    }
    function legal(m, p, u, range, heroOnly = false) {
        return !!(
            u &&
            u.alive &&
            u.team !== p.team &&
            (!heroOnly || u.kind === 'hero') &&
            !['tower', 'base', 'construct', 'support1512'].includes(u.kind) &&
            !u.chess23 &&
            !m.schwarzUntargetable149m?.(u) &&
            !(u.timeEnd159F?.until > m.t) &&
            !(u.shop160?.stasis > m.t) &&
            m.visible(p.team, u) &&
            D(p, u) <= range + EPS
        );
    }
    function inField(f, q) {
        const d = D(f, q);
        if (d > f.rad + EPS) return false;
        if (d < EPS) return true;
        const a = Math.atan2(q.z - f.z, q.x - f.x),
            delta = Math.atan2(Math.sin(a - f.dir), Math.cos(a - f.dir));
        return Math.abs(delta) <= (f.arc * Math.PI) / 360 + EPS;
    }
    function field(m, p) {
        const spec = m.c.heroes.logos.mechanics195;
        const r = S(p).r;
        return r && p.alive
            ? {
                  owner: p.id,
                  team: p.team,
                  x: p.x,
                  z: p.z,
                  dir: r.dir,
                  rad: spec.r.range,
                  arc: spec.r.angleDegrees,
                  expires: r.end,
                  life: S(p).life,
              }
            : null;
    }
    function slow(m, p, u, n, t) {
        if (!u?.alive) return;
        m.control23(u, 'slow', t, p);
        u.slowPct23 = Math.max(u.slowPct23 || 0, n);
        m.recordHeroDebuff170?.(p, u, t, n);
    }
    function recordMana(m, p, n) {
        const spec = m.c.heroes.logos.mechanics195;
        const s = S(p);
        s.paid += n;
        if (s.evolved.filter(Boolean).length >= spec.passive.maximumEvolutions) return true;
        s.manaCarry += n;
        while (spec.passive.manaStep > 0 && s.manaCarry + EPS >= spec.passive.manaStep) {
            s.manaCarry -= spec.passive.manaStep;
            s.progress += spec.passive.layersPerStep;
        }
        while (spec.passive.layersPerEvolution > 0 && s.progress >= spec.passive.layersPerEvolution) {
            s.progress -= spec.passive.layersPerEvolution;
            s.credits++;
        }
        const missing = Math.max(
            0,
            Math.min(s.evolved.length, spec.passive.maximumEvolutions) - s.evolved.filter(Boolean).length
        );
        s.credits = Math.min(s.credits, missing);
        if (s.credits === missing) {
            s.progress = 0;
            s.manaCarry = 0;
        }
        return true;
    }
    function spend(m, p, n) {
        if (p.mp + EPS < n) return false;
        p.mp = Math.max(0, p.mp - n);
        return recordMana(m, p, n);
    }
    function canEvolve(m, p, i) {
        return (
            Number.isInteger(i) &&
            i >= 0 &&
            i < 3 &&
            p.alive &&
            p.skillLv[i] > 0 &&
            S(p).evolved.filter(Boolean).length < m.c.heroes.logos.mechanics195.passive.maximumEvolutions &&
            S(p).credits > 0 &&
            !S(p).evolved[i] &&
            !systems.canLearn(p.level, p.skillLv, p.points, i, p.passiveLv || 0)
        );
    }
    function end(m, p, i, reason, refund = false) {
        const spec = m.c.heroes.logos.mechanics195;
        const s = S(p),
            key = ['q', 'e', 'r'][i],
            b = s[key];
        if (!b) return;
        s[key] = null;
        if (i === 0) p.skillCd[0] = cool(p, spec.q.cd[rank(p, 0)]);
        if (i === 1 && refund) p.skillCd[1] = Math.max(0, p.skillCd[1] - Math.max(0, b.end - m.t));
        if (i === 2) m.clearLogosProjectiles195(p, fieldFrom(m, p, b), reason);
        event(m, p, key + 'End', { reason, refunded: refund ? Math.max(0, b.end - m.t) : 0, serial: b.serial });
        m.stats(p);
    }
    function fieldFrom(m, p, r) {
        const spec = m.c.heroes.logos.mechanics195;
        return { owner: p.id, team: p.team, x: p.x, z: p.z, dir: r.dir, rad: spec.r.range, arc: spec.r.angleDegrees };
    }
    function death(m, p) {
        const s = S(p);
        if (!s.wasAlive) return;
        s.wasAlive = false;
        for (let i = 0; i < 3; i++) end(m, p, i, 'death');
        s.life++;
        s.nextQEnhanced = s.nextEEnhanced = false;
    }
    function gate(m, p, i) {
        const spec = m.c.heroes.logos.mechanics195;
        const s = S(p),
            key = ['q', 'e', 'r'][i];
        if (blocked(m, p)) return 'blocked';
        if (!p.skillLv[i]) return 'unlearned';
        if (s[key]) return null;
        if ((i === 1 && s.r) || (i === 2 && s.e)) return 'mutual-exclusion';
        if (p.skillCd[i] > EPS) return 'cooldown';
        const mana = i === 0 ? spec.q.manaPerSecond : spec[key].mana;
        if (p.mp + EPS < mana) return 'mana';
        return null;
    }
    function serialize(m, p) {
        const s = S(p),
            x = {
                version: 195,
                life: s.life,
                progress: s.progress,
                credits: s.credits,
                evolved: s.evolved.slice(),
                canEvolve: [0, 1, 2].map(i => canEvolve(m, p, i)),
                nextQEnhanced: s.nextQEnhanced,
                nextEEnhanced: s.nextEEnhanced,
                skillCd: p.skillCd.slice(),
                gates: [0, 1, 2].map(i => ({
                    canCast: gate(m, p, i) === null,
                    canCancel: !!s[['q', 'e', 'r'][i]] && !blocked(m, p),
                    reason: gate(m, p, i),
                })),
            };
        for (const [k, n] of [
            ['q', 'Q'],
            ['e', 'E'],
            ['r', 'R'],
        ]) {
            x[n + 'active'] = !!s[k];
            x[n + 'remaining'] = s[k] ? (s[k].toggle ? 1 : Math.max(0, s[k].end - m.t)) : 0;
        }
        x.Qtoggle = !!s.q?.toggle;
        x.ETarget = s.e?.target || null;
        x.field = field(m, p);
        return x;
    }
    P.logosState195 = function (p) {
        return S(p);
    };
    P.logosSnapshot195 = function (p) {
        return serialize(this, p);
    };
    P.logosSpend195 = function (p, n) {
        return spend(this, p, n);
    };
    P.logosAttackBlocked195 = function (p) {
        return is(p) && !!(S(p).q || S(p).r);
    };
    P.logosInField195 = inField;
    P.stats = function (p) {
        const spec = this.c.heroes.logos.mechanics195;
        const out = O.stats.call(this, p);
        if (is(p)) {
            const s = S(p);
            if (s.evolved.filter(Boolean).length >= spec.passive.maximumEvolutions)
                p.ap *= 1 + spec.passive.completeAPBonus;
            if (s.e) {
                p.speed *= spec.e.selfMoveMultiplier;
                if (s.evolved[1]) p.mr *= 1 + spec.e.evolvedMRBonus[rank(p, 1)];
            }
        }
        return out;
    };
    P.equipmentResist160 = function (p, u, magic) {
        const spec = this.c.heroes.logos.mechanics195;
        if (!magic || ['tower', 'base'].includes(u?.kind)) return O.equipmentResist160.call(this, p, u, magic);
        let shred = 0;
        for (const a of Object.values(u?.logosDecay195 || {}))
            if (a.end > this.t) shred = Math.max(shred, a.shred || 0);
        const original = u.mr;
        let n;
        u.mr = Math.max(0, (original || 0) - shred);
        try {
            n = O.equipmentResist160.call(this, p, u, magic);
        } finally {
            u.mr = original;
        }
        if (is(p)) {
            const idx = Math.max(0, Math.min(4, (p.passiveLv || 1) - 1)),
                pct = Math.min(
                    spec.passive.penetrationCap,
                    spec.passive.penetrationByPassiveRank[idx] +
                        Math.max(0, p.maxMp || 0) * spec.passive.penetrationPerMaxMana
                );
            n *= 1 - pct;
        }
        return Math.max(0, n);
    };
    P.attack = function (p, ...a) {
        if (this.logosAttackBlocked195(p)) return false;
        return O.attack.call(this, p, ...a);
    };
    P.intent = function (id, c, ...a) {
        const p = this.players.find(p => p.id === id);
        if (c?.type === 'evolveLogos195') {
            if (!is(p) || p.bot || this.result || !canEvolve(this, p, c.i)) return false;
            const s = S(p);
            s.credits--;
            s.evolved[c.i] = true;
            this.stats(p);
            event(this, p, 'evolve', { slot: c.i, evolved: s.evolved.slice() });
            return true;
        }
        if (!is(p)) return O.intent.call(this, id, c, ...a);
        const before = p.mp,
            paid = S(p).paid,
            out = O.intent.call(this, id, c, ...a),
            other = Math.max(0, before - p.mp - (S(p).paid - paid));
        if (other > EPS) recordMana(this, p, other);
        return out;
    };
    P.summon = function (p, ...a) {
        if (!is(p)) return O.summon.call(this, p, ...a);
        const before = p.mp,
            paid = S(p).paid,
            out = O.summon.call(this, p, ...a),
            other = Math.max(0, before - p.mp - (S(p).paid - paid));
        if (other > EPS) recordMana(this, p, other);
        return out;
    };
    P.ai = function (p, ...a) {
        if (!is(p)) return O.ai.call(this, p, ...a);
        const before = this.logosAI195;
        this.logosAI195 = p.id;
        try {
            return O.ai.call(this, p, ...a);
        } finally {
            this.logosAI195 = before;
        }
    };
    P.skill = function (p, i, point, ...a) {
        const spec = this.c.heroes.logos.mechanics195;
        if (!is(p)) return O.skill.call(this, p, i, point, ...a);
        if (!Number.isInteger(i) || i < 0 || i > 2 || gate(this, p, i) !== null) return false;
        const s = S(p),
            key = ['q', 'e', 'r'][i];
        if (s[key]) {
            if (this.logosAI195 === p.id) return false;
            end(this, p, i, 'manual');
            return true;
        }
        let target = null;
        if (i === 1) {
            target = this.players
                .filter(u => legal(this, p, u, spec.e.range, true))
                .sort(
                    (a, b) =>
                        D(a, point && Number.isFinite(point.x) && Number.isFinite(point.z) ? point : p) -
                            D(b, point && Number.isFinite(point.x) && Number.isFinite(point.z) ? point : p) ||
                        String(a.id).localeCompare(String(b.id))
                )[0];
            if (!target) return false;
        }
        const mana = i === 0 ? spec.q.manaPerSecond : spec[key].mana;
        if (!spend(this, p, mana)) return false;
        this.cancelRecall(p, '技能中断');
        const serial = ++s.sequence,
            b = {
                serial,
                start: this.t,
                end: this.t + spec[key].duration,
                next:
                    this.t +
                    (i === 0
                        ? 1 / (s.nextQEnhanced ? spec.q.enhancedBoltsPerSecond : spec.q.boltsPerSecond)
                        : spec[key].interval),
                enhanced: i === 0 ? s.nextQEnhanced : i === 1 ? s.nextEEnhanced : false,
                evolved: s.evolved[i],
            };
        if (i === 0) {
            b.toggle = spec.q.toggle;
            if (b.toggle) b.end = null;
            b.rate = b.enhanced ? spec.q.enhancedBoltsPerSecond : spec.q.boltsPerSecond;
            b.nextMana = this.t + 1;
            b.used = [];
            s.nextQEnhanced = false;
            s.nextEEnhanced = true;
            p.skillCd[0] = 0;
        }
        if (i === 1) {
            b.target = target.id;
            s.nextEEnhanced = false;
            s.nextQEnhanced = true;
            p.skillCd[1] = cool(p, spec.e.cd[rank(p, 1)]);
        }
        if (i === 2) {
            const good = point && Number.isFinite(point.x) && Number.isFinite(point.z) && D(p, point) > EPS;
            b.dir = good ? Math.atan2(point.z - p.z, point.x - p.x) : p.face >= 0 ? Math.PI / 2 : -Math.PI / 2;
            p.skillCd[2] = cool(p, spec.r.cd[rank(p, 2)]);
        }
        s[key] = b;
        if (i !== 1) {
            p.anim = 'skill';
            p.animUntil = this.t + (i === 0 ? 1 : spec[key].duration);
            if (p.attack188) {
                p.attack188.phase = 'cancelled';
                p.attack188 = null;
            }
            p.attackMoveUntil153 = 0;
        }
        this.stats(p);
        event(this, p, key + 'Cast', {
            slot: i,
            serial,
            target: target?.id,
            tx: target?.x ?? point?.x ?? p.x,
            tz: target?.z ?? point?.z ?? p.z,
            duration: b.toggle ? null : spec[key].duration,
            toggle: !!b.toggle,
            enhanced: b.enhanced,
            evolved: b.evolved,
            rad: i === 2 ? spec.r.range : undefined,
            arc: i === 2 ? spec.r.angleDegrees : undefined,
            dir: b.dir,
        });
        return true;
    };
    function landed(m, u, hp, shield, seq, p) {
        return (
            u.hp < hp ||
            (u.shield || 0) < shield ||
            m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0)
        );
    }
    P.logosHit195 = function (p, u, n, i, extra = {}) {
        const spec = this.c.heroes.logos.mechanics195;
        if (!legal(this, p, u, Infinity)) return false;
        const hp = u.hp,
            shield = u.shield || 0,
            seq = this.eventSeq || 0,
            old = this.logosHitContext195;
        this.logosHitContext195 = { p, i, extra };
        try {
            this[i === 1 || i === 2 ? 'damageOverTime' : 'damage'](p, u, n, true, false, i, false, i);
        } finally {
            this.logosHitContext195 = old;
        }
        const ok = landed(this, u, hp, shield, seq, p);
        if (ok) {
            if (i === 0 && extra.enhanced) slow(this, p, u, spec.q.enhancedSlow, spec.q.slowDuration);
            if (i === 1 && S(p).evolved[1]) slow(this, p, u, spec.e.evolvedSlow, spec.e.slowDuration);
            event(this, p, ['qHit', 'eTick', 'rTick'][i], {
                slot: i,
                target: u.id,
                to: u.id,
                tx: u.x,
                tz: u.z,
                n: Math.max(0, hp - u.hp),
                enhanced: !!extra.enhanced,
            });
        }
        return ok;
    };
    P.logosDecayHit195 = function (p, u) {
        const spec = this.c.heroes.logos.mechanics195;
        if (!S(p).evolved[0] || !u.alive || this.logosDecayDepth195) return;
        u.logosDecay195 ||= {};
        let a = u.logosDecay195[p.id];
        if (!a || a.end <= this.t)
            a = u.logosDecay195[p.id] = { stacks: 0, end: 0, shred: 0, burstAt: a?.burstAt ?? -Infinity };
        const ir = rank(p, 0);
        a.stacks = Math.min(spec.decay.maximumStacks, a.stacks + 1);
        a.end = this.t + spec.decay.duration;
        a.shred = a.stacks * spec.decay.mrPerStack[ir];
        event(this, p, 'decay', { target: u.id, to: u.id, tx: u.x, tz: u.z, stacks: a.stacks, shred: a.shred });
        if (a.stacks < spec.decay.maximumStacks || this.t - a.burstAt < spec.decay.targetCooldown - EPS) return;
        a.burstAt = this.t;
        a.stacks = 0;
        a.shred = 0;
        a.end = this.t;
        const monster = ['camp', 'crab'].includes(u.kind),
            wanted = u.maxHp * spec.decay.burstMaxHPRatio[ir],
            n = monster
                ? Math.min(wanted, spec.decay.monsterCapBase[ir] + (p.ap || 0) * spec.decay.monsterCapAP)
                : wanted;
        this.logosDecayDepth195 = (this.logosDecayDepth195 || 0) + 1;
        try {
            this.damage(p, u, n, monster, !monster, 3, true, 3);
        } finally {
            this.logosDecayDepth195--;
        }
        event(this, p, 'decay', { target: u.id, to: u.id, tx: u.x, tz: u.z, stacks: 0, burst: true, n });
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...a) {
        const spec = this.c.heroes.logos.mechanics195;
        const alive = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0,
            seq = this.eventSeq || 0;
        const participation =
            alive && u?.kind === 'hero'
                ? this.players
                      .filter(
                          x =>
                              is(x) &&
                              x.alive &&
                              S(x).e?.target === u.id &&
                              (p === x ||
                                  this.t - (u.damageBy?.[x.id] ?? -999) < SkillKit.slot(this, 'logos', 1).assistWindow)
                      )
                      .map(x => x.id)
                : [];
        const out = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...a),
            hit = alive && p && landed(this, u, hp, shield, seq, p);
        if (
            hit &&
            is(p) &&
            !this.logosDecayDepth195 &&
            !this.logosHitContext195?.extra?.drain &&
            Number.isInteger(slot) &&
            slot >= 0 &&
            slot < 3
        ) {
            this.logosDecayHit195(p, u);
            if (u.alive && slot === 0 && u.kind === 'minion' && u.hp < u.maxHp * spec.q.minionExecuteRatio) {
                this.logosDecayDepth195 = (this.logosDecayDepth195 || 0) + 1;
                try {
                    O.damage.call(this, p, u, u.hp + Math.max(0, u.shield || 0) + 1, false, true, 3, true, 3);
                } finally {
                    this.logosDecayDepth195--;
                }
            }
            if (
                u.alive &&
                slot === 2 &&
                S(p).evolved[2] &&
                u.kind === 'hero' &&
                u.hp < u.maxHp * spec.r.evolvedExecuteRatio
            ) {
                this.logosDecayDepth195 = (this.logosDecayDepth195 || 0) + 1;
                try {
                    O.damage.call(this, p, u, u.hp + Math.max(0, u.shield || 0) + 1, false, true, 3, true, 3);
                } finally {
                    this.logosDecayDepth195--;
                }
            }
        }
        if (alive && !u.alive) {
            for (const id of participation) {
                const owner = this.players.find(x => x.id === id);
                if (owner?.alive) end(this, owner, 1, 'participating-kill', true);
            }
            if (is(u)) death(this, u);
        }
        return out;
    };
    function update(m, p) {
        const spec = m.c.heroes.logos.mechanics195;
        const s = S(p);
        if (!p.alive) {
            death(m, p);
            return;
        }
        if (!s.wasAlive) {
            s.wasAlive = true;
            delete p.buffs.logos0;
            delete p.buffs.logos1;
            delete p.buffs.logos2;
        }
        if (p.bot && s.credits)
            for (const i of [0, 2, 1])
                if (canEvolve(m, p, i)) {
                    s.credits--;
                    s.evolved[i] = true;
                    m.stats(p);
                    event(m, p, 'evolve', { slot: i, evolved: s.evolved.slice() });
                    break;
                }
        for (const [i, key] of [
            [0, 'q'],
            [1, 'e'],
            [2, 'r'],
        ]) {
            let b = s[key];
            if (!b) continue;
            if (blocked(m, p)) {
                end(m, p, i, 'interrupted');
                continue;
            }
            if (i === 1) {
                const u = m.units.find(u => u.id === b.target);
                if (!legal(m, p, u, spec.e.breakRange, true)) {
                    end(m, p, 1, 'target-lost');
                    continue;
                }
            }
            if (i === 0) {
                p.anim = 'skill';
                p.animUntil = m.t + 1;
                while ((b.toggle || b.nextMana < b.end - EPS) && b.nextMana <= m.t + EPS) {
                    if (!spend(m, p, spec.q.manaPerSecond)) {
                        end(m, p, 0, 'mana');
                        break;
                    }
                    b.nextMana++;
                }
                if (s.q !== b) continue;
            }
            while (
                (i === 0 ? b.rate > 0 : spec[key].interval > 0) &&
                s[key] === b &&
                b.next <= Math.min(m.t, b.toggle ? m.t : b.end) + EPS
            ) {
                const scheduled = b.next;
                b.next += i === 0 ? 1 / b.rate : spec[key].interval;
                if (i === 0) {
                    const pool = m.units
                        .filter(u => legal(m, p, u, spec.q.range))
                        .sort(
                            (a, b) =>
                                Number(b.kind === 'hero') - Number(a.kind === 'hero') ||
                                D(p, a) - D(p, b) ||
                                String(a.id).localeCompare(String(b.id))
                        );
                    if (!pool.length) continue;
                    let candidates = pool.filter(u => !b.used.includes(u.id));
                    if (!candidates.length) {
                        b.used = [];
                        candidates = pool;
                    }
                    const u = candidates[0];
                    b.used.push(u.id);
                    const id = 'logos195-q-' + p.id + '-' + ++m.seq,
                        flight = Math.max(
                            SkillKit.slot(m, p, 0).minFlightTime,
                            D(p, u) / SkillKit.slot(m, p, 0).projectileSpeed
                        ),
                        life = s.life,
                        n = spec.q.base[rank(p, 0)] + (p.ap || 0) * spec.q.ap,
                        from = { x: p.x, z: p.z };
                    m.queueLogosFlying195(
                        p,
                        u,
                        flight,
                        () => {
                            if (p.alive && S(p).life === life && u.alive)
                                m.logosHit195(p, u, n, 0, { enhanced: b.enhanced });
                        },
                        id
                    );
                    event(m, p, 'qShot', {
                        slot: 0,
                        serial: b.serial,
                        projectileId: id,
                        target: u.id,
                        to: u.id,
                        tx: u.x,
                        tz: u.z,
                        ox: from.x,
                        oz: from.z,
                        flight,
                        enhanced: b.enhanced,
                    });
                } else if (i === 1) {
                    const u = m.units.find(u => u.id === b.target);
                    if (!legal(m, p, u, spec.e.breakRange, true)) break;
                    const n = spec.e.base[rank(p, 1)] + (p.ap || 0) * spec.e.ap;
                    m.logosHit195(p, u, n, 1, { enhanced: b.enhanced });
                    if (s.e === b && b.enhanced && u.alive) {
                        const hp = u.hp;
                        m.logosHit195(p, u, u.maxHp * spec.e.enhancedDrainMaxHPRatioPerSecond * spec.e.interval, 1, {
                            enhanced: true,
                            drain: true,
                        });
                        const gain = Math.max(0, hp - u.hp);
                        if (gain > 0) m.heal(p, gain, p, 'ability', 1);
                    }
                } else {
                    const f = field(m, p),
                        targets = m.players
                            .filter(u => legal(m, p, u, spec.r.range, true) && inField(f, u))
                            .sort((a, b) => D(p, a) - D(p, b) || String(a.id).localeCompare(String(b.id)))
                            .slice(0, spec.r.maximumTargets[rank(p, 2)]);
                    for (const u of targets) m.logosHit195(p, u, spec.r.base[rank(p, 2)] + (p.ap || 0) * spec.r.ap, 2);
                }
            }
            if (s[key] === b && !b.toggle && m.t >= b.end - EPS) end(m, p, i, 'expired');
        }
    }
    P.tick = function (dt = 0.05) {
        const spec = this.c.heroes.logos.mechanics195;
        if (this.result) return O.tick.call(this, dt);
        for (const p of this.players)
            if (is(p)) {
                const s = S(p);
                if (!p.alive) death(this, p);
                for (const k of ['logos0', 'logos1', 'logos2']) delete p.buffs[k];
                if (s.r && s.r.end <= this.t + EPS) end(this, p, 2, 'expired');
            }
        const before = this.t,
            out = O.tick.call(this, dt);
        if (this.t > before && !this.result) {
            for (const p of this.players) if (is(p)) update(this, p);
            for (const u of this.units)
                for (const [k, a] of Object.entries(u.logosDecay195 || {}))
                    if (a.end <= this.t && this.t - a.burstAt > spec.decay.targetCooldown) delete u.logosDecay195[k];
        }
        return out;
    };
    P.snapshot = function (team, ...a) {
        const out = O.snapshot.call(this, team, ...a);
        for (const u of out.units) {
            const actual = this.units.find(p => p.id === u.id);
            if (is(actual)) u.logos195 = serialize(this, actual);
            if (actual?.logosDecay195)
                u.logosDecay195 = Object.entries(actual.logosDecay195)
                    .filter(([, a]) => a.end > this.t && a.stacks > 0)
                    .map(([owner, a]) => ({ owner, stacks: a.stacks, remaining: Math.max(0, a.end - this.t) }));
        }
        out.logosFields195 = this.players
            .filter(is)
            .map(p => field(this, p))
            .filter(
                f =>
                    f &&
                    (!team ||
                        f.team === team ||
                        this.visible(
                            team,
                            this.players.find(p => p.id === f.owner)
                        ))
            );
        return out;
    };
})(Match, SYSTEMS);
