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
        static readonly string FirstTierGoal=" / "+Reinforcements[0].price+" 费";
        static readonly string[] RankLabels=new string[17];

        // This is the presentation of SYSTEMS.canLearn. The simulation still
        // validates every order and awards ranks, including passive levels.
        static int NextRankLevel(Unit unit,int i)
        {
            if(unit==null || (uint)i>=4)return 0;
            int rank=Mathf.Max(0,i==3?unit.passiveLv:OperatorRank(unit,i));
            if(i==2)return rank>=3?0:6+rank*5;
            return rank>=5?0:1+rank*2;
        }

        static string RankHint(int required) => required==0?"已满":(RankLabels[required]??=required+"级");

        static readonly (string label, string command)[] TrainingActions = {
            ("刷新冷却", "cooldowns"), ("返回泉水", "fountain"), ("刷新野区", "respawnJungle"),
            ("清除假人", "clearDummies"), ("重置伤害统计", "resetStats"), ("撤销训练操作", "undo")
        };

        void DrawTactics(Unit me, float width, float height)
        {
            if (me == null) return;
            PrepareDock();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(PracticePanelVisible27 && practiceUi27.advanced && width>=730 && height>=438)
            { DrawConsole109(width,height,me);return; }
#endif
            float w = Mathf.Min(width-20, 940);
            var area = new Rect((width-w)/2, 44, w, height-54);
            float training = options.training ? 146 : 0;
            float top = Mathf.Max(250, area.height-training);
            var view = DeckScrollTrack(area, top+training, ref tacticsScroll, 8);
            bool scrolling=top+training>view.height+.1f;
            if(scrolling)
            {
                tacticsScroll=GUI.BeginScrollView(view,tacticsScroll,new Rect(0,0,view.width,top+training),
                    false,false,GUIStyle.none,GUIStyle.none);
                view.position=Vector2.zero;
            }
            float half = (view.width-10)/2;
            var operatorArea = new Rect(view.x,view.y,half,top);
            var teamArea = new Rect(view.x+half+10,view.y,half,top);
            Glass(operatorArea,BattleBand,5);
            Glass(teamArea,BattleBand,5);
            DrawTacticalOperator(me,operatorArea);
            DrawReinforcements(teamArea);
            if (options.training) DrawTrainingTools(new Rect(view.x,view.y+top+10,view.width,training-10));
            if(scrolling)GUI.EndScrollView();
        }

        void DrawTacticalOperator(Unit me, Rect panel)
        {
            var hero = ActiveOperator(me);
            bool compact = panel.height < 302;
            float banner = Mathf.Clamp(panel.height-(compact?161:224),72,166);
            OperatorBanner(new Rect(panel.x, panel.y, panel.width, banner),hero,TeamName(options.team)+"   /   Lv."+me.level);
            float x=panel.x+12, y=panel.y+banner+5, w=panel.width-24;
            BattleLabel(new Rect(x,y,w,25),"技能升级",battleText,BattleWhite);
            BattleLabel(new Rect(x+w-103,y,103,25),"可用技能点  "+me.points,battleKey,me.points>0?BattleGold:BattleDim);
            string keys=OperatorKeys(me.hero);
            int columns=compact?4:2;
            float step=(w+6)/columns, row=compact?47:54;
            for(int i=0;i<4;i++)
            {
                var r=new Rect(x+(i%columns)*step,y+29+i/columns*row,step-6,row-6);
                int required=NextRankLevel(me,i);
                bool unlocked=required>0 && me.level>=required;
                bool learn=unlocked && me.points>0;
                if(GUI.Button(r,GUIContent.none,GUIStyle.none) && learn)
                    Order(new BattleOrder{type="learn",i=i});
                if(Event.current.type!=EventType.Repaint)continue;
                bool hover=learn && !TouchInterface && r.Contains(Event.current.mousePosition);
                Glass(r,hover?BattleHover:learn?CoolSelection:DockInk,4);
                Glass(r,learn?DockMint:DockLine,4,1);
                int rank=i==3?me.passiveLv:OperatorRank(me,i);
                var icon=i==3?null:OperatorSkillIcon(hero,i);
                float size=compact?25:32;
                if(icon!=null)GUI.DrawTexture(new Rect(r.x+5,r.center.y-size/2,size,size),icon,ScaleMode.ScaleToFit);
                string key=i==3?"被动":TouchInterface?(compact?"技能":"技能 ")+(i+1):keys[i]=='空'?"空格":keys[i].ToString();
                string action=learn?(compact?"+":"+  ")+key:unlocked?key:RankHint(required);
                int max=i==2?3:5;
                if(compact)
                {
                    var info=new Rect(icon==null?r.x+2:r.x+32,r.y+3,icon==null?r.width-4:r.width-34,22);
                    BattleLabel(info,action,dockValue,learn?DockMint:BattleDim);
                    for(int n=0;n<max;n++)
                        Glass(new Rect(info.center.x-max*3.5f+1+n*7,r.yMax-12,5,4),n<rank?BattleGold:Line,1);
                }
                else
                {
                    string name=i==3?"被动强化":hero?.skills?.Length>i?ProfileSkillName(hero.skills[i],i):key;
                    float start=r.x+(icon==null?9:43);
                    BattleLabel(new Rect(start,r.y+3,r.xMax-start-8,21),name,dockName,unlocked?BattleWhite:BattleDim);
                    for(int n=0;n<max;n++)
                        Glass(new Rect(start+n*10,r.yMax-16,8,4),n<rank?BattleGold:Line,1);
                    var info=new Rect(r.xMax-63,r.yMax-25,61,21);
                    BattleLabel(info,action,dockBadge,learn?DockMint:BattleDim);
                }
            }
            float foot=y+29+4/columns*row;
            var extra=new Rect(x,foot,w,panel.yMax-foot-6);
            if(!DrawOperatorTactics(me,extra))
            {
                var status=OperatorStatus(me);
                if(extra.height>=82)
                {
                    var line=new Rect(extra.x,extra.y+5,extra.width,32);
                    Glass(line,DockInk,3);
                    BattleLabel(new Rect(line.x+10,line.y,line.width-96,line.height),
                        "击杀 / 阵亡 / 助攻     "+me.kills+" / "+me.deaths+" / "+me.assists,dockName,BattleWhite);
                    BattleLabel(new Rect(line.xMax-83,line.y,82,line.height),"补刀   "+me.cs,dockBadge,BattleGold);
                    extra.yMin=line.yMax+3;
                }
                BattleLabel(extra,status??(me.points>0?"选择高亮技能或被动进行升级。":"升级干员后可获得技能点。"),
                    battleSmall,status==null?BattleDim:BattleGold);
            }
        }

        // Both the shortcut and the cards use the confirmed team snapshot.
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
        Rect DesktopReinforcements(Rect mini)=>localView?.cost==null?default:
            new Rect(mini.x,mini.yMax+21,Mathf.Clamp(mini.width,112,136),40);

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
            if(!TouchInterface)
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

        void DrawReinforcements(Rect panel)
        {
            var cost=localView.cost;
            if(cost==null)
            {
                BattleLabel(panel,"本局未开启兵线购买",battleCenter,BattleDim);
                return;
            }
            bool blue=options.team=="A";
            var state=new ReinforcementState(localView,blue);
            float x=panel.x+12,y=panel.y+8,w=panel.width-24;
            bool compact=panel.height<302;
            float row=Mathf.Clamp((panel.height-(compact?144:162))*.5f,52,88);
            float banner=compact?25:36;
            Glass(new Rect(x,y+6,3,16),BattleGold,1);
            BattleLabel(new Rect(x+9,y,95,28),"购买兵线",battleText,BattleWhite);
            BattleLabel(new Rect(x+w-178,y,92,28),"全队共享费用",dockBadge,BattleDim);
            var funds=new Rect(x+w-82,y,82,28);
            Glass(funds,DockInk,4);
            BattleLabel(funds,state.pool+" 费",battleCenter,BattleGold);
            y+=compact?32:38;
            var info=new Rect(x,y,w,banner);
            Glass(info,DockInk,4);
            if(Event.current.type==EventType.Repaint)
            {
                string hint;
                if(state.paused)hint="兵线已暂停，请在训练工具中开启兵线";
                else if(state.queued>0)
                {
                    string name="";
                    foreach(var tier in Reinforcements)if(tier.price==state.queued)name=tier.name;
                    hint=name+"兵线已排队 · "+(state.departure>0?state.departure+" 秒后全线出发":"随下一波全线出发");
                }
                else if(state.cooldown>0)hint="全队购买冷却中 · "+state.cooldown+" 秒后可再次购买";
                else if(state.CanBuy(0))hint="点击下方兵线购买，随下一波支援所有路线";
                else hint="还差 "+(Reinforcements[0].price-state.pool)+" 费可购买 · 随下一波支援所有路线";
                BattleLabel(info,hint,dockBadge,state.queued>0 || state.CanBuy(0)?DockMint:BattleWhite);
            }
            y+=banner+6;
            float step=(w+6)/2;
            for(int i=0;i<Reinforcements.Length;i++)
            {
                var tier=Reinforcements[i];
                var r=new Rect(x+i%2*step,y+i/2*row,step-6,row-6);
                bool available=state.CanBuy(i);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none) && available)
                    Order(new BattleOrder{type="cost",tier=tier.price});
                if(Event.current.type!=EventType.Repaint)continue;
                bool hover=available && !TouchInterface && r.Contains(Event.current.mousePosition);
                bool selected=state.queued==tier.price;
                Glass(r,hover?BattleHover:available || selected?CoolSelection:DockInk,4);
                Glass(r,available?BattleGold:selected?DockMint:DockLine,4,1);
                bool details=r.height>=70;
                var name=new Rect(r.x+8,r.y+1,r.width-64,details?25:r.height*.5f);
                var price=new Rect(r.xMax-56,name.y,53,name.height);
                BattleLabel(name,tier.name,dockName,BattleWhite);
                BattleLabel(price,tier.price+" 费",dockBadge,BattleGold);
                if(details)BattleLabel(new Rect(name.x,name.yMax-1,r.width-16,18),tier.details,battleSmall,BattleDim);
                string action=selected?"已排队":state.time<tier.unlock?tier.unlock/60+" 分钟解锁":
                    state.paused?"已暂停":state.queued>0?"等待出兵":state.cooldown>0?"冷却中":
                    available?"购买":"差 "+(tier.price-state.pool)+" 费";
                float h=Mathf.Min(28,details?r.height-49:r.height*.5f-3),width=available?58:76;
                var button=new Rect(r.xMax-width-6,r.yMax-h-4,width,h);
                Glass(button,available?(hover?Ivory:BattleGold):DockTile,3);
                BattleLabel(button,action,dockBadge,available?DockInk:selected?DockMint:BattleDim);
                BattleLabel(new Rect(name.x,button.y,button.x-name.x,h),tier.effect,battleSmall,BattleDim);
            }
            y+=2*row;
            if(cost.aiEnabled159G!=null)
            {
                bool current=blue?cost.aiEnabled159G.A:cost.aiEnabled159G.E;
                if(TacticalToggle(new Rect(x,y,w,31),"允许本队 AI 使用共享费用",current))
                    Order(new BattleOrder{type="costAi159G",enabled=!current});
                y+=34;
            }
            var grant=blue?cost.harvester171?.A:cost.harvester171?.E;
            if(grant?.available==true && grant.affordable && activeMap?.lanes!=null)
            {
                float laneWidth=(w+5)/Mathf.Max(1,activeMap.lanes.Length);
                for(int i=0;i<activeMap.lanes.Length;i++)
                {
                    var lane=activeMap.lanes[i];
                    var r=new Rect(x+i*laneWidth,y,laneWidth-5,31);
                    var name=DraftLane(lane.id);
                    if(BattleButton(r,"收割者 · "+(name==""?lane.id:name)))
                        Order(new BattleOrder{type="buyHarvester",grantId=grant.grantId,lane=lane.id});
                }
                y+=34;
            }
            if(panel.yMax-y>=44)
            {
                DeployFill(new Rect(x,y+3,w,1),Line);
                BattleLabel(new Rect(x,y+6,w,panel.yMax-y-10),"费用随时间恢复，击杀敌人、摧毁防御塔也能获得。",battleSmall,BattleDim);
            }
        }

        bool TacticalToggle(Rect r,string label,bool on)
        {
            bool pressed=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return pressed;
            BattleLabel(new Rect(r.x,r.y,r.width-40,r.height),label,dockName,Color.white);
            var track=new Rect(r.xMax-34,r.center.y-8,32,16);
            Glass(track,on?DockMint:Line,8);
            Glass(new Rect(track.x+(on?18:2),track.y+2,12,12),on?Ink:Body,6);
            return pressed;
        }

        void DrawTrainingTools(Rect panel)
        {
            Glass(panel,BattleBand,5);
            float x=panel.x+12, y=panel.y+4, w=panel.width-24;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(PracticePanelVisible27 && w>=650)
            {
                if(BattleButton(new Rect(x,y,w*.21f,30),"训练面板",true))practiceUi27.advanced=true;
            }
            else
#endif
            BattleLabel(new Rect(x,y,w*.25f,32),"训练工具",battleText,BattleWhite);
            var state=localView.training176?.controls;
            if(state!=null)
            {
                float tab=Mathf.Min(w*.235f,128);
                Rect Toggle(int i)=>new Rect(x+w-tab*(3-i),y,tab-11,32);
                bool ai=TacticalToggle(Toggle(0),"干员 AI",state.ai)?!state.ai:state.ai;
                bool minions=TacticalToggle(Toggle(1),"兵线",state.minions)?!state.minions:state.minions;
                bool jungle=TacticalToggle(Toggle(2),"野区",state.jungle)?!state.jungle:state.jungle;
                if(ai!=state.ai || minions!=state.minions || jungle!=state.jungle)
                    Order(new BattleOrder{type="training176",action="controls",ai=ai,minions=minions,jungle=jungle});
            }
            float step=(w+6)/3;
            for(int i=0;i<TrainingActions.Length;i++)
            {
                var item=TrainingActions[i];
                var r=new Rect(x+i%3*step,y+37+i/3*44,step-6,38);
                if(BattleButton(r,item.label))Order(new BattleOrder{type="training176",action=item.command});
            }
        }
    }
}
