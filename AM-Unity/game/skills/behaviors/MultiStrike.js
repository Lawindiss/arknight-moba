// Thresholds are ascending. A value exactly on the boundary enters the next tier.
const ZUOLE_Q11 = {
    strike(hp, maxHp, skill) {
        const fraction = hp / Math.max(1,maxHp);
        const index = skill.healthThresholds.filter(threshold=>fraction>=threshold).length;
        return {hits:skill.strikeCounts[index],mul:skill.strikeRatios[index]};
    }
};
