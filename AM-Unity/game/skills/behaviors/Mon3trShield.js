function installM3Shield149w(Match) {
    const P = Match.prototype,
        O = {};
    for (const k of ['damage', 'shield23', 'end23', 'tick']) O[k] = P[k];
    const states = new WeakMap(),
        isM3 = p => p?.hero === 'mon3tr';
    function sync(p, s) {
        if (s.buff) s.buff.m3Shield149w = { remaining: Math.max(0, Math.round(s.remaining)), max: s.maximum };
    }
    function state(p) {
        let s = states.get(p);
        if (s) return s;
        s = {
            base: Math.max(0, Number(p.shield) || 0),
            remaining: 0,
            maximum: 0,
            buff: null,
            awarded: null,
            spending: 0,
            hide: 0,
        };
        states.set(p, s);
        Object.defineProperty(p, 'shield', {
            enumerable: true,
            configurable: true,
            get() {
                return s.base + (s.hide ? 0 : s.remaining);
            },
            set(value) {
                const n = Number.isFinite(value) ? Math.max(0, value) : 0;
                if (s.spending && !s.hide && n <= s.base + s.remaining) {
                    const spend = Math.max(0, s.base + s.remaining - n),
                        r = Math.min(s.remaining, spend);
                    s.remaining -= r;
                    s.base = Math.max(0, s.base - (spend - r));
                } else if (s.spending && !s.hide) s.base += n - s.base - s.remaining;
                else s.base = n;
                sync(p, s);
            },
        });
        return s;
    }
    P.grantM3Shield149w = function (p) {
        if (!isM3(p) || !p.alive || !p.buffs.mon3tr2) return 0;
        const s = state(p),
            b = p.buffs.mon3tr2;
        if (s.awarded === b) return 0;
        s.remaining = 0;
        s.buff = b;
        s.awarded = b;
        const ratio = this.c.heroes.mon3tr.skills[2].shieldRatio149w ?? 0.3;
        s.maximum = Math.max(0, Math.round(this.amount149k(p, 2, 'shield', p.maxHp * ratio)));
        s.remaining = s.maximum;
        sync(p, s);
        this.support23?.(p, p, s.remaining);
        this.emit({
            type: 'm3Shield149w',
            from: p.id,
            hero: 'mon3tr',
            active: true,
            remaining: s.remaining,
            max: s.maximum,
            x: p.x,
            z: p.z,
            team: p.team,
        });
        return s.remaining;
    };
    P.clearM3Shield149w = function (p, reason = 'end') {
        const s = states.get(p);
        if (!s?.buff) return;
        const b = s.buff;
        s.remaining = 0;
        sync(p, s);
        s.buff = null;
        this.emit({
            type: 'm3Shield149w',
            from: p.id,
            hero: 'mon3tr',
            active: false,
            remaining: 0,
            max: s.maximum,
            reason,
            x: p.x,
            z: p.z,
            team: p.team,
        });
    };
    P.damage = function (p, u, ...args) {
        const s = isM3(u) ? state(u) : null;
        if (s) s.spending++;
        let result;
        try {
            result = O.damage.call(this, p, u, ...args);
        } finally {
            if (s) s.spending--;
        }
        if (s && !u.alive) {
            s.base = 0;
            this.clearM3Shield149w(u, 'death');
        }
        return result;
    };
    P.shield23 = function (p, u, ...args) {
        const s = isM3(u) ? state(u) : null;
        if (s) s.hide++;
        try {
            return O.shield23.call(this, p, u, ...args);
        } finally {
            if (s) {
                s.hide--;
                sync(u, s);
            }
        }
    };
    P.end23 = function (p, i, ...args) {
        const result = O.end23.call(this, p, i, ...args);
        if (isM3(p) && i === 2) this.clearM3Shield149w(p, 'return');
        return result;
    };
    P.tick = function (dt = 0.05) {
        const result = O.tick.call(this, dt);
        for (const p of this.players)
            if (isM3(p)) {
                const s = states.get(p);
                if (s?.buff && (!p.alive || p.buffs.mon3tr2 !== s.buff))
                    this.clearM3Shield149w(p, p.alive ? 'expired' : 'death');
            }
        return result;
    };
}
