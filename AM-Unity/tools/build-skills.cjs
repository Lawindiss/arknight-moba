'use strict';
// node tools/build-skills.cjs [--check] [--index] [--baseline <previous AM-Unity>]
// Single-file JS is required by both Unity's offline VM and the LAN host.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const { isDeepStrictEqual } = require('node:util');
const { compileOperator, effectInputs, baseLimits, createSkillText, operatorLimits } = require('../game/skills/Catalog.cjs');
const root = path.resolve(__dirname, '..');
const kit = 'game/skills/';
const res = 'unity/Assets/Resources/Match/';
const read = name => fs.readFileSync(path.join(root, name), 'utf8');
const json = name => JSON.parse(read(name));
const list = name => fs.readdirSync(path.join(root, name)).sort();
const packed = obj => JSON.stringify(obj) + '\n';

// The Windows build applies exact source substitutions for contract trials.
// Check them here so editing a behavior cannot silently break trial startup.
function checkTrialHooks(core) {
    const script = read('unity/Assets/Scripts/Battle/Trials/TrialCore.cs').replace(/\r\n/g, '\n');
    function entries(name) {
        const table = script.split(name + '={')[1]?.split('\n};')[0];
        assert(table, 'Missing trial table ' + name);
        return Array.from(table.matchAll(/@"((?:""|[^"])*)",/g), m => m[1].replaceAll('""', '"'));
    }
    const anchors = entries('Anchors');
    const changes = entries('Changes');
    assert(anchors.length && anchors.length === changes.length, 'Trial hooks and replacements differ');
    for (const [i, anchor] of anchors.entries()) {
        assert.equal(core.split(anchor).length, 2, 'Missing or ambiguous trial hook ' + i);
        core = core.replace(anchor, () => changes[i]);
    }
    new Function('module', core);
}

function assembleCore(core) {
    const files = new Set();
    const text = /^\/\/ <skill-text>\r?\n[\s\S]*?^\/\/ <\/skill-text>$/gm;
    assert.equal((core.match(text) || []).length, 1, 'Missing or duplicate skill text runtime');
    core = core.replace(text, () => '// <skill-text>\nconst operatorLimits = Object.freeze(' +
        JSON.stringify(operatorLimits) + ');\nconst SkillText = (' + createSkillText.toString() +
        ')(operatorLimits);\n// </skill-text>');
    const bounds = /^ const FIELDS=.+; \/\* baseLimits \*\/$/gm;
    assert.equal((core.match(bounds) || []).length, 1, 'Missing or duplicate base stat table');
    core = core.replace(bounds, () => ' const FIELDS=' + JSON.stringify(baseLimits) + '; /* baseLimits */');
    const blocks =
        /^\/\/ <skill-source ((?:behaviors|shared)\/[A-Za-z0-9]+\.js)>\r?\n[\s\S]*?^\/\/ <\/skill-source>$/gm;
    const assembled = core.replace(/\r\n/g, '\n').replace(blocks, (_, name) => {
        assert(!files.has(name), 'Duplicate behavior ' + name);
        files.add(name);
        const body = read(kit + name)
            .replace(/\r\n/g, '\n')
            .trimEnd();
        return '// <skill-source ' + name + '>\n' + body + '\n// </skill-source>';
    });
    for (const folder of ['shared', 'behaviors'])
        for (const file of list(kit + folder))
            if (file.endsWith('.js')) assert(files.has(folder + '/' + file), 'Unbound behavior ' + file);
    assert(files.has('shared/Runtime.js'), 'Missing shared runtime');
    assert.equal(assembled.split('// <skill-source ').length - 1, files.size, 'Invalid start marker');
    assert.equal(assembled.split('// </skill-source>').length - 1, files.size, 'Invalid end marker');
    // Parse the concatenated script, including the installers, before writing.
    new Function('module', assembled);
    checkTrialHooks(assembled);
    return assembled;
}

function generate() {
    const host = json('game/lan-config.json'),
        unity = json(res + 'Config.bytes');
    const ids = new Set(),
        owners = new Set(),
        index = [];
    const behaviors = new Set(
        list(kit + 'behaviors')
            .filter(f => f.endsWith('.js'))
            .map(f => f.slice(0, -3))
    );
    const casts = new Set(
        Array.from(
            read(kit + 'behaviors/StandardCasts.js').matchAll(/^ +([a-z][A-Za-z0-9]*)\s*\(\s*\{/gm),
            match => match[1]
        )
    );
    assert.deepEqual(casts, new Set(Object.keys(effectInputs)), 'Effect implementation and field contracts differ');
    const context = {
        features1512: host.features1512,
        // The canonical aura list includes four operators not yet in this roster.
        names: { bibeak: '柏喙', nearl: '临光', whislash: '鞭刃', blemishine: '瑕光',
            ...Object.fromEntries(Object.entries(host.heroes).map(([key, hero]) => [key, hero.name])) },
    };
    for (const file of list(kit + 'operators').filter(f => f.endsWith('.json'))) {
        const d = json(kit + 'operators/' + file),
            k = d.ownerId;
        assert(k + '.json' === file && Object.hasOwn(host.heroes, k), 'Unknown operator ' + file);
        assert(d.behaviors?.length && new Set(d.behaviors).size === d.behaviors.length, 'Invalid behaviors ' + k);
        for (const name of d.behaviors) {
            if (name === 'Patriot' && k === 'patriot') continue; // Separate native plugin and LAN installer.
            assert(behaviors.has(name), 'Missing behavior ' + k + '/' + name);
        }
        for (const row of d.skills)
            if (row.effects || row.castHandler || d.behaviors.includes('StandardCasts')) {
                if (row.castHandler === 'calcification') {
                    assert(!row.effects && d.behaviors.includes('Calcification'), 'Conflicting cast ' + row.skillId);
                    continue;
                }
                assert(
                    d.behaviors.includes('StandardCasts') &&
                        !row.castHandler &&
                        Array.isArray(row.effects) &&
                        row.effects.length &&
                        row.effects.every(name => casts.has(name)),
                    'Unknown effect for ' + row.skillId
                );
            }
        const hero = compileOperator(d, host.heroes[k], ids, context);
        owners.add(k);
        host.heroes[k] = hero;
        unity.heroes[k] = hero;
        const add = (group, rows, source, definitions) => {
            for (const [slot, row] of (rows ?? []).entries())
                index.push({
                    ownerId: k,
                    group,
                    id: row.skillId ?? row.talentId,
                    key: row.key ?? row.id,
                    name: row.name,
                    file: kit + 'operators/' + file,
                    source: source + (group === 'extra202' ? '' : '.' + slot),
                    behaviors: d.behaviors,
                    modules: Object.keys(definitions[slot].modules),
                    maxRank: definitions[slot].maxRank,
                });
        };
        add('main', hero.skills, 'skills', d.skills);
        add('extra', hero.extraSkills, 'extra', d.extra);
        add('extra202', hero.extraSkill202 ? [hero.extraSkill202] : [], 'extra202', [d.extra202]);
        for (const [name, form] of Object.entries(hero.forms1512 ?? {}))
            add(name, form.skills, 'forms.' + name, d.forms[name]);
        add('talent', hero.talents, 'talents', d.talents);
    }
    for (const k of Object.keys(host.heroes)) assert(owners.has(k), 'Missing definition for ' + k);
    assert.equal(ids.size, index.length, 'A stale skill or talent survived compilation');
    assert(isDeepStrictEqual(host.heroes, unity.heroes), 'Unity operator mismatch');
    const script = assembleCore(read('game/lan-core.cjs'));
    const out = new Map([
        ['game/lan-config.json', packed(host)],
        [res + 'Config.bytes', packed(unity)],
        ['game/lan-core.cjs', script],
        [res + 'Core.bytes', script],
        ['game/patriot/hero.json', JSON.stringify(host.heroes.patriot, null, 2) + '\n'],
    ]);
    return { out, index, operators: owners.size };
}
// Additions are allowed in an operator definition. Existing values and the
// non-hero data of each individual platform must remain unchanged in a refactor.
function compareBaseline(directory, out) {
    function compare(old, current, location) {
        if (old == null || typeof old !== 'object') {
            assert.equal(current, old, 'Changed existing value ' + location);
            return;
        }
        assert(current && typeof current === 'object' && Array.isArray(old) === Array.isArray(current),
            'Changed type ' + location);
        if (Array.isArray(old)) assert.equal(current.length, old.length, 'Changed length ' + location);
        for (const [key, value] of Object.entries(old)) {
            assert(Object.hasOwn(current,key), 'Removed ' + location + '.' + key);
            compare(value,current[key],location + '.' + key);
        }
    }
    for (const file of ['game/lan-config.json', res+'Config.bytes']) {
        const {heroes:before,...oldWorld} = JSON.parse(fs.readFileSync(path.resolve(directory,file),'utf8'));
        const {heroes:after,...newWorld} = JSON.parse(out.get(file));
        assert(isDeepStrictEqual(oldWorld,newWorld), 'Changed non-hero data in ' + file);
        compare(before,after,file+'.heroes');
    }
}

function run(args) {
    const at = args.indexOf('--baseline');
    let baseline;
    if (at !== -1) {
        baseline = args[at+1];
        assert(baseline && !baseline.startsWith('--'), 'Expected baseline AM-Unity directory');
        args.splice(at,2,'--check');
    }
    for (const flag of args) assert(['--index', '--check'].includes(flag), 'Unknown build option ' + flag);
    const { out, index, operators } = generate();
    const changes = [...out].filter(([file, content]) => read(file) !== content);
    if (args.includes('--check')) assert(!changes.length, 'Stale outputs: ' + changes.map(c => c[0]).join(', '));
    if (baseline) compareBaseline(baseline,out);
    if (args.includes('--index')) return console.log(JSON.stringify(index, null, 2));
    for (const [file, content] of changes) fs.writeFileSync(path.join(root, file), content);
    const talents = index.filter(x => x.group === 'talent').length;
    console.log(
        JSON.stringify({ operators, skills: index.length - talents, talents, updated: changes.map(c => c[0]),
            preservedExistingValues: baseline ? true : undefined })
    );
}
if (require.main === module) run(process.argv.slice(2));
module.exports = { generate, assembleCore, compareBaseline };
