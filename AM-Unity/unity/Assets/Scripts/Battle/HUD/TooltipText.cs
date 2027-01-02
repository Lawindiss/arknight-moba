#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
namespace AshLan
{
    // Text projections only. No catalog mutation or replacement of input bindings.
    internal static class Guide259
    {
        internal static string Item(string id,string text)
        {
            text=ContentEntry.Currency(text);
            switch(id)
            {
                case "arena_3139":return "+50 攻击力，+35 源石技艺抗性，+10% 生命偷取。主动效果　解除自身的眩晕、定身、减速、击飞和魅惑。无法解除压制。移速提高 50%，持续 3 秒。";
                case "arena_3140":return "+30 源石技艺抗性。主动效果　解除自身的眩晕、定身、减速、击飞和魅惑。无法解除压制。";
                case "arena_3152":return "+350 生命，＋60 源石技艺强度，＋10 技能急速。主动效果　沿指定方向突进至多 4.5 单位，遇墙停止。对沿途敌人造成 100＋10% 源石技艺强度的源石技艺伤害。";
                case "arena_3222":return "+250 生命，＋15 技能急速，＋100% 基础法力回复，＋12% 治疗与护盾强度。主动效果　解除一名友方干员的眩晕、定身、减速、击飞和魅惑，并为其回复 100～250 生命，回复量随使用者等级提高。无法解除压制。";
                case "arena_3146":return "+40 攻击力，＋80 源石技艺强度，＋10% 全能吸血。主动效果　瞄准 20 单位内可见的敌方干员，优先选择靠近指针的目标。造成 175＋30% 源石技艺强度的源石技艺伤害，并使其减速 40%，持续 2 秒。";
                default:return text;
            }
        }
        internal static void Refine(HexCatalog254.Card card)
        {
            if(card.rules==null)return;
            switch(card.id)
            {
                case "UC12":if(card.rules.Length==5 && card.rules[4]=="原友方无Move，移动中使用原Idle姿态适配；攻击/技能/死亡用正确原动作，不借最终Boss。")Array.Resize(ref card.rules,4);break;
                case "S01":if(card.rules.Length>2)card.rules[2]=card.rules[2].Replace("boss23/首领目标免位移。","首领免疫此次击退。");break;
                case "UP01-I":if(card.rules.Length>0)card.rules[0]=card.rules[0].Replace("与原坚守II草案A03互斥。","与「盟约·坚守」互斥。");break;
                case "UC04":if(card.rules.Length>1)card.rules[1]=card.rules[1].Replace("每层按获得时血攻基准加算20%，无层数上限，不降低20%。死亡和重连保留至本局结束，不跨局。","每层增加的最大生命与攻击力各为获得本卡时对应数值的 20%，按初始基准累加，无层数上限。阵亡和重连保留层数，直到本局结束。阵亡和重连保留至本局结束。");break;
                case "UC05":if(card.rules.Length>0)card.rules[0]=card.rules[0].Replace("仅对持有者生效：每持有50源石锭获得5点攻速，消费后按剩余源石锭重新计算。","每持有 50 源石锭，自身获得 5 点攻速。消费后按剩余源石锭重新计算。");break;
                case "NC02":if(card.rules.Length>0)card.rules[0]=card.rules[0].Replace("采用原作攻速支线；MOBA不引入希望资源。100攻速点等于100%基础攻速，遵守原总攻速上限。","每 100 点攻速提供相当于基础攻速 100% 的加成，仍受总攻速上限限制。");break;
                case "EP03":if(card.rules.Length>1)card.rules[1]=card.rules[1].Replace("固定落点可以躲避；是原生整列冰凌的MOBA单落点适配，不是自由飞行法球。","预警出现后落点固定，离开预警范围即可躲避。");break;
                case "EP05":if(card.rules.Length>0)card.rules[0]=card.rules[0].Replace("冷却2秒；包括合法原主目标，但这是额外伤害包，不重复原AA主伤害；不伤建筑。","冷却 2 秒。范围伤害可命中符合条件的普攻主目标，不会再次结算普攻伤害，对建筑无效。");break;
                case "C05":if(card.rules.Length>2)card.rules[2]=card.rules[2].Replace("不救泉水、脚本处决、技能失败代价或已经阵亡的目标；死亡和重连不恢复预算，衍生治疗/护盾不能赋予守护。","无法抵挡泉水伤害、强制处决或技能失败代价。目标已阵亡时无法生效。阵亡或重连不会恢复可用次数。衍生治疗与护盾无法触发守护。");break;
            }
        }
    }
}
#endif
