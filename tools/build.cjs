'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { check } = require('./check.cjs');

try {
  check();
  const root = path.resolve(__dirname, '..');
  const output = path.join(root, 'dist');
  if (fs.existsSync(output)) throw Error('dist/ already exists. Move or remove the previous build before rebuilding.');
  fs.mkdirSync(path.join(output, 'tools'), { recursive: true });
  fs.cpSync(path.join(root, 'game'), path.join(output, 'game'), { recursive: true });
  fs.cpSync(path.join(root, 'tools'), path.join(output, 'tools'), { recursive: true });
  for (const name of ['package.json', 'README.md', '.gitignore', '.gitattributes']) {
    fs.copyFileSync(path.join(root, name), path.join(output, name));
  }
  console.log('Portable source build created at dist/. Run npm start inside it.');
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
