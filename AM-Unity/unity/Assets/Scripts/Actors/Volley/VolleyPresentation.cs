#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;
#if !UNITY_EDITOR
using static AshLan.Ink124;
#endif
using Cue=AshLan.SkillEventRouter.Cue;
namespace AshLan
{
    // Values already on the offline public event. Omitted values default to zero.
    public partial class CombatEvent { public int shields; }
    // Keep the snapshot field layout identical in the Windows editor and player.
    [Serializable] public sealed class QuarryState257
    {
        public int shields,maxShields;
        public float qRemaining,channelRemaining,rRemaining;
    }
    public partial class Unit { public QuarryState257 mudrock1512; }
#if !UNITY_EDITOR
    internal sealed partial class SkillPresentation
    {
        internal static bool IsVolley257(string h)=>h=="typhon"||h=="mudrock"||h=="gdglow";
        sealed class Stance257
        {
            public Unit who;
            public float guard,release,rise,charge,loaded,hammer,radius;
            public int shields;
            public bool strong;
        }
        readonly Dictionary<string,Stance257> archers257=new Dictionary<string,Stance257>(6);
        readonly List<CombatEvent> flecks257=new List<CombatEvent>(16);
        void ClearVolley257(){archers257.Clear();flecks257.Clear();}
        void BeginVolley257(){foreach(var s in archers257.Values)s.who=null;}
        void WatchVolley257(Unit u,float now)
        {
            if(!archers257.TryGetValue(u.id,out var s))archers257.Add(u.id,s=new Stance257());
            s.who=u;
        }
        static float Duration257(Cue c)
        {
            if(c.hero=="typhon")return c.hit?(c.slot==2?.38f:.25f):c.slot==1?.46f:.63f;
            if(c.hero=="mudrock")return c.hit?.245f:c.slot==1?.53f:.72f;
            return c.hit?(c.slot==0?.15f:.22f):c.slot==1?.32f:.51f;
        }
        static float Life257(CombatEvent e)=>e.type=="attack"?e.flight40:e.action=="guardBreak"?.48f:.31f;
        void Event257(CombatEvent e,float now)
        {
            if(string.IsNullOrEmpty(e.from)||!archers257.TryGetValue(e.from,out var s)||s.who?.hero!=e.hero)return;
            bool paint=false;
            if(e.hero=="typhon")
            {
                if(e.type=="skill"&&e.slot==1)s.loaded=e.time+6;
                paint=e.type=="attack"&&e.slot==2&&e.attackLaunched188&&e.flight40>0&&
                    !string.IsNullOrEmpty(e.to)&&string.IsNullOrEmpty(e.hexProjectile206);
            }
            if(e.hero=="mudrock")
            {
                if(e.type=="hit"&&e.audioSlot<0&&e.n>0)paint=true;
                if(e.type=="mudrock1512")switch(e.action)
                {
                    case "cast":
                        if(e.slot==0){s.guard=e.time+e.duration;s.shields=e.shields;}
                        if(e.slot==1){s.hammer=e.time+e.duration;s.strong=e.empowered;}
                        if(e.slot==2){s.charge=e.time;s.release=e.time+e.duration;s.radius=e.radius;}
                        break;
                    case "guardGain":case "guardBreak":s.shields=e.shields;paint=true;break;
                    case "cancel":s.hammer=s.release=0;break;
                    case "hammer":s.hammer=0;break;
                    case "rise":s.release=0;s.rise=e.time+e.duration;break;
                    case "end":s.rise=0;break;
                }
            }
            if(e.hero=="gdglow"&&e.type=="gdglow1516"&&e.action=="passive")paint=true;
            if(paint&&now-e.time<Life257(e))
            {
                if(flecks257.Count>=36)flecks257.RemoveAt(0);
                flecks257.Add(e);
            }
        }
        bool PruneVolley257(float now)
        {
            bool active=false;
            foreach(var s in archers257.Values)
            {
                if(s.who==null)
                {
                    s.guard=s.loaded=s.release=s.hammer=s.rise=0;s.shields=0;
                    continue;
                }
                // Refresh from the visible projection when entering vision partway through a guard.
                var state=s.who.mudrock1512;
                // JsonUtility may create an empty instance for an omitted projection.
                if(s.who.hero=="mudrock"&&state!=null&&state.maxShields>0)
                {
                    s.shields=Mathf.Clamp(state.shields,0,3);
                    if(state.qRemaining>0)s.guard=now+state.qRemaining;
                    if(state.rRemaining>0)s.rise=now+state.rRemaining;
                    if(state.channelRemaining>0)
                    {
                        s.release=now+state.channelRemaining;
                        s.charge=s.release-2;
                        if(!(s.radius>0))s.radius=library.Lookup("mudrock",2)?.radius??11;
                    }
                }
                active|=s.guard>now||s.loaded>now||s.release>now||s.hammer>now||s.rise>now;
            }
            for(int i=flecks257.Count-1;i>=0;i--)
            {
                var e=flecks257[i];
                if(now-e.time>=Life257(e)||archers257[e.from].who==null||
                    (!string.IsNullOrEmpty(e.to)&&Visible(e.to)?.alive!=true))flecks257.RemoveAt(i);
            }
            return active||flecks257.Count>0;
        }
        static Vector3 Polar257(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        Vector3 Ray257(float a)=>right124*Mathf.Cos(a)+up124*Mathf.Sin(a);
        Vector3 Ground257(Vector3 p,float dx,float dz)
        {
            float x=p.x+dx,z=p.z+dz;
            return new Vector3(x,height(x,z)+Floor,z);
        }
        static float Fade257(float t,float delay)=>1-Mathf.SmoothStep(0,1,(t-delay)/(1-delay));
        static float Out257(float t){t=1-Mathf.Clamp01(t);return 1-t*t*t;}
        // Short strips conform to slopes. Only the inner side is feathered.
        void Ring257(Vector3 p,float r,float w,float start,float angle,Ink124 hue,float a,int steps,bool soft=false)
        {
            if(!(r>.016f)||a<=.002f||angle<=.00001f)return;
            w=Mathf.Min(r,w);
            var v=Polar257(start);
            var o=Ground257(p,r*v.x,r*v.z);
            var inner=o-v*w;
            for(int j=1;j<=steps;j++)
            {
                v=Polar257(start+angle*j/steps);
                var next=Ground257(p,v.x*r,v.z*r);
                var tip=next-v*w;
                low124.Face(o,next,tip,inner,hue,a,soft?0:a);
                inner=tip;o=next;
            }
        }
        float Side257(Unit u)=>u.face<0?-1:1;
        // Ground cues carry only a frozen point and deadline, even for an unseen archer.
        void DrawHunterFields(float now)
        {
            if(snapshot?.typhonFields==null)return;
            foreach(var field in snapshot.typhonFields)
            {
                float left=field.end-now;
                if(left<=0)continue;
                var p=Ground(new Vector2(field.x,field.z));
                if(!OnScreen(p,5))continue;
                float r=field.mark?4.5f:3.2f;
                float a=field.mark?Mathf.Clamp01(left*3):1;
                Ring257(p,r,r,0,Tau124,Plum,.27f*a,48,true);
                Ring257(p,r,.19f,0,Tau124,Shadow,.94f*a,48);
                Ring257(p,r,.083f,0,Tau124,field.mark?Lilac:Gold,a,48);
                if(field.mark)
                {
                    for(int k=0;k<4;k++)
                    {
                        float angle=k*1.5707963f+.32f*now;
                        Ring257(p,4.22f,.12f,angle,.96f,Iris,a,9);
                        var v=Polar257(angle);
                        low124.Gem(p+v*4.22f,v*.36f,new Vector3(v.z,0,-v.x)*.14f,Gold,a);
                    }
                    continue;
                }
                float t=1-Mathf.Clamp01(left/.35f);
                Reticle257(p,t);
                if(t<.34f)continue;
                float height=8*(1-t)*(1-t);
                for(int k=-1;k<=1;k++)
                {
                    Vector3 tip=p+up124*height+right124*(k*.79f);
                    FeatherBolt257(tip,-up124,right124,3.4f,.54f,.98f,2);
                }
            }
        }
        void DrawVolley257(float now)
        {
            foreach(var s in archers257.Values)
            {
                if(s.who==null)continue;
                var at=Place124(s.who);
                if(s.who.hero=="typhon" && s.loaded>now && OnScreen(at,5))Feathers257(at,now,s.loaded-now);
                if(s.who.hero=="mudrock" && OnScreen(at,13))Ward257(at,s,now);
            }
            foreach(var e in flecks257)
            {
                if(Own4(e))continue;
                float t=(now-e.time)/Life257(e);if(t<0||t>=1)continue;
                if(e.type=="attack")
                {
                    var u=Visible(e.to);
                    if(u?.alive==true&&OnScreen(Place124(u),4))Reticle257(Place124(u),t);
                    continue;
                }
                var p=Ground(new Vector2(e.x,e.z));
                if(!OnScreen(p,5))continue;
                if(e.type=="gdglow1516")Corona257(p,t);
                else if(e.type=="hit")Chip257(p,t,.86f);
                else Break257(p,t,e.action=="guardBreak");
            }
        }
        void Muzzle257(Strike s,float age)
        {
            var e=s.launch;var caster=Visible(e.from);
            if(caster==null||!caster.alive||!OnScreen(Ground(s.start),6))return;
            var p=Ground(s.start);
            var rot=Billboard(s.axis);
            float facing=Mathf.Abs(s.axis.x)>.05f?(s.axis.x<0?-1:1):Side257(caster);
            var x=rot*Vector3.right;
            if(e.hero=="typhon")
            {
                var muzzle=BowHand257(p,facing,e.audioSlot!=2&&OperatorMotion.AimsDown257(s.axis.x,s.axis.y));
                BowFlash257(muzzle,x,rot*Vector3.up,age,e.audioSlot,facing);
            }
            if(e.hero=="mudrock")Swing257(p,facing,age,false);
            if(e.hero=="gdglow")Spark257(p,facing,x,age,e.audioSlot==0);
        }
        bool Flight257(WorldEffect shot,Vector2 point,Vector2 axis,float now)
        {
            // Never extrapolate a lost projectile. At zero travel the release flash owns the drawing.
            if(axis.sqrMagnitude<.003f)return false;
            PrepareInk124(shot.hero);
            var rot=Billboard(axis);
            var x=rot*Vector3.right;
            var y=rot*Vector3.up;
            var p=Ground(point);
            var origin=Ground(new Vector2(shot.ox,shot.oz));
            float d=Mathf.Max(.01f,Vector3.Dot(p-origin,x));
            if(shot.hero=="typhon")Bolt257(p,x,y,d,now,shot.slot);
            else SparkFlight257(p,x,y,d,now,shot.slot==0);
            return true;
        }
        bool VolleyCue257(Burst b,float age)
        {
            var c=b.cue;
            if(!string.IsNullOrEmpty(c.evt.hexProjectile206))return false;
            var u=Visible(c.from);
            if(u==null||!c.hit&&!u.alive || c.hit&&!string.IsNullOrEmpty(c.to)&&Visible(c.to)==null)return true;
            // A legacy snapshot with no local channel still owns its E via the cast.
            if(c.hero=="gdglow" && !c.hit && c.slot==1 && !IsPulse105(c) && snapshot.solo102?.enabled!=true)return false;
            PrepareInk124(c.hero);
            float t=Mathf.Clamp01(age/b.length);
            var p=Ground(c.hit||IsPulse105(c)?c.target:c.origin);
            if(!OnScreen(p,c.hit?5:23))return true;
            if(c.hit&&b.clip!=null&&c.evt.type=="hit"&&
                (c.hero=="typhon"||c.hero=="gdglow"&&c.slot!=1))
            {
                var tex=SkillLibrary.Resolve(b.clip);
                if(tex!=null)
                    DrawClip(b.clip,tex,t*b.clip.duration,p,c.direction,true,c.slot==2?.65f:.51f);
            }
            if(c.hero=="typhon")
            {
                if(c.hit)ShardHit257(p,Billboard(c.direction),t,c.evt.audioSlot);
                else Quiver257(Place124(u),t,c.slot==2);
            }
            if(c.hero=="mudrock")Quarry257(b,p,u,age,t);
            if(c.hero=="gdglow")Storm257(b,p,u,age,t);
            return true;
        }
    }
#endif
}
#endif
