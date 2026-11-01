'use strict';
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
// Unit deltas already enumerate all changed fields; stable rosters use an explicit allowlist.
const OLD='bot:p.bot,connected:p.connected})):snap.roster;',NEXT='bot:p.bot,connected:p.connected,bounty1953:p.bounty1953})):snap.roster;';
function patchServer(s){if(s.includes(NEXT)){U.uniqueIndex(s,NEXT);assert(!s.includes(OLD));return s;}U.uniqueIndex(s,OLD);return U.syntax(s.replace(OLD,NEXT),'bounty1953-server.cjs');}
function normalizeServer(s){if(s.includes(NEXT)){U.uniqueIndex(s,NEXT);return s.replace(NEXT,OLD);}return s;}
module.exports={patchServer,normalizeServer,assets:()=>[]};
