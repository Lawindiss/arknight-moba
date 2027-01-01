using UnityEngine;

namespace AshLan
{
    // The yellow line describes the same footprint and lanes that were drawn.
    // Never infer measurements from localized skill descriptions.
    internal static class SkillIndicatorText
    {
        internal static string Size(Unit me, int slot, SkillFootprint spec, SkillPaths paths, Vector2 end)
        {
            var rules = spec.parameters;
            string width = $"宽 {spec.FullWidth:0.##}";
            if (paths.bloodColumn)
                return width + (paths.stoppedBy != null ? "   首名干员截断" : "   贯穿小兵");
            if (me.hero == "cqbw" && slot == 1)
            {
                float trigger = (float?)rules?.Mechanism?["triggerRadius"] ?? 1.8f;
                return $"触发 {trigger:0.##}   爆炸 {spec.radius:0.##}";
            }
            if (paths.Count > 0)
            {
                var first = paths[0];
                if (me.hero == "cqbw")
                    return slot == 2 ? $"D12 × {paths.Count}   爆炸 {first.blast:0.##}" : $"爆炸半径 {first.blast:0.##}";
                if (paths.fromPet) return $"Mon3tr 冲锋   宽 {2*first.halfWidth:0.##}";
                if (me.hero == "chongyue") return $"落点出拳 {(first.end-first.start).magnitude:0.##}   {width}";
                if (me.hero == "talulah") return $"火雨 × {paths.Count}   {width}";
                if (me.hero == "theresis") return slot == 0 ? $"剑气 × {paths.Count}   {width}" : $"卫护   {width}";
                if (me.hero == "lee") return $"符咒 × {paths.Count}   {width}";
                if (me.hero == "magallan") return (slot == 0 ? "收回" : "激光") + $" × {paths.Count}   宽 {2*first.halfWidth:0.##}";
            }
            if (me.hero == "mlynar" && slot < 2) return width + (slot == 1 ? "   穿过蓄刃" : "   突进斩击");
            if (me.hero == "dionysus" && slot == 0)
            {
                int waves = (int?)rules?.Hero["mechanics1511"]?["qWavesPerRound"] ?? 2;
                return $"波次 × {waves}   {width}   首波续段";
            }
            if (me.hero == "ulpian" && slot == 0 && rules?.Skill?["markDistance"] != null)
            {
                float mark = (float)rules.Skill["markDistance"];
                if (Mathf.Abs(mark - spec.radius) > .0001f) return $"{width}   标记宽 {mark*2:0.##}";
            }
            if (me.hero == "typhon" && slot == 2 && spec.area == SkillArea.Lock) return $"爆炸半径 {spec.radius:0.##}";
            if (me.hero == "lee" && slot == 2) return $"落地半径 {spec.radius:0.##}";
            if (spec.pick == SkillLock.Heal) return $"跳跃范围 {spec.radius:0.##}";
            string size;
            switch (spec.area)
            {
                case SkillArea.Square: size = $"边长 {2*spec.radius:0.##}"; break;
                case SkillArea.Sector: size = $"扇形 {spec.angle:0.##}°"; break;
                case SkillArea.Strip: case SkillArea.Capsule: size = width; break;
                case SkillArea.Disk: size = $"半径 {spec.radius+spec.Padding:0.##}"; break;
                case SkillArea.Dash: size = $"位移 {end.magnitude:0.##}"; break;
                case SkillArea.Empower: size = "强化普攻"; break;
                case SkillArea.Aura: size = "自身范围"; break;
                default: size = "单体"; break;
            }
            if (spec.texas && spec.secondary > 0)
                size += slot == 0 ? $"   沉默起点 {spec.secondary:0.##}" : $"   剑雨 {spec.secondary+spec.Padding:0.##}";
            if (spec.outerAura > 0) size += $"   外圈 {spec.outerAura:0.##}";
            if (spec.endBlast > 0) size += $"   落点半径 {spec.endBlast:0.##}";
            return size;
        }

        internal static string Hint(Unit me, int slot, SkillFootprint spec, SkillPaths paths, Vector2 end, string state)
        {
            string size = Size(me,slot,spec,paths,end);
            if (spec.area == SkillArea.Self) return paths.Count > 0 ? size : "自身施放";
            if (me.hero == "patriot" && spec.area == SkillArea.Aura && slot == 2)
                return $"阵型半径 {spec.reach:0.##}";
            string label = spec.area == SkillArea.Aura ? $"半径 {spec.reach:0.##}" : $"射程 {spec.reach:0.##}    {size}";
            return string.IsNullOrEmpty(state) ? label : label + "    " + state;
        }
    }
}
