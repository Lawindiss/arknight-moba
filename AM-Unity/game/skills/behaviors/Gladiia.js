(function installGladiia171(Match) {
    'use strict';
    const P = Match.prototype,
        O = {};
    for (const k of [
        'add',
        'stats',
        'damage',
        'skill',
        'attack',
        'move',
        'tick',
        'snapshot',
        'ai',
        'intent',
        'summon',
        'restore1515',
        'itemActive160',
        'control23',
        'captureReplay165',
        'finishReplay165',
    ])
        O[k] = P[k];
    const EPS = 1e-7,
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        is = p => p?.hero === 'gladiia',
        building = u => ['tower', 'base'].includes(u?.kind),
        boss = u => !!(u?.boss23 || u?.objective || u?.epic163),
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1));
    const state = (m, p) =>
        p.gladiiaState171 ||
        (p.gladiiaState171 = {
            qCharges: spec(m, p).q.charges ?? 2,
            qProgress: 0,
            qLockUntil: 0,
            followupUntil: 0,
            followupTriggers: 0,
            eCastCooldown: 0,
            cast: null,
            r: null,
            life: 0,
            wasAlive: !!p.alive,
        });
    const spec = (m, p) => m.c.heroes[p.hero].mechanics171;
    const cc = (m, p) => p.stun > 0 || p.silence23 > 0 || p.suppress23 > 0 || p.air149y?.until > m.t;
    const unavailable = (m, u) =>
        !u?.alive ||
        u.chess23 ||
        u.kind === 'support1512' ||
        u.timeEnd159F?.until > m.t ||
        u.shop160?.stasis > m.t ||
        m.schwarzUntargetable149m?.(u);
    const immune = (m, u) =>
        boss(u) ||
        building(u) ||
        unavailable(m, u) ||
        (u.chen152?.cast?.slot === 2 && u.chen152.cast.end > m.t) ||
        (u.swire158?.cast?.slot === 2 && u.swire158.cast.end > m.t) ||
        u.mudrock1512?.channelEnd > m.t;
    const enemy = (m, p, u) => u !== p && u.team !== p.team && !unavailable(m, u) && !building(u) && combatUnit254(u);
    const moving = (m, p) => !!p.gladiiaMotion171?.queue?.some(q => q.end > m.t + EPS);
    const locked = (m, p) => is(p) && (state(m, p).cast || state(m, p).r);
    const channel = (m, p) => is(p) && !!state(m, p).r;
    function event(m, p, stage, slot, extra = {}) {
        m.emit({
            type: 'gladiia171',
            hero: 'gladiia',
            from: p.id,
            team: p.team,
            stage,
            slot,
            x: p.x,
            z: p.z,
            sx: p.x,
            sz: p.z,
            ...extra,
        });
    }
    function cd(m, p, i) {
        const s = spec(m, p)[['q', 'e', 'r'][i]],
            n = (i === 0 ? s.recharge : s.cooldown)[rank(p, i)];
        return (n * 100) / (100 + Math.max(0, p.haste || 0));
    }
    function native(m, p, i, fn) {
        return m.with149k(p, i, () => m.withHeroSource170(p, fn));
    }
    function direction(p, pt) {
        const dx = (pt?.x ?? p.x) - p.x,
            dz = (pt?.z ?? p.z) - p.z,
            n = Math.hypot(dx, dz);
        return n > EPS ? { dx: dx / n, dz: dz / n } : { dx: 0, dz: p.face >= 0 ? 1 : -1 };
    }
    function sweep(m, a, b) {
        const distance = D(a, b),
            n = Math.max(1, Math.ceil(distance / 0.2));
        let q = { x: a.x, z: a.z };
        for (let i = 1; i <= n; i++) {
            const next = { x: a.x + ((b.x - a.x) * i) / n, z: a.z + ((b.z - a.z) * i) / n };
            if (
                Math.abs(next.x) > m.map.halfX - 0.5 ||
                Math.abs(next.z) > (m.map.halfZ || m.map.halfX) - 0.5 ||
                !m.nav.walkClear24(next.x, next.z) ||
                !m.nav.walkLine24(q, next)
            )
                break;
            q = next;
        }
        return q;
    }
    function lineHit(u, a, b, width) {
        const dx = b.x - a.x,
            dz = b.z - a.z,
            t = ((u.x - a.x) * dx + (u.z - a.z) * dz) / (dx * dx + dz * dz || 1);
        return t >= -EPS && t <= 1 + EPS && Math.hypot(u.x - a.x - t * dx, u.z - a.z - t * dz) <= width / 2 + EPS;
    }
    function level(m, u) {
        if (u.kind === 'hero') return Number.isFinite(u.level) ? u.level : null;
        if (['camp', 'crab'].includes(u.kind)) return Number.isFinite(u.level163) ? u.level163 : null;
        return Number.isFinite(u.combatLevel171) ? u.combatLevel171 : null;
    }
    function combatUnit254(u) {
        return ['hero', 'minion', 'camp', 'crab', 'summon', 'construct', 'sentry'].includes(u.kind);
    }
    Match.gladiiaAim254 = { sweep, lineHit, combatUnit254 };
    P.gladiiaLevel171 = function (u) {
        return level(this, u);
    };
    P.gladiiaCd171 = function (p, i) {
        return cd(this, p, i);
    };
    function doHit(m, p, u, n, magic, slot) {
        const hp = u.hp,
            shield = u.shield || 0,
            seq = m.eventSeq;
        native(m, p, slot, () => m[slot === 2 ? 'damageOverTime' : 'damage'](p, u, n, magic, false, slot));
        return (
            u.hp < hp ||
            (u.shield || 0) < shield ||
            m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0)
        );
    }
    function refund(m, p, slot, cast) {
        const s = state(m, p),
            v = spec(m, p).e.followup,
            rate = v.refundFractionOfCastCooldown;
        if (
            m.t > s.followupUntil + EPS ||
            s.followupUntil <= 0 ||
            s.followupTriggers >= v.maxTriggersPerE ||
            s.followupTriggers * rate >= v.maxRefundFraction - EPS ||
            cast.refunded ||
            p.skillCd[1] <= EPS
        )
            return;
        cast.refunded = true;
        s.followupTriggers++;
        const n = Math.min(
            p.skillCd[1],
            s.eCastCooldown * Math.min(rate, Math.max(0, v.maxRefundFraction - rate * (s.followupTriggers - 1)))
        );
        p.skillCd[1] = Math.max(0, p.skillCd[1] - n);
        event(m, p, 'eRefund', slot, { n, count: s.followupTriggers });
    }
    function pull(m, p, u, point, maxDistance, speed, slot, queue = false) {
        if (!(speed > 0) || m.skadiGuard210(u) || immune(m, u)) return null;
        const old = u.gladiiaMotion171?.queue?.filter(q => q.end > m.t + EPS) || [],
            a = queue && old.length ? old.at(-1).to : { x: u.x, z: u.z },
            distance = D(a, point);
        if (distance < EPS) return null;
        const n = Math.min(maxDistance, distance),
            to = sweep(m, a, { x: a.x + ((point.x - a.x) / distance) * n, z: a.z + ((point.z - a.z) / distance) * n }),
            length = D(a, to);
        if (length < EPS) return null;
        const start = queue && old.length ? old.at(-1).end : m.t,
            end = start + length / speed;
        native(m, p, slot, () => m.control23(u, 'stun', end - m.t, p, 'displacement'));
        const row = { from: a, to, start, end, owner: p.id, slot };
        u.gladiiaMotion171 = { queue: queue ? [...old, row] : [row] };
        u.path = null;
        m.cancelRecall(u, '牵引中断');
        m.recordHeroImpact170?.(p, u, 'control');
        return row;
    }
    P.gladiiaPull171 = function (
        p,
        u,
        point,
        maxDistance = this.c.heroes.gladiia.mechanics171.q.pull.distance,
        speed = this.c.heroes.gladiia.mechanics171.q.pull.speed,
        slot = 0
    ) {
        return pull(this, p, u, point, maxDistance, speed, slot);
    };
    function updateMotions(m) {
        for (const u of m.units) {
            const motion = u.gladiiaMotion171;
            if (!motion) continue;
            if (!u.alive) {
                delete u.gladiiaMotion171;
                continue;
            }
            while (motion.queue.length) {
                const q = motion.queue[0];
                if (m.t + EPS < q.start) break;
                const t = Math.max(0, Math.min(1, (m.t - q.start) / (q.end - q.start || 1))),
                    desired = { x: q.from.x + (q.to.x - q.from.x) * t, z: q.from.z + (q.to.z - q.from.z) * t },
                    at = sweep(m, u, desired);
                u.x = at.x;
                u.z = at.z;
                u.path = null;
                if (D(at, desired) > 0.05) {
                    motion.queue.length = 0;
                    break;
                }
                if (m.t + EPS >= q.end) motion.queue.shift();
                else break;
            }
            if (!motion.queue.length) delete u.gladiiaMotion171;
        }
    }
    function finishR(m, p, reason = null) {
        const s = state(m, p),
            r = s.r;
        if (!r) return;
        s.r = null;
        s.cast = null;
        p.skillCd[2] = cd(m, p, 2);
        if (reason) {
            const cause254 =
                reason === 'death'
                    ? '阵亡'
                    : p.suppress23 > 0
                      ? '压制'
                      : p.silence23 > 0
                        ? '沉默'
                        : p.stun > 0 || p.air149y?.until > m.t
                          ? '眩晕或击飞'
                          : '无法行动';
            event(m, p, 'rCancel', 2, { x: r.x, z: r.z, reason, cause254 });
            return;
        }
        const final = spec(m, p).r.finalPull,
            stop = final.stopDistanceToCaster ?? 2.5,
            dir = direction(p, r),
            dest = { x: p.x + dir.dx * stop, z: p.z + dir.dz * stop };
        if (D(p, r) < EPS) {
            dest.x = p.x + r.dx * stop;
            dest.z = p.z + r.dz * stop;
        }
        const targets = [];
        for (const u of m.units.filter(u => enemy(m, p, u) && D(u, r) <= final.catchRadius + EPS && !immune(m, u))) {
            const q = pull(m, p, u, dest, final.maxDistance, final.speed, 2, true);
            if (q)
                targets.push({
                    to: u.id,
                    x: q.from.x,
                    z: q.from.z,
                    tx: q.to.x,
                    tz: q.to.z,
                    duration: q.end - q.start,
                });
        }
        event(m, p, 'rEnd', 2, {
            x: r.x,
            z: r.z,
            tx: dest.x,
            tz: dest.z,
            targets,
            duration: final.speed > 0 ? final.maxDistance / final.speed : 0,
        });
    }
    function beginR(m, p, r) {
        const s = state(m, p),
            v = spec(m, p).r;
        r.phase = 'channel';
        r.start = r.end;
        r.end = r.start + v.duration;
        r.nextPulse = r.start + (v.pulseTimes[0] ?? v.duration);
        r.index = 0;
        s.cast = null;
        const u = m.units.find(u => u.id === r.rootTarget);
        if (u && enemy(m, p, u) && D(u, r) <= v.radius + EPS && !immune(m, u))
            native(m, p, 2, () => m.control23(u, 'root23', v.initialRoot, p));
        event(m, p, 'rStart', 2, { x: r.x, z: r.z, duration: v.duration, rootTarget: r.rootTarget });
    }
    function updateR(m, p) {
        const s = state(m, p),
            r = s.r;
        if (!r) return;
        if (!p.alive || cc(m, p) || unavailable(m, p)) {
            finishR(m, p, !p.alive ? 'death' : 'control');
            return;
        }
        if (r.phase === 'windup') {
            if (m.t + EPS >= r.end) beginR(m, p, r);
            else return;
        }
        const v = spec(m, p).r,
            times = v.pulseTimes;
        while (s.r && r.index < times.length && Math.min(m.t, r.end) + EPS >= r.nextPulse) {
            r.index++;
            const targets = [];
            for (const u of m.units.filter(u => enemy(m, p, u) && D(u, r) <= v.radius + EPS)) {
                const landed = doHit(m, p, u, v.pulseDamageBase[rank(p, 2)] + v.pulseDamageAD * p.ad, true, 2);
                if (landed && u.kind === 'hero') refund(m, p, 2, r);
                if (landed && u.alive) {
                    const q = pull(m, p, u, r, v.pulsePull.distance, v.pulsePull.speed, 2);
                    if (q)
                        targets.push({
                            to: u.id,
                            x: q.from.x,
                            z: q.from.z,
                            tx: q.to.x,
                            tz: q.to.z,
                            duration: q.end - q.start,
                        });
                }
            }
            event(m, p, 'rPulse', 2, {
                x: r.x,
                z: r.z,
                index: r.index,
                targets,
                duration: times[r.index - 1] - (times[r.index - 2] ?? 0),
            });
            r.nextPulse = r.start + (times[r.index] ?? v.duration);
        }
        if (s.r && m.t + EPS >= r.end) finishR(m, p);
    }
    function updateFieldSlow(m) {
        for (const u of m.units) {
            let n = 0,
                owner = null;
            for (const p of m.players.filter(p => is(p) && p.alive)) {
                const r = state(m, p).r,
                    rate = spec(m, p).r.slow[rank(p, 2)];
                if (
                    r?.phase === 'channel' &&
                    enemy(m, p, u) &&
                    !immune(m, u) &&
                    D(u, r) <= spec(m, p).r.radius + EPS &&
                    rate > n
                ) {
                    n = rate;
                    owner = p;
                }
            }
            if (n > 0) {
                if (!u.gladiiaSlow171 || u.gladiiaSlow171.owner !== owner.id)
                    m.recordHeroDebuff170?.(owner, u, 0.12, n);
                u.gladiiaSlow171 = { rate: n, owner: owner.id };
            } else delete u.gladiiaSlow171;
        }
    }
    function endE(m, p, c) {
        const s = state(m, p);
        s.cast = null;
        const duration = spec(m, p).e.followup.window;
        s.followupUntil = m.t + duration;
        s.followupTriggers = 0;
        event(m, p, 'eEnd', 1, { duration });
    }
    function updateCast(m, p) {
        const s = state(m, p),
            c = s.cast;
        if (!c || c.slot === 2) return;
        if (!p.alive) {
            s.cast = null;
            return;
        }
        if (c.slot === 1) {
            if (cc(m, p)) {
                endE(m, p, c);
                return;
            }
            const t = Math.max(0, Math.min(1, c.duration > 0 ? (m.t - c.start) / c.duration : 1)),
                desired = { x: c.x + (c.tx - c.x) * t, z: c.z + (c.tz - c.z) * t },
                at = sweep(m, p, desired),
                before = { x: p.x, z: p.z };
            p.x = at.x;
            p.z = at.z;
            p.path = null;
            for (const u of m.units.filter(
                u => enemy(m, p, u) && !c.hits[u.id] && lineHit(u, before, at, spec(m, p).e.width)
            )) {
                c.hits[u.id] = true;
                const v = spec(m, p).e,
                    hitPoint = { x: u.x, z: u.z },
                    visibleTeams171 = ['A', 'E'].filter(team => m.visible(team, u)),
                    landed = BrushImpact2513.resume(m, c, () =>
                        doHit(m, p, u, v.damageBase[rank(p, 1)] + v.damageAD * p.ad, false, 1)
                    );
                if (landed) {
                    if (!immune(m, u)) {
                        u.slow = Math.max(u.slow || 0, v.slowDuration);
                        u.slowPct23 = Math.max(u.slowPct23 || 0, v.slow);
                        m.recordHeroDebuff170?.(p, u, v.slowDuration, v.slow);
                    }
                    event(m, p, 'eHit', 1, { to: u.id, x: hitPoint.x, z: hitPoint.z, duration: 0, visibleTeams171 });
                }
            }
            if (m.t + EPS >= c.end || D(at, desired) > 0.05) endE(m, p, c);
            return;
        }
        if (cc(m, p)) {
            s.cast = null;
            return;
        }
        if (m.t + EPS < c.end) return;
        s.cast = null;
        const v = spec(m, p).q,
            a = { x: c.x, z: c.z },
            b = { x: c.tx, z: c.tz };
        for (const u of m.units.filter(u => enemy(m, p, u) && lineHit(u, a, b, v.width))) {
            const hitPoint = { x: u.x, z: u.z },
                visibleTeams171 = ['A', 'E'].filter(team => m.visible(team, u)),
                landed = BrushImpact2513.resume(m, c, () =>
                    doHit(m, p, u, v.damageBase[rank(p, 0)] + v.damageAD * p.ad, false, 0)
                );
            if (!landed) continue;
            if (u.kind === 'hero') refund(m, p, 0, c);
            let q = null;
            if (u.alive && ['hero', 'minion', 'camp', 'crab'].includes(u.kind) && !immune(m, u)) {
                const dist = D(u, p),
                    stop = v.pull.stopDistanceToCaster,
                    dest =
                        dist > stop
                            ? { x: p.x + ((u.x - p.x) / dist) * stop, z: p.z + ((u.z - p.z) / dist) * stop }
                            : { x: u.x, z: u.z };
                q = pull(m, p, u, dest, v.pull.distance, v.pull.speed, 0);
            }
            event(m, p, 'qHit', 0, {
                to: u.id,
                x: hitPoint.x,
                z: hitPoint.z,
                tx: q?.to.x ?? hitPoint.x,
                tz: q?.to.z ?? hitPoint.z,
                duration: q ? q.end - q.start : 0,
                visibleTeams171,
            });
        }
    }
    function charges(m, p, dt) {
        const s = state(m, p),
            max = spec(m, p).q.charges;
        if (!p.skillLv?.[0]) {
            p.skillCd[0] = 0;
            return;
        }
        if (s.qCharges >= max) {
            s.qProgress = 0;
            p.skillCd[0] = Math.max(0, s.qLockUntil - m.t);
            return;
        }
        const duration = cd(m, p, 0);
        if (duration <= 0) s.qProgress = max;
        else s.qProgress += (dt * (p.buffs?.blue ? 1.2 : 1)) / duration;
        while (s.qCharges < max && s.qProgress >= 1 - EPS) {
            s.qProgress = Math.max(0, s.qProgress - 1);
            s.qCharges++;
        }
        if (s.qCharges >= max) s.qProgress = 0;
        p.skillCd[0] = s.qCharges > 0 ? Math.max(0, s.qLockUntil - m.t) : Math.max(0, (1 - s.qProgress) * cd(m, p, 0));
    }
    P.add = function (o) {
        if (o.kind === 'minion') o.combatLevel171 = Math.min(18, 1 + Math.floor((this.t || 0) / 90));
        else if (o.owner && ['summon', 'construct', 'sentry'].includes(o.kind)) {
            const owner = this.units.find(p => p.id === o.owner);
            if (owner?.level) o.combatLevel171 = owner.level;
        }
        const u = O.add.call(this, o);
        if (is(u)) state(this, u);
        return u;
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (is(p)) state(this, p);
        return out;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, fixed = false, ...a) {
        if (is(p) && !trueDmg && !fixed && slot !== 3 && !this.itemProcDepth160 && !this.extra23 && !building(u)) {
            const l = level(this, u);
            if (l !== null) {
                const talent = spec(this, p).talents.survival;
                n *= 1 + Math.min(talent.maxBonus, Math.max(0, (p.level || 1) - l) * talent.perLevelDamageBonus);
            }
        }
        return O.damage.call(this, p, u, n, magic, trueDmg, slot, fixed, ...a);
    };
    P.skill = function (p, i, point, ...args) {
        if (moving(this, p)) return false;
        if (!is(p)) return O.skill.call(this, p, i, point, ...args);
        if (
            this.gladiiaAiBlock171 === p.id ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            unavailable(this, p) ||
            cc(this, p) ||
            locked(this, p) ||
            !p.skillLv?.[i]
        )
            return false;
        const s = state(this, p),
            v = spec(this, p)[['q', 'e', 'r'][i]],
            sk = this.c.heroes.gladiia.skills[i];
        if (p.mp < sk.mana || (i === 0 ? s.qCharges <= 0 || this.t < s.qLockUntil - EPS : p.skillCd[i] > EPS))
            return false;
        if (i === 1 && p.root23 > 0) return false;
        const d = direction(p, point),
            from = { x: p.x, z: p.z };
        let target = null;
        if (i === 2) {
            if (typeof point?.target === 'string') {
                target = this.units.find(u => u.id === point.target);
                if (
                    !target ||
                    !enemy(this, p, target) ||
                    !this.visible(p.team, target) ||
                    D(p, target) > v.range + EPS
                )
                    return false;
            } else if (validPoint(point))
                target = this.units
                    .filter(
                        u =>
                            enemy(this, p, u) &&
                            this.visible(p.team, u) &&
                            D(p, u) <= v.range + EPS &&
                            D(u, point) <= (v.targetRadius ?? 4)
                    )
                    .sort((a, b) => D(a, point) - D(b, point) || String(a.id).localeCompare(String(b.id)))[0];
            if (!target) return false;
        }
        p.mp -= sk.mana;
        this.cancelRecall(p, '施法中断');
        p.target = null;
        p.attackUntil = 0;
        p.face = Math.abs(d.dz) > 0.01 ? (d.dz >= 0 ? 1 : -1) : p.face;
        p.anim = 'skill' + i;
        if (i === 0) {
            s.qCharges--;
            s.qLockUntil = this.t + v.recastGate;
            const to = sweep(this, from, { x: p.x + d.dx * v.range, z: p.z + d.dz * v.range });
            s.cast = BrushImpact2513.remember(this, {
                slot: 0,
                phase: 'windup',
                start: this.t,
                end: this.t + v.windup,
                duration: v.windup,
                x: p.x,
                z: p.z,
                tx: to.x,
                tz: to.z,
                refunded: false,
            });
            charges(this, p, 0);
            event(this, p, 'qCast', 0, { tx: to.x, tz: to.z, duration: v.windup });
        } else if (i === 1) {
            p.skillCd[1] = cd(this, p, 1);
            s.eCastCooldown = p.skillCd[1];
            s.followupUntil = 0;
            s.followupTriggers = 0;
            const to = sweep(this, from, { x: p.x + d.dx * v.range, z: p.z + d.dz * v.range });
            s.cast = BrushImpact2513.remember(this, {
                slot: 1,
                phase: 'dash',
                start: this.t,
                end: this.t + v.duration,
                duration: v.duration,
                x: p.x,
                z: p.z,
                tx: to.x,
                tz: to.z,
                hits: {},
            });
            event(this, p, 'eCast', 1, { tx: to.x, tz: to.z, duration: v.duration });
        } else {
            s.r = {
                slot: 2,
                phase: 'windup',
                x: target.x,
                z: target.z,
                start: this.t,
                end: this.t + v.windup,
                duration: v.windup,
                dx: d.dx,
                dz: d.dz,
                rootTarget: target.id,
                refunded: false,
            };
            s.cast = { ...s.r, tx: target.x, tz: target.z };
            event(this, p, 'rWindup', 2, {
                x: target.x,
                z: target.z,
                tx: target.x,
                tz: target.z,
                duration: v.windup,
                rootTarget: target.id,
            });
        }
        this.emit({
            type: 'skill',
            hero: 'gladiia',
            from: p.id,
            team: p.team,
            slot: i,
            x: i === 2 ? target.x : p.x,
            z: i === 2 ? target.z : p.z,
        });
        return true;
    };
    P.attack = function (p, ...a) {
        if (moving(this, p) || locked(this, p)) return false;
        return O.attack.call(this, p, ...a);
    };
    P.move = function (p, ...a) {
        if (moving(this, p) || (is(p) && state(this, p).cast?.slot === 1)) return false;
        const field = p.gladiiaSlow171?.rate || 0,
            existing = p.slow > 0 ? (p.slowPct23 ?? 0.4) : 0;
        if (field <= existing) return O.move.call(this, p, ...a);
        const oldSlow = p.slow,
            oldPct = p.slowPct23,
            oldApplying = this.controlApplying163;
        this.controlApplying163 = true;
        p.slow = Math.max(p.slow || 0, 0.0001);
        p.slowPct23 = field;
        this.controlApplying163 = oldApplying;
        try {
            return O.move.call(this, p, ...a);
        } finally {
            this.controlApplying163 = true;
            p.slow = oldSlow || 0;
            if (oldPct === undefined) delete p.slowPct23;
            else p.slowPct23 = oldPct;
            this.controlApplying163 = oldApplying;
        }
    };
    for (const k of ['summon', 'restore1515', 'itemActive160'])
        P[k] = function (p, ...a) {
            if (channel(this, p)) return false;
            return O[k].call(this, p, ...a);
        };
    P.intent = function (id, c, ...a) {
        const p = this.players.find(p => p.id === id);
        if (p && channel(this, p) && ['attack', 'skill', 'heal', 'summon', 'item160', 'recall'].includes(c?.type))
            return false;
        return O.intent.call(this, id, c, ...a);
    };
    P.control23 = function (u, k, t, ...a) {
        const out = O.control23.call(this, u, k, t, ...a);
        if (t > 0 && is(u) && state(this, u).r && ['stun', 'silence23', 'suppress23'].includes(k) && u[k] > 0)
            finishR(this, u, 'control');
        return out;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        const prev = this.gladiiaAiBlock171;
        this.gladiiaAiBlock171 = p.id;
        let out;
        try {
            out = O.ai.call(this, p, dt);
        } finally {
            this.gladiiaAiBlock171 = prev;
        }
        if (unavailable(this, p) || cc(this, p) || locked(this, p) || this.t < (p.gladiiaThink171 || 0)) return out;
        p.gladiiaThink171 = this.t + 0.25;
        const list = this.enemies(p, spec(this, p).r.range).filter(u => enemy(this, p, u)),
            u = list.find(u => u.kind === 'hero') || list.find(u => ['camp', 'crab', 'minion'].includes(u.kind));
        if (!u) return out;
        if (
            u.kind === 'hero' &&
            (list.filter(q => q.kind === 'hero' && D(q, u) < spec(this, p).r.radius).length >= 2 ||
                u.hp / u.maxHp < 0.55) &&
            this.skill(p, 2, { x: u.x, z: u.z, target: u.id })
        )
            return out;
        if (D(p, u) > 9 && this.skill(p, 0, u)) return out;
        if (D(p, u) < 13 && (state(this, p).qCharges > 0 || p.skillCd[2] <= 0) && this.skill(p, 1, u)) return out;
        this.skill(p, 0, u);
        return out;
    };
    P.captureReplay165 = function (force = false, views) {
        if (this.gladiiaReplayGate171) {
            const request = this.gladiiaReplayRequest171 || (this.gladiiaReplayRequest171 = {});
            request.capture = true;
            request.force = !!(request.force || force);
            return;
        }
        return O.captureReplay165.call(this, force, views);
    };
    P.finishReplay165 = function (reason = '对局结束') {
        if (this.gladiiaReplayGate171) {
            const request = this.gladiiaReplayRequest171 || (this.gladiiaReplayRequest171 = {});
            request.finishReason = reason;
            return this.replay165?.meta;
        }
        return O.finishReplay165.call(this, reason);
    };
    P.tick = function (dt = 0.05) {
        if (this.result) return O.tick.call(this, dt);
        const deferReplay = !!(this.replay165 && !this.replay165.done && this.players.some(is)),
            previousGate = this.gladiiaReplayGate171 || 0;
        let completed = false;
        if (deferReplay) this.gladiiaReplayGate171 = previousGate + 1;
        try {
            updateMotions(this);
            for (const p of this.players.filter(is)) {
                if (state(this, p).r && (!p.alive || cc(this, p))) finishR(this, p, !p.alive ? 'death' : 'control');
            }
            updateFieldSlow(this);
            const before = this.t,
                out = O.tick.call(this, dt),
                elapsed = this.t - before;
            updateMotions(this);
            for (const p of this.players.filter(is)) {
                const s = state(this, p);
                if (!p.alive) {
                    if (s.r) finishR(this, p, 'death');
                    s.cast = null;
                    s.followupUntil = 0;
                    s.wasAlive = false;
                } else {
                    if (!s.wasAlive) {
                        s.life++;
                        s.wasAlive = true;
                    }
                    updateCast(this, p);
                    updateR(this, p);
                }
                charges(this, p, elapsed);
            }
            updateFieldSlow(this);
            const regen = this.c.heroes.gladiia?.mechanics171?.talents?.aegir,
                interval = regen?.interval ?? 0.25;
            this.gladiiaRegenCarry171 = (this.gladiiaRegenCarry171 || 0) + elapsed;
            while (interval > 0 && this.gladiiaRegenCarry171 >= interval - EPS) {
                this.gladiiaRegenCarry171 = Math.max(0, this.gladiiaRegenCarry171 - interval);
                const active = new Set(this.players.filter(p => is(p) && p.alive).map(p => p.team));
                for (const u of this.players.filter(p => p.alive && active.has(p.team))) {
                    const rate = is(u)
                        ? regen.selfMaxHpPerSecond +
                          (regen.selfReceivesAllyBonus ? regen.otherAbyssalMaxHpPerSecond : 0)
                        : u.hero === 'ulpian' || this.c.heroes[u.hero]?.abyssalHunter171
                          ? regen.otherAbyssalMaxHpPerSecond
                          : 0;
                    if (rate) this.heal(u, u.maxHp * rate * interval, u, 'itemRegen');
                }
            }
            completed = true;
            return out;
        } finally {
            if (deferReplay) {
                this.gladiiaReplayGate171 = previousGate;
                if (!previousGate) {
                    const request = this.gladiiaReplayRequest171;
                    delete this.gladiiaReplayRequest171;
                    if (completed && request) {
                        if (request.capture) O.captureReplay165.call(this, !!request.force);
                        if (request.finishReason !== undefined) O.finishReplay165.call(this, request.finishReason);
                    }
                }
            }
        }
    };
    P.snapshot = function (team) {
        const s = O.snapshot.call(this, team),
            byId = SnapshotIndex173.map(this, 'units'),
            ids = new Set(s.units.map(u => u.id));
        const centerVisible = (r, ownerTeam) =>
            !team ||
            team === ownerTeam ||
            this.visible(team, { x: r.x, z: r.z, team: ownerTeam, kind: 'field', alive: true });
        s.gladiiaZones171 = this.players
            .filter(p => is(p) && p.alive && state(this, p).r && centerVisible(state(this, p).r, p.team))
            .map(p => {
                const r = state(this, p).r;
                return {
                    owner: p.id,
                    team: p.team,
                    x: r.x,
                    z: r.z,
                    phase: r.phase,
                    start: r.start,
                    end: r.end,
                    nextPulse: r.nextPulse,
                };
            });
        const eventIds = new Set(s.events.map(e => e.id));
        for (const e of this.events) {
            if (
                e.type === 'gladiia171' &&
                ['qHit', 'eHit'].includes(e.stage) &&
                !eventIds.has(e.id) &&
                this.t - e.time < 1.2 &&
                (!team || e.visibleTeams171?.includes(team)) &&
                (!team || e.team === team || ids.has(e.from))
            )
                s.events.push(e);
        }
        s.events.sort((a, b) => a.id - b.id);
        s.events = s.events.map(e => {
            if (e.type !== 'gladiia171') return e;
            const clean = { ...e };
            delete clean.visibleTeams171;
            if (Array.isArray(clean.targets)) clean.targets = clean.targets.filter(q => ids.has(q.to));
            return clean;
        });
        for (const row of s.units) {
            const u = byId.get(row.id);
            row.gladiiaDisplacement171 = null;
            row.gladiiaSlow171 = null;
            if (Number.isFinite(u?.combatLevel171)) row.combatLevel171 = u.combatLevel171;
            if (u?.gladiiaMotion171)
                row.gladiiaDisplacement171 =
                    !team || team === u.team
                        ? JSON.parse(JSON.stringify(u.gladiiaMotion171))
                        : { active: true, end: u.gladiiaMotion171.queue.at(-1)?.end };
            if (u?.gladiiaSlow171) {
                row.gladiiaSlow171 = { ...u.gladiiaSlow171 };
                row.slow = Math.max(row.slow || 0, 0.12);
                row.slowPct23 = Math.max(u.slow > 0 ? (u.slowPct23 ?? 0.4) : 0, u.gladiiaSlow171.rate);
            }
            if (is(u)) {
                const st = state(this, u),
                    rShown = !st.r || centerVisible(st.r, u.team);
                row.gladiia171 = {
                    qCharges: st.qCharges,
                    qRechargeRemaining:
                        st.qCharges >= spec(this, u).q.charges ? 0 : (1 - st.qProgress) * cd(this, u, 0),
                    qRechargeDuration: cd(this, u, 0),
                    qLockRemaining: Math.max(0, st.qLockUntil - this.t),
                    followupRemaining: Math.max(0, st.followupUntil - this.t),
                    followupTriggers: st.followupTriggers,
                    eRefundAmount: st.eCastCooldown * spec(this, u).e.followup.refundFractionOfCastCooldown,
                    cast: st.cast
                        ? st.cast.slot === 2 && !rShown
                            ? {
                                  slot: 2,
                                  phase: st.cast.phase,
                                  start: st.cast.start,
                                  end: st.cast.end,
                                  duration: st.cast.duration,
                              }
                            : JSON.parse(JSON.stringify(st.cast))
                        : null,
                    r: st.r && rShown ? JSON.parse(JSON.stringify(st.r)) : null,
                };
            }
        }
        return s;
    };
})(Match);
