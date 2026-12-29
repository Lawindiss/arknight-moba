#if UNITY_EDITOR
using System;
using UnityEngine;

namespace AshLan
{
    public static class GuestMotionSmoke
    {
        static void Check(bool pass,string reason)
        {
            if(!pass)throw new InvalidOperationException("Guest motion: "+reason);
        }

        public static void Run()
        {
            VerifyMobileDecoder();
            VerifyPresentation();
            VerifyAdaptivePlayback();
            VerifyFragments();
            VerifyDelayedStop();
            VerifySwingTurn();
            foreach(int fps in new[]{30,60,120})
            {
                float dt=1f/fps;
                var motion=new GuestMotion((p,d)=>d);
                var state=new GuestMotionState{speed=10};
                var unit=new Unit{alive=true};
                motion.Confirm(state,unit,null,0,0);
                void Send(float x,int seq,float now) =>
                    motion.Submit(new BattleOrder{type="move",x=x},seq,now,default);
                Send(1,1,0);
                var first=motion.Render(0,dt);
                Check(first.x>0 && unit.x==0,"initial response or authority mutation");
                Send(-1,2,dt);
                var turn=motion.Render(dt,dt);
                Check(turn.x<first.x,"delayed reversal");
                Send(0,3,2*dt);
                Check(motion.Render(2*dt,dt)==turn,"sliding after release");
                state.ack=1;
                state.moving=true;
                var next=new Unit{alive=true,x=.5f};
                motion.Confirm(state,next,unit,.05f,.1f);
                Check(motion.Render(.1f,dt)==turn,"late ack overrode stop");
                state.ack=3;
                state.moving=false;
                for(int i=0;i<fps;i++)
                {
                    float t=.15f+i*dt;
                    if(i%(fps/10)==0)motion.Confirm(state,next,next,.1f,t);
                    if(motion.Active)motion.Render(t,dt);
                }
                Check(!motion.Active,"stop failed to settle");
                Send(1,4,1.15f);
                motion.Confirm(state,new Unit{alive=true,x=10},next,.05f,1.2f);
                Check(!motion.Active,"blink interpolated");
                state.speed=0;
                motion.Confirm(state,next,next,.05f,1.25f);
                Send(1,5,1.26f);
                Check(!motion.Active,"predicted while rooted");
                state.speed=10;
                motion.Confirm(state,next,next,.05f,1.3f);
                Send(1,6,1.31f);
                Check(motion.Render(1.6f,dt).x==next.x && !motion.Active,"stalled feed");
            }
            var wall=new GuestMotion((p,d)=>p.x+d.x>.35f?Vector2.zero:d);
            wall.Confirm(new GuestMotionState{speed=10},new Unit{alive=true},null,0,0);
            wall.Submit(new BattleOrder{type="moveTo",x=10},1,0,default);
            var position=Vector2.zero;
            for(int i=0;i<10;i++)position=wall.Render(i/60f,1f/60);
            Check(position.x>0 && position.x<=.35f,"click path crossed a wall");
            Debug.Log("GUEST_MOTION_PASS first-frame direction, turn, release, late ack, blink, lock, stale feed and wall at 30/60/120 Hz");
        }

        static void VerifySwingTurn()
        {
            var motion=new GuestMotion((p,d)=>d);
            var state=new GuestMotionState{speed=12,step=.025f};
            var unit=new Unit{alive=true};
            motion.Confirm(state,unit,null,0,0);
            var attack=new BattleOrder{type="attack",action="cursorAttack"};
            var turn=new BattleOrder{type="move",x=-1};
            motion.Submit(attack,1,.01f,default);
            motion.Submit(turn,2,.01f,default);
            Check(!motion.Active,"stick ran ahead of A");
            motion.Confirm(state,unit,unit,.025f,.05f);
            motion.Submit(turn,3,.06f,default);
            Check(!motion.Active,"old snapshot released A");
            state.ack=3;state.speed=0;
            motion.Confirm(state,unit,unit,.05f,.1f);
            motion.Submit(turn,4,.11f,default);
            Check(!motion.Active,"confirmed windup slid");
            state.ack=4;state.speed=12;
            motion.Confirm(state,unit,unit,.05f,.15f);
            motion.Submit(turn,5,.16f,default);
            Check(motion.Active && motion.Render(.16f,.016f).x<0,"no first turn after launch");
            var poses=new OperatorMotion();
            var clips=new[]{1f,1f,1f,1f,1f,1f,1f,1f};
            unit.hero="ray";unit.anim="idle";unit.attackDuration153=.55f;
            unit.attack188=new AttackMotion188{id=3,phase="windup",startedAt=1,launchAt=1.05f,endAt=2};
            Check(!poses.BeginPredictedStep(unit),"prediction interrupted windup");
            unit.attack188.phase="recovery";
            Check(poses.Sample(unit,null,1.05f,clips,.22f).row==2,"shot not shown at release");
            Check(poses.BeginPredictedStep(unit),"first predicted step kept recoil");
            Check(poses.Sample(unit,null,1.075f,clips,.22f).row==0,"predicted stop replayed recoil");
            unit.attack188=null;unit.hero=null;
            motion.Submit(attack,6,.17f,default);
            state.ack=6;
            motion.Confirm(state,unit,unit,.05f,.2f);
            motion.Submit(turn,7,.21f,default);
            Check(motion.Active,"rejected attack kept guest frozen");
            Debug.Log("GUEST_ATTACK_PASS attack, stick, old ack, windup, turn and rejection");
        }

        static void VerifyDelayedStop()
        {
            var motion=new GuestMotion((p,d)=>d);
            var state=new GuestMotionState{speed=16,step=.025f};
            var unit=new Unit{alive=true};
            motion.Confirm(state,unit,null,0,0);
            motion.Submit(new BattleOrder{type="move",x=1},1,0,default);
            Vector2 shown=default;
            for(int i=0;i<8;i++)shown=motion.Render(i*.02f,.02f);
            // The delayed sample is a legal step opposite to the last input.
            var late=new Unit{alive=true,x=-1.6f};
            motion.Confirm(state,late,unit,.1f,.16f);
            motion.Submit(new BattleOrder{type="move"},2,.16f,shown);
            Check(motion.Render(.16f,.02f)==shown,"late snapshot snapped on release");
            state.ack=2;
            motion.Confirm(state,late,late,.05f,.21f);
            var settling=motion.Render(.21f,.02f);
            Check(settling.x<shown.x && shown.x-settling.x<=.321f,"unbounded correction after stop");
        }

        static void VerifyFragments()
        {
            var parts=new SnapshotParts();
            byte[] Piece(int seq,int index,int length=1100)
            {
                int n=index==0?SnapshotParts.Payload:140;
                var bytes=new byte[SnapshotParts.Header+n];
                RoomFrames.PutSize(bytes,0,seq);
                RoomFrames.PutSize(bytes,4,length);
                bytes[8]=(byte)index;
                bytes[9]=2;
                RoomFrames.PutSize(bytes,14,seq);
                return parts.Read(bytes,0,bytes.Length);
            }
            Check(Piece(1,0)==null && Piece(1,0)==null,"partial or duplicate released");
            Check(Piece(2,1)==null && Piece(1,1)==null,"superseded assembly");
            var body=Piece(2,0);
            Check(body?.Length==1100 && RoomFrames.Sequence(body)==2,"reordering");
            Check(Piece(2,1)==null && Piece(3,0,SnapshotParts.Limit+1)==null &&
                Piece(3,32)==null,"duplicate or invalid fragment");
            Debug.Log("UDP_PARTS_PASS loss, reordering, duplication and bounds");
        }

        static void VerifyMobileDecoder()
        {
            var queue=new GuestFrameQueue();
            void Send(int n)=>queue.Submit(n,System.Text.Encoding.UTF8.GetBytes(
                "{\"time\":"+n+",\"units\":[],\"events\":[],\"roster\":[]}"));
            void Expect(int n)
            {
                RoomMessage message=null;
                Check(System.Threading.SpinWait.SpinUntil(()=>(message=queue.Poll())!=null,5000)
                    && message.snapshotSequence==n && message.decoded.time==n,"mobile frame "+n);
            }
            Send(1);Send(2);Send(3);
            Expect(1);Expect(3);
            Send(4);Send(5);queue.Reset();
            Send(6);Expect(6);
            Check(queue.Poll()==null,"stale data after reconnect");
            byte[] Body(byte[] frame)
            {
                var body=new byte[frame.Length-4];
                Buffer.BlockCopy(frame,4,body,0,body.Length);
                return body;
            }
            byte[] Raw(int n)=>System.Text.Encoding.UTF8.GetBytes(
                "{\"time\":"+n+",\"units\":[],\"padding\":\""+new string('x',512)+"\"}");
            var basis=new RoomDelta();
            foreach(int k in new[]{20,40})
            {
                var raw=Raw(k);
                basis.Set(k,raw,true);
                var body=Body(RoomFrames.PackBytes(raw,raw.Length,k));
                queue.RememberKey(k,body);
                queue.Submit(k,body,true);
                queue.Submit(k+1,Body(basis.Encode(Raw(k+1),k+1)),true);
            }
            Expect(20);Expect(41);
            Check(queue.DecodedDeltas==1,"skipped key lost during rollover");
            foreach(string kind in new[]{"move","moveTo"})
            {
                var frame=RoomFrames.Compact(113,new BattleOrder{type=kind,x=-1.25f,z=.875f});
                var msg=RoomFrames.Movement(Body(frame));
                Check(frame.Length==17 && msg.orderSequence==113 && msg.order.type==kind &&
                    msg.order.x==-1.25f && msg.order.z==.875f,"compact movement");
            }
            Debug.Log("MOBILE_DECODER_PASS coalescing, background JSON, session reset, ordered keys, compact movement");
        }

        static void VerifyAdaptivePlayback()
        {
            // After a clean start drop one in five 20 Hz samples, then
            // restore a clean stream at the faster, input-driven cadence.
            foreach(int fps in new[]{30,60,120})
            {
                var clock=new RemoteClock();
                var track=new RemoteTrack();
                int tick=0,stalls=0;
                float prior=0,lossReserve=0,cleanReserve=0,latest=0;
                for(int frame=0;frame<12*fps;frame++)
                {
                    float now=frame/(float)fps;
                    while(tick*.025f<=now+.00001f)
                    {
                        int n=tick;
                        tick+=n<280?2:1;
                        if(n>=80 && n<280 && n%10==0)continue;
                        latest=n*.025f;
                        clock.Receive(latest,now);
                        track.Push(latest,Vector3.right*latest);
                    }
                    clock.Advance(now);
                    float x=track.At(clock.Cursor).x;
                    Check(x>=prior && x<=latest && latest-clock.Cursor<.181f,"adaptive playback range");
                    if(now>3 && now<7 && x==prior)stalls++;
                    if(frame==fps)cleanReserve=clock.Reserve;
                    if(frame==6*fps)lossReserve=clock.Reserve;
                    prior=x;
                }
                Debug.Log($"REMOTE_CLOCK fps={fps} clean={cleanReserve:F3} loss={lossReserve:F3} recovery={clock.Reserve:F3} stalls={stalls}");
                Check(stalls==0 && lossReserve>.095f && lossReserve>cleanReserve && clock.Reserve<.055f,
                    "loss coverage and recovery at "+fps);
                int epoch=clock.Epoch;
                clock.Receive(latest+.05f,13);
                Check(clock.Epoch!=epoch,"long gap retained old movement");
            }
            var delayed=new RemoteClock();
            delayed.Receive(1,1,true);
            delayed.Receive(1.25f,1.25f,true);
            Check(delayed.Epoch==1 && delayed.Reserve>.16f,"tunnel burst");
            delayed.Receive(2,2,true);
            Check(delayed.Epoch==2,"stale stream kept old position");
            var repeated=new RemoteTrack();
            repeated.Push(0,Vector3.zero);
            repeated.Push(.05f,Vector3.forward);
            repeated.Push(.05f,Vector3.right);
            Check(repeated.At(.025f)==Vector3.right*.5f,"same-tick correction flushed history");
        }

        static void VerifyPresentation()
        {
            var cast=new GuestCast();
            var hero=new Unit{alive=true,skillLv=new[]{1,1,1}};
            var skill=new BattleOrder{type="skill",i=1};
            int pose=0;
            float phase=0;
            cast.Begin(hero,skill,7,0,.4f);
            cast.Draw(6,0,ref pose,ref phase);
            Check(pose==4,"skill startup");
            phase=.01f;
            cast.Draw(7,.1f,ref pose,ref phase);
            Check(pose==4 && phase>=.24f,"confirmed cast restarted");
            pose=0;
            cast.Begin(hero,skill,8,.2f,.4f);
            cast.Draw(8,.25f,ref pose,ref phase);
            Check(pose==0,"rejected cast");
            cast.Begin(hero,skill,9,.3f,.4f);
            cast.Draw(8,.7f,ref pose,ref phase);
            Check(pose==0,"expired cast");

            var clock=new RemoteClock();
            var track=new RemoteTrack();
            int tick=0,stalls=0;
            float previous=0;
            for(int frame=0;frame<300;frame++)
            {
                float now=frame/100f;
                while(now>=tick*.05f+(tick%2==0?0:.03f))
                {
                    clock.Receive(tick*.05f,now);
                    track.Push(tick*.05f,Vector3.right*tick*.5f);
                    tick++;
                }
                clock.Advance(now);
                float x=track.At(clock.Cursor).x;
                Check(x>=previous && x<=.5f*(tick-1),"remote rewind or extrapolation");
                if(frame>50 && x==previous)stalls++;
                previous=x;
            }
            Check(stalls<3,"remote jitter stalls "+stalls);
            clock.Advance(5);
            Check(track.At(clock.Cursor).x==.5f*(tick-1),"stall beyond final position");
            Debug.Log("GUEST_PRESENTATION_PASS preview, confirm, rejection, timeout, jitter stalls="+stalls);
        }
    }
}
#endif
