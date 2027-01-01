(function installMiddle169(Match) {
    const P = Match.prototype,
        old = { stats: P.stats, tick: P.tick, damage: P.damage };
    const same = (mark, p, b) => !!mark && mark.source169 === p.id && mark.token169 === b.stealToken169;
    P.exuStealValid169 = function (p, u, b) {
        return (
            !!p &&
            !!u &&
            p.hero === 'exusiai' &&
            p.alive &&
            u.alive &&
            p.team !== u.team &&
            this.players.includes(p) &&
            this.players.includes(u) &&
            p.buffs?.exusiai1 === b &&
            b?.stealSrc === u.id &&
            b.t > 0 &&
            b.until169 > this.t + 1e-8 &&
            (p.connected !== false || b.botSource169) &&
            (u.connected !== false || b.botTarget169) &&
            Math.hypot(p.x - u.x, p.z - u.z) <= (SkillKit.slot(this, p, 1).breakDistance ?? 18)
        );
    };
    P.clearExuSteal169 = function (p, b) {
        const u = this.players.find(u => u.id === b?.stealSrc);
        if (u && same(u.exuSteal51, p, b)) delete u.exuSteal51;
        if (b) delete b.stealSrc;
    };
    P.applyExuSteal169 = function (p, u, b) {
        // A later cast owns its own marker; old contracts may only remove their own token.
        if (!this.exuStealValid169(p, u, b)) return;
        const sk = SkillKit.slot(this, p, 1);
        u.exuSteal51 = {
            asPct: sk.enemyAttackSpeedReduction ?? 0.2,
            adPct: sk.enemyAttackReduction ?? 0.1,
            source169: p.id,
            token169: b.stealToken169,
        };
        this.recordHeroImpact170(p, u, 'debuff');
        this.stats(u);
    };
    P.cleanExuSteals169 = function () {
        const dirty = new Set();
        for (const p of this.players) {
            const b = p.buffs?.exusiai1;
            if (!b?.stealSrc) continue;
            const u = this.players.find(u => u.id === b.stealSrc);
            if (this.exuStealValid169(p, u, b)) continue;
            if (u && same(u.exuSteal51, p, b)) {
                delete u.exuSteal51;
                dirty.add(u);
            }
            delete b.stealSrc;
            dirty.add(p);
        }
        for (const u of this.players) {
            const mark = u.exuSteal51;
            if (!mark) continue;
            const p = this.players.find(p => p.id === mark.source169),
                b = p?.buffs?.exusiai1;
            if (p && b && same(mark, p, b) && this.exuStealValid169(p, u, b)) continue;
            delete u.exuSteal51;
            dirty.add(u);
            if (p && b && same(mark, p, b)) {
                delete b.stealSrc;
                dirty.add(p);
            }
        }
        return dirty;
    };
    P.stats = function (p) {
        if (p?.exuSteal51) {
            const mark = p.exuSteal51,
                source = this.players.find(v => v.id === mark.source169),
                b = source?.buffs?.exusiai1;
            if (!source || !b || !same(mark, source, b) || !this.exuStealValid169(source, p, b)) delete p.exuSteal51;
        }
        return old.stats.apply(this, arguments);
    };
    P.tick = function () {
        for (const p of this.cleanExuSteals169()) this.stats(p);
        try {
            return old.tick.apply(this, arguments);
        } finally {
            for (const p of this.cleanExuSteals169()) this.stats(p);
        }
    };
    P.damage = function () {
        try {
            return old.damage.apply(this, arguments);
        } finally {
            for (const p of this.cleanExuSteals169()) this.stats(p);
        }
    };
})(Match);
