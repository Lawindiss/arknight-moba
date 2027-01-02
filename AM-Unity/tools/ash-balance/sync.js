'use strict';
// Only the read-only project handle is remembered. The training directory
// always needs a separate explicit connection and is never persisted here.
async function projectBookmark(action, handle) {
    const request = indexedDB.open('ash-balance-folders', 1);
    request.onupgradeneeded = () => request.result.createObjectStore('folders');
    const db = await new Promise((resolve, reject) => {
        request.onsuccess = () => resolve(request.result);
        request.onerror = () => reject(request.error);
    });
    try {
        return await new Promise((resolve, reject) => {
            const key = location.pathname;
            const tx = db.transaction('folders', action === 'get' ? 'readonly' : 'readwrite');
            const store = tx.objectStore('folders');
            const op = action === 'get' ? store.get(key) : action === 'save' ? store.put(handle, key) : store.delete(key);
            tx.oncomplete = () => resolve(op.result);
            tx.onabort = () => reject(tx.error);
        });
    } finally { db.close(); }
}

function projectSync({ kit, builtIn, initial, getDrafts, session, busy, adopt, notify, bookmark = projectBookmark }) {
    let active = initial, handle, source, running, restoring, epoch = 0;
    let mode = 'offline', warning = '', checked, temporary = false, needsPermission = false;
    const describe = () => ({
        mode, warning, checked, temporary, needsPermission, attached: !!handle,
        source: source?.kind, name: handle?.name, revision: active.revision,
        snapshot: initial.revision !== active.revision,
    });
    function status(value, why = '') {
        mode = value;
        warning = why;
        notify(describe());
    }
    const describeError = (e) => {
        if (e.name === 'NotAllowedError' || e.name === 'SecurityError')
            return '工程读取权限失效，请重新授权或选择目录。';
        if (e.name === 'NotReadableError' || e.name === 'NotFoundError')
            return '工程文件缺失、正在更新或目录已移动。保留上次有效值，稍后会自动重试。';
        return String(e.message).slice(0, 220);
    };
    async function scan(force, generation) {
        const dir = handle;
        if (!dir) return;
        try {
            if (dir.queryPermission && await dir.queryPermission({ mode: 'read' }) !== 'granted') {
                if (generation !== epoch) return;
                needsPermission = true;
                status('permission', '请授权读取已记住的工程，或选择其他目录。');
                return;
            }
            if (generation !== epoch) return;
            needsPermission = false;
            const reader = source || await AshBalanceProject.open(dir, kit, builtIn);
            if (generation !== epoch) return;
            source = reader;
            const next = await reader.load(force);
            if (generation !== epoch) return;
            checked = Date.now();
            if (next.revision !== active.revision) {
                const reason = AshBalanceProject.blocker(active, next, getDrafts(), session.state);
                if (reason) return status('blocked', reason);
                if (session.pending || busy())
                    return status('paused', '已发现新配置，编辑或操作结束后自动更新。');
                adopt(next);
                active = next;
            }
            status('synced');
        } catch (error) {
            if (generation !== epoch) return;
            needsPermission = ['NotAllowedError', 'SecurityError'].includes(error.name);
            status(needsPermission ? 'permission' : 'error', describeError(error));
        }
    }
    function refresh(force = false) {
        if (!handle) return Promise.resolve();
        if (running) return force ? running.then(() => refresh(true)) : running;
        const generation = epoch;
        running = scan(force, generation).finally(() => {
            if (generation === epoch) running = null;
        });
        return running;
    }
    async function attach(dir, remember = true) {
        const generation = ++epoch;
        handle = dir;
        source = running = checked = null;
        temporary = needsPermission = false;
        status('checking');
        await refresh(true);
        if (remember && generation === epoch && checked) {
            try { await bookmark('save', dir); }
            catch {
                if (generation !== epoch) return;
                temporary = true;
                notify(describe());
            }
        }
    }
    async function resume() {
        const dir = handle;
        if (!dir) return;
        if (dir.requestPermission && await dir.requestPermission({ mode: 'read' }) !== 'granted')
            throw Error('未获得读取权限，当前数据保持不变。');
        if (dir === handle) await attach(dir);
    }
    function restore() {
        const generation = epoch;
        restoring = bookmark('get').then(dir => {
            if (dir && generation === epoch) return attach(dir, false);
        }).catch(() => {}); // No saved permission in private or restricted contexts.
        return restoring;
    }
    async function stop() {
        epoch++;
        handle = source = running = checked = null;
        temporary = needsPermission = false;
        status('offline');
        try { await bookmark('clear'); }
        catch { throw Error('本次同步已停止，浏览器未能清除目录记录。'); }
    }
    async function ensure() {
        await restoring;
        await refresh();
        if (warning || mode === 'checking') throw Error(warning || '正在核对工程配置');
    }
    return { attach, resume, refresh, restore, ensure, stop, describe };
}
