using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color BattlePaper=new Color32(20,24,29,248);
        static readonly Color BattleBand=new Color32(45,52,60,255);
        static readonly Color BattleHover=new Color32(63,75,87,255);
        static readonly Color BattleWhite=new Color32(234,241,242,255);
        static readonly Color BattleDim=new Color32(171,184,195,255);
        static Color BattleGold=>Signal;
        static readonly Color BattleBlue=new Color32(127,209,255,255);
        static readonly Color BattleRed=new Color32(255,139,121,255);
        static readonly Color HealthFill=new Color32(32,154,66,255);
        static readonly Color ManaFill=new Color32(33,113,203,255);
        GUIStyle battleText,battleCenter,battleSmall,battleKey;
        Vector2 scoreScroll;

        // One entry per visible slot, bounded even in very long matches.
        struct SkillCaption
        {
            public char key;
            public string name, text, shortcut, countdown;
            public int seconds;
        }
        readonly SkillCaption[] skillCaptions = new SkillCaption[6];

        string SkillText(int slotIndex,char key,string name,float remaining)
        {
            ref var label=ref skillCaptions[slotIndex];
            int seconds=remaining>0 ? Mathf.CeilToInt(remaining) : 0;
            if(label.text==null || label.key!=key || label.name!=name || label.seconds!=seconds)
            {
                label.key=key;label.name=name;label.seconds=seconds;
                label.shortcut=key=='空'?"空格":key.ToString();
                label.countdown=seconds>0 ? seconds+"s" : "";
                label.text=label.shortcut+"  "+name+" "+label.countdown;
            }
            return label.text;
        }

        static float Remaining(float[] seconds,int index) =>
            seconds!=null && index<seconds.Length ? seconds[index] : 0;

        struct NumberCaption
        {
            int last;
            string text;
            public string Get(int value,string prefix="",string suffix="")
            {
                if(text==null || last!=value)
                {
                    last=value;
                    text=prefix+value.ToString()+suffix;
                }
                return text;
            }
        }
        NumberCaption hpCaption,mpCaption,goldCaption,respawnCaption;
        string headerName,levelText,clockText;
        int? headerLevel;
        int clockSecond;

        void PrepareBattleStyles()
        {
            if(battleText!=null)return;
            battleText=DeployStyle(14,Color.white,true);
            battleCenter=new GUIStyle(battleText){alignment=TextAnchor.MiddleCenter};
            battleSmall=DeployStyle(12,Color.white);
            battleKey=new GUIStyle(battleCenter){fontSize=12};
        }

        static void BattleLabel(Rect r,string text,GUIStyle style,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var old=GUI.contentColor;
            GUI.contentColor=color;
            GUI.Label(r,text,style);
            GUI.contentColor=old;
        }

        bool BattleButton(Rect r,string label,bool active=false)
        {
            bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type==EventType.Repaint)
            {
                bool hover=GUI.enabled && !TouchInterface && r.Contains(Event.current.mousePosition);
                active&=GUI.enabled;
                Glass(r,active?CoolSelection:hover?BattleHover:GUI.enabled?HeaderBlue:DockInk,2);
                if(active)DeployFill(new Rect(r.x,r.yMax-2,r.width,2),Frost);
                else if(hover)Glass(r,Bevel,2,1);
                var style=label.Length>9 || (r.width<100 && label.Length>=6)?battleKey:battleCenter;
                bool enabled=GUI.enabled;
                GUI.enabled=true; // The muted label already represents the disabled state.
                BattleLabel(r,label,style,active?Frost:enabled?Ivory:BattleDim);
                GUI.enabled=enabled;
            }
            return clicked;
        }

        string ScoreOperatorName(string hero) => BattleHero(hero)?.name ?? hero ?? "";
        bool PcBattle53 => !TouchInterface && localView!=null && localMatch!=null && room==null && nativeRoom==null;
        ContentEntry BattleHero(string hero)
        {
            foreach(var entry in BattleCatalog.heroes)
                if(entry.id==hero)return entry;
            return null;
        }

        void DrawVitals(float x,float y,float width,float currentValue,float maximum,Color tint,ref NumberCaption caption)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var track=new Rect(x,y,width,12);
            Glass(track,Ink,2);
            if(maximum>0)Glass(new Rect(x,y,width*Mathf.Clamp01(currentValue/maximum),12),tint,2);
            BattleLabel(new Rect(x+width+6,y-3,48,17),caption.Get(Mathf.CeilToInt(currentValue)),battleSmall,Color.white);
        }

        void UpdateBattleCaptions(Unit me,ContentEntry hero)
        {
            string name=hero?.name??options.hero;
            if(levelText==null || headerName!=name || headerLevel!=me?.level)
            {
                headerName=name;headerLevel=me?.level;
                levelText=name+"  Lv."+headerLevel;
            }
            int seconds=(int)(localView?.time??0);
            if(clockText==null || seconds!=clockSecond)
            {
                clockSecond=seconds;
                clockText=$"{seconds/60:00}:{seconds%60:00}";
            }
        }

        static Rect DesktopScoreStrip(Rect area) => new Rect(area.xMax-179,area.y+7,171,32);

        void DrawScoreStrip(Rect strip,Unit me,ContentEntry hero)
        {
            if(Event.current.type!=EventType.Repaint)return;
            PrepareDock();
            UpdateBattleCaptions(me,hero);
            int blue=0,red=0;
            // The opening HUD can be warmed before the first snapshot arrives.
            foreach(var u in localView?.roster??Array.Empty<Unit>())
                if(u?.team=="A")blue+=u.kills;else if(u?.team=="E")red+=u.kills;
            bool hover=!TouchInterface && strip.Contains(Event.current.mousePosition);
            Glass(strip,DockInk,3);
            Glass(strip,hover?Gilt:Bevel,3,1);
            float end=strip.width*.27f;
            void TeamScore(float x,bool left)
            {
                var r=new Rect(x,strip.y+3,end,strip.height-6);
                var accent=left?BattleBlue:BattleRed;
                Fade(r,Opacity(left?Cobalt:LobbyRed,.66f),false,!left);
                DeployFill(new Rect(left?r.x:r.xMax-2,r.y,2,r.height),accent);
                SkyText(r,left?blueKills.Get(blue):redKills.Get(red),16,accent,shadow:true);
            }
            TeamScore(strip.x+3,true);
            TeamScore(strip.xMax-end-3,false);
            if(hover)SkyRule(new Rect(strip.center.x-35,strip.yMax-2,70,3),Gilt);
            BattleLabel(strip,hover?"战绩 Tab":clockText,dockTime,Ivory);
        }

        bool PanelTab(Rect r,string label,bool current)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return hit;
            if(current || r.Contains(Event.current.mousePosition))Glass(r,current?CoolSelection:BattleHover,3);
            if(current)DeployFill(new Rect(r.x+3,r.yMax-2,r.width-6,2),DockMint);
            BattleLabel(r,label,battleKey,current?DockMint:BattleWhite);
            return hit;
        }

        // Full-screen panels retain a top navigation bar.
        void DrawBattleHeader(float width,float height,Unit me,ContentEntry hero)
        {
            DeployFill(new Rect(0,0,width,height),store?ShopNight:LayoutCanvas);
            DeployFill(new Rect(0,0,width,34),store?BattleBand:PanelNavy);
            SkyRule(new Rect(0,32,width,4),DockLine);
            DeployFill(new Rect(0,0,3,34),options.team=="A"?BattleBlue:BattleRed);
            float left=width-302;
            if(Event.current.type==EventType.Repaint)
            {
                UpdateBattleCaptions(me,hero);
                BattleLabel(new Rect(12,0,132,34),levelText,headerName?.Length>=6?battleSmall:battleText,Color.white);
                if(me!=null)
                {
                    float meter=Mathf.Max(0,left-356);
                    DrawVitals(146,4,meter,me.hp,me.maxHp,HealthFill,ref hpCaption);
                    DrawVitals(146,18,meter,me.mp,me.maxMp,ManaFill,ref mpCaption);
                    BattleLabel(new Rect(left-156,0,95,34),goldCaption.Get((int)me.gold,""," 源石锭"),battleCenter,BattleGold);
                }
                BattleLabel(new Rect(left-65,0,62,34),clockText,battleCenter,Color.white);
            }
            // The rightmost control always returns to play on live panels.
            // Leaving is available only from the dock menu until settlement.
            if(PanelTab(new Rect(left,1,73,32),TouchInterface?"商店":MouseScheme?"商店  P":"商店  B",store))SwitchPanel(BattlePanel.Store);
            if(PanelTab(new Rect(left+77,1,53,32),"战绩",score))SwitchPanel(BattlePanel.Score);
            if(PanelTab(new Rect(left+132,1,62,32),localView.cost==null?"战术":"战术·兵线",tactics))SwitchPanel(BattlePanel.Tactics);
            if(SkyCommand(new Rect(width-105,3,102,28),"返回战场",true,13))SwitchPanel(BattlePanel.None);
        }

        void DrawSettlement(float width,float height,Unit me,ContentEntry hero)
        {
            bool won=localView.winner==options.team;
            DeployFill(new Rect(0,0,width,height),LayoutCanvas);
            var top=new Rect(0,0,width,73);
            DeployFill(top,PanelNavy);
            DeployFill(new Rect(0,0,5,top.height),won?Gilt:BattleRed);
            DrawMark(new Rect(22,14,45,45),won?Mark.Trial:Mark.Battle,won?Gilt:BattleRed);
            SkyText(new Rect(83,6,132,38),won?"作战胜利":"作战失败",24,won?Gilt:BattleRed,LeftText,shadow:true);
            SkyText(new Rect(85,44,181,20),MapLabel(options.map),12,Body,LeftText,false,true);
            if(Event.current.type==EventType.Repaint)
            {
                UpdateBattleCaptions(me,hero);
                int blue=0,red=0;
                foreach(var unit in localView.roster??Array.Empty<Unit>())
                    if(unit?.team=="A")blue+=unit.kills;
                    else if(unit?.team=="E")red+=unit.kills;
                float middle=width*.5f;
                SkyText(new Rect(middle-101,6,78,39),blue.ToString(),24,BattleBlue,shadow:true);
                SkyText(new Rect(middle-25,6,50,39),"VS",16,Ivory,shadow:true);
                SkyText(new Rect(middle+23,6,78,39),red.ToString(),24,BattleRed,shadow:true);
                SkyText(new Rect(middle-100,44,200,20),clockText,13,Ivory,shadow:true);
            }
            SkyRule(new Rect(0,71,width,4),Bevel);
            if(LayoutAction(new Rect(width-166,17,150,39),JoinedRoom?"离开房间":BattleReturnLabel,true) && !busy)
                FinishBattleExit(ExitDestination.Deployment);
        }

        // Both scoreboards use the public, rounded roster amount. A kill
        // announcement uses the amount paid in the event, which can differ.
        GUIStyle bountyCaption35;
        void ScoreWorth35(Rect rect,Unit u)
        {
            var style=dockBadge;
            if(u.bounty1953.Shown>0)
                style=rect.height>=32 ? dockValue : (bountyCaption35??=TerminalText(10,Color.white,true,TextAnchor.MiddleCenter));
            BattleLabel(rect,u.bounty1953.Score(ScoreTotalGold(u).ToString()),style,LayoutAccent);
        }

        int ScoreTotalGold(Unit row)
        {
            int total=Mathf.FloorToInt(row.gold);
            if(frontRules==null)shopCatalog.Ensure(BattleCatalog.items);
            foreach(var key in row.items??Array.Empty<string>())
                total+=frontRules?.ItemValue(key)??shopCatalog.Find(key)?.entry.cost??0;
            return total;
        }

        bool choosingNearlTarget;
        static bool RosterTarget52(Unit me,Unit row) => me!=null && row?.alive==true &&
            !string.IsNullOrEmpty(row.id) && row.id!=me.id && !string.IsNullOrEmpty(row.hero) &&
            ((me.team=="A" && row.team=="E") || (me.team=="E" && row.team=="A"));

        // The sole target source is the current public roster, never a unit transform.
        static BattleOrder RosterOrder52(Unit me,Unit[] roster,string id)
        {
            if(me==null || roster==null || string.IsNullOrEmpty(id))return null;
            foreach(var row in roster)
                if(row?.id==id && RosterTarget52(me,row))
                    // Typed LAN packets also cross older hosts. Their fallback point must
                    // be invalid (validPoint requires abs(x),abs(z)<1000). New hosts omit it.
                    return new BattleOrder{type="skill",i=2,slot=2,action="roster52",
                        p=new Point{target=id,x=1000,z=1000}};
            return null;
        }
        // Read only the current public roster frame, including on replay seeks.
        // Enemy world entities may be absent under fog. Never extrapolate with a local clock.
        GUIStyle scoreRespawn257E;
        readonly string[] scoreSeconds257E=new string[100];

        string ScoreViewTeam257E()
        {
            if(playingReplay!=null)return replayTeam;
            var id257E=LocalId;
            if(!string.IsNullOrEmpty(id257E) && localView?.roster!=null)
                foreach(var member in localView.roster)
                    if(member!=null && member.id==id257E)return member.team;
            return options.team;
        }

        static int ScoreRespawnSeconds257E(Unit u,string viewer)
        {
            if(u==null || u.alive || !(u.respawn>0) || u.respawn>=int.MaxValue)return 0;
            if(!(viewer=="A" && u.team=="E" || viewer=="E" && u.team=="A"))return 0;
            return Mathf.CeilToInt(u.respawn);
        }

        void DrawRespawn257E(Rect portrait,Unit u,Color tint)
        {
            if(u==null || u.alive || localView==null || !string.IsNullOrEmpty(localView.winner))return;
            int sec=ScoreRespawnSeconds257E(u,ScoreViewTeam257E());
            if(sec<=0)return;
            string text=sec<scoreSeconds257E.Length ? (scoreSeconds257E[sec]??=sec.ToString()) : sec.ToString();
            int size=Mathf.Clamp(Mathf.FloorToInt(portrait.width*(text.Length>2 ? .42f : .59f)),10,27);
            if(scoreRespawn257E==null)scoreRespawn257E=TerminalText(size,Color.white,true,TextAnchor.MiddleCenter);
            else if(scoreRespawn257E.fontSize!=size)scoreRespawn257E.fontSize=size;
            DeployFill(portrait,new Color32(6,11,17,192));
            DeployFill(new Rect(portrait.x+portrait.width*.25f,portrait.yMax-2,portrait.width*.5f,1.5f),tint);
            var shadow=portrait;
            shadow.y+=1;
            BattleLabel(shadow,text,scoreRespawn257E,Color.black);
            BattleLabel(portrait,text,scoreRespawn257E,Color.white);
        }

        void DrawScoreboard(float width,float height)
        {
            PrepareDock();
            if(string.IsNullOrEmpty(localView.winner))
            {
                DrawLiveScore(new Rect(0,34,width,height-34),false);
                return;
            }
            var roster=localView.roster??Array.Empty<Unit>();
            const float heading=30;
            float top=string.IsNullOrEmpty(localView.winner)?43:82;
            float reserve=0;
#if UNITY_STANDALONE_WIN
            if(details35 && report35!=null)reserve=44;
#if !UNITY_EDITOR
            if(ActiveMatch259 && result259.legacy)reserve=44;
#endif
#endif
            var area=new Rect(9,top,width-18,height-top-8-reserve);
            float row=Mathf.Clamp((area.height-2*heading-10)/Mathf.Max(1,roster.Length),27,58);
            float total=2*heading+10+roster.Length*row;
            var view=DeckScrollTrack(area,total,ref scoreScroll,7);
            float w=view.width;
            bool drawRows=Event.current.type==EventType.Repaint;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            drawRows|=Event.current.type==EventType.MouseDown &&
                (choosingNearlTarget || ActiveBook127) && view.Contains(Event.current.mousePosition);
#endif
            scoreScroll=GUI.BeginScrollView(view,scoreScroll,new Rect(0,0,w,total),false,false,GUIStyle.none,GUIStyle.none);
            if(drawRows)
            {
                float y=0;
                Rect Column(float start,float end,float h)=>new Rect(start*w,y,(end-start)*w,h);
                for(int side=0;side<2;side++)
                {
                    string team=side==0?"A":"E";
                    Color tint=side==0?BattleBlue:BattleRed;
                    int kills=0;
                    foreach(var u in roster)if(u.team==team)kills+=u.kills;
                    var band=new Rect(0,y,w,heading);
                    DeployFill(band,PanelNavy);
                    Fade(new Rect(band.x,band.y,w*.32f,heading),Opacity(TeamColor(team),.48f));
                    DeployFill(new Rect(0,y+4,3,heading-8),tint);
                    BattleLabel(new Rect(12,y,w*.26f,heading),TeamName(team)+"    "+kills+" 击杀",battleText,tint);
                    BattleLabel(Column(.27f,.46f,heading),"击杀 / 阵亡 / 助攻",dockBadge,BattleWhite);
                    BattleLabel(Column(.46f,.54f,heading),"补刀",dockBadge,BattleWhite);
                    BattleLabel(Column(.54f,.63f,heading),"源石锭",dockBadge,BattleWhite);
                    BattleLabel(Column(.63f,.74f,heading),"总经济",dockBadge,BattleWhite);
                    BattleLabel(Column(.74f,1,heading),"携带装备",dockBadge,BattleWhite);
                    y+=heading;
                    foreach(var u in roster)
                    {
                        if(u.team!=team)continue;
                        bool self=u.id==LocalId;
                        DeployFill(new Rect(0,y,w,row-1),self?LayoutTile:LayoutPaper);
                        if(self)
                        {
                            DeployFill(new Rect(0,y,3,row-1),BattleGold);
                        }
                        Color color=self?LayoutAccent:u.alive?LayoutInk:LayoutSub;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                        if(choosingNearlTarget && score && InputCaster() is Unit picker &&
                            picker.hero=="nearl2" && RosterTarget52(picker,u))
                        {
                            var targetRow=new Rect(0,y,w*.74f,row-1);
                            DeployFill(targetRow,new Color(1,.71f,.05f,.15f));
                            if(Event.current.type==EventType.MouseDown && Event.current.button==0 && targetRow.Contains(Event.current.mousePosition))
                            {
                                Event.current.Use();
                                var order=RosterOrder52(picker,localView.roster,u.id);
                                SwitchPanel(BattlePanel.None);
                                if(order!=null)Order(order);
                            }
                        }
#endif
                        float portrait=Mathf.Min(40,row-5);
                        var face=new Rect(9,y+(row-portrait)/2,portrait,portrait);
                        DrawKillPortrait(face,u.hero,self?BattleGold:tint);
                        DrawRespawn257E(face,u,tint);
                        float x=face.xMax+8;
                        BattleLabel(new Rect(x,y,w*.205f-x,row),BattleHero(u.hero)?.name??u.hero,dockName,color);
                        BattleLabel(Column(.205f,.27f,row),"Lv."+u.level,dockValue,LayoutSub);
                        BattleLabel(Column(.27f,.46f,row),$"{u.kills}  /  {u.deaths}  /  {u.assists}",battleCenter,color);
                        BattleLabel(Column(.46f,.54f,row),u.cs.ToString(),dockBadge,color);
                        BattleLabel(Column(.54f,.63f,row),((int)u.gold).ToString(),dockBadge,color);
                        ScoreWorth35(Column(.63f,.74f,row),u);
                        float step=Mathf.Min(w*.26f/6,Mathf.Min(38,row-1));
                        for(int i=0;i<6;i++)
                        {
                            float size=step-4;
                            var tile=new Rect(w*.87f+(i-3)*step+2,y+(row-size)/2,size,size);
                            Glass(tile,DockInk,3);
                            Glass(tile,DockLine,3,1);
                            if(u.items==null || i>=u.items.Length || string.IsNullOrEmpty(u.items[i]))continue;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                            if(ActiveBook127 && !choosingNearlTarget && Event.current.type==EventType.MouseDown &&
                                (Event.current.button==0 || Event.current.button==1) && tile.Contains(Event.current.mousePosition))
                            {
                                OpenBook127(u.items[i],true);
                                Event.current.Use();
                            }
#endif
                            var icon=media.VisibleIcon(u.items[i]);
                            if(icon!=null)GUI.DrawTexture(tile,icon,ScaleMode.ScaleToFit);
                        }
                        DeployFill(new Rect(6,y+row-1,w-12,1),BattleBand);
                        y+=row;
                    }
                    y+=10;
                }
            }
            GUI.EndScrollView();
        }
    }
}
