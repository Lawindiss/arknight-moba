#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color ScoreBlue = new Color32(58,199,248,255);
        static readonly Color ScoreRed = new Color32(255,108,91,255);
        static readonly Color ScoreMuted = new Color32(190,201,210,255);
        GUIStyle scoreHead, scoreValue, scoreCaption;
        struct ScoreEntry
        {
            public NumberCaption level,kills,deaths,assists,cs,gold,worth;
            public int total;
        }
        ScoreEntry[] scoreEntries = new ScoreEntry[10];
        NumberCaption scoreBlueKills,scoreRedKills,scoreBlueWorth,scoreRedWorth;

        void DrawPrtsScoreboard(float width,float height)
        {
            InitPrts();
            if(scoreHead==null)
            {
                scoreHead=TerminalText(21,Color.white,true,TextAnchor.MiddleCenter);
                scoreValue=TerminalText(12,Color.white,true,TextAnchor.MiddleCenter);
                scoreCaption=TerminalText(10,Color.white,false,TextAnchor.MiddleCenter);
            }

            var roster=localView.roster??Array.Empty<Unit>();
            bool finished=!string.IsNullOrEmpty(localView.winner);
            var picker=RosterPicker52();
            float w=Mathf.Min(940,width-24);
            float left=(width-w)*.5f;
            float available=height-93;
            float heading=roster.Length>6?23:32;
            float row=Mathf.Clamp(Mathf.Floor((available-2*heading-7)/Mathf.Max(1,roster.Length)),29,68);
            float content=2*heading+7+roster.Length*row;
            float top=85+Mathf.Max(0,(available-content)*.5f);
            var viewport=new Rect(left,top,w,Mathf.Min(available,content));
            if(content>available)w-=20;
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
                DeployFill(new Rect(0,34,width,height-34),PrtsBlack);
                PrtsShade(new Rect(0,34,width,height-34),new Color32(50,59,64,130));
                GUI.Label(new Rect(left,36,54,39),"PRTS",prLogo);
                DeployFill(new Rect(left,67,43,2),PrtsCyan);
                GUI.Label(new Rect(left+54,38,108,22),finished?"作战结算":picker?.hero=="exusiai"?"点选友方头像":picker!=null?"点选敌方头像":"实时战绩",prName);
                GUI.Label(new Rect(left+54,56,118,15),"COMBAT  /  REPORT",prSub);
                float mid=width*.5f;
                BattleLabel(new Rect(mid-66,36,49,37),scoreBlueKills.Get(blue),scoreHead,ScoreBlue);
                BattleLabel(new Rect(mid-17,36,34,37),"VS",prTab,ScoreMuted);
                BattleLabel(new Rect(mid+17,36,49,37),scoreRedKills.Get(red),scoreHead,ScoreRed);
                BattleLabel(new Rect(mid-176,36,103,37),scoreBlueWorth.Get(blueGold,"蓝方   ","  金"),scoreValue,ScoreBlue);
                BattleLabel(new Rect(mid+73,36,103,37),scoreRedWorth.Get(redGold,"红方   ","  金"),scoreValue,ScoreRed);
                float split=blueGold+redGold>0?320f*blueGold/(blueGold+redGold):160f;
                DeployFill(new Rect(mid-160,73,split,2),ScoreBlue);
                DeployFill(new Rect(mid-160+split,73,320-split,2),ScoreRed);
                DeployFill(new Rect(mid-1,71,2,6),Color.white);
                if(!finished)
                {
                    float right=left+w;
                    DeployFill(new Rect(right-126,46,33,18),PrtsPale);
                    DeployFill(new Rect(right-87,46,33,18),PrtsPale);
                    GUI.Label(new Rect(right-126,46,33,18),"Tab",prLight);
                    GUI.Label(new Rect(right-87,46,33,18),"Esc",prLight);
                    GUI.Label(new Rect(right-49,46,49,18),"收起战绩",prTab);
                }
            }
            // Keep all ten rows on a standard PC viewport, with a scroll fallback on short windows.
            #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            string gear127=PointScore127(roster,viewport,w,heading,row);
#endif
            RosterPress52(picker,viewport,w*.198f,heading,row);
            scoreScroll=GUI.BeginScrollView(viewport,scoreScroll,new Rect(0,0,w,content));
            if(Event.current.type==EventType.Repaint)
            {
                float y=0;
                for(int side=0;side<2;side++)
                {
                    bool blue=side==0;
                    string team=blue?"A":"E";
                    Color tint=blue?ScoreBlue:ScoreRed;
                    DeployFill(new Rect(0,y,w,heading),PrtsGrey);
                    PrtsShade(new Rect(0,y,w*.38f,heading),new Color(tint.r,tint.g,tint.b,.34f),true);
                    DeployFill(new Rect(0,y,4,heading),tint);
                    GUI.Label(new Rect(12,y,88,heading),blue?"蓝方  /  BLUE":"红方  /  RED",prName);
                    BattleLabel(new Rect(w*.198f,y,w*.088f,heading),"等级 / 状态",prTab,ScoreMuted);
                    BattleLabel(new Rect(w*.29f,y,w*.17f,heading),"击杀   /   阵亡   /   助攻",prTab,ScoreMuted);
                    BattleLabel(new Rect(w*.46f,y,w*.066f,heading),"补刀",prTab,ScoreMuted);
                    BattleLabel(new Rect(w*.526f,y,w*.088f,heading),"龙门币",prTab,ScoreMuted);
                    BattleLabel(new Rect(w*.614f,y,w*.09f,heading),"总经济",prTab,BattleGold);
                    BattleLabel(new Rect(w*.71f,y,w*.28f,heading),"携带装备",prTab,ScoreMuted);
                    y+=heading;
                    for(int i=0;i<roster.Length;i++)
                    {
                        if(roster[i].team!=team)continue;
                        DrawPrtsScoreEntry(roster[i],ref scoreEntries[i],w,y,row,tint,SelectableRow53(picker,roster[i]));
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

        string ScoreOperatorName(string hero)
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
            Color color=self?BattleGold:selectable?PrtsCyan:u.alive?Color.white:ScoreMuted;
            DeployFill(new Rect(0,y,w,row-1),self?new Color32(66,58,41,255):new Color32(34,39,44,255));
            DeployFill(new Rect(0,y,2,row-1),self?BattleGold:tint);
            float size=Mathf.Min(48,row-4);
            var portrait=new Rect(7,y+(row-size)*.5f,size,size);
            DeployFill(portrait,PrtsGrey);
            var avatar=media.VisibleIcon(u.hero);
            if(avatar!=null)GUI.DrawTexture(portrait,avatar,ScaleMode.ScaleAndCrop);
            DrawRespawn257E(portrait,u,tint);
            float label=portrait.xMax+6;
            BattleLabel(new Rect(label,y,w*.198f-label,self ? row-12 : row),ScoreOperatorName(u.hero),prName,color);
            if(self)
            {
                var tag=new Rect(label,y+(row-12)*.5f+7,22,11);
                DeployFill(tag,BattleGold);
                GUI.Label(tag,"YOU",prTag);
            }
            BattleLabel(new Rect(w*.198f,y,w*.088f,row*.5f+2),entry.level.Get(u.level,"Lv."),prTab,color);
            BattleLabel(new Rect(w*.198f,y+row*.5f-2,w*.088f,row*.5f+2),u.alive?"存活":"阵亡",scoreCaption,u.alive?BattleBlue:BattleRed);
            BattleLabel(new Rect(w*.29f,y,w*.058f,row),entry.kills.Get(u.kills),scoreValue,color);
            BattleLabel(new Rect(w*.345f,y,w*.06f,row),entry.deaths.Get(u.deaths),scoreValue,ScoreMuted);
            BattleLabel(new Rect(w*.402f,y,w*.058f,row),entry.assists.Get(u.assists),scoreValue,color);
            BattleLabel(new Rect(w*.46f,y,w*.066f,row),entry.cs.Get(u.cs),scoreValue,color);
            BattleLabel(new Rect(w*.526f,y,w*.088f,row),entry.gold.Get((int)u.gold),scoreValue,color);
            ScoreWorth35(new Rect(w*.614f,y,w*.09f,row),u,entry.worth.Get(entry.total),scoreValue,BattleGold);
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
#endif
