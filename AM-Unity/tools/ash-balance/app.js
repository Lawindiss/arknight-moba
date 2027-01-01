'use strict';
(() => {
    const $ = (id) => document.getElementById(id);
    const data = JSON.parse($('data').textContent);
    $('data').remove();
    const { heroes, definitions, labels, art, stats } = data;
    const { create, projected, pack, unpack, check } = AshBalanceModel;
    const paths = {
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
    const models = new Map(
        Object.entries(definitions).map(([k, def]) => [k, create(def, heroes[k], compileOperator)])
    );
    // The client roster supplies readable labels for animation keys such as Skill_3.
    for (const [id, model] of models) {
        const info = data.roster[id];
        for (const r of model.rows) if (r.group === 'main') r.name = info?.skills?.[r.i] || r.name;
    }
    const role = (id) => data.roster[id]?.role || heroes[id].role || '';
    const session = trainingSession(models, (next, msg) => {
        if (msg) toast(msg);
        refreshRight();
    });
    let owner = models.has('chen') ? 'chen' : models.keys().next().value;
    let row = models.get(owner).rows.find((r) => r.id === 'chenAbsoluteSlash') || models.get(owner).rows[0];
    let liveOnly = false;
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
    const list = [...models.keys()].sort((a, b) => heroes[a].name.localeCompare(heroes[b].name, 'zh-CN'));
    const groupNames = {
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
        sequence: 'sequence',
        timing: 'clock',
        targeting: 'target',
        cost: 'cost',
        damage: 'damage',
        sustain: 'talent',
        special: 'stack',
    };
    const groupOf = (f) =>
        f.path.startsWith('modules.')
            ? f.path.split('.')[1]
            : f.path.startsWith('shared.modeOverrides.')
              ? 'modeOverrides'
              : f.path.split('.')[0];
    const label = (f) => {
        if (f.name === 'width' && ['ulpianAnchorThrow', 'ulpianAnchorReturn'].includes(f.ref)) return '配置宽度';
        if (f.name === 'width' && ['mlynarAnger', 'mlynarSorrow'].includes(f.ref)) return '路径半宽';
        if (f.path === 'shared.molten171.e.ap') return '熔火技艺强度系数';
        if (f.path.startsWith('shared.molten171.e.base.')) return '熔火基础伤害';
        return labels[f.name] || f.name;
    };
    const round = (n) => Number(n.toFixed(8));
    function unit(f) {
        const k = f.name;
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
        if (['anchorRefund', 'returnWindow', 'recast', 'qCd', 'eCd', 'rCd'].includes(k))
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
        `<span class="portrait">${art[k].portrait ? '<img alt="" loading="lazy" src="' + art[k].portrait + '">' : esc(heroes[k].name[0])}</span>`;
    const rowIcon = (r) =>
        art[owner].icons[r.id]
            ? `<img alt="" src="${art[owner].icons[r.id]}">`
            : `<span class="skillmark">${icon(r.group === 'talent' ? 'talent' : 'stack')}</span>`;
    const prefix = (r) =>
        ({
            main: r.key,
            talent: '天赋',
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
        const title = `${f.path}  ·  原始值 ${f.before}  ·  ${f.live ? '可联调' : '仅试算'}`;
        return `<div class="control ${isChanged(f) ? 'changed' : ''}" title="${esc(title)}">${single ? btn(-1, 'minus') : ''}<input type="number" aria-label="${esc(label(f))} ${esc(f.path)}" data-key="${esc(f.k)}" step="${f.integer ? 1 : 'any'}" min="${round(f.min * scale)}" max="${round(f.max * scale)}" value="${show(f, current(f))}" placeholder="${show(f, f.before)}" data-inc="${step}">${suffix ? '<span class="unit">' + suffix + '</span>' : ''}${single ? btn(1, 'plus') : ''}</div>`;
    }
    function metric(path, fields, seq) {
        const f = fields[0],
            array = fields.some((g) => /\.\d+$/.test(g.path)),
            n = fields.length;
        const ranked =
            array &&
            row.rank === n &&
            ['timing', 'damage', 'cost', 'control', 'sustain', 'targeting'].includes(groupOf(f));
        const alias = f.name === 'windup' && seq ? '首段前摇' : f.name === 'interval' && seq ? '段间隔' : label(f);
        const hint = [
            !f.live ? '仅试算' : '',
            ['shared', 'mechanism', 'special', 'modeOverrides'].includes(groupOf(f))
                ? path.replace(/^(modules\.special\.|mechanism.values\.|shared\.)/, '')
                : '',
        ]
            .filter(Boolean)
            .join(' · ');
        return `<div class="metric ${array ? 'array' : ''}"><div class="label" title="${esc(path)}">${esc(alias)}${hint ? '<small>' + esc(hint) + '</small>' : ''}</div>
        <div class="controls ${!array ? 'single' : ''}" style="--n:${Math.min(n, 5)}">${fields.map((g) => `<div>${array ? '<div class="ranks">' + (ranked ? 'Lv.' : '#') + (Number(g.path.split('.').pop()) + 1) + '</div>' : ''}${inputBox(g, !array)}</div>`).join('')}</div>
        <button class="reset" data-reset aria-label="还原${esc(alias)}" title="还原本行" ${fields.some(isChanged) ? '' : 'disabled'}>${icon('undo')}</button></div>`;
    }
    function drawFields() {
        const groups = new Map(),
            q = query('filter');
        for (const f of row.fields) {
            if ((liveOnly && !f.live) || !fieldSearch(f).includes(q)) continue;
            const g = groupOf(f),
                k = f.path.replace(/\.\d+$/, '');
            if (!groups.has(g)) groups.set(g, new Map());
            const m = groups.get(g);
            if (!m.has(k)) m.set(k, []);
            m.get(k).push(f);
        }
        const live = row.fields.filter((f) => f.live).length;
        $('fieldTitle').textContent =
            row.group === 'talent' ? '天赋参数' : row.group === 'shared' ? '共享参数' : '技能参数';
        $('liveOnly').setAttribute('aria-pressed', String(liveOnly));
        $('fieldCount').textContent = liveOnly ? live + ' / ' + row.fields.length : row.fields.length;
        $('fieldCount').title = live + ' 项可联调，其余仅试算';
        $('fields').innerHTML =
            [...groups]
                .map(([g, metrics]) => {
                    const seq = g === 'sequence',
                        onlyDraft = [...metrics.values()].flat().every((f) => !f.live);
                    return `<section class="group"><div class="title">${icon(groupIcons[g] || 'changes')}<h3>${esc(groupNames[g] || g)}</h3><i></i>${onlyDraft ? tag('仅试算', 'warn') : ''}</div>
        <div class="${seq ? 'sequence' : ''}">${[...metrics].map(([k, v]) => metric(k, v, seq)).join('')}</div>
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
            busy || ((!state || online) && (!!error || (online && live.length === 0) || live.length !== all.length));
        $('apply').innerHTML = icon('send') + (busy ? '等待回执…' : state && !online ? '切回训练干员' : '应用到训练');
        const original = projected(heroes[owner], row.id)?.desc;
        const after = preview && projected(preview, row.id)?.desc;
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
                    ? '<p class="notice">此干员有模式覆盖。此处为基础说明，连接后可查看训练中的技能说明。</p>'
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
                        r = m.rows.find((r) => r.id === e.ref);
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
            : '仅在本机试算，不写入工程。<button id="how" class="link">如何连接 Unity 训练场？</button>';
        if ($('jump')) $('jump').onclick = () => select(state.owner);
        if ($('how')) $('how').onclick = connectionHelp;
        const invalid =
            error ||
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
        } else select(id, models.get(id).fields.get(key).ref, key);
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
                select(id, edits.values().next().value?.ref);
                toast('已导入草稿，尚未应用到训练。');
            };
            if (drafts.size)
                confirmAction('导入方案', '该方案会替换页面里的全部草稿，不影响训练数值。', '导入', apply);
            else apply();
        } catch (e) {
            toast(e instanceof SyntaxError ? '文件不是有效的 JSON。' : e.message);
        }
    };
    function connectionHelp() {
        if (session.state) {
            const { owner: id, edits } = session.state;
            showDialog(
                '已连接单机训练',
                `<p>${esc(heroes[id].name)} 的本局配置有 ${edits.length} 项改动。</p>
            <p>断开页面不会撤销本局改动。要还原，请先点「恢复本局默认」，或在 Unity 的 LAN 菜单停用联调。</p>`,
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
            `<p>在同一台电脑上使用 Windows Unity <b>2022.3.62f3c1</b> 和桌面 Edge 或 Chrome。</p>
        <ol><li>在 Unity 菜单选 <b>LAN → Ash Balance → 启用联调并复制连接目录</b>。</li>
        <li>运行游戏，选择干员进入<b>单机自由训练</b>，保持播放。不要进入陈的独立规则预览场。</li>
        <li>点击下方按钮，在文件夹地址栏粘贴刚复制的路径，选择 <b>Library\\AshBalance</b>，允许读写。</li></ol>
        <p class="note">只读取 Session.json，只写入 Command.json。网页不联网。每次重新开局都需要重连。</p>
        ${supported ? '' : '<p class="notice">当前浏览器不支持目录读写。请将 HTML 保存到本机，用桌面 Edge 或 Chrome 打开。</p>'}`,
            supported ? [['取消'], ['选择连接目录', chooseDirectory, 'primary']] : [['知道了']]
        );
    }
    async function chooseDirectory() {
        try {
            const dir = await window.showDirectoryPicker({ mode: 'readwrite', id: 'ash-training' });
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
                    : '训练场已接收 ' + result.edits.length + ' 项改动，请重新施法验证。'
            );
        } catch (e) {
            toast(e.message);
        } finally {
            waiting = false;
            refreshRight();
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
    $('guide').onclick = () =>
        showDialog(
            '使用说明',
            `<p>当前数据包含 ${stats.operators} 名干员、${stats.skills} 条技能及 ${stats.talents} 条天赋。共 ${stats.total} 个数值位置，其中 ${stats.live} 个允许发往训练场。</p>
    <ol><li>选择干员和技能。百分比直接输入显示值，例如 85 表示 85%。清空后移开焦点即可还原。Lv. 是技能等级，# 仅表示数组中的序号。</li>
    <li>改动保存在当前页面。预览使用工程模板，手写说明及模式覆盖需要实测。标有「仅试算」的参数可随草稿导出，不能发往训练场。</li>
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
    $('roster').querySelector('.selected')?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
})();
