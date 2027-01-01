function installFivePassives154(Match) {
    const P = Match.prototype,
        old = {
            attack: P.attack,
            damage: P.damage,
            fire: P.fire23,
            shot: P.shotSchwarz149m,
            blackHit: P.hitSchwarz149m,
        };
    // Retain the ammunition state at launch, including the last round removed before impact.
    P.attack = function (p, u, ...args) {
        const ammo = [
            'ulpian1',
            'wisdel0',
            'wisdel2',
            'typhon2',
            'zuole0',
            'exusiai0',
            'exusiai2',
            'ceobe1',
            'schwarz2',
        ].some(k => (p?.buffs?.[k]?.charges || 0) > 0);
        const before = new Set(this.pending13 || []),
            saved = this.ammoImpact154;
        this.ammoImpact154 = ammo ? p?.id : null;
        let r;
        try {
            r = old.attack.call(this, p, u, ...args);
        } finally {
            this.ammoImpact154 = saved;
        }
        for (const task of this.pending13 || [])
            if (!before.has(task) && typeof task.run === 'function') {
                const run = task.run;
                task.run = (...a) => {
                    const prior = this.ammoImpact154;
                    this.ammoImpact154 = ammo ? p?.id : null;
                    try {
                        return run(...a);
                    } finally {
                        this.ammoImpact154 = prior;
                    }
                };
            }
        return r;
    };
    // Schwarz Q has its own projectile list. Stamp the consumed R round onto that shot.
    P.shotSchwarz149m = function (p, ...a) {
        const paid = (p.buffs?.schwarz2?.charges || 0) > 0,
            r = old.shot.call(this, p, ...a);
        r.ammoSpent154 = paid && r.aiming;
        return r;
    };
    P.hitSchwarz149m = function (p, u, shot, ...a) {
        const prior = this.ammoImpact154;
        this.ammoImpact154 = shot.ammoSpent154 ? p.id : null;
        try {
            return old.blackHit.call(this, p, u, shot, ...a);
        } finally {
            this.ammoImpact154 = prior;
        }
    };
    P.fire23 = function (p, u) {
        if (this.fireConfirmed154?.p !== p || this.fireConfirmed154?.u !== u) return;
        return old.fire.call(this, p, u);
    };
    P.damage = function (p, u, ...a) {
        const wasAlive = !!u?.alive,
            hp = u?.hp,
            shield = u?.shield || 0,
            seq = this.eventSeq || 0,
            slot = a[3] ?? null,
            cast = p?.duo149y?.cast,
            ammo =
                this.ammoImpact154 === p?.id ||
                (p?.hero === 'bagpipe' && cast?.type === 'dash' && cast.empowered && cast.slot === slot),
            r = old.damage.call(this, p, u, ...a);
        const landed =
            wasAlive &&
            p &&
            u &&
            p.team !== u.team &&
            (u.hp < hp ||
                (u.shield || 0) < shield ||
                this.events.some(e => e.id > seq && e.type === 'hit' && e.from === p.id && e.to === u.id && e.n > 0));
        if (landed && p.kind === 'hero' && u.kind === 'hero' && (p.hero === 'mlynar' || u.hero === 'mlynar')) {
            this.state23(p).combat = this.t;
            this.state23(u).combat = this.t;
        }
        if (landed && ammo && u.kind === 'hero' && !a[4] && (slot === null || slot < 3)) {
            const prior = this.fireConfirmed154;
            this.fireConfirmed154 = { p, u };
            try {
                this.fire23(p, u);
            } finally {
                this.fireConfirmed154 = prior;
            }
        }
        return r;
    };
}
