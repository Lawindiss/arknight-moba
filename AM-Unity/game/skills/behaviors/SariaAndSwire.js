(function installSariaSwire1511() {
    const P = Match.prototype,
        O = { snapshot: P.snapshot };
    P.sariaRecharge1511 = function (p) {
        const q = SkillKit.slot(this, p, 0),
            rank = Math.max(1, p.skillLv[0]) - 1;
        return (
            ((q.cooldowns?.[rank] ?? q.cd * (1 - (q.cooldownReductionPerRank ?? 0.05) * rank)) * 100) /
            (100 + Math.max(0, p.haste || 0))
        );
    };
    P.sariaCharges1511 = function (p) {
        const max = SkillKit.slot(this, p, 0).charges ?? 2,
            s = p.saria1511 || (p.saria1511 = { charges: max, nextHeal: -Infinity });
        if (p.skillLv[0] > 0 && s.charges < max && p.skillCd[0] <= 1e-8) {
            s.charges++;
            p.skillCd[0] = s.charges < max ? this.sariaRecharge1511(p) : 0;
        }
        return s;
    };
    P.sariaReduce1511 = function (p) {
        const t = SkillKit.talent(this, p),
            s =
                p.saria1511 ||
                (p.saria1511 = { charges: SkillKit.slot(this, p, 0).charges ?? 2, nextHeal: -Infinity });
        if (this.t + 1e-8 < s.nextHeal) return false;
        s.nextHeal = this.t + (t.refundInterval ?? 1);
        for (let i = 0; i < 3; i++) p.skillCd[i] = Math.max(0, p.skillCd[i] - (t.refundDuration ?? 0.4));
        return true;
    };
    P.snapshot = function (team) {
        const s = O.snapshot.call(this, team);
        for (const row of s.units) {
            const p = SnapshotIndex173.find(this, 'units', row.id);
            if (p?.hero === 'saria') {
                const max = SkillKit.slot(this, p, 0).charges ?? 2,
                    q = p.saria1511 || { charges: max };
                row.saria1511 = {
                    charges: p.skillLv[0] > 0 ? q.charges : 0,
                    max,
                    fist: this.calciumState(p),
                    shotLock: Math.max(0, (q.readyAt || 0) - this.t),
                    recharge: p.skillLv[0] > 0 && q.charges < max ? Math.max(0, p.skillCd[0]) : 0,
                    total: this.sariaRecharge1511(p),
                    rRemaining: Math.max(0, p.buffs.saria2?.t || 0),
                };
            }
        }
        return s;
    };
})();
