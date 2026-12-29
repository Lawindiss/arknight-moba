using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    [Serializable] public class GuestMotionState
    {
        public string id;
        public int ack;
        public int brush34;
        public float speed,step;
        public bool moving;
    }

    public partial class Snapshot { public GuestMotionState[] guestMotion; }

    // Visual prediction for a single human seat. Never write to Unit, the
    // targeting origin, vision, or the combat VM. Times are unscaled seconds.
    internal sealed class GuestMotion
    {
        float maxLead=.16f,stale=.20f;

        internal void SetLatency(int pingMs)
        {
            // Include the first input before the first order acknowledgement.
            // Position is still constrained by sweep, speed and the distance cap.
            maxLead=Mathf.Clamp(pingMs*.001f+.025f,.16f,.30f);
            stale=Mathf.Clamp(maxLead+.04f,.20f,.32f);
            if(!measured && pingMs>0)lead=Mathf.Clamp(pingMs*.001f,.035f,maxLead);
            else lead=Mathf.Min(lead,maxLead);
        }
        struct Input
        {
            public int sequence;
            public float at;
            public Vector2 value;
            public bool destination;
            public Vector2 Delta(Vector2 from,float distance)
            {
                if(!destination)return value*distance;
                var delta=value-from;
                return delta.magnitude<=1.1f?Vector2.zero:Vector2.ClampMagnitude(delta,distance);
            }
        }

        readonly List<Input> pending=new List<Input>(24);
        readonly Func<Vector2,Vector2,Vector2> sweep;
        Vector2 authority,goal,displayed;
        Input drive;
        float speed,receivedAt,lead=.035f;
        int pendingSwing;
        float swingSentAt;
        bool measured;
        public bool Active { get; private set; }
        public Vector2 Direction { get; private set; }

        public GuestMotion(Func<Vector2,Vector2,Vector2> sweep) { this.sweep=sweep; }

        public void Reset()
        {
            pending.Clear();
            pendingSwing=0;
            speed=0;
            Active=measured=false;
            lead=.035f;
            Direction=default;
        }

        public void Submit(BattleOrder order,int sequence,float now,Vector2 shown)
        {
            if(order.type!="move" && order.type!="moveTo")
            {
                if(order.type=="attack" || order.type=="wardAttackP0" || order.type=="skill" ||
                    order.type=="recall" || order.type=="summon")
                {
                    pending.Clear();
                    pendingSwing=order.type=="attack" && order.action=="cursorAttack"?sequence:0;
                    swingSentAt=now;
                    Active=false;
                    Direction=default;
                }
                return;
            }
            if(speed<=0 || now-receivedAt>stale || sequence<=0)return;
            // The stick packet immediately following A is for after launch.
            // Don't briefly walk on a pre-attack snapshot and snap back when
            // the host confirms windup. Only visual prediction is suspended.
            if(pendingSwing>0 && now-swingSentAt<stale)return;
            var point=new Vector2(order.x,order.z);
            bool click=order.type=="moveTo";
            if(!click)point=point.sqrMagnitude>.0025f?point.normalized:Vector2.zero;
            if(!Active && !click && point==Vector2.zero)return;
            if(!Active)goal=displayed=shown;
            Active=true;
            drive=new Input{sequence=sequence,at=now,value=point,destination=click};
            // A dragged stick can emit an input every render frame.
            if(pending.Count==64)pending.RemoveAt(0);
            pending.Add(drive);
        }

        public void Confirm(GuestMotionState state,Unit unit,Unit previous,float span,float now)
        {
            if(state.ack>=pendingSwing)pendingSwing=0;
            var next=new Vector2(unit.x,unit.z);
            var travel=next-authority;
            if(previous==null || !previous.alive || previous.spawnVersion163!=unit.spawnVersion163 ||
                previous.team!=unit.team || span<0 || span>Mathf.Max(.25f,stale) || now-receivedAt>.35f ||
                travel.magnitude>Mathf.Max(1.25f,span*state.speed*1.8f) || state.speed<=0 || unit.stun>0)
                Reset();
            receivedAt=now;
            authority=next;
            speed=unit.stun>0?0:Mathf.Clamp(state.speed,0,40);
            if(!Active)return;

            int count=0;
            while(count<pending.Count && pending[count].sequence<=state.ack)count++;
            if(count>0)
            {
                // Older rooms omit step and use 50 ms.
                float sample=Mathf.Clamp(now-pending[count-1].at-(state.step==.025f?.0125f:.025f),0,maxLead);
                lead=measured?Mathf.Lerp(lead,sample,.2f):sample;
                measured=true;
                pending.RemoveRange(0,count);
            }
            // Follow the actual segment for confirmed click-to-move paths.
            // A stopped or obstructed actor must not keep extrapolating.
            drive=new Input{value=state.moving && span>0?
                Vector2.ClampMagnitude(travel/(span*speed),1):Vector2.zero};
            goal=authority;
            float cursor=now-lead;
            foreach(var input in pending)
            {
                float end=Mathf.Clamp(input.at,cursor,now);
                goal=Advance(goal,end-cursor);
                cursor=end;
                drive=input;
            }
            goal=Advance(goal,now-cursor);
            // A late confirmation during a reversal can put the replayed goal
            // several units behind the visible foot. Only an actual discontinuity
            // in successive authority samples (checked above) warrants a snap.
        }

        Vector2 Advance(Vector2 from,float seconds)
        {
            var delta=drive.Delta(from,speed*seconds);
            return delta==Vector2.zero?from:from+sweep(from,delta);
        }

        public Vector2 Render(float now,float dt)
        {
            dt=Mathf.Clamp(dt,0,.05f);
            if(now-receivedAt>stale)
            {
                Reset();
                return authority;
            }
            if(pending.Count>0 && !drive.destination && drive.value==Vector2.zero)
            {
                Direction=default;
                return displayed;
            }
            var next=authority+Vector2.ClampMagnitude(Advance(goal,dt)-authority,Mathf.Min(3,speed*(maxLead+.05f)));
            Direction=sweep(displayed,next-goal);
            goal=next;
            var proposed=displayed+Direction;
            // Blend only the residual after replay. Direction changes take
            // effect immediately, without smoothing the player's input.
            var correction=Vector2.ClampMagnitude((goal-proposed)*(1-Mathf.Exp(-dt*18)),speed*dt);
            // During a reversal an older packet must not pull the hero back
            // faster than the local input can move them forward.
            if(pending.Count>0 && Vector2.Dot(correction,Direction)<0)
                correction=Vector2.ClampMagnitude(correction,Direction.magnitude*.5f);
            displayed=proposed+sweep(proposed,correction);
            if((displayed-goal).sqrMagnitude>.0001f && correction.sqrMagnitude>.00001f &&
                (displayed-proposed).sqrMagnitude<.0000001f)displayed=authority;
            if(pending.Count==0 && drive.value==Vector2.zero && (displayed-authority).sqrMagnitude<.0004f)
            {
                Active=false;
                displayed=authority;
            }
            return displayed;
        }
    }

    public sealed partial class Battlefield
    {
        GuestMotion guestMotion;
        // Mirror the host's slideHero substeps for walking prediction only.
        // Flash and skill indicators continue to use their own landing rules.
        Vector2 GuestWalk(Vector2 origin,Vector2 delta)
        {
            if(skillWalls.Count==0)return SkillLanding(origin,delta,false);
            var at=origin;
            int count=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.25f));
            var step=delta/count;
            for(int i=0;i<count;i++)
            {
                var next=at+step;
                if(!SkillClear(next) && !SlideGuest(at,step,ref next))break;
                at=next;
            }
            return at-origin;
        }

        bool SlideGuest(Vector2 at,Vector2 step,ref Vector2 next)
        {
            var limit=extent-3;
            next.x=Mathf.Clamp(next.x,-limit,limit);
            next.y=Mathf.Clamp(next.y,-limit,limit);
            // Both contacts at an inside bend share a single movement budget.
            for(int pass=0;pass<2;pass++)
            {
                float best=.65f*.65f;
                var normal=Vector2.zero;
                foreach(var wall in skillWalls)wall.ClosestContact(this,at,next,ref normal,ref best);
                if(best<.65f*.65f)
                {
                    float radius=normal.magnitude;
                    if(radius<1e-5f)return false;
                    normal/=radius;
                    // Leave a small margin even when the previous foot is
                    // almost touching. At high frame rates a float tangent
                    // can round back inside .65 and reject every new step.
                    next+=normal*(.6501f-radius-Vector2.Dot(next-at,normal));
                }
                if(Vector2.Dot(step,next-at)<=0)return false;
                next=at+Vector2.ClampMagnitude(next-at,step.magnitude);
                if(SkillClear(next))return true;
            }
            return false;
        }

        internal void ResetGuestMotion()
        {
            guestMotion?.Reset();
            previewCast=default;
            guestAck=0;
        }

        internal void ConfirmGuestMotion(Snapshot view,string id,int pingMs)
        {
            remoteClock??=new RemoteClock();
            remoteClock.Receive(view.time,Time.unscaledTime,pingMs>160);
            guestPingMs=pingMs;
            if(view.guestMotion!=null && string.IsNullOrEmpty(view.winner))
                foreach(var state in view.guestMotion)
                {
                    if(state.id!=id)continue;
                    if(view.balanceP0)view.brush34=state.brush34;
                    foreach(var u in view.units)
                        if(u.id==id && u.alive && u.kind=="hero")
                        {
                            guestMotion??=new GuestMotion(GuestWalk);
                            guestMotion.SetLatency(pingMs);
                            guestAck=state.ack;
                            if(u.stun>0)previewCast=default;
                            guestMotion.Confirm(state,u,followedActor?.unit,current==null?0:view.time-current.time,Time.unscaledTime);
                            return;
                        }
                }
            ResetGuestMotion();
        }

        internal void PredictOrder(BattleOrder order,int sequence)
        {
            if(guestMotion==null || followedActor==null)return;
            var foot=followedActor.root.transform.position;
            guestMotion.Submit(order,sequence,Time.unscaledTime,new Vector2(foot.x,foot.z));
        }

        void RenderGuestMotion()
        {
            if(followedActor==null || guestMotion?.Active!=true)return;
            var at=guestMotion.Render(Time.unscaledTime,Time.unscaledDeltaTime);
            followedActor.blendDuration=0;
            followedActor.path=default;
            followedActor.root.transform.position=followPoint=new Vector3(at.x,Height(at.x,at.y),at.y);
            if(CameraLocked && !Overview)FrameCamera();
            var delta=guestMotion.Direction;
            if(followedActor.sheet==null)return;
            if(followedActor.pose.row==2 && delta.sqrMagnitude>.000001f &&
                followedActor.motion.BeginPredictedStep(followedActor.unit))
                followedActor.pose=new OperatorMotion.Pose(1,0);
            if(followedActor.pose.row>1)return;
            if(Mathf.Abs(delta.x)>.12f*Mathf.Abs(delta.y))followedActor.image.flipX=delta.x<0;
        }
    }
}
