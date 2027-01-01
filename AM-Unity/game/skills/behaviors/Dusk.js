function installDusk1517(Match) {
    Balance149k.FIELDS.ap = [0, 10000];
    const P = Match.prototype,
        O = {};
    for (const k of ['stats', 'skill', 'attack', 'damage', 'tick', 'snapshot', 'ai', 'refreshSkills1512']) O[k] = P[k];
    const is = p => p?.hero === 'dusk',
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        building = u => ['tower', 'base'].includes(u?.kind),
        cfg = m => m.c.heroes.dusk.mechanics1517;
    const state = (m, p) =>
        p.dusk1517 ||
        (p.dusk1517 = {
            life: 0,
            wasAlive: !!p.alive,
            stacks: 0,
            qCharges: cfg(m).q.maxCharges ?? 2,
            qNext: 0,
            qFull: 0,
            qEnd: 0,
            rEnd: 0,
            rDuration: 0,
            rRank: 0,
            seq: 0,
        });
    const rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        legal = u => u?.alive && !building(u) && !u.chess23 && u.kind !== 'support1512' && !u.timeEnd159F?.until;
    const targetable = (m, p, u) => legal(u) && u.team !== p.team && !m.schwarzUntargetable149m?.(u);
    const landed = (m, p, u, hp, shield, seq) =>
        u.hp < hp ||
        (u.shield || 0) < shield ||
        m.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
    P.duskEvent1517 = function (p, action, extra = {}) {
        this.emit({ type: 'dusk1517', hero: 'dusk', from: p.id, team: p.team, x: p.x, z: p.z, action, ...extra });
    };
    P.duskCd1517 = function (p, i) {
        const a = cfg(this)[['q', 'e', 'r'][i]],
            list = i === 0 ? a.recharge : a.cd;
        return (list[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0));
    };
    P.duskRange1517 = function (p) {
        return (
            this.baseRange149k(p) + (state(this, p).rEnd > this.t ? cfg(this).r.rangeBonus[state(this, p).rRank] : 0)
        );
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (is(p)) {
            const s = state(this, p);
            let converted = 0;
            for (const id of p.items || []) {
                const item = this.c.items.find(x => x.id === id);
                if (item?.legacyArtsConversion160) converted += Number(item.ad) || 0;
            }
            p.ad -= converted;
            p.ap += converted + (Number(this.base149k(p).ap) || 0);
            const innate = cfg(this).passive;
            p.ap *= 1 + Math.min(innate.maxAPBonus ?? Infinity, s.stacks * innate.apPerStack);
            p.range = this.duskRange1517(p);
            p.atkCd = 1 / Math.max(0.25, p.as);
        }
        return out;
    };
    P.duskCharges1517 = function (p, n = 0) {
        const s = state(this, p),
            v = cfg(this).q;
        if (n > 0) s.qCharges = Math.min(v.maxCharges, s.qCharges + n);
        if (s.qCharges >= v.maxCharges) {
            s.qNext = 0;
            s.qFull = 0;
        } else if (!s.qNext) {
            s.qFull = this.duskCd1517(p, 0);
            s.qNext = this.t + s.qFull;
        }
        p.skillCd[0] = s.qCharges > 0 ? 0 : Math.max(0, s.qNext - this.t);
    };
    P.duskStack1517 = function (p, n, to, reason) {
        const s = state(this, p),
            old = s.stacks;
        s.stacks = Math.min(cfg(this).passive.maxStacks, s.stacks + n);
        if (s.stacks === old) return;
        this.stats(p);
        this.duskEvent1517(p, 'stack', { n: s.stacks - old, stacks: s.stacks, to, reason });
    };
    P.duskRemoveToken1517 = function (u, reason) {
        if (u.duskEnded1517) return;
        u.duskEnded1517 = true;
        u.alive = false;
        u.anim = 'die';
        const p = this.players.find(p => p.id === u.owner);
        if (p) this.duskEvent1517(p, 'tokenEnd', { summonId: u.id, x: u.x, z: u.z, reason });
    };
    P.duskSpawn1517 = function (p, at) {
        const s = state(this, p),
            v = cfg(this).token;
        if (!p.alive || s.rEnd <= this.t) return null;
        const pt = this.nav.resolve(at.x, at.z),
            id = 'dusk1517-' + p.id + '-' + ++s.seq,
            u = this.add({
                id,
                kind: 'summon',
                name: '小自在',
                owner: p.id,
                team: p.team,
                duskSummon1517: true,
                noBounty149f: true,
                x: pt.x,
                z: pt.z,
                maxHp: v.hpBase + v.hpPerOwnerLevel * p.level,
                ad: 0,
                armor: v.armor,
                mr: v.mr,
                speed: v.speed,
                range: v.contactRange,
                atkCd: 999,
                cd: 999,
                items: [],
                buffs: {},
                respawn: 0,
                started1517: this.t,
                expires1517: Math.min(this.t + v.lifetime, s.rEnd),
                target: null,
                search1517: 0,
                rank1517: s.rRank,
                ownerLife1517: s.life,
            });
        this.duskEvent1517(p, 'tokenBorn', {
            slot: 2,
            summonId: id,
            x: u.x,
            z: u.z,
            duration: u.expires1517 - this.t,
            radius: v.explosionRadius,
        });
        return u;
    };
    P.duskDeath1517 = function (p, u, assist) {
        if (
            !u ||
            u.noBounty149f ||
            u.chess23 ||
            u.training ||
            u.dummy ||
            !['hero', 'minion', 'camp', 'crab'].includes(u.kind)
        )
            return;
        const owner = (u.kind === 'hero' ? this.creditedHero170(p, u) : this.costOwner149g?.(p)) || p;
        for (const a of this.players)
            if (is(a) && a.team !== u.team) {
                const kill = owner?.id === a.id,
                    help = u.kind === 'hero' && !kill && assist[a.id] !== undefined && this.t - assist[a.id] < 10;
                if (kill || help) {
                    const gain = cfg(this).passive.gain;
                    this.duskStack1517(
                        a,
                        u.kind === 'hero'
                            ? kill
                                ? gain.heroKill
                                : gain.heroAssist
                            : u.kind === 'minion'
                              ? gain.minionKill
                              : gain.monsterKill,
                        u.id,
                        kill ? 'kill' : 'assist'
                    );
                    if (u.kind === 'hero' && state(this, a).rEnd > this.t && a.alive) this.duskSpawn1517(a, u);
                }
            }
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...args) {
        const was = !!u?.alive,
            assist = was && u.kind === 'hero' ? { ...(u.damageBy || {}) } : {};
        this.duskDeaths1517 || (this.duskDeaths1517 = new WeakSet());
        if (was) this.duskDeaths1517.delete(u);
        const out = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args);
        if (was && !u.alive && !this.duskDeaths1517.has(u)) {
            this.duskDeaths1517.add(u);
            this.duskDeath1517(p, u, assist);
            if (u.duskSummon1517) this.duskRemoveToken1517(u, 'defeated');
        }
        return out;
    };
    P.duskHit1517 = function (p, u, n, slot, basic = false) {
        if (!p.alive || !u?.alive || u.team === p.team || this.schwarzUntargetable149m?.(u)) return false;
        const hp = u.hp,
            shield = u.shield || 0,
            seq = this.eventSeq || 0,
            ctx = p.oldBasic154,
            wasBasic = p.basic23;
        if (basic) {
            p.oldBasic154 = { primary: u, rewarded: false };
            p.basic23 = true;
        }
        try {
            this.damage(p, u, n, true, false, slot, false, slot === null ? -1 : slot);
        } finally {
            p.oldBasic154 = ctx;
            p.basic23 = wasBasic;
        }
        return landed(this, p, u, hp, shield, seq);
    };
    P.attack = function (p, u, ...args) {
        if (!is(p)) return O.attack.call(this, p, u, ...args);
        p.range = this.duskRange1517(p);
        if (
            !p.alive ||
            p.timeEnd159F?.until ||
            !u?.alive ||
            u.team === p.team ||
            u.chess23 ||
            p.cd > 0 ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            this.schwarzUntargetable149m?.(u) ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && D(p, u) > p.range + 1) ||
            this.attackMovementBlocked153?.(p)
        )
            return false;
        const s = state(this, p),
            life = s.life,
            v = cfg(this),
            q = s.qEnd > this.t,
            r = s.rEnd > this.t,
            flight = Math.max(v.basic.minimumFlight ?? 0.08, D(p, u) / v.basic.speed),
            extra = r ? v.r.attackBonusBase[s.rRank] + (p.ap || 0) * v.r.attackBonusAP : 0,
            amount = q
                ? v.q.segmentBase[rank(p, 0)] +
                  p.ad * v.q.segmentAD +
                  (p.ap || 0) * v.q.segmentAP +
                  extra / Math.max(1, v.q.segmentOffsets.length)
                : p.ad * v.basic.ad + (p.ap || 0) * v.basic.ap + extra;
        if (q) {
            s.qEnd = 0;
            delete p.buffs.dusk0;
        }
        p.cd = p.atkCd;
        this.startAttackMovement153?.(p, p.cd);
        this.fountainSpeedCancel159g?.(p);
        this.state23(p).attackSeq++;
        p.anim = 'attack';
        p.animUntil = this.t + (p.attackDuration153 || 0.5);
        if (Math.abs(u.z - p.z) > 0.01) p.face = u.z >= p.z ? 1 : -1;
        this.emit({
            type: 'attack',
            hero: 'dusk',
            from: p.id,
            to: u.id,
            team: p.team,
            slot: q ? 0 : null,
            isQ1517: q,
            isR1517: r,
            x: u.x,
            z: u.z,
            ox: p.x,
            oz: p.z,
            flight40: flight,
            attackDuration153: p.attackDuration153,
            attackMoveUntil153: p.attackMoveUntil153,
        });
        this.pending13.push({
            at: this.t + flight,
            flying195: this.projectileMeta195(p, u, flight),
            run: () => {
                if (!p.alive || state(this, p).life !== life || !u.alive) return;
                const pt = { x: u.x, z: u.z },
                    radius = q ? v.q.splashRadius : v.basic.splashRadius,
                    isBuilding = building(u);
                const strike = j => {
                    if (!p.alive || state(this, p).life !== life) return;
                    const targets = isBuilding
                        ? u.alive
                            ? [u]
                            : []
                        : this.units.filter(a => targetable(this, p, a) && D(a, pt) <= radius);
                    for (const a of targets) {
                        const ok = this.duskHit1517(p, a, amount, q ? 0 : null, j === 0 && a === u);
                        if (ok && q && a.alive) {
                            a.slow = Math.max(a.slow || 0, v.q.slowDuration);
                            a.slowPct23 = Math.max(a.slowPct23 || 0, v.q.slow);
                        }
                    }
                    this.duskEvent1517(p, q ? 'qHit' : 'basicHit', {
                        slot: q ? 0 : null,
                        to: u.id,
                        x: pt.x,
                        z: pt.z,
                        radius,
                        segment: j,
                        isR1517: r,
                    });
                };
                if (!q) strike(0);
                else
                    for (const [j, offset] of v.q.segmentOffsets.entries()) {
                        if (offset <= 0) strike(j);
                        else this.pending13.push({ at: this.t + offset, run: () => strike(j) });
                    }
            },
        });
        return true;
    };
    P.skill = function (p, i, point) {
        if (!is(p)) return O.skill.call(this, p, i, point);
        if (
            this.duskAIBlock1517 === p.id ||
            !p.alive ||
            p.timeEnd159F?.until ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            !Number.isInteger(i) ||
            i < 0 ||
            i > 2 ||
            !p.skillLv?.[i]
        )
            return false;
        const s = state(this, p),
            v = cfg(this)[['q', 'e', 'r'][i]];
        this.duskCharges1517(p);
        if (
            p.mp < v.mana ||
            (i === 0 && (s.qCharges <= 0 || s.qEnd > this.t)) ||
            (i > 0 && p.skillCd[i] > 1e-8) ||
            (i === 2 && s.rEnd > this.t)
        )
            return false;
        let pt = { x: p.x, z: p.z };
        if (i === 1) {
            if (!point || !Number.isFinite(point.x) || !Number.isFinite(point.z)) return false;
            const d = D(p, point),
                range = this.range149k(p, v.castRange);
            pt = {
                x: p.x + (point.x - p.x) * Math.min(1, range / (d || 1)),
                z: p.z + (point.z - p.z) * Math.min(1, range / (d || 1)),
            };
            if (!this.nav.inside149h(pt.x, pt.z)) return false;
        }
        p.mp -= v.mana;
        this.cancelRecall(p, '技能中断');
        this.fountainSpeedCancel159g?.(p);
        p.anim = 'attack';
        p.animUntil = Math.max(p.animUntil || 0, this.t + 0.25);
        if (i > 0) p.skillCd[i] = this.duskCd1517(p, i);
        if (i === 0) {
            s.qCharges--;
            this.duskCharges1517(p);
            s.qEnd = this.t + v.empowerDuration;
            p.buffs.dusk0 = { t: v.empowerDuration, duration: v.empowerDuration };
        }
        if (i === 1) {
            const life = s.life,
                ir = rank(p, 1),
                radius = v.radius;
            this.duskEvent1517(p, 'eWarning', { slot: 1, x: pt.x, z: pt.z, radius, duration: v.delay });
            this.pending13.push({
                at: this.t + v.delay,
                run: () => {
                    if (!p.alive || state(this, p).life !== life) return;
                    const targets = this.units
                        .filter(a => targetable(this, p, a) && D(a, pt) <= radius)
                        .map(a => ({ a, slowed: (a.slow || 0) > 0 }));
                    for (const { a, slowed } of targets) {
                        const ok = this.duskHit1517(p, a, v.base[ir] + (p.ap || 0) * v.ap, 1);
                        if (ok && a.alive) {
                            if (slowed) this.control23(a, 'stun', v.stunDuration, p);
                            else {
                                a.slow = Math.max(a.slow || 0, v.slowDuration);
                                a.slowPct23 = Math.max(a.slowPct23 || 0, v.slow);
                            }
                        }
                    }
                    this.duskEvent1517(p, 'eHit', { slot: 1, x: pt.x, z: pt.z, radius });
                },
            });
        }
        if (i === 2) {
            s.rRank = rank(p, 2);
            s.rDuration = v.duration[s.rRank];
            s.rEnd = this.t + s.rDuration;
            this.duskCharges1517(p, v.restoreQCharge);
            p.buffs.dusk2 = { t: s.rDuration, duration: s.rDuration };
            this.stats(p);
        }
        this.emit({
            type: 'skill',
            hero: 'dusk',
            from: p.id,
            team: p.team,
            slot: i,
            x: pt.x,
            z: pt.z,
            ox: p.x,
            oz: p.z,
        });
        this.duskEvent1517(p, 'cast', {
            slot: i,
            x: pt.x,
            z: pt.z,
            duration: i === 0 ? v.empowerDuration : i === 1 ? v.delay : s.rDuration,
            radius: i === 0 ? v.splashRadius : i === 1 ? v.radius : 0,
        });
        return true;
    };
    P.duskUpdate1517 = function (dt) {
        for (const p of this.players)
            if (is(p)) {
                const s = state(this, p),
                    v = cfg(this);
                if (!p.alive) {
                    if (s.wasAlive) {
                        s.life++;
                        s.wasAlive = false;
                        s.qEnd = 0;
                        delete p.buffs.dusk0;
                        if (s.rEnd) this.duskEvent1517(p, 'rEnd', { slot: 2, reason: 'death' });
                        s.rEnd = 0;
                        delete p.buffs.dusk2;
                    }
                } else if (!s.wasAlive) {
                    s.wasAlive = true;
                    this.stats(p);
                }
                if (p.skillLv?.[0]) {
                    while (s.qNext && s.qNext <= this.t + 1e-8) {
                        s.qCharges = Math.min(v.q.maxCharges, s.qCharges + 1);
                        if (s.qCharges >= v.q.maxCharges) {
                            s.qNext = 0;
                            s.qFull = 0;
                        } else {
                            s.qFull = this.duskCd1517(p, 0);
                            s.qNext += s.qFull;
                        }
                    }
                    this.duskCharges1517(p);
                }
                if (s.qEnd && s.qEnd <= this.t + 1e-8) {
                    s.qEnd = 0;
                    delete p.buffs.dusk0;
                }
                if (s.rEnd && s.rEnd <= this.t + 1e-8) {
                    s.rEnd = 0;
                    delete p.buffs.dusk2;
                    this.stats(p);
                    this.duskEvent1517(p, 'rEnd', { slot: 2, reason: 'expire' });
                }
                if (p.alive) p.range = this.duskRange1517(p);
            }
        for (const u of this.units.filter(a => a.duskSummon1517)) {
            const p = this.players.find(p => p.id === u.owner),
                s = p && state(this, p),
                v = cfg(this).token;
            if (!u.alive || !p?.alive || s.life !== u.ownerLife1517 || s.rEnd <= this.t || u.expires1517 <= this.t) {
                this.duskRemoveToken1517(
                    u,
                    !u.alive ? 'defeated' : !p?.alive ? 'ownerDeath' : s.rEnd <= this.t ? 'rEnd' : 'expire'
                );
                continue;
            }
            if (u.stun > 0 || u.root23 > 0 || u.air149y?.until > this.t) continue;
            if (this.t >= (u.search1517 || 0)) {
                u.search1517 = this.t + (v.searchInterval ?? 0.2);
                const choices = this.players
                    .filter(
                        a =>
                            a.alive &&
                            a.team !== u.team &&
                            D(a, u) <= v.targetSearchRadius &&
                            this.visible(u.team, a) &&
                            !this.schwarzUntargetable149m?.(a)
                    )
                    .sort((a, b) => D(a, u) - D(b, u) || String(a.id).localeCompare(String(b.id)));
                u.target = choices[0]?.id || null;
            }
            const target = this.players.find(
                a =>
                    a.id === u.target &&
                    a.alive &&
                    a.team !== u.team &&
                    this.visible(u.team, a) &&
                    !this.schwarzUntargetable149m?.(a)
            );
            if (!target) {
                u.anim = 'idle';
                continue;
            }
            if (D(u, target) > v.contactRange) this.navigate(u, target, dt);
            if (D(u, target) <= v.contactRange) {
                const pt = { x: u.x, z: u.z };
                for (const a of this.units.filter(a => targetable(this, p, a) && D(a, pt) <= v.explosionRadius))
                    this.duskHit1517(p, a, v.explosionBase[u.rank1517] + (p.ap || 0) * v.explosionAP, 2);
                this.duskEvent1517(p, 'tokenHit', {
                    slot: 2,
                    summonId: u.id,
                    x: pt.x,
                    z: pt.z,
                    radius: v.explosionRadius,
                });
                this.duskRemoveToken1517(u, 'contact');
            }
        }
        this.units = this.units.filter(u => !u.duskSummon1517 || u.alive);
    };
    P.tick = function (dt = 0.05) {
        if (!this.c.heroes.dusk || this.result) return O.tick.call(this, dt);
        const before = this.t;
        for (const p of this.players) if (is(p) && !p.alive && state(this, p).wasAlive) this.duskUpdate1517(0);
        const out = O.tick.call(this, dt);
        if (this.t > before && !this.result) this.duskUpdate1517(this.t - before);
        return out;
    };
    P.refreshSkills1512 = function (p, ...a) {
        const out = O.refreshSkills1512.call(this, p, ...a);
        if (is(p)) {
            const s = state(this, p);
            s.qCharges = cfg(this).q.maxCharges;
            s.qNext = 0;
            s.qFull = 0;
            p.skillCd[0] = 0;
        }
        return out;
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        if (!this.c.heroes.dusk) return out;
        for (const row of [...out.units, ...out.roster]) {
            const p = SnapshotIndex173.find(this, 'players', row.id);
            if (!is(p)) continue;
            const s = state(this, p),
                v = cfg(this);
            row.dusk1517 = {
                stacks: s.stacks,
                maxStacks: v.passive.maxStacks,
                apBonus: Math.min(v.passive.maxAPBonus ?? Infinity, s.stacks * v.passive.apPerStack),
                qCharges: s.qCharges,
                qMax: v.q.maxCharges,
                qRecovery: s.qNext ? Math.max(0, s.qNext - this.t) : 0,
                qRecoveryFull: s.qFull,
                qReady: s.qEnd > this.t,
                qRemaining: Math.max(0, s.qEnd - this.t),
                rRemaining: Math.max(0, s.rEnd - this.t),
                rDuration: s.rDuration,
            };
        }
        const visible = new Set(out.units.map(u => u.id));
        out.duskSummons1517 = this.units
            .filter(u => u.duskSummon1517 && u.alive && (!team || u.team === team || visible.has(u.id)))
            .map(u => ({
                id: u.id,
                owner: u.owner,
                team: u.team,
                x: u.x,
                z: u.z,
                face: u.face,
                hp: u.hp,
                maxHp: u.maxHp,
                remaining: Math.max(0, u.expires1517 - this.t),
                target: visible.has(u.target) ? u.target : null,
                start: u.started1517,
                anim: u.anim,
            }));
        for (const row of out.units) {
            const u = SnapshotIndex173.find(this, 'units', row.id);
            if (u?.duskSummon1517)
                Object.assign(row, {
                    duskSummon1517: true,
                    owner: u.owner,
                    noBounty149f: true,
                    expires1517: u.expires1517,
                    started1517: u.started1517,
                });
        }
        return out;
    };
    P.ai = function (p, dt) {
        if (!is(p)) return O.ai.call(this, p, dt);
        const prior = this.duskAIBlock1517;
        this.duskAIBlock1517 = p.id;
        let out;
        try {
            out = O.ai.call(this, p, dt);
        } finally {
            this.duskAIBlock1517 = prior;
        }
        if (!p.alive || p.retreat || p.stun > 0 || p.air149y?.until > this.t) return out;
        const s = state(this, p),
            enemies = this.enemies(p, 24).filter(u => targetable(this, p, u)),
            heroes = enemies.filter(u => u.kind === 'hero');
        if (heroes.length >= 2 || heroes.some(u => u.hp / u.maxHp < 0.45)) this.skill(p, 2, p);
        if (enemies.some(u => D(p, u) <= this.duskRange1517(p) + 1) && s.qEnd <= this.t) this.skill(p, 0, p);
        const slowed = enemies.filter(u => (u.slow || 0) > 0);
        if (slowed.length) this.skill(p, 1, slowed[0]);
        else if (enemies.length >= 3) this.skill(p, 1, enemies[0]);
        return out;
    };
}
