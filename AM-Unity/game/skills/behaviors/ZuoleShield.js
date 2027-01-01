function installZuoleE154(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of ['stats', 'attack', 'tick', 'damage']) O[k] = P[k];
    const is = p => p?.hero === 'zuole',
        active = p => is(p) && p.alive && p.buffs?.zuole1?.t > 0,
        D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);
    P.stats = function (p) {
        const r = O.stats.call(this, p);
        if (is(p)) {
            p.zuoleEActive154 = active(p);
            if (p.zuoleEActive154)
                p.ad *=
                    1 +
                    (this.c.heroes.zuole.mechanicsE154?.attackBonuses ?? [0.5, 0.54, 0.58, 0.62, 0.65])[
                        Math.max(0, p.skillLv[1] - 1)
                    ];
        }
        return r;
    };
    P.zuoleRefund154 = function (p, low) {
        const talent = SkillKit.talent(this, p);
        if (
            this.t >= (p.zuoleRefundAt ?? 0) &&
            p.skillCd[0] > 0 &&
            Math.random() < (low ? (talent.lowHealthRefundChance ?? 0.25) : (talent.refundChance ?? 0.15))
        ) {
            p.zuoleRefundAt = this.t + (talent.refundInterval ?? 0.5);
            p.skillCd[0] = Math.max(0, p.skillCd[0] - (talent.refundDuration ?? 1));
        }
    };
    P.startZuoleE154 = function (p) {
        const e = this.c.heroes.zuole.mechanicsE154,
            duration = e?.duration ?? 6;
        p.hp *= 1 - (e?.hpCost ?? 0.5);
        p.buffs.zuole1 = { t: duration, duration, slot: 1 };
        // shield23 owns the ordinary shield and applies the E shield setting exactly once.
        const ix = Math.max(0, Math.min(4, (p.skillLv?.[1] || 1) - 1));
        const ratio = this.c.heroes.zuole.mechanicsE154?.shieldRatios?.[ix] ?? [0.23, 0.26, 0.29, 0.32, 0.35][ix];
        this.shield23(p, p, p.maxHp * ratio, duration, 1);
        this.stats(p);
    };
    P.attack = function (p, u, ...args) {
        if (!active(p)) return O.attack.call(this, p, u, ...args);
        if (
            this.attackMovementBlocked153?.(p) ||
            p.cd > 0 ||
            p.stun > 0 ||
            !u?.alive ||
            u.team === p.team ||
            u.chess23 ||
            !this.visible(p.team, u) ||
            this.schwarzUntargetable149m?.(u) ||
            (!this.committedBasic188(p, u) && D(p, u) > p.range + 1)
        )
            return false;
        const q = p.buffs.zuole0,
            qHit = q ? ZUOLE_Q11.strike(p.hp, p.maxHp, SkillKit.slot(this, p, 0)) : null,
            slot = q ? 0 : 1,
            ad = p.ad,
            n = ad * (qHit?.mul ?? 1) + (p.buffs.red ? 18 : 0),
            at = { x: u.x, z: u.z };
        p.cd = p.atkCd;
        p.anim = 'attack';
        p.animUntil = this.t + 0.45;
        if (Math.abs(u.z - p.z) > 0.03) p.face = u.z >= p.z ? 1 : -1;
        this.startAttackMovement153?.(p, p.cd);
        let hits = 0;
        const land = v => {
            if (
                !p.alive ||
                !v?.alive ||
                v.team === p.team ||
                v.chess23 ||
                !this.visible(p.team, v) ||
                this.schwarzUntargetable149m?.(v)
            )
                return false;
            const hp = v.hp,
                shield = v.shield || 0,
                seq = this.eventSeq || 0,
                visual = p.visualSlot13,
                basic = p.basic23;
            p.visualSlot13 = slot;
            p.basic23 = true;
            try {
                this.damage(p, v, n, false, false, null, false, slot);
            } finally {
                p.visualSlot13 = visual;
                p.basic23 = basic;
            }
            const hit =
                v.hp < hp ||
                (v.shield || 0) < shield ||
                this.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === v.id && e.n > 0);
            if (hit) {
                hits++;
                if (p.buffs.red && v.alive) v.slow = Math.max(v.slow || 0, 1.5);
            }
            return hit;
        };
        this.with149k(p, slot, () => {
            if (!land(u)) return;
            this.zuoleRefund154(p, p.hp < p.maxHp * (SkillKit.talent(this, p).lowHealthRatio ?? 0.5));
            // Failed/immune candidates do not consume the three effective target slots.
            for (const v of this.enemies(p, this.c.heroes.zuole.mechanicsE154?.splashRadius ?? 4.5, at)
                .filter(v => v !== u)
                .sort((a, b) => D(a, at) - D(b, at))) {
                if (hits >= (this.c.heroes.zuole.mechanicsE154?.maxTargets ?? 3) || !p.alive) break;
                land(v);
            }
            if (q && p.buffs.zuole0 === q) delete p.buffs.zuole0;
            if (p.alive)
                this.heal(
                    p,
                    q
                        ? (p.maxHp - p.hp) * (SkillKit.slot(this, p, 0).missingHealthRatio ?? 0.08)
                        : ad * (SkillKit.talent(this, p).attackHealRatio ?? 0.12),
                    p,
                    'ability',
                    slot
                );
            if (
                p.alive &&
                p.items?.includes('relic_blood') &&
                !['tower', 'base'].includes(u.kind) &&
                this.t - (p.relicAt13 ?? -99) >= 0.8
            ) {
                p.relicAt13 = this.t;
                p.skillCd[0] = Math.max(0, p.skillCd[0] - 0.35);
                p.skillCd[1] = Math.max(0, p.skillCd[1] - 0.35);
            }
            if (q) this.fire23?.(p, u);
        });
        this.emit({
            type: 'attack',
            from: p.id,
            to: u.id,
            x: at.x,
            z: at.z,
            hero: p.hero,
            slot,
            hits: qHit?.hits || 1,
            targets154: hits,
            flight40: 0,
            empowered: true,
            attackDuration153: p.attackDuration153,
            attackMoveUntil153: p.attackMoveUntil153,
        });
        return true;
    };
    P.tick = function (...args) {
        const r = O.tick.apply(this, args);
        for (const p of this.players) if (is(p) && p.zuoleEActive154 !== active(p)) this.stats(p);
        return r;
    };
    P.damage = function (p, u, ...args) {
        const r = O.damage.call(this, p, u, ...args);
        if (is(u) && !u.alive && u.zuoleEActive154) this.stats(u);
        return r;
    };
}
