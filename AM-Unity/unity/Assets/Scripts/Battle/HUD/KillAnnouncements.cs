using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    [Serializable] public sealed class KillStats
    {
        public bool first,shutdown,ace;
        public int multi,streak;
    }

    // The public amount is rounded by the host. The actual kill payout can differ.
    [Serializable] public struct Bounty35
    {
        public int @base,bonus,total,display;
        bool Valid => @base>0 && bonus>0 && bonus<=700 && total==(long)@base+bonus;
        internal int Shown => Valid && display>=150 && display<=bonus ? display : 0;
        internal static int Reward(CombatEvent hit) =>
            hit?.type=="heroKill36" && !hit.execution170 && hit.bounty1953.Valid ? hit.bounty1953.bonus : 0;
        internal string Score(string worth) => Shown==0 ? worth : worth+"\n+"+Shown+" 赏金";
    }

    public partial class Unit { public Bounty35 bounty1953; }
    public partial class CombatEvent
    {
        public Bounty35 bounty1953;
        public string killerHero,killerKind,victimHero,team;
        public bool execution170;
        public KillStats kill163;
    }

    sealed partial class BattleMedia
    {
        internal sealed class Announcement
        {
            public CombatEvent hit;
            public string title;
            public bool ally,personal;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            internal LanClient.MedalCaption medal;
#endif
        }

        internal readonly List<Announcement> eliminations=new List<Announcement>(4);
        float lastEliminationTone=float.NegativeInfinity;
        static readonly string[] multiTitles={"","","双杀","三杀","四杀","五杀"};

        void RecordElimination(CombatEvent hit,string self,Snapshot view)
        {
            if(hit.victimHero=="trainingDummy176" || hit.killerHero=="trainingDummy176")return;
            string team=listener?.team;
            if(team==null && view.roster!=null)
                foreach(var slot in view.roster)if(slot.id==self){team=slot.team;break;}
            bool mine=hit.from==self,down=hit.to==self,ally=mine || hit.team==team;
            var stats=hit.kill163;
            int multi=Mathf.Clamp(stats?.multi??0,0,5);
            string title;
            if(hit.execution170)title="处决";
            else if(multi>=2)title=multiTitles[multi];
            else if(stats?.first==true)title="首杀";
            else if(stats?.shutdown==true)title="终结连胜";
            else if(mine)title="你击败了敌人";
            else if(down)title="你已阵亡";
            else if(ally)title="我方击败敌人";
            else title="我方英雄阵亡";
            if(stats?.ace==true)title+=ally?"  ·  敌方团灭":"  ·  我方团灭";
            else if(stats?.streak>=3 && multi<2 && !stats.shutdown)title+="  ·  "+stats.streak+" 连胜";
            if(eliminations.Count==4)eliminations.RemoveAt(0);
            eliminations.Add(new Announcement{hit=hit,title=title,personal=mine||down,ally=ally});

            // Keep the short musical cue, once per burst of simultaneous kills.
            #if UNITY_STANDALONE_WIN
            if(BattleLevel<=0)return;
            #endif
            if(clock-lastEliminationTone<.45f)return;
            var tone=Clip(ally?"Audio/VictoryTone":"Audio/DefeatTone");
            if(tone==null)return;
            source.PlayOneShot(tone,(mine || down) ? .82f : .65f);
            lastEliminationTone=clock;
        }

        void ExpireEliminations()
        {
            while(eliminations.Count>0 && clock-eliminations[0].hit.time>4.2f)eliminations.RemoveAt(0);
        }
    }

    public sealed partial class LanClient
    {
        GUIStyle killTitle,killDetail,killBounty;
        string KillActorName(string hero,string id,string kind=null)
        {
            if(id==LocalId)return "你";
            if(kind=="tower")return "防御塔";
            if(kind=="base")return "基地";
            if(kind=="minion")return "小兵";
            if(kind=="camp" || kind=="crab")return "野怪";
            return BattleHero(hero)?.name??"英雄";
        }

        void DrawKillPortrait(Rect tile,string hero,Color edge)
        {
            var icon=media.VisibleIcon(hero);
            if(icon==null)return;
            Glass(tile,edge,5);
            tile=new Rect(tile.x+1.5f,tile.y+1.5f,tile.width-3,tile.height-3);
            Glass(tile,DockInk,4);
            GUI.DrawTexture(tile,icon,ScaleMode.ScaleAndCrop,true,0,Color.white,0,3);
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        // The battlefield draws before the announcements. Reserve the animated
        // headline and the actual number of feed rows for plates, hits and gold.
        void ReserveEliminations29(Rect area)
        {
            battlefield.BannerArea29=battlefield.FeedArea29=default;
            if(TouchInterface || media==null || media.eliminations.Count==0)return;
            if (medalSheet != null && !TouchInterface)
            {
                var placement = PlaceMedals(area);
                battlefield.BannerArea29 = placement.banner;
                battlefield.FeedArea29 = placement.feed;
                return;
            }
            int rows=0;
            bool banner=false;
            foreach(var entry in media.eliminations)
            {
                float elapsed=localView.time-entry.hit.time;
                if(elapsed<0 || elapsed>=4.2f)continue;
                if(!banner && elapsed<2.8f)banner=true;
                else rows++;
            }
            if(banner)battlefield.BannerArea29=new Rect(area.center.x-144,area.y+8,288,70);
            if(rows>0)battlefield.FeedArea29=new Rect(area.xMax-180,area.y+(localView.hexMode?69:10),174,26*rows+2);
        }
#endif

        void DrawEliminations(Rect area)
        {
            if(Event.current.type!=EventType.Repaint || media==null || media.eliminations.Count==0)return;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (medalSheet != null && !TouchInterface) { DrawMedals(area); return; }
#endif
            if(killTitle==null)
            {
                killTitle=TerminalText(16,Color.white,true,TextAnchor.MiddleCenter);
                killDetail=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
            }
            var banner=media.eliminations[media.eliminations.Count-1];
            float y=area.y+(TouchInterface?48:45);
            float feedRight=TouchInterface ? MobileBattleLayout.SignalButton(area).xMin-6 : area.xMax-8;
            if(TouchInterface && feedRight-170<area.center.x+146)y=area.y+110;
            for(int i=media.eliminations.Count-1;i>=0;i--)
            {
                var entry=media.eliminations[i];
                if(entry.personal && localView.time-entry.hit.time<2.8f){banner=entry;break;}
            }
            var prior=GUI.color;
            for(int i=media.eliminations.Count-1;i>=0;i--)
            {
                var entry=media.eliminations[i];
                var hit=entry.hit;
                float age=localView.time-hit.time;
                if(age<0 || age>=4.2f)continue;
                var edge=entry.ally?(hit.from==LocalId?BattleGold:DockMint):BattleRed;
                string from=KillActorName(hit.killerHero,hit.from,hit.killerKind);
                string to=KillActorName(hit.victimHero,hit.to);
                int reward=Bounty35.Reward(hit);
                if(entry==banner && age<2.8f)
                {
                    float intro=Mathf.Clamp01(age/.18f);
                    GUI.color=new Color(1,1,1,Mathf.Clamp01((2.8f-age)*4));
                    var panel=new Rect(area.center.x-140,area.y+(TouchInterface?50:19)-7*(1-intro)*(1-intro),280,54);
                    Glass(new Rect(panel.x-2,panel.y-2,panel.width+4,58),new Color(edge.r,edge.g,edge.b,.24f),9);
                    Glass(panel,BattlePaper,7);
                    Glass(panel,edge,7,1);
                    Glass(new Rect(panel.center.x-42,panel.y,84,2),edge,1);
                    DrawKillPortrait(new Rect(panel.x+6,panel.y+6,42,42),hit.killerHero,edge);
                    DrawKillPortrait(new Rect(panel.xMax-48,panel.y+6,42,42),hit.victimHero,entry.ally?BattleRed:DockMint);
                    BattleLabel(new Rect(panel.x+49,panel.y+4,182,24),reward==0 ? entry.title : entry.title+"  ·  赏金 +"+reward,
                        reward==0 ? killTitle : killDetail,edge);
                    BattleLabel(new Rect(panel.x+49,panel.y+28,182,20),from+"  击败  "+to,killDetail,BattleWhite);
                    continue;
                }
                GUI.color=new Color(1,1,1,Mathf.Clamp01((4.2f-age)*4));
                var row=new Rect(feedRight-170,y,170,23);
                if(TouchInterface && battlefield?.Portraits.HudLayout is MobileBattleLayout hud)
                {
                    // Keep the feed clear of occupied portrait lock buttons during a fight.
                    for(int slot=0;slot<Battlefield.PortraitTargets.Capacity;slot++)
                    {
                        if(battlefield.Portraits[slot]==null)continue;
                        var tile=hud.Portrait(slot);
                        if(row.Overlaps(tile))row.y=tile.yMax+4;
                    }
                }
                Glass(row,DockInk,3);
                Glass(new Rect(row.x,row.y,3,23),edge,1);
                if(reward>0)
                {
                    if(killBounty==null)killBounty=new GUIStyle(killDetail){fontSize=9};
                    BattleLabel(row,from+"击败"+to+"  +"+reward,killBounty,edge);
                }
                else BattleLabel(row,from+"  击败  "+to,killDetail,edge);
                y=row.yMax+3;
            }
            GUI.color=prior;
        }
    }
}

