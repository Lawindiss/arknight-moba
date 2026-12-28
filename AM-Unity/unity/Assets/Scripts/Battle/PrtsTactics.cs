#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Presentation labels from installCost in the frozen 2.5.4 rules.
        // Affordability is informational. The existing order path checks cooldown,
        // unlock time, pending waves, unit cap and team balance.
        static readonly (int cost,string price,string name,string tag)[] TacticalWaves={
            (50,"50","海嗣兵线","神经损伤"),
            (100,"100","风情街兵线","混合推进"),
            (200,"200","泥岩巨像兵线","重装攻坚"),
            (500,"500","家族暗影灭迹人兵线","精英突击")
        };
        static readonly (string title,string action)[] TacticalTraining={
            ("撤销训练操作","undo"),("清除假人","clearDummies"),("刷新冷却","cooldowns"),
            ("返回泉水","fountain"),("重置伤害统计","resetStats"),("刷新野区","respawnJungle")
        };
        static readonly (string title,string form)[] TacticalForms={
            ("术师","caster"),("近卫","guard"),("医疗","medic")
        };
        GUIStyle tacticFigure,tacticText,tacticLabel;
        NumberCaption tacticBalance,tacticPoints;
        readonly NumberCaption[] tacticNeed=new NumberCaption[TacticalWaves.Length];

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
                int balance=(int)(blue?cost.A:cost.E);
                DeployFill(new Rect(0,y,w,142),new Color32(33,38,43,255));
                DeployFill(new Rect(0,y,3,43),BattleGold);
                GUI.Label(new Rect(14,y,68,43),"队伍费用",tacticText);
                BattleLabel(new Rect(83,y,90,43),tacticBalance.Get(balance),tacticFigure,BattleGold);
                GUI.Label(new Rect(173,y,w-385,43),"增援将在下一波兵线出发时部署",prThin);
                if(cost.aiEnabled159G!=null)
                {
                    bool enabled=TeamTacticalAi(cost.aiEnabled159G);
                    if(TacticSwitch(new Rect(w-203,y+7,192,29),"允许本队 AI 使用费用",enabled))
                        SetTeamTacticalAi(!enabled);
                }
                float pitch=(w-14)/4;
                for(int i=0;i<TacticalWaves.Length;i++)
                {
                    var wave=TacticalWaves[i];
                    var card=new Rect(10+i*pitch,y+46,pitch-6,86);
                    if(GUI.Button(card,GUIContent.none,GUIStyle.none))
                        Order(new BattleOrder{type="cost",tier=wave.cost});
                    if(Event.current.type!=EventType.Repaint)continue;
                    bool hover=card.Contains(Event.current.mousePosition);
                    bool enough=balance>=wave.cost;
                    DeployFill(card,hover?BattleHover:PrtsGrey);
                    if(hover)PrtsFrame(card,PrtsCyan);
                    BattleLabel(new Rect(card.x+10,card.y+2,65,32),wave.price,tacticFigure,enough?BattleGold:PrtsPale);
                    BattleLabel(new Rect(card.xMax-64,card.y+8,58,20),wave.tag,prTab,ScoreMuted);
                    GUI.Label(new Rect(card.x+10,card.y+34,card.width-14,20),wave.name,tacticText);
                    BattleLabel(new Rect(card.x+10,card.y+55,card.width-14,19),
                        enough?"费用充足":tacticNeed[i].Get(wave.cost-balance,"还差 "," 点费用"),prName,enough?BattleGold:ScoreMuted);
                    DeployFill(new Rect(card.x,card.yMax-3,card.width,3),PrtsBlack);
                    DeployFill(new Rect(card.x,card.yMax-3,card.width*Mathf.Clamp01((float)balance/wave.cost),3),BattleGold);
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
