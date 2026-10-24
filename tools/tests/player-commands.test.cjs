'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const root = path.resolve(__dirname, '..', '..');
const { Match } = require(path.join(root, 'game', 'lan-core.cjs'));
const template = JSON.parse(fs.readFileSync(path.join(root, 'game', 'lan-config.json'), 'utf8'));
const html = fs.readFileSync(path.join(root, 'game', 'moba_single.html'), 'utf8');
const runtimeName = [...html.matchAll(/assets\/(runtime-[^"']+\.js)/g)].at(-1)[1];
const client = fs.readFileSync(path.join(root, 'game', 'assets', runtimeName), 'utf8');

function fixture(hero = 'ulpian', solids = []) {
  const config = structuredClone(template);
  config.solids = solids;
  config.map.walls23 = solids.map((s, i) => ({
    id: `test-wall-${i}`, collision: true, blocking28: true,
    points: [{ x: s.x - s.r, z: s.z - s.r }, { x: s.x + s.r, z: s.z - s.r },
      { x: s.x + s.r, z: s.z + s.r }, { x: s.x - s.r, z: s.z + s.r }]
  }));
  const match = new Match(config, [
    { id: 'player', team: 'A', hero, name: 'player', summons: ['flash', 'heal'] },
    { id: 'enemy', team: 'E', hero: 'wisdel', name: 'enemy', summons: ['flash', 'heal'] }
  ], { fillAI: false });
  match.t = 10;
  const [player, enemy] = match.players;
  for (const p of [player, enemy]) {
    p.x = p === player ? -3 : 0; p.z = 0;
    p.cd = 0; p.target = null; p.attackUntil = 0;
    p.input = { x: 0, z: 0 }; p.dest = null;
    p.fountainSpeed159g = { until: 0, blockedUntil: 100 };
    match.stats(p); p.hp = p.maxHp; p.mp = p.maxMp;
  }
  return { match, player, enemy };
}

const request = enemy => ({ type: 'attack', p: { x: enemy.x, z: enemy.z }, stopToAttack184: true });
const attacks = (match, player) => match.events.filter(e => e.type === 'attack' && e.from === player.id);

test('A stops an existing path and fires in the next stationary simulation tick', () => {
  const { match, player, enemy } = fixture();
  match.intent(player.id, { type: 'moveTo', x: 15, z: 0 });
  player.walkAttackTick153 = match.tickNo;
  const position = { x: player.x, z: player.z };
  assert.equal(match.intent(player.id, request(enemy)), true);
  assert.equal(player.dest, null);
  assert.deepEqual(player.input, { x: 0, z: 0 });
  assert.equal(attacks(match, player).length, 0);
  match.intent(player.id, { type: 'move', x: 0, z: 0 });
  match.tick(.05);
  assert.equal(attacks(match, player).length, 1);
  assert.deepEqual({ x: player.x, z: player.z }, position);
  assert.equal(player.pendingStopAttack184, null);
  assert.ok(player.attackMoveUntil153 > match.t);
});

test('A also stops directional movement without allowing a moving shot', () => {
  const { match, player, enemy } = fixture();
  match.intent(player.id, { type: 'move', x: 1, z: 0 });
  match.tick(.05);
  const x = player.x;
  assert.equal(match.intent(player.id, request(enemy)), true);
  assert.equal(attacks(match, player).length, 0);
  match.tick(.05);
  assert.equal(player.x, x);
  assert.equal(attacks(match, player).length, 1);
});

test('empty, invalid and stunned A orders leave the existing route intact', () => {
  for (const kind of ['empty', 'invalid', 'stunned']) {
    const { match, player, enemy } = fixture();
    match.intent(player.id, { type: 'moveTo', x: 15, z: 0 });
    const destination = player.dest;
    let command = request(enemy);
    if (kind === 'empty') enemy.x = 50;
    if (kind === 'invalid') command.p.x = NaN;
    if (kind === 'stunned') player.stun = 1;
    assert.equal(match.intent(player.id, command), false, kind);
    assert.equal(player.dest, destination, kind);
    assert.equal(player.pendingStopAttack184 ?? null, null, kind);
  }
});

test('a later move supersedes a queued attack; the active windup is preserved', () => {
  const { match, player, enemy } = fixture();
  match.intent(player.id, request(enemy)); match.tick(.05);
  const lockedUntil = player.attackMoveUntil153;
  assert.equal(match.intent(player.id, request(enemy)), true);
  assert.ok(player.pendingStopAttack184);
  assert.equal(match.intent(player.id, { type: 'moveTo', x: -15, z: 0 }), true);
  assert.equal(player.pendingStopAttack184, null);
  const startX = player.x;
  match.tick(.05);
  assert.equal(player.x, startX, 'movement cannot cancel the active attack windup');
  while (match.t <= lockedUntil + .1) match.tick(.05);
  assert.ok(player.x < startX, 'the queued movement starts once the windup allows it');
  assert.equal(attacks(match, player).length, 1, 'the superseded A must not fire later');
});

test('repeated A requests respect the authoritative attack cooldown', () => {
  const { match, player, enemy } = fixture();
  for (let i = 0; i < 50; i++) {
    match.intent(player.id, request(enemy)); match.tick(.05);
  }
  const events = attacks(match, player);
  assert.ok(events.length >= 2 && events.length <= 3);
  for (let i = 1; i < events.length; i++) {
    assert.ok(events[i].time - events[i - 1].time >= player.atkCd - .051);
  }
});

test('hero windup locks exactly 35% of the fired interval without shortening the clip or cooldown', () => {
  const { match, player } = fixture();
  for (const interval of [.1, .4, 1.28, 4]) {
    player.cd = interval;
    match.startAttackMovement153(player, interval);
    assert.ok(Math.abs(player.attackMoveUntil153 - match.t - interval * .35) < 1e-8);
    assert.equal(player.cd, interval);
    assert.equal(player.animUntil, match.t + player.attackDuration153);
  }
  const minion = { alive: true, kind: 'minion', atkCd: 1, cd: 1 };
  match.startAttackMovement153(minion, 1);
  assert.equal(minion.attackDuration153, .9, 'non-hero cadence and movement locks remain unchanged');
  assert.ok(Math.abs(minion.attackMoveUntil153 - match.t - .9) < 1e-8);
});

test('a move buffered during windup starts at 35%, and the next A still waits for full cooldown', () => {
  for (const hero of ['ulpian', 'wisdel', 'mlynar', 'exusiai', 'zuole']) {
    const { match, player, enemy } = fixture(hero);
    match.intent(player.id, request(enemy)); match.tick(.01);
    const first = attacks(match, player).at(-1), interval = player.cd;
    assert.ok(first, hero);
    const lockUntil = player.attackMoveUntil153, clipUntil = player.animUntil, startX = player.x;
    match.intent(player.id, { type: 'moveTo', x: -15, z: 0 });
    assert.equal(player.cd, interval, hero + ': movement must not reset cooldown');
    while (match.t + .01 < lockUntil - 1e-8) {
      match.tick(.01); assert.equal(player.x, startX, hero + ': windup must remain stationary');
    }
    for (let n = 0; n < 3 && player.x === startX; n++) match.tick(.01);
    assert.ok(player.x < startX, hero + ': buffered movement should start at windup end');
    assert.ok(match.t < clipUntil, hero + ': movement should cancel recovery before the full clip ends');
    assert.equal(player.anim, 'move', hero);
    assert.ok(player.cd > interval * .6, hero + ': most cooldown must remain while moving');
    const nextOrderTime = match.t;
    assert.equal(match.intent(player.id, request(enemy)), true);
    let next;
    for (let n = 0; n < 250 && !next; n++) {
      enemy.x = player.x + 3; enemy.z = player.z;
      match.tick(.01);
      next = attacks(match, player).find(e => e.id > first.id);
    }
    assert.ok(next, hero + ': next shot must eventually fire');
    assert.ok(next.time - first.time >= interval - 1e-8, hero + ': moving must not bypass cooldown');
    assert.ok(next.time - first.time <= interval + .021, hero + ': recovery must not add a second cooldown');
    assert.ok(next.time - nextOrderTime > interval * .6, hero + ': the buffered A must wait');
  }
});

test('Mlynar uses the same buffered order without a moving shot or empty swing', () => {
  const { match, player, enemy } = fixture('mlynar');
  match.intent(player.id, { type: 'moveTo', x: 15, z: 0 });
  assert.equal(match.intent(player.id, request(enemy)), true);
  match.tick(.05);
  const event = attacks(match, player)[0];
  assert.ok(event);
  assert.notEqual(event.whiff, true);
});

test('moving A can stop and attack a neutral camp', () => {
  const { match, player, enemy } = fixture();
  enemy.x = 50;
  const camp = match.units.find(u => u.kind === 'camp');
  assert.ok(camp);
  camp.x = 0; camp.z = 0; camp.alive = true; camp.hp = camp.maxHp;
  match.intent(player.id, { type: 'moveTo', x: 15, z: 0 });
  assert.equal(match.intent(player.id, request(camp)), true);
  assert.equal(player.pendingStopAttack184.target, camp.id);
  match.tick(.05);
  assert.equal(attacks(match, player)[0]?.to, camp.id);
});

test('a queued target dying or leaving range does not redirect A to another unit', () => {
  for (const kind of ['dead', 'far']) {
    const { match, player, enemy } = fixture();
    match.intent(player.id, request(enemy));
    if (kind === 'dead') enemy.alive = false;
    else enemy.x = 50;
    match.tick(.05);
    assert.equal(attacks(match, player).length, 0, kind);
    assert.equal(player.pendingStopAttack184, null, kind);
  }
});

function movementContext(match, player) {
  const source = client.slice(client.indexOf('function sendMove38(){'), client.indexOf("for(const type of ['keydown','keyup'])", client.indexOf('function sendMove38(){')));
  const commands = [];
  const context = vm.createContext({
    LAN: { active: true, me: player },
    cameraBasis: () => ({ right: { x: 1, z: 0 }, forward: { x: 0, z: 1 } }),
    movementKey177: () => false, document: { getElementById: () => null },
    lolMoveDir21: () => ({ x: 1, z: 0 }), performance: { now: () => 100 }, lastMove38: 0,
    lanCmd: command => { commands.push(command); return match.intent(player.id, command); }
  });
  vm.runInContext(source, context);
  return { context, commands };
}

test('right-click path survives movement heartbeats and navigates around a wall', () => {
  const solids = Array.from({ length: 15 }, (_, i) => ({ x: 0, z: i - 7, r: .65 }));
  const { match, player, enemy } = fixture('ulpian', solids);
  player.x = -8; enemy.x = 50;
  const goal = { x: 8, z: 0 };
  assert.equal(match.nav.walkLine24(player, goal), false);
  assert.equal(match.intent(player.id, { type: 'moveTo', ...goal }), true);
  const { context, commands } = movementContext(match, player);
  let maxDetour = 0;
  for (let i = 0; i < 120 && player.dest; i++) {
    vm.runInContext('sendMove38()', context);
    match.tick(.05); maxDetour = Math.max(maxDetour, Math.abs(player.z));
  }
  assert.equal(commands.length, 0, 'LOL path-following must not emit a competing directional move');
  assert.ok(maxDetour > 7, 'the route must go around the wall');
  assert.ok(Math.hypot(player.x - goal.x, player.z - goal.z) < 1.5);
});

test('keyboard movement still supersedes an old right-click route', () => {
  const { match, player } = fixture();
  match.intent(player.id, { type: 'moveTo', x: 15, z: 0 });
  const { context, commands } = movementContext(match, player);
  context.lolMoveDir21 = () => null;
  context.movementKey177 = key => key === 'KeyW';
  vm.runInContext('sendMove38()', context);
  assert.equal(commands.length, 1);
  assert.equal(player.dest, null);
  assert.equal(player.input.z, 1);
});

test('the base render loop has no second directional-command sender', () => {
  const begin = client.indexOf('function lanFrame(dt,now)');
  assert.ok(begin >= 0);
  const views = client.indexOf('for(const v of LAN.views.values())', begin);
  assert.ok(views > begin);
  assert.equal(client.slice(begin, views).includes('lanCmd({type:"move"'), false);
});

function targetingContext(send) {
  const target = { id: 'enemy', x: 3, z: 0 };
  const context = vm.createContext({
    LAN: { active: true, id: 'player', token: '' },
    playerPosition181: () => ({ x: 0, z: 0 }), attackRange181: () => 8,
    unitCandidates181: () => [target], mouseWorld: { x: 3, z: 0 },
    TARGETING181: { miniGoal: { x: 15, z: 0 } }, lolMoveTarget21: { x: 15, z: 0 },
    movementRevision184: 0, attackRequest184: 0, performance: { now: () => 100 }, lanCmd: send
  });
  const begin = client.indexOf('function issueAttack181(');
  vm.runInContext(client.slice(begin, client.indexOf('function drawAttackRange181(', begin)), context);
  return context;
}

test('rejected attack acknowledgement does not erase client movement goals', () => {
  const context = targetingContext(() => false);
  vm.runInContext('issueAttack181()', context);
  assert.equal(context.lolMoveTarget21.x, 15);
  assert.equal(context.TARGETING181.miniGoal.x, 15);
});

test('late network acknowledgement cannot cancel a newer movement order', async () => {
  let acknowledge;
  const context = targetingContext(() => new Promise(resolve => { acknowledge = resolve; }));
  vm.runInContext('issueAttack181(); movementRevision184++; lolMoveTarget21={x:25,z:0}; TARGETING181.miniGoal={x:25,z:0}', context);
  acknowledge({ accepted: true }); await new Promise(resolve => setImmediate(resolve));
  assert.equal(context.lolMoveTarget21.x, 25);
  assert.equal(context.TARGETING181.miniGoal.x, 25);
});

test('accepted local attack acknowledgement clears only the superseded movement goals', () => {
  let sent;
  const context = targetingContext(command => { sent = command; return true; });
  vm.runInContext('issueAttack181()', context);
  assert.equal(sent.stopToAttack184, true);
  assert.equal(context.lolMoveTarget21, null);
  assert.equal(context.TARGETING181.miniGoal, null);
});

test('client and server use the same attack-movement rules', () => {
  const server = fs.readFileSync(path.join(root, 'game', 'lan-core.cjs'), 'utf8');
  const section = source => source.slice(source.indexOf('function installAttackMovement153(Match){'), source.indexOf('function installZuoleE154(Match){')).replace(/\r\n/g, '\n').trim();
  assert.equal(section(client), section(server));
});

function animationContext() {
  const entries = [];
  const model = { data: { findAnimation: name => name === 'Attack' ? { name, duration: 1 } : null },
    state: { setAnimation: () => { const entry = {}; entries.push(entry); return entry; } }, type: { attack: 'Attack' } };
  const unit = { id: 'player', hero: 'ulpian', alive: true, anim: 'attack', as: 1, atkCd: 1, attackMoveUntil153: 10.35 };
  const event = { id: 1, time: 10, attackDuration153: .81, attackMoveUntil153: 10.35 };
  const context = vm.createContext({
    LAN: { id: unit.id, snapshot: { time: 10 }, views: new Map([['enemy', model]]) },
    NATIVE10: { clock: 0 }, battle: model, hero: { atkAnim: 'Attack', atkScale: 1 },
    HEROES: { ulpian: { atkAnim: 'Attack' } }, mode: 'idle', unit, event,
    schwarzFrameMode149m: u => u.anim === 'move' ? 'walk' : u.anim === 'attack' ? 'attack' : 'idle',
    enemyPlay: (view, next) => { view.mode = next; return next; }
  });
  const begin = client.indexOf('const ATTACK_ANIMATION149X=');
  vm.runInContext(client.slice(begin, client.indexOf('const attackSyncBase149x=', begin)), context);
  return { context, entries, model };
}

test('local attack recovery retains the full clip but yields to movement after windup', () => {
  const { context, entries } = animationContext();
  vm.runInContext('attackStart149x(unit,event)', context);
  assert.ok(Math.abs(entries[0].timeScale - 1 / .81) < 1e-8, 'do not compress the full clip into 35%');
  context.unit.anim = 'move'; context.LAN.snapshot.time = 10.2; context.NATIVE10.clock = .2;
  assert.equal(vm.runInContext('schwarzFrameMode149m(unit)', context), 'attack');
  context.unit.attackMoveUntil153 = 0; context.LAN.snapshot.time = 10.36; context.NATIVE10.clock = .36;
  assert.equal(vm.runInContext('schwarzFrameMode149m(unit)', context), 'walk');
  assert.equal(vm.runInContext('ATTACK_ANIMATION149X.holds.has(unit.id)', context), false);
});

test('remote attack recovery also yields to a movement snapshot after windup', () => {
  const { context, model } = animationContext();
  context.unit.id = 'enemy'; model.net = context.unit;
  vm.runInContext('attackStart149x(unit,event)', context);
  context.unit.anim = 'move'; context.unit.attackMoveUntil153 = 0;
  context.LAN.snapshot.time = 10.4; context.NATIVE10.clock = .4;
  vm.runInContext("enemyPlay(LAN.views.get('enemy'),'move')", context);
  assert.equal(model.mode, 'move');
});

test('a delayed attack event cannot replay recovery over newer movement', () => {
  const { context, entries } = animationContext();
  context.unit.anim = 'move'; context.unit.attackMoveUntil153 = 0;
  context.LAN.snapshot.time = 10.4;
  vm.runInContext('attackStart149x(unit,event)', context);
  assert.equal(entries.length, 0);
});

test('delayed snapshots catch up the clip without accelerating it or discarding idle recovery', () => {
  const { context, entries } = animationContext();
  context.LAN.snapshot.time = 10.4; context.unit.attackMoveUntil153 = 0; context.unit.anim = 'idle';
  vm.runInContext('attackStart149x(unit,event)', context);
  assert.ok(Math.abs(entries[0].timeScale - 1 / .81) < 1e-8);
  assert.ok(Math.abs(entries[0].trackTime - .4 / .81) < 1e-8);
  assert.ok(vm.runInContext('attackHeld149x(unit)', context), 'without movement the remaining recovery still plays');
});

test('a cancelled attack cannot restart from a residual attack pose during cooldown', () => {
  const { context, entries } = animationContext();
  vm.runInContext('attackStart149x(unit,event)', context);
  context.unit.anim = 'move'; context.unit.attackMoveUntil153 = 0;
  context.LAN.snapshot.time = 10.4; context.NATIVE10.clock = .4;
  assert.equal(vm.runInContext('schwarzFrameMode149m(unit)', context), 'walk');
  context.unit.anim = 'attack'; context.mode = 'idle';
  assert.equal(vm.runInContext('schwarzFrameMode149m(unit)', context), 'idle');
  assert.equal(entries.length, 1, 'a queued A or residual pose cannot create another attack clip');
});

test('a completed clip cannot rewind before the next authoritative attack event', () => {
  const { context, entries } = animationContext();
  vm.runInContext('attackStart149x(unit,event)', context);
  entries[0].animationEnd = 1; entries[0].trackTime = 1;
  context.NATIVE10.clock = .8; context.LAN.snapshot.time = 10.8;
  context.unit.attackMoveUntil153 = 0; context.mode = 'idle';
  assert.equal(vm.runInContext('schwarzFrameMode149m(unit)', context), 'idle');
  assert.equal(vm.runInContext('attackHeld149x(unit)', context), null);
});

test('a genuinely new attack event can start the next clip after cooldown', () => {
  const { context, entries } = animationContext();
  vm.runInContext('attackStart149x(unit,event)', context);
  context.unit.anim = 'move'; context.unit.attackMoveUntil153 = 0;
  context.LAN.snapshot.time = 10.4; context.NATIVE10.clock = .4;
  vm.runInContext('schwarzFrameMode149m(unit)', context);
  context.unit.anim = 'attack'; context.unit.attackMoveUntil153 = 11.65;
  context.LAN.snapshot.time = 11.3; context.NATIVE10.clock = 1.3;
  context.event = { id: 2, time: 11.3, attackDuration153: .81, attackMoveUntil153: 11.65 };
  vm.runInContext('attackStart149x(unit,event)', context);
  assert.equal(entries.length, 2);
  assert.equal(vm.runInContext('schwarzFrameMode149m(unit)', context), 'attack');
});

test('a remote cancelled clip cannot be restarted by a residual attack pose', () => {
  const { context, model } = animationContext();
  context.unit.id = 'enemy'; model.net = context.unit;
  vm.runInContext('attackStart149x(unit,event)', context);
  context.unit.anim = 'move'; context.unit.attackMoveUntil153 = 0;
  context.LAN.snapshot.time = 10.4; context.NATIVE10.clock = .4;
  vm.runInContext("enemyPlay(LAN.views.get('enemy'),'move')", context);
  context.unit.anim = 'attack';
  vm.runInContext("enemyPlay(LAN.views.get('enemy'),'attack')", context);
  assert.equal(model.mode, 'idle');
});

test('the base render loop cannot replay a basic attack without a new attack event', () => {
  const played = [];
  const context = vm.createContext({
    killFeed: [], LAN: { me: { id: 'player', alive: true, face: 1 }, lastRx: 100 },
    document: { getElementById: () => null }, motionPose182: () => 'attack', mode: 'idle', face: 1,
    hero: { atkAnim: 'Attack' }, heroIdleAnim: () => 'Idle',
    battle: { state: { setAnimation: (...args) => played.push(args) } }, build: {},
    ATTACK_ANIMATION149X: { actions: new Map([['player', { basic: true }]]) }
  });
  const begin = client.indexOf('function lanFrame(dt,now)');
  vm.runInContext(client.slice(begin, client.indexOf('for(const v of LAN.views.values())', begin)) + '}', context);
  vm.runInContext('lanFrame(.05,100)', context);
  assert.equal(played.length, 0, 'only a new authoritative attack event may restart the basic attack clip');
  context.mode = 'idle'; context.ATTACK_ANIMATION149X.actions.set('player', { basic: false });
  vm.runInContext('lanFrame(.05,100)', context);
  assert.equal(played.length, 1, 'skill pose dispatch remains intact');
});

test('a new skill may still replace an ended basic attack pose', () => {
  const { context, entries } = animationContext();
  vm.runInContext('attackStart149x(unit,event)', context);
  entries[0].animationEnd = 1; entries[0].trackTime = 1;
  vm.runInContext("ATTACK_ANIMATION149X.actions.set(unit.id,{id:2,basic:false})", context);
  assert.equal(vm.runInContext('schwarzFrameMode149m(unit)', context), 'attack');
});

test('A during cooldown preserves click-to-move and walking instead of stopping for a dry attack', () => {
  const { match, player, enemy } = fixture();
  player.cd = 1;
  match.intent(player.id, { type: 'moveTo', x: 20, z: 0 });
  match.tick(.05);
  const destination = player.dest, path = player.path, x = player.x;
  const cd = player.cd;
  assert.equal(player.anim, 'move');
  assert.equal(match.intent(player.id, request(enemy)), true);
  assert.equal(player.dest, destination, 'cooldown A must not erase the existing route');
  assert.equal(player.path, path, 'cooldown A must not rebuild or stop the existing path');
  assert.equal(player.anim, 'move');
  assert.equal(player.cd, cd);
  // The client may clear its marker after ACK and emit a zero-direction heartbeat.
  match.intent(player.id, { type: 'move', x: 0, z: 0 });
  match.tick(.05);
  assert.ok(player.x > x, 'walking must continue during the queued cooldown');
  assert.equal(player.anim, 'move');
  assert.equal(attacks(match, player).length, 0);
});

test('repeated cooldown A keeps directional movement without restarting an attack', () => {
  const { match, player, enemy } = fixture();
  player.cd = 1;
  match.intent(player.id, { type: 'move', x: 1, z: 0 });
  for (let n = 0; n < 8; n++) {
    const x = player.x;
    assert.equal(match.intent(player.id, request(enemy)), true);
    match.tick(.05);
    assert.ok(player.x > x);
    assert.equal(player.anim, 'move');
    assert.equal(attacks(match, player).length, 0);
  }
});

test('a target leaving range during cooldown cancels the queued A without interrupting movement', () => {
  const { match, player, enemy } = fixture();
  player.cd = .5;
  match.intent(player.id, { type: 'moveTo', x: -30, z: 0 });
  assert.equal(match.intent(player.id, request(enemy)), true);
  enemy.x = 50;
  match.tick(.05);
  assert.equal(player.pendingStopAttack184, null);
  assert.ok(player.dest, 'losing an unready A target must not discard the movement goal');
  assert.equal(player.anim, 'move');
  assert.ok(player.x < -3);
});

test('a newer move cancels cooldown A, and it cannot fire when cooldown later finishes', () => {
  const { match, player, enemy } = fixture();
  player.cd = .3;
  match.intent(player.id, { type: 'moveTo', x: 15, z: 0 });
  match.intent(player.id, request(enemy));
  assert.ok(player.dest);
  match.intent(player.id, { type: 'moveTo', x: -15, z: 0 });
  assert.equal(player.pendingStopAttack184, null);
  for (let i = 0; i < 10; i++) match.tick(.05);
  assert.equal(attacks(match, player).length, 0);
  assert.ok(player.x < -3);
});
