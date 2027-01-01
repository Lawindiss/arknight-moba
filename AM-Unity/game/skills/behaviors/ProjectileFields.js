(function installProjectileFields195(Match) {
    const P = Match.prototype;
    if (P.projectileFieldsInstalled195) return;
    Object.defineProperty(P, 'projectileFieldsInstalled195', { value: true });
    const O = { emit: P.emit, snapshot: P.snapshot };
    const D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        EPS = 1e-8;
    function fields(m) {
        return m.players
            .filter(p => p.hero === 'logos' && p.alive && p.logos195State?.r && p.logos195State.r.end >= m.t - EPS)
            .map(p => ({
                owner: p.id,
                team: p.team,
                x: p.x,
                z: p.z,
                dir: p.logos195State.r.dir,
                rad: m.c.heroes.logos.mechanics195.r.range,
                arc: m.c.heroes.logos.mechanics195.r.angleDegrees,
            }));
    }
    function owner(m, q) {
        return q.p || m.units.find(u => u.id === (q.ownerID || q.owner || q.from)) || null;
    }
    function team(m, q) {
        return q.team || owner(m, q)?.team || 'N';
    }
    function inField(m, f, q) {
        return m.logosInField195(f, q);
    }
    function attachEvent(m, q) {
        for (let i = m.events.length - 1; i >= 0; i--) {
            const e = m.events[i];
            if (e.time < m.t - EPS) break;
            if (e.projectile195Id || e.from !== q.owner || (e.to || e.target) !== q.to) continue;
            if (e.type === 'attack' || e.projectileId === q.id || e.flight > 0 || e.flight40 > 0) {
                e.projectile195Id = q.id;
                q.slot = e.slot ?? q.slot;
                settleReplayEvent165(m, e);
            }
        }
    }
    function cleared(m, q, f) {
        if (q.logosCleared195) return;
        q.logosCleared195 = true;
        q.done = true;
        q.alive = false;
        const p = owner(m, q);
        if (q.kind === 'homing' && q.hero === 'ceobe') m.ceobeEnd149w?.(p, q.id);
        if (q.schwarzToken195) m.releaseSchwarz149m?.(p, q.schwarzToken195);
        m.emit({
            type: 'logos195projectileClear',
            projectileId: q.id,
            owner: q.ownerID || q.owner || q.p?.id,
            from: q.ownerID || q.owner || q.p?.id,
            team: team(m, q),
            x: q.x,
            z: q.z,
            fieldOwner: f.owner,
        });
    }
    P.projectileFields195 = function (q) {
        if (q.logosCleared195 || q.alive === false) return { speedFactor: 0, canExist: false };
        const qt = team(this, q),
            f = fields(this).some(f => f.team !== qt && inField(this, f, q));
        return { speedFactor: f ? this.c.heroes.logos.mechanics195.r.projectileSpeedMultiplier : 1, canExist: true };
    };
    P.projectileStep195 = function (q, seconds) {
        if (q.logosCleared195 || seconds <= 0) return 0;
        const v = q.speed || 0;
        if (v <= 0) return 0;
        const fs = fields(this).filter(f => f.team !== team(this, q));
        if (!fs.length) return seconds * v;
        let t = seconds,
            x = q.x,
            z = q.z,
            travel = 0,
            iterations = 0;
        while (t > EPS && iterations++ < 2048) {
            const factor = fs.some(f => inField(this, f, { x, z }))
                    ? this.c.heroes.logos.mechanics195.r.projectileSpeedMultiplier
                    : 1,
                stepTime = Math.min(t, 0.25 / (v * factor)),
                step = v * factor * stepTime;
            x += (q.dx || 0) * step;
            z += (q.dz || 0) * step;
            travel += step;
            t -= stepTime;
        }
        return travel;
    };
    P.projectileIsFlying195 = function (p) {
        return (
            !!p &&
            ![
                'mlynar',
                'theresis',
                'chen',
                'surtr',
                'zuole',
                'nearl2',
                'mudrock',
                'hsguma',
                'texas2',
                'ascln',
                'gladiia',
                'ulpian',
                'bagpipe',
                'saria',
                'ines',
            ].includes(p.hero)
        );
    };
    P.projectileMeta195 = function (p, u, duration, id = null, delay = 0, releaseToken = null) {
        if (!this.projectileIsFlying195(p) || !u || duration <= 0) return null;
        const q = {
            id: id || 'flight195-' + ++this.seq,
            owner: p.id,
            from: p.id,
            to: u.id,
            hero: p.hero,
            slot: this.effectSlot149k?.(p) ?? null,
            kind: 'homing',
            team: p.team,
            x: p.x,
            z: p.z,
            ox: p.x,
            oz: p.z,
            tx: u.x,
            tz: u.z,
            duration,
            progress: 0,
            launchAt: this.t + delay,
            lastAt: this.t + delay,
            speedFactor: 1,
            done: false,
            schwarzToken195: releaseToken,
        };
        attachEvent(this, q);
        return q;
    };
    P.queueLogosFlying195 = function (p, u, duration, run, id) {
        const q = this.projectileMeta195(p, u, duration, id);
        this.pending13.push({ at: this.t + duration, flying195: q, run });
        return q;
    };
    P.emit = function (e, ...a) {
        if (e && (e.type === 'attack' || e.type === 'logos195qShot' || e.flight > 0 || e.flight40 > 0)) {
            const id = e.projectileId;
            let row = null;
            for (let i = this.pending13.length - 1; i >= 0; i--) {
                const q = this.pending13[i].flying195;
                if (
                    q &&
                    q.owner === e.from &&
                    q.to === (e.to || e.target) &&
                    (id ? q.id === id : Math.abs(q.launchAt - this.t) < EPS)
                ) {
                    row = q;
                    break;
                }
            }
            if (row) {
                row.slot = e.slot ?? row.slot;
                e = { ...e, projectile195Id: row.id };
            }
        }
        return O.emit.call(this, e, ...a);
    };
    P.updateFlying195 = function () {
        for (let i = this.pending13.length - 1; i >= 0; i--) {
            const row = this.pending13[i],
                q = row.flying195;
            if (!q) continue;
            if (q.logosCleared195) {
                this.pending13.splice(i, 1);
                continue;
            }
            if (this.t <= q.launchAt) continue;
            const elapsed = Math.max(0, this.t - q.lastAt);
            q.lastAt = this.t;
            const u = this.units.find(u => u.id === q.to);
            if (u) {
                q.tx = u.x;
                q.tz = u.z;
            }
            const delta = elapsed / q.duration,
                n = Math.max(
                    1,
                    Math.ceil(
                        D(
                            { x: q.ox + (q.tx - q.ox) * q.progress, z: q.oz + (q.tz - q.oz) * q.progress },
                            {
                                x: q.ox + (q.tx - q.ox) * (q.progress + delta),
                                z: q.oz + (q.tz - q.oz) * (q.progress + delta),
                            }
                        ) / 0.25
                    )
                );
            let advanced = 0;
            for (let j = 0; j < n; j++) {
                q.x = q.ox + (q.tx - q.ox) * q.progress;
                q.z = q.oz + (q.tz - q.oz) * q.progress;
                const f = this.projectileFields195(q).speedFactor,
                    prior = q.progress;
                q.progress = Math.min(1, q.progress + (delta / n) * f);
                advanced += q.progress - prior;
                if (q.progress >= 1 - EPS) break;
            }
            q.speedFactor = delta > EPS ? advanced / delta : 1;
            q.x = q.ox + (q.tx - q.ox) * q.progress;
            q.z = q.oz + (q.tz - q.oz) * q.progress;
            // Outside every field this leaves the original due time exactly unchanged.
            if (q.progress >= 1 - EPS) row.at = Math.min(row.at, this.t);
            else if (q.speedFactor < 1 - EPS || row.at <= this.t) row.at = this.t + (1 - q.progress) * q.duration;
        }
    };
    P.clearLogosProjectiles195 = function (p, f, reason) {
        if (!f) return;
        const eligible = q => team(this, q) !== p.team && inField(this, f, q);
        this.pending13 = this.pending13.filter(row => {
            const q = row.flying195;
            if (q && q.launchAt <= this.t + EPS && eligible(q)) {
                cleared(this, q, f);
                return false;
            }
            return true;
        });
        // Preserve the original context-capturing push implementation after filtering.
        const rows = this.pending13,
            queue = this.pending149k();
        Array.prototype.push.apply(queue, rows);
        this.pending13 = queue;
        for (const key of [
            'sariaDarts',
            'ceobeProjectiles149w',
            'schwarzProjectiles149m',
            'swireShots158',
            'harukaWaves149y',
            'ewProjectiles195',
        ])
            if (this[key])
                this[key] = this[key].filter(q => {
                    if (!q.done && eligible(q)) {
                        cleared(this, q, f);
                        if (key === 'ceobeProjectiles149w') this.ceobeEnd149w?.(q.p, q.id);
                        if (key === 'schwarzProjectiles149m') this.releaseSchwarz149m?.(q.p, q.shot?.token);
                        return false;
                    }
                    return true;
                });
        if (this.jungle163?.shots)
            this.jungle163.shots = this.jungle163.shots.filter(q => {
                if (eligible(q)) {
                    cleared(this, q, f);
                    return false;
                }
                return true;
            });
        if (this.cqbwObjects1514)
            this.cqbwObjects1514 = this.cqbwObjects1514.filter(q => {
                if (q.phase === 'flight' && eligible(q)) {
                    cleared(this, q, f);
                    return false;
                }
                return true;
            });
    };
    P.snapshot = function (teamID, ...a) {
        const out = O.snapshot.call(this, teamID, ...a),
            rows = this.pending13
                .filter(r => r.flying195 && !r.flying195.logosCleared195)
                .map(r => r.flying195)
                .map(q => ({
                    id: q.id,
                    owner: q.owner,
                    from: q.owner,
                    to: q.to,
                    hero: q.hero,
                    slot: q.slot,
                    kind: q.kind,
                    team: q.team,
                    x: q.x,
                    z: q.z,
                    ox: q.ox,
                    oz: q.oz,
                    tx: q.tx,
                    tz: q.tz,
                    progress: q.progress,
                    duration: q.duration,
                    speedFactor: q.speedFactor,
                    launchAt: q.launchAt,
                }));
        for (const [kind, key] of [
            ['injection', 'sariaDarts'],
            ['ceobe', 'ceobeProjectiles149w'],
            ['schwarz', 'schwarzProjectiles149m'],
        ])
            for (const q of this[key] || []) {
                if (q.done || q.logosCleared195) continue;
                if (kind === 'injection' && teamID && q.team !== teamID && !out.units.some(u => u.id === q.owner))
                    continue;
                const p = owner(this, q),
                    max = q.max || 0,
                    travel = q.distance || 0,
                    ox = q.x - (q.dx || 0) * travel,
                    oz = q.z - (q.dz || 0) * travel;
                rows.push({
                    id: q.id,
                    owner: p?.id,
                    from: p?.id,
                    hero: p?.hero,
                    slot: q.slot ?? q.shot?.slot ?? null,
                    aiming: !!q.shot?.aiming,
                    last: !!q.shot?.last,
                    kind,
                    team: team(this, q),
                    x: q.x,
                    z: q.z,
                    ox,
                    oz,
                    tx: ox + (q.dx || 0) * max,
                    tz: oz + (q.dz || 0) * max,
                    progress: max > 0 ? Math.max(0, Math.min(1, travel / max)) : 0,
                    duration: q.speed > 0 ? max / q.speed : 0,
                    speedFactor: this.projectileFields195(q).speedFactor,
                    weapon: q.weapon,
                });
            }
        if (teamID && this.c.balanceP0) {
            // A shot at a friendly unit stays on the frame until it lands or is
            // cleared. A shot at a hidden enemy must not track it through fog.
            const ids = new Set(out.units.map(u => u.id)),
                allowed = new Map();
            for (const { flying195: q } of this.pending13)
                if (q) {
                    const live = this.structureShotStateP0(q);
                    if (live !== undefined) allowed.set(q.id, live && ids.has(q.owner) && ids.has(q.to));
                }
            out.flyingProjectiles195 = rows.filter(
                q => allowed.get(q.id) ?? (q.team === teamID || this.visible(teamID, q))
            );
        } else out.flyingProjectiles195 = rows.filter(q => !teamID || q.team === teamID || this.visible(teamID, q));
        return out;
    };
})(Match);
