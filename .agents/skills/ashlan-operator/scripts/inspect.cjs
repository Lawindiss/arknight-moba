'use strict';
// Reads the checkout only. Never imports or runs code from the target repository.
const fs = require('node:fs');
const path = require('node:path');
const {isDeepStrictEqual} = require('node:util');

function inspect(root, filter) {
    const read = name => fs.readFileSync(path.join(root, 'AM-Unity', name));
    const json = name => JSON.parse(read(name).toString('utf8').replace(/^\uFEFF/, ''));
    const resources = 'unity/Assets/Resources/';
    const heroes = json('game/lan-config.json').heroes;
    const unity = json(resources + 'Match/Config.bytes').heroes;
    const roster = new Map(json(resources + 'FrontEnd/Roster.json').heroes.map(h => [h.id, h]));
    if (filter && !Object.hasOwn(heroes, filter)) throw Error('未知干员 ID ' + filter);
    const issues = [], counts = {}, rows = [], fields = new Map(), unique = new Set(), modules = {};
    let operators = 0;
    for (const [id, hero] of Object.entries(heroes)) {
        if (filter && id !== filter) continue;
        operators++;
        const definition = json('game/skills/operators/' + id + '.json');
        if (definition.ownerId !== id) issues.push({id,reason:'owner'});
        const required = ['level','hp','hpPer','mp','mpPer','mpRegen','ad','adPer','ap','armor','armorPer',
            'mr','mrPer','as','asPer','speed','haste','range'];
        if (!required.every(k => Number.isFinite(definition.base?.[k])) ||
            !isDeepStrictEqual(definition.base,hero.base) || hero.range !== hero.base?.range)
            issues.push({id,reason:'base stats'});
        if (!['mana','none','blood'].includes(definition.resourceKind) || hero.resourceKind !== definition.resourceKind)
            issues.push({id,reason:'resourceKind'});
        function add(group, entries, source, identity = 'key') {
            const seen = new Set();
            for (const [i, record] of entries.entries()) {
                const slot = group === 'form' ? 'form/' + source.split('.')[1] : group;
                const ref = id + '.' + source + (Array.isArray(hero[source]) || group === 'form' ? '[' + i + ']' : '');
                const name = group === 'main' ? roster.get(id)?.skills?.[i] ?? record.name : record.name;
                const raw = record[identity];
                const key = typeof raw === 'string' ? raw.trim() : '';
                if (!key || seen.has(key)) {
                    const reason = key ? 'duplicate' : raw != null && typeof raw !== 'string' ? 'invalid' : 'missing';
                    issues.push({ref, name, reason, identity});
                }
                seen.add(key);
                counts[group] = (counts[group] || 0) + 1;
                const uid = group==='talent' ? record.talentId : record.skillId;
                const sourceRow = group==='form' ? definition.forms?.[source.split('.')[1]]?.[i] :
                    group==='extra202' ? definition.extra202 :
                    definition[{main:'skills',talent:'talents',extra:'extra'}[group]]?.[i];
                if (!uid || unique.has(uid) || uid!==(sourceRow?.skillId??sourceRow?.talentId))
                    issues.push({ref,uid,reason:'identity'});
                unique.add(uid);
                for(const [section, data] of Object.entries(sourceRow?.modules??{})){
                    if(section==='references')continue;
                    const groupFields=modules[section]??={};
                    for(const field of Object.keys(data)){
                        const entry=groupFields[field]??={count:0,example:uid};
                        entry.count++;
                    }
                }
                rows.push({id,uid,group:slot,key:key||null,name,ref,sourceRow,value:record});
                if (group === 'talent') continue;
                for (const [field, value] of Object.entries(record)) {
                    if (!fields.has(field)) fields.set(field, {count:0, types:new Set(), example:ref});
                    const info = fields.get(field);
                    info.count++;
                    info.types.add(Array.isArray(value) ? 'array' : value === null ? 'null' : typeof value);
                }
            }
        }
        add('main', hero.skills, 'skills');
        add('talent', hero.talents ?? [], 'talents', 'id');
        add('extra', hero.extraSkills ?? [], 'extraSkills');
        if (hero.extraSkill202) add('extra202', [hero.extraSkill202], 'extraSkill202');
        for (const [form, data] of Object.entries(hero.forms1512 ?? {})) {
            add('form', data.skills, 'forms1512.' + form + '.skills');
        }
    }
    const skills = rows.filter(r => r.group !== 'talent').length;
    const result = {
        operators, skills, talents:counts.talent ?? 0, counts, skillFieldCount:fields.size,
        allHeroesEqual:isDeepStrictEqual(heroes, unity),
        coreBytesEqual:read('game/lan-core.cjs').equals(read(resources + 'Match/Core.bytes')),
        issues,modules,uniqueIds:unique.size,
        fields:Object.fromEntries([...fields].sort(([a],[b])=>a.localeCompare(b))
            .map(([k,v])=>[k,{...v, types:[...v.types]}]))
    };
    if (filter) {
        const definition=json('game/skills/operators/'+filter+'.json');
        result.base=definition.base;
        result.resourceKind=definition.resourceKind;
        result.baseBindings=definition.baseBindings;
        result.formRanges=definition.formRanges;
        result.behaviors=definition.behaviors;
        result.shared=definition.shared;
        result.entries = rows;
        result.mechanics = Object.fromEntries(Object.entries(heroes[filter]).filter(([key])=>key.startsWith('mechanics')));
    }
    return result;
}

if (require.main === module) {
    const args = process.argv.slice(2);
    const [root, operator] = args.filter(a=>!a.startsWith('--'));
    if (!root || args.some(a=>a.startsWith('--') && a !== '--strict')) {
        console.error('node inspect.cjs <repository> [operatorId] [--strict]');
        process.exitCode = 2;
    } else {
        const out = inspect(root, operator);
        console.log(JSON.stringify(out, null, 2));
        if (!out.allHeroesEqual || !out.coreBytesEqual || (args.includes('--strict') && out.issues.length))
            process.exitCode = 1;
    }
}
module.exports = {inspect};
