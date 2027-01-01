using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color ScoreBlue = new Color32(58,199,248,255);
        static readonly Color ScoreRed = new Color32(255,108,91,255);
        static readonly Color ScoreMuted = new Color32(190,201,210,255);
        GUIStyle scoreHead, scoreValue, scoreCaption, scoreTag;
        struct ScoreEntry
        {
            public NumberCaption level,kills,deaths,assists,cs,gold,worth;
            public int total;
        }
        ScoreEntry[] scoreEntries = new ScoreEntry[10];
        NumberCaption scoreBlueKills,scoreRedKills,scoreBlueWorth,scoreRedWorth;

        void DrawLiveScore(Rect area,bool touch)
        {
            if(area.width<=0 || area.height<=0)return;
            // Keep equipment columns readable on narrow screens. Short views scroll vertically.
            float fit=Mathf.Min(1,area.width/780f);
            var before=GUI.matrix;
            GUI.matrix=before*Matrix4x4.TRS(area.position,Quaternion.identity,new Vector3(fit,fit,1));
            try { DrawPrtsScoreboard(area.width/fit,area.height/fit,touch); }
            finally { GUI.matrix=before; }
        }

        void DrawPrtsScoreboard(float width,float height,bool touch)
        {
            InitPrts();
            if(scoreHead==null)
            {
                scoreTag=TerminalText(8,Ink,true,TextAnchor.MiddleCenter);
                scoreHead=TerminalText(21,Color.white,true,TextAnchor.MiddleCenter);
                scoreValue=TerminalText(12,Color.white,true,TextAnchor.MiddleCenter);
                scoreCaption=TerminalText(10,Color.white,false,TextAnchor.MiddleCenter);
            }

            var roster=localView.roster??Array.Empty<Unit>();
            bool picking=false;
            var picker=choosingNearlTarget && score ? InputCaster() : null;
            picking=picker?.hero=="nearl2";
            float w=Mathf.Min(940,width-24);
            float left=(width-w)*.5f;
            float available=Mathf.Max(1,height-59);
            float heading=roster.Length>6?23:32;
            float row=Mathf.Clamp(Mathf.Floor((available-2*heading-7)/Mathf.Max(1,roster.Length)),LargeLayout && TouchInterface?39:30,LargeLayout?74:68);
            float content=2*heading+7+roster.Length*row;
            float top=51+Mathf.Max(0,(available-content)*.5f);
            var viewport=new Rect(left,top,w,Mathf.Min(available,content));
            if(Event.current.type==EventType.Repaint)
            {
                DeployFill(new Rect(0,0,width,height),LayoutCanvas);
                DeployFill(new Rect(0,0,width,46),PanelNavy);
            }
            viewport=DeckScrollTrack(viewport,content,ref scoreScroll,7);
            w=viewport.width;
            if(Event.current.type==EventType.Repaint)
            {
                if(scoreEntries.Length<roster.Length)Array.Resize(ref scoreEntries,roster.Length);
                int blue=0,red=0,blueGold=0,redGold=0;
                // Use only the public roster. Enemy fog-of-war entities need not exist locally.
                for(int i=0;i<roster.Length;i++)
                {
                    var u=roster[i];
                    int total=scoreEntries[i].total=ScoreTotalGold(u);
                    if(u.team=="A"){blue+=u.kills;blueGold+=total;}
                    if(u.team=="E"){red+=u.kills;redGold+=total;}
                }
                GUI.Label(new Rect(left,2,54,39),"PRTS",prLogo);
                DeployFill(new Rect(left,33,43,2),PrtsCyan);
                GUI.Label(new Rect(left+54,4,108,22),picking?"点选敌方头像":"实时战绩",prName);
                GUI.Label(new Rect(left+54,22,118,15),"COMBAT  /  REPORT",prSub);
                float mid=width*.5f;
                BattleLabel(new Rect(mid-66,2,49,37),scoreBlueKills.Get(blue),scoreHead,ScoreBlue);
                BattleLabel(new Rect(mid-17,2,34,37),"VS",prTab,ScoreMuted);
                BattleLabel(new Rect(mid+17,2,49,37),scoreRedKills.Get(red),scoreHead,ScoreRed);
                BattleLabel(new Rect(mid-176,2,103,37),scoreBlueWorth.Get(blueGold,"蓝方   ","  金"),scoreValue,ScoreBlue);
                BattleLabel(new Rect(mid+73,2,103,37),scoreRedWorth.Get(redGold,"红方   ","  金"),scoreValue,ScoreRed);
                float split=blueGold+redGold>0?320f*blueGold/(blueGold+redGold):160f;
                DeployFill(new Rect(mid-160,39,split,2),ScoreBlue);
                DeployFill(new Rect(mid-160+split,39,320-split,2),ScoreRed);
                DeployFill(new Rect(mid-1,37,2,6),Color.white);
                if(!touch)
                {
                    float right=left+w;
                    DeployFill(new Rect(right-126,12,33,18),PrtsPale);
                    DeployFill(new Rect(right-87,12,33,18),PrtsPale);
                    GUI.Label(new Rect(right-126,12,33,18),"Tab",prLight);
                    GUI.Label(new Rect(right-87,12,33,18),"Esc",prLight);
                    GUI.Label(new Rect(right-49,12,49,18),"收起战绩",prTab);
                }
            }
            // Keep all ten rows on a standard PC viewport, with a scroll fallback on short windows.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            string gear127=PointScore127(roster,viewport,w,heading,row);
#endif
            bool pickClick=picking && Event.current.type==EventType.MouseDown &&
                Event.current.button==0 && viewport.Contains(Event.current.mousePosition);
            scoreScroll=GUI.BeginScrollView(viewport,scoreScroll,new Rect(0,0,w,content),false,false,GUIStyle.none,GUIStyle.none);
            if(Event.current.type==EventType.Repaint || pickClick)
            {
                float y=0;
                for(int side=0;side<2;side++)
                {
                    bool blue=side==0;
                    string team=blue?"A":"E";
                    Color tint=blue?ScoreBlue:ScoreRed;
                    DeployFill(new Rect(0,y,w,heading),PanelNavy);
                    PrtsShade(new Rect(0,y,w*.38f,heading),new Color(tint.r,tint.g,tint.b,.34f),true);
                    DeployFill(new Rect(0,y,4,heading),tint);
                    GUI.Label(new Rect(12,y,88,heading),blue?"蓝方  /  BLUE":"红方  /  RED",prName);
                    BattleLabel(new Rect(w*.198f,y,w*.088f,heading),"等级 / 状态",prTab,ScoreMuted);
                    BattleLabel(new Rect(w*.29f,y,w*.17f,heading),"击杀   /   阵亡   /   助攻",prTab,ScoreMuted);
                    BattleLabel(new Rect(w*.46f,y,w*.066f,heading),"补刀",prTab,ScoreMuted);
                    BattleLabel(new Rect(w*.526f,y,w*.088f,heading),"源石锭",prTab,ScoreMuted);
                    BattleLabel(new Rect(w*.614f,y,w*.09f,heading),"总经济",prTab,BattleGold);
                    BattleLabel(new Rect(w*.71f,y,w*.28f,heading),"携带装备",prTab,ScoreMuted);
                    y+=heading;
                    for(int i=0;i<roster.Length;i++)
                    {
                        if(roster[i].team!=team)continue;
                        bool selectable=false;
                        selectable=picking && RosterTarget52(picker,roster[i]);
                        if(selectable && pickClick && new Rect(0,y,w*.71f,row).Contains(Event.current.mousePosition))
                        {
                            Event.current.Use();
                            var order=RosterOrder52(picker,roster,roster[i].id);
                            SwitchPanel(BattlePanel.None);
                            if(order!=null)Order(order);
                        }
                        if(!pickClick)DrawPrtsScoreEntry(roster[i],ref scoreEntries[i],w,y,row,tint,selectable);
                        y+=row;
                    }
                    y+=7;
                }
            }
            GUI.EndScrollView();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Hover127(gear127,width,height,false);
#endif
        }

        string LiveScoreOperatorName(string hero)
        {
            // The selectable battle catalog omits locked trial opponents.
            // Resolve names from public presentation data without unlocking them.
            var name=BattleHero(hero)?.name;
            if(!string.IsNullOrEmpty(name) && name!=hero)return name;
            if(frontCatalog?.heroes!=null)
                foreach(var h in frontCatalog.heroes)
                    if(h.id==hero && !string.IsNullOrEmpty(h.name))return h.name;
            return hero=="duke234"?"血魔大君":hero=="theresis"?"特雷西斯":"干员";
        }

        void DrawPrtsScoreEntry(Unit u,ref ScoreEntry entry,float w,float y,float row,Color tint,bool selectable)
        {
            bool self=u.id==LocalId;
            Color color=self || selectable?LayoutAccent:u.alive?LayoutInk:LayoutSub;
            DeployFill(new Rect(0,y,w,row-1),self?LayoutTile:LayoutPaper);
            DeployFill(new Rect(0,y,2,row-1),self?BattleGold:tint);
            float size=Mathf.Min(48,row-4);
            var portrait=new Rect(7,y+(row-size)*.5f,size,size);
            DeployFill(portrait,PrtsGrey);
            var avatar=media.VisibleIcon(u.hero);
            if(avatar==null && RosterHero(u.hero) is ContentEntry hero)
                operatorPortraits.TryGetValue(hero.art??hero.id,out avatar);
            if(avatar==null)DrawMark(portrait,Mark.Squad,ScoreMuted);
            if(avatar!=null)GUI.DrawTexture(portrait,avatar,ScaleMode.ScaleAndCrop);
            DrawRespawn257E(portrait,u,tint);
            float label=portrait.xMax+6;
            BattleLabel(new Rect(label,y,w*.198f-label,self ? row-12 : row),LiveScoreOperatorName(u.hero),prName,color);
            if(self)
            {
                var tag=new Rect(label,y+(row-12)*.5f+7,22,11);
                DeployFill(tag,BattleGold);
                GUI.Label(tag,"YOU",scoreTag);
            }
            BattleLabel(new Rect(w*.198f,y,w*.088f,row*.5f+2),entry.level.Get(u.level,"Lv."),prTab,color);
            BattleLabel(new Rect(w*.198f,y+row*.5f-2,w*.088f,row*.5f+2),u.alive?"存活":"阵亡",scoreCaption,u.alive?LayoutAccent:LayoutDanger);
            BattleLabel(new Rect(w*.29f,y,w*.058f,row),entry.kills.Get(u.kills),scoreValue,color);
            BattleLabel(new Rect(w*.345f,y,w*.06f,row),entry.deaths.Get(u.deaths),scoreValue,LayoutSub);
            BattleLabel(new Rect(w*.402f,y,w*.058f,row),entry.assists.Get(u.assists),scoreValue,color);
            BattleLabel(new Rect(w*.46f,y,w*.066f,row),entry.cs.Get(u.cs),scoreValue,color);
            BattleLabel(new Rect(w*.526f,y,w*.088f,row),entry.gold.Get((int)u.gold),scoreValue,color);
            var worth=new Rect(w*.614f,y,w*.09f,row);
            if(u.bounty1953.Shown>0)ScoreWorth35(worth,u);
            else BattleLabel(worth,entry.worth.Get(entry.total),scoreValue,LayoutAccent);
            int slots=Mathf.Max(6,u.items?.Length??0);
            float pitch=Mathf.Min(row,w*.28f/slots);
            float iconSize=pitch-4;
            for(int i=0;i<slots;i++)
            {
                var tile=new Rect(w*.85f+pitch*(i-slots*.5f)+2,y+(row-iconSize)*.5f,iconSize,iconSize);
                DeployFill(tile,PrtsBlack);
                if(u.items==null || i>=u.items.Length || string.IsNullOrEmpty(u.items[i]))continue;
                var icon=media.VisibleIcon(u.items[i]);
                if(icon!=null)GUI.DrawTexture(tile,icon,ScaleMode.ScaleToFit);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                else if(Item127(u.items[i]) is EquipmentBook127.Page info)
                    BattleLabel(tile,info.name.Substring(0,1),prTab,Color.white);
#endif
            }
        }
    }
}
