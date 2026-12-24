using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public partial class CombatEvent
    {
        public float ox, oz, tx, tz, sx, sz, rad, absorbed171;
        public string stage, target;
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
                case "skill":
                    if(e.m3FxStage149i=="arrive" || e.m3FxStage149i=="return")return -1;
                    return e.slot;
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
                    if(string.IsNullOrEmpty(e.hero) || e.audioSlot<0 || (e.n<=0 && e.absorbed171<=0))return -1;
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

        public void Sync(Snapshot view,Action<Cue> emit)
        {
            if(view.time<clock)Reset();
            clock=view.time;
            while(history.Count>0 && history.Peek().time<clock-Lifetime)recent.Remove(history.Dequeue());
            if(view.units==null || view.events==null)return;
            int high=lastId;
            foreach(var e in view.events)
            {
                if(e==null || (e.id>0 && e.id<=lastId) || e.time>clock+.0001f)continue;
                if(e.id>high)high=e.id;
                if(clock-e.time>Lifetime)continue;
                int slot=SkillSlot(e,out bool hit);
                if((uint)slot>=3)continue;
                var owner=Visible(view.units,e.from);
                if(owner==null || owner.kind!="hero" || string.IsNullOrEmpty(owner.hero) ||
                    owner.hero=="viviana" || (!string.IsNullOrEmpty(e.hero) && owner.hero!=e.hero))continue;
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
                var key=(e.from,hit?to:null,slot,hit,e.time);
                if(!recent.Add(key))continue;
                history.Enqueue(key);

                var origin=new Vector2(owner.x,owner.z);
                var target=new Vector2(e.x,e.z);
                if(hit || (training && victim!=null))
                    target=new Vector2(victim.x,victim.z);
                else if(training)target=origin;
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
                    else if(e.ox!=0 || e.oz!=0)origin=new Vector2(e.ox,e.oz);
                    if(path && e.toPoint!=null)target=new Vector2(e.toPoint.x,e.toPoint.z);
                }
                var direction=new Vector2(e.dirX,e.dirZ);
                if(direction.sqrMagnitude<.000001f)direction=target-origin;
                if(direction.sqrMagnitude<.000001f)direction=owner.face<0?Vector2.left:Vector2.right;
                emit(new Cue
                {
                    evt=e,hero=owner.hero,from=e.from,to=to,slot=slot,hit=hit,
                    origin=origin,target=target,direction=direction.normalized,time=e.time,
                    radius=e.aoeRadius>0?e.aoeRadius:e.radius>0?e.radius:e.rad
                });
            }
            lastId=high;
        }
    }
}
