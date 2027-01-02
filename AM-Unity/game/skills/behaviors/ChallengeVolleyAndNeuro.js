function install23(Match, Navigator) {
    const P = Match.prototype,
        old = {};
    for (const k of ['stats', 'skill', 'attack', 'tick', 'damage', 'heal', 'move', 'snapshot', 'intent', 'ai'])
        old[k] = P[k];
    const NEW = new Set(['mlynar', 'mon3tr', 'exusiai', 'dionysus', 'wang']),
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        alive = u => u && u.alive,
        has = (p, k) => p.items?.includes(k),
        cl = (x, a, b) => Math.max(a, Math.min(b, x));
    P.state23 = function (p) {
        return (
            p.v23 ||
            (p.v23 = { stacks: 0, combat: -9, stackAt: 0, q: 6, qAt: 0, fire: 0, fireAt: -9, neuro: {}, seq: 0 })
        );
    };
    P.cool23 = function (p, i) {
        const defs = {
                mlynar: [
                    [9, 6],
                    [16.5, 13],
                    [75, 55],
                ],
                mon3tr: [
                    [9, 7],
                    [20, 16],
                    [90, 70],
                ],
                exusiai: [
                    [12, 9],
                    [18, 14],
                    [70, 50],
                ],
                dionysus: [
                    [10, 8],
                    [18, 14],
                    [95, 75],
                ],
                wang: [
                    [8, 5],
                    [1, 1],
                    [100, 80],
                ],
            },
            a = defs[p.hero][i],
            t = (Math.max(1, p.skillLv[i]) - 1) / (i === 2 ? 2 : 4);
        const hero = this.c.heroes[p.hero];
        const ranks =
            p.hero === 'exusiai' || p.hero === 'mlynar' || (p.hero === 'dionysus' && i < 2)
                ? hero.skills[i].cooldowns
                : p.hero === 'dionysus' && i === 2
                  ? hero.mechanics1511?.rCd
                  : null;
        const seconds = ranks?.[Math.max(1, p.skillLv[i]) - 1] ?? a[0] + (a[1] - a[0]) * t;
        return (seconds * 100) / (100 + p.haste);
    };
    P.buff23 = function (p, i, t, extra = {}) {
        return (p.buffs[p.hero + i] = { t, duration: t, slot: i, ...extra });
    };
    P.end23 = function (p, i) {
        const refund = p.hero === 'mlynar' && i === 1 ? p.buffs.mlynar1?.refund36 || 0 : 0;
        delete p.buffs[p.hero + i];
        p.skillCd[i] = Math.max(0, this.cool23(p, i) - refund);
        if (p.hero === 'mlynar' && i === 1 && p.alive) this.sound36(p, 'm36End');
    };
    P.sound36 = function (p, key) {
        this.emit({ type: 'mlynarSound36', from: p.id, hero: p.hero, key, x: p.x, z: p.z });
    };
    P.cut36 = function (p, i) {
        if (!p.skillLv[i]) return;
        if (i === 1 && p.buffs.mlynar1)
            p.buffs.mlynar1.refund36 = (p.buffs.mlynar1.refund36 || 0) + SkillKit.slot(this, p, 0).refund;
        else p.skillCd[i] = Math.max(0, p.skillCd[i] - SkillKit.slot(this, p, 1).refund);
    };
    P.hit36 = function (p, u, n, magic, slot, periodic = false) {
        const seq = this.eventSeq,
            shield = u.shield || 0;
        this[periodic ? 'damageOverTime' : 'damage'](p, u, n, magic, false, slot);
        return (
            (u.shield || 0) < shield ||
            this.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0)
        );
    };
    P.fx23 = function (p, i, pt = p, type = 'skill', extra = {}) {
        try {
            if (!p || !this.emit) return;
            this.emit({ type, from: p.id, hero: p.hero, slot: i, ox: p.x, oz: p.z, x: pt.x, z: pt.z, ...extra });
        } catch (e) {
            try {
                if (!this.__fxWarned23) {
                    this.__fxWarned23 = 1;
                    console.warn('[ARK] 特效事件发送失败已忽略：', e && e.message);
                }
            } catch (_) {}
        }
    };
    P.cross38 = function (p, from) {
        if (D(p, from) < 0.1) return;
        const hit = this.enemies(p, Infinity, p, true).some(
            u =>
                ['hero', 'minion', 'camp', 'crab'].includes(u.kind) &&
                lineDistance(u, from, p) <= SkillKit.slot(this, p, 1).width
        );
        if (hit) {
            p.buffs.mlynarEmp38 = {
                t: SkillKit.slot(this, p, 1).empowerDuration,
                duration: SkillKit.slot(this, p, 1).empowerDuration,
            };
            this.emit({ type: 'mlynarEmpower38', from: p.id, hero: p.hero, x: p.x, z: p.z });
        }
    };
    P.clearLine23 = function (a, b) {
        const n = Math.ceil(D(a, b) / 0.4);
        for (let j = 1; j < n; j++) {
            const x = a.x + ((b.x - a.x) * j) / n,
                z = a.z + ((b.z - a.z) * j) / n;
            if (this.nav.near(x, z).some(s => Math.hypot(s.x - x, s.z - z) < s.r + 0.3)) return false;
        }
        return true;
    };
    P.dash23 = function (p, point, len, thin = false) {
        const ds = this.state23(p);
        ds.attackSeq = (ds.attackSeq || 0) + 1;
        let d = D(p, point) || 1,
            start = { x: p.x, z: p.z },
            end = start,
            blocked = 0;
        len = Math.min(len, d);
        for (let t = 0.15; t <= len + 0.15; t += 0.15) {
            const k = Math.min(t, len),
                q = { x: start.x + ((point.x - start.x) / d) * k, z: start.z + ((point.z - start.z) / d) * k };
            if (!this.nav.inside149h(q.x, q.z)) break;
            if (this.nav.walkClear24(q.x, q.z)) {
                end = q;
                blocked = 0;
                continue;
            }
            if (p.hero === 'mlynar') continue;
            blocked += 0.15;
            if (!thin || blocked > 2.5 || this.nav.near(q.x, q.z).some(s => s.boss && D(s, q) < s.r + 1.05)) break;
        }
        p.x = end.x;
        p.z = end.z;
        return start;
    };
    P.stats = function (p) {
        old.stats.call(this, p);
        if (p.debug23) {
            const dbg = p.debug23;
            for (const id of p.items) {
                const it = this.c.items.find(v => v.id === id);
                if (!it) continue;
                const v = it.stats || it;
                for (const [k, to] of [
                    ['hp', 'maxHp'],
                    ['mp', 'maxMp'],
                    ['ad', 'ad'],
                    ['armor', 'armor'],
                    ['mr', 'mr'],
                    ['ms', 'speed'],
                    ['haste', 'haste'],
                ])
                    p[to] += (v[k] || 0) * ((dbg.item ?? 1) * (dbg['item.' + k] ?? 1) - 1);
            }
        }
        const s = this.state23(p);
        if (p.hero === 'mlynar') {
            const talent = SkillKit.talent(this, p),
                rule = SkillKit.slot(this, p, 2);
            const v41 = Math.max(0, s.stacks * (talent.defensePerStack + talent.defenseGrowth * (p.passiveLv || 0)));
            if (v41 > 0) {
                p.maxHp = Math.round(p.maxHp * (1 + v41));
                p.hp = Math.min(p.hp, p.maxHp);
                p.armor += Math.round(p.armor * v41);
                p.mr += Math.round(p.mr * v41);
            }
            if (p.buffs.mlynar2) {
                p.mlynarAmp =
                    1 +
                    Math.max(
                        0,
                        rule.attackBonus + rule.bonusGrowth * (p.skillLv[2] - 1) - (p.buffs.mlynar2.lost || 0)
                    );
                p.ad *= p.mlynarAmp;
            } else {
                const amount = s.stacks * (talent.attackPerStack + talent.attackGrowth * (p.passiveLv || 0));
                p.ad *= 1 + Math.max(0, amount);
            }
        }
        if (p.buffs.coop23) p.as *= 1 + (p.buffs.coop23.rate ?? 0.08);
        if (p.buffs.exusiai0) p.as *= 1 + (p.buffs.exusiai0.qAs23 || 0);
        if (p.buffs.exusiai1) {
            p.as *=
                SkillKit.slot(this, p, 1).attackSpeedMultiplier +
                SkillKit.slot(this, p, 1).attackSpeedGrowth * (p.skillLv[1] - 1);
            const sv53 = p.buffs.exusiai1.stealSrc;
            if (sv53) {
                const vv53 = this.players.find(t => t.id === sv53);
                if (this.exuStealValid169(p, vv53, p.buffs.exusiai1)) {
                    const lv53 = Math.max(1, p.skillLv[1]);
                    p.ad +=
                        vv53.ad *
                        (SkillKit.slot(this, p, 1).stealAdRatio +
                            SkillKit.slot(this, p, 1).stealAdGrowth * (lv53 - 1));
                }
            }
        }
        if (p.buffs.reconstruct23) p.ad *= 1.05;
        if (p.buffs.diffusion23) p.haste += 15;
        if (p.buffs.mlynar2) p.as *= SkillKit.slot(this, p, 2).attackSpeedMultiplier;
        if (p.buffs.boss23) {
            p.ad *= 1.08;
            p.armor += 12;
            p.mr += 12;
        }
        p.atkCd = 1 / Math.max(0.25, p.as);
        if (p.buffs.mlynar2) p.range = this.range149k(p, SkillKit.slot(this, p, 2).range);
        else if (p.buffs.mon3tr2) p.range = this.range149k(p, 6);
        else if (p.buffs.exusiai2) p.range = this.range149k(p, SkillKit.slot(this, p, 2).attackRange);
    };
    P.control23 = function (u, kind, t) {
        const resistant = !this.controlP0?.fixed && u.buffs?.tenacity23?.t > 0;
        u[kind] = Math.max(u[kind] || 0, t * (resistant ? 0.8 : 1));
        if (kind === 'stun') this.state23(u).stunSeen = u.stun;
        this.cancelRecall(u, '控制中断');
        if (this.c.balanceP0) return true;
    };
    P.support23 = function (p, u, amount) {
        if (amount <= 0 || p === u || u.kind !== 'hero') return;
        const s = this.state23(p);
        if (has(p, 'relic_selfmed23') && this.t - (s.manaAt ?? -99) >= 3) {
            s.manaAt = this.t;
            p.mp = Math.min(p.maxMp, p.mp + p.maxMp * 0.02);
        }
        if (has(p, 'relic_resist23') && this.t - (u.resistAt23 ?? -99) >= 6) {
            u.resistAt23 = this.t;
            u.buffs.tenacity23 = { t: 2 };
        }
    };
    P.heal = function (p, n, source = p, kind = 'ability') {
        const amount = old.heal.call(this, p, n, source, kind);
        if (kind === 'ability' && source) this.support23(source, p, amount);
        return amount;
    };
    P.shield23 = function (p, u, n, t) {
        const gain = Math.max(0, n - (u.shield || 0));
        if (this.c.balanceP0) this.addShieldP0(u, n, t, p === u && u.hero === 'gdglow' ? 'gdglow1' : null);
        else {
            u.shield = Math.max(n, u.shield || 0);
            u.buffs.shield = { t };
        }
        this.support23(p, u, gain);
    };
    P.neuro23 = function (p, u, n, landed154 = false) {
        if (
            !landed154 ||
            !p ||
            !u ||
            u.team === p.team ||
            !Number.isFinite(n) ||
            n <= 0 ||
            ['tower', 'base', 'construct'].includes(u.kind)
        )
            return;
        const s = this.state23(p),
            v = s.neuro[u.id] || (s.neuro[u.id] = { n: 0, last: 0, immune: 0 });
        if (this.t < v.immune) return;
        v.n += n;
        v.last = this.t;
        const rule = SkillKit.talent(this, p);
        if (v.n >= rule.threshold) {
            v.n = 0;
            v.immune = this.t + rule.immunity;
            this.extra23 = true;
            try {
                this.damage(
                    p,
                    u,
                    rule.baseDamage +
                        rule.damageGrowth * (p.passiveLv || 0) +
                        this.artsPower160(p) * rule.attackDamageRatio,
                    true,
                    false,
                    3
                );
            } finally {
                this.extra23 = false;
            }
            if (u.kind === 'hero') this.control23(u, 'stun', rule.stunDuration, p);
            this.fx23(p, 2, u, 'v23burst');
        }
    };
    // In ordinary 5v5 a station's authored lane and tier define the order.
    // Runtime tower numbers are transport IDs only. Resolve station references
    // once, then read live flags at every query (including same-tick kills).
    const progressP0 = new WeakMap();
    P.installStructuresP0 = function () {
        const stations = new Set(),
            rules = new Map(),
            lanes = ['bot', 'mid', 'top'],
            tiers = ['outer', 'inner', 'inhibitor'];
        function requireSite(value) {
            if (!value) throw Error('5v5 防御塔站点、分路或层级配置错误');
        }
        for (const team of ['A', 'E']) {
            const side = this.map['towers' + team],
                chains = lanes.map(() => []),
                doors = [];
            requireSite(side?.length === 11);
            for (let i = 0; i < side.length; i++) {
                const site = side[i],
                    unit = this.units.find(u => u.kind === 'tower' && u.id === 'tower' + team + i);
                requireSite(
                    site?.id && !stations.has(site.id) && unit && unit.team === team && unit.lane === site.lane
                );
                stations.add(site.id);
                if (site.lane === 'core' && site.tier28 === 'nexus') doors.push(unit);
                else {
                    const lane = chains[lanes.indexOf(site.lane)],
                        tier = tiers.indexOf(site.tier28);
                    requireSite(lane && tier >= 0 && !lane[tier]);
                    lane[tier] = unit;
                }
            }
            const base = this.units.find(u => u.kind === 'base' && u.team === team);
            requireSite(base && doors.length === 2 && chains.every(row => tiers.every((_, i) => !!row[i])));
            for (const row of chains)
                for (let i = 0; i < row.length; i++) rules.set(row[i].id, { unit: row[i], before: row.slice(0, i) });
            for (const u of [...doors, base]) rules.set(u.id, { unit: u, chains, doors: u === base ? doors : null });
        }
        progressP0.set(this, rules);
        // Some legacy hit effects write timers directly, bypassing control23.
        // A building cannot be disabled by those paths either. Keep its attack
        // clock and other effects intact, and do not serialize synthetic statuses.
        for (const { unit } of rules.values()) {
            for (const key of ['stun', 'slow', 'root23', 'silence23', 'disarm23', 'suppress23', 'forcedMoveUntil153'])
                Object.defineProperty(unit, key, {
                    configurable: true,
                    get() {
                        return 0;
                    },
                    set(_) {},
                });
        }
    };
    P.structureImmuneP0 = function (u) {
        return !!this.c.balanceP0 && (u?.kind === 'tower' || u?.kind === 'base');
    };
    // 0 open, 1 same-lane predecessor, 2 no lane through, 3 surviving nexus tower.
    P.structureLockP0 = function (u) {
        if (!this.structureImmuneP0(u)) return 0;
        const rule = progressP0.get(this)?.get(u.id);
        if (!rule) return 1;
        if (rule.before) return rule.before.some(v => v.alive) ? 1 : 0;
        if (!rule.chains.some(row => row.every(v => !v.alive))) return 2;
        return rule.doors?.some(v => v.alive) ? 3 : 0;
    };
    P.structureProtected41 = function (u) {
        return (
            (u?.kind === 'tower' || u?.kind === 'base') &&
            (this.c.balanceP0 ? this.structureLockP0(u) !== 0 : gate41(u, this.units, this.map))
        );
    };
    // Navigation only. In Sanctuary the far surviving door can be more than
    // one minion sensing radius from every point on the final walk to the
    // locked core. Do not grant vision, attack reach or an out-of-range lock.
    P.laneObjectiveP0 = function (p) {
        const rule = progressP0.get(this)?.get(p.team === 'A' ? 'baseE' : 'baseA');
        if (!rule?.unit.alive) return null;
        const lock = this.structureLockP0(rule.unit);
        if (!lock) return rule.unit;
        if (lock !== 3) return null;
        let nearest = null;
        for (const u of rule.doors) if (u.alive && (!nearest || dist(p, u) < dist(p, nearest))) nearest = u;
        return nearest;
    };
    /* v49 distance order is retained for legacy maps and other modes. */
    function gD41(t, b) {
        return Math.hypot(t.x - b.x, t.z - b.z);
    }
    function gBase41(u, map) {
        try {
            return u.team === 'A' ? map.allyBase : map.enemyBase;
        } catch (e) {
            return { x: 0, z: 0 };
        }
    }
    // Snapshot-only helper: use the damage gate itself with a compact tower list.
    P.protectedObjective257 = function (u, towers) {
        return !!u.alive && gate41(u, towers, this.map);
    };
    function gate41(u, units, map) {
        if (!u || !units || !map) return false;
        var i, q, sib, far;
        if (u.kind === 'base') {
            if (map.mode === 'duel' || map.teamSize === 1)
                return units.some(q => q && q.alive && q.kind === 'tower' && q.team === u.team);
            for (i = 0; i < units.length; i++) {
                q = units[i];
                if (!q || !q.alive || q.kind !== 'tower' || q.team !== u.team) continue;
                sib = [];
                for (var j = 0; j < units.length; j++) {
                    var w = units[j];
                    if (w && w.kind === 'tower' && w.team === q.team && w.lane === q.lane) sib.push(w);
                }
                if (sib.length < 2) continue;
                var b = gBase41(q, map);
                far = sib.slice().sort(function (a, c) {
                    return gD41(c, b) - gD41(a, b);
                })[0];
                if (far && (far.id === q.id || Math.abs(gD41(far, b) - gD41(q, b)) <= 1e-6)) return true;
            }
            return false;
        }
        if (u.kind !== 'tower') return false;
        sib = [];
        for (i = 0; i < units.length; i++) {
            q = units[i];
            if (q && q.kind === 'tower' && q.team === u.team && q.lane === u.lane) sib.push(q);
        }
        if (sib.length < 2) return false;
        var base = gBase41(u, map),
            self = gD41(u, base);
        for (i = 0; i < sib.length; i++) {
            q = sib[i];
            if (q.id === u.id) continue;
            if (q.alive && gD41(q, base) > self + 1e-6) return true;
        }
        return false;
    }
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, fixed = false) {
        if (
            !alive(u) ||
            (!alive(p) &&
                !this.itemProcDepth160 &&
                !(this.kaltsitReconstructSource201 === p && p?.kaltsitPet201 && p.kaltsitRemoved201) &&
                !(p?.hero === 'cqbw' && this.cqbwDirect1514?.posthumous))
        )
            return;
        if (this.structureProtected41(u)) return;
        /* v52 技能对建筑减伤：普攻不受影响 */ if (slot !== null && (u.kind === 'tower' || u.kind === 'base'))
            n *= 0.55;
        const before = u.hp,
            activeSlots = NEW.has(u.hero) ? [0, 1, 2].filter(i => u.buffs?.[u.hero + i]) : [];
        if (u.kind === 'construct') {
            if (u.team === p.team) return;
            if (u.chess23) return;
            u.hp = Math.max(0, u.hp - n);
            u.alive = u.hp > 0;
            return;
        }
        old.damage.call(this, p, u, n, magic, trueDmg, slot, fixed);
        if (!u.alive) for (const i of activeSlots) u.skillCd[i] = Math.max(u.skillCd[i], this.cool23(u, i));
        if (before <= u.hp) return;
        const s = this.state23(p);
        if (p.kind === 'hero' && u.kind === 'hero') {
            s.combat = this.t;
            this.state23(u).combat = this.t;
        }
        if (!u.alive && u.boss23 && !u.epic163) {
            u.respawn = 180;
            for (const h of this.players.filter(h => h.team === p.team)) {
                h.buffs.boss23 = { t: 90 };
                this.credit(h, 120, u);
                h.xp += 180;
                this.levelUp(h);
            }
            this.emit({ type: 'objective23', team: p.team, x: u.x, z: u.z, name: u.name });
        }
        if (!u.alive && slot === 2 && p.buffs?.mlynar2) {
            const b41 = p.buffs.mlynar2,
                rule = SkillKit.slot(this, p, 2);
            b41.lost = (b41.lost || 0) + rule.killDecay;
            const nd41 = Math.min(rule.maxDuration, (b41.duration || rule.duration) + rule.killExtension);
            if (nd41 > (b41.duration || rule.duration)) {
                b41.duration = nd41;
                b41.t = Math.min(nd41, b41.t + rule.killExtension);
            }
        }
        if (this.extra23) return;
        this.extra23 = true;
        try {
            if (
                p.kind === 'hero' &&
                has(p, 'relic_scratch23') &&
                slot !== null &&
                slot < 3 &&
                !['tower', 'base'].includes(u.kind)
            ) {
                s.scratch = s.scratch || {};
                if (this.t - (s.scratch[u.id] ?? -99) >= 1.5) {
                    s.scratch[u.id] = this.t;
                    this.damage(
                        p,
                        u,
                        Math.min(before * 0.015, u.kind === 'hero' ? Infinity : u.kind === 'minion' ? 25 : 60),
                        true,
                        false,
                        3
                    );
                }
            }
            if (u.kind === 'hero' && p.kind === 'hero' && (slot === null || p.basic23) && has(u, 'relic_spike23')) {
                const z = this.state23(u);
                z.spikes = z.spikes || {};
                if (this.t - (z.spikes[p.id] ?? -99) >= 1) {
                    z.spikes[p.id] = this.t;
                    const b = this.base149k(u),
                        base = b.armor + (u.level - 1) * b.armorPer;
                    this.damage(u, p, 12 + Math.max(0, u.armor - base) * 0.1, true, false, 3);
                }
            }
            if (u.kind === 'hero' && slot !== null && slot < 3 && has(p, 'relic_diffuse23')) {
                const cast = slot + ':' + s.seq;
                if (s.multiCast !== cast) {
                    s.multiCast = cast;
                    s.multi = {};
                }
                s.multi = s.multi || {};
                s.multi[u.id] = this.t;
                for (const id in s.multi) if (this.t - s.multi[id] > 1) delete s.multi[id];
                if (Object.keys(s.multi).length >= 2 && this.t - (s.diffuseAt ?? -99) >= 12) {
                    s.diffuseAt = this.t;
                    p.buffs.diffusion23 = { t: 4 };
                    s.multi = {};
                }
            }
            if ((slot === null || p.basic23) && u.kind !== 'tower' && u.kind !== 'base')
                for (const m of this.players.filter(
                    v =>
                        v.team === p.team &&
                        v.buffs?.mlynar2 &&
                        v.hero === 'mlynar' &&
                        D(v, u) <= SkillKit.slot(this, v, 2).range &&
                        SkillKit.slot(this, v, 2).auraTargets.includes(p.hero)
                ))
                    this.damage(
                        m,
                        u,
                        m.ad *
                            (SkillKit.slot(this, m, 2).auraAdRatio +
                                SkillKit.slot(this, m, 2).auraAdGrowth * (m.skillLv[2] - 1)),
                        false,
                        true,
                        3
                    );
        } finally {
            this.extra23 = false;
        }
    };
    P.construct23 = function (p, point, chess) {
        const q = this.nav.resolve(point.x, point.z),
            o = this.add({
                id: 'v23c' + ++this.seq,
                kind: 'construct',
                team: p.team,
                owner: p.id,
                sourceSlot149k: this.context149k?.id === p.id ? this.context149k.slot : 0,
                x: q.x,
                z: q.z,
                maxHp: chess ? 0 : (this.hexNativeAttribute208?.(p, 'maxHp') ?? p.maxHp) * 0.25,
                armor: 0,
                mr: 0,
                ad: 0,
                range: 0,
                chess23: chess,
                created23: this.t,
                expires23: this.t + (chess ? 30 : 10),
                armed23: this.t + 0.7,
                noBar23: chess ? 1 : 0,
                radius23: chess ? 4 : 0,
            });
        if (chess) o.hp = 0;
        return o;
    };
    P.pieces23 = function (p) {
        return this.units.filter(u => u.alive && u.owner === p.id && u.chess23);
    };
    P.links23 = function (p) {
        const a = this.pieces23(p),
            out = [];
        for (let i = 0; i < a.length; i++)
            for (let j = i + 1; j < a.length; j++) {
                const d = D(a[i], a[j]);
                if (d >= 3 && d <= 9 && this.clearLine23(a[i], a[j])) out.push([a[i], a[j]]);
            }
        return out;
    };
    P.skill = function (p, i, point) {
        /* JIAN193_SKILL_DISPATCH */ if (p?.hero === 'jian' && this.jianSkill193)
            return this.jianSkill193(p, i, point);
        /* THERESIS_SKILL_DISPATCH */ if (p?.hero === 'theresis' && this.theresisSkill)
            return this.theresisSkill(p, i, point);
        /* TEXAS193_SKILL_DISPATCH */ if (p?.hero === 'texas2' && this.texasSkill193)
            return this.texasSkill193(p, i, point);
        if (p?.hero === 'mon3tr' && this.mon3trSkill170) return this.mon3trSkill170(p, i, point);
        if ((p?.hero === 'nearl2' || p?.hero === 'wang') && this.operatorSkill167)
            return this.operatorSkill167(p, i, point);
        if (!NEW.has(p.hero)) {
            this.state23(p).seq++;
            return old.skill.call(this, p, i, point);
        }
        if (!Number.isInteger(i) || i < 0 || i > 2 || !p.alive || p.stun > 0 || !p.skillLv[i]) return false;
        const s = this.state23(p),
            key = p.hero + i,
            b = p.buffs[key],
            sk = this.c.heroes[p.hero].skills[i];
        point = point && Number.isFinite(point.x) && Number.isFinite(point.z) ? point : p;
        const r = sk.range || p.range,
            d = D(p, point) || 1,
            pt = { x: p.x + ((point.x - p.x) / d) * Math.min(d, r), z: p.z + ((point.z - p.z) / d) * Math.min(d, r) },
            rank = p.skillLv[i],
            ad = this.artsPower160(p);
        if (p.hero === 'mlynar' && i === 1 && b) {
            if (this.t - b.at < SkillKit.slot(this, p, 1).recastGap - 1e-7) return false;
            this.fx23(p, i, pt);
            const from38 = this.dash23(p, pt, SkillKit.slot(this, p, 1).range, true);
            this.cross38(p, from38);
            this.end23(p, 1);
            return true;
        }
        if (p.hero === 'mon3tr' && i === 2 && b) {
            this.return23(p);
            return true;
        }
        if (p.hero === 'mon3tr' && p.buffs.mon3tr2 && i !== 2) return false;
        if (p.hero === 'mon3tr' && i === 1 && b) {
            if (b.overload) return false;
            b.overload = true;
            b.overUntil = this.t + 4;
            const body149i = this.units.find(u => u.id === b.entity),
                anchor149i = body149i || b.m3FxAnchor149i || p;
            this.fx23(p, i, anchor149i, 'skill', { m3FxStage149i: 'overload', m3Token149i: b.entity });
            return true;
        }

        if (p.hero === 'mon3tr' && p.buffs.mon3tr2) return false;
        if (p.hero === 'wang' && i === 0) {
            if (this.t - (s.placeAt ?? -99) < 0.8 || (!p.buffs.wang2?.charges && s.q <= 0)) return false;
        } else if (p.hero === 'dionysus' && i === 0 && p.dioRecast51 > 0) {
        } else if (p.hero === 'exusiai' && i === 0 && !p.buffs.exusiai0 && p.skillCd[0] <= 0) {
        } else if (p.skillCd[i] > 0 || b) return false;
        if (p.mp < sk.mana) return false;
        let target;
        if (p.hero === 'mon3tr' && i === 0) {
            target = this.players
                .filter(u => u.team === p.team && u.alive && D(p, u) <= 13)
                .sort((a, b) => D(a, point) - D(b, point))[0];
            if (!target) return false;
        }
        if (p.hero === 'mon3tr' && i === 2) {
            target = this.units.find(u => u.alive && u.owner === p.id && !u.chess23);
            if (!target || D(p, target) > 18) return false;
        }
        if (p.hero === 'wang' && i === 1) {
            const in51 = this.pieces23(p).filter(u => D(u, pt) <= 4);
            if (!in51.length) return false;
            target = in51[0];
        }
        p.mp -= sk.mana;
        p.skillCd[i] = this.cool23(p, i);
        s.seq++;
        if (p.hero === 'mon3tr' && i === 2)
            this.fx23(p, i, p, 'skill', {
                m3FxStage149i: 'begin',
                m3Token149i: target.id,
                m3Dest149i: { x: target.x, z: target.z },
            });
        else this.fx23(p, i, pt);
        p.anim = 'attack';
        p.animUntil = this.t + 0.35;
        this.cancelRecall(p, '施法');
        if (p.hero === 'mlynar') {
            if (i === 0) {
                const from = this.dash23(p, pt, sk.range);
                let hit = false;
                for (const u of this.enemies(p, Infinity, p, true))
                    if (lineDistance(u, from, p) <= sk.width) {
                        const landed = this.hit36(
                            p,
                            u,
                            SkillKit.rank(sk.baseDamage, rank) + ad * (sk.slashAdRatio ?? 0.95),
                            false,
                            0
                        );
                        if (landed && !['tower', 'base', 'construct'].includes(u.kind)) {
                            if (['hero', 'minion', 'camp', 'crab'].includes(u.kind)) hit = true;
                            this.control23(u, 'stun', sk.slashStun ?? 0.5, p);
                        }
                        if (landed && u.kind === 'hero')
                            p.buffs.sprint23 = { t: sk.movementDuration, speedMultiplier: sk.speedMultiplier };
                    }
                if (hit) this.cut36(p, 1);
            }
            if (i === 1) {
                const from38 = this.dash23(p, pt, sk.range, true);
                this.cross38(p, from38);
                this.buff23(p, 1, sk.recastWindow, { at: this.t });
                p.buffs.double23 = { t: sk.recastWindow };
                p.skillCd[1] = 0;
            }
            if (i === 2) {
                this.buff23(p, 2, sk.duration, { lost: 0, rCap41: sk.maxDuration });
                p.skillCd[2] = 0;
            }
        } else if (p.hero === 'mon3tr') {
            if (i === 0) {
                const seen = new Set(),
                    body = this.units.find(u => u.owner === p.id && u.alive && !u.chess23),
                    boost = p.buffs.mon3tr1?.overUntil > this.t ? 1.2 : 1;
                let cur = target,
                    n = 75 + 32 * (rank - 1) + ad * 0.75,
                    extra = false;
                for (let j = 0; j < (extra ? 4 : 3); j++) {
                    if (!cur) break;
                    seen.add(cur.id);
                    this.heal(cur, n, p);
                    cur.buffs.coop23 = { sourceHero: p.hero, t: 3, rate: 0.15 + 0.01 * (p.passiveLv || 0) };
                    p.buffs.coop23 = { sourceHero: p.hero, t: 3, rate: 0.15 + 0.01 * (p.passiveLv || 0) };
                    this.fx23(p, 0, cur, 'v23heal');
                    const via = body && !extra && D(cur, body) <= 7;
                    if (via) {
                        extra = true;
                        n *= boost;
                        this.heal(body, n, p);
                    }
                    const at = via ? body : cur;
                    cur = this.players
                        .filter(u => u.team === p.team && u.alive && !seen.has(u.id) && D(at, u) <= 7)
                        .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0];
                    if (!via) n *= 0.75;
                }
            }
            if (i === 1) {
                for (const u of this.units.filter(u => u.owner === p.id && !u.chess23)) u.alive = false;
                const c = this.construct23(p, pt, false);
                this.buff23(p, 1, 10, { entity: c.id, m3FxAnchor149i: { x: c.x, z: c.z } });
                p.buffs.m3Regen41 = { t: 10, dur: 10, acc: 0 };
            }
            if (i === 2) {
                const back = { x: p.x, z: p.z },
                    dest = { x: target.x, z: target.z };
                this.pending13.push({
                    at: this.t + 0.45,
                    run: () => {
                        if (!p.alive || p.stun > 0 || !target.alive) return;
                        const q = this.nav.resolve(dest.x, dest.z);
                        p.x = q.x;
                        p.z = q.z;
                        this.buff23(p, 2, 15, { back });
                        p.skillCd[2] = 0;
                        this.grantM3Shield149w(p);
                        this.fx23(p, 2, p, 'skill', { m3FxStage149i: 'arrive', m3Token149i: target.id });
                    },
                });
            }
        } else if (p.hero === 'exusiai') {
            if (i === 0) {
                if (p.buffs.exusiai0) return false;
                let _dpt = point;
                if (!_dpt || D(p, _dpt) < 0.6) {
                    _dpt = { x: p.x + (p.face >= 0 ? 1 : -1) * sk.dash, z: p.z };
                }
                this.dash23(p, _dpt, sk.dash);
                if (!p.buffs.exusiai2) {
                    this.buff23(p, 0, sk.duration ?? 7, {
                        charges: sk.ammo,
                        maxCharges: sk.ammo,
                        qAs23: sk.attackSpeedRatio,
                    });
                    p.skillCd[0] = 0;
                } else p.skillCd[0] = this.cool23(p, 0);
            }
            if (i === 1) {
                const al51 = this.players
                    .filter(u => u !== p && u.team === p.team && u.alive && D(p, u) <= sk.range)
                    .sort((a, b) => D(a, point) - D(b, point))[0];
                const en51 = !al51
                    ? this.players
                          .filter(u => u.team !== p.team && u.alive && D(p, u) <= sk.range)
                          .sort((a, b) => D(a, point) - D(b, point))[0]
                    : null;
                target = al51 || null;
                const n = SkillKit.rank(sk.baseShield, rank) + ad * sk.shieldAdRatio;
                this.shield23(p, p, n, sk.duration);
                if (al51) {
                    this.shield23(p, al51, n, sk.duration);
                    al51.buffs.coop23 = { sourceHero: p.hero, t: sk.duration, rate: sk.allyAttackSpeedRatio };
                }
                const link169 = this.buff23(p, 1, sk.duration, {
                    target: target?.id,
                    stealSrc: en51 ? en51.id : null,
                    stealToken169: s.seq,
                    until169: this.t + sk.duration,
                    botSource169: !!p.bot,
                    botTarget169: !!en51?.bot,
                });
                if (en51) this.applyExuSteal169(p, en51, link169);
            }
            if (i === 2) {
                this.dash23(p, point, sk.dash);
                this.buff23(p, 2, sk.duration ?? 12, { charges: sk.ammo, maxCharges: sk.ammo });
                this.startCovenant(p);
                p.skillCd[2] = 0;
            }
        } else if (p.hero === 'dionysus') {
            if (i === 0) {
                const rules = this.c.heroes.dionysus.mechanics1511,
                    round1511 = Math.min(rules.qRounds, Math.max(1, p.dioRecast51 > 0 ? p.dioRecast51 : 1)),
                    life1511 = p.dioLife1511 || 0;
                p.dioRecast51 = 0;
                p.dioRound1511 = round1511;
                p.skillCd[0] = this.cool23(p, 0);
                const src = { x: p.x, z: p.z },
                    aim1511 = { x: pt.x - src.x, z: pt.z - src.z },
                    aimLen1511 = Math.hypot(aim1511.x, aim1511.z),
                    dx1511 = aimLen1511 > 1e-8 ? aim1511.x / aimLen1511 : p.face >= 0 ? 1 : -1,
                    dz1511 = aimLen1511 > 1e-8 ? aim1511.z / aimLen1511 : 0,
                    end1511 = { x: src.x + dx1511 * r, z: src.z + dz1511 * r },
                    hits = {},
                    base51 = SkillKit.rank(sk.baseDamage, rank) + ad * sk.attackDamageRatio,
                    cast51 = seg => {
                        if (!p.alive || (p.dioLife1511 || 0) !== life1511) return;
                        const hit51 = { n: 0, hero: 0 };
                        this.fx23(p, 0, end1511, 'v23wave', { ox: src.x, oz: src.z, round1511, pulse1511: seg });
                        for (const u of this.enemies(p, Infinity, p, true)) {
                            const along1511 = (u.x - src.x) * dx1511 + (u.z - src.z) * dz1511;
                            if (
                                along1511 < 0 ||
                                along1511 > r ||
                                lineDistance(u, src, end1511) > sk.width / 2 + sk.hitTolerance
                            )
                                continue;
                            if (!this.hit36(p, u, base51 * SkillKit.rank(rules.qRoundDamage, round1511), true, 0))
                                continue;
                            this.neuro23(p, u, sk.neuroGain, true);
                            if (u.kind === 'hero') {
                                if (hits[u.id]) this.control23(u, 'root23', sk.rootDuration, p);
                                hits[u.id] = 1;
                                hit51.n++;
                                hit51.hero++;
                            }
                        }
                        // Retain the old first-pulse hero-hit condition and mana refund for each unlocked follow-up.
                        if (seg === 1 && round1511 < rules.qRounds && hit51.hero > 0 && p.alive) {
                            p.dioRecast51 = round1511 + 1;
                            p.skillCd[0] = 0;
                            p.mp = Math.min(p.maxMp, p.mp + sk.mana);
                        }
                    };
                const waves = SkillKit.sequence({ tickCount: rules.qWavesPerRound, interval: sk.interval }, this.t);
                cast51(1);
                for (let j = 1; j < waves.tickCount; j++)
                    this.pending13.push({ at: SkillKit.at(waves, j), run: () => cast51(j + 1) });
            } else {
                const rules = this.c.heroes.dionysus.mechanics1511;
                const windup = i === 1 ? rules.eTotalDuration - rules.eActiveDuration : sk.windup;
                this.fields23 = this.fields23 || [];
                this.fields23.push(
                    BrushImpact2513.remember(this, {
                        owner: p.id,
                        i,
                        x: pt.x,
                        z: pt.z,
                        r: sk.radius,
                        start: this.t + windup,
                        end: this.t + (i === 1 ? rules.eTotalDuration : windup + sk.duration),
                        next: this.t + windup,
                        rank,
                        ad,
                    })
                );
            }
        } else if (p.hero === 'wang') {
            if (i === 0) {
                s.placeAt = this.t;
                s.q--;
                if (!s.qAt) s.qAt = this.t + this.cool23(p, 0);
                this.construct23(p, pt, true);
                const pcs = this.pieces23(p).filter(u => !u.rChess1511);
                while (pcs.length > 6) pcs.shift().alive = false;
                p.skillCd[0] = 0;
            }
            if (i === 1) {
                const nodes = this.pieces23(p).filter(u => D(u, pt) <= 4),
                    chosen = new Set(nodes),
                    edges = this.links23(p).filter(edge => edge.every(u => chosen.has(u))),
                    boostR1511 = p.buffs.wang2 ? 1 + ([0.22, 0.33, 0.55][p.skillLv[2] - 1] || 0) : 1;
                nodes.forEach(u => (u.alive = false));
                for (const u of this.enemies(p, Infinity, p, true)) {
                    let n = edges.filter(([a, b]) => lineDistance(u, a, b) < 1.9).length;
                    const linked154 = n > 0 || nodes.some(a => D(a, u) < 4 && edges.some(e => e.includes(a))),
                        boost154 = linked154 ? 1.05 + 0.01 * (p.passiveLv || 0) : 1;
                    if (!n && nodes.some(a => D(a, u) < 4)) n = 1;
                    if (n) {
                        const hit1511 =
                            (70 + 30 * (rank - 1) + ad) * boost154 * Math.min(1.5, 1 + (n - 1) * 0.25) * boostR1511;
                        this.damage(p, u, hit1511, true, false, 1);
                        this.damage(p, u, hit1511 * 0.5, true, false, 1);
                        u.slow = Math.max(u.slow || 0, 1);
                        u.slowPct23 = 0.3;
                    }
                }
                for (const node of nodes) this.fx23(p, 1, node, 'v30detonate');
                for (const [a, b] of edges) this.fx23(p, 1, b, 'v23link', { ox: a.x, oz: a.z });
            }
            if (i === 2) {
                this.buff23(p, 2, 11, { charges: 0, maxCharges: 0 });
                p.skillCd[2] = 0;
                const rr51 = Math.max(4, p.range || 12);
                for (let k51 = 0; k51 < 22; k51++) {
                    const a51 = Math.random() * Math.PI * 2,
                        r51 = Math.sqrt(Math.random()) * rr51,
                        u = this.construct23(
                            p,
                            { x: pt.x + Math.cos(a51) * r51, z: pt.z + Math.sin(a51) * r51 },
                            true
                        );
                    u.rChess1511 = true;
                }
                const all1511 = this.pieces23(p);
                while (all1511.length > 96) all1511.shift().alive = false;
                for (const u51 of this.enemies(p, rr51, pt, true)) {
                    u51.slow = Math.max(u51.slow || 0, 2);
                    u51.slowPct23 = 0.35;
                    this.recordHeroDebuff170(p, u51, 2, 0.35);
                }
                this.fx23(p, 2, pt);
            }
        }
        return true;
    };
    P.return23 = function (p) {
        const b = p.buffs.mon3tr2;
        if (!b) return;
        if (p.alive) {
            const q = this.nav.resolve(b.back.x, b.back.z);
            p.x = q.x;
            p.z = q.z;
            this.fx23(p, 2, p, 'skill', { m3FxStage149i: 'return' });
        }
        this.end23(p, 2);
    };
    P.fire23 = function (p, u) {
        for (const h of this.players.filter(
            h => h.alive && h.hero === 'exusiai' && h.team === p.team && D(h, p) <= SkillKit.talent(this, h).radius
        )) {
            const s = this.state23(h),
                t = SkillKit.talent(this, h);
            if (this.t - s.fireAt < t.internalCooldown || u.kind !== 'hero') continue;
            s.fireAt = this.t;
            s.fire++;
            if (s.fire >= t.hitsRequired) {
                s.fire = 0;
                const at = { x: u.x, z: u.z };
                this.fx23(h, 2, at, 'v23bomb');
                this.pending13.push({
                    at: this.t + t.windup,
                    run: () => {
                        if (!h.alive) return;
                        this.area(
                            h,
                            at,
                            t.blastRadius,
                            h.ad * (t.attackDamageRatio + t.attackGrowth * (h.passiveLv || 0)),
                            false,
                            3
                        );
                        this.heal(h, h.maxHp * t.healMaxHealthRatio, h);
                    },
                });
            }
        }
    };
    /* v51 M3 平A治疗：独立于敌人检测，可治疗血量最低的队友（90% 攻击力） */
    function m3Heal41(p) {
        if (this.attackMovementBlocked153?.(p)) return false;
        try {
            if (!p || p.hero !== 'mon3tr' || !p.alive || p.stun > 0) return false;
            if (p.cd > 0 || (p.buffs && p.buffs.mon3tr2)) return false;
            var r = (p.range || 6) + 2,
                best = null,
                bestR = 2;
            for (var i = 0; i < this.players.length; i++) {
                var v = this.players[i];
                if (!v || v === p || v.team !== p.team || !v.alive) continue;
                if (D(p, v) > r) continue;
                var ratio = v.hp / Math.max(1, v.maxHp);
                if (ratio >= 0.999) continue;
                if (ratio < bestR) {
                    bestR = ratio;
                    best = v;
                }
            }
            if (!best) return false;
            var hv = Math.round(p.ad * 1.3);
            if (hv <= 0) return false;
            p.cd = p.atkCd;
            p.anim = 'attack';
            p.animUntil = this.t + 0.4;
            this.startAttackMovement153?.(p, p.cd);
            if (Math.abs(best.z - p.z) > 0.03) p.face = best.z >= p.z ? 1 : -1;
            var h0 = best.hp;
            best.hp = Math.min(best.maxHp, best.hp + hv);
            try {
                if (this.emit)
                    this.emit({
                        type: 'heal',
                        x: best.x,
                        z: best.z,
                        n: Math.round(best.hp - h0),
                        to: best.id,
                        team: best.team,
                    });
            } catch (e) {}
            try {
                if (this.fx23)
                    this.fx23(p, 0, best, 'v23heal', {
                        attackBasic153: true,
                        attackDuration153: p.attackDuration153,
                        attackMoveUntil153: p.attackMoveUntil153,
                    });
            } catch (e) {}
            return true;
        } catch (e) {
            try {
                console.warn('[ARK] M3治疗异常已忽略', e && e.message);
            } catch (_) {}
            return false;
        }
    }
    Match.prototype.m3Heal41 = function (p) {
        return m3Heal41.call(this, p);
    };
    P.attack = function (p, u) {
        if (p?.hero === 'mon3tr' && this.mon3trAttack170) return this.mon3trAttack170(p, u);
        if (p?.hero === 'nearl2' && this.nearlAttack167) return this.nearlAttack167(p, u);
        if (!NEW.has(p.hero)) {
            const ammo = Object.values(p.buffs || {}).some(b => b.charges > 0),
                before = u?.hp;
            old.attack.call(this, p, u);
            if (ammo && u?.hp < before) this.fire23(p, u);
            return;
        }
        if (!p.alive || p.cd > 0 || p.stun > 0) return;
        if (p.hero === 'mon3tr') {
            let h = false;
            try {
                h = !!m3Heal41.call(this, p);
            } catch (e) {
                h = false;
                try {
                    console.warn('[ARK] M3治疗调用异常已忽略', e && e.message);
                } catch (_) {}
            }
            if (h) return;
        }
        if (
            !u?.alive ||
            p.team === u.team ||
            u.chess23 ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && D(p, u) > p.range + 1)
        )
            return;
        let n = this.artsAttack160(p),
            magic = ['mon3tr', 'dionysus', 'wang'].includes(p.hero),
            slot = null,
            count = 1,
            empowered36 = false,
            refund169 = false;
        const s = this.state23(p),
            b = p.buffs;
        p.cd = p.atkCd;
        p.anim = 'attack';
        p.animUntil = this.t + 0.4;
        const attackLife199 = p.deaths || 0,
            proc38 = p.hero === 'mlynar' ? p.buffs.mlynarEmp38 : null,
            procAD38 = p.ad,
            healAD38 = procAD38 / (p.buffs.mlynar2 ? p.mlynarAmp || 1 : 1);
        if (Math.abs(u.z - p.z) > 0.03) p.face = u.z >= p.z ? 1 : -1;
        if (b.mlynar2) {
            slot = 2;
            n *=
                SkillKit.slot(this, p, 2).damageMultiplier +
                SkillKit.slot(this, p, 2).damageGrowth * (p.skillLv[2] - 1);
            p.cd = Math.max(SkillKit.slot(this, p, 2).minAttackInterval, p.cd);
            this.sound36(p, 'm36Wave');
        } else if (b.double23) {
            n *=
                SkillKit.slot(this, p, 1).basicMultiplier + SkillKit.slot(this, p, 1).basicGrowth * (p.skillLv[1] - 1);
            delete b.double23;
            count = 2;
            empowered36 = true;
            this.sound36(p, 'm36Double');
        }
        if (p.hero === 'mon3tr') {
            if (b.mon3tr2) {
                magic = false;
                slot = 2;
            } else n *= 0.75;
        }
        if (p.hero === 'exusiai') {
            if (b.exusiai2) {
                const sk = SkillKit.slot(this, p, 2);
                slot = 2;
                count = sk.volleySize;
                n *= sk.attackDamageRatio + sk.attackGrowth * (p.skillLv[2] - 1);
                if (this.consumeAmmo149m(p, 2, 1, b.exusiai2) <= 0) this.end23(p, 2);
                p.cd = Math.max(sk.minAttackInterval, p.cd);
            } else if (b.exusiai0) {
                const sk = SkillKit.slot(this, p, 0);
                slot = 0;
                n = SkillKit.rank(sk.baseDamage, p.skillLv[0]) + sk.attackDamageRatio * p.ad;
                const hq51 = this.heal(p, p.maxHp * sk.healMaxHealthRatio, p);
                if (hq51 > 0)
                    this.emit({ type: 'exusiaiAmmoHeal51', from: p.id, x: p.x, z: p.z, n: Math.round(hq51) });
                const aoe51 = p.ad * (sk.splashAdRatio + sk.splashGrowth * (Math.max(1, p.skillLv[0]) - 1)),
                    at51 = { x: u.x, z: u.z };
                if (this.t != null)
                    this.pending13.push({
                        at: this.t + sk.splashDelay,
                        run: () => {
                            if (!p.alive) return;
                            this.area(p, at51, sk.splashRadius, aoe51, false, 0);
                        },
                    });
                if (this.consumeAmmo149m(p, 0, 1, b.exusiai0) <= 0) this.end23(p, 0);
            }
        }
        const projectile = SkillKit.hero(this, p).basicProjectile;
        const travelTime = target => SkillKit.flight(projectile, p.range > 9 ? D(p, target) : 0);
        this.fx23(p, slot ?? -1, u, 'attack', {
            to: u.id,
            empowered: slot !== null,
            hits: count,
            flight40: travelTime(u),
        });
        const targets = b.mlynar2
                ? [u, ...this.enemies(p, SkillKit.slot(this, p, 2).range).filter(v => v !== u)].slice(
                      0,
                      SkillKit.slot(this, p, 2).maxTargets
                  )
                : b.logos2
                  ? [u, ...this.enemies(p, 14).filter(v => v !== u)].slice(0, 4)
                  : [u],
            from = { x: p.x, z: p.z };
        for (const v of targets) {
            if (v !== u) this.fx23(p, slot ?? -1, v, 'attack', { to: v.id, empowered: true, hits: 1, silent: true });
            const travel = travelTime(v);
            this.pending13.push({
                at: this.t + travel,
                flying195: p.range > 9 ? this.projectileMeta195(p, v, travel) : null,
                run: () => {
                    if (!v.alive || !p.alive || (p.deaths || 0) !== attackLife199) return;
                    const saved = p.visualSlot13,
                        was = v.hp,
                        shield154 = v.shield || 0,
                        hitSeq154 = this.eventSeq || 0;
                    p.visualSlot13 = slot;
                    p.basic23 = true;
                    try {
                        const landed36 = this.hit36(p, v, n * (p.hero === 'exusiai' ? count : 1), magic, slot);
                        if (landed36 && p.hero === 'mlynar') {
                            if (
                                empowered36 &&
                                !refund169 &&
                                v === u &&
                                ['hero', 'minion', 'camp', 'crab'].includes(v.kind)
                            ) {
                                refund169 = true;
                                this.cut36(p, 0);
                            }
                            if (
                                p.alive &&
                                v === u &&
                                proc38 &&
                                p.buffs.mlynarEmp38 === proc38 &&
                                !['tower', 'base', 'construct'].includes(v.kind)
                            ) {
                                delete p.buffs.mlynarEmp38;
                                const extra38 = this.extra23;
                                this.extra23 = true;
                                try {
                                    this.damage(
                                        p,
                                        v,
                                        procAD38 * SkillKit.slot(this, p, 1).bonusTrueDamageRatio,
                                        false,
                                        true,
                                        3,
                                        false,
                                        1
                                    );
                                } finally {
                                    this.extra23 = extra38;
                                }
                                const healed38 = this.heal(
                                    p,
                                    healAD38 * SkillKit.slot(this, p, 1).healAdRatio,
                                    p,
                                    'ability',
                                    1
                                );
                                this.emit({
                                    type: 'mlynarEmpowerHit38',
                                    from: p.id,
                                    hero: p.hero,
                                    to: v.id,
                                    x: v.x,
                                    z: v.z,
                                    heal: Math.round(healed38 || 0),
                                });
                            }
                            if (slot === null && !empowered36) this.sound36(p, 'm36Basic');
                        }
                    } finally {
                        p.basic23 = false;
                        p.visualSlot13 = saved;
                    }
                    if (
                        v.hp < was &&
                        p.items.includes('relic_blood') &&
                        this.t - (p.relicAt13 ?? -99) >= 0.8 &&
                        !['tower', 'base'].includes(v.kind)
                    ) {
                        p.relicAt13 = this.t;
                        p.skillCd[0] = Math.max(0, p.skillCd[0] - 0.35);
                        p.skillCd[1] = Math.max(0, p.skillCd[1] - 0.35);
                    }
                    const realHit154 =
                        v.hp < was ||
                        (v.shield || 0) < shield154 ||
                        this.events.some(
                            e => e.id > hitSeq154 && e.type === 'hit' && e.from === p.id && e.to === v.id && e.n > 0
                        );
                    if (p.hero === 'dionysus' && realHit154)
                        this.neuro23(p, v, SkillKit.talent(this, p).basicGain, true);
                    if (p.hero === 'mon3tr' && b.mon3tr2 && realHit154) {
                        try {
                            const sl41 = Math.max(1, (p.skillLv && p.skillLv[2]) || 1);
                            this.damage(p, v, p.ad * (1.3 + 0.2 * (sl41 - 1)), false, true, 3, false, 2);
                            const hr41 = sl41 >= 3 ? 0.35 : sl41 === 2 ? 0.3 : 0.35;
                            if (this.t - (s.healAt ?? -99) >= 1) {
                                s.healAt = this.t;
                                if (p.hp < p.maxHp) this.heal(p, p.ad * hr41, p, 'ability', 2);
                            }
                        } catch (e) {}
                    }
                    if (p.hero === 'exusiai' && slot !== null) this.fire23(p, v);
                },
            });
        }
    };
    P.move = function (p, x, z, dt, speed) {
        if (p.root23 > 0) return false;
        if (p.charm23?.t > 0) {
            const g = p.charm23;
            return old.move.call(this, p, g.x, g.z, dt, speed);
        }
        const factor = p.slow > 0 && p.slowPct23 != null ? (1 - p.slowPct23) / 0.6 : 1;
        return old.move.call(
            this,
            p,
            x,
            z,
            dt,
            (speed || p.speed || 7) * (p.buffs?.sprint23?.speedMultiplier ?? 1) * factor
        );
    };
    P.tick = function (dt = 0.05) {
        if (this.result) return;
        if (!this.init23) {
            this.init23 = true;
            for (const o of this.map.objectives || []) {
                const u = this.add({
                    id: o.id,
                    kind: 'camp',
                    camp: o.kind || 'golem',
                    boss23: true,
                    name: o.name,
                    team: 'N',
                    x: o.x,
                    z: o.z,
                    home: { x: o.x, z: o.z },
                    maxHp: o.hp || 7000,
                    ad: 120,
                    armor: 65,
                    mr: 45,
                    gold: 180,
                    range: 7,
                    atkCd: 1.6,
                    cd: 0,
                    speed: 5,
                    respawn: 0,
                });
            }
        }
        for (const p of this.players) {
            const s = this.state23(p);
            if (!(p.slow > 0)) delete p.slowPct23;
            p.root23 = Math.max(0, (p.root23 || 0) - dt);
            if (p.charm23) {
                p.charm23.t -= dt;
                if (p.charm23.t <= 0) p.charm23 = null;
            }
            if (!p.alive) {
                s.stacks = 0;
                if (p.hero === 'wang') {
                    s.q = 6;
                    s.qAt = 0;
                }
                for (const u of this.units.filter(u => u.owner === p.id && u.kind !== 'sentry' && !u.wangPiece167))
                    u.alive = false;
                continue;
            }
            if (
                p.hero === 'mlynar' &&
                !p.buffs.mlynar2 &&
                this.t - s.combat >= SkillKit.talent(this, p).outOfCombatDelay &&
                this.t - s.stackAt >= SkillKit.talent(this, p).stackInterval
            ) {
                s.stackAt = this.t;
                s.stacks = Math.min(SkillKit.talent(this, p).maxStacks, s.stacks + 1);
            }
            if (p.hero === 'wang' && !this.c.heroes.wang.mechanics167 && s.q < 6 && s.qAt && this.t >= s.qAt) {
                s.q++;
                s.qAt = s.q < 6 ? this.t + this.cool23(p, 0) : 0;
            }
            if (p.hero === 'mon3tr' && p.buffs.m3Regen41) {
                const rg = p.buffs.m3Regen41;
                rg.acc = (rg.acc || 0) + dt;
                if (rg.acc >= 1) {
                    rg.acc -= 1;
                    for (const hh of this.players.filter(
                        v => v.alive && v.team === p.team && (v === p || D(p, v) <= 8)
                    )) {
                        const hv = Math.round(this.amount149k(p, 1, 'heal', hh.maxHp * 0.02));
                        if (hv > 0 && hh.hp < hh.maxHp) {
                            const h0 = hh.hp;
                            hh.hp = Math.min(hh.maxHp, hh.hp + hv);
                            this.emit({
                                type: 'heal',
                                x: hh.x,
                                z: hh.z,
                                n: Math.round(hh.hp - h0),
                                to: hh.id,
                                team: hh.team,
                            });
                        }
                    }
                }
                if (p.buffs.m3Regen41.t <= 0) delete p.buffs.m3Regen41;
            }
            for (const i of [0, 1, 2]) {
                const b = p.buffs[p.hero + i];
                if (!b) continue;
                if (p.hero === 'exusiai' && (i === 0 || i === 2)) {
                    // Old tick debits the entire frame. Charge only the fraction after the buff expired.
                    if (b.t <= dt + 1e-8) {
                        this.end23(p, i);
                        p.skillCd[i] += Math.max(0, Math.min(dt, b.t)) * (p.buffs.blue ? 1.2 : 1);
                    }
                    continue;
                }
                if (b.t > dt) continue;
                if (p.hero === 'mon3tr' && i === 2) this.return23(p);
                else if ((p.hero === 'mlynar' && i >= 1) || (p.hero === 'wang' && i === 2)) {
                    this.end23(p, i);
                    if (p.hero === 'mlynar' && i === 2) s.stacks = 0;
                }
            }
            /* Mon3tr170 blood loss is authoritative in its own protocol tick. */
            if (p.buffs.exusiai1) {
                const link169 = p.buffs.exusiai1,
                    ss51 = link169.stealSrc;
                if (ss51) {
                    const v = this.players.find(t => t.id === ss51);
                    if (!this.exuStealValid169(p, v, link169)) this.clearExuSteal169(p, link169);
                }
                if (link169.target) {
                    const u = this.players.find(u => u.id === link169.target);
                    if (!u || D(p, u) > SkillKit.slot(this, p, 1).breakDistance) {
                        s.far = (s.far || 0) + dt;
                        if (s.far >= SkillKit.slot(this, p, 1).breakGrace) {
                            if (u) delete u.buffs.coop23;
                            delete p.buffs.exusiai1;
                        }
                    } else s.far = 0;
                }
            }
            for (const v of Object.values(s.neuro))
                if (this.t - v.last > SkillKit.talent(this, p).decayDelay)
                    v.n = Math.max(0, v.n - SkillKit.talent(this, p).decayPerSecond * dt);
            this.stats(p);
        }
        for (const u of this.units.filter(u => u.kind === 'construct' && u.alive)) {
            if (this.t >= u.expires23) {
                u.alive = false;
                continue;
            }
            const p = this.players.find(p => p.id === u.owner);
            if (!p?.alive) {
                u.alive = false;
                continue;
            }
            if (!u.chess23) {
                if (!u.mon3trBody170)
                    for (const h of this.friends(p, Infinity).filter(h => D(h, u) <= 7))
                        h.buffs.reconstruct23 = { t: 0.15 };
            } else this.wangAura1511(p, u);
        }
        for (const p of this.players.filter(p => p.hero === 'wang')) {
            const a = this.pieces23(p).filter(u => !u.rChess1511 && !u.wangPiece167);
            while (a.length > 6) a.shift().alive = false;
        }
        for (const f of this.fields23 || []) {
            if (this.t + 1e-8 < f.next || f.next >= f.end - 1e-8) continue;
            const rule = SkillKit.slot(this, 'dionysus', f.i);
            f.next += rule.interval;
            const p = this.players.find(p => p.id === f.owner);
            if (!p?.alive || f.life1511 !== (p.dioLife1511 || 0)) {
                f.end = 0;
                continue;
            }
            this.fx23(p, f.i, f, 'v23field', { radius: f.r });
            for (const u of this.enemies(p, f.r, f, true)) {
                if (f.i === 1 && !f.pulsed && u.kind === 'hero')
                    u.charm23 = {
                        t: u.buffs?.tenacity23?.t > 0 ? rule.resistedCharmDuration : rule.charmDuration,
                        x: f.x,
                        z: f.z,
                    };
                if (
                    !BrushImpact2513.resume(this, f, () =>
                        this.hit36(
                            p,
                            u,
                            SkillKit.amount(rule, f.rank, f.ad, 0) *
                                (f.i === 1
                                    ? Math.min(1, Math.max(0, (f.end - (f.next - rule.interval)) / rule.interval))
                                    : 1),
                            true,
                            f.i,
                            true
                        )
                    )
                )
                    continue;
                this.neuro23(p, u, rule.neuroGain, true);
                if (f.i === 1) {
                    u.slow = Math.max(u.slow || 0, rule.slowDuration);
                    u.slowPct23 = rule.slowRatio;
                }
            }
            f.pulsed = true;
        }
        this.fields23 = (this.fields23 || []).filter(f => this.t <= f.end);
        old.tick.call(this, dt);
        for (const p of this.players) {
            const z = this.state23(p);
            if (!this.c.balanceP0 && p.buffs?.tenacity23?.t > 0 && p.stun > (z.stunSeen || 0)) p.stun *= 0.8;
            z.stunSeen = p.stun || 0;
            if (this.c.balanceP0) continue;
            if (p.buffs?.mlynar2) p.range = this.range149k(p, SkillKit.slot(this, p, 2).range);
            if (p.buffs?.mon3tr2) p.range = this.range149k(p, 6);
            if (p.buffs?.exusiai2) p.range = this.range149k(p, SkillKit.slot(this, p, 2).attackRange);
        }
        this.units = this.units.filter(u => u.kind !== 'construct' || u.alive);
    };
    P.snapshot = function (team) {
        const snap = old.snapshot.call(this, team);
        const lookup164 = SnapshotIndex173.map(this, 'units');
        for (const row of snap.units) {
            const u = lookup164.get(row.id);
            for (const k of [
                'v23',
                'owner',
                'chess23',
                'armed23',
                'expires23',
                'created23',
                'boss23',
                'root23',
                'charm23',
            ]) {
                const value = u[k];
                if (value !== undefined)
                    row[k] =
                        typeof value === 'string' || typeof value === 'boolean' || Number.isFinite(value)
                            ? value
                            : JSON.parse(JSON.stringify(value));
            }
        }
        snap.fields23 = (this.fields23 || []).filter(
            f => !team || this.players.some(p => p.id === f.owner && p.team === team) || this.visible(team, f)
        );
        return snap;
    };
    P.ai = function (p, dt) {
        if (p.hero === 'mon3tr' && p.skillLv[0] && p.skillCd[0] <= 0) {
            const u = this.friends(p, 13)
                .filter(u => u.hp < u.maxHp * 0.75)
                .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0];
            if (u) this.skill(p, 0, u);
        }
        old.ai.call(this, p, dt);
    };
}
