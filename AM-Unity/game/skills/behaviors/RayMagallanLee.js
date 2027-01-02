(function installTrio209(Match, ray, magallan, lee) {
    const P = Match.prototype;
    if (P.trioIs209) return;
    const old = {};
    for (const k of [
        'tick',
        'stats',
        'emit',
        'damage',
        'attack',
        'visible',
        'visionSources',
        'snapshot',
        'ai',
        'move',
        'navigate',
        'intent',
        'baseRange149k',
    ])
        old[k] = P[k];
    const is = p => !!p && p.kind === 'hero' && ['ray', 'magallan', 'lee'].includes(p.hero) && !p.trainingDummy176;
    const pos = u => ({ x: u.x, z: u.z }),
        point = u => Number.isFinite(u?.x) && Number.isFinite(u?.z) && Math.abs(u.x) < 1000 && Math.abs(u.z) < 1000;
    const d = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        eps = 1e-6;
    const mobile = u =>
        u?.alive && !['base', 'tower', 'sentry', 'trioMimic'].includes(u.kind) && !u.chess23 && !u.noTarget201;
    const clear = (m, p) =>
        p.alive &&
        !(
            p.stun > 0 ||
            p.suppress23 > 0 ||
            p.air149y?.until > m.t ||
            p.timeEnd159F?.until > m.t ||
            p.shop160?.stasis > m.t
        );
    const legal = (m, p, u) => mobile(u) && u.team !== p.team && !m.schwarzUntargetable149m?.(u);
    const rank = (p, i) => p.skillLv[i] || 0,
        haste = (p, n) => (n * 100) / (100 + Math.max(-90, p.haste || 0));
    const bonus = (m, p) => {
        const b = m.base149k(p);
        return Math.max(0, p.ad - b.ad - (p.level - 1) * b.adPer);
    };
    const select = (m, p, q, valid) => {
        if (!point(q)) return null;
        const id = q.target ?? q.to ?? q.id;
        if (id != null) return m.units.find(u => u.id === id && valid(u)) || null;
        return m.units.filter(u => valid(u) && d(u, q) <= 3).sort((a, b) => d(a, q) - d(b, q))[0] || null;
    };
    function segment(u, a, b, r) {
        const dx = b.x - a.x,
            dz = b.z - a.z,
            n = dx * dx + dz * dz;
        if (n < eps) return d(u, a) <= r ? 0 : Infinity;
        const t = ((u.x - a.x) * dx + (u.z - a.z) * dz) / n;
        if (t < 0 || t > 1 || Math.hypot(u.x - a.x - t * dx, u.z - a.z - t * dz) > r) return Infinity;
        return t;
    }
    function toward(a, b, n, angle = 0) {
        const t = Math.atan2(b.z - a.z, b.x - a.x) + angle;
        return { x: a.x + Math.cos(t) * n, z: a.z + Math.sin(t) * n };
    }
    function land(m, p, q, max) {
        if (!point(q) || d(p, q) > max + eps || !m.nav.walkClear24(q.x, q.z)) return null;
        const v = m.nav.resolve(q.x, q.z);
        return d(q, v) < 1 ? pos(v) : null;
    }
    function displace(m, u, goal, cross = false) {
        const a = pos(u),
            n = Math.max(1, Math.ceil(d(a, goal) / 0.4));
        if (cross && m.nav.walkClear24(goal.x, goal.z)) {
            u.x = goal.x;
            u.z = goal.z;
        } else
            for (let i = 1; i <= n; i++) {
                const x = a.x + ((goal.x - a.x) * i) / n,
                    z = a.z + ((goal.z - a.z) * i) / n;
                if (!m.nav.walkClear24(x, z)) break;
                u.x = x;
                u.z = z;
            }
        u.dest = u.path = u.goal = null;
    }
    const find = (m, id) => m.units.find(u => u.id === id);
    function event(m, p, action, a = p, b = a, more = {}) {
        m.emit({
            type: 'trio209',
            hero: p.hero,
            action,
            from: p.id,
            ...(a.owner === p.id ? { actor: a.id } : {}),
            team: p.team,
            x: a.x,
            z: a.z,
            tx: b.x,
            tz: b.z,
            ...(b.id && b !== p ? { to: b.id } : {}),
            ...more,
        });
    }
    const control = (m, p, u, k, t) => {
        if (u.alive && !u.boss23 && !u.objective) m.withHeroSource170(p, () => m.control23(u, k, t));
    };
    const slow = (m, p, u, f, t) => {
        if (!u.alive || u.boss23 || u.objective) return;
        u.slowPct23 = u.slow > 0 ? Math.max(u.slowPct23 || 0, f) : f;
        u.slow = Math.max(u.slow || 0, t);
        m.recordHeroDebuff170?.(p, u, t, f);
    };
    const hit = (m, p, u, n, magic, i) => {
        if (!legal(m, p, u)) return false;
        const hp = u.hp,
            sh = u.shield || 0;
        m.damage(p, u, n, magic, false, i);
        return u.hp < hp || (u.shield || 0) < sh;
    };
    function spend(m, p, i, mana, cooldown) {
        if (p.mp + eps < mana || p.skillCd[i] > eps) return false;
        p.mp -= mana;
        p.skillCd[i] = haste(p, cooldown);
        m.cancelRecall(p, '施法');
        return true;
    }
    const mod = {};
    function S(m, p) {
        return (
            p.trioState209 ||
            (p.trioState209 = { ...mod[p.hero].init(m, p), summons: [], serial: 0, alive: p.alive !== false })
        );
    }
    function summon(m, p, kind, q, more) {
        const s = S(m, p),
            unit = {
                id: p.id + ':trio209:' + ++s.serial,
                owner: p.id,
                kind,
                team: p.team,
                face: p.face || 1,
                x: q.x,
                z: q.z,
                ...more,
            };
        s.summons.push(unit);
        return unit;
    }
    const api = {
        S,
        rank,
        eps,
        pos,
        point,
        d,
        mobile,
        clear,
        legal,
        haste,
        bonus,
        select,
        segment,
        toward,
        land,
        displace,
        find,
        event,
        control,
        slow,
        hit,
        spend,
        summon,
    };
    function install(hero, factory) {
        mod[hero] = factory({
            ...api,
            Q: m => SkillKit.slot(m, hero, 0),
            E: m => SkillKit.slot(m, hero, 1),
            R: m => SkillKit.slot(m, hero, 2),
            talent: m => SkillKit.talent(m, hero),
        });
    }
    install('ray', ray);
    install('magallan', magallan);
    install('lee', lee);
    P.trioIs209 = is;
    P.trioMarkPriority209 = function (p, u) {
        const owners = u?.trioLeeMarks209;
        if (!owners) return 0;
        return this.players.some(v => v.hero === 'lee' && v.team === p.team && v.alive && owners[v.id] > this.t)
            ? 3
            : 0;
    };
    P.trioAutoPick209 = function (p, targets) {
        return targets.find(u => this.trioMarkPriority209(p, u) > 0) || targets[0];
    };
    P.trioSkill209 = function (p, i, q) {
        if (
            !is(p) ||
            this.result ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !rank(p, i) ||
            !clear(this, p) ||
            p.silence23 > 0
        )
            return false;
        return mod[p.hero].skill(this, p, i, q) === true;
    };
    P.trioBasicReady209 = function (p, u) {
        return !mod[p.hero].attackBlocked?.(this, p, u);
    };
    P.rayReach209 = function (p, u) {
        return mod.ray.reach(this, p, u);
    };
    P.baseRange149k = function (p, ...a) {
        const r = old.baseRange149k.call(this, p, ...a);
        return is(p) ? (mod[p.hero].range?.(this, p, r) ?? r) : r;
    };
    P.stats = function (p, ...a) {
        const r = old.stats.call(this, p, ...a);
        if (is(p)) mod[p.hero].stats?.(this, p);
        return r;
    };
    P.attack = function (p, u, ...a) {
        if (is(p) && !this.trioBasicReady209(p, u)) return false;
        return old.attack.call(this, p, u, ...a);
    };
    P.emit = function (e) {
        const result = old.emit.call(this, e);
        if (e.type === 'attack' && e.hero && mod[e.hero] && !e.silent) {
            const p = this.players.find(v => v.id === e.from),
                u = find(this, e.to);
            if (is(p) && u) mod[p.hero].shot?.(this, p, u);
        }
        return result;
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, fixed = false, ...a) {
        if (!u?.alive) return old.damage.call(this, p, u, n, magic, trueDmg, slot, fixed, ...a);
        if (u.kind === 'trioMimic') {
            const owner = this.players.find(v => v.id === u.owner);
            if (owner && p.team !== u.team) mod.ray.contact(this, owner, u, p);
            return 0;
        }
        if (is(u) && mod[u.hero].avoid?.(this, u, p, magic, trueDmg, fixed)) return 0;
        const wasAlive = u.alive,
            hp = u.hp,
            shield = u.shield || 0;
        if (is(p) && !fixed) n = mod[p.hero].outgoing?.(this, p, u, n, slot) ?? n;
        const r = old.damage.call(this, p, u, n, magic, trueDmg, slot, fixed, ...a);
        if (wasAlive && (u.hp < hp || (u.shield || 0) < shield)) {
            if (is(p)) mod[p.hero].dealt?.(this, p, u);
            if (is(u)) mod[u.hero].taken?.(this, u, p);
            if (!u.alive && is(u)) clearOnDeath(this, u);
        }
        return r;
    };
    function clearOnDeath(m, p) {
        const s = S(m, p);
        if (!s.alive) return;
        s.alive = false;
        mod[p.hero].death?.(m, p);
        s.summons = [];
        s.serial++;
    }
    P.tick = function (dt = 0.05, ...a) {
        const was = this.t,
            r = old.tick.call(this, dt, ...a),
            step = this.t - was;
        if (step <= 0) return r;
        for (const p of this.players) {
            if (!is(p)) continue;
            const s = S(this, p);
            if (!p.alive) {
                clearOnDeath(this, p);
                continue;
            }
            if (!s.alive) {
                s.alive = true;
                mod[p.hero].respawn?.(this, p);
            }
            mod[p.hero].tick(this, p, step);
        }
        return r;
    };
    P.ai = function (p, dt, ...a) {
        if (!is(p)) return old.ai.call(this, p, dt, ...a);
        // Preserve map objectives, shop, learning and the established retreat policy.
        const r = old.ai.call(this, p, dt, ...a),
            s = S(this, p);
        if (!clear(this, p) || p.silence23 > 0 || this.t < (s.thinkAt || 0)) return r;
        s.thinkAt = this.t + 0.3;
        mod[p.hero].ai(this, p);
        return r;
    };
    P.visionSources = function (team, ...a) {
        const base = old.visionSources.call(this, team, ...a),
            roster = this.trioRoster209 || (this.trioRoster209 = this.players.filter(is));
        if (!roster.length) return base;
        const out = base.slice();
        for (const p of roster) {
            if (p.team !== team || !p.alive) continue;
            for (const v of S(this, p).summons)
                if (!v.returning) {
                    const sight =
                        p.hero === 'ray' ? SkillKit.slot(this, p, 0).radius : SkillKit.slot(this, p, 1).visionRadius;
                    out.push({ x: v.x, z: v.z, r: sight, detectR: p.hero === 'ray' ? sight : 0, kind: 'trio209' });
                }
        }
        return out;
    };
    P.visible = function (team, u, sources, ...a) {
        if (team && u?.team !== team && u.trioBlinkUntil209 > this.t) return false;
        if (team && u?.team !== team && u.trioStealthUntil209 > this.t && (u.revealed?.[team] || 0) <= this.t) {
            const src = sources || this.visionSources(team);
            if (!src.some(s => detects(this.map, s, u))) return false;
        }
        return old.visible.call(this, team, u, sources, ...a);
    };
    for (const k of ['navigate', 'move'])
        P[k] = function (p, ...a) {
            if (is(p) && mod[p.hero].immobile?.(this, p)) return false;
            return old[k].call(this, p, ...a);
        };
    registerCastMoveLock(['ray', 'lee'], (m, p) => mod[p.hero].immobile?.(m, p));
    P.intent = function (id, c, ...a) {
        const p = this.players.find(h => h.id === id);
        if (is(p) && c?.type === 'skill' && c.p && typeof (c.target ?? c.target199) === 'string')
            c = { ...c, p: { ...c.p, target: c.target ?? c.target199 } };
        if (
            is(p) &&
            p.hero === 'ray' &&
            !p.bot &&
            p.alive &&
            !this.result &&
            c?.type === 'attack' &&
            S(this, p).selectUntil > this.t
        )
            return this.skill(p, 2, { ...c.p, target: c.target199 ?? c.target });
        return old.intent.call(this, id, c, ...a);
    };
    P.snapshot = function (team, ...a) {
        const out = old.snapshot.call(this, team, ...a),
            ids = new Set(out.units.map(v => v.id)),
            byId = new Map(this.players.map(v => [v.id, v]));
        out.trioSummons209 = [];
        const sources = team ? this.visionSources(team) : [];
        for (const p of this.players) {
            if (!is(p) || !p.alive) continue;
            for (const u of S(this, p).summons) {
                if (
                    team &&
                    team !== p.team &&
                    (u.kind === 'mimic' ||
                        !this.visible(team, { ...u, kind: 'minion', alive: true }, sources) ||
                        (u.stealthEnd > this.t && !sources.some(s => detects(this.map, s, u))))
                )
                    continue;
                out.trioSummons209.push({
                    id: u.id,
                    owner: !team || ids.has(p.id) ? p.id : null,
                    team: p.team,
                    kind: u.kind,
                    mode: u.mode,
                    face: u.face,
                    returning: !!u.returning,
                    x: u.x,
                    z: u.z,
                    ...(u.camp ? { camp: u.camp } : {}),
                    ...(ids.has(u.target) ? { target: u.target } : {}),
                });
            }
        }
        out.units = out.units.filter(row => {
            if (row.kind !== 'trioMimic') return true;
            if (!team || row.team === team) return false;
            row.kind = 'camp';
            row.team = 'N';
            return true;
        });
        for (const row of out.units) {
            const p = byId.get(row.id);
            if (is(p)) {
                const state = S(this, p),
                    v = (row.trio209 = mod[p.hero].view(this, p));
                // Do not broadcast future endpoints. The trail ends at the last
                // visible simulated point and disappears on collision or fog entry.
                if (p.hero === 'lee' || p.hero === 'ray') {
                    v.shots = [];
                    const append = shot => {
                        if (
                            team &&
                            p.team !== team &&
                            !this.visible(
                                team,
                                { x: shot.x, z: shot.z, kind: 'minion', team: p.team, alive: true },
                                sources
                            )
                        )
                            return;
                        const dx = shot.end.x - shot.x,
                            dz = shot.end.z,
                            len = Math.hypot(dx, dz);
                        if (len > eps) v.shots.push({ x: shot.x, z: shot.z, dx: dx / len, dz: dz / len });
                    };
                    if (p.hero === 'lee') for (const card of state.cards) append(card);
                    else if (state.bullet) append(state.bullet);
                }
                // Only the owner team gets selection clocks and an aiming endpoint.
                if (!team || p.team === team) {
                    const target = state.aim?.id || state.channel?.target;
                    if (target && ids.has(target)) v.targetId = target;
                    if (p.hero === 'lee' && state.marks.length) {
                        // Group on target and count down to the earliest detonation.
                        const marks = (v.marks = []);
                        for (const card of state.marks)
                            if (ids.has(card.id) && card.end > this.t) {
                                let mark = marks.find(x => x.id === card.id);
                                if (!mark) marks.push((mark = { id: card.id, n: 0, remaining: card.end - this.t }));
                                mark.n++;
                                mark.remaining = Math.min(mark.remaining, card.end - this.t);
                            }
                    }
                    if (p.hero === 'ray') {
                        if (state.roll > this.t) v.rollRemaining = state.roll - this.t;
                        if (state.selectUntil > this.t) v.selectRemaining = state.selectUntil - this.t;
                        if (state.aim) v.aimRemaining = Math.max(0, state.aim.end - this.t);
                    } else if (p.hero === 'magallan' && state.charges < SkillKit.slot(this, p, 1).charges)
                        v.rechargeIn = Math.max(0, state.rechargeAt - this.t);
                }
            }
            const marks = [];
            for (const owner of this.trioRoster209 || this.players) {
                if (owner.hero !== 'lee' || !owner.alive) continue;
                for (const v of S(this, owner).marks)
                    if (v.id === row.id && v.end > this.t)
                        marks.push({
                            owner: !team || ids.has(owner.id) ? owner.id : null,
                            remaining: v.end - this.t,
                            amp: v.amp,
                        });
            }
            if (marks.length) row.trioMarks209 = marks;
        }
        out.events = out.events.filter(e => {
            if (e.type !== 'trio209' || !team || e.team === team) return true;
            if (
                ['magDeploy', 'rayMimic'].includes(e.action) ||
                (e.actor && !out.trioSummons209.some(o => o.id === e.actor))
            )
                return false;
            return (
                ids.has(e.from) &&
                (!e.to || ids.has(e.to)) &&
                [pos(e), { x: e.tx, z: e.tz }].every(v =>
                    this.visible(team, { ...v, kind: 'minion', team: e.team, alive: true }, sources)
                )
            );
        });
        return out;
    };
})(
    Match,
    function ray209({
        Q,
        E,
        R,
        talent,
        S,
        rank,
        eps,
        pos,
        point,
        d,
        clear,
        legal,
        haste,
        bonus,
        select,
        segment,
        toward,
        land,
        displace,
        find,
        event,
        control,
        slow,
        hit,
        spend,
        summon,
    }) {
        const pet = (m, p) => S(m, p).summons[0],
            sees = (m, p, u) => {
                const v = pet(m, p);
                return !!(u && v && !v.returning && d(u, v) <= Q(m).radius + eps);
            };
        function rate(m, p) {
            const s = S(m, p);
            if (s.boost > m.t) return R(m).attackSpeed[Math.max(0, rank(p, 2) - 1)];
            if (s.ammo <= 0) return talent(m).emptyAttackSpeed;
            const base = m.base149k(p);
            return Math.min(operatorLimits.attackSpeedCap, base.as + base.asPer * (p.level - 1));
        }
        function cadence(m, p) {
            p.as = rate(m, p);
            p.atkCd = 1 / p.as;
        }
        function stats(m, p) {
            const s = S(m, p),
                items = m.items160(p).list;
            p.ad +=
                talent(m).attackDamagePerAttackSpeed *
                items.reduce(
                    (sum, it) =>
                        sum + ((it.stats || it).asPct || 0) + ((it.stats || it).as || 0) / m.c.heroes.ray.base.as,
                    0
                );
            p.maxMp = p.mp = 0;
            if (s.speedUntil > m.t) p.speed *= E(m).speedMultiplier;
            cadence(m, p);
        }
        function noDummy(m, v) {
            if (v?.dummy) {
                m.units = m.units.filter(u => u.id !== v.dummy);
                delete v.dummy;
            }
        }
        function home(m, p, kind, aim) {
            const s = S(m, p),
                v = pet(m, p);
            if (!v || v.returning) return;
            noDummy(m, v);
            v.returning = kind;
            v.aim = point(aim) ? pos(aim) : null;
            if (v.source === 'q') p.skillCd[0] = haste(p, Q(m).cooldowns[Math.max(0, rank(p, 0) - 1)]);
            if (v.source === 'e' || v.target) p.skillCd[1] = haste(p, E(m).cooldowns[Math.max(0, rank(p, 1) - 1)]);
            event(m, p, 'rayRecall', v, p, { mode: kind });
        }
        function bite(m, p, v, u) {
            noDummy(m, v);
            v.kind = 'sandbeast';
            v.mode = 'bite';
            v.target = u.id;
            v.x = u.x;
            v.z = u.z;
            v.end = m.t + E(m).duration;
            v.shots = 0;
            const n = rank(p, 1);
            if (n && hit(m, p, u, E(m).baseDamage[n - 1] + E(m).bonusAttackDamageRatio * bonus(m, p), false, 1))
                slow(m, p, u, E(m).slow, E(m).slowDuration);
            event(m, p, 'rayBite', v, u, { duration: E(m).duration });
        }
        function prey(m, p, v) {
            return m.units
                .filter(u => legal(m, p, u) && sees(m, p, u) && m.visible(p.team, u))
                .sort((a, b) => Number(b.kind === 'hero') - Number(a.kind === 'hero') || d(a, v) - d(b, v))[0];
        }
        function reveal(m, p, v) {
            noDummy(m, v);
            v.kind = 'sandbeast';
            const u = prey(m, p, v);
            if (u) bite(m, p, v, u);
            else {
                v.mode = 'revealed';
                v.end = m.t + E(m).revealDuration;
                event(m, p, 'rayMimic', v, v, { mode: 'reveal' });
            }
        }
        function roll(m, p, q) {
            if (!point(q) || d(q, p) < eps || p.root23 > 0) return false;
            const a = pos(p);
            displace(m, p, toward(p, q, Q(m).rollDistance));
            S(m, p).roll = 0;
            S(m, p).ammo = Math.min(talent(m).ammoCap, S(m, p).ammo + Q(m).rollAmmo);
            cadence(m, p);
            event(m, p, 'rayRoll', a, p);
            return true;
        }
        function skill(m, p, i, q) {
            const s = S(m, p),
                v = pet(m, p),
                k = rank(p, i) - 1;
            if (i === 0) {
                if (s.roll > m.t) return roll(m, p, q);
                if (v) {
                    if (v.returning) return false;
                    home(m, p, 'roll', q);
                    return true;
                }
                const dest = land(m, p, q, Q(m).range);
                if (!dest || !spend(m, p, i, SkillKit.slot(m, p, i).mana, 0)) return false;
                summon(m, p, 'sandbeast', dest, {
                    source: 'q',
                    mode: 'patrol',
                    anchor: dest,
                    end: m.t + Q(m).patrolDuration,
                    born: m.t,
                });
                event(m, p, 'rayDeploy', p, dest);
                return true;
            }
            if (i === 1) {
                if (v) {
                    if (v.returning) return false;
                    if (v.kind === 'mimic') {
                        home(m, p, 'recall');
                        return true;
                    }
                    if (v.mode === 'bite' || p.skillCd[1] > eps) return false;
                    const u = prey(m, p, v);
                    if (!u) return false;
                    bite(m, p, v, u);
                    return true;
                }
                if (!point(q)) return false;
                const corpses = s.corpses
                    .filter(
                        c =>
                            c.until > m.t &&
                            d(c, p) <= E(m).range &&
                            d(c, q) < E(m).corpsePickRadius &&
                            !find(m, c.id)?.alive
                    )
                    .sort((a, b) => d(a, q) - d(b, q));
                const corpse = corpses[0];
                if (!corpse || !spend(m, p, i, SkillKit.slot(m, p, i).mana, 0)) return false;
                s.corpses = s.corpses.filter(c => c !== corpse);
                const beast = summon(m, p, 'mimic', corpse, {
                    source: 'e',
                    mode: 'mimic',
                    camp: corpse.camp,
                    end: m.t + E(m).mimicDuration,
                });
                // An enemy can actually target the fake monster. Damage to it only reveals the decoy.
                beast.dummy = beast.id;
                m.add({
                    id: beast.id,
                    kind: 'trioMimic',
                    owner: p.id,
                    team: p.team,
                    x: beast.x,
                    z: beast.z,
                    camp: beast.camp,
                    maxHp: corpse.maxHp,
                    armor: 0,
                    mr: 0,
                });
                event(m, p, 'rayMimic', p, beast, { to: undefined, mode: 'deploy' });
                return true;
            }
            if (s.aim || s.boost > m.t) return false;
            if (s.selectUntil > m.t) {
                const u = select(
                    m,
                    p,
                    q,
                    u => legal(m, p, u) && m.visible(p.team, u) && (sees(m, p, u) || d(p, u) <= R(m).range + eps)
                );
                if (!u) return false;
                s.selectUntil = 0;
                s.aim = { id: u.id, end: m.t + R(m).aimDuration };
                event(m, p, 'rayAim', p, u, { duration: R(m).aimDuration, mode: 'aim' });
                return true;
            }
            if (!spend(m, p, i, SkillKit.slot(m, p, i).mana, 0)) return false;
            s.ammo = talent(m).ammoCap;
            s.selectUntil = m.t + R(m).selectDuration;
            cadence(m, p);
            event(m, p, 'rayAim', p, p, { duration: R(m).selectDuration, mode: 'select' });
            return true;
        }
        function expire(m, p) {
            const s = S(m, p);
            s.aim = null;
            s.selectUntil = 0;
            p.skillCd[2] = haste(p, R(m).cooldowns[Math.max(0, rank(p, 2) - 1)]);
        }
        function fire(m, p, u) {
            const s = S(m, p),
                boosted = sees(m, p, u),
                n = Math.max(0, rank(p, 2) - 1);
            expire(m, p);
            s.boost = m.t + R(m).duration;
            s.ammo = Math.max(0, talent(m).ammoCap - 1);
            s.nextLoad = m.t + R(m).reloadInterval;
            s.bullet = {
                ...pos(p),
                end: pos(u),
                n:
                    (boosted ? R(m).enhancedBaseDamage : R(m).baseDamage)[n] +
                    bonus(m, p) * (boosted ? R(m).enhancedBonusAttackDamageRatio : R(m).bonusAttackDamageRatio),
                boosted,
            };
            cadence(m, p);
            event(m, p, 'rayFire', p, u, { enhanced: boosted });
        }
        function tick(m, p, dt) {
            const s = S(m, p),
                v = pet(m, p);
            s.corpses = s.corpses.filter(c => c.until > m.t);
            if (v) {
                if (v.returning) {
                    const l = d(v, p),
                        travel = Q(m).returnSpeed * dt;
                    if (l <= travel + 0.1) {
                        s.summons = [];
                        if (v.shots != null) {
                            s.ammo = Math.min(talent(m).ammoCap, s.ammo + v.shots);
                            s.speedUntil = m.t + E(m).speedDuration;
                            m.stats(p);
                        }
                        if (v.returning === 'roll') {
                            s.roll = m.t + Q(m).rollWindow;
                            if (v.aim) roll(m, p, v.aim);
                        }
                    } else Object.assign(v, toward(v, p, travel));
                } else if (v.mode === 'bite') {
                    const u = find(m, v.target);
                    if (u?.alive) {
                        v.x = u.x;
                        v.z = u.z;
                    }
                    if (!u?.alive || m.t + eps >= v.end) home(m, p, 'recover');
                } else if (m.t + eps >= v.end) home(m, p, 'recall');
                else if (v.kind === 'mimic') {
                    if (m.players.some(u => legal(m, p, u) && sees(m, p, u) && m.visible(p.team, u))) reveal(m, p, v);
                } else if (v.mode === 'patrol') {
                    const t = (m.t - v.born) * Q(m).patrolAngularSpeed,
                        goal = {
                            x: v.anchor.x + Q(m).patrolRadius * Math.sin(t),
                            z: v.anchor.z + Q(m).patrolRadius * (1 - Math.cos(t)),
                        };
                    if (d(p, goal) <= Q(m).range && m.nav.walkClear24(goal.x, goal.z)) Object.assign(v, goal);
                }
            }
            if ((s.selectUntil && s.selectUntil <= m.t + eps) || (s.aim && !clear(m, p))) expire(m, p);
            if (s.aim && m.t + eps >= s.aim.end) {
                const u = find(m, s.aim.id);
                if (u && legal(m, p, u) && m.visible(p.team, u) && (sees(m, p, u) || d(p, u) <= R(m).range + eps))
                    fire(m, p, u);
                else expire(m, p);
            }
            const b = s.bullet;
            if (b) {
                const n = Math.min(d(b, b.end), dt * R(m).projectileSpeed),
                    end = toward(b, b.end, n);
                const intercept = m.units
                    .filter(u => legal(m, p, u))
                    .map(u => [u, segment(u, b, end, R(m).projectileRadius)])
                    .filter(a => Number.isFinite(a[1]))
                    .sort((a, b) => a[1] - b[1])[0]?.[0];
                if (intercept) {
                    s.bullet = null;
                    if (hit(m, p, intercept, b.n, false, 2) && b.boosted)
                        control(m, p, intercept, 'root23', R(m).rootDuration);
                    event(m, p, 'rayHit', b, intercept);
                } else if (d(end, b.end) < 0.01) s.bullet = null;
                else Object.assign(b, end);
            }
            if (s.ammo < talent(m).ammoCap && m.t + eps >= s.nextLoad && p.attack188?.phase !== 'windup') {
                s.ammo++;
                s.nextLoad = m.t + (s.boost > m.t ? R(m).reloadInterval : talent(m).reloadInterval);
            }
            if (s.speedUntil && s.speedUntil <= m.t) {
                s.speedUntil = 0;
                m.stats(p);
            }
            cadence(m, p);
        }
        const reach = (m, p, u) => m.c.heroes.ray.range + (sees(m, p, u) ? Q(m).rangeBonus : 0);
        return {
            init: m => ({ ammo: talent(m).ammoCap, corpses: [], nextLoad: 0 }),
            skill,
            tick,
            stats,
            reach,
            range: (m, p, base) => (pet(m, p) && !pet(m, p).returning ? base + Q(m).rangeBonus : base),
            attackBlocked: (m, p, u) =>
                S(m, p).selectUntil > m.t || !!S(m, p).aim || !u || d(p, u) > reach(m, p, u) + eps,
            immobile: (m, p) => !!S(m, p).aim,
            outgoing: (m, p, u, n) =>
                n *
                (rank(p, 0) && sees(m, p, u) ? Q(m).damageMultiplier : 1) *
                (S(m, p).focus === u.id
                    ? 1 + (S(m, p).focusStacks || 0) * R(m).damageRatioPerStack[rank(p, 2) - 1]
                    : 1),
            shot(m, p, u) {
                const s = S(m, p);
                s.ammo = Math.max(0, s.ammo - 1);
                s.nextLoad =
                    m.t +
                    Math.max(
                        1 / rate(m, p) + talent(m).reloadDelay,
                        s.boost > m.t ? R(m).reloadInterval : talent(m).reloadInterval
                    );
                if (rank(p, 2)) {
                    s.focusStacks = s.focus === u.id ? Math.min(R(m).maxStacks, (s.focusStacks || 0) + 1) : 0;
                    s.focus = u.id;
                }
                const v = pet(m, p);
                if (v && v.target === u.id && !v.returning) v.shots++;
                cadence(m, p);
            },
            dealt(m, p, u) {
                if (!u.alive && u.team === 'N' && ['camp', 'crab'].includes(u.kind) && !u.boss23 && !u.objective)
                    S(m, p).corpses.push({
                        ...pos(u),
                        id: u.id,
                        camp: u.camp || u.kind,
                        maxHp: u.maxHp,
                        until: m.t + E(m).corpseDuration,
                    });
            },
            contact(m, p, dummy, from) {
                const v = pet(m, p);
                if (
                    v?.dummy === dummy.id &&
                    from?.team !== p.team &&
                    (from.kind === 'hero' || d(from, v) > Q(m).radius)
                )
                    reveal(m, p, v);
            },
            death(m, p) {
                const s = S(m, p),
                    v = pet(m, p);
                if (v) {
                    home(m, p, 'recall');
                    noDummy(m, v);
                }
                if (s.aim || s.selectUntil) expire(m, p);
                Object.assign(s, {
                    aim: null,
                    bullet: null,
                    selectUntil: 0,
                    roll: 0,
                    boost: 0,
                    speedUntil: 0,
                    focus: null,
                    focusStacks: 0,
                    corpses: [],
                });
            },
            respawn(m, p) {
                S(m, p).ammo = talent(m).ammoCap;
                m.stats(p);
            },
            ai(m, p) {
                const s = S(m, p),
                    u = find(m, p.target),
                    v = pet(m, p);
                if (p.retreat) {
                    if (v && !v.returning) m.skill(p, 0, p.goal || p);
                    return;
                }
                if (s.aim) return;
                if (!u || !legal(m, p, u) || !m.visible(p.team, u)) return;
                if (s.selectUntil > m.t) {
                    m.skill(p, 2, u);
                    return;
                }
                if (!v && m.skill(p, 0, toward(p, u, Math.min(Q(m).range * 0.9, d(p, u))))) return;
                if (v && v.mode === 'patrol' && m.skill(p, 1, u)) return;
                if (u.kind === 'hero') m.skill(p, 2, u);
            },
            view(m, p) {
                const s = S(m, p),
                    v = pet(m, p);
                return {
                    ammo: s.ammo,
                    ammoCap: talent(m).ammoCap,
                    aiming: !!s.aim,
                    qPhase: s.roll > m.t ? 'roll' : v ? (v.returning ? 'return' : 'recall') : 'deploy',
                    rPhase: s.aim ? 'aim' : s.selectUntil > m.t ? 'select' : s.boost > m.t ? 'boost' : 'ready',
                };
            },
        };
    },
    function magallan209({
        Q,
        E,
        R,
        talent,
        S,
        eps,
        pos,
        point,
        d,
        clear,
        legal,
        haste,
        segment,
        toward,
        land,
        find,
        event,
        control,
        slow,
        hit,
        spend,
        summon,
    }) {
        const modes = ['frost', 'laser', 'armed'];
        function rankClock(m, p, i, seconds) {
            const sk = SkillKit.slot(m, p, i);
            return Math.max(sk.minCooldown, seconds - sk.cooldownReductionPerRank * (p.skillLv[i] - 1));
        }
        function heal(m, p, u) {
            if (u.kind !== 'hero') return;
            const friend = m.units
                .filter(
                    v =>
                        v !== p &&
                        v.team === p.team &&
                        v.alive &&
                        v.hp < v.maxHp &&
                        !['base', 'tower'].includes(v.kind) &&
                        d(v, p) <= talent(m).allyRange
                )
                .sort((a, b) => a.hp - b.hp)[0];
            for (const v of [p, friend])
                if (v) m.heal(v, talent(m).baseHeal + talent(m).healMaxHealthRatio * v.maxHp, p, 'ability');
        }
        function root(m, p, u, time) {
            const before = u.root23 || 0;
            control(m, p, u, 'root23', time);
            if ((u.root23 || 0) > before) heal(m, p, u);
        }
        function rSync(m, p) {
            const s = S(m, p);
            p.skillCd[2] = Math.max(0, s.ready[s.mode] - m.t);
        }
        function skill(m, p, i, q) {
            const s = S(m, p);
            if (i === 0) {
                if (!spend(m, p, 0, Q(m).mana, Q(m).cd)) return false;
                p.skillCd[0] = rankClock(m, p, 0, p.skillCd[0]);
                for (const v of s.summons)
                    if (!v.returning) {
                        v.returning = true;
                        v.hit = [];
                        event(m, p, 'magRecall', v, p, { mode: v.mode });
                    }
                s.mode = modes[(modes.indexOf(s.mode) + 1) % modes.length];
                rSync(m, p);
                // Changing formation also needs a visible cast when no drone is returning.
                if (!s.summons.length) event(m, p, 'magMode', p, p, { mode: s.mode });
                return true;
            }
            if (i === 1) {
                const pt = land(m, p, q, E(m).range);
                if (!pt || s.charges < 1 || s.summons.length >= E(m).summonCap || !spend(m, p, i, E(m).mana, E(m).cd))
                    return false;
                p.skillCd[1] = rankClock(m, p, 1, p.skillCd[1]);
                if (s.charges === E(m).charges) s.rechargeAt = m.t + E(m).rechargeInterval;
                s.charges--;
                summon(m, p, 'drone', pt, {
                    mode: s.mode,
                    next: m.t + (s.mode === 'frost' ? Q(m).frostInterval : Q(m).armedInterval),
                    stealthEnd: m.t + (s.mode === 'armed' ? E(m).armedStealthDuration : E(m).stealthDuration),
                });
                const friend = m.players
                    .filter(v => v !== p && v.alive && v.team === p.team && d(v, p) <= talent(m).allyRange)
                    .sort((a, b) => d(p, a) - d(p, b))[0];
                for (const v of [p, friend])
                    if (v)
                        v.trioStealthUntil209 = Math.max(v.trioStealthUntil209 || 0, m.t + talent(m).stealthDuration);
                event(m, p, 'magDeploy', p, pt, { mode: s.mode });
                return true;
            }
            if (s.ready[s.mode] > m.t + eps || (s.mode === 'laser' && (!point(q) || d(p, q) < 0.01))) return false;
            if (!spend(m, p, i, R(m).mana, 0)) return false;
            if (s.mode === 'laser') {
                s.laser = { at: m.t + R(m).laserWindup, heading: toward(p, q, 1) };
                s.laser.dx = s.laser.heading.x - p.x;
                s.laser.dz = s.laser.heading.z - p.z;
                s.ready.laser = m.t + rankClock(m, p, 2, haste(p, R(m).laserCooldown));
            } else if (s.mode === 'frost') {
                s.frost = m.t + R(m).frostDuration;
                s.ready.frost = s.frost + rankClock(m, p, 2, haste(p, R(m).cd));
            } else {
                s.armed = m.t + R(m).armedDuration;
                s.ready.armed = s.armed + rankClock(m, p, 2, haste(p, R(m).armedCooldown));
                for (const v of s.summons)
                    if (v.mode === 'armed' && !v.returning) {
                        v.stealthEnd = s.armed;
                        v.next = Math.min(v.next, m.t + R(m).armedInterval);
                    }
            }
            rSync(m, p);
            event(m, p, 'magUltimate', p, point(q) ? q : p, { mode: s.mode });
            return true;
        }
        function laser(m, p) {
            const s = S(m, p),
                beam = s.laser;
            s.laser = null;
            if (!clear(m, p) || p.silence23 > 0) return;
            for (const source of [
                p,
                ...s.summons.filter(v => v.mode === 'laser' && !v.returning && d(p, v) <= R(m).laserSyncRange),
            ]) {
                const end = { x: source.x + R(m).range * beam.dx, z: source.z + R(m).range * beam.dz };
                event(m, p, 'magLaser', source, end, { mode: 'laser', ultimate: true });
                for (const u of m.units)
                    if (legal(m, p, u) && Number.isFinite(segment(u, source, end, R(m).laserRadius))) {
                        if (
                            hit(
                                m,
                                p,
                                u,
                                source === p
                                    ? R(m).laserDamage + R(m).laserAbilityPowerRatio * p.ap
                                    : R(m).droneLaserDamage + R(m).droneLaserAbilityPowerRatio * p.ap,
                                true,
                                2
                            ) &&
                            source !== p
                        )
                            root(m, p, u, R(m).laserRootDuration);
                    }
            }
        }
        function tick(m, p, dt) {
            const s = S(m, p);
            if (!p.skillLv[1]) s.rechargeAt = m.t + E(m).rechargeInterval;
            else if (s.charges < E(m).charges && m.t + eps >= s.rechargeAt) {
                s.charges++;
                s.rechargeAt = m.t + E(m).rechargeInterval;
            }
            rSync(m, p);
            if (s.laser && m.t >= s.laser.at) laser(m, p);
            if (s.armed && s.armed <= m.t) {
                s.armed = 0;
                s.summons = [];
            }
            s.summons = s.summons.filter(v => {
                if (v.returning) {
                    const travel = Math.min(d(v, p), Q(m).returnSpeed * dt),
                        next = toward(v, p, travel);
                    for (const u of m.units)
                        if (
                            legal(m, p, u) &&
                            !v.hit.includes(u.id) &&
                            Number.isFinite(segment(u, v, next, Q(m).returnRadius))
                        ) {
                            v.hit.push(u.id);
                            root(m, p, u, Q(m).returnRootDuration);
                        }
                    Object.assign(v, next);
                    return d(v, p) > 0.08;
                }
                if (v.mode === 'laser' || m.t + eps < v.next) return true;
                if (v.mode === 'frost') {
                    v.next = m.t + Q(m).frostInterval;
                    event(m, p, 'magFrost', v, v, { mode: 'frost', to: undefined, radius: Q(m).frostRadius });
                    for (const u of m.units)
                        if (legal(m, p, u) && d(u, v) <= Q(m).frostRadius) {
                            const duration = Q(m).frostDuration + Q(m).frostDurationPerLevel * p.level;
                            if (s.frost > m.t) root(m, p, u, duration);
                            else {
                                const before = u.slow || 0;
                                slow(m, p, u, Q(m).frostSlow, duration);
                                if ((u.slow || 0) > before) heal(m, p, u);
                            }
                        }
                } else {
                    const strong = s.armed > m.t,
                        bomb = strong ? R(m) : Q(m);
                    const u = m.units
                        .filter(u => legal(m, p, u) && d(u, v) <= Q(m).armedRange && m.visible(p.team, u))
                        .sort((a, b) => Number(b.kind === 'hero') - Number(a.kind === 'hero') || d(a, v) - d(b, v))[0];
                    if (!u) {
                        v.next = m.t + Q(m).armedRetryInterval;
                        return true;
                    }
                    v.next = m.t + bomb.armedInterval;
                    event(m, p, 'magBomb', v, u, { mode: 'armed', radius: bomb.armedRadius });
                    for (const e of m.units)
                        if (legal(m, p, e) && d(e, u) <= bomb.armedRadius) {
                            // Convert the 20% ignored armor into the pre-mitigation amount;
                            // retain shields, damage reduction, item effects and normal attribution.
                            const armor = m.equipmentResist160(p, e, false),
                                ratio = strong ? (100 + armor) / (100 + (1 - R(m).armedArmorIgnore) * armor) : 1;
                            hit(m, p, e, e.maxHp * bomb.armedMaxHealthRatio * ratio, false, 1);
                        }
                }
                return true;
            });
        }
        return {
            init: m => ({
                mode: 'frost',
                charges: E(m).charges,
                ready: { frost: 0, laser: 0, armed: 0 },
                rechargeAt: E(m).rechargeInterval,
            }),
            skill,
            tick,
            shot(m, p, u) {
                const s = S(m, p);
                if (!legal(m, p, u)) return;
                for (const v of s.summons)
                    if (v.mode === 'laser' && !v.returning && d(v, u) <= Q(m).laserRange) {
                        hit(m, p, u, Q(m).laserDamage + Q(m).laserAbilityPowerRatio * p.ap, true, 1);
                        event(m, p, 'magLaser', v, u, { mode: 'laser' });
                    }
            },
            death(m, p) {
                const s = S(m, p);
                s.armed = 0;
                s.frost = 0;
                s.laser = null;
                p.trioStealthUntil209 = 0;
            },
            ai(m, p) {
                if (p.retreat) return;
                const s = S(m, p),
                    u = find(m, p.target);
                if (!u || !legal(m, p, u) || !m.visible(p.team, u)) return;
                const next = u.kind === 'hero' ? (u.hp / u.maxHp < 0.5 ? 'laser' : 'frost') : 'armed';
                if (next !== s.mode && m.t > (s.switchAt || 0)) {
                    if (m.skill(p, 0, p)) s.switchAt = m.t + 4;
                    return;
                }
                if (
                    s.summons.length < E(m).summonCap &&
                    m.skill(p, 1, toward(p, u, Math.min(d(u, p), E(m).range - 2)))
                )
                    return;
                if (s.summons.length && u.kind === 'hero') m.skill(p, 2, u);
            },
            view(m, p) {
                const s = S(m, p);
                return {
                    mode: s.mode,
                    charges: s.charges,
                    remainingByMode: Object.fromEntries(modes.map(k => [k, Math.max(0, s.ready[k] - m.t)])),
                };
            },
        };
    },
    function lee209({
        Q,
        E,
        R,
        talent,
        S,
        rank,
        eps,
        pos,
        point,
        d,
        mobile,
        clear,
        legal,
        bonus,
        select,
        segment,
        toward,
        land,
        displace,
        find,
        event,
        control,
        slow,
        hit,
        spend,
    }) {
        const inField = (m, s, u) => s.field?.end > m.t && d(s.field, u) <= R(m).radius;
        function tag(m, p, u) {
            const s = S(m, p);
            if (!rank(p, 0) || !legal(m, p, u) || s.marks.length >= Q(m).maxMarks) return;
            s.marks.push(BrushImpact2513.remember(m, { id: u.id, end: m.t + Q(m).duration, amp: 0 }));
            u.trioLeeMarks209 ||= {};
            u.trioLeeMarks209[p.id] = m.t + Q(m).duration;
        }
        function knock(m, p, origin, u, n, t) {
            if (u.boss23 || u.objective || !mobile(u)) return;
            control(m, p, u, 'stun', t);
            if (u.stun > 0) displace(m, u, toward(origin, u, d(origin, u) + n));
        }
        function burst(m, p, mark) {
            const s = S(m, p),
                u = find(m, mark.id);
            if (!legal(m, p, u)) return;
            const n =
                (Q(m).baseDamage[rank(p, 0) - 1] + Q(m).bonusAttackDamageRatio * bonus(m, p)) *
                (1 + Q(m).damageRatioPerStack * mark.amp);
            if (hit(m, p, u, n, false, 0)) slow(m, p, u, Q(m).slow, Q(m).slowDuration);
            event(m, p, 'leeBurst', u, u, { to: u.id, stacks: mark.amp });
            if (inField(m, s, u) && m.t + eps >= (s.retag || 0)) {
                s.retag = m.t + R(m).retagInterval;
                tag(m, p, u);
            }
        }
        function explode(m, p, check) {
            const s = S(m, p),
                ready = s.marks.filter(check);
            s.marks = s.marks.filter(v => !ready.includes(v));
            for (const v of ready) {
                const u = find(m, v.id);
                if (u?.trioLeeMarks209 && !s.marks.some(m => m.id === v.id)) delete u.trioLeeMarks209[p.id];
                BrushImpact2513.resume(m, v, () => burst(m, p, v));
            }
        }
        function combat(m, p) {
            const s = S(m, p);
            s.combat = m.t + talent(m).outOfCombatDelay;
            if (!s.inCombat) {
                s.inCombat = true;
                m.stats(p);
            }
        }
        function stats(m, p) {
            const s = S(m, p),
                v = talent(m);
            if (s.inCombat) {
                const lv = (Math.min(18, p.level) - 1) / 17;
                p.ad *= v.attackDamageMultiplier + v.attackDamageGrowth * lv;
                p.as *= v.attackSpeedMultiplier + v.attackSpeedGrowth * lv;
                p.atkCd = 1 / p.as;
            }
            if (s.evade > m.t) p.speed *= v.evadeSpeedMultiplier;
        }
        function skill(m, p, i, q) {
            const s = S(m, p),
                k = rank(p, i) - 1;
            if (!Number.isInteger(rank(p, i)) || k < 0 || k > (i === 2 ? 2 : 4) || s.blink || s.channel) return false;
            if (i === 0) {
                if (!point(q) || d(p, q) < 0.02 || !spend(m, p, i, Q(m).manaRanks[k], Q(m).cooldowns[k])) return false;
                for (const angle of Q(m).anglesRadians) {
                    const end = toward(p, q, Q(m).range, angle);
                    s.cards.push(BrushImpact2513.remember(m, { ...pos(p), end }));
                    event(m, p, 'leeCharm', p, end, { mode: 'throw' });
                }
                return true;
            }
            if (i === 1) {
                const dest = land(m, p, q, E(m).range);
                if (!dest || p.root23 > 0 || !spend(m, p, i, E(m).mana, E(m).cooldowns[k])) return false;
                s.blink = { end: m.t + E(m).blinkDuration, pt: dest };
                p.trioBlinkUntil209 = s.blink.end;
                event(m, p, 'leeBlink', p, dest, { duration: E(m).blinkDuration, mode: 'leave' });
                return true;
            }
            const u = select(
                m,
                p,
                q,
                v =>
                    v !== p &&
                    v.alive &&
                    v.kind === 'hero' &&
                    !v.trainingDummy176 &&
                    v.team === p.team &&
                    d(v, p) <= R(m).range &&
                    v.hp < R(m).targetHealthThreshold * v.maxHp
            );
            if (!u || !spend(m, p, i, R(m).mana, R(m).cooldowns[k])) return false;
            s.channel = { target: u.id, end: m.t + R(m).channelDuration };
            p.dest = p.path = null;
            p.input = { x: 0, z: 0 };
            event(m, p, 'leeChannel', p, u, { duration: R(m).channelDuration });
            return true;
        }
        function tick(m, p, dt) {
            const s = S(m, p);
            if (s.inCombat && s.combat <= m.t) {
                s.inCombat = false;
                m.stats(p);
            }
            if (!s.inCombat && m.t >= (s.combat ?? talent(m).outOfCombatDelay) && p.hp < p.maxHp)
                m.heal(p, p.maxHp * talent(m).healMaxHealthRatioPerSecond * dt, p, 'regen');
            if (p.hp < talent(m).evadeHealthThreshold * p.maxHp && m.t >= (s.evadeAt || 0)) {
                s.evade = m.t + talent(m).evadeDuration;
                s.evadeAt = m.t + talent(m).evadeCooldown;
                m.stats(p);
            }
            if (s.evade && s.evade <= m.t) {
                s.evade = 0;
                m.stats(p);
            }
            if (s.blink && s.blink.end <= m.t + eps) {
                const old = pos(p),
                    pt = s.blink.pt;
                s.blink = null;
                displace(m, p, pt, true);
                const near = m.units.filter(u => legal(m, p, u) && d(u, p) <= E(m).radius),
                    ids = new Set(near.map(u => u.id));
                for (const u of near) knock(m, p, p, u, E(m).knockbackDistance, E(m).stunDuration);
                explode(m, p, v => ids.has(v.id));
                event(m, p, 'leeBlink', old, p, { mode: 'land' });
            }
            if (s.channel) {
                const u = find(m, s.channel.target);
                if (!clear(m, p) || p.silence23 > 0 || !u?.alive || u.team !== p.team) {
                    s.channel = null;
                    event(m, p, 'leeChannel', p, p, { mode: 'cancel' });
                } else if (s.channel.end <= m.t + eps) {
                    s.channel = null;
                    const end = m.nav.resolve(u.x, u.z);
                    displace(m, p, end, true);
                    s.field = { ...pos(p), end: m.t + R(m).duration };
                    event(m, p, 'leeField', p, p, { radius: R(m).radius, duration: R(m).duration });
                }
            }
            if (s.field && m.t >= s.field.end) s.field = null;
            s.cards = s.cards.filter(c => {
                const n = Math.min(d(c, c.end), dt * Q(m).projectileSpeed),
                    next = toward(c, c.end, n);
                const u = m.units
                    .filter(u => legal(m, p, u))
                    .map(u => [u, segment(u, c, next, Q(m).projectileRadius)])
                    .filter(v => Number.isFinite(v[1]))
                    .sort((a, b) => a[1] - b[1])[0]?.[0];
                if (u) {
                    BrushImpact2513.resume(m, c, () => tag(m, p, u));
                    event(m, p, 'leeCharm', c, u, { mode: 'attach' });
                    return false;
                }
                Object.assign(c, next);
                return d(c, c.end) > 0.01;
            });
            s.marks = s.marks.filter(v => find(m, v.id)?.alive);
            explode(m, p, v => v.end <= m.t + eps);
        }
        return {
            init: m => ({ cards: [], marks: [], combat: talent(m).outOfCombatDelay }),
            skill,
            tick,
            stats,
            range: (m, p, base) => (inField(m, S(m, p), p) ? R(m).attackRange : base),
            attackBlocked: (m, p) => !!(S(m, p).blink || S(m, p).channel),
            immobile: (m, p) => !!(S(m, p).blink || S(m, p).channel),
            avoid: (m, p, src, magic, trueDmg, fixed) =>
                !!S(m, p).blink ||
                (!trueDmg &&
                    !magic &&
                    !fixed &&
                    src?.team !== p.team &&
                    S(m, p).evade > m.t &&
                    Math.random() < talent(m).evadeChance),
            dealt: combat,
            taken: combat,
            shot(m, p, u) {
                const s = S(m, p);
                if (!legal(m, p, u)) return;
                combat(m, p);
                for (const mark of s.marks) if (mark.id === u.id) mark.amp = Math.min(Q(m).maxStacks, mark.amp + 1);
                if (rank(p, 0) && m.t + eps >= (s.empowerAt || 0)) {
                    s.empowerAt = m.t + Q(m).empowerInterval;
                    if (!(p.root23 > 0))
                        displace(
                            m,
                            p,
                            toward(p, u, Math.max(0, Math.min(Q(m).dashDistance, d(p, u) - Q(m).stopDistance)))
                        );
                    tag(m, p, u);
                }
                if (inField(m, s, p)) {
                    event(m, p, 'leeWave', p, u, { mode: 'sword' });
                    if (m.t + eps >= (s.knockAt || 0)) {
                        s.knockAt = m.t + R(m).knockbackInterval;
                        for (const v of m.units)
                            if (legal(m, p, v) && inField(m, s, v))
                                knock(m, p, s.field, v, R(m).knockbackDistance, R(m).stunDuration);
                    }
                }
            },
            death(m, p) {
                const s = S(m, p);
                for (const mark of s.marks) {
                    const u = find(m, mark.id);
                    if (u?.trioLeeMarks209) delete u.trioLeeMarks209[p.id];
                }
                Object.assign(s, {
                    cards: [],
                    marks: [],
                    blink: null,
                    channel: null,
                    field: null,
                    evade: 0,
                    inCombat: false,
                });
                p.trioBlinkUntil209 = 0;
            },
            respawn(m, p) {
                S(m, p).combat = m.t + talent(m).outOfCombatDelay;
                m.stats(p);
            },
            ai(m, p) {
                const s = S(m, p);
                if (p.retreat || s.channel || s.blink) return;
                const friend = m.players
                    .filter(
                        v =>
                            v !== p &&
                            v.team === p.team &&
                            v.alive &&
                            v.hp < R(m).targetHealthThreshold * v.maxHp &&
                            d(v, p) <= R(m).range
                    )
                    .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0];
                if (friend && m.skill(p, 2, friend)) return;
                const u = find(m, p.target);
                if (!u || !legal(m, p, u) || !m.visible(p.team, u)) return;
                if (d(p, u) <= Q(m).range && m.skill(p, 0, u)) return;
                if (s.marks.some(v => v.id === u.id) && d(p, u) <= E(m).range) m.skill(p, 1, u);
            },
            view(m, p) {
                const s = S(m, p);
                return {
                    field: s.field
                        ? { ...pos(s.field), r: R(m).radius, remaining: Math.max(0, s.field.end - m.t) }
                        : null,
                    fieldRemaining: Math.max(0, (s.field?.end || 0) - m.t),
                    channelRemaining: Math.max(0, (s.channel?.end || 0) - m.t),
                };
            },
        };
    }
);
