using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        int effectPreference=-1;

        bool LessFlash
        {
            get
            {
                if(effectPreference<0)effectPreference=PlayerPrefs.GetInt(controlPrefsKey+".reduceFx",0);
                return effectPreference==1;
            }
        }

        void ChooseEffects(bool reduced)
        {
            effectPreference=reduced?1:0;
            PlayerPrefs.SetInt(controlPrefsKey+".reduceFx",effectPreference);
            PlayerPrefs.Save();
            if(battlefield!=null)battlefield.ReduceFlashes=reduced;
        }

        // Derive labels, readiness and release guards from the same public
        // state. Reconnects, replays and cooldown resets need no local timers.
        readonly struct FollowUp
        {
            internal readonly string label;
            internal readonly float remaining,duration;
            internal FollowUp(string label,float left=0,float span=0)
            {this.label=label;remaining=left;duration=span;}
        }

        FollowUp NextCast(Unit me,int i,AimShape guide=null)
        {
            // Only resolve a catalogue for stages which actually display a bar.
            // Its elapsed time still comes from the authoritative snapshot.
            float Span(string field,float fallback)
            {
                var parameters=(guide??SkillGuide(ActiveOperator(me),i))?.Parameters;
                return (float?)parameters?.Skill?[field]??(float?)parameters?.Mechanism?[field]??fallback;
            }
            if(me?.hero=="typhon" && i==2 && me.typhonShotsP0>0)
                return new FollowUp("结束狩猎",me.typhonRemaining,Span("duration",12));
            switch(me?.hero)
            {
                case "saria" when i==2 && CalciumState.Read(me) is CalciumState fist:
                    if(fist.phase=="ready")return new FollowUp("钙质化",fist.remaining,Span("recastTime",5));
                    if(fist.phase=="brace")return new FollowUp(fist.charge>=.999f?"蓄满":"蓄力",fist.remaining,Span("chargeTime",1.5f));
                    if(fist.phase=="ground")return new FollowUp("引导",fist.remaining,Span("channel",1));
                    return default;
                case "surtr" when i==1 && me.skillStock?.eWindow>0:
                    return new FollowUp("二段",me.skillStock.eWindow,Span("recast",3));
                case "mlynar" when i==1 && me.skillStock?.eWindow>0:
                    return new FollowUp("二段",me.skillStock.eWindow,Span("recastWindow",3));
                case "dionysus" when i==0 && me.skillStock?.nextRound>=2:
                    int round=me.skillStock.nextRound;
                    return new FollowUp(round==2?"二轮":round==3?"三轮":round+"轮");
                case "logos" when me.logos195?.Active(i)==true:
                    return new FollowUp("关闭");
                case "jian" when i==2 && localView!=null && me.skillStock?.r>0 && me.skillStock.rEnd>localView.time:
                    return new FollowUp("追击",me.skillStock.rEnd-localView.time,Span("recastWindow",6));
                case "viviana" when i==2 && me.viviana196?.rCharge?.serial>0:
                    var windup=me.viviana196.rCharge;
                    float duration=windup.hold && !windup.releaseQueued?windup.max:windup.min;
                    return new FollowUp(windup.hold && !windup.releaseQueued?"释放":"蓄力",
                        Mathf.Max(0,duration-windup.elapsed),duration);
                case "exusiai" when i==0 && me.skillStock?.qWindow>0:
                    return new FollowUp("强化中",me.skillStock.qWindow,Span("duration",7));
                case "exusiai" when i==2 && me.skillStock?.rActive==true:
                    return new FollowUp("收起",me.skillStock.rWindow,Span("duration",12));
                case "wisdel" when i==1 && me.skillStock?.eActive==true || i==2 && me.skillStock?.rActive==true:
                case "ceobe" when i==1 && me.skillStock?.eActive==true:
                case "schwarz" when i==2 && me.skillStock?.rActive==true:
                    return new FollowUp("收起");
                case "texas2" when i==1 && TexasRecast(me,localView,options.team):
                    return new FollowUp("再施",me.texas193.eRecastUntil-localView.time,Span("recastWindow",8));
                case "ulpian" when i==2 && UlpianRecast.Ready(me,options.team):
                    return new FollowUp("回锚");
                case "talulah" when i==1 && me.talulah202?.wRemaining>0:
                    return new FollowUp("反击",me.talulah202.wRemaining,Span("duration",4));
                case "kaltsit" when i==3 && PetDeployed(me):
                    return new FollowUp("召回");
                case "ray" when me.trio209!=null:
                    var s=me.trio209;
                    if(i==0 && s.qPhase=="recall")return new FollowUp("召回");
                    if(i==0 && s.qPhase=="roll")return new FollowUp("翻滚",s.rollRemaining,Span("rollWindow",2));
                    if(i==2 && s.rPhase=="select")return new FollowUp("锁定",s.selectRemaining,Span("selectDuration",10));
                    break;
                case "skadi" when i==1 && me.skadi210?.CanContinue==true:
                    var wave=me.skadi210;
                    return new FollowUp(wave.NextStageLabel,wave.eWindowRemaining,wave.WindowDuration);
                case "chongyue" when i==3 && me.op250?.activeE>0:
                    return new FollowUp("收势",me.op250.activeE,Span("duration",4));
                case "crownslayer" when me.op250!=null:
                    if(i==0 && me.op250.activeQ>0)return new FollowUp("斩击",me.op250.activeQ,Span("duration",5));
                    if(i==2 && me.op250.activeR>0)return new FollowUp(me.op250.canMigrate?"迁移":"引爆",me.op250.activeR,Span("duration",5));
                    break;
            }
            return default;
        }

        static (int count,int cap) Charges(Unit me,int i,SkillParameters parameters=null)
        {
            var stock=me?.skillStock;
            if(stock!=null)
            {
                if(i==0 && stock.qMax>0)return (stock.q,stock.qMax);
                if(i==1 && stock.eMax>0)return (stock.e,stock.eMax);
                if(i==2 && stock.rMax>0)return (stock.r,stock.rMax);
            }
            // Some hosts provide the current stock but omit the capacity.
            int Capacity(int fallback)=>(int?)parameters?.Skill?["charges"]??fallback;
            switch(me?.hero)
            {
                case "saria" when i==0 && me.saria1511!=null:return (me.saria1511.charges,Capacity(2));
                case "zuole" when i==0:return (me.zlQCharges,Capacity(2));
                case "cqbw" when i==0 && me.cqbw1514!=null:
                    return (me.cqbw1514.qCharges,(int?)parameters?.Mechanism?["maxCharges"]??2);
                case "magallan" when i==1 && me.trio209!=null:return (me.trio209.charges,Capacity(3));
                case "duke234" when i==1 && me.duke234!=null:return (me.duke234.charges,Capacity(2));
                case "chongyue" when i==0 && me.op250!=null:
                case "hellagur" when i==1 && me.op250!=null:return (me.op250.charges,Capacity(2));
                default:return default;
            }
        }

        // Show the minimum required at input, before any hit-based refund.
        // Actualize checks twice the catalogue price before the hero-specific
        // cast runs. A free follow-up can still require that minimum.
        float ManaRequired(Unit me,int i,AimShape guide)
        {
            if(me==null || me.maxMp<=0 || (uint)i>3 || me.hero=="duke234")return 0;
            if(i==2 && me.hero=="saria" && CalciumState.Read(me)!=null)return 0;
            if(me.hero=="typhon" && i==2 && me.typhonShotsP0>0)return 0;
            int level=OperatorRank(me,i);
            if(level<1)return 0;
            var parameters=guide?.Parameters;
            var skill=parameters?.Skill;
            var rule=parameters?.Mechanism;
            float price=(float?)skill?["mana"]??guide?.mana??0;
            bool follow=NextCast(me,i,guide).label!=null && me.hero!="dionysus";
            if(follow && me.hero=="exusiai")return 0;
            float needed=0;
            if(!follow)
            {
                needed=me.hero=="gladiia"?price:(float?)rule?["mana"]??price;
                if(me.hero=="logos" && i==0)needed=(float?)rule?["manaPerSecond"]??price;
                if((skill?["manaRanks"]??skill?["manaRanks250"]) is JArray ranks && ranks.Count>=level)
                    needed=(float)ranks[level-1];
                else if(skill==null)
                {
                    // Old catalogues have no fourth-slot fee or rank curves.
                    if(me.hero=="talulah" && i==3)needed=50;
                    if(me.hero=="lee" && i==0)needed=45+5*level;
                    if(me.hero=="crownslayer" && i==0)needed=25+5*level;
                    if(me.hero=="crownslayer" && i==3)needed=15+5*level;
                }
                if(me.hero=="viviana" && i!=2 && me.viviana196?.rCharge?.serial>0)
                {
                    var ultimate=parameters?.Hero?["mechanics196"]?["r"];
                    needed=Mathf.Max(0,needed-((float?)ultimate?["mana"]??0)*((float?)ultimate?["cancelRefund"]??0));
                }
            }
            // Actualize checks the main catalogue slot before the active form
            // or a rank-dependent skill charges its own cost.
            if(me.hero=="amiya" && i<3)price=(float?)parameters?.Hero?["skills"]?[i]?["mana"]??price;
            if(i<3 && price>0 && me.statusBuffs!=null && me.hero!="talulah" && me.hero!="gladiia" &&
                me.hero!="logos" && !(me.hero=="viviana" && follow))
                foreach(var buff in me.statusBuffs)
                    if(buff?.key=="item_actualize" && buff.t>0)return Mathf.Max(needed,price*2);
            return needed;
        }

        // Format only on a rejected command or hover. The per-frame badges
        // keep using the shared, allocation-free reason.
        string CastExplanation(Unit me,int i,AimShape guide,string reason)
        {
            if(reason=="法力不足")return $"法力不足    {Mathf.FloorToInt(me.mp)} / {ManaRequired(me,i,guide):0}";
            if(me?.hero=="chen" && i==2 && me.chen152?.max>0 && me.chen152.stacks<me.chen152.max)
                return $"剑意不足    {me.chen152.stacks} / {me.chen152.max}";
            return reason;
        }

        NumberCaption aimMP,aimHP,aimBlood;

        string AimResource(Unit me,ContentEntry hero,int i,out Color color)
        {
            color=AimMana;
            if(me?.alive!=true || (uint)i>3)return null;
            if(me.hero=="duke234" && me.duke234?.bloodCosts?.Length>i)
            {
                var d=me.duke234;
                color=new Color32(255,153,145,255);
                if(d.hpCosts?.Length>i && d.hpCosts[i]>0)return aimHP.Get(d.hpCosts[i],"补扣 "," 生命");
                return aimBlood.Get(d.bloodCosts[i],"需 "," 血液");
            }
            int n=Mathf.CeilToInt(ManaRequired(me,i,SkillGuide(hero,i)));
            return n>0?aimMP.Get(n,"需 "," 法力"):null;
        }

        string SkillBlocked(Unit me,int i,AimShape guide)
        {
            if(me==null || (uint)i>3)return null;
            if(!me.alive)return "阵亡时无法施放技能";
            if(me.hero=="typhon" && i<2 && me.typhonShotsP0>0)return "永恒狩猎期间无法施放";
            if(i<3 && me.skillLv?.Length>i && me.skillLv[i]==0)
                return me.points>0?"技能尚未学习，请先点 + 升级":"技能尚未学习";
            if(me.hero=="saria" && CalciumState.Read(me) is CalciumState fist && fist.phase!="ready" &&
                !(i==2 && fist.phase=="brace"))return fist.phase=="ground"?"正在引导钙质化":"正在施展重拳";
            if(me.hero=="skadi" && me.skadi210!=null)
            {
                if(me.skadi210.channelRemaining>0)return "正在跃击";
                if(i==0 && me.skadi210.qRemaining>0)return "无畏冲阵已生效";
                if(i==2 && me.skadi210.tideRemaining>0)return "涌潮姿态已生效";
            }
            if(me.talulah202?.channelRemaining>0 ||
               me.hero=="lee" && me.trio209?.channelRemaining>0)return "正在引导技能";
            switch(me.hero)
            {
                case "chen" when i==2 && me.chen152?.max>0 && me.chen152.stacks<me.chen152.max:
                    return "需要满剑意才能施放赤霄·绝影";
                case "exusiai" when i==0 && me.skillStock?.qWindow>0:return "强化弹尚未用完";
                case "wang" when i==0 && me.skillStock?.q==0:return "黑棋不足，等待补充";
                case "wang" when i==1 && me.skillStock?.e==0:return "白棋不足，等待补充";
                case "dusk" when i==0 && me.skillStock?.edgeTime>0:return "普攻已强化，请先攻击";
                case "logos" when i==1 && me.logos195?.Ractive==true:return "请先关闭延异视阈";
                case "logos" when i==2 && me.logos195?.Eactive==true:return "请先关闭提喻";
                case "ines" when i==2 && me.skillStock?.returnReady==false:return "范围内没有可返回的哨兵";
                case "wisdel" when me.skillStock!=null:
                    var stock=me.skillStock;
                    if(i==0 && stock.shadowLimit)
                    {
                        int cap=(int?)guide?.Parameters?.Skill?["summonCap"]??2;
                        return cap==2?"已部署两个残影":$"残影部署已达上限（{cap}）";
                    }
                    if(i==1 && stock.rActive)return "请先结束爆裂黎明";
                    if(i==2 && !stock.rActive && stock.reserve<4)return "储备弹药不足 1 发";
                    break;
                case "swire2" when (i==0 || i==2) && me.swire158!=null:
                    var rule=guide?.Parameters?.Mechanism;
                    float price=(float?)rule?[i==0?"coinCost":"minimumCoins"]??1;
                    if((rule!=null || me.swire158.max>0) && me.swire158.coins<price)return "金币不足，等待下次补充";
                    break;
                case "ray" when me.trio209!=null:
                    if(i<2 && me.trio209.qPhase=="return")return "沙地兽正在返回";
                    if(i==2 && me.trio209.aiming)return "正在瞄准";
                    if(i==2 && me.trio209.rPhase=="boost")return "得见光芒已生效";
                    break;
                case "kaltsit" when i>0 && me.kaltsit201?.rebuildRemaining>0:
                    return "Mon3tr 重构中";
                case "duke234" when me.duke234!=null:
                    var d=me.duke234;
                    if(i==2 && !d.unlocked)return "附近没有满足血线条件的可见敌方干员";
                    if(i==1 && d.spawnFull)return "血裔数量已达上限";
                    if(d.hpCosts?.Length>i && d.hpCosts[i]>=me.hp && d.hpCosts[i]>0)
                        return "血液不足，剩余生命无法补足消耗";
                    break;
                case "magallan" when i==1 && me.trio209!=null:
                    if(me.trio209.charges<=0)return "无人机补充中";
                    int limit=(int?)guide?.Parameters?.Skill?["summonCap"]??2;
                    int count=0;
                    if(localView?.trioSummons209!=null)
                        foreach(var u in localView.trioSummons209)
                            if(u?.kind=="drone" && u.owner==me.id)count++;
                    if(count>=limit)return limit==2?"已部署两架无人机，请先用 Q 召回":$"无人机部署已达上限（{limit}）";
                    break;
            }
            if(ManaRequired(me,i,guide)>me.mp+.001f)return "法力不足";
            return null;
        }

        // The same slot can mean a different action before and after a
        // recast window. Never release a held gesture into a new stage.
        string armedHero,armedFollowUp,armedMode;

        static string GestureMode(Unit me,int i)
        {
            switch(me?.hero)
            {
                case "ray" when i==1:return me.trio209?.qPhase;
                case "magallan" when i!=0:return me.trio209?.mode;
                case "kaltsit" when i<2:return me.kaltsit201?.petMode;
                case "duke234" when i==0:return me.duke234?.controlled==true?"cleanse":"field";
                case "mon3tr":return me.skillStock?.meltdown==true?"meltdown":"medical";
                case "amiya":return me.amiya1512?.form;
                default:return null;
            }
        }

        int armedSlot=-1;
        void TrackAim(Unit me,string action,int i)
        {
            touchChargeRelease=false;
            aimedAt=Time.unscaledTime;
            armedSlot=action=="skill"?i:-1;
            armedHero=me?.hero;
            armedFollowUp=armedSlot>=0?NextCast(me,i).label:null;
            armedMode=armedSlot>=0?GestureMode(me,i):null;
        }

        bool RejectCast(string reason)
        {
            aiming=null;
            ClearRelease();
            desktopSuggestion=touchSuggestion=null;
            cooldownTip=reason;
            cooldownTipUntil=Time.unscaledTime+1.05f;
            return false;
        }

        static readonly string[] Tenths={"","0.1","0.2","0.3","0.4","0.5","0.6","0.7","0.8","0.9","1"};
        static string ShortTime(float seconds)=>Tenths[Mathf.Clamp(Mathf.CeilToInt(seconds*10),1,10)];

        void SkillBadges(Rect rect,Unit me,int i,AimShape guide,float cooldown,bool touch)
        {
            if(me==null || OperatorRank(me,i)<=0)return;
            var next=NextCast(me,i,guide);
            if(waitingCast?.i==i)
                Glass(rect,DockMint,touch?100:3,2);
            if(cooldown<=0)
            {
                var block=me.hero=="exusiai" && i==0 && me.skillStock?.qWindow>0?null:SkillBlocked(me,i,guide);
                if(block!=null)
                {
                    bool low=block=="法力不足";
                    Glass(rect,low?new Color32(6,45,95,175):new Color32(11,18,27,149),touch?100:2);
                    string reason=low?"缺蓝":!me.alive?"阵亡":me.hero=="duke234"?
                        (i==2 && me.duke234?.unlocked==false?"血线":i==1 && me.duke234?.spawnFull==true?"已满":"缺血"):
                        me.hero=="wisdel"?(i==2?"缺弹":i==0?"已满":"锁定"):me.hero=="ines" && i==2?"无哨":
                        me.hero=="chen" && i==2?"剑意":me.hero=="wang"?"缺棋":me.hero=="dusk"?"普攻":
                        me.hero=="logos"?"互斥":me.hero=="swire2"?"缺币":
                        me.hero=="ray" && i==2 && me.trio209?.aiming==true?"瞄准":
                        me.hero=="magallan" && i==1 && me.trio209?.charges>0?"已满":"等待";
                    BattleLabel(rect,reason,dockBadge,low?AimMana:BattleGold);
                }
                else if(next.label!=null)
                {
                    Glass(rect,BattleGold,touch?100:3,2);
                    ReturnLabel(rect,next.label);
                }
            }
            if(next.remaining>0 && next.duration>0)
            {
                var line=new Rect(rect.x+5,rect.y+(touch?6:2),rect.width-10,3);
                Glass(line,DockInk,1);
                line.width*=Mathf.Clamp01(next.remaining/next.duration);
                Glass(line,next.remaining<.5f?BattleRed:BattleGold,1);
            }
            var (count,cap)=Charges(me,i,guide?.Parameters);
            if(cap<=0)return;
            float width=Mathf.Min(cap*7f,Mathf.Max(1,rect.width-6));
            float x=rect.center.x-width*.5f-1,y=rect.y+(touch?4:1);
            Glass(new Rect(x-1,y,width+3,6),DockInk,2);
            // A large training capacity can exceed the available pixels.
            float step=width/cap;
            if(step<3)
            {
                Glass(new Rect(x+1,y+1,width*Mathf.Clamp01((float)count/cap),4),DockMint,1);
                return;
            }
            for(int n=0;n<cap;n++)
                Glass(new Rect(x+1+n*step,y+1,step-2,4),n<count?DockMint:DockEdge,1);
        }

        static readonly Color AimMana=new Color32(145,224,255,255);
    }
}
