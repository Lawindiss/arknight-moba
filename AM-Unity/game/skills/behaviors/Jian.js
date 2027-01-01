(function installJian186(Match, SYSTEMS, FOUNTAIN18) {
  const P = Match.prototype;
  if (P.jianInstalled186) return;
  Object.defineProperty(P, 'jianInstalled186', { value: true });
  const old = { tick: P.tick };

  const HERO = 'jian';
  const SLOT = 1;
  function st(m,p) {
    return p.jian186 || (p.jian186 = { charges: SkillKit.slot(m,p,1).initialCharges, gap: 0, casts: 0, lastHit: null });
  }
  function recover(m,p) {
    const s = p.jian186;
    if (s && s.charges <= 0 && (p.skillCd?.[SLOT] || 0) <= 0) s.charges = SkillKit.slot(m,p,1).rechargeAmount;
  }
  // Exhaustion starts the normal cooldown; its natural completion must restore
  // the initial charge without requiring a second input or touching other heroes.
  P.tick = function () {
    const result = old.tick.apply(this, arguments);
    for (const p of this.players) if (p.hero === HERO) recover(this,p);
    return result;
  };

  /* 只读查询，给测试和 UI 用 */
  P.jianState186 = function (p) {
    const s = st(this,p), skill = SkillKit.slot(this,p,1);
    return { charges: s.charges, gap: s.gap, casts: s.casts, dashCap: skill.legacyDashCap, lock: skill.range, endRadius: skill.endRadius };
  };
})(Match,SYSTEMS,FOUNTAIN18);
