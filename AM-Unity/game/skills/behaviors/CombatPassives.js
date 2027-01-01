(function install38() {
    const P = Match.prototype,
        oldAI = P.ai,
        oldIntent = P.intent,
        oldMove = P.move;
    const assassins = ['ascln', 'mlynar', 'zuole'],
        supports = ['saria', 'mon3tr', 'swire2', 'silence2'];
    const prefs = {
        top: ['ulpian', 'hsguma', 'surtr', 'zuole', 'mlynar'],
        mid: ['amiya', 'logos', 'eyja', 'dionysus', 'wang', 'surtr'],
        bot: ['typhon', 'wisdel', 'exusiai'],
    };
    P.assignRoles38 = function () {
        if (this.teamSize149h === 1) {
            for (const p of this.players) {
                p.lane = this.map.lanes[0]?.id || 'mid';
                p.homeLane38 = p.lane;
                p.support38 = false;
                p.routeIndex = 1;
                p.path = null;
                if (p.bot) p.summons = ['flash', 'heal'];
            }
            return;
        }
        for (const team of ['A', 'E']) {
            const bots = this.players.filter(p => p.team === team && p.bot),
                free = bots.slice();
            const set = (p, lane) => {
                p.lane = lane;
                p.homeLane38 = lane;
                p.routeIndex = 1;
                p.path = null;
                free.splice(free.indexOf(p), 1);
            };
            // Reserve one bot per lane before assigning optional jungle/support jobs.
            const jungle = free.length >= 4 ? free.find(p => assassins.includes(p.hero)) : null;
            for (const lane of ['top', 'mid', 'bot']) {
                const candidates = free.filter(p => p !== jungle);
                if (!candidates.length) continue;
                candidates.sort((a, b) => {
                    const score = p => {
                        const n = prefs[lane].indexOf(p.hero);
                        return n < 0 ? (supports.includes(p.hero) ? 50 : 30) : n;
                    };
                    return score(a) - score(b);
                });
                set(candidates[0], lane);
            }
            if (jungle && free.includes(jungle)) set(jungle, 'jungle');
            for (const p of free.slice())
                set(p, supports.includes(p.hero) ? 'bot' : assassins.includes(p.hero) ? 'jungle' : 'bot');
            for (const p of bots) {
                p.support38 = supports.includes(p.hero);
                if (assassins.includes(p.hero) || p.lane === 'jungle') {
                    p.summons = ['flash', 'smite'];
                    this.purchase(p, 'jungleknife');
                } else p.summons = ['flash', 'heal'];
            }
        }
    };
    P.move = function (p, x, z, dt, speed) {
        // Navigation cannot supply an AI-only speed; all heroes use their authoritative stats.
        if (p.kind === 'hero') {
            speed = p.speed * (p.buffs?.haste?.t > 0 ? 1.4 : 1);
            if (p.hero === 'saria' && p.fist?.phase === 'brace') speed *= this.c.heroes.saria.skills[2].walk;
        }
        return oldMove.call(this, p, x, z, dt, speed);
    };
    P.ai = function (p, dt) {
        if (!p.homeLane38) this.assignRoles38();
        if (p.lane === 'jungle' && FOUNTAIN18.contains(this.map, p.team, p) && !JUNGLE6.tier(p.items))
            this.purchase(p, 'jungleknife');
        if (p.support38 && this.t > 35 && p.hp > p.maxHp * 0.55 && !p.retreat) {
            const home = p.homeLane38,
                lanes = this.map.lanes;
            const nearLane = (u, l) => l.points.slice(1).some((b, i) => lineDistance(u, l.points[i], b) < 20);
            const homeMap = lanes.find(l => l.id === home),
                covered = this.players.some(
                    q => q !== p && q.team === p.team && q.alive && homeMap && nearLane(q, homeMap)
                );
            const danger = this.enemies(p, 22).some(u => u.kind === 'hero');
            if (!covered || danger || this.t >= (p.roamUntil38 || 0)) {
                if (p.lane !== home) {
                    p.lane = home;
                    p.routeIndex = 1;
                    p.path = null;
                }
                p.roamUntil38 = 0;
            }
            if (covered && !danger && this.t >= (p.roamNext38 || 0)) {
                const allies = this.players.filter(
                    q => q !== p && q.team === p.team && q.alive && q.lane !== home && q.lane !== 'jungle'
                );
                allies.sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp);
                if (allies[0]) {
                    p.lane = allies[0].lane;
                    p.routeIndex = 1;
                    p.path = null;
                    p.roamUntil38 = this.t + 12;
                    p.roamNext38 = this.t + 30;
                }
            }
        }
        oldAI.call(this, p, dt);
        if (p.support38 && p.lane !== p.homeLane38 && !p.retreat) p.aiState = '游走支援 · ' + p.lane;
    };
    P.intent = function (id, c) {
        const p = this.players.find(p => p.id === id);
        if (c.type !== 'attack' || p?.hero !== 'mlynar') return oldIntent.call(this, id, c);
        if (!p || p.bot || this.result || !p.alive || !validPoint(c.p)) return false;
        p.target = null;
        p.attackUntil = 0;
        if (p.cd > 0 || p.stun > 0) return false;
        this.cancelRecall(p, '行动中断');
        const range = p.buffs.mlynar2 ? SkillKit.slot(this, p, 2).range : p.range;
        const target = this.enemies(p, range + 1).sort((a, b) => dist(a, c.p) - dist(b, c.p))[0];
        if (target) {
            this.attack(p, target);
            return true;
        }
        const d = dist(p, c.p) || 1,
            reach = Math.min(range, d),
            x = p.x + ((c.p.x - p.x) * reach) / d,
            z = p.z + ((c.p.z - p.z) * reach) / d;
        p.cd = p.buffs.mlynar2 ? Math.max(SkillKit.slot(this, p, 2).minAttackInterval, p.atkCd) : p.atkCd;
        p.anim = 'attack';
        p.face = z >= p.z ? 1 : -1;
        this.emit({ type: 'attack', from: p.id, hero: p.hero, slot: p.buffs.mlynar2 ? 2 : -1, x, z, whiff: true });
        this.sound36(p, p.buffs.mlynar2 ? 'm36Wave' : 'm36Basic');
        return true;
    };
})();
