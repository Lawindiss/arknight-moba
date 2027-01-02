'use strict';
// Shared by the offline page and the training VM. Only scalar leaves present in
// the trusted operator definition can be addressed. Never traverse an input path.
const AshBalanceModel = (() => {
    const schema = 'ash-balance/training-1';
    const clone = (x) => JSON.parse(JSON.stringify(x));
    const check = (ok, message) => {
        if (!ok) throw Error(message);
    };
    const read = (root, path) => path.reduce((v, k) => v?.[k], root);
    const key = (ref, path) => ref + ':' + path;

    function compiler(factory) {
        const m = { exports: {} };
        function dependency(name) {
            check(name === 'node:assert/strict', '无法识别的编译器依赖');
            return Object.assign(check, {
                equal: (a, b, message) => check(Object.is(a, b), message || '字段校验失败'),
            });
        }
        factory(m, dependency, clone);
        return m.exports.compileOperator;
    }
    // A change detector for exported drafts, never used as an authorization token.
    function stamp(data) {
        const text = JSON.stringify(data);
        let h = 2166136261;
        for (let i = 0; i < text.length; i++) h = Math.imul(h ^ text.charCodeAt(i), 16777619);
        return text.length + '-' + (h >>> 0).toString(16);
    }
    function entries(d) {
        const rows = [];
        function add(group, source, records) {
            for (const [i, r] of (records || []).entries())
                rows.push({
                    group,
                    i,
                    id: r.skillId || r.talentId,
                    name: r.name,
                    key: r.label || r.key || '',
                    src: group === 'extra202' ? source : [...source, String(i)],
                    rank: r.maxRank,
                    refs: [...(r.modules.references || []), ...(linkedRules[r.skillId] || [])],
                    fields: [],
                });
        }
        add('main', ['skills'], d.skills);
        add('extra', ['extra'], d.extra);
        if (d.extra202) add('extra202', ['extra202'], [d.extra202]);
        for (const [form, list] of Object.entries(d.forms || {})) add(form, ['forms', form], list);
        add('talent', ['talents'], d.talents);
        return rows;
    }
    function projected(hero, id) {
        const list = [...hero.skills, ...hero.talents, ...(hero.extraSkills || []), hero.extraSkill202];
        for (const form of Object.values(hero.forms1512 || {})) list.push(...form.skills);
        return list.find((r) => (r?.skillId || r?.talentId) === id);
    }

    // Old exports retain some fields for recordings and other modes. They
    // are valid draft data, but editing them cannot tune a new training cast.
    // Key these exceptions by the stable record, never by a translated name.
    const draftOnly = {
        patriotPhalanx: ['slowRatio'],
        patriotCommand: ['radius'],
        patriotTalentMarcher: ['recharge', 'attackDamageRatio'],
        texas2SwordRain: ['aoe'],
        ulpianAnchorThrow: ['aoe', 'baseDamage', 'attackDamageRatio'],
        ulpianEmpoweredAttack: ['baseDamage', 'ad'],
        wisdelRevenant: ['radius'],
        eyjaLava: ['aoe', 'baseDamage'],
        asclnShadowStep: ['width'],
        logosDemise: ['manaCost'],
        logosSynecdoche: ['aoe', 'radius'],
        surtrMoltenShadow: ['baseDamage', 'abilityPowerRatio', 'attackDamageRatio', 'slowRatio'],
        mlynarAnger: ['attackDamageRatio'],
        mlynarSorrow: ['baseDamage', 'attackDamageRatio'],
        mlynarGlory: ['baseDamage', 'attackDamageRatio', 'width', 'radius'],
        mon3trOverload: ['baseDamage', 'attackDamageRatio', 'width', 'radius'],
        mon3trReconstruction: ['baseDamage', 'attackDamageRatio'],
        mon3trProtocol: ['baseDamage', 'attackDamageRatio', 'duration', 'width', 'radius'],
        exusiaiSkySweep: ['castRange', 'width', 'radius', 'ad'],
        exusiaiFirePact: ['width', 'radius', 'attackDamageRatio', 'baseDamage'],
        exusiaiMission: ['width', 'radius', 'ad', 'baseDamage'],
        dionysusEcho: ['castRange', 'ad'],
        dionysusDelirium: ['width', 'ad'],
        dionysusTheater: ['width', 'ad', 'cooldown'],
        wangBlackStone: ['radius'],
        schwarzReposition: ['width'],
        silence2Initiative: ['castRange'],
        amiyaChant: ['castRange', 'manaCost'],
        amiyaSpiritBurst: ['castRange', 'manaCost'],
        amiyaChimera: ['castRange', 'manaCost'],
        amiyaCasterChant: ['castRange'],
        amiyaCasterBurst: ['castRange'],
        amiyaCasterChimera: ['castRange'],
        amiyaGuardNight: ['castRange'],
        amiyaGuardSlash: ['radius'],
        amiyaMedicEmpathy: ['castRange'],
        mudrockDefense: ['castRange'],
        nearl2Landing: ['castRange', 'radius'],
        talulahDoubleSlash: ['castRange'],
        rayAwareness: ['radius'],
        rayLight: ['radius'],
        magallanModule: ['radius'],
        magallanDrone: ['radius'],
        magallanBloom: ['radius'],
        leeCharm: ['radius'],
        hellagurCrescent: ['castRange'],
    };

    // Rules that are read by the live behavior, including non-module leaves.
    // An array suffix addresses one scalar in the trusted definition.
    const extraDimensions = {
        patriotPhalanx: ['modules.special.thrust.range', 'modules.special.thrust.width',
            'modules.special.thrust.tipDistance', 'modules.special.thrust.haftDistance', 'modules.special.thrust.backReach'],
        patriotStanceSwitch: ['modules.special.frontReach', 'modules.special.backReach', 'modules.special.maxWallThickness'],
        patriotCommand: ['modules.special.spear.minRange', 'modules.special.spear.maxRange', 'modules.special.spear.width',
            'modules.special.order.formationRadius', 'modules.special.order.effectRadius'],
        texas2Drizzle: ['modules.special.edgeDistance'],
        texas2Downpour: ['modules.movement.behindDistance'],
        texas2SwordRain: ['modules.special.rainRadius'],
        jianPureForce: ['modules.targeting.rangeBonus'],
        jianSilentMockery: ['modules.movement.dashDistance', 'modules.movement.behindDistance', 'modules.special.endRadius'],
        ulpianAnchorThrow: ['modules.special.markDistance'],
        sariaCalcification: ['modules.targeting.minRange'],
        typhonSight: ['modules.special.farRange'],
        typhonTwinArrow: ['modules.special.secondaryRange'],
        typhonHunt: ['modules.special.selectionRadius', 'modules.special.followRange'],
        logosSynecdoche: ['mechanism.values.breakRange'],
        surtrTwilight: ['modules.targeting.attackRange'],
        exusiaiSkySweep: ['modules.targeting.dash'],
        exusiaiMission: ['modules.targeting.dash', 'modules.targeting.attackRange'],
        dionysusEcho: ['modules.targeting.hitTolerance'],
        inesAmbush: ['modules.targeting.rangeBonus149q'],
        inesRecall: ['modules.special.rangePerRank'],
        schwarzFinalTactics: ['mechanism.values.range'],
        ceobeIceAxe: ['mechanism.values.pickupRadius'],
        harukaFeather: ['mechanism.values.allyPickRadius'],
        swire2Generosity: ['mechanism.values.allyPickRadius'],
        swire2Champagne: ['mechanism.values.axisSpacing', 'mechanism.values.triggerRadius', 'mechanism.values.blastRadius'],
        cqbwSurpriseBox: ['mechanism.values.triggerRadius'],
        duskBrush: ['mechanism.values.splashRadius'],
        duskPainting: ['mechanism.values.rangeBonus'],
        nearl2Landing: ['mechanism.values.dashRange', 'mechanism.values.dashContact', 'mechanism.values.landingRadius'],
        gladiiaWhirlpool: ['mechanism.values.targetRadius', 'mechanism.values.finalPull.catchRadius'],
        vivianaShadowLight: ['mechanism.values.minimumRadius', 'mechanism.values.projectileRadius'],
        talulahEscort: ['modules.special.pathRadius', 'modules.special.arrivalRadius'],
        kaltsitFortify: ['mechanism.values.pathRadius'],
        kaltsitTactics: ['mechanism.values.pathRadius'],
        rayPatrol: ['modules.targeting.rangeBonus', 'modules.special.rollDistance', 'modules.special.patrolRadius'],
        rayAwareness: ['modules.special.corpsePickRadius'],
        magallanModule: ['modules.special.frostRadius', 'modules.special.laserRange', 'modules.special.armedRange',
            'modules.special.armedRadius'],
        magallanDrone: ['modules.targeting.visionRadius'],
        magallanBloom: ['modules.special.laserSyncRange', 'modules.special.laserRadius', 'modules.special.armedRadius'],
        leeSanctuary: ['modules.targeting.attackRange'],
        skadiFearless: ['mechanism.values.range'],
        skadiWave: ['mechanism.values.final.radius'],
        qiubaiShadow: ['modules.special.sheath.width'],
        qiubaiSnow: ['modules.special.finisher.radius'],
        hellagurNewMoon: ['modules.special.dashRange'],
        chongyueSweep: ['modules.targeting.empoweredRange'],
        chongyueReturn: ['modules.special.leadDistance'],
        crownslayerLeap: ['modules.special.interruptDistance'],
    };

    // The same shared scalar appears on each affected tab and in the shared
    // group. All instances retain a single edit key, undo and history entry.
    const linkedRules = {
        amiyaChant: ['mechanics1512.qCd'],
        amiyaSpiritBurst: ['mechanics1512.eCd'],
        amiyaChimera: ['mechanics1512.rCd'],
        dionysusEcho: ['modeOverrides.unity.skills.0.range'],
        dionysusTheater: ['mechanics1511.rCd'],
        surtrMoltenShadow: ['molten171.e'],
        mon3trOverload: ['mechanics170.jumpRange', 'mechanics170.biteRange', 'mechanics170.overloadRange'],
        mon3trReconstruction: ['mechanics170.auraRange', 'mechanics170.dashRange'],
        wangBlackStone: ['mechanics167.black.contact'],
        kaltsitFortify: ['mechanics201.pet.dashMaxDistance'],
        kaltsitTactics: ['mechanics201.pet.dashMaxDistance'],
    };

    // Explicit bounds for fields that can safely be represented as numbers.
    // Other numeric configuration is kept in the draft, not sent into a live VM.
    // Only final training paths verified against the loaded Windows rules.
    // Whole ratios, distances, durations, counts and damage have different bounds.
    const trainingOverrides = {
        nearl2: [
            [/^local\.mechanics167\.[qe]\.base$/, 0, 100000],
            [/^local\.mechanics167\.[qer]\.cd$/, 0, 3600],
            [/^unity\.mechanics167\.q\.reward$/, 0, 10000],
        ],
        viviana: [
            [/^unity\.mechanics196\.(q\.(damage|finalDamage)|e\.magicTotal|r\.damage)$/, 0, 100000],
            [/^unity\.mechanics196\.(q\.(ap|finalAP)|e\.magicAP|r\.ap)$/, 0, 100],
        ],
        crownslayer: [
            [/^unity\.(skills\.[02]\.baseDamage|skills\.0\.finisher\.(baseDamage|damagePerStack)|extraSkill202\.baseDamage)$/, 0, 100000],
            [/^unity\.(skills\.0\.(bonusAdRatio|finisher\.(bonusAdRatio|adRatioPerStack))|skills\.1\.(activeAdRatio|jumpBonusAdRatio)|skills\.2\.activeApRatio|extraSkill202\.(activeAdRatio|bonusAdRatio))$/, 0, 100],
        ],
        eyja: [
            [/^unity\.skills\.2\.(range|radius|springRide\.(guard\.range|volcano\.radius))$/, 0.1, 200],
            [/^unity\.skills\.2\.springRide\.(guard\.|volcano\.)?baseDamage$/, 0, 100000],
            [/^unity\.skills\.2\.springRide\.((guard\.|volcano\.)?artsRatio|guard\.sourceMaxHealthRatio)$/, 0, 100],
            [/^unity\.skills\.2\.springRide\.(guard\.)?duration$/, 0.1, 120],
            [/^unity\.skills\.2\.springRide\.(stun|guard\.(firstAttackDelay|windup|botMountDelay)|volcano\.firstDelay)$/, 0, 60],
            [/^unity\.skills\.2\.springRide\.speedAndReductionRatio$/, 0, 1],
            [/^unity\.skills\.2\.springRide\.speed$/, 1, 200],
            [/^unity\.skills\.2\.springRide\.guard\.maxHp$/, 1, 100000],
            [/^unity\.skills\.2\.springRide\.guard\.(armor|mr)$/, 0, 2000],
            [/^unity\.skills\.2\.springRide\.(guard\.attackInterval|volcano\.(interval|flightTime))$/, 0.05, 120],
            [/^unity\.skills\.2\.springRide\.volcano\.max(Hits|Targets)$/, 1, 100, true],
        ],
    };
    function description(hero, id, training) {
        if (training) {
            const current = hero?.textBindings?.windows?.practice?.[id];
            if (current !== undefined) return current;
        }
        return hero && projected(hero, id)?.desc;
    }

    function limits(owner, row, path, name, value) {
        const [section, group] = path;
        let min = value < 0 ? -100000 : 0,
            max = Math.max(100000, value);
        let integer = false,
            live = false,
            bounded = false;
        const limit = (lo, hi, whole = false) => {
            bounded = true;
            min = lo;
            max = hi;
            integer = whole;
            live = value >= lo && value <= hi && (!whole || Number.isInteger(value));
        };
        if (section === 'modules' && path.length <= 4) {
            switch (group) {
                case 'damage':
                    if (name === 'finalWeight') limit(0.01, 100);
                    else if (/Ratio$|Multiplier$|Growth$|Ad$|^ad$/.test(name)) limit(0, 100);
                    else limit(0, 100000);
                    break;
                case 'timing':
                    if (['cooldown', 'cooldowns', 'internalCooldown'].includes(name)) limit(0, 3600);
                    if (['windup', 'duration', 'markDuration', 'revealDuration', 'stealthDuration'].includes(name))
                        limit(0, 300);
                    if (['recharge', 'interval', 'castInterval', 'tickInterval', 'shotGap'].includes(name))
                        limit(0.02, 300);
                    break;
                case 'cost':
                    if (['manaCost', 'manaRanks', 'manaRefund'].includes(name)) limit(0, 100000);
                    break;
                case 'sequence':
                    if (name === 'tickCount') limit(1, 100, true);
                    else limit(name === 'interval' ? 0.02 : 0, 120);
                    break;
                case 'targeting':
                    if (
                        [
                            'castRange',
                            'width',
                            'radius',
                            'auraRadius',
                            'impactRadius',
                            'aoe',
                            'returnRadius',
                            'splashRadius',
                        ].includes(name)
                    )
                        limit(0, 200);
                    if (name === 'angleRadians') limit(0, Math.PI * 2);
                    if (name === 'angleDegrees') limit(0, 360);
                    if (['maxTargets', 'maxHealTargets'].includes(name)) limit(1, 100, true);
                    break;
                case 'sustain':
                    if (['damageReduction', 'lowHealthRatio'].includes(name)) limit(0, 1);
                    else if (name === 'healInterval') limit(0.02, 300);
                    else if (name.endsWith('Ratio')) limit(0, 100);
                    else limit(0, 100000);
                    break;
                case 'control':
                    if (name === 'slowRatio') limit(0, 1);
                    if (name.endsWith('Duration') || name === 'wallStun') limit(0, 120);
                    break;
                case 'projectile':
                    if (name === 'projectileSpeed') limit(0.1, 1000);
                    if (name === 'projectileRadius') limit(0, 100);
                    if (name === 'minFlightTime') limit(0, 30);
                    break;
                case 'modifiers':
                    if (['dodgeChance', 'enemyAttackSpeedReduction', 'enemyAttackReduction'].includes(name))
                        limit(0, 1);
                    if (name.endsWith('Multiplier')) limit(0.01, 10);
                    if (['attackBonus', 'armorBonus', 'attackSpeedRatio', 'moveSpeedFlat'].includes(name))
                        limit(0, 500);
                    break;
            }
        }
        if (owner === 'chen' && path.slice(0, 3).join('.') === 'shared.mechanics152.passive') {
            if (name === 'stacksPerHit') limit(0, 100, true);
            if (name === 'physicalPerStack') limit(0, 1);
            if (name === 'interval') limit(0.02, 300);
        }
        const field = path.join('.').replace(/\.\d+$/, '');
        const ref = row.id;
        if (extraDimensions[ref]?.includes(field)) limit(0, 200);
        if (field === 'modules.projectile.hitPadding' || field === 'modules.projectile.collisionRadius')
            limit(0, 100);
        if (ref === 'ulpianAnchorThrow' && field === 'modules.special.lineBase') limit(0, 100000);
        if (ref === 'ulpianAnchorThrow' && field === 'modules.special.anchorRefund') limit(0, 300);
        if (ref === 'ulpianAnchorThrow' && field === 'modules.special.lineAdRatio' ||
            ref === 'ulpianAnchorReturn' && field === 'modules.special.returnAdRatio') limit(0, 100);
        if (ref === 'ulpianAnchorReturn' && field === 'modules.movement.returnWindow') limit(0.02, 120);
        if (ref === 'logosDemise' && field === 'mechanism.values.manaPerSecond') limit(0, 1000);
        if (ref === 'cqbwClusterBomb' && field === 'mechanism.values.angles') limit(-180, 180);
        if (ref === 'leeCharm' && field === 'modules.special.anglesRadians') limit(-Math.PI, Math.PI);
        if (ref === 'skadiWave' && ['mechanism.values.halfAngle', 'mechanism.values.final.halfAngle'].includes(field))
            limit(0, 180);
        if (ref === 'mon3trOverload' && field === 'modules.special.biteAngle' ||
            ref === 'talulahCounter' && field === 'modules.special.coneAngle' ||
            ref === 'qiubaiSnow' && field === 'modules.special.opening.angle') limit(0, 360);
        if (owner === 'gladiia' && field === 'mechanism.values.cooldown') limit(0, 3600);
        if (field === 'shared.mechanics1511.rCd' || /^shared\.mechanics1512\.[qer]Cd$/.test(field))
            limit(0, 3600);
        if (owner === 'dionysus' && field === 'shared.modeOverrides.unity.skills.0.range') limit(0.1, 200);
        if (/^shared\.mechanics170\.(jump|bite|overload|aura|dash)Range$/.test(field) ||
            field === 'shared.mechanics167.black.contact' || field === 'shared.mechanics201.pet.dashMaxDistance')
            limit(0, 200);
        if (field === 'shared.molten171.e.base') limit(0, 100000);
        if (field === 'shared.molten171.e.ap') limit(0, 100);
        if (field === 'shared.molten171.e.slow') limit(0, 1);
        if (field === 'shared.molten171.e.slowDuration') limit(0, 120);
        if (field === 'shared.molten171.e.recast') limit(0.02, 120);

        if (section === 'shared' && group === 'modeOverrides') {
            const target = field.slice('shared.modeOverrides.'.length);
            for (const [pattern, low, high, whole] of trainingOverrides[owner] ?? []) {
                if (pattern.test(target)) limit(low, high, whole);
            }
        }
        if (owner === 'chen' && field === 'shared.mechanics152.passive.naturalGain') limit(0, 100, true);
        if (owner === 'surtr' && field === 'shared.mechanics170.passive.emberHp') limit(1, 100000, true);
        if (owner === 'swire2' && field === 'shared.mechanics158.coins.assistWindow') limit(0, 120);
        if (ref === 'nearl2Landing' && field === 'mechanism.values.nonStandardShield') limit(0, 10);
        if (ref === 'nearl2SunSummon' && field === 'mechanism.values.reduction') limit(0, 1);
        if (ref === 'silence2Drone' && field === 'modules.special.healMaxHealthPerSecond') limit(0, 1);

        // Give the planner one specific reason for the existing exclusion.
        // Do not infer live support from a field name or its default value.
        let reason = '';
        if (draftOnly[ref]?.includes(name) ||
            (owner === 'amiya' && field === 'modules.timing.cooldown') ||
            (owner === 'gladiia' && field === 'modules.timing.cooldown') ||
            (row.group === 'main' && owner === 'eyja' && row.i === 2) ||
            (row.group === 'main' && owner === 'nearl2' && /cooldowns|baseDamage|shieldHpRatio/.test(name)) ||
            ((owner === 'crownslayer' || owner === 'viviana') && group === 'damage'))
            reason = 'alternate';
        else if ((field === 'modules.cost.manaCost' && value === 0 && !/\.\d+$/.test(path.join('.'))) ||
            (group === 'targeting' && value === 0 && ['castRange', 'radius'].includes(name) && path.length === 3))
            reason = 'zero';
        else if (!live) {
            if (bounded) reason = 'bounds';
            else if (section === 'shared') reason = group === 'modeOverrides' ? 'override' : 'shared';
            else if (section === 'mechanism' || group === 'special') reason = 'special';
            else reason = 'unverified';
        }
        live = !reason;
        if (!live) {
            min = Math.min(min, value);
            max = Math.max(max, value);
        }
        return { min, max, integer, live, reason };
    }

    const draftReasons = {
        alternate: ['旧值或覆盖', '当前训练可能读取其他字段、模式覆盖或开局缓存，此处不开放实时写入。'],
        zero: ['零值保护', '这里的零可能表示无消耗、无射程或自身施放，不能直接当成普通数值。'],
        bounds: ['范围待核对', '默认值不满足已知的联调范围或整数规则。'],
        override: ['模式覆盖', '不同对局模式读取不同配置，当前训练未确认可单独调整此项。'],
        shared: ['共享参数', '此值可能被多个技能或状态使用，尚未验证整组应用和恢复。'],
        special: ['专属机制', '尚未为此机制验证实时读取、取值限制及恢复行为。'],
        unverified: ['尚未接入', '此字段还没有经过训练场实时生效验证，暂时只用于离线方案。'],
    };
    function draftReason(f) {
        if (f.live) return null;
        if (f.ref === 'ulpianAnchorThrow' && f.name === 'baseDamage')
            return ['旧伤害字段', '乌尔比安 Q 的直线伤害使用「直线基础伤害」lineBase。'];
        if (f.ref === 'ulpianAnchorThrow' && f.name === 'attackDamageRatio')
            return ['旧加成字段', '乌尔比安 Q 的攻击加成使用 lineAdRatio。'];
        if (f.ref === 'ulpianAnchorThrow' && f.name === 'aoe')
            return ['旧范围字段', '直线伤害请调「配置宽度」，标记请调 markDistance。'];
        return draftReasons[f.reason];
    }

    // Validate the compiled pair, so the user can move both endpoints together.
    // Keep incomplete offline drafts importable while the planner is editing.
    function checkRanges(hero) {
        if (hero.key === 'saria') {
            const r = projected(hero, 'sariaCalcification');
            check(r.minRange <= r.range, '塞雷娅 R 最小射程不能大于最大射程');
        } else if (hero.key === 'patriot') {
            const spear = projected(hero, 'patriotCommand').spear;
            check(spear.minRange <= spear.maxRange, '爱国者投矛最小射程不能大于最大射程');
        } else if (hero.key === 'viviana') {
            const r = hero.mechanics196.r;
            check(r.minimumRadius <= r.maximumRadius, '薇薇安娜 R 最小半径不能大于最大半径');
        }
    }

    // Alias a mode override or skill scalar instead of exposing two controls
    // writing to different layers of one stat. Only the compiled solo value wins.
    function attributes(def, fields, rows, bounds) {
        const row = { group: 'base', id: '@base', name: '基础属性', fields: [] };
        const sharedField = path => fields.get(key('@shared', 'shared.' + path));
        function attach(f, name, label, section, limits, note = '') {
            check(f && Number.isFinite(f.before) && !f.attribute, def.ownerId + ' 缺少或重复属性 ' + name);
            if (limits) {
                [f.min, f.max] = limits;
                f.integer = false;
                check(f.before >= f.min && f.before <= f.max, label + ' 超出允许范围');
                f.live = true;
                f.reason = '';
            }
            f.attribute = { key: name, label, section, note };
            row.fields.push(f);
            return f;
        }
        function own(path, name) {
            const k = key(row.id, path), src = path.split('.');
            check(!fields.has(k), '重复的基础属性 ' + path);
            const f = { ref: row.id, k, path, src, name, before: read(def, src) };
            fields.set(k, f);
            return f;
        }
        function stat(name, label, section) {
            const override = sharedField('modeOverrides.unity.base.' + name);
            return attach(override || own('base.' + name, name), name, label, section, bounds[name],
                override ? 'Unity 模式值' : '');
        }
        const blood = def.resourceKind === 'blood';
        stat('hp', '基础生命上限', 'vitals');
        stat('hpPer', '生命成长', 'vitals');
        if (def.resourceKind !== 'none') {
            stat('mp', blood ? '基础血液上限' : '基础法力上限', 'vitals');
            stat('mpPer', blood ? '血液成长' : '法力成长', 'vitals');
            if (blood) attach(sharedField('bloodRegenRatio'), 'bloodRegenRatio', '每秒血液回复比例',
                'vitals', [0, 1], '按血液上限计算');
            else stat('mpRegen', '每秒法力回复', 'vitals');
        }
        stat('ad', '基础攻击力', 'offense');
        stat('adPer', '攻击力成长', 'offense');
        stat('ap', '基础技艺强度', 'offense');
        stat('as', '基础攻击速度', 'offense');
        stat('asPer', '攻速成长', 'offense');
        stat('haste', '技能急速', 'offense');
        stat('armor', '基础护甲', 'defense');
        stat('armorPer', '护甲成长', 'defense');
        stat('mr', '基础法抗', 'defense');
        stat('mrPer', '法抗成长', 'defense');
        stat('speed', '基础移动速度', 'reach');
        const rangeNames = { amiya: '术师普攻距离', typhon: '近视野普攻距离', mon3tr: '医疗普攻距离',
            kaltsit: '本体普攻距离' };
        const range = stat('range', rangeNames[def.ownerId] || '普攻距离', 'reach');
        for (const [form, value] of Object.entries(def.formRanges || {})) {
            if (value === 'base.range') continue;
            const title = { guard: '近卫', medic: '医疗', caster: '术师' }[form] || form;
            attach(own('formRanges.' + form, 'range'), form, title + '普攻距离', 'reach', bounds.range, '独立形态');
        }
        if (def.ownerId === 'mon3tr')
            attach(sharedField('mechanics170.meltdownRange'), 'meltdownRange', '熔毁普攻距离',
                'reach', bounds.range, '独立形态');
        if (def.ownerId === 'typhon') {
            const q = rows.find(r => r.id === 'typhonSight');
            range.attribute.note = '与 Q 共用';
            q.fields.push(range);
            for (const f of q.fields.filter(f => f.ref === q.id && f.name === 'farRange'))
                attach(f, 'farRange.' + f.src[f.src.length - 1], '远视野普攻距离', 'reach', null, '与 Q 各级共用');
        }
        return row;
    }

    function create(def, base, compile) {
        const owner = def.ownerId;
        check(owner === base.key, '干员不匹配');
        const rows = entries(def),
            fields = new Map(),
            revision = stamp(def);
        const shared = { group: 'shared', name: '共享参数', id: '@shared', src: [], fields: [] };
        function walk(row, path, value) {
            if (typeof value === 'number') {
                const text = path.join('.'),
                    k = key(row.id, text);
                const name = path.filter((t) => !/^\d+$/.test(t)).pop();
                if (['version', 'i', 'id', 'slot', 'index'].includes(name) || name.startsWith('__')) return;
                const f = {
                    owner,
                    ref: row.id,
                    path: text,
                    name,
                    before: value,
                    k,
                    src: row.src.concat(path),
                    ...limits(owner, row, path, name, value),
                };
                check(!fields.has(k), '参数重复 ' + k);
                fields.set(k, f);
                row.fields.push(f);
            } else if (value && typeof value === 'object') {
                for (const [k, child] of Object.entries(value)) walk(row, path.concat(k), child);
            }
        }
        walk(shared, ['shared'], def.shared);
        for (const row of rows) {
            const rec = read(def, row.src);
            for (const [mod, data] of Object.entries(rec.modules)) {
                if (!['display', 'references'].includes(mod)) walk(row, ['modules', mod], data);
            }
            walk(row, ['mechanism', 'values'], rec.mechanism?.values);
            for (const f of shared.fields) {
                if (row.refs.some((r) => f.path === 'shared.' + r || f.path.startsWith('shared.' + r + '.')))
                    row.fields.push(f);
            }
            // Show live overrides beside the affected skill. Keep one shared
            // edit identity even when the same path is linked to a talent.
            const modePaths = [];
            if (row.group === 'main') modePaths.push('skills.' + row.i);
            if (row.group === 'extra202') modePaths.push('extraSkill202');
            if (row.group === 'talent') modePaths.push('talents.' + row.i);
            if (rec.mechanism) modePaths.push(rec.mechanism.table + '.' + rec.mechanism.part);
            for (const f of shared.fields) {
                if (!f.live || row.fields.includes(f)) continue;
                const mode = /^shared\.modeOverrides\.(?:unity|local)\.(.*)$/.exec(f.path);
                if (mode && [...modePaths, ...row.refs].some(p => mode[1] === p || mode[1].startsWith(p + '.')))
                    row.fields.push(f);
            }
        }
        // Link derived consumers back to the editable source. For example,
        // Kal'tsit's two commands read one shared pet deployment range.
        const providers = new Map();
        for (const row of rows) {
            const record = read(def, row.src);
            for (const [target, binding] of Object.entries(record.sharedBindings || {})) {
                const from = typeof binding === 'string' ? binding : binding.from;
                const path = 'modules.' + from;
                providers.set(target, row.fields.filter(f =>
                    f.ref === row.id && (f.path === path || f.path.startsWith(path + '.'))));
            }
        }
        for (const row of rows) {
            const record = read(def, row.src);
            const refs = [...row.refs];
            for (const op of Object.values(record.derive || {}))
                if (op?.op === 'shared') refs.push(op.from);
            for (const name of refs) {
                for (const f of providers.get(name) || []) if (!row.fields.includes(f)) row.fields.push(f);
            }
        }
        // Some talents depend on a skill's bound rules table instead of shared.
        for (const row of rows) {
            for (const ref of row.refs) {
                for (const skill of rows.filter((r) => r.group === 'main')) {
                    const rule = read(def, skill.src).mechanism;
                    if (!rule) continue;
                    const prefix = rule.table + '.' + rule.part;
                    if (ref !== prefix && !ref.startsWith(prefix + '.')) continue;
                    const suffix = ref.slice(prefix.length + 1);
                    const path = rule.bind?.[suffix]
                        ? 'modules.' + rule.bind[suffix]
                        : 'mechanism.values' + (suffix ? '.' + suffix : '');
                    for (const f of skill.fields) {
                        if ((f.path === path || f.path.startsWith(path + '.')) && !row.fields.includes(f))
                            row.fields.push(f);
                    }
                }
            }
        }
        if (shared.fields.length) rows.push(shared);
        rows.unshift(attributes(def, fields, rows, compile.baseLimits));
        function resolve(change) {
            check(change && typeof change.ref === 'string' && typeof change.path === 'string', '缺少字段标识');
            const f = fields.get(key(change.ref, change.path));
            check(f && change.ref === f.ref && change.path === f.path, '字段不存在或不可编辑');
            check(change.before === f.before, '原值不匹配，请重新导出方案');
            return f;
        }
        function preview(edits, requireLive = false) {
            check(Array.isArray(edits) && edits.length <= fields.size, '改动数量无效');
            const edited = clone(def),
                seen = new Set();
            for (const change of edits) {
                const f = resolve(change),
                    n = change.value;
                check(!seen.has(f.k), '同一字段不能重复提交');
                seen.add(f.k);
                check(!requireLive || f.live, '该参数仅供试算 ' + f.path);
                check(
                    Number.isFinite(n) && n >= f.min && n <= f.max && (!f.integer || Number.isInteger(n)),
                    f.name + ' 需为 ' + f.min + ' 到 ' + f.max + (f.integer ? ' 之间的整数' : ' 之间的数值')
                );
                const parent = read(edited, f.src.slice(0, -1));
                parent[f.src[f.src.length - 1]] = n;
            }
            try {
                const hero = compile(edited, base);
                if (requireLive) checkRanges(hero);
                return hero;
            } catch (err) {
                if (String(err.message).includes('Invalid tick sequence'))
                    throw Error('末段超出持续时间，请调整段数、前摇、间隔或持续时间。');
                throw err;
            }
        }
        // Session compatibility also includes the compiled hero, live paths and bounds.
        const trainingRevision = stamp([base, [...fields.values()].filter(f => f.live)
            .map(f => [f.k, f.min, f.max, f.integer])]);
        return { owner, revision, trainingRevision, rows, fields, preview, resolve };
    }

    function pack(models, drafts) {
        const operators = [];
        for (const [owner, values] of drafts) {
            if (!values.size) continue;
            const model = models.get(owner);
            const edits = Array.from(values.values());
            model.preview(edits);
            operators.push({ owner, revision: model.revision, edits });
        }
        return { schema, purpose: 'draft', operators };
    }
    function unpack(models, file) {
        check(
            file?.schema === schema && file.purpose === 'draft' && Array.isArray(file.operators),
            '请选择训练版导出的方案，旧版试算稿只能在原工具中复核。'
        );
        const next = new Map();
        for (const { owner, revision, edits } of file.operators) {
            const model = models.get(owner);
            check(model && model.revision === revision && !next.has(owner), '干员版本不匹配或重复 ' + owner);
            model.preview(edits);
            const items = new Map();
            for (const edit of edits) {
                const { ref, path, before, k } = model.resolve(edit);
                if (before !== edit.value) items.set(k, { ref, path, before, value: edit.value });
            }
            next.set(owner, items);
        }
        return next;
    }
    return { schema, create, compiler, projected, description, stamp, pack, unpack, clone, check, key, draftReason, draftReasons };
})();
