(function installShieldFang1511() {
    const P = Match.prototype,
        O = { shield: P.shield23, tick: P.tick, damage: P.damage, snapshot: P.snapshot };
    const active = (m, u) => (u?.alive && u.shieldFang1511?.until > m.t + 1e-8 ? u.shieldFang1511 : null);
    P.shieldAmountFang1511 = function (u, n) {
        const mark = active(this, u);
        return Math.max(0, n) * (1 - (mark?.rate || 0));
    };
    P.applyShieldFang1511 = function (source, u) {
        const p = source?.kind === 'hero' ? source : this.players.find(v => v.id === source?.owner);
        if (!p || !u?.alive || u.kind !== 'hero' || u.team === p.team || !p.items?.includes('shieldfang1511')) return;
        const current = active(this, u),
            prior = current?.rate || 0,
            rate = this.baseRange149k(p) <= 9 ? 0.5 : 0.35,
            strongest = Math.max(rate, prior);
        const before = Math.max(0, u.shield || 0);
        if (strongest > prior && before > 0) {
            const factor = (1 - strongest) / (1 - prior);
            if (this.c.balanceP0) this.spendShieldP0(u, 0, factor);
            else u.shield = before * factor;
        }
        u.shieldFang1511 = { until: this.t + 3, rate: strongest, source: p.id };
        u.buffs = u.buffs || {};
        u.buffs.shieldFang1511 = { t: 3, duration: 3, name: '蚀盾', rate: strongest };
        if (strongest > prior)
            this.emit({
                type: 'shieldFang1511',
                from: p.id,
                to: u.id,
                hero: p.hero,
                x: u.x,
                z: u.z,
                rate: strongest,
                removed: Math.round(before - (u.shield || 0)),
            });
    };
    P.shield23 = function (p, u, n, ...rest) {
        return O.shield.call(this, p, u, this.shieldAmountFang1511(u, n), ...rest);
    };
    P.damage = function (p, u, ...rest) {
        const r = O.damage.call(this, p, u, ...rest);
        if (u && !u.alive) {
            delete u.shieldFang1511;
            if (u.buffs) delete u.buffs.shieldFang1511;
        }
        return r;
    };
    P.tick = function (...a) {
        const r = O.tick.apply(this, a);
        for (const p of this.players) {
            if (p.shieldFang1511 && !active(this, p)) {
                delete p.shieldFang1511;
                if (p.buffs) delete p.buffs.shieldFang1511;
            }
        }
        return r;
    };
    P.snapshot = function (...a) {
        const out = O.snapshot.apply(this, a);
        for (const row of [...out.units, ...out.roster]) {
            const p = SnapshotIndex173.find(this, 'players', row.id),
                mark = active(this, p);
            if (mark) row.shieldFang1511 = { rate: mark.rate, remaining: Math.max(0, mark.until - this.t) };
        }
        return out;
    };
})();
