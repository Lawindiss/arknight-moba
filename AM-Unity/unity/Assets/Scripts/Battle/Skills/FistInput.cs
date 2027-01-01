using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // A press owns one gesture, even when it is shorter than a server tick.
        // Keep the actual heading on release, not a victim ID or a client timer.
        enum FistGesture { None, Keyboard, Mouse, Thumb, Recast }
        FistGesture fistGesture;
        KeyCode fistButton;
        Vector2 fistAxis, lastFistAxis;
        float fistUpdateAt,fistHeartbeat;
        bool fistObserved;
        bool FistHeld=>fistGesture!=FistGesture.None;

        void FistOrder(Unit me,string action,Point point)
        {
            if(point!=null)
            {
                var next=new Vector2(point.x-me.x,point.z-me.z);
                if(next.sqrMagnitude>.01f)fistAxis=next.normalized;
            }
            if(action=="punchAim" && (localView.time<fistUpdateAt ||
                (localView.time<fistHeartbeat && (fistAxis-lastFistAxis).sqrMagnitude<.0001f)))return;
            lastFistAxis=fistAxis;
            fistUpdateAt=localView.time+.065f;
            fistHeartbeat=localView.time+.55f;
            var aim=new Point{x=me.x+18*fistAxis.x,z=me.z+18*fistAxis.y};
            Order(new BattleOrder{type="skill",action=action,slot=2,i=2,p=aim,x=aim.x,z=aim.z});
        }

        void BeginFist(Unit me,KeyCode key,bool thumb)
        {
            if(FistHeld || me==null || !me.alive)return;
            ResetCursorAttack();
            touchSuggestion=desktopSuggestion=null;
            var state=CalciumState.Read(me);
            fistAxis=Vector2.right*(me.face<0?-1:1);
            if(state?.phase=="ready")
            {
                if(thumb)fistGesture=FistGesture.Recast;
                else {aiming=null;FistOrder(me,"calcium",null);}
                return;
            }
            if(state!=null){aiming=null;return;}
            fistGesture=thumb?FistGesture.Thumb:key==KeyCode.Mouse0?FistGesture.Mouse:FistGesture.Keyboard;
            fistButton=key;
            fistObserved=false;
            Point initial=null;
            if(!thumb)NorthCursor(out initial);
            else
            {
                var suggestion=SuggestedTarget();
                if(suggestion!=null)
                {
                    touchSuggestion=suggestion;
                    initial=new Point{x=suggestion.x,z=suggestion.z};
                }
            }
            FistOrder(me,"punchDown",initial);
            // The server stops a previous click-to-move on press. Refresh a
            // still-held joystick / WASD so walk-and-charge remains continuous.
            movement.RefreshHeldDirection();
        }

        void EndFist(bool fire,Point point=null)
        {
            var gesture=fistGesture;
            if(gesture==FistGesture.None)return;
            fistGesture=FistGesture.None;
            if(aiming=="skill" && slot==2)aiming=null;
            touchSuggestion=desktopSuggestion=null;
            var me=InputCaster();
            if(me?.hero!="saria" || !me.alive || !string.IsNullOrEmpty(localView.winner))return;
            var state=CalciumState.Read(me);
            if(gesture==FistGesture.Recast)
            {
                if(fire && state?.phase=="ready")FistOrder(me,"calcium",null);
                return;
            }
            if(state?.phase!="brace" && (fistObserved || state!=null || me.stun>0))return;
            FistOrder(me,fire?"punchRelease":"punchCancel",point);
            movement.RefreshHeldDirection();
        }

        bool PumpFist(bool blocked)
        {
            if(!FistHeld)return false;
            var me=InputCaster();
            var state=CalciumState.Read(me);
            bool thumb=fistGesture==FistGesture.Thumb || fistGesture==FistGesture.Recast;
            if(blocked || me?.hero!="saria" || !me.alive || aiming!="skill" || slot!=2 ||
                !Application.isFocused || thumb!=TouchInterface || thumb && !mobileTouches.CapturingSkill)
            {
                EndFist(false);
                return true;
            }
            if(thumb)return true;
            if(state?.phase=="brace")fistObserved=true;
            bool release=Input.GetKeyUp(fistButton) || !Input.GetKey(fistButton);
            // While the gesture owns targeting, keep the mouse movement
            // scheme usable. A ground click must never commit the charge.
            if(MouseScheme && Input.GetMouseButtonDown(1) && NorthCursor(out var walk) &&
                ClaimDesktopPress(1,true,Time.frameCount))
                Order(new BattleOrder{type="moveTo",x=walk.x,z=walk.z});
            if(release || localView.time>=fistUpdateAt)
            {
                NorthCursor(out var point);
                if(release)EndFist(true,point);
                else FistOrder(me,"punchAim",point);
            }
            return true;
        }

        bool TouchFist(Rect area,Unit me,MobileAction action)
        {
            if(fistGesture!=FistGesture.Thumb && fistGesture!=FistGesture.Recast)return false;
            if(me?.hero!="saria" || me.alive==false || action==MobileAction.Cancel)
            {
                EndFist(false);
                return true;
            }
            if(mobileTouches.CapturingSkill)
            {
                if(fistGesture==FistGesture.Thumb && !CancellingTouch(area) && localView.time>=fistUpdateAt)
                {
                    if(CalciumState.Read(me)?.phase=="brace")fistObserved=true;
                    FistOrder(me,"punchAim",mobileTouches.Dragging?TouchSpearPoint(me):null);
                }
            }
            else EndFist(action==MobileAction.Cast || action==MobileAction.None,
                action==MobileAction.Cast?TouchSpearPoint(me):null);
            return true;
        }
    }
}
