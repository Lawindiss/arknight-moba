(function installNearlAutoEquip171(Match) {
    'use strict';
    const P = Match.prototype,
        O = { tick: P.tick, intent: P.intent, snapshot: P.snapshot },
        scan = new WeakMap();
    const D = (a, b) => Math.hypot(a.x - b.x, a.z - b.z),
        numeric = ['stun', 'root23', 'slow', 'silence23', 'disarm23', 'fear23', 'taunt23', 'suppress23'],
        objects = ['air149y', 'charm23', 'knockback149y', 'push149y', 'displacement149y'];
    function liveObject(m, value) {
        if (!value || typeof value !== 'object') return false;
        if (Number.isFinite(value.until)) return value.until > m.t + 1e-8;
        return Number.isFinite(value.t) && value.t > 1e-8;
    }
    P.nearlCleanse167 = function (p) {
        let removed = false;
        for (const key of numeric) {
            if (Number.isFinite(p[key]) && p[key] > 1e-8) removed = true;
            if (p[key] !== undefined) p[key] = 0;
        }
        // Expired control records may survive until the following simulation tick.
        // A present record alone, or an old duration beside an expired deadline,
        // is not an active control and must not add the E cooldown penalty.
        for (const key of objects)
            if (p[key]) {
                if (liveObject(this, p[key])) removed = true;
                p[key] = null;
            }
        delete p.slowPct23;
        return removed;
    };
    P.nearlReduction167 = function (u) {
        if (
            !u?.alive ||
            ['tower', 'base'].includes(u.kind) ||
            u.nearlSun167 ||
            u.chess23 ||
            !['hero', 'minion', 'summon', 'sentry', 'construct'].includes(u.kind)
        )
            return 0;
        return this.units.some(
            v =>
                v.alive &&
                v.nearlSun167 &&
                v.team === u.team &&
                v.expires167 > this.t &&
                D(v, u) <= (this.c.heroes.nearl2?.mechanics167?.e?.radius ?? 9.2)
        )
            ? (this.c.heroes.nearl2?.mechanics167?.e?.reduction ?? 0.1)
            : 0;
    };
    function plan(m, p) {
        const custom = p.customBuildHero171 === p.hero && Array.isArray(p.customBuild171) ? p.customBuild171 : null;
        const h = m.c.heroes[p.hero],
            v =
                custom ||
                h?.recommendedBuild149m ||
                h?.recommendedBuild ||
                m.c.recommendedBuilds171?.[p.hero] ||
                (p.hero === 'theresis' &&
                !p.bot &&
                m.c.theresisTrial?.enabled !== true &&
                m.c.dukeTrial234?.enabled !== true
                    ? ['arena_3111', 'arena_3078', 'arena_3053', 'arena_6333', 'arena_3065', 'arena_3026']
                    : null);
        return (Array.isArray(v) ? v : v?.items || []).filter(
            id => typeof id === 'string' && m.c.items.some(i => i.id === id)
        );
    }
    function includesPart(byId, id, part, path = new Set()) {
        if (id === part) return true;
        if (path.has(id)) return false;
        const next = new Set(path);
        next.add(id);
        return (byId.get(id)?.recipe || []).some(child => includesPart(byId, child, part, next));
    }
    function fulfilled(byId, id, owned) {
        if (owned.includes(id)) return true;
        const evolved = { arena_3003: 'arena_3040', arena_3004: 'arena_3042', arena_3119: 'arena_3121' };
        if (evolved[id] && owned.includes(evolved[id])) return true;
        if (
            byId.get(id)?.group === 'boots' &&
            owned.some(k => byId.get(k)?.group === 'boots' && !['boots', 'arena_1001'].includes(k))
        )
            return true;
        return owned.some(k => includesPart(byId, k, id));
    }
    // A one-off default for a role, outside the saved six-item recipe.
    // Hero identity alone is never evidence of a human support selection.
    P.starterP0 = function (p) {
        if (
            !this.c.balanceP0 ||
            (!p.bot && !p.autoEquip171) ||
            p.court234?.body ||
            p.items?.length ||
            this.purchasesP0?.has(p.id) ||
            (p.customBuildHero171 === p.hero && Array.isArray(p.customBuild171))
        )
            return null;
        if (p.summons?.includes('smite')) return 'arena_1103';
        if (this.c.draftRoles163?.[p.id] === 'support' || (p.bot && p.draftRole163 === 'support')) return 'arena_3865';
        return null;
    };
    P.autoEquipNext171 = function (p) {
        const items = this.c.items,
            byId = new Map(items.map(i => [i.id, i])),
            owned = p.items || [],
            targets = plan(this, p);
        const custom = p.customBuildHero171 === p.hero && Array.isArray(p.customBuild171);
        let target = this.starterP0(p);
        for (let i = 0; !target && i < targets.length; i++) {
            const id = targets[i],
                item = byId.get(id);
            if (this.c.balanceP0 && item?.effects160?.support) {
                // The task ring is earned, never bought. Keep the eye in its slot while
                // shopping for later items. One ring can claim one planned reward, even
                // if the plan also contains 3877 (spellblade). Selling it cannot reset the quest.
                if (item.quest160 && owned.includes('arena_3867')) target = id;
                else if (!(p.shop160?.quest >= 1000) && !owned.some(k => byId.get(k)?.effects160?.support))
                    target = 'arena_3865';
                continue;
            }
            if (
                custom
                    ? module.exports.CustomBuild171.ownedCount(byId, id, owned) <
                      targets.slice(0, i + 1).filter(x => x === id).length
                    : !fulfilled(byId, id, owned)
            )
                target = id;
        }
        if (!target) return { done: true };
        // UC06 prices every product and consumed component separately. Use
        // quote159g's exact multiset, without mutating the catalog or applying
        // the modifier again when the authoritative purchase debits the player.
        const factor = this.hexShopMultiplier206(p);
        const quote = id => {
                const q = SYSTEMS.quote(items, owned, id);
                if (!q || factor === 1) return q;
                let due = Math.ceil(q.item.cost * factor);
                for (const part of q.used) due -= Math.ceil(byId.get(part).cost * factor);
                q.cost = Math.max(0, due);
                return q;
            },
            legal = q => q && !q.conflict && !q.full && (!q.item.needsSmite || (p.summons || []).includes('smite'));
        const full = quote(target);
        if (!full || full.conflict || (full.item.needsSmite && !(p.summons || []).includes('smite')))
            return { blocked: true, target };
        if (legal(full) && p.gold + 1e-8 >= full.cost) return { id: target, target, cost: full.cost };
        // Reserve one owned occurrence for one recipe occurrence. Repeated recipe
        // components and deep components share this pool, so a single sword is never
        // mistaken for two swords and an already owned middle component is skipped.
        const available = owned.slice(),
            candidates = [];
        function walk(id, path) {
            if (path.has(id)) return;
            const next = new Set(path);
            next.add(id);
            for (const child of byId.get(id)?.recipe || []) {
                const ix = available.indexOf(child);
                if (ix >= 0) {
                    available.splice(ix, 1);
                    continue;
                }
                candidates.push(child);
                walk(child, next);
            }
        }
        walk(target, new Set());
        let saving = legal(full) ? { id: target, cost: full.cost } : null;
        for (const id of candidates) {
            const q = quote(id);
            if (!legal(q)) continue;
            if (p.gold + 1e-8 >= q.cost) return { id, target, cost: q.cost };
            if (!saving || q.cost < saving.cost) saving = { id, cost: q.cost };
        }
        return { blocked: !saving, saving: !!saving, target, next: saving?.id, cost: saving?.cost };
    };
    function signature(m, p) {
        return JSON.stringify([Math.floor(p.gold), p.items, p.summons, plan(m, p), m.hexShopMultiplier206(p)]);
    }
    P.autoEquipUpdate171 = function () {
        if (this.result) return;
        for (const p of this.players) {
            if (p.bot) {
                if (p.autoEquip171) scan.delete(p);
                continue;
            }
            let s = scan.get(p);
            if (!s) {
                s = { inside: false, next: 0, signature: null };
                scan.set(p, s);
            }
            const inside = !!p.alive && FOUNTAIN18.contains(this.map, p.team, p);
            if (!p.autoEquip171 || !inside) {
                s.inside = false;
                s.signature = null;
                s.next = 0;
                s.bought = s.offer = undefined;
                continue;
            }
            const entered = !s.inside;
            s.inside = true;
            if (!entered && this.t + 1e-8 < s.next) continue;
            s.next = this.t + 0.75;
            const current = signature(this, p);
            if (!entered && s.signature === current) continue;
            // All purchases run synchronously through the existing authoritative intent.
            // No timers or pending purchase queue can outlive leaving the fountain.
            const bought = [];
            for (let count = 0; count < 32; count++) {
                if (!p.autoEquip171 || !p.alive || !FOUNTAIN18.contains(this.map, p.team, p) || this.result) break;
                const next = (s.offer = this.autoEquipNext171(p));
                if (!next.id) break;
                const before = p.items.join('|'),
                    gold = p.gold;
                const ok = this.intent(p.id, { type: 'buy', id: next.id, autoEquip171: true });
                if (ok === false || (p.items.join('|') === before && p.gold === gold)) {
                    s.offer = { blocked: true, target: next.target };
                    break;
                }
                bought.push(next.id);
            }
            if (bought.length) {
                s.bought = bought;
                s.at = this.t;
            }
            s.signature = signature(this, p);
        }
    };
    P.intent = function (id, c, ...args) {
        if (c?.type === 'autoEquip171') {
            const p = this.players.find(u => u.id === id);
            if (!p || p.bot || this.result || typeof c.enabled !== 'boolean') return false;
            p.autoEquip171 = c.enabled;
            scan.delete(p);
            return true;
        }
        if (c?.type === 'buy' && c.autoEquip171) {
            const p = this.players.find(u => u.id === id);
            if (!p?.alive || !p.autoEquip171 || !FOUNTAIN18.contains(this.map, p.team, p)) return false;
        }
        return O.intent.call(this, id, c, ...args);
    };
    P.tick = function (dt = 0.05) {
        // Some bot AIs buy boots before the usual shop hook. Reserve their starter
        // on the first step only. Later human disconnects do not grant permission.
        if (this.c.balanceP0 && !this.botsOpenedP0 && dt > 0 && !this.result) {
            this.botsOpenedP0 = true;
            for (const p of this.players)
                if (p.bot) {
                    const id = this.starterP0(p);
                    if (id) this.purchase(p, id);
                }
        }
        const out = O.tick.call(this, dt);
        if (dt > 0) this.autoEquipUpdate171();
        return out;
    };
    P.snapshot = function (team) {
        const out = O.snapshot.call(this, team),
            byId = SnapshotIndex173.map(this, 'players');
        for (const row of [...out.units, ...out.roster]) {
            const p = byId.get(row.id);
            if (!p) continue;
            row.autoEquip171 = !!p.autoEquip171;
        }
        // Publish the shop's last authoritative quote only to its own team.
        for (const row of out.units) {
            if (!row.autoEquip171 || row.team !== team) continue;
            const p = byId.get(row.id),
                s = scan.get(p);
            if (!s?.inside || p.bot) continue;
            const offer = s.offer;
            row.autoShop = {
                inside: true,
                blocked: offer?.blocked,
                done: offer?.done,
                next: offer?.next,
                cost: offer?.cost,
                bought: this.t - s.at < 3 ? s.bought?.slice() : undefined,
                at: s.at,
            };
        }
        return out;
    };
    module.exports.AutoEquip171 = Object.freeze({
        interval: 0.75,
        preferenceIntent: 'autoEquip171',
        liveObject,
        fulfilled,
        plan,
    });
})(Match);
