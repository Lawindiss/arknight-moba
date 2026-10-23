'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const net = require('node:net');
const os = require('node:os');
const path = require('node:path');
const { spawn, spawnSync } = require('node:child_process');
const { setTimeout: delay } = require('node:timers/promises');

async function availablePort() {
  const probe = net.createServer();
  await new Promise((resolve, reject) => {
    probe.once('error', reject);
    probe.listen(0, '127.0.0.1', resolve);
  });
  const port = probe.address().port;
  await new Promise((resolve, reject) => probe.close(error => error ? reject(error) : resolve()));
  return port;
}

async function smoke() {
  const build = path.resolve(__dirname, '..', 'dist');
  const game = path.join(build, 'game');
  const manifest = JSON.parse(fs.readFileSync(path.join(game, 'assets-manifest.json'), 'utf8'));
  const config = JSON.parse(fs.readFileSync(path.join(game, 'lan-config.json'), 'utf8'));
  const scripts = Object.keys(manifest).filter(name => name.endsWith('.js'));
  assert.ok(scripts.length > 0, 'The built client must contain JavaScript assets.');
  for (const name of scripts) {
    const result = spawnSync(process.execPath, ['--check', path.join(game, 'assets', name)], {
      encoding: 'utf8', windowsHide: true
    });
    if (result.error) throw result.error;
    assert.equal(result.status, 0, 'Invalid client script: ' + name + '\n' + (result.stderr || '').slice(0, 4000));
  }
  console.log('Client JavaScript syntax passed: ' + scripts.length + ' scripts.');

  const state = fs.mkdtempSync(path.join(os.tmpdir(), 'ark-moba-ci-'));
  let child;
  let closed;
  let spawnError;
  let output = '';
  try {
    const port = await availablePort();
    const base = 'http://127.0.0.1:' + port;
    child = spawn(process.execPath, [path.join(build, 'tools', 'start.cjs'), '--port', String(port)], {
      cwd: build,
      windowsHide: true,
      stdio: ['ignore', 'pipe', 'pipe'],
      env: {
        ...process.env,
        ARK_OPEN_BROWSER: '0',
        ARK_LAN_LOG: path.join(state, 'logs', 'server.log'),
        ARK_BALANCE_SETTINGS_DIR: path.join(state, 'balance'),
        ARK_MAP_STUDIO_DIR: path.join(state, 'maps'),
        ARK_UI_SETTINGS_DIR: path.join(state, 'ui'),
        ARK_REPLAY_DIR: path.join(state, 'replays')
      }
    });
    closed = new Promise(resolve => child.once('close', resolve));
    child.once('error', error => { spawnError = error; });
    const collect = chunk => { output = (output + chunk.toString()).slice(-8000); };
    child.stdout.on('data', collect);
    child.stderr.on('data', collect);

    let status;
    const deadline = Date.now() + 20000;
    while (Date.now() < deadline) {
      if (spawnError) throw spawnError;
      if (child.exitCode !== null || child.signalCode !== null) throw Error('Built server exited during startup.\n' + output);
      try {
        const response = await fetch(base + '/api/status', { signal: AbortSignal.timeout(2000) });
        assert.equal(response.status, 200);
        status = await response.json();
        break;
      } catch {
        await delay(200);
      }
    }
    assert.ok(status, 'Built server did not become ready.\n' + output);
    assert.equal(status.build, config.build, 'The server must use the built game configuration.');
    assert.ok(Array.isArray(status.rooms), 'Status must include the room list.');
    assert.ok(Array.isArray(status.maps) && status.maps.length > 0, 'Status must include playable maps.');

    const page = await fetch(base + '/', { signal: AbortSignal.timeout(5000) });
    assert.equal(page.status, 200, 'The built game entry page must be available.');
    const html = await page.text();
    assert.match(html, /<html[\s>]/i);
    const references = [...html.matchAll(/\bsrc\s*=\s*["']assets\/([^"']+\.js)["']/g)].map(match => match[1]);
    assert.ok(references.length > 0, 'The game entry must load client scripts.');
    for (const name of references) assert.ok(Object.hasOwn(manifest, name), 'Unlisted entry script: ' + name);

    const image = Object.keys(manifest).find(name => name.endsWith('.png') && manifest[name].bytes < 65536);
    assert.ok(image, 'The built game must include a small image for the asset smoke test.');
    const resource = await fetch(base + '/assets/' + image, { signal: AbortSignal.timeout(5000) });
    assert.equal(resource.status, 200, 'The built server must serve game assets.');
    assert.equal((await resource.arrayBuffer()).byteLength, manifest[image].bytes, 'Served asset size must match the manifest.');
    console.log('Built server smoke test passed: /api/status, entry page, script references and binary asset.');
  } finally {
    if (child && child.exitCode === null && child.signalCode === null) child.kill('SIGTERM');
    if (closed) await closed;
    fs.rmSync(state, { recursive: true, force: true });
  }
}

smoke().catch(error => {
  console.error(error.stack || error.message);
  process.exitCode = 1;
});
