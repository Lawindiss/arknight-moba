'use strict';
// Authoring format -> compact existing engine fields. Both the server and Unity
// use these projections. The editor need never infer a meaning from a legacy key.
const assert = require('node:assert/strict');
const own = (o, k) => Object.prototype.hasOwnProperty.call(o, k);
const timing = new Set([
    'cooldown',
    'cooldowns',
    'cooldownReductionPerRank',
    'windup',
    'duration',
    'interval',
    'recharge',
    'shotGap',
    'castInterval',
    'chargeTime',
    'channel',
    'recastTime',
    'recastWindow',
    'recastGap',
    'recovery',
    'internalCooldown',
]);
const targeting = new Set([
    'castRange',
    'minRange',
    'width',
    'radius',
    'shape',
    'self',
    'angleDegrees',
    'angleRadians',
    'speed',
    'aoe',
    'attackRange',
    'impactRadius',
    'maxTargets',
    'rangeBonus149q',
    'hitTolerance',
    'dash',
]);
const cost = new Set([
    'manaCost',
    'manaRanks',
    'blood',
    'forceBlood',
    'manaRefund',
    'charges',
    'maxCharges',
    'ammo',
    'healthCostRatio',
    'healthCostPerTick',
    'maxCharges195',
]);
const display = new Set([
    'anim',
    'animation',
    'color',
    'animEnd',
    'animScale',
    'displayName195',
    'nativeAnimation195',
]);
const damage = new Set([
    'baseDamage',
    'attackDamageRatio',
    'abilityPowerRatio',
    'bonusAttackDamageRatio',
    'targetMissingHealthRatio',
    'sourceMissingHealthRatio',
    'attackRatio',
    'attackGrowth',
    'ratioGrowth',
    'physical',
    'magic',
    'physicalAd',
    'magicAd',
    'base',
    'ad',
    'ap',
    'damageType',
    'damagePerRank',
]);
const control = new Set(['slowRatio', 'slowDuration', 'stunDuration', 'rootDuration', 'airDuration', 'blindDuration']);
const sustain = new Set([
    'baseHeal',
    'baseShield',
    'healAdRatio',
    'shieldAdRatio',
    'shieldHpRatio',
    'healMaxHealthRatio',
    'healPerSecondRatio',
    'damageReduction',
    'healing',
    'shield',
    'heal',
    'healPerLevel',
    'healMultiplier',
]);
const stacks = new Set([
    'maxStacks',
    'initialStacks',
    'damageRatioPerStack',
    'attackPerStack',
    'maxHits',
    'triggerHits',
    'decayDelay',
    'decayInterval',
    'decayPerSecond',
    'stackDuration',
    'threshold',
    'attackCount',
    'tickCount',
]);
const modifiers = new Set([
    'attackSpeedRatio',
    'attackSpeedGrowth',
    'attackSpeedCap',
    'attackSpeedMultiplier',
    'attackIntervalMultiplier',
    'minAttackInterval',
    'moveSpeedMultiplier',
    'moveSpeedFlat',
    'speedMultiplier',
    'damageTakenMultiplier',
    'dodgeChance',
    'attackBonus',
    'armorBonus',
    'criticalMultiplier',
    'moveDuration',
    'hasteDuration',
    'cooldownReduction',
    'allyAttackSpeedRatio',
    'enemyAttackSpeedReduction',
    'enemyAttackReduction',
]);
const summon = new Set(['summonCap', 'summonHealthRatio', 'summonDuration', 'summonCount', 'summonRange']);
const movement = new Set([
    'dashDistance',
    'dashSpeed',
    'behindDistance',
    'stopDistance',
    'returnSpeed',
    'returnWindow',
]);
const projectile = new Set([
    'projectileSpeed',
    'projectileRadius',
    'minFlightTime',
    'flightTime',
    'hitPadding',
    'collisionRadius',
]);
const ai = new Set(['aiMinRange', 'aiPursuitMargin', 'aiFinishWindow']);
const extraFields = {
    damage: [
        'finalWeight',
        'onHitRatio',
        'damageMultiplier',
        'basicMultiplier',
        'damageGrowth',
        'damageRatio',
        'nonHeroMultiplier',
        'pulseAdRatio',
        'coneAdRatio',
        'pathAdRatio',
        'repeatDamageMultiplier',
        'splashAdRatio',
        'outerAdRatio',
        'coneAdGrowth',
        'outerAdGrowth',
        'damageAdRatio',
        'damageApRatio',
        'slashAdRatio',
        'jumpBonusAdRatio',
    ],
    control: ['knockbackDistance', 'wallStun', 'airborneDuration', 'slowPerRank', 'shiverDuration', 'frostDuration'],
    cost: ['energyCost', 'initialCharges', 'teamCostCap', 'teamCostPerHit', 'ammoCap', 'neuroGain'],
    targeting: [
        'auraRadius',
        'splashRadius',
        'returnRadius',
        'empoweredRange',
        'rangeBonus',
        'maxHealTargets',
        'visionRadius',
    ],
    timing: [
        'minCooldown',
        'triggerInterval',
        'markDuration',
        'revealDuration',
        'castLock',
        'minDuration',
        'tickInterval',
        'outOfCombatDelay',
        'reloadInterval',
        'rechargeInterval',
        'refundInterval',
        'refundDuration',
        'stealthDuration',
    ],
    sustain: ['healInterval', 'shieldDuration', 'attackHealRatio', 'lowHealthRatio', 'allyHealRatio'],
};
const modules = {
    timing,
    targeting,
    cost,
    damage,
    control,
    sustain,
    stacks,
    modifiers,
    movement,
    projectile,
    summon,
    ai,
    display,
};
for (const [kind, names] of Object.entries(extraFields)) for (const key of names) modules[kind].add(key);
const aliases = { castRange: 'range', manaCost: 'mana', cooldown: 'cd', angleDegrees: 'angle', angleRadians: 'angle' };
const unsafe = new Set(['__proto__', 'prototype', 'constructor']);
const number = x => typeof x === 'number' && Number.isFinite(x);
const nonnegative = x => number(x) && x >= 0;
const metadata = new Set([
    'label',
    'kind',
    'innate',
    'on',
    'aggro170',
    'effects',
    'castHandler',
    'autoLevels',
    'maxLevel',
    'toggle',
    'walk',
]);

function fields(record) {
    const out = {};
    const bound = new Set(Object.values(record.mechanism?.bind ?? {}));
    for (const [type, data] of Object.entries(record.modules)) {
        if (type === 'references') {
            assert(
                Array.isArray(data) && data.length > 0 && data.every(p => typeof p === 'string'),
                'Invalid references'
            );
            continue;
        }
        assert(data && typeof data === 'object' && !Array.isArray(data), 'Invalid ' + type + ' module');
        if (type === 'placement') {
            for (const group of [data.initial, data.group])
                assert(
                    Array.isArray(group) &&
                        group.length &&
                        group.every(p => Array.isArray(p) && p.length === 2 && p.every(number)),
                    'Expected [x,z] placement coordinates'
                );
            if (!bound.has(type)) out.placement = data;
            continue;
        }
        if (type === 'sequence') {
            const { tickCount, windup = 0, interval, duration } = data;
            assert(
                Number.isSafeInteger(tickCount) &&
                    tickCount > 0 &&
                    nonnegative(interval) &&
                    (tickCount === 1 || interval > 0) &&
                    nonnegative(windup) &&
                    nonnegative(duration) &&
                    windup + (tickCount - 1) * interval <= duration + 1e-8,
                'Invalid tick sequence'
            );
            if (record.sequenceOutput !== false) out.sequence = data;
            continue;
        }
        assert(own(modules, type) || type === 'special', 'Unknown module ' + type);
        for (const [name, value] of Object.entries(data)) {
            assert(type === 'special' || modules[type].has(name), 'Unknown ' + type + ' field ' + name);
            if (
                type !== 'special' &&
                type !== 'display' &&
                !['shape', 'self', 'damageType'].includes(name) &&
                !(name === 'duration' && record.toggle === true && value === null)
            ) {
                const values = [value].flat();
                assert(values.length && values.every(number), 'Invalid numeric field ' + name);
                if (
                    [
                        'cooldown',
                        'cooldowns',
                        'manaCost',
                        'manaRanks',
                        'castRange',
                        'windup',
                        'duration',
                        'radius',
                        'width',
                        'interval',
                        'minRange',
                        'slowDuration',
                        'stunDuration',
                        'maxStacks',
                        'charges',
                        'ammo',
                        'ammoCap',
                        'tickCount',
                    ].includes(name)
                )
                    assert(values.every(nonnegative), 'Negative ' + name);
                if (
                    [
                        'maxStacks',
                        'charges',
                        'ammo',
                        'ammoCap',
                        'tickCount',
                        'attackCount',
                        'triggerHits',
                        'maxTargets',
                    ].includes(name)
                )
                    assert(values.every(Number.isSafeInteger), 'Expected an integer for ' + name);
                if (
                    record.maxRank &&
                    Array.isArray(value) &&
                    [
                        'baseDamage',
                        'attackDamageRatio',
                        'abilityPowerRatio',
                        'bonusAttackDamageRatio',
                        'cooldowns',
                        'manaRanks',
                        'physical',
                        'magic',
                        'physicalAd',
                        'magicAd',
                    ].includes(name)
                )
                    assert.equal(value.length, record.maxRank, 'Rank count for ' + name);
            }
            if (bound.has(type + '.' + name)) continue;
            const key = record.engineKeys?.[name] ?? aliases[name] ?? name;
            assert(!own(out, key) && !unsafe.has(key) && !unsafe.has(name), 'Duplicate or unsafe field ' + key);
            out[key] = value;
        }
    }
    for (const name of Object.keys(record.engineKeys || {}))
        assert(
            Object.values(record.modules).some(m => own(m, name)),
            'Stale projection ' + name
        );
    return out;
}
function numericTree(value, path) {
    if (typeof value === 'number') assert(Number.isFinite(value), 'Non-finite ' + path);
    if (value && typeof value === 'object')
        for (const [k, v] of Object.entries(value)) {
            assert(!unsafe.has(k), 'Unsafe property ' + k);
            if (/(?:interval|period|everySeconds)$/i.test(k) && typeof v === 'number') {
                const once = k === 'interval' && value.tickCount === 1;
                assert(once ? v >= 0 : v > 0, 'Invalid repetition time ' + path + '.' + k);
            }
            if (k === 'segmentOffsets')
                assert(
                    Array.isArray(v) && v.length && v.every((x, i) => nonnegative(x) && (!i || x >= v[i - 1])),
                    'Invalid hit times ' + path
                );
            if (k === 'projectileSpeed') assert(number(v) && v > 0, 'Invalid projectile speed ' + path);
            if (k === 'minFlightTime') assert(nonnegative(v), 'Invalid flight time ' + path);
            if (k === 'stacksPerHit') assert(Number.isSafeInteger(v) && v >= 0, 'Invalid stacksPerHit');
            if (k === 'tickCount') assert(Number.isSafeInteger(v) && v > 0, 'Invalid tickCount ' + path);
            numericTree(v, path + '.' + k);
        }
}
// Required projected inputs for each composable effect. The same effect may
// be fed by a flat skill, a shared rule, or a compatibility projection.
const effectInputs = {
    timedBuff: ['duration'],
    chargedAttacks: ['duration', 'attackCount'],
    guard: ['duration|sequence', 'damageReduction'],
    healthShield: ['duration', 'shieldHpRatio'],
    anchorLine: ['width', 'lineBase', 'lineAdRatio', 'markDistance', 'markDuration', 'anchorRefund'],
    placeAnchor: ['width', 'base', 'ad', 'returnWindow', 'returnRadius', 'returnAdRatio'],
    artsArea: ['radius', 'ad'],
    endIgnition: [],
    injector: ['width', 'speed', 'charges', 'recharge', 'healAdRatio'],
    healArea: ['radius', 'healAdRatio'],
    medicineBurst: ['radius', 'damageAdRatio'],
    slowArea: ['radius', 'slowDuration', 'slowRatio'],
    physicalArea: ['radius', 'baseDamage', 'attackDamageRatio|pulseAdRatio'],
    rush: ['hasteDuration', 'moveBonus'],
    poisonDash: ['radius', 'baseDamage', 'attackDamageRatio', 'slowDuration', 'stunDuration'],
    coneStrike: ['angle', 'coneAdRatio'],
    startField: ['interval'],
    primeStrike: ['charges', 'strikeCounts', 'strikeRatios', 'healthThresholds'],
    bloodShield: [],
    multiSlash: ['sequence', 'angle', 'auraRadius', 'finalWeight', 'coneAdRatio', 'coneAdGrowth',
        'outerAdRatio', 'outerAdGrowth'],
};

function checkRankFields(record, raw) {
    const { maxRank } = record;
    assert(Number.isSafeInteger(maxRank) && maxRank > 0, 'Invalid maxRank');
    if (raw.effects !== undefined) {
        assert(Array.isArray(raw.effects) && raw.effects.length, 'Empty effect sequence');
        for (const effect of raw.effects) {
            assert(own(effectInputs, effect), 'Unregistered effect ' + effect);
            for (const input of effectInputs[effect])
                assert(input.split('|').some(k => raw[k] != null), 'Missing ' + input + ' for ' + effect);
        }
    }
    for (const name of [
        'cd',
        'cooldowns',
        'mana',
        'manaRanks',
        'cdRanks250',
        'manaRanks250',
        'blood',
        'baseDamage',
        'activeAdRatio',
        'activeApRatio',
        'attackDamageRatio',
        'bonusAdRatio',
        'punchBase',
    ]) {
        const value = raw[name];
        if (value === undefined) continue;
        if (Array.isArray(value)) assert.equal(value.length, maxRank, 'Ranks for ' + name);
        const positive = /^(cd|cooldown|mana|blood)/.test(name);
        assert([value].flat().every(positive ? nonnegative : number), 'Invalid ' + name);
    }
    if (raw.autoLevels)
        assert(
            raw.autoLevels.length === maxRank &&
                raw.autoLevels.every((n, i, a) => Number.isInteger(n) && n > 0 && (!i || n > a[i - 1])),
            'Invalid unlock ranks'
        );
    for (const name of [
        'interval',
        'duration',
        'windup',
        'radius',
        'width',
        'range',
        'recharge',
        'chargeTime',
        'shotGap',
    ]) {
        if (name === 'duration' && raw.toggle === true && raw.duration === null) continue;
        if (raw[name] !== undefined) assert([raw[name]].flat().every(nonnegative), 'Invalid ' + name);
    }
    if (raw.tickCount != null) assert(Number.isSafeInteger(raw.tickCount) && raw.tickCount > 0, 'Invalid tickCount');
    if (raw.finalWeight != null) assert(number(raw.finalWeight) && raw.finalWeight > 0, 'Invalid finalWeight');
    if (raw.strikeCounts || raw.strikeRatios) {
        const { healthThresholds: t, strikeCounts: c, strikeRatios: r } = raw;
        assert(
            Array.isArray(t) && t.every((x, i) => nonnegative(x) && x <= 1 && (!i || x > t[i - 1])),
            'Expected ascending health thresholds'
        );
        assert(
            Array.isArray(c) && Array.isArray(r) && c.length === t.length + 1 &&
                r.length === c.length &&
                c.every(v => Number.isSafeInteger(v) && v > 0) &&
                r.every(nonnegative),
            'Invalid strike tiers'
        );
    }
    for (const key of ['slowRatio', 'damageReduction'])
        if (raw[key] != null)
            assert(
                [raw[key]].flat().every(x => nonnegative(x) && x <= 1),
                'Invalid ' + key
            );
}

// Resolve shared sources only after all definitions have been assembled. References
// are relative to a single operator. They never evaluate arbitrary expressions.
function lookup(root, path) {
    let v = root;
    for (const key of path.split('.')) {
        assert(v != null && own(v, key) && !unsafe.has(key), 'Missing reference ' + path);
        v = v[key];
    }
    return v;
}
// Compatibility summaries are derived from the same geometry or hit schedule
// that the simulation reads. Only these operations are permitted in JSON.
function project(root, rule) {
    if (typeof rule === 'string') return lookup(root, rule);
    const input = lookup(root, rule.from);
    if (rule.op === 'degrees' && number(input)) return (input * 180) / Math.PI;
    if (rule.op === 'scale' && number(input)) {
        assert(number(rule.factor) && rule.factor > 0 && number(input * rule.factor), 'Invalid geometry scale');
        return input * rule.factor;
    }
    if (rule.op === 'spreadRadians') {
        assert(Array.isArray(input) && input.length > 0 && input.every(number), 'Invalid shot angles');
        const spread = Math.max(...input) - Math.min(...input);
        assert(spread <= 360, 'Invalid shot spread');
        return (spread * Math.PI) / 180;
    }
    if (rule.op === 'round' && number(input)) {
        assert(Number.isInteger(rule.digits) && rule.digits >= 0 && rule.digits <= 10, 'Invalid display precision');
        return Number(input.toFixed(rule.digits));
    }
    if (rule.op === 'count' && Array.isArray(input)) return input.length;
    if (rule.op === 'sumHits') {
        const offsets = lookup(root, rule.offsets);
        assert(Array.isArray(offsets) && offsets.length, 'Missing hit schedule');
        const sum = v => {
            assert(number(v), 'Invalid hit amount');
            return v * offsets.length;
        };
        return Array.isArray(input) ? input.map(sum) : sum(input);
    }
    throw Error('Invalid derived value ' + rule.op);
}
// A shared target must already have a parent in the operator definition.
// Only create missing leaves. This never overrides another skill's binding.
function bindShared(shared, bindings, modules) {
    assert(typeof bindings === 'object' && !Array.isArray(bindings), 'Invalid shared bindings');
    for (const [target, rule] of Object.entries(bindings)) {
        const parts = target.split('.');
        const field = parts.pop();
        assert(parts.length && /^[a-zA-Z]\w*$/.test(field) && !unsafe.has(field), 'Invalid shared target ' + target);
        const parent = lookup(shared, parts.join('.'));
        assert(parent && typeof parent === 'object' && !Array.isArray(parent) && !own(parent, field),
            'Duplicate or invalid shared binding ' + target);
        const value = project(modules, rule);
        assert(number(value) || (Array.isArray(value) && value.length && value.every(number)),
            'Invalid numeric shared binding ' + target);
        parent[field] = value;
    }
}
function render(template, owner, entry, modules, maxRank) {
    const scope = { owner, entry, modules };
    const text = template.replace(
        /\{\{([\w.]+)(?:\|(percent|degrees|previous|multiple|percentEach|range|arrow|cooldowns|reduction|scaledPercent|half|double|count|paddedRadius|rangeRanks|bonusRange|yards|round2))?\}\}/g,
        (_, ref, how) => {
            const raw = lookup(scope, ref);
            if (how === 'multiple') return raw === 2 ? '双倍' : raw + '倍';
            if (how === 'count') {
                assert(Array.isArray(raw), 'Expected list at ' + ref);
                return String(raw.length);
            }
            let values = [raw].flat();
            if (how === 'half' || how === 'double' || how === 'yards' || how === 'round2') {
                assert(values.every(number), 'Expected measurements at ' + ref);
                // The original 400-yard skill has a reach of 64/3 world units.
                values = values.map(v => how === 'round2' ? Number(v.toFixed(2)) :
                    how === 'half' ? v / 2 : how === 'double' ? v * 2 : v * 18.75);
            }
            if (how === 'bonusRange' || how === 'paddedRadius') {
                const extra = how === 'bonusRange' ? owner.range : modules.projectile?.hitPadding;
                assert(number(extra) && number(raw), 'Invalid radius or reach at ' + ref);
                values = [raw + extra];
            }
            if (how === 'rangeRanks') {
                const step = entry.rangePerRank;
                assert(number(step) && number(raw) && Number.isInteger(maxRank), 'Invalid range curve ' + ref);
                values = Array.from({ length: maxRank }, (_, i) => raw + step * i);
            }
            if (how === 'reduction') values = values.map(v => 1 - v);
            if (how === 'scaledPercent') {
                const step = entry.ratioGrowth;
                assert(number(step) && number(raw) && Number.isInteger(maxRank), 'Invalid scaling curve ' + ref);
                values = Array.from({ length: maxRank }, (_, i) => raw * (1 + step * i));
            }
            if (how === 'cooldowns') {
                const step = entry.cooldownReductionPerRank;
                assert(number(step) && number(raw) && Number.isInteger(maxRank), 'Invalid cooldown curve ' + ref);
                values = Array.from({ length: maxRank }, (_, i) => raw * (1 - step * i));
            }
            if (how === 'range' || how === 'arrow') values = [values[0], values[values.length - 1]];
            const percent = ['percent','percentEach','scaledPercent','reduction'].includes(how);
            return (
                values
                    .map(v => {
                        assert(number(v), 'Expected number at ' + ref);
                        const n = percent
                            ? v * 100
                            : how === 'degrees'
                              ? (v * 180) / Math.PI
                              : how === 'previous'
                                ? v - 1
                                : v;
                        return Number(n.toFixed(8)) + (how === 'percentEach' ? '%' : '');
                    })
                    .join(how === 'range' ? '～' : how === 'arrow' ? '→' : '/') +
                (percent && how !== 'percentEach' ? '%' : how === 'degrees' ? '°' : '')
            );
        }
    );
    assert(!text.includes('{{') && !text.includes('}}'), 'Invalid description template');
    return text;
}
// Level-one stats and per-level increments use the same units as Match.stats.
// The build also writes these bounds into the standalone LAN / Unity runtime.
const baseLimits = Object.freeze({
    hp: [1, 100000], hpPer: [0, 10000],
    mp: [0, 100000], mpPer: [0, 10000], mpRegen: [0, 1000],
    ad: [1, 10000], adPer: [0, 1000], ap: [0, 10000],
    armor: [0, 2000], armorPer: [0, 1000], mr: [0, 2000], mrPer: [0, 1000],
    as: [0.25, 2.5], asPer: [0, 0.5], speed: [1, 28], haste: [0, 500], range: [1, 40],
});
for (const pair of Object.values(baseLimits)) Object.freeze(pair);
function checkBase(input, name, partial = false) {
    assert(input && typeof input === 'object' && !Array.isArray(input), 'Invalid base ' + name);
    if (!partial) {
        // Legacy catalog metadata (Zuole is 18). Match progression uses p.level instead.
        assert(Number.isInteger(input.level) && input.level >= 1 && input.level <= 18, 'Invalid base.level in ' + name);
        for (const key of Object.keys(baseLimits)) assert(own(input, key), 'Missing base.' + key + ' in ' + name);
    }
    for (const [key, value] of Object.entries(input)) {
        if (!partial && key === 'level') continue;
        assert(own(baseLimits, key), 'Unknown base.' + key + ' in ' + name);
        const [min, max] = baseLimits[key];
        assert(number(value) && value >= min && value <= max, 'Invalid base.' + key + ' in ' + name);
    }
}
function prepareBase(def) {
    const { base, shared, ownerId: id, resourceKind } = def;
    checkBase(base, id);
    assert(['mana', 'none', 'blood'].includes(resourceKind), 'Invalid resourceKind in ' + id);
    function checkResource(values) {
        if (resourceKind === 'none')
            assert(values.mp === 0 && values.mpPer === 0 && values.mpRegen === 0, 'No mana for ' + id);
        if (resourceKind === 'blood')
            assert(values.mpRegen === 0 && nonnegative(shared.bloodRegenRatio) && shared.bloodRegenRatio <= 1,
                'Blood uses proportional recovery for ' + id);
    }
    checkResource(base);
    for (const [mode, layer] of Object.entries(shared.modeOverrides ?? {})) {
        if (own(layer, 'base')) {
            checkBase(layer.base, id + '/' + mode, true);
            checkResource({ ...base, ...layer.base });
        }
    }
    // Keep protocol copies out of the authoring JSON. A whole-table copy
    // and a scalar binding must both originate in the canonical base block.
    for (const [target, source] of Object.entries(def.baseBindings ?? {})) {
        if (source === '*') {
            const [table] = target.split('.');
            assert(/^mechanics\w+\.base$/.test(target) && own(shared, table) && !own(shared[table], 'base'),
                'Invalid base table ' + target);
            shared[table].base = { ...base };
        } else {
            assert(own(baseLimits, source), 'Unknown base binding ' + source);
            bindShared(shared, { [target]: source }, base);
        }
    }
    if (def.forms || def.formRanges) {
        assert(def.forms && def.formRanges && Object.keys(def.forms).length === Object.keys(def.formRanges).length,
            'Form ranges must match the forms in ' + id);
        for (const form of Object.keys(def.forms)) {
            const value = def.formRanges[form];
            if (value !== 'base.range') checkBase({ range: value }, id + '/' + form, true);
        }
    }
}

function compileOperator(definition, base, ids = new Set()) {
    const def = structuredClone(definition);
    const id = def.ownerId;
    assert.equal(base.key, id, 'Wrong owner');
    numericTree(def, id);
    prepareBase(def);
    assert(def.skills?.length === 3 && Array.isArray(def.talents), 'Three main slots and a talent list required');
    for (const key of ['skills', 'talents', 'key', 'forms1512', 'extraSkill202', 'extraSkills', 'desc', 'base', 'range', 'resourceKind'])
        assert(!own(def.shared, key), 'Cannot replace ' + key + ' with shared fields');
    // Register rule tables first. Forms can bind into a main skill (Amiya),
    // and early slots can depend on fields supplied by later ones (Kal'tsit).
    const records = [def.skills, def.talents, def.extra ?? [], def.extra202 ? [def.extra202] : [],
        ...Object.values(def.forms ?? {})].flat();
    for (const { mechanism } of records) {
        if (!mechanism) continue;
        const { table, part, values } = mechanism;
        assert(/^mechanics\w+$/.test(table) && ['q', 'e', 'r'].includes(part), 'Invalid skill rules');
        assert(def.shared[table] && !own(def.shared[table], part), 'Duplicate rule ' + table + '.' + part);
        def.shared[table][part] = values;
    }
    for (const record of records) {
        if (record.sharedBindings == null) continue;
        try {
            bindShared(def.shared, record.sharedBindings, record.modules);
        } catch (e) {
            throw Error(id + '/' + (record.skillId ?? record.talentId) + ' ' + e.message, { cause: e });
        }
    }
    const output = { ...base, base: def.base, range: def.base.range, resourceKind: def.resourceKind };
    // A removed rules table must not silently return from a previously built file.
    for (const key of Object.keys(output))
        if (/^mechanics\w+/.test(key) || ['modeOverrides', 'basicProjectile', 'molten171'].includes(key))
            delete output[key];
    Object.assign(output, def.shared);
    if (output.basicProjectile) {
        const { minFlightTime, projectileSpeed } = output.basicProjectile;
        assert(
            nonnegative(minFlightTime) && number(projectileSpeed) && projectileSpeed > 0,
            'Invalid basic projectile ' + id
        );
    }
    if (!def.extra) delete output.extraSkills;
    if (!def.extra202) delete output.extraSkill202;
    if (!def.forms) delete output.forms1512;
    const texts = [];
    const references = [];
    function group(list, kind) {
        const keys = new Set();
        return list.map(record => {
            const {
                skillId,
                talentId,
                key,
                id: talentKey,
                name,
                desc,
                modules,
                engineKeys,
                maxRank,
                mechanism,
                derive,
                sharedBindings,
                sequenceOutput,
                ...meta
            } = record;
            const uid = kind === 'talent' ? talentId : skillId;
            const legacy = kind === 'talent' ? talentKey : key;
            try {
                assert(
                    typeof uid === 'string' && /^[A-Za-z][A-Za-z0-9]+$/.test(uid) && !ids.has(uid),
                    'Invalid or duplicate ID ' + uid
                );
                ids.add(uid);
                assert(
                    typeof legacy === 'string' && legacy.trim() && !keys.has(legacy),
                    'Missing or duplicate source key ' + legacy
                );
                keys.add(legacy);
                assert(typeof desc === 'string' && desc.trim() && name, 'Missing name or description');
                for (const k of Object.keys(meta))
                    assert(metadata.has(k), 'Unexpected metadata ' + k + ' (use modules)');
                assert(Object.keys(modules).length, 'Empty modules');
                references.push(...(modules.references ?? []));
                const data = fields(record);
                const projected = kind === 'talent' ? { id: talentKey, talentId } : { key, skillId };
                for (const key of Object.keys(data))
                    assert(
                        !own(projected, key) && !own(meta, key) && !['name', 'desc'].includes(key),
                        'Shadowed ' + key
                    );
                const row = { ...projected, name, ...meta, ...data, desc };
                for (const [key, path] of Object.entries(derive ?? {})) {
                    assert(!own(row, key) && !unsafe.has(key), 'Duplicate derived ' + key);
                    if (path?.op === 'base') {
                        assert(own(baseLimits, path.from), 'Unknown base field ' + path.from);
                        row[key] = def.base[path.from];
                    } else if (path?.op === 'shared') {
                        const value = lookup(def.shared, path.from);
                        assert(number(value) || (Array.isArray(value) && value.length && value.every(number)),
                            'Invalid shared value ' + path.from);
                        row[key] = value;
                    } else row[key] = project(modules, path);
                }
                if (mechanism) {
                    const { values } = mechanism;
                    for (const [key, path] of Object.entries(mechanism.bind ?? {})) {
                        assert(!own(values, key) && !unsafe.has(key), 'Duplicate binding ' + key);
                        values[key] = lookup(modules, path);
                    }
                    for (const [key, rule] of Object.entries(mechanism.computed ?? {})) {
                        assert(!own(values, key) && !unsafe.has(key), 'Duplicate output ' + key);
                        values[key] = project(values, rule);
                    }
                    for (const [field, v] of Object.entries(values)) {
                        if (['cd', 'cooldown'].includes(field)) {
                            assert([v].flat().every(nonnegative), 'Invalid rank cooldown');
                            if (Array.isArray(v)) assert.equal(v.length, maxRank, 'Cooldown length');
                        }
                    }
                    if (mechanism.links)
                        for (const [key, path] of Object.entries(mechanism.links)) {
                            assert(!own(row, key) && !unsafe.has(key), 'Invalid field link');
                            row[key] = project(values, path);
                        }
                }
                if (kind !== 'talent') {
                    checkRankFields(record, row);
                    assert(
                        row.mana != null && row.range != null && (row.cd != null || row.cooldowns != null),
                        'Missing cost, range or cooldown'
                    );
                }
                texts.push([row, desc, modules, maxRank]);
                return row;
            } catch (e) {
                throw Error(id + '/' + kind + '/' + uid + ' ' + e.message, { cause: e });
            }
        });
    }
    output.skills = group(def.skills, 'main');
    output.talents = group(def.talents, 'talent');
    if (def.extra) output.extraSkills = group(def.extra, 'extra');
    if (def.extra202) output.extraSkill202 = group([def.extra202], 'extra202')[0];
    if (def.forms) {
        output.forms1512 = {};
        for (const [name, list] of Object.entries(def.forms)) {
            const range = def.formRanges[name];
            output.forms1512[name] = { ...base.forms1512?.[name],
                range: range === 'base.range' ? def.base.range : range, skills: group(list, name) };
        }
    }
    for (const path of references) lookup(output, path);
    for (const [row, desc, modules, maxRank] of texts) {
        try {
            row.desc = render(desc, output, row, modules, maxRank);
        } catch (e) {
            throw Error(id + '/' + (row.skillId ?? row.talentId) + ' ' + e.message, { cause: e });
        }
    }
    if (def.summary)
        output.desc = def.summary.map(t => {
            if (typeof t === 'string') return t;
            const pair = texts.find(([row]) => (row.skillId ?? row.talentId) === t.skillId);
            assert(pair, 'Unresolved summary ' + t.skillId);
            return (t.prefix || '') + pair[0].desc + (t.suffix || '');
        });
    return output;
}
compileOperator.baseLimits = baseLimits;
module.exports = { compileOperator, modules, aliases, effectInputs, render, baseLimits };
