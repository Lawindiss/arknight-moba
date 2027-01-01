function installEyja149f(Match) {
    const P = Match.prototype,
        old = { skill: P.skill, tick: P.tick, snapshot: P.snapshot };
    const valid = (m, s) => {
        const p = m.players.find(p => p.id === s.owner);
        return p?.alive &&
            !p.timeEnd159F?.until &&
            m.t < s.expires149f &&
            (s.eyjaSlot159F === 1 || p.buffs.eyja0?.t > 0)
            ? p
            : null;
    };
    P.clearEyja149f = function (p, slot) {
        for (const s of this.units)
            if (s.eyjaSummon149f && s.owner === p.id && (slot === undefined || (s.eyjaSlot159F || 0) === slot)) {
                s.alive = false;
                s.hp = 0;
                s.respawn = 0;
            }
    };
    P.skill = function (p, i, point) {
        const before = p.buffs?.eyja0,
            seq = this.eventSeq,
            r = old.skill.call(this, p, i, point);
        if (p.hero === 'eyja') {
            const activated =
                i === 0
                    ? p.buffs.eyja0 !== before && p.buffs.eyja0?.t > 0
                    : i === 1 &&
                      r &&
                      this.events.some(e => e.id > seq && e.type === 'skill' && e.from === p.id && e.slot === 1);
            if (activated) {
                const pet = SkillKit.slot(this, p, 1).companion159F ?? {},
                    offset = pet.offset ?? 4,
                    impact =
                        i === 1
                            ? this.events.find(
                                  e => e.id > seq && e.type === 'skill' && e.from === p.id && e.slot === 1
                              )
                            : { x: p.x + offset, z: p.z - offset },
                    q = this.nav.resolve(impact.x, impact.z),
                    duration = i === 0 ? p.buffs.eyja0.t : (pet.duration ?? 7);
                this.clearEyja149f(p, i);
                this.add({
                    id: 'eyjaCompanion' + ++this.seq,
                    kind: 'summon',
                    role: 'costStar',
                    name: '艾雅法拉的星术师',
                    team: p.team,
                    owner: p.id,
                    eyjaSummon149f: true,
                    eyjaSlot159F: i,
                    noBounty149f: true,
                    x: q.x,
                    z: q.z,
                    maxHp: Math.round(
                        (pet.baseHealth ?? 300) +
                            (this.hexNativeAttribute208?.(p, 'maxHp') ?? p.maxHp) * (pet.ownerHealthRatio ?? 0.2)
                    ),
                    ad: Math.round((pet.baseAttack ?? 30) + this.artsPower160(p) * (pet.powerRatio ?? 0.35)),
                    armor: pet.armor ?? 20,
                    mr: pet.magicResist ?? 20,
                    range: p.range + (pet.attackRangeBonus ?? 6),
                    speed: (this.hexNativeAttribute208?.(p, 'speed') ?? p.speed) * (pet.moveMultiplier ?? 1.1),
                    atkCd: pet.attackInterval ?? 1.4,
                    cd: pet.firstAttackDelay ?? 0.3,
                    buffs: {},
                    expires149f: this.t + duration,
                });
            }
            if (!p.buffs.eyja0) this.clearEyja149f(p, 0);
        }
        return r;
    };
    P.tick = function (dt = 0.05) {
        for (const s of this.units)
            if (s.eyjaSummon149f && (!valid(this, s) || s.expires149f <= this.t + dt)) s.alive = false;
        const r = old.tick.call(this, dt);
        for (const s of this.units.filter(s => s.eyjaSummon149f && s.alive)) {
            const p = valid(this, s);
            if (!p) {
                s.alive = false;
                continue;
            }
            const pet = SkillKit.slot(this, p, 1).companion159F ?? {},
                offset = pet.offset ?? 4;
            s.speed = p.speed * (pet.moveMultiplier ?? 1.1);
            s.target = null;
            if (dist(s, p) > (pet.leashRange ?? 24)) {
                const q = this.nav.resolve(p.x + offset, p.z - offset);
                s.x = q.x;
                s.z = q.z;
                s.path = null;
            }
            if (s.stun > 0) continue;
            const center = s.eyjaSlot159F === 1 ? s : p,
                targets = this.enemies(p, p.range, center).filter(u =>
                    ['hero', 'minion', 'camp', 'crab'].includes(u.kind)
                );
            targets.sort((a, b) =>
                a.id === p.target ? -1 : b.id === p.target ? 1 : dist(a, center) - dist(b, center)
            );
            const u = targets[0],
                follow = this.nav.resolve(p.x + offset, p.z - offset);
            if ((s.eyjaSlot159F !== 1 || !u) && dist(s, follow) > (pet.followDistance ?? 1.5))
                this.navigate(s, follow, dt);
            if (!u || s.cd > 0) continue;
            s.target = u.id;
            s.cd = s.atkCd;
            s.anim = 'attack';
            s.animUntil = this.t + 0.45;
            s.face = u.z >= s.z ? 1 : -1;
            const flight = Math.max(
                pet.minimumFlight ?? 0.22,
                Math.min(pet.maximumFlight ?? 0.48, dist(s, u) / (pet.projectileSpeed ?? 36))
            );
            this.emit({ type: 'attack', from: s.id, to: u.id, x: u.x, z: u.z, flight40: flight });
            this.pending13.push({
                at: this.t + flight,
                flying195: this.projectileMeta195(s, u, flight),
                run: () => {
                    if (
                        s.alive &&
                        valid(this, s) &&
                        u.alive &&
                        u.team !== p.team &&
                        !this.schwarzUntargetable149m?.(u)
                    )
                        this.damage(p, u, s.ad, true, false, s.eyjaSlot159F || 0);
                },
            });
        }
        this.units = this.units.filter(s => !s.eyjaSummon149f || s.alive);
        return r;
    };
    P.snapshot = function (team) {
        const snap = old.snapshot.call(this, team),
            byId = SnapshotIndex173.map(this, 'units');
        for (const row of snap.units) {
            const s = byId.get(row.id);
            if (s?.eyjaSummon149f)
                for (const k of ['owner', 'eyjaSummon149f', 'eyjaSlot159F', 'noBounty149f', 'expires149f'])
                    row[k] = s[k];
        }
        return snap;
    };
}
