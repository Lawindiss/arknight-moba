(function installMon3tr170(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of [
        'stats',
        'heal',
        'damage',
        'tick',
        'snapshot',
        'visionSources',
        'ai',
        'skill',
        'attack',
        'return23',
        'cool23',
        'grantM3Shield149w',
        'move',
        'navigate',
        'intent',
        'control23',
        'air149y',
    ])
        O[k] = P[k];
    const is = p => p?.hero === 'mon3tr',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        cl = (v, a, b) => Math.max(a, Math.min(b, v)),
        building = u => ['tower', 'base'].includes(u?.kind),
        rank = (p, i) => cl(p.skillLv?.[i] || 1, 1, i === 2 ? 3 : 5);
    const protocol = m => m.c.heroes.mon3tr.mechanics170 ?? {},
        medicalRange = m => protocol(m).medicalRange ?? m.c.heroes.mon3tr.range;
    const capacity = m => protocol(m).energy ?? 100,
        maxCharges = m => SkillKit.slot(m, 'mon3tr', 1).charges ?? 2;
    const protocolCooldown = (m, p, i, meltdown) => {
        const sk = SkillKit.slot(m, p, i),
            lv = rank(p, i),
            series = meltdown && i < 2 ? sk.meltdownCooldowns : sk.cooldowns;
        const base =
            i === 2
                ? 6 - (lv - 1)
                : !meltdown
                  ? (i === 0 ? 8 : 18) - (lv - 1)
                  : i === 0
                    ? 6 - 0.5 * (lv - 1)
                    : 12 - (lv - 1);
        return cd(p, series?.[lv - 1] ?? base);
    };
    const attackBonus = (m, p) => {
        const sk = SkillKit.slot(m, p, 1);
        return (sk.attackBonus ?? 0.08) + (sk.attackBonusPerRank ?? 0.02) * (rank(p, 1) - 1);
    };
    const movement = (m, s, sk, amount) => {
        s.moveUntil = m.t + (sk.moveDuration ?? 2);
        s.moveAmount = sk.moveSpeedFlat ?? amount;
    };
    const speedBonus = (m, p, s) =>
        s.qAsUntil > m.t
            ? (SkillKit.slot(m, p, 0).attackSpeedRatio ?? 0.42)
            : (SkillKit.talent(m, p).attackSpeedRatio ?? 0.15);
    const formTier = (thresholds, value) =>
        thresholds.reduce((tier, threshold, i) => (value >= threshold ? i : tier), 0);
    const decayTime = (m, hp) => {
        const perSecond = protocol(m).bodyDecay ?? 50;
        return perSecond > 0 ? hp / perSecond : 1e9;
    };
    const state = (m, p) =>
        p.mon3tr170 ||
        (p.mon3tr170 = {
            mode: 'medical',
            energy: capacity(m),
            marks: 0,
            markUntil: 0,
            medCd: [0, 0],
            meltQ: 0,
            eCharges: maxCharges(m),
            eRecharge: 0,
            rCd: 0,
            switchAt: -99,
            penalty: false,
            bonus: 0.0,
            body: null,
            storedBody: null,
            back: null,
            healAt: {},
            chainAt: -99,
            asUntil: 0,
            qAsUntil: 0,
            asRate: 0,
            moveUntil: 0,
            moveAmount: 0,
            life: 0,
            dead: false,
        });
    const bonusHP = (m, p) => {
        const b = m.base149k(p);
        return Math.max(0, (state(m, p).baseMaxHp || p.maxHp) - (b.hp || 0) - (b.hpPer || 0) * (p.level - 1));
    };
    const bonusAD = (m, p) => {
        const b = m.base149k(p);
        return Math.max(0, p.ad - (b.ad || 0) - (b.adPer || 0) * (p.level - 1));
    };
    const cd = (p, base) => (base * 100) / (100 + Math.max(0, p.haste || 0));
    const meltRange = m => protocol(m).meltdownRange ?? 4.5;
    P.mon3trAttackRange = function (p) {
        return p.mon3tr170?.mode === 'meltdown' ? meltRange(this) : medicalRange(this);
    };
    const switching = (m, p) => is(p) && p.alive && (state(m, p).transitionUntil188 || 0) > m.t + 1e-8;
    registerCastMoveLock(['mon3tr'], switching);
    function beginSwitch(m, p, kind) {
        const s = state(m, p);
        s.transition188 = kind;
        s.transitionUntil188 =
            m.t +
            (kind === 'enter'
                ? (SkillKit.slot(m, p, 2).enterDuration ?? 2 / 3)
                : (SkillKit.slot(m, p, 2).returnDuration ?? 5 / 6));
        p.dest = null;
        p.path = null;
        p.input = { x: 0, z: 0 };
        p.target = null;
        p.attackUntil = 0;
        p.attackMoveUntil153 = 0;
        m.state23(p).attackSeq = (m.state23(p).attackSeq || 0) + 1;
        p.anim = 'skill';
        p.animUntil = s.transitionUntil188;
    }
    P.move = function (p, ...a) {
        return switching(this, p) ? false : O.move.call(this, p, ...a);
    };
    P.navigate = function (p, ...a) {
        return switching(this, p) ? false : O.navigate.call(this, p, ...a);
    };
    P.intent = function (id, c, ...a) {
        const p = this.players.find(u => u.id === id);
        if (
            switching(this, p) &&
            ['move', 'moveTo', 'attack', 'skill', 'recall', 'heal', 'summon', 'item160'].includes(c?.type)
        )
            return false;
        return O.intent.call(this, id, c, ...a);
    };
    P.control23 = function (u, ...a) {
        return switching(this, u) ? false : O.control23.call(this, u, ...a);
    };
    P.air149y = function (p, u, ...a) {
        return switching(this, u) ? false : O.air149y.call(this, p, u, ...a);
    };
    const body = (m, p) => m.units.find(u => u.id === state(m, p).body && u.alive && u.mon3trBody170);
    const ally = (p, u) =>
        !!u?.alive &&
        u.team === p.team &&
        ['hero', 'minion', 'summon', 'construct', 'sentry'].includes(u.kind) &&
        !u.chess23 &&
        !u.nearlSun167;
    const enemy = (p, u) =>
        !!u?.alive &&
        u.team !== p.team &&
        !u.chess23 &&
        !building(u) &&
        ['hero', 'minion', 'camp', 'crab', 'summon', 'construct', 'sentry'].includes(u.kind);
    const event = (m, p, action, pt = p, extra = {}) =>
        m.emit({
            type: 'm3Protocol170',
            from: p.id,
            hero: 'mon3tr',
            action,
            x: pt.x,
            z: pt.z,
            ox: p.x,
            oz: p.z,
            mode: state(m, p).mode,
            ...extra,
        });
    function expireArmor(m, p) {
        if (!is(p)) return;
        const s = p.timeEnd159F;
        if (!s?.until || s.until > m.t + 1e-8) return;
        s.until = 0;
        if (Number.isFinite(s.restoreHp)) {
            if (Number.isFinite(s.x) && Number.isFinite(s.z)) {
                p.x = s.x;
                p.z = s.z;
            }
            p.stun = p.slow = p.root23 = 0;
            p.anim = 'idle';
            p.hp = Math.max(1, Math.round(p.maxHp * s.restoreHp));
            p.mp = Math.max(p.mp || 0, Math.round(p.maxMp * (s.restoreMp || 0)));
            m.emit({
                type: 'relic159F',
                kind: 'reviveEnd',
                from: p.id,
                to: p.id,
                hero: p.hero,
                team: p.team,
                x: p.x,
                z: p.z,
                n: p.hp,
            });
        }
    }
    P.skill = function (p, ...args) {
        expireArmor(this, p);
        return O.skill.call(this, p, ...args);
    };
    P.attack = function (p, u, ...args) {
        expireArmor(this, p);
        expireArmor(this, u);
        return O.attack.call(this, p, u, ...args);
    };
    function energy(m, p, n) {
        const s = state(m, p);
        s.energy = cl(s.energy + n, 0, capacity(m));
        if (s.mode === 'meltdown' && s.energy < (SkillKit.slot(m, p, 2).lowEnergyThreshold ?? 30)) s.penalty = true;
    }
    function sync(m, p) {
        const s = state(m, p);
        if (s.body && !body(m, p)) s.body = null;
        if (s.mode === 'meltdown') {
            p.buffs.mon3tr2 = { ...(p.buffs.mon3tr2 || {}), t: 1e8, duration: 1e8, back: s.back, protocol170: true };
            delete p.buffs.mon3tr2.slot;
            p.skillCd = [s.meltQ, s.eCharges > 0 ? 0 : s.eRecharge, s.rCd];
            p.range = meltRange(m);
        } else {
            delete p.buffs.mon3tr2;
            p.skillCd = [...s.medCd, s.rCd];
            p.range = medicalRange(m);
        }
        p.resource170 = { name: '重构能量', value: s.energy, max: capacity(m) };
    }
    P.mon3trState170 = function (p) {
        return state(this, p);
    };
    P.mon3trBody170 = function (p, point, restoring = false) {
        const s = state(this, p),
            old = body(this, p);
        if (old) old.alive = false;
        const q = this.nav.resolve(point.x, point.z),
            n = Math.max(1, (this.hexNativeAttribute208?.(p, 'maxHp') ?? p.maxHp) * (protocol(this).bodyHP ?? 0.45)),
            u = this.add({
                id: 'm3body170_' + ++this.seq,
                kind: 'construct',
                team: p.team,
                owner: p.id,
                sourceSlot149k: 1,
                x: q.x,
                z: q.z,
                maxHp: n,
                hp: n,
                armor: 0,
                mr: 0,
                ad: 0,
                range: 0,
                atkCd: 99,
                cd: 99,
                speed: 0,
                buffs: {},
                mon3trBody170: true,
                chess23: false,
                created23: this.t,
                expires23: 1e9,
                bodyInitial170: n,
                bodyDuration170: decayTime(this, n),
                noBounty149f: true,
                respawn: 0,
            });
        s.body = u.id;
        s.storedBody = null;
        event(this, p, 'deploy', u, { body: u.id, restoring });
        return u;
    };
    P.mon3trChain170 = function (p, target, n, q = false) {
        const s = state(this, p),
            seen = new Set([target.id]),
            nondecay = target === p || target.mon3trBody170,
            a = SkillKit.talent(this, p),
            sk = SkillKit.slot(this, p, 0),
            limit = q ? (sk.maxHealTargets ?? 4) : (a.maxHealTargets ?? 3);
        let cur = target,
            amount = n;
        if (q) s.qNodes = [{ x: target.x, z: target.z }];
        this.m3ChainDepth170 = (this.m3ChainDepth170 || 0) + 1;
        try {
            for (let i = 1; i < limit; i++) {
                const next = this.units
                    .filter(
                        u =>
                            ally(p, u) &&
                            !seen.has(u.id) &&
                            D(cur, u) <= (protocol(this).jumpRange ?? 7) &&
                            (!q || this.t - (s.healAt[u.id] ?? -99) >= (sk.healInterval ?? 0.2) - 1e-8)
                    )
                    .sort(
                        (a, b) =>
                            a.hp / a.maxHp - b.hp / b.maxHp ||
                            D(cur, a) - D(cur, b) ||
                            String(a.id).localeCompare(String(b.id))
                    )[0];
                if (!next) break;
                if (!nondecay) amount = Math.max(0, amount - (a.healDecay ?? 25));
                if (amount <= 0) break;
                seen.add(next.id);
                if (q) {
                    s.healAt[next.id] = this.t;
                    s.qNodes.push({ x: next.x, z: next.z });
                }
                const prev = this.m3Q170;
                this.m3Q170 = q;
                try {
                    this.heal(next, amount, p, 'ability', 0);
                } finally {
                    this.m3Q170 = prev;
                }
                event(this, p, 'healLink', next, { to: next.id, fromUnit: cur.id, q });
                this.fx23(p, 0, next, 'v23heal', { ox: cur.x, oz: cur.z, m3Protocol170: true });
                cur = next;
            }
        } finally {
            this.m3ChainDepth170--;
        }
    };
    P.heal = function (u, n, source = u, kind = 'ability', ...args) {
        expireArmor(this, u);
        expireArmor(this, source);
        const m3 = is(source) && source.alive && ally(source, u),
            q = m3 && !!this.m3Q170 && kind === 'ability',
            s = m3 ? state(this, source) : null;
        if (q && !this.m3ChainDepth170) {
            if (this.t - (s.healAt[u.id] ?? -99) < (SkillKit.slot(this, source, 0).healInterval ?? 0.2) - 1e-8)
                return 0;
            s.healAt[u.id] = this.t;
        }
        const out = O.heal.call(this, u, n, source, kind, ...args) || 0;
        if (!m3 || !(out > 0)) return out;
        if (s.mode === 'medical' && !['fountain', 'itemRegen'].includes(kind)) {
            const r = SkillKit.slot(this, source, 2),
                cost = u === source ? (r.selfHealPerEnergy ?? 15) : (r.allyHealPerEnergy ?? 10);
            if (cost > 0) energy(this, source, out / cost);
        }
        if (u === source || u.mon3trBody170) {
            s.asUntil = this.t + (SkillKit.talent(this, source).attackSpeedDuration ?? 10);
            if (q) s.qAsUntil = s.asUntil;
            s.asRate = speedBonus(this, source, s);
        }
        if (!this.m3ChainDepth170 && !['fountain', 'itemRegen'].includes(kind)) {
            s.chainAt = this.t;
            if (q) s.healAt[u.id] = this.t;
            this.mon3trChain170(source, u, n, q);
        }
        return out;
    };
    P.stats = function (p) {
        const s = is(p) ? state(this, p) : null,
            saved = s?.mode === 'meltdown' ? p.hp : null,
            out = O.stats.call(this, p);
        if (!p?.alive && p?.kind !== 'hero') return out;
        if (s) {
            s.baseMaxHp = p.maxHp;
            if (s.mode === 'meltdown') {
                p.maxHp = Math.round(p.maxHp * (1 + s.bonus));
                if (Number.isFinite(saved)) p.hp = Math.min(saved, p.maxHp);
            }
            delete p.m3HpAd1517;
            const b = body(this, p);
            if (b) {
                const lv = rank(p, 1),
                    resist = SkillKit.slot(this, p, 1).resistBonus?.[lv - 1] ?? 8 + 4 * (lv - 1);
                p.armor += resist;
                p.mr += resist;
            }
            if (s.asUntil > this.t) {
                s.asRate = speedBonus(this, p, s);
                p.as *= 1 + s.asRate;
            }
            if (s.moveUntil > this.t) p.speed += s.moveAmount || 0;
            p.atkCd = 1 / Math.max(0.25, p.as);
            p.range = this.mon3trAttackRange(p);
        }
        let gain = s && body(this, p) ? attackBonus(this, p) : 0;
        for (const u of this.units || [])
            if (u.mon3trBody170 && u.alive && u.team === p.team && D(u, p) <= (protocol(this).auraRange ?? 7)) {
                const owner = this.players?.find(x => x.id === u.owner);
                if (owner) gain = Math.max(gain, attackBonus(this, owner));
            }
        if (gain > 0) p.ad *= 1 + gain;
        return out;
    };
    P.mon3trExit170 = function (p, reason = 'manual') {
        const s = state(this, p);
        if (s.mode !== 'meltdown' || !p.alive) return false;
        const back = s.back,
            restore = s.storedBody;
        s.mode = 'medical';
        s.life++;
        s.bonus = 0;
        if (reason === 'energy' || s.energy <= 1e-8) s.penalty = false;
        s.switchAt = this.t;
        beginSwitch(this, p, 'return');
        s.rCd = Math.max(s.rCd, protocolCooldown(this, p, 2, false));
        delete p.buffs.mon3tr2;
        this.stats(p);
        if (back) {
            const q = this.nav.resolve(back.x, back.z);
            p.x = q.x;
            p.z = q.z;
            p.dest = null;
            p.path = null;
            p.input = { x: 0, z: 0 };
        }
        if (reason !== 'manual') {
            s.medCd[0] = 0;
            s.meltQ = 0;
            if (restore) this.mon3trBody170(p, restore, true);
            else {
                const existing = body(this, p);
                if (existing) {
                    existing.hp = existing.maxHp;
                    existing.created23 = this.t;
                }
            }
            const r = SkillKit.slot(this, p, 2),
                tier = formTier(r.returnLevels ?? [1, 6, 11, 16], p.level);
            if (reason === 'blood') s.invulnerableUntil = this.t + (r.returnInvulnerability ?? 1);
            const value =
                (r.returnHealBase ?? [80, 120, 160, 200])[tier] +
                bonusHP(this, p) * (r.returnBonusHealthRatio ?? 0.03) +
                (p.ap || 0) * (r.returnApRatio ?? 0.5);
            for (const u of this.units.filter(u => ally(p, u) && D(p, u) <= (r.returnRadius ?? 7)))
                this.heal(u, value, p, 'ability', 2);
        }
        s.storedBody = null;
        s.back = null;
        sync(this, p);
        this.fx23(p, 2, p, 'skill', { m3FxStage149i: 'return', m3Protocol170: true });
        event(this, p, 'return', p, { reason, invulnerable: reason === 'blood' });
        return true;
    };
    P.return23 = function (p) {
        return is(p) ? this.mon3trExit170(p, 'manual') : O.return23.call(this, p);
    };
    P.grantM3Shield149w = function (p) {
        return is(p) ? 0 : O.grantM3Shield149w.call(this, p);
    };
    P.m3Heal41 = function () {
        return false;
    };
    P.cool23 = function (p, i) {
        if (!is(p)) return O.cool23.call(this, p, i);
        return protocolCooldown(this, p, i, state(this, p).mode === 'meltdown');
    };
    P.mon3trSkill170 = function (p, i, point) {
        if (
            this.m3AIBlock170 === p.id ||
            switching(this, p) ||
            !p.alive ||
            p.stun > 0 ||
            p.silence23 > 0 ||
            p.air149y?.until > this.t ||
            p.timeEnd159F?.until > this.t ||
            p.shop160?.stasis > this.t ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !p.skillLv[i]
        )
            return false;
        const s = state(this, p),
            r = rank(p, i),
            sk = SkillKit.slot(this, p, i),
            form = SkillKit.slot(this, p, 2),
            mech = protocol(this);
        point = point && Number.isFinite(point.x) && Number.isFinite(point.z) ? point : p;
        if (i === 2) {
            if (s.rCd > 1e-8 || this.t - s.switchAt < (form.switchInterval ?? 1) - 1e-8) return false;
            if (s.mode === 'meltdown') return this.mon3trExit170(p, 'manual');
            if (s.energy <= 0) return false;
            const b = body(this, p),
                tier = formTier(form.energyThresholds ?? [0, 40, 70, 100], s.energy);
            s.back = { x: p.x, z: p.z };
            s.storedBody = b ? { x: b.x, z: b.z } : null;
            s.mode = 'meltdown';
            s.bonus = (form.maxHealthBonuses ?? [0.08, 0.15, 0.25, 0.4])[tier];
            s.penalty = s.penalty || s.energy < (form.lowEnergyThreshold ?? 30);
            s.switchAt = this.t;
            beginSwitch(this, p, 'enter');
            s.rCd = this.cool23(p, 2);
            s.life++;
            movement(this, s, form, 0.4);
            this.fx23(p, 2, p, 'skill', {
                m3FxStage149i: 'begin',
                m3Token149i: b?.id,
                m3Dest149i: b ? { x: b.x, z: b.z } : null,
                m3Protocol170: true,
            });
            if (b) {
                const dest = this.nav.resolve(b.x, b.z);
                p.x = dest.x;
                p.z = dest.z;
                b.alive = false;
                s.body = null;
            }
            this.stats(p);
            const amount = (form.enterHealRatios ?? [0.06, 0.12, 0.18, 0.3])[tier] * s.baseMaxHp;
            this.heal(p, amount, p, 'ability', 2);
            this.fx23(p, 2, p, 'skill', { m3FxStage149i: 'arrive', m3Protocol170: true });
            event(this, p, 'arrive', p, { back: s.back });
        } else if (s.mode === 'medical') {
            const b = body(this, p);
            if (i === 1 && b) {
                b.alive = false;
                s.body = null;
                s.medCd[1] = Math.max(
                    0,
                    s.medCd[1] - this.cool23(p, 1) * (this.c.heroes.mon3tr.mechanics170?.recallRefund ?? 0.8)
                );
                event(this, p, 'recall', b, { body: b.id });
            } else {
                if (s.medCd[i] > 1e-8) return false;
                if (i === 0) {
                    const target = this.units
                        .filter(u => ally(p, u) && D(p, u) <= (mech.qRange ?? sk.range ?? 13) + 1e-8)
                        .sort((a, b) => D(a, point) - D(b, point) || a.hp / a.maxHp - b.hp / b.maxHp)[0];
                    if (!target || this.t - (s.healAt[target.id] ?? -99) < (sk.healInterval ?? 0.2) - 1e-8)
                        return false;
                    const n =
                            (sk.healBase?.[r - 1] ?? 60 + 35 * (r - 1)) +
                            bonusHP(this, p) * (sk.healBonusHealthRatio ?? 0.015) +
                            (p.ap || 0) * (sk.healApRatio ?? 0.4),
                        prior = this.m3Q170;
                    this.m3Q170 = true;
                    try {
                        const gained = this.heal(target, n, p, 'ability', 0);
                        if (!(gained > 0)) {
                            s.chainAt = this.t;
                            s.healAt[target.id] = this.t;
                            this.mon3trChain170(p, target, n, true);
                        }
                    } finally {
                        this.m3Q170 = prior;
                    }
                    const foes = this.units
                            .filter(
                                u =>
                                    enemy(p, u) && (s.qNodes || [target]).some(at => D(u, at) <= (mech.jumpRange ?? 7))
                            )
                            .sort((a, b) => D(a, target) - D(b, target))
                            .slice(0, sk.maxDamageTargets ?? 3),
                        slow = sk.slowRatio ?? 0.15,
                        duration = sk.slowDuration ?? 1;
                    for (const u of foes) {
                        this.damage(
                            p,
                            u,
                            (sk.damage?.[r - 1] ?? 50 + 30 * (r - 1)) + (p.ap || 0) * (sk.damageApRatio ?? 0.3),
                            true,
                            false,
                            0
                        );
                        if (u.alive) {
                            u.slow = Math.max(u.slow || 0, duration);
                            u.slowPct23 = Math.max(u.slowPct23 || 0, slow);
                            this.recordHeroDebuff170?.(p, u, duration, slow);
                        }
                        this.fx23(p, 0, u, 'v23heal', { ox: target.x, oz: target.z, m3Protocol170: true });
                    }
                    event(this, p, 'q', target, { to: target.id });
                    this.fx23(p, 0, target, 'skill', { m3Protocol170: true });
                    this.fx23(p, 0, target, 'v23heal', { m3Protocol170: true });
                } else {
                    const d = D(p, point) || 1,
                        at = {
                            x: p.x + ((point.x - p.x) / d) * Math.min(d, mech.bodyRange ?? sk.range ?? 11),
                            z: p.z + ((point.z - p.z) / d) * Math.min(d, mech.bodyRange ?? sk.range ?? 11),
                        },
                        u = this.mon3trBody170(p, at);
                    this.fx23(p, 1, u, 'skill', { m3Token149i: u.id, m3Protocol170: true });
                }
                s.medCd[i] = this.cool23(p, i);
            }
            movement(this, s, form, 0.4);
        } else if (i === 0) {
            const cost = sk.energyCost ?? 15,
                max = sk.maxStacks ?? 3;
            if (s.meltQ > 1e-8 || s.energy < cost) return false;
            energy(this, p, -cost);
            const depleted = s.energy <= 1e-8,
                overload = s.marks >= max && s.markUntil > this.t,
                dx = point.x - p.x,
                dz = point.z - p.z,
                d = Math.hypot(dx, dz) || 1,
                base =
                    (sk.biteDamage?.[r - 1] ?? 70 + 40 * (r - 1)) +
                    bonusAD(this, p) * (sk.biteBonusAdRatio ?? 0.6) +
                    (p.ap || 0) * (sk.biteApRatio ?? 0.4);
            let hits = 0;
            for (const u of this.units.filter(u => enemy(p, u))) {
                const ux = u.x - p.x,
                    uz = u.z - p.z,
                    len = Math.hypot(ux, uz),
                    cos = len > 1e-8 ? (ux * (dx / d) + uz * (dz / d)) / len : 1;
                if (
                    len > (overload ? (mech.overloadRange ?? 5.1) : (mech.biteRange ?? 5)) + 1e-8 ||
                    (!overload && cos < Math.cos((Math.PI * (sk.biteAngle ?? 120)) / 360))
                )
                    continue;
                const before = u.hp,
                    shield = u.shield || 0;
                this.damage(
                    p,
                    u,
                    base *
                        (overload
                            ? (sk.overloadMultiplier ?? 1.5)
                            : cos >= Math.cos((Math.PI * (sk.centerAngle ?? 40)) / 360)
                              ? (sk.centerMultiplier ?? 1.2)
                              : 1),
                    false,
                    true,
                    0
                );
                if (u.hp < before || (u.shield || 0) < shield) {
                    hits++;
                    if (overload && u.alive) this.air149y?.(p, u, sk.airborneDuration ?? 0.75);
                }
            }
            if (overload) {
                s.marks = 0;
                s.markUntil = 0;
            } else if (hits) {
                s.marks = Math.min(max, s.marks + hits);
                s.markUntil = this.t + (sk.markDuration ?? 5);
            }
            s.meltQ = this.cool23(p, 0);
            this.fx23(p, 2, point, 'attack', {
                m3Protocol170: true,
                protocolAction170: overload ? 'overload' : 'bite',
            });
            event(this, p, overload ? 'overload' : 'bite', point);
            if (depleted || s.energy <= 1e-8) this.mon3trExit170(p, 'energy');
        } else {
            const cost = sk.energyCost ?? 20,
                range = mech.dashRange ?? 7,
                slow = (sk.slowRatio ?? 0.3) + (sk.slowPerRank ?? 0.05) * (r - 1),
                duration = sk.slowDuration ?? 1.5;
            if (s.eCharges <= 0 || s.energy < cost) return false;
            energy(this, p, -cost);
            const depleted = s.energy <= 1e-8;
            s.eCharges--;
            if (s.eRecharge <= 0) s.eRecharge = this.cool23(p, 1);
            const start = { x: p.x, z: p.z },
                d = D(p, point) || 1,
                at = { x: p.x + ((point.x - p.x) / d) * range, z: p.z + ((point.z - p.z) / d) * range };
            this.dash23(p, at, range, true);
            const end = { x: p.x, z: p.z };
            for (const u of this.units.filter(u => enemy(p, u))) {
                const vx = end.x - start.x,
                    vz = end.z - start.z,
                    l = vx * vx + vz * vz,
                    t = l ? cl(((u.x - start.x) * vx + (u.z - start.z) * vz) / l, 0, 1) : 0;
                if (Math.hypot(u.x - start.x - vx * t, u.z - start.z - vz * t) > (sk.width ?? 3) / 2) continue;
                this.damage(
                    p,
                    u,
                    (sk.dashDamage?.[r - 1] ?? 80 + 40 * (r - 1)) + (p.ap || 0) * (sk.dashApRatio ?? 0.6),
                    false,
                    true,
                    1
                );
                if (u.alive) {
                    u.slow = Math.max(u.slow || 0, duration);
                    u.slowPct23 = Math.max(u.slowPct23 || 0, slow);
                    this.recordHeroDebuff170?.(p, u, duration, slow);
                }
            }
            movement(this, s, sk, 0.5);
            this.fx23(p, 2, p, 'skill', {
                m3FxStage149i: 'arrive',
                m3Protocol170: true,
                protocolAction170: 'dash',
                ox: start.x,
                oz: start.z,
            });
            event(this, p, 'dash', p, { ox: start.x, oz: start.z });
            if (s.energy <= 0) this.mon3trExit170(p, 'energy');
        }
        this.state23(p).seq++;
        p.anim = i === 2 ? 'skill' : 'attack';
        p.animUntil = i === 2 ? s.transitionUntil188 : this.t + 0.35;
        this.cancelRecall(p, '施法');
        sync(this, p);
        this.stats(p);
        return true;
    };
    P.mon3trAttack170 = function (p, u) {
        const s = state(this, p);
        if (
            switching(this, p) ||
            !p.alive ||
            p.cd > 0 ||
            p.stun > 0 ||
            p.disarm23 > 0 ||
            p.timeEnd159F?.until > this.t ||
            p.shop160?.stasis > this.t ||
            p.air149y?.until > this.t ||
            !u?.alive ||
            u.team === p.team ||
            u.chess23 ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) &&
                D(p, u) > this.mon3trAttackRange(p) + 1e-8) ||
            this.attackMovementBlocked153?.(p) ||
            this.schwarzUntargetable149m?.(u)
        )
            return false;
        p.cd = p.atkCd;
        p.anim = 'attack';
        p.animUntil = this.t + 0.4;
        const a = SkillKit.talent(this, p),
            refund = SkillKit.slot(this, p, 2).cooldownRefund ?? 0.5,
            max = maxCharges(this),
            version = s.life,
            mode = s.mode,
            damage =
                mode === 'medical'
                    ? p.ad * (a.medicalAdRatio ?? 0.95) + (p.ap || 0) * (a.medicalApRatio ?? 0.15)
                    : p.ad,
            minimum = a.minimumFlight ?? 0.08,
            flight = mode === 'medical' ? Math.max(minimum, D(p, u) / (a.projectileSpeed ?? 55)) : minimum;
        this.startAttackMovement153?.(p, p.cd);
        this.fx23(p, mode === 'medical' ? -1 : 2, u, 'attack', { to: u.id, m3Protocol170: true, flight40: flight });
        this.pending13.push({
            at: this.t + flight,
            run: () => {
                if (!p.alive || !u.alive || s.life !== version) return;
                const before = u.hp,
                    shield = u.shield || 0,
                    hitSeq188 = this.eventSeq || 0;
                p.basic23 = true;
                try {
                    const oldMode194 = this.mon3trAudioFrame194;
                    this.mon3trAudioFrame194 = { from: p.id, mode };
                    try {
                        this.damage(p, u, damage, mode === 'medical', mode === 'meltdown', null);
                    } finally {
                        this.mon3trAudioFrame194 = oldMode194;
                    }
                } finally {
                    p.basic23 = false;
                }
                if (
                    u.hp < before ||
                    (u.shield || 0) < shield ||
                    this.events.some(
                        e =>
                            e.id > hitSeq188 &&
                            e.type === 'hit' &&
                            e.from === p.id &&
                            e.to === u.id &&
                            ((e.n || 0) > 0 || (e.absorbed171 || 0) > 0)
                    )
                ) {
                    if (mode === 'medical' && u.alive) {
                        u.slow = Math.max(u.slow || 0, a.medicalSlowDuration ?? 1);
                        u.slowPct23 = Math.max(u.slowPct23 || 0, a.medicalSlow ?? 0.05);
                        this.recordHeroDebuff170?.(p, u, a.medicalSlowDuration ?? 1, a.medicalSlow ?? 0.05);
                    }
                    if (mode === 'meltdown') {
                        s.meltQ = Math.max(0, s.meltQ - refund);
                        s.eRecharge = Math.max(0, s.eRecharge - refund);
                        s.medCd = s.medCd.map(v => Math.max(0, v - refund));
                        if (s.eCharges < max && s.eRecharge <= 1e-8) {
                            s.eCharges++;
                            s.eRecharge = s.eCharges < max ? protocolCooldown(this, p, 1, true) : 0;
                        }
                        sync(this, p);
                        event(this, p, 'cooldown', p, { amount: refund });
                    }
                }
            },
        });
        return true;
    };
    P.mon3trKill170 = function (v, source, assist) {
        for (const p of this.players) {
            if (!is(p) || !p.alive || p.team === v.team) continue;
            const credited = this.creditedHero170?.(source, v) || source,
                participated =
                    credited?.id === p.id ||
                    source?.id === p.id ||
                    (Number.isFinite(assist?.[p.id]) && this.t - assist[p.id] <= 10);
            if (participated) {
                const s = state(this, p);
                const max = maxCharges(this);
                s.eCharges = Math.min(max, s.eCharges + (SkillKit.slot(this, p, 1).takedownCharges ?? 1));
                if (s.eCharges === max) s.eRecharge = 0;
                event(this, p, 'charge', p, { charges: s.eCharges });
            }
        }
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...args) {
        expireArmor(this, p);
        expireArmor(this, u);
        if (is(u) && state(this, u).invulnerableUntil > this.t) return;
        const was = !!u?.alive,
            assist = was && u.kind === 'hero' ? { ...(u.damageBy || {}) } : null,
            s = is(p) ? state(this, p) : null,
            proc = !!this.itemProcDepth160 || (slot === 3 && !!this.extra23),
            meltdown = s?.mode === 'meltdown';
        this.m3DeathHandled170 || (this.m3DeathHandled170 = new WeakSet());
        if (was) this.m3DeathHandled170.delete(u);
        const crit = this.critContext1517;
        if (meltdown && !proc && slot === null && !magic && crit?.from === p.id && crit.depth === 0) {
            if (!crit.rolled) {
                crit.rolled = true;
                crit.critical = Math.random() < crit.chance;
                crit.seq = this.critSeq1517 = (this.critSeq1517 || 0) + 1;
            }
            if (crit.critical) n *= crit.multiplier;
        }
        if (meltdown && (!proc || !magic)) {
            trueDmg = true;
            magic = false;
        }
        if (meltdown && s.penalty && !proc && slot !== null && slot !== 3)
            n *= SkillKit.slot(this, p, 2).lowEnergyMultiplier ?? 0.5;
        const hp = u?.hp || 0,
            shield = u?.shield || 0,
            seq = this.eventSeq || 0,
            parent = this.m3DamageFrame170,
            frame = { target: u, from: p, childHit: 0, childShield: 0 };
        this.m3DamageFrame170 = frame;
        let out;
        try {
            out = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args);
        } finally {
            this.m3DamageFrame170 = parent;
        }
        const hits = this.events.filter(e => e.id > seq && e.type === 'hit' && e.from === p?.id && e.to === u?.id),
            hitTotal = hits.length
                ? hits.reduce((a, e) => a + Math.max(0, e.n || 0), 0)
                : u?.kind === 'construct'
                  ? Math.max(0, hp - (u.hp || 0))
                  : 0,
            shieldTotal = Math.max(0, shield - (u?.shield || 0)),
            actual = Math.max(0, hitTotal - frame.childHit) + Math.max(0, shieldTotal - frame.childShield);
        if (s) {
            this.m3DamageTypes170 || (this.m3DamageTypes170 = new WeakMap());
            for (const e of hits) {
                const childType = this.m3DamageTypes170.get(e);
                if (childType) e.damageType160 = childType;
                else {
                    this.m3DamageTypes170.set(e, e.damageType160);
                    if (meltdown && !proc && slot === null && crit?.critical) {
                        e.critical1517 = true;
                        e.critMultiplier1517 = crit.multiplier;
                    }
                }
                settleReplayEvent165(this, e);
            }
        }
        if (parent?.target === u) {
            if (parent.from === p) parent.childHit += hitTotal;
            parent.childShield += shieldTotal;
        }
        if (s && was && actual > 0) {
            const r = SkillKit.slot(this, p, 2);
            energy(
                this,
                p,
                actual *
                    (meltdown
                        ? u.kind === 'hero'
                            ? (r.heroEnergyRatio ?? 0.15)
                            : (r.unitEnergyRatio ?? 0.05)
                        : u.kind === 'minion'
                          ? (r.minionEnergyRatio ?? 0.05)
                          : (r.damageEnergyRatio ?? 0.1))
            );
            if (meltdown && p.alive)
                this.heal(
                    p,
                    actual *
                        (proc
                            ? (r.itemLifesteal ?? 0.1)
                            : u.kind === 'hero'
                              ? (r.heroLifesteal ?? 0.25)
                              : (r.unitLifesteal ?? 0.15)),
                    p,
                    'lifesteal'
                );
        }
        if (was && !u.alive && !this.m3DeathHandled170.has(u)) {
            this.m3DeathHandled170.add(u);
            if (u.kind === 'hero') this.mon3trKill170(u, p, assist);
            if (is(u)) {
                const us = state(this, u);
                us.transitionUntil188 = 0;
                us.transition188 = null;
                us.mode = 'medical';
                us.bonus = 0;
                us.penalty = false;
                us.dead = true;
                us.life++;
                us.back = null;
                us.storedBody = null;
                delete u.buffs.mon3tr2;
                for (const b of this.units.filter(v => v.mon3trBody170 && v.owner === u.id)) b.alive = false;
                us.body = null;
            }
        }
        return out;
    };
    P.tick = function (dt = 0.05) {
        if (this.result) return;
        const before = new Map();
        for (const p of this.players)
            if (is(p)) {
                expireArmor(this, p);
                const s = state(this, p),
                    max = maxCharges(this),
                    e = SkillKit.slot(this, p, 1);
                if (switching(this, p)) {
                    p.anim = 'skill';
                    p.animUntil = s.transitionUntil188;
                } else if (s.transition188) {
                    s.transition188 = null;
                    s.transitionUntil188 = 0;
                }
                before.set(p.id, p.alive);
                s.medCd = s.medCd.map(v => Math.max(0, v - dt));
                s.meltQ = Math.max(0, s.meltQ - dt);
                s.rCd = Math.max(0, s.rCd - dt);
                if (s.eCharges < max) {
                    s.eRecharge -= dt;
                    while (s.eRecharge <= 1e-8 && s.eCharges < max) {
                        s.eCharges++;
                        s.eRecharge = s.eCharges < max ? s.eRecharge + protocolCooldown(this, p, 1, true) : 0;
                    }
                }
                if (this.t >= s.markUntil) {
                    s.marks = 0;
                    s.markUntil = 0;
                }
                if (p.alive) {
                    const b = body(this, p);
                    if (b) {
                        b.hp = Math.max(0, b.hp - (protocol(this).bodyDecay ?? 50) * dt);
                        if (b.hp <= 0) {
                            b.alive = false;
                            s.body = null;
                            event(this, p, 'bodyEnd', b, { reason: 'decay' });
                        } else if (s.mode === 'medical') {
                            s.regenAcc = (s.regenAcc || 0) + dt;
                            const interval = e.regenInterval ?? 1;
                            while (interval > 0 && s.regenAcc >= interval - 1e-8) {
                                s.regenAcc -= interval;
                                this.heal(
                                    p,
                                    bonusHP(this, p) * (e.regenBonusHealthRatio ?? 0.004) +
                                        (p.ap || 0) * (e.regenApRatio ?? 0.05),
                                    p,
                                    'regen'
                                );
                            }
                        }
                    }
                    if (s.mode === 'meltdown' && !(p.timeEnd159F?.until > this.t) && !(p.shop160?.stasis > this.t)) {
                        const r = SkillKit.slot(this, p, 2),
                            threshold = p.maxHp * (r.returnHealthThreshold ?? 0.05),
                            hp = p.hp,
                            loss = p.maxHp * (r.healthCostPerSecond ?? 0.05) * dt;
                        energy(this, p, -(r.energyPerSecond ?? 8) * dt);
                        if (hp > threshold + 1e-8 && hp - loss <= threshold + 1e-8) {
                            p.hp = threshold;
                            this.mon3trExit170(p, 'blood');
                        } else {
                            p.hp = Math.max(0, p.hp - loss);
                            if (p.hp <= 0) {
                                p.hp = 1;
                                this.damage(
                                    {
                                        id: 'm3blood170',
                                        kind: 'environment',
                                        team: p.team === 'A' ? 'E' : 'A',
                                        alive: true,
                                        items: [],
                                        x: p.x,
                                        z: p.z,
                                    },
                                    p,
                                    (p.shield || 0) + 2,
                                    false,
                                    true,
                                    3,
                                    true
                                );
                            } else if (s.energy <= 1e-8) this.mon3trExit170(p, 'energy');
                        }
                    }
                }
                delete p.buffs.m3Regen41;
                sync(this, p);
            }
        const out = O.tick.call(this, dt);
        for (const p of this.players)
            if (is(p)) {
                const s = state(this, p);
                if (!before.get(p.id) && p.alive) {
                    Object.assign(s, {
                        mode: 'medical',
                        energy: capacity(this),
                        marks: 0,
                        penalty: false,
                        bonus: 0,
                        body: null,
                        storedBody: null,
                        back: null,
                        asUntil: 0,
                        qAsUntil: 0,
                        moveUntil: 0,
                        eCharges: maxCharges(this),
                        eRecharge: 0,
                        dead: false,
                        invulnerableUntil: 0,
                        transition188: null,
                        transitionUntil188: 0,
                    });
                    s.life++;
                    this.stats(p);
                    p.hp = p.maxHp;
                }
                sync(this, p);
            }
        return out;
    };
    P.visionSources = function (team) {
        const out = O.visionSources.call(this, team);
        for (const u of this.units)
            if (u.mon3trBody170 && u.alive && u.team === team)
                out.push({
                    x: u.x,
                    z: u.z,
                    r: SkillKit.slot(this, 'mon3tr', 1).vision ?? 12,
                    kind: 'construct',
                    detectR: 0,
                });
        return out;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        this.m3AIBlock170 = p.id;
        try {
            O.ai.call(this, p, dt);
        } finally {
            this.m3AIBlock170 = null;
        }
        if (!p.alive) return;
        const s = state(this, p),
            foes = this.units
                .filter(u => enemy(p, u) && u.kind === 'hero' && D(p, u) <= (protocol(this).qRange ?? 13))
                .sort((a, b) => D(p, a) - D(p, b)),
            friend = this.units
                .filter(u => ally(p, u) && D(p, u) <= (protocol(this).qRange ?? 13) && u.hp < u.maxHp * 0.8)
                .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0];
        if (s.mode === 'medical') {
            if (friend) this.skill(p, 0, friend);
            if (!body(this, p) && foes.length) this.skill(p, 1, p);
            if (foes[0] && D(p, foes[0]) < 8 && s.energy >= 70 && p.hp > p.maxHp * 0.5) this.skill(p, 2, p);
        } else {
            const target = foes[0];
            if (p.hp < p.maxHp * 0.2 || !target) this.skill(p, 2, p);
            else {
                if (D(p, target) <= (protocol(this).overloadRange ?? 5.1)) this.skill(p, 0, target);
                else this.skill(p, 1, target);
            }
        }
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        for (const row of [...out.units, ...out.roster]) {
            const p = SnapshotIndex173.find(this, 'players', row.id);
            if (is(p)) {
                const s = state(this, p);
                row.mon3tr170 = {
                    mode: s.mode,
                    energy: s.energy,
                    marks: s.marks,
                    markUntil: s.markUntil,
                    eCharges: s.eCharges,
                    eRecharge: s.eRecharge,
                    penalty: s.penalty,
                    invulnerableUntil: s.invulnerableUntil || 0,
                    body: s.body,
                    transition188: s.transition188 || null,
                    transitionUntil188: s.transitionUntil188 || 0,
                    medCd: [...s.medCd],
                    meltQ: s.meltQ,
                    rCd: s.rCd,
                };
                row.resource170 = { name: '重构能量', value: s.energy, max: capacity(this) };
                row.range = this.mon3trAttackRange(p);
            }
        }
        for (const row of out.units) {
            const u = SnapshotIndex173.find(this, 'units', row.id);
            if (u?.mon3trBody170)
                Object.assign(row, {
                    mon3trBody170: true,
                    bodyDuration170: u.bodyDuration170,
                    bodyRemaining170: decayTime(this, u.hp),
                    expires23: this.t + decayTime(this, u.hp),
                });
        }
        return out;
    };
})(Match);
