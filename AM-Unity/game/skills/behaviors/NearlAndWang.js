function installOperators167(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of [
        'stats',
        'skill',
        'attack',
        'attackSlot149k',
        'damage',
        'move',
        'intent',
        'summon',
        'itemActive160',
        'heal',
        'snapshot',
        'visionSources',
        'visible',
        'ai',
        'refreshSkills1512',
        'equipmentResist160',
        'neutralTick163',
    ])
        O[k] = P[k];
    const D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        isN = p => p?.hero === 'nearl2',
        isW = p => p?.hero === 'wang',
        rank = (p, i) => Math.max(0, Math.min(i === 2 ? 2 : 4, (p.skillLv?.[i] || 1) - 1)),
        building = u => ['tower', 'base'].includes(u?.kind);
    const ns = p =>
        p.nearl167 ||
        (p.nearl167 = { charge: 0, unlocked: false, r: null, rEnd: 0, lockEnd: 0, life: 0, wasAlive: !!p.alive });
    const ws = (m, p) =>
        p.wang167 ||
        (p.wang167 = {
            black: spec(m, p).black.stock,
            white: spec(m, p).white.stock,
            nextBlack: 0,
            nextWhite: 0,
            cast: null,
            life: 0,
            wasAlive: !!p.alive,
        });
    const spec = (m, p) => m.c.heroes[p.hero].mechanics167,
        unavailable = (m, p) => !p?.alive || p.timeEnd159F?.until > m.t || p.shop160?.stasis > m.t;
    const controlled = (m, p) => (p.stun || 0) > 0 || (p.air149y?.until || 0) > m.t || (p.silence23 || 0) > 0;
    const attackControlled = (m, p) => (p.stun || 0) > 0 || (p.air149y?.until || 0) > m.t || (p.disarm23 || 0) > 0;
    const locked = (m, p) => (isN(p) && (ns(p).lockEnd > m.t || !!ns(p).dash)) || (isW(p) && !!ws(m, p).cast);
    const canCleanse = (m, p, i) => isN(p) && i === 1 && ns(p).lockEnd > m.t && !ns(p).dash;
    // During Nearl's landing recovery a click changes lance facing only.
    // Do not replay that aim as a walk order when recovery ends.
    registerCastMoveLock(['nearl2', 'wang'], (m, p) => (isN(p) ? !!ns(p).dash : locked(m, p)));
    const legal = (m, p, u) =>
        u?.alive &&
        u !== p &&
        u.team !== p.team &&
        !building(u) &&
        !u.chess23 &&
        u.kind !== 'support1512' &&
        !m.schwarzUntargetable149m?.(u) &&
        !(u.timeEnd159F?.until > m.t);
    const landed = (m, p, u, hp, shield, id) =>
        u.hp < hp ||
        (u.shield || 0) < shield ||
        m.events.some(e => e.id > id && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0);
    P.event167 = function (p, action, extra = {}) {
        this.emit({ type: 'operator167', hero: p.hero, from: p.id, team: p.team, x: p.x, z: p.z, action, ...extra });
    };
    P.stop167 = function (p) {
        p.dest = null;
        p.goal = null;
        p.path = null;
        p.pathTime = 0;
        p.target = null;
        p.input = { x: 0, z: 0 };
        p.inputTime = 0;
        p.attackUntil = 0;
    };
    P.stats = function (p) {
        const out = O.stats.call(this, p);
        if (isN(p) && ns(p).unlocked) p.ad += spec(this, p).q.reward ?? 10;
        return out;
    };
    P.attackSlot149k = function (p) {
        return isN(p) ? (ns(p).rEnd > this.t ? 2 : null) : O.attackSlot149k.call(this, p);
    };
    P.nearlReduction167 = function (u) {
        if (
            !u?.alive ||
            building(u) ||
            u.nearlSun167 ||
            u.chess23 ||
            !['hero', 'minion', 'summon', 'sentry', 'construct'].includes(u.kind)
        )
            return 0;
        const aura = this.c.heroes.nearl2?.mechanics167?.e;
        return this.units.some(
            v =>
                v.alive &&
                v.nearlSun167 &&
                v.team === u.team &&
                v.expires167 > this.t &&
                D(v, u) <= (aura?.auraRadius ?? 8)
        )
            ? (aura?.reduction ?? 0.1)
            : 0;
    };
    P.equipmentResist160 = function (p, u, magic) {
        const n = O.equipmentResist160.call(this, p, u, magic);
        return magic && this.wangHit167?.owner === p.id && this.wangHit167.target === u.id
            ? Math.max(0, n - this.wangHit167.pen)
            : n;
    };
    P.cancelNearl167 = function (p, reason) {
        const s = ns(p);
        if (!s.r) return;
        const cast = s.r;
        s.r = null;
        p.skillCd[2] = cast.cd;
        this.event167(p, 'rCancel', { slot: 2, to: cast.target, reason });
    };
    P.nearlCharge167 = function (p, u) {
        if (
            !isN(p) ||
            !p.skillLv?.[0] ||
            ns(p).unlocked ||
            u.noBounty149f ||
            u.training ||
            u.dummy ||
            !['hero', 'minion', 'camp', 'crab'].includes(u.kind)
        )
            return;
        const s = ns(p),
            q = spec(this, p).q,
            n =
                u.kind === 'hero' || u.epic163 || u.boss23
                    ? (q.heroCharge ?? 8)
                    : u.kind === 'minion'
                      ? (q.minionCharge ?? 1)
                      : ['red', 'blue', 'golem'].includes(u.camp)
                        ? (q.eliteCharge ?? 4)
                        : (q.monsterCharge ?? 2);
        s.charge = Math.min(q.threshold, s.charge + n);
        if (s.charge === q.threshold) {
            s.unlocked = true;
            this.stats(p);
        }
        this.event167(p, 'charge', { charge: s.charge, unlocked: s.unlocked });
    };
    P.damage = function (p, u, n, magic = false, trueDmg = false, slot = null, ...args) {
        if (u?.wangPiece167 || (u?.nearlSun167 && p?.team === u.team)) return;
        const alive = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0,
            id = this.eventSeq || 0;
        const out = O.damage.call(this, p, u, n, magic, trueDmg, slot, ...args);
        if (alive && isN(u) && ns(u).r && p?.team !== u.team && landed(this, p, u, hp, shield, id))
            this.cancelNearl167(u, '受到攻击');
        if (alive && !u.alive && !u.deathHandled167) {
            u.deathHandled167 = true;
            const owner =
                u.kind === 'hero'
                    ? this.creditedHero170(p, u)
                    : p?.kind === 'hero'
                      ? p
                      : this.players.find(a => a.id === p?.owner);
            if (owner) {
                this.nearlCharge167(owner, u);
                if (isW(owner) && u.kind === 'hero' && !u.noBounty149f) {
                    const s = ws(this, owner),
                        v = spec(this, owner).black;
                    s.black = Math.min(v.stock, s.black + (v.killReward ?? 2));
                    this.wangCharges167(owner);
                    this.event167(owner, 'stock', { black: s.black, white: s.white, reason: 'kill' });
                }
            }
        }
        return out;
    };
    P.heal = function (u, ...a) {
        if (u?.nearlSun167) return 0;
        return O.heal.call(this, u, ...a);
    };
    P.nearlCleanse167 = function (p) {
        let removed = false;
        for (const k of ['stun', 'root23', 'slow', 'silence23', 'disarm23', 'fear23', 'taunt23', 'suppress23'])
            if ((p[k] || 0) > 0) {
                p[k] = 0;
                removed = true;
            }
        for (const k of ['air149y', 'charm23', 'knockback149y', 'push149y', 'displacement149y'])
            if (p[k] && (p[k].until > this.t || p[k].t > 0 || k === 'charm23')) {
                p[k] = null;
                removed = true;
            }
        delete p.slowPct23;
        return removed;
    };
    P.nearlSunSpawn167 = function (p) {
        const v = spec(this, p).e;
        for (const u of this.units) if (u.nearlSun167 && u.owner === p.id) u.alive = false;
        const u = this.add({
            id: 'sun167-' + ++this.seq,
            kind: 'sentry',
            name: '耀阳',
            team: p.team,
            owner: p.id,
            nearlSun167: true,
            radius149: 0,
            noBounty149f: true,
            x: p.x,
            z: p.z,
            maxHp: (this.hexNativeAttribute208?.(p, 'maxHp') ?? p.maxHp) * v.hp,
            armor: 0,
            mr: 0,
            ad: 0,
            range: 0,
            speed: 0,
            atkCd: 999,
            cd: 999,
            items: [],
            buffs: {},
            respawn: 0,
            expires167: this.t + v.life,
            born167: this.t,
        });
        this.event167(p, 'sunBorn', { slot: 1, summonId: u.id, duration: v.life, radius: v.radius });
        return u;
    };
    P.neutralTick163 = function (u, dt) {
        if (u.alive && !u.returning163 && u.kind !== 'crab') {
            const sun = this.units
                .filter(
                    v =>
                        v.alive &&
                        v.nearlSun167 &&
                        v.expires167 > this.t &&
                        D(v, u) <= (this.c.heroes.nearl2?.mechanics167?.e?.radius ?? 9.2) &&
                        D(v, u.home) < this.neutralRadius170(u)
                )
                .sort((a, b) => D(a, u) - D(b, u) || a.id.localeCompare(b.id))[0];
            if (sun) u.target = sun.id;
        }
        return O.neutralTick163.call(this, u, dt);
    };
    P.nearlSkill167 = function (p, i, point) {
        const s = ns(p),
            v = spec(this, p),
            sk = this.c.heroes.nearl2.skills[i];
        if (
            unavailable(this, p) ||
            (s.lockEnd > this.t && i !== 1) ||
            s.dash ||
            !p.skillLv?.[i] ||
            p.skillCd[i] > 1e-7 ||
            p.mp < sk.mana ||
            (i !== 1 && controlled(this, p)) ||
            (i === 2 && s.r)
        )
            return false;
        let target,
            pt = point;
        if (i === 2) {
            target = this.players.find(
                a => a.id === point?.target && a.team !== p.team && a.alive && !this.schwarzUntargetable149m?.(a)
            );
            if (!target && validPoint(point))
                target = this.players
                    .filter(
                        a =>
                            a.team !== p.team &&
                            a.alive &&
                            !this.schwarzUntargetable149m?.(a) &&
                            D(a, point) <= (v.r.targetRadius ?? 4)
                    )
                    .sort((a, b) => D(a, point) - D(b, point))[0];
            if (!target) return false;
        }
        if (i === 0 && !validPoint(point)) return false;
        p.mp -= sk.mana;
        this.cancelRecall(p, '技能中断');
        this.fountainSpeedCancel159g?.(p);
        const cd = (v[['q', 'e', 'r'][i]].cd[rank(p, i)] * 100) / (100 + Math.max(0, p.haste || 0));
        if (i === 0) {
            p.skillCd[0] = cd;
            const origin = { x: p.x, z: p.z },
                angle = Math.atan2(pt.z - p.z, pt.x - p.x),
                n = v.q.base[rank(p, 0)] + p.ad * v.q.ad,
                life = s.life;
            p.anim = 'attack';
            p.animUntil = this.t + 0.3;
            this.event167(p, 'qCast', { slot: 0, tx: pt.x, tz: pt.z, radius: v.q.range });
            this.pending13.push({
                at: this.t + v.q.windup,
                run: () => {
                    if (!p.alive || ns(p).life !== life) return;
                    for (const u of this.units.filter(u => legal(this, p, u) && D(u, origin) <= v.q.range)) {
                        const da = Math.atan2(
                            Math.sin(Math.atan2(u.z - origin.z, u.x - origin.x) - angle),
                            Math.cos(Math.atan2(u.z - origin.z, u.x - origin.x) - angle)
                        );
                        if (Math.abs(da) > v.q.angle / 2) continue;
                        const hp = u.hp,
                            sh = u.shield || 0,
                            id = this.eventSeq;
                        this.damage(p, u, n, false, false, 0);
                        if (landed(this, p, u, hp, sh, id) && u.alive) this.control23(u, 'stun', v.q.stun, p);
                        this.event167(p, 'qHit', { slot: 0, to: u.id, x: u.x, z: u.z });
                    }
                },
            });
        }
        if (i === 1) {
            const cleanse = this.nearlCleanse167(p);
            p.skillCd[1] = cd + (cleanse ? v.e.cleansePenalty : 0);
            this.nearlSunSpawn167(p);
            for (const u of this.units.filter(u => legal(this, p, u) && D(p, u) <= v.e.radius))
                this.damage(
                    p,
                    u,
                    (v.e.base[rank(p, 1)] + p.ad * v.e.ad) * (u.kind === 'hero' ? v.e.heroMultiplier : 1),
                    false,
                    false,
                    1
                );
            this.event167(p, 'eCast', { slot: 1, radius: v.e.radius, cleanse });
        }
        if (i === 2) {
            s.r = BrushImpact2513.remember(this, { target: target.id, end: this.t + v.r.delay, cd, life: s.life });
            p.skillCd[2] = cd;
            this.event167(p, 'rWarning', { slot: 2, to: target.id, duration: v.r.delay });
        }
        this.emit({
            type: 'skill',
            hero: 'nearl2',
            from: p.id,
            team: p.team,
            slot: i,
            x: i === 0 ? pt.x : p.x,
            z: i === 0 ? pt.z : p.z,
            ox: p.x,
            oz: p.z,
        });
        return true;
    };
    // R2 shares neither the R1 mana cost nor a fresh cooldown. Its clock starts
    // after recovery. Keep collision data inside the authority, never on an event.
    const lance = m => m.c.heroes.nearl2.mechanics167.r;
    const muted2513 = new WeakMap();
    function solarEvent(m, p, action, data) {
        m.event167(p, action, { slot: 2, ...data });
        if (m.visible(p.team === 'A' ? 'E' : 'A', p)) return;
        // A caster emerging from fog must not replay an earlier hidden launch point.
        let muted = muted2513.get(m);
        if (!muted) muted2513.set(m, (muted = new Map()));
        muted.set(m.eventSeq, m.t);
        for (const [id, t] of muted) if (t < m.t - 1.3) muted.delete(id);
    }
    function orient(p, x, z) {
        const len = Math.hypot(x, z);
        if (!Number.isFinite(len) || len < 0.01) return false;
        ns(p).heading = { x: x / len, z: z / len };
        if (Math.abs(x) > 0.01) p.face = x < 0 ? -1 : 1;
        return true;
    }
    function dismount(m, p, u, r) {
        const s = ns(p),
            k = rank(p, 2),
            v = lance(m);
        p.nextMove199 = p.nextTarget199 = null;
        m.state23(p).attackSeq = (m.state23(p).attackSeq || 0) + 1;
        orient(p, u.x - p.x, u.z - p.z);
        s.lockEnd = m.t + (v.landingLock ?? 0.36);
        s.secondEnd = s.lockEnd + (v.recastWindow ?? 5);
        solarEvent(m, p, 'rArrival', {
            to: u.id,
            duration: v.empower,
            lock: v.landingLock ?? 0.36,
            radius: v.landingRadius ?? 6.5,
        });
        const n = (v.landingBase ?? [100, 175, 250])[k] + (v.landingAd ?? 0.65) * p.ad,
            stun = (v.landingStun ?? [0.65, 0.8, 0.95])[k];
        const struck = m.units.filter(a => legal(m, p, a) && D(p, a) <= (v.landingRadius ?? 6.5));
        BrushImpact2513.resume(m, r, () =>
            m.with149k(p, 2, () => {
                for (const a of struck) {
                    if (!a.alive) continue;
                    const hp = a.hp,
                        sh = a.shield || 0,
                        id = m.eventSeq;
                    m.damage(p, a, n, false, false, 2);
                    if (a.alive && landed(m, p, a, hp, sh, id)) m.control23(a, 'stun', stun);
                }
            })
        );
    }
    function charge2513(m, p, q) {
        const s = ns(p);
        if (
            m.result ||
            unavailable(m, p) ||
            controlled(m, p) ||
            p.root23 > 0 ||
            s.r ||
            s.dash ||
            !p.skillLv?.[2] ||
            s.lockEnd > m.t ||
            !(s.secondEnd > m.t) ||
            !validPoint(q) ||
            q.target ||
            q.target199 ||
            q.cancel
        )
            return false;
        if (!orient(p, q.x - p.x, q.z - p.z) && !s.heading) return false;
        const { x: dx, z: dz } = s.heading;
        m.cancelRecall(p, '技能中断');
        m.fountainSpeedCancel159g?.(p);
        m.stop167(p);
        p.nextMove199 = p.nextTarget199 = null;
        s.secondEnd = 0;
        const v = lance(m);
        s.dash = BrushImpact2513.remember(m, {
            start: m.t,
            x: p.x,
            z: p.z,
            dx,
            dz,
            travel: 0,
            n: (v.dashBase ?? [70, 115, 160])[rank(p, 2)] + (v.dashAd ?? 0.55) * p.ad,
        });
        solarEvent(m, p, 'rCharge', {
            dirX: dx,
            dirZ: dz,
            radius: v.dashRange ?? 10,
            duration: v.dashDuration ?? 0.28,
        });
        return true;
    }
    function ride2513(m, p, s) {
        const v = lance(m),
            range = v.dashRange ?? 10,
            duration = v.dashDuration ?? 0.28,
            contact = v.dashContact ?? 1.7,
            d = s.dash,
            at = t => ({ x: d.x + d.dx * t, z: d.z + d.dz * t });
        let target = null,
            stop = false;
        if (controlled(m, p) || unavailable(m, p) || p.root23 > 0 || D(p, at(d.travel)) > 0.05) stop = true;
        if (!stop) {
            let reach = duration > 0 ? Math.min(range, ((m.t - d.start) * range) / duration) : range;
            let last = d.travel;
            // Sweep against the same navigable ground as a walking body, no wall snap.
            while (last < reach - 1e-7) {
                const step = Math.min(last + 0.1, reach),
                    q = at(step);
                if (!m.nav.walkClear24(q.x, q.z) || !m.nav.walkLine24(p, q) || !m.clearLine23(p, q)) {
                    reach = last;
                    stop = true;
                    break;
                }
                last = step;
            }
            // Analytic first contact on this tick's segment. Re-read candidates every
            // step so a sidestep can dodge, and a newly arriving defender can block.
            for (const a of m.players) {
                if (a.kind !== 'hero' || !legal(m, p, a)) continue;
                const x = a.x - d.x,
                    z = a.z - d.z,
                    along = x * d.dx + z * d.dz,
                    side = x * d.dz - z * d.dx;
                if (along < d.travel || Math.abs(side) > contact) continue;
                const t = Math.max(d.travel, along - Math.sqrt(Math.max(0, contact ** 2 - side ** 2)));
                if (t > reach || !m.clearLine23(at(t), a)) continue;
                reach = t;
                target = a;
            }
            d.travel = reach;
            Object.assign(p, at(reach));
            if (target || reach >= range - 1e-7) stop = true;
        }
        if (!stop) return;
        s.dash = null;
        if (p.alive) solarEvent(m, p, 'rChargeEnd', {});
        if (target)
            BrushImpact2513.resume(m, d, () => m.with149k(p, 2, () => m.damage(p, target, d.n, false, false, 2)));
    }
    P.nearlArrival167 = function (p) {
        const s = ns(p),
            r = s.r,
            u = this.players.find(a => a.id === r.target);
        if (!u?.alive) return this.cancelNearl167(p, '目标阵亡');
        if (unavailable(this, p) || this.schwarzUntargetable149m?.(u)) return this.cancelNearl167(p, '目标不可选中');
        let at = null;
        const v = lance(this),
            a = Math.atan2(p.z - u.z, p.x - u.x);
        for (const radius of v.landingRadii ?? [2, 2.8, 3.6]) {
            for (const offset of [0, 0.5, -0.5, 1, -1, 1.57, -1.57, Math.PI]) {
                const pt = { x: u.x + Math.cos(a + offset) * radius, z: u.z + Math.sin(a + offset) * radius },
                    q = this.nav.resolve(pt.x, pt.z);
                if (D(q, pt) < 0.25 && this.clearLine23(u, q)) {
                    at = q;
                    break;
                }
            }
            if (at) break;
        }
        if (!at) return this.cancelNearl167(p, '没有合法落点');
        s.r = null;
        p.skillCd[2] = r.cd;
        p.x = at.x;
        p.z = at.z;
        this.stop167(p);
        s.lockEnd = 0;
        s.rEnd = this.t + v.empower;
        const ratio = this.c.balanceP0 ? v.shield : (v.nonStandardShield ?? 0.25);
        this.with149k(p, 2, () => this.shield23(p, p, p.maxHp * ratio, v.empower));
        dismount(this, p, u, r);
    };
    P.nearlAttack167 = function (p, u, ...args) {
        if (
            unavailable(this, p) ||
            attackControlled(this, p) ||
            p.cd > 0 ||
            !u?.alive ||
            u.team === p.team ||
            u.chess23 ||
            this.schwarzUntargetable149m?.(u) ||
            !this.visible(p.team, u) ||
            (!this.committedBasic188(p, u) && D(p, u) > p.range + 1) ||
            this.attackMovementBlocked153?.(p)
        )
            return false;
        const s = ns(p),
            life = s.life,
            r = s.rEnd > this.t,
            charged = s.unlocked,
            red = !!p.buffs?.red,
            damage = p.ad + (red ? 18 : 0);
        if (red) u.slow = Math.max(u.slow || 0, 1.5);
        p.cd = p.atkCd;
        this.startAttackMovement153?.(p, p.cd);
        this.fountainSpeedCancel159g?.(p);
        p.anim = 'attack';
        p.animUntil = this.t + (p.attackDuration153 || 0.5);
        if (Math.abs(u.z - p.z) > 0.01) p.face = u.z >= p.z ? 1 : -1;
        this.emit({
            type: 'attack',
            hero: 'nearl2',
            from: p.id,
            to: u.id,
            team: p.team,
            x: u.x,
            z: u.z,
            ox: p.x,
            oz: p.z,
            slot: r ? 2 : null,
            nearlR167: r,
            nearlQ167: charged,
            attackDuration153: p.attackDuration153,
            attackMoveUntil153: p.attackMoveUntil153,
        });
        const basicTiming = SkillKit.talent(this, p);
        this.pending13.push({
            at:
                this.t +
                Math.min(
                    basicTiming.attackDelayCap ?? 0.22,
                    (p.attackDuration153 || 0.5) * (basicTiming.attackWindupRatio ?? 0.45)
                ),
            run: () => {
                if (!p.alive || ns(p).life !== life || !u.alive) return;
                const hp = u.hp,
                    sh = u.shield || 0,
                    id = this.eventSeq,
                    ctx = p.oldBasic154,
                    basic = p.basic23;
                p.oldBasic154 = { primary: u, rewarded: false };
                p.basic23 = true;
                try {
                    this.damage(p, u, damage, false, false, null);
                } finally {
                    p.oldBasic154 = ctx;
                    p.basic23 = basic;
                }
                if (landed(this, p, u, hp, sh, id)) {
                    if (r && u.alive && !building(u)) {
                        const ex = this.extra23;
                        this.extra23 = true;
                        try {
                            this.damage(p, u, u.maxHp * lance(this).trueDamage, false, true, 3, true, 2);
                        } finally {
                            this.extra23 = ex;
                        }
                    }
                    this.event167(p, 'attackHit', { to: u.id, x: u.x, z: u.z, r, charged });
                }
            },
        });
        return true;
    };
    P.wangCharges167 = function (p) {
        const s = ws(this, p),
            v = spec(this, p);
        if (s.black >= v.black.stock) s.nextBlack = 0;
        else if (!s.nextBlack) s.nextBlack = this.t + v.black.period;
        if (s.white >= v.white.stock) s.nextWhite = 0;
        else if (!s.nextWhite) s.nextWhite = this.t + v.white.period;
        p.skillCd[0] = Math.max(0, p.wangPlaceQ167 - this.t || 0, s.black ? 0 : s.nextBlack - this.t);
        p.skillCd[1] = Math.max(0, p.wangPlaceE167 - this.t || 0, s.white ? 0 : s.nextWhite - this.t);
    };
    P.wangPieces167 = function (p, color) {
        return this.units.filter(
            u => u.alive && u.wangPiece167 && u.owner === p.id && (!color || u.color167 === color)
        );
    };
    P.wangRemove167 = function (u, reason) {
        if (!u.alive) return;
        u.alive = false;
        for (const child of this.units) if (child.wangParent167 === u.id) child.alive = false;
        const p = this.players.find(p => p.id === u.owner);
        if (p) this.event167(p, 'pieceEnd', { summonId: u.id, color: u.color167, reason, x: u.x, z: u.z });
    };
    /* WANG_SEPARATION172_BEGIN */
    // Original stone24 chess-body width is 3.3 world units; 6.6 centers leave
    // approximately one whole piece between their silhouettes.
    P.wangPlacement172 = function (p, point, color, castRange = Infinity) {
        const layout = spec(this, p),
            gap = layout.q?.extraOffset ?? 6.6,
            footprint = 1.65,
            epsilon = 1e-7,
            v = spec(this, p)[color],
            link = spec(this, p).black.link;
        const mains = this.wangPieces167(p, color)
            .filter(u => !u.wangParent167)
            .sort((a, b) => a.born167 - b.born167 || a.id.localeCompare(b.id));
        const replace = mains.slice(0, Math.max(0, mains.length - v.max + 1)),
            removed = new Set(replace.map(u => u.id));
        const occupied = this.units.filter(
            u => u.alive && u.wangPiece167 && !removed.has(u.id) && !removed.has(u.wangParent167)
        );
        const boardAt = at =>
                (this.boards167 || []).find(
                    b =>
                        b.owner === p.id &&
                        b.end > this.t &&
                        Math.abs(at.x - b.x) <= b.half &&
                        Math.abs(at.z - b.z) <= b.half
                ),
            requestedBoard = boardAt(point);
        const separate = at => occupied.every(u => D(u, at) >= gap - epsilon);
        const clear = at => {
            if (!this.nav.inside149h(at.x, at.z) || !this.nav.walkClear24(at.x, at.z)) return false;
            // Check the model footprint too; do not resolve/clamp individual extras
            // onto a shared boundary point. walkClear already includes body clearance.
            const radius = footprint - 0.65;
            for (let i = 0; i < 16; i++) {
                const a = (i * Math.PI) / 8,
                    x = at.x + Math.cos(a) * radius,
                    z = at.z + Math.sin(a) * radius;
                if (!this.nav.inside149h(x, z) || !this.nav.walkClear24(x, z)) return false;
            }
            return true;
        };
        const mainLegal = at =>
            D(p, at) <= castRange + epsilon &&
            (!requestedBoard ||
                (Math.abs(at.x - requestedBoard.x) <= requestedBoard.half &&
                    Math.abs(at.z - requestedBoard.z) <= requestedBoard.half)) &&
            separate(at) &&
            clear(at);
        let main = mainLegal(point) ? { x: point.x, z: point.z } : null;
        const facing = p.team === 'A' ? 0 : Math.PI;
        // Search the nearest ring first. A full site rejects the cast before costs
        // or oldest-piece replacement, rather than silently stacking a main.
        const rings = separate(point) ? 12 : 24;
        for (let ring = 1; !main && ring <= rings; ring++)
            for (let i = 0; i < 48; i++) {
                const a = facing + (i * Math.PI) / 24,
                    r = (3.3 * ring) / 12,
                    at = { x: point.x + Math.cos(a) * r, z: point.z + Math.sin(a) * r };
                if (mainLegal(at) && (ring <= 12 || this.clearLine23(point, at))) {
                    main = at;
                    break;
                }
            }
        if (!main) return null;
        occupied.push(main);
        const board = boardAt(main),
            requested = board ? (layout.r.extra ?? 3) : color === 'black' ? (layout.q?.extra ?? 1) : 0,
            extras = [];
        for (let i = 0; i < requested; i++) {
            const base = facing + (i * 2 * Math.PI) / requested;
            let found = null;
            // Keep black extras directly linked to the main without enlarging link7.
            // Search alternate directions/radii deterministically when a slot is busy.
            for (const r of [board ? (layout.r.extraOffset ?? gap) : gap, (gap + link) / 2, link - epsilon]) {
                if (found || r < gap - epsilon) continue;
                for (let j = 0; j < 36; j++) {
                    const step = j === 0 ? 0 : (j % 2 ? 1 : -1) * Math.ceil(j / 2),
                        angle = base + (step * Math.PI) / 18,
                        at = { x: main.x + Math.cos(angle) * r, z: main.z + Math.sin(angle) * r };
                    if (
                        separate(at) &&
                        clear(at) &&
                        (color !== 'black' || (D(main, at) <= link + epsilon && this.clearLine23(main, at)))
                    ) {
                        found = at;
                        break;
                    }
                }
            }
            if (found) {
                extras.push(found);
                occupied.push(found);
            }
        }
        return { main, extras, replace, board: !!board, requested };
    };
    P.wangSpawn167 = function (p, pt, color, placement172) {
        const v = spec(this, p)[color],
            plan = placement172 || this.wangPlacement172(p, pt, color);
        if (!plan) return null;
        for (const old of plan.replace) this.wangRemove167(old, 'replace');
        const create = (at, parent = null) =>
            BrushImpact2513.remember(
                this,
                this.add({
                    id: 'piece167-' + ++this.seq,
                    kind: 'chess167',
                    name: color === 'black' ? '黑棋' : '白棋',
                    chess23: true,
                    wangPiece167: true,
                    team: p.team,
                    owner: p.id,
                    x: at.x,
                    z: at.z,
                    maxHp: 1,
                    hp: 1,
                    ad: 0,
                    armor: 0,
                    mr: 0,
                    noBar23: true,
                    noBounty149f: true,
                    items: [],
                    buffs: {},
                    respawn: 0,
                    color167: color,
                    wangParent167: parent,
                    born167: this.t,
                    expires167: this.t + v.lifetime,
                    armed167: this.t + v.arm,
                    rank167: rank(p, color === 'black' ? 0 : 1),
                    active167: false,
                    groupSize167: 1,
                })
            );
        const u = create(plan.main);
        for (const at of plan.extras) create(at, u.id);
        this.event167(p, 'pieceBorn', {
            slot: color === 'black' ? 0 : 1,
            color,
            summonId: u.id,
            x: u.x,
            z: u.z,
            extra: plan.extras.length,
            requestedExtra172: plan.requested,
            empowered: plan.board,
        });
        return u;
    };
    module.exports.WangSeparation172 = Object.freeze({
        version: '1.7.2-wang-separation-1',
        centerGap: 6.6,
        bodyWidth: 3.3,
        mainSearchRadius: 3.3,
        extraSearchLimit: 7,
        stackingFallback: false,
    });
    /* WANG_SEPARATION172_END */
    P.wangSkill167 = function (p, i, point) {
        if (
            unavailable(this, p) ||
            controlled(this, p) ||
            ws(this, p).cast ||
            !p.skillLv?.[i] ||
            this.aiBlock167 === p.id
        )
            return false;
        const s = ws(this, p),
            v = spec(this, p),
            sk = this.c.heroes.wang.skills[i];
        this.wangCharges167(p);
        if (
            p.mp < sk.mana ||
            p.skillCd[i] > 1e-7 ||
            !validPoint(point) ||
            (i === 0 && !s.black) ||
            (i === 1 && !s.white)
        )
            return false;
        const d = D(p, point),
            length = sk.range,
            raw = {
                x: p.x + (point.x - p.x) * Math.min(1, length / (d || 1)),
                z: p.z + (point.z - p.z) * Math.min(1, length / (d || 1)),
            },
            pt = this.nav.resolve(raw.x, raw.z);
        if (D(pt, raw) > 1 || !this.nav.inside149h(pt.x, pt.z)) return false;
        let placement172 = null;
        if (i < 2) {
            placement172 = this.wangPlacement172(p, pt, i === 0 ? 'black' : 'white', length);
            if (!placement172) return false;
            pt.x = placement172.main.x;
            pt.z = placement172.main.z;
        }
        p.mp -= sk.mana;
        this.cancelRecall(p, '技能中断');
        this.fountainSpeedCancel159g?.(p);
        p.anim = 'attack';
        p.animUntil = this.t + 0.25;
        if (i < 2) {
            if (i === 0) {
                s.black--;
                p.wangPlaceQ167 = this.t + sk.cd;
            } else {
                s.white--;
                p.wangPlaceE167 = this.t + sk.cd;
            }
            this.wangSpawn167(p, pt, i === 0 ? 'black' : 'white', placement172);
            this.wangCharges167(p);
        } else {
            s.cast = { x: pt.x, z: pt.z, end: this.t + v.r.windup, life: s.life, rank: rank(p, 2) };
            p.skillCd[2] = (v.r.cd[rank(p, 2)] * 100) / (100 + Math.max(0, p.haste || 0));
            this.stop167(p);
            this.event167(p, 'boardWarning', { slot: 2, x: pt.x, z: pt.z, half: v.r.half, duration: v.r.windup });
        }
        this.emit({
            type: 'skill',
            hero: 'wang',
            from: p.id,
            team: p.team,
            slot: i,
            x: pt.x,
            z: pt.z,
            ox: p.x,
            oz: p.z,
            rework167: true,
        });
        return true;
    };
    P.wangGroups167 = function (p) {
        const all = this.wangPieces167(p, 'black'),
            left = new Set(all),
            out = [],
            v = spec(this, p).black;
        while (left.size) {
            const root = left.values().next().value,
                group = [root];
            left.delete(root);
            for (let i = 0; i < group.length; i++)
                for (const u of [...left])
                    if (D(u, group[i]) <= v.link && this.clearLine23(u, group[i])) {
                        left.delete(u);
                        group.push(u);
                    }
            out.push(group);
        }
        for (const group of out)
            for (const u of group) {
                u.active167 = group.length >= (v.minGroupSize ?? 2);
                u.groupSize167 = group.length;
            }
        return out;
    };
    P.wangHitPiece167 = function (p, piece, u, n, pen = 0) {
        const ctx = this.wangHit167,
            ex = this.extra23;
        this.wangHit167 = { owner: p.id, target: u.id, pen };
        const source = p.alive ? p : { ...p, alive: true };
        try {
            BrushImpact2513.resume(this, piece, () =>
                this.damage(source, u, n, true, false, piece.color167 === 'black' ? 0 : 1)
            );
        } finally {
            this.wangHit167 = ctx;
            this.extra23 = ex;
        }
    };
    P.wangExplode167 = function (p, group) {
        const v = spec(this, p).black,
            pen = Math.min(v.maxPenetration, group.length * v.penetration);
        for (const u of group) u.alive = false;
        for (const piece of group) {
            const amount = (v.base[piece.rank167] + (p.ap || 0) * v.ap) * (piece.wangParent167 ? v.extraDamage : 1);
            for (const u of this.units.filter(u => legal(this, p, u) && D(u, piece) <= v.radius)) {
                this.wangHitPiece167(p, piece, u, amount, pen);
                if (u.alive) {
                    u.slow = Math.max(u.slow || 0, v.slowTime);
                    u.slowPct23 = Math.max(u.slowPct23 || 0, v.slow);
                }
            }
        }
        this.event167(p, 'chain', {
            slot: 0,
            count: group.length,
            pen,
            pieces: group.map(u => ({ id: u.id, x: u.x, z: u.z, extra: !!u.wangParent167 })),
            x: group[0].x,
            z: group[0].z,
            radius: v.radius,
        });
    };
    P.boardInside167 = function (b, u) {
        return Math.abs(u.x - b.x) <= b.half && Math.abs(u.z - b.z) <= b.half;
    };
    P.boardConstraints167 = function (u) {
        return (this.boards167 || []).filter(b => b.end > this.t && b.team !== u.team && u.alive && b.caught[u.id]);
    };
    P.boardHook167 = function (u) {
        if (u.boardHooked167) return;
        u.boardHooked167 = true;
        const m = this;
        for (const key of ['x', 'z']) {
            let value = u[key];
            Object.defineProperty(u, key, {
                configurable: true,
                enumerable: true,
                get() {
                    return value;
                },
                set(n) {
                    if (!Number.isFinite(n)) return;
                    for (const b of m.boardConstraints167(u))
                        n = Math.max(b[key] - b.half + 0.25, Math.min(b[key] + b.half - 0.25, n));
                    value = n;
                },
            });
        }
    };
    P.wangUpdate167 = function (dt) {
        for (const p of this.players.filter(isW)) {
            const s = ws(this, p),
                stock = spec(this, p);
            if (p.alive) delete p.deathHandled167;
            if (!p.alive && s.wasAlive) {
                s.wasAlive = false;
                s.life++;
                s.cast = null;
            }
            if (p.alive && !s.wasAlive) s.wasAlive = true;
            while (s.nextBlack && s.nextBlack <= this.t + 1e-8 && s.black < stock.black.stock) {
                s.black++;
                s.nextBlack = s.black < stock.black.stock ? s.nextBlack + stock.black.period : 0;
            }
            while (s.nextWhite && s.nextWhite <= this.t + 1e-8 && s.white < stock.white.stock) {
                s.white++;
                s.nextWhite = s.white < stock.white.stock ? s.nextWhite + stock.white.period : 0;
            }
            this.wangCharges167(p);
            if (s.cast && (controlled(this, p) || !p.alive)) {
                s.cast = null;
                this.event167(p, 'boardCancel', { slot: 2 });
            } else if (s.cast && s.cast.end <= this.t) {
                const c = s.cast,
                    v = spec(this, p).r;
                s.cast = null;
                this.boards167 = (this.boards167 || []).filter(b => b.owner !== p.id);
                this.boards167.push({
                    id: 'board167-' + ++this.seq,
                    owner: p.id,
                    team: p.team,
                    x: c.x,
                    z: c.z,
                    half: v.half,
                    start: this.t,
                    end: this.t + v.duration[c.rank],
                    caught: {},
                });
                s.black = Math.min(stock.black.stock, s.black + v.black);
                s.white = Math.min(stock.white.stock, s.white + v.white);
                this.wangCharges167(p);
                this.event167(p, 'boardBorn', { slot: 2, x: c.x, z: c.z, half: v.half, duration: v.duration[c.rank] });
            }
        }
        for (const u of this.units.filter(u => u.wangPiece167 && u.alive))
            if (u.expires167 <= this.t) this.wangRemove167(u, 'expire');
        this.boards167 = (this.boards167 || []).filter(b => b.end > this.t);
        for (const b of this.boards167)
            for (const u of this.units)
                if (
                    u.alive &&
                    u.team !== b.team &&
                    u.team !== 'N' &&
                    !building(u) &&
                    !u.chess23 &&
                    u.kind !== 'support1512' &&
                    this.boardInside167(b, u)
                ) {
                    b.caught[u.id] = true;
                    this.boardHook167(u);
                } else if (!u.alive) delete b.caught[u.id];
        if (this.t < (this.wangScan167 || 0)) return;
        this.wangScan167 = this.t + 0.1;
        for (const p of this.players.filter(isW)) {
            for (const g of this.wangGroups167(p))
                if (
                    g.length >= (spec(this, p).black.minGroupSize ?? 2) &&
                    g.some(
                        a =>
                            a.armed167 <= this.t &&
                            this.units.some(u => legal(this, p, u) && D(u, a) <= spec(this, p).black.contact)
                    )
                )
                    this.wangExplode167(p, g);
            const v = spec(this, p).white,
                whites = this.wangPieces167(p, 'white').filter(u => u.armed167 <= this.t);
            for (const u of this.units.filter(u => legal(this, p, u))) {
                const near = whites.filter(a => a.alive && D(a, u) <= v.aura).length;
                if (near) {
                    u.slow = Math.max(u.slow || 0, v.slowDuration ?? 0.25);
                    u.slowPct23 = Math.max(u.slowPct23 || 0, Math.min(v.slowStacks, near) * v.slow);
                    this.recordHeroDebuff170(p, u, v.slowDuration ?? 0.25, Math.min(v.slowStacks, near) * v.slow);
                }
            }
            /* WANG_RADIUS171_WHITE_BEGIN */
            for (const piece of whites) {
                if (!piece.alive) continue;
                const trigger = this.units
                    .filter(u => legal(this, p, u) && D(u, piece) <= v.contact)
                    .sort((a, b) => D(a, piece) - D(b, piece))[0];
                if (!trigger) continue;
                const radius = v.radius,
                    stun = v.stun * (piece.wangParent167 ? v.extraControl : 1),
                    amount = v.base[piece.rank167] + (p.ap || 0) * v.ap;
                let hits = 0;
                for (const target of this.units.filter(u => legal(this, p, u) && D(u, piece) <= radius)) {
                    const hp = target.hp,
                        sh = target.shield || 0,
                        id = this.eventSeq;
                    this.wangHitPiece167(p, piece, target, amount);
                    if (landed(this, p, target, hp, sh, id)) {
                        hits++;
                        if (target.alive) this.control23(target, 'stun', stun, p);
                    }
                }
                piece.alive = false;
                this.event167(p, 'whiteHit', {
                    slot: 1,
                    to: trigger.id,
                    summonId: piece.id,
                    x: piece.x,
                    z: piece.z,
                    stun,
                    radius,
                    hits,
                });
            }
            /* WANG_RADIUS171_WHITE_END */
        }
    };
    P.update167 = function (dt) {
        if (!this.c.heroes.nearl2 || dt <= 0) return;
        for (const u of this.units) if (u.alive) delete u.deathHandled167;
        for (const p of this.players.filter(isN)) {
            const s = ns(p);
            if (!p.alive && s.wasAlive) {
                this.cancelNearl167(p, '自身阵亡');
                s.life++;
                s.wasAlive = false;
                s.rEnd = 0;
                s.lockEnd = 0;
                s.secondEnd = 0;
                s.dash = s.heading = null;
            } else if (p.alive && !s.wasAlive) s.wasAlive = true;
            if (s.r) {
                const u = this.players.find(a => a.id === s.r.target);
                if (!u?.alive) this.cancelNearl167(p, '目标阵亡');
                else if (s.r.end <= this.t) this.nearlArrival167(p);
            }
            if (s.dash) ride2513(this, p, s);
            if (locked(this, p)) {
                this.stop167(p);
                p.anim = 'idle';
            }
        }
        for (const u of this.units) if (u.nearlSun167 && u.expires167 <= this.t) u.alive = false;
        this.wangUpdate167(dt);
        this.units = this.units.filter(u => !(u.wangPiece167 || u.nearlSun167) || u.alive);
    };
    P.operatorSkill167 = function (p, i, point) {
        return isN(p) ? this.nearlSkill167(p, i, point) : this.wangSkill167(p, i, point);
    };
    P.attack = function (p, u, ...args) {
        if (locked(this, p)) return false;
        return O.attack.call(this, p, u, ...args);
    };
    P.skill = function (p, i, point, ...args) {
        if (locked(this, p) && !canCleanse(this, p, i)) return false;
        if ((isN(p) || isW(p)) && (!Number.isInteger(i) || i < 0 || i > 2 || this.aiBlock167 === p.id)) return false;
        if (isN(p) && i === 2) {
            if (ns(p).secondEnd > this.t) return charge2513(this, p, point);
            if (point?.release || point?.cancel) return false;
        }
        const out = O.skill.call(this, p, i, point, ...args);
        if (out && isN(p) && i === 2 && ns(p).r) {
            ns(p).r.cd = p.skillCd[2];
            p.skillCd[2] = 0;
        }
        return out;
    };
    P.move = function (p, ...a) {
        if (locked(this, p)) return false;
        return O.move.call(this, p, ...a);
    };
    P.summon = function (p, ...a) {
        if (locked(this, p)) return false;
        return O.summon.call(this, p, ...a);
    };
    P.itemActive160 = function (p, ...a) {
        if (locked(this, p)) return false;
        return O.itemActive160.call(this, p, ...a);
    };
    P.intent = function (id, c, ...a) {
        const p = this.players.find(p => p.id === id);
        if (locked(this, p)) {
            if (
                isN(p) &&
                ns(p).lockEnd > this.t &&
                !p.bot &&
                p.alive &&
                (c?.type === 'move' || c?.type === 'moveTo')
            ) {
                if (!validPoint(c)) return false;
                if (c.type === 'move') orient(p, c.x, c.z);
                else orient(p, c.x - p.x, c.z - p.z);
                return true;
            }
            if (
                ['move', 'moveTo', 'attack', 'skill', 'recall', 'heal', 'summon', 'item160'].includes(c?.type) &&
                !(c.type === 'skill' && canCleanse(this, p, c.i))
            )
                return false;
        }
        return O.intent.call(this, id, c, ...a);
    };
    P.visionSources = function (team) {
        const out = O.visionSources.call(this, team).filter(v => !v.wangVision167 && Number.isFinite(v.r) && v.r > 0);
        for (const u of this.units)
            if (u.wangPiece167 && u.color167 === 'white' && u.alive && u.team === team)
                out.push({
                    x: u.x,
                    z: u.z,
                    r: this.c.heroes.wang.mechanics167.white.vision,
                    kind: 'construct',
                    detectR: 0,
                    owner: u.owner,
                    wangVision167: true,
                });
        return out;
    };
    P.refreshSkills1512 = function (p, ...a) {
        const out = O.refreshSkills1512.call(this, p, ...a);
        if (isW(p)) {
            const s = ws(this, p);
            s.black = spec(this, p).black.stock;
            s.white = spec(this, p).white.stock;
            s.nextBlack = 0;
            s.nextWhite = 0;
            p.wangPlaceQ167 = 0;
            p.wangPlaceE167 = 0;
            this.wangCharges167(p);
        }
        return out;
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team);
        if (!this.c.heroes.nearl2) return out;
        const lookup = SnapshotIndex173.map(this, 'units');
        for (const row of [...out.units, ...out.roster]) {
            const u = lookup.get(row.id);
            if (isN(u)) {
                const s = ns(u);
                row.nearl167 = {
                    charge: s.charge,
                    unlocked: s.unlocked,
                    rWait: s.r ? Math.max(0, s.r.end - this.t) : 0,
                    target: s.r?.target || null,
                    rRemaining: Math.max(0, s.rEnd - this.t),
                    lock: team === u.team ? Math.max(0, s.lockEnd - this.t) : 0,
                };
            }
            if (isW(u)) {
                const s = ws(this, u);
                row.wang167 = {
                    black: s.black,
                    white: s.white,
                    blackNext: s.nextBlack ? Math.max(0, s.nextBlack - this.t) : 0,
                    whiteNext: s.nextWhite ? Math.max(0, s.nextWhite - this.t) : 0,
                    mainBlack: this.wangPieces167(u, 'black').filter(a => !a.wangParent167).length,
                    mainWhite: this.wangPieces167(u, 'white').filter(a => !a.wangParent167).length,
                    cast: s.cast ? Math.max(0, s.cast.end - this.t) : 0,
                };
                if (row.v23) {
                    row.v23.q = s.black;
                    row.v23.qAt = s.nextBlack;
                }
            }
            if (u?.wangPiece167 || u?.nearlSun167)
                for (const k of [
                    'wangPiece167',
                    'nearlSun167',
                    'owner',
                    'color167',
                    'wangParent167',
                    'born167',
                    'expires167',
                    'armed167',
                    'active167',
                    'groupSize167',
                    'noBar23',
                    'noBounty149f',
                ])
                    if (u[k] !== undefined) row[k] = u[k];
        }
        for (const row of out.units) {
            if (!isN(row) || !row.alive || row.team !== team) continue;
            const s = lookup.get(row.id)?.nearl167;
            if (!s) continue;
            if (s.lockEnd > this.t) row.nearlLock2513 = s.lockEnd - this.t;
            else if (s.dash)
                row.nearlDash2513 = Math.max(0, s.dash.start + (lance(this).dashDuration ?? 0.28) - this.t);
            else if (s.secondEnd > this.t) row.nearlRecast2513 = s.secondEnd - this.t;
        }
        const hidden = muted2513.get(this);
        if (hidden && team) out.events = out.events.filter(e => e.team === team || !hidden.has(e.id));
        const ids = new Set(out.units.map(u => u.id));
        out.boards167 = (this.boards167 || [])
            .filter(
                b =>
                    !team ||
                    b.team === team ||
                    this.visible(team, b) ||
                    Object.keys(b.caught).some(id => lookup.get(id)?.team === team)
            )
            .map(({ caught, ...b }) => ({ ...b }));
        out.warnings167 = this.players
            .filter(p => isN(p) && ns(p).r)
            .filter(p => !team || p.team === team || lookup.get(ns(p).r.target)?.team === team)
            .map(p => ({
                owner: p.id,
                team: p.team,
                target: ns(p).r.target,
                remaining: Math.max(0, ns(p).r.end - this.t),
            }));
        for (const e of this.events)
            if (
                e.type === 'operator167' &&
                e.action === 'rWarning' &&
                this.t - e.time < 1.2 &&
                (!team || e.team === team || lookup.get(e.to)?.team === team) &&
                !out.events.some(a => a.id === e.id)
            )
                out.events.push({ ...e });
        if (team)
            out.events = out.events.map(e => {
                if (e.type !== 'operator167' || e.action !== 'rWarning' || e.team === team) return e;
                const safe = { ...e };
                for (const k of ['x', 'z', 'ox', 'oz', 'tx', 'tz']) delete safe[k];
                return safe;
            });
        out.events.sort((a, b) => a.id - b.id);
        return out;
    };
    P.ai = function (p, dt) {
        if (!isN(p) && !isW(p)) return O.ai.call(this, p, dt);
        const old = this.aiBlock167;
        this.aiBlock167 = p.id;
        let out;
        try {
            out = O.ai.call(this, p, dt);
        } finally {
            this.aiBlock167 = old;
        }
        if (unavailable(this, p) || locked(this, p) || this.t < (p.think167 || 0)) return out;
        p.think167 = this.t + 0.45;
        const enemies = this.enemies(p, 30).filter(u => legal(this, p, u)),
            u = enemies.find(u => u.kind === 'hero') || enemies[0];
        if (isN(p)) {
            if (u && D(u, p) <= spec(this, p).q.range) this.skill(p, 0, u);
            if (u && (D(u, p) <= (spec(this, p).e.auraRadius ?? 8) || p.hp < p.maxHp * 0.6)) this.skill(p, 1, p);
            if (!ns(p).r && p.hp > p.maxHp * 0.65 && !enemies.some(u => D(u, p) < 14)) {
                const target = this.players
                    .filter(
                        u =>
                            u.team !== p.team &&
                            u.alive &&
                            this.visible(p.team, u) &&
                            D(u, p) > 24 &&
                            this.players.some(a => a.team === p.team && a.alive && D(a, u) < 16)
                    )
                    .sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0];
                if (target) this.skill(p, 2, { x: target.x, z: target.z, target: target.id });
            }
        } else if (u) {
            if (
                enemies.filter(a => a.kind === 'hero' && D(a, u) < 10).length >= 2 &&
                !this.boards167?.some(b => b.owner === p.id)
            )
                this.skill(p, 2, u);
            this.skill(p, 1, u);
            this.skill(p, 0, u);
        }
        return out;
    };
}
