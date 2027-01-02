'use strict';
// BuildTraining.cmd and the Windows editor menu share this entry point.
// A distributed player uses its own embedded kit and never invokes Node.
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { randomUUID } = require('node:crypto');
const { spawnSync } = require('node:child_process');
const { parseArgs } = require('node:util');

const version = '2022.3.62f3c1', revision = '1623fc0bbb97';
const plugins = ['PapiV8.dll', 'PuertsCore.dll', 'ashmatch.dll'];
const page = 'Ash-Balance-V2-Training.html', payload = 'Data/AshBalanceData.json', guide = '开始使用.txt';
const menu = '请用 Unity ' + version + ' 的菜单「LAN/Ash Balance/构建独立训练版 Windows」。';
const read = file => fs.readFileSync(file, 'utf8');
const tools = root => require(path.join(root, 'tools/ash-balance/build.cjs'));

function checkNode() {
    if (Number(process.versions.node.split('.')[0]) < 22) throw Error('构建机需要 Node.js 22 或更新版本。');
}
function checkProject(root) {
    const project = read(path.join(root, 'unity/ProjectSettings/ProjectVersion.txt')).replace(/^\uFEFF/, '');
    const value = key => project.split(/\r?\n/).find(line => line.startsWith(key + ':'))?.split(':')[1].trim();
    if (value('m_EditorVersion') !== version || value('m_EditorVersionWithRevision') !== version + ' (' + revision + ')')
        throw Error('ProjectVersion.txt 必须指定 Unity ' + version + ' (' + revision + ')。');
}

// Inspect the PE headers without loading native code or reading an entire V8 binary.
function checkBinary(file, dll = true) {
    if (!fs.lstatSync(file, { throwIfNoEntry: false })?.isFile()) throw Error('缺少 Windows x64 文件 ' + file);
    const fd = fs.openSync(file, 'r');
    try {
        const b = Buffer.alloc(64);
        const readAt = (pos, count) => fs.readSync(fd, b, 0, count, pos) === count;
        const offset = readAt(0, 64) && b.readUInt16LE(0) === 0x5a4d && b.readUInt32LE(60);
        if (!offset || offset < 64 || !readAt(offset, 26) || b.readUInt32LE(0) !== 0x4550 ||
            b.readUInt16LE(4) !== 0x8664 || b.readUInt16LE(24) !== 0x20b || !!(b.readUInt16LE(22) & 0x2000) !== dll)
            throw Error('不是有效的 Windows x64 文件 ' + file);
    } finally { fs.closeSync(fd); }
}

function editors(env, explicit) {
    const specified = explicit ?? env.ASH_UNITY_EDITOR;
    if (specified) return [path.resolve(specified.replace(/^"(.*)"$/, '$1'))];
    const locations = new Set();
    function add(folder) {
        if (!folder || !path.isAbsolute(folder)) return;
        if (/Unity\.exe$/i.test(folder)) locations.add(path.resolve(folder));
        else {
            locations.add(path.join(folder, version, 'Editor/Unity.exe'));
            locations.add(path.join(folder, 'Editor/Unity.exe'));
            locations.add(path.join(folder, 'Unity.exe'));
        }
    }
    // Hub installs and manually registered editors may both be on a custom disk.
    if (env.APPDATA) {
        function hub(name) {
            try { return JSON.parse(read(path.join(env.APPDATA, 'UnityHub', name)).replace(/^\uFEFF/, '')); }
            catch { return null; }
        }
        const file = hub('editors-v2.json') ?? hub('editors.json');
        for (const [key, item] of Object.entries(file?.data ?? file ?? {})) {
            if (key !== version && item?.version !== version) continue;
            const values = item?.location ?? item?.path ?? item;
            for (const location of [values].flat()) if (typeof location === 'string') add(location);
        }
        const secondary = hub('secondaryInstallPath.json');
        if (typeof secondary === 'string') add(secondary);
    }
    for (const drive of ['C:/', 'D:/', 'E:/']) {
        for (const folder of ['Program Files/Unity/Hub/Editor', 'Program Files/Unity Hub/Editor',
            'Unity/Hub/Editor', 'Unity Hub/Editor', 'UnityHub/Editor', 'Unity/Editor', 'Unity',
            'UnityEditor', 'UnityEditors', 'Program Files/Unity']) add(path.join(drive, folder));
    }
    for (const base of [env.ProgramW6432, env.ProgramFiles]) if (base) add(path.join(base, 'Unity/Hub/Editor'));
    return [...locations].filter(file => fs.statSync(file, { throwIfNoEntry: false })?.isFile());
}

function provenVersion(raw) {
    const value = raw.trim().replace(/^Unity(?: Editor)?(?: Version)?:?\s+/i, '');
    return value === version || value === revision ||
        /^(?:2022\.3\.62(?:f3(?:c1)?|\.\d+)?)[ _-](?:\(1623fc0bbb97\)|1623fc0bbb97)$/.test(value);
}
function locateEditor({ unity, check }, { env = process.env, run = spawnSync } = {}) {
    const issues = [];
    for (const file of editors(env, unity)) {
        if (path.basename(file).toLowerCase() !== 'unity.exe' ||
            !fs.statSync(file, { throwIfNoEntry: false })?.isFile()) {
            issues.push('未找到 Unity.exe ' + file);
            continue;
        }
        // Keep user paths out of PowerShell code, including quotes, spaces and Unicode.
        const powershell = path.join(env.SystemRoot || 'C:/Windows', 'System32/WindowsPowerShell/v1.0/powershell.exe');
        const query = run(powershell, ['-NoProfile', '-NonInteractive', '-Command',
            '[Diagnostics.FileVersionInfo]::GetVersionInfo($env:ASH_VERSION_FILE).ProductVersion'],
        { env: { ...env, ASH_VERSION_FILE: file }, windowsHide: true, encoding: 'utf8', timeout: 15000 });
        const product = query.status === 0 ? query.stdout.trim() : '';
        if (provenVersion(product)) return file;
        // A numeric Windows file version alone cannot identify the Unity China release.
        // Never execute an editor in --check, or probe one reporting a different release.
        let proof = product;
        if (!check && (!product || /^2022\.3\.62(?:\.\d+)?$/.test(product))) {
            const probe = run(file, ['-version'], {
                cwd: path.dirname(file), windowsHide: true, encoding: 'utf8', timeout: 30000,
            });
            proof = (probe.stdout || probe.stderr || '').trim();
            if (probe.status === 0 && provenVersion(proof)) return file;
        }
        issues.push(file + ' 的版本无法确认为 ' + version + '（' + (proof || '无版本信息') + '）');
    }
    throw Error((issues.length ? issues.join('\n') : '找不到 Unity ' + version + '，请用 --unity 或 ASH_UNITY_EDITOR 指定 Unity.exe。') +
        '\n' + menu);
}

function preflight(root, options, host = {}) {
    const errors = [];
    function attempt(fn) {
        try { return fn(); } catch (e) { errors.push(e.message); }
    }
    if ((host.platform ?? process.platform) !== 'win32') errors.push('独立训练版需要 Windows 构建机。');
    attempt(checkNode);
    attempt(() => checkProject(root));
    if (fs.existsSync(path.join(root, 'unity/Temp/UnityLockfile')))
        errors.push('工程被 Unity 占用。请先保存并关闭此工程，或直接在已打开的编辑器中构建。' + menu);
    const before = errors.length;
    for (const dll of plugins) attempt(() => checkBinary(path.join(root, 'unity/Assets/Plugins/x86_64', dll)));
    if (errors.length !== before)
        errors.push('请在 AM-Unity 下恢复 Windows x64 插件后重试。运行 python -B native/unity-match/restore.py --platform windows');
    attempt(() => tools(root).dataset(root));
    const editor = attempt(() => locateEditor({ ...options, check: options.check || errors.length > 0 }, host));
    if (errors.length) throw Error('构建预检未通过\n' + errors.join('\n'));
    return editor;
}

// Neither an editor-supplied ID nor a redirected Library folder may select
// an arbitrary staging location. Each invocation owns a fresh directory.
function workDir(root) {
    let dir = root;
    for (const name of ['unity', 'Library', 'AshTraining']) {
        dir = path.join(dir, name);
        try { fs.mkdirSync(dir); } catch (e) { if (e.code !== 'EEXIST') throw e; }
        if (!fs.lstatSync(dir).isDirectory()) throw Error('暂存目录不能是链接或文件 ' + dir);
    }
    return dir;
}
const instructions = [
    '灰烬交汇 · 独立训练版',
    '',
    '请先解压整个文件夹，双击 AshTraining.exe，选择干员并进入单机自由训练。保留同包的 Balance 目录。',
    '在训练中按 F9 复制本局连接目录并打开调参网页。Shift+F9 只复制目录，Esc 暂停菜单也有对应按钮。',
    '请用桌面 Edge 或 Chrome 打开同包的 ' + page + '。点击「连接训练」→「选择连接目录」，',
    '在文件夹选择器地址栏粘贴刚复制的路径，按回车，选中该目录并允许读写。不要选择游戏安装目录。',
    '回到游戏继续训练。网页显示本局干员后，选择「仅看可联调」，改值后在两次施法之间点「应用到训练」。',
    '「恢复本局默认」会恢复本局配置并保留网页草稿。需要留存时点「导出方案」。',
    '结束前先恢复本局默认，再断开训练并退出游戏。仅断开网页不会撤销已应用的数值。新一局请重新连接。',
    '',
].join('\r\n');

async function prepare(root, id) {
    if (!/^[0-9a-f]{32}$/.test(id)) throw Error('--prepare 需要 32 位小写十六进制标识。');
    checkNode();
    checkProject(root);
    const base = fs.realpathSync(workDir(root)), dir = path.join(base, id);
    fs.mkdirSync(dir); // Never reuse or clean up a pre-existing ID.
    try {
        const source = tools(root), data = source.dataset(root), balance = path.join(dir, 'Balance');
        const program = '(function(){\n' + source.engine(root) + read(path.join(root, 'tools/ash-balance/bridge.js')) + '\n})();';
        new vm.Script(program, { filename: 'AshTrainingKit.js' });
        const kit = {
            program,
            owners: Object.keys(data.definitions),
            definitions: Object.values(data.definitions).map(d => JSON.stringify(d)),
        };
        source.writeData(root, path.join(balance, payload), data);
        await source.build(root, path.join(balance, page), false, data);
        fs.writeFileSync(path.join(balance, guide), '\uFEFF' + instructions, { flag: 'wx' });
        fs.writeFileSync(path.join(dir, 'Kit.json'), JSON.stringify(kit), { flag: 'wx' });
        return dir;
    } catch (error) {
        if (fs.existsSync(dir) && fs.realpathSync(dir) === dir && path.dirname(dir) === base)
            fs.rmSync(dir, { recursive: true, force: true, maxRetries: 2 });
        throw error;
    }
}

function verify(folder) {
    const data = path.join(folder, 'AshTraining_Data'), found = new Map();
    function scan(dir) {
        if (!fs.lstatSync(dir, { throwIfNoEntry: false })?.isDirectory()) return;
        for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
            const file = path.join(dir, entry.name);
            if (entry.isDirectory()) scan(file);
            else if (entry.isFile()) found.set(entry.name.toLowerCase(), file);
        }
    }
    for (const name of ['AshTraining_Data', 'Balance', 'Balance/Data']) {
        const dir = path.join(folder, name);
        if (!fs.lstatSync(dir, { throwIfNoEntry: false })?.isDirectory()) throw Error('成品缺少目录 ' + dir);
    }
    checkBinary(path.join(folder, 'AshTraining.exe'), false);
    checkBinary(path.join(folder, 'UnityPlayer.dll'));
    scan(path.join(data, 'Plugins'));
    for (const dll of plugins) {
        const file = found.get(dll.toLowerCase());
        if (!file) throw Error('成品的 AshTraining_Data/Plugins 缺少 ' + dll);
        checkBinary(file);
    }
    for (const name of [page, payload, guide]) {
        const file = path.join(folder, 'Balance', name);
        const stat = fs.lstatSync(file, { throwIfNoEntry: false });
        if (!stat?.isFile() || !stat.size) throw Error('成品文件缺失或为空 ' + file);
    }
    return folder;
}

function launch(root, editor, run = spawnSync) {
    const log = path.join(workDir(root), randomUUID() + '.log');
    console.log('正在构建，Unity 日志保存在 ' + log);
    const result = run(editor, ['-batchmode', '-quit', '-projectPath', path.join(root, 'unity'),
        '-buildTarget', 'Win64', '-executeMethod', 'BuildLanClient.TrainingWindows', '-logFile', log],
    { cwd: root, env: { ...process.env, ASH_TRAINING_NODE: process.execPath }, windowsHide: true, stdio: 'inherit' });
    if (result.error) throw result.error;
    if (result.status !== 0) throw Error('Unity 构建失败，退出码 ' + (result.status ?? result.signal) + '。请检查 ' + log);
    const match = read(log).replace(/^\uFEFF/, '').match(/^ASH_TRAINING_BUILD_PASS (.+)$/m);
    const folder = match?.[1].trim();
    if (!folder || !path.isAbsolute(folder) || (process.platform === 'win32' && path.parse(folder).root.length < 3))
        throw Error('未找到有效的 ASH_TRAINING_BUILD_PASS 成品目录，请检查 ' + log);
    return verify(folder);
}

async function main(root, args, host = {}) {
    const { values } = parseArgs({ args, options: {
        check: { type: 'boolean' }, unity: { type: 'string' }, verify: { type: 'string' }, prepare: { type: 'string' },
    } });
    if (Object.values(values).includes('') ||
        (('prepare' in values || 'verify' in values) && Object.keys(values).length !== 1))
        throw Error('用法 BuildTraining.cmd [--check] [--unity <Unity.exe>] 或 BuildTraining.cmd --verify <成品目录>');
    if (values.prepare) return prepare(root, values.prepare);
    if (values.verify) return console.log('成品检查通过 ' + verify(path.resolve(values.verify)));
    const editor = preflight(root, values, host);
    console.log('预检通过，Unity ' + version + ' 位于 ' + editor);
    if (!values.check) console.log('构建完成。请把以下整个文件夹交给策划\n' + launch(root, editor, host.run));
}

if (require.main === module) {
    main(path.resolve(__dirname, '../..'), process.argv.slice(2)).catch(e => {
        console.error(e.message);
        process.exitCode = 1;
    });
}
module.exports = { main, verify, prepare, locateEditor };
