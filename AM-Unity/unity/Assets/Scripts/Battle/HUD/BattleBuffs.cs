using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Atlas order matches FrontEnd/BuffAtlas. Skill effects use the operator's own icon.
        static readonly Dictionary<string,(int icon,string name,string detail)> BuffInfo =
            new Dictionary<string,(int,string,string)>
        {
            {"red",(0,"红 Buff","普攻附加 18 点伤害，并使目标减速 1.5 秒。")},
            {"blue",(1,"蓝 Buff","法力回复翻倍，技能冷却恢复速度提高 20%。")},
            {"fountainSpeed159g",(2,"泉水疾行","移动速度提高 {v}%。离开泉水后短暂保留。")},
            {"haste",(2,"疾行","移动速度提高 40%。")},
            {"shield",(3,"护盾","当前护盾还可吸收 {v} 点伤害。")},
            {"guard",(3,"坚守","受到的伤害降低 30%。")},
            {"sprint23",(13,"冲刺","移动速度提高 15%。")},
            {"coop23",(10,"协同作战","攻击速度提高 {v}%。")},
            {"double23",(10,"连击","下一次普攻打出两段攻击，造成额外伤害。")},
            {"reconstruct23",(10,"重构","在光环范围内，攻击力提高 5%。")},
            {"tenacity23",(3,"抵抗","受到的控制效果持续时间缩短 20%。")},
            {"diffusion23",(12,"扩散","技能急速提高 15 点。")},
            {"mlynarEmp38",(10,"强化普攻","下次普攻命中非建筑目标时，附加攻击力 15% 的伤害，回复攻击力 120% 的生命值。")},
            {"m3Regen41",(11,"再生","每秒为自身和附近友方英雄回复生命值。")},
            {"bagpipeArmor149y",(3,"防御强化","护甲提高 {v} 点，装填速度翻倍。")},
            {"harukaSpeed149y",(2,"轻盈步伐","移动速度提高 {v}%。")},
            {"ishar",(4,"深海猎人的祝福","普攻附加 20 点真实伤害，击杀单位时回复 3% 最大生命值。")},
            {"sui",(4,"天有四时","最大生命值提高 15%，攻击速度提高 25%。")},
            {"sami",(4,"安玛的爱","每秒回复 1.5% 最大生命值，免疫减速和眩晕。")},
            {"item_sweep",(15,"扫描","侦测周围 15 范围内的隐藏单位。")},
            {"boss23",(4,"首领祝福","攻击力提高 8%，护甲和魔抗各提高 12 点。")},
            {"bossIshar",(4,"深海猎人的祝福","攻击力、法术强度、最大生命值、护甲和魔抗提高 10%。")},
            {"bossSui",(4,"天有四时","技能冷却时间缩短 15%。")},
            {"bossSami",(4,"安玛的爱","造成的伤害提高 15%，受到的伤害降低 20%。")},
            {"fire",(5,"火龙祝福","每层提高 5% 攻击力和法术强度。")},
            {"electric",(6,"电龙祝福","每层提高 5% 攻击速度，缩短 5% 技能冷却时间。")},
            {"earth",(7,"土龙祝福","每层提高 5% 护甲和魔抗。")},
            {"ice",(8,"冰龙祝福","每层提高 10% 移动速度。")},
            {"water",(9,"水龙祝福","每层每 5 秒回复 2% 最大生命值。")},
            {"stasis",(14,"凝滞","免疫伤害，期间无法移动或行动。")},
            {"item_potion",(11,"生命药水","每秒回复 {v} 点生命值。")},
            {"item_ironElixir",(3,"钢铁合剂","韧性提高 25%。")},
            {"item_artsElixir",(12,"法术合剂","法术强度提高 50 点，每秒额外回复 3 点法力。")},
            {"item_wrathElixir",(10,"愤怒合剂","攻击力提高 30 点，生命偷取提高 12%。")},
            {"item_move",(13,"加速","移动速度提高 {v}%。")},
            {"item_flatMove",(13,"轻盈","移动速度提高 {v} 点。")},
            {"item_force",(3,"自然之力","叠满 8 层时获得 70 点魔抗和 8% 移动速度。")},
            {"item_guinsoo",(10,"狂怒","每层提高 8% 攻击速度，最多叠加 4 层。")},
            {"item_ardent",(0,"炽热","攻击速度提高 25%，普攻附加 20 点魔法伤害。")},
            {"item_pipesAura",(2,"攻速光环","攻击速度提高 {v}%。")},
            {"item_hexplate",(6,"超载","攻击速度提高 30%，移动速度提高 15%。")},
            {"item_yuntal",(10,"疾射","攻击速度提高 30%。")},
            {"item_fiend",(10,"狂袭","攻击速度提高 50%，普攻消耗层数。")},
            {"item_hunger",(11,"渴血","全能吸血提高 15%。")},
            {"item_maw",(11,"救主","全能吸血提高 10%。")},
            {"item_terminus",(10,"明暗交替","交替获得双抗和双穿，最多叠加 6 层。")},
            {"item_protoplasm",(11,"复苏","每秒回复 {v} 点生命值，并获得 10% 移速和 25% 韧性。")},
            {"item_optics",(15,"远见","攻击距离增加 3.4。")},
            {"item_actualize",(12,"法力涌动","技能消耗翻倍，增强技能伤害和护盾，加快前两个技能的冷却恢复。")},
            {"item_celestial",(3,"星界庇护","受到的伤害降低 25%。")},
            {"item_dream",(12,"梦境","抵挡下一次伤害的一部分，并强化下一次普攻。")},
            {"item_shojin",(10,"聚焦","每层提高 3% 技能伤害，最多叠加 4 层。")},
            {"item_zeke",(8,"冰霜风暴","持续对周围敌人造成魔法伤害并使其减速 30%。")},
            {"item_titanic",(10,"巨型冲击","下一次普攻附加自身最大生命值 6% 的伤害。")},
            {"item_hurtRegen",(11,"受击回复","每秒额外回复 {v} 点生命值。")},
            {"item_hubris",(10,"盛名","攻击力提高 {v} 点。")},
            {"item_water",(9,"流水","法术强度提高 40 点，技能急速提高 15 点。")}
        };

        const int BuffColumns=21, BuffStep=32, BuffRow=39;
        Texture2D buffAtlas;
        GUIStyle buffTime,buffBody,buffRemaining;
        static readonly string[] BuffTimes=MakeBuffTimes();

        static string[] MakeBuffTimes()
        {
            var labels=new string[301];
            labels[0]="常驻";
            for(int i=1;i<labels.Length;i++)labels[i]=i<60?i+"s":$"{i/60}:{i%60:00}";
            return labels;
        }

        static Rect BuffBounds(Rect dock,Unit me,bool hideAmmo=false)
        {
            int n=me?.alive==true?me.statusBuffs?.Length??0:0;
            if(n==0)return default;
            float h=BuffRow*((n+BuffColumns-1)/BuffColumns);
            return new Rect(dock.x+6,dock.y-h-(hideAmmo?0:AmmoBounds(dock,me).height),Mathf.Min(n,BuffColumns)*BuffStep-3,h-3);
        }

        static Rect BuffTile(Rect bounds,int i)
            =>new Rect(bounds.x+i%BuffColumns*BuffStep,bounds.yMax-36-i/BuffColumns*BuffRow,29,36);

        bool DrawBuffStrip(Rect bounds,Unit me,ContentEntry hero,bool recalling)
        {
            if(bounds.width==0)return false;
            if(buffTime==null)
            {
                buffAtlas=Resources.Load<Texture2D>("FrontEnd/BuffAtlas");
                buffTime=TerminalText(10,Color.white,true,TextAnchor.MiddleCenter);
                buffRemaining=TerminalText(10,Color.white,false,TextAnchor.MiddleRight);
                buffBody=TerminalText(11,Color.white);
                buffBody.wordWrap=true;
            }
            Vector2 pointer=Event.current.mousePosition;
#if UNITY_STANDALONE_WIN
            if(smokeBuffPointer.HasValue)pointer=smokeBuffPointer.Value;
#endif
            int hovered=-1;
            for(int i=0;i<me.statusBuffs.Length;i++)
            {
                var b=me.statusBuffs[i];
                var tile=BuffTile(bounds,i);
                bool hover=tile.Contains(pointer);
                if(hover)hovered=i;
                var accent=BuffAccent(b.key);
                bool expiring=b.t>0 && b.t<=5;
                Glass(tile,BattlePaper,4);
                Glass(tile,hover?Color.white:expiring?BattleGold:accent,4,hover?2:1);
                var icon=new Rect(tile.x+4,tile.y+2,21,21);
                var skill=b.key=="skill"?OperatorSkillIcon(hero,b.slot):null;
                if(skill!=null)GUI.DrawTexture(icon,skill);
                else
                {
                    int index=BuffInfo.TryGetValue(b.key,out var info)?info.icon:15;
                    GUI.DrawTextureWithTexCoords(icon,buffAtlas,new Rect(index%8/8f,(1-index/8)*.5f,.125f,.5f));
                }
                if(b.stacks>0 && b.t>0)
                {
                    var count=new Rect(tile.xMax-13,tile.y+12,12,12);
                    Glass(count,DockInk,2);
                    BattleLabel(count,b.stacks.ToString(),buffTime,BattleGold);
                }
                int seconds=Mathf.Max(0,Mathf.CeilToInt(b.t));
                string clock=seconds==0 && b.stacks>0?b.stacks+" 层":
                    seconds<BuffTimes.Length?BuffTimes[seconds]:$"{seconds/60}:{seconds%60:00}";
                BattleLabel(new Rect(tile.x,tile.y+22,tile.width,13),clock,buffTime,expiring?BattleGold:Color.white);
            }
            if(hovered>=0)DrawBuffTooltip(bounds,BuffTile(bounds,hovered),me.statusBuffs[hovered],hero,recalling);
            return hovered>=0;
        }

        // In game (including replays), trust the frame. Before deployment use
        // the selected mode so a room and a local match show the same kit.
        bool OperatorRulesP0 => localView!=null?localView.balanceP0:
            playingReplay==null && !options.training && !options.trial && !options.dukeTrial && !options.hexMode &&
            (options.map=="summoners-rift-14-1" || options.map=="sanctuary-forest-185" && options.grandSanctuary);

        bool SoloProfile258 {
            get {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                return playingReplay==null && room==null && nativeRoom==null && !connected && string.IsNullOrEmpty(token);
#else
                return false;
#endif
            }
        }
        string NearlText258(ContentEntry hero,string text)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(SoloProfile258)text=Guide259.Talent(hero.id,text);
            if(hero.id=="nearl2" && SoloProfile258 && !string.IsNullOrEmpty(text))
                return text.Replace("永久获得10攻击力","永久获得"+SpringRules125.NearlReward258+"点攻击力")
                    .Replace("Q学习后通过击杀累积40点，","学会Q后，击败敌人积蓄灿焰。\n满40点时，")
                    .Replace("；40点永久","。\n满40点时，永久")
                    .Replace("；整局一次，进度与奖励阵亡保留。","。\n每局一次，阵亡保留进度与加成。")
                    .Replace("造成70/","造成\n70/")
                    .Replace("和原版S1发光武器","并点亮灿焰长刃").Replace("及原版S1发光武器表现","并点亮灿焰长刃");
#endif
            return text;
        }

        string SkillDescription123(ContentEntry hero,int slot)
        {
            string text=hero.skillDescriptions[slot];
            if(string.IsNullOrEmpty(text))return text;
            bool standard=OperatorRulesP0;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(SoloProfile258)text=Guide259.Skill(hero.id,slot,text);
            if(!standard && (TouchInterface || playingReplay!=null || room!=null || nativeRoom!=null || connected || !string.IsNullOrEmpty(token)))return text;
#else
            if(!standard)return text;
#endif
            if(hero.id=="dionysus" && slot==0)
                return text.Replace("距离14","距离16").Replace("长14","长16").Replace("长度14","长度16");
            if(hero.id=="eyja" && slot==2)
                return "一段 · 淘气包直冲18单位，撞墙停止。首次施放会结束「点燃」，沿途造成120/190/260（+85% 技能强度 S）术伤，眩晕0.75/0.9/1.05秒。停驻5秒，可受击并主动攻击。"
                      +"\n二段 · 淘气包存活时可免费骑乘 5 秒，再次结束「点燃」，移速和减伤+25/30/35%（真实伤害除外），仅可移动。火山在半径16内自动攻击10轮，每轮至多4个目标，各受42/58/74（+32% 技能强度 S）术伤。"
                      +"\n每轮重选 · 干员＞兵线＞大小龙＞野怪＞召唤物，同类就近，不锁建筑。技能强度 S 为等级基础攻击力（含被动及自身团队增益）＋55% 源石技艺强度，不计装备攻击力。"
                      +(standard?"冷却50/47.5/45秒，法力110。":"");
            if(hero.id=="qiubai" && slot==1)
                return text.Replace("直接命中消耗旧印记并刷新承影。","仅承影位移命中消耗自己的落英印记并刷新承影。普攻和其他技能保留印记。");
            if(hero.id=="nearl2")
            {
                if(slot==0)return NearlText258(hero,text).Replace("70/100/130/160/190","80/110/140/170/200").Replace("9/8.5/8/7.5/7秒","8.5/8/7.5/7/6.5秒");
                if(slot==1)return text.Replace("100/140/180/220/260","110/150/190/230/270").Replace("22/21/20/19/18秒","20/19/18/17/16秒");
                if(slot==2)
                {
                    text=text.Replace("全图选择","从传送面板选择").Replace("，使用原版S2攻击动作与音效","").Replace("120/105/90秒","110/95/80秒");
                    if(!standard)return text.Replace("25%最大生命护盾","28%最大生命护盾");
                    return hero.nearlShieldP0>0?text.Replace("25%最大生命护盾",Mathf.RoundToInt(100*hero.nearlShieldP0)+"%最大生命护盾"):text;
                }
            }
            if(!standard)return text;
            if(hero.id=="typhon" && slot==2)
                return text.Replace("每发主目标至少眩晕0.4秒","重弹按强化普攻结算。主目标基础眩晕0.4秒，受韧性影响，建筑免控");
            if(hero.id=="silence2" && slot==0)
                return text.Replace("需要普攻指令，空A不恢复、移动时不普攻。","站定自动治疗受伤友方干员（含自身），普攻可指定目标，移动时暂停。");
            if(hero.id=="viviana")
                return text.Replace("10/15/20/25/30+7%","12/18/24/30/36+8%")
                    .Replace("60/85/110/135/160+35%","70/100/130/160/190+40%")
                    .Replace("20/24/28/32/36+50%","24/29/34/39/44+58%")
                    .Replace("200/300/400+80%","230/345/460+90%");
            if(hero.id=="crownslayer")
                return text.Replace("24/28/32/36/40＋35%","28/33/38/43/48＋40%")
                    .Replace("70/100/130/160/190＋80%","80/115/150/185/220＋90%")
                    .Replace("15/20/25/30/35＋15%","18/23/28/33/38＋16%")
                    .Replace("80/85/90/95/100%攻击力＋65%","85/90/95/100/105%攻击力＋73%")
                    .Replace("200/350/500＋125%","230/400/570＋140%")
                    .Replace("20/40/60/80/100＋75/85/95/105/115%攻击力＋35%","23/46/69/92/115＋80/90/100/110/120%攻击力＋40%");
            return text;
        }

        static Color BuffAccent(string key)=>key=="red"?BattleRed:key=="blue"?new Color32(108,202,255,255):DockMint;

        void DrawBuffTooltip(Rect bounds,Rect tile,StatusBuff buff,ContentEntry hero,bool recalling)
        {
            string title,body;
            if(buff.key=="skill")
            {
                int i=buff.slot;
                title=ProfileSkillName(i<(hero?.skills?.Length??0)?hero.skills[i]:null,i);
                body=i<(hero?.skillDescriptions?.Length??0)?SkillDescription123(hero,i):"";
            }
            else if(BuffInfo.TryGetValue(buff.key,out var info))
            {
                title=info.name;
                body=info.detail.Replace("{v}",buff.value.ToString("0.#"));
                if(OperatorRulesP0 && buff.key=="bossSami")body="施加的常规控制时间增加 15%，受到的常规控制时间缩短 20%。";
                if(OperatorRulesP0 && buff.key=="tenacity23")body="受到的常规控制时间缩短 20%，不影响击飞、强制位移或施法自锁。";
            }
            else return;
            if(buff.stacks>0)title+="  ×"+buff.stacks;
            bool transferable=buff.key=="red"||buff.key=="blue";
            string remaining=buff.t>0?$"剩余 {Mathf.Ceil(buff.t*10)/10:0.0} 秒":"常驻";
            const float width=265;
            dockTip.text=body;
            float h=Mathf.Ceil(buffBody.CalcHeight(dockTip,width-22));
            var panel=new Rect(Mathf.Min(tile.x,bounds.x+DockWidth-width-12),0,width,h+36+(transferable?19:0));
            panel.y=bounds.y-panel.height-4-(recalling?36:0);
            var accent=BuffAccent(buff.key);
            Glass(panel,BattlePaper,5);
            Glass(panel,accent,5,1);
            float x=panel.x+11,y=panel.y+4;
            BattleLabel(new Rect(x,y,width-102,18),title,dockName,accent);
            BattleLabel(new Rect(panel.xMax-99,y,88,18),remaining,buffRemaining,BattleWhite);
            Glass(new Rect(x,y+20,width-22,1),DockLine,0);
            BattleLabel(new Rect(x,y+25,width-22,h),body,buffBody,Color.white);
            if(transferable)BattleLabel(new Rect(x,y+27+h,width-22,15),"击杀携带者可继承此增益，刷新至 90 秒。",buffBody,BattleGold);
        }
    }
}

