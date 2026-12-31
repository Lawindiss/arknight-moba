#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // The four reinforcement tiers are defined in installCost (lan-core.cjs).
        static readonly (int price, int unlock, string name, string effect, string details)[] Reinforcements = {
            (50, 0, "海嗣", "神经损伤", "每路 4 名 · 冷却 45 秒"),
            (100, 0, "风情街", "混合推进", "每路 4 名 · 冷却 45 秒"),
            (200, 360, "泥岩巨像", "重装攻坚", "每路 2 名 · 冷却 45 秒"),
            (500, 600, "家族暗影灭迹人", "精英突击", "每路 3 名 · 冷却 90 秒")
        };
        static readonly string[] wavePrices=System.Array.ConvertAll(Reinforcements,v=>v.price.ToString());
        static readonly string FirstTierGoal=" / "+Reinforcements[0].price+" 费";
        readonly struct ReinforcementState
        {
            public readonly int pool,queued,cooldown,departure;
            public readonly bool paused;
            public readonly float time;
            public bool Ready=>!paused && queued==0 && cooldown==0;
            public bool CanBuy(int i)=>Ready && time>=Reinforcements[i].unlock && pool>=Reinforcements[i].price;

            public ReinforcementState(Snapshot view,bool blue)
            {
                var cost=view.cost;
                time=view.time;
                pool=(int)(blue?cost.A:cost.E);
                queued=(blue?cost.pending?.A:cost.pending?.E)?.tier??0;
                cooldown=Mathf.Max(0,Mathf.CeilToInt((blue?cost.readyA:cost.readyE)-time));
                departure=Mathf.CeilToInt(cost.nextWaveIn);
                paused=view.training176?.controls?.minions==false;
            }
        }

        NumberCaption feeAmount,feeProgress,waveSeconds,feeCooldown;

        bool WaveShortcut=>FreeKey53(InputCaster(),'L');
        Rect ReinforcementBounds(Rect mini,Rect dock)
        {
            if(localView?.cost==null || TouchInterface || largeMini || playingReplay!=null ||
               battlefield==null || !string.IsNullOrEmpty(localView.winner))return default;
            bool clocks=battlefield.HasPitClockRow;
            float y=mini.yMax+(clocks && mini.width>=98?21:4);
            if(ShowFrameHud)
            {
                Rect fps=FrameHudBounds(mini,dock,clocks);
                if(fps.x<mini.xMax)y=Mathf.Max(y,fps.yMax+4);
            }
            var r=new Rect(mini.x,y,Mathf.Clamp(mini.width,112,136),40);
            if(r.yMax>dock.y-3 && r.xMax>dock.x)return default;
            return r;
        }

        void ToggleWaves()
        {
            if(practiceUi27!=null)practiceUi27.advanced=false;
            tacticsScroll=Vector2.zero;
            SwitchPanel(BattlePanel.Tactics);
        }

        bool PressWaves(Rect bounds,Vector2 point,int button)
        {
            if(bounds.width<=0 || !bounds.Contains(point))return false;
            if(button==0)ToggleWaves();
            return true;
        }
        void DrawReinforcementButton(Rect r)
        {
            if(r.width<=0 || Event.current.type!=EventType.Repaint)return;
            var state=new ReinforcementState(localView,options.team=="A");
            bool ready=state.CanBuy(0);
            bool hover=!TouchInterface && r.Contains(Event.current.mousePosition);
            var accent=ready?BattleGold:DockMint;
            Glass(r,hover?BattleHover:ready?CoolSelection:DockInk,6);
            Glass(r,accent,6,1);
            float mid=r.center.y;
            var title=new Rect(r.x,r.y+1,r.width,mid-r.y);
            if(WaveShortcut)
            {
                title.width-=20;
                var key=new Rect(r.xMax-26,mid-8,17,17);
                Glass(key,accent,3);
                BattleLabel(key,"L",dockBadge,DockInk);
            }
            BattleLabel(title,"购买兵线",dockBadge,ready?BattleGold:Color.white);
            string status=state.paused?"兵线暂停":state.queued>0?
                (state.departure>0?waveSeconds.Get(state.departure,""," 秒后出兵"):"已排队"):
                state.cooldown>0?feeCooldown.Get(state.cooldown,"冷却 "," 秒"):
                ready?feeAmount.Get(state.pool,"全队 "," 费"):feeProgress.Get(state.pool,"",FirstTierGoal);
            BattleLabel(new Rect(r.x,mid-1,title.width,r.yMax-mid-1),status,dockBadge,accent);
            if(state.Ready)
            {
                var track=new Rect(r.x+6,r.yMax-2,r.width-12,2);
                DeployFill(track,DockLine);
                track.width*=Mathf.Clamp01((float)state.pool/Reinforcements[0].price);
                DeployFill(track,accent);
            }
        }

        string WaveNote(ReinforcementState state,int i)
        {
            if(state.paused)return "训练中兵线暂停";
            if(state.queued>0)return state.queued==Reinforcements[i].price?"已排队，随下波出发":"已有增援排队";
            if(state.cooldown>0)return feeCooldown.Get(state.cooldown,"冷却 "," 秒");
            if(state.time<Reinforcements[i].unlock)return Reinforcements[i].unlock==360?"6 分钟解锁":"10 分钟解锁";
            if(!state.CanBuy(i))return tacticNeed[i].Get(Reinforcements[i].price-state.pool,"还差 "," 点费用");
            return Reinforcements[i].details;
        }

        static readonly (string title,string action)[] TacticalTraining={
            ("撤销训练操作","undo"),("清除假人","clearDummies"),("刷新冷却","cooldowns"),
            ("返回泉水","fountain"),("重置伤害统计","resetStats"),("刷新野区","respawnJungle")
        };
        static readonly (string title,string form)[] TacticalForms={
            ("术师","caster"),("近卫","guard"),("医疗","medic")
        };
        GUIStyle tacticFigure,tacticText,tacticLabel;
        NumberCaption tacticBalance,tacticPoints;
        readonly NumberCaption[] tacticNeed=new NumberCaption[Reinforcements.Length];

        void DrawPrtsTactics(Unit me,float width,float height)
        {
            InitPrts();
            if(tacticFigure==null)
            {
                tacticFigure=TerminalText(23,Color.white,true);
                tacticText=TerminalText(12,Color.white,true);
                tacticLabel=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(PracticePanelVisible27 && me!=null && practiceUi27.advanced && height>=438 && width>=730)
            {
                DrawConsole109(width,height,me);
                return;
            }
#endif
            float w=Mathf.Min(width-32,750);
            float x=Mathf.Round((width-w)*.5f);
            bool blue=options.team=="A";
            var teamColor=blue?ScoreBlue:ScoreRed;
            var cost=localView.cost;
            var grant=blue?cost?.harvester171?.A:cost?.harvester171?.E;
            var lanes=activeMap?.lanes;
            int laneCount=grant!=null && grant.available && grant.affordable && lanes!=null?lanes.Length:0;
            var controls=options.training?localView.training176?.controls:null;
            float content=74+(cost==null?0:154)+(laneCount+2)/3*37+
                (options.training?110:0)+(controls!=null?37:0);
            float available=height-125; // Leave room for the battle notice below the scroll area.
            float y=42+Mathf.Max(0,Mathf.Floor((available-content)*.5f));
            DeployFill(new Rect(0,34,width,height-34),PrtsBlack);
            PrtsShade(new Rect(0,34,width,height-34),new Color32(50,59,64,130));
            GUI.Label(new Rect(x,y,54,39),"PRTS",prLogo);
            DeployFill(new Rect(x,y+31,43,2),PrtsCyan);
            GUI.Label(new Rect(x+54,y+2,108,22),"战术指令",tacticText);
            GUI.Label(new Rect(x+54,y+21,125,15),"COMBAT  /  TACTICS",prSub);
            DeployFill(new Rect(x+w-143,y+10,32,19),PrtsPale);
            GUI.Label(new Rect(x+w-143,y+10,32,19),"Esc",prLight);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(PracticePanelVisible27 && me!=null && height>=438 && width>=730 &&
                TacticButton(new Rect(x+w-310,y+3,148,32),"打开训练面板"))
            {
                practiceUi27.advanced=true;
                GUI.FocusControl(null);
            }
#endif
            if(TacticButton(new Rect(x+w-104,y+3,104,32),"返回战场",true))
                SwitchPanel(BattlePanel.None);
            if(me==null)return;

            var view=new Rect(x,y+48,w,Mathf.Min(content,available));
            if(content>available)w-=20;
            tacticsScroll.y=Mathf.Clamp(tacticsScroll.y,0,Mathf.Max(0,content-available));
            tacticsScroll=GUI.BeginScrollView(view,tacticsScroll,new Rect(0,0,w,content));
            DrawTacticalOperator(me,w,teamColor);
            y=74;
            if(cost!=null)
            {
                var waveState=new ReinforcementState(localView,blue);
                int balance=waveState.pool;
                DeployFill(new Rect(0,y,w,142),new Color32(33,38,43,255));
                DeployFill(new Rect(0,y,3,43),BattleGold);
                GUI.Label(new Rect(14,y,68,43),"队伍费用",tacticText);
                BattleLabel(new Rect(83,y,90,43),tacticBalance.Get(balance),tacticFigure,BattleGold);
                GUI.Label(new Rect(173,y,w-385,43),waveState.queued>0?
                    (waveState.departure>0?waveSeconds.Get(waveState.departure,""," 秒后出兵"):"增援已排队"):
                    "增援将在下一波兵线出发时部署",prThin);
                if(cost.aiEnabled159G!=null)
                {
                    bool enabled=TeamTacticalAi(cost.aiEnabled159G);
                    if(TacticSwitch(new Rect(w-203,y+7,192,29),"允许本队 AI 使用费用",enabled))
                        SetTeamTacticalAi(!enabled);
                }
                float pitch=(w-14)/4;
                for(int i=0;i<Reinforcements.Length;i++)
                {
                    var wave=Reinforcements[i];
                    var card=new Rect(10+i*pitch,y+46,pitch-6,86);
                    if(waveState.CanBuy(i) && GUI.Button(card,GUIContent.none,GUIStyle.none))
                        Order(new BattleOrder{type="cost",tier=wave.price});
                    if(Event.current.type!=EventType.Repaint)continue;
                    bool hover=card.Contains(Event.current.mousePosition);
                    bool enough=waveState.CanBuy(i);
                    DeployFill(card,hover?BattleHover:PrtsGrey);
                    if(hover)PrtsFrame(card,PrtsCyan);
                    BattleLabel(new Rect(card.x+10,card.y+2,65,32),wavePrices[i],tacticFigure,enough?BattleGold:PrtsPale);
                    BattleLabel(new Rect(card.xMax-64,card.y+8,58,20),wave.effect,prTab,ScoreMuted);
                    GUI.Label(new Rect(card.x+10,card.y+34,card.width-14,20),wave.name,tacticText);
                    BattleLabel(new Rect(card.x+10,card.y+55,card.width-14,19),
                        WaveNote(waveState,i),prName,enough?BattleGold:ScoreMuted);
                    DeployFill(new Rect(card.x,card.yMax-3,card.width,3),PrtsBlack);
                    DeployFill(new Rect(card.x,card.yMax-3,card.width*Mathf.Clamp01((float)balance/wave.price),3),BattleGold);
                }
                y+=149;
                for(int i=0;i<laneCount;i++)
                {
                    var lane=lanes[i].id;
                    if(TacticButton(TacticCell(w,y,i),"部署收割者 · "+lane))
                        Order(new BattleOrder{type="buyHarvester",grantId=grant.grantId,lane=lane});
                }
                y+=5+(laneCount+2)/3*37;
            }
            if(options.training)
            {
                GUI.Label(new Rect(0,y,w,25),"训练控制     /     TRAINING",prName);
                y+=30;
                if(controls!=null)
                {
                    bool ai=controls.ai,minions=controls.minions,jungle=controls.jungle;
                    if(TacticSwitch(TacticCell(w,y,0),"干员 AI",ai))ai=!ai;
                    if(TacticSwitch(TacticCell(w,y,1),"兵线",minions))minions=!minions;
                    if(TacticSwitch(TacticCell(w,y,2),"野区",jungle))jungle=!jungle;
                    if(ai!=controls.ai || minions!=controls.minions || jungle!=controls.jungle)
                        Order(new BattleOrder{type="training176",action="controls",ai=ai,minions=minions,jungle=jungle});
                    y+=37;
                }
                for(int i=0;i<TacticalTraining.Length;i++)
                    if(TacticButton(TacticCell(w,y,i),TacticalTraining[i].title))
                        Order(new BattleOrder{type="training176",action=TacticalTraining[i].action});
            }
            GUI.EndScrollView();
        }

        bool TeamTacticalAi(TeamSwitch state)=>options.team=="A"?state.A:state.E;
        void SetTeamTacticalAi(bool enabled)=>Order(new BattleOrder{type="costAi159G",enabled=enabled});
        static Rect TacticCell(float w,float y,int i)=>new Rect((i%3)*(w+6)/3,y+(i/3)*37,(w-12)/3,31);

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        static readonly string[] PassiveLabels123={"升级被动 0/5","升级被动 1/5","升级被动 2/5","升级被动 3/5","升级被动 4/5"};
#endif
        bool TacticButton(Rect r,string label,bool prime=false)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            bool hover=r.Contains(Event.current.mousePosition);
            DeployFill(r,prime?(hover?Color.white:PrtsCyan):hover?BattleHover:PrtsGrey);
            BattleLabel(r,label,tacticLabel,prime?Ink:Color.white);
            return hit;
        }

        bool TacticSwitch(Rect r,string text,bool enabled)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            DeployFill(r,r.Contains(Event.current.mousePosition)?BattleHover:PrtsGrey);
            GUI.Label(new Rect(r.x+10,r.y,r.width-58,r.height),text,prName);
            var status=new Rect(r.xMax-43,r.center.y-9,36,18);
            DeployFill(status,enabled?PrtsCyan:PrtsPale);
            GUI.Label(status,enabled?"开启":"关闭",prLight);
            return hit;
        }

        void DrawTacticalOperator(Unit me,float w,Color teamColor)
        {
            DeployFill(new Rect(0,0,w,62),new Color32(33,38,43,255));
            PrtsShade(new Rect(0,0,210,62),new Color(teamColor.r,teamColor.g,teamColor.b,.28f),true);
            DeployFill(new Rect(0,0,3,62),teamColor);
            if(Event.current.type==EventType.Repaint)
            {
                var icon=media.VisibleIcon(me.hero);
                if(icon!=null)GUI.DrawTexture(new Rect(10,6,50,50),icon,ScaleMode.ScaleAndCrop);
                GUI.Label(new Rect(71,8,112,24),ScoreOperatorName(me.hero),tacticText);
                GUI.Label(new Rect(71,32,112,18),tacticPoints.Get(me.points,"技能点   "),prName);
            }
            float right=w-10;
            if(me.points>0 && CanRank123(me,3))
            {
                string label="升级被动";
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if((LearnMask123(me)&16)!=0)label=PassiveLabels123[Mathf.Clamp(me.skill28.passive123,0,4)];
#endif
                if(TacticButton(new Rect(right-96,14,96,34),label,true))
                    Order(new BattleOrder{type="learn",i=3});
                right-=102;
            }
            bool extra=false;
            if(me.hero=="logos" && me.logos195?.canEvolve!=null)
                for(int i=0;i<me.logos195.canEvolve.Length && i<SkillKeys.Length;i++)
                    if(me.logos195.canEvolve[i])
                    {
                        extra=true;
                        if(TacticButton(new Rect(183+87*i,14,81,34),"进化 "+KeyWord(LayoutKeys(me.hero,MouseScheme)[i])))
                            Order(new BattleOrder{type="evolveLogos195",i=i});
                    }
            if(me.hero=="amiya")
            {
                extra=true;
                for(int i=0;i<TacticalForms.Length;i++)
                    if(TacticButton(new Rect(183+87*i,14,81,34),TacticalForms[i].title))
                        Order(new BattleOrder{type="amiyaShift1512",form=TacticalForms[i].form});
            }
            if(me.hero=="exusiai")
            {
                extra=true;
                if(TacticButton(new Rect(183,14,188,34),BeaconCaption53(me)))BeginBeacon53(me);
            }
            if(me.viviana196?.rCharge?.serial>0)
            {
                extra=true;
                if(TacticButton(new Rect(183,14,188,34),"释放蓄力 R"))
                {tactics=false;Aim("releaseR",2);}
            }
            if(!extra && me.points<=0)GUI.Label(new Rect(183,14,right-183,34),"当前没有可用的干员指令",prThin);
        }
    }
}
#endif
