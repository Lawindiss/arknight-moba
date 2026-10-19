'use strict';
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..');
const game = path.join(root, 'game');
const server = path.join(game, 'lan-server.cjs');
if (!fs.existsSync(server)) {
  console.error('Missing game/lan-server.cjs. Import the verified game baseline first.');
  process.exit(1);
}
const state = path.join(root, '.local');
const locations = {
  ARK_LAN_LOG: path.join(state, 'logs', 'lan-server.log'),
  ARK_BALANCE_SETTINGS_DIR: path.join(state, 'balance'),
  ARK_MAP_STUDIO_DIR: path.join(state, 'maps'),
  ARK_UI_SETTINGS_DIR: path.join(state, 'ui'),
  ARK_REPLAY_DIR: path.join(state, 'replays')
};
for (const [key, fallback] of Object.entries(locations)) {
  if (!process.env[key]) process.env[key] = fallback;
  fs.mkdirSync(key === 'ARK_LAN_LOG' ? path.dirname(process.env[key]) : process.env[key], { recursive: true });
}
process.chdir(game);
process.argv = [process.execPath, server, ...process.argv.slice(2)];
require(server);
