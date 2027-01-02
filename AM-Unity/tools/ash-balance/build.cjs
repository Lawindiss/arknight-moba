'use strict';
// Build from a trusted checkout. Never rewrite Unity assets or the game catalog.
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const project = require('./project.js');
const here = __dirname;
const read = (file) => fs.readFileSync(path.join(here, file), 'utf8');
function engine(root) {
    const catalog = fs.readFileSync(path.join(root, 'game/skills/Catalog.cjs'), 'utf8');
    return (
        read('model.js') +
        '\nconst compileOperator = AshBalanceModel.compiler(function(module, require, structuredClone) {\n' +
        catalog +
        '\n});\n'
    );
}
function toolkit(root) {
    return vm.runInNewContext('(function(){\n' + engine(root) + 'return {...AshBalanceModel, compileOperator};})();');
}
function dataset(root) {
    const load = (p) => JSON.parse(fs.readFileSync(path.join(root, p), 'utf8'));
    const { out, index } = require(path.join(root, 'tools/build-skills.cjs')).generate();
    for (const [name, text] of out) {
        const bytes = fs.readFileSync(path.join(root, name));
        if (bytes.equals(Buffer.from(text))) continue;
        // MatchResources.Sync can reserialize 1 as 1.0 and drop the final newline.
        // Compare ordered JSON only for this resource. Script bytes must still match.
        const equivalent = name === 'unity/Assets/Resources/Match/Config.bytes' &&
            JSON.stringify(JSON.parse(bytes.toString('utf8'))) === JSON.stringify(JSON.parse(text));
        assert(equivalent, '请先同步生成资源 ' + name);
    }
    const { heroes } = load('game/lan-config.json');
    const definitions = {},
        models = toolkit(root);
    let total = 0,
        live = 0,
        attributes = 0;
    for (const [owner, base] of Object.entries(heroes)) {
        const def = (definitions[owner] = load('game/skills/operators/' + owner + '.json'));
        const m = models.create(def, base, models.compileOperator);
        assert.deepEqual(JSON.parse(JSON.stringify(m.preview([]))), base);
        total += m.fields.size;
        attributes += m.rows.find(r => r.group === 'base').fields.length;
        live += [...m.fields.values()].filter((f) => f.live).length;
    }
    const stats = {
        operators: Object.keys(heroes).length,
        skills: index.filter((r) => r.group !== 'talent').length,
        talents: index.filter((r) => r.group === 'talent').length,
        total,
        live,
        attributes,
    };
    const roster = Object.fromEntries(
        load('unity/Assets/Resources/FrontEnd/Roster.json').heroes.map((h) => [
            h.id,
            { role: h.role, search: h.search, skills: h.skills },
        ])
    );
    // Match.line uses reach(1) as a per-side allowance. Read the compiled
    // rule from this checkout so a scale change also reaches offline previews.
    const core = fs.readFileSync(path.join(root, 'game/lan-core.cjs'), 'utf8');
    const lineAllowance = vm.runInNewContext(core + '\n;reach(1)', { module: { exports: {} } });
    assert(Number.isFinite(lineAllowance) && lineAllowance >= 0);
    const versions = project.versions(models, fs.readFileSync(path.join(root, 'game/skills/Catalog.cjs'), 'utf8'), read('model.js'));
    return { definitions, heroes, stats, roster, lineAllowance, versions, labels: JSON.parse(read('labels.json')) };
}
function writeData(root, output, data = dataset(root)) {
    assert(path.basename(output) === project.filename, '数据文件名应为 ' + project.filename);
    const payload = project.pack(data);
    project.prepare(toolkit(root), payload, data);
    fs.mkdirSync(path.dirname(output), { recursive: true });
    const temp = output + '.' + process.pid + '.tmp';
    fs.writeFileSync(temp, JSON.stringify(payload) + '\n', { flag: 'wx' });
    fs.renameSync(temp, output);
    console.log(JSON.stringify({ ...data.stats, output, bytes: fs.statSync(output).size }));
}
async function build(root, output, compact, data = dataset(root)) {
    const encode = compact ? require('sharp') : null;
    // Optional thumbnail optimization. A plain Node build needs no packages.
    async function image(file, size) {
        const p = path.join(root, 'unity/Assets/Resources', file + '.png');
        if (!fs.existsSync(p)) return null;
        let bytes = fs.readFileSync(p);
        if (encode)
            bytes = await encode(bytes)
                .resize({ width: size, withoutEnlargement: true })
                .webp({ quality: 88 })
                .toBuffer();
        return 'data:image/' + (encode ? 'webp' : 'png') + ';base64,' + bytes.toString('base64');
    }
    data.art = {};
    for (const [id, def] of Object.entries(data.definitions)) {
        const asset = (data.art[id] = { portrait: await image('FrontEnd/Portraits/' + id, 240), icons: {} });
        for (const [i, skill] of def.skills.entries())
            asset.icons[skill.skillId] = await image('SkillIcons/' + id + '_' + i, 72);
    }
    const code = [engine(root), read('project.js'), read('session.js'), read('sync.js'), read('app.js')].join('\n');
    const html = read('index.html')
        .replace('/* STYLE */', () => read('style.css'))
        .replace('/* DATA */', () => JSON.stringify(data).replace(/</g, '\\u003c'))
        .replace('/* APP */', () => code.replace(/<\/script/gi, '<\\/script'));
    assert(/\.html$/i.test(output), '输出路径应为 .html 文件');
    fs.mkdirSync(path.dirname(output), { recursive: true });
    fs.writeFileSync(output, html);
    console.log(JSON.stringify({ ...data.stats, output, bytes: Buffer.byteLength(html) }));
}
if (require.main === module) {
    const args = process.argv.slice(2);
    const root = path.resolve(__dirname, '../..');
    const dataOnly = args.includes('--data-only');
    const out = args.find((x) => !x.startsWith('--')) ||
        path.join(here, 'dist', dataOnly ? project.filename : 'Ash-Balance-V2-Training.html');
    Promise.resolve().then(() => dataOnly ? writeData(root, path.resolve(out)) :
        build(root, path.resolve(out), args.includes('--compact'))).catch((e) => {
        console.error(e.message);
        process.exitCode = 1;
    });
}
module.exports = { build, dataset, engine, toolkit, writeData };
