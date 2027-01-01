using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    [Serializable] public sealed class NeutralShot163
    {
#if UNITY_STANDALONE_WIN
        public float speed,traveled,range;
        public string id;
#endif
        public string owner, element;
        public float x, z, dx, dz;
    }

    [Serializable] public sealed class NeutralZone163
    {
        public string owner, role;
        public float x, z, r, at, end;
#if UNITY_STANDALONE_WIN
        public bool intercepted258;
#endif
        public bool hit;
    }

    [Serializable] public sealed class ObjectiveClock
    {
        public string epic;
        public float remaining;
        public bool alive;
    }

    [Serializable] public sealed class JungleView163
    {
        public NeutralShot163[] shots;
        public NeutralZone163[] zones;
        public ObjectiveClock[] timers;
    }

    [Serializable] public sealed class NeutralCast170
    {
#if UNITY_STANDALONE_WIN
        public bool epic258;
        public string skill258;
        public string[] marked258;
#endif
        public int seq;
        public string role, action, animation, shape;
        public float started, end, duration, hit, x, z, dx, dz, tx, tz, range, width, radius, angle;
    }

    [Serializable] public sealed class CampTimer
    {
        public float x,z;
        public int seconds;
        public string kind;
    }

    public partial class Snapshot { public JungleView163 jungle163; public CampTimer[] campTimers163; }
    [Serializable] public sealed class CampLeash
    {
        public float x,z,r,patience,remaining;
        public bool engaged,losing,returning,nearEdge;
    }

    public partial class Unit { public NeutralCast170 nativeCast170; public CampLeash leash170; }
    public partial class CombatEvent
    {
        public string role, animation, element;
        public float duration;
        public string[] ids;
    }

    public sealed partial class Battlefield
    {
        readonly BattleEffectPool leashPool;
        readonly Func<float,float,float> leashHeight;
        readonly List<SkillBoundary> leashShapes=new List<SkillBoundary>();

        static bool LeashWarning(CampLeash leash)=>leash?.engaged==true && !leash.returning && (leash.nearEdge || leash.losing);

        // Tie the pulse to the simulation clock so it freezes during pause and replays.
        static float LeashPulse(CampLeash leash)
        {
            if(!leash.losing)return 0;
            if(leash.remaining>1.2f)return .35f;
            return .75f+.25f*Mathf.Cos(leash.remaining*4*Mathf.PI);
        }

        static Color LeashColor(CampLeash leash)
        {
            if(leash.returning)return new Color32(97,246,186,210);
            if(leash.losing)return leash.remaining<=1.2f?new Color32(255,61,52,255):new Color32(255,123,39,255);
            if(leash.nearEdge)return new Color32(255,145,53,255);
            return new Color32(255,219,115,leash.engaged?(byte)220:(byte)125);
        }

        void SyncLeashes(Snapshot view,Unit me)
        {
            leashPool.Begin();
            int count=0;
            CampLeash preview=null;
            float nearest=14*14;
            foreach(var unit in view.units)
            {
                var leash=unit.leash170;
                if(!unit.alive || leash==null || leash.r<=0)continue;
                if(leash.engaged || leash.returning)DrawBoundary(leash);
                else if(me!=null && me.alive)
                {
                    float dx=me.x-unit.x,dz=me.z-unit.z,d=dx*dx+dz*dz;
                    if(d<nearest){nearest=d;preview=leash;}
                }
            }
            if(count==0 && preview!=null)DrawBoundary(preview);
            leashPool.End();

            void DrawBoundary(CampLeash leash)
            {
                if(count==leashShapes.Count)leashShapes.Add(new SkillBoundary());
                var center=new Vector3(leash.x,Height(leash.x,leash.z),leash.z);
                leashShapes[count++].DrawLeash(leashPool,center,leash.r,leashHeight,LeashColor(leash),LeashPulse(leash));
            }
        }

        static Color NeutralColor(string element)
        {
            switch (element)
            {
                case "electric": return new Color(.76f,.49f,1f);
                case "fire": return new Color(1f,.37f,.16f);
                case "water": return new Color(.23f,.87f,.56f);
                case "ice": return new Color(.34f,.79f,1f);
                case "earth": return new Color(1f,.79f,.24f);
                default: return new Color(.84f,.74f,.99f);
            }
        }

        void DrawNeutralEffects(Rect viewport, Snapshot snapshot)
        {
            var jungle=snapshot.jungle163;
            if(jungle==null) return;
            var area=new Rect(0,0,viewport.width,viewport.height);
            Color previous=GUI.color;
            GUI.BeginGroup(viewport);
            foreach(var u in snapshot.units ?? Array.Empty<Unit>())
            {
                var cast=u.nativeCast170;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(cast?.epic258==true && epicFx258!=null && offlinePresentation257)continue;
#endif
                if(u.alive && cast!=null && cast.seq>0 && snapshot.time>=cast.started && snapshot.time<cast.started+cast.hit)
                    NeutralWarning(area,cast,snapshot.time);
            }
            foreach(var zone in jungle.zones ?? Array.Empty<NeutralZone163>())
            {
                if(zone.hit || zone.r<=0 || snapshot.time>=zone.at) continue;
                NeutralArc(area,new Vector3(zone.x,0,zone.z),Vector3.forward,zone.r,360f,new Color(.86f,.72f,.97f,.78f));
            }
            foreach(var shot in jungle.shots ?? Array.Empty<NeutralShot163>())
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(offlinePresentation257 && epicFx258!=null && shot.speed>0 && shot.id!=null)continue;
#endif
                var head=ScreenPoint(area,shot.x,3.2f,shot.z);
                var tail=ScreenPoint(area,shot.x-1.85f*shot.dx,3.2f,shot.z-1.85f*shot.dz);
                var tint=NeutralColor(shot.element);
                float size=Mathf.Clamp(Vector2.Distance(head,ScreenPoint(area,shot.x+.7f,3.2f,shot.z)),2.5f,15f);
                for(int i=3;i>=0;i--)
                {
                    var pos=Vector2.Lerp(head,tail,i/3f);
                    float radius=size*(1.05f-i*.17f);
                    var glow=tint; glow.a=.90f-i*.19f;
                    NeutralOrb(pos,radius,glow);
                }
                NeutralOrb(head,size*.43f,Color.white);
            }
            foreach(var e in snapshot.events ?? Array.Empty<CombatEvent>())
            {
                float age=snapshot.time-e.time;
                if(age<0 || age>.32f) continue;
                if(e.type=="neutralImpact163")
                {
                    // Impact events lack a victim ID. Only reveal them at a visible recipient.
                    var units=snapshot.units ?? Array.Empty<Unit>();
                    foreach(var u in units)
                    {
                        if((u.team!="A" && u.team!="E") || (u.kind!="hero" && u.kind!="minion" &&
                           u.kind!="construct" && u.kind!="sentry" && u.kind!="theresisClone")) continue;
                        float dx=u.x-e.x, dz=u.z-e.z;
                        if(dx*dx+dz*dz>4) continue;
                        var color=NeutralColor(e.element); color.a=1-age/.32f;
                        NeutralArc(area,new Vector3(e.x,0,e.z),Vector3.forward,.7f+4.4f*age,360f,color);
                        break;
                    }
                }
                else if(e.type=="neutralChain163" && e.ids!=null && age<.18f)
                {
                    for(int i=1;i<e.ids.Length;i++)
                    {
                        if(!actors.TryGetValue(e.ids[i-1],out var a) || !actors.TryGetValue(e.ids[i],out var b)) continue;
                        var p=ScreenPoint(area,a.unit.x,2.8f,a.unit.z);
                        var q=ScreenPoint(area,b.unit.x,2.8f,b.unit.z);
                        var mid=ScreenPoint(area,(a.unit.x+b.unit.x)*.5f+.6f,3.5f,(a.unit.z+b.unit.z)*.5f-.4f);
                        var color=NeutralColor("electric"); color.a=1-age/.18f;
                        NeutralStroke(p,mid,color); NeutralStroke(mid,q,color);
                    }
                }
            }
            GUI.EndGroup();
            GUI.color=previous;
        }

        static void NeutralOrb(Vector2 center,float radius,Color color)
        {
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(center.x-radius,center.y-radius,radius*2,radius*2),
                Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }

        static void NeutralStroke(Vector2 a,Vector2 b,Color color) => Outline(a,b,color,2);

        void NeutralWarning(Rect area, NeutralCast170 cast,float time)
        {
            float progress=Mathf.Clamp01((time-cast.started)/Mathf.Max(.01f,cast.hit));
            var tint=Color.Lerp(new Color(.97f,.75f,.40f,.55f),new Color(1f,.36f,.20f,.94f),progress);
            var origin=new Vector3(cast.x,0,cast.z);
            var direction=new Vector3(cast.dx,0,cast.dz).normalized;
            switch(cast.shape)
            {
                case "cone":
                    NeutralArc(area,origin,direction,cast.range,cast.angle*Mathf.Rad2Deg,tint);
                    break;
                case "line":
                    var across=new Vector3(-direction.z,0,direction.x)*cast.width*.5f;
                    var end=origin+direction*cast.range;
                    Outline(area,origin-across,end-across,tint); Outline(area,end-across,end+across,tint);
                    Outline(area,end+across,origin+across,tint); Outline(area,origin+across,origin-across,tint);
                    break;
                case "disc":
                    NeutralArc(area,new Vector3(cast.tx,0,cast.tz),Vector3.forward,cast.radius,360,tint);
                    break;
            }
        }

        void NeutralArc(Rect area,Vector3 center,Vector3 forward,float radius,float degrees,Color tint)
        {
            if(radius<=0 || degrees<=0) return;
            int segments=Mathf.Clamp(Mathf.CeilToInt(degrees/10),4,36);
            var first=center+Quaternion.AngleAxis(-degrees*.5f,Vector3.up)*forward*radius;
            var firstScreen=ScreenPoint(area,first.x,.15f,first.z);
            var previous=firstScreen;
            for(int i=1;i<=segments;i++)
            {
                var point=center+Quaternion.AngleAxis(degrees*(i/(float)segments-.5f),Vector3.up)*forward*radius;
                var next=ScreenPoint(area,point.x,.15f,point.z);
                Outline(previous,next,tint); previous=next;
            }
            if(degrees<360f)
            {
                var middle=ScreenPoint(area,center.x,.15f,center.z);
                Outline(middle,firstScreen,tint); Outline(previous,middle,tint);
            }
        }
    }
}
