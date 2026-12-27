using System;
using UnityEngine;

namespace AshLan
{
    [Serializable] public struct EmoteStamp
    {
        public int id,seq;
        public float start,end;
    }
    public partial class Unit
    {
        public EmoteStamp emote001;
        public float emote001ReadyAt;
    }

    internal static class EmoteArt
    {
        static readonly Texture2D[] icons=new Texture2D[6];
        static readonly ResourceRequest[] jobs=new ResourceRequest[6];
        internal static void Warm(System.Collections.Generic.List<ResourceRequest> pending)
        {
            for(int i=0;i<icons.Length;i++)
            {
                if(icons[i])continue;
                jobs[i]??=Resources.LoadAsync<Texture2D>("BattleEmotes/"+i);
                pending?.Add(jobs[i]);
            }
        }
        internal static Texture2D Read(int id)
        {
            if((uint)id>=icons.Length)return null;
            if(jobs[id]!=null)
            {
                if(!jobs[id].isDone)return null;
                icons[id]=jobs[id].asset as Texture2D;
                jobs[id]=null;
            }
            if(!icons[id])icons[id]=Resources.Load<Texture2D>("BattleEmotes/"+id);
            return icons[id];
        }
    }

    public sealed partial class LanClient
    {
        bool emoteOpen;
        float emotePendingUntil;
        static readonly Color SignalMint=new Color32(117,246,215,255);
        static readonly string[] emoteSeconds={"","1","2","3","4","5"};
        static Rect EmoteTab(Rect mini)
        {
            var plus=MobileBattleLayout.ZoomButton(mini);
            return new Rect(plus.x,plus.yMax+5,33,33);
        }
        static Rect EmoteGrid(Rect tab)=>new Rect(tab.xMax+5,tab.y,154,106);
        static Rect EmoteChoice(Rect panel,int id)=>new Rect(panel.x+7+48*(id%3),panel.y+7+48*(id/3),44,44);

        bool EmoteHit(Rect mini,Vector2 cursor)
        {
            if(TouchInterface || (Application.platform!=RuntimePlatform.WindowsPlayer && !Application.isEditor))return false;
            var tab=EmoteTab(mini);
            return tab.Contains(cursor) || emoteOpen && EmoteGrid(tab).Contains(cursor);
        }

        bool EmoteReady(Unit me)=>me!=null && me.alive && me.emote001ReadyAt<=localView.time &&
            Time.unscaledTime>=emotePendingUntil && nativeRoom?.Reconnecting!=true;

        bool PressEmote(Rect mini,Unit me,Vector2 point,int button)
        {
            if(!EmoteHit(mini,point)){emoteOpen=false;return false;}
            var tab=EmoteTab(mini);
            if(button!=0 || !EmoteReady(me)){emoteOpen=false;return true;}
            if(tab.Contains(point)){emoteOpen=!emoteOpen;return true;}
            for(int i=0;i<6;i++)
            {
                if(!EmoteChoice(EmoteGrid(tab),i).Contains(point))continue;
                emoteOpen=false;
                // Bridge one network round trip only. The match owns the actual cooldown.
                emotePendingUntil=Time.unscaledTime+.35f;
                Order(new BattleOrder{type="emote001",id=i.ToString()});
                break;
            }
            return true;
        }

        void DrawEmotes(Rect mini,Unit me)
        {
            if(Event.current.type!=EventType.Repaint || TouchInterface || me==null)return;
            var saved=GUI.color;
            GUI.color=Color.white;
            var tab=EmoteTab(mini);
            var pointer=Event.current.mousePosition;
            bool ready=EmoteReady(me);
            if(!ready)emoteOpen=false;
            var edge=ready && (tab.Contains(pointer)||emoteOpen)?SignalMint:DockEdge;
            Glass(tab,DockInk,8);
            var icon=EmoteArt.Read(0);
            if(icon)GUI.DrawTexture(new Rect(tab.x+4,tab.y+4,25,25),icon,ScaleMode.ScaleToFit,true,0,Color.white,0,5);
            if(!ready)
            {
                Glass(tab,new Color32(1,12,19,195),8);
                float left=me.emote001ReadyAt-localView.time;
                if(left>0)
                {
                    BattleLabel(tab,emoteSeconds[Mathf.Clamp(Mathf.CeilToInt(left),1,5)],dockTime,Color.white);
                    Glass(new Rect(tab.x+4,tab.yMax-4,25*Mathf.Clamp01(1-left/5f),2),SignalMint,1);
                }
            }
            Glass(tab,edge,8,1);
            if(emoteOpen)
            {
                var panel=EmoteGrid(tab);
                Glass(panel,new Color32(10,21,28,247),8);
                Glass(panel,DockEdge,8,1);
                for(int i=0;i<6;i++)
                {
                    var tile=EmoteChoice(panel,i);
                    bool hover=tile.Contains(pointer);
                    var face=EmoteArt.Read(i);
                    if(face)GUI.DrawTexture(tile,face,ScaleMode.ScaleToFit,true,0,Color.white,0,5);
                    Glass(tile,hover?SignalMint:DockLine,5,hover?2:1);
                }
            }
            GUI.color=saved;
        }
    }

    public sealed partial class Battlefield
    {
        // Only visible actors with a placed nameplate may show a bubble.
        // Reserve the space after health bars and before floating damage.
        void DrawEmoteBubbles(Rect area,float scale)
        {
            if(Event.current.type!=EventType.Repaint || !string.IsNullOrEmpty(current.winner))return;
            foreach(var plate in hudPlates)
            {
                if(!plate.hero || plate.bounds.width<=0)continue;
                var unit=plate.actor.unit;
                var emote=unit.emote001;
                if(emote.seq<=0 || !unit.alive || !seen.Contains(unit.id) || !plate.actor.root.activeSelf ||
                    emote.start>current.time || current.time>=emote.end)continue;
                var icon=EmoteArt.Read(emote.id);
                if(!icon)continue;
                float size=42*scale;
                var desired=new Rect(plate.bounds.center.x-size*.5f,plate.bounds.y-4*scale-size,size,size);
                if(!FindHudSpace(area,desired,scale,occupiedHud,out var pos) ||
                    (pos.center-desired.center).sqrMagnitude>size*size*1.7f)continue;
                occupiedHud.Add(pos);
                float t=current.time+lastAnimatedElapsed;
                var alpha=Mathf.Clamp01((emote.end-t)*6);
                var tint=GUI.color;
                GUI.color=Color.white;
                GUI.DrawTexture(pos,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.02f,.08f,.1f,.92f*alpha),0,7*scale);
                var tile=new Rect(pos.x+2*scale,pos.y+2*scale,size-4*scale,size-4*scale);
                GUI.DrawTexture(tile,icon,ScaleMode.ScaleToFit,true,0,new Color(1,1,1,alpha),0,5*scale);
                GUI.DrawTexture(pos,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.39f,.96f,.82f,.68f*alpha),scale,7*scale);
                GUI.color=tint;
            }
        }
    }
}
