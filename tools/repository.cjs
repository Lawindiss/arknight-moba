'use strict';
const fs = require('node:fs');
const path = require('node:path');

const rootFiles = [
  'moba_single.html', 'lan-server.cjs', 'lan-core.cjs', 'lan-config.json',
  'PRTS地图编辑器.html', 'editor-map.js', 'assets-manifest.json', '地图工作室说明.txt'
];
const assetExtensions = new Set([
  '.png', '.webp', '.jpg', '.jpeg', '.gif', '.svg', '.wav', '.ogg', '.mp3',
  '.mp4', '.webm', '.js', '.json', '.txt', '.bin', '.skel', '.atlas',
  '.woff', '.woff2', '.ttf', '.otf'
]);
const forbiddenExtension = /\.(?:exe|dll|msi|apk|aab|ipa|jks|keystore|p12|pfx|pem|key|mobileprovision|bundle|zip|7z)$/i;
const forbiddenName = /(?:^\.env(?:\.|$)|credentials|(?:^|[._-])secrets?(?:[._-]|$)|(?:^|[._-])private[._-]?key(?:[._-]|$))/i;
const isForbidden = name => forbiddenExtension.test(name) || forbiddenName.test(path.basename(name));
function assertAssetName(name) {
  if (!/^[A-Za-z0-9][A-Za-z0-9._-]*$/.test(name) || name.includes('..')) {
    throw Error('Unsafe manifest resource path: ' + name);
  }
}
function inspectGame(game, { allowExcluded = false } = {}) {
  for (const name of rootFiles) {
    if (!fs.lstatSync(path.join(game, name), { throwIfNoEntry: false })?.isFile()) {
      throw Error('Missing game file: ' + name);
    }
  }
  const manifest = JSON.parse(fs.readFileSync(path.join(game, 'assets-manifest.json'), 'utf8').replace(/^\uFEFF/, ''));
  if (!manifest || Array.isArray(manifest) || typeof manifest !== 'object') throw Error('Invalid resource manifest.');
  const accepted = {}, excluded = [];
  for (const [name, meta] of Object.entries(manifest)) {
    assertAssetName(name);
    if (isForbidden(name)) {
      if (!allowExcluded) throw Error('Forbidden manifest resource: assets/' + name);
      excluded.push(name);
      continue;
    }
    if (!assetExtensions.has(path.extname(name).toLowerCase())) throw Error('Unreviewed asset type: assets/' + name);
    const stat = fs.lstatSync(path.join(game, 'assets', name), { throwIfNoEntry: false });
    if (!stat?.isFile()) throw Error('Missing resource: assets/' + name);
    if (!meta || !Number.isSafeInteger(meta.bytes) || stat.size !== meta.bytes) throw Error('Resource byte count mismatch: assets/' + name);
    if (stat.size > 100 * 1024 * 1024) throw Error('Resource exceeds 100 MiB: assets/' + name);
    accepted[name] = meta;
  }
  if (!Object.keys(accepted).length) throw Error('Empty resource manifest.');
  return { manifest: accepted, excluded };
}
module.exports = { rootFiles, isForbidden, inspectGame };
