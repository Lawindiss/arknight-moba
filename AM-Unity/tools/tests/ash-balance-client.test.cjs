'use strict';
// No Unity process or network access. The real web build runs in a temporary checkout.
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const vm = require('node:vm');
const { spawnSync } = require('node:child_process');
const { main, prepare, verify, locateEditor } = require('../ash-balance/client.cjs');
const checkout = path.resolve(__dirname, '../..');
const version = '2022.3.62f3c1', revision = '1623fc0bbb97', id = '0123456789abcdef0123456789abcdef';
const plugins = ['PapiV8.dll', 'PuertsCore.dll', 'ashmatch.dll'];
const bundle = ['Balance/Ash-Balance-V2-Training.html', 'Balance/Data/AshBalanceData.json', 'Balance/开始使用.txt'];
const file = (root, name) => path.join(root, name);
const read = (root, name) => fs.readFileSync(file(root, name), 'utf8');
function put(root, name, value = 'test') {
    const out = file(root, name);
    fs.mkdirSync(path.dirname(out), { recursive: true });
    fs.writeFileSync(out, value);
    return out;
}
function workspace(t) {
    const temp = path.resolve(os.tmpdir());
    const root = fs.mkdtempSync(path.join(temp, 'Ash 训练 ! '));
    t.after(() => {
        assert.equal(path.dirname(root), temp);
        fs.rmSync(root, { recursive: true, force: true, maxRetries: 2 });
    });
    return root;
}
function pe(dll = true, machine = 0x8664) {
    const b = Buffer.alloc(256);
    b.write('MZ');
    b.writeUInt32LE(128, 60);
    b.write('PE\0\0', 128);
    b.writeUInt16LE(machine, 132);
    b.writeUInt16LE(dll ? 0x2002 : 2, 150);
    b.writeUInt16LE(0x20b, 152);
    return b;
}
function output(root) {
    const dir = file(root, '成品 ! 中文 空格');
    put(dir, 'AshTraining.exe', pe(false));
    put(dir, 'UnityPlayer.dll', pe());
    for (const [i, name] of plugins.entries())
        put(dir, 'AshTraining_Data/Plugins/' + (i ? 'x86_64/' : '') + name, pe());
    for (const name of bundle) put(dir, name);
    return dir;
}
function stub(root) {
    put(root, 'unity/ProjectSettings/ProjectVersion.txt',
        'm_EditorVersion: ' + version + '\r\nm_EditorVersionWithRevision: ' + version + ' (' + revision + ')\r\n');
    for (const name of plugins) put(root, 'unity/Assets/Plugins/x86_64/' + name, pe());
    put(root, 'tools/ash-balance/build.cjs', 'exports.dataset = () => ({});');
    return put(root, '编辑器 !/Editor/Unity.exe');
}
function host(editor, product = version, run = () => assert.fail('must not start Unity')) {
    return { platform: 'win32', env: { ASH_UNITY_EDITOR: editor }, run(exe, args, options) {
        if (!exe.endsWith('powershell.exe')) return run(exe, args, options);
        assert.ok(args.includes('-NonInteractive'));
        assert.ok(!args.join(' ').includes(editor));
        assert.equal(options.env.ASH_VERSION_FILE, editor);
        return { status: 0, stdout: product + '\r\n' };
    } };
}

test('Version proof comes from the editor, never from the folder name or a partial match', t => {
    const root = workspace(t), exe = put(root, version + '/Editor/Unity.exe');
    for (const wrong of ['6000.0.38f1', '2022.3.62f3', version + '0', version + ' (bbbbbbbbbbbb)',
        '6000.0.38f1 (' + revision + ')', '2022.3.57f1c2']) {
        assert.throws(() => locateEditor({}, host(exe, wrong)), /LAN\/Ash Balance/);
    }
    assert.throws(() => locateEditor({ check: true }, host(exe, '')), /无版本信息/);
    for (const ok of [version, revision, version + ' (' + revision + ')', '2022.3.62f3 (' + revision + ')'])
        assert.equal(locateEditor({}, host(exe, ok)), exe);
    assert.equal(locateEditor({}, host(exe, '', (command, args, options) => {
        assert.equal(command, exe);
        assert.deepEqual(args, ['-version']);
        assert.equal(options.cwd, path.dirname(exe));
        return { status: 0, stdout: version };
    })), exe);
    for (const result of [{ status: 1, stdout: version }, { status: 0, stdout: '6000.0.38f1' }])
        assert.throws(() => locateEditor({}, host(exe, '', () => result)), /无法确认/);
});

test('Unity Hub custom locations and explicit editor precedence support Chinese paths', t => {
    const root = workspace(t), exe = put(root, '自选路径/Editor/Unity.exe');
    const mock = host(exe);
    mock.env = { APPDATA: root };
    put(root, 'UnityHub/editors-v2.json', JSON.stringify({ data: [{ version, location: [exe] }] }));
    assert.equal(locateEditor({ check: true }, mock), exe);
    mock.env.ASH_UNITY_EDITOR = file(root, '不存在/Unity.exe');
    assert.throws(() => locateEditor({ check: true }, mock), /未找到 Unity.exe/);
    assert.equal(locateEditor({ check: true, unity: exe }, mock), exe);
});

test('--check aggregates actionable errors without opening Unity or writing to the project', async t => {
    const root = workspace(t), exe = put(root, '编辑器/Unity.exe');
    put(root, 'unity/ProjectSettings/ProjectVersion.txt', 'm_EditorVersion: 6000.1.0f1');
    put(root, 'unity/Temp/UnityLockfile');
    put(root, 'unity/Assets/Plugins/x86_64/PapiV8.dll', '');
    put(root, 'unity/Assets/Plugins/x86_64/PuertsCore.dll', pe(true, 0x14c));
    put(root, 'tools/ash-balance/build.cjs', 'exports.dataset = () => { throw Error("stale Config.bytes"); };');
    const snapshot = () => fs.readdirSync(root, { recursive: true }).map(name => [name, fs.statSync(file(root, name)).mtimeMs]);
    const before = snapshot();
    for (const args of [['--check'], []])
        await assert.rejects(main(root, args, host(exe, '')), e => {
            for (const x of ['ProjectVersion.txt', '占用', ...plugins, 'stale Config.bytes', '无版本信息',
                'python -B native/unity-match/restore.py --platform windows']) assert.ok(e.message.includes(x), e.message);
            return true;
        });
    assert.deepEqual(snapshot(), before);
    const good = workspace(t), correct = stub(good);
    await main(good, ['--check', '--unity', correct], host(correct));
    assert.ok(!fs.existsSync(file(good, 'unity/Library')));
    await assert.rejects(main(good, [], host(correct, '6000.0.1f1')), /无法确认/);
    assert.ok(!fs.existsSync(file(good, 'unity/Library')));
});

test('Batch mode requires exit zero, a fresh absolute success marker and a verified player', async t => {
    const root = workspace(t), exe = stub(root), out = output(root);
    const logs = new Set();
    function build(status, message) {
        return main(root, [], host(exe, version, (command, args, options) => {
            assert.equal(command, exe);
            const log = args.at(-1);
            assert.equal(path.dirname(log), file(root, 'unity/Library/AshTraining'));
            assert.ok(!logs.has(log));
            logs.add(log);
            assert.deepEqual(args, ['-batchmode', '-quit', '-projectPath', file(root, 'unity'), '-buildTarget',
                'Win64', '-executeMethod', 'BuildLanClient.TrainingWindows', '-logFile', log]);
            assert.equal(options.env.ASH_TRAINING_NODE, process.execPath);
            assert.ok(!options.shell);
            fs.writeFileSync(log, 'Unity\r\n' + message + '\r\n');
            return { status };
        }));
    }
    const pass = 'ASH_TRAINING_BUILD_PASS ' + out;
    await assert.rejects(build(7, pass), /退出码 7/);
    await assert.rejects(build(0, 'ok'), /ASH_TRAINING_BUILD_PASS/);
    await assert.rejects(build(0, 'ASH_TRAINING_BUILD_PASS relative'), /ASH_TRAINING_BUILD_PASS/);
    await build(0, pass);
    put(out, bundle[1], '');
    await assert.rejects(build(0, pass), /AshBalanceData.json/);
    assert.equal(logs.size, 5);
});

test('--prepare uses a fresh sandbox and the checkout’s real compiler, web page and bridge', async t => {
    const root = workspace(t);
    const inputs = ['tools/build-skills.cjs', 'game/lan-config.json', 'game/lan-core.cjs',
        'game/patriot/hero.json', 'unity/ProjectSettings/ProjectVersion.txt', 'unity/Assets/Resources/FrontEnd/Roster.json',
        'unity/Assets/Resources/Match/Core.bytes', 'unity/Assets/Resources/Match/Config.bytes',
        'unity/Assets/Scripts/Battle/Trials/TrialCore.cs'];
    for (const name of fs.readdirSync(file(checkout, 'tools/ash-balance')))
        if (/\.(cjs|js|json|css|html)$/.test(name)) inputs.push('tools/ash-balance/' + name);
    for (const name of fs.readdirSync(file(checkout, 'game/skills'), { recursive: true }))
        if (/\.(cjs|js|json)$/.test(name)) inputs.push('game/skills/' + name);
    for (const name of inputs) put(root, name, fs.readFileSync(file(checkout, name)));
    put(root, 'unity/Temp/UnityLockfile'); // The editor already owns the open project.
    for (const key of ['../' + id, id.toUpperCase(), id.slice(1), '.', id + '/x', id + '0'])
        await assert.rejects(prepare(root, key), /32 位/);
    assert.ok(!fs.existsSync(file(root, 'unity/Library')));
    // A non-directory at the staging boundary must not be replaced or followed.
    put(root, 'unity/Library', 'preserve');
    await assert.rejects(prepare(root, id), /链接或文件/);
    assert.equal(read(root, 'unity/Library'), 'preserve');
    fs.unlinkSync(file(root, 'unity/Library'));
    const source = require(file(root, 'tools/ash-balance/build.cjs'));
    const calls = [], { dataset } = source;
    // Unity can reserialize an integer as a decimal and omit the final newline.
    // Still refuse stale gameplay data and script bytes, even if they parse.
    const config = 'unity/Assets/Resources/Match/Config.bytes', script = 'unity/Assets/Resources/Match/Core.bytes';
    const canonical = read(root, config);
    const normalized = canonical.trimEnd().replace(/("hp"\s*:\s*\d+)(?=\s*[,}])/, '$1.0');
    assert.notEqual(normalized, canonical.trimEnd());
    const stale = JSON.parse(normalized);
    stale.heroes.chen.base.hp++;
    put(root, config, JSON.stringify(stale));
    assert.throws(() => dataset(root), /Config\.bytes/);
    put(root, config, normalized);
    const oldScript = read(root, script);
    put(root, script, oldScript + '\n');
    assert.throws(() => dataset(root), /Core\.bytes/);
    put(root, script, oldScript);
    let shared;
    t.mock.method(source, 'dataset', dir => {
        calls.push('dataset');
        shared = dataset(dir);
        return shared;
    });
    for (const name of ['writeData', 'build']) {
        const original = source[name];
        t.mock.method(source, name, (...args) => {
            calls.push(name);
            assert.equal(args.at(-1), shared);
            if (name === 'build') assert.equal(args[2], false);
            return original(...args);
        });
    }
    const dir = await main(root, ['--prepare', id], host('unused'));
    assert.deepEqual(calls, ['dataset', 'writeData', 'build']);
    assert.equal(dir, file(root, 'unity/Library/AshTraining/' + id));
    assert.deepEqual(fs.readdirSync(dir).sort(), ['Balance', 'Kit.json']);
    const kit = JSON.parse(read(dir, 'Kit.json')), data = JSON.parse(read(dir, bundle[1]));
    const site = JSON.parse(read(dir, bundle[0]).match(/<script id="data" type="application\/json">([\s\S]*?)<\/script>/)[1]);
    const project = require(file(root, 'tools/ash-balance/project.js'));
    assert.deepEqual(data, project.pack(site));
    assert.deepEqual(kit.owners, Object.keys(data.definitions));
    assert.deepEqual(kit.definitions.map(s => JSON.parse(s)), Object.values(data.definitions));
    assert.deepEqual(Object.keys(kit).sort(), ['definitions', 'owners', 'program']);
    assert.equal(kit.program, '(function(){\n' + source.engine(root) + read(root, 'tools/ash-balance/bridge.js') + '\n})();');
    new vm.Script(kit.program);
    for (const text of ['F9', 'Shift+F9', 'Esc', '连接训练', '应用到训练', '恢复本局默认', '导出方案', '断开'])
        assert.ok(read(dir, bundle[2]).includes(text));
    await assert.rejects(prepare(root, id), { code: 'EEXIST' });
    assert.deepEqual(JSON.parse(read(dir, 'Kit.json')), kit);
    assert.deepEqual(fs.readdirSync(file(root, 'unity/Library/AshTraining')), [id]);
});

test('A failed kit or web build cleans up only the directory created by that invocation', async t => {
    const root = workspace(t);
    stub(root);
    const base = file(root, 'unity/Library/AshTraining');
    put(base, 'another-build/keep.log');
    put(root, 'tools/ash-balance/bridge.js', 'function broken(');
    const source = require(file(root, 'tools/ash-balance/build.cjs'));
    source.engine = () => '';
    source.dataset = () => ({ definitions: {} });
    source.writeData = (dir, output) => put(path.dirname(output), path.basename(output));
    source.build = async () => { throw Error('build interrupted'); };
    await assert.rejects(prepare(root, id), SyntaxError);
    assert.deepEqual(fs.readdirSync(base), ['another-build']);
    put(root, 'tools/ash-balance/bridge.js', 'void 0;');
    await assert.rejects(prepare(root, id), /build interrupted/);
    assert.deepEqual(fs.readdirSync(base), ['another-build']);
    assert.equal(read(base, 'another-build/keep.log'), 'test');
});

test('--verify checks the complete directory, nested plugins, x64 headers and non-empty balance files', async t => {
    const root = workspace(t), dir = output(root);
    assert.equal(verify(dir), dir);
    await main(root, ['--verify', dir], host('unused'));
    for (const name of ['AshTraining.exe', 'UnityPlayer.dll', 'AshTraining_Data/Plugins/PapiV8.dll',
        'AshTraining_Data/Plugins/x86_64/PuertsCore.dll', 'AshTraining_Data/Plugins/x86_64/ashmatch.dll', ...bundle]) {
        const p = file(dir, name), original = fs.readFileSync(p);
        fs.unlinkSync(p);
        assert.throws(() => verify(dir), e => e.message.includes(path.basename(name)));
        fs.writeFileSync(p, '');
        assert.throws(() => verify(dir), e => e.message.includes(path.basename(name)));
        fs.writeFileSync(p, original);
    }
    put(dir, 'AshTraining_Data/Plugins/x86_64/ashmatch.dll', pe(true, 0x14c));
    assert.throws(() => verify(dir), /Windows x64/);
    await assert.rejects(main(root, ['--check', '--verify', dir]), /用法/);
    await assert.rejects(main(root, ['--prepare', id, '--unity', 'Unity.exe']), /用法/);
});

test('BuildTraining.cmd is ASCII CRLF, pauses only for double-click and preserves the exit code', t => {
    const script = read(checkout, 'BuildTraining.cmd');
    assert.doesNotMatch(script, /[^\x00-\x7f]|(?<!\r)\n/);
    assert.match(script, /DisableDelayedExpansion/i);
    assert.match(script, /if "%~1"=="" pause/i);
    if (process.platform !== 'win32') return;
    const root = workspace(t), dir = output(root);
    put(root, 'BuildTraining.cmd', script);
    put(root, 'tools/ash-balance/client.cjs', read(checkout, 'tools/ash-balance/client.cjs'));
    const run = () => spawnSync(process.env.ComSpec, ['/d', '/v:off', '/s', '/c',
        '""' + file(root, 'BuildTraining.cmd') + '" --verify "' + dir + '""'],
    { windowsVerbatimArguments: true, windowsHide: true, encoding: 'utf8', timeout: 15000 });
    const success = run();
    assert.equal(success.status, 0, success.stdout + success.stderr);
    put(dir, bundle[2], '');
    const failure = run();
    assert.equal(failure.status, 1, failure.stdout + failure.stderr);
    assert.ok(failure.stderr.includes('开始使用.txt'));
});
