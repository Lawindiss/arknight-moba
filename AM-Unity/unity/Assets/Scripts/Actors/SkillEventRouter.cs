using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    [Serializable] public sealed class GlowMark1516
    {
        public string team,to;
        public float x,z,radius,remaining,delayRemaining;
    }
    public partial class Snapshot { public GlowMark1516[] gdglowMarks1516; }
    [Serializable] public sealed partial class MagallanState209 { public string mode; }
    public partial class Unit { public MagallanState209 trio209; }

    public partial class CombatEvent
    {
        public float ox, oz, tx, tz, sx, sz, rad, absorbed171;
        public string stage, target, owner, op250;
        public Point fromPoint, toPoint;
    }

    // Routes the visible, authoritative event stream for one battlefield.
    // Hero-specific records sometimes supplement a normal skill or hit in the
    // same snapshot. Never use roster locations to reconstruct a hidden unit.
    internal sealed class SkillEventRouter
    {
        internal struct Cue
        {
            public string hero, from, to;
            public int slot;
            public bool hit;
            public Vector2 origin, target, direction;
            public float time, radius;
            public CombatEvent evt;
        }

#if UNITY_STANDALONE_WIN
        // One cast may project several concurrent lanes. Only an event ID
        // identifies an individual card, drone beam or salvo in that packet.
        readonly HashSet<int> trioPacket32=new HashSet<int>();
#endif
        const float Lifetime=.95f;
        int lastId;
        float clock=float.NegativeInfinity;
        readonly HashSet<(string from,string to,int slot,bool hit,float time)> recent =
            new HashSet<(string from,string to,int slot,bool hit,float time)>(32);
        readonly Queue<(string from,string to,int slot,bool hit,float time)> history =
            new Queue<(string from,string to,int slot,bool hit,float time)>(32);

        public void Reset()
        {
            lastId=0;
            clock=float.NegativeInfinity;
            recent.Clear();
            history.Clear();
        }

        static Unit Visible(Unit[] units, string id)
        {
            if(!string.IsNullOrEmpty(id))
                foreach(var u in units) if(u!=null && u.id==id) return u;
            return null;
        }

        // These heroes announce their cast without a generic "skill" event.
        // Keep particles and operator poses on the same start, never a later hit.
        internal static int SpecialCastSlot(CombatEvent e)
        {
            switch(e.type)
            {
                case "jian193":
                    switch(e.phase){case "qReady":return 0;case "eDash":return 1;case "rBlink":return 2;}
                    break;
                case "talulah202":
                    switch(e.phase){case "qStart":return 0;case "wStart":return 1;case "rChannel":return 2;case "extraStart":return 3;}
                    break;
                case "kaltsit201":
                    switch(e.action){case "qStart":return 0;case "eCast":return 1;case "rStart":return 2;}
                    break;
                case "skadi210":
                    switch(e.action){case "qStart":return 0;case "eSlash":return 1;case "rStart":return 2;}
                    break;
                case "trio209":
                    switch(e.action)
                    {
                        case "rayDeploy":case "rayRoll":case "leeCharm":return 0;
                        case "rayMimic":case "rayBite":case "magDeploy":case "leeBlink":return 1;
                        case "rayAim":case "magUltimate":case "leeChannel":return 2;
                    }
                    break;
                case "inesCast149":return e.slot;
                case "logos195qCast":return 0;
                case "logos195eCast":return 1;
                case "logos195rCast":return 2;
            }
            return -1;
        }

        int SkillSlot(CombatEvent e,out bool hit)
        {
            hit=false;
            switch(e.type)
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                // The warning and the committed landing/board are different cues.
                // Do not restart an operator animation when the second one arrives.
                case "operator167":
                    if(e.slot!=2)return -1;
                    if(e.hero=="nearl2" && !string.IsNullOrEmpty(e.to) &&
                        (e.action=="rWarning" || e.action=="rArrival"))return 2;
                    if(e.hero=="wang" && (e.action=="boardWarning" || e.action=="boardBorn"))return 2;
                    return -1;
#endif
                case "skill":
                    if(e.m3FxStage149i=="arrive" || e.m3FxStage149i=="return")return -1;
                    return e.slot;
                case "op250":
                    switch(e.action)
                    {
                        case "sheath":case "block":case "drop":case "land":return 1;
                        case "snow":case "slash":case "slam":case "explode":return 2;
                    }
                    break;
                case "trio209":
                    switch(e.action)
                    {
                        case "rayFire":case "magLaser":case "leeField":return 2;
                        case "magBomb":case "magFrost":case "leeBurst":return 1;
                    }
                    return SpecialCastSlot(e);
                case "talulah202":
                    if(e.phase=="wSlash")return 1;
                    if(e.phase=="rainWave" || e.phase=="rRelease")return 2;
                    return SpecialCastSlot(e);
#if UNITY_STANDALONE_WIN
                // These are committed effects. They do not start a new body pose.
                case "mudrock1512":
                    if(e.hero=="mudrock")
                    {
                        if(e.action=="hammer" && e.slot==1)return 1;
                        if(e.action=="rise" && e.slot==2)return 2;
                    }
                    return -1;
                case "skadi210":
                    if(e.action=="rEnd" && e.hero=="skadi" && !string.IsNullOrEmpty(e.to))return 2;
                    return SpecialCastSlot(e);
#endif
                case "combatHeal160":
                    // A heal records its recipient but has no skill index. Pair it
                    // with the most recent cast, including one in a previous tick.
                    if(e.kind!="ability" || e.n<=0)return -1;
                    float latest=e.time-.4f;
                    int healingSlot=-1;
                    foreach(var entry in history)
                        if(!entry.hit && entry.from==e.from && entry.time>=latest && entry.time<=e.time)
                        {
                            latest=entry.time;
                            healingSlot=entry.slot;
                        }
                    hit=true;
                    return healingSlot;
                case "hit":
                    // JsonUtility maps null/missing int values to zero. The JS
                    // bridge sets audioSlot=-1 on ordinary attacks. TrainingMatch
                    // has no hero/slot metadata and supplies chen152.hit instead.
                    if(string.IsNullOrEmpty(e.hero) || (e.n<=0 && e.absorbed171<=0))return -1;
                    if(e.audioSlot<0)
                    {
                        // Only these atlas rows carry a native ordinary impact.
                        hit=true;
                        switch(e.hero)
                        {
                            case "hsguma":case "typhon":case "wang":case "gdglow":case "eyja":case "nearl2":return 0;
                            case "gladiia":case "mon3tr":return 1;
                            default:return -1;
                        }
                    }
                    hit=true;
                    return e.slot;
                case "chen152":
                    if(e.action=="hit"){hit=true;return e.slot;}
                    if(e.action=="cast")return e.slot;
                    break;
                case "texas193":
                    // Q starts the body pose immediately. Only qSlash confirms
                    // the strike after the interruptible windup.
                    switch(e.phase){case "qSlash":return 0;case "eDash":return 1;case "rDash":return 2;}
                    break;
                case "gladiia171":
                    switch(e.stage){case "qCast":return 0;case "eCast":return 1;case "rWindup":return 2;}
                    break;
                case "theresisQ":if(e.phase=="cast")return 0;break;
                case "ew195":
                    switch(e.action)
                    {
                        case "shadowSpawn":return 0;
                        case "eStart":return 1;
                        case "rStart":return 2;
                        case "hit":
                            if(e.audioSlot<0 || e.n<=0)return -1;
                            hit=true;return e.slot;
                    }
                    break;
                default:return SpecialCastSlot(e);
            }
            return -1;
        }

        // Theresis emits the body animation before the aimed cast. Prefer the
        // latter so this projectile uses its real destination, even at (0,0).
        static bool HasAim(CombatEvent cast,CombatEvent[] events)
        {
            foreach(var e in events)
                if(e?.type=="theresisQ" && e.phase=="cast" && e.from==cast.from &&
                   e.time==cast.time && e.toPoint!=null)return true;
            return false;
        }

#if UNITY_STANDALONE_WIN
        // Local, network and replay packets group the generic record with its
        // authoritative phase. Keep the generic path for older packets.
        static bool MudrockPair(CombatEvent e,CombatEvent[] packet)
        {
            string phase;
            if(e.type=="skill" && e.slot==1)phase="cast";
            else if(e.type=="hit" && e.slot==2 && e.audioSlot==2)phase="rise";
            else return false;
            foreach(var other in packet)
                if(other?.type=="mudrock1512" && other.hero=="mudrock" && other.from==e.from &&
                   other.time==e.time && other.slot==e.slot && other.action==phase)return true;
            return false;
        }
#endif

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        internal static bool Warning81(CombatEvent e) =>
            e?.type=="operator167" && e.slot==2 &&
            ((e.hero=="nearl2" && e.action=="rWarning" && !string.IsNullOrEmpty(e.to)) ||
             (e.hero=="wang" && e.action=="boardWarning"));

        static bool Paired81(CombatEvent cast,CombatEvent[] events)
        {
            if(cast.type!="skill" || cast.slot!=2 || (cast.hero!="nearl2" && cast.hero!="wang"))return false;
            foreach(var e in events)
                if(Warning81(e) && e.hero==cast.hero && e.from==cast.from && e.time==cast.time)return true;
            return false;
        }
#endif

        public void Sync(Snapshot view,Action<Cue> emit)
        {
            if(view.time<clock)Reset();
            clock=view.time;
            while(history.Count>0 && history.Peek().time<clock-Lifetime)recent.Remove(history.Dequeue());
            if(view.units==null || view.events==null)return;
#if UNITY_STANDALONE_WIN
            trioPacket32.Clear();
#endif
            int high=lastId;
            foreach(var e in view.events)
            {
                if(e==null || (e.id>0 && e.id<=lastId) || e.time>clock+.0001f)continue;
                if(e.id>high)high=e.id;
                if(clock-e.time>Lifetime)continue;
                int slot=SkillSlot(e,out bool hit);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                // In offline battles the generic cast and the first actual pulse are emitted together.
                if(e.hero=="dionysus" && e.slot==0 && Visible(view.units,e.from)?.dioReach126>0)
                {
                    if(e.type=="skill")continue;
                    if(e.type=="v23wave"){slot=0;hit=false;}
                }
#endif
#if UNITY_STANDALONE_WIN
                if(e.hero=="mudrock" && MudrockPair(e,view.events))continue;
#if !UNITY_EDITOR
                if(Paired81(e,view.events))continue;
                if(view.solo102?.enabled==true && e.type=="gdglow1516" && e.hero=="gdglow" &&
                    e.action=="ePulse" && e.slot==1)slot=1;
#endif
                bool trio=e.type=="trio209" && TrioEvent32.Supported(e.hero);
                if(trio)slot=TrioEvent32.Slot(e);
                if(e.type=="hit" && e.audioSlot<0 && e.n>0 && TrioEvent32.Supported(e.hero))
                {hit=true;slot=0;}
#endif
                if((uint)slot>=4)continue;
                bool pet=e.type=="kaltsit201" && !string.IsNullOrEmpty(e.owner) && e.owner!=e.from;
                var source=pet?e.owner:e.from;
                var owner=Visible(view.units,source);
                var emitter=pet?Visible(view.units,e.from):owner;
                if(emitter==null)continue;
                if(owner==null || owner.kind!="hero" || string.IsNullOrEmpty(owner.hero) ||
                    owner.hero=="viviana" || owner.hero=="duke234" || (!string.IsNullOrEmpty(e.hero) && owner.hero!=e.hero))continue;
                if(owner.hero=="theresis" && e.type=="skill" && slot==0 && HasAim(e,view.events))continue;

                var to=string.IsNullOrEmpty(e.to)?e.target:e.to;
                var victim=Visible(view.units,to);
                if(victim==null && (hit || !string.IsNullOrEmpty(to)))continue;
                bool training=owner.hero=="chen" && string.IsNullOrEmpty(e.hero);
                if(training && !hit)
                {
                    foreach(var u in view.units)
                        if(u?.hero=="trainingDummy176" && u.alive){victim=u;to=u.id;break;}
                }
#if UNITY_STANDALONE_WIN
                if(trio && e.id>0)
                {
                    if(!trioPacket32.Add(e.id))continue;
                }
                else
#endif
                {
                    var key=(source,hit?to:null,slot,hit,e.time);
                    if(!recent.Add(key))continue;
                    history.Enqueue(key);
                }

                var origin=new Vector2(owner.x,owner.z);
                var target=new Vector2(e.x,e.z);
                #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(owner.dioReach126>0 && e.type=="v23wave")
                    origin=new Vector2(e.ox,e.oz);
                else
#endif
                if(hit || (training && victim!=null))
                    target=new Vector2(victim.x,victim.z);
                else if(training)target=origin;
                else if(e.type=="kaltsit201")
                {
                    origin=target=new Vector2(emitter.x,emitter.z);
                    if(pet)to=emitter.id;
                }
#if UNITY_STANDALONE_WIN
                else if(e.type=="mudrock1512")origin=target;
                else if(e.type=="skadi210" && e.action=="rEnd" && victim!=null)
                    target=new Vector2(victim.x,victim.z);
#endif
                else if(e.type=="trio209" || e.type=="skadi210")
                {
                    origin=target;
                    target=new Vector2(e.tx,e.tz);
                }
                else if(e.type=="talulah202")
                {
                    origin=target;
                    target=slot==3?new Vector2(e.tx,e.tz):origin+new Vector2(e.dirX,e.dirZ)*(slot==2?48:8);
                    if(slot==3)origin=new Vector2(e.ox,e.oz);
                }
                else if(e.type=="gladiia171")
                {
                    origin=new Vector2(e.sx,e.sz);
                    target=new Vector2(e.tx,e.tz);
                }
                else if(e.type=="logos195qCast" || e.type=="logos195eCast" ||
                    e.type=="logos195rCast" || e.type=="chen152")
                {
                    origin=new Vector2(e.x,e.z);
                    target=new Vector2(e.tx,e.tz);
                }
                else
                {
                    bool path=e.type=="theresisQ" || e.type=="texas193" || e.type=="jian193";
                    if(path && e.fromPoint!=null)origin=new Vector2(e.fromPoint.x,e.fromPoint.z);
                    // Centre of the map is a valid launch point. The owner has already moved on E/R.
                    else if(e.type=="inesCast149" || e.ox!=0 || e.oz!=0 || e.op250!=null && e.op250.Length>0)origin=new Vector2(e.ox,e.oz);
                    if(path && e.toPoint!=null)target=new Vector2(e.toPoint.x,e.toPoint.z);
                }
                var direction=new Vector2(e.dirX,e.dirZ);
                if(direction.sqrMagnitude<.000001f)direction=target-origin;
                if(direction.sqrMagnitude<.000001f)direction=owner.face<0?Vector2.left:Vector2.right;
                emit(new Cue
                {
                    evt=e,hero=owner.hero,from=source,to=to,slot=slot,hit=hit,
                    origin=origin,target=target,direction=direction.normalized,time=e.time,
                    radius=e.aoeRadius>0?e.aoeRadius:e.radius>0?e.radius:e.rad
                });
            }
            lastId=high;
        }
    }
}
