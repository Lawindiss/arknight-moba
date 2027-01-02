'use strict';
(() => {
    const $ = (id) => document.getElementById(id);
    const builtIn = JSON.parse($('data').textContent);
    $('data').remove();
    const kit = { ...AshBalanceModel, compileOperator };
    const initial = AshBalanceProject.prepare(kit, AshBalanceProject.pack(builtIn), builtIn);
    let data = initial.data, { heroes, labels, art, stats } = data;
    const { description, pack, unpack, check, draftReason } = AshBalanceModel;
    const paths = {
        shield: 'M12 3 3 6v6c0 4 4 7 9 10 5-3 9-6 9-10V6L12 3ZM12 7v10M7 12h10',
        folder: 'M3 5a1 1 0 0 1 1-1h5l2 3h9a1 1 0 0 1 1 1v10a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2ZM3 10h18',
        in: 'M12 16V3m-5 8 5 5 5-5M4 16v3a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-3',
        out: 'M12 16V3m-5 5 5-5 5 5M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5',
        help: 'M22 12a10 10 0 1 1-20 0 10 10 0 0 1 20 0M9 9a3 3 0 1 1 5 2l-2 2v1m0 3h.01',
        search: 'M17 10.5a6.5 6.5 0 1 1-13 0 6.5 6.5 0 1 1 13 0M16 16l5 5',
        undo: 'M3 10a9 9 0 1 1 1 7M3 4v6h6',
        send: 'M21 3 3 10l7 3 4 8 7-18ZM10 13 21 3',
        x: 'M6 6 18 18M6 18 18 6',
        right: 'm9 6 6 6-6 6',
        minus: 'M5 12h14',
        plus: 'M5 12h14M12 5v14',
        book: 'M12 6Q7 3 3 5v14q4-2 9 1 5-3 9-1V5q-4-2-9 1v14',
        changes: 'M4 6h16M4 12h16M4 18h16M8 4v4m8 2v4m-6 2v4',
        clock: 'M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0M12 7v5l4 2',
        sequence: 'M2 12h4l3-8 6 16 3-8h4',
        damage: 'M13 2 4 14h7l-1 8 10-13h-8l1-7Z',
        target: 'M20 12a8 8 0 1 1-16 0 8 8 0 1 1 16 0M12 1v6m0 10v6M1 12h6m10 0h6m-10 0a2 2 0 1 0 4 0 2 2 0 1 0-4 0',
        cost: 'M12 2c1 3 7 8 7 13a7 7 0 1 1-14 0c0-5 6-10 7-13Zm-3 13q0 3 3 3',
        talent: 'm12 2 3 7 7 3-7 3-3 7-3-7-7-3 7-3Z',
        stack: 'm3 8 9-5 9 5-9 5-9-5ZM3 12l9 5 9-5M3 16l9 5 9-5',
        list: 'M8 5H6a2 2 0 0 0-2 2v13q0 1 2 1h12q2 0 2-2V7a2 2 0 0 0-2-2h-2M8 3h8v4H8zM8 12h8M8 16h5',
        check: 'm4 13 5 5L20 6',
        link: 'm10 13 4-4M9 7l2-2a5 5 0 1 1 7 7l-2 2M8 10l-2 2a5 5 0 1 0 7 7l2-2',
        alert: 'M12 3 2 21h20L12 3ZM12 10v4m0 3h.01',
    };
    const icon = (name) =>
        `<svg class="ico" aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="${paths[name] || paths.changes}"/></svg>`;
    for (const node of document.querySelectorAll('[data-icon]'))
        node.insertAdjacentHTML('afterbegin', icon(node.dataset.icon));
    const esc = (v) =>
        String(v ?? '').replace(
            /[&<>"']/g,
            (ch) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[ch]
        );
    const models = new Map(initial.models);
    const role = (id) => data.roster[id]?.role || heroes[id].role || '';
    const session = trainingSession(models, (next, msg, statsOnly) => {
        if (statsOnly) {
            const box = $('liveAttributes');
            if (box && next?.owner === owner) box.innerHTML = liveAttributes(next.attributes);
            return;
        }
        if (msg) toast(msg);
        refreshRight();
        if (!next && sync.describe().mode === 'blocked') checkProject();
    }, () => data.lineAllowance);
    let owner = models.has('chen') ? 'chen' : models.keys().next().value;
    let row = models.get(owner).rows.find((r) => r.id === 'chenAbsoluteSlash') || models.get(owner).rows[0];
    let liveOnly = false, projectWarning = '';
    let drafts = new Map(),
        only = false,
        dirty = false,
        waiting = false,
        mode = 'preview',
        toastTimer;
    const model = () => models.get(owner);
    const changes = (id = owner) => drafts.get(id) || new Map();
    const current = (f) => (changes().has(f.k) ? changes().get(f.k).value : f.before);
    const isChanged = (f) => changes().has(f.k);
    const isLive = () => session.state?.owner === owner;
    const ordered = () => [...models.keys()].sort((a, b) => heroes[a].name.localeCompare(heroes[b].name, 'zh-CN'));
    let list = ordered();
    const groupNames = {
        vitals: '生命与资源',
        offense: '攻击与施法',
        defense: '防御',
        reach: '移动与普攻距离',
        sequence: '连段时序',
        timing: '冷却与时间',
        targeting: '目标与范围',
        cost: '消耗与资源',
        damage: '伤害',
        control: '控制',
        sustain: '治疗与护盾',
        modifiers: '属性变化',
        stacks: '层数与触发',
        summon: '召唤',
        projectile: '弹道',
        movement: '位移',
        special: '专属机制',
        ai: 'AI 决策',
        placement: '布阵',
        mechanism: '机制参数',
        shared: '共享机制',
        modeOverrides: '模式覆盖',
    };
    const groupIcons = {
        vitals: 'sequence',
        offense: 'damage',
        defense: 'shield',
        reach: 'target',
        sequence: 'sequence',
        timing: 'clock',
        targeting: 'target',
        cost: 'cost',
        damage: 'damage',
        sustain: 'talent',
        special: 'stack',
    };
    const groupOf = (f) =>
        f.attribute ? f.attribute.section : f.path.startsWith('modules.')
            ? f.path.split('.')[1]
            : f.path.startsWith('shared.modeOverrides.')
              ? 'modeOverrides'
              : f.path.split('.')[0];
    const label = (f) => {
        if (f.attribute) return f.attribute.label;
        if (f.name === 'width' && ['ulpianAnchorThrow', 'ulpianAnchorReturn'].includes(f.ref)) return '配置宽度';
        if (f.name === 'width' && ['mlynarAnger', 'mlynarSorrow'].includes(f.ref)) return '路径半宽';
        if (f.path === 'shared.molten171.e.ap') return '熔火技艺强度系数';
        if (f.path.startsWith('shared.molten171.e.base.')) return '熔火基础伤害';
        if (f.ref === 'nearl2SunSummon' && f.name === 'auraRadius') return '电脑施法检测半径';
        if (f.ref === 'nearl2SunSummon' && f.name === 'reduction') return '耀阳 · 非真实伤害减免';
        if (f.path.startsWith('shared.modeOverrides.')) {
            const label = labels[f.name] || f.name;
            if (f.owner === 'eyja') {
                if (f.path.endsWith('.skills.2.range')) return '冲刺 · 距离';
                if (f.path.endsWith('.skills.2.radius')) return '冲刺 · 路径半宽';
                if (f.path.endsWith('.springRide.duration')) return '骑乘 · 持续时间';
                if (f.name === 'speedAndReductionRatio') return '骑乘 · 移动速度与减伤比例';
            }
            if (f.owner === 'dionysus' && f.path.endsWith('.skills.0.range')) return '施法距离';
            if (f.owner === 'nearl2' && f.name === 'reward') return '灿焰叠满时额外攻击力';
            if (f.owner === 'nearl2' && f.name === 'base') return '基础伤害';
            if (f.owner === 'viviana' && f.name === 'magicTotal') return '全部横扫 · 源石技艺基础伤害';
            if (f.owner === 'viviana' && f.name === 'magicAP') return '全部横扫 · 源石技艺强度系数';
            if (f.path.includes('.springRide.guard.')) return '停驻 · ' + label;
            if (f.path.includes('.springRide.volcano.'))
                return '火山弹 · ' + (f.name === 'maxHits' ? '发射轮数上限' : label);
            if (f.path.includes('.springRide.') && !['duration', 'speedAndReductionRatio'].includes(f.name))
                return '冲刺 · ' + label;
            if (f.path.includes('.finisher.')) return '终结 · ' + label;
        }
        return labels[f.name] || f.name;
    };
    const round = (n) => Number(n.toFixed(8));
    function unit(f) {
        const k = f.name;
        if (f.attribute && ['as', 'asPer', 'speed', 'range', 'farRange', 'meltdownRange', 'mpRegen'].includes(k))
            return { suffix: '', scale: 1, step: k === 'asPer' ? 0.001 : k === 'as' ? 0.01 : 0.1 };
        if (f.k === 'nearl2SunSummon:mechanism.values.reduction' ||
            ['nonStandardShield', 'healMaxHealthPerSecond', 'adRatioPerStack'].includes(k) ||
            /^shared\.modeOverrides\.unity\.mechanics196\.[qer]\.(ap|finalAP|magicAP)(\.|$)/.test(f.path))
            return { suffix: '%', scale: 100, step: 1 };
        if (k === 'angleRadians' || k === 'anglesRadians') return { suffix: '°', scale: 180 / Math.PI, step: 1 };
        if (
            /Ratio$|^(physicalAd|magicAd|physicalPerStack|damageReduction|dodgeChance|enemyAttackSpeedReduction|enemyAttackReduction)$/.test(
                k
            )
        )
            return { suffix: '%', scale: 100, step: 1 };
        if (
            /Duration$|Interval$|Cooldown$|^(cooldowns?|interval|duration|windup|recharge|shotGap|minFlightTime|wallStun)$/.test(
                k
            )
        )
            return { suffix: '秒', scale: 1, step: 0.1 };
        if (['angleDegrees', 'angles', 'coneAngle', 'biteAngle', 'halfAngle'].includes(k) ||
            f.path === 'modules.special.opening.angle') return { suffix: '°', scale: 1, step: 1 };
        if (['anchorRefund', 'returnWindow', 'recast', 'qCd', 'eCd', 'rCd', 'cd', 'assistWindow',
            'firstAttackDelay', 'botMountDelay', 'firstDelay', 'flightTime', 'stun'].includes(k))
            return { suffix: '秒', scale: 1, step: 0.1 };
        if (['shared.molten171.e.ap', 'shared.molten171.e.slow'].includes(f.path))
            return { suffix: '%', scale: 100, step: 1 };
        if (k === 'tickCount') return { suffix: '段', scale: 1, step: 1 };
        return { suffix: '', scale: 1, step: f.integer || Number.isInteger(f.before) ? 1 : 0.01 };
    }
    const show = (f, n) => (Number.isFinite(n) ? String(round(n * unit(f).scale)) : '');
    const formatted = (f, n) => (Number.isFinite(n) ? show(f, n) + unit(f).suffix : '待填写');
    const tag = (str, cls = '') => `<span class="tag ${cls}">${esc(str)}</span>`;
    const portrait = (k) =>
        `<span class="portrait">${art[k]?.portrait ? '<img alt="" loading="lazy" src="' + art[k].portrait + '">' : esc(heroes[k].name[0])}</span>`;
    const rowIcon = (r) =>
        art[owner]?.icons[r.id]
            ? `<img alt="" src="${art[owner].icons[r.id]}">`
            : `<span class="skillmark">${icon(r.group === 'base' ? 'shield' : r.group === 'talent' ? 'talent' : 'stack')}</span>`;
    const prefix = (r) =>
        ({
            main: r.key,
            talent: '天赋',
            base: '',
            shared: '',
            extra: '额外',
            extra202: '额外',
            caster: '术师',
            guard: '近卫',
            medic: '医疗',
        })[r.group] ?? r.group;
    const fieldSearch = (f) => (f.path + ' ' + label(f) + ' ' + groupNames[groupOf(f)]).toLowerCase();
    const query = (box) => $(box).value.trim().toLowerCase();
    const empty = (msg, sub = '') => `<div class="empty">${icon('list')}${esc(msg)}<small>${esc(sub)}</small></div>`;
    function toast(msg) {
        clearTimeout(toastTimer);
        $('toast').textContent = msg;
        $('toast').classList.add('show');
        toastTimer = setTimeout(() => $('toast').classList.remove('show'), 3800);
    }
    function showDialog(title, content, buttons) {
        $('dialogTitle').textContent = title;
        $('dialogBody').innerHTML = content;
        const bar = $('dialogActions');
        bar.replaceChildren();
        for (const [text, action, cls = ''] of buttons) {
            const b = document.createElement('button');
            b.textContent = text;
            b.className = cls;
            b.onclick = () => {
                $('dialog').close();
                if (action) action();
            };
            bar.append(b);
        }
        if (!$('dialog').open) $('dialog').showModal();
    }
    function confirmAction(title, text, yes, fn) {
        showDialog(title, '<p>' + esc(text) + '</p>', [['取消'], [yes, fn, 'primary']]);
    }
    let previousRoster = '',
        previousTabs = '';
    function drawRoster() {
        const fingerprint = JSON.stringify([owner, only, query('search'), list.filter((k) => changes(k).size)]);
        if (fingerprint === previousRoster) return;
        previousRoster = fingerprint;
        const q = query('search');
        const hits = list.filter(
            (id) =>
                (!only || changes(id).size) &&
                (!q ||
                    [
                        id,
                        heroes[id].name,
                        role(id),
                        data.roster[id]?.search,
                        ...models.get(id).rows.flatMap((r) => [r.id, r.name]),
                    ]
                        .join(' ')
                        .toLowerCase()
                        .includes(q))
        );
        $('rosterCount').textContent = hits.length === list.length ? list.length : hits.length + ' / ' + list.length;
        $('modified').textContent = list.filter((k) => changes(k).size).length;
        $('only').classList.toggle('selected', only);
        $('all').classList.toggle('selected', !only);
        $('roster').innerHTML =
            hits
                .map(
                    (
                        k
                    ) => `<button class="person ${k === owner ? 'selected' : ''}" data-owner="${k}" aria-pressed="${k === owner}">
        ${portrait(k)}<span><span class="name">${esc(heroes[k].name)}</span><small>${esc((role(k) || '干员').split(/[·/／|]/)[0])}</small></span><i></i>
        ${changes(k).size ? '<span class="dot"></span>' : ''}${k === owner ? icon('right') : ''}</button>`
                )
                .join('') || empty(only ? '没有符合条件的改动' : '没有匹配的干员');
    }
    function select(k, target, field) {
        owner = k;
        const rows = model().rows;
        row =
            rows.find((r) => r.id === target) ||
            rows.find((r) => r.id.toLowerCase().includes(query('search')) || r.name.includes(query('search'))) ||
            rows[0];
        if (field && !model().fields.get(field)?.live) liveOnly = false;
        $('filter').value = '';
        mode = 'preview';
        const hero = heroes[k];
        $('identity').innerHTML =
            `${portrait(k)}<div><div class="who"><h1>${esc(hero.name)}</h1><span>${esc(k.toUpperCase())}</span></div>
        <p>${esc(role(k))}</p></div><i></i><button class="link" id="resetHero">${icon('undo')}还原该干员</button>`;
        $('resetHero').onclick = () =>
            confirmAction(
                '还原该干员的草稿',
                '仅清除' + hero.name + '的草稿改动，本局已应用值保持不变。',
                '还原草稿',
                () => {
                    drafts.delete(owner);
                    dirty = true;
                    drawFields();
                    refresh();
                }
            );
        drawFields();
        refresh();
        document.querySelector('.workspace').scrollTop = 0;
        document.querySelector('.inspector').scrollTop = 0;
        if (field) {
            const targetBox = [...document.querySelectorAll('#fields input')].find((x) => x.dataset.key === field);
            targetBox?.focus();
            targetBox?.select();
        }
    }
    function drawTabs() {
        const fingerprint = JSON.stringify([owner, row.id, model().rows.map((r) => r.fields.some(isChanged))]);
        if (fingerprint === previousTabs) return;
        previousTabs = fingerprint;
        $('tabs').innerHTML = model()
            .rows.map(
                (r) =>
                    `<button class="${r === row ? 'selected ' : ''}${r.fields.some(isChanged) ? 'hasEdits' : ''}" data-row="${r.id}" aria-pressed="${r === row}" title="${esc(r.id)}">${rowIcon(r)}<span class="tabName">${prefix(r) ? '<b>' + esc(prefix(r)) + '</b>' : ''}${esc(r.name)}</span></button>`
            )
            .join('');
    }
    function inputBox(f, single) {
        const { scale, step, suffix } = unit(f);
        const btn = (s, iconName) =>
            `<button tabindex="-1" class="step" aria-label="${s === 1 ? '增加' : '减少'}${esc(label(f))}" data-step="${s}">${icon(iconName)}</button>`;
        const title = `${f.path}  ·  原始值 ${f.before}  ·  ${f.live ? '可联调' : '仅试算 · ' + draftReason(f)[1]}`;
        return `<div class="control ${isChanged(f) ? 'changed' : ''}" title="${esc(title)}">${single ? btn(-1, 'minus') : ''}<input type="number" aria-label="${esc(label(f))} ${esc(f.path)}" data-key="${esc(f.k)}" step="${f.integer ? 1 : 'any'}" min="${round(f.min * scale)}" max="${round(f.max * scale)}" value="${show(f, current(f))}" placeholder="${show(f, f.before)}" data-inc="${step}">${suffix ? '<span class="unit">' + suffix + '</span>' : ''}${single ? btn(1, 'plus') : ''}</div>`;
    }
    function metric(path, fields, seq) {
        const f = fields[0],
            array = fields.some((g) => /\.\d+$/.test(g.path)),
            n = fields.length;
        const ranked =
            array &&
            row.rank === n &&
            (['timing', 'damage', 'cost', 'control', 'sustain', 'targeting'].includes(groupOf(f)) ||
                (groupOf(f) === 'modeOverrides' && f.live));
        const alias = f.name === 'windup' && seq ? '首段前摇' : f.name === 'interval' && seq ? '段间隔' : label(f);
        const offline = fields.find(item => !item.live);
        const reason = offline && draftReason(offline);
        const info = reason ? '<button class="trialInfo" data-trial="' + esc(offline.k) +
            '" title="' + esc(reason[1]) + '">' + (fields.every(x => !x.live) ? '仅试算' : '部分仅试算') +
            ' · ' + esc(reason[0]) + icon('help') + '</button>' : '';
        const hint = [
            f.attribute?.note,
            f.ref !== row.id && !f.ref.startsWith('@') ? model().rows.find(r => r.id === f.ref)?.name : '',
            ['shared', 'mechanism', 'special', 'modeOverrides'].includes(groupOf(f))
                ? path.replace(/^(modules\.special\.|mechanism.values\.|shared\.)/, '')
                : '',
        ]
            .filter(Boolean)
            .join(' · ');
        return `<div class="metric ${array ? 'array' : ''}"><div class="label" title="${esc(path)}">${esc(alias)}${info}${hint ? '<small>' + esc(hint) + '</small>' : ''}</div>
        <div class="controls ${!array ? 'single' : ''}" style="--n:${Math.min(n, 5)}">${fields.map((g) => `<div>${array ? '<div class="ranks">' + (ranked ? 'Lv.' : '#') + (Number(g.path.split('.').pop()) + 1) + '</div>' : ''}${inputBox(g, !array)}</div>`).join('')}</div>
        <button class="reset" data-reset aria-label="还原${esc(alias)}" title="还原本行" ${fields.some(isChanged) ? '' : 'disabled'}>${icon('undo')}</button></div>`;
    }
    function drawFields() {
        const groups = new Map(),
            q = query('filter');
        for (const f of row.fields) {
            if ((liveOnly && !f.live) || !fieldSearch(f).includes(q)) continue;
            const g = groupOf(f),
                k = f.k.replace(/\.\d+$/, '');
            if (!groups.has(g)) groups.set(g, new Map());
            const m = groups.get(g);
            if (!m.has(k)) m.set(k, []);
            m.get(k).push(f);
        }
        const live = row.fields.filter((f) => f.live).length;
        $('fieldTitle').textContent =
            row.group === 'base' ? '基础属性' : row.group === 'talent' ? '天赋参数' :
                row.group === 'shared' ? '共享参数' : '技能参数';
        $('liveOnly').setAttribute('aria-pressed', String(liveOnly));
        $('fieldCount').textContent = liveOnly ? live + ' / ' + row.fields.length : row.fields.length;
        $('fieldCount').title = live + ' 项可联调，其余仅试算';
        // Keep live controls above sections containing only inactive aliases.
        const sections = [...groups].map(([g, metrics]) => ({
            g, metrics, onlyDraft: [...metrics.values()].every(fields => fields.every(f => !f.live)),
        }));
        $('fields').innerHTML =
            sections.sort((a, b) => Number(a.onlyDraft) - Number(b.onlyDraft))
                .map(({g, metrics, onlyDraft}) => {
                    const seq = g === 'sequence';
                    return `<section class="group"><div class="title">${icon(groupIcons[g] || 'changes')}<h3>${esc(groupNames[g] || g)}</h3><i></i>${onlyDraft ? tag('仅试算', 'warn') : ''}</div>
        <div class="${seq ? 'sequence' : ''}">${[...metrics.values()].map(v => metric(v[0].path.replace(/\.\d+$/, ''), v, seq)).join('')}</div>
        ${seq ? '<div id="timeline"></div>' : ''}</section>`;
                })
                .join('') ||
            empty(
                q ? '没有匹配的参数' : liveOnly ? '该条目暂无可联调参数' : '该条目没有独立的技能数值',
                q
                    ? '请更换关键词'
                    : liveOnly
                      ? '再次点击「仅看可联调」显示全部字段'
                      : '该效果引用基础属性或由机制控制'
            );
        drawTimeline();
    }
    function drawTimeline() {
        const box = $('timeline');
        if (!box) return;
        const sequence = Object.fromEntries(
            row.fields.filter((f) => groupOf(f) === 'sequence').map((f) => [f.name, current(f)])
        );
        const { tickCount: n, windup: w = 0, interval: gap, duration: d } = sequence;
        const end = round(w + (n - 1) * gap);
        if (
            !Number.isInteger(n) ||
            n < 1 ||
            n > 100 ||
            !Number.isFinite(end) ||
            end > d ||
            !(d > 0) ||
            w < 0 ||
            !(gap >= 0)
        ) {
            box.innerHTML = '<div class="notice">请核对段数和时间，末段不能晚于技能结束。</div>';
            return;
        }
        const percent = (t) => round((t / d) * 100) + '%';
        box.innerHTML = `<div class="timeline"><div class="key">命中时序 <b>${n} 段</b><i></i><em>◆ 末段 ${end} 秒</em></div>
        <div class="track" style="--start:${percent(w)};--stop:${percent(end)}">${Array.from({ length: n }, (_, i) => `<span class="${i === n - 1 ? 'end' : ''}" style="left:${percent(w + i * gap)}" title="第 ${i + 1} 段 · ${round(w + i * gap)} 秒"></span>`).join('')}</div>
        <div class="key">0 秒<i></i>${d} 秒</div></div>`;
    }
    function formattedText(after, before) {
        const numbers = (before || '').match(/\d+(?:\.\d+)?%?/g) || [];
        let n = 0;
        return esc(after).replace(/\d+(?:\.\d+)?%?/g, (value) => {
            const tag = before && numbers[n++] !== value ? 'mark' : 'strong';
            return '<' + tag + '>' + value + '</' + tag + '>';
        });
    }
    function aimSummary(slot, allowance, markDistance) {
        if (!slot || !['ulpianAnchorThrow', 'ulpianAnchorReturn'].includes(row.id)) return '';
        if (!Number.isFinite(slot.range) || !Number.isFinite(slot.width) || !Number.isFinite(allowance)) return '';
        const width = round(slot.width + 2 * allowance);
        const mark = row.id === 'ulpianAnchorThrow' && Number.isFinite(markDistance) ? '　标记全宽 <b>' + round(markDistance * 2) + '</b>' : '';
        return '<div class="aimSummary">射程 <b>' + round(slot.range) + '</b>　判定全宽 <b>' + width + '</b>' +
            mark + '<small>配置宽度 ' + round(slot.width) + '，每侧命中补偿 ' + round(allowance) + '</small></div>';
    }
    const statNumber = value => Number.isFinite(value) ? String(Number(value.toFixed(3))) : '—';
    const resourceName = () => ({ none: '', mana: '法力', blood: '血液' })[heroes[owner].resourceKind];
    function liveAttributes(a) {
        if (!a) return '<div class="note">当前处于特殊形态，回到本体后再核对属性。</div>';
        const items = [
            ['生命', statNumber(a.hp) + ' / ' + statNumber(a.maxHp)],
            [resourceName(), statNumber(a.mp) + ' / ' + statNumber(a.maxMp)],
            ['攻击力', statNumber(a.ad)], ['技艺强度', statNumber(a.ap)],
            ['护甲', statNumber(a.armor)], ['法抗', statNumber(a.mr)],
            ['攻速', statNumber(a.as)], ['技能急速', statNumber(a.haste)],
            ['移速', statNumber(a.speed)], ['普攻距离', statNumber(a.range)],
        ];
        return '<div class="statNow"><b>训练实测 · Lv.' + statNumber(a.level) + (a.alive ? '' : ' · 已阵亡') +
            '</b><dl>' + items.filter(([label]) => label).map(([label, value]) =>
                '<div><dt>' + label + '</dt><dd>' + value + '</dd></div>').join('') + '</dl></div>';
    }
    function basePreview(state) {
        const fields = new Map(row.fields.map(f => [f.attribute.key, f]));
        const resource = resourceName();
        const names = [['hp', '生命上限'], ['mp', resource + '上限'], ['ad', '攻击力'], ['ap', '技艺强度'],
            ['armor', '护甲'], ['mr', '法抗'], ['as', '攻速'], ['haste', '技能急速'], ['speed', '移速'], ['range', '普攻距离']];
        const lines = names.filter(([key]) => fields.has(key)).map(([key, name]) => {
            const start = fields.get(key), per = fields.get(key + 'Per');
            const one = current(start), last = one + (per ? current(per) * 17 : 0);
            const value = (n, changed) => '<td' + (changed ? ' class="edited"' : '') + '>' + statNumber(n) + '</td>';
            return '<tr><th scope="row">' + name + '</th>' + value(one, isChanged(start)) +
                value(last, isChanged(start) || (per && isChanged(per))) + '</tr>';
        });
        const hint = resource ? '生命和' + resource : '生命';
        const special = {
            typhon: '表中为近视野距离，远视野按 Q 等级读取。',
            mon3tr: '表中为医疗形态距离，熔毁单独设置。',
            amiya: '表中为术师形态距离，近卫、医疗单独设置。',
            kaltsit: '本体和召唤物按各自比例结算。',
            ray: '成长作用于有弹攻速，空匣和大招单独结算。',
        }[owner] || '';
        return (state ? '<div id="liveAttributes">' + liveAttributes(state.attributes) + '</div>' : '') +
            '<div class="statHelp">应用、恢复时保留当前' + hint + '，超出新上限的部分会被截断。</div>' +
            '<table class="growth"><thead><tr><th>基础值</th><th>1 级</th><th>18 级</th></tr></thead><tbody>' +
            lines.join('') + '</tbody></table><div class="note">按训练配置计算成长，未计入装备、天赋、姿态、移速倍率和攻速上限。' +
            special + '</div>';
    }

    function refreshRight() {
        const state = session.state,
            all = [...changes().values()],
            live = all.filter((e) => model().resolve(e).live);
        const online = isLive(),
            any = changes().size > 0,
            busy = waiting || session.pending;
        let error = '',
            preview;
        try {
            preview = model().preview(all, live.length === all.length);
        } catch (e) {
            error = e.message;
        }
        $('connection').textContent = state ? '训练中 · ' + heroes[state.owner].name : '连接训练';
        $('connect').classList.toggle('online', !!state);
        $('connect').disabled = busy;
        $('rollback').disabled = !state?.edits.length || busy;
        $('apply').disabled =
            busy || (!!projectWarning && (!state || online)) || ((!state || online) && (!!error || (online && live.length === 0) || live.length !== all.length));
        $('apply').innerHTML = icon('send') + (busy ? '等待回执…' : state && !online ? '切回训练干员' : '应用到训练');
        const trainingText = online || all.some(f => f.path.startsWith('shared.modeOverrides.'));
        const original = description(heroes[owner], row.id, trainingText);
        const after = description(preview, row.id, trainingText);
        const actual = online ? state.view.textById?.[row.id] ??
            (row.group === 'main' ? state.view.skillDescriptions?.[row.i] : null) : null;
        $('version').innerHTML =
            online && actual
                ? `<button class="link" id="versionToggle">${mode === 'preview' ? '看训练值' : '看草稿'}</button>`
                : tag(error ? '需修正' : any ? '方案预览' : '工程默认', any ? 'edit' : '');
        if ($('versionToggle'))
            $('versionToggle').onclick = () => {
                mode = mode === 'preview' ? 'game' : 'preview';
                refreshRight();
            };
        const title = `<div class="skillHead">${rowIcon(row)}<div><h3>${esc(prefix(row))} ${esc(row.name)}</h3><small>${esc(row.id)}</small></div></div>`;
        if (mode === 'game' && actual) {
            $('preview').innerHTML =
                title + tag('训练场当前说明', 'live') +
                aimSummary(state.view.aim?.[row.i], state.view.lineAllowance ?? data.lineAllowance, state.view.markDistance) +
                `<p>${formattedText(actual, original)}</p>`;
        } else if (error) {
            $('preview').innerHTML = title + `<p class="notice">${esc(error)}</p>`;
        } else if (row.group === 'base') {
            $('preview').innerHTML = title + basePreview(online ? state : null);
        } else if (row.group === 'shared') {
            const related = model().rows.filter(
                (r) => r.group !== 'shared' && r.fields.some((f) => f.ref === '@shared')
            );
            $('preview').innerHTML =
                title +
                `<p>共享参数可影响多个技能与天赋。请切换到关联条目核对。</p><div class="note">${esc(related.map((r) => r.name).join('、'))}</div>`;
        } else {
            $('preview').innerHTML =
                title +
                aimSummary(preview.skills[row.i], data.lineAllowance, preview.skills[0].markDistance) +
                `<p>${formattedText(after, original)}</p>` +
                (any && original !== after
                    ? `<details><summary>对照原始说明</summary><p>${esc(original)}</p></details>`
                    : '') +
                (row.fields.some(isChanged) && after === original
                    ? '<p class="notice">当前改动没有改变说明模板，请在训练中核对实际效果。</p>'
                    : '') +
                (heroes[owner].modeOverrides
                    ? trainingText
                        ? '<p class="notice">按 Windows 单机训练规则预览，已计入模式覆盖。</p>'
                        : '<p class="notice">此处为基础说明。连接训练或调整模式值时会切换为训练说明。</p>'
                    : '');
        }
        const items = [...drafts].flatMap(([id, map]) => [...map.values()].map((e) => [id, e]));
        $('total').textContent = items.length;
        $('clear').disabled = !items.length;
        $('resetHero').disabled = !any;
        $('changes').innerHTML =
            items
                .map(([id, e]) => {
                    const m = models.get(id),
                        f = m.resolve(e),
                        r = m.rows.find((r) => r.id === (f.attribute ? '@base' : e.ref));
                    const suffix = /\.\d+$/.test(f.path) ? ' #' + (Number(f.path.split('.').pop()) + 1) : '';
                    return `<div class="change" data-id="${id}" data-key="${esc(f.k)}"><button title="${esc(f.path)}"><small>${esc(heroes[id].name)} · ${esc(r.name)} ${f.live ? '' : ' · 仅试算'}</small>
            ${esc(label(f) + suffix)} <del>${formatted(f, e.before)}</del>→<b>${formatted(f, e.value)}</b></button>
            <button class="reset" title="撤销此项" aria-label="撤销此项">${icon('undo')}</button></div>`;
                })
                .join('') || empty('还没有改动', '编辑左侧参数后，这里会显示差异');
        $('training').innerHTML = state
            ? `<b>${esc(heroes[state.owner].name)} · 训练值 ${state.edits.length} 项</b> ${online ? '' : '<button class="link" id="jump">切回训练干员</button>'}
        <p>应用会替换本局该干员的全部调参值。恢复本局默认会保留网页草稿。</p>
        ${
            state.edits.length
                ? '<details><summary>查看已应用参数</summary>' +
                  state.edits
                      .map((e) => {
                          const f = models.get(state.owner).resolve(e);
                          return '<p>' + esc(label(f)) + ' · ' + esc(e.path) + ' → ' + formatted(f, e.value) + '</p>';
                      })
                      .join('') +
                  '</details>'
                : ''
        }`
            : '仅在本机试算，不写入工程。<button id="how" class="link">如何连接单机训练？</button>';
        if ($('jump')) $('jump').onclick = () => select(state.owner);
        if ($('how')) $('how').onclick = connectionHelp;
        const invalid =
            projectWarning || error ||
            (all.length > live.length
                ? '当前干员含 ' + (all.length - live.length) + ' 项仅试算改动，请先撤销再联调。'
                : '');
        const same =
            online &&
            all.length === state.edits.length &&
            state.edits.every((e) => changes().get(AshBalanceModel.key(e.ref, e.path))?.value === e.value);
        $('state').className = invalid ? 'err' : online ? 'ok' : '';
        $('state').innerHTML = invalid
            ? icon('alert') + esc(invalid)
            : online
              ? icon('check') +
                '<span><strong>' +
                esc(heroes[owner].name) +
                ' · 已连接</strong>　' +
                (same ? (any ? '本局与方案一致' : '本局使用默认值') : '训练场与网页草稿不同') +
                '</span>'
              : state
                ? icon('alert') + '当前训练干员为 ' + esc(heroes[state.owner].name) + '，请切回后应用。'
                : icon('list') +
                  '<span><strong>离线试算</strong>　' +
                  (items.length ? '共 ' + items.length + ' 项改动，关闭前请导出方案' : '修改只保存在当前页面') +
                  '</span>';
    }
    function refresh() {
        drawRoster();
        drawTabs();
        drawTimeline();
        refreshRight();
        if (sync.describe().mode === 'blocked') checkProject();
    }
    function edit(input, proposed) {
        const f = model().fields.get(input.dataset.key);
        const { scale } = unit(f);
        const n = round(f.before * scale) === proposed ? f.before : scale === 1 ? proposed : proposed / scale;
        if (!drafts.has(owner)) drafts.set(owner, new Map());
        const map = changes();
        if (n === f.before) map.delete(f.k);
        else map.set(f.k, { ref: f.ref, path: f.path, before: f.before, value: n });
        if (!map.size) drafts.delete(owner);
        dirty = true;
        mode = 'preview';
        input.parentElement.classList.toggle('changed', isChanged(f));
        input.parentElement.classList.toggle(
            'invalid',
            !Number.isFinite(n) || n < f.min || n > f.max || (f.integer && !Number.isInteger(n))
        );
        const metric = input.closest('.metric');
        metric.querySelector('.reset').disabled = ![...metric.querySelectorAll('input')].some((el) =>
            map.has(el.dataset.key)
        );
        refresh();
    }
    $('fields').addEventListener('input', (e) => {
        const input = e.target;
        if (input.matches('input')) edit(input, input.valueAsNumber);
    });
    $('fields').addEventListener('keydown', (e) => {
        if (e.key === 'Enter') e.target.blur();
    });
    $('fields').addEventListener('focusout', (e) => {
        const input = e.target;
        if (
            input.matches('input') &&
            input.value === '' &&
            !input.validity.badInput &&
            model().fields.has(input.dataset.key)
        ) {
            const f = model().fields.get(input.dataset.key);
            input.value = show(f, f.before);
            edit(input, Number(input.value));
        }
    });
    $('fields').addEventListener('click', (e) => {
        const b = e.target.closest('button');
        if (!b) return;
        if (b.hasAttribute('data-trial')) {
            const field = model().fields.get(b.dataset.trial);
            const [title, explanation] = draftReason(field);
            showDialog('仅试算 · ' + title,
                '<p><b>' + esc(label(field)) + '</b></p><p>' + esc(explanation) +
                '</p><p class="note">' + esc(field.ref) + ' · ' + esc(field.path) + '</p>' +
                '<p>可预览和导出，不会发送到训练。筛选只隐藏字段，已有试算改动仍会保留。</p>',
                [['关闭'], ['仅看可联调', () => { liveOnly = true; drawFields(); }, 'primary']]);
            return;
        }
        if (b.hasAttribute('data-step')) {
            const input = b.parentElement.querySelector('input'),
                f = model().fields.get(input.dataset.key);
            const start = Number.isFinite(input.valueAsNumber) ? input.valueAsNumber : Number(show(f, f.before));
            const next = round(start + Number(b.dataset.step) * Number(input.dataset.inc));
            input.value = String(Math.min(Number(input.max), Math.max(Number(input.min), next)));
            edit(input, input.valueAsNumber);
        } else if (b.hasAttribute('data-reset')) {
            for (const input of b.closest('.metric').querySelectorAll('input')) changes().delete(input.dataset.key);
            if (!changes().size) drafts.delete(owner);
            dirty = true;
            drawFields();
            refresh();
        }
    });
    $('changes').addEventListener('click', (e) => {
        const el = e.target.closest('.change');
        if (!el) return;
        const { id, key } = el.dataset;
        if (e.target.closest('.reset')) {
            changes(id).delete(key);
            if (!changes(id).size) drafts.delete(id);
            dirty = true;
            drawFields();
            refresh();
        } else {
            const field = models.get(id).fields.get(key);
            select(id, field.attribute ? '@base' : field.ref, key);
        }
    });
    $('roster').onclick = (e) => {
        const b = e.target.closest('[data-owner]');
        if (b) select(b.dataset.owner);
    };
    $('tabs').onclick = (e) => {
        const b = e.target.closest('[data-row]');
        if (b) select(owner, b.dataset.row);
    };
    $('all').onclick = () => {
        only = false;
        drawRoster();
    };
    $('only').onclick = () => {
        only = true;
        drawRoster();
    };
    $('search').oninput = drawRoster;
    $('filter').oninput = drawFields;
    $('liveOnly').onclick = () => {
        liveOnly = !liveOnly;
        drawFields();
    };
    $('clear').onclick = () =>
        confirmAction('清空网页方案', '清除所有干员的网页草稿。不会更改已应用到训练场的数值。', '清空方案', () => {
            drafts = new Map();
            dirty = false;
            only = false;
            drawFields();
            refresh();
        });
    $('close').onclick = () => $('dialog').close();
    $('export').onclick = () => {
        try {
            const proposal = pack(models, drafts);
            check(proposal.operators.length, '还没有改动，请先编辑一个参数。');
            const blob = new Blob([JSON.stringify(proposal, null, 2)], { type: 'application/json' });
            const a = document.createElement('a');
            a.href = URL.createObjectURL(blob);
            a.download = 'Ash-Balance-' + new Date().toISOString().slice(0, 10) + '.json';
            a.click();
            setTimeout(() => URL.revokeObjectURL(a.href), 3000);
            dirty = false;
            toast('已导出 ' + proposal.operators.length + ' 名干员的方案。');
        } catch (e) {
            toast(e.message);
        }
    };
    $('import').onclick = () => $('upload').click();
    $('upload').onchange = async () => {
        const file = $('upload').files[0];
        $('upload').value = '';
        if (!file) return;
        try {
            check(file.size < 2097152, '文件过大，请导入训练版的 JSON 方案。');
            const next = unpack(models, JSON.parse(await file.text()));
            check(next.size, '这份方案没有改动。');
            const apply = () => {
                drafts = next;
                dirty = false;
                only = false;
                $('search').value = '';
                const [id, edits] = [...next][0];
                const first = edits.values().next().value;
                select(id, first && models.get(id).resolve(first).attribute ? '@base' : first?.ref);
                toast('已导入草稿，尚未应用到训练。');
            };
            if (drafts.size)
                confirmAction('导入方案', '该方案会替换页面里的全部草稿，不影响训练数值。', '导入', apply);
            else apply();
        } catch (e) {
            toast(e instanceof SyntaxError ? '文件不是有效的 JSON。' : e.message);
        }
    };
    // Keep the map instance used by the connection and replace its contents
    // only after validation. Never edit a draft or send a command on reload.
    function adoptProject(next) {
        const workspace = document.querySelector('.workspace'), inspector = document.querySelector('.inspector');
        const positions = [workspace.scrollTop, inspector.scrollTop, $('filter').value];
        const target = row.id;
        data = next.data;
        ({ heroes, labels, art, stats } = data);
        models.clear();
        for (const [id, m] of next.models) models.set(id, m);
        list = ordered();
        previousRoster = previousTabs = '';
        select(models.has(owner) ? owner : list[0], target);
        if (positions[2] && row.id === target) {
            $('filter').value = positions[2];
            drawFields();
        }
        workspace.scrollTop = positions[0];
        inspector.scrollTop = positions[1];
        if (drafts.size) dirty = true;
        toast('已读取新配置 · ' + stats.operators + ' 名干员，未向训练场发送改动。');
    }
    function projectStatus(s) {
        const labels = {
            offline: s.snapshot ? '上次快照' : '绑定工程', checking: '核对中',
            synced: s.source + '已同步', permission: '重新授权', blocked: '更新待处理',
            paused: '待更新', error: '同步异常',
        };
        const button = $('project');
        button.dataset.mode = s.mode;
        button.title = s.warning || (s.attached ? s.name + ' · 点击管理自动同步' : '只读绑定本地工程或训练数据包');
        $('projectLabel').textContent = labels[s.mode];
        if (s.warning && projectWarning !== s.warning) toast(s.warning);
        const changed = projectWarning !== s.warning;
        projectWarning = s.warning;
        if (changed) refreshRight();
    }
    const sync = projectSync({
        kit, builtIn, initial, getDrafts: () => drafts, session, adopt: adoptProject, notify: projectStatus,
        busy: () => waiting || $('dialog').open || $('fields').contains(document.activeElement),
    });
    function explainProject() {
        const s = sync.describe();
        const supported = window.isSecureContext && typeof window.showDirectoryPicker === 'function';
        const time = s.checked ? new Date(s.checked).toLocaleTimeString('zh-CN', { hour12: false }) : '';
        const detail = s.attached ? (s.source || '目录') + ' · ' + s.name : s.snapshot ? '上次读取的快照' : '网页内置快照';
        const info = '<div class="sourceInfo"><b>' + esc(detail) + '</b><p>' +
            stats.operators + ' 名干员 · ' + stats.skills + ' 条技能 · ' + stats.talents + ' 条天赋' +
            (time ? ' · ' + (s.warning ? '上次读取 ' : '核对于 ') + esc(time) : '') + '</p></div>';
        const warning = s.warning ? '<p class="notice">' + esc(s.warning) + '</p>' : '';
        const help = '<p>选择本机仓库根目录、<b>AM-Unity</b>，或含 <b>AshBalanceData.json</b> 的数据目录。' +
            '只读配置，不会写入工程，也不会自动拉取 Git。</p>' +
            '<p>打开网页、切回窗口以及前台每 15 秒自动核对。更新只替换通过校验的数据，保留兼容草稿，不会自动应用到训练。</p>' +
            '<p class="note">' + (s.temporary ? '浏览器未能记住此目录，下次打开需重新选择。' :
                '浏览器允许时会记住目录。训练联调仍需单独选择连接目录。') + '</p>';
        const actions = [];
        if (s.attached) {
            actions.push(['停止同步', () => sync.stop().then(() => toast('已停止同步，保留当前快照和草稿。')).catch(e => toast(e.message))]);
            if (s.mode === 'blocked' && drafts.size) actions.push(['导出草稿', () => $('export').click()]);
            if (!s.needsPermission) actions.push(['立即刷新', async () => {
                await sync.refresh(true);
                const state = sync.describe();
                toast(state.warning || '已核对工程，当前配置已同步。');
            }]);
        }
        if (supported) actions.push([s.attached ? '更换目录' : '选择工程目录', chooseProject, s.needsPermission ? '' : 'primary']);
        if (s.needsPermission) actions.push(['重新授权', () => sync.resume().catch(e => toast(e.message)), 'primary']);
        if (!actions.length) actions.push(['关闭']);
        showDialog('自动同步工程配置', info + warning + help +
            (supported ? '' : '<p class="notice">本浏览器无法读取目录。请使用桌面 Edge 或 Chrome 打开本机 HTML。</p>'), actions);
    }
    async function chooseProject() {
        try {
            const dir = await window.showDirectoryPicker({ mode: 'read', id: 'ash-project' });
            await sync.attach(dir);
            const state = sync.describe();
            if (state.mode === 'synced') toast(state.temporary ? '已同步，本次打开期间有效。' : '已绑定 ' + dir.name + '，将自动检查本地更新。');
            else explainProject();
        } catch (error) {
            if (error.name !== 'AbortError') toast(error.message);
        }
    }
    $('project').onclick = explainProject;
    const checkProject = () => { if (!document.hidden) sync.refresh(); };
    window.addEventListener('focus', checkProject);
    document.addEventListener('visibilitychange', checkProject);
    $('dialog').addEventListener('close', () => {
        if (sync.describe().mode === 'paused') checkProject();
    });
    $('fields').addEventListener('focusout', () => {
        if (sync.describe().mode === 'paused') setTimeout(checkProject, 0);
    });
    setInterval(checkProject, 15000);
    function connectionHelp() {
        if (session.state) {
            const { owner: id, edits } = session.state;
            showDialog(
                '已连接单机训练',
                `<p>${esc(heroes[id].name)} 的本局配置有 ${edits.length} 项改动。</p>
            <p>断开页面不会撤销本局改动。要还原，请先点「恢复本局默认」，或结束本局训练。</p>`,
                [
                    ['断开页面', () => session.disconnect('页面已断开。当前训练配置保留至停用或退局。')],
                    ['查看训练干员', () => select(id), 'primary'],
                ]
            );
            return;
        }
        const supported = typeof window.showDirectoryPicker === 'function' && window.isSecureContext;
        showDialog(
            '连接单机自由训练',
            `<p>在同一台 Windows 电脑上用桌面 Edge 或 Chrome 打开随包网页。</p>
        <ol><li><b>独立训练版</b>　运行 AshTraining.exe，选人进入训练后按 <b>F9</b>。游戏会复制连接目录并打开网页。已有网页时按 <b>Shift+F9</b> 只复制目录。</li>
        <li><b>使用编辑器时</b>　用 Unity 2022.3.62f3c1，选择 <b>LAN → Ash Balance → 启用联调并复制连接目录</b>。进入单机自由训练并保持播放。</li></ol>
        <p>点击「选择连接目录」，在地址栏粘贴复制的路径并回车，选中该目录并允许读写。请勿选择游戏安装目录或工程目录。</p>
        <p class="note">只读取 Session.json，只写入 Command.json。网页不联网。每次重新开局都需要重连。</p>
        ${supported ? '' : '<p class="notice">当前浏览器不支持目录读写。请将 HTML 保存到本机，用桌面 Edge 或 Chrome 打开。</p>'}`,
            supported ? [['取消'], ['选择连接目录', chooseDirectory, 'primary']] : [['知道了']]
        );
    }
    async function chooseDirectory() {
        try {
            const dir = await window.showDirectoryPicker({ mode: 'readwrite', id: 'ash-training' });
            await sync.ensure();
            const state = await session.connect(dir);
            if (owner !== state.owner) select(state.owner);
            toast('已连接 ' + heroes[state.owner].name + '，当前草稿尚未发送。');
        } catch (e) {
            if (e.name !== 'AbortError') toast(e.message);
        }
    }
    async function send(reset) {
        if (!session.state) {
            connectionHelp();
            return;
        }
        if (waiting) return;
        try {
            const active = session.state, selected = owner, selectedData = data;
            if (!reset) {
                await sync.ensure();
                check(!waiting && active.session === session.state?.session && active.sequence === session.state.sequence &&
                    selected === owner && selectedData === data, '配置或训练状态已变化，请核对后重新应用。');
            }
            check(reset || isLive(), '请切回当前训练干员后应用。');
            const target = session.state.owner,
                edits = reset ? [] : [...changes().values()];
            check(reset || edits.length, '还没有改动。调整参数后再应用。');
            waiting = true;
            refreshRight();
            const result = await session.send(target, edits);
            toast(
                reset
                    ? '已收到本局还原回执，网页草稿保留。'
                    : '训练场已接收 ' + result.edits.length + ' 项改动。' +
                      (result.edits.some(e => models.get(target).resolve(e).attribute)
                          ? '请在基础属性中核对训练实测值。' : '请重新施法验证。')
            );
        } catch (e) {
            toast(e.message);
        } finally {
            waiting = false;
            refreshRight();
            if (sync.describe().mode === 'paused') checkProject();
        }
    }
    $('connect').onclick = connectionHelp;
    $('rollback').onclick = () => {
        const current = session.state;
        if (!current) return;
        confirmAction(
            '恢复本局默认值',
            '将' +
                heroes[current.owner].name +
                '还原到进入本次训练时的配置。保留网页草稿，已有的冷却和状态不会清空。',
            '恢复默认',
            () => {
                if (current.session === session.state?.session && current.sequence === session.state?.sequence)
                    send(true);
                else toast('训练状态已变化，请重新确认。');
            }
        );
    };
    $('apply').onclick = () => {
        if (session.state && !isLive()) {
            select(session.state.owner);
            return;
        }
        send(false);
    };
    function trialBreakdown() {
        const counts = new Map();
        for (const entry of models.values())
            for (const f of entry.fields.values()) if (!f.live) counts.set(f.reason, (counts.get(f.reason) || 0) + 1);
        return '<details class="trialList"><summary>为什么有 ' + (stats.total - stats.live) + ' 项仅试算？</summary>' +
            [...counts].sort((a, b) => b[1] - a[1]).map(([key, count]) => {
                const [name, detail] = kit.draftReasons[key];
                return '<p><b>' + esc(name) + ' · ' + count + '</b><br>' + esc(detail) + '</p>';
            }).join('') + '</details>';
    }
    $('guide').onclick = () =>
        showDialog(
            '使用说明',
            `<p>当前数据包含 ${stats.operators} 名干员、${stats.skills} 条技能及 ${stats.talents} 条天赋。共 ${stats.total} 个数值位置，其中 ${stats.live} 个允许发往训练场，包含 ${stats.attributes} 个基础属性和形态数值。</p>
    ${trialBreakdown()}
    <p>顶部「绑定工程」可只读选择本地仓库或数据包目录。以后更新数值只需拉取工程或替换数据包，网页会自动校验和读取。</p>
    <ol><li>选择干员，切换到「基础属性」可改血蓝、攻击、防御、移动、普攻距离和成长。应用或恢复时保留当前血蓝，超过新上限时截断。连接后可核对训练实测值。</li>
    <li>技能与天赋的百分比直接输入显示值，例如 85 表示 85%。清空后移开焦点即可还原。Lv. 是技能等级，# 仅表示数组中的序号。</li>
    <li>改动保存在当前页面。技能与天赋说明引用实际配置。连接后可在训练值与未应用的草稿之间切换。点击字段下的「仅试算」可查看具体原因。仅试算项可导出，不能发送。</li>
    <li>连接后，在两次施法之间应用。每次替换当前干员的完整方案，同局同名干员共用数值。已结算伤害、旧冷却、在途投射物和已有状态不会重算，请等待技能结束。</li>
    <li>退出训练后自动恢复。关闭网页前请导出方案。只导入本工具生成且干员版本相同的文件，旧版离线稿保留在原 V2 中。</li></ol>`,
            [['关闭'], ['训练连接', connectionHelp, 'primary']]
        );
    window.addEventListener('beforeunload', (e) => {
        if (dirty && drafts.size) {
            e.preventDefault();
            e.returnValue = '';
        }
    });
    select(owner, row.id);
    sync.restore();
    $('roster').querySelector('.selected')?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
})();
