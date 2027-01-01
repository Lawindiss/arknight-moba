using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color BattlePaper=new Color32(15,26,33,250);
        static readonly Color BattleBand=new Color32(31,46,55,255);
        static readonly Color BattleHover=new Color32(48,70,79,255);
        static readonly Color BattleWhite=new Color32(234,241,242,255);
        static readonly Color BattleDim=new Color32(165,187,194,255);
        static readonly Color BattleGold=new Color32(255,212,124,255);
        static readonly Color BattleBlue=new Color32(102,219,209,255);
        static readonly Color BattleRed=new Color32(255,139,121,255);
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
                label.shortcut=FourthSkill.FormatKey(key);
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
            battleText=DeployStyle(14,BattleWhite,true);
            battleCenter=new GUIStyle(battleText){alignment=TextAnchor.MiddleCenter};
            battleSmall=DeployStyle(12,BattleDim);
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
                DeployFill(r,active?BattleBlue:r.Contains(Event.current.mousePosition)?BattleHover:BattleBand);
                var style=label.Length>9 || (r.width<95 && label.Length>=7)?battleKey:battleCenter;
                BattleLabel(r,label,style,active?BattlePaper:Color.white);
            }
            return clicked;
        }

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
            DeployFill(track,BattleBand);
            if(maximum>0)DeployFill(new Rect(x,y,width*Mathf.Clamp01(currentValue/maximum),12),tint);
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

        // Full-screen panels retain a top navigation bar.
        void DrawBattleHeader(float width,float height,Unit me,ContentEntry hero,bool finished)
        {
            DeployFill(new Rect(0,0,width,height),BattlePaper);
            DeployFill(new Rect(0,0,width,34),new Color32(21,35,42,255));
            DeployFill(new Rect(0,0,3,34),options.team=="A"?BattleBlue:BattleRed);
            float left=width-(finished?296:242);
            if(Event.current.type==EventType.Repaint)
            {
                UpdateBattleCaptions(me,hero);
                BattleLabel(new Rect(12,0,132,34),levelText,battleText,Color.white);
                if(me!=null)
                {
                    float meter=Mathf.Max(0,left-356);
                    DrawVitals(146,4,meter,me.hp,me.maxHp,new Color32(68,187,158,255),ref hpCaption);
                    DrawVitals(146,18,meter,me.ResourceValue,me.ResourceLimit,me.ResourceTint(new Color32(91,155,217,255)),ref mpCaption);
                    BattleLabel(new Rect(left-156,0,95,34),goldCaption.Get((int)me.gold,""," 源石锭"),WindowsDock && me.gold>=100000?battleKey:battleCenter,BattleGold);
                }
                BattleLabel(new Rect(left-65,0,62,34),clockText,battleCenter,Color.white);
            }
            // Keep the store's return button separate from the match exit path.
            if(!finished && store)
            {
                if(BattleButton(new Rect(left,3,62,28),"战绩"))SwitchPanel(BattlePanel.Score);
                if(BattleButton(new Rect(left+66,3,62,28),"战术"))SwitchPanel(BattlePanel.Tactics);
                if(BattleButton(new Rect(left+132,3,107,28),"返回战场",true))SwitchPanel(BattlePanel.None);
                return;
            }
            if(!finished)
            {
                if(BattleButton(new Rect(left,3,77,28),TouchInterface?"商店":MouseScheme?"商店  P":"商店  B"))SwitchPanel(BattlePanel.Store);
                if(BattleButton(new Rect(left+81,3,50,28),"战绩",score))SwitchPanel(BattlePanel.Score);
                if(BattleButton(new Rect(left+135,3,50,28),"战术",tactics))SwitchPanel(BattlePanel.Tactics);
            }
            else
            {
                bool won=localView.winner==options.team;
                string title=won?"作战胜利":"作战失败";
#if UNITY_STANDALONE_WIN
                if(won && trialResult29!=null)title=trialResult29;
#endif
                BattleLabel(new Rect(left,0,237,34),title,battleCenter,won?BattleBlue:BattleRed);
            }
            BattleExit60(new Rect(width-53,3,50,28),false);
        }

        int ScoreTotalGold(Unit row)
        {
            int total=Mathf.FloorToInt(row.gold);
            if(frontRules==null)shopCatalog.Ensure(BattleCatalog.items);
            foreach(var key in row.items??Array.Empty<string>())
                total+=frontRules?.ItemValue(key)??shopCatalog.Find(key)?.entry.cost??0;
            return total;
        }

        bool RosterAim52(Unit me) => PcBattle53 &&
            ((aiming=="skill" && slot==2 && me?.hero=="nearl2" && !SunCharge2513.Ready(me)) ||
             (aiming==Beacon53 && me?.hero=="exusiai"));

        Unit BeaconRow53(Unit me,string id)
        {
            if(me?.hero!="exusiai" || string.IsNullOrEmpty(id) || localView?.units==null)return null;
            foreach(var u in localView.units)
                if(u?.id==id && BeaconAlly53(me,u))return u;
            return null;
        }
        bool SelectableRow53(Unit picker,Unit row)=>picker?.hero=="exusiai"
            ? row?.alive==true && row.team==picker.team && BeaconRow53(picker,row.id)!=null
            : RosterTarget52(picker,row);

        Unit RosterPicker52()
        {
            if((!score
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                && !ChoosingNearl258
#endif
                ) || aiming==null || pcBlurred || nativeRoom?.Reconnecting==true ||
                playingReplay!=null || localView?.roster==null || !string.IsNullOrEmpty(localView.winner))return null;
            var me=InputCaster();
            if(!RosterAim52(me))return null;
            if(aiming==Beacon53)
            {
                if(BeaconLock53(me)==null)return me;
                aiming=null;
                return null;
            }
            if(!me.alive || me.stun>0 || me.skillLv==null || me.skillLv.Length<=2 ||
                me.skillLv[2]<=0 || CastCooldown(me,"skill",2)>0)
            {
                aiming=null;
                return null;
            }
#if UNITY_STANDALONE_WIN
            if(me.skill28?.cost?.Length>2 && me.mp<me.skill28.cost[2])return null;
#endif
            return me;
        }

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

        void ConfirmRoster52(string id)
        {
            var picker=RosterPicker52();
            if(picker==null)return;
            if(aiming==Beacon53)
            {
                var target=BeaconRow53(picker,id);
                if(target==null)return;
                SwitchPanel(BattlePanel.None);
                DismissDesktopAim(Time.frameCount);
                CommitBeacon53(target);
                return;
            }
            var command=RosterOrder52(picker,localView?.roster,id);
            if(command==null)return;
            SwitchPanel(BattlePanel.None);
            DismissDesktopAim(Time.frameCount);
            Order(command);
        }

        static Unit RosterHit52(Unit[] roster,float offset,float heading,float row)
        {
            for(int side=0;side<2;side++)
            {
                string team=side==0?"A":"E";
                offset-=heading;
                foreach(var u in roster)
                {
                    if(u?.team!=team)continue;
                    if(offset>=0 && offset<row)return u;
                    offset-=row;
                }
                offset-=7;
            }
            return null;
        }

        void RosterPress52(Unit picker,Rect viewport,float labelWidth,float heading,float row)
        {
            var e=Event.current;
            if(picker==null || e.type!=EventType.MouseDown)return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(picker.hero=="nearl2" && e.button==0 && suppressLeftFrame==Time.frameCount &&
                room==null && nativeRoom==null){e.Use();return;}
#endif
            if(e.button==1)
            {
                e.Use();
                SwitchPanel(BattlePanel.None);
                DismissDesktopAim(Time.frameCount);
                return;
            }
            if(e.button!=0 || !viewport.Contains(e.mousePosition) ||
                e.mousePosition.x-viewport.x+scoreScroll.x>=labelWidth)return;
            var target=RosterHit52(localView.roster,e.mousePosition.y-viewport.y+scoreScroll.y,heading,row);
            if(!SelectableRow53(picker,target))return;
            e.Use();
            ConfirmRoster52(target.id);
        }

        void DrawScoreboard(float width,float height)
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            if(!TouchInterface && width>=750 && height>=260)
            {
                DrawPrtsScoreboard(width,height);
                return;
            }
#endif
            DrawBasicScoreboard(width,height);
        }

        GUIStyle bountyCaption35;
        void ScoreWorth35(Rect rect,Unit u,string worth,GUIStyle style,Color color)
        {
            if(u.bounty1953.Shown>0 && PcSettingsSupported && !TouchInterface)
            {
                if(bountyCaption35==null)bountyCaption35=new GUIStyle(style){fontSize=10};
                BattleLabel(rect,u.bounty1953.Score(worth),bountyCaption35,color);
            }
            else BattleLabel(rect,worth,style,color);
        }

        void DrawBasicScoreboard(float width,float height)
        {
            var roster=localView.roster??Array.Empty<Unit>();
            const float heading=30,row=28;
            var view=new Rect(0,41,width,height-46);
            float total=2*(heading+7)+roster.Length*row;
            float w=width-(total>view.height?22:0);
            var picker=RosterPicker52();
            RosterPress52(picker,view,143,heading,row);
            scoreScroll=GUI.BeginScrollView(view,scoreScroll,new Rect(0,0,w,total));
            if(Event.current.type==EventType.Repaint)
            {
                float y=0;
                for(int side=0;side<2;side++)
                {
                    string team=side==0?"A":"E";
                    Color tint=side==0?BattleBlue:BattleRed;
                    int kills=0;
                    foreach(var u in roster)if(u.team==team)kills+=u.kills;
                    DeployFill(new Rect(0,y,w,heading),BattleBand);
                    DeployFill(new Rect(0,y,3,heading),tint);
                    BattleLabel(new Rect(12,y,169,heading),(side==0?"蓝方":"红方")+"    "+kills+" 击杀",battleText,tint);
                    BattleLabel(new Rect(194,y,143,heading),"击杀 / 阵亡 / 助攻",battleKey,Color.white);
                    BattleLabel(new Rect(337,y,58,heading),"补刀",battleKey,Color.white);
                    BattleLabel(new Rect(395,y,74,heading),"源石锭",battleKey,Color.white);
                    BattleLabel(new Rect(469,y,84,heading),"总经济",battleKey,Color.white);
                    BattleLabel(new Rect(570,y,110,heading),"携带装备",battleSmall,Color.white);
                    y+=heading;
                    foreach(var u in roster)
                    {
                        if(u.team!=team)continue;
                        bool self=u.id==LocalId;
                        if(self)DeployFill(new Rect(0,y,w,row),new Color32(59,54,41,255));
                        Color color=self?BattleGold:SelectableRow53(picker,u)?BattleBlue:Color.white;
                        var nameRect257E=new Rect(12,y,130,row);
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
                        if(!TouchInterface && string.IsNullOrEmpty(localView.winner))
                        {
                            var portrait257E=new Rect(12,y+3,22,22);
                            var avatar257E=media.VisibleIcon(u.hero);
                            if(avatar257E!=null)GUI.DrawTexture(portrait257E,avatar257E,ScaleMode.ScaleAndCrop);
                            DrawRespawn257E(portrait257E,u,tint);
                            nameRect257E=new Rect(38,y,104,row);
                        }
#endif
                        BattleLabel(nameRect257E,BattleHero(u.hero)?.name??u.hero,battleText,color);
                        BattleLabel(new Rect(143,y,47,row),"Lv."+u.level,battleSmall,color);
                        BattleLabel(new Rect(194,y,143,row),$"{u.kills}  /  {u.deaths}  /  {u.assists}",battleCenter,color);
                        BattleLabel(new Rect(337,y,58,row),u.cs.ToString(),battleCenter,color);
                        BattleLabel(new Rect(395,y,74,row),((int)u.gold).ToString(),battleCenter,color);
                        ScoreWorth35(new Rect(469,y,84,row),u,ScoreTotalGold(u).ToString(),battleCenter,color);
                        float x=570;
                        foreach(string id in u.items??Array.Empty<string>())
                        {
                            var icon=media.VisibleIcon(id);
                            if(icon!=null)GUI.DrawTexture(new Rect(x,y+2,24,24),icon,ScaleMode.ScaleToFit);
                            x+=27;
                        }
                        DeployFill(new Rect(9,y+row-1,w-16,1),BattleBand);
                        y+=row;
                    }
                    y+=7;
                }
            }
            GUI.EndScrollView();
        }
    }
}
