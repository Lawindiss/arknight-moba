'use strict';
// A single status file from Unity and a single command file from this page.
// This read/write grant is independent from the optional read-only project.
function trainingSession(models, notify, allowance) {
    const { check, schema } = AshBalanceModel;
    const pause = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
    let folder = null,
        state = null,
        pending = false,
        timer,
        polling = false;
    function update(next, message = '') {
        const changed =
            state?.session !== next?.session || state?.sequence !== next?.sequence || state?.id !== next?.id;
        const statsChanged = JSON.stringify(state?.attributes) !== JSON.stringify(next?.attributes);
        state = next;
        if (changed || message) notify(next, message);
        else if (statsChanged) notify(next, '', true);
    }
    function disconnect(message = '') {
        clearInterval(timer);
        folder = null;
        update(null, message);
    }
    async function read(dir) {
        let file;
        try {
            const handle = await dir.getFileHandle('Session.json');
            file = await handle.getFile();
        } catch {
            throw Error('未找到 Session.json。进入训练后按 Shift+F9 重新复制连接目录。编辑器请从 LAN 菜单启用联调。');
        }
        check(file.size < 524288, '训练回执过大');
        const { time, state: s } = JSON.parse(await file.text());
        check(
            s && s.schema === schema && Number.isSafeInteger(time) && Math.abs(Date.now() - time) < 6000,
            '未检测到训练回执。请检查游戏是否已退出、编辑器是否暂停，或重新复制本次连接目录。'
        );
        const model = models.get(s.owner);
        check(
            model && model.revision === s.revision && s.view?.id === s.owner &&
                model.trainingRevision === s.trainingRevision &&
                (s.owner !== 'ulpian' || !allowance || s.view.lineAllowance === allowance()),
            '网页与本局版本不一致。请使用同包网页和数据，或更新工程与游戏后重新连接。'
        );
        check(
            typeof s.session === 'string' &&
                /^[a-f0-9]{32}$/.test(s.session) &&
                Number.isSafeInteger(s.sequence) &&
                s.sequence >= 0 &&
                Array.isArray(s.edits),
            '无法识别的训练回执'
        );
        model.preview(s.edits, true);
        return s;
    }
    async function refresh() {
        if (pending || polling || !folder) return;
        const dir = folder;
        polling = true;
        try {
            const next = await read(dir);
            if (dir !== folder || pending) return;
            if (next.session !== state.session) disconnect('已进入另一局，请重新连接。');
            else update(next);
        } catch (e) {
            if (dir === folder && !pending && e.name !== 'NotReadableError') disconnect(e.message);
        } finally {
            polling = false;
        }
    }
    async function connect(dir) {
        check(!pending, '正在等待训练回执');
        const next = await read(dir);
        clearInterval(timer);
        folder = dir;
        update(next);
        timer = setInterval(refresh, 1250);
        return next;
    }
    async function send(owner, edits) {
        check(!pending, '请等待上一条指令完成');
        check(folder && state?.owner === owner, '请先连接该干员的单机训练');
        const dir = folder,
            start = state;
        models.get(owner).preview(edits, true);
        pending = true;
        try {
            const latest = await read(dir);
            check(start.session === latest.session, '训练场已变化，请重连');
            if (latest.sequence !== start.sequence) {
                update(latest);
                throw Error('其他页面更新了训练数值，请核对后重试。');
            }
            const id = crypto.randomUUID();
            const body = JSON.stringify({
                schema,
                session: start.session,
                owner,
                revision: start.revision,
                trainingRevision: start.trainingRevision,
                sequence: start.sequence,
                id,
                issued: Date.now(),
                edits,
            });
            check(new TextEncoder().encode(body).length <= 131072, '本次指令过大，请减少字段数量');
            const command = await dir.getFileHandle('Command.json', { create: true });
            const stream = await command.createWritable();
            try {
                await stream.write(body);
                await stream.close();
            } catch (error) {
                try {
                    await stream.abort();
                } catch {}
                throw error;
            }
            const until = Date.now() + 10500;
            while (Date.now() < until && folder === dir) {
                await pause(200);
                let next;
                try {
                    next = await read(dir);
                } catch (error) {
                    if (error.name === 'NotReadableError') continue;
                    throw error;
                }
                check(next.session === start.session, '训练场已变化，请重连');
                if (next.id !== id && next.sequence === start.sequence) continue;
                update(next);
                check(next.id === id, '另一条指令已先到达，请核对训练数值。');
                check(!next.error, next.error);
                check(
                    next.sequence === start.sequence + 1 &&
                        next.edits.length === edits.length &&
                        edits.every((e, i) =>
                            ['ref', 'path', 'before', 'value'].every((k) => e[k] === next.edits[i][k])
                        ),
                    '回执与本次操作不一致，请重新连接检查本局数值。'
                );
                return next;
            }
            throw Error('未收到回执，请检查训练场状态，不能确认本次操作是否生效。');
        } finally {
            pending = false;
        }
    }
    return {
        connect,
        send,
        disconnect,
        refresh,
        get state() {
            return state;
        },
        get pending() {
            return pending;
        },
    };
}
