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
        internal static string ExtraTalent(string hero,SkillModeText mode)
        {
            if(hero=="exusiai" && mode?.Has("beacon.respawnReduction")==true)
                return mode.Format("新约信标　开启 R 时，使剩余复活时间最长的 1 名已阵亡队友的剩余时间缩短 {beacon.respawnReduction:each}。期间新阵亡的队友同样生效，每名队友每次 R 至多触发一次。");
            if(hero=="duke234" && mode?.Has("talents.1.guardMinBlood")==true)
            {
                string cap=SkillModeText.Number(mode.Value("base.mp")+17*mode.Value("base.mpPer"));
                string minCooldown=SkillModeText.Number(mode.Value("talents.1.guardCooldown")-mode.Value("talents.1.guardCooldownReduction"));
                return mode.Format("血液储量　血液上限初始 {base.mp}，每次升级上限及当前值各增加 {base.mpPer}，18 级上限 "+cap+"。每秒回复上限的 {bloodRegenRatio:pct}。击败大小龙、击败干员、助攻、击败小兵、击败普通野怪分别回复 {talents.1.epicKillBlood}/{talents.1.heroKillBlood}/{talents.1.assistBlood}/{talents.1.minionKillBlood}/{talents.1.monsterKillBlood} 点。"
                    +"\n每缺 1 点血液，以 {talents.1.missingBloodHealthRatio:pct} 最大生命代偿。代偿将致死时无法施放。血液至少 {talents.1.guardMinBlood} 点且免死就绪时，消耗全部血液抵挡一次可被免疫的致命伤，并无敌 {talents.1.guardDuration} 秒，冷却随等级从 {talents.1.guardCooldown} 秒降至 "+minCooldown+" 秒。");
            }
            return null;
        }
        internal static string Talent(string hero,string text,SkillModeText mode)
        {
            if(string.IsNullOrEmpty(text) || mode==null)return text;
            if(hero=="hsguma" && mode.Has("talents.0.damageReduction") && text.StartsWith("战术装甲",StringComparison.Ordinal))
                return mode.Format("战术装甲　受到的非真实伤害降低 {talents.0.damageReduction:pct}。");
            if(hero=="hsguma" && mode.AllyNames!=null && text.StartsWith("特种作战策略",StringComparison.Ordinal))
                return mode.Format("特种作战策略　星熊存活时，自身及指定友方干员的护甲提高 {talents.1.armorBonus:pct}。\n当前受益干员包括"+mode.AllyNames+"。");
            if(hero=="ascln" && mode.Has("talents.1.dodgeChance") && text.StartsWith("噬光残影",StringComparison.Ordinal))
            {
                string active=mode.Percentages("skills.2.dodgeChance","skills.2.dodgeChancePerRank","skills.2.cooldowns");
                return mode.Format("噬光残影　攻击速度提高 {talents.1.attackSpeedRatio:pct}。受到非防御塔来源的非真实伤害时，有 {talents.1.dodgeChance:pct} 概率闪避。「死亡拘审」强化期间，闪避概率提高至 "+active+"，每次成功闪避回复 {skills.2.dodgeHealMaxHealthRatio:pct} 最大生命。闪避内置冷却 {talents.1.dodgeInterval} 秒。");
            }
            if(hero=="wisdel" && mode.Has("talents.0.primaryMultiplier") && text.StartsWith("好礼",StringComparison.Ordinal))
                return mode.Format("好礼　普攻对非建筑主目标造成 {talents.0.primaryMultiplier:pct} 攻击力的物理伤害。{talents.0.aftershockDelay} 秒后，在命中点半径 {talents.0.radius} 单位内造成一次 {talents.0.aftershockAdRatio:pct} 攻击力的物理余震。余震有效命中后有 {talents.0.detonateChance:pct} 概率引爆，造成 {talents.0.detonateAdRatio:pct} 攻击力的范围物理伤害并眩晕 {talents.0.stun} 秒。");
            if(hero=="typhon")text=text.Replace("天赋、E、R","「重如淤泥」「八箭齐射」与「永恒狩猎」");
            return text;
        }

        internal static string Skill(string hero,int slot,string text,SkillModeText mode)
        {
            if(hero=="crownslayer" && mode?.HasOverride==true)
            {
                if(slot==0)
                {
                    string speed=SkillModeText.Number((mode.Value("skills.0.attackSpeedMultiplier")-1)*100);
                    return mode.Format("隐身 {skills.0.hideDuration} 秒，移速提高 {skills.0.moveSpeedRatio:pct}，持续 {skills.0.hasteDuration} 秒。{skills.0.duration} 秒内，前 {skills.0.maxHits} 次普攻、「硝烟震爆」或「吞咽苦厄」命中时，额外造成 {skills.0.baseDamage}＋{skills.0.bonusAdRatio:pct} 额外攻击力的物理伤害。强化普攻的攻速提高 "+speed+"%。"
                        +"\n再次施放可免费收刀，造成 {skills.0.finisher.baseDamage}＋{skills.0.finisher.bonusAdRatio:pct} 额外攻击力的物理伤害。每消耗 1 次强化，追加 {skills.0.finisher.damagePerStack}＋{skills.0.finisher.adRatioPerStack:pct} 攻击力的物理伤害。首个目标承受全额收刀伤害，后续目标承受 {skills.0.finisher.secondaryMultiplier:each}。依据强化消耗次数，对首名敌方干员施加减速、定身或眩晕。"
                        +"\n冷却 {skills.0.cdRanks250} 秒，消耗 {skills.0.manaRanks250} 法力。");
                }
                if(slot==1)return mode.Format("跃向指定位置，对落点半径 {skills.1.radius} 单位内的敌人造成 {skills.1.activeAdRatio:each} 攻击力＋{skills.1.jumpBonusAdRatio:pct} 额外攻击力的物理伤害。途中被控制打断则不造成伤害。脱离敌方干员视野可刷新一次，脱战 {skills.1.refreshDelay} 秒后恢复刷新资格。\n冷却 {skills.1.cdRanks250} 秒，消耗 {skills.1.mana} 法力。");
                if(slot==2)return mode.Format("消耗 {skills.2.mana} 法力与 {skills.2.healthCostRatio:pct} 当前生命，{skills.2.windup} 秒后在脚下展开持续 {skills.2.duration} 秒的烟幕，每 {skills.2.interval} 秒消耗 {skills.2.healthCostPerTick:pct} 当前生命。位于烟幕内时隐身，造成伤害后显形 {skills.2.exposureDuration} 秒。"
                    +"\n再次施放引爆烟幕，对半径 {skills.2.range} 单位内的敌人造成 {skills.2.baseDamage}＋{skills.2.activeApRatio:pct} 源石技艺强度的源石技艺伤害，使被命中的敌方干员失明 {skills.2.blindDuration} 秒。在草丛起手时，离草后首次再施放可先迁移烟幕一次。\n冷却 {skills.2.cdRanks250} 秒。");
                if(slot==3)return mode.Format("攻击一名可见目标，造成 {extraSkill202.baseDamage}＋{extraSkill202.activeAdRatio:each} 攻击力＋{extraSkill202.bonusAdRatio:pct} 额外攻击力的物理伤害，并重置普攻。若敌方看不见你，可突进至非建筑目标身边，否则只能在普攻范围内施放。对建筑造成 {extraSkill202.structureMultiplier:pct} 伤害，不能突进。\n技能自动成长。冷却 {extraSkill202.cd} 秒，消耗 {extraSkill202.manaRanks250} 法力。");
            }
            if(hero=="viviana" && mode?.HasOverride==true)
            {
                if(slot==0)return mode.Format("学会后，普攻命中非建筑敌人获得 1 层充能，最多 {mechanics196.q.maximumStacks} 层，{mechanics196.q.stackDuration} 秒未命中则清空。施放时消耗全部充能，向前方半径 {mechanics196.q.radius} 单位、{mechanics196.q.angle}° 的扇形区域先斩击 {skills.0.initialSlashes}＋充能层数次，每次造成 {mechanics196.q.damage}＋{mechanics196.q.ap:pct} 源石技艺强度的源石技艺伤害，间隔 {mechanics196.q.slashInterval} 秒。"
                    +"\n再过 {mechanics196.q.finalDelay} 秒追加 1 次末斩，造成 {mechanics196.q.finalDamage}＋{mechanics196.q.finalAP:pct} 源石技艺强度的源石技艺伤害。消耗 {mechanics196.q.maximumStacks} 层时，末斩额外眩晕 {mechanics196.q.fullStackStun} 秒。\n冷却 {mechanics196.q.cd} 秒，消耗 {mechanics196.q.mana} 法力。");
                if(slot==1)return mode.Format("向瞄准方向的后方跳跃 {mechanics196.e.distance} 单位，遇墙停止。随后 {mechanics196.e.duration} 秒，普攻变为半径 {mechanics196.e.radius} 单位、{mechanics196.e.angle}° 的连续横扫。每次普攻进行 {mechanics196.e.strikes} 段横扫，每段造成 {mechanics196.e.physicalPerStrike:pct} 普攻的物理伤害，并额外造成总计 {mechanics196.e.magicTotal}＋{mechanics196.e.magicAP:pct} 源石技艺强度的源石技艺伤害。"
                    +"\n每次普攻只积累 1 层「光影迅捷剑」充能和 1 层「燃烛施明」。基础吸血和攻击特效不会翻倍。\n冷却 {mechanics196.e.cd} 秒，消耗 {mechanics196.e.mana} 法力。");
                if(slot==2)
                {
                    string refund=SkillModeText.Number(mode.Value("mechanics196.r.cancelRefund")*mode.Value("mechanics196.r.mana"));
                    return mode.Format("学会后解锁「燃烛施明」。普攻或「光影迅捷剑」命中非建筑敌人时，获得 {mechanics196.r.penetrationPerStack:pct} 法术穿透与 {mechanics196.r.resistPerStack:pct} 双抗，最多 {mechanics196.r.stackMaximum} 层，持续 {mechanics196.r.stackDuration} 秒。一次完整普攻只加 1 层。「光影迅捷剑」每次施放对每个目标最多叠 1 层。"
                        +"\n锁定 {mechanics196.r.range} 单位内可见的敌方干员，引导 {mechanics196.r.minimumCharge}～{mechanics196.r.maximumCharge} 秒，期间目标减速 {mechanics196.r.targetSlow:pct}，自身可移动。向目标当前位置发射光弹，穿过小兵，可被敌方干员阻挡。爆炸半径随蓄力从 {mechanics196.r.minimumRadius} 增至 {mechanics196.r.maximumRadius} 单位，造成 {mechanics196.r.damage}＋{mechanics196.r.ap:pct} 源石技艺强度的源石技艺伤害。"
                        +"\n命中干员后闪至最近命中者的近侧，获得持续 {mechanics196.r.enlightenedDuration} 秒的「明灭」。攻速提高 {mechanics196.r.enlightenedAS:pct}，「燃烛施明」效果提高至 {mechanics196.r.enlightenedPassiveMultiplier} 倍，伤害使目标法抗降低 {mechanics196.r.shred:pct}，持续 {mechanics196.r.shredDuration} 秒，不叠加。重置「散华」冷却。"
                        +"\n目标阵亡、丢失视野、受控或主动取消时返还 "+refund+" 法力，冷却缩至 {mechanics196.r.cancelCooldown} 秒。自身阵亡不返还。主动普攻或施放其他技能可取消引导，移动不取消。\n冷却 {mechanics196.r.cd} 秒，消耗 {mechanics196.r.mana} 法力。");
                }
            }
            if(hero=="silence2" && slot==0 && mode?.Enabled("skills.0.autoHeal")==true)
                return mode.Format("持续 {mechanics1512.q.duration} 秒，攻击力提高 {mechanics1512.q.ad}，攻击范围增加 {mechanics1512.q.rangeAdd} 单位。普攻改为治疗一名受伤友方干员，治疗量为当前攻击伤害的 {mechanics1512.q.heal:pct}。站定时自动治疗范围内生命比例最低的受伤友方干员（含自身），可用普攻指定优先目标。移动时暂停治疗。\n冷却 {mechanics1512.q.cd} 秒，消耗 {skills.0.mana} 法力。");
            if(string.IsNullOrEmpty(text))return text;
            if(hero=="eyja")
            {
                if(slot==0)return text.Replace("R期间不能开启Q。","淘气包停驻时仍可施放，骑乘时不可施放。").Replace("Q/E星术师","点燃和熔岩的星术师");
                if(slot==1)return text.Replace("可与Q或R共存。","可与点燃或火山共存，骑乘时不能施放。");
            }
            if(hero=="duke234" && mode?.Has("skills.2.targetHealthPercent")==true)
            {
                if(slot==0)
                {
                    double tick=mode.Value("skills.0.tickInterval");
                    string hits=tick>0?SkillModeText.Number(mode.Value("skills.0.duration")/tick):"0";
                    return text.Replace("5秒血雾每秒造成25/35/45/55/65＋15%法强的法术伤害，逐渐升至3倍。",
                        mode.Format("在 {skills.0.range} 单位内生成半径 {skills.0.radius} 的血雾，持续 {skills.0.duration} 秒，每 {skills.0.tickInterval} 秒造成一次源石技艺伤害。首次为（{skills.0.baseDamage}＋{skills.0.abilityPowerRatio:pct} 源石技艺强度）× {skills.0.tickInterval:pct}，逐次递增，第 "+hits+" 次为首次的 {skills.0.maxDamageMultiplier} 倍。"))
                        .Replace("再眩晕0.8～1.2秒。",mode.Format("再眩晕{skills.0.secondStunDuration}秒。大小龙免疫这两次眩晕。"));
                }
                if(slot==1)return text.Replace("E 召唤上限8只，充能10～6秒。",mode.Format("此技能的血裔最多同时存在 {skills.1.summonCap} 只。最多储存 {skills.1.charges} 次，每 {skills.1.cooldowns} 秒恢复 1 次。"));
                if(slot==2)return text.Replace("血柱穿过",mode.Format("施放 {skills.2.windup} 秒后，血柱穿过")).Replace("不占E上限","不占血涌濯身的召唤上限")
                    .Replace("普攻、Q和E","普攻和前两个技能")+mode.Format("基础冷却 {skills.2.cooldowns} 秒。");
            }
            if(hero=="mlynar" && slot==2)return text.Replace("，较此前倍率约降低 5%","").Replace("，不受本次削弱影响","")
                .Replace("联动仍为","联动为").Replace("R 自身","开启后自身").Replace("随 R 等级","随技能等级").Replace("E 位移","未宽解的悲哀位移");
            if(hero=="typhon")return text.Replace("与天赋和R共享","与天赋和「永恒狩猎」共享").Replace("与天赋和E共享","与天赋和「八箭齐射」共享");
            return text;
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
