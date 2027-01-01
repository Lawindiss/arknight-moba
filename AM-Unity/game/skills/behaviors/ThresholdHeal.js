const ULPIAN_PASSIVE11 = {
    amount(maxHp, preHp, rule) {
        const low = preHp < maxHp*rule.healthThreshold;
        const value = maxHp*rule.healMaxHealthRatio*(low ? rule.lowHealthMultiplier : 1);
        return Math.max(rule.minHeal, Math.round(value));
    }
};
