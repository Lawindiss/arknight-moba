function installSilence1512(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of ['stats', 'attack', 'skill', 'intent', 'tick', 'snapshot', 'ai']) O[k] = P[k];
    const is = p => p?.hero === 'silence2',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        cfg = (m, p) => m.c.heroes.silence2.mechanics1512,
        state = p =>
            p.silence1512 ||
            (p.silence1512 = {
                qEnd: 0,
                rEnd: 0,
                rId: 0,
                rUsed: [],
                drone: null,
                healPulse: 0,
                life: 0,
                wasAlive: p.alive,
            });
    const friends = (m, p, r, point = p) =>
        m.players.filter(u => u.alive && u.team === p.team && D(u, point) <= r + 1e-8);
    P.silenceEvent1512 = function (p, action, extra = {}) {
        this.emit({
            type: 'silence1512',
            hero: 'silence2',
            from: p.id,
            team: p.team,
            x: p.x,
            z: p.z,
            action,
            ...extra,
        });
    };
    P.silenceRange1512 = function (p) {
        if (!is(p)) return undefined;
        return this.baseRange149k(p) + (state(p).qEnd > this.t ? cfg(this, p).q.rangeAdd : 0);
    };
    P.silencePatient256 = function (p) {
        let best;
        for (const ally of friends(this, p, this.silenceRange1512(p))) {
            if (ally.kind !== 'hero' || ally.trainingDummy176 || ally.hp >= ally.maxHp - 1e-6 || ally.hp <= 0)
                continue;
            if (ally.id === p.silenceHealTarget1512) return ally;
            if (
                !best ||
                ally.hp / ally.maxHp < best.hp / best.maxHp ||
                (ally.hp / ally.maxHp === best.hp / best.maxHp && D(p, ally) < D(p, best))
            )
                best = ally;
        }
        return best;
    };
    P.silenceCd1512 = function (p, i) {
        return (cfg(this, p)[['q', 'e', 'r'][i]].cd[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0));
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (is(p)) {
            const s = state(p);
            if (s.qEnd > this.t) p.ad += cfg(this, p).q.ad;
            p.range = this.silenceRange1512(p);
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        return out;
    };
    P.silenceAura1512 = function (u) {
        const result = { reduction: 0, healRate: 0, healOwner: null, droneHeal: 0, droneOwner: null };
        if (!u?.alive || u.kind !== 'hero') return result;
        for (const p of this.players) {
            if (!is(p) || !p.alive || p.team !== u.team) continue;
            const s = state(p),
                v = cfg(this, p),
                inAura = D(p, u) <= this.silenceRange1512(p) + 1e-8,
                inDrone = s.drone && s.drone.end >= this.t - 1e-8 && D(u, s.drone) <= s.drone.radius + 1e-8;
            if (inAura || inDrone) {
                const hp = Math.max(0, Math.min(1, u.hp / u.maxHp)),
                    progress = Math.max(0, Math.min(1, (1 - hp) / (1 - v.aura.low))),
                    reduction = (v.aura.min + (v.aura.max - v.aura.min) * progress) * (inDrone ? v.e.multiplier : 1);
                result.reduction = Math.max(result.reduction, reduction);
            }
            if (inAura && u.hp / u.maxHp < v.aura.healThreshold) {
                const steps = Math.max(1, (v.aura.healMaxLevel ?? 18) - 1),
                    rate =
                        v.aura.healLow +
                        ((v.aura.healHigh - v.aura.healLow) * Math.max(0, Math.min(steps, p.level - 1))) / steps;
                if (rate > result.healRate) {
                    result.healRate = rate;
                    result.healOwner = p;
                }
            }
            if (inDrone) {
                const n = this.amount149k(p, 1, 'heal', v.e.base[rank(p, 1)] + p.ad * v.e.ad + (p.ap || 0) * v.e.ap);
                if (n > result.droneHeal) {
                    result.droneHeal = n;
                    result.droneOwner = p;
                }
            }
        }
        return result;
    };
    P.silenceLethal1512 = function (u) {
        if (!u?.alive || u.kind !== 'hero' || u.hp > 0) return false;
        if ((u.silenceFloorUntil1512 || 0) > this.t) {
            u.hp = u.silenceFloorHealth1512 ?? 1;
            return true;
        }
        for (const p of this.players) {
            if (!is(p) || !p.alive || p.team !== u.team) continue;
            const s = state(p),
                v = cfg(this, p).r;
            if (
                s.rEnd <= this.t ||
                s.rUsed.filter(id => id === u.id).length >= (v.usesPerTarget ?? 1) ||
                D(p, u) > this.range149k(p, v.radius) + 1e-8
            )
                continue;
            s.rUsed.push(u.id);
            u.hp = u.silenceFloorHealth1512 = Math.max(1, v.floorHealth ?? 1);
            u.silenceFloorUntil1512 = this.t + v.floorDuration;
            u.silenceFloorOwner1512 = p.id;
            this.silenceEvent1512(p, 'protect', {
                slot: 2,
                to: u.id,
                x: u.x,
                z: u.z,
                duration: v.floorDuration,
                cast: s.rId,
            });
            return true;
        }
        return false;
    };
    P.attack = function (p, u, ...args) {
        if (!is(p) || state(p).qEnd <= this.t) return O.attack.call(this, p, u, ...args);
        if (!p.alive || p.stun > 0 || p.cd > 0 || this.attackMovementBlocked153?.(p) || p.recall) return false;
        const s = state(p);
        let target;
        if (this.c.unitySkills256 && SkillKit.slot(this, 'silence2', 0).autoHeal) target = this.silencePatient256(p);
        else {
            const list = friends(this, p, this.silenceRange1512(p)).filter(a => a.hp < a.maxHp - 1e-6);
            target =
                list.find(a => a.id === p.silenceHealTarget1512) ||
                list.sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp || D(p, a) - D(p, b))[0];
        }
        if (!target) return false;
        const life = s.life,
            flight = Math.max(
                cfg(this, p).q.minimumFlight ?? 0.08,
                D(p, target) / (cfg(this, p).q.projectileSpeed ?? 42)
            ),
            n = (p.ad + (p.ap || 0) * cfg(this, p).basic.ap) * cfg(this, p).q.heal;
        p.cd = p.atkCd;
        this.startAttackMovement153?.(p, p.cd);
        this.fountainSpeedCancel159g?.(p);
        this.state23(p).attackSeq++;
        if (Math.abs(target.z - p.z) > 0.01) p.face = target.z >= p.z ? 1 : -1;
        this.emit({
            type: 'attack',
            hero: 'silence2',
            from: p.id,
            to: target.id,
            slot: 0,
            x: target.x,
            z: target.z,
            ox: p.x,
            oz: p.z,
            team: p.team,
            healing1512: true,
            flight40: flight,
            attackDuration153: p.attackDuration153,
            attackMoveUntil153: p.attackMoveUntil153,
        });
        this.pending13.push({
            at: this.t + flight,
            flying195: this.projectileMeta195(p, target, flight),
            run: () => {
                if (!p.alive || s.life !== life || !target.alive || target.team !== p.team) return;
                const healed = this.heal(target, n, p, 'ability', 0);
                if (healed > 0) {
                    this.support23?.(p, target, healed);
                    this.silenceEvent1512(p, 'healHit', {
                        slot: 0,
                        to: target.id,
                        x: target.x,
                        z: target.z,
                        n: Math.round(healed),
                    });
                }
            },
        });
        return true;
    };
    P.intent = function (id, c, ...args) {
        const p = this.players.find(a => a.id === id);
        if (is(p) && c?.type === 'attack' && state(p).qEnd > this.t) {
            if (!p.alive || p.stun > 0 || this.attackMovementBlocked153?.(p) || !validPoint(c.p)) return false;
            const ally = friends(this, p, this.silenceRange1512(p))
                .filter(a => D(a, c.p) <= (cfg(this, p).q.allyPickRadius ?? 3))
                .sort((a, b) => D(a, c.p) - D(b, c.p))[0];
            p.silenceHealTarget1512 = ally?.id || null;
            p.attackUntil = this.t + (cfg(this, p).q.targetLockDuration ?? 6);
            p.dest = null;
            p.path = null;
            p.input = { x: 0, z: 0 };
            this.cancelRecall(p, '治疗中断');
            return true;
        }
        return O.intent.call(this, id, c, ...args);
    };
    P.skill = function (p, i, point) {
        if (!is(p)) return O.skill.call(this, p, i, point);
        if (
            this.silenceAIBlock1512 === p.id ||
            !p.alive ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !p.skillLv?.[i]
        )
            return false;
        const s = state(p),
            v = cfg(this, p)[['q', 'e', 'r'][i]],
            sk = this.c.heroes.silence2.skills[i];
        if (p.skillCd[i] > 1e-8 || p.mp < sk.mana || (i === 0 && s.qEnd > this.t) || (i === 2 && s.rEnd > this.t))
            return false;
        let pt = { x: p.x, z: p.z };
        if (i === 1) {
            if (!validPoint(point)) return false;
            const d = D(p, point),
                range = this.range149k(p, v.range);
            pt =
                d > range
                    ? { x: p.x + ((point.x - p.x) * range) / d, z: p.z + ((point.z - p.z) * range) / d }
                    : { x: point.x, z: point.z };
            if (!this.nav.inside149h(pt.x, pt.z) || !this.nav.walkClear24(pt.x, pt.z)) return false;
        }
        p.mp -= sk.mana;
        p.skillCd[i] = this.silenceCd1512(p, i);
        p.attackMoveUntil153 = 0;
        p.target = null;
        p.dest = null;
        p.path = null;
        p.attackUntil = 0;
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        this.cancelRecall(p, '技能中断');
        this.state23(p).attackSeq++;
        if (i === 0) {
            s.qEnd = this.t + v.duration;
            delete p.silenceHealTarget1512;
            this.stats(p);
        }
        if (i === 1)
            s.drone = {
                id: 'silenceDrone1512-' + p.id + '-' + (s.droneSeq = (s.droneSeq || 0) + 1),
                x: pt.x,
                z: pt.z,
                start: this.t,
                end: this.t + v.duration,
                radius: this.range149k(p, v.radius),
            };
        if (i === 2) {
            s.rEnd = this.t + v.duration;
            s.rId++;
            s.rUsed = [];
        }
        this.fountainSpeedCancel159g?.(p);
        this.emit({
            type: 'skill',
            hero: 'silence2',
            from: p.id,
            slot: i,
            x: pt.x,
            z: pt.z,
            ox: p.x,
            oz: p.z,
            team: p.team,
        });
        this.silenceEvent1512(p, 'cast', {
            slot: i,
            x: pt.x,
            z: pt.z,
            duration: v.duration,
            radius: i === 1 ? s.drone.radius : i === 2 ? this.range149k(p, v.radius) : this.silenceRange1512(p),
        });
        return true;
    };
    P.tick = function (dt = 0.05) {
        if (this.result) return O.tick.call(this, dt);
        for (const p of this.players)
            if (is(p)) {
                const s = state(p);
                if (!p.alive && s.wasAlive) {
                    s.life++;
                    s.qEnd = 0;
                    s.rEnd = 0;
                    s.drone = null;
                    s.wasAlive = false;
                }
                if (p.alive && !s.wasAlive) {
                    s.wasAlive = true;
                    s.healPulse = 0;
                }
                if (s.qEnd && s.qEnd <= this.t + dt) {
                    s.qEnd = 0;
                    this.stats(p);
                }
            }
        const out = O.tick.call(this, dt);
        const interval = this.c.heroes.silence2?.mechanics1512?.aura?.interval ?? 0.25;
        this.silencePulse1512 = (this.silencePulse1512 || 0) + dt;
        while (interval > 0 && this.silencePulse1512 >= interval - 1e-8) {
            this.silencePulse1512 = Math.max(0, this.silencePulse1512 - interval);
            for (const u of this.players.filter(p => p.alive)) {
                const a = this.silenceAura1512(u);
                if (a.healRate > 0) this.heal(u, u.maxHp * a.healRate * interval, a.healOwner, 'regen');
                if (a.droneHeal > 0) this.heal(u, a.droneHeal * interval, a.droneOwner, 'regen');
            }
        }
        for (const p of this.players)
            if (is(p)) {
                const s = state(p);
                if (!p.alive) {
                    s.qEnd = 0;
                    s.rEnd = 0;
                    s.drone = null;
                    continue;
                }
                if (s.drone?.end <= this.t + 1e-8) s.drone = null;
                p.range = this.silenceRange1512(p);
                if (
                    s.qEnd > this.t &&
                    ((this.c.unitySkills256 && SkillKit.slot(this, 'silence2', 0).autoHeal) ||
                        p.bot ||
                        this.t < (p.attackUntil || 0))
                )
                    this.attack(p, null);
            }
        for (const p of this.players)
            if (!p.alive || p.silenceFloorUntil1512 <= this.t) {
                delete p.silenceFloorUntil1512;
                delete p.silenceFloorOwner1512;
            }
        return out;
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        for (const row of out.units) {
            const p = SnapshotIndex173.find(this, 'units', row.id);
            if (!p) continue;
            if (is(p)) {
                const s = state(p);
                row.silence1512 = {
                    qRemaining: Math.max(0, s.qEnd - this.t),
                    rRemaining: Math.max(0, s.rEnd - this.t),
                    rUsed: s.rUsed.slice(),
                    drone: s.drone ? { ...s.drone, remaining: Math.max(0, s.drone.end - this.t) } : null,
                };
            }
            if (p.kind === 'hero') {
                const a = this.silenceAura1512(p);
                row.silenceAura1512 = { reduction: a.reduction, healRate: a.healRate, droneHeal: a.droneHeal };
                row.silenceFloor1512 = Math.max(0, (p.silenceFloorUntil1512 || 0) - this.t);
            }
        }
        return out;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        if (p.alive) {
            const hurt = friends(this, p, cfg(this, p).r.radius)
                    .filter(a => a.hp / a.maxHp < 0.75)
                    .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp),
                critical = hurt.find(a => a.hp / a.maxHp < 0.28),
                s = state(p);
            if (critical && this.enemies(p, 24).some(u => u.kind === 'hero')) this.skill(p, 2, p);
            if (hurt.length) {
                if (!s.drone) this.skill(p, 1, hurt[0]);
                if (s.qEnd <= this.t) this.skill(p, 0, p);
                if (s.qEnd > this.t) {
                    p.silenceHealTarget1512 = hurt[0].id;
                    p.attackUntil = this.t + 2;
                }
            }
        }
        const prev = this.silenceAIBlock1512;
        this.silenceAIBlock1512 = p.id;
        let result;
        try {
            result = O.ai.call(this, p, dt);
        } finally {
            this.silenceAIBlock1512 = prev;
        }
        if (p.alive && state(p).qEnd > this.t) {
            const target = friends(this, p, this.silenceRange1512(p)).find(a => a.hp / a.maxHp < 0.9);
            if (target) {
                p.goal = null;
                p.dest = null;
                p.input = { x: 0, z: 0 };
                p.attackUntil = this.t + 2;
            }
        }
        return result;
    };
}
