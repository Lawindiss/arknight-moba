// The same source is assembled into the LAN host and Unity's isolated JS VM.
// Only immutable definitions are shared. All state belongs to a match or cast.
const SkillKit = (() => {
    function hero(match, actor) {
        return match.c.heroes[typeof actor === 'string' ? actor : actor.hero];
    }
    function slot(match, actor, index) {
        const h = hero(match, actor);
        return index === 3 ? h.extraSkill202 ?? h.extraSkills?.[0] : h.skills[index];
    }
    function talent(match, actor, index = 0) {
        return hero(match, actor).talents[index];
    }
    function rank(value, level) {
        return Array.isArray(value) ? value[Math.max(1, level || 1) - 1] : value;
    }
    function cooldown(seconds, haste) {
        return seconds * 100 / (100 + Math.max(0, haste || 0));
    }
    function recharge(skill, level, haste) {
        const seconds = skill.cooldowns
            ? rank(skill.cooldowns,level)
            : skill.cd * (1 - (skill.cooldownReductionPerRank ?? 0) * (Math.max(1,level)-1));
        return cooldown(seconds,haste);
    }
    function flight(rule,distance) {
        if(!rule)return 0;
        return Math.max(rule.minFlightTime, distance/rule.projectileSpeed);
    }
    function linear(base, step, level) {
        return base + step * (Math.max(1, level) - 1);
    }
    // Snapshot timing when the cast starts. Recipients can still change each tick.
    function sequence({tickCount, windup = 0, interval, duration}, startTime = 0) {
        if (!Number.isSafeInteger(tickCount) || tickCount < 1 || !Number.isFinite(startTime) ||
            !Number.isFinite(windup) || windup < 0 || !Number.isFinite(interval) ||
            interval < 0 || (tickCount > 1 && !interval)) throw new RangeError('Invalid skill sequence');
        if (duration != null && (!Number.isFinite(duration) ||
            windup + (tickCount - 1) * interval > duration + 1e-8))
            throw new RangeError('Last strike outside skill duration');
        return Object.freeze({tickCount, firstAt:startTime + windup, interval});
    }
    function at(seq, index) {
        return seq.firstAt + index * seq.interval;
    }
    function due(seq, index, now, tolerance = 0) {
        return index >= 0 && index < seq.tickCount && now >= at(seq,index) - tolerance;
    }
    function final(seq, index) {
        return index === seq.tickCount - 1;
    }
    function split(total, seq, index, finalWeight) {
        if (!(Number.isFinite(finalWeight) && finalWeight > 0)) throw new RangeError('Invalid final weight');
        return total / (seq.tickCount - 1 + finalWeight) * (final(seq,index) ? finalWeight : 1);
    }
    function amount(effect, level, attack = 0, power = 0) {
        return rank(effect.baseDamage ?? 0, level) + attack * rank(effect.attackDamageRatio ?? 0, level) +
            power * rank(effect.abilityPowerRatio ?? 0, level);
    }
    function damage(match, actor, target, effect, level, attack, power, index) {
        const n = amount(effect,level,attack,power);
        return match.damage(actor,target,n,effect.damageType === 'arts',effect.damageType === 'true',index);
    }
    // Spawn complete groups only. A blocked outer ring must not spend a charge.
    function placement(origin, pattern, spacing, budget, limit, inside) {
        const project = (offsets,scale) => offsets.map(([x,z]) => ({
            x:origin.x + scale*x, z:origin.z + scale*z
        }));
        const points = project(pattern.initial,spacing);
        if (points.length > limit || !points.every(inside)) return null;
        let groups = 0;
        for (let i=1;i<=budget;i++) {
            const next = project(pattern.group,i*spacing);
            if (points.length+next.length>limit || !next.every(inside)) break;
            points.push(...next);
            groups++;
        }
        return {points,groups};
    }
    // Continuous effects use identity, not instance order. Never read translated labels here.
    function find(catalogue, ownerId, id) {
        const h = catalogue.heroes[ownerId];
        if (!h) return;
        for (const list of [h.skills, h.talents, h.extraSkills, [h.extraSkill202],
            ...Object.values(h.forms1512 || {}).map(form => form.skills)]) {
            for (const entry of list || []) {
                if (entry && (entry.skillId === id || entry.talentId === id)) return entry;
            }
        }
    }
    return Object.freeze({hero,slot,talent,rank,cooldown,recharge,flight,linear,sequence,at,due,final,split,amount,damage,placement,find});
})();
