using UnityEngine;

namespace AshLan
{
    // Only the wind-up is speculative. All events, costs, projectiles and
    // targets still come from the combat VM. Don't restart a confirmed clip.
    internal struct GuestCast
    {
        int input,row;
        float start,windup,timeout;
        bool confirmed;

        public void Begin(Unit me,BattleOrder order,int sequence,float now,float duration,int pingMs=0)
        {
            int slot=order.i;
            if((uint)slot>=3 || sequence<=0 || !me.alive || me.stun>0 || me.skillLv==null ||
                slot>=me.skillLv.Length || me.skillLv[slot]<=0 || order.p?.cancel==true ||
                order.p?.release==true || me.logos195?.Active(slot)==true)return;
            input=sequence;
            row=3+slot;
            start=now;
            timeout=Mathf.Clamp(pingMs*.001f+.10f,.32f,.50f);
            windup=Mathf.Clamp(duration*.25f,.045f,.14f);
            confirmed=false;
        }

        public void Draw(int ack,float now,ref int pose,ref float phase)
        {
            if(input==0)return;
            float age=now-start;
            if(age<0 || age>timeout || pose>=6){this=default;return;}
            float preview=.25f*Mathf.Clamp01(age/windup);
            if(ack>=input || confirmed)
            {
                if(pose!=row || phase>=preview){this=default;return;}
                confirmed=true;
                phase=preview;
                return;
            }
            pose=row;
            phase=preview;
        }
    }

    // One playback clock for all remote heroes. Keep enough time in reserve
    // for recent delivery jitter, without extrapolating into fog or past a stop.
    internal sealed class RemoteClock
    {
        // Cover late packets AND missing packets. A 100 ms hole can arrive
        // exactly on the server timeline, with zero measured clock jitter.
        const float Margin=.01f,MinReserve=.04f,MaxReserve=.155f;
        float stamp,arrival,updated,rate=1;
        bool initialized;
        public float Cursor {get;private set;}
        internal float Reserve {get;private set;}
        internal int Epoch {get;private set;}

        internal float MaxSpan {get;private set;}=.21f;
        public void Receive(float tick,float now,bool highLatency=false)
        {
            MaxSpan=highLatency?.30f:.21f;
            float span=tick-stamp;
            if(!initialized || span<0 || span>Mathf.Max(.25f,MaxSpan) || now-arrival>.3f || now<arrival)
            {
                Epoch++;
                Reserve=.06f;
                Cursor=tick-Reserve;
                rate=1;
                initialized=true;
            }
            else
            {
                Advance(now);
                if(span==0)return;
                // Track a decaying peak, in seconds of simulation time. This
                // releases 35 ms of extra delay per stable second at either Hz.
                float gap=Mathf.Max(span,now-arrival);
                Reserve=Mathf.Clamp(Mathf.Max(gap+Margin,Reserve-.035f*span),MinReserve,highLatency?.205f:MaxReserve);
                // Slow down to fill, then catch up without rewinding a hero.
                rate=Mathf.Clamp(1+(tick-Cursor-Reserve)*5,.82f,1.15f);
                Cursor=Mathf.Max(Cursor,tick-(highLatency?.23f:.18f));
            }
            updated=arrival=now;
            stamp=tick;
        }

        public void Advance(float now)
        {
            Cursor=Mathf.Min(stamp,Cursor+Mathf.Max(0,now-updated)*rate);
            updated=now;
        }
    }

    internal sealed class RemoteTrack
    {
        // Include the sample before the longest playback limit even when
        // orders temporarily raise the delivery rate to 40 Hz.
        readonly (float time,Vector3 position)[] points=new (float,Vector3)[12];
        int count;
        internal int Epoch {get;}
        public RemoteTrack(int epoch=0) { Epoch=epoch; }
        public void Push(float time,Vector3 point)
        {
            if(count>0 && points[count-1].time==time){points[count-1]=(time,point);return;}
            if(count>0 && points[count-1].time>time)count=0;
            if(count==points.Length)
            {
                count--;
                System.Array.Copy(points,1,points,0,count);
            }
            points[count++]=(time,point);
        }
        public Vector3 At(float time)
        {
            for(int i=1;i<count;i++)
            {
                var b=points[i];
                if(b.time<time)continue;
                var a=points[i-1];
                return Vector3.Lerp(a.position,b.position,Mathf.InverseLerp(a.time,b.time,time));
            }
            return points[count-1].position;
        }
    }

    public sealed partial class Battlefield
    {
        GuestCast previewCast;
        int guestAck,guestPingMs;
        RemoteClock remoteClock;

        internal void PreviewSkill(BattleOrder command,int sequence)
        {
            var a=followedActor;
            if(guestMotion==null || a?.sheet==null || (uint)command.i>=3)return;
            previewCast.Begin(a.unit,command,sequence,Time.unscaledTime,a.sheet.sourceDurations[3+command.i],guestPingMs);
            DrawPose(a,Mathf.Clamp(Time.unscaledTime-poseReceivedAt,0,.15f));
        }

        bool PlaceRemote(Actor actor,Unit unit,float span,Vector3 target)
        {
            var old=actor.unit;
            if(remoteClock==null || !SmoothMovement || unit.kind!="hero" || !unit.alive ||
                !string.IsNullOrEmpty(current.winner))return false;
            var track=actor.remote;
            float max=Mathf.Clamp(unit.speed*span*1.9f,1.25f,4);
            if(track==null || track.Epoch!=remoteClock.Epoch || old==null || !old.alive || old.team!=unit.team ||
                old.spawnVersion163!=unit.spawnVersion163 || span<0 || span>remoteClock.MaxSpan ||
                new Vector2(unit.x-old.x,unit.z-old.z).sqrMagnitude>max*max)
                track=actor.remote=new RemoteTrack(remoteClock.Epoch);
            track.Push(current.time,target);
            actor.path=default;
            actor.blendDuration=0;
            actor.root.transform.position=track.At(remoteClock.Cursor);
            return true;
        }
    }
}
