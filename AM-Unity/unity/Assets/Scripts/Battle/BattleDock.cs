using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // World coordinates always use the full camera. Occlusion is a separate hit test.
        const float DockWidth=684,DockHeight=56;
        bool WindowsDock => PcSettingsSupported && !TouchInterface;
        // The camera reservation and WorldInput both use this inset. Keep the 1440p inset.
        float DockGap => WindowsDock ? Mathf.Clamp(Mathf.Ceil(15f/InterfaceScale),6,10) : 6;
        bool dockMenu;
        struct ExitPrompt60
        {
            bool pending,fromDock;
            double opened;
            public bool Active(bool dock,double now) =>
                pending && fromDock==dock && now>=opened && now-opened<3;
            public string Caption(bool dock,double now)
            {
                if(!Active(dock,now))return "退出";
                double elapsed=now-opened;
                if(!dock)return elapsed<1?"确认 3":elapsed<2?"确认 2":"确认 1";
                return elapsed<1?"确认退出 3":elapsed<2?"确认退出 2":"确认退出 1";
            }
            public bool Press(bool dock,double now)
            {
                if(!Active(dock,now))
                {
                    pending=true;fromDock=dock;opened=now;
                    return false;
                }
                // Ignore a second click in the same physical double-click.
                if(now-opened<.32)return false;
                this=default;
                return true;
            }
        }
        ExitPrompt60 exitPrompt60;

        // Only protect a live PC battle. Finished games, replays, touch and
        // the draft keep the original single press and routing.
        bool BattleExit60(Rect bounds,bool dock)
        {
            bool guard=WindowsDock && localView!=null && playingReplay==null &&
                string.IsNullOrEmpty(localView.winner);
            var e=Event.current;
            if(!guard || e.rawType==EventType.MouseDown && !bounds.Contains(e.mousePosition))
                exitPrompt60=default;
            double now=Time.realtimeSinceStartupAsDouble;
            string label=exitPrompt60.Caption(dock,now);
            bool pressed=dock?DockAction(bounds,label):BattleButton(bounds,label,exitPrompt60.Active(dock,now));
            if(!pressed || guard && !exitPrompt60.Press(dock,now))return false;
            ExitBattle();
            return true;
        }
        readonly GUIContent dockTip=new GUIContent();
        NumberCaption dockGold;
        struct MeterCaption
        {
            int value,limit;
            string text;
            public string Read(float current,float max)
            {
                int now=Mathf.CeilToInt(current),top=Mathf.CeilToInt(max);
                if(text==null || now!=value || top!=limit)
                {
                    value=now;limit=top;
                    text=top>0?now+" / "+top:"";
                }
                return text;
            }
        }
        MeterCaption dockHealth,dockMana;

        Rect BattleDock(Rect area)
        {
            area=MobileSafe(area);
            if(TouchInterface)return MobileBattleLayout.BattleAnchor(area);
            float height=DockHeight+(dockMenu?(options.training?68:34):0);
            float width=DockWidth;
            return new Rect(Mathf.Floor(area.center.x-width/2),area.yMax-height-DockGap,width,height);
        }

        bool WorldInput(Rect area,Vector2 point)
        {
            if(localView?.hexMode==true && (hexPanel || HexTop(area).Contains(point)))return false;
            var dock=BattleDock(area);
            var mini=BattleMini(area);
            #if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(ReinforcementBounds(mini,dock).Contains(point))return false;
#endif
            if(!area.Contains(point)||dock.Contains(point) || MobileBattleLayout.ZoomButton(mini).Contains(point) || EmoteHit(mini,point))return false;
            if(point.y<dock.y && point.x>=dock.x && point.x<=dock.xMax && localView?.units!=null)
            {
                string self=LocalId;
                foreach(var unit in localView.units)
                    if(unit.id==self)return !BuffBounds(dock,unit,AmmoHidden).Contains(point) && (AmmoHidden || !AmmoBounds(dock,unit).Contains(point));
            }
            return true;
        }

        static readonly Color DockEdge=new Color32(204,238,249,108);
        static readonly Color DockTint=new Color32(19,22,25,244);
        static readonly Color DockLine=new Color32(210,240,255,54);
        static readonly Color DockInk=new Color32(7,18,26,230);
        static readonly Color DockTile=new Color32(208,239,255,23);
        static readonly Color DockOver=new Color32(182,238,255,65);
        static readonly Color DockMint=new Color32(36,198,244,255);
        GUIStyle dockValue,dockName,dockTime,dockHint,dockBadge;
        string iconOwner;
        readonly string[] dockIcons=new string[4];
        readonly (string source,string split)[] dockNames=new (string,string)[6];

        void PrepareDock()
        {
            if(dockName!=null)return;
            InitPrts();
            dockName=TerminalText(12,Color.white,true);
            dockValue=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
            dockBadge=TerminalText(12,Color.white,true,TextAnchor.MiddleCenter);
            dockTime=TerminalText(14,Color.white,true,TextAnchor.MiddleCenter);
            dockHint=TerminalText(11,Color.white,false,TextAnchor.MiddleCenter);
        }

        static void Glass(Rect r,Color color,float radius=4,float border=0)
        {
            if(Event.current.type==EventType.Repaint)
                GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,border,radius);
        }

        Texture2D OperatorSkillIcon(ContentEntry hero,int index)
        {
            if(index<0 || index>=FourthSkill.Count(hero?.id))return null;
            if(hero?.id=="patriot")return NorthAssets.Skill(index,InputCaster()?.PatriotState?.destroy==true);
            if(string.IsNullOrEmpty(hero?.id))return null;
            if(iconOwner!=hero.id)
            {
                iconOwner=hero.id;
                for(int i=0;i<FourthSkill.Count(iconOwner);i++)dockIcons[i]="SkillIcons/"+iconOwner+"_"+i;
            }
            return media.VisibleTexture(dockIcons[index]);
        }

        void DrawTouchSkill(Rect rect,ContentEntry hero,int i)
        {
            if(Event.current.type!=EventType.Repaint)return;
            TouchDisc(rect,DockMint);
            var icon=OperatorSkillIcon(hero,i);
            if(icon!=null)GUI.DrawTexture(MobileBattleLayout.Centered(rect.center,rect.width-8),icon,
                ScaleMode.ScaleAndCrop,true,0,Color.white,0,100);
            else BattleLabel(rect,hero?.id=="talulah" || i==FourthSkill.Slot?DisplaySkillName(hero,i):KeyWord(LayoutKeys(hero?.id,MouseScheme)[i]),battleCenter,Color.white);
            float cd=CastCooldown(InputCaster(),"skill",i);
            if(cd>0)
            {
                Glass(rect,new Color32(0,10,20,176),100);
                BattleLabel(rect,Mathf.CeilToInt(cd).ToString(),battleCenter,Color.white);
            }
            var caster=InputCaster();
            ChargeBadge2513(rect,caster,i);
            if(i==2 && CrownFogRecast21B(caster))ReturnLabel(rect,"再施");
            if(i==1 && FourthSkill.ShieldSlash(caster))ReturnLabel(rect,"反击");
            if(caster?.hero=="talulah" && i!=FourthSkill.Slot && (caster.skillLv==null || i>=caster.skillLv.Length || caster.skillLv[i]==0))
                Glass(rect,new Color32(7,13,20,168),100);
            if(i==FourthSkill.Slot && FourthSkill.Recast(caster))ReturnLabel(rect,"收招");
            if(caster?.skillLv!=null && i<caster.skillLv.Length)DrawBloodBadge(rect,caster,i,caster.skillLv[i],cd);
            if(hero?.id=="ulpian" && ReturnCaster(i)!=null)ReturnLabel(rect);
            if(hero?.id=="texas2" && i==1 && localView?.units!=null)
                foreach(var u in localView.units)
                    if(u?.id==LocalId && TexasRecast(u,localView,options.team)){ReturnLabel(rect,"再施");break;}
        }

        static bool CrownFogRecast21B(Unit caster) =>
#if UNITY_STANDALONE_WIN
            caster?.hero=="crownslayer" && caster.alive && caster.op250?.smoke?.r>0;
#else
            false;
#endif

        static bool TexasRecast(Unit caster,Snapshot view,string team) =>
            caster?.hero=="texas2" && caster.alive && caster.team==team && view!=null &&
            string.IsNullOrEmpty(view.winner) && caster.texas193?.eRecastAvailable==true &&
            caster.texas193.eRecastUntil>view.time;

        void ReturnLabel(Rect rect,string label="二段")
        {
            var strip=new Rect(rect.center.x-15,rect.center.y-7,30,14);
            Glass(strip,DockInk,3);
            BattleLabel(strip,label,dockBadge,DockMint);
        }

        bool DockAction(Rect r,string label)
        {
            bool pressed=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(pressed)UiSound(UiCue.Battle);
            if(Event.current.type!=EventType.Repaint)return pressed;
            bool hover=r.Contains(Event.current.mousePosition);
            Glass(r,hover?DockOver:DockTile);
            if(hover)Glass(r,DockEdge,4,1);
            BattleLabel(r,label,dockBadge,hover?DockMint:Color.white);
            return pressed;
        }

        void DrawDockMeter(Rect bar,float value,float max,Color color,ref MeterCaption text,float shield=0)
        {
            Glass(bar,DockInk,2);
            if(max>0 && value>0)
            {
                Battlefield.HealthSegments(value,max,shield,1.5f/bar.width,out float fraction,out float barrier);
                var fill=new Rect(bar.x,bar.y,bar.width*fraction,bar.height);
                if(barrier>0)Glass(new Rect(fill.xMax,bar.y,bar.width*barrier,bar.height),Color.white,0);
                Glass(fill,color,2);
                Glass(new Rect(fill.x,fill.y,fill.width,1),Color.Lerp(color,Color.white,.26f),1);
            }
            var number=text.Read(value,max);
            var label=new Rect(bar.x,bar.y-2,bar.width,bar.height+4);
            if(shield>0)
            {
                BattleLabel(new Rect(label.x-1,label.y,label.width,label.height),number,dockValue,DockInk);
                BattleLabel(new Rect(label.x+1,label.y,label.width,label.height),number,dockValue,DockInk);
                BattleLabel(new Rect(label.x,label.y-1,label.width,label.height),number,dockValue,DockInk);
            }
            BattleLabel(new Rect(label.x,label.y+1,label.width,label.height),number,dockValue,DockInk);
            BattleLabel(label,number,dockValue,Color.white);
        }

        void DrawDockStatus(float x,float y,Unit me,ContentEntry hero)
        {
            if(Event.current.type!=EventType.Repaint)return;
            UpdateBattleCaptions(me,hero);
            var icon=media.VisibleIcon(hero?.id);
            var frame=new Rect(x+7,y+7,42,42);
            Glass(frame,options.team=="A"?DockMint:BattleRed,4);
            if(icon!=null)GUI.DrawTexture(new Rect(frame.x+1,frame.y+1,40,40),icon,ScaleMode.ScaleAndCrop);
            float tx=x+55;
            BattleLabel(new Rect(tx,y+3,104,17),levelText,headerName?.Length>=6?dockValue:dockName,Color.white);
            if(me==null)return;
            DrawDockMeter(new Rect(tx,y+20,102,me.ResourceLimit>0?15:29),me.hp,me.maxHp,new Color32(104,157,138,255),ref dockHealth,me.TotalShield);
            if(me.ResourceLimit>0)DrawDockMeter(new Rect(tx,y+37,102,13),me.ResourceValue,me.ResourceLimit,me.ResourceTint(new Color32(66,131,167,255)),ref dockMana);
        }

        // An absent mask means a legacy snapshot. Keep its original input path.
        int LearnMask123(Unit me)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(WindowsDock && playingReplay==null && localMatch!=null && room==null && nativeRoom==null)
                return me?.skill28?.learn123??0;
#endif
            return 0;
        }
        bool CanRank123(Unit me,int slot)
        {
            int mask=LearnMask123(me);
            return (mask&16)==0 || (uint)slot<4 && (mask&(1<<slot))!=0;
        }
        string RankHint123(Unit me)
        {
            if(me==null || me.points<=0 || (LearnMask123(me)&15)!=8)return null;
            bool hotkey=FreeKey53(me,'K');
            if(me.level>=11 && me.level<16 && me.skillLv?.Length>=3 && me.skillLv[2]==2)
                return hotkey?"按 K 打开战术，升级被动    ·    R 第三级需 16 级":"菜单 → 战术 → 升级被动    ·    R 第三级需 16 级";
            return hotkey?"按 K 打开战术，升级被动":"菜单 → 战术 → 升级被动";
        }
        string DrawDockSkill(Rect tile,int index,Unit me,ContentEntry hero,bool learn)
        {
            // Keep the two summoner captions at indices 3 and 4. The fourth operator skill owns 5.
            bool extra=index==5;
            bool support=index==3 || index==4;
            int i=extra?FourthSkill.Slot:support?index-3:index;
            learn=learn && !extra && !support && CanRank123(me,i);
            string action=support?"summon":"skill";
            float size=support?28:Mathf.Min(33,tile.width-7);
            var iconRect=new Rect(Mathf.Round(tile.center.x-size/2),Mathf.Round(tile.y+3+(support?3:0)),size,size);
            var plus=new Rect(iconRect.xMax-11,iconRect.y-3,14,14);
            if(!support && learn && GUI.Button(plus,GUIContent.none,GUIStyle.none))
                SkillKeyDown(i,true);
            bool upgrade=!support && learn && plus.Contains(Event.current.mousePosition);
            if(!support && i<2 && !upgrade && me?.hero=="kaltsit")CompanionTile26(tile,i);
            if(GUI.Button(tile,GUIContent.none,GUIStyle.none) && !upgrade &&
                (support || !TryUlpianReturn(i)))
            {
                if(Application.isMobilePlatform && !support)Aim(action,i);
                else BattleHotkey(action,i);
            }
            if(Event.current.type!=EventType.Repaint)return null;
            string name;
            Texture2D icon;
            if(support)
            {
                string id=options.summons[i];
                int n=Array.IndexOf(summonerIds,id);
                name=n<0?id:SupportNames[n];
                icon=n<0?null:supportIcons[n]??(supportIcons[n]=media.VisibleTexture("FrontEnd/"+id));
            }
            else
            {
                name=i==2 && SunCharge2513.Ready(me)?"骑枪突进":DisplaySkillName(hero,i);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(i==2 && me?.spring125!=null && me.hero=="eyja")
                {
                    var state=me.spring125;
                    int t=Mathf.CeilToInt(Mathf.Max(0,state.end-(localView?.time??0)));
                    name=state.phase==1?"冲刺中":state.phase==2?"骑乘 "+t+"s":state.phase==3?"火山 "+t+"s":"火山";
                }
#endif
                icon=OperatorSkillIcon(hero,i);
            }
            int rank=extra?FourthSkill.Rank(me):me?.skillLv!=null && !support && i<me.skillLv.Length?me.skillLv[i]:0;
            bool active=aiming==action && slot==i,hover=tile.Contains(Event.current.mousePosition);
            bool recast=!support && ((i==2 && me?.PatriotState?.channel=="throw") || (i==1 && TexasRecast(me,localView,options.team)) || (i==2 && CrownFogRecast21B(me)));
            bool lance=!support && i==2 && SunCharge2513.Ready(me);
            if(lance)recast=true;
            float cd=CastCooldown(me,action,i);
            var description=SkillText(index,LayoutKeys(hero?.id,MouseScheme)[support?4+i:i],name,cd);
            if(!support && me?.PatriotState!=null)description=NorthTip(i,me);
            ref var caption=ref skillCaptions[index];
            // Keep both names of dual-mode skills inside their tile. Input stays on the original tile and plus.
            bool stacked=WindowsDock && name.Length>8 && name.Contains(" / ");
            if(stacked)
            {
                size-=2;
                iconRect=new Rect(iconRect.x+1,tile.y+1,size,size);
            }
            var border=new Rect(iconRect.x-2,iconRect.y-2,size+4,size+4);
            DeployFill(border,active?BattleGold:hover?DockMint:DockEdge);
            Glass(iconRect,DockInk,3);
            if(icon!=null)GUI.DrawTexture(iconRect,icon,ScaleMode.ScaleToFit);
            if(cd>0)
            {
                Glass(iconRect,new Color32(0,10,20,170),2);
                BattleLabel(iconRect,caption.countdown,dockTime,Color.white);
            }
            else if(!support && rank==0)Glass(iconRect,hero?.id=="talulah"?new Color32(7,13,20,168):new Color32(7,21,32,56),2);
            if(icon==null && cd<=0)BattleLabel(iconRect,caption.shortcut,dockTime,Color.white);
            if(!support && i==2 && UlpianRecast.Ready(me,options.team))ReturnLabel(iconRect);
#if UNITY_STANDALONE_WIN
            if(!support && !TouchInterface && cd<=0 && me?.skill28?.Again(i)==true)recast=true;
#endif
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!support && i==2 && me?.spring125?.phase==2)ReturnLabel(iconRect,"骑乘");
            else
#endif
            if(recast && !lance)ReturnLabel(iconRect,"再施");
            if(!support)ChargeBadge2513(iconRect,me,i);
            if(!support && i==1 && FourthSkill.ShieldSlash(me))ReturnLabel(iconRect,"反击");
            if(extra && FourthSkill.Recast(me))ReturnLabel(iconRect,"收招");
            if(!support)DrawBloodBadge(iconRect,me,i,rank,cd);
            bool bothKeys=!support && i==2 && NorthAlias(me);
            var key=new Rect(iconRect.x-1,iconRect.y-1,bothKeys?20:caption.key==' '?20:11,11);
            if(!TouchInterface)
            {
                DeployFill(key,active?BattleGold:rank>0||support?PrtsCyan:Color.white);
                BattleLabel(key,bothKeys?"R/E":caption.shortcut,prTag,Ink);
            }
            if(!support && learn)
            {
                DeployFill(plus,upgrade?Color.white:DockMint);
                BattleLabel(plus,"+",dockTime,DockInk);
            }
            prTiny.fontSize=name.Length>4?Mathf.Clamp(Mathf.FloorToInt((tile.width-1)/name.Length),6,8):8;
            if(stacked)
            {
                ref var pair=ref dockNames[index];
                if(pair.source!=name)pair=(name,name.Replace(" / ","\n"));
                name=pair.split;
            }
            else if(WindowsDock && name.Length>4 && prTiny.fontSize>6)
            {
                // Font rounding depends on the actual window scale, not just character count.
                dockTip.text=name;
                if(prTiny.CalcSize(dockTip).x>tile.width)prTiny.fontSize--;
            }
            var labelBox=new Rect(tile.x,tile.yMax-(stacked?20:16),tile.width,stacked?15:13);
            BattleLabel(labelBox,name,prTiny,Color.white);
            prTiny.fontSize=8;
            if(!support)
            {
                int bars=i==2?3:5;
                float pitch=(tile.width-5)/bars;
                float barY=tile.yMax-(WindowsDock?3:2);
                for(int p=0;p<bars;p++)
                    DeployFill(new Rect(tile.x+3+p*pitch,barY,pitch-1,2),p<rank?PrtsCyan:DockEdge);
            }
            if(hover && !support && SunCharge2513.Blocked(me,i))return ChargeHint2513(me);
            if(hover && lance)return ChargeHint2513(me)+"    遇墙或首名敌方干员停止";
#if UNITY_STANDALONE_WIN
            if(hover && !support && !TouchInterface && me?.skill28!=null)
            {
                if(rank==0)return description+"    未学习"+(learn?"    Ctrl + "+caption.shortcut+" 升级":"");
                bool counter=i==1 && FourthSkill.ShieldSlash(me);
                bool free=recast || counter || (i==2 && UlpianRecast.Ready(me,options.team));
                description=skillDetails28[i].Describe(description,me.skill28,i,rank,me.UsesBlood,free);
                return counter?description+"    再次施放可向指定方向反击":description;
            }
#endif
            if(hover && !support && hero?.id=="talulah")
            {
                if(extra)return description+"    等级 "+rank+"/5    随干员等级自动成长";
                if(i==1 && FourthSkill.ShieldSlash(me))return description+"    再次施放可向指定方向反击";
                if(rank==0)return description+"    未学习"+(learn && !TouchInterface?"    Ctrl + "+caption.shortcut+" 升级":"");
            }
            if(hover && support && cd<=0)return caption.shortcut+"    "+Battlefield.SummonerHelp(options.summons[i]);
            return hover?description:null;
        }

        Rect DockUtilityBounds(float x,float y) =>
            WindowsDock ? new Rect(x,y+4,33,49) : new Rect(x,y+10,33,36);

        NumberCaption restoreClock53,nearlClock52;
        bool DockUtility(Rect r,string label,string path,ref string hint)
        {
            bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(clicked)UiSound(UiCue.Battle);
            if(Event.current.type!=EventType.Repaint)return clicked;
            bool hover=r.Contains(Event.current.mousePosition);
            if(hover)hint=label;
            var icon=media.VisibleTexture(path);
            Glass(r,hover?DockOver:DockTile);
            if(icon!=null)
            {
                // Keep the icon, tooltip and caption within one PC button. Align with skill names.
                var iconBox=new Rect(r.center.x-13,WindowsDock?r.y+4:r.center.y-15,26,26);
                var captionBox=WindowsDock ? new Rect(r.x,r.yMax-15,r.width,13) : new Rect(r.x,r.yMax-1,r.width,12);
                GUI.DrawTexture(iconBox,icon,ScaleMode.ScaleToFit);
                BattleLabel(captionBox,label,prTiny,Color.white);
            }
            else BattleLabel(r,label,dockValue,Color.white);
            return clicked;
        }

        bool DockPair(Rect r,string text,string value,Color accent)
        {
            bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(clicked)UiSound(UiCue.Battle);
            if(Event.current.type==EventType.Repaint)
            {
                Glass(r,r.Contains(Event.current.mousePosition)?DockOver:DockTile);
                BattleLabel(new Rect(r.x,r.y+3,r.width,18),value,dockBadge,accent);
                BattleLabel(new Rect(r.x,r.y+22,r.width,17),text,dockValue,Color.white);
            }
            return clicked;
        }

        void DrawDockMenu(Rect dock)
        {
            int count=TouchInterface?3:5;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(!TouchInterface)count++;
#endif
            Rect Tool(int i)
            {
                float w=(dock.width-12)/(i<count?count:4);
                return new Rect(dock.x+6+(i<count?i:i-count)*w,dock.y+(i<count?5:38),w-3,27);
            }
            if(DockAction(Tool(0),TouchInterface?"战绩":"战绩   Tab"))SwitchPanel(BattlePanel.Score);
            if(DockAction(Tool(1),FreeKey53(InputCaster(),'K')?"战术   K":"战术"))SwitchPanel(BattlePanel.Tactics);
            if(!TouchInterface && DockAction(Tool(2),MouseScheme?"切到键盘":"切到鼠标"))
            {
                SaveControls(MouseScheme?"ark":"lol");
                dockMenu=false;
            }
            if(!TouchInterface && DockAction(Tool(3),FreeCamera?"自由镜头  F2":"跟随镜头  F2"))
            {
                SelectCameraMode(!FreeCamera);
                dockMenu=false;
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(!TouchInterface && DockAction(Tool(4),ShowFrameHud?"帧率显示　开":"帧率显示　关"))
                ToggleFrameHud();
#endif
            if(BattleExit60(Tool(count-1),true))return;
            if(!options.training)return;
            if(DockAction(Tool(count),"放置假人"))Aim("training176",0);
            if(DockAction(Tool(count+1),"升至 18 级"))Order(new BattleOrder{type="training176",action="level",value=18});
            if(DockAction(Tool(count+2),"+3000 源石锭"))Order(new BattleOrder{type="training176",action="gold",op="add",value=3000});
            if(DockAction(Tool(count+3),"回复状态"))Order(new BattleOrder{type="training176",action="restore"});
        }

        // Only called on Repaint under the opaque deployment screen. Prepare
        // the real portrait, captions and plates without dispatching input.
        void PrepareOpeningHud(Rect area)
        {
            if(openingOperator!=null)
            {
                var me=openingOperator;
                openingOperator=null;
                if(TouchInterface)DrawTouchHud(area,me,BattleHero(me.hero));
                else DrawBattleDock(BattleDock(area),me,BattleHero(me.hero));
            }
            else if(openingOverlay && localView!=null && battlefield!=null)
            {
                openingOverlay=false;
                // Repaint cannot generate orders. Warm the actual field pass,
                // including the same viewport, minimap and command overlay.
                DrawLocal(area.width,area.height);
            }
        }

        string RecallNotice(Unit me)
        {
            string bought=PurchaseReceipt(me);
            if(localView?.events==null)return bought;
            for(int i=localView.events.Length-1;i>=0;i--)
            {
                var e=localView.events[i];
                if(e.from!=me.id || localView.time-e.time>2)continue;
                if(e.type=="recallCancel")return "回城    "+(string.IsNullOrEmpty(e.reason)?"已中断":e.reason);
                if(e.type=="recallComplete")return bought==null?"已回到泉水":"已回到泉水    ·    "+bought;
            }
            return bought;
        }

        static readonly string[] HexBagKeys22={"^1","^2","^3","^4","^5","^6"};
        void DrawDockEquipment(float x,float y,Unit me,ref string hint)
        {
            var held=me?.items;
            if(held?.Length>0)EnsureShopCatalog();
            for(int i=0;i<6;i++)
            {
                var r=new Rect(x+i%3*25,y+i/3*25,23,23);
                var id=i<held?.Length?held[i]:null;
                var item=shopCatalog.Find(id);
                bool active=item!=null && item.use!=ShopCatalog.Use.Passive;
                #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(!string.IsNullOrEmpty(id) && ActiveBook127 && aiming==null &&
                    Event.current.type==EventType.MouseDown && Event.current.button==1 && r.Contains(dockPointer127))
                {
                    SwitchPanel(BattlePanel.Store);
                    OpenBook127(id);
                    Event.current.Use();
                    return;
                }
#endif
                if(active && GUI.Button(r,GUIContent.none,GUIStyle.none)){UiSound(UiCue.Battle);UseShopItem(item,i,me);}
                if(Event.current.type!=EventType.Repaint)continue;
                bool hover=r.Contains(Event.current.mousePosition);
                Glass(r,string.IsNullOrEmpty(id)?DockInk:BattleHover,3);
                Glass(r,hover?DockMint:active?BattleGold:DockLine,3,1);
                if(string.IsNullOrEmpty(id))continue;
                var icon=media.VisibleIcon(id);
                if(icon)GUI.DrawTexture(new Rect(r.x+1,r.y+1,21,21),icon,ScaleMode.ScaleToFit);
                if(active && PcSettingsSupported && !TouchInterface)
                {
                    var badge=new Rect(r.x,r.y,localView?.hexMode==true?18:9,10);
                    DeployFill(badge,BattleGold);
                    BattleLabel(badge,localView?.hexMode==true?HexBagKeys22[i]:ShopNumbers[i],prTag,Ink);
                }
                #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(ActiveBook127 && r.Contains(dockPointer127))dockHover127=id;
#endif
                if(hover && active && PcItems30)
                {
                    string reason=EquipmentState30.Block(me,i,item.entry);
                    string key=(localView?.hexMode==true?"Ctrl + ":"")+ShopNumbers[i];
                    if(reason==null && item.entry.active=="refill" && me.gear30?.refill>=0)reason="充能 "+me.gear30.refill;
                    hint=item.entry.name+"    "+(reason??"点击使用")+"    "+key;
                }
                else if(hover)hint=(item?.entry.name??id)+(active?"    点击使用"+(!PcSettingsSupported || TouchInterface?"":"    "+(localView?.hexMode==true?"Ctrl + ":"")+ShopNumbers[i]):"");
            }
        }

        void DrawBattleDock(Rect dock,Unit me,ContentEntry hero)
        {
            PrepareDock();
            float x=dock.x,y=dock.yMax-DockHeight;
            Glass(new Rect(x,dock.y+2,dock.width,dock.height),new Color32(0,8,14,36),8);
            DeployFill(dock,DockTint);
            DeployFill(new Rect(x,y,163,DockHeight),PrtsGrey);
            PrtsFrame(dock,DockEdge,.7f);
            DeployFill(new Rect(x,dock.y,2,dock.height),PrtsCyan);
            DeployFill(new Rect(x,dock.y,163,1),PrtsCyan);
            for(int j=0;j<7;j++)
            {
                var mark=new Vector2(dock.xMax-4-j*3,dock.yMax-1);
                TerminalLine(mark,mark+new Vector2(1,-2),.7f,DockEdge);
            }

            // Keep the main controls in the same place when the menu expands.
            if(dockMenu)
            {
                DrawDockMenu(dock);
                if(localView==null)return;
            }
            bool learn=me!=null && me.points>0;
            DrawDockStatus(x,y,me,hero);
            DrawNorthState(x,y,me);
            DeployFill(new Rect(x+163,y+9,1,38),DockLine);
            DeployFill(new Rect(x+484,y+9,1,38),DockLine);
            string hint=null;
            bool four=FourthSkill.Has(hero?.id);
            for(int i=0;i<(four?6:5);i++)
            {
                var tile=i==3 || i==4 ? new Rect(x+321+(i-3)*43,y+2,43,52) :
                    four ? new Rect(x+167+FourthSkill.DisplaySlot(hero.id,i==5?FourthSkill.Slot:i)*38,y+2,38,52) : new Rect(x+168+i*50,y+2,50,52);
                var hover=DrawDockSkill(tile,i,me,hero,learn);
                if(hover!=null)hint=hover;
            }
            var recallButton=DockUtilityBounds(x+410,y);
            if(DockUtility(recallButton,"回城","SkillIcons/recall",ref hint))
                Order(new BattleOrder{type="recall"});
            if(PcSettingsSupported && !TouchInterface && Event.current.type==EventType.Repaint)
            {
                var badge=new Rect(recallButton.x+1,recallButton.y+1,11,11);
                DeployFill(badge,PrtsCyan);
                BattleLabel(badge,KeyWord(LayoutKeys(hero?.id,MouseScheme)[6]),prTag,Ink);
            }
            if(hint=="回城")hint=Application.isMobilePlatform?"回城    引导 5 秒":
                "回城    "+RecallKey22(hero?.id)+"    引导 5 秒";
            bool drone=me?.hero=="silence2";
            var restoreButton=DockUtilityBounds(x+446,y);
            string restoreTitle=drone?"医疗探机":WindowsDock?"恢复":"回复";
            if(DockUtility(restoreButton,restoreTitle,drone?"SkillIcons/drone":"SkillIcons/restore",ref hint))
                Restore53(me);
            if(WindowsDock && Event.current.type==EventType.Repaint)
            {
                bool keyed=RestoreKey53(me);
                if(me?.healCd>0)
                {
                    // Count from the authoritative timer, including resets and the drone.
                    var icon=new Rect(restoreButton.x+1,restoreButton.y+1,restoreButton.width-2,32);
                    Glass(icon,DockInk,1);
                    var seconds=new Rect(icon.x+1,icon.y+8,icon.width-2,21);
                    BattleLabel(seconds,restoreClock53.Get(Mathf.CeilToInt(me.healCd)),dockTime,Color.white);
                    var bar=new Rect(icon.x+1,icon.yMax-3,icon.width-2,2);
                    DeployFill(bar,DockLine);
                    bar.width*=Mathf.Clamp01(me.healCd/42f);
                    DeployFill(bar,PrtsCyan);
                }
                if(keyed)
                {
                    var badge=new Rect(restoreButton.x+1,restoreButton.y+1,11,11);
                    DeployFill(badge,PrtsCyan);
                    BattleLabel(badge,"H",prTag,Ink);
                }
                if(hint==restoreTitle)hint=restoreTitle+(keyed?"    H":"")+
                    (me?.healCd>0?"    冷却 "+Mathf.CeilToInt(me.healCd)+" 秒":"");
            }

            DrawDockEquipment(x+489,y+3,me,ref hint);
            DeployFill(new Rect(x+566,y+9,1,38),DockLine);
            if(DockPair(new Rect(x+572,y+7,54,42),MouseScheme?"商店 P":"商店 B",
                dockGold.Get((int)(me?.gold??0),""," G"),BattleGold))SwitchPanel(BattlePanel.Store);
            if(DockPair(new Rect(x+630,y+7,47,42),dockMenu?"收起":"菜单",clockText,Color.white))
            {
                exitPrompt60=default;
                dockMenu=!dockMenu;
                if(Application.isMobilePlatform){mobileTouches.Reset(Input.touchCount>0);aiming=null;}
            }

            if(Event.current.type!=EventType.Repaint)return;
            DrawBattleHints(dock,me,hero,recallButton,hint,BuffBounds(dock,me,AmmoHidden));
        }

        void DrawBattleHints(Rect dock,Unit me,ContentEntry hero,Rect recallButton,string hint,Rect buffs)
        {
            float x=dock.x,y=dock.yMax-DockHeight;
            if(battlefield?.HeroesOnly==true && me?.alive==true)
            {
                var mode=new Rect(dock.xMax-103,dock.y-26,97,22);
                if(mode.Overlaps(buffs))mode.y=buffs.y-25;
                Glass(mode,new Color32(60,14,20,248),4);
                Glass(mode,BattleRed,4,1);
                BattleLabel(mode,"仅敌方英雄",dockBadge,new Color32(255,201,190,255));
            }
            Rect ammo=TouchInterface?default:DrawAmmoReadout(dock,me);
            bool buffHovered=DrawBuffStrip(buffs,me,hero,me?.recall?.t>0);
            if(ammo.width>0)
                buffs=buffs.width==0?ammo:Rect.MinMaxRect(Mathf.Min(buffs.x,ammo.x),Mathf.Min(buffs.y,ammo.y),
                    Mathf.Max(buffs.xMax,ammo.xMax),Mathf.Max(buffs.yMax,ammo.yMax));
            if(!TouchInterface && new Rect(x,y,161,DockHeight).Contains(Event.current.mousePosition))
                hint=SkillHint22(hero?.id);
            if(dockMenu && !TouchInterface && hint==null)
                hint=FreeCamera && FollowF128(hero?.id,MouseScheme)?"F2 切换镜头    按住 F1 跟随    "+KeyWord(LayoutKeys(hero.id,false)[1])+(hero.id=="talulah"?" 开盾或反击":" 施放第二技能")+MapPingHint(hero.id):
                    FreeCamera?"F2 切换镜头    边缘或中键拖动平移    空格跟随"+MapPingHint(hero?.id):
                    "F2 切换镜头    左键拖动小地图查看"+MapPingHint(hero?.id);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            nearlHintTop258=dock.y;
            if(ChoosingNearl258)return;
#endif
            if(hint==null && aiming==null && playingReplay==null && SunCharge2513.Active(me))
                hint=ChargeHint2513(me);
            if(hint==null && aiming=="skill" && RosterAim52(me))
                hint=LearnMask123(me)!=0?"逐夜烁光    选择敌方头像传送    Esc 取消":
                    "逐夜烁光    左键指向施放    Tab 战绩点选敌方头像    Esc 取消";
#if UNITY_STANDALONE_WIN
            #if !UNITY_EDITOR
            if(hint==null && aiming==null && me?.healing128==true)hint="进取之心    站定自动治疗    ·    点选受伤友方指定目标";
#endif
            if(hint==null && !TouchInterface && aiming==null && me?.NearlWait52>0
#if !UNITY_EDITOR
                && !nearlSelf258.Active(localView.time)
#endif
                )
                hint=nearlClock52.Get(Mathf.CeilToInt(me.NearlWait52),"逐夜烁光预警    "," 秒后落地    受到敌方攻击将中断");
#endif
            if(hint==null && aiming==null && Time.unscaledTime<cooldownTipUntil)hint=cooldownTip;
            if(hint==null && battlefield?.IndicatorHint!=null && (aiming==null || aiming=="skill" || aiming=="summon"))
                hint=battlefield.IndicatorHint+(aiming==null?"":!TouchInterface?
                    (desktopSuggestion!=null?"    ·    移动鼠标改向    左键施放":"    ·    左键施放    Esc 取消"):
                    mobileTouches.Dragging || SelfSummoner(AimedSummoner)?"    ·    松开施放":
                    mobileTouches.CapturingSkill?"    ·    拖动瞄准":"    ·    点击目标");
            if(aiming==Beacon53 && WindowsDock && hint==null)
                hint=Time.unscaledTime<cooldownTipUntil?cooldownTip:"信标    左键选择队友    Tab 战绩点选友方头像    Esc 取消";
            if(aiming==HexCast && hint==null)
                hint=(battlefield?.IndicatorHint??"")+"    左键施放    右键或 Esc 取消";
            if(aiming=="item160" && AimingWardP0 && hint==null)
                hint=battlefield?.IndicatorHint??(TouchInterface?"选择布眼位置":"选择布眼位置    左键确认    Esc 取消");
            if(aiming=="item160" && hint==null && PcItems30)
                hint=Time.unscaledTime<cooldownTipUntil?cooldownTip:AimMessage30();
            if(aiming!=null && hint==null)
                hint=!TouchInterface?"左键施放    右键取消并移动    Esc 取消":
                    mobileTouches.CapturingSkill?"拖动瞄准":"点击目标";
            if(AimedSummoner=="smite" && me?.gear30?.smiteP0>0 && !string.IsNullOrEmpty(hint) &&
               hint!="松开取消")
                hint+="    真伤 "+me.gear30.smiteP0+"    回复 "+me.gear30.healP0+
                    "    打野 "+Mathf.Clamp(me.gear30.jungleP0,0,20)+"/20";
            if(me?.recall?.t>0 && me.alive && nativeRoom?.Reconnecting!=true)
            {
                Glass(recallButton,DockMint,TouchInterface?100:4,2);
                var bar=new Rect(dock.center.x-112,dock.y-34,224,28);
                if(bar.Overlaps(buffs))bar.y=buffs.y-bar.height-4;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                nearlHintTop258=bar.y;
#endif
                Glass(bar,DockInk);
                float progress=1-Mathf.Clamp01(me.recall.t/5f);
                var fill=new Rect(bar.x+4,bar.yMax-6,(bar.width-8)*progress,3);
                Glass(fill,DockMint,1);
                Glass(new Rect(fill.xMax-1,fill.y-1,2,5),Color.white,1);
                bar.height-=5;
                string cancel=TouchInterface?"再次点击取消":RecallKey22(hero?.id)+(PcBattle53?" / Esc 取消":" 取消");
                BattleLabel(bar,$"回城中    {Mathf.Ceil(me.recall.t*10)/10:0.0} 秒    ·    {cancel}",dockBadge,Color.white);
                return;
            }
            if(buffHovered)return;
            if(me?.alive==true && (hint==null || recallButton.Contains(Event.current.mousePosition)))
                hint=RecallNotice(me)??hint;
            if(me!=null && !me.alive)hint=respawnCaption.Get(Mathf.CeilToInt(me.respawn),"等待复活    "," 秒");
            if(!TouchInterface && hint==null && me?.alive==true && playingReplay==null)
                hint=battlefield?.BrushCaption34;
            if(hint==null && aiming==null && me?.alive==true && !tactics && !store && !score)
                hint=RankHint123(me);
            if(nativeRoom?.Reconnecting==true)hint="正在重连房主…";
            if(string.IsNullOrEmpty(hint) || ShowBattleNotice)return;
            dockTip.text=hint;
            float width=Mathf.Min(dock.width,Mathf.Ceil(dockHint.CalcSize(dockTip).x)+25);
            var bubble=new Rect(dock.center.x-width/2,dock.y-29,width,23);
            if(bubble.Overlaps(buffs))bubble.y=buffs.y-bubble.height-4;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            nearlHintTop258=bubble.y;
#endif
            Glass(bubble,DockInk);
            BattleLabel(bubble,hint,dockHint,aiming!=null?BattleGold:Color.white);
        }
    }
}
