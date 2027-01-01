(function installBeaconDrone1512() {
    const P = Match.prototype,
        O = {};
    for (const k of ['intent', 'tick', 'snapshot', 'enemies', 'damage', 'ai']) O[k] = P[k];
    const clean = p => {
        p.dest = p.target = p.path = p.goal = p.pathGoal = null;
        p.destStall = 0;
        p.input = { x: 0, z: 0 };
        p.attackUntil = p.attackMoveUntil153 = p.forcedMoveUntil153 = 0;
        p.anim = 'idle';
        p.animUntil = 0;
        p.cd = 0;
    };
    const covenants = new WeakMap();
    const eligible = (p, u) =>
        u !== p &&
        u.team === p.team &&
        u.kind === 'hero' &&
        !u.trainingDummy176 &&
        !u.hexMirror206 &&
        !u.alive &&
        u.respawn > 0 &&
        Number.isFinite(u.respawn);
    function reduce(s, u) {
        if (!s || s.used.has(u)) return;
        s.used.add(u);
        u.respawn *= 1 - s.rate;
    }
    P.startCovenant = function (p) {
        const b = p.buffs.exusiai2,
            s = { rate: this.c.features1512.beacon.respawnReduction[p.skillLv[2] - 1], used: new Set() };
        covenants.set(b, s);
        let longest = null;
        for (const u of this.players) if (eligible(p, u) && (!longest || u.respawn > longest.respawn)) longest = u;
        if (longest) reduce(s, longest);
    };
    P.covenantDeath = function (u) {
        if (!this.players.includes(u)) return;
        for (const p of this.players)
            if (p.hero === 'exusiai' && p.alive && p.buffs?.exusiai2?.t > 0 && eligible(p, u))
                reduce(covenants.get(p.buffs.exusiai2), u);
    };
    P.refreshSkills1512 = function (p) {
        p.skillCd = [0, 0, 0];
        if (p.hero === 'zuole') p.zlQCharges = SkillKit.slot(this, p, 0).charges;
        if (p.hero === 'saria') {
            const max = SkillKit.slot(this, p, 0).charges ?? 2,
                s = p.saria1511 || (p.saria1511 = { charges: max, nextHeal: -Infinity });
            s.charges = max;
            s.readyAt = 0;
        }
        if (p.hero === 'ines') {
            const s = p.ines149 || (p.ines149 = { last: {}, steals: [], wasAlive: true, feeAt: -99 });
            s.charges = SkillKit.slot(this, p, 0).maxCharges ?? 3;
            s.recharge = 0;
            s.rCharges = SkillKit.slot(this, p, 2).maxCharges ?? 2;
            s.rRecharge = 0;
        }
        if (p.hero === 'bagpipe' || p.hero === 'haruka') {
            const v = this.c.heroes[p.hero].mechanics149y,
                max = v?.e.charges ?? 3,
                s =
                    p.duo149y ||
                    (p.duo149y = {
                        ammo: v?.ammo?.start ?? 3,
                        ammoProgress: 0,
                        charges: max,
                        chargeProgress: 0,
                        nextE: 0,
                        life: 0,
                        seq: 0,
                        passiveAt: 0,
                        wasAlive: true,
                        cast: null,
                    });
            s.charges = max;
            s.chargeProgress = 0;
            s.nextE = 0;
            if (s.cast) this.duoEvent149y?.(p, 'cancel', { slot: s.cast.slot });
            s.cast = null;
            s.seq++;
        }
        if (p.hero === 'dionysus') {
            p.dioRecast51 = 0;
            p.dioRound1511 = 0;
            p.dioLife1511 = (p.dioLife1511 || 0) + 1;
            for (const f of this.fields23 || []) if (f.owner === p.id) f.life1511 = p.dioLife1511;
        }
        if (p.chen152?.cast) {
            this.chenEvent152?.(p, 'cancel', { slot: p.chen152.cast.slot });
            p.chen152.cast = null;
            p.chen152.seq = (p.chen152.seq || 0) + 1;
        }
        if (p.swire158?.cast) {
            this.swireEvent158?.(p, 'cancel', { slot: p.swire158.cast.slot });
            p.swire158.cast = null;
            p.swire158.seq = (p.swire158.seq || 0) + 1;
        }
        if (p.silence1512?.cast) p.silence1512.cast = null;
        this.cancelAmiya1512?.(p, 'beacon');
        this.cancelMudrock1512?.(p, 'beacon');
        const v = this.state23?.(p);
        if (v) {
            v.seq = (v.seq || 0) + 1;
            v.attackSeq = (v.attackSeq || 0) + 1;
        }
        this.cancelRecall(p, '信标传送');
        clean(p);
        p.inputTime = this.t;
    };
    P.deployDrone1512 = function (p) {
        if (p?.hero !== 'silence2') return false;
        if (
            !p?.alive ||
            p.stun > 0 ||
            p.air149y?.until > this.t ||
            p.healCd > 1e-8 ||
            p.duo149y?.cast ||
            p.chen152?.cast ||
            p.swire158?.cast ||
            this.result
        )
            return false;
        if (this.units.some(u => u.alive && u.support1512 === 'drone' && u.owner === p.id)) return false;
        const id = 'drone1512-' + ++this.seq,
            v = this.c.heroes.silence2.extraSkills?.find(x => x.key === 'KeyH'),
            radius = v?.radius ?? 12,
            duration = v?.duration ?? 4;
        p.healCd = v?.cd ?? 42;
        this.cancelRecall(p, '医疗探机');
        this.add({
            id,
            kind: 'support1512',
            support1512: 'drone',
            name: '医疗探机',
            owner: p.id,
            team: p.team,
            x: p.x,
            z: p.z,
            maxHp: 1,
            range: radius,
            radius1512: radius,
            healPerSecond1512: v?.healMaxHealthPerSecond ?? 0.05,
            noBar23: true,
            noBounty149f: true,
            started1512: this.t,
            healedUntil1512: this.t,
            expires1512: this.t + duration,
        });
        this.emit({
            type: 'droneStart1512',
            from: p.id,
            to: id,
            team: p.team,
            x: p.x,
            z: p.z,
            duration,
            radius,
            droneX: p.x,
            droneZ: p.z,
        });
        return true;
    };
    P.intent = function (id, c, ...a) {
        if (c?.type === 'beacon1512') return false;
        return O.intent.call(this, id, c, ...a);
    };
    P.enemies = function (...a) {
        return O.enemies.apply(this, a).filter(u => u.kind !== 'support1512');
    };
    P.damage = function (p, u, ...a) {
        if (u?.kind === 'support1512') return;
        return O.damage.call(this, p, u, ...a);
    };
    P.tick = function (dt = 0.05) {
        const before = this.t,
            r = O.tick.call(this, dt);
        if (this.t <= before || this.result) return r;
        for (const u of this.units.filter(u => u.alive && u.support1512 === 'drone')) {
            const owner = this.players.find(p => p.id === u.owner),
                to = Math.min(this.t, u.expires1512),
                elapsed = Math.max(0, to - u.healedUntil1512);
            u.healedUntil1512 = to;
            const show = this.t >= (u.nextFx1512 || 0);
            if (show) u.nextFx1512 = this.t + 0.5;
            if (elapsed > 0 && owner)
                for (const p of this.players)
                    if (p.alive && p.team === u.team && dist(p, u) <= (u.radius1512 ?? 12) + 1e-8) {
                        const healed = this.heal(
                            p,
                            p.maxHp * (u.healPerSecond1512 ?? 0.05) * elapsed,
                            owner,
                            'ability'
                        );
                        if (show && healed > 0)
                            this.emit({
                                type: 'droneHeal1512',
                                from: owner.id,
                                to: p.id,
                                team: p.team,
                                x: p.x,
                                z: p.z,
                                droneX: u.x,
                                droneZ: u.z,
                                radius: u.radius1512 ?? 12,
                            });
                    }
            if (this.t + 1e-8 >= u.expires1512) {
                u.alive = false;
                this.emit({
                    type: 'droneEnd1512',
                    from: u.owner,
                    team: u.team,
                    x: u.x,
                    z: u.z,
                    droneX: u.x,
                    droneZ: u.z,
                    radius: u.radius1512 ?? 12,
                });
            }
        }
        this.units = this.units.filter(u => u.kind !== 'support1512' || (u.alive && this.t < u.expires1512 + 1e-8));
        return r;
    };
    P.snapshot = function (...a) {
        const s = O.snapshot.apply(this, a);
        for (const row of [...s.units, ...s.roster]) {
            if (row.kind === 'support1512') {
                const u = SnapshotIndex173.find(this, 'units', row.id);
                for (const k of ['support1512', 'owner', 'radius1512', 'expires1512', 'noBar23']) row[k] = u[k];
            }
        }
        return s;
    };
    P.ai = function (p, dt) {
        if (p.alive && p.healCd <= 0 && this.enemies(p, 24).some(u => u.kind === 'hero')) {
            if (p.hero === 'silence2') {
                if (
                    this.friends(
                        p,
                        this.c.heroes.silence2.extraSkills?.find(x => x.key === 'KeyH')?.radius ?? 12
                    ).some(q => q.hp < q.maxHp * 0.55)
                )
                    this.deployDrone1512(p);
            } else if (p.hp < p.maxHp * 0.55) this.restore1515(p);
        }
        return O.ai.call(this, p, dt);
    };
})();
