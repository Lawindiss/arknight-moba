(function installViviana196(Match, systems) {
    const P = Match.prototype;
    if (P.vivianaInstalled196) return;
    Object.defineProperty(P, 'vivianaInstalled196', { value: true });
    const O = {};
    for (const k of [
        'stats',
        'skill',
        'attack',
        'intent',
        'move',
        'navigate',
        'damage',
        'equipmentResist160',
        'control23',
        'tick',
        'snapshot',
        'ai',
        'clearLogosProjectiles195',
    ])
        O[k] = P[k];
    const EPS = 1e-7,
        is = p => p?.kind === 'hero' && p.hero === 'viviana',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        pos = p => ({ x: p.x, z: p.z });
    const building = u => ['tower', 'base', 'building', 'construct', 'support1512'].includes(u?.kind);
    const rank = (p, i) => Math.max(0, Math.min(i === 2 ? 3 : 5, Math.trunc(Number(p.skillLv?.[i]) || 0)));
    const cooldown = (p, n) => (n * 100) / (100 + Math.max(-90, Number(p.haste) || 0));
    const blocked = (m, p) =>
        !p?.alive ||
        p.stun > 0 ||
        p.silence23 > 0 ||
        p.suppress23 > 0 ||
        p.air149y?.until > m.t ||
        p.timeEnd159F?.until > m.t ||
        p.shop160?.stasis > m.t;
    const attackBlocked = (m, p) =>
        !p?.alive ||
        p.stun > 0 ||
        p.disarm23 > 0 ||
        p.suppress23 > 0 ||
        p.air149y?.until > m.t ||
        p.timeEnd159F?.until > m.t ||
        p.shop160?.stasis > m.t;
    const S = p =>
        p.viviana196State ||
        (p.viviana196State = {
            life: 1,
            wasAlive: p.alive !== false,
            sequence: 0,
            attackSequence: 0,
            qStacks: 0,
            qUntil: 0,
            q: null,
            eUntil: 0,
            rStacks: 0,
            rUntil: 0,
            shield: null,
            shieldReady: 0,
            enlightenedUntil: 0,
            rCharge: null,
        });
    const live = (p, life) => p?.alive && S(p).life === life;
    function event(m, p, phase, data = {}) {
        m.emit({
            type: 'viviana196',
            phase,
            from: p.id,
            owner: p.id,
            hero: 'viviana',
            team: p.team,
            life: S(p).life,
            serial: S(p).sequence,
            x: p.x,
            z: p.z,
            ...data,
        });
    }
    function legal(m, p, u, range = Infinity, heroOnly = false, vision = true) {
        return !!(
            u?.alive &&
            u.team !== p.team &&
            (!heroOnly || u.kind === 'hero') &&
            !building(u) &&
            !u.chess23 &&
            !m.schwarzUntargetable149m?.(u) &&
            !(u.shop160?.stasis > m.t) &&
            !(u.timeEnd159F?.until > m.t) &&
            (!vision || m.visible(p.team, u)) &&
            D(p, u) <= range + EPS
        );
    }
    function slowRate(m, u) {
        if (!u?.vivianaRSlows196) return 0;
        return Math.max(
            0,
            ...Object.values(u.vivianaRSlows196)
                .filter(v => v.end > m.t + EPS)
                .map(v => v.pct)
        );
    }
    function chargeSlow(m, p, u) {
        const spec = m.c.heroes.viviana.mechanics196;
        const key = 'vivianaSlowProbe196',
            had = Object.prototype.hasOwnProperty.call(u, key),
            prior = u[key],
            ds = m.damageSource160,
            hs = m.heroSource170,
            cs = m.controlSource163;
        let duration = 0;
        // A separate control key reuses the real immunity/tenacity middleware without
        // extending or overwriting the shared slow/slowPct23 clock from other heroes.
        u[key] = 0;
        m.damageSource160 = p;
        m.heroSource170 = p;
        m.controlSource163 = p;
        try {
            m.control23(u, key, SkillKit.slot(m, p, 2).slowDuration);
            duration = Math.max(0, Number(u[key]) || 0);
        } finally {
            if (had) u[key] = prior;
            else delete u[key];
            m.damageSource160 = ds;
            m.heroSource170 = hs;
            m.controlSource163 = cs;
        }
        if (duration > EPS) {
            u.vivianaRSlows196 || (u.vivianaRSlows196 = {});
            u.vivianaRSlows196[p.id] = { pct: spec.r.targetSlow, end: m.t + duration };
            m.recordHeroDebuff170?.(p, u, duration, spec.r.targetSlow);
        }
    }
    function direction(p, point) {
        const d = point && Number.isFinite(point.x) && Number.isFinite(point.z) ? D(p, point) : 0;
        return d > EPS ? { x: (point.x - p.x) / d, z: (point.z - p.z) / d } : { x: 0, z: p.face >= 0 ? 1 : -1 };
    }
    function cone(origin, dir, u, radius, angle) {
        const d = D(origin, u);
        if (d > radius + EPS) return false;
        if (d < EPS) return true;
        return ((u.x - origin.x) * dir.x + (u.z - origin.z) * dir.z) / d >= Math.cos((angle * Math.PI) / 360) - EPS;
    }
    function landed(m, p, u, hp, shield, seq) {
        return (
            u.hp < hp - EPS ||
            (u.shield || 0) < shield - EPS ||
            m.events.some(
                e =>
                    e.id > seq &&
                    e.type === 'hit' &&
                    e.from === p.id &&
                    e.to === u.id &&
                    (e.n > 0 || e.absorbed171 > 0)
            )
        );
    }
    function hardStopAttack(m, p) {
        if (p.attack188?.phase === 'windup') {
            p.attack188.phase = 'cancelled';
            p.cd = 0;
        }
        p.attack188 = null;
        p.attackMoveUntil153 = 0;
        p.target = null;
        p.attackUntil = 0;
        p.autoAttackChase200 = null;
        p.pendingAutoAttack199 = null;
        p.explicitAttack194 = null;
        const ds = m.state23?.(p);
        if (ds) ds.attackSeq = (ds.attackSeq || 0) + 1;
    }
    function endShield(m, p, reason) {
        const s = S(p);
        if (!s.shield) return;
        s.shield = null;
        event(m, p, 'shieldEnd', { reason });
    }
    function shield(m, p, g) {
        const spec = m.c.heroes.viviana.mechanics196;
        const s = S(p);
        if (g.shieldCommitted || s.shieldReady > m.t + EPS) return;
        g.shieldCommitted = true;
        let index = 0;
        for (let i = 1; i < spec.passive.cooldownLevels.length; i++)
            if (p.level >= spec.passive.cooldownLevels[i]) index = i;
        const fx = m.items160?.(p)?.fx || {},
            amount =
                p.maxHp * spec.passive.shieldRatio * (1 + (m.itemHealPower160?.(p) || 0)) * (1 + (fx.spirit || 0));
        const n = m.shieldAmountFang1511 ? m.shieldAmountFang1511(p, amount) : amount;
        s.shield = { value: n, max: n, end: m.t + spec.passive.duration };
        s.shieldReady = m.t + spec.passive.cooldowns[index];
        event(m, p, 'shieldStart', {
            value: n,
            duration: spec.passive.duration,
            cooldown: spec.passive.cooldowns[index],
            castId: g.id,
        });
    }
    function addRStack(m, p, add = true) {
        const spec = m.c.heroes.viviana.mechanics196;
        if (!rank(p, 2)) return;
        const s = S(p);
        if (s.rUntil <= m.t + EPS) s.rStacks = 0;
        if (add) s.rStacks = Math.min(spec.r.stackMaximum, s.rStacks + 1);
        s.rUntil = m.t + spec.r.stackDuration[rank(p, 2) - 1];
        m.stats(p);
        event(m, p, 'stacks', { kind: 'r', stacks: s.rStacks, duration: spec.r.stackDuration[rank(p, 2) - 1] });
    }
    function commitBasic(m, p, u, g) {
        const spec = m.c.heroes.viviana.mechanics196;
        const s = S(p);
        if (!g.stackCommitted) {
            g.stackCommitted = true;
            if (rank(p, 0)) {
                s.qStacks = s.qUntil > m.t + EPS ? s.qStacks : 0;
                s.qStacks = Math.min(spec.q.maximumStacks, s.qStacks + 1);
                s.qUntil = m.t + spec.q.stackDuration;
                event(m, p, 'stacks', { kind: 'q', stacks: s.qStacks, duration: spec.q.stackDuration, castId: g.id });
            }
            addRStack(m, p);
        }
        if (u.kind === 'hero') shield(m, p, g);
    }
    function endCharge(m, p, reason, refund = true) {
        const spec = m.c.heroes.viviana.mechanics196;
        const s = S(p),
            c = s.rCharge;
        if (!c) return false;
        s.rCharge = null;
        const target = m.players.find(u => u.id === c.target);
        if (target?.vivianaRSlows196) {
            delete target.vivianaRSlows196[p.id];
            if (!Object.keys(target.vivianaRSlows196).length) delete target.vivianaRSlows196;
        }
        if (refund && p.alive) p.mp = Math.min(p.maxMp, p.mp + spec.r.mana * spec.r.cancelRefund);
        p.skillCd[2] = reason === 'released' ? cooldown(p, spec.r.cd[c.rank - 1]) : spec.r.cancelCooldown;
        event(m, p, 'rEnd', {
            serial: c.serial,
            reason,
            refunded: refund && p.alive ? spec.r.mana * spec.r.cancelRefund : 0,
        });
        return true;
    }
    function death(m, p) {
        const s = S(p);
        if (!s.wasAlive) return;
        s.wasAlive = false;
        endCharge(m, p, 'death', false);
        if (s.q) event(m, p, 'qEnd', { serial: s.q.serial, reason: 'death' });
        s.q = null;
        s.qStacks = 0;
        s.qUntil = 0;
        s.eUntil = 0;
        s.rStacks = 0;
        s.rUntil = 0;
        s.enlightenedUntil = 0;
        delete p.vivianaRSlows196;
        endShield(m, p, 'death');
        s.life++;
        hardStopAttack(m, p);
        m.vivianaAttacks196 = (m.vivianaAttacks196 || []).filter(a => a.owner !== p.id);
        m.vivianaShots196 = (m.vivianaShots196 || []).filter(a => a.owner !== p.id);
    }
    function gate(m, p, i) {
        const spec = m.c.heroes.viviana.mechanics196;
        if (!Number.isInteger(i) || i < 0 || i > 2) return 'index';
        if (m.result) return 'finished';
        if (blocked(m, p)) return 'blocked';
        if (!rank(p, i)) return 'unlearned';
        const s = S(p);
        if (s.q) return 'casting';
        if (i === 2 && s.rCharge) return null;
        if (p.skillCd[i] > EPS) return 'cooldown';
        const refundable = s.rCharge && i !== 2 ? spec.r.mana * spec.r.cancelRefund : 0;
        if (p.mp + refundable + EPS < spec[['q', 'e', 'r'][i]].mana) return 'mana';
        return null;
    }
    function allowedPoint(m, p, q) {
        return !!(
            q &&
            Number.isFinite(q.x) &&
            Number.isFinite(q.z) &&
            m.nav.inside149h(q.x, q.z) &&
            m.nav.walkClear24(q.x, q.z) &&
            !(m.boardConstraints167?.(p) || []).some(
                b =>
                    q.x < b.x - b.half + 0.25 - EPS ||
                    q.x > b.x + b.half - 0.25 + EPS ||
                    q.z < b.z - b.half + 0.25 - EPS ||
                    q.z > b.z + b.half - 0.25 + EPS
            )
        );
    }
    function backward(m, p, dir, length) {
        const origin = pos(p);
        let end = origin;
        for (let d = 0.15; d <= length + 0.15; d += 0.15) {
            const step = Math.min(d, length),
                q = { x: origin.x - dir.x * step, z: origin.z - dir.z * step };
            if (!allowedPoint(m, p, q) || !m.nav.walkLine24(end, q)) break;
            end = q;
        }
        p.x = end.x;
        p.z = end.z;
        return origin;
    }
    function blinkPoint(m, p, target) {
        const spec = m.c.heroes.viviana.mechanics196;
        const d = D(p, target),
            dir = d > EPS ? { x: (p.x - target.x) / d, z: (p.z - target.z) / d } : { x: 0, z: -1 },
            a = Math.atan2(dir.z, dir.x),
            candidates = [];
        for (const radius of [spec.r.blinkOffset, 2.5, 3, 3.5, 4, 1.5])
            for (const delta of [0, 0.2, -0.2, 0.4, -0.4, 0.7, -0.7, 1, -1, 1.4, -1.4, Math.PI]) {
                const q = { x: target.x + Math.cos(a + delta) * radius, z: target.z + Math.sin(a + delta) * radius };
                if (allowedPoint(m, p, q)) candidates.push(q);
            }
        const desired = { x: target.x + dir.x * spec.r.blinkOffset, z: target.z + dir.z * spec.r.blinkOffset };
        candidates.sort((a, b) => D(a, desired) - D(b, desired));
        return candidates[0] || null;
    }
    function hit(m, p, u, n, magic, slot, ctx) {
        if (!u?.alive) return false;
        const previous = m.vivianaHit196;
        m.vivianaHit196 = ctx;
        const hp = u.hp,
            sh = u.shield || 0,
            seq = m.eventSeq || 0;
        try {
            m.damage(p, u, n, magic, false, slot);
        } finally {
            m.vivianaHit196 = previous;
        }
        return landed(m, p, u, hp, sh, seq);
    }
    function qStrike(m, p, q, index, final) {
        const spec = m.c.heroes.viviana.mechanics196;
        if (!live(p, q.life) || S(p).q !== q || blocked(m, p)) return;
        const targets = m.units.filter(
                u =>
                    legal(m, p, u, Infinity, false, false) &&
                    cone(q.origin, q.dir, u, spec.q.radius, spec.q.angle) &&
                    m.clearLine23(q.origin, u)
            ),
            hits = [];
        for (const u of targets) {
            if (!live(p, q.life)) break;
            const kit = spec.q;
            const n = final
                ? kit.finalDamage[q.rank - 1] + q.ap * kit.finalAP
                : kit.damage[q.rank - 1] + q.ap * kit.ap;
            if (hit(m, p, u, n, true, 0, { owner: p.id, kind: 'q', group: q, final })) {
                hits.push(u.id);
                if (final && q.stacks === spec.q.maximumStacks && u.alive && !u.boss23) {
                    m.control23(u, 'stun', spec.q.fullStackStun, p);
                    m.recordHeroDebuff170?.(p, u, spec.q.fullStackStun);
                }
            }
        }
        event(m, p, 'qHit', {
            serial: q.serial,
            index,
            final,
            dirX: q.dir.x,
            dirZ: q.dir.z,
            ox: q.origin.x,
            oz: q.origin.z,
            radius: spec.q.radius,
            hitTargets: hits,
        });
    }
    function eStrike(m, p, a, index) {
        const spec = m.c.heroes.viviana.mechanics196;
        if (!live(p, a.life) || attackBlocked(m, p)) return;
        const origin = pos(p),
            targets = m.units.filter(
                u =>
                    legal(m, p, u, Infinity, false, false) &&
                    cone(origin, a.dir, u, spec.e.radius, spec.e.angle) &&
                    m.clearLine23(origin, u)
            ),
            hits = [];
        const old = p.oldBasic154,
            basic = p.basic23,
            items = m.basicItem160,
            crit = m.critContext1517;
        p.oldBasic154 = a.basic;
        p.basic23 = true;
        m.basicItem160 = a.items;
        m.critContext1517 = a.crit;
        try {
            for (const u of targets) {
                if (!live(p, a.life)) break;
                let ok = hit(m, p, u, a.amount * spec.e.physicalPerStrike, false, null, {
                    owner: p.id,
                    kind: 'basic',
                    group: a.group,
                });
                if (u.alive) {
                    const itemContext = m.basicItem160,
                        wasBasic = p.basic23;
                    m.basicItem160 = null;
                    p.basic23 = false;
                    try {
                        ok =
                            hit(m, p, u, a.magic / spec.e.strikes, true, 1, {
                                owner: p.id,
                                kind: 'basic',
                                group: a.group,
                            }) || ok;
                    } finally {
                        m.basicItem160 = itemContext;
                        p.basic23 = wasBasic;
                    }
                }
                if (ok) hits.push(u.id);
            }
        } finally {
            p.oldBasic154 = old;
            p.basic23 = basic;
            m.basicItem160 = items;
            m.critContext1517 = crit;
        }
        event(m, p, 'eAttack', {
            serial: a.serial,
            castId: a.group.id,
            index,
            dirX: a.dir.x,
            dirZ: a.dir.z,
            radius: spec.e.radius,
            hitTargets: hits,
        });
    }
    function release(m, p) {
        const spec = m.c.heroes.viviana.mechanics196;
        const s = S(p),
            c = s.rCharge;
        if (!c || blocked(m, p)) return false;
        const target = m.players.find(u => u.id === c.target);
        if (!legal(m, p, target, Infinity, true)) {
            endCharge(m, p, 'target-lost');
            return false;
        }
        const charge = Math.max(spec.r.minimumCharge, Math.min(spec.r.maximumCharge, m.t - c.start));
        if (m.t - c.start < spec.r.minimumCharge - EPS) {
            c.releaseQueued = true;
            return true;
        }
        const origin = pos(p),
            at = pos(target),
            length = D(origin, at),
            dir = direction(origin, at),
            aoeRadius =
                spec.r.minimumRadius +
                ((spec.r.maximumRadius - spec.r.minimumRadius) * (charge - spec.r.minimumCharge)) /
                    Math.max(EPS, spec.r.maximumCharge - spec.r.minimumCharge),
            id = p.id + ':' + s.life + ':r' + c.serial;
        const kit = spec.r;
        const shot = {
            id,
            owner: p.id,
            ownerID: p.id,
            hero: 'viviana',
            team: p.team,
            life: s.life,
            serial: c.serial,
            kind: 'viviana196',
            x: origin.x,
            z: origin.z,
            ox: origin.x,
            oz: origin.z,
            tx: at.x,
            tz: at.z,
            dx: dir.x,
            dz: dir.z,
            speed: spec.r.projectileSpeed,
            aoeRadius,
            radius: aoeRadius,
            charge,
            target: c.target,
            rank: c.rank,
            amount: kit.damage[c.rank - 1] + (p.ap || 0) * kit.ap,
            distance: 0,
            max: length,
            at: m.t,
            lastAt: m.t,
            alive: true,
            endAt: m.t + Math.max(0.1, spec.r.projectileSpeed > 0 ? length / spec.r.projectileSpeed : 0) * 5 + 1,
        };
        (m.vivianaShots196 || (m.vivianaShots196 = [])).push(shot);
        endCharge(m, p, 'released', false);
        event(m, p, 'rRelease', {
            serial: c.serial,
            projectileId: id,
            charge,
            aoeRadius,
            ox: origin.x,
            oz: origin.z,
            tx: at.x,
            tz: at.z,
            target: c.target,
            dirX: dir.x,
            dirZ: dir.z,
            speed: spec.r.projectileSpeed,
        });
        return true;
    }
    function impact(m, p, shot, point, reason) {
        const spec = m.c.heroes.viviana.mechanics196;
        shot.alive = false;
        if (!live(p, shot.life)) return;
        const hits = [],
            heroes = [];
        for (const u of m.units.filter(
            u =>
                legal(m, p, u, Infinity, false, false) &&
                D(point, u) <= shot.aoeRadius + EPS &&
                m.clearLine23(point, u)
        )) {
            if (!live(p, shot.life)) break;
            if (hit(m, p, u, shot.amount, true, 2, { owner: p.id, kind: 'r', group: shot })) {
                hits.push(u.id);
                if (u.kind === 'hero') heroes.push(u);
            }
        }
        event(m, p, 'rImpact', {
            serial: shot.serial,
            projectileId: shot.id,
            charge: shot.charge,
            aoeRadius: shot.aoeRadius,
            ox: shot.ox,
            oz: shot.oz,
            tx: point.x,
            tz: point.z,
            x: point.x,
            z: point.z,
            hitTargets: hits,
            reason,
        });
        if (!live(p, shot.life) || !heroes.length) return;
        heroes.sort((a, b) => D(p, a) - D(p, b) || String(a.id).localeCompare(String(b.id)));
        const target = heroes[0],
            at = blinkPoint(m, p, target),
            s = S(p),
            origin = pos(p);
        if (at) {
            // The delayed blink invalidates the old path, but not a newer ground order.
            if (p.autoAttackChase200) p.dest = null;
            hardStopAttack(m, p);
            p.x = at.x;
            p.z = at.z;
            p.path = p.pathGoal = p.goal = null;
            p.destStall = 0;
        }
        s.enlightenedUntil = m.t + spec.r.enlightenedDuration[shot.rank - 1];
        s.shieldReady = m.t;
        m.stats(p);
        event(m, p, 'rBlink', {
            serial: shot.serial,
            target: target.id,
            ox: origin.x,
            oz: origin.z,
            x: p.x,
            z: p.z,
            blinkSucceeded: !!at,
            duration: spec.r.enlightenedDuration[shot.rank - 1],
        });
    }
    function alongCircle(a, b, u, r) {
        const dx = b.x - a.x,
            dz = b.z - a.z,
            l2 = dx * dx + dz * dz;
        if (l2 < EPS) return D(a, u) <= r ? 0 : null;
        const projection = ((u.x - a.x) * dx + (u.z - a.z) * dz) / l2,
            t = Math.max(0, Math.min(1, projection)),
            cx = a.x + dx * t,
            cz = a.z + dz * t;
        if (Math.hypot(u.x - cx, u.z - cz) > r) return null;
        const perpendicular = (u.x - a.x) ** 2 + (u.z - a.z) ** 2 - projection * projection * l2,
            entry = projection - Math.sqrt(Math.max(0, r * r - perpendicular) / l2);
        return Math.max(0, Math.min(1, entry));
    }
    function projectiles(m) {
        const spec = m.c.heroes.viviana.mechanics196;
        if (!m.vivianaShots196?.length) return;
        for (const shot of m.vivianaShots196) {
            const p = m.players.find(p => p.id === shot.owner);
            if (!shot.alive) continue;
            if (!p || !live(p, shot.life) || shot.endAt <= m.t) {
                shot.alive = false;
                continue;
            }
            const field = m.projectileFields195?.(shot);
            if (field?.canExist === false) {
                shot.alive = false;
                continue;
            }
            const elapsed = Math.max(0, m.t - shot.lastAt);
            shot.lastAt = m.t;
            const step = Math.min(
                    shot.max - shot.distance,
                    m.projectileStep195 ? m.projectileStep195(shot, elapsed) : shot.speed * elapsed
                ),
                start = pos(shot),
                end = { x: shot.x + shot.dx * step, z: shot.z + shot.dz * step };
            const blockers = m.players
                .filter(u => legal(m, p, u, Infinity, true, false))
                .map(u => ({
                    u,
                    t: alongCircle(start, end, u, spec.r.projectileRadius + Math.max(0.6, u.radius || 0.75)),
                }))
                .filter(v => v.t !== null)
                .sort((a, b) => a.t - b.t || String(a.u.id).localeCompare(String(b.u.id)));
            let stopped = false;
            const n = Math.max(1, Math.ceil(step / 0.2));
            for (let i = 1; i <= n; i++) {
                const t = i / n,
                    q = { x: start.x + (end.x - start.x) * t, z: start.z + (end.z - start.z) * t };
                if (blockers[0] && blockers[0].t <= t + EPS) {
                    const h = blockers[0].t,
                        point = { x: start.x + (end.x - start.x) * h, z: start.z + (end.z - start.z) * h };
                    if (m.clearLine23(start, point)) {
                        impact(m, p, shot, point, 'hero-blocked');
                        stopped = true;
                        break;
                    }
                }
                if (!m.nav.inside149h(q.x, q.z) || !m.clearLine23(start, q)) {
                    const t0 = (i - 1) / n,
                        last = { x: start.x + (end.x - start.x) * t0, z: start.z + (end.z - start.z) * t0 };
                    shot.x = last.x;
                    shot.z = last.z;
                    shot.alive = false;
                    event(m, p, 'rImpact', {
                        serial: shot.serial,
                        projectileId: shot.id,
                        charge: shot.charge,
                        aoeRadius: shot.aoeRadius,
                        ox: shot.ox,
                        oz: shot.oz,
                        x: last.x,
                        z: last.z,
                        tx: last.x,
                        tz: last.z,
                        hitTargets: [],
                        reason: 'wall',
                    });
                    stopped = true;
                    break;
                }
            }
            if (stopped) continue;
            shot.x = end.x;
            shot.z = end.z;
            shot.distance += step;
            if (shot.distance >= shot.max - EPS) impact(m, p, shot, end, 'destination');
        }
        m.vivianaShots196 = (m.vivianaShots196 || []).filter(s => s.alive);
    }
    function update(m, p) {
        const spec = m.c.heroes.viviana.mechanics196;
        const s = S(p);
        if (!p.alive) {
            death(m, p);
            return;
        }
        if (!s.wasAlive) s.wasAlive = true;
        if (s.qUntil <= m.t + EPS && s.qStacks) {
            s.qStacks = 0;
            event(m, p, 'stacks', { kind: 'q', stacks: 0 });
        }
        if (s.rUntil <= m.t + EPS && s.rStacks) {
            s.rStacks = 0;
            m.stats(p);
            event(m, p, 'stacks', { kind: 'r', stacks: 0 });
        }
        if (s.eUntil && s.eUntil <= m.t + EPS) {
            s.eUntil = 0;
            m.stats(p);
        }
        if (s.enlightenedUntil && s.enlightenedUntil <= m.t + EPS) {
            s.enlightenedUntil = 0;
            m.stats(p);
            event(m, p, 'rEnd', { reason: 'enlightenment-expired' });
        }
        if (s.shield && (s.shield.end <= m.t + EPS || s.shield.value <= EPS))
            endShield(m, p, s.shield.value <= EPS ? 'broken' : 'expired');
        if (s.q) {
            const q = s.q;
            if (blocked(m, p)) {
                s.q = null;
                event(m, p, 'qEnd', { serial: q.serial, reason: 'interrupted' });
            } else {
                while (s.q === q && q.next <= m.t + EPS) {
                    const final = q.index === q.small;
                    BrushImpact2513.resume(m, q, () => qStrike(m, p, q, q.index, final));
                    q.index++;
                    if (final) {
                        s.q = null;
                        event(m, p, 'qEnd', { serial: q.serial, reason: 'completed' });
                        break;
                    }
                    q.next =
                        q.start +
                        (q.index + 1) * spec.q.slashInterval +
                        (q.index === q.small ? spec.q.finalDelay - spec.q.slashInterval : 0);
                }
            }
        }
        if (s.rCharge) {
            const c = s.rCharge,
                target = m.players.find(u => u.id === c.target);
            if (blocked(m, p)) endCharge(m, p, 'interrupted');
            else if (!legal(m, p, target, Infinity, true)) endCharge(m, p, 'target-lost');
            else {
                chargeSlow(m, p, target);
                if (
                    m.t - c.start >= spec.r.maximumCharge - EPS ||
                    ((!c.hold || c.releaseQueued) && m.t - c.start >= spec.r.minimumCharge - EPS)
                )
                    release(m, p);
            }
        }
    }
    function serialize(m, p) {
        const spec = m.c.heroes.viviana.mechanics196;
        const s = S(p),
            c = s.rCharge;
        return {
            version: 196,
            life: s.life,
            qStacks: s.qUntil > m.t + EPS ? s.qStacks : 0,
            qRemaining: Math.max(0, s.qUntil - m.t),
            eRemaining: Math.max(0, s.eUntil - m.t),
            rStacks: s.rUntil > m.t + EPS ? s.rStacks : 0,
            rStackRemaining: Math.max(0, s.rUntil - m.t),
            shield: s.shield?.end > m.t + EPS ? s.shield.value : 0,
            shieldRemaining: s.shield ? Math.max(0, s.shield.end - m.t) : 0,
            shieldCooldown: Math.max(0, s.shieldReady - m.t),
            enlightenedRemaining: Math.max(0, s.enlightenedUntil - m.t),
            qCast: s.q ? { serial: s.q.serial, remaining: Math.max(0, s.q.end - m.t) } : null,
            rCharge: c
                ? {
                      serial: c.serial,
                      target: c.target,
                      elapsed: Math.max(0, m.t - c.start),
                      min: spec.r.minimumCharge,
                      max: spec.r.maximumCharge,
                      releaseQueued: c.releaseQueued,
                  }
                : null,
            gates: [0, 1, 2].map(i => ({
                canCast: gate(m, p, i) === null,
                canRelease: i === 2 && !!c && !blocked(m, p),
                reason: gate(m, p, i),
            })),
        };
    }
    P.vivianaState196 = function (p) {
        return S(p);
    };
    P.vivianaSnapshot196 = function (p) {
        return serialize(this, p);
    };
    P.vivianaSlowRate196 = function (u) {
        return slowRate(this, u);
    };
    P.stats = function (p) {
        const spec = this.c.heroes.viviana.mechanics196;
        const out = O.stats.call(this, p);
        if (is(p)) {
            const s = S(p),
                n = s.rUntil > this.t + EPS ? s.rStacks : 0,
                mult = s.enlightenedUntil > this.t + EPS ? spec.r.enlightenedPassiveMultiplier : 1;
            p.armor *= 1 + n * spec.r.resistPerStack * mult;
            p.mr *= 1 + n * spec.r.resistPerStack * mult;
            if (s.enlightenedUntil > this.t + EPS) {
                p.as = Math.min(2.5, p.as * (1 + spec.r.enlightenedAS));
                p.atkCd = 1 / Math.max(0.25, p.as);
            }
            if (s.eUntil > this.t + EPS) p.range = Math.max(p.range, spec.e.radius);
        }
        return out;
    };
    P.equipmentResist160 = function (p, u, magic, ...args) {
        const spec = this.c.heroes.viviana.mechanics196;
        if (!magic || building(u)) return O.equipmentResist160.call(this, p, u, magic, ...args);
        const mr = u.mr,
            shreds = Object.values(u.vivianaMr196 || {}).filter(v => v.end > this.t + EPS),
            shred = shreds.length ? Math.max(...shreds.map(v => v.pct)) : 0;
        let result;
        u.mr = mr * (1 - shred);
        try {
            result = O.equipmentResist160.call(this, p, u, magic, ...args);
        } finally {
            u.mr = mr;
        }
        if (is(p)) {
            const s = S(p),
                n = s.rUntil > this.t + EPS ? s.rStacks : 0,
                mult = s.enlightenedUntil > this.t + EPS ? spec.r.enlightenedPassiveMultiplier : 1;
            result *= 1 - n * spec.r.penetrationPerStack * mult;
        }
        return Math.max(0, result);
    };
    P.vivianaAbsorb196 = function (source, u, n) {
        if (!is(u) || !u.alive || !S(u).shield || S(u).shield.end <= this.t + EPS) return 0;
        const shield = S(u).shield,
            amount = Math.min(Math.max(0, n), shield.value);
        shield.value -= amount;
        if (amount > 0) this.recordHeroImpact170?.(source, u, 'damage');
        if (shield.value <= EPS) endShield(this, u, 'broken');
        return amount;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...args) {
        const spec = this.c.heroes.viviana.mechanics196;
        const alive = u?.alive,
            hp = u?.hp,
            shieldValue = u?.shield || 0,
            seq = this.eventSeq || 0,
            depth = this.vivianaDamageDepth196 || 0,
            ctx = this.vivianaHit196;
        let group = null;
        if (!depth && is(p) && !p.legacyExtra154 && !this.itemProcDepth160 && !building(u)) {
            if (ctx?.owner === p.id) group = ctx;
            else if (slot === null && !magic && !trueDmg && p.oldBasic154) {
                const basic = p.oldBasic154;
                basic.viviana196Group ||
                    (basic.viviana196Group = {
                        id: p.id + ':' + S(p).life + ':a' + ++S(p).attackSequence,
                        stackCommitted: false,
                        shieldCommitted: false,
                    });
                group = { owner: p.id, kind: 'basic', group: basic.viviana196Group };
            }
        }
        this.vivianaDamageDepth196 = depth + 1;
        let out;
        try {
            out = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args);
        } finally {
            this.vivianaDamageDepth196 = depth;
        }
        if (alive && is(u) && !u.alive) death(this, u);
        if (!group || !p.alive || !alive || !landed(this, p, u, hp, shieldValue, seq)) return out;
        if (group.kind === 'basic') commitBasic(this, p, u, group.group);
        else if (group.kind === 'q') {
            const g = group.group,
                fresh = !g.rTargets.has(u.id);
            if (fresh) g.rTargets.add(u.id);
            addRStack(this, p, fresh);
        }
        if (S(p).enlightenedUntil > this.t + EPS && u.alive) {
            u.vivianaMr196 || (u.vivianaMr196 = {});
            u.vivianaMr196[p.id] = { pct: spec.r.shred, end: this.t + spec.r.shredDuration };
            this.recordHeroDebuff170?.(p, u, spec.r.shredDuration, spec.r.shred);
        }
        return out;
    };
    P.vivianaEActive196 = function (p, u) {
        return is(p) && S(p).eUntil > this.t + EPS && !building(u);
    };
    P.vivianaEAttack196 = function (p, u) {
        const spec = this.c.heroes.viviana.mechanics196;
        if (
            !is(p) ||
            attackBlocked(this, p) ||
            S(p).q ||
            S(p).rCharge ||
            p.cd > EPS ||
            !legal(this, p, u, this.committedBasic188(p, u) ? Infinity : p.range + 1) ||
            this.attackMovementBlocked153?.(p)
        )
            return false;
        const s = S(p),
            r = rank(p, 1);
        if (!r) return false;
        const kit = spec.e;
        const group = {
                id: p.id + ':' + s.life + ':a' + ++s.attackSequence,
                stackCommitted: false,
                shieldCommitted: false,
            },
            a = {
                owner: p.id,
                life: s.life,
                serial: ++s.sequence,
                group,
                dir: direction(p, u),
                amount: this.artsAttack160?.(p) ?? p.ad,
                magic: kit.magicTotal[r - 1] + (p.ap || 0) * kit.magicAP,
                items: this.basicItem160,
                crit: this.critContext1517,
                basic: { primary: u, rewarded: false },
                strike: 1,
                next: this.t + spec.e.strikeInterval,
            };
        a.basic.viviana196Group = group;
        p.cd = p.atkCd;
        p.anim = 'attack';
        p.animUntil = this.t + 0.4;
        this.emit({
            type: 'attack',
            from: p.id,
            to: u.id,
            hero: 'viviana',
            slot: 1,
            x: u.x,
            z: u.z,
            hits: spec.e.strikes,
            empowered: true,
            castId: group.id,
        });
        if (spec.e.strikes > 0) eStrike(this, p, a, 0);
        if (spec.e.strikes > 1) (this.vivianaAttacks196 || (this.vivianaAttacks196 = [])).push(a);
        return true;
    };
    P.vivianaSkill196 = function (p, i, point) {
        const spec = this.c.heroes.viviana.mechanics196;
        if (!is(p)) return false;
        const s = S(p);
        if (i === 2 && (point?.release || point?.cancel)) {
            if (!s.rCharge) return false;
            if (point.cancel) return endCharge(this, p, 'manual');
            if (blocked(this, p)) return false;
            return release(this, p);
        }
        if (gate(this, p, i) !== null) return false;
        if (i === 2 && s.rCharge) return release(this, p);
        let target = null;
        if (i === 2) {
            target = this.players
                .filter(u => legal(this, p, u, spec.r.range, true))
                .sort(
                    (a, b) =>
                        D(a, point && Number.isFinite(point.x) && Number.isFinite(point.z) ? point : p) -
                            D(b, point && Number.isFinite(point.x) && Number.isFinite(point.z) ? point : p) ||
                        String(a.id).localeCompare(String(b.id))
                )[0];
            if (!target) return false;
        }
        if (s.rCharge) endCharge(this, p, 'action');
        const v = spec[['q', 'e', 'r'][i]],
            r = rank(p, i);
        p.mp = Math.max(0, p.mp - v.mana);
        this.cancelRecall(p, '施法');
        hardStopAttack(this, p);
        const serial = ++s.sequence;
        if (i === 0) {
            const stacks = s.qUntil > this.t + EPS ? s.qStacks : 0,
                small = SkillKit.slot(this, p, 0).initialSlashes + stacks,
                start = this.t,
                end = start + small * spec.q.slashInterval + spec.q.finalDelay;
            s.q = BrushImpact2513.remember(this, {
                serial,
                life: s.life,
                rank: r,
                stacks,
                small,
                index: 0,
                start,
                end,
                next: start + spec.q.slashInterval,
                origin: pos(p),
                dir: direction(p, point),
                ap: p.ap || 0,
                rTargets: new Set(),
            });
            s.qStacks = 0;
            s.qUntil = 0;
            p.skillCd[0] = cooldown(p, v.cd[r - 1]);
            p.anim = 'skill';
            p.animUntil = end;
            event(this, p, 'qCast', {
                serial,
                stacks,
                slashes: small + 1,
                duration: end - start,
                radius: v.radius,
                dirX: s.q.dir.x,
                dirZ: s.q.dir.z,
                ox: p.x,
                oz: p.z,
            });
        }
        if (i === 1) {
            const origin = pos(p),
                dir = direction(p, point);
            backward(this, p, dir, v.distance);
            s.eUntil = this.t + v.duration;
            p.skillCd[1] = cooldown(p, v.cd[r - 1]);
            p.anim = 'skill';
            p.animUntil = this.t + 0.3;
            event(this, p, 'eCast', {
                serial,
                ox: origin.x,
                oz: origin.z,
                x: p.x,
                z: p.z,
                dirX: dir.x,
                dirZ: dir.z,
                duration: v.duration,
                radius: v.radius,
            });
        }
        if (i === 2) {
            s.rCharge = {
                serial,
                life: s.life,
                rank: r,
                target: target.id,
                start: this.t,
                hold: point?.hold === true,
                releaseQueued: false,
            };
            p.skillCd[2] = 0;
            p.anim = 'skill';
            p.animUntil = this.t + spec.r.minimumCharge;
            event(this, p, 'rCharge', {
                serial,
                target: target.id,
                tx: target.x,
                tz: target.z,
                min: v.minimumCharge,
                max: v.maximumCharge,
                duration: v.maximumCharge,
            });
        }
        this.stats(p);
        this.emit({
            type: 'skill',
            from: p.id,
            hero: 'viviana',
            team: p.team,
            slot: i,
            x: target?.x ?? point?.x ?? p.x,
            z: target?.z ?? point?.z ?? p.z,
            viviana196: true,
            serial,
        });
        return true;
    };
    P.skill = function (p, i, point, ...args) {
        const spec = this.c.heroes.viviana.mechanics196;
        if (!is(p)) return O.skill.call(this, p, i, point, ...args);
        const s = S(p);
        if (i === 2 && (point?.release || point?.cancel || s.rCharge)) {
            if (this.vivianaAI196 === p.id) return false;
            return this.vivianaSkill196(p, i, point);
        }
        if (this.vivianaAI196 === p.id) {
            const enemies = this.units
                    .filter(u => legal(this, p, u, 30))
                    .sort((a, b) => Number(b.kind === 'hero') - Number(a.kind === 'hero') || D(p, a) - D(p, b)),
                u = enemies[0];
            if (!u) return false;
            if (i === 0 && (D(p, u) > spec.q.radius || s.qStacks < 2)) return false;
            if (i === 1 && (u.kind !== 'hero' || D(p, u) > 5 || s.eUntil > this.t + EPS)) return false;
            if (i === 2 && (u.kind !== 'hero' || D(p, u) < 9 || s.enlightenedUntil > this.t + EPS)) return false;
        }
        return O.skill.call(this, p, i, point, ...args);
    };
    P.attack = function (p, u, ...args) {
        if (is(p) && (S(p).rCharge || S(p).q)) return false;
        return O.attack.call(this, p, u, ...args);
    };
    P.move = function (p, ...args) {
        if (is(p) && S(p).q) return false;
        const raw = slowRate(this, p);
        if (raw <= EPS) return O.move.call(this, p, ...args);
        const resistance = Math.max(0, Math.min(1, 1 - (this.items160?.(p)?.fx?.slowResist || 0))),
            own = raw * resistance,
            generic =
                Math.max(
                    p.slow > 0 ? Math.max(0, Math.min(1, p.slowPct23 == null ? 0.4 : p.slowPct23)) : 0,
                    p.gladiiaSlow171?.rate || 0
                ) * resistance;
        if (own <= generic + EPS) return O.move.call(this, p, ...args);
        const speed = p.speed,
            factor = (1 - own) / Math.max(EPS, 1 - generic);
        p.speed = speed * factor;
        if (Number.isFinite(args[3])) args[3] *= factor;
        try {
            return O.move.call(this, p, ...args);
        } finally {
            p.speed = speed;
        }
    };
    P.navigate = function (p, ...args) {
        if (is(p) && S(p).q) return false;
        return O.navigate.call(this, p, ...args);
    };
    registerCastMoveLock(['viviana'], (m, p) => S(p).q);
    P.intent = function (id, c, ...args) {
        const p = this.players.find(p => p.id === id);
        if (is(p)) {
            const charge = S(p).rCharge;
            if (c?.type === 'skill' && c.i === 2 && (c.p?.release || c.p?.cancel) && !charge) return false;
            if (charge && c?.type === 'attack' && c.autoAttack199 === true && !c.hardLock200) return false;
            if (
                charge &&
                c?.type === 'attack' &&
                !p.bot &&
                !this.result &&
                !attackBlocked(this, p) &&
                c.p &&
                Number.isFinite(c.p.x) &&
                Number.isFinite(c.p.z)
            ) {
                const id = c.target199 ?? c.target,
                    u = id
                        ? this.units.find(u => u.id === id)
                        : this.units.filter(u => legal(this, p, u, 28)).sort((a, b) => D(a, c.p) - D(b, c.p))[0];
                if (legal(this, p, u, Infinity)) endCharge(this, p, 'attack');
            }
        }
        return O.intent.call(this, id, c, ...args);
    };
    P.control23 = function (p, ...args) {
        const out = O.control23.call(this, p, ...args);
        if (is(p) && blocked(this, p) && S(p).rCharge) endCharge(this, p, 'interrupted');
        return out;
    };
    P.ai = function (p, dt, ...args) {
        if (!is(p)) return O.ai.call(this, p, dt, ...args);
        if (S(p).rCharge) {
            const c = S(p).rCharge,
                u = this.players.find(u => u.id === c.target);
            if (u && D(p, u) > 17 && !blocked(this, p)) this.navigate(p, u, dt);
            return;
        }
        const before = this.vivianaAI196;
        this.vivianaAI196 = p.id;
        try {
            return O.ai.call(this, p, dt, ...args);
        } finally {
            this.vivianaAI196 = before;
        }
    };
    P.clearLogosProjectiles195 = function (p, field, reason) {
        const out = O.clearLogosProjectiles195?.call(this, p, field, reason);
        if (field) {
            this.vivianaShots196 = (this.vivianaShots196 || []).filter(q => {
                if (q.team !== p.team && this.logosInField195?.(field, q)) {
                    q.alive = false;
                    this.emit({
                        type: 'logos195projectileClear',
                        projectileId: q.id,
                        owner: q.owner,
                        from: q.owner,
                        team: q.team,
                        x: q.x,
                        z: q.z,
                        fieldOwner: p.id,
                    });
                    return false;
                }
                return true;
            });
        }
        return out;
    };
    P.tick = function (dt = 0.05, ...args) {
        const spec = this.c.heroes.viviana.mechanics196;
        if (this.result) return O.tick.call(this, dt, ...args);
        for (const p of this.players) if (is(p)) update(this, p);
        const before = this.t,
            out = O.tick.call(this, dt, ...args);
        if (this.t > before && !this.result) {
            for (const p of this.players) if (is(p)) update(this, p);
            for (const a of this.vivianaAttacks196 || []) {
                while (a.strike < spec.e.strikes && a.next <= this.t + EPS) {
                    const p = this.players.find(p => p.id === a.owner);
                    if (p) eStrike(this, p, a, a.strike);
                    a.strike++;
                    a.next += spec.e.strikeInterval;
                }
                a.done = a.strike >= spec.e.strikes;
            }
            this.vivianaAttacks196 = (this.vivianaAttacks196 || []).filter(
                a => !a.done && this.players.some(p => p.id === a.owner && live(p, a.life))
            );
            projectiles(this);
            for (const u of this.units)
                if (u.vivianaMr196)
                    for (const [id, v] of Object.entries(u.vivianaMr196))
                        if (v.end <= this.t + EPS) delete u.vivianaMr196[id];
        }
        return out;
    };
    P.snapshot = function (team, ...args) {
        const out = O.snapshot.call(this, team, ...args),
            table = new Map(this.players.filter(is).map(p => [p.id, p])),
            visibleIDs = new Set(out.units.map(u => u.id));
        for (const row of [...out.units, ...(out.roster || [])]) {
            const p = table.get(row.id);
            if (p && (!team || p.team === team || visibleIDs.has(p.id))) {
                row.viviana196 = serialize(this, p);
                if ((!team || p.team === team) && row.viviana196.rCharge)
                    row.viviana196.rCharge.hold = !!S(p).rCharge?.hold;
                row.shield = (p.shield || 0) + row.viviana196.shield;
            }
        }
        if (team)
            out.events = out.events.map(e =>
                e.type === 'viviana196' && e.hitTargets
                    ? { ...e, hitTargets: e.hitTargets.filter(id => visibleIDs.has(id)) }
                    : e
            );
        out.vivianaProjectiles196 = (this.vivianaShots196 || [])
            .filter(q => q.alive && (!team || q.team === team || this.visible(team, { ...q, kind: 'projectile' })))
            .map(q => ({
                id: q.id,
                owner: q.owner,
                team: q.team,
                hero: 'viviana',
                life: q.life,
                serial: q.serial,
                x: q.x,
                z: q.z,
                ox: q.ox,
                oz: q.oz,
                tx: q.tx,
                tz: q.tz,
                dx: q.dx,
                dz: q.dz,
                speed: q.speed,
                aoeRadius: q.aoeRadius,
                radius: q.aoeRadius,
                charge: q.charge,
                remaining: Math.max(0, q.max - q.distance),
                progress: q.max > EPS ? q.distance / q.max : 1,
            }));
        return out;
    };
})(Match, SYSTEMS);
