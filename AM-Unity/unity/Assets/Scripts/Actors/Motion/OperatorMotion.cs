using System;
using UnityEngine;

namespace AshLan
{
    [Serializable] public class TexasPose { public int slot; public float startedAt,until; }
    [Serializable] public class TexasMotion
    {
        public TexasPose animation;
        public float rUntil,eRecastUntil;
        public bool eRecastAvailable;
    }
    public partial class Unit { public TexasMotion texas193; }

    // The rules' face flag is based on Z. In this camera X is horizontal.
    // Use confirmed travel for direction, and only distance actually drawn for steps.
    internal struct OperatorStride
    {
        Vector2 foot;
        float phase;
        bool travelling;
        public bool Left { get; private set; }

        // One cycle is both footfalls. The baked stride is the combined ankle
        // excursion at the standard 7.5 scale. Limit cadence for shorter rigs
        // so a fast unit still shows each foot planting at game-view scale.
        public static float ClipDistance(float stride,int cycles)
        {
            float distance=stride>0?Mathf.Clamp(1.65f*stride,4.1f,5.6f):4.6f;
            return distance*Mathf.Max(cycles,1);
        }

        public bool Observe(Unit previous,Unit unit,float span)
        {
            var next=new Vector2(unit.x,unit.z);
            bool continuous=previous!=null && previous.alive && unit.alive && previous.team==unit.team &&
                previous.spawnVersion163==unit.spawnVersion163 && span>=0 && span<=.251f;
            var delta=continuous?next-new Vector2(previous.x,previous.z):Vector2.zero;
            float distanceSq=delta.sqrMagnitude;
            if(continuous && span==0 && distanceSq==0)return travelling;
            float speed=unit.speed>0?unit.speed:12f;
            float limit=span*speed*1.8f+.01f;
            if(!continuous || distanceSq>limit*limit)
            {
                this=default;
                foot=next;
                Left=unit.face<0;
                return false;
            }
            // Ignore tiny collision corrections when inferring a chase from idle.
            float minimum=span*speed*.12f;
            travelling=distanceSq>minimum*minimum;
            if((travelling || unit.anim=="move") && Mathf.Abs(delta.x)>.01f &&
                Mathf.Abs(delta.x)>.12f*Mathf.Abs(delta.y))Left=delta.x<0;
            return travelling;
        }

        public void ActionFacing(bool left) => Left=left;

        public float Sample(Vector3 displayed,float clipDistance,bool moving)
        {
            var next=new Vector2(displayed.x,displayed.z);
            phase=moving?Mathf.Repeat(phase+Vector2.Distance(foot,next)/clipDistance,1):0;
            foot=next;
            return phase;
        }
    }

    // Times are in match seconds. Network latency, pause and replay speed do not
    // change the point in a clip corresponding to an authoritative snapshot.
    public sealed partial class OperatorMotion
    {
        public struct Pose
        {
            public int row;
            public float normalized;
            readonly float speed,limit;
            readonly bool loop;
            readonly float point,age,recovery,hold,accent;
            public Pose(int row,float normalized,float speed=0,float limit=1,bool loop=false)
            {
                this=default;
                this.row=row;this.normalized=normalized;this.speed=speed;this.limit=limit;
                this.loop=loop;
            }
            internal Pose(float point,float age,float recovery,float hold,float accent)
            {
                this=default;
                row=2;this.point=point;this.age=age;this.recovery=recovery;
                this.hold=hold;this.accent=accent;
                normalized=ReleasePhase(age);
            }
            float ReleasePhase(float time)
            {
                // Carry the barrel kick or blade sweep across the planted
                // frames. A short burst here used to skip most recoil keys.
                float left=1-Mathf.InverseLerp(hold,recovery,time);
                float early=Mathf.Clamp01((time-hold)/Mathf.Min(.12f,recovery*.45f));
                return 1-(1-point)*left*left*(1-accent*early*(2-early));
            }
            public float At(float elapsed)
            {
                if(recovery>0)return ReleasePhase(age+Mathf.Max(0,elapsed));
                float phase=normalized+Mathf.Max(0,elapsed)*speed;
                return loop?Mathf.Repeat(phase,1):Mathf.Min(limit,phase);
            }
        }

        int lastEvent,interruptedAttack,actionRow=-1,lastLocomotion=-1;
        int handRow=-1;
        float handStart,handSpan,handContact;
        float lastTime=float.NegativeInfinity,actionStart,actionDuration,locomotionStart,deathTime;
        bool alive,eventWindup,stunned;
        float stunStart;
        internal bool Stunned => stunned;
        internal float StunStart => stunStart;
        int aimedAttack,contactAttack;
        bool attackLeft;

        // A client can join mid-swing or skip the opening event. Use only
        // visible coordinates and lock the direction once per attack.
        internal void RecoverAim(Unit unit,Unit[] visible)
        {
            var attack=unit.attack188;
            if(attack==null || attack.id<=0 || attack.id==aimedAttack ||
                string.IsNullOrEmpty(attack.target))return;
            foreach(var other in visible)
            {
                if(other.id!=attack.target)continue;
                if(Mathf.Abs(other.x-unit.x)>.05f)
                {
                    aimedAttack=attack.id;
                    attackLeft=other.x<unit.x;
                }
                break;
            }
        }

        internal bool AttackLeft(Unit unit) =>
            aimedAttack!=0 && aimedAttack==unit.attack188?.id ? attackLeft : unit.face<0;
        float hitTime=float.NegativeInfinity;
        float texasCancel=float.NegativeInfinity;
        const float HitSeconds=.16f;
        const float TickTolerance=.001f;
        public float HitIntensity(float time) => alive?Mathf.Clamp01(1-(time-hitTime)/HitSeconds):0;

        // A LAN guest can start walking between two snapshots. Remember the
        // interrupted swing so a stop or late hit cannot replay its recovery.
        internal bool BeginPredictedStep(Unit unit)
        {
            if(unit.attack188?.phase=="recovery")interruptedAttack=unit.attack188.id;
            else if(unit.hero=="kaltsit" && actionRow==2){actionRow=-1;eventWindup=false;}
            else return false;
            return true;
        }

        static Pose Windup(Unit unit,AttackMotion188 swing,float point,float now)
        {
            // These two Attack_Loop clips fire on key zero. Their draw is at
            // the end of the loop. Hold the last drawn key until confirmation.
            bool draw=point<1f/24 && (unit.hero=="typhon" || unit.hero=="schwarz");
            float start=draw?2f/3:0,limit=draw?1:point;
            float t=Mathf.InverseLerp(swing.startedAt,swing.launchAt,now);
            return new Pose(2,Mathf.Lerp(start,limit,t),
                (limit-start)/Mathf.Max(.001f,swing.launchAt-swing.startedAt),limit);
        }

        public void Reset()
        {
            texasCancel=float.NegativeInfinity;

#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            Reset257();
#endif
            handRow=-1;
            lastTime=hitTime=float.NegativeInfinity;aimedAttack=contactAttack=lastEvent=interruptedAttack=0;actionRow=lastLocomotion=-1;alive=eventWindup=stunned=false;
        }

        public Pose Sample(Unit unit,CombatEvent[] events,float now,float[] durations,float attackPoint,
            bool hasHitClip=false,bool hasStunClip=false,bool travelling=false,int prefixCount=0,int prefixSequence=0)
        {
            if(now<lastTime)Reset();
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            // Skill_1_Loop places OnAttack at 28/60 s in a 1.5 s clip. The simulation
            // still owns launchAt/endAt. Only realign the pose at that instant.
            if(tuned257 && unit.nearlLight258 && unit.hero=="nearl2")attackPoint=28f/90f;
#endif
            bool first=float.IsNegativeInfinity(lastTime),revived=!first && !alive && unit.alive;
            if(!unit.alive && (first || alive))
                deathTime=first?now-durations[6]:now;
            if(revived || !alive || unit.stun>0)handRow=-1;
            if(revived){aimedAttack=contactAttack=0;actionRow=lastLocomotion=-1;hitTime=float.NegativeInfinity;eventWindup=false;interruptedAttack=0;}
            alive=unit.alive;
            var attack=unit.attack188;
            float point=attackPoint>0 && attackPoint<1?attackPoint:.35f;
            // A new actor or a replay seek still reads all visible events.
            int firstEvent=lastEvent>=prefixSequence?prefixCount:0;
            for(int i=firstEvent;events!=null && i<events.Length;i++)
            {
                var e=events[i];
                if(e.id<=lastEvent || e.time>now+.0001f)continue;
                lastEvent=e.id;
                if(!alive && e.to==unit.id && e.type=="heroKill36"){deathTime=e.time;continue;}
                if(alive && e.to==unit.id && e.type=="hit" && e.n>0 && (!revived || e.time>lastTime))hitTime=e.time;
                if(e.from!=unit.id || !alive || revived && e.time<=lastTime)continue;
                // A later projectile impact must not rewind the shooter's recoil.
                if(e.type=="hit" && e.attackLaunched188 && e.attack188Id>0 && (e.n>0 || e.absorbed171>0) &&
                    e.attack188Id==attack?.id && Mathf.Abs(e.time-attack.launchAt)<TickTolerance)
                    contactAttack=e.attack188Id;

#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(tuned257) {
                    MotionEvent257(unit,e);
                }
#endif
                if(unit.hero=="texas2" && e.type=="texas193" && e.phase=="cancel" && e.slot==0)
                    texasCancel=e.time;
                int slot=e.type=="skill"?e.slot:SkillEventRouter.SpecialCastSlot(e);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                // The pose of Nearl's interruptible R follows the team's countdown.
                // Queuing the old full attack clip here would cover a walk or a cancel.
                if(unit.hero=="nearl2" && !unit.hexMirror206 && slot==2 && (e.type=="skill" || e.type=="operator167"))continue;
#endif
                if((uint)slot<SkillLibrary.MaxSkills && (e.type=="skill" || string.IsNullOrEmpty(e.hero) ||
                    e.hero==unit.hero || SkillEventRouter.VisibleMon3tr(e,unit)))
                {
                    if(unit.hero=="logos" && e.life>0 && unit.logos195?.life>0 && e.life!=unit.logos195.life)continue;
                    // Row six is death. The last row is free on the two OP250
                    // rigs, and Talulah uses the same swing as her charged Q.
                    actionRow=slot!=3?3+slot:unit.hero=="talulah"?3:7;
                    actionStart=e.time;actionDuration=durations[actionRow];eventWindup=false;
                    // A fresh accepted cast always supersedes a previous gesture. A short
                    // presentation lead keeps an immediate move/auto from erasing the lift.
                    // AnimationClip sampling is normalized so no order or hit is delayed.
                    handRow=-1;
                    if((unit.hero=="saria" && slot<2) || (unit.hero=="eyja" && slot==1))
                    {
                        handRow=actionRow;
                        handStart=e.time;
                        handSpan=actionDuration=unit.hero=="eyja"?.76f:slot==0?.44f:.64f;
                        handContact=unit.hero=="eyja"?.47f:slot==0?.20f:.35f;
                    }
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                    // Let the empowered Q thrust reach its authored contact at the 0.20 s hit.
                    if(tuned257 && unit.nearlLight258 && unit.hero=="nearl2" && slot==0)actionDuration=.20f/(28f/90f);
                    // Tactical shift is instantaneous. Its short arsenal clip never creates a duo cast.
                    if(tuned257 && unit.hero=="schwarz" && slot==1)actionDuration=Mathf.Max(.43f,actionDuration);
#endif
                }
                else if(unit.hero=="kaltsit" && e.type=="kaltsit201" && e.action=="healStart" && e.windup>0)
                {
                    // This basic heals an ally and has its own cancellable clock.
                    actionRow=2;actionStart=e.time;actionDuration=e.windup/point;
                    eventWindup=true;
                }
                else if(unit.hero=="kaltsit" && e.type=="kaltsit201" && e.action=="healHit")
                {
                    actionRow=2;eventWindup=false;
                    actionDuration=.20f/(1-point);
                    actionStart=e.time-point*actionDuration;
                }
                else if(e.type=="attack" && e.attack188Id==0)
                {
                    actionRow=2;
                    actionDuration=e.attackDuration153>0?e.attackDuration153:durations[2];
                    actionStart=eventWindup?e.time-Mathf.Clamp01(attackPoint)*actionDuration:e.time;
                    eventWindup=false;
                }
                else if(e.type=="attackWindup188")
                {
                    if(e.attack188Id>0 && !string.IsNullOrEmpty(e.to) && Mathf.Abs(e.x-unit.x)>.05f)
                    {
                        aimedAttack=e.attack188Id;
                        attackLeft=e.x<unit.x;
                    }
                    eventWindup=unit.attack188==null;
                    actionRow=eventWindup?2:-1;actionStart=e.time;actionDuration=durations[2];
                }
                else if(e.type=="attackCancel188" && eventWindup){actionRow=-1;eventWindup=false;}
            }
            lastTime=now;
            bool controlled=StunFeedback.Active(unit);
            if(controlled && !stunned)stunStart=now;
            stunned=controlled;
            if(!alive){actionRow=-1;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(tuned257)Reset257();
#endif
                return Once(6,now-deathTime,durations[6]);}

            // An interrupted cast may still be in a seek frame's event window.
            var logos=unit.logos195;
            if(unit.hero=="logos" && logos?.life>0 && actionRow>=3 && !logos.Active(actionRow-3))actionRow=-1;
            // Explicit pursuit can advance a hero while the snapshot still says
            // idle and carries the previous attack's recovery. Never replace a
            // fresh windup, an active cast or a timed skill with inferred steps.
            bool protectedAction=(attack?.phase=="windup" && now<attack.endAt) ||
                ((eventWindup || actionRow>=3) && now-actionStart<actionDuration);
            bool walking=unit.anim=="move" || (travelling && !protectedAction &&
                (unit.anim=="idle" || attack?.phase=="recovery"));
            bool activeAttack=attack!=null && attack.id!=interruptedAttack &&
                (attack.phase=="windup" || attack.phase=="recovery") && now>=attack.startedAt && now<attack.endAt;
            // A queued direction can already set the move flag on the launch
            // snapshot. Preserve that planted contact, never a moving recovery.
            bool planted=activeAttack && (attack.phase=="windup" ||
                (!travelling && now<=attack.launchAt+TickTolerance));
            bool skillAfterAttack=activeAttack && actionRow>=3 && actionStart>=attack.startedAt;
            if(attack!=null && (stunned || skillAfterAttack || (walking && !planted)))interruptedAttack=attack.id;
            // Resolve the actual control before any buffered or timed cast.
            // Row 7 may instead be a fourth skill, or a short hit reaction.
            if(stunned)
            {
                handRow=actionRow=lastLocomotion=-1;eventWindup=false;
                if(hasStunClip)return Once(7,now-stunStart,durations[7]);
                if(unit.kind!="hero")return new Pose(0,0);
                float rate=.48f/Mathf.Max(.1f,durations[0]);
                return new Pose(0,Mathf.Repeat((now-stunStart)*rate,1),rate,1,true);
            }
            if(CalciumState.Read(unit)?.Posing==true)
            {
                handRow=actionRow=lastLocomotion=-1;
                eventWindup=false;
                return new Pose(5,0);
            }
            var cast=unit.hero=="chen"?unit.chen152?.cast:unit.hero=="swire2"?unit.swire158?.cast:unit.duo149y?.cast;
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            // Loading two cartridges does not immobilise Bagpipe. Let locomotion
            // drive her feet. Stopping resumes the remaining segment of the same cast.
            if(tuned257 && walking && unit.hero=="bagpipe" && cast!=null && cast.slot==0)cast=null;
            if(tuned257 && !stunned && cast!=null && cast.slot>=0 && cast.slot<3 && cast.remaining>0 && cast.duration>0 &&
               ((unit.hero=="chen" && cast.slot<2) || (unit.hero=="swire2" && cast.slot==0) ||
                ((unit.hero=="schwarz" || unit.hero=="bagpipe") && cast.slot==1)))
            {
                // The skill front is authoritative. Do not squeeze the entire attack + recovery
                // onto the two windup samples. Keep the same continuous phase across release.
                float tail=unit.hero=="bagpipe"?.18f:unit.hero=="schwarz"?.19f:cast.slot==0?.21f:.23f;
                int recovery4=3+cast.slot;
                actionRow=recovery4;eventWindup=false;lastLocomotion=-1;
                actionStart=now-Mathf.Max(0,cast.duration-cast.remaining);
                actionDuration=cast.duration+tail;
                return Once(recovery4,now-actionStart,actionDuration);
            }
#endif
            if(cast!=null && cast.slot>=0 && cast.slot<3 && cast.remaining>0 && cast.duration>0)
            {
                if(activeAttack && attack.phase=="recovery")interruptedAttack=attack.id;
                actionRow=-1;lastLocomotion=-1;
                return Once(3+cast.slot,cast.duration-cast.remaining,cast.duration);
            }
            if(handRow>=0 && now>=handStart && now-handStart<handContact)
            {
                lastLocomotion=-1;
                return Once(handRow,now-handStart,handSpan);
            }
            var texas=unit.texas193?.animation;
            // A short stun can end before Q's cached animation (and its
            // legacy attack flag). Neither may restart the cancelled slash.
            bool cancelledQ=texas?.slot==0 && texasCancel>=texas.startedAt && now<texas.until;
            if(!cancelledQ && texas!=null && texas.slot>=0 && texas.slot<3 && now>=texas.startedAt && now<texas.until)
            {
                if(activeAttack && attack.startedAt<=texas.startedAt)interruptedAttack=attack.id;
                actionRow=lastLocomotion=-1;
                return Once(3+texas.slot,now-texas.startedAt,texas.until-texas.startedAt);
            }


#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(tuned257 && !walking && Pose257(unit,now,out Pose frame257))
            {lastLocomotion=-1;return frame257;}
#endif
            if(activeAttack && attack.id!=interruptedAttack && (actionRow<0 || actionStart<attack.startedAt))
            {
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                // Apply the solo contact markers without bypassing release and locomotion.
                if(tuned257 && unit.hero=="mudrock")point=.455f;
                if(tuned257 && unit.hero=="ceobe" && unit.power4>0 && attack.launchAt<=attack.startedAt+.001f)
                    point=.375f;
#endif
                if(attack.phase=="windup" || now<attack.launchAt)
                {
                    lastLocomotion=-1;
                    return Windup(unit,attack,point,now);
                }
                // The attack interval can be much longer than the action.
                // Keep older snapshots without a duration on their own clock.
                float recovery=attack.endAt-attack.launchAt;
                if(unit.attackDuration153<=0)
                {
                    lastLocomotion=-1;
                    return new Pose(2,Mathf.Lerp(point,1,Mathf.InverseLerp(attack.launchAt,attack.endAt,now)),
                        (1-point)/Mathf.Max(.001f,recovery));
                }
                float windup=attack.launchAt-attack.startedAt;
                bool quick=windup<=.15f+TickTolerance && !string.IsNullOrEmpty(unit.hero) &&
                    (string.IsNullOrEmpty(unit.kind) || unit.kind=="hero");
                recovery=Mathf.Min(recovery,Mathf.Clamp(unit.attackDuration153-windup,quick ? .15f : .09f,.52f));
                float age=now-attack.launchAt;
                if(age<recovery)
                {
                    lastLocomotion=-1;
                    bool rifle=unit.hero=="exusiai" || unit.hero=="ray";
                    bool contact=attack.id>0 && attack.id==contactAttack;
                    float pause=contact ? Mathf.Min(quick ? .016f : .032f,.16f*recovery) : 0;
                    if(rifle)pause=.012f;
                    float accent=quick ? (rifle ? .10f : .16f) : 0;
                    return new Pose(point,age,recovery,pause,accent);
                }
            }
            // Mon3tr has its own cast window while chasing.
            if(walking && !(unit.role=="kaltsit-mon3tr" && actionRow>=3 && now-actionStart<.32f))
            {actionRow=-1;eventWindup=false;}
            if(actionRow>=0 && now-actionStart<actionDuration)
            {
                lastLocomotion=-1;
                if(eventWindup)
                    return new Pose(2,Mathf.Min(point,(now-actionStart)/Mathf.Max(.01f,actionDuration)),
                        1/Mathf.Max(.01f,actionDuration),point);
                return Once(actionRow,now-actionStart,actionDuration);
            }
            bool legacyAttack=!cancelledQ && unit.anim=="attack" && (attack==null || attack.id==0);
            if(legacyAttack && unit.attackDuration153>0 && unit.attackMoveUntil153>now)
            {
                lastLocomotion=-1;
                return Once(2,now-unit.attackMoveUntil153+unit.attackDuration153,unit.attackDuration153);
            }
            int row=walking?1:legacyAttack?2:0;
            if(row==0 && hasHitClip && now-hitTime<HitSeconds)
            {
                lastLocomotion=-1;return Once(7,now-hitTime,HitSeconds);
            }
            if(row!=lastLocomotion)
            {
                // Idle/walk loops have no timestamp in the network protocol.
                // On a seek, pick a repeatable phase; for observed transitions
                // begin on the first frame.
                locomotionStart=first?0:now;
                lastLocomotion=row;
            }
            float period=durations[row];
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            if(row==0 && tuned257 && unit.nearlLight258 && unit.hero=="nearl2")period=1f;
#endif
            float phase=(now-locomotionStart)/Mathf.Max(.01f,period);
            return new Pose(row,row==2?Mathf.Clamp01(phase):Mathf.Repeat(phase,1),1/Mathf.Max(.01f,period),1,row!=2);
        }

        static Pose Once(int row,float elapsed,float duration)
        {
            return new Pose(row,Mathf.Clamp01(elapsed/Mathf.Max(.01f,duration)),1/Mathf.Max(.01f,duration));
        }
    }
}
