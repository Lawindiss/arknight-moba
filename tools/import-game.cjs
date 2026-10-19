'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { rootFiles, inspectGame } = require('./repository.cjs');

const sourceArg = process.argv[2];
if (!sourceArg || process.argv.length !== 3) {
  console.error('Usage: npm run import -- "path/to/verified-release/game"');
  process.exit(1);
}
const source = path.resolve(sourceArg);
const target = path.resolve(__dirname, '..', 'game');
if (fs.existsSync(target)) {
  console.error('game/ already exists. Refusing to overwrite the collaboration baseline.');
  process.exit(1);
}
try {
  const { manifest, excluded } = inspectGame(source, { allowExcluded: true });
  fs.mkdirSync(path.join(target, 'assets'), { recursive: true });
  for (const name of rootFiles) {
    if (name !== 'assets-manifest.json') fs.copyFileSync(path.join(source, name), path.join(target, name));
  }
  for (const name of Object.keys(manifest)) fs.copyFileSync(path.join(source, 'assets', name), path.join(target, 'assets', name));
  fs.writeFileSync(path.join(target, 'assets-manifest.json'), JSON.stringify(manifest) + '\n', 'utf8');
  console.log('Imported ' + (rootFiles.length + Object.keys(manifest).length) + ' game files.');
  for (const name of excluded) console.log('Excluded package/signing/credential path: assets/' + name);
  console.log('Run npm run check before creating a commit.');
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
