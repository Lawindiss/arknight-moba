(function installOperators250(Match) {
    'use strict';
    const P = Match.prototype,
        O = {};
    for (const k of [
        'intent',
        'learn',
        'attack',
        'skill',
        'stats',
        'damage',
        'heal',
        'itemOnhit160',
        'itemProc160',
        'equipmentResist160',
        'control23',
        'air149y',
        'move',
        'navigate',
        'summon',
        'tick',
        'ai',
        'snapshot',
        'visible',
        'visionSources',
    ])
        O[k] = P[k];
    const EPS = 1e-6,
        is = p =>
            p?.kind === 'hero' &&
            !p.trainingDummy176 &&
            ['qiubai', 'hellagur', 'chongyue', 'crownslayer'].includes(p.hero);
    const states = new WeakMap(),
        pos = p => ({ x: p.x, z: p.z }),
        d = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);
    const point = q =>
        !!q && Number.isFinite(q.x) && Number.isFinite(q.z) && Math.abs(q.x) < 1000 && Math.abs(q.z) < 1000;
    const four = p => p.hero === 'chongyue' || p.hero === 'crownslayer',
        hero = u => u?.kind === 'hero',
        building = u => ['tower', 'base', 'building'].includes(u?.kind);
    const neutral = (u, minHealth) => u?.kind === 'camp' && (!!u.boss23 || !!u.epic163 || u.maxHp >= minHealth);
    const def = SkillKit.slot,
        talent = SkillKit.talent,
        value = SkillKit.rank;
    const rank = (m, p, i) =>
        i === 3
            ? four(p)
                ? def(m, p, i).autoLevels.reduce((n, level) => n + (p.level >= level), 0)
                : 0
            : p.skillLv[i] || 0;
    const haste = (p, n) => (100 * n) / (100 + Math.max(-90, p.haste || 0)),
        cd = (m, p, i) => haste(p, value(def(m, p, i).cdRanks250, Math.max(1, rank(m, p, i))));
    const bonus = (m, p) => {
        const b = m.base149k(p);
        return Math.max(0, p.ad - b.ad - (p.level - 1) * b.adPer);
    };
    const legal = (m, p, u) =>
        u?.alive &&
        u.team !== p.team &&
        !u.chess23 &&
        !u.noTarget201 &&
        !m.structureLockP0(u) &&
        !['trioMimic', 'sentry'].includes(u.kind) &&
        !m.schwarzUntargetable149m?.(u) &&
        !(u.shop160?.stasis > m.t);
    const enemy = (m, p, u) => legal(m, p, u) && !building(u);
    const busy = (m, p) =>
        !p?.alive ||
        p.stun > 0 ||
        p.suppress23 > 0 ||
        p.charm23?.t > 0 ||
        p.air149y?.until > m.t ||
        p.shop160?.stasis > m.t ||
        p.timeEnd159F?.until > m.t;
    const unstop = p => is(p) && !!S(p).grab;
    const blind = (m, p) => p?.blindUntil250 > m.t + EPS;
    function S(p) {
        let s = states.get(p);
        if (!s || s.hero !== p.hero || s.body !== p.court234?.body) {
            s = {
                hero: p.hero,
                body: p.court234?.body,
                count: 0,
                extraCd: 0,
                charges: 0,
                gate: 0,
                recharge: 0,
                learned: false,
                marks: new Map(),
                slashes: [],
                peaks: [],
                power: 0,
                empower: false,
                seen: new Map(),
                combat: -100,
            };
            states.set(p, s);
        }
        return s;
    }
    P.opIs250 = is;
    const withValue = (obj, key, value, fn) => {
        const old = obj[key];
        obj[key] = value;
        try {
            return fn();
        } finally {
            obj[key] = old;
        }
    };
    function direction(p, q) {
        const n = d(p, q);
        return n < EPS ? { x: 0, z: p.face || 1 } : { x: (q.x - p.x) / n, z: (q.z - p.z) / n };
    }
    const advance = (p, v, n) => ({ x: p.x + n * v.x, z: p.z + n * v.z });
    const along = (u, p, v) => (u.x - p.x) * v.x + (u.z - p.z) * v.z;
    const lateral = (u, p, v) => Math.abs((u.x - p.x) * v.z - (u.z - p.z) * v.x);
    function line(m, p, a, v, len, width) {
        return m.units
            .filter(
                u =>
                    enemy(m, p, u) &&
                    along(u, a, v) >= -EPS &&
                    along(u, a, v) <= len + EPS &&
                    lateral(u, a, v) <= width / 2 + EPS
            )
            .sort((u, w) => along(u, a, v) - along(w, a, v));
    }
    const around = (m, p, at, r) => m.units.filter(u => enemy(m, p, u) && d(at, u) <= r + EPS);
    const cone = (m, p, v, r, angle) =>
        around(m, p, p, r).filter(u => along(u, p, v) >= d(p, u) * Math.cos((angle * Math.PI) / 360) - EPS);
    const primary = (list, p) => [...list].sort((a, b) => Number(hero(b)) - Number(hero(a)) || d(a, p) - d(b, p))[0];
    function trace(m, p, v, n, cross = false) {
        let a = pos(p);
        const steps = Math.ceil(n / 0.14);
        for (let i = 1; i <= steps; i++) {
            const b = advance(p, v, (n * i) / steps);
            if (!m.nav.walkClear24(b.x, b.z)) {
                if (!cross) break;
                continue;
            }
            a = b;
        }
        return a;
    }
    function place(p, q) {
        p.x = q.x;
        p.z = q.z;
        p.dest = p.path = p.goal = null;
        p.attackMoveUntil153 = 0;
    }
    function wall(m, p, rule) {
        if (
            m.units.some(
                u =>
                    u !== p &&
                    u.alive &&
                    (building(u) || (u.kind === 'construct' && !u.chess23)) &&
                    d(p, u) <= (u.radius || u.radius23 || (u.kind === 'base' ? 4 : 2)) + rule.structureMargin
            )
        )
            return true;
        for (let i = 0; i < 16; i++) {
            const a = (i * Math.PI) / 8;
            if (!m.nav.walkClear24(p.x + rule.wallDistance * Math.cos(a), p.z + rule.wallDistance * Math.sin(a)))
                return true;
        }
        return false;
    }
    function target(m, p, q, range, build = false) {
        const id = q.target ?? q.to ?? q.id;
        if (blind(m, p) || !point(q) || (id != null && typeof id !== 'string')) return null;
        return (
            m.units
                .filter(
                    u =>
                        (id != null ? u.id === id : d(u, q) <= 3.25) &&
                        legal(m, p, u) &&
                        (build || !building(u)) &&
                        d(p, u) <= range + EPS &&
                        m.visible(p.team, u)
                )
                .sort((a, b) => d(q, a) - d(q, b))[0] || null
        );
    }
    function fx(m, p, i, to = p, action = null, extra = {}) {
        const key = i === 1 ? (four(p) ? 'W' : 'E') : ['Q', null, 'R', 'E'][i];
        const data = {
            type: action ? 'op250' : 'skill',
            op250: p.hero + key,
            hero: p.hero,
            from: p.id,
            team: p.team,
            slot: i,
            x: to.x,
            z: to.z,
            tx: to.x,
            tz: to.z,
            ox: p.x,
            oz: p.z,
            ...extra,
        };
        if (action) data.action = action;
        else {
            p.anim = 'attack';
            p.animUntil = m.t + 0.35;
            if (Math.abs(to.z - p.z) > 0.03) p.face = to.z >= p.z ? 1 : -1;
        }
        m.emit(data);
    }
    function control(m, p, u, k, t, mode) {
        if (!u?.alive || u.boss23 || u.objective || u.epic163 || unstop(u)) return;
        m.withHeroSource170(p, () => m.control23(u, k, t, p, mode));
    }
    function slow(m, p, u, rate, t = 1) {
        if (!u.alive || u.boss23 || u.objective || u.epic163 || unstop(u)) return;
        const prev = u.slow > 0 ? (u.slowPct23 ?? 0.4) : 0;
        control(m, p, u, 'slow', t);
        if (u.slow > 0) {
            u.slowPct23 = Math.max(rate, prev);
            m.recordHeroDebuff170(p, u, u.slow, rate);
        }
    }
    function regen(m, p, n) {
        if (!p.alive) return;
        const hp = p.hp;
        m.heal(p, n, p, 'ability');
        if (p.hp > hp) m.emit({ type: 'passiveHeal', from: p.id, to: p.id, n: Math.round(p.hp - hp), x: p.x, z: p.z });
    }
    const chargeSlot = p => (p.hero === 'hellagur' ? 1 : p.hero === 'chongyue' ? 0 : -1);
    function charge(m, p, dt = 0) {
        const i = chargeSlot(p);
        if (i < 0) return;
        const s = S(p),
            cap = def(m, p, i).charges;
        if (!rank(m, p, i)) {
            s.learned = false;
            s.charges = 0;
            return;
        }
        if (!s.learned) {
            s.charges = cap;
            s.gate = 0;
            s.learned = true;
        }
        if (s.charges < cap) {
            s.recharge -= dt;
            while (s.recharge <= EPS && s.charges < cap) {
                s.charges++;
                s.recharge += cd(m, p, i);
            }
        }
        if (s.charges >= cap) s.recharge = 0;
        p.skillCd[i] = Math.max(0, s.gate - m.t, s.charges ? 0 : s.recharge);
    }
    function refund(m, p) {
        const i = chargeSlot(p);
        if (i < 0 || !rank(m, p, i)) return;
        const s = S(p);
        s.charges = Math.min(def(m, p, i).charges, s.charges + 1);
        charge(m, p);
    }
    function spend(m, p, i, cost, wait = cd(m, p, i)) {
        const s = S(p);
        p.mp = Math.max(0, p.mp - cost);
        m.cancelRecall(p, '施法');
        if (i === chargeSlot(p)) {
            const sk = def(m, p, i);
            if (s.charges === sk.charges) s.recharge = cd(m, p, i);
            s.charges--;
            s.gate = m.t + value(sk.castInterval, rank(m, p, i));
            charge(m, p);
        } else if (i === 3) s.extraCd = wait;
        else p.skillCd[i] = wait;
    }
    P.learn = function (p, i, ...a) {
        const ok = O.learn.call(this, p, i, ...a);
        if (ok && is(p)) charge(this, p);
        return ok;
    };
    // Health based speed and R thresholds update on both damage and healing.
    const missing = p => Math.max(0, p.maxHp - (p.hp ?? p.maxHp));
    const lost = p => missing(p) / Math.max(1, p.maxHp);
    function lunar(m, p) {
        const s = S(p),
            l = lost(p),
            r = def(m, p, 2),
            passive = talent(m, p);
        s.peaks.length = Math.max(0, r.maxHits - 1);
        for (let i = 0; i < s.peaks.length; i++)
            if (l + EPS >= (i + 1) * r.lossStep) s.peaks[i] = m.t + r.peakDuration;
        if (s.baseAS) {
            p.as =
                s.baseAS *
                (1 +
                    passive.attackSpeedPerStack *
                        Math.min(passive.maxStacks, Math.floor((l + EPS) / passive.lossStep)));
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
    }
    function tiers(m, p) {
        lunar(m, p);
        return S(p).peaks.reduce((n, v, i) => (v > m.t + EPS ? i + 2 : n), 1);
    }
    P.heal = function (p, ...a) {
        const moon = p?.hero === 'hellagur' && p.alive;
        if (moon) lunar(this, p);
        const out = O.heal.call(this, p, ...a);
        if (moon) lunar(this, p);
        return out;
    };
    function attributes(m, p) {
        const s = S(p);
        if (!s.baseAS) return;
        p.as = s.baseAS;
        p.speed = s.baseSpeed;
        if (p.hero === 'hellagur') {
            lunar(m, p);
            if (s.block > m.t + EPS) p.speed *= def(m, p, 1).moveSpeedMultiplier;
            if (s.volley) p.speed *= def(m, p, 2).moveSpeedMultiplier;
        } else if (p.hero === 'qiubai') {
            const passive = talent(m, p),
                r = def(m, p, 2);
            p.range = Math.max(s.baseRange, s.count >= passive.triggerHits ? passive.empoweredRange : 0);
            if (s.snow && s.snow.end > m.t + EPS) {
                const { lv, end } = s.snow,
                    t = r.rampDuration > 0 ? Math.max(0, Math.min(1, (m.t + r.duration - end) / r.rampDuration)) : 1;
                p.speed *= value(r.moveSpeedMultiplier, lv);
                p.range = Math.max(r.range, p.range);
                p.as = Math.max(
                    s.baseAS,
                    Math.min(
                        r.attackSpeedCap,
                        s.baseAS * (1 + value(r.attackSpeedRatio, lv) * (1 - t) + value(r.maxAttackSpeedRatio, lv) * t)
                    )
                );
            }
        } else if (p.hero === 'chongyue') {
            if (s.fists) p.speed *= def(m, p, 3).moveSpeedMultiplier;
            s.power = Math.min(s.power, p.maxHp * talent(m, p).reserveMaxHealthRatio);
        } else {
            const q = def(m, p, 0);
            if (s.haste > m.t + EPS)
                p.speed +=
                    m.base149k(p).speed *
                    0.9405 *
                    0.85 *
                    (m.c.world1517?.walkSpeedMultiplier ?? 0.91626366) *
                    q.moveSpeedRatio;
            if (s.q && s.count < q.maxHits) p.as *= q.attackSpeedMultiplier;
        }
        p.atkCd = 1 / Math.max(0.25, p.as);
    }
    P.stats = function (p, ...a) {
        const r = O.stats.call(this, p, ...a);
        if (!is(p)) return r;
        const s = S(p);
        s.baseAS = p.as;
        s.baseSpeed = p.speed;
        s.baseRange = p.range;
        if (p.hero === 'hellagur' || p.hero === 'chongyue') p.maxMp = p.mp = 0;
        charge(this, p);
        attributes(this, p);
        return r;
    };
    // Only actual lost health feeds the reserve. The separate shield does not overwrite barriers.
    P.opDamage250 = function (p, u, hp, shield, trueDmg) {
        if (!(hp > 0 || shield > 0)) return;
        if (hero(p) && hero(u) && p.team !== u.team) {
            if (is(p)) S(p).combat = this.t;
            if (is(u)) {
                const s = S(u);
                s.combat = this.t;
                if (u.hero === 'chongyue' && !trueDmg && hp > 0) {
                    const passive = talent(this, u);
                    s.power = Math.min(u.maxHp * passive.reserveMaxHealthRatio, s.power + passive.reserveRatio * hp);
                }
            }
        }
        if (u.hero === 'hellagur') lunar(this, u);
        if (p.hero === 'crownslayer' && is(p)) S(p).exposed = this.t + def(this, p, 2).exposureDuration;
    };
    function reserve(m, p, ratio = 1) {
        const s = S(p);
        if (!s.empower || s.power <= 0) return 0;
        const passive = talent(m, p);
        const amount = Math.min(s.power, p.maxHp * (passive.reserveMaxHealthRatio * passive.spendRatio)),
            shield = m.shieldAmountFang1511(p, amount * ratio);
        s.power -= amount;
        s.empower = false;
        if (shield > (s.shield?.left || 0)) s.shield = { left: shield, base: shield, start: m.t };
        return amount;
    }
    P.opAbsorb250 = function (u, n) {
        const h = S(u).shield;
        if (!h) return 0;
        const a = Math.min(h.left, n);
        h.left -= a;
        return a;
    };
    function mark(m, p, u, life, add = true) {
        if (!p.alive || !u.alive) return;
        const marks = S(p).marks,
            old = marks.get(u);
        marks.set(u, {
            n: add ? Math.min(talent(m, p).maxStacks, 1 + (old?.end > m.t ? old.n : 0)) : 1,
            end: m.t + life,
        });
    }
    const marked = (m, p, u) => S(p).marks.get(u)?.end > m.t + EPS;
    function petal(m, p, u, apply) {
        if (!p.alive) return;
        if (rank(m, p, 1) && marked(m, p, u)) {
            S(p).marks.delete(u);
            p.skillCd[1] = 0;
        }
        if (apply) mark(m, p, u, talent(m, p).markDuration, false);
    }
    P.opBlock250 = function (p, u, trigger = false) {
        if (u?.hero !== 'hellagur' || !u.alive || building(p) || p.team === u.team || !(S(u).block > this.t + EPS))
            return false;
        const s = S(u);
        if (trigger && !s.blocked) {
            s.blocked = true;
            s.counter = this.t + def(this, u, 1).counterDuration;
            fx(this, u, 1, u, 'block');
        }
        return true;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, i = null, fixed = false, ...a) {
        if (!p || !u?.alive) return O.damage.call(this, p, u, n, magic, trueDmg, i, fixed, ...a);
        const basic =
            !!p.oldBasic154 ||
            (this.basicItem160?.from === p.id && this.basicItem160.primary === u.id && !this.itemProcDepth160);
        if (n > 0 && (basic || (!magic && !trueDmg)) && this.opBlock250(p, u, true)) return 0;
        if (p.hero === 'chongyue' && !trueDmg && hero(u) && marked(this, p, u))
            n *= 1 + talent(this, p).damagePerStack * S(p).marks.get(u).n;
        const check =
            hero(u) && !u.noBounty149f && u.hp <= n * 3
                ? this.players
                      .filter(x => x.alive && x.hero === 'hellagur' && x.team !== u.team)
                      .map(x => [x, x.kills, x.assists || 0])
                : null;
        const out = O.damage.call(this, p, u, n, magic, trueDmg, i, fixed, ...a);
        if (!u.alive) {
            if (is(u)) death(this, u);
            if (check)
                for (const [x, k, b] of check)
                    if (x.alive && (x.kills > k || (x.assists || 0) > b) && S(x).credited !== u.deathCredit170) {
                        S(x).credited = u.deathCredit170;
                        refund(this, x);
                    }
            for (const v of this.players)
                if (is(v)) {
                    const s = S(v);
                    s.marks.delete(u);
                    s.seen.delete(u);
                }
        }
        return out;
    };
    P.equipmentResist160 = function (p, u, magic, ...a) {
        if (!magic && this.pierce250?.owner === p && this.pierce250.u === u) {
            if (!this.itemProcDepth160 && !this.extra23) return 0;
            return withValue(u, 'armor', u.armor * talent(this, p).itemArmorMultiplier, () =>
                O.equipmentResist160.call(this, p, u, magic, ...a)
            );
        }
        return O.equipmentResist160.call(this, p, u, magic, ...a);
    };
    P.itemOnhit160 = function (p, u, ...a) {
        const ctx = this.scale250;
        if (ctx?.owner === p && ctx.factor <= 0) return;
        if (this.opBlock250(p, u, true)) return;
        return withValue(this, 'onhit250', ctx, () => O.itemOnhit160.call(this, p, u, ...a));
    };
    P.itemProc160 = function (p, u, n, ...a) {
        const c = this.onhit250;
        if (c?.owner === p) n *= c.cleave && u !== c.u ? 1 : c.factor;
        return O.itemProc160.call(this, p, u, n, ...a);
    };
    function onhit(m, p, u, factor, cleave = false, repeat = false) {
        if (!u.alive || !p.alive || factor <= 0 || m.opBlock250(p, u, true)) return;
        withValue(m, 'scale250', { owner: p, u, factor, cleave }, () => m.itemOnhit160(p, u, repeat));
    }
    function hit(m, p, u, n, i, magic = false) {
        if (!p.alive || !legal(m, p, u) || n <= 0) return false;
        const before = m.eventSeq,
            hp = u.hp;
        m.damage(p, u, n, magic, false, i);
        return (
            u.hp < hp ||
            m.events.some(
                e => e.id > before && e.type === 'hit' && e.from === p.id && e.to === u.id && (e.n || e.absorbed171)
            )
        );
    }
    function freshCrit(m, p, fn) {
        return withValue(m, 'critContext1517', null, fn);
    }
    function strike(m, p, u, n, coef = 1, critical = false) {
        return withValue(m, 'scale250', { owner: p, u, factor: coef }, () =>
            critical ? freshCrit(m, p, () => hit(m, p, u, n, null)) : hit(m, p, u, n, null)
        );
    }
    function takeCounter(m, p) {
        const s = S(p),
            ready = s.counter > m.t + EPS;
        s.counter = 0;
        return ready;
    }
    function counter(m, p, u, active) {
        if (!active || !u.alive) return;
        const log = u.lunarHit250 || (u.lunarHit250 = new Map());
        if (log.get(p) > m.t) return;
        const e = def(m, p, 1);
        log.set(p, m.t + e.perTargetCooldown);
        slow(m, p, u, value(e.slowRatio, Math.max(1, rank(m, p, 1))), e.slowDuration);
    }
    function moonHeal(m, p, u) {
        const s = S(p),
            full = !(s.healGate > m.t + EPS);
        const pass = talent(m, p);
        if (full) s.healGate = m.t + pass.internalCooldown;
        regen(
            m,
            p,
            (pass.baseHeal + pass.healPerLevel * (p.level - 1) + pass.sourceMissingHealthRatio * missing(p)) *
                (full ? 1 : pass.repeatMultiplier) *
                (hero(u) ? 1 : pass.nonHeroMultiplier)
        );
    }
    function fistHit(m, p, u, s, proc) {
        const e = def(m, p, 3);
        let landed = false;
        for (let i = 0; i < e.tickCount && u.alive; i++) {
            const critical = Math.random() < (p.critChance || 0),
                dmg = e.activeAdRatio * p.ad * (critical ? (p.critDamage || 2) * e.criticalMultiplier : 1);
            const ok = proc ? strike(m, p, u, dmg, 1, true) : freshCrit(m, p, () => hit(m, p, u, dmg, 3));
            if (ok && s.bonus) {
                const n = s.bonus;
                s.bonus = 0;
                hit(m, p, u, n, 3);
            }
            landed = ok || landed;
        }
        if (landed && hero(u)) {
            slow(m, p, u, e.slowRatio, e.slowDuration);
            const n = s.hits.get(u) || 0;
            if (n < e.maxMarksPerTarget) {
                s.hits.set(u, n + 1);
                mark(m, p, u, talent(m, p).markDuration);
            }
        }
    }
    P.opBasic250 = function (p, u, n) {
        if (!enemy(this, p, u)) {
            this.damage(p, u, n);
            return;
        }
        const s = S(p),
            b = bonus(this, p);
        if (p.hero === 'qiubai') {
            const t = talent(this, p),
                open = s.snow?.first,
                passive = s.count >= t.triggerHits;
            if (!strike(this, p, u, n) || !p.alive) return;
            s.count = passive ? 0 : s.count + 1;
            const lv = p.passiveLv || 0;
            if (passive) {
                hit(
                    this,
                    p,
                    u,
                    t.baseDamage + t.damagePerRank * lv + t.bonusAdRatio * b + t.activeApRatio * p.ap,
                    3,
                    true
                );
                slow(this, p, u, t.slowRatio + t.slowPerRank * lv, t.slowDuration);
            }
            petal(this, p, u, passive || open);
            if (open && s.snow) {
                s.snow.first = false;
                const r = def(this, p, 2),
                    first = r.opening;
                const damage =
                    value(first.baseDamage, s.snow.lv) + first.bonusAdRatio * b + first.activeApRatio * p.ap;
                const v = direction(p, u),
                    others = cone(this, p, v, r.range, first.angle)
                        .filter(q => q !== u)
                        .sort((a, c) => d(p, a) - d(p, c))
                        .slice(0, Math.max(0, first.maxTargets - 1));
                hit(this, p, u, damage, 3, true);
                for (const q of others) if (hit(this, p, q, damage, 3, true)) petal(this, p, q, true);
            }
        } else if (p.hero === 'hellagur') {
            const q = def(this, p, 0),
                lv = rank(this, p, 0),
                double = s.banked || (lv && s.count >= q.triggerHits);
            if (double) {
                const crit = Math.random() < (p.critChance || 0),
                    damage =
                        (value(q.baseDamage, Math.max(1, lv)) + (q.activeAdRatio ?? 0.55) * p.ad) *
                            (crit ? q.criticalMultiplier : 1) +
                        q.sourceMissingHealthRatio * missing(p);
                const bonusSlow = takeCounter(this, p);
                if (s.banked) s.banked = false;
                else s.count = 0;
                if (!strike(this, p, u, damage, q.onHitRatio, true)) return;
                for (let i = 1; i < q.tickCount && u.alive; i++)
                    if (strike(this, p, u, damage, q.onHitRatio, true)) onhit(this, p, u, q.onHitRatio, false, true);
                counter(this, p, u, bonusSlow);
            } else {
                if (!strike(this, p, u, n)) return;
                if (lv) s.count = Math.min(q.triggerHits, s.count + 1);
            }
            moonHeal(this, p, u);
        } else if (p.hero === 'chongyue') {
            if (!s.fists) {
                if (strike(this, p, u, n) && hero(u)) mark(this, p, u, talent(this, p).markDuration);
            } else {
                const f = s.fists,
                    e = def(this, p, 3);
                f.v = direction(p, u);
                const ready = !(f.next > this.t + EPS);
                if (ready) f.next = this.t + e.onHitInterval;
                fistHit(this, p, u, f, ready);
                for (const q of cone(this, p, f.v, e.range, e.angle)) if (q !== u) fistHit(this, p, q, f, false);
            }
        } else {
            const group = {};
            assassinHit(this, p, u, n, null, group, 0, true);
        }
        if (p.alive) attributes(this, p);
    };
    function slashes(s) {
        return s.slashes.map(({ a, b }) => ({ x: a.x, z: a.z, ex: b.x, ez: b.z }));
    }
    function sheath(m, p, s, lv) {
        const e = def(m, p, 1).sheath,
            paths = s.slashes,
            tail = paths[paths.length - 1];
        const first = value(e.baseDamage, lv) + e.bonusAdRatio * bonus(m, p);
        fx(m, p, 1, p, 'sheath', { slashes: slashes(s) });
        const victims = [];
        for (const u of m.units) {
            if (!enemy(m, p, u)) continue;
            const count = paths.filter(
                ({ a, b }, i) =>
                    lineDistance(u, a, b) <= e.width / 2 + EPS ||
                    lineDistance(u, b, paths[(i + 1) % paths.length].a) <= e.width / 2 + EPS
            ).length;
            if (!count) continue;
            let execute = 0;
            if (lineDistance(u, tail.a, tail.b) <= e.width / 2 + EPS && (hero(u) || neutral(u, e.minMonsterHealth))) {
                execute = missing(u) * value(e.targetMissingHealthRatio, lv) * paths.length;
                if (!hero(u)) execute = Math.min(e.monsterCap, execute);
            }
            victims.push([u, first * (1 + e.bonusPerSlash * (count - 1)) + execute]);
        }
        s.slashes = [];
        p.skillCd[1] = s.snow ? haste(p, def(m, p, 2).sheathCooldown) : cd(m, p, 1);
        for (const [u, n] of victims) hit(m, p, u, n, 1);
    }
    function qiubai(m, p, i, q, lv, cost) {
        const s = S(p),
            b = bonus(m, p),
            sk = def(m, p, i);
        if (i === 0) {
            const v = direction(p, q);
            spend(m, p, i, cost);
            fx(m, p, i, advance(p, v, sk.range));
            let count = 0;
            for (const u of line(m, p, p, v, sk.range, sk.width)) {
                if (
                    !hit(
                        m,
                        p,
                        u,
                        value(sk.baseDamage, lv) +
                            (sk.activeAdRatio ?? 0.6) * p.ad +
                            (sk.activeApRatio ?? 0.35) * p.ap,
                        0,
                        true
                    )
                )
                    continue;
                if (!count) {
                    control(m, p, u, 'root23', sk.rootDuration ?? 0.75);
                    p.mp = Math.min(p.maxMp, p.mp + (sk.manaRefund ?? 15));
                }
                petal(m, p, u, ++count <= sk.markTargets);
            }
        } else if (i === 1) {
            const u = target(m, p, q, sk.range);
            if (!u || p.root23 > 0) return false;
            const a = pos(p),
                v = direction(p, u),
                len = d(p, u),
                beyond = trace(m, p, v, len + sk.dashBeyond);
            spend(m, p, i, cost);
            fx(m, p, i, beyond);
            place(p, beyond);
            if (d(a, beyond) + EPS < len) return true;
            const had = marked(m, p, u);
            if (
                !hit(
                    m,
                    p,
                    u,
                    (value(sk.baseDamage, lv) + sk.bonusAdRatio * b + sk.activeApRatio * p.ap) *
                        (hero(u) ? 1 : sk.nonHeroMultiplier),
                    1
                ) ||
                !p.alive
            )
                return true;
            s.marks.delete(u);
            s.slashes = s.slashes.filter(x => x.end > m.t + EPS);
            s.slashes.push({ a, b: pos(p), end: m.t + sk.slashDuration });
            if (!had || s.slashes.length >= sk.maxSlashes) sheath(m, p, s, lv);
            else p.skillCd[1] = 0;
        } else {
            spend(m, p, i, cost);
            s.snow = { end: m.t + sk.duration, lv, first: true };
            fx(m, p, i);
            attributes(m, p);
        }
        return true;
    }
    function hellagur(m, p, i, q, lv, cost) {
        const s = S(p),
            sk = def(m, p, i);
        if (i === 0) {
            if (p.root23 > 0) return false;
            const v = direction(p, q),
                from = pos(p),
                tip = trace(m, p, v, sk.range);
            const len = d(from, tip),
                end = advance(from, v, Math.min(sk.dashRange, len));
            spend(m, p, i, cost);
            fx(m, p, i, tip, null, { duration: d(from, end) / sk.speed });
            s.dash = {
                from,
                v,
                tip,
                len,
                end,
                start: m.t,
                duration: d(from, end) / sk.speed,
                hit: new Set(),
                counter: takeCounter(m, p),
                n:
                    value(sk.baseDamage, lv) +
                    (sk.activeAdRatio ?? 0.55) * p.ad +
                    sk.sourceMissingHealthRatio * missing(p),
            };
            BrushImpact2513.remember(m, s.dash);
            runDash(m, p, s.dash);
        } else if (i === 1) {
            spend(m, p, i, cost);
            s.block = m.t + sk.duration;
            s.blocked = false;
            s.banked = true;
            fx(m, p, i);
            attributes(m, p);
        } else {
            const count = tiers(m, p),
                v = direction(p, q),
                lag = Math.max(sk.minWindup, sk.windup * Math.min(1, (m.base149k(p).as || 0.76) / p.as));
            spend(m, p, i, cost);
            s.banked = true;
            s.volley = BrushImpact2513.remember(m, {
                v,
                count,
                lv,
                next: m.t + lag,
                end: m.t + 2 * lag + sk.interval * (count - 1),
                index: 0,
                counter: takeCounter(m, p),
            });
            fx(m, p, i, advance(p, v, sk.range), null, { count, windup: lag });
            attributes(m, p);
        }
        return true;
    }
    function runDash(m, p, c) {
        const s = S(p),
            sk = def(m, p, 0),
            progress = c.duration > EPS ? Math.min(1, (m.t - c.start) / c.duration) : 1;
        place(p, advance(c.from, c.v, d(c.from, c.end) * progress));
        for (const u of line(
            m,
            p,
            c.from,
            c.v,
            Math.min(c.len, d(c.from, p) + Math.max(0, sk.range - sk.dashRange)),
            sk.width
        )) {
            if (c.hit.has(u) || !m.clearLine23(c.from, u) || !hit(m, p, u, c.n, 0)) continue;
            c.hit.add(u);
            counter(m, p, u, c.counter);
            if (!c.counted) {
                s.count = Math.min(sk.triggerHits, s.count + 1);
                c.counted = true;
            }
            if (!c.main && hero(u)) {
                c.main = u;
                onhit(m, p, u, 1);
                moonHeal(m, p, u);
            }
        }
        if (progress >= 1 - EPS) {
            if (!c.main && c.hit.size) {
                const u = primary(c.hit, c.from);
                onhit(m, p, u, 1);
                moonHeal(m, p, u);
            }
            s.dash = null;
        }
    }
    function volley(m, p, r) {
        const sk = def(m, p, 2);
        while (r.index < r.count && m.t + EPS >= r.next && p.alive) {
            const crit = Math.random() < (p.critChance || 0),
                n = (value(sk.baseDamage, r.lv) + sk.activeAdRatio * p.ad) * (crit ? sk.criticalMultiplier : 1);
            const hits = [];
            fx(m, p, 2, advance(p, r.v, sk.range), 'slash', { index: r.index, count: r.count });
            for (const u of line(m, p, p, r.v, sk.range, sk.width)) {
                if (!hit(m, p, u, n + sk.targetMissingHealthRatio * missing(u), 2)) continue;
                counter(m, p, u, r.counter);
                hits.push(u);
            }
            const u = primary(hits, p);
            if (u) {
                onhit(m, p, u, sk.onHitRatio, false, !!r.proc);
                if (!r.proc) {
                    moonHeal(m, p, u);
                    r.proc = true;
                }
            }
            r.index++;
            r.next += sk.interval;
        }
        if (m.t + EPS >= r.end) S(p).volley = null;
    }
    function finish(m, p, s, manual) {
        const f = s.fists;
        if (!f) return false;
        const sk = def(m, p, 3),
            passive = talent(m, p);
        const amount = f.boosted ? f.bonus : manual ? passive.damageRatio * reserve(m, p) : 0;
        s.fists = null;
        s.extraCd = cd(m, p, 3);
        const hitList = cone(m, p, f.v, sk.range, sk.angle),
            u0 = primary(hitList, p);
        fx(m, p, 3, advance(p, f.v, sk.range), 'finish');
        for (const u of hitList) {
            const damage =
                missing(u) *
                sk.targetMissingHealthRatio *
                (hero(u) ? 1 : sk.nonHeroMultiplier) *
                (Math.random() < (p.critChance || 0) ? sk.criticalMultiplier * (p.critDamage || 2) : 1);
            if (hit(m, p, u, damage + (u === u0 ? amount : 0), 3) && hero(u)) mark(m, p, u, passive.markDuration);
        }
        attributes(m, p);
        return true;
    }
    function chongyue(m, p, i, q, lv, cost) {
        const s = S(p),
            v = direction(p, q || p),
            sk = def(m, p, i),
            passive = talent(m, p);
        if (i === 0) {
            const n = Math.min(d(p, q), sk.range);
            if (p.root23 > 0 && n > EPS) return false;
            const end = trace(m, p, v, n),
                a = pos(p);
            spend(m, p, i, cost);
            const amount = reserve(m, p, sk.shieldMultiplier);
            fx(m, p, i, end, null, { dx: v.x, dz: v.z });
            place(p, end);
            const hits = line(m, p, p, v, sk.punchLength, sk.width).filter(u => m.clearLine23(a, u)),
                u0 = primary(hits, p);
            let back = false;
            for (const u of hits) {
                const held = u.root23 > 0 || u.stun > 0 || u.air149y?.until > m.t;
                if (
                    !hit(
                        m,
                        p,
                        u,
                        value(sk.baseDamage, lv) +
                            (sk.bonusAdRatio ?? 0.85) * bonus(m, p) +
                            (u === u0 ? amount * passive.damageRatio : 0),
                        0
                    ) ||
                    !hero(u)
                )
                    continue;
                mark(m, p, u, passive.markDuration);
                if (held && !back && !(s.refund > m.t + EPS)) {
                    s.refund = m.t + sk.refundCooldown;
                    s.recharge -= Math.min(sk.refundCap, cd(m, p, 0) * sk.refundRatio);
                    back = true;
                    charge(m, p);
                }
            }
        } else if (i === 1) {
            spend(m, p, i, cost);
            const r = reserve(m, p) ? sk.empoweredRange : sk.range;
            const targets = cone(m, p, v, r, sk.angle),
                u0 = targets
                    .filter(hero)
                    .sort(
                        (a, b) =>
                            along(b, p, v) / (d(p, b) || 1) - along(a, p, v) / (d(p, a) || 1) || d(p, a) - d(p, b)
                    )[0];
            fx(m, p, i, advance(p, v, r), null, { r });
            s.drop = { at: m.t + sk.airDuration, hits: [], main: u0, v, n: p.ad * sk.landingAdRatio };
            for (const u of targets)
                if (hit(m, p, u, value(sk.baseDamage, lv) + sk.activeAdRatio * p.ad, 1)) {
                    if (hero(u)) mark(m, p, u, passive.markDuration);
                    if (u.alive && !u.boss23 && !u.epic163 && !u.objective && !unstop(u)) {
                        m.air149y(p, u, sk.airDuration);
                        if (u.air149y) u.air149y.until = Math.min(u.air149y.until, m.t + (u.stun || 0));
                    }
                    s.drop.hits.push(u);
                }
        } else if (i === 3) {
            if (s.fists) {
                if (q && d(p, q) > EPS) s.fists.v = v;
                return finish(m, p, s, true);
            }
            spend(m, p, i, 0, 0);
            const amount = reserve(m, p);
            s.fists = {
                end: m.t + sk.duration,
                hits: new Map(),
                v,
                boosted: amount > 0,
                bonus: passive.damageRatio * amount,
            };
            fx(m, p, i);
            attributes(m, p);
        } else {
            if (p.root23 > 0) return false;
            const n = Math.min(sk.range, d(p, q));
            if (n < EPS) return false;
            spend(m, p, i, cost);
            s.grab = {
                v,
                n,
                lv,
                from: pos(p),
                begin: m.t + sk.windup,
                end: m.t + (sk.windup + sk.dashDuration),
                boosted: s.empower,
            };
            fx(m, p, i, advance(p, v, n));
        }
        return true;
    }
    function grapple(m, p, g) {
        if (m.t + EPS < g.begin) return;
        const sk = def(m, p, 2),
            passive = talent(m, p);
        if (!g.tip) {
            g.tip = trace(m, p, g.v, g.n);
            for (const u of m.units) {
                if (!building(u) || !u.alive) continue;
                const r = u.kind === 'base' ? 4 : 1.7;
                const w = lateral(u, p, g.v),
                    distance = along(u, p, g.v);
                if (distance > 0 && w < r && distance - Math.sqrt(r * r - w * w) < d(p, g.tip))
                    g.tip = advance(p, g.v, Math.max(0, distance - Math.sqrt(r * r - w * w)));
            }
            g.len = d(g.from, g.tip);
            g.wall = g.len < g.n - EPS;
            fx(m, p, 2, g.tip, 'grab');
        }
        const t = Math.min(1, sk.dashDuration > 0 ? (m.t - g.begin) / sk.dashDuration : 1),
            len = Math.max(0, t * g.len);
        if (!g.u) {
            const u = line(m, p, g.from, g.v, len + Math.min(sk.leadDistance, g.len - len), sk.width).find(
                u => hero(u) && !unstop(u)
            );
            if (u) {
                g.u = u;
                control(m, p, u, 'stun', Math.max(0.05, g.end - m.t), 'displacement');
                if (g.boosted) g.amount = reserve(m, p);
            }
        }
        place(p, advance(g.from, g.v, len));
        if (g.u?.alive) place(g.u, advance(g.from, g.v, Math.max(0, len - sk.carryOffset)));
        if (m.t + EPS >= g.end) {
            const u = g.u;
            fx(m, p, 2, p, 'slam', { wall: g.wall });
            if (
                u?.alive &&
                hit(
                    m,
                    p,
                    u,
                    value(sk.baseDamage, g.lv) + sk.bonusAdRatio * bonus(m, p) + passive.damageRatio * (g.amount || 0),
                    2
                )
            ) {
                mark(m, p, u, passive.markDuration);
                slow(m, p, u, value(sk.slowRatio, g.lv), sk.slowDuration);
                if (g.wall) control(m, p, u, 'stun', sk.wallStun);
                refund(m, p);
            }
            S(p).grab = null;
        }
    }
    for (const k of ['control23', 'air149y'])
        P[k] = function (p, ...a) {
            const u = k === 'air149y' ? a[0] : p;
            if (unstop(u)) return false;
            return O[k].call(this, p, ...a);
        };
    function smokeOf(m, p) {
        if (p?.hero !== 'crownslayer' || !p.alive) return null;
        const c = S(p).smoke;
        return c && c.end > m.t + EPS ? c : null;
    }
    function concealed(m, p) {
        const s = S(p),
            c = smokeOf(m, p);
        return s.hide > m.t + EPS || (!!c && d(p, c) <= def(m, p, 2).range && !(s.exposed > m.t + EPS));
    }
    const revealed = (m, src, p) => src.some(x => detects(m.map, x, p));
    P.visionSources = function (team, ...a) {
        const result = O.visionSources.call(this, team, ...a);
        let out = result;
        for (const p of this.players)
            if (p.team === team && p.hero === 'crownslayer') {
                const c = smokeOf(this, p);
                if (c) {
                    if (out === result) out = result.slice();
                    out.push({ x: c.x, z: c.z, r: def(this, p, 2).range, detectR: 0, kind: 'smoke250' });
                }
            }
        return out;
    };
    P.visible = function (team, u, sources, ...a) {
        if (team && u?.team !== team && u?.hero === 'crownslayer' && u.alive) {
            const src = sources || this.visionSources(team),
                c = smokeOf(this, u);
            if (revealed(this, src, u)) return true;
            if (concealed(this, u)) return false;
            const radius = def(this, u, 2).range;
            if (c && d(c, u) > radius && !src.some(v => d(v, c) > radius && withinSight(v, u))) return false;
        }
        return O.visible.call(this, team, u, sources, ...a);
    };
    function sees(m, p, u, src, shown) {
        if (building(u)) return true;
        const c = smokeOf(m, p);
        const radius = def(m, p, 2).range;
        if (c && d(c, u) <= radius && d(c, p) > radius && !revealed(m, src, p)) return false;
        if (hero(u)) return shown;
        return d(p, u) <= talent(m, p).monsterSight && !concealed(m, p);
    }
    const other = p => (p.team === 'A' ? 'E' : 'A');
    function scout(m, p) {
        const s = S(p),
            passive = talent(m, p),
            team = other(p),
            src = m.visionSources(team),
            shown = m.visible(team, p, src);
        if (!s.refreshedAt || m.t - Math.max(s.combat, s.refreshedAt) >= def(m, p, 1).refreshDelay - EPS)
            s.refreshedAt = 0;
        let watched = false;
        for (const u of m.units) {
            if (!u.alive || u.team === p.team || !(hero(u) || neutral(u, passive.minMonsterHealth))) continue;
            const seen = sees(m, p, u, src, shown),
                h = s.seen.get(u) || {};
            if (hero(u) && seen) watched = true;
            if (!seen && h.visible) h.lost = m.t;
            if (!seen && h.lost != null && m.t - h.lost >= passive.sightLossDelay - EPS && !(h.cool > m.t + EPS))
                h.ready = true;
            if (seen) h.lost = null;
            h.visible = seen;
            s.seen.set(u, h);
        }
        if (s.watched && !watched && !s.refreshedAt && p.skillCd[1] > EPS) {
            p.skillCd[1] = 0;
            s.refreshedAt = m.t || EPS;
        }
        s.watched = watched;
    }
    function assassinHit(m, p, u, n, i, group, factor = 0, basic = false) {
        const s = S(p),
            passive = talent(m, p),
            sk = def(m, p, 0),
            view = s.seen.get(u),
            pierce = view?.ready && !(view.cool > m.t + EPS) && !(p.seal23 > 0 || p.passiveSeal250 > m.t);
        const boosted =
            !building(u) && s.q && s.count < sk.maxHits && !group.enhanced && (basic || i === 1 || i === 3);
        const run = () => {
            if (!hit(m, p, u, n, i)) return false;
            if (factor) onhit(m, p, u, factor, i === 3);
            return true;
        };
        if (!(pierce ? withValue(m, 'pierce250', { owner: p, u }, run) : run())) return false;
        if (pierce) {
            view.ready = false;
            view.cool = m.t + passive.internalCooldown;
            view.lost = null;
            if (!group.healed) {
                group.healed = true;
                const steps = passive.bonusAdStep > 0 ? Math.floor(bonus(m, p) / passive.bonusAdStep) : 0;
                regen(
                    m,
                    p,
                    passive.baseHeal +
                        passive.healPerLevel * (p.level - 1) +
                        passive.activeApRatio * p.ap +
                        missing(p) * (passive.sourceMissingHealthRatio + passive.healBonusStep * steps)
                );
            }
        }
        if (boosted && p.alive) {
            s.count++;
            group.enhanced = true;
            const t = m.c.heroes.crownslayer.solo256,
                lv = rank(m, p, 0);
            hit(m, p, u, value(t?.bonus ?? sk.baseDamage, lv) + (t?.bonusRatio ?? sk.bonusAdRatio) * bonus(m, p), 3);
            attributes(m, p);
        }
        return true;
    }
    function closeKnife(m, p, s, q) {
        const lv = rank(m, p, 0),
            count = s.count,
            sk = def(m, p, 0),
            f = sk.finisher;
        s.q = null;
        s.count = 0;
        p.skillCd[0] = cd(m, p, 0);
        if (!q) return;
        const v = direction(p, q),
            t = m.c.heroes.crownslayer.solo256;
        const n =
            value(t?.close ?? f.baseDamage, lv) +
            (t?.closeRatio ?? f.bonusAdRatio) * bonus(m, p) +
            count * (value(t?.stack ?? f.damagePerStack, lv) + (t?.stackRatio ?? f.adRatioPerStack) * p.ad);
        fx(m, p, 0, advance(p, v, sk.range), 'cut', { count });
        let first = true,
            lock = false;
        const group = {};
        for (const u of line(m, p, p, v, sk.range, sk.width)) {
            if (!assassinHit(m, p, u, n * (first ? 1 : value(f.secondaryMultiplier, lv)), 0, group)) continue;
            first = false;
            if (!lock && hero(u)) {
                const effect = f.controls[Math.min(count, f.controls.length - 1)];
                if (effect?.type === 'slow') slow(m, p, u, effect.slowRatio, effect.duration);
                else if (effect) control(m, p, u, effect.type, effect.duration);
                lock = true;
            }
        }
        s.cut = m.t + f.recovery;
        attributes(m, p);
    }
    function jump(m, p, s) {
        const a = s.jump,
            sk = def(m, p, 1);
        if (busy(m, p) || p.root23 > 0 || d(a.last, p) > sk.interruptDistance) {
            s.jump = null;
            return;
        }
        const t = Math.min(1, (m.t - a.start) / a.duration),
            q = advance(a.from, a.v, a.len * t);
        if (m.nav.walkClear24(q.x, q.z)) {
            place(p, q);
            a.last = pos(q);
        }
        if (t >= 1 - EPS) {
            s.jump = null;
            fx(m, p, 1, p, 'land');
            const list = around(m, p, p, sk.radius),
                u0 = primary(list, p),
                group = {};
            const t = m.c.heroes.crownslayer.solo256;
            const leapDamage =
                value(t?.jump ?? sk.activeAdRatio, a.lv) * p.ad +
                (t?.jumpBonus ?? sk.jumpBonusAdRatio ?? 0.65) * bonus(m, p);
            for (const u of [u0, ...list.filter(u => u !== u0)])
                if (u)
                    assassinHit(
                        m,
                        p,
                        u,
                        leapDamage,
                        1,
                        group,
                        u.kind === 'minion' ? sk.minionOnHitRatio : sk.onHitRatio
                    );
        }
    }
    function smoke(m, p, s) {
        const sk = def(m, p, 2);
        if (s.cast && m.t + EPS >= s.cast.at) {
            s.smoke = {
                ...pos(p),
                end: s.cast.at + sk.duration,
                next: s.cast.at + sk.interval,
                migrate: s.cast.brush,
            };
            s.cast = null;
            fx(m, p, 2, p, 'smoke');
        }
        const c = s.smoke;
        if (!c) return;
        while (sk.interval > 0 && c.next <= Math.min(m.t, c.end) + EPS) {
            p.hp = Math.max(1, p.hp * (1 - sk.healthCostPerTick));
            c.next += sk.interval;
        }
        if (m.t + EPS >= c.end) s.smoke = null;
    }
    function crownslayer(m, p, i, q, lv, cost) {
        const kit = m.c.heroes.crownslayer.solo256,
            sk = def(m, p, i);
        const s = S(p);
        if (i === 0) {
            if (s.q) {
                closeKnife(m, p, s, q);
                return true;
            }
            scout(m, p);
            spend(m, p, i, cost, 0);
            s.count = 0;
            s.q = { end: m.t + sk.duration };
            s.hide = m.t + sk.hideDuration;
            s.haste = m.t + sk.hasteDuration;
            fx(m, p, i);
            attributes(m, p);
            scout(m, p);
        } else if (i === 1) {
            if (p.root23 > 0) return false;
            const v = direction(p, q),
                to = trace(m, p, v, Math.min(sk.range, d(p, q)), true),
                len = d(p, to);
            if (len < EPS && d(p, q) > EPS) return false;
            spend(m, p, i, cost);
            s.jump = {
                from: pos(p),
                last: pos(p),
                v,
                len,
                start: m.t,
                duration: Math.max(sk.minDuration, len / sk.speed),
                lv,
            };
            fx(m, p, i, to, null, { duration: s.jump.duration });
        } else if (i === 3) {
            const u = target(m, p, q, sk.range, true);
            if (!u) return false;
            const team = other(p),
                src = m.visionSources(team),
                canDash = !building(u) && !sees(m, p, u, src, m.visible(team, p, src));
            if (d(p, u) > p.range + EPS && !canDash) return false;
            const v = direction(p, u),
                to = canDash ? trace(m, p, v, Math.max(0, d(p, u) - sk.dashStopDistance), true) : pos(p);
            if (canDash && (p.root23 > 0 || d(to, u) > sk.dashHitDistance)) return false;
            spend(m, p, i, cost);
            fx(m, p, i, u);
            place(p, to);
            p.cd = 0;
            const n =
                value(kit?.edge ?? sk.baseDamage, lv) +
                value(kit?.edgeRatio ?? sk.activeAdRatio, lv) * p.ad +
                (kit?.edgeBonus ?? sk.bonusAdRatio) * bonus(m, p);
            // Normalize against the shared structure spell modifier before the cost pipeline applies it.
            assassinHit(
                m,
                p,
                u,
                n *
                    (building(u)
                        ? sk.structureMultiplier / 0.55
                        : Math.random() < (p.critChance || 0)
                          ? sk.criticalMultiplier
                          : 1),
                3,
                {},
                sk.onHitRatio
            );
            s.cut = 0;
            s.buffer = null;
            s.recovery = m.t + sk.recovery * Math.min(1, m.base149k(p).as / p.as);
        } else if (s.smoke) {
            const c = s.smoke;
            if (c.migrate && !BRUSH9.at(m.map, p)) {
                c.migrate = false;
                Object.assign(c, pos(p));
                fx(m, p, i, c, 'smoke', { migrated: true });
                return true;
            }
            s.smoke = null;
            fx(m, p, 2, c, 'explode');
            for (const u of around(m, p, c, sk.range)) {
                if (
                    hit(
                        m,
                        p,
                        u,
                        value(kit?.smoke ?? sk.baseDamage, lv) + (kit?.smokeAP ?? sk.activeApRatio) * p.ap,
                        2,
                        true
                    ) &&
                    hero(u) &&
                    u.alive
                ) {
                    u.blindUntil250 = m.t + sk.blindDuration;
                    u.target = null;
                    u.attackUntil = 0;
                }
            }
        } else {
            if (s.cast) return false;
            spend(m, p, i, cost);
            p.hp = Math.max(1, p.hp * (1 - sk.healthCostRatio));
            s.cast = { at: m.t + sk.windup, brush: !!BRUSH9.at(m.map, p) };
            fx(m, p, i);
        }
        return true;
    }
    const mods = { qiubai, hellagur, chongyue, crownslayer };
    const motion = s => s.jump || s.grab || s.dash;
    registerCastMoveLock(['qiubai', 'hellagur', 'chongyue', 'crownslayer'], (m, p) => motion(S(p)));
    function targetOnly(m, p, i) {
        const x = def(m, p, i);
        return (
            x?.shape === 'target' ||
            x?.aggro170?.startsWith('targeted') ||
            (p.hero === 'crownslayer' && i === 3) ||
            (p.hero === 'duke234' && i === 2)
        );
    }
    P.opSkill250 = function (p, i, q) {
        const s = S(p),
            lv = rank(this, p, i);
        if (
            !lv ||
            this.result ||
            busy(this, p) ||
            p.silence23 > 0 ||
            motion(s) ||
            s.volley ||
            s.recovery > this.t + EPS
        )
            return false;
        if (q != null && !point(q)) return false;
        const sk = def(this, p, i);
        if (!q && !sk.self && !(p.hero === 'crownslayer' && i === 0 && !s.q) && !(p.hero === 'chongyue' && i === 3))
            return false;
        if (blind(this, p) && targetOnly(this, p, i)) return false;
        const recast =
            (p.hero === 'crownslayer' && ((i === 0 && s.q) || (i === 2 && s.smoke))) ||
            (p.hero === 'chongyue' && i === 3 && s.fists);
        const cost = recast ? 0 : (sk.manaRanks250?.[lv - 1] ?? sk.mana);
        charge(this, p);
        if (
            !recast &&
            ((i === 3 ? s.extraCd : p.skillCd[i]) > EPS || (i === chargeSlot(p) && !s.charges) || p.mp + EPS < cost)
        )
            return false;
        return mods[p.hero](this, p, i, q, lv, cost);
    };
    P.skill = function (p, i, q, ...a) {
        if (is(p)) {
            if (
                !Number.isInteger(i) ||
                i < 0 ||
                i > (four(p) ? 3 : 2) ||
                (p.court234?.body && i > 1) ||
                (q != null && !point(q))
            )
                return false;
            const s = S(p);
            if (s.cut > this.t + EPS && i !== 3) {
                if (!rank(this, p, i) || busy(this, p) || this.result || p.silence23 > 0 || s.buffer) return false;
                s.buffer = { i, q: q && { ...pos(q), target: q.target } };
                return true;
            }
        }
        if (blind(this, p) && targetOnly(this, p, i)) return false;
        return O.skill.call(this, p, i, q, ...a);
    };
    P.intent = function (id, c, ...a) {
        if (!c || typeof c.type !== 'string') return false;
        const p = this.players.find(v => v.id === id);
        if (is(p)) {
            const s = S(p);
            if (c.type === 'skill') {
                if (this.result || p.bot || !p.alive) return false;
                if (c.i === 4) {
                    if (p.hero !== 'chongyue' || p.court234?.body || s.grab) return false;
                    s.empower = !s.empower;
                    return true;
                }
                const target = c.target ?? c.target199;
                if (target != null) {
                    if (typeof target !== 'string' || !point(c.p)) return false;
                    c = { ...c, p: { ...c.p, target } };
                }
                if (!Number.isInteger(c.i) || c.i < 0 || c.i > 3 || (c.p != null && !point(c.p))) return false;
                if (c.p?.target != null && typeof c.p.target !== 'string') return false;
            }
            if (
                (motion(s) || s.recovery > this.t + EPS || s.volley) &&
                ['recall', 'summon', 'attack', 'wardAttackP0', 'item160', 'heal'].includes(c.type)
            )
                return false;
        }
        if (
            blind(this, p) &&
            (['attack', 'wardAttackP0', 'talulahExtra', 'kaltsitCommand201'].includes(c.type) ||
                (c.type === 'skill' && targetOnly(this, p, c.i)) ||
                (c.type === 'summon' && ['ignite', 'exhaust', 'smite'].includes(p.summons?.[c.i])) ||
                (c.type === 'item160' && (c.target || c.target199)))
        )
            return false;
        return O.intent.call(this, id, c, ...a);
    };
    P.attackLocked250 = function (p) {
        return (
            blind(this, p) ||
            (is(p) && (motion(S(p)) || S(p).volley || S(p).recovery > this.t + EPS || S(p).cut > this.t + EPS))
        );
    };
    P.attack = function (p, u, ...a) {
        if (this.attackLocked250(p)) return false;
        return O.attack.call(this, p, u, ...a);
    };
    for (const k of ['move', 'navigate', 'summon'])
        P[k] = function (p, ...a) {
            if (is(p) && motion(S(p))) return false;
            if (
                k === 'summon' &&
                ((blind(this, p) && ['ignite', 'smite', 'exhaust'].includes(p.summons?.[a[0]])) ||
                    (is(p) && S(p).recovery > this.t + EPS))
            )
                return false;
            return O[k].call(this, p, ...a);
        };
    function death(m, p) {
        const s = S(p);
        if (s.dead) return;
        if (s.q) p.skillCd[0] = cd(m, p, 0);
        if (s.fists) s.extraCd = cd(m, p, 3);
        const { gate, charges, learned, recharge, extraCd } = s;
        states.delete(p);
        const next = S(p);
        Object.assign(next, { gate, charges, learned, recharge, extraCd, dead: true });
        delete p.blindUntil250;
    }
    function update(m, p, dt) {
        charge(m, p, dt);
        const s = S(p);
        s.extraCd = Math.max(0, s.extraCd - dt * (p.buffs.blue ? 1.2 : 1));
        if (!p.alive) {
            death(m, p);
            return;
        }
        if (s.dead) {
            s.dead = false;
            m.stats(p);
        }
        for (const [u, x] of s.marks) if (!u.alive || x.end <= m.t + EPS) s.marks.delete(u);
        if (p.hero === 'qiubai') {
            if (s.slashes.length) s.slashes = s.slashes.filter(x => x.end > m.t + EPS);
            if (s.snow && s.snow.end <= m.t + EPS) {
                const lv = s.snow.lv,
                    f = def(m, p, 2).finisher;
                s.snow = null;
                fx(m, p, 2, p, 'snow');
                for (const u of around(m, p, p, f.radius))
                    if (
                        hit(
                            m,
                            p,
                            u,
                            value(f.baseDamage, lv) + f.bonusAdRatio * bonus(m, p) + f.activeApRatio * p.ap,
                            2,
                            true
                        )
                    )
                        petal(m, p, u, true);
            }
        } else if (p.hero === 'hellagur') {
            if (s.dash) BrushImpact2513.resume(m, s.dash, () => runDash(m, p, s.dash));
            if (s.volley) BrushImpact2513.resume(m, s.volley, () => volley(m, p, s.volley));
        } else if (p.hero === 'chongyue') {
            const passive = talent(m, p);
            if (s.power > 0 && m.t > s.combat + passive.decayDelay) {
                s.power *= Math.pow(passive.retainedPerSecond, Math.min(dt, m.t - s.combat - passive.decayDelay));
                if (s.power < passive.minimumReserve) s.power = 0;
            }
            if (s.shield) {
                const h = s.shield,
                    end = m.t - h.start;
                const fade = passive.shieldDuration - passive.shieldDecayDelay;
                if (fade > 0) h.left -= (h.base / fade) * Math.max(0, Math.min(dt, end - passive.shieldDecayDelay));
                if (end >= passive.shieldDuration - EPS || h.left <= EPS) s.shield = null;
            }
            if (s.drop && m.t + EPS >= s.drop.at) {
                const r = s.drop,
                    w = def(m, p, 1);
                s.drop = null;
                fx(m, p, 1, r.main || advance(p, r.v, w.range), 'drop');
                for (const u of r.hits)
                    if (hit(m, p, u, r.n, 1) && u === r.main && wall(m, u, w)) control(m, p, u, 'stun', w.wallStun);
            }
            if (s.fists && m.t + EPS >= s.fists.end) finish(m, p, s, false);
            if (s.grab) grapple(m, p, s.grab);
        } else {
            smoke(m, p, s);
            scout(m, p);
            if (s.q && m.t + EPS >= s.q.end) closeKnife(m, p, s);
            if (s.jump) jump(m, p, s);
            if (s.buffer && m.t + EPS >= s.cut) {
                const b = s.buffer;
                s.buffer = null;
                m.skill(p, b.i, b.q);
            }
        }
        if (p.alive) attributes(m, p);
    }
    P.tick = function (...a) {
        const before = this.t;
        const out = O.tick.apply(this, a),
            dt = this.t - before;
        if (dt > 0 && !this.result)
            for (const p of this.players) {
                if (p.blindUntil250 && (!p.alive || p.blindUntil250 <= this.t + EPS)) delete p.blindUntil250;
                if (is(p)) update(this, p, dt);
            }
        return out;
    };
    P.ai = function (p, ...a) {
        const r = O.ai.call(this, p, ...a);
        if (
            !is(p) ||
            !p.bot ||
            !p.alive ||
            this.result ||
            busy(this, p) ||
            p.silence23 > 0 ||
            (this.trainingState176?.controls.ai === false &&
                (this.c.training176 === true || this.c.devSandbox === true))
        )
            return r;
        const s = S(p);
        if (motion(s) || s.think > this.t) return r;
        s.think = this.t + 0.28;
        const list = this.enemies(p, 16).filter(
            u => enemy(this, p, u) && (u.team !== 'N' || p.lane === 'jungle' || u.target === p.id)
        );
        const u = primary(list, p);
        if (!u) return r;
        const [first, second, ultimate] = this.c.heroes[p.hero].skills,
            extra = this.c.heroes[p.hero].extraSkill202;
        const len = d(p, u),
            cast = (i, q = u) => this.skill(p, i, q);
        if (p.hero === 'qiubai') {
            if (hero(u) && len <= ultimate.range && cast(2)) return r;
            if (marked(this, p, u) && cast(1)) return r;
            if (!cast(0) && len <= second.range && (len > second.aiGap || s.slashes.length)) cast(1);
        } else if (p.hero === 'hellagur') {
            if (hero(u) && len <= ultimate.range && !s.banked && cast(1)) return r;
            if (hero(u) && len <= ultimate.range && tiers(this, p) >= ultimate.aiMinHits && cast(2)) return r;
            if (len <= first.range) cast(0);
        } else if (p.hero === 'chongyue') {
            s.empower = s.power > 0;
            if (len <= second.range && cast(1)) return r;
            if (
                len <= first.range + first.punchLength &&
                cast(0, advance(p, direction(p, u), Math.max(0, len - first.punchLength / 2)))
            )
                return r;
            if (hero(u) && len <= ultimate.range && cast(2, advance(p, direction(p, u), ultimate.range))) return r;
            if (len <= extra.range && (!s.fists || s.fists.end < this.t + extra.aiFinishWindow)) cast(3);
        } else {
            if (s.q && (s.count >= first.maxHits || s.q.end < this.t + first.aiFinishWindow) && cast(0)) return r;
            if (!s.q && len <= extra.range && cast(0)) return r;
            if (s.hide > this.t + first.aiHideWindow) return r;
            if (len <= extra.range && cast(3)) return r;
            if (
                hero(u) &&
                len < ultimate.range - ultimate.aiMargin &&
                (!s.smoke || s.smoke.end < this.t + ultimate.aiFinishWindow) &&
                cast(2)
            )
                return r;
            if (len > second.aiMinRange && len <= second.range + second.aiPursuitMargin) cast(1);
        }
        return r;
    };
    function view(m, p, visible) {
        const s = S(p),
            c = smokeOf(m, p),
            left = end => Math.max(0, (end || 0) - m.t);
        return {
            extraLv: rank(m, p, 3),
            extraCd: s.extraCd,
            charges: s.charges,
            chargeCd: s.recharge,
            count: s.count,
            activeQ: left(s.q?.end),
            activeE: left(s.fists?.end || s.block),
            activeR: left(c?.end || s.snow?.end || s.grab?.end || s.volley?.end),
            power: s.power,
            powerMax: p.hero === 'chongyue' ? p.maxHp * talent(m, p).reserveMaxHealthRatio : 0,
            empower: s.empower,
            smoke: c ? { x: c.x, z: c.z, r: def(m, p, 2).range } : null,
            slashes: slashes(s),
            marks: [...s.marks]
                .filter(([u]) => visible.has(u.id))
                .map(([u, x]) => ({ id: u.id, n: x.n, remaining: left(x.end) })),
            blind: left(p.blindUntil250),
            shield: s.shield?.left || 0,
            newMoon: !!s.banked,
            counter: left(s.counter),
            slashesReady: p.hero === 'hellagur' ? s.peaks.reduce((n, v, i) => (v > m.t + EPS ? i + 2 : n), 1) : 0,
            concealed: p.hero === 'crownslayer' && concealed(m, p),
        };
    }
    P.snapshot = function (team, ...a) {
        const snap = O.snapshot.call(this, team, ...a);
        const visible = new Set(snap.units.map(u => u.id)),
            players = new Map(this.players.map(p => [p.id, p]));
        for (const row of snap.units) {
            if (row.kind !== 'hero') continue;
            const p = players.get(row.id);
            if (!p) continue;
            if (is(p)) {
                const data = view(this, p, visible);
                if (data.smoke && (!team || p.team === team))
                    data.canMigrate = !!S(p).smoke.migrate && !BRUSH9.at(this.map, p);
                row.op250 = data;
                if (data.shield) row.shield = (row.shield || 0) + data.shield;
            } else if (blind(this, p)) row.op250 = { blind: p.blindUntil250 - this.t };
        }
        // An enemy in vision can see a smoke field even while its owner is hidden.
        // Relay only its centre/radius, never the hidden player ID or position.
        if (team) {
            const witness = snap.units.find(u => u.team === team && hero(u));
            if (witness)
                for (const p of this.players) {
                    if (p.team === team || visible.has(p.id)) continue;
                    const field = smokeOf(this, p);
                    if (!field || !snap.vision.some(src => withinSight(src, field))) continue;
                    (witness.smokeAreas250 ??= []).push({ x: field.x, z: field.z, r: def(this, p, 2).range });
                }
        }
        return snap;
    };
})(Match);
