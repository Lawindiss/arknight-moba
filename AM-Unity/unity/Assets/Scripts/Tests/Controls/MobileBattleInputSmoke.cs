#if UNITY_EDITOR
using System;
using UnityEngine;

namespace AshLan
{
    public static class MobileBattleInputSmoke
    {
        internal static void Check(bool condition,string test)
        {
            if(!condition)throw new InvalidOperationException("Mobile battle input verification failed: "+test);
        }

        static MobileBattleLayout Landscape(int width,int height,Rect cutout)
        {
            float scale=Mathf.Clamp(Mathf.Min(width/800f,height/480f),.5f,2.5f);
            var area=new Rect(0,0,width/scale,height/scale);
            var safe=MobileBattleLayout.SafeArea(area,cutout,height,scale);
            var panel=MobileBattleLayout.Panel(area,safe);
            var dock=new Rect(safe.center.x-301,safe.yMax-62,602,56);
            var mini=new Rect(safe.x+5,safe.y+5,112,112);
            var layout=new MobileBattleLayout(safe,dock,mini);
            foreach(var r in new[]{panel,mini,dock,layout.Pad,layout.Attack,layout.Cancel,
                layout.Skill(0),layout.Skill(1),layout.Skill(2),layout.Skill(3)})
                Check(r.x>=safe.x && r.y>=safe.y && r.xMax<=safe.xMax && r.yMax<=safe.yMax,"unsafe control "+r);
            Check(!layout.Pad.Overlaps(dock) && !layout.Attack.Overlaps(dock) &&
                !layout.Skill(2).Overlaps(layout.Attack),"dock overlap");
            var targets=new[]{layout.Pad,layout.Attack,layout.LastHit,layout.Tower,layout.Cancel,
                layout.Skill(0),layout.Skill(1),layout.Skill(2),layout.Skill(3),layout.Zoom,layout.Follow};
            for(int i=0;i<targets.Length;i++)
            {
                Check(safe.Contains(targets[i].min) && safe.Contains(targets[i].max) && !targets[i].Overlaps(dock),
                    "control outside safe area "+i);
                for(int j=0;j<i;j++)Check(!targets[j].Overlaps(targets[i]),"touch overlap "+i+"/"+j);
            }
            var live=new MobileBattleLayout(safe,MobileBattleLayout.BattleAnchor(safe),mini,true);
            var buttons=new[]{live.Summon(0),live.Summon(1),live.Utility(0),live.Utility(1),live.Shop,
                live.Score,live.Menu,live.Expand,live.Pad,live.Attack,live.LastHit,live.Tower,live.Skill(0),live.Skill(1),live.Skill(2),live.Skill(3),live.Signal,live.Reinforce,live.Attributes};
            for(int i=0;i<buttons.Length;i++)
            {
                Check(safe.Contains(buttons[i].min) && safe.Contains(buttons[i].max),"button inset "+i);
                for(int j=0;j<i;j++)Check(!buttons[j].Overlaps(buttons[i]),"control overlap "+i+"/"+j);
            }
            for(int i=0;i<Battlefield.PortraitTargets.Capacity;i++)
            {
                var portrait=live.Portrait(i);
                Check(safe.Contains(portrait.min) && safe.Contains(portrait.max),"portrait safe area "+i);
                foreach(var button in buttons)Check(!portrait.Overlaps(button),"portrait overlap "+i+" "+button);
                for(int n=0;n<3;n++)Check(!portrait.Overlaps(live.Learn(n)),"portrait covered level-up");
                for(int j=0;j<i;j++)Check(!portrait.Overlaps(live.Portrait(j)),"portrait spacing");
                Check(live.SpellAt(portrait.center+Vector2.up*portrait.height*.5f,4,true,true,out _)<0,
                    "skill stole portrait tap");
            }
            foreach(int slots in new[]{3,4})
            {
                for(int i=0;i<slots+2;i++)
                {
                    var key=i<slots?live.Skill(i):live.Summon(i-slots);
                    var edge=key.center+Vector2.right*(key.width*.57f);
                    Check(live.SpellAt(edge,slots,true,true,out var summon)==(i<slots?i:i-slots) && summon==(i>=slots),
                        "skill rim capture "+i+" with "+slots+" skills");
                }
                foreach(var other in new[]{live.Attack,live.Tower,live.LastHit,live.Learn(0),live.Learn(1),
                    live.Learn(2),live.Utility(0),live.Utility(1),live.Mini,live.Shop,live.Menu,live.Cancel})
                    Check(live.SpellAt(other.center,slots,true,true,out _)<0,"skill stole neighbouring control");
            }
            var custom=new TouchButtons();
            custom.keys[1].offset=new Vector2(-10,-6);
            custom.keys[1].percent=500;
            custom.keys[5].offset=new Vector2(-72,0);
            custom.keys[5].percent=80;
            var restored=TouchButtons.Parse(JsonUtility.ToJson(custom));
            Check(restored!=null && restored.keys[1].Size==125,"saved button size limit");
            var draft=restored.Copy();
            draft.keys[1].percent=10;
            Check(draft.keys[1].Size==75 && restored.keys[1].Size==125,"draft leaked into live settings");
            var edited=new MobileBattleLayout(safe,live.Dock,mini,true,restored);
            Check(Mathf.Approximately(edited.Attack.width,live.Attack.width*1.25f) &&
                edited.Attack.center!=live.Attack.center && edited.Tower==live.Tower &&
                edited.Skill(2)==live.Skill(2) && edited.Shop==live.Shop,"independent button anchors");
            Check(edited.SpellAt(edited.Skill(0).center,4,true,true,out var isSummon)==0 &&
                !isSummon && edited.SpellAt(live.Skill(0).center,4,true,true,out _)!=0,"custom skill hit box");
            Check(!TouchButtons.Blocked(edited,5,default),"legal skill move rejected");
            draft.keys[5].offset=(live.Tower.center-live.Skill(0).center)/live.UnitScale;
            Check(TouchButtons.Blocked(new MobileBattleLayout(safe,live.Dock,mini,true,draft),5,default),
                "overlapping skill accepted");
            draft.keys[0].offset=new Vector2(-10000,10000);
            var clamped=new MobileBattleLayout(safe,live.Dock,mini,true,draft);
            Check(clamped.Pad.xMin>=safe.xMin-.01f && clamped.Pad.yMax<=safe.yMax+.01f,"unsafe joystick");
            var stick=new MobileTouchState();
            stick.Read(clamped,new[]{new BattleTouch(2,TouchPhase.Began,clamped.Pad.center)},1,false);
            stick.Read(clamped,new[]{new BattleTouch(2,TouchPhase.Moved,clamped.Pad.center+Vector2.right*60)},1,false);
            Check(stick.Steering && Mathf.Abs(stick.Move.y)<.001f,"bottom joystick jumped toward dock");
            var bottom=new Vector2(area.center.x,area.yMax);
            Check(LanClient.EdgeDirection(area,LanClient.CameraCursor(area,bottom))==Vector2.down &&
                LanClient.EdgeDirection(area,area.center)==Vector2.zero,"camera scroll direction");
            Check(area.Contains(LanClient.CameraCursor(area,bottom)) &&
                LanClient.CameraCursor(area,bottom).y>area.yMax-1 &&
                !area.Contains(LanClient.CameraCursor(area,bottom+Vector2.up)) &&
                LanClient.CameraCursor(area,area.center)==area.center,"camera bottom pixel");
            Check(area.Contains(LanClient.CameraCursor(area,bottom+Vector2.up*12,12)),"training bottom edge");
            var extra=live.Skill(3).center;
            Check(live.SpellAt(extra,3,true,true,out _)<0,"invisible fourth slot took a world tap");
            foreach(var direction in new[]{Vector2.left,Vector2.up,Vector2.right,Vector2.down})
            {
                var state=new MobileTouchState();
                var down=new[]{new BattleTouch(1,TouchPhase.Began,extra)};
                var up=new[]{new BattleTouch(1,TouchPhase.Ended,extra+direction*52)};
                Check(state.Read(live,down,1,false,4,true,true)==MobileAction.Aim && state.Slot==3,
                    "fourth skill not selected");
                Check(state.Read(live,up,1,true,4,true,true)==MobileAction.Cast && state.Slot==3,
                    "fourth skill swipe lost");
            }
            var upper=MobileBattleLayout.ToGui(new Vector2(cutout.xMin,cutout.yMax),height,scale);
            Check(upper==safe.min,"bottom-left pixel to top-left GUI conversion");
            return layout;
        }

        public static string Verify()
        {
            string result=VerifyGestures();
            LanClient.VerifyMobileScene();
            return result+", camera projection, shop, scoreboard, tactics and queued orders";
        }

        static void VerifyExitGestures()
        {
            var press=new BattleExitPress();
            var stay=new Rect(240,170,170,44);
            var leave=new Rect(52,170,170,44);
            var none=BattleExitPress.Action.None;
            var end=BattleExitPress.Action.Leave;
            BattleExitPress.Action Read(TouchPhase phase,Vector2 p,int finger=3)=>
                press.Read(finger,phase,p,stay,leave);
            var at=leave.center;
            Check(Read(TouchPhase.Ended,at)==none,"stray release");
            Check(Read(TouchPhase.Began,at)==none,"wait for release");
            Check(Read(TouchPhase.Ended,at)==end,"single tap exits");
            Check(Read(TouchPhase.Ended,at)==none,"duplicate release");
            Read(TouchPhase.Began,at);
            Read(TouchPhase.Moved,stay.center);
            Check(Read(TouchPhase.Ended,at)==none,"slide off and back");
            Read(TouchPhase.Began,at);
            Check(Read(TouchPhase.Ended,at,4)==none,"different finger");
            Read(TouchPhase.Began,at);
            Check(Read(TouchPhase.Canceled,at)==none && Read(TouchPhase.Ended,at)==none,"system cancel");
            Read(TouchPhase.Began,at);
            leave.x+=3;
            Check(Read(TouchPhase.Ended,at)==none,"window resized");
            Read(TouchPhase.Began,stay.center);
            Check(Read(TouchPhase.Ended,stay.center)==BattleExitPress.Action.Stay,"resume tap");
            Read(TouchPhase.Began,at);
            Check(Read(TouchPhase.Stationary,at)==none && Read(TouchPhase.Ended,at)==end,"release after pause");
            Debug.Log("EXIT_GESTURES_PASS single tap drag finger cancel resize stay duplicate release");
        }

        public static string VerifyGestures()
        {
            VerifyExitGestures();
            var ctrl=new AttributeShortcut();
            Check(!ctrl.Read(true,true,false,false) && ctrl.Read(false,false,true,false),"tap Ctrl to inspect");
            Check(!ctrl.Read(true,true,false,true) && !ctrl.Read(false,false,true,false),"simultaneous skill upgrade");
            Check(!ctrl.Read(true,true,false,false) && !ctrl.Read(false,true,false,true) && !ctrl.Read(false,false,true,false),"Ctrl chord");
            Check(!ctrl.Read(true,true,false,false) && !ctrl.Read(false,false,false,false) && !ctrl.Read(false,false,true,false),"lost key release");
            Landscape(800,480,new Rect(0,0,800,480));
            Landscape(1920,1080,new Rect(0,0,1830,1080));
            Landscape(2048,1536,new Rect(0,36,2048,1500));
            var layout=Landscape(2400,1080,new Rect(120,36,2280,1020));
            var state=new MobileTouchState();
            MobileAction Read(bool armed,params BattleTouch[] touches)=>state.Read(layout,touches,touches.Length,armed);
            BattleTouch Down(int id,Vector2 point)=>new BattleTouch(id,TouchPhase.Began,point);
            BattleTouch Move(int id,Vector2 point)=>new BattleTouch(id,TouchPhase.Moved,point);
            BattleTouch Up(int id,Vector2 point)=>new BattleTouch(id,TouchPhase.Ended,point);
            var right=layout.Pad.center+Vector2.right*42;
            var world=layout.Safe.center;
            var button=layout.Skill(1).center;
            var drag=button+Vector2.up*52;
            state.FixedStick=true;
            Read(false,Down(5,layout.Pad.center));
            Read(false,Move(5,right+Vector2.right*70));
            Check(state.StickCenter==layout.Pad.center && state.Move==Vector2.right,"fixed joystick");
            Read(false,Up(5,right));
            state.FixedStick=false;
            state.CompactAim=true;
            Check(Read(false,Down(5,button))==MobileAction.Aim,"compact aim initial hit");
            Read(true,Move(5,button+Vector2.up*38));
            Check(state.DragRadius==38 && Mathf.Abs(state.AimDelta.magnitude-52)<.01f,"compact aim full range");
            Check(Read(true,Up(5,layout.Cancel.center))==MobileAction.Cancel,"compact cancel");
            state.CompactAim=false;
            state.Reset();
            Check(Read(false,Down(4,right),Down(8,layout.Pad.center))==MobileAction.None &&
                state.Move==Vector2.right,"occupied pad leaked a field order");
            Check(Read(false,Move(8,layout.Pad.center))==MobileAction.None &&
                state.Move==Vector2.zero,"missing movement finger while another touch remains");
            var fire=layout.Attack.center;
            MobileAction Sample(float now,params BattleTouch[] fingers)=>
                state.Read(layout,fingers,fingers.Length,false,extended:true,sampleTime:now);
            Sample(.1f,Down(2,button));
            Check(Sample(.19f,Up(2,button+Vector2.one*2))==MobileAction.None && state.QuickTap,"quick tap with jitter");
            Sample(.3f,Down(2,button));
            Check(Sample(.6f,Up(2,button))==MobileAction.None && !state.QuickTap,"long press stays manual");
            Sample(0,Down(2,button));
            Sample(.49f,Move(2,button));
            Check(!state.ShowingDescription,"description opened too early");
            Sample(.51f,Move(2,button+Vector2.one*2));
            Check(state.ShowingDescription,"stationary inspection with jitter");
            Check(Sample(.55f,Up(2,button))==MobileAction.Cancel && !state.ShowingDescription && !state.QuickTap,
                "inspection release must not cast");
            Sample(0,Down(2,button));
            Sample(.51f,Move(2,button));
            Sample(.55f,Move(2,drag));
            Check(!state.ShowingDescription && Sample(.6f,Up(2,drag))==MobileAction.Cast,"aim after inspection");
            Sample(0,Down(2,button));
            state.InspectSkill();
            Sample(.51f,Move(2,button));
            Check(state.ShowingDescription && Sample(.6f,Up(2,drag))==MobileAction.Cancel,"blocked skill inspection");
            Sample(.7f,Down(2,button));
            Check(Sample(.74f,Up(2,drag))==MobileAction.Cast && !state.QuickTap,"fast swipe beats smart cast");
            Sample(1,Down(7,right));
            Sample(1.01f,Move(7,right+Vector2.right*40));
            var basePoint=state.StickCenter;
            Check(Sample(1.04f,Down(2,fire))==MobileAction.Attack && state.Move==Vector2.right &&
                state.StickCenter==basePoint,"attack down lost floating pad");
            Sample(1.05f,Move(7,right+Vector2.right*40),Move(2,fire));
            Sample(1.07f,Up(2,fire));
            Check(state.Move==Vector2.right && state.StickCenter==basePoint,"attack up lost stick");
            Sample(1.08f,Move(7,basePoint-Vector2.right*42),Down(2,fire));
            Check(state.Move==Vector2.left,"change direction during attack");
            Sample(1.09f,Up(7,basePoint),Move(2,fire));
            Check(!state.Steering && state.Move==Vector2.zero,"real lift wins over attack");
            Sample(2,Down(7,right),Down(2,fire));
            Sample(2.12f,Move(2,fire));
            Check(!state.Steering,"missing thumb timeout");
            Sample(3,Down(7,right),Down(2,fire));
            Sample(3.01f,new BattleTouch(7,TouchPhase.Canceled,right),Move(2,fire));
            Check(!state.Steering,"canceled thumb");
            state.Reset();
            Sample(4,Down(7,right),Down(2,fire));
            Check(Sample(4.02f,Move(7,right))==MobileAction.None && state.Attacking,
                "one missing attack sample must neither fire nor drop the held attack");
            Check(Sample(4.04f,Move(7,right),Move(2,fire))==MobileAction.Attack && !state.AttackStarted,
                "restored attack finger restarted the gesture");
            Sample(4.15f,Move(7,right));
            Check(!state.Attacking && state.Steering,"lost attack finger stayed captured");
            Sample(4.2f,Move(7,right),Down(2,fire));
            Check(Sample(4.21f,Move(7,right),new BattleTouch(2,TouchPhase.Canceled,fire))==MobileAction.None &&
                !state.Attacking,"OS cancelled attack fired");
            state.Reset();
            Check(Read(false,Down(2,button),Down(7,right))==MobileAction.Aim &&
                state.Move==Vector2.right && state.Slot==1,"simultaneous stick and skill");
            Check(Read(true,Move(7,right),Move(2,drag))==MobileAction.None && state.Dragging &&
                state.Move==Vector2.right,"finger order changed");
            Check(Read(true,Up(2,drag),Move(7,right))==MobileAction.Cast && state.Move==Vector2.right &&
                state.Delta==Vector2.up*52,"release casts once and keeps moving");
            Check(Read(false,Move(7,right))==MobileAction.None,"lingering cast");
            Check(Read(false,Up(7,right))==MobileAction.None && state.Move==Vector2.zero,"release stops movement");

            Check(Read(false,Down(2,button))==MobileAction.Aim && Read(true,Up(2,button))==MobileAction.None &&
                Read(true,Down(2,world))==MobileAction.Field,"tap to arm and confirm");
            Check(Read(false,Down(2,button))==MobileAction.Aim && Read(true,Move(2,drag))==MobileAction.None &&
                Read(true,Up(2,button))==MobileAction.Cancel,"drag back to center");
            foreach(var point in new[]{layout.Cancel.center,layout.Dock.center,new Vector2(0,100)})
                Check(Read(false,Down(0,button))==MobileAction.Aim && Read(true,Up(0,point))==MobileAction.Cancel,
                    "outside, dock or cancel release");
            Check(Read(false,Down(2,button))==MobileAction.Aim &&
                Read(true,new BattleTouch(2,TouchPhase.Canceled,drag))==MobileAction.Cancel,"OS cancellation");
            Check(Read(false,Down(2,button))==MobileAction.Aim &&
                Read(true,Down(8,right))==MobileAction.Cancel && state.Move==Vector2.right,"lost casting finger");
            Check(Read(true,Down(6,layout.Cancel.center))==MobileAction.Cancel,"cancel selected aim");
            Check(Read(false,Down(1,layout.Dock.center))==MobileAction.None &&
                Read(false,Down(1,new Vector2(0,100)))==MobileAction.None,"HUD and notch eat touches");
            Check(Read(false,Down(1,layout.Mini.center))==MobileAction.Minimap &&
                Read(false,Down(1,layout.Attack.center))==MobileAction.Attack,"minimap and attack hit boxes");

            foreach(int slot in new[]{0,1,2})
            foreach(var direction in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down})
            {
                var start=layout.Skill(slot).center;
                var end=start+direction*52;
                Check(Read(false,Down(4,start))==MobileAction.Aim && Read(true,Up(4,end))==MobileAction.Cast,
                    "all skill directions fit the safe area");
                var offset=MobileTouchState.GroundOffset(state.Delta,18,.83f);
                Check(Mathf.Abs(offset.magnitude-18)<.001f && offset.normalized==new Vector2(direction.x,-direction.y),
                    "camera projection axis and range");
            }
            state.Reset();
            Check(Sample(4,Down(4,right),Down(1,button))==MobileAction.Aim,"skill start while walking");
            Check(Sample(4.02f,Move(1,button+Vector2.left*7))==MobileAction.None &&
                state.Dragging && state.Steering,"short drag and thumb sample gap");
            Check(Sample(4.04f,Move(4,right))==MobileAction.None && state.CapturingSkill &&
                state.Dragging,"single missing skill sample");
            Check(Sample(4.06f,Up(1,drag),Move(4,right))==MobileAction.Cast && state.Steering,
                "release after sample gap");
            Sample(4.2f,Move(4,right),Down(1,button));
            Check(Sample(4.23f,Up(1,drag))==MobileAction.Cast && !state.Steering &&
                state.Move==Vector2.zero,"last finger released with missing movement thumb");
            Sample(5,Down(4,right),Down(1,button));
            Check(Sample(5.1f,Move(4,right))==MobileAction.Cancel && !state.CapturingSkill &&
                Sample(5.11f,Up(1,drag),Move(4,right))==MobileAction.None,"expired touch must not cast");
            state.Reset(true);
            Check(Sample(6,Move(4,right),Down(8,button))==MobileAction.Aim && !state.Steering,
                "new skill after closing panel with other finger held");
            Check(Sample(6.02f,Move(4,right),new BattleTouch(8,TouchPhase.Canceled,drag))==MobileAction.Cancel,
                "explicit cancellation during steering");
            state.Reset();
            Check(Sample(7,Down(1,layout.Mini.center))==MobileAction.Minimap &&
                Sample(7.02f,Move(1,layout.Mini.center),Down(3,button))==MobileAction.Aim,
                "minimap held while pressing skill");
            state.Reset();
            MobileAction Ping(float now,params BattleTouch[] samples)=>state.Read(layout,samples,samples.Length,false,4,
                extended:true,sampleTime:now,allowPan:true,allowPings:true);
            var pin=layout.Mini.center;
            Check(Ping(8,Down(1,pin))==MobileAction.MapHold && Ping(8.1f,Up(1,pin))==MobileAction.Minimap,
                "short map tap");
            Check(Ping(9,Down(1,pin))==MobileAction.MapHold &&
                Ping(9.1f,Move(1,pin+Vector2.right*20))==MobileAction.Minimap &&
                Ping(9.7f,Move(1,pin))==MobileAction.Minimap,"map drag armed a ping");
            Check(Ping(10,Down(2,pin),Down(4,right))==MobileAction.MapHold &&
                Ping(10.29f,Move(4,right),Move(2,pin))==MobileAction.MapHold &&
                Ping(10.31f,Move(4,right),Move(2,pin+Vector2.one))==MobileAction.PingWheel &&
                Ping(10.5f,Up(2,pin+Vector2.right*40),Move(4,right))==MobileAction.PingRelease &&
                state.MapTarget==pin && state.Move==Vector2.right,"steer and ping");
            Check(Ping(11,Down(3,layout.Signal.center))==MobileAction.MapHold &&
                Ping(11.4f,Move(3,layout.Signal.center))==MobileAction.MapHold &&
                Ping(11.6f,Move(3,world))==MobileAction.MapHold &&
                Ping(11.91f,Move(3,world))==MobileAction.PingWheel &&
                Ping(12,new BattleTouch(3,TouchPhase.Canceled,world))==MobileAction.None,"drag signal and OS cancel");
            Ping(13,Down(3,pin));Ping(13.4f,Move(3,pin));
            Check(Ping(13.5f,Down(5,button),Move(3,pin))==MobileAction.Aim && !state.HoldingMap,
                "skill must take priority over pending map gesture");
            Debug.Log("TOUCH_PING_PASS tap, drag, 300ms hold, signal drag, two fingers, cancel, skill priority");
            state.Reset();
            var diagonal=MobileTouchState.GroundOffset(new Vector2(18,-18),20,.8f);
            Check(Mathf.Abs(diagonal.x-diagonal.y*.8f)<.001f && diagonal.magnitude<20,"camera pitch and partial range");

            state.Reset(true);
            Check(Read(false,Move(1,world),Down(2,right))==MobileAction.None && state.Move==Vector2.zero,
                "shop or paused fingers cannot bleed through");
            Read(false);
            Check(Read(false,Down(1,right))==MobileAction.None && state.Move==Vector2.right,"new press after resume");
            var gate=new MobileInputGate();
            Check(gate.Update(false,true) && gate.Blocked && !gate.Paused,"keyboard focus loss");
            Check(!gate.Update(true,true) && gate.Paused,"pause after focus loss");
            Check(!gate.Update(false,false) && gate.Blocked,"focus cannot bypass pause");
            Check(gate.Update(true,false) && !gate.Blocked && !gate.Update(true,false),"resume exactly once");
            Check(gate.Update(true,true) && !gate.Update(false,true) && !gate.Update(true,false) &&
                gate.Blocked && gate.Update(false,false),"pause-first callback order");
            var movement=new MovementInput();
            Check(movement.Read(Vector2.right,0,true,false) && !movement.Read(Vector2.zero,.01f,true,false) &&
                movement.ReleasePending && movement.Read(Vector2.zero,.02f,false,true) && !movement.AfterTick(),
                "pause cancels pending tick release");
            var stats=new MobileFrameStats();
            for(int i=0;i<1800;i++)Check(!stats.Read(i/60.0,i,i==2?2:0,out _),"premature frame report");
            Check(stats.Read(30,1800,0,out var sample) && sample.elapsedMs==30000 && sample.rendered==1800 &&
                sample.updates==1800 && sample.touches==2 && sample.p95Ms==17 && sample.long50==0,"frame timing window");
            var quality=new MobileRenderBudget();
            var fast=sample;
            var slow=new MobileFrameStats.Sample{elapsedMs=30000,updates=900,p95Ms=37};
            quality.Observe(slow);
            Check(!quality.TryReduce(2400,1080,false,out _,out _),"single spike reduced resolution");
            quality.Observe(fast);
            quality.Observe(slow);
            Check(!quality.TryReduce(2400,1080,false,out _,out _),"healthy window must reset budget");
            quality.Observe(slow);
            Check(!quality.TryReduce(2400,1080,true,out _,out _),"resize during drag");
            Check(quality.TryReduce(2400,1080,false,out int w,out int h) && w==2000 && h==900,"900p step");
            quality.Observe(slow);quality.Observe(slow);
            Check(quality.TryReduce(w,h,false,out int lowW,out int lowH) && lowW==1600 && lowH==720,"720p step");
            quality.Observe(slow);quality.Observe(slow);
            Check(!quality.TryReduce(lowW,lowH,false,out _,out _),"render budget floor");
            stats.Activation(true);
            stats.Activation(false);
            Check(!stats.Read(95,1900,0,out _),"resume must discard background elapsed time");
            for(int i=1;i<300;i++)stats.Read(95+i/10.0,1900+i,1,out _);
            Check(stats.Read(125,2150,0,out sample) && sample.rendered==250 && sample.updates==300 &&
                sample.interruptions==1 && sample.resumes==1 && sample.long50==300,"render versus update count");
            return "Mobile input passed: 4 landscape layouts, two fingers, 3 skills and fourth command in all 4 directions, cancel, occlusion and resume";
        }
    }

    public sealed partial class LanClient
    {
        void VerifySpearTouch(Rect area)
        {
            var previous=localView;
            var layout=TouchLayout(area);
            var caster=new Unit{id=id,hero="patriot",kind="hero",alive=true,team="A",x=3,z=4,
                hp=100,mp=1000,skillLv=new[]{1,1,1},north=new NorthState{destroy=true,dx=1}};
            localView=new Snapshot{time=1,units=new[]{caster}};
            var origin=layout.Skill(2).center;
            var stick=layout.Pad.center;
            void Frame(TouchPhase phase,Vector2 drag,TouchPhase move=TouchPhase.Stationary)
            {
                var touches=new[]{new BattleTouch(1,move,stick),new BattleTouch(2,phase,origin+drag)};
                ApplyMobileTouches(area,layout,touches,touches.Length);
            }
            void Expect(string type,Vector2 dir)
            {
                MobileBattleInputSmoke.Check(pendingOrders.Count==1,"spear expected one "+type);
                var order=JsonUtility.FromJson<BattleOrder>(pendingOrders.Dequeue());
                var actual=new Vector2(order.x-caster.x,order.z-caster.z).normalized;
                MobileBattleInputSmoke.Check(order.type==type && Vector2.Dot(actual,dir)>.9999f &&
                    (type!="skill" || order.i==2 && order.p.x==order.x && order.p.z==order.z),"spear "+type+" heading");
            }
            Frame(TouchPhase.Began,Vector2.zero,TouchPhase.Began);
            Frame(TouchPhase.Moved,Vector2.right*42);
            Frame(TouchPhase.Ended,new Vector2(41,3));
            Expect("skill",Vector2.right);
            foreach(var drag in new[]{new Vector2(30,30),new Vector2(30,-30),new Vector2(-30,30),new Vector2(-30,-30)})
            {
                Frame(TouchPhase.Began,Vector2.zero);
                Frame(TouchPhase.Ended,drag);
                MobileBattleInputSmoke.Check(battlefield.MobileAimPointer(area,id,NorthGuide(2,caster),drag,out var pixel),
                    "spear diagonal preview");
                MobileBattleInputSmoke.Check(battlefield.TryGroundPoint(area,pixel,out var ground),"spear ground projection");
                var preview=new Vector2(ground.x-caster.x,ground.z-caster.z).normalized;
                MobileBattleInputSmoke.Check(Vector2.Dot(preview,new Vector2(drag.x,-drag.y).normalized)>.98f,
                    "spear drag quadrant");
                Expect("skill",preview);
            }
            caster.north.channel="throw";
            caster.north.begin=.5f;
            Frame(TouchPhase.Began,Vector2.zero);
            stick+=Vector2.left*35;
            Frame(TouchPhase.Moved,Vector2.down*38,TouchPhase.Moved);
            Expect("northAim",Vector2.up);
            Frame(TouchPhase.Ended,new Vector2(2,-37));
            Expect("skill",Vector2.up);
            Frame(TouchPhase.Began,Vector2.zero);
            Frame(TouchPhase.Ended,new Vector2(-4,3));
            Expect("skill",Vector2.right);
            Frame(TouchPhase.Began,Vector2.zero);
            Frame(TouchPhase.Ended,layout.Cancel.center-origin);
            MobileBattleInputSmoke.Check(pendingOrders.Count==0 && aiming==null,"spear cancel");
            Frame(TouchPhase.Began,Vector2.zero);
            Frame(TouchPhase.Moved,Vector2.left*30);
            Expect("northAim",Vector2.left);
            Frame(TouchPhase.Ended,Vector2.right*40);
            Expect("skill",Vector2.right);
            caster.north.channel=null;
            origin=layout.Skill(1).center;
            Frame(TouchPhase.Began,Vector2.zero);
            Frame(TouchPhase.Moved,Vector2.right*8);
            MobileBattleInputSmoke.Check(!mobileTouches.SpearAim && mobileTouches.Dragging,"normal skill drag restored");
            Frame(TouchPhase.Canceled,Vector2.zero);
            mobileTouches.Reset();
            origin=layout.Skill(2).center;
            caster.hero="saria";
            caster.north=null;
            caster.face=1;
            caster.skillCd=new float[3];
            caster.saria1511=new SariaCharges{charges=2};
            void Punch(string kind,Vector2 dir)
            {
                MobileBattleInputSmoke.Check(pendingOrders.Count==1,"fist expected one "+kind);
                var order=JsonUtility.FromJson<BattleOrder>(pendingOrders.Dequeue());
                var d=new Vector2(order.p.x-caster.x,order.p.z-caster.z).normalized;
                MobileBattleInputSmoke.Check(order.action==kind && order.type=="skill" && order.i==2 &&
                    (dir==Vector2.zero || Vector2.Dot(d,dir)>.99f),"fist order "+kind);
            }
            Frame(TouchPhase.Began,Vector2.zero,TouchPhase.Began);
            Punch("punchDown",Vector2.zero);
            caster.saria1511.fist=new CalciumState{phase="brace",reach=12};
            caster.skillCd[2]=39;caster.mp=0;
            localView.time+=.2f;
            Frame(TouchPhase.Moved,Vector2.left*40,TouchPhase.Moved);
            Punch("punchAim",Vector2.left);
            Frame(TouchPhase.Ended,Vector2.down*45);
            Punch("punchRelease",Vector2.up);
            caster.saria1511.fist=new CalciumState{phase="ready",remaining=5};
            Frame(TouchPhase.Began,Vector2.zero);
            MobileBattleInputSmoke.Check(pendingOrders.Count==0,"R2 committed on touch down");
            Frame(TouchPhase.Ended,layout.Cancel.center-origin);
            MobileBattleInputSmoke.Check(pendingOrders.Count==0 && !FistHeld,"R2 cancel");
            Frame(TouchPhase.Began,Vector2.zero);
            Frame(TouchPhase.Ended,Vector2.zero);
            Punch("calcium",Vector2.zero);
            caster.saria1511.fist=null;
            caster.skillCd[2]=0;caster.mp=1000;
            Frame(TouchPhase.Began,Vector2.zero);
            Punch("punchDown",Vector2.zero);
            Frame(TouchPhase.Canceled,Vector2.zero);
            Punch("punchCancel",Vector2.zero);
            MobileBattleInputSmoke.Check(!FistHeld && aiming==null,"fist cancel retained aim");
            mobileTouches.Reset();
            localView=previous;
            Debug.Log("CALCIUM_TOUCH_PASS hold, drag, key-up, cancel and free second cast");
            Debug.Log("SPEAR_TOUCH_PASS charge adjust release tap cancel");
        }

        internal static void VerifyMobileScene()
        {
            var root=new GameObject("Mobile input verification");
            root.SetActive(false);
            var client=root.AddComponent<LanClient>();
            var camera=new GameObject("Mobile input camera").AddComponent<Camera>();
            camera.enabled=false;
            var area=new Rect(0,0,960,480);
            var layout=client.TouchLayout(area);
            void Check(bool ok,string reason)=>MobileBattleInputSmoke.Check(ok,reason);
            void Frame(params BattleTouch[] touches)=>client.ApplyMobileTouches(area,client.TouchLayout(area),touches,touches.Length);
            try
            {
                var ranks=new Unit{skillLv=new[]{0,5,2},passiveLv=1};
                Check(NextRankLevel(ranks,0)==1 && NextRankLevel(ranks,1)==0 &&
                    NextRankLevel(ranks,2)==16 && NextRankLevel(ranks,3)==3,"skill rank requirements");
                Check(NextRankLevel(ranks,-1)==0 && NextRankLevel(ranks,4)==0,"invalid skill slot");
                using var field=new Battlefield(camera,new MapData{half=80},Texture2D.whiteTexture);
                // A stationary fixture keeps both the authoritative position
                // and the rendered feet fixed while testing the real camera.
                var self=new Unit{id="self",kind="tower",team="A",x=3,z=4,hp=100,maxHp=100,alive=true};
                var view=new Snapshot{time=1,units=new[]{self}};
                client.localView=view;
                client.battlefield=field;
                client.id=self.id;
                client.options.team=self.team;
                client.room=new Room();
                client.connected=client.sending=true; // Capture the queue without opening a connection.
                field.Sync(view,self.team,self.id);
                camera.aspect=area.width/area.height;
                field.Viewport(new Rect(0,0,1,1),.13f);
                client.VerifySpearTouch(area);
                var direction=Vector2.right*52;
                Check(field.MobileAimPointer(area,self.id,new AimShape{range=18},direction,out var cursor) &&
                    field.TryGroundPoint(area,cursor,out var hit) &&
                    Mathf.Abs(hit.x-self.x-18)<.01f && Mathf.Abs(hit.z-self.z)<.01f,"real preview ground projection");
                var start=layout.Skill(1).center;
                var pressed=new BattleTouch(12,TouchPhase.Began,start);
                var stick=new BattleTouch(6,TouchPhase.Began,layout.Pad.center+Vector2.right*42);
                var fieldTouch=new BattleTouch(2,TouchPhase.Began,area.center);
                Frame(pressed,stick);
                Check(client.aiming=="skill" && client.mobileTouches.Move==Vector2.right &&
                    client.pendingOrders.Count==0,"dual press sent a premature command");
                Frame(new BattleTouch(6,TouchPhase.Stationary,stick.point),new BattleTouch(12,TouchPhase.Ended,start+direction));
                Check(client.pendingOrders.Count==1 && client.aiming==null,"expected exactly one released skill");
                var order=JsonUtility.FromJson<BattleOrder>(client.pendingOrders.Dequeue());
                // No VM is created. The projection uses the 12-unit fallback range.
                Check(order.type=="skill" && order.i==1 && order.p!=null &&
                    Mathf.Abs(order.p.x-self.x-12)<.01f && Mathf.Abs(order.p.z-self.z)<.01f,"queued cast coordinates");
                foreach(var panel in new[]{BattlePanel.Store,BattlePanel.Score,BattlePanel.Tactics})
                {
                    client.SwitchPanel(panel);
                    Frame(stick,pressed,fieldTouch);
                    Check(client.mobileTouches.Move==Vector2.zero && client.aiming==null,"panel input capture "+panel);
                    client.SwitchPanel(panel);
                    Frame(fieldTouch);
                    Frame();
                    Check(client.pendingOrders.Count==0,"held panel press leaked to field "+panel);
                }
                Frame(pressed,stick);
                client.movement.Read(client.mobileTouches.Move,0,true,false);
                client.MobileActivation(true,true);
                client.MobileActivation(false,true);
                Frame(fieldTouch);
                Check(client.aiming==null && client.pendingOrders.Count==1 &&
                    client.pendingOrders.Dequeue()==StopMotion,"app suspension issues one immediate stop");
                client.MobileActivation(true,false);
                client.MobileActivation(false,false);
                client.cancelMovement=false;
                Frame();
                Frame(new BattleTouch(4,TouchPhase.Began,layout.Attack.center));
                Check(client.pendingOrders.Count==0 && client.mobileTouches.Attacking,"empty attack must not chase");
                Frame();
                // Covers PrepareOpeningHud before CommitLocalView, also on reconnect.
                var beforeWarmup=client.localView;
                client.localView=null;
                var opening=new Unit{hero="eyja",alive=true,spring125=new SpringState125(),skillCd=new[]{1f,2f,3f}};
                Check(client.CastCooldown(opening,"skill",1)==2,"opening Eyja dock before match clock");
                opening.hero="jian";
                opening.skillStock=new SkillStock{r=1,rEnd=3};
                Check(client.CastCooldown(opening,"skill",2)==3,"opening Jian dock before match clock");
                client.NextCast(opening,2);
                client.localView=beforeWarmup;

                var hero=new Unit{id=self.id,team="A",hero="chen",kind="hero",alive=true,range=8,x=0,z=0,hp=500,maxHp=500};
                var other=new Unit{id="enemy",team="E",hero="chen",kind="hero",alive=true,x=6,hp=500,maxHp=500};
                var creep=new Unit{id="creep",team="E",kind="minion",role="melee",alive=true,x=3,hp=20,maxHp=500};
                var tower=new Unit{id="tower",team="E",kind="tower",alive=true,x=8,hp=500,maxHp=500};
                var trialHero=new Unit{id="local",team="A",hero="chen",kind="hero",alive=true,range=8,hp=500,maxHp=500};
                var chest=new Unit{id="theresis-trial-chest-1",team="N",kind="trialChest",alive=true,x=3,hp=3000,maxHp=3000};
                var trial=new Snapshot{trialMatch29="test",theresisTrial=new TrialState(),units=new[]{trialHero,chest}};
                field.Sync(trial,"A",trialHero.id);
                Check(field.LockedEnemy(trialHero,chest.id)==null,"non-live trial chest");
                field.SyncProjected57(trial,"A",trialHero.id,null,liveEffects117:true);
                Check(field.LockedEnemy(trialHero,chest.id)==null,"room FX must not enable trial chest attacks");
                field.SyncProjected57(trial,"A",trialHero.id,null,liveEffects117:true,offline:true);
                Check(field.TouchAttackTarget(trialHero,0,Vector2.zero,null)==chest &&
                    field.TouchAttackTarget(trialHero,1,Vector2.zero,null)==chest &&
                    field.TouchAttackTarget(trialHero,2,Vector2.zero,null)==null,"trial chest attack buttons");
                var fight=new Snapshot{time=4,units=new[]{hero,creep,tower,other}};
                client.localView=fight;
                field.Sync(fight,"A",hero.id);
                client.cameraPreference=0;
                client.ConfigureBattleCamera();
                void Tap(int finger,Vector2 pos)=>Frame(new BattleTouch(finger,TouchPhase.Began,pos));
                client.options.summons=new[]{"flash","ignite"};
                var flash=layout.Summon(0).center;
                var ignite=layout.Summon(1).center;
                void Release(int finger,Vector2 point)=>Frame(new BattleTouch(finger,TouchPhase.Ended,point));
                var guide=new AimShape{range=12,shape="line"};
                client.frontCatalog=new MatchCatalog{heroes=new[]{new ContentEntry{id="chen",aim=new[]{guide,guide,guide}}}};
                Frame(pressed,stick);
                Check(client.pendingOrders.Count==0,"smart cast must wait for release");
                Frame(new BattleTouch(12,TouchPhase.Ended,start+Vector2.one),new BattleTouch(6,TouchPhase.Stationary,stick.point));
                var smart=Next();
                Check(smart.type=="skill" && smart.i==1 && smart.p.x==other.x && smart.p.z==other.z &&
                    smart.target==other.id && client.mobileTouches.Steering,"tap while moving prioritizes hero");
                Frame();
                Frame(pressed);
                Frame(new BattleTouch(12,TouchPhase.Moved,start+direction));
                Release(12,start-direction);
                var manual=Next();
                Check(manual.p.x< -11.9f && string.IsNullOrEmpty(manual.target),"drag uses final direction");
                Frame(pressed);
                Release(12,layout.Cancel.center);
                Check(client.pendingOrders.Count==0 && client.aiming==null,"cancel beats auto aim");
                Frame(pressed);
                other.alive=false;
                Release(12,start);
                Check(client.pendingOrders.Count==0 && client.aiming==null &&
                    client.cooldownTip.Contains("失效"),"invalidated touch lock switched to a minion");
                other.alive=true;
#if UNITY_STANDALONE_WIN
                client.touchLayoutSmoke=true;
                var savedCatalog=client.frontCatalog;
                var ult=layout.Skill(2).center;
                var oldCd=hero.skillCd;
                hero.hero="eyja";
                client.frontCatalog=new MatchCatalog{heroes=new[]{new ContentEntry{id="eyja",aim=new[]{
                    guide,guide,new AimShape{shape="self"}}}}};
                hero.spring125=new SpringState125();
                hero.skillCd=new float[3];
                tower.range=7;
                Check(field.BuildingRing78(tower,hero,false,default,out _),"touch tower range without hover");
                tower.x=35;
                Check(!field.BuildingRing78(tower,hero,false,default,out _),"far tower ring without hover");
                tower.x=8;tower.range=0;
                Frame();Tap(12,ult);
                Check(client.CurrentAim(2)?.shape=="line" && client.CurrentAim(2).range==18,"spring aim strip");
                Release(12,ult+direction);
                var rush=Next();
                Check(rush.type=="skill" && rush.i==2 && rush.p.x>0,"touch rush direction");
                hero.skillCd[2]=60;
                hero.spring125.phase=2;hero.spring125.end=fight.time+5;
                Frame();Tap(12,ult);Release(12,ult);
                var mount=Next();
                Check(mount.type=="skill" && mount.i==2 && mount.p.x==hero.x && mount.p.z==hero.z,
                    "touch ride ignores first cast cooldown");
                hero.spring125.phase=3;
                Frame();Tap(12,ult);Release(12,ult);
                Check(client.pendingOrders.Count==0 && client.aiming==null,"repeat mount while riding");
                hero.spring125=null;hero.skillCd=oldCd;
                Debug.Log("SPRING_TOUCH_PASS tower range, aimed rush, ride and cooldown");
                hero.hero="viviana";
                client.frontCatalog=new MatchCatalog{heroes=new[]{new ContentEntry{id="viviana",aim=new[]{
                    guide,guide,new AimShape{shape="circle",range=22,radius=7}}}}};
                Frame();
                Tap(12,ult);
                client.aimedAt-=.5f;
                Release(12,ult+direction);
                Check(Next().p.hold,"held mobile charge not passed");
                Frame();
                Tap(12,ult);
                Release(12,ult+direction);
                Check(!Next().p.hold,"quick cast reused previous hold");
                Frame();
                Tap(12,ult);
                client.aimedAt-=.5f;
                Release(12,layout.Cancel.center);
                Check(client.pendingOrders.Count==0,"cancelled charge sent");
                Frame();
                hero.hero="skadi";
                hero.skadi210=new SkadiState{eStage=1,eWindowRemaining=1,eNextIn=.12f};
                client.frontCatalog=new MatchCatalog{heroes=new[]{new ContentEntry{id="skadi",aim=new[]{guide,guide,guide}}}};
                Frame(pressed);
                Release(12,start+direction);
                Check(client.pendingOrders.Count==0 && client.waitingCast!=null,"touch follow-up did not wait");
                hero.skadi210.eNextIn=0;fight.time+=.15f;
                client.SendReadyFollowUp();
                Check(Next().i==1 && client.waitingCast==null,"touch follow-up not dispatched");
                hero.skadi210=null;
                hero.hero="dusk";
                hero.skillStock=new SkillStock{edgeTime=5.2f,q=1,qMax=2,qNext=1};
                var hint=client.OperatorStatus(hero);
                Check(hint.Contains("工笔入化") && ReferenceEquals(hint,client.OperatorStatus(hero)),"stable snapshot label");
                hero.skillStock.edgeTime=0;fight.time+=6;
                Check(client.OperatorStatus(hero).Contains("下次补充"),"expired attack hint lingered across snapshots");
                hero.skillStock.edgeTime=5.2f;fight.time-=6;
                Check(client.OperatorStatus(hero)==hint,"rewinding did not restore attack hint");
                var replaced=new Unit{id=hero.id,alive=true,hero=hero.hero,skillStock=new SkillStock()};
                Check(client.OperatorStatus(replaced)==null,"same-time correction reused old attack hint");
                hero.skillStock=null;
                Debug.Log("SKILL_STATUS_PASS same snapshot, expiry, rewind, replacement");
                hero.hero="wisdel";hero.range=15.5f;
                Check(field.MobileAimPointer(area,hero.id,new AimShape{shape="area"},direction,out var shadow) &&
                    field.TryGroundPoint(area,shadow,out var tile) && Mathf.Abs(tile.x-hero.x-15.5f)<.01f,"mobile shadow range");
                hero.hero="chen";hero.range=8;
                client.frontCatalog=savedCatalog;
                client.touchLayoutSmoke=false;
                Frame();
                Debug.Log("TOUCH_FOLLOW_UP_PASS held, quick, cancel, follow-up, shadow range");
#endif
                client.BattleHotkey("skill",1);
                client.BeginDesktopSuggestion(area.center);
                Check(client.pendingOrders.Count==0 && client.desktopSuggestion==other,"PC waits for confirmation");
                Check(client.FollowSuggestion(area.center+new Vector2(8,8)) &&
                    client.FollowSuggestion(area.center-new Vector2(8,8)),"PC jitter never accumulates");
                client.DispatchBattlePress(0,area,area.center+Vector2.right*ManualAimRadius,1001);
                Check(Next().target==other.id,"PC left click at tolerance boundary");
                client.BattleHotkey("skill",1);
                client.BeginDesktopSuggestion(area.center);
                Check(!client.FollowSuggestion(area.center+new Vector2(11,11)) &&
                    !client.FollowSuggestion(area.center),"PC diagonal override stays manual after returning");
                var manualPoint=field.GroundScreen(area,-6,0);
                client.DispatchBattlePress(0,area,manualPoint,1002);
                Check(Next().p.x< -5.9f && client.aiming==null,"PC mouse overrides suggestion");
                client.BattleHotkey("skill",1);
                client.BeginDesktopSuggestion(area.center);
                other.alive=false;
                client.DispatchBattlePress(0,area,area.center,1003);
                Check(client.pendingOrders.Count==0 && client.aiming==null,"invalidated preview cannot switch to creep");
                other.alive=true;
                client.options.summons[1]="exhaust";
                client.BattleHotkey("summon",1);
                client.BeginDesktopSuggestion(area.center);
                Check(client.FollowSuggestion(area.center+Vector2.left*10),"PC summoner jitter tolerance");
                client.DispatchBattlePress(0,area,area.center+Vector2.left*(ManualAimRadius+1),1004);
                Check(Next().target==creep.id,"PC exhaust click past threshold takes manual target");
                client.options.summons[1]="ignite";
                client.BattleHotkey("summon",1);
                client.BeginDesktopSuggestion(area.center);
                client.DispatchBattlePress(0,area,field.GroundScreen(area,creep.x,creep.z),1005);
                Check(Next().target==other.id,"ignite skips a minion directly under the cursor");
                other.alive=false;
                client.BattleHotkey("summon",1);
                client.BeginDesktopSuggestion(area.center);
                client.DispatchBattlePress(0,area,field.GroundScreen(area,creep.x,creep.z),1006);
                Check(client.pendingOrders.Count==0,"ignite must not switch to a minion without a visible operator");
                other.alive=true;
                Debug.Log("SMART_CAST_INPUT_PASS tap, steering, drag, cancel, PC jitter, boundary, override, invalidation, summoner");
                // Order can invert as fingers lift. Do not change slot until
                // the first command has been projected and queued.
                foreach(bool reverse in new[]{false,true})
                {
                    var liftSkill=new BattleTouch(12,TouchPhase.Ended,start+direction);
                    var second=new BattleTouch(3,TouchPhase.Began,flash);
                    var hold=new BattleTouch(stick.id,TouchPhase.Stationary,stick.point);
                    Frame(pressed,stick);
                    Frame(reverse?second:liftSkill,hold,reverse?liftSkill:second);
                    var initial=Next();
                    Check(initial.type=="skill" && initial.i==1 && client.mobileTouches.CapturingSkill &&
                        client.AimedSummoner=="flash" && client.pendingOrders.Count==0,"same-frame skill to flash");
                    Frame(hold,new BattleTouch(3,TouchPhase.Moved,flash+Vector2.left*24));
                    Check(client.mobileTouches.Dragging && client.mobileTouches.Steering,"second gesture captured");
                    Frame(new BattleTouch(3,TouchPhase.Ended,flash+Vector2.left*40),hold,pressed);
                    Check(Next().type=="summon" && client.mobileTouches.CapturingSkill &&
                        client.aiming=="skill" && client.slot==1,"same-frame flash to skill");
                    Release(12,layout.Cancel.center);
                    Check(client.pendingOrders.Count==0 && client.aiming==null,"no cast on cancel after combo");
                    Frame();
                }
                Frame(pressed);
                Frame(new BattleTouch(12,TouchPhase.Began,flash));
                Check(client.AimedSummoner=="flash" && client.pendingOrders.Count==0,"recycled id did not transfer");
                Release(12,layout.Cancel.center);
                Debug.Log("TOUCH_COMBO_PASS skill, summon, steering, same-frame release, reused ID and cancel");
                var empty=field.GroundScreen(area,-8,-2);
                Check(field.TryGroundPoint(area,empty,out _) && field.PickTarget(area,empty,"A",false,false)==null,
                    "empty field fixture");
                Tap(2,empty);
                Frame(new BattleTouch(2,TouchPhase.Moved,layout.Pad.center+Vector2.right*40));
                Check(client.mobileTouches.Move==Vector2.zero && !client.mobileTouches.Steering,
                    "a field drag cannot capture the movement stick");
                Release(2,empty);
                Tap(2,new Vector2(layout.Pad.xMax+10,layout.Pad.center.y));
                Check(!client.mobileTouches.Steering && client.pendingOrders.Count==0,
                    "ground taps including beside the stick must be inert");
                Frame();
                var foePoint=field.GroundScreen(area,other.x,other.z);
                var heldStick=new BattleTouch(stick.id,TouchPhase.Stationary,stick.point);
                var resting=camera.transform.position;
                Frame(stick,new BattleTouch(2,TouchPhase.Began,foePoint));
                Frame(new BattleTouch(2,TouchPhase.Moved,foePoint+Vector2.right*4),heldStick);
                Check(field.CameraLocked && client.pendingOrders.Count==0,"subthreshold pan");
                var swipe=foePoint+new Vector2(95,38);
                Frame(heldStick,new BattleTouch(2,TouchPhase.Moved,swipe));
                Check(!field.CameraLocked && camera.transform.position.x<resting.x && client.mobileTouches.Move==Vector2.right &&
                    client.pendingOrders.Count==0,"pan while steering must not attack");
                Frame(new BattleTouch(2,TouchPhase.Ended,swipe),heldStick);
                Check(field.CameraLocked && camera.transform.position==resting && client.mobileTouches.Move==Vector2.right &&
                    client.pendingOrders.Count==0,"pan release did not follow");
                Frame(heldStick,new BattleTouch(2,TouchPhase.Began,empty));
                Frame(heldStick,new BattleTouch(2,TouchPhase.Moved,swipe));
                Frame(heldStick);
                Check(field.CameraLocked && client.mobileTouches.Steering,"missing pan finger");
                Frame();
                Debug.Log("TOUCH_PAN_PASS steering, threshold, drag over enemy, lift and lost touch");
                Tap(2,foePoint);
                Release(2,foePoint);
                var tapped=Next();
                Check(tapped.type=="attack" && tapped.target==other.id && tapped.action=="cursorAttack",
                    "enemy tap must still attack without chasing");
                fight.time+=1;
                Tap(6,flash);
                Release(6,flash);
                Tap(2,empty);
                var groundCast=Next();
                Check(groundCast.type=="summon" && groundCast.p!=null && Mathf.Abs(groundCast.p.x+8)<.01f &&
                    client.aiming==null && client.pendingOrders.Count==0,"confirm a ground spell without moving");
                Tap(6,flash);
                Release(6,flash);
                Check(client.AimedSummoner=="flash" && client.pendingOrders.Count==0,"flash tap aims");
                Tap(6,layout.Cancel.center);
                Tap(7,ignite);
                Release(7,ignite);
                Check(Next().target==other.id && client.aiming==null && client.pendingOrders.Count==0,"ignite tap auto targets");
                Tap(7,layout.Cancel.center);
                var steer=layout.Pad.center+Vector2.right*42;
                Frame(new BattleTouch(8,TouchPhase.Began,steer),new BattleTouch(6,TouchPhase.Began,flash));
                var down=flash+Vector2.up*40;
                Frame(new BattleTouch(6,TouchPhase.Moved,down),new BattleTouch(8,TouchPhase.Stationary,steer));
                Check(client.mobileTouches.Dragging && client.mobileTouches.Summoning &&
                    client.mobileTouches.Move.x>.9f && client.pendingOrders.Count==0,"steer while aiming flash");
                Frame(new BattleTouch(8,TouchPhase.Stationary,steer),new BattleTouch(6,TouchPhase.Ended,down));
                var blink=Next();
                Check(blink.type=="summon" && blink.i==0 && blink.p!=null && Mathf.Abs(blink.p.z+9)<.02f &&
                    Mathf.Abs(blink.p.x)<.02f && client.mobileTouches.Steering,"downward flash and continued steering");
                Frame();
                Tap(6,flash);
                Frame(new BattleTouch(6,TouchPhase.Moved,flash+Vector2.right*25));
                Release(6,layout.Cancel.center);
                Check(client.aiming==null && client.pendingOrders.Count==0,"cancel flash");
                foreach(var spell in new[]{"ignite","exhaust"})
                {
                    client.options.summons[1]=spell;
                    Tap(7,ignite);
                    Release(7,ignite+Vector2.right*18);
                    var hitOrder=Next();
                    Check(hitOrder.type=="summon" && hitOrder.i==1 && hitOrder.target==other.id,
                        "drag target "+spell);
                }
                client.options.summons[1]="smite";
                Tap(7,ignite);
                Release(7,ignite+Vector2.right*20);
                Check(client.aiming==null && client.pendingOrders.Count==0,"smite rejects non-camp");
                foreach(var spell in new[]{"heal","ghost","barrier"})
                {
                    client.options.summons[1]=spell;
                    Tap(7,ignite);
                    Check(client.pendingOrders.Count==0,"no early cast "+spell);
                    Release(7,layout.Cancel.center);
                    Check(client.pendingOrders.Count==0 && client.aiming==null,"cancel "+spell);
                    Tap(7,ignite);
                    Release(7,ignite);
                    Check(Next().type=="summon" && client.aiming==null,"release "+spell);
                }
                client.options.summons[1]="ignite";
                Tap(7,ignite);
                Frame(new BattleTouch(7,TouchPhase.Canceled,ignite+Vector2.left*22));
                Check(client.aiming==null && client.pendingOrders.Count==0,"OS cancel spell");
                Tap(6,flash);
                hero.sumCd=new[]{4f,0};
                Release(6,down);
                Check(client.aiming==null && client.pendingOrders.Count==0,"cooldown started while aiming");
                Debug.Log("TOUCH_SUMMON_PASS aim, drag, steering, cancel, target, self and cooldown");
                Tap(6,layout.Summon(0).center);
                Check(client.aiming==null && client.pendingOrders.Count==0,"summoner cooldown");
                Check(layout.Reinforce.width==0,"hidden reinforcement shortcut consumed field");
                fight.cost=new TeamCost{A=49,E=500};
                layout=client.TouchLayout(area);
                Check(layout.Reinforce.width>0 && layout.PanelButton(layout.Reinforce.center),"reinforcement hit area");
                foreach(var hud in new[]{layout.Expand,layout.Menu,layout.Shop,layout.Attributes,layout.Score,layout.Reinforce})
                    Tap(8,hud.center);
                Check(client.pendingOrders.Count==0,"HUD taps leaked into movement");
                void PanelTap(Vector2 point)
                {
                    var samples=new[]{new BattleTouch(9,TouchPhase.Stationary,layout.Pad.center),
                        new BattleTouch(2,TouchPhase.Began,point)};
                    Check(!client.TouchPanelTap(layout,samples,2),"panel press fired too early");
                    samples[1]=new BattleTouch(2,TouchPhase.Ended,point);
                    Check(client.TouchPanelTap(layout,samples,2),"panel tap did not activate");
                    Frame();
                }
                PanelTap(layout.Expand.center);
                Check(client.score,"expand scoreboard while steering");
                PanelTap(layout.Score.center);
                Check(!client.score,"dismiss via score");
                PanelTap(layout.Attributes.center);
                Check(client.attributesOpen && !client.store && !client.tactics && client.pendingOrders.Count==0,"attribute panel while steering");
                client.SwitchPanel(BattlePanel.None);
                Frame();
                PanelTap(layout.Shop.center);
                Check(client.store,"shop while steering");
                client.SwitchPanel(BattlePanel.None);
                Frame();
                PanelTap(layout.Reinforce.center);
                Check(client.tactics && !client.store && client.pendingOrders.Count==0,"opening reinforcements spent team fees");
                client.SwitchPanel(BattlePanel.None);
                Frame();
                Check(!new ReinforcementState(fight,true).CanBuy(0) &&
                    new ReinforcementState(fight,false).CanBuy(1),"wrong team pool");
                fight.cost.A=500;
                foreach(int i in new[]{0,1,2,3})
                {
                    fight.time=Reinforcements[i].unlock;
                    Check(new ReinforcementState(fight,true).CanBuy(i),"tier did not unlock "+i);
                    if(fight.time<=0)continue;
                    fight.time-=.05f;
                    Check(!new ReinforcementState(fight,true).CanBuy(i),"premature tier unlock "+i);
                }
                fight.time=5;
                fight.cost.readyA=5.05f;
                Check(!new ReinforcementState(fight,true).CanBuy(0),"shared cooldown");
                fight.cost.readyA=5;
                fight.cost.pending=new QueuedReinforcements{A=new ReinforcementOrder{tier=50}};
                Check(!new ReinforcementState(fight,true).CanBuy(1) && new ReinforcementState(fight,false).CanBuy(1),
                    "shared queue crossed teams");
                fight.cost.pending=null;
                fight.training176=new TrainingView{controls=new TrainingControls{minions=false}};
                Check(!new ReinforcementState(fight,true).CanBuy(0),"paused training wave");
                fight.training176=null;
                Tap(1,layout.Zoom.center);
                Check(client.largeMini && client.BattleMini(area).width>layout.Mini.width,"enlarge map");
                var enlarged=client.TouchLayout(area);
                Check(enlarged.Safe.Contains(enlarged.Attributes.max) && !enlarged.Attributes.Overlaps(enlarged.Mini) &&
                    !enlarged.Attributes.Overlaps(enlarged.Shop) && !enlarged.Attributes.Overlaps(enlarged.Reinforce),"attribute shortcut by enlarged map");
                Check(enlarged.Safe.Contains(enlarged.Reinforce.max) && !enlarged.Reinforce.Overlaps(enlarged.Mini) &&
                    !enlarged.Reinforce.Overlaps(enlarged.Shop) && !enlarged.Reinforce.Overlaps(enlarged.Pad),
                    "reinforcement shortcut overlapped enlarged map controls");
                Tap(1,enlarged.Mini.center+Vector2.right*20);
                var first=camera.transform.position;
                Frame(new BattleTouch(1,TouchPhase.Moved,enlarged.Mini.center-Vector2.right*20));
                Frame();
                Check(!field.CameraLocked && camera.transform.position!=first && client.pendingOrders.Count==0,
                    "map tap and drag must only pan");
                Tap(2,enlarged.Follow.center);
                Check(field.CameraLocked && client.pendingOrders.Count==0,"recenter");
                Tap(2,enlarged.Zoom.center);
                Check(!client.largeMini,"reduce map");
                Tap(5,layout.Pad.center+Vector2.right*3);
                Check(client.mobileTouches.Move==Vector2.zero,"dead zone");
                Frame();
                var moving=new BattleTouch(3,TouchPhase.Began,layout.Pad.center+Vector2.right*42);
                var firing=new BattleTouch(4,TouchPhase.Began,layout.Attack.center);
                BattleOrder Next()=>JsonUtility.FromJson<BattleOrder>(client.pendingOrders.Dequeue());
                Frame(moving,firing);
                Check(client.pendingOrders.Count==0,"down must not attack before choosing a target");
                client.attackReadyAt=0;
                Frame(new BattleTouch(4,TouchPhase.Stationary,firing.point),
                    new BattleTouch(3,TouchPhase.Stationary,moving.point));
                var shot=Next();
                Check(shot.action=="cursorAttack" && shot.target==other.id && shot.resumeMove &&
                    Next().type=="move","hero priority and windup movement");
                Check(!client.movement.Read(Vector2.right,Time.unscaledTime,false,false),
                    "the usual movement poll repeated the attack's stick packet");
                var heldFire=new BattleTouch(4,TouchPhase.Stationary,firing.point);
                Frame(heldFire,new BattleTouch(3,TouchPhase.Stationary,moving.point));
                Check(client.pendingOrders.Count==0,"duplicated swing on same frame");
                hero.basicAttackCd199=.6f;fight.time+=.2f;
                Frame(heldFire,new BattleTouch(3,TouchPhase.Stationary,moving.point));
                Check(client.pendingOrders.Count==0,"held fire during cooldown");
                hero.basicAttackCd199=0;fight.time+=.6f;
                Frame(heldFire,new BattleTouch(3,TouchPhase.Stationary,moving.point));
                var repeat=Next();
                var stride=Next();
                Check(repeat.target==other.id && repeat.resumeMove && stride.type=="move" && stride.x>.99f &&
                    client.mobileTouches.Move==Vector2.right,"continuous attack preserves direction");
                Debug.Log("TOUCH_STRIDE_PASS repeat, sample gap, turn, release, cancel and timeout");
                hero.basicAttackCd199=.12f;fight.time+=.5f;
                Frame(heldFire);
                hero.basicAttackCd199=0;fight.time+=.15f;
                Frame(new BattleTouch(4,TouchPhase.Ended,firing.point));
                Check(client.pendingOrders.Count==0,"releasing during cooldown must stop repeat fire");
                Frame();fight.time+=1;
                hero.basicAttackCd199=.1f;
                Frame(firing);Release(4,firing.point);
                Check(client.pendingOrders.Count==0 && client.queuedTouchTarget==other.id,"tap near cooldown must buffer");
                fight.time+=.1f;hero.basicAttackCd199=0;
                Frame();Frame();
                Check(Next().target==other.id && client.pendingOrders.Count==0,"one buffered tap must send once");
                fight.time+=1;hero.basicAttackCd199=.12f;
                Frame(firing);Release(4,firing.point);
                other.alive=false;hero.basicAttackCd199=0;fight.time+=.12f;Frame();
                Check(client.pendingOrders.Count==0 && client.queuedTouchTarget==null,"lost target switched to creep");
                other.alive=true;fight.time+=1;hero.basicAttackCd199=.1f;
                Frame(firing);Release(4,firing.point);hero.basicAttackCd199=0;fight.time+=.4f;Frame();
                Check(client.pendingOrders.Count==0 && client.queuedTouchTarget==null,"late attack after stale tap");
                fight.time+=1;hero.basicAttackCd199=.18f;
                var lastHit=layout.LastHit.center;
                Frame(new BattleTouch(6,TouchPhase.Began,lastHit));
                Frame(new BattleTouch(6,TouchPhase.Stationary,lastHit));
                Release(6,lastHit);
                Check(client.queuedTouchTarget==creep.id && client.queuedTouchKind==1 && client.pendingOrders.Count==0,
                    "a second input sample discarded a last-hit tap");
                fight.time+=.2f;hero.basicAttackCd199=0;Frame();Frame();
                Check(Next().target==creep.id && client.pendingOrders.Count==0,"buffered last hit");
                fight.time+=1;
                hero.hero="mon3tr";tower.x=8.5f;
                Check(field.LockedEnemy(hero,tower.id)==null,"Mon3tr cannot hit in the extra unit of ordinary range");
                hero.hero="kaltsit";hero.range=10.5f;tower.x=11;
                Check(field.LockedEnemy(hero,tower.id)==null,"pet command outside the doctor's range");
                tower.x=10.5f;
                Check(field.LockedEnemy(hero,tower.id)==tower,"pet command on the range boundary");
                hero.range=8;
                tower.x=8;hero.hero="chen";
                other.kind="minion";other.hp=70;other.maxHp=5000;
                Check(field.TouchAttackTarget(hero,1,Vector2.zero,null)==creep,"last hit used health percentage");
                other.kind="hero";other.hp=other.maxHp=500;
                Debug.Log("TOUCH_BUFFER_PASS ready, stale, lost target and no duplicate");
                var clock=new Unit{basicAttackCd199=.5f,attack188=new AttackMotion188{phase="recovery",startedAt=2,endAt=3}};
                Check(Mathf.Approximately(Battlefield.AttackProgress(clock,0),.5f) &&
                    Mathf.Approximately(Battlefield.AttackProgress(clock,3),.55f),"attack clock ran ahead of the last snapshot");
                clock.basicAttackCd199=.01f;
                Check(Battlefield.AttackProgress(clock,.05f)<1,"predicted a ready attack too early");
                clock.basicAttackCd199=0;
                Check(Battlefield.AttackProgress(clock,0)==1,"confirmed attack ready");
                clock.attack188.phase="windup";
                Check(Battlefield.AttackProgress(clock,0)<1,"still winding up");
                clock.attack188=null;clock.basicAttackCd199=.1f;
                Check(Battlefield.AttackProgress(clock,0)==0,"missing swing looked ready");
#if UNITY_STANDALONE_WIN
                var mouseAtHero=field.SmokeTorso(area,other.id);
                var mouseAtCreep=field.SmokeTorso(area,creep.id);
                hero.basicAttackCd199=.1f;
                Check(client.CursorTarget(area,mouseAtHero,hero.id)==null && client.bufferedCursorTarget==other.id,
                    "cursor tap did not remember the enemy");
                client.ApplyBattlePress(1,new Point{x=3,z=0},null);
                Check(Next().type=="moveTo" && client.resumeBufferedMove,"cursor steering order");
                client.CancelPointerDrag();
                hero.basicAttackCd199=0;fight.time+=.1f;
                Check(client.CursorTarget(area,mouseAtCreep,hero.id)==other,"steering changed queued cursor attack");
                hero.basicAttackCd199=.1f;
                client.CursorTarget(area,mouseAtHero,hero.id);
                other.alive=false;hero.basicAttackCd199=0;fight.time+=.1f;
                Check(client.CursorTarget(area,mouseAtCreep,hero.id)==null,"lost cursor target switched to creep");
                other.alive=true;client.ResetCursorAttack();
                hero.basicAttackCd199=.12f;
                client.CursorTarget(area,mouseAtHero,hero.id);
                other.alive=false;hero.basicAttackCd199=0;fight.time+=.15f;
                Check(client.CursorTarget(area,mouseAtHero,hero.id)==null,"stationary aim silently switched to creep");
                other.alive=true;client.ResetCursorAttack();
                hero.basicAttackCd199=.1f;
                client.CursorTarget(area,mouseAtHero,hero.id);
                hero.basicAttackCd199=0;fight.time+=.1f;
                Check(client.CursorTarget(area,mouseAtCreep,hero.id)==creep,"deliberate re-aim was ignored");
                hero.basicAttackCd199=.9f;
                client.CursorTarget(area,mouseAtHero,hero.id);
                Check(!client.pendingCursorAttack,"a very early tap would fire nearly a second later");
                hero.basicAttackCd199=.18f;
                client.CursorTarget(area,mouseAtHero,hero.id);
                fight.time+=.65f;hero.basicAttackCd199=0;
                Check(client.CursorTarget(area,mouseAtHero,hero.id)==null && !client.pendingCursorAttack,
                    "catching up after a stall fired an expired tap");
                client.ResetCursorAttack();
                Debug.Log("CURSOR_BUFFER_PASS steer without retargeting and drop dead targets");
#endif
                var near=firing.point+Vector2.right*18;
                var far=firing.point+Vector2.right*48;
                Frame(firing,moving);
                var walking=new BattleTouch(3,TouchPhase.Stationary,moving.point);
                Frame(walking,new BattleTouch(4,TouchPhase.Moved,near));
                Check(client.ShowAttackGuide && client.touchFocus==creep.id && client.pendingOrders.Count==0,"drag targets near creep");
                Frame(new BattleTouch(4,TouchPhase.Moved,far),walking);
                Check(client.touchFocus==tower.id && client.pendingOrders.Count==0,"drag selects further structure");
                Frame(walking,new BattleTouch(4,TouchPhase.Ended,far));
                Check(client.attackLock==tower.id && Next().target==tower.id && Next().type=="move","lock and move");
                Frame();fight.time+=1;
                Tap(2,empty);
                Check(client.attackLock==tower.id && client.pendingOrders.Count==0,"empty tap keeps lock");
                Frame(firing);
                Frame(heldFire,new BattleTouch(2,TouchPhase.Began,empty));
                Check(client.mobileTouches.Attacking && client.attackLock==tower.id,"ground tap during held attack");
                Release(4,firing.point);
                Check(Next().target==tower.id,"retap keeps lock over nearby hero");
                Debug.Log("STICK_ONLY_PASS ground ignored, stick boundary, enemy tap, spell confirmation and attack lock");
                fight.time+=1;
                Frame(firing);
                Frame(new BattleTouch(4,TouchPhase.Moved,near));
                client.attackReadyAt=0;
                Frame(new BattleTouch(4,TouchPhase.Stationary,near));
                Check(!client.ShowAttackGuide && client.attackLock==creep.id && Next().target==creep.id,"hide attack line while holding lock");
                fight.time+=1;
                creep.x=7;
                Frame(new BattleTouch(4,TouchPhase.Moved,near+Vector2.up));
                Check(!client.ShowAttackGuide && Next().target==creep.id,"lock follows moving unit despite joystick jitter");
                Release(4,near);
                Check(client.pendingOrders.Count==0,"lock release never repeats");
                creep.x=10;
                Frame();
                Check(client.attackLock==null,"range invalidates lock");
                creep.x=3;
                Frame(firing);
                Frame(new BattleTouch(4,TouchPhase.Moved,near));
                Release(4,firing.point);
                Check(client.attackLock==null && client.pendingOrders.Count==0,"return thumb to cancel");
                Frame(firing);
                Release(4,layout.Cancel.center);
                Frame(firing);
                Release(4,firing.point-Vector2.right*38);
                Check(client.attackLock==null && client.pendingOrders.Count==0,"cancel or empty aim must not fire");
                fight.time+=1;
                Frame(firing);
                Release(4,far);
                Check(client.attackLock==tower.id && Next().target==tower.id,"relock tower");
                tower.alive=false;
                Frame();
                Check(client.attackLock==null,"death clears lock");
                tower.alive=true;
                Frame();fight.time+=1;
                Debug.Log("ATTACK_LOCK_PASS drag, distance, persistent focus, release, cancel, range and death");
                // A second enemy with the same art must still have a different
                // portrait identity. Lock it while visible but outside reach.
                var originalUnits=fight.units;
                var priorityHero=new Unit{id="priority",team="E",hero=other.hero,kind="hero",alive=true,x=14,hp=500,maxHp=500};
                var both=new[]{hero,other,creep,tower,priorityHero};
                void Project(params Unit[] visible)
                {
                    fight.units=visible;
                    field.Sync(fight,"A",hero.id);
                }
                void PickPortrait(Vector2 p){Tap(11,p);Release(11,p);}
                Project(both);
                var p0=layout.Portrait(0).center;
                var p1=layout.Portrait(1).center;
                Check(field.Portraits[0]==other && field.Portraits[1]==priorityHero && field.Portraits[2]==null,
                    "portrait eligibility");
                Tap(11,p1);
                Frame(new BattleTouch(11,TouchPhase.Canceled,p1));
                Tap(11,p1);Release(11,p0);
                Check(field.PortraitLock==null && client.pendingOrders.Count==0,"cancelled portrait selected a target");
                Frame(moving);
                Tap(11,p1);
                Check(client.mobileTouches.Steering && client.mobileTouches.Move.x>.9f,"portrait stopped walking on a sample gap");
                Frame(walking,new BattleTouch(11,TouchPhase.Canceled,p1));
                Frame();
                PickPortrait(p1);
                Check(field.PortraitLock==priorityHero.id && client.pendingOrders.Count==0 &&
                    !client.mobileTouches.Panning && field.CameraLocked,"portrait selection issued an order");
                PickPortrait(p0);
                Check(field.PortraitLock==other.id,"switch portrait");
                PickPortrait(p0);
                Check(field.PortraitLock==null,"second tap did not deselect");
                PickPortrait(p1);
                Project(hero,priorityHero,tower,other,creep);
                Check(field.Portraits[1]==priorityHero,"snapshot order moved a portrait");
                Frame(firing,moving);
                client.attackReadyAt=0;
                Frame(walking,heldFire);
                Check(Next().target==other.id && Next().type=="move" && field.PortraitLock==priorityHero.id,
                    "range fallback lost movement or lock");
                fight.time+=1;priorityHero.x=7.5f;
                Frame(heldFire,walking);
                Check(Next().target==priorityHero.id && Next().type=="move","held attack ignored returning target");
                Frame(walking,heldFire,new BattleTouch(11,TouchPhase.Began,p1));
                fight.time+=1;
                Frame(new BattleTouch(11,TouchPhase.Ended,p1),heldFire,walking);
                Check(field.PortraitLock==null && Next().target==other.id && Next().type=="move",
                    "deselect while holding did not restore automatic focus");
                Tap(11,p1);
                Check(client.mobileTouches.Attacking && client.pendingOrders.Count==0,"portrait sample gap dropped or repeated attack");
                fight.time+=1;
                Frame(heldFire,new BattleTouch(11,TouchPhase.Ended,p1),walking);
                Check(Next().target==priorityHero.id && Next().type=="move","selection interrupted continuous fire");
                fight.time+=1;priorityHero.x=14;
                Project(hero,priorityHero,tower,creep);
                Frame(heldFire,walking);
                Check(Next().target==creep.id && Next().type=="move" && field.PortraitLock==priorityHero.id,
                    "out of range blocked normal minion attack");
                fight.time+=1;
                Project(hero,priorityHero);
                Frame(heldFire);
                Check(client.pendingOrders.Count==0 && field.PortraitLock==priorityHero.id,"chased out-of-range portrait");
                Frame();Project(both);
                hero.basicAttackCd199=.1f;
                Frame(firing);Release(4,firing.point);
                Check(client.queuedTouchTarget==other.id,"missing buffered fallback");
                priorityHero.x=7.5f;hero.basicAttackCd199=0;fight.time+=.1f;
                Frame();Frame();
                Check(Next().target==priorityHero.id && client.pendingOrders.Count==0,"buffer missed returning priority");
                fight.time+=1;hero.basicAttackCd199=.1f;
                Frame(firing);Release(4,firing.point);
                Check(client.queuedTouchTarget==priorityHero.id,"missing buffered priority");
                priorityHero.x=14;hero.basicAttackCd199=0;fight.time+=.1f;
                Frame();
                Check(Next().target==other.id && field.PortraitLock==priorityHero.id,"buffer chased an out-of-range target");
                priorityHero.x=7.5f;
                fight.time+=1;
                Frame(firing);Release(4,near);
                Check(Next().target==creep.id && field.PortraitLock==priorityHero.id,"portrait stole an explicit drag");
                fight.time+=1;
                Frame(firing);Release(4,firing.point);
                Check(Next().target==priorityHero.id,"drag replaced portrait priority");
                fight.time+=1;
                Tap(7,layout.LastHit.center);
                Check(Next().target==creep.id,"last hit priority");
                Frame();fight.time+=1;
                Tap(8,layout.Tower.center);
                Check(Next().target==tower.id,"tower priority");
                Frame();fight.time+=1;
                Check(field.PortraitLock==priorityHero.id,"explicit button cleared portrait");
                fight.roster=both;
                Project(originalUnits);
                Check(field.PortraitLock==null && field.Portraits[1]==null,"scoreboard leaked hidden enemy");
                Project(both);fight.roster=null;
                Check(field.PortraitLock==null,"returning from fog restored a stale lock");
                Tap(11,p1);
                var replacement=new Unit{id="replacement",team="E",hero=other.hero,kind="hero",alive=true,x=5,hp=500,maxHp=500};
                Project(hero,other,replacement);
                Release(11,p1);
                Check(field.PortraitLock==null && client.pendingOrders.Count==0,"tap transferred to a replacement");
                Project(both);
                PickPortrait(p1);
                priorityHero.alive=false;Project(both);
                Check(field.PortraitLock==null && field.Portraits[1]==null,"defeated portrait retained");
                Project(originalUnits);
                Debug.Log("PORTRAIT_LOCK_PASS tap, switch, reach, fallback, steering, buffer, manual aim, vision and death");
                hero.alive=false;
                field.Sync(fight,"A",hero.id);
                Tap(8,layout.Attack.center);
                Check(camera.GetComponent<DeathView>()?.enabled==true && client.pendingOrders.Count==0,"death view");
                hero.alive=true;fight.time+=1;
                field.Sync(fight,"A",hero.id);
                Check(!camera.GetComponent<DeathView>().enabled,"color restored");
                Debug.Log("TOUCH_COMBAT_PASS map, focus, hold, movement, death and respawn");

                var point=new Point{x=-7,z=3};
                var caster=new Unit{id=self.id,team=self.team,kind="hero",hero="ulpian",alive=true,ulpianR=2,anchor=point};
                var current=new Snapshot{units=new[]{caster},time=2};
                var json=JsonUtility.ToJson(current);
                var numbered=RoomFrames.Pack(json,2);
                var plain=RoomFrames.Json(new RoomMessage{type="snapshot",view=json});
                foreach(var packet in new[]{numbered,RoomFrames.LegacyFrame(numbered),plain})
                {
                    var body=new byte[RoomFrames.Size(packet)];
                    Buffer.BlockCopy(packet,4,body,0,body.Length);
                    var message=RoomFrames.Read(body,true);
                    client.localView=NetworkProjection.Native(message.view);
                    Check(client.ReturnCaster(2)?.anchor?.x==point.x,"return point lost in native transport");
                    client.options.team="E";
                    Check(client.ReturnCaster(2)==null,"wrong viewer armed a return");
                    client.options.team=self.team;
                }
                client.localView=NetworkProjection.Web("{\"snapshot\":"+json+"}").snapshot;
                Check(client.ReturnCaster(2)?.anchor?.z==point.z,"return point lost in web transport");
                client.localView=NetworkProjection.Native("{\"units\":[{\"id\":\"self\",\"team\":\"A\",\"kind\":\"hero\","+
                    "\"hero\":\"ulpian\",\"alive\":true,\"anchor\":{\"x\":-7,\"z\":3}}],\"events\":[]}");
                Check(client.localView.units[0].anchor.x==point.x && client.ReturnCaster(2)==null,"old anchor armed a new return");
                client.localView=current;
                var r=layout.Skill(2).center;
                var touch=new BattleTouch(9,TouchPhase.Began,r);
                void ConfirmReturn()
                {
                    Check(client.pendingOrders.Count==1 && client.aiming==null,"expected exactly one return command");
                    var cast=JsonUtility.FromJson<BattleOrder>(client.pendingOrders.Dequeue());
                    Check(cast.type=="skill" && cast.i==2 && cast.p?.x==point.x && cast.p.z==point.z,
                        "Ulpian R must use the resolved anchor");
                }
                Frame(touch);
                Check(client.pendingOrders.Count==0,"return before release");
                Frame(new BattleTouch(9,TouchPhase.Ended,r));
                ConfirmReturn();
                Frame(touch);
                Frame(new BattleTouch(9,TouchPhase.Ended,r+Vector2.left*26));
                ConfirmReturn();
                Frame(touch);
                Frame(new BattleTouch(9,TouchPhase.Canceled,r));
                Frame(touch);
                Frame(new BattleTouch(9,TouchPhase.Ended,layout.Cancel.center));
                Check(client.pendingOrders.Count==0 && client.aiming==null,"canceled return");
                Frame(touch);
                caster.ulpianR=1;
                caster.anchor=null;
                Frame(new BattleTouch(9,TouchPhase.Ended,r));
                Check(client.pendingOrders.Count==0 && client.aiming==null,"expired return became a new throw");
                caster.ulpianR=2;
                caster.anchor=point;
                client.SkillKeyDown(2,false);
                ConfirmReturn();
                client.localView.winner="E";
                Check(!client.TryUlpianReturn(2) && client.pendingOrders.Count==0,"return after result");
                Debug.Log("ULPIAN_INPUT_PASS tap=1 drag=1 key=1 cancelled=2 expired=1 result=1");
            }
            finally
            {
                client.battlefield=null;
                client.localView=null;
                client.room=null;
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
            }
        }
    }
}
#endif
