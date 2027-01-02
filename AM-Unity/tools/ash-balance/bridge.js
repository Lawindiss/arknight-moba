// This code and Catalog.cjs come from fixed project paths. The command file
// enters the VM only as a parsed JSON argument, never as executable source.
const { schema, check, create, stamp } = AshBalanceModel;
let link;
function active() {
    check(
        typeof battle !== 'undefined' &&
            battle &&
            ashPracticeAllowed27() &&
            battle.c.devSandbox === true &&
            battle.c.training176 === true &&
            tickSeconds === 0.05 &&
            !battle.c.theresisTrial?.enabled &&
            !battle.c.dukeTrial234?.enabled &&
            !battle.c.hex206?.enabled &&
            !battle.result,
        '仅支持单机自由训练'
    );
    return battle.players.find((p) => p.id === 'local' && !p.bot);
}
function sameState() {
    const p = active();
    check(link && link.match === battle && p === link.player && p.hero === link.owner, '训练场已变化，请重连');
    return p;
}
function replace(hero, edits = []) {
    // Use the same runtime stat pass as the game. The current roster, timers,
    // inventory, buffs and other matches must survive both apply and restore.
    const previous = battle.c;
    const attributes = edits.map(e => link.model.resolve(e).attribute).filter(Boolean);
    const refresh = attributes.length || link.edits.some(e => link.model.resolve(e).attribute);
    for (const { key } of attributes) {
        check(previous.balance149k?.heroes?.[link.owner]?.base?.[key] == null,
            '已有对局基础属性覆盖，请先恢复游戏内配置。');
        if (key === 'as' || key === 'asPer')
            check(battle.attackIntervals176?.map?.[link.owner] == null,
                '训练场已指定攻击间隔，请先在游戏内还原攻击间隔。');
    }
    const players = refresh ? battle.players.filter(p => p.kind === 'hero' && p.hero === link.owner &&
        !p.trainingDummy176 && !p.court234?.body) : [];
    // Kal'tsit also recalculates her deployed pet. Its normal fraction-preserving
    // rule must not replenish a damaged pet during a balance edit.
    const pets = players.length && link.owner === 'kaltsit'
        ? battle.units.filter(u => u.kaltsitPet201 && players.some(p => p.id === u.owner)) : [];
    const saved = [...players, ...pets].map(u => ({ u, hp: u.hp, mp: u.mp }));
    function recompute() {
        for (const p of players) battle.stats(p);
        for (const { u, hp, mp } of saved) {
            check(Number.isFinite(u.maxHp) && u.maxHp > 0, '生命上限无效');
            if (Number.isFinite(hp)) u.hp = u.alive ? Math.max(0, Math.min(hp, u.maxHp)) : 0;
            if (Number.isFinite(mp) && Number.isFinite(u.maxMp))
                u.mp = Math.max(0, Math.min(mp, u.maxMp));
        }
    }
    battle.c = { ...previous, heroes: { ...previous.heroes, [link.owner]: hero } };
    try {
        recompute();
    } catch (error) {
        battle.c = previous;
        recompute();
        throw error;
    }
}
function currentAttributes() {
    const p = link.player;
    // A temporarily borrowed body belongs to a different operator.
    if (p.hero !== link.owner || p.court234?.body) return null;
    const out = { alive: !!p.alive };
    for (const k of ['level', 'hp', 'maxHp', 'mp', 'maxMp', 'ad', 'ap', 'armor', 'mr', 'as', 'speed', 'haste', 'range'])
        if (Number.isFinite(p[k])) out[k] = p[k];
    return out;
}
function receipt(id = '', error = '') {
    const { session, model, owner, sequence, edits, view } = link;
    link.lastId = id;
    link.lastError = error;
    return JSON.stringify({ schema, session, owner, revision: model.revision, trainingRevision: model.trainingRevision,
        sequence, edits, view, attributes: currentAttributes(), id, error });
}
// Heartbeats must not acknowledge a new edit, consume a tick or discard an
// error while the browser is waiting for its original command to complete.
globalThis.ashBalanceRead = function () {
    check(link && link.match === battle, '训练场已变化，请重连');
    return receipt(link.lastId, link.lastError);
};
function trainingView(owner, hero, model) {
    const view = ashHero(owner, hero);
    // Show the actual mode-adjusted text for forms, extra skills and talents.
    // Include no snapshot, unit list or data from a different operator.
    if (owner === 'ulpian') {
        view.lineAllowance = reach(1);
        view.markDistance = hero.skills[0].markDistance;
    }
    view.textById = {};
    for (const row of model.rows) {
        if (row.group === 'shared' || row.group === 'base') continue;
        const skill = AshBalanceModel.projected(hero, row.id);
        if (skill?.desc) view.textById[row.id] = skill.desc;
    }
    return view;
}
function project(hero) {
    // Use the exact same local and Unity mode layers as ashBegin. No other
    // operator's projected row is copied back into the active match.
    const cfg = { ...battle.c, heroes: { ...settings.heroes, [hero.key]: hero } };
    ashSoloBalance123(cfg);
    const next = cfg.heroes[hero.key];
    if (hero.key === 'amiya') next.previewOnly = link.original.previewOnly;
    return next;
}
globalThis.ashBalanceOpen = function ({ session, definition }) {
    const player = active(),
        owner = player.hero;
    check(
        definition?.ownerId === owner && typeof session === 'string' && session.length >= 16,
        '训练干员与本地数据不匹配'
    );
    check(!link || link.match !== battle, '同一训练请勿重复连接');
    const base = settings.heroes[owner];
    const model = create(definition, base, compileOperator);
    const pristine = model.preview([]);
    // Skill IDs, curves, bindings, and descriptions must match the loaded bytes.
    check(stamp(pristine) === stamp(base), '配置与游戏资源版本不同，请先同步并重新进入训练');
    const original = battle.c.heroes[owner];
    const view = trainingView(owner, original, model);
    link = { match: battle, player, owner, model, original, session, view, sequence: 0, edits: [] };
    return receipt();
};
globalThis.ashBalanceApply = function (request) {
    const p = sameState();
    const id = typeof request?.id === 'string' && /^[a-zA-Z0-9-]{1,80}$/.test(request.id) ? request.id : '';
    try {
        check(
            id &&
                request.schema === schema &&
                request.session === link.session &&
                request.owner === link.owner &&
                request.revision === link.model.revision &&
                request.trainingRevision === link.model.trainingRevision,
            '连接或版本不匹配，请重新连接'
        );
        check(
            Number.isSafeInteger(request.issued) && Math.abs(Date.now() - request.issued) <= 10000,
            '请求已过期，请重新应用'
        );
        check(
            Number.isSafeInteger(request.sequence) && request.sequence === link.sequence,
            '本局已更新，请核对后重试'
        );
        check(Array.isArray(request.edits) && request.edits.length <= link.model.fields.size, '改动列表无效');
        check(!p.chen152?.cast && !(p.anim === 'attack' && p.animUntil > battle.t), '正在攻击或施法，请在结束后重试');
        const edits = request.edits.map(({ ref, path, before, value }) => ({ ref, path, before, value }));
        const next = edits.length ? project(link.model.preview(edits, true)) : link.original;
        const view = trainingView(link.owner, next, link.model);
        replace(next, edits);
        link.view = view;
        link.edits = edits;
        link.sequence++;
        return receipt(id);
    } catch (error) {
        return receipt(id, String(error.message).slice(0, 240));
    }
};
globalThis.ashBalanceReceive = function (payload) {
    let request;
    try {
        request = JSON.parse(payload.json);
    } catch {
        return receipt('', '指令格式无效，请重新应用');
    }
    return globalThis.ashBalanceApply(request);
};
globalThis.ashBalanceClose = function () {
    if (link && link.match === battle) replace(link.original);
    link = null;
    return 'ok';
};
